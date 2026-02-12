using Unity.Burst;
using Unity.Collections;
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
        var job = new CharacterMoveJob
        {
            PlayerTagLookup = SystemAPI.GetComponentLookup<PlayerTag>(true),
            EnemyDefLookup = SystemAPI.GetComponentLookup<EnemyDefinitionReference>(true),
        };
        state.Dependency = job.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
public partial struct CharacterMoveJob : IJobEntity
{
    [ReadOnly]
    public ComponentLookup<PlayerTag> PlayerTagLookup;

    [ReadOnly]
    public ComponentLookup<EnemyDefinitionReference> EnemyDefLookup;

    void Execute(
        Entity entity,
        ref PhysicsVelocity velocity,
        ref LocalTransform transform,
        ref FacingDirectionOverride facingDir,
        in CharacterMoveDirection direction,
        in CharacterMoveSpeed speed
    )
    {
        // 敌人使用 BlobAsset 中的速度，非敌人使用 CharacterMoveSpeed
        float actualSpeed = speed.Value;
        if (EnemyDefLookup.TryGetComponent(entity, out var defRef))
        {
            actualSpeed = defRef.Value.Value.MoveSpeed;
        }

        var moveStep = direction.Value * actualSpeed;
        velocity.Linear = new float3(moveStep.x, 0, moveStep.y);

        // 强制将 Y 位置重置为 0，防止物理重叠导致下陷
        if (!PlayerTagLookup.HasComponent(entity))
        {
            transform.Position.y = 0;
        }

        if (math.abs(moveStep.x) > 0.15f)
        {
            facingDir.Value = math.sign(moveStep.x);
        }
    }
}

[BurstCompile]
public partial struct PlayerAnimationSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var job = new PlayerAnimationJob();
        state.Dependency = job.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
[WithAll(typeof(PlayerTag))]
public partial struct PlayerAnimationJob : IJobEntity
{
    void Execute(ref AnimationIndexOverride animationOverride, in CharacterMoveDirection direction)
    {
        var animationType =
            math.lengthsq(direction.Value) > float.Epsilon
                ? PlayerAnimationIndex.Movement
                : PlayerAnimationIndex.Idle;

        animationOverride.Value = (float)animationType;
    }
}

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(EnemyAttackSystem))]
[BurstCompile]
public partial struct ProcessDamageThisFrameSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var job = new ProcessDamageJob
        {
            DestroyEntityLookup = SystemAPI.GetComponentLookup<DestroyEntityFlag>(),
        };
        state.Dependency = job.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
public partial struct ProcessDamageJob : IJobEntity
{
    [NativeDisableParallelForRestriction]
    public ComponentLookup<DestroyEntityFlag> DestroyEntityLookup;

    void Execute(
        Entity entity,
        ref CharacterCurrentHitPoints hitPoints,
        ref DynamicBuffer<DamageThisFrame> damageBuffer
    )
    {
        if (damageBuffer.IsEmpty)
            return;

        foreach (var damage in damageBuffer)
        {
            hitPoints.Value -= damage.Value;
        }
        damageBuffer.Clear();

        if (hitPoints.Value <= 0)
        {
            DestroyEntityLookup.SetComponentEnabled(entity, true);
        }
    }
}

public partial struct LockRotationSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var job = new LockRotationJob();
        state.Dependency = job.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
[WithAll(typeof(CharacterMoveDirection))]
public partial struct LockRotationJob : IJobEntity
{
    void Execute(ref PhysicsMass mass)
    {
        // 将惯性张量 (Inertia Tensor) 设为 0 (在 Unity Physics 中，0 表示无限大/锁定)
        // 锁定 X 和 Z 轴，防止翻倒
        mass.InverseInertia.x = 0;
        mass.InverseInertia.z = 0;

        // 如果你也想锁定 Y 轴旋转：
        mass.InverseInertia.y = 0;
    }
}
