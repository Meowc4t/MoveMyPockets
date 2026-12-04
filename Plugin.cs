using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;

namespace Meowcat.MoveMyPockets
{
    [BepInPlugin("Meowcat.MoveMyPockets", "MoveMyPockets", "1.0.1")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource LogSource;
        public static ConfigEntry<bool> configEnableMod;
        public static ConfigEntry<bool> configFixBotDogtagSlot;
        public static ConfigEntry<float> configSpecialSlotsSpacing;
        public static ConfigEntry<float> configSpecialSlotsBottomSpacing;
        public static ConfigEntry<float> configDogtagSlotSpacing;

        private Patches.ContainerPanelsPatch _containersPatch;

        private void Awake()
        {
            LogSource = Logger;
            LogSource.LogInfo("MoveMyPockets 1.0.1 loaded!");

            InitConfiguration();

            _containersPatch = new Patches.ContainerPanelsPatch();
            if (configEnableMod.Value)
            {
                _containersPatch.Enable();
            }
        }

        private void InitConfiguration()
        {
            configEnableMod = Config.Bind(
                "General",
                "Enable Mod",
                true,
                "Enables or disables the mod entirely."
            );

            configFixBotDogtagSlot = Config.Bind(
                "General",
                "Fix Bot Dogtag Slot",
                false,
                "Fixes vanilla clipping/overlap with >6-wide bot/boss pockets"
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
                    "Adjusts vertical spacing (in pixels) between Special Slots (or Dogtag slot) and the Backpack container below it.",
                    new AcceptableValueRange<float>(-15f, 40f)
                )
            );

            configDogtagSlotSpacing = Config.Bind(
                "Layout",
                "Space Above Bot Dogtag Slot",
                8f,
                new ConfigDescription(
                    "Vertical spacing (in pixels) between the bottom of Pockets and the Dogtag slot on corpses.",
                    new AcceptableValueRange<float>(0f, 40f)
                )
            );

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

            configFixBotDogtagSlot.SettingChanged += (sender, args) =>
            {
                if (!configEnableMod.Value) return;

                Patches.ContainerPanelsPatch.RefreshActivePanels(true);
            };

            configSpecialSlotsSpacing.SettingChanged += (sender, args) =>
            {
                if (configEnableMod.Value)
                    Patches.ContainerPanelsPatch.RefreshActivePanels(true);
            };

            configSpecialSlotsBottomSpacing.SettingChanged += (sender, args) =>
            {
                if (configEnableMod.Value)
                    Patches.ContainerPanelsPatch.RefreshActivePanels(true);
            };

            configDogtagSlotSpacing.SettingChanged += (sender, args) =>
            {
                if (configEnableMod.Value)
                    Patches.ContainerPanelsPatch.RefreshActivePanels(true);
            };
        }
    }
}
