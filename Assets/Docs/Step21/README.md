# Step21：生产加工与游戏时间

## 1. 目标与边界

四台可制作/放置机器、九条静态SO配方，Idle→Processing→Ready→Idle一批加工；没有队列/燃料/离线现实生产/自动化/升级。原场景 Peninsula_Game.unity，地图与既有设施不重建。

## 2. 与前后步骤的联系

Step05同一GameTime完整日期→绝对分钟；Step06四作物与Step20蛋/奶/羊毛→原料；Step08原工作台/分页制作机器；Step09原商店出售产品；Step18原合法区/碰撞/占格/回收→机器实例；Step15原JSON v1 placedRecords→加工状态；Step16同Canvas模态/颜色/拾取音。Step22可调用TryStart/TryCollect，使用原背包事务，不能跳过检查或复制定时系统；本步没有自动投料/收货。

## 3. 模块与状态流转

ProcessingRecipe仅静态ID、机器类型、输入输出及数量、游戏分钟。ProcessingMachine实例保存Recipe/StartMinute，State由当前绝对时间推导。绝对分钟=完整年季日×1440+扩展MinuteOfDay，不取小时模，不用DateTime/Time.deltaTime。TimeChanged只刷新标记/打开面板；访问、Capture与Restore不需要逐帧扣计时。ProcessingUI只管四行选择/开始/进度/收取。与原PlayerInteraction同根Collider，仍唯一E入口。

投料用Slots.Clone→TryRemoveItem→CopyFrom回调同时写配方/开始时刻；收取先整笔试加，再CopyFrom回调清配方。满包保持Ready，重复按钮不再扣/领。两台机器持有独立字段，SO无运行状态。开始与收货沿原NotifyPickup播放声音，完成用产品小标识，不添加新音源。

## 4. 配置与数值

Data/Processing/Step21九ProcessingRecipe与四PlaceableDefinition，Data/Recipes/Step21四工作台配方。可调durationGameMinutes/inputCount/outputCount；售价只在原BeachShop目录，不在UI硬编码。机器材料wood8+stone3。占地蛋黄酱/罐1×1、压榨/织布2×1，外观与碰撞分开，原16PPU/Point/脚底排序。精准裁切/替代声明见PROCESSING_ASSET_MAP与预览；价格详见配方表。

## 5. 后续业务接口

ProcessingMachine.TryStart(ProcessingRecipe)、TryCollect()返回是否整笔成功，RefreshState()只刷新表现；机器Busy/满包/原料不足不消耗资产。Bind显式注入SaveSystem/ProcessingUI，无全场扫描。处理记录仍属于PlacedObject；不要创建第二份MachineSave列表或通过移除实例取走未完成资产。

## 6. 跨 Step 修改与兼容

PlacedRecord只增加processingRecipe与processingStart(long)，缺省空/0=Idle；状态和输出由配方/结束时间推导，避免保存两份矛盾数据。SaveSystem恢复原时间后，Placement.Restore重建并Bind，再Restore加工记录，刷新Ready，没有扣料/发货。预检拒绝未知配方、未来/负时间、非机器夹带加工状态。Placement.Remove与预览拒绝Processing/Ready；原回收满包掉设备规则沿用。InventoryUI把加工面板纳入原模态与Esc/I/Tab关闭；F9/转场/走远时关闭。原ID、五室内、NPC/角色动画/养殖代码保持。

## 7. 使用与验证

打开 Assets/Scenes/Peninsula_Game.unity→Play。采集木8石3→农舍东侧原工作台E→末页选择设备并制作。将设备移到前8快捷格，1–8选中，B进入建造，原合法区x27…36/y62…69中绿色格左键放；Shift左键回收空闲设备，Esc退出。靠近E→选择配方→START PROCESSING；正常走动/进屋/睡觉让游戏时间推进，Ready后E→COLLECT→原鱼店Sell出售。F5/F9沿用，重启后按F9恢复。

真实验证、夹具边界、失败与未测见VALIDATION。测试全部独立Logs/Step21槽，正式LocalLow不参与。Tools/Step21/Probe.cs.txt为显式CLI探针源，仅隔离副本临时导入；正常启动不创建探针。各运行命令/日志留在Logs，截图为真实Play/Windows画面，非绘制演示。

## 8. 限制与下一步

专用压榨机/织布机外观为原图构件组合，瓶罐产品有替代，详见预览。默认白蛋无玩家取得路径，正常蛋黄酱用棕蛋；九数据配方均单独验证，不扩做白鸡。可放置范围完全沿用Step18；无室内机器，无群体自动化。改时间/日历长度或删除正在用的配方会改变已有批次解释，不提供旧配方数值迁移。人工长时试玩/听感未测试。
