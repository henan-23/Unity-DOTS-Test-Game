# 🎮 DOTS Survivor — High-Performance Bullet Hell Survivor

<p align="center">
  <img src="Assets/Resources/Image/2026-03-07221504-ezgif.com-video-to-gif-converter.gif" alt="Gameplay" width="600"/>
</p>

A high-performance survivor-style bullet hell game built entirely with **Unity DOTS (Data-Oriented Technology Stack)** — ECS architecture, Burst Compiler, and the Job System. Designed to handle **10,000+ entities on screen** while maintaining stable 150+ FPS.

Inspired by *Vampire Survivors*, this project demonstrates how to build a complete game loop using pure ECS: player input, combat, enemy AI, loot drops, leveling, and UI — all within the DOTS paradigm.

## ✨ Features

- **Pure ECS Architecture** — All gameplay logic runs through `ISystem` and `IJobEntity` with zero managed system overhead
- **Burst-Compiled Parallel Jobs** — Movement, combat, damage processing, and entity cleanup all run as parallel jobs
- **10,000+ Simultaneous Enemies** — Spatial hashing and BlobAsset-driven enemy definitions keep things fast
- **Auto-Targeting Projectile System** — Physics-based trigger detection with AABB overlap queries for nearest-enemy targeting
- **Bullet Pierce & Split** — Projectiles can pierce through multiple enemies and split into multiple bullets on hit
- **Progressive Difficulty** — Per-enemy-type spawn intervals that decrease over time with configurable min/max rates
- **Upgrade System** — 7 upgrade types across 5 rarity tiers (Common → Legendary), ScriptableObject-driven with weighted random selection
- **Health Regeneration** — Float-precision accumulator that ticks every frame and heals when a full point accumulates
- **BlobAsset Enemy Definitions** — Enemy stats, AI behavior, attack patterns, and drop tables are all stored in BlobAssets for cache-friendly access
- **Ranged Enemy AI** — Enemies can have ranged attacks with configurable projectile prefabs, in addition to melee collision attacks
- **Enemy Patrol Behavior** — Enemies can patrol in configurable patterns before engaging the player
- **Drop System** — Enemies drop experience orbs and items based on per-type drop rate tables
- **Damage Number Popups** — Floating damage numbers rendered via managed bridge
- **Game Over & Restart** — Full game lifecycle with main menu, pause, and game over screens

## 🏗️ Architecture

### System Execution Flow

```
┌─ Initialization ──────────────────────────────────────────────┐
│  CharacterInitializationSystem                                │
│  EnemySpawnSystem                                             │
└───────────────────────────────────────────────────────────────┘
         ↓
┌─ Simulation ──────────────────────────────────────────────────┐
│  PlayerInputSystem      → CharacterMoveSystem (Parallel Job)  │
│  EnemyMoveToPlayerSystem (Parallel Job + SpatialHash)         │
│  EnemyPatrolSystem                                            │
│  PlayerAttackSystem     → MoveBulletHitSystem (Parallel Job)  │
│  EnemyAttackSystem      → EnemyRangedAttackSystem             │
│  ProcessDamageThisFrameSystem (Parallel Job)                  │
│  PlayerLevelUpCheckSystem                                     │
│  ApplyPlayerUpgradeSystem                                     │
│  PlayerHealthRegenSystem                                      │
│  DamageEventSystem      → PlayerUISystem                      │
│  GameOverSystem                                               │
└───────────────────────────────────────────────────────────────┘
         ↓
┌─ Physics ─────────────────────────────────────────────────────┐
│  BulletHitAttackSystem (ITriggerEventsJob)                    │
└───────────────────────────────────────────────────────────────┘
         ↓
┌─ End of Frame ────────────────────────────────────────────────┐
│  DestroyEntitySystem                                          │
│    ├─ ProcessEnemyDropsJob (Parallel)                         │
│    └─ DestroyFlaggedEntitiesJob (Parallel)                    │
│  EnemyCountUpdateSystem                                       │
└───────────────────────────────────────────────────────────────┘
```

### Key ECS Components

| Component | Description |
|-----------|-------------|
| `PlayerTag` | Singleton marker for the player entity |
| `EnemyTag` | Marks enemy entities for batch queries |
| `CharacterMoveSpeed` / `CharacterMoveDirection` | Shared movement data for all characters |
| `CharacterMaxHitPoints` / `CharacterCurrentHitPoints` | Health system components |
| `DamageThisFrame` | Buffer that accumulates damage events each frame |
| `BulletHitData` | Bullet speed, damage, pierce remaining, split count, lifetime |
| `HitEnemyRecord` | Per-bullet buffer tracking which enemies have been hit (prevents double-hit) |
| `PlayerStatsCache` | Cached player stats rebuilt from upgrade history on level-up |
| `PlayerStatEntry` | Buffer storing individual upgrade records |
| `PlayerLevel` | Experience, level, and progression thresholds |
| `EnemyDefinitionReference` | BlobAssetReference to enemy stats, AI config, and drop tables |
| `EnemySpawnEntry` | Per-enemy-type spawn configuration (interval, timer, difficulty scaling) |
| `DestroyEntityFlag` | Enableable component for deferred entity destruction |

### Burst-Compiled Parallel Jobs

| Job | Description |
|-----|-------------|
| `CharacterMoveJob` | Moves all characters via `PhysicsVelocity`, reads BlobAsset speed for enemies |
| `MoveBulletJob` | Translates bullets forward, marks expired bullets for destruction |
| `EnemyMoveToPlayerJob` | Enemy AI with spatial hashing for separation, configurable behavior modes |
| `BulletHitAttackJob` | Processes physics trigger events, applies damage, handles pierce logic |
| `EnemyAttackJob` | Melee collision damage with cooldown timers |
| `ProcessDamageJob` | Sums damage buffer per entity, flags dead entities for cleanup |
| `ProcessEnemyDropsJob` | Spawns loot drops from dead enemies based on BlobAsset drop tables |
| `DestroyFlaggedEntitiesJob` | Batch destroys all flagged entities |
| `LockRotationJob` | Zeroes inverse inertia to prevent physics-driven rotation |
| `PlayerAnimationJob` | Drives material property animation index from movement state |

## 📁 Project Structure

```
Assets/Scripts/
├── Core/                      # Shared components & foundational systems
│   ├── CharacterAuthoring.cs      # Character components, movement, damage, animation
│   ├── DestroyEntitySystem.cs     # Entity cleanup + enemy drop spawning
│   ├── GameOverSystem.cs          # Game state lifecycle
│   ├── SpatialHash.cs             # Spatial hashing for enemy separation
│   ├── BillboardAuthoring.cs      # Billboard rendering
│   ├── CameraTargetBridge.cs      # ECS ↔ Cinemachine bridge
│   └── GamePerformance.cs         # Performance monitoring
│
├── Player/                    # Player-specific systems
│   ├── PlayerAuthoring.cs         # Player entity, input system, attack data
│   ├── PlayerAttackSystem.cs      # Auto-targeting + bullet spawning
│   ├── PlayerStatsAuthoring.cs    # Upgrade system (stats cache, level-up, apply)
│   ├── PlayerHealthRegenSystem.cs # Per-frame health regeneration
│   ├── PlayerHealthBarBridge.cs   # ECS → UI health bar sync
│   └── PlayerUISystem.cs         # Player UI event dispatching
│
├── Combat/                    # Projectile & damage systems
│   ├── BulletHitAuthoring.cs      # Bullet components, movement, hit detection
│   ├── DamageEventSystem.cs       # Damage event processing
│   ├── EnemyBulletAuthoring.cs    # Enemy projectile system
│   ├── ExpBallAuthoring.cs        # Experience orb pickup
│   └── CollectAllExpBallPropAuthoring.cs  # AoE experience collection
│
├── Enemy/                     # Enemy AI & spawning
│   ├── EnemyAuthoring.cs          # Enemy entity, AI movement, melee attack
│   ├── EnemySpawnerAuthoring.cs   # Spawn system with difficulty scaling
│   ├── EnemyDefinitionSO.cs       # ScriptableObject enemy templates
│   ├── EnemyBlobAsset.cs          # BlobAsset definition for enemy data
│   ├── EnemyBehaviorTags.cs       # AI behavior markers
│   ├── EnemyPatrolSystem.cs       # Patrol AI behavior
│   └── EnemyRangedAttackSystem.cs # Ranged enemy projectile attacks
│
├── Upgrade/                   # Upgrade & progression
│   ├── UpgradeOptionSO.cs         # Upgrade ScriptableObject (7 types × 5 rarities)
│   └── UpgradeOptionsManager.cs   # Weighted random upgrade selection
│
├── UI/                        # UI controllers (MonoBehaviour)
│   ├── GameUIController.cs        # Root UI manager
│   ├── InGameUI.cs                # HUD (health, exp, enemy count, timer)
│   ├── LevelUpUI.cs               # Upgrade selection panel
│   ├── MainMenuUI.cs              # Main menu
│   ├── PauseGameUI.cs             # Pause menu
│   ├── GamerOverUI.cs             # Game over screen
│   ├── DamageNumberManager.cs     # Floating damage numbers
│   ├── UIEventBridge.cs           # ECS ↔ UI event bridge
│   └── UIEventDataAuthoring.cs    # UI event singleton
│
├── Editor/                    # Editor tooling
│   └── UpgradeOptionCreator.cs    # Batch upgrade SO creation
│
└── Test/                      # Benchmarks & tests
    ├── MemoryBenchmark.cs
    └── MovementJobTest.cs
```

## 📦 Requirements

- **Unity 6** (6000.x) or later
- Entities 1.3.0+
- Unity Physics
- Burst Compiler
- Cinemachine (camera follow)
- Input System (new Input System package)

## 🚀 Getting Started

```bash
git clone https://github.com/henan-23/Unity-DOTS-Test-Game.git
```

1. Open the project in **Unity 6+**
2. Open `Assets/Scenes/Game.unity`
3. Press **Play** ▶️

### Controls

| Input | Action |
|-------|--------|
| WASD / Arrow Keys | Move |
| Attacks fire automatically | — |

## 🎮 Gameplay Details

### Combat System
- Auto-targeting scans a configurable AABB detection volume for the nearest enemy using physics overlap queries
- Bullets travel at configurable speed with a maximum lifetime, destroyed via enableable `DestroyEntityFlag`
- Pierce: bullets pass through enemies, decrementing a counter; destroyed when pierce runs out
- Split: on hit, bullets can spawn multiple child bullets in a cone pattern
- Per-bullet `HitEnemyRecord` buffer prevents the same bullet from damaging the same enemy twice
- Damage is accumulated in per-entity `DamageThisFrame` buffers and processed in a single parallel job

### Enemy System
- Multiple enemy types defined via `EnemyDefinitionSO` → baked into BlobAssets at authoring time
- Each enemy type has independent spawn intervals that decrease over game time (configurable base, min, and decrease rate)
- Enemies spawn in a circle around the player at a configurable distance
- AI movement uses spatial hashing for enemy–enemy separation to prevent stacking
- Support for both melee (collision-based with cooldown) and ranged (projectile-based) attacks
- Drop tables are stored per-enemy-type in BlobAssets, resolved at destruction time

### Upgrade System
- On level-up, the game pauses and presents 3 random upgrade options
- 7 upgrade types: Attack Damage, Attack Speed, Move Speed, Max Health, Bullet Pierce, Bullet Split, Health Regen
- 5 rarity tiers: Common, Uncommon, Rare, Epic, Legendary — each with configurable weight
- Stats are rebuilt from the full upgrade history buffer (`PlayerStatEntry`) on each upgrade, not incrementally — ensures correctness with percentage-based multipliers
- Adding new upgrade types requires only: adding an enum value, a cache field, a switch case, and a ScriptableObject asset

## 📄 License

This project is licensed under the MIT License — see the [LICENSE](LICENSE) file for details.

## 🙏 Acknowledgments

- Unity DOTS Team for the ECS framework
- *Vampire Survivors* for genre inspiration

---

<p align="center">
  Made with ❤️ and Unity DOTS
</p>
