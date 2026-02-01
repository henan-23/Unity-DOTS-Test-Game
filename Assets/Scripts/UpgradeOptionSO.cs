using UnityEngine;

/// 升级类型枚举
public enum UpgradeType
{
    AttackDamage,      // 攻击力
    AttackSpeed,       // 攻击速度
    MoveSpeed,         // 移动速度
    MaxHealth,         // 最大生命
}

/// 稀有度枚举
public enum UpgradeRarity
{
    Common,     // 普通 - 白色
    Uncommon,   // 优秀 - 绿色
    Rare,       // 稀有 - 蓝色
    Epic,       // 史诗 - 紫色
    Legendary,  // 传说 - 橙色
}

/// 单个升级选项的ScriptableObject
[CreateAssetMenu(fileName = "NewUpgradeOption", menuName = "Game/Upgrade Option")]
public class UpgradeOptionSO : ScriptableObject
{
    public string upgradeName;
    [TextArea] public string description;
    public UpgradeType upgradeType;
    public UpgradeRarity rarity = UpgradeRarity.Common;  // 稀有度
    public float value;            // 升级数值（倍率或固定值）
    public bool isPercentage;      // true=百分比加成, false=固定值加成
    public Sprite icon;
}
