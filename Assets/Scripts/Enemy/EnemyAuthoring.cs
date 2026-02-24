using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public struct EnemyTag : IComponentData { }

public struct EnemyCooldownExpirationTimeStep : IComponentData, IEnableableComponent
{
    public double Value;
}

[RequireComponent(typeof(CharacterAuthoring))]
public class EnemyAuthoring : MonoBehaviour
{
    [Header("敌人定义")]
    [Tooltip("引用 EnemyDefinitionSO 配置")]
    public EnemyDefinitionSO Definition;

    // 采样精度
    private const int CurveSampleCount = 64;

    private class Baker : Baker<EnemyAuthoring>
    {
        public override void Bake(EnemyAuthoring authoring)
        {
            if (authoring.Definition == null)
            {
                Debug.LogError($"EnemyAuthoring 缺少 Definition 引用: {authoring.name}");
                return;
            }

            var entity = GetEntity(TransformUsageFlags.Dynamic);
            var def = authoring.Definition;

            AddComponent<EnemyTag>(entity);

            // 创建 BlobAsset
            var blobBuilder = new BlobBuilder(Allocator.Temp);
            ref var blobData = ref blobBuilder.ConstructRoot<EnemyDefinitionBlob>();
            blobData.MaxHealth = def.MaxHealth;
            blobData.MoveSpeed = def.MoveSpeed;
            blobData.AttackDamage = def.AttackDamage;
            blobData.AttackCooldown = def.AttackCooldown;
            blobData.AttackDistanceSq = def.AttackDistance * def.AttackDistance;
            blobData.SeparationRadius = def.SeparationRadius;
            blobData.SeparationWeight = def.SeparationWeight;

            // 掉落率 BlobArray，按 DropType 枚举索引
            int dropTypeCount = (int)DropType.Count;
            var dropRates = blobBuilder.Allocate(ref blobData.DropRates, dropTypeCount);
            for (int i = 0; i < dropTypeCount; i++)
                dropRates[i] = 0f;

            if (def.DropTable != null)
            {
                foreach (var entry in def.DropTable)
                {
                    int idx = (int)entry.Type;
                    if (idx >= 0 && idx < dropTypeCount)
                        dropRates[idx] = entry.DropRate;
                }
            }

            // 远程攻击参数
            blobData.ProjectileSpeed = def.ProjectileSpeed;
            blobData.RangedAttackRangeSq = def.RangedAttackRange * def.RangedAttackRange;
            blobData.KeepDistanceSq = def.KeepDistanceFromPlayer * def.KeepDistanceFromPlayer;
            blobData.RangedSpreadAngle = math.radians(def.RangedSpreadAngle);
            blobData.RangedBulletCount = def.RangedBulletCount;

            // 巡逻参数
            blobData.PatrolMode = (byte)def.PatrolMode;
            blobData.PatrolRadius = def.PatrolRadius;
            blobData.PatrolWaitTime = def.PatrolWaitTime;
            blobData.PatrolCurveDuration = def.PatrolCurveDuration;

            var blobRef = blobBuilder.CreateBlobAssetReference<EnemyDefinitionBlob>(
                Allocator.Persistent
            );
            AddBlobAsset(ref blobRef, out _);
            AddComponent(entity, new EnemyDefinitionReference { Value = blobRef });
            blobBuilder.Dispose();

            // 冷却组件
            AddComponent<EnemyCooldownExpirationTimeStep>(entity);
            SetComponentEnabled<EnemyCooldownExpirationTimeStep>(entity, false);

            // 根据 SO 配置添加行为标签
            if (def.ChasePlayer)
                AddComponent<ChasePlayerTag>(entity);
            if (def.MeleeAttack)
                AddComponent<MeleeAttackTag>(entity);

            if (def.RangedAttack)
            {
                AddComponent<RangedAttackTag>(entity);
                if (def.ProjectilePrefab != null)
                {
                    AddComponent(
                        entity,
                        new RangedProjectilePrefab
                        {
                            Value = GetEntity(def.ProjectilePrefab, TransformUsageFlags.Dynamic),
                        }
                    );
                }
            }

            if (def.Patrol)
            {
                AddComponent<PatrolBehaviorTag>(entity);
                AddComponent(
                    entity,
                    new PatrolState
                    {
                        SpawnOrigin = float3.zero,
                        CurrentTarget = float3.zero,
                        WaitTimer = 0f,
                        HasTarget = false,
                        CurveTime = 0f,
                        PatrolLineEndWorld = new float3(
                            def.PatrolLineEndOffset.x,
                            def.PatrolLineEndOffset.y,
                            def.PatrolLineEndOffset.z
                        ),
                    }
                );

                if (def.PatrolMode == PatrolModeEnum.AnimationCurve)
                {
                    var curveBuilder = new BlobBuilder(Allocator.Temp);
                    ref var curveBlob = ref curveBuilder.ConstructRoot<PatrolCurveBlobData>();

                    var samplesX = curveBuilder.Allocate(ref curveBlob.SamplesX, CurveSampleCount);
                    var samplesZ = curveBuilder.Allocate(ref curveBlob.SamplesZ, CurveSampleCount);

                    for (int i = 0; i < CurveSampleCount; i++)
                    {
                        float t = (float)i / (CurveSampleCount - 1);
                        samplesX[i] = def.PatrolCurveX.Evaluate(t);
                        samplesZ[i] = def.PatrolCurveZ.Evaluate(t);
                    }

                    var curveRef = curveBuilder.CreateBlobAssetReference<PatrolCurveBlobData>(
                        Allocator.Persistent
                    );
                    AddBlobAsset(ref curveRef, out _);
                    AddComponent(entity, new PatrolCurveSamples { Value = curveRef });
                    curveBuilder.Dispose();
                }
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (Definition == null)
            return;

#if UNITY_EDITOR
        Handles.color = Color.red;
        Handles.DrawWireDisc(transform.position, Vector3.up, Definition.AttackDistance);

        Handles.color = Color.yellow;
        Handles.DrawWireDisc(transform.position, Vector3.up, Definition.SeparationRadius);

        if (Definition.RangedAttack)
        {
            Handles.color = Color.cyan;
            Handles.DrawWireDisc(transform.position, Vector3.up, Definition.RangedAttackRange);
        }

        if (Definition.Patrol)
        {
            Handles.color = Color.green;
            Handles.DrawWireDisc(transform.position, Vector3.up, Definition.PatrolRadius);
        }
#endif
    }
}

[BurstCompile]
public partial struct EnemyMoveToPlayerSystem : ISystem
{
    // 持久化的哈希表，每帧清空重建，避免反复分配/释放内存
    private NativeParallelMultiHashMap<int, SpatialHashEntry> _spatialHashMap;

    // 网格边长，必须 >= 所有敌人中最大的 SeparationRadius
    // 这样查 3×3 邻居格子就能覆盖分离半径内的所有敌人
    private const float CellSize = 3f;

    public void OnCreate(ref SystemState state)
    {
        // 初始容量 1024，后续按需扩容
        _spatialHashMap = new NativeParallelMultiHashMap<int, SpatialHashEntry>(
            1024,
            Allocator.Persistent
        );
        state.RequireForUpdate<PlayerTag>();
        state.RequireForUpdate<EnemyTag>();
    }

    public void OnDestroy(ref SystemState state)
    {
        if (_spatialHashMap.IsCreated)
            _spatialHashMap.Dispose();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var playerEntity = SystemAPI.GetSingletonEntity<PlayerTag>();
        var playerPosition = SystemAPI.GetComponent<LocalTransform>(playerEntity).Position.xz;
        var deltaTime = SystemAPI.Time.DeltaTime;

        // 统计敌人数量，确保哈希表容量足够（负载因子 ~0.5 减少冲突）
        var enemyQuery = SystemAPI.QueryBuilder().WithAll<EnemyTag, LocalTransform>().Build();
        int enemyCount = enemyQuery.CalculateEntityCount();

        // 清空上一帧数据（保留已分配的内存，避免反复 malloc/free）
        _spatialHashMap.Clear();
        if (_spatialHashMap.Capacity < enemyCount * 2)
            _spatialHashMap.Capacity = enemyCount * 2;

        // 阶段1：并行构建空间哈希表
        state.Dependency = new BuildSpatialHashJob
        {
            HashMap = _spatialHashMap.AsParallelWriter(),
            CellSize = CellSize,
        }.ScheduleParallel(state.Dependency);

        // 阶段2：并行移动敌人（哈希表构建完成后才执行，通过 state.Dependency 链保证顺序）
        state.Dependency = new EnemyMoveToPlayerJob
        {
            PlayerPosition = playerPosition,
            SpatialHashMap = _spatialHashMap,
            CellSize = CellSize,
            DeltaTime = deltaTime,
            RangedAttackTagLookup = SystemAPI.GetComponentLookup<RangedAttackTag>(true),
            MeleeAttackTagLookup = SystemAPI.GetComponentLookup<MeleeAttackTag>(true),
        }.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
[WithAll(typeof(EnemyTag), typeof(ChasePlayerTag))]
public partial struct EnemyMoveToPlayerJob : IJobEntity
{
    public float2 PlayerPosition;

    // 只读引用哈希表，多个工作线程可以安全地同时读
    [ReadOnly]
    public NativeParallelMultiHashMap<int, SpatialHashEntry> SpatialHashMap;

    public float CellSize;
    public float DeltaTime;

    [ReadOnly]
    public ComponentLookup<RangedAttackTag> RangedAttackTagLookup;

    [ReadOnly]
    public ComponentLookup<MeleeAttackTag> MeleeAttackTagLookup;

    private void Execute(
        Entity entity,
        ref CharacterMoveDirection direction,
        in LocalTransform transform,
        in EnemyDefinitionReference defRef
    )
    {
        ref var def = ref defRef.Value.Value;
        var vectorToPlayer = PlayerPosition - transform.Position.xz;
        var distSqToPlayer = math.lengthsq(vectorToPlayer);
        var targetDirection = math.normalizesafe(vectorToPlayer);
        var separationVector = float3.zero;

        // 纯远程敌人（有 RangedAttackTag，无 MeleeAttackTag）需要保持距离
        bool isRangedOnly =
            RangedAttackTagLookup.HasComponent(entity)
            && !MeleeAttackTagLookup.HasComponent(entity);

        if (isRangedOnly && def.KeepDistanceSq > 0f)
        {
            // 80% 理想距离以内：后退
            float innerThresholdSq = def.KeepDistanceSq * 0.64f;
            if (distSqToPlayer < innerThresholdSq)
            {
                targetDirection = -targetDirection;
            }
            // 处于理想距离附近（80%-100%）：停下
            else if (distSqToPlayer < def.KeepDistanceSq)
            {
                targetDirection = float2.zero;
            }
            // 超出理想距离：正常靠近（targetDirection 保持不变）
        }

        // 计算当前实体所在的网格坐标
        var cell = SpatialHash.GetCell(transform.Position, CellSize);
        var separationRadiusSq = def.SeparationRadius * def.SeparationRadius;

        // 遍历周围 3×3 = 9 个网格，查找邻居
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                var neighborHash = SpatialHash.Hash(cell.x + dx, cell.y + dz);

                if (!SpatialHashMap.TryGetFirstValue(neighborHash, out var entry, out var iterator))
                    continue;

                do
                {
                    if (entry.Entity == entity)
                        continue;

                    var dirFromNeighbor = transform.Position - entry.Position;
                    var distSq = math.lengthsq(dirFromNeighbor);

                    if (distSq > float.Epsilon && distSq < separationRadiusSq)
                    {
                        float distance = math.sqrt(distSq);
                        float strength =
                            def.SeparationWeight * (1.0f - distance / def.SeparationRadius);
                        separationVector += math.normalizesafe(dirFromNeighbor) * strength;
                    }
                } while (SpatialHashMap.TryGetNextValue(out entry, ref iterator));
            }
        }

        // 合并追踪方向和分离向量
        var finalDirection3D =
            new float3(targetDirection.x, 0, targetDirection.y) + separationVector;
        var finalDirection2D = math.normalizesafe(finalDirection3D.xz);

        if (math.lengthsq(vectorToPlayer) > 0.01f)
        {
            if (math.lengthsq(direction.Value) < 0.01f)
            {
                direction.Value = finalDirection2D;
            }
            else
            {
                direction.Value = math.lerp(
                    direction.Value,
                    finalDirection2D,
                    math.saturate(15.0f * DeltaTime)
                );
            }
        }
        else
        {
            direction.Value = float2.zero;
        }
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[BurstCompile]
public partial struct EnemyAttackSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerTag>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var elaspedTime = SystemAPI.Time.ElapsedTime;

        // 处理冷却时间恢复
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

        var playerEntity = SystemAPI.GetSingletonEntity<PlayerTag>();
        var playerPosition = SystemAPI.GetComponent<LocalTransform>(playerEntity).Position;
        var damageBufferLookup = SystemAPI.GetBufferLookup<DamageThisFrame>();

        var attackJob = new EnemyAttackJob
        {
            PlayerEntity = playerEntity,
            PlayerPosition = playerPosition,
            DamageBufferLookup = damageBufferLookup,
            ElaspedTime = elaspedTime,
        };

        state.Dependency = attackJob.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
[WithAll(typeof(EnemyTag), typeof(MeleeAttackTag))]
public partial struct EnemyAttackJob : IJobEntity
{
    public Entity PlayerEntity;
    public float3 PlayerPosition;

    [NativeDisableParallelForRestriction]
    public BufferLookup<DamageThisFrame> DamageBufferLookup;
    public double ElaspedTime;

    void Execute(
        Entity entity,
        in LocalTransform transform,
        in EnemyDefinitionReference defRef,
        ref EnemyCooldownExpirationTimeStep cooldown,
        EnabledRefRW<EnemyCooldownExpirationTimeStep> cooldownEnabled
    )
    {
        ref var def = ref defRef.Value.Value;

        if (!cooldownEnabled.ValueRO)
        {
            if (math.distancesq(transform.Position, PlayerPosition) <= def.AttackDistanceSq)
            {
                var playerDamageBuffer = DamageBufferLookup[PlayerEntity];
                playerDamageBuffer.Add(new DamageThisFrame { Value = def.AttackDamage });

                cooldown.Value = ElaspedTime + def.AttackCooldown;
                cooldownEnabled.ValueRW = true;
            }
        }
    }
}

[Unity.Burst.BurstCompile]
public partial struct EnemyCountUpdateSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<EnemyTag>();
        state.RequireForUpdate<UIEventData>();
    }

    [Unity.Burst.BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var enemyQuery = SystemAPI.QueryBuilder().WithAll<EnemyTag>().Build();
        int enemyCount = enemyQuery.CalculateEntityCount();

        var uiData = SystemAPI.GetSingletonRW<UIEventData>();
        uiData.ValueRW.EnemyCount = enemyCount;
        uiData.ValueRW.ShouldUpdateEnemyUI = true;
    }
}
