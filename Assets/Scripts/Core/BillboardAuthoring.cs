using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

public struct BillboardTag : IComponentData { }

public class BillboardAuthoring : MonoBehaviour
{
    private class Baker : Baker<BillboardAuthoring>
    {
        public override void Bake(BillboardAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<BillboardTag>(entity);
        }
    }
}

/// <summary>
/// 让带有 BillboardTag 的实体始终面向摄像机
/// 主线程只读取摄像机位置，旋转计算由 Burst Job 并行执行
/// </summary>
[UpdateInGroup(typeof(PresentationSystemGroup))]
public partial struct BillboardSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BillboardTag>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var camera = Camera.main;
        if (camera == null)
            return;

        var cameraPos = (float3)camera.transform.position;

        new BillboardJob { CameraPos = cameraPos }.ScheduleParallel();
    }
}

[BurstCompile]
[WithAll(typeof(BillboardTag))]
public partial struct BillboardJob : IJobEntity
{
    public float3 CameraPos;

    void Execute(ref LocalTransform transform)
    {
        var dir = CameraPos - transform.Position;
        dir.y = 0;
        if (math.lengthsq(dir) < 0.001f) return;

        var rotation = quaternion.LookRotationSafe(math.normalize(dir), math.up());
        transform = LocalTransform.FromPositionRotationScale(transform.Position, rotation, transform.Scale);
    }
}
