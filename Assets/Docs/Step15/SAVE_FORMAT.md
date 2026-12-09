# Step15 JSON v1

单槽：`Path.Combine(Application.persistentDataPath,"StardewVal_Like","save_01.json")`。通过SaveSystem.SavePath或启动日志“Save slot:”查看完整路径；Windows当前工程Company=DefaultCompany、Product=StardewVal_Like，通常位于用户AppData/LocalLow下。本机实际启动日志路径为 C:/Users/sunsh/AppData/LocalLow/DefaultCompany/StardewVal_Like/StardewVal_Like/save_01.json；以运行日志为准，不把路径写死进业务。

写入先完整Capture与校验，JsonUtility.ToJson(data,true)→同目录save_01.json.tmp→新档Move/旧档Replace。正式文件只有成功写完后才替换；失败保留旧档。读取先检查存在/4MiB上限、解析、version1、组/列表数量、稳定ID、数值/位置/日期一致性，全部通过再修改世界。不自动加载，不迁移旧版本。

顶层字段：version/savedAt；playerPosition/playerFacing/selectedHotbar/coins；time(year,season,day,minute)；weather(seed、四概率、kind、已决策日期)；inventory24；chests两组各24；farm(settledDate+96cells)；resources58；drops动态；npcs4；quests4；location(roomId/doorId/returnPosition/returnFacing)。枚举以整数保存：季节0春1夏2秋3冬；天气0晴1雨2雪；资源0整1桩2清除；任务0未接1进行2完成。

minute使用原扩展游戏分钟：1440是00:00、1490是00:50，仍属于同日，1560才进入次日06:00。作物cropId使用seedItem.id；growthDays为原累计有水成长计数，regrowing/regrowProgress保留重复收获状态，显示stage不重复保存。空槽itemId=""、count=0；每格位置由列表索引表示，快捷栏没有第二组物品。

字段示意（**省略了其他必须分组和固定长度项，不是可加载完整档**）：

```json
{
  "version": 1,
  "savedAt": "2026-10-24T00:00:00Z",
  "playerPosition": {"x":31.0,"y":63.0},
  "playerFacing":2,"selectedHotbar":3,"coins":777,
  "time":{"year":2,"season":0,"day":7,"minute":1490},
  "inventory":[{"itemId":"wood","count":23},{"itemId":"","count":0}],
  "resources":[{"id":"res_example","hp":1,"stage":1}],
  "quests":[{"id":"forest_trip","state":1,"visited":true}],
  "location":{"roomId":"","doorId":"","returnPosition":{"x":0.0,"y":0.0},"returnFacing":0}
}
```

自动Editor验收仅使用隔离项目Logs/Step15-SaveFixture/save_01.json；独立程序测试另用Logs/Step15-WindowsFixture。WholeCheckpoint/ApiSnapshot是明确fixture副本，不是额外游戏存档槽。交付时复制测试JSON/报告至主项目Logs保留证据；可在停止测试后仅删除这些测试目录。正式游玩档删除方式：停止Play/程序，按SavePath定位后删除save_01.json；下次F9显示No save。不要误删正式游玩进度来重跑测试。

默认JSON不含Unity对象引用、GUID资产指针、Dictionary、UI、Animator、ParticleSystem、BFS路径。资源ID是场景固定字符串，不是运行InstanceID或坐标。roomId是三原Scene名或户外空串，掉落房间与坐标注册区域必须匹配。
