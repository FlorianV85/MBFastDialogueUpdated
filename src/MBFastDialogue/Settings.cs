using System;
using System.Collections.Generic;
using System.Linq;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;
using TaleWorlds.InputSystem;

namespace MBFastDialogue
{
    internal class Settings : AttributeGlobalSettings<Settings>
    {
        private const string GeneralGroup = "General";

        private static readonly string[] InputKeyLabels = Enum.GetNames(typeof(InputKey));

        public override string Id => "MBFastDialogueSettings";
        public override string DisplayName => "Fast Dialogue";

        [SettingPropertyDropdown(
            "Toggle key",
            Order = 0,
            RequireRestart = false,
            HintText = "Toggle key uses the physical position of the key (QWERTY). For AZERTY: use W instead of Z, A instead of Q, etc. The key works when held down with CTRL."
        )]
        [SettingPropertyGroup(GeneralGroup)]
        public Dropdown<string> ToggleKey { get; set; } =
            new(InputKeyLabels, selectedIndex: Array.IndexOf(InputKeyLabels, "X"));

        [SettingPropertyText(
            "White list",
            Order = 1,
            RequireRestart = false,
            HintText = "Choose which parties are affected by the mod by editing the settings.xml in the root of the mod folder. Separate them with commas (e.g. 'looter,bandit'). Keep blank for default behavior."
        )]
        [SettingPropertyGroup(GeneralGroup)]
        public string Whitelist { get; set; }

        [SettingPropertyBool(
            "Enable Fast Hero Capture",
            Order = 2,
            RequireRestart = true,
            HintText = "Replace conversations with defeated lords with a fast interaction menu (like for encounters). Quickly choose what you want to do with them (capture, kill, release, ...)."
        )]
        [SettingPropertyGroup(GeneralGroup)]
        public bool IsFastHeroCaptureEnabled { get; set; } = true;

        public static List<string> GetWhitelistPatterns()
        {
            return Instance!
                .Whitelist.Split(',')
                .Select(p => p.Trim())
                .Where(p => p.Length > 0)
                .ToList();
        }
    }
}
