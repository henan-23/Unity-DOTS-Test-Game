using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

/// <summary>
/// 相机跟踪数据单例组件（ECS 数据层）
/// ECS 系统写入此组件，MonoBehaviour 桥接层读取
/// </summary>
public struct CameraFollowTarget : IComponentData
{
    public float3 Position;
    public bool IsValid;
}

/// <summary>
/// 更新相机跟踪目标位置的系统
/// 将玩家的 LocalToWorld 位置写入 CameraFollowTarget 单例
/// </summary>
[BurstCompile]
[UpdateInGroup(typeof(PresentationSystemGroup))]
public partial struct UpdateCameraFollowTargetSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        // 创建单例实体
        var entity = state.EntityManager.CreateEntity();
        state.EntityManager.AddComponentData(
            entity,
            new CameraFollowTarget { Position = float3.zero, IsValid = false }
        );
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // 查找玩家位置
        foreach (var ltw in SystemAPI.Query<LocalToWorld>().WithAll<PlayerTag>())
        {
            // 更新单例数据
            SystemAPI.SetSingleton(
                new CameraFollowTarget { Position = ltw.Position, IsValid = true }
            );
            return;
        }

        // 未找到玩家
        if (SystemAPI.HasSingleton<CameraFollowTarget>())
        {
            var current = SystemAPI.GetSingleton<CameraFollowTarget>();
            if (current.IsValid)
            {
                SystemAPI.SetSingleton(
                    new CameraFollowTarget { Position = current.Position, IsValid = false }
                );
            }
        }
    }
}

/// <summary>
/// 相机跟踪桥接层（MonoBehaviour 层）
/// 从 ECS 单例读取数据，更新 Transform 供 Cinemachine 跟踪
/// 数据流向：ECS System → CameraFollowTarget 单例 → 此脚本 → Cinemachine
/// </summary>
public class CameraTargetBridge : MonoBehaviour
{
    private EntityManager _entityManager;
    private EntityQuery _cameraQuery;
    private bool _worldReady;

    void LateUpdate()
    {
        if (!_worldReady)
        {
            if (World.DefaultGameObjectInjectionWorld == null)
                return;

            _entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
            // 初始化时创建一次 EntityQuery 并缓存，避免每帧重复创建
            _cameraQuery = _entityManager.CreateEntityQuery(typeof(CameraFollowTarget));
            _worldReady = true;
        }

        // 使用缓存的 query
        if (_cameraQuery.CalculateEntityCount() == 0)
            return;

        var target = _cameraQuery.GetSingleton<CameraFollowTarget>();
        if (target.IsValid)
        {
            transform.position = target.Position;
        }
    }
}
