using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;
using HarmonyLib;
using MBFastDialogue.Constants;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace MBFastDialogue
{
    /// <summary>
    /// The entry point for the submodule
    /// </summary>
    public class FastDialogueSubModule : MBSubModuleBase
    {
        public static FastDialogueSubModule? Instance { get; private set; }

        public Settings Settings = new Settings();
        private InputKey _toggleKey = InputKey.X;
        private Harmony? _harmony;
        public bool Running { get; private set; } = true;

        public FastDialogueSubModule()
        {
            Instance = this;
        }

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            try
            {
                InitializeSettings();
                InitializeHarmony();
            }
            catch (Exception)
            {
                Running = false;
            }
        }

        private void InitializeSettings()
        {
            Settings = LoadSettingsFor<Settings>(ModuleConstants.ModuleName) ?? new Settings();
            _toggleKey = Enum.TryParse(Settings.ToggleKey, out InputKey key) ? key : InputKey.X;
            Running = true;
        }

        private void InitializeHarmony()
        {
            _harmony = new Harmony(ModuleConstants.HarmonyId);
            _harmony.PatchAll(typeof(FastDialogueSubModule).Assembly);
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();
            _harmony?.UnpatchAll(ModuleConstants.HarmonyId);
            Instance = null;
        }

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            var message =
                $"Loaded {ModuleConstants.ModuleName}. Toggle: CTRL + {Settings?.ToggleKey ?? "X"}";
            InformationManager.DisplayMessage(
                new InformationMessage(message, Color.FromUint(4282569842U))
            );
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarter)
        {
            if (
                game.GameType is not Campaign
                || gameStarter is not CampaignGameStarter campaignGameStarter
            )
            {
                return;
            }

            campaignGameStarter.AddBehavior(new FastDialogueCampaignBehaviorBase());
            campaignGameStarter.AddBehavior(new FastHeroCaptureDialogueCampaignBehavior());
        }

        public bool IsPatternWhitelisted(string name)
        {
            if (
                Settings?.Whitelist?.WhitelistPatterns == null
                || Settings.Whitelist.WhitelistPatterns.Count == 0
            )
            {
                return true;
            }

            var patterns = Settings.Whitelist.WhitelistPatterns;
            return patterns.Any(name.Contains);
        }

        protected override void OnApplicationTick(float dt)
        {
            if (ScreenManager.TopScreen == null)
                return;

            if (!IsToggleKeyPressed())
                return;

            Running = !Running;
            var status = Running ? "active" : "inactive";
            InformationManager.DisplayMessage(
                new InformationMessage(
                    $"{ModuleConstants.ModuleName} is now {status}",
                    Color.FromUint(4282569842U)
                )
            );
        }

        private bool IsToggleKeyPressed()
        {
            return (Input.IsKeyDown(InputKey.LeftControl) || Input.IsKeyDown(InputKey.RightControl))
                && Input.IsKeyPressed(_toggleKey);
        }

        private static T? LoadSettingsFor<T>(string moduleName)
            where T : class
        {
            var settingsPath = Path.Combine(BasePath.Name, "Modules", moduleName, "settings.xml");

            if (!File.Exists(settingsPath))
            {
                return null;
            }

            try
            {
                using (var reader = XmlReader.Create(settingsPath))
                {
                    if (reader.MoveToContent() != XmlNodeType.Element)
                    {
                        return null;
                    }

                    var root = new XmlRootAttribute()
                    {
                        ElementName = moduleName + ".Settings",
                        IsNullable = true,
                    };

                    if (reader.Name != root.ElementName)
                    {
                        return null;
                    }

                    var serialiser = new XmlSerializer(typeof(T), root);
                    return serialiser.Deserialize(reader) as T;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
