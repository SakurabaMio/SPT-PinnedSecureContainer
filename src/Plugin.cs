using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using EFT.UI;
using HarmonyLib;

[assembly: AssemblyVersion("1.1.1.0")]

namespace PinnedSecureContainer
{
    internal enum BackdropStyle
    {
        Frosted,
        Solid
    }

    [BepInPlugin(Id, "Pinned Secure Container", "1.1.1")]
    [BepInDependency(BeltSlotId, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInProcess("EscapeFromTarkov.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "com.mio.spt.pinnedsecurecontainer";
        internal const string BeltSlotId = "com.trenchfoot.beltslot";

        internal const float DefaultFrostedTopExtension = 28.0f;
        internal const float DefaultSolidTopExtension = 21.0f;

        internal static ConfigEntry<string> Language;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> ShowBackdrop;
        internal static ConfigEntry<BackdropStyle> Style;
        internal static ConfigEntry<float> BackgroundOpacity;
        internal static ConfigEntry<float> BackdropTopPadding;
        internal static ConfigEntry<float> BottomOffset;
        internal static ConfigEntry<float> PinButtonScale;
        internal static ConfigEntry<float> PinButtonOffsetX;
        internal static ConfigEntry<float> PinButtonOffsetY;

        private static readonly FieldInfo PlayerContainersField =
            AccessTools.Field(typeof(ItemsPanel), "_containers");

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
                Localization.LangEn,
                new ConfigDescription(
                    "Select F12 configuration menu display language (English / 中文 / Русский).",
                    new AcceptableValueList<string>(Localization.LangEn, Localization.LangZh, Localization.LangRu),
                    Localization.Register(
                        100,
                        "General", "常规", "Основные",
                        "Language / 语言 / Язык", "语言 / Language", "Язык / Language",
                        "Switch F12 configuration menu display language (English / 中文 / Русский).",
                        "切换 F12 配置菜单的显示语言（English / 中文 / Русский）。",
                        "Переключить язык отображения меню настроек F12 (English / 中文 / Русский).")));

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
                        "General", "常规", "Основные",
                        "Enable Pinned Secure Container",
                        "启用安全箱吸底固定",
                        "Закрепить подсумок внизу",
                        "Keep the Secure Container pinned at the bottom of the GEAR containers viewport until its original slot is scrolled fully into view (also toggleable via the pin button).",
                        "在仓库、藏身处与战局内背包的 GEAR 页面，将安全箱固定显示在容器区底部，直到向下滚动至原位完全可见时无缝回归原位（也可点击安全箱右上角的图钉按钮快速切换）。",
                        "Закрепляет защищённый контейнер в нижней части панели контейнеров на вкладке СНАРЯЖЕНИЕ, пока при прокрутке он не появится на своём месте (также переключается кнопкой-булавкой).")));

            ShowBackdrop = Config.Bind(
                "Appearance",
                "ShowBackdrop",
                true,
                new ConfigDescription(
                    "Show a background panel behind the docked Secure Container.",
                    null,
                    Localization.Register(
                        85,
                        "Appearance", "外观", "Внешний вид",
                        "Show Dock Backdrop",
                        "显示吸底背景",
                        "Показывать фон подсумка",
                        "Show a background panel behind the docked Secure Container to cover scrolled items underneath (turn off to float only the container itself).",
                        "在吸底安全箱后方显示背景底板，遮挡下方滚过的背心与背包格子（关闭后仅保留安全箱本体吸底）。",
                        "Отображать фоновую подложку позади закреплённого подсумка для перекрытия прокручиваемых предметов (отключите, чтобы оставить только сам слот).")));

            Style = Config.Bind(
                "Appearance",
                "BackgroundStyle",
                BackdropStyle.Frosted,
                new ConfigDescription(
                    "Background style for the docked Secure Container: Frosted (soft blur fade) or Solid (fully opaque).",
                    null,
                    Localization.Register(
                        80,
                        "Appearance", "外观", "Внешний вид",
                        "Dock Backdrop Style",
                        "吸底背景样式",
                        "Стиль фона",
                        "Frosted = soft-feathered frosted glass effect (default Top Extension 28); Solid = flat opaque dark backdrop (default Top Extension 21).",
                        "Frosted = 模糊毛玻璃效果（顶部延伸默认 28）；Solid = 纯色不透明背景（顶部延伸默认 21）。",
                        "Frosted = эффект матового стекла с мягким затуханием (верхний отступ по умолчанию 28); Solid = сплошной непрозрачный фон (по умолчанию 21).")));

            BackgroundOpacity = Config.Bind(
                "Appearance",
                "BackgroundOpacity",
                0.6f,
                new ConfigDescription(
                    "Opacity of the frosted backdrop behind the docked Secure Container.",
                    new AcceptableValueRange<float>(0.4f, 1.0f),
                    Localization.Register(
                        70,
                        "Appearance", "外观", "Внешний вид",
                        "Frosted Backdrop Opacity",
                        "模糊背景不透明度",
                        "Непрозрачность матового фона",
                        "Opacity of the dark frosted tint in Frosted mode (Solid mode is always 100% opaque).",
                        "模糊效果（Frosted）模式下深色磨砂底板的不透明度（Solid 模式下固定为完全不透明）。",
                        "Непрозрачность тёмного матового фона в режиме Frosted (в режиме Solid фон всегда на 100% непрозрачен).")));

            BackdropTopPadding = Config.Bind(
                "Appearance",
                "BackdropTopExtension",
                DefaultFrostedTopExtension,
                new ConfigDescription(
                    "Extra height in pixels to extend the backdrop upward so it covers the POUCH header.",
                    new AcceptableValueRange<float>(-20f, 80f),
                    Localization.Register(
                        65,
                        "Appearance", "外观", "Внешний вид",
                        "Backdrop Top Extension",
                        "背景顶部延伸高度",
                        "Верхний отступ фона",
                        "Extra pixels to extend the docked backdrop upward so it covers the POUCH header (auto-sets to 28 for Frosted, 21 for Solid).",
                        "吸底背景向上额外延伸的像素高度，用于对齐并完整兜住“POUCH”标题栏（切换 Frosted 自动设为 28，切换 Solid 自动设为 21）。",
                        "Дополнительная высота фона вверх в пикселях для перекрытия заголовка POUCH (автоматически: 28 для Frosted, 21 для Solid).")));

            BottomOffset = Config.Bind(
                "Appearance",
                "BottomOffset",
                0.0f,
                new ConfigDescription(
                    "Vertical pixel offset from the bottom edge of the containers viewport.",
                    new AcceptableValueRange<float>(-20f, 40f),
                    Localization.Register(
                        60,
                        "Appearance", "外观", "Внешний вид",
                        "Bottom Margin Offset",
                        "底部像素偏移",
                        "Смещение от нижнего края",
                        "Vertical offset in pixels from the bottom edge of the containers viewport (default 0).",
                        "吸底安全箱距离容器滚动区底边的垂直偏移（像素，默认 0 与原版对齐）。",
                        "Вертикальное смещение в пикселях от нижней границы области прокрутки контейнеров (по умолчанию 0).")));

            PinButtonScale = Config.Bind(
                "Pin Button",
                "Scale",
                1.0f,
                new ConfigDescription(
                    "Scale multiplier of the pushpin toggle button.",
                    new AcceptableValueRange<float>(0.5f, 2.0f),
                    Localization.Register(
                        50,
                        "Pin Button", "图钉按钮", "Кнопка-булавка",
                        "Pin Button Scale",
                        "图钉按钮缩放",
                        "Масштаб кнопки-булавки",
                        "Scale multiplier for the pushpin quick-toggle button (default 1.0).",
                        "右上角图钉快捷按钮的缩放比例（默认 1.0）。",
                        "Множитель размера кнопки-булавки быстрого переключения (по умолчанию 1.0).")));

            PinButtonOffsetX = Config.Bind(
                "Pin Button",
                "OffsetX",
                0.0f,
                new ConfigDescription(
                    "Horizontal position offset of the pushpin button in pixels.",
                    new AcceptableValueRange<float>(-400f, 60f),
                    Localization.Register(
                        40,
                        "Pin Button", "图钉按钮", "Кнопка-булавка",
                        "Pin Button Offset X",
                        "图钉按钮水平偏移 X",
                        "Смещение булавки по X",
                        "Horizontal offset of the pushpin button in pixels (negative = left, positive = right).",
                        "图钉按钮的水平位置偏移（像素，负值向左移动，正值向右移动）。",
                        "Горизонтальное смещение кнопки-булавки в пикселях (отрицательное — влево, положительное — вправо).")));

            PinButtonOffsetY = Config.Bind(
                "Pin Button",
                "OffsetY",
                20.0f,
                new ConfigDescription(
                    "Vertical position offset of the pushpin button in pixels.",
                    new AcceptableValueRange<float>(-60f, 60f),
                    Localization.Register(
                        30,
                        "Pin Button", "图钉按钮", "Кнопка-булавка",
                        "Pin Button Offset Y",
                        "图钉按钮垂直偏移 Y",
                        "Смещение булавки по Y",
                        "Vertical offset of the pushpin button in pixels (positive = up, negative = down).",
                        "图钉按钮的垂直位置偏移（像素，正值向上移动，负值向下移动）。",
                        "Вертикальное смещение кнопки-булавки в пикселях (положительное — вверх, отрицательное — вниз).")));
        }

        private void OnSettingChanged(object sender, SettingChangedEventArgs e)
        {
            if (e != null && e.ChangedSetting == Language)
            {
                Interlocked.Exchange(ref _languageDirty, 1);
            }
            else if (e != null && e.ChangedSetting == Style && BackdropTopPadding != null)
            {
                BackdropTopPadding.Value = Style.Value == BackdropStyle.Solid
                    ? DefaultSolidTopExtension
                    : DefaultFrostedTopExtension;
            }

            Interlocked.Exchange(ref _settingsDirty, 1);
        }

        private void Update()
        {
            if (Interlocked.Exchange(ref _languageDirty, 0) != 0)
            {
                string currentLang = Language != null ? Language.Value : Localization.LangEn;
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

            // The corpse loot panel also calls ContainersPanel.Show within InventoryScreen.
            ItemsPanel itemsPanel = panel.GetComponentInParent<ItemsPanel>();
            if (itemsPanel == null || PlayerContainersField == null ||
                (PlayerContainersField.GetValue(itemsPanel) as ContainersPanel) != panel)
                return;

            PinnedContainerController controller = panel.GetComponent<PinnedContainerController>();
            if (controller == null)
            {
                controller = panel.gameObject.AddComponent<PinnedContainerController>();
                Controllers.Add(controller);
            }

            controller.Initialize(panel, itemsPanel);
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
