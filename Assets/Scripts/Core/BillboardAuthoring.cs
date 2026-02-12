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
/// </summary>
[UpdateInGroup(typeof(PresentationSystemGroup))]
public partial struct BillboardSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BillboardTag>();
    }

    // 访问了 Camera.main（托管对象），不能用 BurstCompile
    public void OnUpdate(ref SystemState state)
    {
        var camera = Camera.main;
        if (camera == null)
            return;

        var cameraPos = (float3)camera.transform.position;

        foreach (var transform in SystemAPI.Query<RefRW<LocalTransform>>().WithAll<BillboardTag>())
        {
            var pos = transform.ValueRO.Position;
            var scale = transform.ValueRO.Scale;

            // 轴向 Billboard：只绕 Y 轴旋转，Quad 保持竖直
            var direction = cameraPos - pos;
            direction.y = 0;
            if (math.lengthsq(direction) < 0.001f)
                continue;
            direction = math.normalize(direction);

            var rotation = quaternion.LookRotationSafe(direction, math.up());
            transform.ValueRW = LocalTransform.FromPositionRotationScale(pos, rotation, scale);
        }
    }
}
