using Unity.Entities;

/// UI 事件数据单例组件
/// ECS 系统只写入此组件，避免直接访问托管对象
public struct UIEventData : IComponentData
{
    public int EnemyCount;
    public int CurrentExp;
    public int ExpToNextLevel;
    public int CurrentLevel;

    // 标记位，指示哪些 UI 需要更新
    public bool ShouldShowLevelUpUI;
    public bool ShouldShowGameOverUI;
    public bool ShouldUpdateExpUI;
    public bool ShouldUpdateEnemyUI;
    public bool ShouldUpdateLevelUI;
}

/// 初始化 UIEventData 单例的 Authoring 组件
public class UIEventDataAuthoring : UnityEngine.MonoBehaviour
{
    class Baker : Baker<UIEventDataAuthoring>
    {
        public override void Bake(UIEventDataAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new UIEventData
            {
                EnemyCount = 0,
                CurrentExp = 0,
                ExpToNextLevel = 10,
                CurrentLevel = 1,
                ShouldShowLevelUpUI = false,
                ShouldUpdateExpUI = false,
                ShouldUpdateEnemyUI = false,
                ShouldUpdateLevelUI = false
            });
        }
    }
}
