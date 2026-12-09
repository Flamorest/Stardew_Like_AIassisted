# 音效来源与接线

开工Assets（包括素材目录）未找到wav/ogg/mp3/aiff/flac，日志Step16-AudioInventory.json为空。原Main Camera有AudioListener；本步在Step16_Polish增两个AudioSource，没有联网下载或第三方音乐。

所有文件由`Tools/Step16/make_audio.py`原创生成：Python标准库math/random/wave/struct，固定seed1616，单声道22050Hz/PCM16。短音正弦+确定性噪声、4ms起音和平方衰减；雨声4秒低通噪声、首尾25ms缓冲，循环播放。原始波形文件真实导入Unity AudioClip；不是空占位引用。

|文件 Assets/Audio/Step16/|长度|真实触发|
|---|---|---|
|Click.wav|.06s|原业务面板开关状态改变|
|Chop.wav|.17s|GatherableResource接受斧命中后|
|Mine.wav|.20s|资源接受镐命中后|
|Soil.wav|.14s|原农田Till成功（仅玩家GridToolHit路径）|
|Water.wav|.20s|原农田Water成功（仅玩家GridToolHit路径）；自动施雨不逐格播放|
|Pickup.wav|.14s|WorldItem库存实际增加，包括部分拾取|
|Success.wav|.32s|制作/交易/赠礼/任务完成提交成功后|
|Rain.wav|4s|当前Rain且户外、没有转场/读档；晴/雪/室内停止|

调节：Step16_Polish/GameAudio的effectsVolume默认.45、rainVolume默认.14；两个Source为2D，playOnAwake关闭、ambience.loop开启。one-shot共用40ms限频，防同帧多目标叠音；没有动态创建Source。GameAudio订阅时显式接线/取消订阅，不拥有库存、日期或房间状态。

F9恢复不发WeatherChanged，LateUpdate直接比较已恢复WeatherSystem.CurrentWeather与InteriorTransition.CurrentRoom/IsTransitioning；读档阶段停止雨声，恢复后按当前状态启停，不额外抽天气或浇水。

实际验证：原生AudioClip样本/接线、成功播放计数、室内外与静默读档启停、Release AudioListener输出RMS见VALIDATION/Release日志。**人工听音与主观音色评价：NOT TESTED**。这些声音是可调的原创基础占位，无BGM或语音。
