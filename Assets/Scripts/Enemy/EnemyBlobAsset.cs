using Unity.Entities;

/// <summary>
/// 敌人定义 BlobAsset，运行时只读数据
/// </summary>
public struct EnemyDefinitionBlob
{
    public int MaxHealth;
    public float MoveSpeed;
    public int AttackDamage;
    public float AttackCooldown;
    public float AttackDistanceSq;
    public float SeparationRadius;
    public float SeparationWeight;

    // 掉落率数组，索引对应 DropType 枚举
    public BlobArray<float> DropRates;

    // 远程攻击
    public float ProjectileSpeed;
    public float RangedAttackRangeSq;
    public float KeepDistanceSq;
    public float RangedSpreadAngle; // 弧度
    public int RangedBulletCount;

    // 巡逻
    public byte PatrolMode; // PatrolModeEnum
    public float PatrolRadius;
    public float PatrolWaitTime;
    public float PatrolCurveDuration;
}

/// <summary>
/// 引用 EnemyDefinitionBlob 的组件
/// </summary>
public struct EnemyDefinitionReference : IComponentData
{
    public BlobAssetReference<EnemyDefinitionBlob> Value;
}
