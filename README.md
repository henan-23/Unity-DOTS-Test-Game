# 🎮 DOTS Survivor - High Performance Bullet Hell Game

<p align="center">
  <img src="https://github.com/henan-23/Unity-DOTS-Test-Game/blob/main/Assets/Resources/Image/2026-03-07221504-ezgif.com-video-to-gif-converter.gif?raw=true" alt="Gameplay Demo" width="600"/>
</p>

A high-performance survivor-style bullet hell game built with **Unity DOTS (Data-Oriented Technology Stack)** and **ECS (Entity Component System)** architecture. This project serves as a **technical portfolio piece** demonstrating advanced game programming skills — including data-oriented design, multithreaded job systems, and large-scale entity management — developed as part of a **Digital Media** degree program.

> 🎓 **Portfolio Project** — Demonstrates proficiency in Unity DOTS/ECS, Burst-compiled parallel jobs, spatial hashing, ScriptableObject-driven configuration, and full gameplay loop (combat → progression → UI).

## ✨ Features

- **🚀 Unity DOTS** — ECS + Burst Compiler + Job System for maximum throughput
- **⚡ High Entity Count** — 15,000 enemies simultaneously at 120 FPS via SpatialHash optimization
- **🎯 Auto-targeting Combat** — Projectile system targeting nearest enemies with pierce & split mechanics
- **🔫 Ranged Enemies** — Enemy units with bullet-based ranged attacks
- **💎 Experience & Drops** — EXP ball drop + auto-collect system on kill
- **📈 Progressive Difficulty** — Spawn rate escalates over time; enemy patrol + chase AI
- **🔄 Upgrade System** — 6 upgrade types × 5 rarity tiers, ScriptableObject-driven config
- **❤️ Health Regen** — Player passive HP regeneration system
- **💥 Damage Numbers** — Floating damage number VFX
- **📊 Performance Monitor** — In-game `GamePerformance` profiling overlay

## 🎯 Performance Highlights

| Metric | Value |
|--------|-------|
| Entity Count | 15,000 enemies simultaneous |
| Frame Rate | 120 FPS stable |
| Spatial Acceleration | Custom `SpatialHash` (O(1) neighbor lookup) |
| Physics System | Unity Physics (DOTS) |
| Rendering | Entities Graphics (URP) |

### ⚔️ GameObject vs DOTS/ECS Performance Comparison

| | Traditional GameObject | DOTS/ECS (This Project) |
|---|---|---|
| **1,000 Enemies** | ~45 FPS | 120 FPS |
| **5,000 Enemies** | ~12 FPS (unplayable) | 120 FPS |
| **15,000 Enemies** | ❌ Crash / < 5 FPS | ✅ 120 FPS stable |
| **Memory per Entity** | ~2 KB (scattered heap) | ~64 B (contiguous chunk) |
| **CPU Utilization** | Single-thread main loop | Multi-core via Job System |
| **Cache Efficiency** | Poor (pointer chasing) | Excellent (linear memory) |

> 💡 The DOTS architecture achieves **30× entity throughput** compared to the traditional `MonoBehaviour + Update()` pattern by leveraging data-oriented memory layout, Burst-compiled native code, and parallel job scheduling.


## 🏗️ Technical Architecture

### System Pipeline

```
┌─────────────────────────────────────────────────────────────┐
│                     DOTS System Pipeline                    │
├─────────────────────────────────────────────────────────────┤
│  PlayerInputSystem        → CharacterMoveSystem             │
│  EnemySpawnSystem         → EnemyPatrolSystem               │
│  EnemyMoveToPlayerSystem  → EnemyRangedAttackSystem         │
│  PlayerAttackSystem       → BulletHitAttackSystem           │
│  DamageEventSystem        → ProcessDamageSystem             │
│  GameOverSystem           → DestroyEntitySystem             │
│  PlayerLevelUpSystem      → ApplyPlayerUpgradeSystem        │
│  PlayerHealthRegenSystem  → PlayerUISystem                  │
│  ExpBallSystem            → CollectAllExpBallPropSystem     │
└─────────────────────────────────────────────────────────────┘
```

### Key Components

| Component | Description |
|-----------|-------------|
| `PlayerTag` | Identifies player entity for singleton queries |
| `EnemyTag` | Marks enemy entities for batch processing |
| `BulletHitData` | Bullet speed, damage, pierce count, split count |
| `PlayerStats` | Upgrade multipliers and combat bonuses |
| `PlayerLevel` | XP tracking and level progression |
| `EnemyDefinitionSO` | ScriptableObject-driven enemy configuration |
| `SpatialHash` | O(1) spatial neighbor lookup for collision/targeting |

### Burst-Compiled Jobs

All performance-critical systems use `[BurstCompile]` for near-native speed:

- `EnemyMoveToPlayerJob` — Parallel enemy AI movement
- `BulletHitAttackJob` — Physics trigger event processing
- `EnemyAttackJob` — Collision-based melee damage
- `EnemyRangedAttackSystem` — Parallel ranged bullet spawning

## 📦 Requirements

- Unity 6 or later
- Entities package 1.3.0+
- Unity Physics package
- Burst package
- Universal Render Pipeline (URP)

## 📱 Android Build (安卓打包)

> ✅ 本项目已完成安卓平台适配，可以完美打包到 Android 设备运行。

切换到 **`feature/android-build`** 分支即可获取安卓构建所需的全部配置：

```bash
git checkout feature/android-build
```

### 安卓分支包含的改动

| 内容 | 说明 |
|------|------|
| 🎮 **虚拟摇杆** | 浮动式触屏摇杆，触摸时出现、拖动控制方向、抬起后隐藏 |
| ⏸️ **移动端 UI** | 暂停按钮等移动端专用 UI 控件 |
| 🔧 **Gradle 模板** | `baseProjectTemplate.gradle`、`settingsTemplate.gradle`、`gradleTemplate.properties` |
| ⚙️ **渲染管线适配** | URP 移动端渲染配置优化 |
| 📋 **Input System** | 触屏输入绑定，虚拟 Gamepad 映射 |

### 安卓构建步骤

1. 切换到 `feature/android-build` 分支
2. Unity 中 **File → Build Settings → Android**，点击 **Switch Platform**
3. 确保 Player Settings 中 Scripting Backend 为 **IL2CPP**
4. 点击 **Build** 或 **Build And Run**

## 🚀 Getting Started

1. Clone the repository
```bash
git clone https://github.com/henan-23/DOTS_Survivor.git
```

2. Open in Unity 6+
3. Open `Assets/Scenes/GameScene.unity`
4. Press **Play**

> 📱 如需安卓构建，请先切换到 `feature/android-build` 分支（参见上方 [Android Build](#-android-build-安卓打包) 章节）

### Controls

| Input | Action |
|-------|--------|
| WASD / Arrow Keys | Move (PC) |
| 虚拟摇杆 (触屏) | Move (Android) |
| *(none)* | Auto-attack (fully automatic) |

## 📸 Screenshots

| Combat Scene | Upgrade UI | Massive Enemy Wave |
|:---:|:---:|:---:|
| ![Combat — 10K enemies, 119 FPS](docs/screenshots/combat.png) | ![Upgrade Selection UI](docs/screenshots/upgrade-ui.png) | ![14,758 enemies at 119 FPS](docs/screenshots/enemy-wave.png) |
| 10K+ enemies, damage numbers, Lv.11 | 3-card upgrade selection with rarity tiers | 14,758 enemies, still 119 FPS |

## 🎮 Gameplay Systems

### Combat
- Auto-targeting projectiles with configurable detection range
- Pierce and Split bullet upgrades for combo chains
- Frame-accurate damage buffer via `DamageEventSystem`
- Enemy ranged attack system with independent bullet entities

### Enemies
- ScriptableObject-defined enemy types (`EnemyDefinitionSO`)
- Circle-spawning around player with time-based difficulty ramp
- Dual AI: patrol idle behavior + chase-on-detect behavior
- Melee and ranged attack modes with individual cooldowns

### Progression
- Kill enemies → drop EXP balls → auto-collected by player
- Level-up triggers upgrade selection screen
- 6 upgrades: Attack Damage, Attack Speed, Move Speed, Max Health, Bullet Pierce, Bullet Split
- 5 rarity tiers: Common → Uncommon → Rare → Epic → Legendary (weight-based)

### UI
- Main Menu, In-Game HUD, Pause, Level-Up selection, Game Over screens
- Floating damage numbers (`DamageNumberManager`)
- Health bar with camera-facing billboard rendering

## 🛠️ Project Structure

```
Assets/Scripts/
├── Combat/
│   ├── BulletHitAuthoring.cs        # Player projectile system
│   ├── EnemyBulletAuthoring.cs      # Enemy ranged projectiles
│   ├── DamageEventSystem.cs         # Frame-accurate hit processing
│   ├── ExpBallAuthoring.cs          # EXP drop entities
│   └── CollectAllExpBallPropAuthoring.cs
├── Core/
│   ├── SpatialHash.cs               # O(1) spatial acceleration
│   ├── GamePerformance.cs           # Runtime perf monitor
│   ├── GameOverSystem.cs
│   ├── DestroyEntitySystem.cs
│   └── CharacterAuthoring.cs        # Shared character base
├── Enemy/
│   ├── EnemyAuthoring.cs
│   ├── EnemyDefinitionSO.cs         # SO-driven enemy config
│   ├── EnemySpawnerAuthoring.cs
│   ├── EnemyPatrolSystem.cs
│   └── EnemyRangedAttackSystem.cs
├── Player/
│   ├── PlayerAuthoring.cs
│   ├── PlayerAttackSystem.cs
│   ├── PlayerStatsAuthoring.cs
│   ├── PlayerHealthRegenSystem.cs
│   └── PlayerUISystem.cs
├── Upgrade/
│   ├── UpgradeOptionSO.cs
│   └── UpgradeOptionsManager.cs
├── UI/
│   ├── MainMenuUI.cs / GameUIController.cs
│   ├── LevelUpUI.cs / PauseGameUI.cs / GamerOverUI.cs
│   ├── DamageNumberManager.cs
│   └── UIEventBridge.cs
├── Test/
│   ├── MemoryBenchmark.cs           # Memory stress test tool
│   └── MovementJobTest.cs
└── Editor/
    └── UpgradeOptionCreator.cs      # Editor utility
```

## 🤝 Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🙏 Acknowledgments

- Unity DOTS Team for the incredible framework
- Vampire Survivors for the genre inspiration

---

<p align="center">
  Made with ❤️ and Unity DOTS
</p>
