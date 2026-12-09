# Step16：最终整合与体验精修

## 1. 目标与边界

在现有半岛经营原型上改善小窗口可读性、交互与声音反馈，验证完整经营流程和Windows64 Release。没有新增大玩法、改变世界尺度或升级存档版本。个人本地学习素材，不作外部分发或商业授权声明。

## 2. 与 Step00–15 的依赖

继续使用 Peninsula_Game 与三个 Step12 Additive 室内。复用原角色/动画/前向交互、24槽/共享8槽、拾取/资源、农田/跨日、箱子/合成/交易、四NPC/任务、季节/天气及Step15恢复顺序。没有调用历史Setup或重建地图。

## 3. 模块与实现

UI仍为深绿金色、同一业务Canvas与EventSystem。CanvasScaler参考640×360、按高度适配，调整原RectTransform/字号；业务面板显示时隐藏HUD图形和快捷栏，保留日期淡幕组件运行。E和G复用IsWorldInputBlocked。PlayerInteraction同一局部查询复用于E提示，固定16Collider缓冲、每0.12秒更新，按E立即重新查询；不扫描全场景。

唯一新运行时文件GameAudio：显式引用SaveSystem的原状态拥有者和工作台；两个AudioSource负责短音与循环雨声。资源/农业/拾取/制作/交易/礼物/领奖成功提交后发送小事件，音频只订阅、不修改业务。LateUpdate采样恢复后的天气/房间，兼容静默F9。仅新增三张无碰撞地毯实例，保留全部旧家具、碰撞与FootSorting。

## 4. 文件与 Inspector 配置

- `Assets/Scripts/Polish/GameAudio.cs`：effectsVolume、rainVolume及8个clip、两个Source。
- 原PlayerInteraction：reach/radius；原InteractionUI：hint、duration。
- 原CanvasScaler、各Text.fontSize/RectTransform可手调。`Step16Setup`第一次接线，重跑保留手调；新增缺失的帮助底板/HUD CanvasGroup后不重复生成。
- `Assets/Audio/Step16/`：Tools/Step16/make_audio.py生成的原创PCM短音；详见AUDIO_ASSET_MAP。
- `Assets/Art/Interiors/Step16/`：原Furniture.png直接RGBA裁切，详见ART_POLISH_NOTES。

## 5. 给未来扩展的接口

继续调用原TryCraft、Buy/Sell、TryGiveGift、TryTurnIn、Save/Load。成功事件可供后续轻量表现订阅；不要用库存变化猜测业务成功。未来钓鱼/建造需另立任务，不在本步提前开发。SaveData仍v1，无新持久字段。

## 6. 跨 Step 影响

Step03/10/13交互统一遵守业务面板屏蔽；Step02在所有模态界面中禁止G/ShiftG，关闭后恢复。音频依赖Step14天气和Step12房间的当前状态，Step15无需发送额外天气/跨日事件。资源与农业仅增加成功通知，不改变数量、成长、天气决策或奖励算法。

`原输入 → 原业务提交 → 成功事件 → GameAudio`；`静默Load → 原状态恢复 → 音频采样天气/房间`。HUD CanvasGroup透明隐藏保留日期淡幕，不能替换成SetActive(false)。

## 7. 验收入口与证据

菜单：Tools/Farm Lab/Setup Step16、Run Step16 continuous acceptance；批处理入口Step16Validation.Run、Step16Boundary.Run、Step16Capture.Before/After、Step16BuildCheck.Build。仅在隔离副本跑自动验收，SaveSystem.TestDirectory指向工程Logs，绝不使用用户正式槽。

UI/四分辨率截图见UI_BEFORE_AFTER；完整真实输入报告见PLAYMODE_VALIDATION；API/季节/声音/性能见VALIDATION。Release产物与运行状态、实际统计见DELIVERY及Logs/Step16-*。所有键鼠自动化均标明，不能当作人工试玩。

## 8. 限制与可选优化

491×262物理像素有限，辅助标签仍小于常见大窗口；已保留最主要信息和按钮。没有BGM/语音/复杂混音。原创短音为占位音色，人工听感、长期人工试玩与其他机器兼容为NOT TESTED。日期加速/强制天气/注入材料只用于独立测试，不计入自然成长；贯通测试中的少量工具和材料夹具逐条记录。

沿用原型默认300G/空背包与Editor F8工具准备方式，未扩展工具获取玩法。Release普通新游戏不能按Editor调试键注入工具；可先在Editor F8准备后F5，再在普通Release中F9继续同一正式槽。自动验收只用隔离槽，不替用户创建/覆盖正式存档。
