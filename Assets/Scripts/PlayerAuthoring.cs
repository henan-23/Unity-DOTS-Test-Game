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

public struct CameraTarget : IComponentData
{
    public UnityObjectRef<Transform> CameraTransform;
}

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

public struct InitializeCameraTargetTag : IComponentData { }

public struct PlayerAttackData : IComponentData
{
    public Entity AttackPrefab;
    public float BaseBulletSpeed;
    public int BaseBulletDamage;
    public float CooldownTime;
    public float3 DetectionSize;
    public CollisionFilter CollisionFilter;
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

public struct PlayerWorldUIPrefab : IComponentData
{
    public UnityObjectRef<GameObject> Value;
}

public class PlayerAuthoring : MonoBehaviour
{
    public GameObject AttackPrefab;
    public float CooldownTime;
    public float DetectionSize;
    public GameObject WorldUIPrefab;

    [Header("子弹属性")]
    public float baseBulletSpeed = 10f;
    public int baseBulletDamage = 10;

    [Header("升级系统")]
    public int baseExpToNextLevel = 10;

    [Tooltip("每级增加的经验需求")]
    public int expIncreasePerLevel = 5;

    private class Baker : Baker<PlayerAuthoring>
    {
        public override void Bake(PlayerAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<PlayerTag>(entity);
            AddComponent<InitializeCameraTargetTag>(entity);
            AddComponent<CameraTarget>(entity);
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
                }
            );
            AddComponent<PlayerCooldownExpirationTimestamp>(entity);
            AddComponent<ExpBallsCollectedCount>(entity);
            AddComponent<UpdateExpBallUIFlag>(entity);
            AddComponent(entity, new PlayerWorldUIPrefab { Value = authoring.WorldUIPrefab });

            // 升级系统组件
            AddComponent(
                entity,
                new PlayerStats
                {
                    AttackDamageMultiplier = 1f,
                    AttackSpeedMultiplier = 1f,
                    MoveSpeedMultiplier = 1f,
                    MaxHealthBonus = 0,
                    BulletPierceCount = 0,
                    BulletSplitCount = 0,
                }
            );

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
        }
    }
}

[UpdateInGroup(typeof(InitializationSystemGroup))]
public partial struct CameraInitializationSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<InitializeCameraTargetTag>();
    }

    public void OnUpdate(ref SystemState state)
    {
        if (CameraTargetSingleton.Instance == null)
            return;
        var cameraTargetTransform = CameraTargetSingleton.Instance.transform;

        var ecb = new EntityCommandBuffer(state.WorldUpdateAllocator);
        foreach (
            var (cameraTarget, entity) in SystemAPI
                .Query<RefRW<CameraTarget>>()
                .WithAll<InitializeCameraTargetTag, PlayerTag>()
                .WithEntityAccess()
        )
        {
            cameraTarget.ValueRW.CameraTransform = cameraTargetTransform;
            ecb.RemoveComponent<InitializeCameraTargetTag>(entity);
        }

        ecb.Playback(state.EntityManager);
    }
}

[UpdateAfter(typeof(TransformSystemGroup))]
public partial struct MoveCameraSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        foreach (
            var (transform, cameraTarget) in SystemAPI
                .Query<LocalToWorld, CameraTarget>()
                .WithAll<PlayerTag>()
                .WithNone<InitializeCameraTargetTag>()
        )
        {
            cameraTarget.CameraTransform.Value.position = transform.Position;
        }
    }
}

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

[BurstCompile]
public partial struct PlayerAttackSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var elapsedTime = SystemAPI.Time.ElapsedTime;
        var ecbSystem =
            SystemAPI.GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>();
        var ecb = ecbSystem.CreateCommandBuffer(state.WorldUnmanaged);
        var physicsWorldSingleton = SystemAPI.GetSingleton<PhysicsWorldSingleton>();
        foreach (
            var (expirationTimestamp, attackData, transform, stats, entity) in SystemAPI
                .Query<
                    RefRW<PlayerCooldownExpirationTimestamp>,
                    PlayerAttackData,
                    LocalTransform,
                    PlayerStats
                >()
                .WithEntityAccess()
        )
        {
            if (expirationTimestamp.ValueRO.Value > elapsedTime)
                continue;
            var spawnPosition = transform.Position;
            var minDetectionPosition = spawnPosition - attackData.DetectionSize;
            var maxDetectionPosition = spawnPosition + attackData.DetectionSize;

            var aabbInput = new OverlapAabbInput
            {
                Aabb = new Aabb { Min = minDetectionPosition, Max = maxDetectionPosition },
                Filter = attackData.CollisionFilter,
            };
            var overlapHits = new NativeList<int>(state.WorldUpdateAllocator);
            if (!physicsWorldSingleton.OverlapAabb(aabbInput, ref overlapHits))
            {
                continue;
            }

            var maxDistanceSq = float.MaxValue;
            var closestEnemyPosition = float3.zero;
            foreach (var overlapHit in overlapHits)
            {
                var curEnemyPosition = physicsWorldSingleton.Bodies[overlapHit].WorldFromBody.pos;
                var distanceToPlayerSq = math.distancesq(spawnPosition.xz, curEnemyPosition.xz);
                if (distanceToPlayerSq < maxDistanceSq)
                {
                    maxDistanceSq = distanceToPlayerSq;
                    closestEnemyPosition = curEnemyPosition;
                }
            }

            var vectorToClosestEnemy = closestEnemyPosition - spawnPosition;
            var angleToClosestEnemy = math.atan2(vectorToClosestEnemy.x, vectorToClosestEnemy.z);
            var spawnRotation = quaternion.RotateY(angleToClosestEnemy);

            var newAttack = ecb.Instantiate(attackData.AttackPrefab);
            ecb.SetComponent(
                newAttack,
                LocalTransform.FromPositionRotation(spawnPosition, spawnRotation)
            );
            ecb.SetComponent(
                newAttack,
                new BulletHitData
                {
                    MoveSpeed = attackData.BaseBulletSpeed,
                    AttackDamage = attackData.BaseBulletDamage,
                    PierceRemaining = stats.BulletPierceCount,
                    PierceCount = stats.BulletPierceCount,
                    SplitCount = stats.BulletSplitCount,
                    IsSplitBullet = false,
                }
            );

            expirationTimestamp.ValueRW.Value = elapsedTime + attackData.CooldownTime;
        }
    }
}

public partial struct UpdateGameUISystem : ISystem
{
    public void OnCreate(ref SystemState state) { }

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
            InGameUI.Instance?.UpdateExpBallSlider(collectedCount.Value, level.ExpToNextLevel);
            InGameUI.Instance?.UpdateLevelText(level.CurrentLevel);
            shouldUpdateUI.ValueRW = false;
        }
    }

    public void OnDestroy(ref SystemState state) { }
}

[BurstCompile]
public partial struct PlayerWorldUISystem : ISystem
{
    public void OnCreate(ref SystemState state) { }

    // 此System需要访问托管对象，不能使用BurstCompile
    public void OnUpdate(ref SystemState state)
    {
        var ecb = new EntityCommandBuffer(state.WorldUpdateAllocator);
        foreach (
            var (uiprefab, entity) in SystemAPI
                .Query<PlayerWorldUIPrefab>()
                .WithNone<PlayerWorldUI>()
                .WithEntityAccess()
        )
        {
            var newWorldUI = Object.Instantiate(uiprefab.Value.Value);
            ecb.AddComponent(
                entity,
                new PlayerWorldUI
                {
                    CanvasTransform = newWorldUI.transform,
                    HealthBarSlider = newWorldUI.GetComponentInChildren<Slider>(true),
                }
            );
        }
        foreach (
            var (transform, worldUI, currentHitPints, maxHitPoints) in SystemAPI.Query<
                LocalToWorld,
                PlayerWorldUI,
                CharacterCurrentHitPoints,
                CharacterMaxHitPoints
            >()
        )
        {
            if (worldUI.CanvasTransform.Value != null)
            {
                worldUI.CanvasTransform.Value.position = transform.Position;
            }

            if (worldUI.HealthBarSlider.Value != null)
            {
                var healthValue = (float)currentHitPints.Value / maxHitPoints.Value;
                worldUI.HealthBarSlider.Value.value = healthValue;
            }
        }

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

            ecb.RemoveComponent<PlayerWorldUI>(entity);
        }

        ecb.Playback(state.EntityManager);
    }

    public void OnDestroy(ref SystemState state) { }
}
