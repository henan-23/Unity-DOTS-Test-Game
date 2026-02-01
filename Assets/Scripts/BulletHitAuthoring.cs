using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using Unity.Physics.Systems;
using Unity.Transforms;
using UnityEngine;

public struct BulletHitData : IComponentData
{
    public float MoveSpeed;
    public int AttackDamage;
}

public class BulletHitAuthoring : MonoBehaviour
{
    public float MoveSpeed;
    public int AttackDamge;

    private class Baker : Baker<BulletHitAuthoring>
    {
        public override void Bake(BulletHitAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(
                entity,
                new BulletHitData
                {
                    MoveSpeed = authoring.MoveSpeed,
                    AttackDamage = authoring.AttackDamge,
                }
            );
            AddComponent<DestroyEntityFlag>(entity);
            SetComponentEnabled<DestroyEntityFlag>(entity, false);
        }
    }
}

public partial struct MoveBulletHitSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        var deltaTime = SystemAPI.Time.DeltaTime;
        foreach (
            var (transform, bulletHitData) in SystemAPI.Query<
                RefRW<LocalTransform>,
                BulletHitData
            >()
        )
        {
            transform.ValueRW.Position +=
                transform.ValueRO.Forward() * bulletHitData.MoveSpeed * deltaTime;
        }
    }
}

[UpdateInGroup(typeof(PhysicsSystemGroup))]
[UpdateAfter(typeof(PhysicsSimulationGroup))]
[UpdateBefore(typeof(AfterPhysicsSystemGroup))]
public partial struct BulletHitAttackSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<SimulationSingleton>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var attackJob = new BulletHitAttackJob
        {
            BulletHitDataLookup = SystemAPI.GetComponentLookup<BulletHitData>(true),
            EnemyLookup = SystemAPI.GetComponentLookup<EnemyTag>(true),
            DamageBufferLookup = SystemAPI.GetBufferLookup<DamageThisFrame>(),
            DestroyEntityLookup = SystemAPI.GetComponentLookup<DestroyEntityFlag>(),
        };

        var simulationSingleton = SystemAPI.GetSingleton<SimulationSingleton>();
        state.Dependency = attackJob.Schedule(simulationSingleton, state.Dependency);
    }
}

public struct BulletHitAttackJob : ITriggerEventsJob
{
    [ReadOnly]
    public ComponentLookup<BulletHitData> BulletHitDataLookup;

    [ReadOnly]
    public ComponentLookup<EnemyTag> EnemyLookup;
    public BufferLookup<DamageThisFrame> DamageBufferLookup;
    public ComponentLookup<DestroyEntityFlag> DestroyEntityLookup;

    public void Execute(TriggerEvent triggerEvent)
    {
        Entity bulletHitEntity;
        Entity enemyEntity;

        if (
            BulletHitDataLookup.HasComponent(triggerEvent.EntityA)
            && EnemyLookup.HasComponent(triggerEvent.EntityB)
        )
        {
            bulletHitEntity = triggerEvent.EntityA;
            enemyEntity = triggerEvent.EntityB;
        }
        else if (
            BulletHitDataLookup.HasComponent(triggerEvent.EntityB)
            && EnemyLookup.HasComponent(triggerEvent.EntityA)
        )
        {
            bulletHitEntity = triggerEvent.EntityB;
            enemyEntity = triggerEvent.EntityA;
        }
        else
        {
            return;
        }

        var attackDamage = BulletHitDataLookup[bulletHitEntity].AttackDamage;
        var enemyDamageBuffer = DamageBufferLookup[enemyEntity];
        enemyDamageBuffer.Add(new DamageThisFrame { Value = attackDamage });

        DestroyEntityLookup.SetComponentEnabled(bulletHitEntity, true);
    }
}
