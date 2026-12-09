# 动画时序

所有176张角色PNG、本次全部原meta不变；没有AI、重切图或改发色。

|动作|帧起点秒|结束/事件|
|---|---|---|
|四向Walk|0,.125,.25,.375|.5秒循环，8fps；Idle沿用各向0帧|
|斧/镐/锄|0,.08,.16,.24,.32|.4秒结束；Down索引2(.16)，其他索引3(.24)接触|
|四向WateringCan|0,.18,.28,.46,.64|.8秒结束，索引2(.28)唯一接触；Clip采样50Hz，非匀速|
|Casting|0,.1,.2,.3,.4|.5秒；.3秒放浮漂，.5秒等待|
|Waiting|1/2帧，每帧.2|5fps低频循环|
|Reeling|0,.12,.24,.36,.48|原Clip8.33fps×Mood1/1.15/1.35/.7|
|Catch|0,.12,.24,.36,.48|.6秒；状态.65秒恢复Idle|

水壶持帧时长180/100/180/180/160ms：出水索引2+3共360ms，准备180ms，倾倒过渡100ms，收回160ms。四向一致，只保留原姿势差异。

## Down

![改前80ms每帧](Water-Down-Before.gif)

![改后非匀速](Water-Down-After.gif)

## Right

![改前80ms每帧](Water-Right-Before.gif)

![改后非匀速](Water-Right-After.gif)

## Up

![改前80ms每帧](Water-Up-Before.gif)

![改后非匀速](Water-Up-After.gif)

## Left

![改前80ms每帧](Water-Left-Before.gif)

![改后非匀速](Water-Left-After.gif)

Unity序列化Clip.length为.82秒：末Sprite关键帧.8秒后保留一个50Hz采样格(.02秒)。实际OnToolAnimationEnd在.8秒释放动作，以上持帧统计以实际事件结束为准；不增加额外动作锁。首次最终校验误把序列化length断言为.8，修正校验后重新导入，首次日志保留。
