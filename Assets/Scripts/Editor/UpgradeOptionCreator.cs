using UnityEditor;
using UnityEngine;

/// 升级选项SO创建工具
public static class UpgradeOptionCreator
{
    [MenuItem("Tools/Create Default Upgrade Options")]
    public static void CreateDefaultUpgradeOptions()
    {
        string folderPath = "Assets/Resources/UpgradeOptions";

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "UpgradeOptions");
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

        if (AssetDatabase.LoadAssetAtPath<UpgradeOptionSO>(path) != null)
        {
            Debug.Log($"跳过已存在的: {fileName}");
            return;
        }

        var option = ScriptableObject.CreateInstance<UpgradeOptionSO>();
        option.upgradeName = name;
        option.description = desc;
        option.upgradeType = type;
        option.rarity = rarity;
        option.value = value;
        option.isPercentage = isPercentage;

        AssetDatabase.CreateAsset(option, path);
        Debug.Log($"已创建: {fileName} ({rarity})");
    }
}
