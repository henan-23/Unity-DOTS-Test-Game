# 🎮 DOTS Survivor - High Performance Bullet Hell Game

<p align="center">
  <img src="docs/screenshots/gameplay.gif" alt="Gameplay" width="600"/>
</p>

A high-performance survivor-style bullet hell game built with **Unity DOTS (Data-Oriented Technology Stack)** and **ECS (Entity Component System)** architecture. Designed to handle thousands of entities while maintaining buttery smooth 60+ FPS gameplay.

## ✨ Features

- **🚀 Built with Unity DOTS** - Leveraging ECS, Burst Compiler, and Job System for maximum performance
- **⚡ High Entity Count** - Handle 1000+ enemies simultaneously with consistent frame rates
- **🎯 Auto-targeting Combat** - Smart projectile system that automatically targets nearest enemies
- **📈 Progressive Difficulty** - Enemy spawn rate increases over time for escalating challenge
- **🔄 Upgrade System** - Level up and choose from randomized upgrades with rarity tiers
- **💥 Bullet Mechanics** - Pierce and split upgrades for devastating combo attacks

## 🎯 Performance Highlights

| Metric | Value |
|--------|-------|
| Entity Count | 10000+ enemies |
| Target FPS | 150+ stable |
| Physics System | Unity Physics (DOTS) |
| Rendering | Entities Graphics |

## 🏗️ Technical Architecture

### Core Systems

```
┌─────────────────────────────────────────────────────────────┐
│                    DOTS Architecture                        │
├─────────────────────────────────────────────────────────────┤
│  PlayerInputSystem     → CharacterMoveSystem                │
│  EnemySpawnSystem      → EnemyMoveToPlayerSystem            │
│  PlayerAttackSystem    → BulletHitAttackSystem              │
│  ProcessDamageSystem   → DestroyEntitySystem                │
│  PlayerLevelUpSystem   → ApplyPlayerUpgradeSystem           │
└─────────────────────────────────────────────────────────────┘
```

### Key Components

| Component | Description |
|-----------|-------------|
| `PlayerTag` | Identifies player entity for singleton queries |
| `EnemyTag` | Marks enemy entities for batch processing |
| `BulletHitData` | Stores bullet speed, damage, pierce, and split data |
| `PlayerStats` | Manages upgrade multipliers and bonuses |
| `PlayerLevel` | Tracks experience and level progression |

### Burst-Compiled Jobs

All performance-critical systems utilize `[BurstCompile]` for near-native performance:

- `EnemyMoveToPlayerJob` - Parallel enemy AI movement
- `BulletHitAttackJob` - Physics trigger event processing
- `EnemyAttackJob` - Collision-based damage dealing

## 📦 Requirements

- Unity 6 or later
- Entities package 1.3.0+
- Unity Physics package
- Burst package

## 🚀 Getting Started

1. Clone the repository
```bash
git clone https://github.com/yourusername/dots-survivor.git
```

2. Open in Unity 6+
3. Open `Assets/Scenes/Game.unity`
4. Press Play!

### Controls

| Input | Action |
|-------|--------|
| WASD / Arrow Keys | Move |
| - | Auto-attack (no input needed) |

## 📸 Screenshots

<p align="center">
  <i>Add your gameplay screenshots here</i>
</p>

<!-- 
![Gameplay Screenshot 1](docs/screenshots/combat.png)
![Upgrade UI](docs/screenshots/upgrade-ui.png)
![Massive Enemy Wave](docs/screenshots/enemy-wave.png)
-->

## 🎮 Gameplay Systems

### Combat
- Auto-targeting projectile system with configurable detection range
- Damage buffer system for frame-accurate hit processing
- Cooldown-based attack timing

### Enemies
- Dynamic spawn system with time-based difficulty scaling
- Circle-spawning around player for fair gameplay
- Collision-based melee attacks with cooldowns

### Upgrades
- 6 upgrade types: Attack Damage, Attack Speed, Move Speed, Max Health, Bullet Pierce, Bullet Split
- Rarity system: Common, Uncommon, Rare, Epic, Legendary
- Weight-based random selection

## 🛠️ Project Structure

```
Assets/Scripts/
├── PlayerAuthoring.cs      # Player entity & systems
├── EnemyAuthoring.cs       # Enemy entity & AI systems
├── EnemySpawnerAuthoring.cs # Enemy spawning logic
├── BulletHitAuthoring.cs   # Projectile systems
├── CharacterAuthoring.cs   # Shared character components
├── PlayerStatsAuthoring.cs # Upgrade & leveling systems
├── DestroyEntitySystem.cs  # Entity cleanup & drops
├── UI/                     # UI controllers
└── Editor/                 # Editor tools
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
