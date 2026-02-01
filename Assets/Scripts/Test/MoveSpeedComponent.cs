using Unity.Entities;
using Unity.Mathematics;

// IComponentData 标记这是一个 ECS 组件
// struct 必须是值类型
public struct MoveSpeed : IComponentData
{
    public float Value; // 仅仅存储数据，不要写逻辑
}
