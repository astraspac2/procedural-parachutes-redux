# Procedural Parachutes Redux (PPR)

<p align="center">
  <img src="screenshots/ppr-01-small.jpg" width="320" alt="Three chutes deployed">
  <img src="screenshots/ppr-02-small.jpg" width="320" alt="Chutes opening">
  <img src="screenshots/ppr-03-small.jpg" width="320" alt="Chutes in the sky">
</p>

**First release (v0.1), expect issues.**

Real moving cloth for the parachutes of Kerbal Space Program (PPR for short).

**Only the look changes.** Braking, crafts and saves stay the same.

## Status
First release (v0.1). It works in the game, but expect bugs. Please report what you see.

## Features
- Toolbar button during flight: **ON / OFF** (normal KSP parachute animation when off)
- Quality: **Low / Medium / High**, or **Auto** with an FPS target
- Works on all parachutes

## Install
Copy the folder `GameData/ProceduralParachutesRedux` into your KSP `GameData` folder.

## Remove
Close the game and delete `GameData/ProceduralParachutesRedux`.

## Build
`src/build.sh` builds the mod's DLL from the sources (it was called ClothChutes.dll before the rename; the released DLL is ProceduralParachutesRedux.dll). It needs the KSP `Managed` folder and the Microsoft .NET Framework 4 C# compiler (csc.exe).

## Files
- `src/ClothCore.cs`: the cloth simulation, on its own thread
- `src/ClothSkin.cs`: puts the cloth on the parachute model
- `src/ClothChutes.cs`: the KSP part module and the toolbar window
- `GameData/ProceduralParachutesRedux/`: the ready-to-use mod

## Name
Name: **Procedural Parachutes Redux (PPR)**. The game folder and DLL use this name too.

## License
MIT. See LICENSE.
