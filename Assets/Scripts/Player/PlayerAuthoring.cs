using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Rendering;
using Unity.Transforms;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public struct PlayerTag : IComponentData { }

[MaterialProperty("_AnimationIndex")]
public struct AnimationIndexOverride : IComponentData
{
    public float Value;
}

public enum PlayerAnimationIndex : byte
{
    Idle = 0,
    Movement = 1,

    None = byte.MaxValue,
}

public struct PlayerAttackData : IComponentData
{
    public Entity AttackPrefab;
    public float BaseBulletSpeed;
    public int BaseBulletDamage;
    public float CooldownTime;
    public float3 DetectionSize;
    public CollisionFilter CollisionFilter;
    public float SpreadAngle;
}

public struct PlayerCooldownExpirationTimestamp : IComponentData
{
    public double Value;
}

public struct ExpBallsCollectedCount : IComponentData
{
    public int Value;
}

public struct UpdateExpBallUIFlag : IComponentData, IEnableableComponent { }

public struct PlayerWorldUI : ICleanupComponentData
{
    public UnityObjectRef<Transform> CanvasTransform;
    public UnityObjectRef<Slider> HealthBarSlider;
}

public class PlayerAuthoring : MonoBehaviour
{
    public GameObject AttackPrefab;
    public float CooldownTime;
    public float DetectionSize = 20f;

    [Header("子弹属性")]
    public float baseBulletSpeed = 10f;
    public int baseBulletDamage = 10;
    public float bulletSpreadAngle = 10f;

    [Header("升级系统")]
    public int baseExpToNextLevel = 10;

    [Header("经验球吸引")]
    public float ExpBallAttractSpeed = 20f;
    public float ContinueTime = 3f;

    [Tooltip("每级增加的经验需求")]
    public int expIncreasePerLevel = 5;

    private class Baker : Baker<PlayerAuthoring>
    {
        public override void Bake(PlayerAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<PlayerTag>(entity);
            AddComponent<AnimationIndexOverride>(entity);

            var enemyLayer = LayerMask.NameToLayer("Enemy");
            var enemyLayerMask = (uint)1 << enemyLayer;
            var attackCollisionFilter = new CollisionFilter
            {
                BelongsTo = uint.MaxValue,
                CollidesWith = enemyLayerMask,
            };

            AddComponent(
                entity,
                new PlayerAttackData
                {
                    AttackPrefab = GetEntity(authoring.AttackPrefab, TransformUsageFlags.Dynamic),
                    CooldownTime = authoring.CooldownTime,
                    DetectionSize = new float3(authoring.DetectionSize),
                    CollisionFilter = attackCollisionFilter,
                    BaseBulletDamage = authoring.baseBulletDamage,
                    BaseBulletSpeed = authoring.baseBulletSpeed,
                    SpreadAngle = authoring.bulletSpreadAngle,
                }
            );
            AddComponent<PlayerCooldownExpirationTimestamp>(entity);
            AddComponent<ExpBallsCollectedCount>(entity);
            AddComponent<UpdateExpBallUIFlag>(entity);

            // 升级系统组件
            AddComponent(
                entity,
                new PlayerStatsCache
                {
                    AttackDamageMultiplier = 1f,
                    AttackSpeedMultiplier = 1f,
                    MoveSpeedMultiplier = 1f,
                    MaxHealthBonus = 0,
                    BulletPierceCount = 0,
                    BulletSplitCount = 0,
                    HealthRegenPerSecond = 0f,
                }
            );

            AddComponent(entity, new PlayerBaseMoveSpeed { Value = authoring.GetComponent<CharacterAuthoring>().moveSpeed });
            AddBuffer<PlayerStatEntry>(entity);

            AddComponent(
                entity,
                new PlayerLevel
                {
                    CurrentLevel = 1,
                    CurrentExp = 0,
                    ExpToNextLevel = authoring.baseExpToNextLevel,
                    ExpIncreasePerLevel = authoring.expIncreasePerLevel,
                }
            );

            AddComponent<LevelUpFlag>(entity);
            SetComponentEnabled<LevelUpFlag>(entity, false);

            AddComponent<ApplyUpgradeFlag>(entity);
            SetComponentEnabled<ApplyUpgradeFlag>(entity, false);

            AddComponent<SelectedUpgrade>(entity);

            AddComponent(
                entity,
                new ExpBallAttractState
                {
                    AttractSpeed = authoring.ExpBallAttractSpeed,
                    StartTime = 0,
                    ContinueTime = authoring.ContinueTime,
                }
            );
            SetComponentEnabled<ExpBallAttractState>(entity, false);
        }
    }
}

// 相机跟随已改用 Cinemachine

[BurstCompile]
public partial class PlayerInputSystem : SystemBase
{
    private PlayerInput _input;

    protected override void OnCreate()
    {
        _input = new PlayerInput();
        _input.Enable();
    }

    [BurstCompile]
    protected override void OnUpdate()
    {
        var currentInput = (float2)_input.Player.move.ReadValue<Vector2>();
        foreach (
            var direction in SystemAPI.Query<RefRW<CharacterMoveDirection>>().WithAll<PlayerTag>()
        )
        {
            direction.ValueRW.Value = currentInput;
        }
    }
}

