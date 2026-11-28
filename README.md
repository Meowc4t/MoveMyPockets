# MoveMyPockets (SPT 4.1 BepInEx Plugin)

Source code for **MoveMyPockets**, a client-side BepInEx plugin for **Single Player Tarkov (SPT 4.1.x)** that rearranges the `ContainersPanel` UI to stack Special Slots vertically below the Pockets grid.

## How It Works
- **Harmony Postfix (`ContainersPanel.Show`):** Reparents `Default Grids Template(Clone)` and `Special Slots Panel Template` inside `Content/Pockets Slot` into a dynamic `VerticalLayoutGroup` (`PocketsRightVerticalColumn`) separated by a configurable `LayoutElement` spacer.
- **Live Layout Updates:** Hooks `ConfigEntry.SettingChanged` to immediately rebuild active `ContainersPanel` hierarchies or cleanly restore the vanilla horizontal hierarchy when toggled off.

## Building from Source
1. Clone the repository:
   ```bash
   git clone https://github.com
   cd MoveMyPockets
   ```
2. Ensure your `.csproj` references point to your local SPT 4.1 `BepInEx` and `EscapeFromTarkov_Data/Managed` assemblies (`Assembly-CSharp.dll`, `BepInEx.dll`, `0Harmony.dll`, `spt-reflection.dll`, `UnityEngine.UI.dll`, etc.).
3. Build in `Release` mode:
   ```bash
   dotnet build -c Release
   ```

## License & Disclosure
- **License:** Licensed under the [Apache License 2.0](LICENSE).
- **Author:** Meowcat
- **AI Assistance Disclosure:** This project was developed with AI assistance for C# scripting, Unity UI / EFT Harmony patching, and documentation.All source code was reviewed, built, and verified in live SPT 4.1.x raids by the author.
