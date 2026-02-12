using Unity.Entities;
using Unity.Mathematics;

/// <summary>
/// 敌人行为标签组件，通过组合实现不同行为
/// </summary>

// 追踪玩家行为
public struct ChasePlayerTag : IComponentData { }

// 近战攻击行为
public struct MeleeAttackTag : IComponentData { }

// 远程攻击行为
public struct RangedAttackTag : IComponentData { }

// 巡逻行为
public struct PatrolBehaviorTag : IComponentData { }

// 远程攻击弹射物预制体引用
public struct RangedProjectilePrefab : IComponentData
{
    public Entity Value;
}

// 巡逻运行时状态
public struct PatrolState : IComponentData
{
    public float3 SpawnOrigin; // 出生点（圆形巡逻圆心、直线起点、曲线原点）
    public float3 CurrentTarget; // 当前巡逻目标点
    public float WaitTimer; // 到达目标后的等待计时
    public bool HasTarget; // 是否有有效的巡逻目标
    public float CurveTime; // 动画曲线当前时间
    public float3 PatrolLineEndWorld; // 直线巡逻终点（世界坐标）
}

// 巡逻曲线采样数据（BlobAsset 中存储曲线采样点）
public struct PatrolCurveSamples : IComponentData
{
    public BlobAssetReference<PatrolCurveBlobData> Value;
}

public struct PatrolCurveBlobData
{
    // X和Z各存储固定数量的采样点，运行时插值
    public BlobArray<float> SamplesX;
    public BlobArray<float> SamplesZ;
}
