using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

[BurstCompile]
[UpdateAfter(typeof(TransformSystemGroup))]
public partial struct PlayerAttackSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecbSystem =
            SystemAPI.GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>();

        state.Dependency = new PlayerAttackJob
        {
            ElapsedTime = SystemAPI.Time.ElapsedTime,
            Ecb = ecbSystem.CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter(),
            PhysicsWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>(),
            LocalToWorldLookup = SystemAPI.GetComponentLookup<LocalToWorld>(true),
        }.ScheduleParallel(state.Dependency);
    }
}

[BurstCompile]
[WithAll(typeof(PlayerTag))]
public partial struct PlayerAttackJob : IJobEntity
{
    public double ElapsedTime;
    public EntityCommandBuffer.ParallelWriter Ecb;

    [ReadOnly]
    public PhysicsWorldSingleton PhysicsWorld;

    [ReadOnly]
    public ComponentLookup<LocalToWorld> LocalToWorldLookup;

    void Execute(
        [ChunkIndexInQuery] int sortKey,
        ref PlayerCooldownExpirationTimestamp expirationTimestamp,
        in PlayerAttackData attackData,
        in LocalTransform transform,
        in PlayerStatsCache stats
    )
    {
        if (expirationTimestamp.Value > ElapsedTime)
            return;

        var spawnPosition = transform.Position;
        var aabbInput = new OverlapAabbInput
        {
            Aabb = new Aabb
            {
                Min = spawnPosition - attackData.DetectionSize,
                Max = spawnPosition + attackData.DetectionSize,
            },
            Filter = attackData.CollisionFilter,
        };

        var overlapHits = new NativeList<int>(Allocator.Temp);
        if (!PhysicsWorld.OverlapAabb(aabbInput, ref overlapHits))
            return;

        var maxDistanceSq = float.MaxValue;
        var closestEnemyPosition = float3.zero;
        bool foundEnemy = false;

        foreach (var overlapHit in overlapHits)
        {
            var hitBody = PhysicsWorld.Bodies[overlapHit];
            if (LocalToWorldLookup.TryGetComponent(hitBody.Entity, out var enemyLtw))
            {
                var distSq = math.distancesq(spawnPosition.xz, enemyLtw.Position.xz);
                if (distSq < maxDistanceSq)
                {
                    maxDistanceSq = distSq;
                    closestEnemyPosition = enemyLtw.Position;
                    foundEnemy = true;
                }
            }
        }

        if (!foundEnemy)
            return;

        var vectorToEnemy = closestEnemyPosition - spawnPosition;
        var angleToEnemy = math.atan2(vectorToEnemy.x, vectorToEnemy.z);

        int bulletCount = stats.BulletSplitCount + 1;
        float spreadAngle = math.radians(attackData.SpreadAngle);
        float totalSpread = spreadAngle * (bulletCount - 1);
        float startAngle = angleToEnemy - totalSpread / 2f;

        for (int i = 0; i < bulletCount; i++)
        {
            float bulletAngle = startAngle + spreadAngle * i;
            var spawnRotation = quaternion.RotateY(bulletAngle);

            var newAttack = Ecb.Instantiate(sortKey, attackData.AttackPrefab);
            Ecb.SetComponent(
                sortKey,
                newAttack,
                LocalTransform.FromPositionRotation(spawnPosition, spawnRotation)
            );
            Ecb.SetComponent(
                sortKey,
                newAttack,
                new BulletHitData
                {
                    MoveSpeed = attackData.BaseBulletSpeed,
                    AttackDamage = attackData.BaseBulletDamage,
                    PierceRemaining = stats.BulletPierceCount,
                    PierceCount = stats.BulletPierceCount,
                    SplitCount = 0,
                    IsSplitBullet = false,
                    BulletSpawnTime = ElapsedTime,
                    BulletMaxExistTime = 16f,
                }
            );
        }

        var actualCooldown = attackData.CooldownTime / stats.AttackSpeedMultiplier;
        expirationTimestamp.Value = ElapsedTime + actualCooldown;
    }
}
