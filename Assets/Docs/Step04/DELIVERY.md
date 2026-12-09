# Step 04 交付

新增核心运行时脚本只有 **1 个：GatherableResource.cs**，包含 HP、闪色、树桩阶段、独立概率掉落和最终结算保护。新增 Step04Setup / Validation / PlayCheck；只增量修改 Game 场景。Step03Setup 增加“已有 IToolTarget 时不再挂探针”的检查，根 README 增加导航。

58 个现有资源生效：Oak 19、Pine 17、独立树桩各 1、Stone 12、Ore 1、Weed 7。树身 4/5 次变树桩，再 2 次清除；石头 2 次、矿石 3 次、草 1 次。掉落范围和概率见 README 表格。没有新美术、物品定义、装备栏或拾取实现。

Unity 6000.3.6f1 原生编译、17 项数据/接线检查、61 项真实 Play 检查全部通过，包括满包/部分拾取、重复结算、G/Shift+G、背包 UI、NPC 对话、树干/海水碰撞、路线、相机及二次 Play 恢复。主编辑器窗口后续被手动操作并最小化，最终验证在同工程短路径副本完成，确认原场景磁盘没有并发修改后回写。

实际树身/树桩/清空截图已查看。用户连续动画与多分辨率观感、Windows 独立构建未验证；Step03 原画朝向问题保留。批处理 UnityEditor.Search 索引初始化存在越界异常，未阻断玩法验收，详见 VALIDATION 与 Logs/Step04-Play.log。

最短复查：重新打开 Game → Play → F7→F8 → 1/Axe 砍 (20,64) Oak 4+2 次；2/Pickaxe 敲 (24,57) Stone 2 次、(22,58) Ore 3 次；海滩 NPC 面前 E。

Step05 尚未接入每日刷新，需要后续定义初始资源/刷新规则；Step06 继续订阅现有 GridToolHit(ToolKind, Vector3Int)，与 Axe/Pickaxe 采集分支独立。本步无再生、存档或农业。
