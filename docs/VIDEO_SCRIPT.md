# YouTube 视频脚本大纲

## 视频信息

| 项目 | 内容 |
|------|------|
| **时长** | 60-90秒 |
| **类型** | 演示/Showcase |
| **目标** | 展示 DOTS 性能优势，吸引技术向观众 |

---

## 脚本结构

### 🎬 开场 (0:00 - 0:10)

**画面**: 传统实现，敌人多时明显卡顿
**旁白**:
> "传统 Unity 游戏处理大量实体时往往会这样..."

**画面切换**: FPS 计数器显示 15-20 FPS

---

### 💥 震撼转场 (0:10 - 0:15)

**画面**: 快速切换到 DOTS 版本，流畅运行
**音效**: 冲击音效

**旁白**:
> "但如果用 Unity DOTS 重构呢？"

---

### ✨ 核心展示 (0:15 - 0:45)

**第一段 (0:15-0:25)**
**画面**: 游戏实际运行，大量敌人涌向玩家
**旁白**:
> "1000+ 个敌人同时追踪玩家，每帧都在计算 AI 路径"

**配字幕**: 
- "1000+ Active Enemies"
- "Real-time Pathfinding"

---

**第二段 (0:25-0:35)**
**画面**: 玩家攻击，子弹穿透多个敌人
**旁白**:
> "子弹系统支持穿透和分裂，物理碰撞检测每帧处理数百次"

**配字幕**:
- "Pierce & Split Mechanics"
- "Burst-Compiled Physics"

---

**第三段 (0:35-0:45)**
**画面**: 右上角显示稳定的 60 FPS
**旁白**:
> "而这一切，稳定运行在 60 帧以上"

**画面切换**: Profiler 截图对比

---

### 🔧 技术亮点 (0:45 - 1:05)

**快速闪过的技术关键词动画或文字卡片**:

1. **ECS Architecture**
   - "Data-Oriented Design"
   
2. **Burst Compiler**
   - "Near-Native Performance"
   
3. **Job System**
   - "Parallel Processing"
   
4. **Unity Physics**
   - "DOTS-Native Collision"

**旁白**:
> "关键技术：ECS 架构、Burst 编译器、Job 并行系统、以及 DOTS 原生物理"

---

### 📈 数据对比 (1:05 - 1:15)

**画面**: 动态柱状图/对比图

| 对比项 | Before | After |
|--------|--------|-------|
| FPS | 15-20 | 60+ |
| 实体数 | ~200 | 1000+ |
| GC | 频繁 | 零 |

**旁白**:
> "从 15 帧提升到 60 帧，支持的实体数提升 5 倍，完全消除了 GC 卡顿"

---

### 🎯 收尾 (1:15 - 1:25)

**画面**: 游戏 Logo + GitHub 链接

**旁白**:
> "完整源码已开源，链接在描述区。如果觉得有用，别忘了点赞订阅！"

**配字幕**:
- "⭐ Star on GitHub"
- "🔔 Subscribe for More"

---

## 制作清单

### 需要录制的素材

- [ ] 低帧率对比片段 (可用旧版本或模拟)
- [ ] 完整游戏演示 (30秒以上 gameplay)
- [ ] 近景子弹穿透效果
- [ ] 大量敌人的广角镜头
- [ ] Unity Profiler 截图
- [ ] FPS 计数器在运行

### 后期需求

- [ ] 背景音乐 (推荐: 电子/合成器风格)
- [ ] 冲击转场音效
- [ ] 字幕/动态文字
- [ ] 简单的图表动画

### 视频描述模板

```
🎮 DOTS Survivor - Unity DOTS Performance Showcase

Built a survivor-style game with Unity DOTS handling 1000+ enemies at 60 FPS!

⏱️ Timestamps:
0:00 - Problem: Traditional Performance Issues
0:10 - Solution: Unity DOTS
0:15 - Gameplay Demo
0:45 - Technical Breakdown
1:05 - Performance Comparison

🔗 Links:
GitHub: [link]
Blog Post: [link]

💻 Tech Stack:
• Unity 6
• Entities (ECS)
• Burst Compiler
• Unity Physics

📚 Learn More:
• Unity DOTS Documentation: [link]
• My DOTS Tutorial: [link]

#Unity #DOTS #GameDev #Performance #ECS
```

### 缩略图建议

**设计要素**:
1. 游戏截图作为背景 (大量敌人场景)
2. 大号文字: "1000+ ENEMIES"
3. 副标题: "60 FPS" (绿色高亮)
4. Unity DOTS Logo
5. 惊讶表情或向上箭头图标

**配色**: 使用对比色 (黄/红 + 深色背景)
