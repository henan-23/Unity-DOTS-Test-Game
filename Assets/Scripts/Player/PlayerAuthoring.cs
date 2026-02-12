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

public struct PlayerWorldUIPrefab : IComponentData
{
    public UnityObjectRef<GameObject> Value;
}

public class PlayerAuthoring : MonoBehaviour
{
    public GameObject AttackPrefab;
    public float CooldownTime;
    public float DetectionSize = 20f;
    public GameObject WorldUIPrefab;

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
[UpdateAfter(typeof(TransformSystemGroup))]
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

            var localToWorldLookup = SystemAPI.GetComponentLookup<LocalToWorld>(true);

            var maxDistanceSq = float.MaxValue;
            var closestEnemyPosition = float3.zero;
            bool foundEnemy = false;

            foreach (var overlapHit in overlapHits)
            {
                var hitBody = physicsWorldSingleton.Bodies[overlapHit];
                // 使用 Entity 的 LocalToWorld 世界位置，确保瞄准的是世界空间中的绝对位置
                // 即使 Collider 在子物体上，LocalToWorld 也是世界坐标
                if (localToWorldLookup.TryGetComponent(hitBody.Entity, out var enemyTransform))
                {
                    var curEnemyPosition = enemyTransform.Position;
                    var distanceToPlayerSq = math.distancesq(spawnPosition.xz, curEnemyPosition.xz);
                    if (distanceToPlayerSq < maxDistanceSq)
                    {
                        maxDistanceSq = distanceToPlayerSq;
                        closestEnemyPosition = curEnemyPosition;
                        foundEnemy = true;
                    }
                }
            }

            // 如果没有找到有效敌人（例如检测到了没有 Transform 的物体），则跳过本次攻击
            if (!foundEnemy)
                continue;

            var vectorToClosestEnemy = closestEnemyPosition - spawnPosition;
            var angleToClosestEnemy = math.atan2(vectorToClosestEnemy.x, vectorToClosestEnemy.z);

            int bulletCount = stats.BulletSplitCount + 1;
            float spreadAngle = math.radians(attackData.SpreadAngle);

            float totalSpread = spreadAngle * (bulletCount - 1);
            float startAngle = angleToClosestEnemy - totalSpread / 2f;

            for (int i = 0; i < bulletCount; i++)
            {
                float bulletAngle = startAngle + spreadAngle * i;
                var spawnRotation = quaternion.RotateY(bulletAngle);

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
                        SplitCount = 0,
                        IsSplitBullet = false,
                        BulletSpawnTime = elapsedTime,
                        BulletMaxExistTime = 16f,
                    }
                );
            }

            var actualCooldown = attackData.CooldownTime / stats.AttackSpeedMultiplier;
            expirationTimestamp.ValueRW.Value = elapsedTime + actualCooldown;
        }
    }
}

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

[UpdateAfter(typeof(TransformSystemGroup))]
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
