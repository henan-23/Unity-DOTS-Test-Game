using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Systems;
using Unity.Transforms;
using UnityEngine;

public struct BulletHitData : IComponentData
{
    public float MoveSpeed;
    public int AttackDamage;
    public int PierceRemaining;
    public int PierceCount;
    public int SplitCount;
    public bool IsSplitBullet;
    public double BulletSpawnTime;
    public float BulletMaxExistTime;
}

public struct HitEnemyRecord : IBufferElementData
{
    public Entity EnemyEntity;
}

public struct PendingSplit : IComponentData
{
    public float3 Position;
    public quaternion BaseRotation;
    public int SplitCount;
    public float MoveSpeed;
    public int AttackDamage;
    public int PierceRemaining;
}

public class BulletHitAuthoring : MonoBehaviour
{
    private class Baker : Baker<BulletHitAuthoring>
    {
        public override void Bake(BulletHitAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<BulletHitData>(entity);
            AddComponent<DestroyEntityFlag>(entity);
            SetComponentEnabled<DestroyEntityFlag>(entity, false);
            AddBuffer<HitEnemyRecord>(entity);
        }
    }
}

/// <summary>
/// 移动子弹的系统
/// </summary>
[BurstCompile]
public partial struct MoveBulletHitSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var job = new MoveBulletJob
        {
            DeltaTime = SystemAPI.Time.DeltaTime,
            ElapsedTime = SystemAPI.Time.ElapsedTime,
            DestroyFlagLookup = SystemAPI.GetComponentLookup<DestroyEntityFlag>(),
        };
        state.Dependency = job.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
public partial struct MoveBulletJob : IJobEntity
{
    public float DeltaTime;
    public double ElapsedTime;

    // DestroyEntityFlag 在 Baker 中默认 Disabled，放在查询参数里会导致匹配不到子弹，
    // 所以用 ComponentLookup 来处理超时销毁
    [NativeDisableParallelForRestriction]
    public ComponentLookup<DestroyEntityFlag> DestroyFlagLookup;

    void Execute(Entity entity, ref LocalTransform transform, in BulletHitData bulletData)
    {
        transform.Position += transform.Forward() * bulletData.MoveSpeed * DeltaTime;

        if (bulletData.BulletMaxExistTime + bulletData.BulletSpawnTime < ElapsedTime)
        {
            DestroyFlagLookup.SetComponentEnabled(entity, true);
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
            BulletHitDataLookup = SystemAPI.GetComponentLookup<BulletHitData>(),
            EnemyLookup = SystemAPI.GetComponentLookup<EnemyTag>(true),
            DamageBufferLookup = SystemAPI.GetBufferLookup<DamageThisFrame>(),
            DestroyEntityLookup = SystemAPI.GetComponentLookup<DestroyEntityFlag>(),
            HitEnemyLookup = SystemAPI.GetBufferLookup<HitEnemyRecord>(),
        };

        var simulationSingleton = SystemAPI.GetSingleton<SimulationSingleton>();
        state.Dependency = attackJob.Schedule(simulationSingleton, state.Dependency);
    }
}

public struct BulletHitAttackJob : ITriggerEventsJob
{
    public ComponentLookup<BulletHitData> BulletHitDataLookup;

    [ReadOnly]
    public ComponentLookup<EnemyTag> EnemyLookup;
    public BufferLookup<DamageThisFrame> DamageBufferLookup;
    public ComponentLookup<DestroyEntityFlag> DestroyEntityLookup;
    public BufferLookup<HitEnemyRecord> HitEnemyLookup;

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
        var hitRecord = HitEnemyLookup[bulletHitEntity];
        for (int i = 0; i < hitRecord.Length; i++)
        {
            if (hitRecord[i].EnemyEntity == enemyEntity)
                return;
        }
        hitRecord.Add(new HitEnemyRecord { EnemyEntity = enemyEntity });

        var bulletData = BulletHitDataLookup[bulletHitEntity];
        var enemyDamageBuffer = DamageBufferLookup[enemyEntity];
        enemyDamageBuffer.Add(new DamageThisFrame { Value = bulletData.AttackDamage });

        if (bulletData.PierceRemaining > 0)
        {
            var newBulletData = bulletData;
            newBulletData.PierceRemaining--;
            BulletHitDataLookup[bulletHitEntity] = newBulletData;
        }
        else
            DestroyEntityLookup.SetComponentEnabled(bulletHitEntity, true);
    }
}
