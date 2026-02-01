using Unity.Entities;
using UnityEngine;

// 这是挂在 GameObject 上的普通 MonoBehaviour
public class MoveSpeedAuthoring : MonoBehaviour
{
    public float Speed = 5.0f; // 策划可以在 Inspector 里填这个数

    // --- Baker (面包师) ---
    // Baker 是一个内部类（也可以分开写），负责转换逻辑
    // Baker<T> 的 T 是你要转换的那个 MonoBehaviour
    class Baker : Baker<MoveSpeedAuthoring>
    {
        public override void Bake(MoveSpeedAuthoring authoring)
        {
            // GetEntity(): 获取当前 GameObject 对应的 Entity ID
            // TransformUsageFlags.Dynamic: 告诉 Unity 这个 Entity 的 Transform 是会动的（优化选项）
            var entity = GetEntity(TransformUsageFlags.Dynamic);

            // AddComponent: 给这个 Entity 贴上我们刚才定义的标签数据
            AddComponent(entity, new MoveSpeed { Value = authoring.Speed });

            // 注意：Unity 会自动帮你把 Transform 组件转换成 ECS 的 LocalTransform 组件，
            // 不需要你手动写 TransformBaker。
        }
    }
}
