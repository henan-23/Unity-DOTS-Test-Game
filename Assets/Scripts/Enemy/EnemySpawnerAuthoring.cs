using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using Random = Unity.Mathematics.Random;

/// <summary>
/// 每种敌人的生成 entry
/// </summary>
public struct EnemySpawnEntry : IBufferElementData
{
    public Entity EnemyPrefab;
    public float BaseSpawnInterval;
    public float MinSpawnInterval;
    public float IntervalDecreaseRate;
    public float CurrentInterval;
    public float SpawnTimer;
}

/// <summary>
/// 掉落物预制体注册表，按 DropType 索引查找预制体
/// </summary>
public struct DropPrefabEntry : IBufferElementData
{
    public Entity Prefab;
}

/// <summary>
/// Spawner 全局配置
/// </summary>
public struct EnemySpawnerConfig : IComponentData
{
    public float SpawnDistance;
    public float GameTime;
    public Random Random;
}

public class EnemySpawnerAuthoring : MonoBehaviour
{
    [Tooltip("多种敌人的定义，每种有独立的预制体和生成间隔")]
    public EnemyDefinitionSO[] EnemyDefinitions;

    [Header("生成距离")]
    public float SpawnDistance = 15f;
    public uint RandomSeed = 1;

    [Header("掉落物预制体（统一配置，索引对应 DropType 枚举）")]
    [Tooltip("所有敌人共享的掉落物预制体列表")]
    public DropPrefabConfig[] DropPrefabs = Array.Empty<DropPrefabConfig>();

    private class Baker : Baker<EnemySpawnerAuthoring>
    {
        public override void Bake(EnemySpawnerAuthoring authoring)
        {
            if (authoring.EnemyDefinitions == null || authoring.EnemyDefinitions.Length == 0)
            {
                Debug.LogError("EnemySpawnerAuthoring 缺少 EnemyDefinitions 配置");
                return;
            }

            var entity = GetEntity(authoring, TransformUsageFlags.None);

            AddComponent(
                entity,
                new EnemySpawnerConfig
                {
                    SpawnDistance = authoring.SpawnDistance,
                    GameTime = 0f,
                    Random = Random.CreateFromIndex(authoring.RandomSeed),
                }
            );

            // 生成 entry buffer
            var spawnBuffer = AddBuffer<EnemySpawnEntry>(entity);
            foreach (var def in authoring.EnemyDefinitions)
            {
                if (def == null || def.EnemyPrefab == null)
                {
                    Debug.LogWarning("EnemyDefinitionSO 为空或缺少预制体，跳过");
                    continue;
                }

                spawnBuffer.Add(
                    new EnemySpawnEntry
                    {
                        EnemyPrefab = GetEntity(def.EnemyPrefab, TransformUsageFlags.Dynamic),
                        BaseSpawnInterval = def.BaseSpawnInterval,
                        MinSpawnInterval = def.MinSpawnInterval,
                        IntervalDecreaseRate = def.IntervalDecreaseRate,
                        CurrentInterval = def.BaseSpawnInterval,
                        SpawnTimer = 0f,
                    }
                );
            }

            // 掉落预制体注册表，按 DropType 索引存储
            int dropTypeCount = (int)DropType.Count;
            var dropBuffer = AddBuffer<DropPrefabEntry>(entity);
            dropBuffer.Length = dropTypeCount;
            for (int i = 0; i < dropTypeCount; i++)
                dropBuffer[i] = new DropPrefabEntry { Prefab = Entity.Null };

            if (authoring.DropPrefabs != null)
            {
                foreach (var config in authoring.DropPrefabs)
                {
                    if (config.Prefab == null)
                        continue;
                    int idx = (int)config.Type;
                    if (idx >= 0 && idx < dropTypeCount)
                    {
                        dropBuffer[idx] = new DropPrefabEntry
                        {
                            Prefab = GetEntity(config.Prefab, TransformUsageFlags.Dynamic),
                        };
                    }
                }
            }
        }
    }
}

/// <summary>
/// Inspector 上配置掉落物预制体
/// </summary>
[Serializable]
public class DropPrefabConfig
{
    public DropType Type;
    public GameObject Prefab;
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
            var (config, entity) in SystemAPI.Query<RefRW<EnemySpawnerConfig>>().WithEntityAccess()
        )
        {
            config.ValueRW.GameTime += deltaTime;
            var gameTime = config.ValueRO.GameTime;

            var entries = SystemAPI.GetBuffer<EnemySpawnEntry>(entity);

            for (int i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];

                // 随时间缩短生成间隔
                float newInterval =
                    entry.BaseSpawnInterval - (gameTime * entry.IntervalDecreaseRate);
                entry.CurrentInterval = math.max(newInterval, entry.MinSpawnInterval);

                entry.SpawnTimer -= deltaTime;
                if (entry.SpawnTimer > 0)
                {
                    entries[i] = entry;
                    continue;
                }
                entry.SpawnTimer = entry.CurrentInterval;

                var newEnemy = ecb.Instantiate(entry.EnemyPrefab);
                var spawnAngle = config.ValueRW.Random.NextFloat(0f, math.TAU);
                var spawnPoint = new float3
                {
                    x = math.sin(spawnAngle),
                    y = 0f,
                    z = math.cos(spawnAngle),
                };
                spawnPoint *= config.ValueRO.SpawnDistance;
                spawnPoint += playerPosition;

                ecb.SetComponent(newEnemy, LocalTransform.FromPosition(spawnPoint));
                entries[i] = entry;
            }
        }
    }
}
