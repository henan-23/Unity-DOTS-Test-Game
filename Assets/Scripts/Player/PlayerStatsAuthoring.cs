using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

#region Components

/// 单条属性升级记录，存储在 DynamicBuffer 中
/// 每次升级选择后追加一条，用于重建 PlayerStatsCache
[InternalBufferCapacity(8)]
public struct PlayerStatEntry : IBufferElementData
{
    public UpgradeType StatType;
    public float Value;
    public bool IsPercentage;
}

/// 高频访问的缓存属性（从 PlayerStatEntry buffer 汇总计算）
/// 每帧运行的 System 从这里读取，保证零额外开销
public struct PlayerStatsCache : IComponentData
{
    public float AttackDamageMultiplier; // 攻击力倍率
    public float AttackSpeedMultiplier; // 攻击速度倍率
    public float MoveSpeedMultiplier; // 移速倍率
    public int MaxHealthBonus; // 最大生命加成
    public int BulletPierceCount; //子弹穿透次数
    public int BulletSplitCount; //子弹分裂数量
    public float HealthRegenPerSecond; //每秒回血量
    public float HealthRegenAccumulator; // 回血浮点数累加器，积满1才实际回血
    // 新增升级缓存字段加在这里
}

/// 存储玩家基础移速，用于移速升级的全量重算
public struct PlayerBaseMoveSpeed : IComponentData
{
    public float Value;
}

/// 玩家等级
public struct PlayerLevel : IComponentData
{
    public int CurrentLevel;
    public int CurrentExp;
    public int ExpToNextLevel;
    public int ExpIncreasePerLevel;
}

/// 升级标记
public struct LevelUpFlag : IComponentData, IEnableableComponent { }

/// 应用升级标记
public struct ApplyUpgradeFlag : IComponentData, IEnableableComponent { }

/// 选中的升级数据
public struct SelectedUpgrade : IComponentData
{
    public UpgradeType Type;
    public float Value;
    public bool IsPercentage;
}

#endregion


#region Systems

/// 检测玩家是否达到升级条件
[BurstCompile]
public partial struct PlayerLevelUpCheckSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<UIEventData>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (
            var (level, expCount, levelUpFlag, entity) in SystemAPI
                .Query<
                    RefRW<PlayerLevel>,
                    RefRW<ExpBallsCollectedCount>,
                    EnabledRefRW<LevelUpFlag>
                >()
                .WithAll<PlayerTag>()
                .WithDisabled<LevelUpFlag>()
                .WithEntityAccess()
        )
        {
            int totalExp = expCount.ValueRO.Value;
            int needExp = level.ValueRO.ExpToNextLevel;

            if (totalExp >= needExp)
            {
                expCount.ValueRW.Value = totalExp - needExp;
                level.ValueRW.CurrentLevel++;
                level.ValueRW.ExpToNextLevel = needExp + level.ValueRO.ExpIncreasePerLevel;
                levelUpFlag.ValueRW = true;

                var uiData = SystemAPI.GetSingletonRW<UIEventData>();
                uiData.ValueRW.ShouldShowLevelUpUI = true;
            }
        }
    }
}

/// 应用玩家选择的升级，数据驱动，无需为新升级类型修改此 System
[BurstCompile]
public partial struct ApplyPlayerUpgradeSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // 用两次 Query（每次 <=7 个类型参数）避免 SystemAPI.Query 的类型参数上限
        foreach (
            var (
                statsCache,
                selectedUpgrade,
                buffer,
                baseMoveSpeed,
                moveSpeed,
                applyFlag,
                entity
            ) in SystemAPI
                .Query<
                    RefRW<PlayerStatsCache>,
                    SelectedUpgrade,
                    DynamicBuffer<PlayerStatEntry>,
                    PlayerBaseMoveSpeed,
                    RefRW<CharacterMoveSpeed>,
                    EnabledRefRW<ApplyUpgradeFlag>
                >()
                .WithAll<PlayerTag>()
                .WithEntityAccess()
        )
        {
            // 记录本次升级到 Buffer
            buffer.Add(
                new PlayerStatEntry
                {
                    StatType = selectedUpgrade.Type,
                    Value = selectedUpgrade.Value,
                    IsPercentage = selectedUpgrade.IsPercentage,
                }
            );

            // 读取生命组件
            var maxHealth = SystemAPI.GetComponentRW<CharacterMaxHitPoints>(entity);
            var currentHealth = SystemAPI.GetComponentRW<CharacterCurrentHitPoints>(entity);

            // 从 Buffer 重建缓存
            RebuildStatsCache(
                buffer,
                ref statsCache.ValueRW,
                baseMoveSpeed,
                ref moveSpeed.ValueRW,
                ref maxHealth.ValueRW,
                ref currentHealth.ValueRW
            );

            applyFlag.ValueRW = false;
        }
    }

    /// 遍历所有升级记录，重新计算缓存值
    /// 仅在升级时调用一次，不影响每帧性能
    private static void RebuildStatsCache(
        DynamicBuffer<PlayerStatEntry> buffer,
        ref PlayerStatsCache cache,
        PlayerBaseMoveSpeed baseMoveSpeed,
        ref CharacterMoveSpeed moveSpeed,
        ref CharacterMaxHitPoints maxHealth,
        ref CharacterCurrentHitPoints currentHealth
    )
    {
        int oldMaxHealthBonus = cache.MaxHealthBonus;

        // 重置为基础值
        cache.AttackDamageMultiplier = 1f;
        cache.AttackSpeedMultiplier = 1f;
        cache.MoveSpeedMultiplier = 1f;
        cache.MaxHealthBonus = 0;
        cache.BulletPierceCount = 0;
        cache.BulletSplitCount = 0;
        cache.HealthRegenPerSecond = 0f;
        // 新增升级缓存字段的重置加在这里

        // 累加所有升级记录
        for (int i = 0; i < buffer.Length; i++)
        {
            var entry = buffer[i];
            switch (entry.StatType)
            {
                case UpgradeType.AttackDamage:
                    cache.AttackDamageMultiplier += entry.Value;
                    break;
                case UpgradeType.AttackSpeed:
                    cache.AttackSpeedMultiplier += entry.Value;
                    break;
                case UpgradeType.MoveSpeed:
                    cache.MoveSpeedMultiplier += entry.Value;
                    break;
                case UpgradeType.MaxHealth:
                    cache.MaxHealthBonus += (int)entry.Value;
                    break;
                case UpgradeType.BulletPierce:
                    cache.BulletPierceCount += (int)entry.Value;
                    break;
                case UpgradeType.BulletSplit:
                    cache.BulletSplitCount += (int)entry.Value;
                    break;
                case UpgradeType.HealthRegen:
                    cache.HealthRegenPerSecond += entry.Value;
                    break;
                    // 新增升级类型的累加 case 加在这里
            }
        }

        // 用基础移速 × 倍率算出实际移速
        moveSpeed.Value = baseMoveSpeed.Value * cache.MoveSpeedMultiplier;

        // 最大生命的增量处理
        int healthDelta = cache.MaxHealthBonus - oldMaxHealthBonus;
        if (healthDelta != 0)
        {
            maxHealth.Value += healthDelta;
            if (healthDelta > 0)
                currentHealth.Value += healthDelta;
        }
    }
}

#endregion
