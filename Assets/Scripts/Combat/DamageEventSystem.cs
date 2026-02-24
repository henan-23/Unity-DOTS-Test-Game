using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public struct DamageEvent : IBufferElementData
{
    public int Damage;
    public float3 WorldPosition;
    public bool IsPlayerDamage;
    public bool IsHeal; // true=回血事件
}

/// 在 ProcessDamageThisFrameSystem 之前收集伤害事件，供 UI 层读取
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(EnemyAttackSystem))]
[UpdateBefore(typeof(ProcessDamageThisFrameSystem))]
[BurstCompile]
public partial struct CollectDamageEventsSystem : ISystem
{
    private Entity _singletonEntity;

    public void OnCreate(ref SystemState state)
    {
        _singletonEntity = state.EntityManager.CreateEntity();
        state.EntityManager.AddBuffer<DamageEvent>(_singletonEntity);
#if UNITY_EDITOR
        state.EntityManager.SetName(_singletonEntity, "DamageEventSingleton");
#endif
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var eventBuffer = state.EntityManager.GetBuffer<DamageEvent>(_singletonEntity);
        eventBuffer.Clear();

        var playerTagLookup = SystemAPI.GetComponentLookup<PlayerTag>(true);

        foreach (
            var (damageBuffer, ltw, entity) in SystemAPI
                .Query<DynamicBuffer<DamageThisFrame>, RefRO<LocalToWorld>>()
                .WithEntityAccess()
        )
        {
            if (damageBuffer.IsEmpty)
                continue;

            bool isPlayer = playerTagLookup.HasComponent(entity);
            float3 pos = ltw.ValueRO.Position;

            // 逐条发射事件，保留每次伤害的独立信息
            foreach (var d in damageBuffer)
            {
                eventBuffer.Add(
                    new DamageEvent
                    {
                        Damage = d.Value,
                        WorldPosition = pos,
                        IsPlayerDamage = isPlayer,
                    }
                );
            }
        }
    }
}
