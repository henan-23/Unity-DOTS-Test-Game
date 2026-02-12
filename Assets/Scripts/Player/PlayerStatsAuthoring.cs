using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

#region Components

/// 玩家属性倍率
public struct PlayerStats : IComponentData
{
    public float AttackDamageMultiplier; // 攻击力倍率
    public float AttackSpeedMultiplier; // 攻击速度倍率
    public float MoveSpeedMultiplier; // 移速倍率
    public int MaxHealthBonus; // 最大生命加成
    public int BulletPierceCount; //子弹穿透次数
    public int BulletSplitCount; //子弹分裂数量
}

/// 玩家等级
public struct PlayerLevel : IComponentData
{
    public int CurrentLevel;
    public int CurrentExp;
    public int ExpToNextLevel;
    public int ExpIncreasePerLevel; // 每级增加的经验需求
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
[Unity.Burst.BurstCompile]
public partial struct PlayerLevelUpCheckSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<UIEventData>();
    }

    [Unity.Burst.BurstCompile]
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

                // 写入 UIEventData 单例
                var uiData = SystemAPI.GetSingletonRW<UIEventData>();
                uiData.ValueRW.ShouldShowLevelUpUI = true;
            }
        }
    }
}

/// 应用玩家选择的升级
[Unity.Burst.BurstCompile]
public partial struct ApplyPlayerUpgradeSystem : ISystem
{
    [Unity.Burst.BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (
            var (
                stats,
                selectedUpgrade,
                moveSpeed,
                maxHealth,
                currentHealth,
                applyFlag,
                entity
            ) in SystemAPI
                .Query<
                    RefRW<PlayerStats>,
                    SelectedUpgrade,
                    RefRW<CharacterMoveSpeed>,
                    RefRW<CharacterMaxHitPoints>,
                    RefRW<CharacterCurrentHitPoints>,
                    EnabledRefRW<ApplyUpgradeFlag>
                >()
                .WithAll<PlayerTag>()
                .WithEntityAccess()
        )
        {
            switch (selectedUpgrade.Type)
            {
                case UpgradeType.AttackDamage:
                    if (selectedUpgrade.IsPercentage)
                        stats.ValueRW.AttackDamageMultiplier += selectedUpgrade.Value;
                    else
                        stats.ValueRW.AttackDamageMultiplier += selectedUpgrade.Value;
                    break;

                case UpgradeType.AttackSpeed:
                    if (selectedUpgrade.IsPercentage)
                        stats.ValueRW.AttackSpeedMultiplier += selectedUpgrade.Value;
                    else
                        stats.ValueRW.AttackSpeedMultiplier += selectedUpgrade.Value;
                    break;

                case UpgradeType.MoveSpeed:
                    stats.ValueRW.MoveSpeedMultiplier += selectedUpgrade.Value;
                    // 实际应用到移速
                    moveSpeed.ValueRW.Value *= (1f + selectedUpgrade.Value);
                    break;

                case UpgradeType.MaxHealth:
                    int healthBonus = (int)selectedUpgrade.Value;
                    stats.ValueRW.MaxHealthBonus += healthBonus;
                    maxHealth.ValueRW.Value += healthBonus;
                    currentHealth.ValueRW.Value += healthBonus; // 同时恢复增加的血量
                    break;

                case UpgradeType.BulletPierce:
                    stats.ValueRW.BulletPierceCount += (int)selectedUpgrade.Value;
                    break;

                case UpgradeType.BulletSplit:
                    stats.ValueRW.BulletSplitCount += (int)selectedUpgrade.Value;
                    break;
            }

            // 禁用标记
            applyFlag.ValueRW = false;
        }
    }
}

#endregion
