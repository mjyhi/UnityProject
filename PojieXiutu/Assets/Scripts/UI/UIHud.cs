using UnityEngine;
using UnityEngine.UI;

public sealed class UIHud : MonoBehaviour
{
    [Header("System")]
    public Text txtPlayerId;
    public Text txtTimeStatus;

    [Header("Realm")]
    public Text txtRealm;

    [Header("Resources")]
    public Text txtQi;
    public Text txtStone;
    public Text txtQiRate;
    public Text txtStoneRate;
    public Text txtBreakCost;

    [Header("Harvest")]
    public Text txtStored;
    public Text txtRetreatTime;

    [Header("Martial")]
    public Text txtMartialTitle;
    public Text txtMartialDesc;

    [Header("Buttons")]
    public Button btnBreak;
    public Button btnPojie;
    public Button btnCollect;
    public Button btnMartialUpgrade;

    private GameRoot _root;
    private float _uiTimer;
    private const float UiRefreshInterval = 0.2f;

    private void Start()
    {
        _root = FindObjectOfType<GameRoot>();
        WireButtons();
        Refresh();
    }

    private void Update()
    {
        _uiTimer += Time.unscaledDeltaTime;
        if (_uiTimer < UiRefreshInterval)
        {
            return;
        }

        _uiTimer = 0f;
        Refresh();
    }

    private void WireButtons()
    {
        if (btnBreak != null)
        {
            btnBreak.onClick.AddListener(OnBreakClicked);
        }

        if (btnCollect != null)
        {
            btnCollect.onClick.AddListener(OnCollectClicked);
        }

        if (btnMartialUpgrade != null)
        {
            btnMartialUpgrade.onClick.AddListener(OnMartialUpgradeClicked);
        }
    }

    private void Refresh()
    {
        if (_root == null)
        {
            return;
        }

        var wallet = _root.Wallet;
        var progression = _root.Progression;
        var idle = _root.Idle;
        var martial = _root.Martial;

        if (txtPlayerId != null)
        {
            txtPlayerId.text = "UID：本地";
        }

        if (txtTimeStatus != null)
        {
            var timeService = _root.TimeService;
            if (timeService == null || !timeService.HasEndpoint)
            {
                txtTimeStatus.text = "时间同步：未配置";
            }
            else if (!string.IsNullOrWhiteSpace(timeService.LastError))
            {
                txtTimeStatus.text = "时间同步：失败";
            }
            else if (!timeService.HasTime)
            {
                txtTimeStatus.text = "时间同步：同步中";
            }
            else
            {
                var age = timeService.LastSyncAge;
                if (timeService.SyncIntervalSeconds > 0f && age > timeService.SyncIntervalSeconds * 2f)
                {
                    txtTimeStatus.text = $"时间同步：延迟 {age:0.0}s";
                }
                else
                {
                    txtTimeStatus.text = "时间同步：正常";
                }
            }
        }

        if (txtRealm != null)
        {
            var years = Mathf.CeilToInt(progression.CultivationDays / 360f);
            txtRealm.text = $"{progression.GetRealmDisplay()}·{progression.GetStageDisplay()}{progression.Sublevel}层·{years}年";
        }

        if (txtQi != null)
        {
            txtQi.text = $"修为：{NumberFormatter.FormatShort(wallet.Qi)}";
        }

        if (txtStone != null)
        {
            txtStone.text = $"灵石：{NumberFormatter.FormatShort(wallet.Stone)}";
        }

        if (txtQiRate != null)
        {
            txtQiRate.text = $"吸纳：{NumberFormatter.FormatShort(idle.GetQiPerSecond())}/s";
        }

        if (txtStoneRate != null)
        {
            txtStoneRate.text = $"提炼：{NumberFormatter.FormatShort(idle.GetStonePerSecond())}/s";
        }

        var canBreak = progression.CanBreak(wallet.Qi);
        var isMaxRealm = progression.IsMaxRealm();

        if (txtBreakCost != null)
        {
            if (isMaxRealm)
            {
                txtBreakCost.text = "突破：已臻巅峰";
            }
            else
            {
                txtBreakCost.text = $"突破消耗：{NumberFormatter.FormatShort(progression.GetBreakCost())}";
            }
        }

        var showBreakButton = canBreak && !isMaxRealm;
        if (btnBreak != null)
        {
            btnBreak.interactable = showBreakButton;
            btnBreak.gameObject.SetActive(showBreakButton);
        }

        if (txtBreakCost != null)
        {
            txtBreakCost.gameObject.SetActive(!showBreakButton);
        }

        if (txtStored != null)
        {
            txtStored.text = $"已存：修为 {NumberFormatter.FormatShort(idle.GetCollectableQi())} / 灵石 {NumberFormatter.FormatShort(idle.GetCollectableStone())}";
        }

        if (txtRetreatTime != null)
        {
            var pendingDays = idle.GetPendingDays();
            txtRetreatTime.text = $"闭关天数：{pendingDays}";
        }

        if (txtMartialTitle != null)
        {
            txtMartialTitle.text = $"武学 {martial.Level}级";
        }

        if (txtMartialDesc != null)
        {
            if (martial.Level >= MartialSystem.MaxLevel)
            {
                txtMartialDesc.text = "升级：已满级";
            }
            else
            {
                txtMartialDesc.text = $"升级消耗：{NumberFormatter.FormatShort(martial.GetUpgradeCost())}";
            }
        }

        if (btnMartialUpgrade != null)
        {
            btnMartialUpgrade.interactable = martial.CanUpgrade(wallet);
        }
    }

    private void OnBreakClicked()
    {
        _root?.TryBreakthrough();
    }

    private void OnCollectClicked()
    {
        _root?.Collect();
    }

    private void OnMartialUpgradeClicked()
    {
        _root?.TryUpgradeMartial();
    }
}
