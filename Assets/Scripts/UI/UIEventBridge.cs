using Unity.Entities;
using UnityEngine;

/// MonoBehaviour 桥接器
/// 每帧从 ECS 单例读取数据并更新 Unity UI，ECS 系统完全不需要访问托管对象
public class UIEventBridge : MonoBehaviour
{
    private EntityManager _entityManager;
    private Entity _uiEventEntity;
    private bool _initialized;

    void Start()
    {
        TryInitialize();
    }

    void TryInitialize()
    {
        if (_initialized) return;

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null) return;

        _entityManager = world.EntityManager;

        var query = _entityManager.CreateEntityQuery(typeof(UIEventData));
        if (query.CalculateEntityCount() == 0) return;

        _uiEventEntity = query.GetSingletonEntity();
        _initialized = true;
    }

    void LateUpdate()
    {
        if (!_initialized)
        {
            TryInitialize();
            return;
        }

        if (!_entityManager.Exists(_uiEventEntity)) return;

        var uiData = _entityManager.GetComponentData<UIEventData>(_uiEventEntity);
        bool needsWrite = false;

        if (uiData.ShouldUpdateEnemyUI)
        {
            InGameUI.Instance?.UpdateEnemyCount(uiData.EnemyCount);
            uiData.ShouldUpdateEnemyUI = false;
            needsWrite = true;
        }

        if (uiData.ShouldUpdateExpUI)
        {
            InGameUI.Instance?.UpdateExpBallSlider(uiData.CurrentExp, uiData.ExpToNextLevel);
            uiData.ShouldUpdateExpUI = false;
            needsWrite = true;
        }

        if (uiData.ShouldUpdateLevelUI)
        {
            InGameUI.Instance?.UpdateLevelText(uiData.CurrentLevel);
            uiData.ShouldUpdateLevelUI = false;
            needsWrite = true;
        }

        if (uiData.ShouldShowLevelUpUI)
        {
            GameUIController.Instance?.ShowLevelUpUI();
            uiData.ShouldShowLevelUpUI = false;
            needsWrite = true;
        }

        if (uiData.ShouldShowGameOverUI)
        {
            GameUIController.Instance?.ShowGameOverUI();
            uiData.ShouldShowGameOverUI = false;
            needsWrite = true;
        }

        if (needsWrite)
        {
            _entityManager.SetComponentData(_uiEventEntity, uiData);
        }
    }
}
