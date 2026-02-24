using System;
using UnityEngine;

/// <summary>
/// 敌人定义 ScriptableObject，编辑器配置入口
/// </summary>
[CreateAssetMenu(fileName = "EnemyDefinition", menuName = "Game/Enemy Definition")]
public class EnemyDefinitionSO : ScriptableObject
{
    [Header("预制体")]
    [Tooltip("该类型敌人的预制体")]
    public GameObject EnemyPrefab;

    [Header("基础属性")]
    public int MaxHealth = 100;
    public float MoveSpeed = 3f;

    [Header("攻击")]
    public int AttackDamage = 10;
    public float AttackCooldown = 1f;
    public float AttackDistance = 1.2f;

    [Header("分离行为")]
    [Tooltip("群聚分离检测半径")]
    public float SeparationRadius = 1f;

    [Tooltip("分离力度权重")]
    public float SeparationWeight = 2f;

    [Header("掉落表")]
    [Tooltip("每种掉落物独立配置掉落概率，预制体在 Spawner 上统一设置")]
    public DropEntry[] DropTable = new DropEntry[]
    {
        new() { Type = DropType.ExpBall, DropRate = 1f },
    };

    [Header("生成参数")]
    public float BaseSpawnInterval = 2f;

    [Tooltip("生成间隔最小值")]
    public float MinSpawnInterval = 0.3f;

    [Tooltip("每秒减少的间隔时间")]
    public float IntervalDecreaseRate = 0.01f;

    [Header("行为标签")]
    [Tooltip("是否追踪玩家")]
    public bool ChasePlayer = true;

    [Tooltip("近战攻击")]
    public bool MeleeAttack = true;

    [Tooltip("远程攻击")]
    public bool RangedAttack = false;

    [Tooltip("巡逻行为")]
    public bool Patrol = false;

    [Header("远程攻击")]
    [Tooltip("远程弹射物预制体")]
    public GameObject ProjectilePrefab;
    public float ProjectileSpeed = 8f;
    public float RangedAttackRange = 10f;

    [Tooltip("远程敌人与玩家保持的理想距离（仅对追踪型非近战远程敌人生效）")]
    public float KeepDistanceFromPlayer = 6f;

    [Tooltip("扇形展开角度（0-360度）")]
    [Range(0f, 360f)]
    public float RangedSpreadAngle = 30f;

    [Tooltip("每次攻击射出的子弹数量")]
    [Min(1)]
    public int RangedBulletCount = 1;

    [Header("巡逻")]
    public PatrolModeEnum PatrolMode = PatrolModeEnum.CircularRandom;

    [Tooltip("圆形随机巡逻半径（圆心为出生点）")]
    public float PatrolRadius = 5f;

    [Tooltip("到达巡逻点后等待时间")]
    public float PatrolWaitTime = 2f;

    [Tooltip("直线巡逻终点偏移（相对于出生点）")]
    public Vector3 PatrolLineEndOffset = new Vector3(5f, 0f, 0f);

    [Tooltip("动画曲线路径 - X轴")]
    public AnimationCurve PatrolCurveX = AnimationCurve.Linear(0, 0, 1, 5);

    [Tooltip("动画曲线路径 - Z轴")]
    public AnimationCurve PatrolCurveZ = AnimationCurve.Linear(0, 0, 1, 0);

    [Tooltip("动画曲线一个周期的时长")]
    public float PatrolCurveDuration = 4f;
}

public enum PatrolModeEnum : byte
{
    Linear = 0,
    CircularRandom = 1,
    AnimationCurve = 2,
}

/// <summary>
/// 掉落物类型枚举，扩展新掉落物时在这里添加
/// </summary>
public enum DropType : byte
{
    ExpBall = 0,
    CollectAllExpBallProp = 1,

    // 扩展新掉落物在这里添加，同时在 Spawner 上配置对应预制体
    Count,
}

/// <summary>
/// 掉落条目，在 SO 中配置每种掉落物的概率
/// </summary>
[Serializable]
public class DropEntry
{
    public DropType Type;

    [Range(0f, 1f)]
    public float DropRate;
}
