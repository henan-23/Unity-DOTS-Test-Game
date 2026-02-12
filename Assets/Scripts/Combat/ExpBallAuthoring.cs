using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using UnityEngine;

public struct ExpBallTag : IComponentData { }

public class ExpBallAuthoring : MonoBehaviour
{
    private class Baker : Baker<ExpBallAuthoring>
    {
        public override void Bake(ExpBallAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<ExpBallTag>(entity);
            AddComponent<BillboardTag>(entity);
            AddComponent<DestroyEntityFlag>(entity);
            SetComponentEnabled<DestroyEntityFlag>(entity, false);
        }
    }
}

[BurstCompile]
public partial struct CollectExpBallSystem : ISystem
{
    public void OnCreate(ref SystemState state) { }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var newCollectJob = new CollectExpBallJob
        {
            ExpBallLookup = SystemAPI.GetComponentLookup<ExpBallTag>(),
            ExpBallCollectedLookup = SystemAPI.GetComponentLookup<ExpBallsCollectedCount>(),
            DestroyEntityLookup = SystemAPI.GetComponentLookup<DestroyEntityFlag>(),
            UpdateExpUIFlagLookup = SystemAPI.GetComponentLookup<UpdateExpBallUIFlag>(),
        };

        var simulationSingleton = SystemAPI.GetSingleton<SimulationSingleton>();
        state.Dependency = newCollectJob.Schedule(simulationSingleton, state.Dependency);
    }

    public void OnDestroy(ref SystemState state) { }
}

[BurstCompile]
public struct CollectExpBallJob : ITriggerEventsJob
{
    [ReadOnly]
    public ComponentLookup<ExpBallTag> ExpBallLookup;
    public ComponentLookup<ExpBallsCollectedCount> ExpBallCollectedLookup;
    public ComponentLookup<DestroyEntityFlag> DestroyEntityLookup;
    public ComponentLookup<UpdateExpBallUIFlag> UpdateExpUIFlagLookup;

    public void Execute(TriggerEvent triggerEvent)
    {
        Entity expBallEntity;
        Entity playerEntity;

        if (
            ExpBallLookup.HasComponent(triggerEvent.EntityA)
            && ExpBallCollectedLookup.HasComponent(triggerEvent.EntityB)
        )
        {
            expBallEntity = triggerEvent.EntityA;
            playerEntity = triggerEvent.EntityB;
        }
        else if (
            ExpBallLookup.HasComponent(triggerEvent.EntityB)
            && ExpBallCollectedLookup.HasComponent(triggerEvent.EntityA)
        )
        {
            expBallEntity = triggerEvent.EntityB;
            playerEntity = triggerEvent.EntityA;
        }
        else
        {
            return;
        }

        var expBallCollected = ExpBallCollectedLookup[playerEntity];
        expBallCollected.Value += 1;
        ExpBallCollectedLookup[playerEntity] = expBallCollected;

        UpdateExpUIFlagLookup.SetComponentEnabled(playerEntity, true);

        DestroyEntityLookup.SetComponentEnabled(expBallEntity, true);
    }
}
