using UnityEngine;
using UnityEngine.UI;

public sealed class GongfaItemView : MonoBehaviour
{
    private const string ValueColor = "#8BE79B";

    public Text txtTitle;
    public Text txtDesc;
    public Text txtCost;
    public Text txtBonus;
    public Button btnUpgrade;

    private GongfaPanel _panel;
    private int _index;

    public void Bind(GongfaPanel panel, int index)
    {
        _panel = panel;
        _index = index;
        EnsureBonusText();

        if (btnUpgrade != null)
        {
            btnUpgrade.onClick.RemoveListener(OnUpgradeClicked);
            btnUpgrade.onClick.AddListener(OnUpgradeClicked);
        }
    }

    public void Refresh(GongfaDefinition def, GongfaSystem system, Wallet wallet, ProgressionManager progression, bool showLocked)
    {
        if (def == null || system == null)
        {
            return;
        }

        var unlocked = system.IsUnlocked(_index, progression);
        if (!unlocked && !showLocked)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);
        var level = system.GetLevel(_index);
        if (txtTitle != null)
        {
            var levelText = unlocked ? $"{level}/{GongfaSystem.MaxLevel}" : "未解锁";
            txtTitle.text = $"{def.Name}  {levelText}";
        }

        if (txtDesc != null)
        {
            txtDesc.text = def.Description;
        }

        var cost = system.GetUpgradeCost(_index);
        if (txtCost != null)
        {
            txtCost.supportRichText = true;
            txtCost.text = $"升级消耗：修为 {Colorize(NumberFormatter.FormatShort(cost.qi))}，灵石 {Colorize(NumberFormatter.FormatShort(cost.stone))}";
        }

        if (txtBonus != null)
        {
            txtBonus.supportRichText = true;
            var bonus = system != null ? system.GetEffectiveBonusPercent(_index, progression) : def.GetBonusPercent(level);
            var label = string.IsNullOrWhiteSpace(def.EffectLabel) ? "吸纳" : def.EffectLabel;
            txtBonus.text = $"当前增益：{Colorize($"{bonus:0.#}%")}{label}";
        }

        if (btnUpgrade != null)
        {
            btnUpgrade.interactable = unlocked && system.CanUpgrade(_index, wallet, progression);
        }
    }

    public void Preview(GongfaDefinition def, int level)
    {
        if (def == null)
        {
            return;
        }

        gameObject.SetActive(true);

        if (txtTitle != null)
        {
            txtTitle.text = $"{def.Name}  {level}/{GongfaSystem.MaxLevel}";
        }

        if (txtDesc != null)
        {
            txtDesc.text = def.Description;
        }

        var cost = GongfaSystem.CalculateCost(def, level);
        if (txtCost != null)
        {
            txtCost.supportRichText = true;
            txtCost.text = $"升级消耗：修为 {Colorize(NumberFormatter.FormatShort(cost.qi))}，灵石 {Colorize(NumberFormatter.FormatShort(cost.stone))}";
        }

        if (txtBonus != null)
        {
            txtBonus.supportRichText = true;
            var bonus = def.GetBonusPercent(level);
            var label = string.IsNullOrWhiteSpace(def.EffectLabel) ? "吸纳" : def.EffectLabel;
            txtBonus.text = $"当前增益：{Colorize($"{bonus:0.#}%")}{label}";
        }

        if (btnUpgrade != null)
        {
            btnUpgrade.interactable = false;
        }
    }

    private void OnUpgradeClicked()
    {
        _panel?.TryUpgrade(_index);
    }

    private static string Colorize(string value)
    {
        return $"<color={ValueColor}>{value}</color>";
    }

    private void EnsureBonusText()
    {
        if (txtBonus != null)
        {
            return;
        }

        var parent = txtCost != null ? txtCost.transform.parent : transform;
        var go = new GameObject("Bonus", typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        rect.anchorMin = new Vector2(0.65f, 0f);
        rect.anchorMax = new Vector2(1f, 0.2f);
        rect.offsetMin = new Vector2(10f, 0f);
        rect.offsetMax = new Vector2(-20f, 0f);

        var text = go.AddComponent<Text>();
        if (txtCost != null)
        {
            text.font = txtCost.font;
            text.fontSize = txtCost.fontSize;
            text.color = txtCost.color;
            text.alignment = TextAnchor.LowerRight;
            text.supportRichText = true;
        }
        else
        {
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 30;
            text.color = Color.white;
            text.alignment = TextAnchor.LowerRight;
            text.supportRichText = true;
        }

        txtBonus = text;
    }
}
