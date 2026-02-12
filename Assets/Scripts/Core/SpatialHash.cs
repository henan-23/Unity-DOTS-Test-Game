using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

/// 哈希表中的条目：一个实体的引用和位置
public struct SpatialHashEntry
{
    public Entity Entity;
    public float3 Position;
}

public static class SpatialHash
{
    // 两个大质数，用于将二维网格坐标映射为一维哈希值
    // 选择质数是为了让不同格子产生不同的哈希值，减少冲突
    private const int PrimeX = 15823;
    private const int PrimeZ = 9737333;

    /// 世界坐标 → 网格坐标
    /// 例如 cellSize=3, position=(7.5, 0, -2.1) → cell=(2, -1)
    public static int2 GetCell(float3 position, float cellSize)
    {
        return new int2(
            (int)math.floor(position.x / cellSize),
            (int)math.floor(position.z / cellSize)
        );
    }

    /// 网格坐标 → 一维哈希 key
    public static int Hash(int cellX, int cellZ)
    {
        return cellX * PrimeX + cellZ * PrimeZ;
    }
}

/// 构建空间哈希表的并行 Job
/// 遍历所有敌人，将每个敌人插入它所在网格对应的桶中
///
/// 【为什么用 ParallelWriter？】
/// 数百个敌人需要同时插入哈希表，ParallelWriter 允许多线程安全地并发写入，
/// 比单线程逐个插入快得多。
[BurstCompile]
[WithAll(typeof(EnemyTag))]
public partial struct BuildSpatialHashJob : IJobEntity
{
    public NativeParallelMultiHashMap<int, SpatialHashEntry>.ParallelWriter HashMap;
    public float CellSize;

    void Execute(Entity entity, in LocalTransform transform)
    {
        var cell = SpatialHash.GetCell(transform.Position, CellSize);
        var hash = SpatialHash.Hash(cell.x, cell.y);
        HashMap.Add(hash, new SpatialHashEntry { Entity = entity, Position = transform.Position });
    }
}
