using UnityEngine;

// ============================================================
// 【新增升级选项指南】
//
// 场景一：新增"数值类"升级（如：攻击力、移速、回血速度等）
//   步骤1. 在下方 UpgradeType 枚举中加一项
//   步骤2. 在 PlayerStatsAuthoring.cs 的 PlayerStatsCache 中加对应缓存字段
//   步骤3. 在 PlayerStatsAuthoring.cs 的 RebuildStatsCache 方法中加对应的汇总 case
//   步骤4. 在编辑器中右键 Create → Game/Upgrade Option 创建 SO 资源
//   步骤5. 如果这个属性需要自定义生效逻辑（比如回血需要每帧恢复HP），
//         则新建一个独立的 System 从 PlayerStatsCache 读取对应字段
//         参考 PlayerHealthRegenSystem.cs
//
// 场景二：新增"触发类"升级（如：子弹分裂、穿透等，值为整数叠加）
//   步骤与场景一相同，区别只在于 SO 中 isPercentage 设为 false
//
// 注意：不需要修改 ApplyPlayerUpgradeSystem 和 LevelUpUI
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
