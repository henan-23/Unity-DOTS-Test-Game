using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Rendering;
using Unity.Transforms;
using UnityEngine;

public struct InitializeCharacterFlag : IComponentData, IEnableableComponent { }

public struct CharacterMoveDirection : IComponentData
{
    public float2 Value;
}

public struct CharacterMoveSpeed : IComponentData
{
    public float Value;
}

[MaterialProperty("_RightOrLeft")]
public struct FacingDirectionOverride : IComponentData
{
    public float Value;
}

public struct CharacterMaxHitPoints : IComponentData
{
    public int Value;
}

public struct CharacterCurrentHitPoints : IComponentData
{
    public int Value;
}

public struct DamageThisFrame : IBufferElementData
{
    public int Value;
}

public class CharacterAuthoring : MonoBehaviour
{
    public float moveSpeed;
    public int HitPoints;

    private class Baker : Baker<CharacterAuthoring>
    {
        public override void Bake(CharacterAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<InitializeCharacterFlag>(entity);
            AddComponent<CharacterMoveDirection>(entity);
            AddComponent(entity, new CharacterMoveSpeed { Value = authoring.moveSpeed });
            AddComponent(entity, new FacingDirectionOverride { Value = 1 });
            AddComponent(entity, new CharacterMaxHitPoints { Value = authoring.HitPoints });
            AddComponent(entity, new CharacterCurrentHitPoints { Value = authoring.HitPoints });
            AddBuffer<DamageThisFrame>(entity);
            AddComponent<DestroyEntityFlag>(entity);
            SetComponentEnabled<DestroyEntityFlag>(entity, false);
        }
    }
}

[UpdateInGroup(typeof(InitializationSystemGroup))]
public partial struct CharacterInitializationSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (var shouldInitilize in SystemAPI.Query<EnabledRefRW<InitializeCharacterFlag>>())
        {
            shouldInitilize.ValueRW = false;
        }
    }
}

public partial struct CharacterMoveSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (
            var (velocity, facingDir, direction, speed, entity) in SystemAPI
                .Query<
                    RefRW<PhysicsVelocity>,
                    RefRW<FacingDirectionOverride>,
                    CharacterMoveDirection,
                    CharacterMoveSpeed
                >()
                .WithEntityAccess()
        )
        {
            var moveStep = direction.Value * speed.Value;
            velocity.ValueRW.Linear = new float3(moveStep.x, 0, moveStep.y);

            if (math.abs(moveStep.x) > 0.15f)
            {
                facingDir.ValueRW.Value = math.sign(moveStep.x);
            }
            ////////////////////////////////不要这样写特例，写一个新的System
            // if (SystemAPI.HasComponent<PlayerTag>(entity))
            // {
            //     var animationOverride = SystemAPI.GetComponentRW<AnimationIndexOverride>(entity);
            //     var animationType =
            //         math.lengthsq(moveStep) > float.Epsilon
            //             ? PlayerAnimationIndex.Movement
            //             : PlayerAnimationIndex.Idle;
            //     animationOverride.ValueRW.Value = (float)animationType;
            // }
        }
    }
}

[BurstCompile]
public partial struct PlayerAnimationSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (
            var (animationOverride, direction) in SystemAPI
                .Query<RefRW<AnimationIndexOverride>, CharacterMoveDirection>()
                .WithAll<PlayerTag>()
        )
        {
            var animationType =
                math.lengthsq(direction.Value) > float.Epsilon
                    ? PlayerAnimationIndex.Movement
                    : PlayerAnimationIndex.Idle;

            animationOverride.ValueRW.Value = (float)animationType;
        }
    }
}

public partial struct ProcessDamageThisFrameSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (
            var (hitPoints, damageThisFrame, entity) in SystemAPI
                .Query<RefRW<CharacterCurrentHitPoints>, DynamicBuffer<DamageThisFrame>>()
                .WithPresent<DestroyEntityFlag>()
                .WithEntityAccess()
        )
        {
            if (damageThisFrame.IsEmpty)
                continue;
            foreach (var damage in damageThisFrame)
            {
                hitPoints.ValueRW.Value -= damage.Value;
            }

            damageThisFrame.Clear();

            if (hitPoints.ValueRO.Value <= 0)
            {
                SystemAPI.SetComponentEnabled<DestroyEntityFlag>(entity, true);
            }
        }
    }
}

public partial struct LockRotationSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (
            var mass in SystemAPI.Query<RefRW<PhysicsMass>>().WithAll<CharacterMoveDirection>()
        )
        {
            // 将惯性张量 (Inertia Tensor) 设为 0 (在 Unity Physics 中，0 表示无限大/锁定)
            // 锁定 X 和 Z 轴，防止翻倒
            mass.ValueRW.InverseInertia.x = 0;
            mass.ValueRW.InverseInertia.z = 0;

            // 如果你也想锁定 Y 轴旋转：
            mass.ValueRW.InverseInertia.y = 0;
        }
    }
}
