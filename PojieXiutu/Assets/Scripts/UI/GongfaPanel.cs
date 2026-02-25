using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class GongfaPanel : MonoBehaviour, IStickyHeaderSource
{
    public Button headerButton;
    public Text headerTitle;
    public Text headerState;
    public RectTransform listRoot;
    public GongfaItemView itemTemplate;

    [SerializeField] private bool startExpanded = true;

    private readonly List<GongfaItemView> _items = new List<GongfaItemView>();
    private GameRoot _root;
    private bool _expanded = true;
    private float _uiTimer;
    private const float UiRefreshInterval = 0.2f;

    RectTransform IStickyHeaderSource.HeaderRect
    {
        get
        {
            if (headerButton != null)
            {
                return headerButton.GetComponent<RectTransform>();
            }

            if (headerTitle != null)
            {
                return headerTitle.rectTransform;
            }

            return transform as RectTransform;
        }
    }

    Text IStickyHeaderSource.HeaderTitle => headerTitle;
    Text IStickyHeaderSource.HeaderState => headerState;
    Button IStickyHeaderSource.HeaderButton => headerButton;

    private void OnEnable()
    {
        _expanded = startExpanded;
        WireHeader();
        EnsureItems();
        UpdateExpandState();
        Refresh();
    }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        _uiTimer += Time.unscaledDeltaTime;
        if (_uiTimer < UiRefreshInterval)
        {
            return;
        }

        _uiTimer = 0f;
        Refresh();
    }

    public void TryUpgrade(int index)
    {
        var root = GetRoot();
        if (root == null)
        {
            return;
        }

        if (root.Gongfa.TryUpgrade(index, root.Wallet, root.Progression))
        {
            root.Save();
            Refresh();
        }
    }

    private void WireHeader()
    {
        if (headerButton == null)
        {
            return;
        }

        headerButton.onClick.RemoveListener(ToggleExpand);
        headerButton.onClick.AddListener(ToggleExpand);
    }

    private void ToggleExpand()
    {
        _expanded = !_expanded;
        UpdateExpandState();
    }

    private void UpdateExpandState()
    {
        if (listRoot != null)
        {
            listRoot.gameObject.SetActive(_expanded);
        }

        if (headerState != null)
        {
            headerState.text = _expanded ? "收起" : "展开";
        }
    }

    private void EnsureItems()
    {
        if (listRoot == null || itemTemplate == null)
        {
            return;
        }

        if (itemTemplate.gameObject.activeSelf)
        {
            itemTemplate.gameObject.SetActive(false);
        }

        var toRemove = new List<GameObject>();
        foreach (Transform child in listRoot)
        {
            var view = child.GetComponent<GongfaItemView>();
            if (view == null || view == itemTemplate)
            {
                continue;
            }

            toRemove.Add(child.gameObject);
        }

        foreach (var target in toRemove)
        {
            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        _items.Clear();
        for (var i = 0; i < GongfaCatalog.Count; i++)
        {
            var instance = Instantiate(itemTemplate, listRoot);
            instance.gameObject.SetActive(true);
            instance.Bind(this, i);
            _items.Add(instance);
        }
    }

    private void Refresh()
    {
        if (headerTitle != null)
        {
            headerTitle.text = "功法";
        }

        var root = GetRoot();
        if (root == null)
        {
            RefreshPreview();
            return;
        }

        var system = root.Gongfa;
        var wallet = root.Wallet;
        var progression = root.Progression;

        for (var i = 0; i < _items.Count; i++)
        {
            var def = GongfaCatalog.Get(i);
            _items[i].Refresh(def, system, wallet, progression, false);
        }
    }

    private void RefreshPreview()
    {
        for (var i = 0; i < _items.Count; i++)
        {
            var def = GongfaCatalog.Get(i);
            _items[i].Preview(def, 0);
        }
    }

    private GameRoot GetRoot()
    {
        if (!Application.isPlaying)
        {
            return null;
        }

        if (_root == null)
        {
            _root = FindObjectOfType<GameRoot>();
        }

        return _root;
    }
}
