using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using EFT.UI;
using HarmonyLib;

[assembly: AssemblyVersion("1.0.0.0")]

namespace PinnedSecureContainer
{
    internal enum BackdropStyle
    {
        Frosted,
        Solid
    }

    [BepInPlugin(Id, "Pinned Secure Container", "1.0.0")]
    [BepInProcess("EscapeFromTarkov.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "com.mio.spt.pinnedsecurecontainer";

        internal static ConfigEntry<string> Language;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<BackdropStyle> Style;
        internal static ConfigEntry<float> BackgroundOpacity;
        internal static ConfigEntry<float> BottomOffset;

        private static ManualLogSource _logger;
        private static readonly List<PinnedContainerController> Controllers = new List<PinnedContainerController>(2);

        private Harmony _harmony;
        private int _settingsDirty;
        private int _languageDirty;
        private string _lastLanguage;

        private void Awake()
        {
            _logger = Logger;
            Configure();

            _harmony = new Harmony(Id);
            try
            {
                Patches.Install(_harmony);
                Config.SettingChanged += OnSettingChanged;
                Logger.LogInfo("Pinned Secure Container loaded.");
            }
            catch (Exception ex)
            {
                _harmony.UnpatchSelf();
                _harmony = null;
                Logger.LogError("Failed to install patches: " + ex);
            }
        }

        private void Configure()
        {
            Localization.Clear();

            Language = Config.Bind(
                "General",
                "Language",
                Localization.LangZh,
                new ConfigDescription(
                    "选择 F12 配置界面显示语言 / Select F12 configuration menu display language.",
                    new AcceptableValueList<string>(Localization.LangZh, Localization.LangEn),
                    Localization.Register(
                        100,
                        "常规", "General",
                        "语言 / Language", "Language / 语言",
                        "切换 F12 配置菜单的中英文显示。",
                        "Switch F12 configuration menu display language between English and Chinese.")));

            _lastLanguage = Language.Value;
            Localization.ApplyAll();

            Enabled = Config.Bind(
                "General",
                "Enabled",
                true,
                new ConfigDescription(
                    "Keep the Secure Container pinned to the bottom of the GEAR containers viewport until scrolled into view.",
                    null,
                    Localization.Register(
                        90,
                        "常规", "General",
                        "启用安全箱吸底固定", "Enable Pinned Secure Container",
                        "在仓库、藏身处与战局内背包的 GEAR 页面，将安全箱固定显示在容器区底部，直到向下滚动至原位完全可见时无缝回归原位（也可点击安全箱右上角的图钉按钮快速切换）。",
                        "Keep the Secure Container pinned at the bottom of the GEAR containers viewport until its original slot is scrolled fully into view (also toggleable via the pin button).")));

            Style = Config.Bind(
                "Appearance",
                "BackgroundStyle",
                BackdropStyle.Frosted,
                new ConfigDescription(
                    "Background style for the docked Secure Container: Frosted (soft blur fade) or Solid (fully opaque).",
                    null,
                    Localization.Register(
                        80,
                        "外观", "Appearance",
                        "吸底背景样式", "Dock Backdrop Style",
                        "Frosted = 模糊毛玻璃效果（边缘柔化渐变，平滑淡出背后滚过的背心与背包）；Solid = 纯色不透明背景。",
                        "Frosted = soft-feathered frosted glass effect (smoothly fades scrolled items behind it); Solid = flat opaque dark backdrop.")));

            BackgroundOpacity = Config.Bind(
                "Appearance",
                "BackgroundOpacity",
                0.82f,
                new ConfigDescription(
                    "Opacity of the frosted backdrop behind the docked Secure Container.",
                    new AcceptableValueRange<float>(0.4f, 1.0f),
                    Localization.Register(
                        70,
                        "外观", "Appearance",
                        "模糊背景不透明度", "Frosted Backdrop Opacity",
                        "模糊效果（Frosted）模式下深色磨砂底板的不透明度（Solid 模式下固定为完全不透明）。",
                        "Opacity of the dark frosted tint in Frosted mode (Solid mode is always 100% opaque).")));

            BottomOffset = Config.Bind(
                "Appearance",
                "BottomOffset",
                0.0f,
                new ConfigDescription(
                    "Vertical pixel offset from the bottom edge of the containers viewport.",
                    new AcceptableValueRange<float>(-20f, 40f),
                    Localization.Register(
                        60,
                        "外观", "Appearance",
                        "底部像素偏移", "Bottom Margin Offset",
                        "吸底安全箱距离容器滚动区底边的垂直偏移（像素，默认 0 与原版对齐）。",
                        "Vertical offset in pixels from the bottom edge of the containers viewport (default 0).")));
        }

        private void OnSettingChanged(object sender, SettingChangedEventArgs e)
        {
            if (e != null && e.ChangedSetting == Language)
            {
                Interlocked.Exchange(ref _languageDirty, 1);
            }

            Interlocked.Exchange(ref _settingsDirty, 1);
        }

        private void Update()
        {
            if (Interlocked.Exchange(ref _languageDirty, 0) != 0)
            {
                string currentLang = Language != null ? Language.Value : Localization.LangZh;
                if (!string.Equals(currentLang, _lastLanguage, StringComparison.Ordinal))
                {
                    _lastLanguage = currentLang;
                    Localization.ApplyAll();
                    Localization.RefreshConfigurationManager();
                }
            }

            if (Interlocked.Exchange(ref _settingsDirty, 0) == 0)
                return;

            for (int i = Controllers.Count - 1; i >= 0; i--)
            {
                PinnedContainerController controller = Controllers[i];
                if (controller == null)
                {
                    Controllers.RemoveAt(i);
                    continue;
                }

                controller.ApplySettingsLive();
            }
        }

        private void OnDestroy()
        {
            Config.SettingChanged -= OnSettingChanged;

            if (_harmony != null)
            {
                _harmony.UnpatchSelf();
                _harmony = null;
            }

            for (int i = Controllers.Count - 1; i >= 0; i--)
            {
                if (Controllers[i] != null)
                    Destroy(Controllers[i]);
            }
            Controllers.Clear();
            PinnedAssets.Dispose();
            Localization.Clear();
        }

        internal static void AttachToContainersPanel(ContainersPanel panel)
        {
            if (panel == null)
                return;

            InventoryScreen invScreen = panel.GetComponentInParent<InventoryScreen>();
            if (invScreen == null)
                return;

            PinnedContainerController controller = panel.GetComponent<PinnedContainerController>();
            if (controller == null)
            {
                controller = panel.gameObject.AddComponent<PinnedContainerController>();
                Controllers.Add(controller);
            }

            controller.Initialize(panel);
        }

        internal static void DetachFromContainersPanel(ContainersPanel panel)
        {
            if (panel == null)
                return;

            PinnedContainerController controller = panel.GetComponent<PinnedContainerController>();
            if (controller != null)
                controller.PrepareForPanelClose();
        }

        internal static void LogInfo(string msg)
        {
            if (_logger != null) _logger.LogInfo(msg);
        }

        internal static void LogWarning(string msg)
        {
            if (_logger != null) _logger.LogWarning(msg);
        }

        internal static void LogError(string msg)
        {
            if (_logger != null) _logger.LogError(msg);
        }
    }
}
