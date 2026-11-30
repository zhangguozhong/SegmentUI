using UnityEngine;
using UnityEngine.UI;

namespace SegmentUI.Samples
{
    /// <summary>示例入口：组织页面、按钮、方向与压力演示，不属于核心业务 API。</summary>
    public sealed class SegmentDemo : MonoBehaviour
    {
        public const int CurrentSchema = 12;
        public int Schema = CurrentSchema;
        public SegmentView View;
        public SegmentDemoPage PageA, PageB, PageNative;
        public SegmentNestedDemoPage PageNested;
        public SegmentItemView BadgeItem;
        public Sprite ItemIcon;
        public SegmentIndicator Underline, Background, Outline;
        public Text Diagnostics;
        public Button Stress, Cancel, Reset, Style, DirectionButton, LiveUpdateButton;
        public Button SizeButton, AutoSizeButton;
        [Tooltip("自定义容器尺寸（屏幕像素），运行时可在 Inspector 修改。")]
        public Vector2Int CustomPixels = new Vector2Int(640, 800);
        int sizeMode;
        bool autoSize;
        float nextResize;
        Vector2 lastCustomFraction;
        bool initialized, alternate;
        float nextStress, nextLiveUpdate;
        /// <summary>持续更新开关，默认关闭；计时器不依赖分页是否处于拖拽或动画状态。</summary>
        public bool LiveUpdatesEnabled { get; private set; }
        public int LiveUpdateCount { get; private set; }
        int stressRemaining;
        /// <summary>通过固定 PageId 配置演示数据与操作入口；初始化失败后可补齐引用再调用。</summary>
        public void Initialize()
        {
            if (initialized) return;
            Canvas.ForceUpdateCanvases();
            View.SetPages(new[] {
                new SegmentPageDescriptor { Id = "dispatch", Item = new SegmentItemData { Title = "Dispatch", Icon = ItemIcon }, Source = PageSource.FromPrefab(PageA) },
                new SegmentPageDescriptor { Id = "activity", Item = new SegmentItemData { Title = "Activity", Icon = ItemIcon, BadgeCount = 8 }, ItemTemplate = BadgeItem, Source = PageSource.FromPrefab(PageB) },
                new SegmentPageDescriptor { Id = "nested", Item = new SegmentItemData { Title = "Nested" }, Source = PageSource.FromPrefab(PageNested) },
                new SegmentPageDescriptor { Id = "native", Item = new SegmentItemData { Title = "Native", Icon = ItemIcon }, Source = PageSource.FromPrefab(PageNative) }
            }, "dispatch");
            View.SetIndicators(new[] { Underline });
            Stress.onClick.AddListener(StartStress);
            Cancel.onClick.AddListener(CancelInput);
            Reset.onClick.AddListener(ResetLists);
            Style.onClick.AddListener(ToggleStyle);
            DirectionButton.onClick.AddListener(ToggleDirection);
            LiveUpdateButton.onClick.AddListener(ToggleLiveUpdates);
            if (SizeButton) SizeButton.onClick.AddListener(NextSize);
            if (AutoSizeButton) AutoSizeButton.onClick.AddListener(ToggleAutoSize);
            View.DirectionChanged += ApplyDemoDirection;
            ApplyDemoDirection(View.IsRightToLeft);
            UpdateDiagnostics();
            initialized = true;
        }
        public void ToggleDirection() => View.SetDirection(View.IsRightToLeft ? SegmentLayoutDirection.LeftToRight : SegmentLayoutDirection.RightToLeft);
        void ApplyDemoDirection(bool rtl)
        {
            DirectionButton.GetComponentInChildren<Text>().text = rtl ? "DIR: RTL" : "DIR: LTR";
        }
        void OnDestroy() { if (View != null) View.DirectionChanged -= ApplyDemoDirection; }
        void Start() { Initialize(); }
        public void StartStress() { stressRemaining = 30; nextStress = 0; }
        public void CancelInput() { stressRemaining = 0; View.CancelInteraction(SegmentCancelReason.PointerCancelled); }
        /// <summary>重置已创建页面中的列表，包括已经懒加载的嵌套子页。</summary>
        public void ResetLists()
        {
            CancelInput();
            foreach (var page in View.GetComponentsInChildren<SegmentDemoPage>(true)) page.ResetList();
        }
        /// <summary>切换单一下划线与背景/描边组合，演示多个指示器同时工作。</summary>
        public void ToggleStyle()
        {
            alternate = !alternate;
            // 示例 BadgeItem 的文字左右预留共 136；扣除图标与间距后仍需至少 100，避免动态标题换行。
            View.Bar.ItemPadding = alternate ? 100 : 32;
            View.Bar.LayoutMode = alternate ? SegmentBarLayout.ContentWidth : SegmentBarLayout.Equal;
            View.SetIndicators(alternate ? new[] { Background, Outline } : new[] { Underline });
            Style.GetComponentInChildren<Text>().text = alternate ? "STYLE: PILL" : "STYLE: LINE";
        }
        /// <summary>开启后每 0.1 秒原地更新 Activity 及已创建的 Nested 子标题；关闭只停计时器，不恢复旧数据或取消交互。</summary>
        public void ToggleLiveUpdates()
        {
            LiveUpdatesEnabled = !LiveUpdatesEnabled;
            LiveUpdateButton.GetComponentInChildren<Text>().text = LiveUpdatesEnabled ? "LIVE: ON" : "LIVE: OFF";
            if (LiveUpdatesEnabled) UpdateLiveItem();
        }
        /// <summary>演示调用 UpdateItem：保留图标，角标循环包含零以便检查隐藏；不提交 SetPages。</summary>
        public void UpdateLiveItem()
        {
            if (!LiveUpdatesEnabled) return;
            LiveUpdateCount++;
            View.UpdateItem("activity", new SegmentItemData {
                Title = "Activity " + (LiveUpdateCount % 100), Icon = ItemIcon, BadgeCount = LiveUpdateCount % 10
            });
            // 只查询已创建的父页；开启 LIVE 不能提前创建 Nested 或内部未访问的子页。
            if (View.GetPage("nested") is SegmentNestedDemoPage nested) nested.UpdateLiveItems();
            nextLiveUpdate = Time.unscaledTime + .1f;
        }
        // 锚点相对 Middle 居中，控件始终留在独立的 Footer 区。
        public void NextSize()
        {
            sizeMode = (sizeMode + 1) % 3;
            ApplySize();
        }
        void ToggleAutoSize()
        {
            autoSize = !autoSize;
            nextResize = Time.unscaledTime + 1;
            AutoSizeButton.GetComponentInChildren<Text>().text = autoSize ? "AUTO ON" : "AUTO OFF";
        }
        void ApplySize()
        {
            var rect = (RectTransform)View.transform;
            var area = ((RectTransform)rect.parent).rect.size;
            var fraction = Vector2.one;
            string label = "OPEN";
            if (sizeMode == 1) { fraction.x = .55f; label = "FOLDED"; }
            if (sizeMode == 2)
            {
                float scale = GetComponent<Canvas>().scaleFactor;
                fraction = new Vector2(Mathf.Clamp01(Mathf.Max(1,CustomPixels.x) / Mathf.Max(1,area.x * scale)),
                    Mathf.Clamp01(Mathf.Max(1,CustomPixels.y) / Mathf.Max(1,area.y * scale)));
                label = "CUSTOM";
            }
            if (sizeMode == 2 && lastCustomFraction == fraction) return;
            lastCustomFraction = sizeMode == 2 ? fraction : Vector2.zero;
            rect.anchorMin = (Vector2.one - fraction) * .5f;
            rect.anchorMax = Vector2.one - rect.anchorMin;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            SizeButton.GetComponentInChildren<Text>().text = label;
            View.RefreshLayout();
        }
        void Update()
        {
            if (!initialized) return;
            if (autoSize && Time.unscaledTime >= nextResize)
            {
                NextSize();
                nextResize = Time.unscaledTime + 1;
            }
            else if (sizeMode == 2) ApplySize();
            if (stressRemaining > 0 && Time.unscaledTime >= nextStress)
            {
                View.Select(View.EnabledPageIds[stressRemaining % View.EnabledPageIds.Count]);
                stressRemaining--; nextStress = Time.unscaledTime + .055f;
            }
            if (LiveUpdatesEnabled && Time.unscaledTime >= nextLiveUpdate) UpdateLiveItem();
            UpdateDiagnostics();
        }
        public void UpdateDiagnostics()
        {
            int resets = 0;
            foreach (var page in View.GetComponentsInChildren<SegmentDemoPage>(true)) resets += page.ResetCount;
            Diagnostics.text = "CURRENT " + (View.CurrentPageId ?? "--") + "   TARGET " + (View.TargetPageId ?? "--") + "\n" + View.Phase + " / RESETS " + resets + " / STRESS " + stressRemaining + " / UPDATES " + LiveUpdateCount;
            if (View.CurrentPageId == "nested" && View.GetPage("nested") is SegmentNestedDemoPage nested)
                Diagnostics.text += "\nCHILD " + nested.ChildView.CurrentPageId + "  /  " + nested.ChildView.Phase + " / UPDATES " + nested.LiveUpdateCount;
        }
    }
}
