using System;
using System.Collections.Generic;
using System.Linq;
using MBFastDialogue.Constants;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.SceneInformationPopupTypes;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace MBFastDialogue
{
    internal class FastHeroCaptureDialogueCampaignBehavior : CampaignBehaviorBase
    {
        private const string MenuId = ModuleConstants.FastCaptureHeroesMenu;
        private const int MaxHeroOptions = ModuleConstants.FastCaptureHeroesMaxOptions;

        private readonly List<Entry> _entries = new();
        private List<TroopRosterElement>? _capturedHeroes;

        public PlayerEncounter? NativeConversationEncounter { get; private set; }

        private enum CapturedHeroOption
        {
            Capture,
            Free,
            Kill,
        }

        private sealed class Entry
        {
            public Hero Hero { get; }

            public CapturedHeroOption SelectedOption = CapturedHeroOption.Capture;

            public Entry(Hero hero)
            {
                Hero = hero;
            }
        }

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
        }

        public override void SyncData(IDataStore dataStore) { }

        public void Open(List<TroopRosterElement> capturedHeroes)
        {
            _entries.Clear();
            _capturedHeroes = capturedHeroes;

            _entries.AddRange(
                _capturedHeroes.Take(MaxHeroOptions).Select(e => new Entry(e.Character.HeroObject))
            );

            GameMenu.ActivateGameMenu(MenuId);
        }

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                MenuId,
                "{=mbfastdialogue_capture_or_free_heroes}Capture or Free Heroes",
                _ => { },
                overlay: GameMenu.MenuOverlayType.Encounter
            );
            
            starter.AddGameMenuOption(
                MenuId,
                $"{MenuId}_talk",
                "{=OPhlqUVl}Talk",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Conversation;
                    return true;
                },
                args =>
                {
                    NativeConversationEncounter = PlayerEncounter.Current;
                    args.MenuContext.SwitchToMenu("encounter");
                },
                isLeave: false,
                index: -1,
                isRepeatable: false
            );

            starter.AddGameMenuOption(
                MenuId,
                $"{MenuId}_capture_them_all",
                "{=mbfastdialogue_capture_them_all}Capture them all",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Continue;
                    return true;
                },
                args =>
                {
                    foreach (var entry in _entries)
                    {
                        entry.SelectedOption = CapturedHeroOption.Capture;
                    }

                    args.MenuContext.Refresh();
                },
                isLeave: false,
                index: -1,
                isRepeatable: false
            );

            starter.AddGameMenuOption(
                MenuId,
                $"{MenuId}_kill_them_all",
                "{=mbfastdialogue_kill_them_all}Kill them all",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Continue;
                    return true;
                },
                args =>
                {
                    foreach (var entry in _entries)
                    {
                        entry.SelectedOption = CapturedHeroOption.Kill;
                    }

                    args.MenuContext.Refresh();
                },
                isLeave: false,
                index: -1,
                isRepeatable: false
            );

            starter.AddGameMenuOption(
                MenuId,
                $"{MenuId}_free_them_all",
                "{=mbfastdialogue_free_them_all}Free them all",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Continue;
                    return true;
                },
                args =>
                {
                    foreach (var entry in _entries)
                    {
                        entry.SelectedOption = CapturedHeroOption.Free;
                    }

                    args.MenuContext.Refresh();
                },
                isLeave: false,
                index: -1,
                isRepeatable: false
            );

            for (var i = 0; i < MaxHeroOptions; i++)
            {
                var index = i;

                starter.AddGameMenuOption(
                    MenuId,
                    $"{MenuId}_hero_{index}",
                    $"{{MBFASTDIALOGUE_CAPTURED_HERO_{index}}}",
                    args =>
                    {
                        if (index >= _entries.Count)
                            return false;

                        var entry = _entries[index];

                        var label = entry.SelectedOption switch
                        {
                            CapturedHeroOption.Capture => new TextObject(
                                "{=mbfastdialogue_capture_hero}Capture {HERO}"
                            ),
                            CapturedHeroOption.Free => new TextObject(
                                "{=mbfastdialogue_free_hero}Free {HERO}"
                            ),
                            CapturedHeroOption.Kill => new TextObject(
                                "{=mbfastdialogue_kill_hero}Kill {HERO}"
                            ),
                        };

                        label.SetTextVariable("HERO", entry.Hero.Name);
                        MBTextManager.SetTextVariable(
                            $"MBFASTDIALOGUE_CAPTURED_HERO_{index}",
                            label
                        );

                        args.optionLeaveType = entry.SelectedOption switch
                        {
                            CapturedHeroOption.Capture => GameMenuOption.LeaveType.ManagePrisoners,
                            CapturedHeroOption.Free => GameMenuOption.LeaveType.ShowMercy,
                            CapturedHeroOption.Kill => GameMenuOption.LeaveType.HostileAction,
                        };
                        return true;
                    },
                    args =>
                    {
                        var options = Enum.GetValues(typeof(CapturedHeroOption));
                        _entries[index].SelectedOption = (CapturedHeroOption)
                            options.GetValue(
                                ((int)_entries[index].SelectedOption + 1) % options.Length
                            );
                        args.MenuContext.Refresh();
                    },
                    isLeave: false,
                    index: -1,
                    isRepeatable: false
                );
            }

            starter.AddGameMenuOption(
                MenuId,
                $"{MenuId}_confirm",
                "{=5Unqsx3N}Confirm",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Leave;
                    return true;
                },
                args =>
                {
                    var executionVictims = new List<Hero>();

                    foreach (var entry in _entries)
                    {
                        var hero = entry.Hero;
                        switch (entry.SelectedOption)
                        {
                            case CapturedHeroOption.Capture:
                                TakePrisonerAction.Apply(Campaign.Current.MainParty.Party, hero);
                                break;
                            case CapturedHeroOption.Kill:
#if  v134 || v135 || v136 || v137 || v138 || v139 || v1310 || v1311 || v1312 || v1313 || v1314 || v1315 || v140 || v141 || v142 || v143 || v144 || v145 || v146 || v147 || v148
                                TakePrisonerAction.Apply(Campaign.Current.MainParty.Party, hero);
#endif
                                executionVictims.Add(hero);
                                break;
                            case CapturedHeroOption.Free:
                            default:
                            {
                                if (hero.IsPrisoner)
                                {
                                    EndCaptivityAction.ApplyByReleasedAfterBattle(hero);
                                }
                                else
                                {
                                    MakeHeroFugitiveAction.Apply(hero);
                                }

                                ChangeRelationAction.ApplyPlayerRelation(hero, 4);
                                break;
                            }
                        }

                        _capturedHeroes?.RemoveAll(e => e.Character == hero.CharacterObject);
                    }

                    _entries.Clear();

                    if (executionVictims.Count > 0)
                    {
                        ProceedToExecutions(executionVictims);
                    }

                    args.MenuContext.SwitchToMenu("encounter");
                },
                isLeave: true,
                index: -1,
                isRepeatable: false
            );
        }

        private static void ProceedToExecutions(List<Hero> victims)
        {
            foreach (var victim in victims)
            {
                MBInformationManager.ShowSceneNotification(
#if  v134 || v135 || v136 || v137 || v138 || v139 || v1310 || v1311 || v1312 || v1313 || v1314 || v1315 || v140 || v141 || v142 || v143 || v144 || v145 || v146 || v147 || v148
                    HeroExecutionSceneNotificationData.CreateForPlayerExecutingHero(
                        victim,
                        null
                    )
#else
                    HeroExecutionSceneNotificationData.CreateForPlayerExecutingHero(
                        victim,
                        null,
                        onNegativeAction: (Action)(
                            () => TakePrisonerAction.Apply(PartyBase.MainParty, victim)
                        )
                    )
#endif
                );
            }
        }
    }
}
