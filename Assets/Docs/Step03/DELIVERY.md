# Step 03 交付

Game 场景同一玩家已连接新少女的 Idle/Walk 和 16 个工具方向动作，旧 Rival 资产保留。80 个实际使用帧、脚底锚点和已确认的四个 Tools.png 正面图标见 ANIMATION_MAP 与两张预览。

F7→F8 注入 Axe/Pickaxe/Hoe/Watering Can；1–4 选择、左键使用、G/Shift+G 丢弃，离开范围再返回拾取。E 与四名海滩 NPC 交谈，Esc/4 秒关闭。地图、原七物品、背包与掉落实现沿用。

Step04 接 IToolTarget + WorldItemSpawner.Spawn；Step06 订阅 PlayerToolController.GridToolHit(ToolKind, Vector3Int)。本步不修改农业 Tilemap。

真实测试结果在 VALIDATION.md / PLAYMODE_VALIDATION.md。原画中 Pickaxe 朝左第三帧反向、背向动作侧挥/侧洒已明确记录，仍待用户在 Game View 人工确认连续动画观感。
