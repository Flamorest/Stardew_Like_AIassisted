# Step16 开工审计（修改前）

2026-10-24。依据 Step00–15 README/DELIVERY、现有业务源码、Step12 精确裁切/布局与 Step14 季节映射；完整前序文档留存 Logs/Step16-PriorDocs.txt。无 AGENTS.md、ARCHITECTURE.md、INTERFACE_CONTRACT.md。

## 必须修复

- 输入互斥：PlayerDropInput 仅检查 Dialogue/Quest，箱子/商店/合成/背包中 G 仍会丢物。PlayerInteraction E 只检查 ActionLocked，未检查业务面板。复用 InventoryUI.IsWorldInputBlocked。
- UI：CanvasScaler 1280×720，491×262 下字号12–20仅约4.5–7.5屏幕像素；箱子两列、Shop四行以及NPC上方任务条需要真实多分辨率截图核对并精简布局。现有深绿/金色、Canvas/EventSystem和24槽语义保留。
- 操作提示：PlayerInteraction 仅按E时局部OverlapCircleAll；InteractionUI只有4秒台词，无可达目标E提示。复用同一前向查询/原Canvas，避免全图扫描。
- 最终证据：Step15只有 Development Windows Build；本步必须独立 Release，真实启动、双进程隔离存档与继续操作。过往截图只有491×262，未验证四分辨率。

## 建议优化

- 音频：Assets 包括素材目录未检出wav/ogg/mp3/aiff/flac；现有源码无音效接线。可本地生成原创短WAV并用两个显式AudioSource。音量/文件和实际成功事件接线须验证；静默读档不发送WeatherChanged，环境声必须采样恢复后的房间/天气。
- 成功反馈：工具已有动画和资源闪色；农业GridToolHit是尝试事件，不应直接当成功音效。拾取、制作、交易、任务、礼物应在成功提交后反馈。
- 室内：Step12布局、门/床/柜台与双卧室通路已有证据，不移动旧家具。仅考虑无碰撞地毯/墙饰或复用现有Sprite，先看图再选；风险大者保留并说明。
- 性能：原天气是两套有上限粒子、NPC仅目标变化BFS，季节Apply有缓存；没有证据支持重写。新增提示采用局部非分配查询并限频，音频固定两个Source。

## 暂不处理

背景音乐/语音、地图扩建、建筑/钓鱼、角色重画、商业发行、网络资源下载、存档版本升级。保留SaveData v1、全部稳定ID/原PNG/meta/SO/Prefab、原PPU/PixelCamera与室内碰撞。人工听音/人工长时间试玩如无人执行，明确NOT TESTED。

## 实施及验证边界

审计先于代码/场景变更。先保存全部Assets/Packages/ProjectSettings SHA-256与场景/源码备份，再在隔离副本用Unity原生API增量接线；不调用旧Builder/Setup。生成场景前后逐块比较，禁止删除原对象。自动化Input System/uGUI/物理测试与API日期/材料夹具分开记载；用户正式save_01.json不写入。
