using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

/// 每秒回血系统
/// 回血成功时写入 DamageEvent（IsHeal=true），供 DamageNumberManager 显示绿色回血数字
[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(CollectDamageEventsSystem))]
public partial struct PlayerHealthRegenSystem : ISystem
{
    private EntityQuery _eventSingletonQuery;

    public void OnCreate(ref SystemState state)
    {
        _eventSingletonQuery = state.EntityManager.CreateEntityQuery(typeof(DamageEvent));
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float deltaTime = SystemAPI.Time.DeltaTime;

        // 提前获取事件 buffer（可能还没创建）
        if (_eventSingletonQuery.IsEmpty)
            return;

        var singletonEntity = _eventSingletonQuery.GetSingletonEntity();
        var eventBuffer = state.EntityManager.GetBuffer<DamageEvent>(singletonEntity);

        foreach (
            var (stats, currentHP, maxHP, ltw) in SystemAPI
                .Query<
                    RefRW<PlayerStatsCache>,
                    RefRW<CharacterCurrentHitPoints>,
                    CharacterMaxHitPoints,
                    RefRO<LocalToWorld>
                >()
                .WithAll<PlayerTag>()
        )
        {
            if (stats.ValueRO.HealthRegenPerSecond <= 0f)
                continue;

            if (currentHP.ValueRO.Value >= maxHP.Value)
                continue;

            // 用累加器处理每帧不到1点的回血量
            stats.ValueRW.HealthRegenAccumulator +=
                stats.ValueRO.HealthRegenPerSecond * deltaTime;
            int healAmount = (int)stats.ValueRO.HealthRegenAccumulator;

            if (healAmount > 0)
            {
                stats.ValueRW.HealthRegenAccumulator -= healAmount;

                int oldHP = currentHP.ValueRO.Value;
                int newHP = math.min(oldHP + healAmount, maxHP.Value);
                int actualHeal = newHP - oldHP;
                currentHP.ValueRW.Value = newHP;

                // 写入回血事件供 UI 显示
                if (actualHeal > 0)
                {
                    eventBuffer.Add(
                        new DamageEvent
                        {
                            Damage = actualHeal,
                            WorldPosition = ltw.ValueRO.Position,
                            IsPlayerDamage = false,
                            IsHeal = true,
                        }
                    );
                }
            }
        }
    }
}
