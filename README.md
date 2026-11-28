# TacticalTurn (SPT 4.1 BepInEx Plugin)

Source code for **TacticalTurn**, a lightweight client-side BepInEx plugin for **Single Player Tarkov (SPT 4.1.*)** that implements an additive, `SmoothStep`-eased 180-degree tactical turn.

## How It Works
- **Rotation Injection:** Modifies `Player.MovementContext.Rotation.x` incrementally via a coroutine over the configured `TurnDuration`, allowing native mouse input to remain additive during the turn.
- **Input Handling:** Uses a custom `IsShortcutTriggered` check over BepInEx's `KeyboardShortcut` so modifier combos (e.g., `Alt + Arrow`) still fire while `Shift` is held for sprinting.
- **State Safety:** Guards execution against UI/cursor unlock states (`Cursor.lockState`), prone stance (`IsInPronePose`), head free-look (`Player.HeadRotation`), active hands interactions (`HandsController.IsInInteraction()`), and world-interaction `EPlayerState` locks.

## Prerequisites & Assembly References
To compile from source, you need the **.NET SDK** (targeting `netstandard2.1`) and reference assemblies from an installed **SPT 4.1** client (configured by default to `C:\Games\SPT-4.1\` in `TacticalTurn.csproj`):
- `BepInEx.dll` & `0Harmony.dll` (`BepInEx\core\`)
- `spt-common.dll` & `spt-reflection.dll` (`BepInEx\plugins\spt\`)
- `Assembly-CSharp.dll`, `Comfort.dll`, `UnityEngine.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.InputLegacyModule.dll`, etc. (`EscapeFromTarkov_Data\Managed\`)

## Building from Source
1. Clone the repository:
   ```bash
   git clone https://github.com/Meowc4t/TacticalTurn.git
   cd TacticalTurn
   ```
2. If your SPT 4.1 installation is not located at `C:\Games\SPT-4.1\`, update the `<HintPath>` and `<PostBuild>` paths in `TacticalTurn.csproj`.
3. Build in `Release` mode:
   ```bash
   dotnet build -c Release
   ```
4. Building automatically copies `TacticalTurn.dll` to your `BepInEx\plugins\` folder and generates a ready-to-distribute `TacticalTurn.zip` archive in the project root.

## Configuration Overview
All settings are bound via BepInEx `ConfigEntry` in `Plugin.cs` and editable in-game via the `F12` Configuration Manager:
- **General:** `Enable Mod`
- **Keybinds:** `180 Turn Right Key` (`Mouse3`), `180 Turn Left Key` (`None`)
- **Feel:** `Turn Duration (Seconds)` (`0.12s`, range `0.0s – 0.5s`)
- **Restrictions:** `Allow While Sprinting` (`true`), `Cancel Sprint on Turn` (`false`), `Allow While Aiming (ADS)` (`false`)

## License & Disclosure
- **License:** Licensed under the [Apache License 2.0](LICENSE).
- **Author:** Meowcat
- **AI Assistance Disclosure:** This project was developed with AI assistance for C# scripting, Unity/EFT API integration, and documentation.
