using System;
using System.Collections.Generic;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PinnedSecureContainer
{
    internal sealed class PinnedContainerController : MonoBehaviour
    {
        private static readonly FieldInfo SlotViewsField =
            AccessTools.Field(typeof(ContainersPanel), "_slotViews");

        private static readonly FieldInfo SlotViewsContainerField =
            AccessTools.Field(typeof(ContainersPanel), "_slotViewsContainer");

        private static readonly FieldInfo ItemsPanelCurrentTabField =
            AccessTools.Field(typeof(ItemsPanel), "_currentTab");

        private static readonly Color FrostedBackdropColor = new Color(0.045f, 0.048f, 0.055f, 1f);
        private static readonly Color SolidBackdropColor = new Color(0.055f, 0.055f, 0.06f, 1f);

        private static readonly Color PinBgPinnedColor = new Color(0.18f, 0.17f, 0.14f, 0.92f);
        private static readonly Color PinBgPinnedHoverColor = new Color(0.26f, 0.24f, 0.19f, 0.96f);
        private static readonly Color PinBgUnpinnedColor = new Color(0.08f, 0.08f, 0.09f, 0.72f);
        private static readonly Color PinBgUnpinnedHoverColor = new Color(0.16f, 0.16f, 0.17f, 0.88f);

        private static readonly Color PinIconPinnedColor = new Color(0.95f, 0.88f, 0.65f, 1f);
        private static readonly Color PinIconUnpinnedColor = new Color(0.62f, 0.63f, 0.60f, 0.82f);

        private const float DockThresholdPx = 1.0f;
        private const float UndockThresholdPx = 0.5f;
        private const int ViewportMaskSoftnessY = 24;
        private const float PinButtonSizePx = 24f;
        private const float PinButtonRightMarginPx = 8f;
        private const float PinButtonTopMarginPx = 6f;

        private readonly Vector3[] _targetCorners = new Vector3[4];
        private readonly Vector3[] _hostCorners = new Vector3[4];

        private ContainersPanel _panel;
        private ItemsPanel _itemsPanel;
        private Transform _slotViewsContainer;
        private RectTransform _slotViewsContainerRect;
        private ScrollRect _scrollRect;
        private RectTransform _dockHostRect;
        private RectTransform _dockParentRect;
        private RectTransform _contentRect;
        private bool _canUseSiblingHost;

        private RectMask2D _viewportMask;
        private bool _addedViewportMask;
        private Vector4 _origMaskPadding;
        private Vector2Int _origMaskSoftness;
        private bool _maskActiveForDock;

        private SlotView _securedSlotView;
        private RectTransform _securedRect;
        private bool _savedSlotAnchors;
        private Vector2 _origAnchorMin;
        private Vector2 _origAnchorMax;
        private Vector2 _origPivot;
        private Vector2 _origSizeDelta;

        private GameObject _placeholderGo;
        private RectTransform _placeholderRect;
        private LayoutElement _placeholderLayout;

        private GameObject _dockContainerGo;
        private RectTransform _dockContainerRect;
        private RectTransform _slotHolderRect;
        private VerticalLayoutGroup _slotHolderLayout;
        private Image _backdropImage;
        private RectTransform _backdropRect;

        private GameObject _pinButtonGo;
        private RectTransform _pinButtonRect;
        private Image _pinBgImage;
        private Image _pinIconImage;
        private bool _pinHovered;

        private bool _isInitialized;
        private bool _isDocked;
        private bool _dirty;
        private float _lastContentHeight = -1f;
        private float _lastViewportHeight = -1f;
        private float _lastViewportWidth = -1f;
        private float _lastContentPosY = float.NaN;
        private float _lastSecuredHeight = -1f;
        private int _initialEvaluateFrames;

        internal void Initialize(ContainersPanel panel)
        {
            if (panel == null)
                return;

            CleanupObjects();

            _panel = panel;
            _itemsPanel = panel.GetComponentInParent<ItemsPanel>();

            if (SlotViewsField == null || SlotViewsContainerField == null)
            {
                Plugin.LogError("Could not resolve ContainersPanel private fields.");
                return;
            }

            Dictionary<EquipmentSlot, SlotView> slotViews =
                SlotViewsField.GetValue(panel) as Dictionary<EquipmentSlot, SlotView>;
            _slotViewsContainer = SlotViewsContainerField.GetValue(panel) as Transform;

            if (slotViews == null || _slotViewsContainer == null)
                return;

            if (!slotViews.TryGetValue(EquipmentSlot.SecuredContainer, out _securedSlotView) || _securedSlotView == null)
                return;

            _slotViewsContainerRect = _slotViewsContainer as RectTransform;
            _securedRect = _securedSlotView.transform as RectTransform;
            if (_slotViewsContainerRect == null || _securedRect == null)
                return;

            _scrollRect = _slotViewsContainer.GetComponentInParent<ScrollRect>();
            if (_scrollRect == null)
                return;

            _dockHostRect = _scrollRect.viewport != null
                ? _scrollRect.viewport
                : _scrollRect.GetComponent<RectTransform>();
            _contentRect = _scrollRect.content != null
                ? _scrollRect.content
                : _slotViewsContainerRect;

            if (_dockHostRect == null || _contentRect == null)
                return;

            RectTransform scrollRectTransform = _scrollRect.transform as RectTransform;
            _canUseSiblingHost = _scrollRect.viewport != null &&
                                 scrollRectTransform != null &&
                                 _scrollRect.viewport != scrollRectTransform;
            _dockParentRect = _canUseSiblingHost ? scrollRectTransform : _dockHostRect;

            if (_canUseSiblingHost)
            {
                _viewportMask = _dockHostRect.GetComponent<RectMask2D>();
                if (_viewportMask != null)
                {
                    _origMaskPadding = _viewportMask.padding;
                    _origMaskSoftness = _viewportMask.softness;
                }
            }

            _origAnchorMin = _securedRect.anchorMin;
            _origAnchorMax = _securedRect.anchorMax;
            _origPivot = _securedRect.pivot;
            _origSizeDelta = _securedRect.sizeDelta;
            _savedSlotAnchors = true;

            CreatePlaceholder();
            CreateDockContainer();
            CreatePinButton();

            _scrollRect.onValueChanged.AddListener(OnScrollValueChanged);

            _isInitialized = true;
            _isDocked = false;
            _dirty = true;
            _initialEvaluateFrames = 3;

            ApplyVisualSettings();
            UpdatePinButtonVisual();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRect);
            Evaluate();
            UpdatePinButtonPositionFromCurrentTarget();
        }

        internal void PrepareForPanelClose()
        {
            CleanupObjects();
        }

        internal void ApplySettingsLive()
        {
            if (!_isInitialized)
                return;

            ApplyVisualSettings();
            UpdatePinButtonVisual();
            UpdatePinButtonPositionFromCurrentTarget();

            if (!Plugin.Enabled.Value)
            {
                SetDocked(false);
                return;
            }

            _dirty = true;
            Evaluate();
        }

        internal void SetPinHovered(bool hovered)
        {
            _pinHovered = hovered;
            UpdatePinButtonVisual();
        }

        private void OnEnable()
        {
            if (!_isInitialized)
                return;

            _dirty = true;
            _initialEvaluateFrames = 2;
        }

        private void OnDisable()
        {
            if (!_isInitialized)
                return;

            SetDocked(false);
            if (_dockContainerGo != null)
                _dockContainerGo.SetActive(false);
        }

        private void OnDestroy()
        {
            CleanupObjects();
        }

        private void OnScrollValueChanged(Vector2 _)
        {
            _dirty = true;
        }

        private void LateUpdate()
        {
            if (!_isInitialized)
                return;

            if (_securedSlotView == null || _securedRect == null || _dockHostRect == null || _contentRect == null)
            {
                CleanupObjects();
                return;
            }

            if (!IsGearTabActive())
            {
                if (_isDocked)
                    SetDocked(false);
                return;
            }

            float contentHeight = _contentRect.rect.height;
            float viewportHeight = _dockHostRect.rect.height;
            float viewportWidth = _dockHostRect.rect.width;
            float contentPosY = _contentRect.anchoredPosition.y;
            float securedHeight = GetCurrentSecuredHeight();

            bool metricsChanged =
                !Mathf.Approximately(contentHeight, _lastContentHeight) ||
                !Mathf.Approximately(viewportHeight, _lastViewportHeight) ||
                !Mathf.Approximately(viewportWidth, _lastViewportWidth) ||
                !Mathf.Approximately(contentPosY, _lastContentPosY) ||
                !Mathf.Approximately(securedHeight, _lastSecuredHeight);

            if (!Plugin.Enabled.Value)
            {
                if (_isDocked)
                    SetDocked(false);

                if (metricsChanged || _dirty || _initialEvaluateFrames > 0)
                {
                    if (_initialEvaluateFrames > 0)
                        _initialEvaluateFrames--;
                    _dirty = false;
                    _lastContentHeight = contentHeight;
                    _lastViewportHeight = viewportHeight;
                    _lastViewportWidth = viewportWidth;
                    _lastContentPosY = contentPosY;
                    _lastSecuredHeight = securedHeight;
                    UpdatePinButtonPositionFromCurrentTarget();
                }
                return;
            }

            if (metricsChanged || _dirty || _initialEvaluateFrames > 0)
            {
                if (_initialEvaluateFrames > 0)
                    _initialEvaluateFrames--;

                _dirty = false;
                _lastContentHeight = contentHeight;
                _lastViewportHeight = viewportHeight;
                _lastViewportWidth = viewportWidth;
                _lastContentPosY = contentPosY;
                _lastSecuredHeight = securedHeight;

                Evaluate();
            }
        }

        private bool IsGearTabActive()
        {
            if (_panel == null || !_panel.gameObject.activeInHierarchy)
                return false;

            if (_itemsPanel != null && ItemsPanelCurrentTabField != null)
            {
                object tabObj = ItemsPanelCurrentTabField.GetValue(_itemsPanel);
                if (tabObj is ItemsPanel.EItemsTab && (ItemsPanel.EItemsTab)tabObj != ItemsPanel.EItemsTab.Gear)
                    return false;
            }

            return true;
        }

        private void CreatePlaceholder()
        {
            _placeholderGo = new GameObject("PinnedSecureContainer_Placeholder", typeof(RectTransform), typeof(LayoutElement));
            _placeholderRect = _placeholderGo.GetComponent<RectTransform>();
            _placeholderLayout = _placeholderGo.GetComponent<LayoutElement>();

            _placeholderGo.transform.SetParent(_slotViewsContainer, false);
            int slotIndex = _securedSlotView.transform.GetSiblingIndex();
            _placeholderGo.transform.SetSiblingIndex(slotIndex + 1);

            _placeholderLayout.minWidth = 0f;
            _placeholderLayout.flexibleWidth = 1f;
            _placeholderLayout.flexibleHeight = 0f;
            _placeholderLayout.ignoreLayout = false;

            _placeholderGo.SetActive(false);
        }

        private void CreateDockContainer()
        {
            _dockContainerGo = new GameObject("PinnedSecureContainer_Dock", typeof(RectTransform));
            _dockContainerRect = _dockContainerGo.GetComponent<RectTransform>();
            _dockContainerGo.transform.SetParent(_dockParentRect, false);
            PositionDockSibling();

            _dockContainerRect.anchorMin = Vector2.zero;
            _dockContainerRect.anchorMax = Vector2.zero;
            _dockContainerRect.pivot = Vector2.zero;

            GameObject backdropGo = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            backdropGo.transform.SetParent(_dockContainerGo.transform, false);
            _backdropRect = backdropGo.GetComponent<RectTransform>();
            _backdropRect.anchorMin = Vector2.zero;
            _backdropRect.anchorMax = Vector2.one;
            _backdropRect.offsetMin = Vector2.zero;
            _backdropRect.offsetMax = Vector2.zero;

            _backdropImage = backdropGo.GetComponent<Image>();
            _backdropImage.raycastTarget = true;

            GameObject slotHolderGo = new GameObject("SlotHolder", typeof(RectTransform));
            slotHolderGo.transform.SetParent(_dockContainerGo.transform, false);
            _slotHolderRect = slotHolderGo.GetComponent<RectTransform>();
            _slotHolderRect.anchorMin = Vector2.zero;
            _slotHolderRect.anchorMax = Vector2.zero;
            _slotHolderRect.pivot = Vector2.zero;

            _slotHolderLayout = slotHolderGo.AddComponent<VerticalLayoutGroup>();
            HorizontalOrVerticalLayoutGroup srcLayout = _slotViewsContainer.GetComponent<HorizontalOrVerticalLayoutGroup>();
            if (srcLayout != null)
            {
                _slotHolderLayout.childControlWidth = srcLayout.childControlWidth;
                _slotHolderLayout.childControlHeight = srcLayout.childControlHeight;
                _slotHolderLayout.childForceExpandWidth = srcLayout.childForceExpandWidth;
                _slotHolderLayout.childForceExpandHeight = srcLayout.childForceExpandHeight;
            }
            else
            {
                _slotHolderLayout.childControlWidth = true;
                _slotHolderLayout.childControlHeight = true;
                _slotHolderLayout.childForceExpandWidth = true;
                _slotHolderLayout.childForceExpandHeight = false;
            }
            _slotHolderLayout.padding = new RectOffset(0, 0, 0, 0);
            _slotHolderLayout.spacing = 0f;
            _slotHolderLayout.childAlignment = TextAnchor.LowerCenter;

            _dockContainerGo.SetActive(false);
        }

        private void CreatePinButton()
        {
            _pinButtonGo = new GameObject(
                "PinnedSecureContainer_PinButton",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement),
                typeof(PinButtonPointerHandler));

            _pinButtonGo.transform.SetParent(_securedRect, false);
            _pinButtonGo.transform.SetAsLastSibling();

            _pinButtonRect = _pinButtonGo.GetComponent<RectTransform>();
            _pinButtonRect.anchorMin = new Vector2(0f, 1f);
            _pinButtonRect.anchorMax = new Vector2(0f, 1f);
            _pinButtonRect.pivot = new Vector2(1f, 1f);
            _pinButtonRect.sizeDelta = new Vector2(PinButtonSizePx, PinButtonSizePx);

            LayoutElement layoutElem = _pinButtonGo.GetComponent<LayoutElement>();
            layoutElem.ignoreLayout = true;

            _pinBgImage = _pinButtonGo.GetComponent<Image>();
            _pinBgImage.sprite = PinnedAssets.GetPinBackgroundSprite();
            _pinBgImage.type = Image.Type.Sliced;
            _pinBgImage.raycastTarget = true;

            Button btn = _pinButtonGo.GetComponent<Button>();
            btn.targetGraphic = _pinBgImage;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(OnPinButtonClicked);

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(_pinButtonGo.transform, false);
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(15f, 15f);

            _pinIconImage = iconGo.GetComponent<Image>();
            _pinIconImage.sprite = PinnedAssets.GetPinIconSprite();
            _pinIconImage.raycastTarget = false;

            PinButtonPointerHandler hover = _pinButtonGo.GetComponent<PinButtonPointerHandler>();
            hover.Owner = this;
        }

        private void OnPinButtonClicked()
        {
            if (Plugin.Enabled == null)
                return;

            Plugin.Enabled.Value = !Plugin.Enabled.Value;
            UpdatePinButtonVisual();
        }

        private void UpdatePinButtonVisual()
        {
            if (_pinBgImage == null || _pinIconImage == null)
                return;

            bool pinned = Plugin.Enabled != null && Plugin.Enabled.Value;
            if (pinned)
            {
                _pinBgImage.color = _pinHovered ? PinBgPinnedHoverColor : PinBgPinnedColor;
                _pinIconImage.color = PinIconPinnedColor;
                _pinIconImage.rectTransform.localEulerAngles = Vector3.zero;
            }
            else
            {
                _pinBgImage.color = _pinHovered ? PinBgUnpinnedHoverColor : PinBgUnpinnedColor;
                _pinIconImage.color = _pinHovered ? PinIconPinnedColor : PinIconUnpinnedColor;
                _pinIconImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, -45f);
            }
        }

        private void PositionDockSibling()
        {
            if (_dockContainerGo == null || _dockParentRect == null)
                return;

            if (_canUseSiblingHost)
            {
                int targetSibling = _dockHostRect.GetSiblingIndex() + 1;
                if (_dockContainerGo.transform.GetSiblingIndex() != targetSibling)
                    _dockContainerGo.transform.SetSiblingIndex(targetSibling);
            }
            else
            {
                if (_dockContainerGo.transform.GetSiblingIndex() != _dockParentRect.childCount - 1)
                    _dockContainerGo.transform.SetAsLastSibling();
            }
        }

        private void ApplyVisualSettings()
        {
            bool showBackdrop = Plugin.ShowBackdrop == null || Plugin.ShowBackdrop.Value;
            bool useFrosted = IsFrostedStyle();
            float defaultTop = useFrosted ? Plugin.DefaultFrostedTopExtension : Plugin.DefaultSolidTopExtension;
            float topExtension = Plugin.BackdropTopPadding != null ? Plugin.BackdropTopPadding.Value : defaultTop;

            if (_backdropImage != null && _backdropRect != null)
            {
                _backdropImage.gameObject.SetActive(showBackdrop);
                if (showBackdrop)
                {
                    if (useFrosted)
                    {
                        _backdropImage.sprite = PinnedAssets.GetFrostedBackdropSprite();
                        _backdropImage.type = Image.Type.Sliced;

                        Color c = FrostedBackdropColor;
                        c.a = _canUseSiblingHost
                            ? Mathf.Clamp01(Plugin.BackgroundOpacity.Value)
                            : Mathf.Max(0.94f, Mathf.Clamp01(Plugin.BackgroundOpacity.Value));
                        _backdropImage.color = c;
                    }
                    else
                    {
                        _backdropImage.sprite = null;
                        _backdropImage.type = Image.Type.Simple;
                        _backdropImage.color = SolidBackdropColor;
                    }

                    _backdropRect.offsetMin = Vector2.zero;
                    _backdropRect.offsetMax = new Vector2(0f, topExtension);
                }
            }

            UpdateViewportMaskForDockState();
        }

        private bool IsFrostedStyle()
        {
            return Plugin.Style == null || Plugin.Style.Value == BackdropStyle.Frosted;
        }

        private float GetCurrentSecuredHeight()
        {
            if (_securedRect == null)
                return 0f;

            float height = _securedRect.rect.height;
            if (_slotHolderLayout != null && _slotHolderLayout.childControlHeight)
            {
                float preferred = LayoutUtility.GetPreferredHeight(_securedRect);
                if (preferred > 1f)
                    height = preferred;
            }
            else if (height <= 1f)
            {
                float preferred = LayoutUtility.GetPreferredHeight(_securedRect);
                if (preferred > 1f)
                    height = preferred;
            }

            return height;
        }

        private void Evaluate()
        {
            if (!_isInitialized || !Plugin.Enabled.Value || !IsGearTabActive())
                return;

            float viewportHeight = _dockHostRect.rect.height;
            if (viewportHeight <= 10f)
                return;

            if (_isDocked && _placeholderLayout != null)
            {
                float currentHeight = GetCurrentSecuredHeight();
                if (currentHeight > 1f && !Mathf.Approximately(_placeholderLayout.minHeight, currentHeight))
                {
                    _placeholderLayout.minHeight = currentHeight;
                    _placeholderLayout.preferredHeight = currentHeight;
                    LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRect);
                }
            }

            RectTransform targetRect = _isDocked ? _placeholderRect : _securedRect;
            if (targetRect == null || !targetRect.gameObject.activeInHierarchy)
                return;

            targetRect.GetWorldCorners(_targetCorners);
            Vector3 localBottomLeft = _dockHostRect.InverseTransformPoint(_targetCorners[0]);
            Vector3 localTopRight = _dockHostRect.InverseTransformPoint(_targetCorners[2]);

            float targetLeft = localBottomLeft.x;
            float targetWidth = localTopRight.x - localBottomLeft.x;
            float targetBottom = localBottomLeft.y;
            float targetHeight = localTopRight.y - localBottomLeft.y;

            if (targetHeight <= 1f || targetWidth <= 1f)
                return;

            UpdatePinButtonPosition(targetLeft);

            if (targetHeight >= viewportHeight - 4f)
            {
                if (_isDocked)
                    SetDocked(false);
                return;
            }

            float dockLineY = _dockHostRect.rect.yMin + Plugin.BottomOffset.Value;

            bool shouldDock;
            if (_isDocked)
            {
                shouldDock = targetBottom < dockLineY - UndockThresholdPx;
            }
            else
            {
                shouldDock = targetBottom < dockLineY - DockThresholdPx;
            }

            if (shouldDock != _isDocked)
            {
                SetDocked(shouldDock);
            }

            if (_isDocked)
            {
                float securedHeight = GetCurrentSecuredHeight();
                UpdateDockGeometry(targetLeft, targetWidth, securedHeight);
                UpdateViewportMaskForDockState(securedHeight);
            }
        }

        private void UpdatePinButtonPositionFromCurrentTarget()
        {
            if (_securedRect == null || _dockHostRect == null || _pinButtonRect == null)
                return;

            RectTransform targetRect = _isDocked ? _placeholderRect : _securedRect;
            if (targetRect == null || !targetRect.gameObject.activeInHierarchy)
                return;

            targetRect.GetWorldCorners(_targetCorners);
            Vector3 localBottomLeft = _dockHostRect.InverseTransformPoint(_targetCorners[0]);
            UpdatePinButtonPosition(localBottomLeft.x);
        }

        private void UpdatePinButtonPosition(float targetLeftInHost)
        {
            if (_pinButtonRect == null || _dockHostRect == null)
                return;

            float scale = Plugin.PinButtonScale != null ? Mathf.Clamp(Plugin.PinButtonScale.Value, 0.5f, 2.0f) : 1.0f;
            float offsetX = Plugin.PinButtonOffsetX != null ? Plugin.PinButtonOffsetX.Value : 0.0f;
            float offsetY = Plugin.PinButtonOffsetY != null ? Plugin.PinButtonOffsetY.Value : 20.0f;

            _pinButtonRect.localScale = new Vector3(scale, scale, 1f);
            float distToHostRight = _dockHostRect.rect.xMax - targetLeftInHost;
            _pinButtonRect.anchoredPosition = new Vector2(
                (distToHostRight - PinButtonRightMarginPx) + offsetX,
                -PinButtonTopMarginPx + offsetY);

            if (_pinButtonGo.transform.GetSiblingIndex() != _securedRect.childCount - 1)
                _pinButtonGo.transform.SetAsLastSibling();
        }

        private void SetDocked(bool dock)
        {
            if (dock == _isDocked)
                return;

            if (dock)
            {
                float height = GetCurrentSecuredHeight();
                if (height <= 1f)
                    return;

                _placeholderLayout.minHeight = height;
                _placeholderLayout.preferredHeight = height;
                _placeholderLayout.flexibleHeight = 0f;

                int slotIndex = _securedSlotView.transform.GetSiblingIndex();
                _placeholderGo.SetActive(true);
                _placeholderGo.transform.SetSiblingIndex(slotIndex + 1);

                _dockContainerGo.SetActive(true);
                PositionDockSibling();

                _securedSlotView.transform.SetParent(_slotHolderRect, false);
                _isDocked = true;

                LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRect);
                _placeholderRect.GetWorldCorners(_targetCorners);
                Vector3 localBottomLeft = _dockHostRect.InverseTransformPoint(_targetCorners[0]);
                Vector3 localTopRight = _dockHostRect.InverseTransformPoint(_targetCorners[2]);

                UpdateDockGeometry(localBottomLeft.x, localTopRight.x - localBottomLeft.x, height);
                UpdatePinButtonPosition(localBottomLeft.x);
                UpdateViewportMaskForDockState(height);
            }
            else
            {
                if (_securedSlotView != null && _slotViewsContainer != null)
                {
                    int targetIndex = _placeholderGo != null
                        ? _placeholderGo.transform.GetSiblingIndex()
                        : _slotViewsContainer.childCount;

                    _securedSlotView.transform.SetParent(_slotViewsContainer, false);
                    _securedSlotView.transform.SetSiblingIndex(targetIndex);

                    if (_savedSlotAnchors && _securedRect != null)
                    {
                        _securedRect.anchorMin = _origAnchorMin;
                        _securedRect.anchorMax = _origAnchorMax;
                        _securedRect.pivot = _origPivot;
                        if (_slotHolderLayout == null || !_slotHolderLayout.childControlHeight)
                            _securedRect.sizeDelta = _origSizeDelta;
                    }
                }

                if (_placeholderGo != null)
                    _placeholderGo.SetActive(false);

                if (_dockContainerGo != null)
                    _dockContainerGo.SetActive(false);

                _isDocked = false;
                UpdateViewportMaskForDockState(0f);

                if (_contentRect != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRect);
            }
        }

        private void UpdateDockGeometry(float slotLeftInHost, float slotWidth, float height)
        {
            if (_dockContainerRect == null || _dockHostRect == null || _dockParentRect == null || _slotHolderRect == null)
                return;

            _dockHostRect.GetWorldCorners(_hostCorners);
            Vector3 hostBL = _dockParentRect.InverseTransformPoint(_hostCorners[0]);
            Vector3 hostTR = _dockParentRect.InverseTransformPoint(_hostCorners[2]);

            float hostLeft = hostBL.x;
            float hostBottom = hostBL.y;
            float hostWidth = hostTR.x - hostBL.x;

            float x = hostLeft - _dockParentRect.rect.xMin;
            float y = (hostBottom + Plugin.BottomOffset.Value) - _dockParentRect.rect.yMin;

            Vector2 dockSize = new Vector2(hostWidth, height);
            bool dockSizeChanged = _dockContainerRect.sizeDelta != dockSize;
            _dockContainerRect.anchoredPosition = new Vector2(x, y);
            if (dockSizeChanged)
                _dockContainerRect.sizeDelta = dockSize;

            float slotOffsetX = slotLeftInHost - _dockHostRect.rect.xMin;
            Vector2 slotSize = new Vector2(slotWidth, height);
            bool slotSizeChanged = _slotHolderRect.sizeDelta != slotSize;
            _slotHolderRect.anchoredPosition = new Vector2(slotOffsetX, 0f);
            if (slotSizeChanged)
                _slotHolderRect.sizeDelta = slotSize;

            if (dockSizeChanged || slotSizeChanged)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_slotHolderRect);

            PositionDockSibling();
        }

        private void UpdateViewportMaskForDockState(float securedHeight = -1f)
        {
            if (!_canUseSiblingHost || _dockHostRect == null)
                return;

            bool showBackdrop = Plugin.ShowBackdrop == null || Plugin.ShowBackdrop.Value;
            bool wantMaskFade = _isDocked && showBackdrop && IsFrostedStyle();
            if (wantMaskFade)
            {
                if (_viewportMask == null)
                {
                    _viewportMask = _dockHostRect.gameObject.AddComponent<RectMask2D>();
                    _addedViewportMask = true;
                    _origMaskPadding = Vector4.zero;
                    _origMaskSoftness = Vector2Int.zero;
                }

                float height = securedHeight > 0f ? securedHeight : GetCurrentSecuredHeight();
                if (height <= 1f)
                    return;

                float topExtension = Plugin.BackdropTopPadding != null
                    ? Plugin.BackdropTopPadding.Value
                    : Plugin.DefaultFrostedTopExtension;
                float clipBottom = Mathf.Max(0f, height + Plugin.BottomOffset.Value + topExtension);
                _viewportMask.padding = new Vector4(
                    _origMaskPadding.x,
                    _origMaskPadding.y + clipBottom,
                    _origMaskPadding.z,
                    _origMaskPadding.w);
                _viewportMask.softness = new Vector2Int(
                    _origMaskSoftness.x,
                    Mathf.Max(_origMaskSoftness.y, ViewportMaskSoftnessY));
                _maskActiveForDock = true;
            }
            else if (_maskActiveForDock)
            {
                RestoreViewportMask();
            }
        }

        private void RestoreViewportMask()
        {
            if (_viewportMask != null)
            {
                _viewportMask.padding = _origMaskPadding;
                _viewportMask.softness = _origMaskSoftness;
            }
            _maskActiveForDock = false;
        }

        private void CleanupObjects()
        {
            if (_scrollRect != null)
                _scrollRect.onValueChanged.RemoveListener(OnScrollValueChanged);

            RestoreViewportMask();
            if (_addedViewportMask && _viewportMask != null)
            {
                Destroy(_viewportMask);
                _viewportMask = null;
                _addedViewportMask = false;
            }

            if (_isDocked && _securedSlotView != null && _slotViewsContainer != null)
            {
                int targetIndex = _placeholderGo != null
                    ? _placeholderGo.transform.GetSiblingIndex()
                    : _slotViewsContainer.childCount;
                _securedSlotView.transform.SetParent(_slotViewsContainer, false);
                _securedSlotView.transform.SetSiblingIndex(targetIndex);
            }

            if (_pinButtonGo != null)
            {
                Destroy(_pinButtonGo);
                _pinButtonGo = null;
                _pinButtonRect = null;
                _pinBgImage = null;
                _pinIconImage = null;
                _pinHovered = false;
            }

            if (_placeholderGo != null)
            {
                Destroy(_placeholderGo);
                _placeholderGo = null;
                _placeholderRect = null;
                _placeholderLayout = null;
            }

            if (_dockContainerGo != null)
            {
                Destroy(_dockContainerGo);
                _dockContainerGo = null;
                _dockContainerRect = null;
                _slotHolderRect = null;
                _slotHolderLayout = null;
                _backdropImage = null;
                _backdropRect = null;
            }

            _isInitialized = false;
            _isDocked = false;
            _dirty = false;
            _savedSlotAnchors = false;
            _canUseSiblingHost = false;
            _viewportMask = null;
            _securedSlotView = null;
            _securedRect = null;
            _scrollRect = null;
            _dockHostRect = null;
            _dockParentRect = null;
            _contentRect = null;
            _slotViewsContainer = null;
            _slotViewsContainerRect = null;
            _itemsPanel = null;
            _panel = null;
            _lastContentHeight = -1f;
            _lastViewportHeight = -1f;
            _lastViewportWidth = -1f;
            _lastContentPosY = float.NaN;
            _lastSecuredHeight = -1f;
        }

        private sealed class PinButtonPointerHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            internal PinnedContainerController Owner;

            public void OnPointerEnter(PointerEventData eventData)
            {
                if (Owner != null)
                    Owner.SetPinHovered(true);
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                if (Owner != null)
                    Owner.SetPinHovered(false);
            }
        }
    }
}
