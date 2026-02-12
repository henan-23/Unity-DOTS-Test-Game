using Unity.Burst;
using Unity.Entities;

[UpdateInGroup(typeof(SimulationSystemGroup), OrderLast = true)]
[UpdateBefore(typeof(EndSimulationEntityCommandBufferSystem))]
[UpdateAfter(typeof(DestroyEntitySystem))]
[BurstCompile]
public partial struct GameOverSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<UIEventData>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (
            var (_, entity) in SystemAPI
                .Query<DestroyEntityFlag>()
                .WithAll<PlayerTag>()
                .WithEntityAccess()
        )
        {
            var uiData = SystemAPI.GetSingletonRW<UIEventData>();
            uiData.ValueRW.ShouldShowGameOverUI = true;
        }
    }
}
