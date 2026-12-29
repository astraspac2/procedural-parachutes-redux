# Procedural Parachutes Redux (PPR)

![Three chutes deployed](screenshots/ppr-01.jpg)
![Chutes opening](screenshots/ppr-02.jpg)
![Chutes in the sky](screenshots/ppr-03.jpg)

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
Copy the folder `GameData/ClothChutes` into your KSP `GameData` folder.

## Remove
Close the game and delete `GameData/ClothChutes`.

## Build
`src/build.sh` builds `ClothChutes.dll` from the sources. It needs the KSP `Managed` folder and the Microsoft .NET Framework 4 C# compiler (csc.exe).

## Files
- `src/ClothCore.cs`: the cloth simulation, on its own thread
- `src/ClothSkin.cs`: puts the cloth on the parachute model
- `src/ClothChutes.cs`: the KSP part module and the toolbar window
- `GameData/ClothChutes/`: the ready-to-use mod

## Name
Name: **Procedural Parachutes Redux (PPR)**. The game files still use the old folder name ClothChutes until the next build.

## License
Not decided yet. Until then: all rights reserved.
