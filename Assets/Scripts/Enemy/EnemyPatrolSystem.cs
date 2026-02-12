using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Random = Unity.Mathematics.Random;

/// <summary>
/// 巡逻系统：支持直线巡逻、圆形随机巡逻、动画曲线路径三种模式
/// 仅作用于有 PatrolBehaviorTag 的敌人
/// </summary>
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(EnemyAttackSystem))]
[BurstCompile]
public partial struct EnemyPatrolSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PatrolBehaviorTag>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var deltaTime = SystemAPI.Time.DeltaTime;
        var elapsedTime = (float)SystemAPI.Time.ElapsedTime;

        // 先处理巡逻状态初始化（出生点记录）
        foreach (
            var (patrolState, transform) in SystemAPI
                .Query<RefRW<PatrolState>, RefRO<LocalTransform>>()
                .WithAll<PatrolBehaviorTag>()
        )
        {
            // 出生点为 0 表示还没初始化
            if (
                math.lengthsq(patrolState.ValueRO.SpawnOrigin) < 0.001f
                && math.lengthsq(transform.ValueRO.Position) > 0.001f
            )
            {
                patrolState.ValueRW.SpawnOrigin = transform.ValueRO.Position;
                // 直线巡逻终点转换为世界坐标
                patrolState.ValueRW.PatrolLineEndWorld =
                    transform.ValueRO.Position + patrolState.ValueRO.PatrolLineEndWorld;
            }
        }

        state.Dependency = new PatrolUpdateJob
        {
            DeltaTime = deltaTime,
            ElapsedTime = elapsedTime,
        }.ScheduleParallel(state.Dependency);

        state.Dependency = new PatrolCurveJob { DeltaTime = deltaTime }.ScheduleParallel(
            state.Dependency
        );
    }
}

/// <summary>
/// 直线巡逻和圆形随机巡逻
/// </summary>
[BurstCompile]
[WithAll(typeof(PatrolBehaviorTag))]
[WithNone(typeof(PatrolCurveSamples))]
public partial struct PatrolUpdateJob : IJobEntity
{
    public float DeltaTime;
    public float ElapsedTime;

    void Execute(
        Entity entity,
        ref PatrolState patrol,
        ref CharacterMoveDirection direction,
        in LocalTransform transform,
        in EnemyDefinitionReference defRef
    )
    {
        ref var def = ref defRef.Value.Value;
        var patrolMode = def.PatrolMode;

        if (patrolMode == (byte)PatrolModeEnum.Linear)
        {
            ExecuteLinearPatrol(ref patrol, ref direction, in transform, ref def);
        }
        else if (patrolMode == (byte)PatrolModeEnum.CircularRandom)
        {
            ExecuteCircularRandomPatrol(entity, ref patrol, ref direction, in transform, ref def);
        }
    }

    void ExecuteLinearPatrol(
        ref PatrolState patrol,
        ref CharacterMoveDirection direction,
        in LocalTransform transform,
        ref EnemyDefinitionBlob def
    )
    {
        if (!patrol.HasTarget)
        {
            // 在起点和终点之间来回切换
            var distToStart = math.distancesq(transform.Position, patrol.SpawnOrigin);
            var distToEnd = math.distancesq(transform.Position, patrol.PatrolLineEndWorld);
            patrol.CurrentTarget =
                distToStart < distToEnd ? patrol.PatrolLineEndWorld : patrol.SpawnOrigin;
            patrol.HasTarget = true;
            patrol.WaitTimer = 0f;
        }

        // 等待计时
        if (patrol.WaitTimer > 0f)
        {
            patrol.WaitTimer -= DeltaTime;
            direction.Value = float2.zero;
            return;
        }

        var vectorToTarget = patrol.CurrentTarget - transform.Position;
        var distSq = math.lengthsq(vectorToTarget.xz);

        if (distSq < 0.5f)
        {
            // 到达目标点，切换目标并等待
            patrol.CurrentTarget =
                math.distancesq(patrol.CurrentTarget, patrol.SpawnOrigin) < 0.5f
                    ? patrol.PatrolLineEndWorld
                    : patrol.SpawnOrigin;
            patrol.WaitTimer = def.PatrolWaitTime;
            direction.Value = float2.zero;
        }
        else
        {
            direction.Value = math.normalizesafe(vectorToTarget.xz);
        }
    }

    void ExecuteCircularRandomPatrol(
        Entity entity,
        ref PatrolState patrol,
        ref CharacterMoveDirection direction,
        in LocalTransform transform,
        ref EnemyDefinitionBlob def
    )
    {
        if (!patrol.HasTarget)
        {
            // 以出生点为圆心，随机选择一个巡逻目标
            var seed = (uint)(entity.Index + 1) + (uint)(ElapsedTime * 1000f);
            var rng = Random.CreateFromIndex(seed);
            var angle = rng.NextFloat(0f, math.TAU);
            var radius = rng.NextFloat(0.5f, def.PatrolRadius);
            patrol.CurrentTarget =
                patrol.SpawnOrigin
                + new float3(math.cos(angle) * radius, 0f, math.sin(angle) * radius);
            patrol.HasTarget = true;
            patrol.WaitTimer = 0f;
        }

        // 等待计时
        if (patrol.WaitTimer > 0f)
        {
            patrol.WaitTimer -= DeltaTime;
            direction.Value = float2.zero;
            return;
        }

        var vectorToTarget = patrol.CurrentTarget - transform.Position;
        var distSq = math.lengthsq(vectorToTarget.xz);

        if (distSq < 0.5f)
        {
            patrol.HasTarget = false;
            patrol.WaitTimer = def.PatrolWaitTime;
            direction.Value = float2.zero;
        }
        else
        {
            direction.Value = math.normalizesafe(vectorToTarget.xz);
        }
    }
}

/// <summary>
/// 动画曲线路径巡逻（从 BlobAsset 采样点插值）
/// </summary>
[BurstCompile]
[WithAll(typeof(PatrolBehaviorTag))]
public partial struct PatrolCurveJob : IJobEntity
{
    public float DeltaTime;

    void Execute(
        ref PatrolState patrol,
        ref CharacterMoveDirection direction,
        in LocalTransform transform,
        in EnemyDefinitionReference defRef,
        in PatrolCurveSamples curveSamples
    )
    {
        ref var def = ref defRef.Value.Value;
        if (def.PatrolCurveDuration <= 0f)
            return;

        patrol.CurveTime += DeltaTime;
        // 循环播放
        if (patrol.CurveTime > def.PatrolCurveDuration)
            patrol.CurveTime -= def.PatrolCurveDuration;

        float normalizedTime = patrol.CurveTime / def.PatrolCurveDuration;

        ref var samplesX = ref curveSamples.Value.Value.SamplesX;
        ref var samplesZ = ref curveSamples.Value.Value.SamplesZ;
        int sampleCount = samplesX.Length;

        // 从采样点插值
        float indexF = normalizedTime * (sampleCount - 1);
        int indexLow = (int)math.floor(indexF);
        int indexHigh = math.min(indexLow + 1, sampleCount - 1);
        float frac = indexF - indexLow;

        float curveX = math.lerp(samplesX[indexLow], samplesX[indexHigh], frac);
        float curveZ = math.lerp(samplesZ[indexLow], samplesZ[indexHigh], frac);

        // 目标位置 = 出生点 + 曲线偏移
        var targetPos = patrol.SpawnOrigin + new float3(curveX, 0f, curveZ);
        var vectorToTarget = targetPos - transform.Position;

        if (math.lengthsq(vectorToTarget.xz) > 0.01f)
        {
            direction.Value = math.normalizesafe(vectorToTarget.xz);
        }
        else
        {
            direction.Value = float2.zero;
        }
    }
}
