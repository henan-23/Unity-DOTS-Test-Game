using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;

public struct DestroyEntityFlag : IComponentData, IEnableableComponent { }

[UpdateInGroup(typeof(SimulationSystemGroup), OrderLast = true)]
[UpdateBefore(typeof(EndSimulationEntityCommandBufferSystem))]
public partial struct DestroyEntitySystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var endEcbSystem =
            SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
        var endEcb = endEcbSystem.CreateCommandBuffer(state.WorldUnmanaged);
        var beginEcbSystem =
            SystemAPI.GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>();
        var beginEcb = beginEcbSystem.CreateCommandBuffer(state.WorldUnmanaged);

        foreach (var (_, entity) in SystemAPI.Query<DestroyEntityFlag>().WithEntityAccess())
        {
            if (SystemAPI.HasComponent<PlayerTag>(entity))
            {
                GameUIController.Instance.ShowGameOverUI();
            }
            if (SystemAPI.HasComponent<ExpBallPrefab>(entity))
            {
                var ExpBallPrefab = SystemAPI.GetComponent<ExpBallPrefab>(entity).Value;
                var newExpBall = beginEcb.Instantiate(ExpBallPrefab);

                var spawnPosition = SystemAPI.GetComponent<LocalToWorld>(entity).Position;
                beginEcb.SetComponent(newExpBall, LocalTransform.FromPosition(spawnPosition));
            }

            endEcb.DestroyEntity(entity);
        }
    }
}
