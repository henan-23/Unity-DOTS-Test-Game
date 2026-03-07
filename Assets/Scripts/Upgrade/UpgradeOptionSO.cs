using UnityEngine;

// ============================================================
// 加新升级选项时：
//
// 数值类（攻击、移速、回血等）：
// 1. 下面的 UpgradeType 加个枚举
// 2. PlayerStatsCache 加缓存字段
// 3. RebuildStatsCache 加对应的 case
// 4. 编辑器里 Create -> Game/Upgrade Option 建SO
// 5. 如果要每帧执行逻辑（比如回血），就单写个System读缓存（参考PlayerHealthRegenSystem）
//
// 触发类（分裂、穿透等）：
// 流程一样，SO里把 isPercentage 设 false。
//
// 注：ApplyPlayerUpgradeSystem 和 LevelUpUI 都不用动。
// ============================================================

/// 升级类型枚举
public enum UpgradeType
{
    AttackDamage, // 攻击力
    AttackSpeed, // 攻击速度
    MoveSpeed, // 移动速度
    MaxHealth, // 最大生命
    BulletSplit, //子弹分裂
    BulletPierce, //子弹穿透
    HealthRegen, // 每秒回血
}

/// 稀有度枚举
public enum UpgradeRarity
{
    Common, // 普通 - 白色
    Uncommon, // 优秀 - 绿色
    Rare, // 稀有 - 蓝色
    Epic, // 史诗 - 紫色
    Legendary, // 传说 - 橙色
}

/// 单个升级选项的ScriptableObject
[CreateAssetMenu(fileName = "NewUpgradeOption", menuName = "Game/Upgrade Option")]
public class UpgradeOptionSO : ScriptableObject
{
    public string upgradeName;

    [TextArea]
    public string description;
    public UpgradeType upgradeType;
    public UpgradeRarity rarity = UpgradeRarity.Common; // 稀有度
    public float value; // 升级数值（倍率或固定值）
    public bool isPercentage; // true=百分比加成, false=固定值加成
    public Sprite icon;
}
