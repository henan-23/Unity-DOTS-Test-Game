using UnityEditor;
using UnityEngine;

/// 升级选项SO创建工具
public static class UpgradeOptionCreator
{
    [MenuItem("Tools/Create Default Upgrade Options")]
    public static void CreateDefaultUpgradeOptions()
    {
        string folderPath = "Assets/Resources/SO/UpgradeOptions";

        if (
            !AssetDatabase.IsValidFolder("Assets/Resources")
            || !AssetDatabase.IsValidFolder(folderPath)
        )
        {
            Debug.Log("Assets/Resources/SO/UpgradeOptions Is Not Exist");
            return;
        }

        // ===== 普通品质 (Common) =====
        CreateOption(
            folderPath,
            "Common_AttackDamage_5",
            "攻击力+5%",
            "提升5%攻击伤害",
            UpgradeType.AttackDamage,
            UpgradeRarity.Common,
            0.05f,
            true
        );
        CreateOption(
            folderPath,
            "Common_AttackSpeed_5",
            "攻击速度+5%",
            "提升5%攻击速度",
            UpgradeType.AttackSpeed,
            UpgradeRarity.Common,
            0.05f,
            true
        );
        CreateOption(
            folderPath,
            "Common_MoveSpeed_5",
            "移速+5%",
            "提升5%移动速度",
            UpgradeType.MoveSpeed,
            UpgradeRarity.Common,
            0.05f,
            true
        );
        CreateOption(
            folderPath,
            "Common_MaxHealth_10",
            "生命+10",
            "增加10点最大生命值",
            UpgradeType.MaxHealth,
            UpgradeRarity.Common,
            10f,
            false
        );
        CreateOption(
            folderPath,
            "Common_BulletSplit_1",
            "子弹分裂+1",
            "子弹分裂数量+1",
            UpgradeType.BulletSplit,
            UpgradeRarity.Common,
            1f,
            false
        );
        CreateOption(
            folderPath,
            "Common_BulletPierce_1",
            "子弹穿透+1",
            "子弹穿透数量+1",
            UpgradeType.BulletPierce,
            UpgradeRarity.Common,
            1f,
            false
        );

        // ===== 优秀品质 (Uncommon) =====
        CreateOption(
            folderPath,
            "Uncommon_AttackDamage_10",
            "攻击力+10%",
            "提升10%攻击伤害",
            UpgradeType.AttackDamage,
            UpgradeRarity.Uncommon,
            0.1f,
            true
        );
        CreateOption(
            folderPath,
            "Uncommon_AttackSpeed_10",
            "攻击速度+10%",
            "提升10%攻击速度",
            UpgradeType.AttackSpeed,
            UpgradeRarity.Uncommon,
            0.1f,
            true
        );
        CreateOption(
            folderPath,
            "Uncommon_MoveSpeed_10",
            "移速+10%",
            "提升10%移动速度",
            UpgradeType.MoveSpeed,
            UpgradeRarity.Uncommon,
            0.1f,
            true
        );
        CreateOption(
            folderPath,
            "Uncommon_MaxHealth_25",
            "生命+25",
            "增加25点最大生命值",
            UpgradeType.MaxHealth,
            UpgradeRarity.Uncommon,
            25f,
            false
        );
        CreateOption(
            folderPath,
            "Uncommon_BulletSplit_1",
            "子弹分裂+1",
            "子弹分裂数量+1",
            UpgradeType.BulletSplit,
            UpgradeRarity.Uncommon,
            1f,
            false
        );
        CreateOption(
            folderPath,
            "Uncommon_BulletPierce_2",
            "子弹穿透+2",
            "子弹穿透数量+2",
            UpgradeType.BulletPierce,
            UpgradeRarity.Uncommon,
            2f,
            false
        );

        // ===== 稀有品质 (Rare) =====
        CreateOption(
            folderPath,
            "Rare_AttackDamage_20",
            "攻击力+20%",
            "提升20%攻击伤害",
            UpgradeType.AttackDamage,
            UpgradeRarity.Rare,
            0.2f,
            true
        );
        CreateOption(
            folderPath,
            "Rare_AttackSpeed_20",
            "攻击速度+20%",
            "提升20%攻击速度",
            UpgradeType.AttackSpeed,
            UpgradeRarity.Rare,
            0.2f,
            true
        );
        CreateOption(
            folderPath,
            "Rare_MoveSpeed_15",
            "移速+15%",
            "提升15%移动速度",
            UpgradeType.MoveSpeed,
            UpgradeRarity.Rare,
            0.15f,
            true
        );
        CreateOption(
            folderPath,
            "Rare_MaxHealth_50",
            "生命+50",
            "增加50点最大生命值",
            UpgradeType.MaxHealth,
            UpgradeRarity.Rare,
            50f,
            false
        );
        CreateOption(
            folderPath,
            "Rare_BulletSplit_2",
            "子弹分裂+2",
            "子弹分裂数量+2",
            UpgradeType.BulletSplit,
            UpgradeRarity.Rare,
            2f,
            false
        );
        CreateOption(
            folderPath,
            "Rare_BulletPierce_3",
            "子弹穿透+3",
            "子弹穿透数量+3",
            UpgradeType.BulletPierce,
            UpgradeRarity.Rare,
            3f,
            false
        );

        // ===== 史诗品质 (Epic) =====
        CreateOption(
            folderPath,
            "Epic_AttackDamage_35",
            "攻击力+35%",
            "大幅提升35%攻击伤害",
            UpgradeType.AttackDamage,
            UpgradeRarity.Epic,
            0.35f,
            true
        );
        CreateOption(
            folderPath,
            "Epic_AttackSpeed_30",
            "攻击速度+30%",
            "大幅提升30%攻击速度",
            UpgradeType.AttackSpeed,
            UpgradeRarity.Epic,
            0.3f,
            true
        );
        CreateOption(
            folderPath,
            "Epic_MoveSpeed_25",
            "移速+25%",
            "大幅提升25%移动速度",
            UpgradeType.MoveSpeed,
            UpgradeRarity.Epic,
            0.25f,
            true
        );
        CreateOption(
            folderPath,
            "Epic_MaxHealth_100",
            "生命+100",
            "增加100点最大生命值",
            UpgradeType.MaxHealth,
            UpgradeRarity.Epic,
            100f,
            false
        );
        CreateOption(
            folderPath,
            "Epic_BulletSplit_3",
            "子弹分裂+3",
            "子弹分裂数量+3",
            UpgradeType.BulletSplit,
            UpgradeRarity.Epic,
            3f,
            false
        );
        CreateOption(
            folderPath,
            "Epic_BulletPierce_5",
            "子弹穿透+5",
            "子弹穿透数量+5",
            UpgradeType.BulletPierce,
            UpgradeRarity.Epic,
            5f,
            false
        );

        // ===== 传说品质 (Legendary) =====
        CreateOption(
            folderPath,
            "Legendary_AttackDamage_50",
            "攻击力+50%",
            "巨幅提升50%攻击伤害",
            UpgradeType.AttackDamage,
            UpgradeRarity.Legendary,
            0.5f,
            true
        );
        CreateOption(
            folderPath,
            "Legendary_AttackSpeed_50",
            "攻击速度+50%",
            "巨幅提升50%攻击速度",
            UpgradeType.AttackSpeed,
            UpgradeRarity.Legendary,
            0.5f,
            true
        );
        CreateOption(
            folderPath,
            "Legendary_MoveSpeed_40",
            "移速+40%",
            "巨幅提升40%移动速度",
            UpgradeType.MoveSpeed,
            UpgradeRarity.Legendary,
            0.4f,
            true
        );
        CreateOption(
            folderPath,
            "Legendary_MaxHealth_200",
            "生命+200",
            "增加200点最大生命值",
            UpgradeType.MaxHealth,
            UpgradeRarity.Legendary,
            200f,
            false
        );
        CreateOption(
            folderPath,
            "Legendary_BulletSplit_5",
            "子弹分裂+5",
            "子弹分裂数量+5",
            UpgradeType.BulletSplit,
            UpgradeRarity.Legendary,
            5f,
            false
        );
        CreateOption(
            folderPath,
            "Legendary_BulletPierce_10",
            "子弹穿透+10",
            "子弹穿透数量+10",
            UpgradeType.BulletPierce,
            UpgradeRarity.Legendary,
            10f,
            false
        );

        // ===== 每秒回血 (HealthRegen) =====
        CreateOption(folderPath, "Common_HealthRegen_1", "回血+1/秒", "每秒恢复1点生命", UpgradeType.HealthRegen, UpgradeRarity.Common, 1f, false);
        CreateOption(folderPath, "Uncommon_HealthRegen_2", "回血+2/秒", "每秒恢复2点生命", UpgradeType.HealthRegen, UpgradeRarity.Uncommon, 2f, false);
        CreateOption(folderPath, "Rare_HealthRegen_4", "回血+4/秒", "每秒恢复4点生命", UpgradeType.HealthRegen, UpgradeRarity.Rare, 4f, false);
        CreateOption(folderPath, "Epic_HealthRegen_8", "回血+8/秒", "每秒恢复8点生命", UpgradeType.HealthRegen, UpgradeRarity.Epic, 8f, false);
        CreateOption(folderPath, "Legendary_HealthRegen_15", "回血+15/秒", "每秒恢复15点生命", UpgradeType.HealthRegen, UpgradeRarity.Legendary, 15f, false);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("已创建默认升级选项（含稀有度）！");
    }

    private static void CreateOption(
        string folderPath,
        string fileName,
        string name,
        string desc,
        UpgradeType type,
        UpgradeRarity rarity,
        float value,
        bool isPercentage
    )
    {
        string path = $"{folderPath}/{fileName}.asset";
        UpgradeOptionSO option = AssetDatabase.LoadAssetAtPath<UpgradeOptionSO>(path);
        bool isNew = false;

        if (option == null)
        {
            option = ScriptableObject.CreateInstance<UpgradeOptionSO>();
            isNew = true;
        }

        option.upgradeName = name;
        option.description = desc;
        option.upgradeType = type;
        option.rarity = rarity;
        option.value = value;
        option.isPercentage = isPercentage;

        if (isNew)
        {
            AssetDatabase.CreateAsset(option, path);
            Debug.Log($"已创建: {fileName} ({rarity})");
        }
        else
        {
            EditorUtility.SetDirty(option);
            Debug.Log($"已更新: {fileName} ({rarity})");
        }
    }
}
