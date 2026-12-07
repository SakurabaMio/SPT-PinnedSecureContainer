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
        internal const string LangEn = "English";
        internal const string LangZh = "中文";
        internal const string LangRu = "Русский";

        private enum UiLang
        {
            En,
            Zh,
            Ru
        }

        private sealed class EntryText
        {
            internal ConfigurationManagerAttributes Attr;
            internal string CategoryEn;
            internal string CategoryZh;
            internal string CategoryRu;
            internal string NameEn;
            internal string NameZh;
            internal string NameRu;
            internal string DescEn;
            internal string DescZh;
            internal string DescRu;
        }

        private static readonly List<EntryText> Entries = new List<EntryText>(8);

        internal static ConfigurationManagerAttributes Register(
            int order,
            string categoryEn, string categoryZh, string categoryRu,
            string nameEn, string nameZh, string nameRu,
            string descEn, string descZh, string descRu)
        {
            ConfigurationManagerAttributes attr = new ConfigurationManagerAttributes
            {
                Order = order
            };

            EntryText entry = new EntryText
            {
                Attr = attr,
                CategoryEn = categoryEn,
                CategoryZh = categoryZh,
                CategoryRu = categoryRu,
                NameEn = nameEn,
                NameZh = nameZh,
                NameRu = nameRu,
                DescEn = descEn,
                DescZh = descZh,
                DescRu = descRu
            };

            Entries.Add(entry);
            ApplyToEntry(entry, GetCurrentLanguage());
            return attr;
        }

        internal static void Clear()
        {
            Entries.Clear();
        }

        private static UiLang GetCurrentLanguage()
        {
            if (Plugin.Language == null)
                return UiLang.En;

            string val = Plugin.Language.Value;
            if (string.Equals(val, LangZh, StringComparison.OrdinalIgnoreCase))
                return UiLang.Zh;
            if (string.Equals(val, LangRu, StringComparison.OrdinalIgnoreCase))
                return UiLang.Ru;

            return UiLang.En;
        }

        internal static void ApplyAll()
        {
            UiLang lang = GetCurrentLanguage();
            for (int i = 0; i < Entries.Count; i++)
            {
                ApplyToEntry(Entries[i], lang);
            }
        }

        private static void ApplyToEntry(EntryText entry, UiLang lang)
        {
            switch (lang)
            {
                case UiLang.Zh:
                    entry.Attr.Category = entry.CategoryZh;
                    entry.Attr.DispName = entry.NameZh;
                    entry.Attr.Description = entry.DescZh;
                    break;
                case UiLang.Ru:
                    entry.Attr.Category = entry.CategoryRu;
                    entry.Attr.DispName = entry.NameRu;
                    entry.Attr.Description = entry.DescRu;
                    break;
                default:
                    entry.Attr.Category = entry.CategoryEn;
                    entry.Attr.DispName = entry.NameEn;
                    entry.Attr.Description = entry.DescEn;
                    break;
            }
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
