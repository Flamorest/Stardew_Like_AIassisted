# Step15 实际交付

原 Peninsula_Game 已增量接入单槽 JSON：F5保存、F9读取、床边E淡幕完成后自动保存；当前Play回档和停止再Play后从磁盘恢复均通过。保存玩家/朝向/快捷选中、24槽、钱包、两箱、96格农田、58资源的Whole/Stump/Removed及HP、户外/三室内掉落、四NPC关系/送礼/位置、四任务/visited、完整日期扩展分钟、当日天气缓存/seed/概率、三室内地点和实际户外回程。Ready仍动态查询，不存第四状态。

新增运行代码只有 Assets/Scripts/Save/SaveData.cs、SaveSystem.cs 两个核心文件。未新增单例、状态服务层、通用接口、存档ID组件或运行时反射扫描。原组件补短状态入口：GameTime、WeatherSystem、FarmField、GatherableResource、PlayerWallet、InventorySlots、PlayerInventory、NpcInteractable、NpcScheduleMover、QuestJournal、InteriorTransition、WorldItemSpawner；SeasonalVisuals/WeatherVFX补独立外观刷新；SleepInteractable补成功睡觉通知；InventoryDebugInput把测试种子键移到Shift+F9。总共16个旧运行文件小改，原业务算法/静态定义不重写，完整逐项接口见SAVE_STATE_MAP。

场景1185→1196序列化块，1185旧块全部保留，只改61旧块：58资源各追加一次persistentId、原Canvas子项追加反馈条、原Editor提示F9改Shift+F9、SceneRoots追加唯一存档根。未移动旧Transform/门/Collider/农田/NPC或修改原UI位置、Prefab引用；原398张PNG、847个meta、既有SO/Prefab/动画、三个室内Scene及工程设置保护。资源ID保留在场景并经重复Setup检查，不取运行InstanceID、当前数组顺序或坐标。

运行恢复先完整预检文件/ID/数量/日期，失败不清包/卸屋；通过后静默恢复各所有者，再按原转场绑定屋/镜头与真实返回点，按阶段刷新季节，恢复NPC路线，最后一次通知视图并解锁。加载不发DayChanged/SeasonChanged/HourChanged/WeatherChanged，不增加ResolutionCount，不生长/施雨/送礼/奖励。原资源有ID时Removed隐藏且保留对象，早档可以恢复整树，后期档可以恢复清除；初始树桩没有新增第二次树桩阶段。掉落逐堆生成不合并/位移，原玩家传送后才计算owner锁。

**最终36项Editor/API、64项Play检查通过，0失败。** Editor配置9项，单独Play内API27项；完整50项含三次Play与跨Play读盘，另补14项读档后箱/制作/买卖/礼物/任务/成熟收获和进屋中F9边界回归。NPC恢复瞬间定向检查不重复计入64项。9张真实491×262 Game View均已查看，反馈为原Canvas中的深绿金字小条；业务模态打开时隐藏，避免覆盖商店标题，未挡日期/快捷栏/J，三个室内无世界雨雪。

Editor/API实际覆盖：唯一性、21Item/4Crop/2Chest/58Resource/4NPC/4Quest/3Room稳定ID/引用、重复Setup保留手调参数/资源摆位/HUD和室内字节；Capture→JSON→Parse全字段一致；No save、坏JSON/缺组/版本/未知物品资源任务房间/非法堆叠拒绝且世界原样；午夜00:50原日期、全部槽/空格/满堆/箱slot23、不同农田阶段/成熟/草莓与蓝莓复收计数、干格在Rain读档仍干、Snow不施雨、资源部分HP/矿石/Removed与反向恢复、同物品相邻掉落不合并及室内语义、GiftedToday/独立NPC/Completed与Active+visited/Ready；加载零跨日/天气决策/奖励，最终事件读到完整状态；保存零业务事件；.tmp写失败保留旧正式档；读后次日只长一次并释放日礼物限制。

真实输入实际覆盖：F8和ShiftF9（不误加载）、锄地/雨水/播种/水壶、斧砍桩/木掉落拾取/镐击半血石；NPC E/赠礼/任务接取提交、森林区域实际WASD到访；两箱E/Shift点击、I/Tab背包重排到slot23、工作台制作、室内柜台买卖、G/ShiftG；F5真实写JSON，随后清包/扣款/收获/资源清空/改任务关系/冬季天气日期，再F9逐字段恢复；四NPC解除恢复暂停前位置/朝向精确匹配，随后原路线继续走；重复F9无重复掉落/奖励；已丢owner锁物品离开再返回可拾取；早期整树与后期清除两方向切换；三室内分别F5、卸载后F9回原位置、原南门E回实际返回点，三屋连续往返保持唯一原对象；室内恢复掉落实际拾取一次；床E自动保存次日成长/天气已结算且读档不多一天；工具未结束/日期淡幕拒绝F5/F9；02:00不触发床存档；第三次Play先确认原初态，再F9读出同一磁盘档并验证E/I/Tab/J正常。

fixture边界：户外远程站位/材料补充/两个箱独立内容、API成长和冬季日期、已验证测试JSON两份切换、床前Spring湿作物是声明的准备数据，不声称自然等待整季/全程走遍。工具、E、WASD、uGUI、F5/F9经过原Input System。Editor只写.s15/Logs/Step15-SaveFixture，交付复制到主Logs留证据；没有覆盖用户save_01.json。

**Windows64 Development构建成功（0构建错误），两个独立进程写盘/读取通过。** 可执行文件 Builds/Step15-Windows/Step15.exe（约232MB构建内容）。第一个进程通过合成F5写Logs/Step15-WindowsFixture，退出；第二进程确认300G/空包初态，再合成F9，验证1234G、木23、已播种湿田growth0、Active+visited森林任务和解锁。结果 Logs/Step15-WindowsBuild/Write/Read.txt；原生日志同名前缀.log。临时探针源码保留 Tools/Step15/PlayerSmokeProbe.cs.txt，仅复制进隔离副本并用FARM_LAB_SAVE_SMOKE构建，交付Assets不含探针。普通启动该开发构建不启用探针；它不是发行版性能/多设备兼容验收。

Windows构建在隔离副本内自动写了URP预过滤/运行时设置缓存和Standalone batching配置，差异记录Logs/Step15-BuildChanged-*；随后以开工原文件完整还原副本这三文件，再做最终原生导入/编译与导出检查。主工程原设置一直未改，未把构建缓存导回主工程。

失败/修正保留：首次启动因本步新meta在主工程/副本独立导入GUID不同，未完成同步使验收类未找到；统一本步新资产原生GUID后运行，历史meta不改。首次Editor用Application.CanStreamedLevelBeLoaded在Edit模式判断构建表失败，改为EditorBuildSettings；真正Play进屋仍用原运行接口。第一轮Play位置测试函数意外改写比较快照，第二轮则在解锁正常行走约.3秒后断言位置误把行走视为恢复偏差；改为只读取最终通知时快照，定向记录证明四人的保存/通知位置完全一致、稍后继续行走。之后完整36+50及额外14项业务回归通过。首次/第二次报告与Motion日志在Logs/Step15-{FirstLaunch,FirstEditor,FirstPlay,SecondPlay,Motion}，不隐去失败，不改业务以迎合延迟断言。

原生流程：隔离.s15，独立Library与复用PackageCache Junction，GUID对齐；只调用本步Setup/Validation/PlayCheck/BuildCheck，不调用旧Builder/Setup，不手写场景YAML。测试/截图/构建成功后做全量基线与逐块场景审计，导出清单及最终源码/资产字节核对在Logs/Step15-{Baseline,SceneDiff,Preflight,Export,FinalAudit}；最后解除链接再清理副本，保留原PackageCache与测试证据/Windows构建。

NOT TESTED：人工多分辨率、长期连续手动、发行版性能/其他机器兼容；没有声称全平台或自然长时间经营。Unity后台Search索引、TLS/授权与播放器退出的引擎ComputeBuffer释放提示独立记录，不等同项目C#错误；最终项目C#错误0，统计见Logs/Step15-LogStats.json。未改License/Hub/.NET/证书或外部环境。

视觉修正：首版顶部透明文字偏靠边，改为独立深绿反馈小条；后续读档商店截图发现默认提示与商店标题相叠，增加业务模态下隐藏。已重跑原跨Play3项和读档业务14项（替换同项旧记录，不重复计数）、更新J/商店截图并重建/复测Windows程序。
