using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Library;

namespace MBFastDialogue.Patches
{
    [HarmonyPatch(typeof(PlayerEncounter), "DoCaptureHeroes")]
    public static class DoCaptureHeroesPatch
    {
        private static bool Prefix(
            PlayerEncounter __instance,
            ref List<TroopRosterElement> ____capturedHeroes,
            ref bool ____stateHandled
        )
        {
            var behavior =
                Campaign.Current.GetCampaignBehavior<FastHeroCaptureDialogueCampaignBehavior>();

            if (
                FastDialogueSubModule.Instance?.Running != true
                || FastDialogueSubModule.Instance?.Settings.IsFastHeroCaptureEnabled != true
                || behavior == null
                || behavior.NativeConversationEncounter == __instance
            )
                return true;

            try
            {
                if (____capturedHeroes == null)
                {
                    ____capturedHeroes = __instance
                        .RosterToReceiveLootPrisoners.RemoveIf(
                            (Predicate<TroopRosterElement>)(
                                lordElement => lordElement.Character.IsHero
                            )
                        )
                        .ToList();
                }

                if (____capturedHeroes.Count == 0)
                    return true;

                behavior.Open(____capturedHeroes);

                ____stateHandled = true;
                return false;
            }
            catch (Exception ex)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        $"Fast Dialogue: PlayerEncounter.DoCaptureHeroes patch failed: {ex.Message}",
                        Colors.Red
                    )
                );
                return true;
            }
        }
    }
}
