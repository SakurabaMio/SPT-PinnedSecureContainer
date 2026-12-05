using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PinnedSecureContainer
{
    /// <summary>
    /// BepInEx ConfigurationManager tag object read via reflection in SettingEntryBase.SetFromAttributes.
    /// </summary>
    internal sealed class ConfigurationManagerAttributes
    {
        public string Category;
        public string DispName;
        public string Description;
        public int? Order;
    }

    internal static class Localization
    {
        internal const string LangZh = "中文";
        internal const string LangEn = "English";

        private sealed class EntryText
        {
            internal ConfigurationManagerAttributes Attr;
            internal string CategoryZh;
            internal string CategoryEn;
            internal string NameZh;
            internal string NameEn;
            internal string DescZh;
            internal string DescEn;
        }

        private static readonly List<EntryText> Entries = new List<EntryText>(6);

        internal static ConfigurationManagerAttributes Register(
            int order,
            string categoryZh, string categoryEn,
            string nameZh, string nameEn,
            string descZh, string descEn)
        {
            ConfigurationManagerAttributes attr = new ConfigurationManagerAttributes
            {
                Order = order
            };

            EntryText entry = new EntryText
            {
                Attr = attr,
                CategoryZh = categoryZh,
                CategoryEn = categoryEn,
                NameZh = nameZh,
                NameEn = nameEn,
                DescZh = descZh,
                DescEn = descEn
            };

            Entries.Add(entry);
            ApplyToEntry(entry, IsChinese());
            return attr;
        }

        internal static void Clear()
        {
            Entries.Clear();
        }

        internal static bool IsChinese()
        {
            if (Plugin.Language == null)
                return true;

            return string.Equals(Plugin.Language.Value, LangZh, StringComparison.OrdinalIgnoreCase);
        }

        internal static void ApplyAll()
        {
            bool zh = IsChinese();
            for (int i = 0; i < Entries.Count; i++)
            {
                ApplyToEntry(Entries[i], zh);
            }
        }

        private static void ApplyToEntry(EntryText entry, bool zh)
        {
            entry.Attr.Category = zh ? entry.CategoryZh : entry.CategoryEn;
            entry.Attr.DispName = zh ? entry.NameZh : entry.NameEn;
            entry.Attr.Description = zh ? entry.DescZh : entry.DescEn;
        }

        internal static void RefreshConfigurationManager()
        {
            try
            {
                Type cmType = AccessTools.TypeByName("ConfigurationManager.ConfigurationManager");
                if (cmType == null)
                    return;

                UnityEngine.Object cmInstance = UnityEngine.Object.FindObjectOfType(cmType);
                if (cmInstance == null)
                    return;

                MethodInfo buildMethod = AccessTools.Method(cmType, "BuildSettingList");
                if (buildMethod != null)
                {
                    buildMethod.Invoke(cmInstance, null);
                }
            }
            catch (Exception ex)
            {
                Plugin.LogWarning("Could not refresh ConfigurationManager UI after language switch: " + ex.Message);
            }
        }
    }
}
