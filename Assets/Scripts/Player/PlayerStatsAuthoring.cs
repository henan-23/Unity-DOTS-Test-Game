using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

#region Components

// 存单条属性升级记录的。每次选完升级往里塞一条，用来重建 PlayerStatsCache
[InternalBufferCapacity(8)]
public struct PlayerStatEntry : IBufferElementData
{
    public UpgradeType StatType;
    public float Value;
    public bool IsPercentage;
}

// 缓存属性，直接从 PlayerStatEntry 算出来。每帧跑的 System 直接读这个，省得每次现算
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
    // 有新升级字段就往这塞
}

/// 记一下老底子移速，算移速升级时用得着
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

/// 看看我是不是该升级了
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

/// 把选的升级应用上，全走数据，以后加新类型别瞎改这里
[BurstCompile]
public partial struct ApplyPlayerUpgradeSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // 这里分两次排查（每次 <=7 个），要不然 SystemAPI.Query 撑不住那么多泛型参数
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
            // 把这次升级记本子上（Buffer）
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

    // 过一遍所有升级记录重新算数值，只有升级时算一次，平时不占性能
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

        // 先全部清零/重置
        cache.AttackDamageMultiplier = 1f;
        cache.AttackSpeedMultiplier = 1f;
        cache.MoveSpeedMultiplier = 1f;
        cache.MaxHealthBonus = 0;
        cache.BulletPierceCount = 0;
        cache.BulletSplitCount = 0;
        cache.HealthRegenPerSecond = 0f;
        // 新字段记得在这重置

        // 把所有升级账单算一算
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
                    // 加新类型在这写 case
            }
        }

        // 基础移速 × 倍率 = 实际移速
        moveSpeed.Value = baseMoveSpeed.Value * cache.MoveSpeedMultiplier;

        // 算一下血上限变了多少，顺便把现在的血量也补点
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
