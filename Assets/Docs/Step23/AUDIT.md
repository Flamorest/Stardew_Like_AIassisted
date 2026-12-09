# Step23 实现前审计

未找到AGENTS.md；Step22未实现，不假定存在自动化。Step21四Prefab在Prefabs/Processing/Step21，保留GUID/逻辑占格/配方，仅用PrefabUtility编辑Sprite与移除旧组合标识。已有ore/stone，新加铜铁水晶与普通剑。

PlayerToolController唯一左键与动画接触事件，IToolTarget供MineRock；剑作为普通Item，走同一控制器的特殊分支并复用Hoe挥动时间轴，接触时通知PlayerCombat，不另监听鼠标。PlayerMovement2D/Animator/四向行走完全沿用。无Health，增加轻量HP在PlayerCombat内。

现有InteriorTransition/InteriorRoom Additive原玩家/相机复用，矿洞一份房间配置，MineLevel在Bind时生成并接入恢复顺序。矿洞坐标512起，SaveRoom登记；旧五室内不改。SaveData追加可缺省mine，按种子/楼层/岩石HP与敌人HP差异重建，原drops保存当前未拾取物。切层/离开销毁当前未拾取洞内掉落（明确规则），已入包保留。GridPathfinder.Search纯算法可复用，无第二A*。

基线Logs/Step23/Baseline.json，.s23独立副本原生Unity生成资源与验证；不运行旧Setup，不写正式存档。先验图与150张地图逻辑检查，再实现采矿/战斗/存读档。未经运行项目不宣称通过。

## 最终实现记录

四机器保留原Prefab GUID与业务MonoBehaviour/Collider、Item ID/配方和逻辑占格，仅替换Craftables图与移除旧Product sign组合。新入口最终位于(35.5,71.5)，农舍东北空地；旧屋/田/路/植被未挪动。矿洞是Mine_Interior，Grid原点(512,0)，一个玩家与旧转场，五层四主题。

五个新运行时文件，HP合入PlayerCombat。源代码只改旧六处；主场景仅三个旧序列化块变化：原玩家PrefabInstance加组件/显示子物体、SaveSystem注册与mine组、SceneRoots增加入口。旧五室内/NPC/动物/角色动画和原图/meta保护。地图30×5通过；完整指纹含floor/入口/出口/房间/刷点。深层补三类保底修正首轮缺类型失败；加工回归夹具Distinct旧总数修正后通过，不改原业务。

Windows可见真实渲染已验证采矿、四向挥剑与三类型、F5/F9/跨进程/第五层完成/失败返回；战斗样本站位、隔离目标与补血属于明确夹具，独立HP伤害与死亡另测，不冒充真人连玩。原建造/钓鱼与NPC40项也回归通过。构建渲染/PlayerSettings缓存已还原，临时探针只留Tools源码；正式存档不参与。具体保护结果见Logs/Step23/Audit.json。

视觉审计补充：Unity随Sprite替换更新BoxCollider的SpriteTiling缓存（旧图尺寸/绘制模式），但实际m_Size、m_Offset、AutoTiling关闭状态及碰撞参数完全保留；审计仅归一化该缓存，业务MonoBehaviour逐块完全一致。
