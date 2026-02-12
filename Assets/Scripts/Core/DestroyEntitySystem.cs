using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public struct DestroyEntityFlag : IComponentData, IEnableableComponent { }

[UpdateInGroup(typeof(SimulationSystemGroup), OrderLast = true)]
[UpdateAfter(typeof(TransformSystemGroup))]
[UpdateBefore(typeof(EndSimulationEntityCommandBufferSystem))]
public partial struct DestroyEntitySystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var endEcb = SystemAPI
            .GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged);
        var beginEcb = SystemAPI
            .GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged);

        // 获取掉落预制体注册表（主线程，数据量极小）
        var dropRegistry = default(NativeArray<DropPrefabEntry>);
        bool hasDropRegistry = false;

        foreach (
            var (_, spawnerEntity) in SystemAPI
                .Query<RefRO<EnemySpawnerConfig>>()
                .WithEntityAccess()
        )
        {
            if (SystemAPI.HasBuffer<DropPrefabEntry>(spawnerEntity))
            {
                dropRegistry = SystemAPI
                    .GetBuffer<DropPrefabEntry>(spawnerEntity)
                    .ToNativeArray(Allocator.TempJob);
                hasDropRegistry = true;
                break;
            }
        }

        // 并行处理敌人掉落物生成
        if (hasDropRegistry)
        {
            state.Dependency = new ProcessEnemyDropsJob
            {
                DropRegistry = dropRegistry,
                Ecb = beginEcb.AsParallelWriter(),
                ElapsedTime = SystemAPI.Time.ElapsedTime,
            }.ScheduleParallel(state.Dependency);
        }

        // 并行销毁所有标记的实体
        state.Dependency = new DestroyFlaggedEntitiesJob
        {
            Ecb = endEcb.AsParallelWriter(),
        }.ScheduleParallel(state.Dependency);

        // Job 完成后释放临时数组
        if (hasDropRegistry)
            dropRegistry.Dispose(state.Dependency);
    }
}

/// 处理被销毁敌人的掉落物生成（并行）
[BurstCompile]
public partial struct ProcessEnemyDropsJob : IJobEntity
{
    [ReadOnly]
    public NativeArray<DropPrefabEntry> DropRegistry;
    public EntityCommandBuffer.ParallelWriter Ecb;
    public double ElapsedTime;

    // in DestroyEntityFlag 只匹配 flag 被启用的实体
    // EnemyDefinitionReference + LocalToWorld 确保只处理有这些组件的敌人
    void Execute(
        Entity entity,
        [ChunkIndexInQuery] int sortKey,
        in DestroyEntityFlag _,
        in EnemyDefinitionReference defRef,
        in LocalToWorld ltw
    )
    {
        ref var def = ref defRef.Value.Value;
        var spawnPosition = ltw.Position;

        var seed = (uint)entity.Index + (uint)(ElapsedTime * 1000);
        var random = Random.CreateFromIndex(seed);

        int dropCount = def.DropRates.Length;
        for (int i = 0; i < dropCount && i < DropRegistry.Length; i++)
        {
            var prefab = DropRegistry[i].Prefab;
            if (prefab == Entity.Null)
                continue;

            float rate = def.DropRates[i];
            if (rate <= 0f)
                continue;

            if (random.NextFloat() < rate)
            {
                var dropEntity = Ecb.Instantiate(sortKey, prefab);
                var dropPos = spawnPosition;
                dropPos.y += 0.5f;
                Ecb.SetComponent(sortKey, dropEntity, LocalTransform.FromPosition(dropPos));
            }
        }
    }
}

/// 销毁所有启用了 DestroyEntityFlag 的实体（并行）
[BurstCompile]
public partial struct DestroyFlaggedEntitiesJob : IJobEntity
{
    public EntityCommandBuffer.ParallelWriter Ecb;

    void Execute(Entity entity, [ChunkIndexInQuery] int sortKey, in DestroyEntityFlag _)
    {
        Ecb.DestroyEntity(sortKey, entity);
    }
}
