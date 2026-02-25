using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public interface IStickyHeaderSource
{
    RectTransform HeaderRect { get; }
    Text HeaderTitle { get; }
    Text HeaderState { get; }
    Button HeaderButton { get; }
}

public sealed class StickyHeaderController : MonoBehaviour
{
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private RectTransform stickyRoot;
    [SerializeField] private Text stickyTitle;
    [SerializeField] private Text stickyState;
    [SerializeField] private Button stickyButton;
    [SerializeField] private RectTransform spacerRect;
    [SerializeField] private LayoutElement spacerLayout;
    [SerializeField] private float updateInterval = 0.1f;

    private readonly List<StickySource> _sources = new List<StickySource>();
    private StickySource _current;
    private float _timer;
    private float _lastSpacerHeight = -1f;

    private struct StickySource
    {
        public IStickyHeaderSource Source;
        public RectTransform Header;
        public Text Title;
        public Text State;
        public Button Button;
        public CanvasGroup Group;
        public LayoutElement Layout;
        public float PreferredHeight;
        public float MinHeight;
    }

    public void Initialize(ScrollRect scrollRect, RectTransform root, Text title, Text state, Button button)
    {
        this.scrollRect = scrollRect;
        stickyRoot = root;
        stickyTitle = title;
        stickyState = state;
        stickyButton = button;
        WireButton();
        RefreshSources();
        UpdateSticky();
    }

    private void Awake()
    {
        WireButton();
    }

    private void OnEnable()
    {
        ResolveReferences();
        RefreshSources();
        UpdateSticky();
    }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        _timer += Time.unscaledDeltaTime;
        if (_timer < updateInterval)
        {
            return;
        }

        _timer = 0f;
        UpdateSticky();
    }

    public void RefreshSources()
    {
        ResolveReferences();
        _sources.Clear();

        if (scrollRect == null || scrollRect.content == null)
        {
            return;
        }

        var behaviours = scrollRect.content.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (var behaviour in behaviours)
        {
            if (behaviour is IStickyHeaderSource source)
            {
                AddSource(source);
            }
        }
    }

    private void AddSource(IStickyHeaderSource source)
    {
        if (source == null || source.HeaderRect == null)
        {
            return;
        }

        var header = source.HeaderRect;
        var group = header.GetComponent<CanvasGroup>();
        if (Application.isPlaying && group == null)
        {
            group = header.gameObject.AddComponent<CanvasGroup>();
        }

        var layout = header.GetComponent<LayoutElement>();

        _sources.Add(new StickySource
        {
            Source = source,
            Header = header,
            Title = source.HeaderTitle,
            State = source.HeaderState,
            Button = source.HeaderButton,
            Group = group,
            Layout = layout,
            PreferredHeight = layout != null ? layout.preferredHeight : 0f,
            MinHeight = layout != null ? layout.minHeight : 0f
        });
    }

    private void UpdateSticky()
    {
        if (!ResolveReferences())
        {
            return;
        }

        if (_sources.Count == 0)
        {
            stickyRoot.gameObject.SetActive(false);
            UpdateSpacerHeight(0f);
            return;
        }

        var viewport = scrollRect.viewport != null ? scrollRect.viewport : scrollRect.GetComponent<RectTransform>();
        if (viewport == null)
        {
            return;
        }

        var selected = SelectSource(viewport);
        if (selected.Header == null)
        {
            stickyRoot.gameObject.SetActive(false);
            UpdateSpacerHeight(0f);
            return;
        }

        stickyRoot.gameObject.SetActive(true);
        if (stickyTitle != null)
        {
            stickyTitle.text = selected.Title != null ? selected.Title.text : string.Empty;
        }

        if (stickyState != null)
        {
            stickyState.text = selected.State != null ? selected.State.text : string.Empty;
        }

        _current = selected;
        UpdateStickyHeight(selected);
        UpdateHeaderVisibility(viewport, selected);
        UpdateSpacerHeight(stickyRoot.rect.height);
    }

    private StickySource SelectSource(RectTransform viewport)
    {
        var viewportTop = viewport.rect.yMax;
        var bestOffset = float.PositiveInfinity;
        var best = new StickySource();
        var hasBest = false;
        var bestBelowTop = float.NegativeInfinity;
        var bestBelow = new StickySource();
        var hasBelow = false;

        foreach (var source in _sources)
        {
            if (source.Header == null)
            {
                continue;
            }

            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, source.Header);
            var headerTop = bounds.max.y;
            var offset = headerTop - viewportTop;

            if (offset >= -0.01f)
            {
                if (offset < bestOffset)
                {
                    bestOffset = offset;
                    best = source;
                    hasBest = true;
                }
            }
            else if (headerTop > bestBelowTop)
            {
                bestBelowTop = headerTop;
                bestBelow = source;
                hasBelow = true;
            }
        }

        if (hasBest)
        {
            return best;
        }

        if (hasBelow)
        {
            return bestBelow;
        }

        return default;
    }

    private void UpdateHeaderVisibility(RectTransform viewport, StickySource current)
    {
        if (stickyRoot == null)
        {
            return;
        }

        var stickyHeight = stickyRoot.rect.height;
        if (stickyHeight <= 0f)
        {
            stickyHeight = 80f;
        }

        for (var i = 0; i < _sources.Count; i++)
        {
            var source = _sources[i];
            if (source.Group == null)
            {
                continue;
            }

            source.Group.alpha = 1f;
            source.Group.blocksRaycasts = true;
            source.Group.interactable = true;

            if (source.Layout != null)
            {
                source.Layout.preferredHeight = source.PreferredHeight;
                source.Layout.minHeight = source.MinHeight;
            }
        }

        if (current.Group == null || current.Header == null)
        {
            return;
        }

        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, current.Header);
        var headerTop = bounds.max.y;
        var viewportTop = viewport.rect.yMax;
        var shouldHide = headerTop <= viewportTop && headerTop >= viewportTop - stickyHeight;

        if (shouldHide)
        {
            current.Group.alpha = 0f;
            current.Group.blocksRaycasts = false;
            current.Group.interactable = false;
            if (current.Layout != null)
            {
                current.Layout.preferredHeight = 0f;
                current.Layout.minHeight = 0f;
            }
        }
    }

    private void WireButton()
    {
        if (stickyButton == null)
        {
            return;
        }

        stickyButton.onClick.RemoveListener(OnStickyClicked);
        stickyButton.onClick.AddListener(OnStickyClicked);
    }

    private void OnStickyClicked()
    {
        if (_current.Button != null)
        {
            _current.Button.onClick.Invoke();
        }
    }

    private void UpdateStickyHeight(StickySource source)
    {
        if (stickyRoot == null || source.Header == null)
        {
            return;
        }

        var targetHeight = 0f;
        if (source.Layout != null && source.Layout.preferredHeight > 0f)
        {
            targetHeight = source.Layout.preferredHeight;
        }

        if (targetHeight <= 0f)
        {
            targetHeight = source.Header.rect.height;
        }

        if (targetHeight <= 0f)
        {
            targetHeight = stickyRoot.rect.height;
        }

        if (targetHeight <= 0f)
        {
            targetHeight = 80f;
        }

        var size = stickyRoot.sizeDelta;
        if (!Mathf.Approximately(size.y, targetHeight))
        {
            stickyRoot.sizeDelta = new Vector2(size.x, targetHeight);
        }
    }

    private void UpdateSpacerHeight(float height)
    {
        ResolveSpacer();

        if (spacerLayout == null)
        {
            return;
        }

        if (height <= 0f)
        {
            height = 0f;
        }

        if (Mathf.Abs(height - _lastSpacerHeight) < 0.1f)
        {
            return;
        }

        spacerLayout.preferredHeight = height;
        spacerLayout.minHeight = height;
        _lastSpacerHeight = height;
    }

    private bool ResolveReferences()
    {
        if (stickyRoot == null)
        {
            stickyRoot = transform as RectTransform;
        }

        if (scrollRect == null)
        {
            scrollRect = GetComponentInParent<ScrollRect>();
        }

        if (stickyButton == null && stickyRoot != null)
        {
            stickyButton = stickyRoot.GetComponent<Button>();
        }

        if (stickyRoot != null && (stickyTitle == null || stickyState == null))
        {
            var texts = stickyRoot.GetComponentsInChildren<Text>(true);
            foreach (var text in texts)
            {
                if (stickyTitle == null && text.name == "StickyTitle")
                {
                    stickyTitle = text;
                }
                else if (stickyState == null && text.name == "StickyState")
                {
                    stickyState = text;
                }
            }
        }

        ResolveSpacer();
        return scrollRect != null && stickyRoot != null;
    }

    private void ResolveSpacer()
    {
        if (scrollRect == null || scrollRect.content == null)
        {
            return;
        }

        if (spacerRect == null)
        {
            var spacer = scrollRect.content.Find("StickyHeaderSpacer");
            if (spacer != null)
            {
                spacerRect = spacer.GetComponent<RectTransform>();
            }
        }

        if (spacerRect != null && spacerLayout == null)
        {
            spacerLayout = spacerRect.GetComponent<LayoutElement>();
            if (spacerLayout == null)
            {
                spacerLayout = spacerRect.gameObject.AddComponent<LayoutElement>();
                spacerLayout.flexibleHeight = 0f;
            }
        }
    }
}
