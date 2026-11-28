using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using UnityEngine;

namespace Meowcat.MoveMyPockets
{
    [BepInPlugin("Meowcat.MoveMyPockets", "MoveMyPockets", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource LogSource;
        public static ConfigEntry<bool> configEnableMod;
        public static ConfigEntry<float> configSpecialSlotsSpacing;
        public static ConfigEntry<float> configSpecialSlotsBottomSpacing;

        private Patches.ContainerPanelsPatch _containersPatch;

        private void Awake()
        {
            LogSource = Logger;
            LogSource.LogInfo("MoveMyPockets loaded!");

            InitConfiguration();

            // Enable your patches here. Each patch class inherits ModulePatch.
            // Uncomment the line below to enable the example patch:

            _containersPatch = new Patches.ContainerPanelsPatch();
            if (configEnableMod.Value)
            {
                _containersPatch.Enable();
            }
        }

        private void InitConfiguration()
        {
            // Boolean setting
            configEnableMod = Config.Bind(
                "General",
                "Enable Mod",
                true,
                "Enables or disables the mod entirely."
            );

            configSpecialSlotsSpacing = Config.Bind(
                "Layout",
                "Space Above Special Slots",
                25f,
                new ConfigDescription(
                    "Vertical spacing (in pixels) between the bottom of Pockets and the Special Slots header.",
                    new AcceptableValueRange<float>(0f, 40f)
                )
            );

            configSpecialSlotsBottomSpacing = Config.Bind(
                "Layout",
                "Space Below Special Slots",
                0f,
                new ConfigDescription(
                    "Adjusts vertical spacing (in pixels) between Special Slots and the Backpack container below it.",
                    new AcceptableValueRange<float>(-15f, 40f)
                )
            );

            // Live toggle Enable / Disable from F12
            configEnableMod.SettingChanged += (sender, args) =>
            {
                if (configEnableMod.Value)
                {
                    _containersPatch.Enable();
                    Patches.ContainerPanelsPatch.RefreshActivePanels(true);
                }
                else
                {
                    _containersPatch.Disable();
                    Patches.ContainerPanelsPatch.RefreshActivePanels(false);
                }
            };

            // Live update spacing slider from F12
            configSpecialSlotsSpacing.SettingChanged += (sender, args) =>
            {
                if (configEnableMod.Value)
                {
                    Patches.ContainerPanelsPatch.RefreshActivePanels(true);
                }
            };

            configSpecialSlotsBottomSpacing.SettingChanged += (sender, args) =>
            {
                if (configEnableMod.Value)
                {
                    Patches.ContainerPanelsPatch.RefreshActivePanels(true);
                }
            };
        }
    }
}
