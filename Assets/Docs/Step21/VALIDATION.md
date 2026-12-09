# Step21 真实验证

Unity6000.3.6f1；独立.s21 Assets/Packages/ProjectSettings；独立Logs/Step21/PlayFixture和WindowsFixture/save_01.json。原SaveSystem启动时打印正式槽路径是初始日志，探针随后设置TestDirectory，所有测试F5/F9/床自动保存均在独立槽。

测试供应木石/原料、玩家站位、原时钟API逐tick推进属于夹具；真实E、工作台Craft按钮、B/左键放置、加工选择/开始/收取、商店出售按钮、床E、F5/F9通过实际Input System/uGUI执行。九配方其余产品也经原Shop.Sell事务验证价格/数量，没有把API夹具写成手工游玩。

|运行|状态|通过项数（含通用入口检查）|
|---|---|---:|
|Play|PASS|101|
|Windows-write|PASS|101|
|Windows-read|PASS|11|
|Windows-idle|PASS|7|

Play/Windows write覆盖四制作与真实放置、九配方单次扣料/到时/手动收取/原店出售、非法放置、Processing/Ready禁止拆除、满包保留、两同类不同原料/时刻独立生产、跨季年绝对分钟、非法记录拒绝、重复F9与Step20旧档。Windows read在独立新进程恢复90分钟剩余，真实门/床E跨日后Ready，保存待领/再次加载再收取并保存Idle；第三进程Idle核对成品仅在背包，重复F9无复制。

回归：PlacementRegression.md为原建造/箱子/工作台/旧完整存档真实入口；FishingRegression.md为原钓鱼全流程；NpcRegression.md为原真实地图A* API。具体最终标记以日志为准，未运行不算通过。原资源保护最终以Audit.json为准。

失败历史：首轮夹具一次AdvanceTime跨多个小时触发原时钟长帧日界截断，导致南瓜未到时并影响下一配方，已改原时钟逐tick推进；业务计时算法无改动。Windows首次读档探针使用过时的房门站位而未进入，随后空引用；修为读取实际InteriorDoor位置，保留首轮日志。Editor生成ShopEntry为struct，初稿调整局部副本不会保存价格；修为索引回写并由原生检查保证产品高于原料。没有隐藏这些失败。

环境：后台Editor SearchInit ArgumentOutOfRange、Windows退出ComputeBuffer析构警告分别保留；不声称Console零警告，不修改License/Hub/.NET。编译与业务通过看完成标记。人工长时间连续游玩、听感与全部画幅NOT TESTED。

截图包括Craft-0…3、Placed、Processing、Ready、Sold、IndependentBatches、LoadedProcessing、SleepReady、Collected。Windows进度条已改Unity内置UI精灵，Play早期截图可能保留旧布纹条，仅展示UI迭代。
