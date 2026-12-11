using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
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

            InstallBeltSlotCompatibility(harmony);
        }

        private static void InstallBeltSlotCompatibility(Harmony harmony)
        {
            PluginInfo beltSlot;
            if (!Chainloader.PluginInfos.TryGetValue(Plugin.BeltSlotId, out beltSlot) || beltSlot.Instance == null)
                return;

            try
            {
                Type mappingsType = beltSlot.Instance.GetType().Assembly.GetType("BeltSlot.Helpers.UI_Mappings");
                if (mappingsType == null)
                    return;

                MethodInfo mapping = AccessTools.DeclaredMethod(mappingsType, "getInventoryContainer_Mappings", Type.EmptyTypes);
                if (mapping == null || mapping.ReturnType != typeof(Slot))
                    return;

                harmony.Patch(
                    mapping,
                    finalizer: new HarmonyMethod(typeof(Patches), "OnBeltSlotInventoryMappingComplete"));
            }
            catch (Exception ex)
            {
                Plugin.LogWarning("Could not install BeltSlot compatibility patch: " + ex);
            }
        }

        private static Exception OnBeltSlotInventoryMappingComplete(Exception __exception, ref Slot __result)
        {
            if (!(__exception is NullReferenceException))
                return __exception;

            // BeltSlot already treats a null mapping as an inventory without a belt view.
            __result = null;
            return null;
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
