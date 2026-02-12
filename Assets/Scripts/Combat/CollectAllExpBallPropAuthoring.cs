using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;

public struct CollectAllExpBallPropTag : IComponentData { }

public struct ExpBallAttractState : IComponentData, IEnableableComponent
{
    public float AttractSpeed;
    public double StartTime;
    public float ContinueTime;
}

public class CollectAllExpBallPropAuthoring : MonoBehaviour
{
    private class Baker : Baker<CollectAllExpBallPropAuthoring>
    {
        public override void Bake(CollectAllExpBallPropAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<CollectAllExpBallPropTag>(entity);
            AddComponent<DestroyEntityFlag>(entity);
            SetComponentEnabled<DestroyEntityFlag>(entity, false);
        }
    }
}

[BurstCompile]
public partial struct CollectAllExpBallPropSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<SimulationSingleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var collectJob = new CollectAllExpBallPropJob
        {
            PropLookup = SystemAPI.GetComponentLookup<CollectAllExpBallPropTag>(),
            AttractLookup = SystemAPI.GetComponentLookup<ExpBallAttractState>(),
            DestroyEntityLookup = SystemAPI.GetComponentLookup<DestroyEntityFlag>(),
            ElaspedTime = SystemAPI.Time.ElapsedTime,
        };

        var simulationSingleton = SystemAPI.GetSingleton<SimulationSingleton>();
        state.Dependency = collectJob.Schedule(simulationSingleton, state.Dependency);
    }

    public void OnDestroy(ref SystemState state) { }
}

[BurstCompile]
public struct CollectAllExpBallPropJob : ITriggerEventsJob
{
    [ReadOnly]
    public ComponentLookup<CollectAllExpBallPropTag> PropLookup;
    public ComponentLookup<ExpBallAttractState> AttractLookup;
    public ComponentLookup<DestroyEntityFlag> DestroyEntityLookup;
    public double ElaspedTime;

    public void Execute(TriggerEvent triggerEvent)
    {
        Entity propEntity;
        Entity playerEntity;

        if (
            PropLookup.HasComponent(triggerEvent.EntityA)
            && AttractLookup.HasComponent(triggerEvent.EntityB)
        )
        {
            propEntity = triggerEvent.EntityA;
            playerEntity = triggerEvent.EntityB;
        }
        else if (
            PropLookup.HasComponent(triggerEvent.EntityB)
            && AttractLookup.HasComponent(triggerEvent.EntityA)
        )
        {
            propEntity = triggerEvent.EntityB;
            playerEntity = triggerEvent.EntityA;
        }
        else
        {
            return;
        }

        var newState = new ExpBallAttractState
        {
            AttractSpeed = AttractLookup[playerEntity].AttractSpeed,
            StartTime = ElaspedTime,
            ContinueTime = AttractLookup[playerEntity].ContinueTime,
        };
        AttractLookup[playerEntity] = newState;
        AttractLookup.SetComponentEnabled(playerEntity, true);

        DestroyEntityLookup.SetComponentEnabled(propEntity, true);
    }
}

[BurstCompile]
public partial struct ExpBallAttractSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<ExpBallAttractState>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var elapsedTime = SystemAPI.Time.ElapsedTime;
        var deltaTime = SystemAPI.Time.DeltaTime;

        // 检查吸引状态是否过期（只有1个玩家，主线程处理即可）
        float3 playerPosition = float3.zero;
        float attractSpeed = 0f;
        bool isActive = false;

        foreach (
            var (attractState, playerTransform, playerEntity) in SystemAPI
                .Query<ExpBallAttractState, LocalTransform>()
                .WithEntityAccess()
        )
        {
            if (attractState.StartTime + attractState.ContinueTime < elapsedTime)
            {
                SystemAPI.SetComponentEnabled<ExpBallAttractState>(playerEntity, false);
                continue;
            }
            playerPosition = playerTransform.Position;
            attractSpeed = attractState.AttractSpeed;
            isActive = true;
        }

        if (!isActive)
            return;

        // 并行移动所有经验球朝玩家方向
        state.Dependency = new MoveExpBallsTowardPlayerJob
        {
            PlayerPosition = playerPosition,
            AttractSpeed = attractSpeed,
            DeltaTime = deltaTime,
        }.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
[WithAll(typeof(ExpBallTag))]
public partial struct MoveExpBallsTowardPlayerJob : IJobEntity
{
    public float3 PlayerPosition;
    public float AttractSpeed;
    public float DeltaTime;

    void Execute(ref LocalTransform transform)
    {
        var direction = math.normalizesafe(PlayerPosition - transform.Position);
        transform.Position += direction * AttractSpeed * DeltaTime;
    }
}
