using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using Random = Unity.Mathematics.Random;

public struct EnemySpawnData : IComponentData
{
    public Entity EnemyPrefab;
    public float BaseSpawnInterval;      // 基础生成间隔
    public float MinSpawnInterval;       // 最小生成间隔
    public float IntervalDecreaseRate;   // 间隔减少速率（每秒减少多少）
    public float SpawnDistance;
}

public struct EnemySpawnState : IComponentData
{
    public float SpawnTimer;
    public float CurrentInterval;        // 当前生成间隔
    public float GameTime;               // 游戏时间
    public Random Random;
}

public class EnemySpawnerAuthoring : MonoBehaviour
{
    public GameObject EnemyPrefab;
    
    [Header("生成间隔")]
    public float BaseSpawnInterval = 2f;
    [Tooltip("生成间隔最小值")]
    public float MinSpawnInterval = 0.3f;
    [Tooltip("每秒减少的间隔时间")]
    public float IntervalDecreaseRate = 0.01f;
    
    [Header("生成距离")]
    public float SpawnDistance = 15f;
    public uint RandomSeed = 1;

    private class Baker : Baker<EnemySpawnerAuthoring>
    {
        public override void Bake(EnemySpawnerAuthoring authoring)
        {
            var entity = GetEntity(authoring, TransformUsageFlags.None);
            AddComponent(
                entity,
                new EnemySpawnData
                {
                    EnemyPrefab = GetEntity(authoring.EnemyPrefab, TransformUsageFlags.Dynamic),
                    BaseSpawnInterval = authoring.BaseSpawnInterval,
                    MinSpawnInterval = authoring.MinSpawnInterval,
                    IntervalDecreaseRate = authoring.IntervalDecreaseRate,
                    SpawnDistance = authoring.SpawnDistance,
                }
            );
            AddComponent(
                entity,
                new EnemySpawnState
                {
                    SpawnTimer = 0f,
                    CurrentInterval = authoring.BaseSpawnInterval,
                    GameTime = 0f,
                    Random = Random.CreateFromIndex(authoring.RandomSeed),
                }
            );
        }
    }
}

public partial struct EnemySpawnSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerTag>();
        state.RequireForUpdate<BeginInitializationEntityCommandBufferSystem.Singleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var deltaTime = SystemAPI.Time.DeltaTime;
        var ecbSystem =
            SystemAPI.GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>();
        var ecb = ecbSystem.CreateCommandBuffer(state.WorldUnmanaged);

        var playerEntity = SystemAPI.GetSingletonEntity<PlayerTag>();
        var playerPosition = SystemAPI.GetComponent<LocalTransform>(playerEntity).Position;

        foreach (
            var (spawnState, spawnData) in SystemAPI.Query<RefRW<EnemySpawnState>, EnemySpawnData>()
        )
        {
            // 更新游戏时间
            spawnState.ValueRW.GameTime += deltaTime;
            
            // 计算当前生成间隔（随时间减少）
            float newInterval = spawnData.BaseSpawnInterval - 
                                (spawnState.ValueRO.GameTime * spawnData.IntervalDecreaseRate);
            spawnState.ValueRW.CurrentInterval = math.max(newInterval, spawnData.MinSpawnInterval);

            spawnState.ValueRW.SpawnTimer -= deltaTime;
            if (spawnState.ValueRO.SpawnTimer > 0)
                continue;
            spawnState.ValueRW.SpawnTimer = spawnState.ValueRO.CurrentInterval;

            var newEnemy = ecb.Instantiate(spawnData.EnemyPrefab);
            var spawnAngle = spawnState.ValueRW.Random.NextFloat(0f, math.TAU);
            var spawnPoint = new float3
            {
                x = math.sin(spawnAngle),
                y = 0f,
                z = math.cos(spawnAngle),
            };
            spawnPoint *= spawnData.SpawnDistance;
            spawnPoint += playerPosition;

            ecb.SetComponent(newEnemy, LocalTransform.FromPosition(spawnPoint));
        }
    }
}

