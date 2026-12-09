# Step17 开工审计

2026-10-25。先读取任务书、根README、Step03/09/12/14/15/16交付与源码。无工程AGENTS/ARCHITECTURE/INTERFACE_CONTRACT文件。完整前序文档在Logs/Step17-PriorDocs.txt；基线与备份在Step17-Baseline.json、Step17-Before。用户Unity编辑器正在运行，验证使用独立副本；接回前保护源场景磁盘SHA，不结束用户进程。

## 现有链路与保护

- 唯一Player_Blonde：原Rigidbody2D/胶囊、Animator、SpriteRenderer、FootSorting/PixelCamera。Step03 Girl.controller的Direction/Walking/ToolActive控制24个状态，旧80张384×384、180PPU、脚底(192,40)。工具旧4帧，.16s命中/.32s结束，回调OnToolAnimationHit/End带去重。保留旧资产，Stage17另建完整Controller/Clip，不混入旧Sprite。
- 原24槽/共享8槽，ToolKind原枚举None/Axe/Pickaxe/Hoe/WateringCan；新增FishingRod只追加枚举值，保留旧序号。PlayerToolController是唯一世界左键入口，应在同一处转入钓鱼。
- 模态由InventoryUI.IsWorldInputBlocked屏蔽原工具/E/G；钓鱼活跃态要纳入同一屏蔽并阻止切槽/开包并发。原转场/Load显式blockedInputs可增钓鱼组件，日期变化取消；F5/F9活动钓鱼Busy。
- 原鱼店ShopCatalog16条、300G空包，原21物品显式SaveSystem.items。只追加1竿/9鱼和10条商品，竿100G，九鱼只卖；复用原Buy/Sell试算提交。SaveData.cs v1完全保留，已有物品ID/58资源ID/四NPC任务/两箱不改。
- GameAudio两个Source和8个原创短WAV，可复用轻量钓鱼提示事件，不另建管理器。
- Water Tilemap覆盖全96×80（包括地面下方），不能仅HasTile(Water)判水。Ground实际陆地、GroundDetails的Surf/Board、DeepWaterCollision阻止玩家入水；中央池塘是中心(44,49)、半径4.8×3.2的源地图椭圆。应同时读取原Tile/地表与明确池塘区域，排除浪花/沙地/码头；前向路径查障碍，不能只按世界高度或颜色判水。

## 源素材实际扫描

行走1254×1254；斧/镐/锄及四类钓鱼1402×1122；水壶1230×1278；鱼图480×304；tools2为336×384，均RGBA。工具和钓鱼新文件修改于10月24日晚，只有同名版本，采用本次文件；旧坐标无效。Alpha部分透明较多，逐帧分离主体与线/水花，统一脚底和身体高度，保存原RGBA，不改原PNG/meta。

行走左右四帧仍全张腿：用户已明确批准“用现有像素制作非AI收腿补帧”；仅在派生输出中重排现有腿/鞋像素，保留源图并记录精确操作。水壶Up的倒水仍向右，作为源瑕疵记录，不换回旧帧或AI重绘。五帧工具命中重新按实际金属头/倾倒帧配置，不照抄旧.16s。

## 执行与证据边界

先全量切176帧并接原Animator，检查点A真实键鼠/四向工具有效无效测试后才接钓鱼业务。随后少量FishDefinition/FishingController/FishingUI，必要的水面查询保持小型显式配置；张力/距离一个小游戏窗口。海6/淡3权重可复现抽取，完整可购买竿路径在Editor和Release验证。API日期/材料/摆位与自然走路明确分开；存档只写Logs隔离槽并复制旧v1做兼容。最后原生非Development Step17构建、截图、全量保护审计；不调用任何旧Setup/Builder、不改Hub/License/.NET/证书。
