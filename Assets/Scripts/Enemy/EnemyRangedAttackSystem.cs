using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

/// <summary>
/// 远程攻击系统：扇形多子弹发射
/// 根据 SO 中配置的扇形角度和子弹数量，自动计算每颗子弹的发射方向
/// </summary>
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(EnemyAttackSystem))]
[BurstCompile]
public partial struct EnemyRangedAttackSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PlayerTag>();
        state.RequireForUpdate<BeginInitializationEntityCommandBufferSystem.Singleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // EnemyAttackJob 也会写 EnemyCooldownExpirationTimeStep，必须等它完成
        state.Dependency.Complete();

        var elapsedTime = SystemAPI.Time.ElapsedTime;
        var ecbSystem =
            SystemAPI.GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>();
        var ecb = ecbSystem.CreateCommandBuffer(state.WorldUnmanaged);

        var playerEntity = SystemAPI.GetSingletonEntity<PlayerTag>();
        var playerPosition = SystemAPI.GetComponent<LocalTransform>(playerEntity).Position;

        // 获取冷却组件查找表（非只读，因为需要修改）
        var cooldownLookup = SystemAPI.GetComponentLookup<EnemyCooldownExpirationTimeStep>(false);

        foreach (
            var (transform, defRef, projectilePrefab, entity) in SystemAPI
                .Query<
                    RefRO<LocalTransform>,
                    RefRO<EnemyDefinitionReference>,
                    RefRO<RangedProjectilePrefab>
                >()
                .WithAll<EnemyTag, RangedAttackTag>()
                .WithEntityAccess()
        )
        {
            // 如果冷却组件启用，说明处于冷却中，跳过
            if (cooldownLookup.IsComponentEnabled(entity))
                continue;

            ref var def = ref defRef.ValueRO.Value.Value;
            var enemyPos = transform.ValueRO.Position;
            var distSq = math.distancesq(enemyPos, playerPosition);

            // 不在攻击范围内
            if (distSq > def.RangedAttackRangeSq)
                continue;

            // 计算朝向玩家的基准角度
            var dirToPlayer = playerPosition - enemyPos;
            var baseAngle = math.atan2(dirToPlayer.x, dirToPlayer.z);

            int bulletCount = def.RangedBulletCount;
            float totalSpreadAngle = def.RangedSpreadAngle;

            // 子弹之间的角度间距
            // 单颗子弹直接朝玩家射击；多颗则在扇形区域内均匀分布
            float angleStep = bulletCount > 1 ? totalSpreadAngle / (bulletCount - 1) : 0f;
            float startAngle = baseAngle - totalSpreadAngle * 0.5f;

            for (int i = 0; i < bulletCount; i++)
            {
                float bulletAngle = bulletCount > 1 ? startAngle + angleStep * i : baseAngle;
                var spawnRotation = quaternion.RotateY(bulletAngle);

                var projectile = ecb.Instantiate(projectilePrefab.ValueRO.Value);
                ecb.SetComponent(
                    projectile,
                    LocalTransform.FromPositionRotation(enemyPos, spawnRotation)
                );

                // 设置敌人子弹数据
                ecb.SetComponent(
                    projectile,
                    new EnemyBulletData
                    {
                        MoveSpeed = def.ProjectileSpeed,
                        AttackDamage = def.AttackDamage,
                        SpawnTime = elapsedTime,
                        MaxExistTime = 6f,
                    }
                );
                ecb.SetComponentEnabled<DestroyEntityFlag>(projectile, false);
            }

            // 进入冷却：设置冷却时间并启用组件
            var cooldown = cooldownLookup.GetRefRW(entity);
            cooldown.ValueRW.Value = elapsedTime + def.AttackCooldown;
            cooldownLookup.SetComponentEnabled(entity, true);
        }
    }
}
