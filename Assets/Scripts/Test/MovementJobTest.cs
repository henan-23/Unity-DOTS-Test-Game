using Unity.Burst; // 引入 Burst
using Unity.Collections;
using Unity.Jobs; // 引入 Job System
using Unity.Mathematics; // 引入 Mathematics
using UnityEngine;

public class MovementJobTest : MonoBehaviour
{
    // 定义 entity 数量：10万个！(普通 Update 跑 10 万个绝对只有几帧)
    const int EntityCount = 100000;

    // 数据容器
    NativeArray<float3> positions;
    NativeArray<float3> velocities;

    void Start()
    {
        // 初始化内存 (Persistent 表示长期存在)
        positions = new NativeArray<float3>(EntityCount, Allocator.Persistent);
        velocities = new NativeArray<float3>(EntityCount, Allocator.Persistent);

        // 随机初始化数据
        var random = new Unity.Mathematics.Random(1);
        for (int i = 0; i < EntityCount; i++)
        {
            positions[i] = random.NextFloat3(-100, 100);
            velocities[i] = random.NextFloat3Direction(); // 随机方向
        }
    }

    void Update()
    {
        // --- 核心逻辑开始 ---

        // 1. 创建 Job 实例
        // Job 是 struct，这里只是在填“任务单”的数据
        MovementJob job = new MovementJob
        {
            Positions = positions,
            Velocities = velocities,
            DeltaTime = Time.deltaTime,
        };

        // 2. 调度 (Schedule)
        // IJobParallelFor 需要知道你要跑多少次 (positions.Length)
        // 64 是 BatchCount (每批次处理多少个，由系统分配给线程，通常 32 或 64)
        JobHandle handle = job.Schedule(positions.Length, 64);

        // 3. 等待完成 (Complete)
        // 注意：在真正的 ECS 中，我们不会立马 Complete，而是依赖系统去等待。
        // 但现在为了演示，我们要强制主线程在这里死等，直到所有线程算完。
        handle.Complete();

        // --- 核心逻辑结束 ---

        Debug.Log($"Frame finished. Processed {EntityCount} entities.");
    }

    void OnDestroy()
    {
        // 记得释放内存！
        if (positions.IsCreated)
            positions.Dispose();
        if (velocities.IsCreated)
            velocities.Dispose();
    }
}

// --- 定义 Job ---
// [BurstCompile]: 告诉 Unity 用黑科技编译这个 struct
// IJobParallelFor: 表示这个任务可以拆分成无数份并行处理 (适用于数组遍历)
[BurstCompile]
public struct MovementJob : IJobParallelFor
{
    // 这里的数组必须用 NativeArray
    // 默认情况下 Job 里的容器是“只读”的，如果我们要写，不需要额外标签
    // 但如果只读，建议加上 [ReadOnly] 提升性能
    public NativeArray<float3> Positions;

    [ReadOnly]
    public NativeArray<float3> Velocities;

    public float DeltaTime;

    // Execute 会被多线程同时调用。
    // index 是当前处理的数组下标 (0 到 99999)
    public void Execute(int index)
    {
        // 简单的物理公式：位置 = 原位置 + 速度 * 时间
        // 这里的数学运算会被 Burst 优化成 SIMD 指令
        Positions[index] += Velocities[index] * DeltaTime;

        // 你可以在这里加更复杂的逻辑，比如简单的边界判断
        if (Positions[index].y > 100)
        {
            // 修改 struct 里的值 (注意：NativeArray 是引用传递的，所以改了这里，外面的 positions 也会变)
            float3 p = Positions[index];
            p.y = 0;
            Positions[index] = p;
        }
    }
}
