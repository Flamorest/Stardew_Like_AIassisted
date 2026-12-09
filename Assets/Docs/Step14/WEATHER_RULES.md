# Step14 天气与水分规则

唯一日期键为 GameTime.(Year,Season,Day)。原00:00–01:50属于同一扩展游戏日，02:00或床边E才推进日期。初始Play读取日期，不重设日历/流速。

numeric date hash v1（uint unchecked）：seed XOR year*73856093 XOR (season+1)*19349663 XOR day*83492791；依次 xor>>16、乘0x7feb352d、xor>>15、乘0x846ca68b、xor>>16；高24bit除16777216得到[0,1)。小于当季概率则春/夏/秋Rain、冬Snow，否则Sunny。不使用全局Unity Random或string.GetHashCode。seed1414；概率 .30/.20/.35/.40 可Inspector调整。

EnsureWeatherForDate缓存完整日期，同日重复调用零重抽、零广播；ResolutionCount只统计新日期。WeatherChanged只在枚举真正变化时触发。SeasonChanged与DayChanged同次跨季仍只决策一次。当天修改seed/概率不会改变已定结果，下个日期使用新参数。

FarmField每日固定顺序：昨日watered决定一次growth/regrow → 原季节限制作物清除 → 每格watered=false → Ensure今日天气 → 标记农田已结算今日 → Rain湿润所有tilled格。天气事件只能湿润已结算当前日期的田地，从而无论天气/农田谁先订阅DayChanged，都不会为昨日补雨或被稍后的干燥清掉。

当天新Till直接读取CurrentWeather，Rain即湿；雪/晴不湿。当前日Preview Rain湿润旧耕地但不生长；预览切回Sunny不主动蒸发水，仍由下一次正常跨日干燥。Rain→Rain虽不广播，农田末尾仍每新日施雨。雪从不等价于雨。

NPC坏天气仅白天两个时段覆盖为各自shelter；晚上仍原晚间点。新日期天气事件等待原NewDay先复位再一次规划，HourChanged随后不会重复；同日天气改变才即时重新选目标。Rain→Snow同目标不重复BFS。

Editor预览菜单不新增玩家UI/按键；视觉季节预览不改日期/作物/任务，Restore current season恢复真实季节。强制天气可超出当季规则，仅用于效果检查；真实天气仍严格按当季规则。Step15尚未实现持久化。
