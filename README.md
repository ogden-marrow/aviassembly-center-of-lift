# Aviassembly Center of Lift

A blue marker at the center of lift, shown together with the game's CG marker. It is the average wing position weighted by lift; upright fins count for nothing.

The game applies lift level with the center of gravity front to back, so only a left/right offset changes how the plane flies.

An unofficial fan mod, not affiliated with the developer of Aviassembly.

## Install

Needs [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (win_x64) in the game folder. Put `AviassemblyCenterOfLift.dll` in `BepInEx/plugins`.
On Linux (Proton), also set this Steam launch option: `WINEDLLOVERRIDES="winhttp=n,b" %command%`

## Build

Needs the .NET 8 SDK and the game with BepInEx installed.

```
cd src
dotnet build -c Release -p:Managed="<game>/Aviassembly_Data/Managed"
```

## License

[MIT](LICENSE)
