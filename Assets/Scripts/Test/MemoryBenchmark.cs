using System.Diagnostics; // 用于计时
using Unity.Collections; // 必须引入
using Unity.Mathematics; // 必须引入
using UnityEngine;

public class MemoryBenchmark : MonoBehaviour
{
    // 定义循环次数：1000万次
    const int IterationCount = 10 * 1000 * 1000;

    void Update()
    {
        // 按下空格键开始测试（使用新输入系统 API 避免依赖旧输入系统）
        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            UnityEngine.Debug.Log("开始测试...");
            RunManagedTest();
            RunNativeTest();
        }
    }

    // 1. 传统方式：使用 C# 内置数组 和 Vector3
    void RunManagedTest()
    {
        // 在堆内存分配一个大数组
        Vector3[] managedArray = new Vector3[IterationCount];

        Stopwatch sw = new Stopwatch();
        sw.Start();

        for (int i = 0; i < IterationCount; i++)
        {
            // 模拟简单的向量计算
            managedArray[i] = new Vector3(1, 1, 1) * i;
        }

        sw.Stop();
        UnityEngine.Debug.Log($"[传统方式] Vector3[] 耗时: {sw.ElapsedMilliseconds} ms");

        // C# 的 GC 会在某个时间点自动回收 managedArray，你控制不了
    }

    // 2. DOTS 方式：使用 NativeArray 和 float3
    void RunNativeTest()
    {
        // 申请非托管内存 (Allocator.Temp 表示这一帧用完就丢，速度最快)
        // 注意：NativeArray 只能存 struct (值类型)
        NativeArray<float3> nativeArray = new NativeArray<float3>(IterationCount, Allocator.Temp);

        Stopwatch sw = new Stopwatch();
        sw.Start();

        for (int i = 0; i < IterationCount; i++)
        {
            // 同样的计算，使用 optimized math
            nativeArray[i] = new float3(1, 1, 1) * i;
        }

        sw.Stop();
        UnityEngine.Debug.Log($"[DOTS方式] NativeArray<float3> 耗时: {sw.ElapsedMilliseconds} ms");

        // 【关键】必须手动释放！否则 Unity 会报错内存泄漏
        nativeArray.Dispose();
    }
}
