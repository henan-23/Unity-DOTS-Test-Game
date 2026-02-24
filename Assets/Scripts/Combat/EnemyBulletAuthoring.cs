using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Systems;
using Unity.Transforms;
using UnityEngine;

public struct EnemyBulletData : IComponentData
{
    public float MoveSpeed;
    public int AttackDamage;
    public double SpawnTime;
    public float MaxExistTime;
}

public class EnemyBulletAuthoring : MonoBehaviour
{
    private class Baker : Baker<EnemyBulletAuthoring>
    {
        public override void Bake(EnemyBulletAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<EnemyBulletData>(entity);
            AddComponent<DestroyEntityFlag>(entity);
            SetComponentEnabled<DestroyEntityFlag>(entity, false);
        }
    }
}

/// <summary>
/// 敌人子弹移动 + 超时销毁
/// </summary>
[BurstCompile]
public partial struct MoveEnemyBulletSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var job = new MoveEnemyBulletJob
        {
            DeltaTime = SystemAPI.Time.DeltaTime,
            ElapsedTime = SystemAPI.Time.ElapsedTime,
            DestroyFlagLookup = SystemAPI.GetComponentLookup<DestroyEntityFlag>(),
        };
        state.Dependency = job.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
public partial struct MoveEnemyBulletJob : IJobEntity
{
    public float DeltaTime;
    public double ElapsedTime;

    [NativeDisableParallelForRestriction]
    public ComponentLookup<DestroyEntityFlag> DestroyFlagLookup;

    void Execute(Entity entity, ref LocalTransform transform, in EnemyBulletData bulletData)
    {
        transform.Position += transform.Forward() * bulletData.MoveSpeed * DeltaTime;

        if (bulletData.SpawnTime + bulletData.MaxExistTime < ElapsedTime)
        {
            DestroyFlagLookup.SetComponentEnabled(entity, true);
        }
    }
}

/// <summary>
/// 敌人子弹碰撞检测：只对玩家造成伤害
/// </summary>
[UpdateInGroup(typeof(PhysicsSystemGroup))]
[UpdateAfter(typeof(PhysicsSimulationGroup))]
[UpdateBefore(typeof(AfterPhysicsSystemGroup))]
public partial struct EnemyBulletHitSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<SimulationSingleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var job = new EnemyBulletHitJob
        {
            EnemyBulletLookup = SystemAPI.GetComponentLookup<EnemyBulletData>(true),
            PlayerLookup = SystemAPI.GetComponentLookup<PlayerTag>(true),
            DamageBufferLookup = SystemAPI.GetBufferLookup<DamageThisFrame>(),
            DestroyFlagLookup = SystemAPI.GetComponentLookup<DestroyEntityFlag>(),
        };

        var simulation = SystemAPI.GetSingleton<SimulationSingleton>();
        state.Dependency = job.Schedule(simulation, state.Dependency);
    }
}

[BurstCompile]
public partial struct EnemyBulletHitJob : ITriggerEventsJob
{
    [ReadOnly]
    public ComponentLookup<EnemyBulletData> EnemyBulletLookup;

    [ReadOnly]
    public ComponentLookup<PlayerTag> PlayerLookup;

    public BufferLookup<DamageThisFrame> DamageBufferLookup;
    public ComponentLookup<DestroyEntityFlag> DestroyFlagLookup;

    public void Execute(TriggerEvent triggerEvent)
    {
        bool isBulletA = EnemyBulletLookup.HasComponent(triggerEvent.EntityA);
        bool isBulletB = EnemyBulletLookup.HasComponent(triggerEvent.EntityB);

        Entity bulletEntity;
        Entity playerEntity;

        if (
            EnemyBulletLookup.HasComponent(triggerEvent.EntityA)
            && PlayerLookup.HasComponent(triggerEvent.EntityB)
        )
        {
            bulletEntity = triggerEvent.EntityA;
            playerEntity = triggerEvent.EntityB;
        }
        else if (
            EnemyBulletLookup.HasComponent(triggerEvent.EntityB)
            && PlayerLookup.HasComponent(triggerEvent.EntityA)
        )
        {
            bulletEntity = triggerEvent.EntityB;
            playerEntity = triggerEvent.EntityA;
        }
        else
        {
            return;
        }

        var bulletData = EnemyBulletLookup[bulletEntity];
        var damageBuffer = DamageBufferLookup[playerEntity];
        damageBuffer.Add(new DamageThisFrame { Value = bulletData.AttackDamage });

        // 命中后销毁子弹
        DestroyFlagLookup.SetComponentEnabled(bulletEntity, true);
    }
}
