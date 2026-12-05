using System;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.Insurance;
using HarmonyLib;

namespace PinnedSecureContainer
{
    internal static class Patches
    {
        internal static void Install(Harmony harmony)
        {
            MethodInfo showMethod = AccessTools.DeclaredMethod(
                typeof(ContainersPanel),
                "Show",
                new[]
                {
                    typeof(ItemContext),
                    typeof(InventoryEquipment),
                    typeof(InventoryController),
                    typeof(SkillManager),
                    typeof(InsuranceCompany),
                    typeof(bool)
                });

            if (showMethod == null)
                throw new MissingMethodException(typeof(ContainersPanel).FullName, "Show");

            MethodInfo closeMethod = AccessTools.DeclaredMethod(typeof(ContainersPanel), "Close");
            if (closeMethod == null)
                throw new MissingMethodException(typeof(ContainersPanel).FullName, "Close");

            harmony.Patch(
                showMethod,
                postfix: new HarmonyMethod(typeof(Patches), "OnContainersPanelShow"));

            harmony.Patch(
                closeMethod,
                prefix: new HarmonyMethod(typeof(Patches), "OnContainersPanelClose"));
        }

        private static void OnContainersPanelShow(ContainersPanel __instance)
        {
            try
            {
                if (__instance == null)
                    return;

                Plugin.AttachToContainersPanel(__instance);
            }
            catch (Exception ex)
            {
                Plugin.LogError("OnContainersPanelShow failed: " + ex);
            }
        }

        private static void OnContainersPanelClose(ContainersPanel __instance)
        {
            try
            {
                if (__instance == null)
                    return;

                Plugin.DetachFromContainersPanel(__instance);
            }
            catch (Exception ex)
            {
                Plugin.LogError("OnContainersPanelClose failed: " + ex);
            }
        }
    }
}
