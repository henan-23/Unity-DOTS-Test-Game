using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.UI;

/// Shader 全局时间更新（用于动画等）
public partial struct GlobalTimeUpdateSystem : ISystem
{
    private static int _globalTimeShaderPropertyID;

    public void OnCreate(ref SystemState state)
    {
        _globalTimeShaderPropertyID = Shader.PropertyToID("_GlobalTime");
    }

    public void OnUpdate(ref SystemState state)
    {
        Shader.SetGlobalFloat(_globalTimeShaderPropertyID, (float)SystemAPI.Time.ElapsedTime);
    }
}

/// 将 ECS 数据写入 UIEventData 单例，供 UIEventBridge 读取
[Unity.Burst.BurstCompile]
public partial struct UpdateGameUISystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<UIEventData>();
    }

    [Unity.Burst.BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (
            var (collectedCount, level, shouldUpdateUI) in SystemAPI.Query<
                ExpBallsCollectedCount,
                PlayerLevel,
                EnabledRefRW<UpdateExpBallUIFlag>
            >()
        )
        {
            var uiData = SystemAPI.GetSingletonRW<UIEventData>();
            uiData.ValueRW.CurrentExp = collectedCount.Value;
            uiData.ValueRW.ExpToNextLevel = level.ExpToNextLevel;
            uiData.ValueRW.CurrentLevel = level.CurrentLevel;
            uiData.ValueRW.ShouldUpdateExpUI = true;
            uiData.ValueRW.ShouldUpdateLevelUI = true;
            shouldUpdateUI.ValueRW = false;
        }
    }

    public void OnDestroy(ref SystemState state) { }
}

/// 玩家头顶血条 UI（需要访问托管对象，不能 BurstCompile）
[UpdateAfter(typeof(TransformSystemGroup))]
public partial struct PlayerWorldUISystem : ISystem
{
    // 血条显示在角色头顶的高度偏移
    private const float HealthBarHeightOffset = 2.5f;

    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerTag>();
    }

    public void OnUpdate(ref SystemState state)
    {
        // 从场景级 MonoBehaviour 桥接获取 Prefab，避免 SubScene 烘焙剥离 UI 层级
        var bridge = PlayerHealthBarBridge.Instance;
        if (bridge == null || bridge.HealthBarPrefab == null)
            return;

        // 检测 UI 引用失效（场景重载后 Canvas 被销毁但 PlayerWorldUI 组件残留）
        using var staleEntities = new Unity.Collections.NativeList<Entity>(
            state.WorldUpdateAllocator
        );

        foreach (
            var (worldUI, entity) in SystemAPI
                .Query<PlayerWorldUI>()
                .WithEntityAccess()
        )
        {
            if (worldUI.CanvasTransform.Value == null)
            {
                staleEntities.Add(entity);
            }
        }

        foreach (var entity in staleEntities)
        {
            state.EntityManager.RemoveComponent<PlayerWorldUI>(entity);
        }

        // 收集需要创建血条 UI 的玩家 entity
        using var entitiesToInit = new Unity.Collections.NativeList<Entity>(
            state.WorldUpdateAllocator
        );

        foreach (
            var (_, entity) in SystemAPI
                .Query<PlayerTag>()
                .WithNone<PlayerWorldUI>()
                .WithEntityAccess()
        )
        {
            entitiesToInit.Add(entity);
        }

        foreach (var entity in entitiesToInit)
        {
            var newWorldUI = Object.Instantiate(bridge.HealthBarPrefab);
            var slider = newWorldUI.GetComponentInChildren<Slider>(true);

            var canvas = newWorldUI.GetComponent<Canvas>();
            if (canvas != null)
                canvas.sortingOrder = 100;

            // 立即设置初始位置，避免在原点闪一帧
            if (state.EntityManager.HasComponent<LocalToWorld>(entity))
            {
                var ltw = state.EntityManager.GetComponentData<LocalToWorld>(entity);
                var pos = (UnityEngine.Vector3)ltw.Position;
                pos.y += HealthBarHeightOffset;
                newWorldUI.transform.position = pos;
            }

            state.EntityManager.AddComponentData(
                entity,
                new PlayerWorldUI
                {
                    CanvasTransform = newWorldUI.transform,
                    HealthBarSlider = slider,
                }
            );
        }

        // 更新血条位置和血量
        foreach (
            var (transform, worldUI, currentHitPoints, maxHitPoints) in SystemAPI.Query<
                LocalToWorld,
                PlayerWorldUI,
                CharacterCurrentHitPoints,
                CharacterMaxHitPoints
            >()
        )
        {
            if (worldUI.CanvasTransform.Value != null)
            {
                var pos = (UnityEngine.Vector3)transform.Position;
                pos.y += HealthBarHeightOffset;
                worldUI.CanvasTransform.Value.position = pos;
            }

            if (worldUI.HealthBarSlider.Value != null)
            {
                var healthValue = (float)currentHitPoints.Value / maxHitPoints.Value;
                worldUI.HealthBarSlider.Value.value = healthValue;
            }
        }

        // 清理已销毁 entity 的残留 UI
        using var entitiesToCleanup = new Unity.Collections.NativeList<Entity>(
            state.WorldUpdateAllocator
        );

        foreach (
            var (worldUI, entity) in SystemAPI
                .Query<PlayerWorldUI>()
                .WithNone<LocalToWorld>()
                .WithEntityAccess()
        )
        {
            if (worldUI.CanvasTransform.Value != null)
            {
                Object.Destroy(worldUI.CanvasTransform.Value.gameObject);
            }

            entitiesToCleanup.Add(entity);
        }

        foreach (var entity in entitiesToCleanup)
        {
            state.EntityManager.RemoveComponent<PlayerWorldUI>(entity);
        }
    }

    public void OnDestroy(ref SystemState state) { }
}
