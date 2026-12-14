using BepInEx;
using UnityEngine;

namespace AviassemblyCenterOfLift
{
    [BepInPlugin("aviassembly.centeroflift", "Aviassembly Center of Lift", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        void Awake()
        {
            var host = new GameObject("AviassemblyCenterOfLift") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<LiftMarker>();
        }
    }

    /// <summary>A blue copy of the game's center of gravity marker, shown with it, at the center of lift.</summary>
    public class LiftMarker : MonoBehaviour
    {
        static readonly Color Blue = new Color(0.15f, 0.55f, 1f);

        CGOverlay overlay;
        GameObject marker;
        Transform outline;
        float nextSearch;
        string label;
        GUIStyle style;

        void LateUpdate()
        {
            label = null;
            if (overlay == null)
            {
                if (marker != null) Destroy(marker);
                if (Time.unscaledTime < nextSearch) return;
                nextSearch = Time.unscaledTime + 0.5f;
                overlay = FindFirstObjectByType<CGOverlay>();
                if (overlay == null) return;
            }
            var plane = Singleton<PlaneContainer>.Instance;
            var lift = Vector3.zero;
            bool shown = overlay.CGobject.gameObject.activeInHierarchy && plane != null && TryFind(plane, out lift);
            if (!shown)
            {
                if (marker != null) marker.SetActive(false);
                return;
            }
            if (marker == null) Create();
            marker.SetActive(true);
            marker.transform.position = lift;
            if (outline != null) outline.LookAt(overlay.cam.transform.position);
            label = Describe(plane, lift - plane.CalculateCenterOfMass(worldPosition: true));
        }

        /// <summary>The average wing position, weighted by lift the way the game weighs it. Upright fins count for nothing.</summary>
        static bool TryFind(PlaneContainer plane, out Vector3 center)
        {
            var sum = Vector3.zero;
            float total = 0f;
            foreach (var wing in plane.GetComponentsInChildren<Wing>())
            {
                float flat = Vector3.Dot(Vector3.up, wing.orientation.up);
                float weight = wing.GetLiftForce() * flat * flat;
                sum += wing.orientation.position * weight;
                total += weight;
            }
            center = total > 1e-6f ? sum / total : Vector3.zero;
            return total > 1e-6f;
        }

        static string Describe(PlaneContainer plane, Vector3 offset)
        {
            var forward = plane.UpdateForwardDirection().normalized;
            float ahead = Vector3.Dot(offset, forward);
            float right = Vector3.Dot(offset, Vector3.Cross(Vector3.up, forward).normalized);
            var text = "Center of lift\n" + (Mathf.Abs(ahead) < 0.05f ? "level with gravity" : $"{Mathf.Abs(ahead):0.0} m {(ahead > 0f ? "ahead of" : "behind")} gravity");
            if (Mathf.Abs(right) >= 0.05f) text += $"\n{Mathf.Abs(right):0.0} m to the {(right > 0f ? "right" : "left")}";
            return text;
        }

        void Create()
        {
            var original = overlay.CGobject;
            marker = Instantiate(original.gameObject, original.parent);
            marker.name = "CenterOfLift";
            foreach (var collider in marker.GetComponentsInChildren<Collider>(true)) Destroy(collider);
            foreach (var renderer in marker.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.materials) // copies, so the gravity marker keeps its look
                {
                    if (material.HasProperty("_Color")) material.color = Blue;
                    // The ball's colours are all in its texture.
                    if (material.mainTexture != null) material.mainTexture = Bluer(material.mainTexture);
                }
            outline = Matching(overlay.outline, original, marker.transform);
        }

        /// <summary>A copy of the texture with its dark areas turned blue.</summary>
        static Texture2D Bluer(Texture source)
        {
            // The game's texture cannot be read directly, so draw it and read the drawing.
            var drawn = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, drawn);
            var previous = RenderTexture.active;
            RenderTexture.active = drawn;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true) { wrapMode = source.wrapMode };
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(drawn);
            var pixels = copy.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                var mixed = Color.Lerp(Blue, Color.white, pixels[i].grayscale);
                mixed.a = pixels[i].a;
                pixels[i] = mixed;
            }
            copy.SetPixels(pixels);
            copy.Apply();
            return copy;
        }

        // The child of the copy that sits where the given child sits in the original.
        static Transform Matching(Transform child, Transform original, Transform copy)
        {
            if (child == null) return null;
            if (child == original) return copy;
            var parent = Matching(child.parent, original, copy);
            return parent == null ? null : parent.GetChild(child.GetSiblingIndex());
        }

        void OnGUI()
        {
            if (label == null || marker == null || overlay == null) return;
            var p = overlay.cam.WorldToScreenPoint(marker.transform.position);
            if (p.z < 0f) return;
            float scale = Screen.height / 1080f;
            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter };
            style.fontSize = Mathf.RoundToInt(16f * scale);
            style.normal.textColor = Color.white;
            var size = style.CalcSize(new GUIContent(label));
            GUI.Box(new Rect(p.x + 30f * scale, Screen.height - p.y + 20f * scale, size.x + 12f, size.y + 6f), label, style);
        }
    }
}
