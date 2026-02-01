using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Systems;
using Unity.Transforms;
using UnityEngine;

public struct EnemyTag : IComponentData { }

public struct EnemyAttackData : IComponentData
{
    public int HitPoints;
    public float CooldownTime;
}

public struct EnemyCooldownExpirationTimeStep : IComponentData, IEnableableComponent
{
    public double Value;
}

public struct ExpBallPrefab : IComponentData
{
    public Entity Value;
}

[RequireComponent(typeof(CharacterAuthoring))]
public class EnemyAuthoring : MonoBehaviour
{
    public int AttackDamage;
    public float CooldownTime;
    public GameObject ExpBallPrefab;

    private class Baker : Baker<EnemyAuthoring>
    {
        public override void Bake(EnemyAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<EnemyTag>(entity);
            AddComponent(
                entity,
                new EnemyAttackData
                {
                    HitPoints = authoring.AttackDamage,
                    CooldownTime = authoring.CooldownTime,
                }
            );
            AddComponent<EnemyCooldownExpirationTimeStep>(entity);
            SetComponentEnabled<EnemyCooldownExpirationTimeStep>(entity, false);
            AddComponent(
                entity,
                new ExpBallPrefab
                {
                    Value = GetEntity(authoring.ExpBallPrefab, TransformUsageFlags.Dynamic),
                }
            );
        }
    }
}

public partial struct EnemyMoveToPlayerSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerTag>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var playerEntity = SystemAPI.GetSingletonEntity<PlayerTag>();
        var PlayerPosition = SystemAPI.GetComponent<LocalTransform>(playerEntity).Position.xz;
        var moveToPlayerJob = new EnemyMoveToPlayerJob { PlayerPosition = PlayerPosition };

        state.Dependency = moveToPlayerJob.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
[WithAll(typeof(EnemyTag))]
public partial struct EnemyMoveToPlayerJob : IJobEntity
{
    public float2 PlayerPosition;

    private void Execute(ref CharacterMoveDirection direction, in LocalTransform transform)
    {
        var vectorToPlayer = PlayerPosition - transform.Position.xz;
        float distSq = math.lengthsq(vectorToPlayer);

        if (distSq > 0.01f)
        {
            direction.Value = math.normalize(vectorToPlayer);
        }
        else
        {
            direction.Value = float2.zero;
        }
    }
}

[UpdateInGroup(typeof(PhysicsSystemGroup))]
[UpdateAfter(typeof(PhysicsSimulationGroup))]
[UpdateBefore(typeof(AfterPhysicsSystemGroup))]
[BurstCompile]
public partial struct EnemyAttackSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<SimulationSingleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var elaspedTime = SystemAPI.Time.ElapsedTime;
        foreach (
            var (expirationTimeStep, cooldownEnabled) in SystemAPI.Query<
                EnemyCooldownExpirationTimeStep,
                EnabledRefRW<EnemyCooldownExpirationTimeStep>
            >()
        )
        {
            if (expirationTimeStep.Value > elaspedTime)
                continue;
            cooldownEnabled.ValueRW = false;
        }

        var attackJob = new EnemyAttackJob
        {
            PlayerLookup = SystemAPI.GetComponentLookup<PlayerTag>(true),
            AttackDataLookup = SystemAPI.GetComponentLookup<EnemyAttackData>(true),
            CooldownLookup = SystemAPI.GetComponentLookup<EnemyCooldownExpirationTimeStep>(),
            DamageBufferLookup = SystemAPI.GetBufferLookup<DamageThisFrame>(),
            ElaspedTime = elaspedTime,
        };

        var simulationSingleton = SystemAPI.GetSingleton<SimulationSingleton>();
        state.Dependency = attackJob.Schedule(simulationSingleton, state.Dependency);
    }
}

[BurstCompile]
public struct EnemyAttackJob : ICollisionEventsJob
{
    [ReadOnly]
    public ComponentLookup<PlayerTag> PlayerLookup;

    [ReadOnly]
    public ComponentLookup<EnemyAttackData> AttackDataLookup;
    public ComponentLookup<EnemyCooldownExpirationTimeStep> CooldownLookup;
    public BufferLookup<DamageThisFrame> DamageBufferLookup;
    public double ElaspedTime;

    public void Execute(CollisionEvent collisionEvent)
    {
        Entity playerEntity;
        Entity enemyEntity;

        if (
            PlayerLookup.HasComponent(collisionEvent.EntityA)
            && AttackDataLookup.HasComponent(collisionEvent.EntityB)
        )
        {
            playerEntity = collisionEvent.EntityA;
            enemyEntity = collisionEvent.EntityB;
        }
        else if (
            PlayerLookup.HasComponent(collisionEvent.EntityB)
            && AttackDataLookup.HasComponent(collisionEvent.EntityA)
        )
        {
            playerEntity = collisionEvent.EntityB;
            enemyEntity = collisionEvent.EntityA;
        }
        else
        {
            return;
        }
        if (CooldownLookup.IsComponentEnabled(enemyEntity))
            return;
        var attackData = AttackDataLookup[enemyEntity];
        CooldownLookup[enemyEntity] = new EnemyCooldownExpirationTimeStep
        {
            Value = ElaspedTime + attackData.CooldownTime,
        };
        CooldownLookup.SetComponentEnabled(enemyEntity, true);

        var PlayerDamageBuffer = DamageBufferLookup[playerEntity];
        PlayerDamageBuffer.Add(new DamageThisFrame { Value = attackData.HitPoints });
    }
}

/// 更新敌人数量UI
public partial struct EnemyCountUpdateSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<EnemyTag>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var enemyQuery = SystemAPI.QueryBuilder().WithAll<EnemyTag>().Build();
        int enemyCount = enemyQuery.CalculateEntityCount();
        
        InGameUI.Instance?.UpdateEnemyCount(enemyCount);
    }
}

