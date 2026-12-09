from pathlib import Path
import json,re,shutil,hashlib
from PIL import Image
r=Path.cwd();c=r/'.s16';d=r/'Assets/Docs/Step16';native=c/'Assets/Docs/Step16'
for name in ['VALIDATION.md','PLAYMODE_VALIDATION.md']:shutil.copy2(native/name,d/name)
metrics=(r/'Logs/Step16-EditorMetrics.txt').read_text();latency=(r/'Logs/Step16-Latency.txt').read_text()
with (d/'VALIDATION.md').open('a',encoding='utf-8') as f:
 f.write('\n## 性能/Release和完整性证据\n\n原生配置24 + API27 + 本步边界26 = 77 PASS。上面API日期/天气/材料/房间摆位均为夹具，不计入自然经营。Editor原始短样本：\n\n```text\n'+metrics+'\n'+latency+'```\n\n')
 f.write('Release BuildOptions.None，0错误；两个独立进程17断言通过，实际画面与音频DSP非零输出。CPU/FPS/延迟条件及不可用的Release GC计数器详见DELIVERY，禁止以不可用表示0。隐藏窗口空循环统计已废弃并保留原日志。\n\n')
 f.write('测试全在工程内Logs/Step16-*Fixture；原SaveSystem.Start启动日志可能先显示默认路径，真正F5前TestDirectory已明确设置，Release报告slot字段给出实际隔离路径。未写用户默认正式槽。所有旧PNG/meta/SO/Prefab/SaveData v1与稳定ID由全量SHA-256/逐块场景审计保护，清单见Logs/Step16-Preflight.json及FinalAudit.json。\n\n')
 f.write('原型默认新游戏空包；工具需Editor F8准备后F5并在Release F9继续。自动化只在测试槽注入，不替玩家准备正式存档。人工试玩/人工听音/其他设备为NOT TESTED。失败历史包括路线/碰撞夹具与锚点断言，保留First/Second/Third/Hidden日志，详见DELIVERY。\n')
with (d/'PLAYMODE_VALIDATION.md').open('a',encoding='utf-8') as f:
 f.write('\n## 范围与补充证据\n\n80 PASS的最后一次从新游戏连续运行，最终Spring1年5日09:50、525G、四任务Completed。初始4工具，时钟只放慢；实际七处草后补2纤维、喜爱分支补1蓝莓。4次床E成长，真实种收5株/出售1株、物理采集/两箱/制作/森林触发/四人交流全部贯通。不是人工试玩。\n\nF5后钱包-7为API扰动，G当前格可能空，不作为真实消费的证据；真实交易在贯通及Release另有精确核对。资源HP、全部库存、SilentLoad事件、四季、Busy及六面板屏蔽见VALIDATION的独立夹具段。\n\n')
 f.write('Windows Release实际退出/重启：Step16-WindowsWrite.txt的5个断言和Read.txt的12个断言均通过。第二进程先确认300G/空包再F9回农舍，之后WASD/南门E/鱼店柜台买种子-20G/锄地播种/Rain湿润/NPC话题/J/F5通过；摆位/1234G/Rain/工具种子为明确测试夹具，不计作自然经营。\n\n![Release实际农舍保存](Release-Write.png)\n\n![Release重新加载后继续经营](Release-Read.png)\n\n所有文件路径Logs/Step16-WindowsFixture；正式存档未写。人工听音/长时人工/其他机器NOT TESTED。\n')
for name in ['Write','Read']:shutil.copy2(r/f'Logs/Step16-Windows{name}.txt.png',native/f'Release-{name}.png')
# Correct the byte figure from the current successful native build summary.
size=re.search(r'^bytes=(\d+)$',(r/'Logs/Step16-WindowsBuild.txt').read_text(),re.M)[1]
delivery=(d/'DELIVERY.md').read_text(encoding='utf-8');delivery=re.sub(r'报告\d+字节','报告'+size+'字节',delivery)
values=dict(line.split('=',1) for line in metrics.splitlines() if '=' in line)
editor='|Editor Play后台空闲3s，0.1s轮询采样|'+values['fps']+'|'+format(float(values['CPU_Main_mean_ms']),'.4f')+'ms|'+values['GC_mean_bytes']+'B/采样帧，包含Editor|'+values['particles']+'雪 / 2|'
delivery=re.sub(r'(?m)^\|Editor Play后台空闲3s.*$',editor,delivery)
save_ms=re.search(r'Save_ms=([\d.]+)',latency)[1];load_ms=re.search(r'Load_observed_ms=([\d.]+)',latency)[1]
delivery=re.sub(r'Editor同步Save[\d.]+ms；Load观察[\d.]+ms','Editor同步Save'+save_ms+'ms；Load观察'+load_ms+'ms',delivery)
(d/'DELIVERY.md').write_text(delivery,encoding='utf-8')
play=d/'PLAYMODE_VALIDATION.md';parts=play.read_text(encoding='utf-8').split('\n## 范围与补充证据\n');play.write_text(parts[0]+'\n## 范围与补充证据\n'+parts[1],encoding='utf-8')
for p in d.glob('*.md'):shutil.copy2(p,native/p.name)
readme=r/'README.md';old=(r/'Logs/Step16-Before/README.md').read_bytes();assert readme.read_bytes().startswith(old)
if readme.read_bytes()==old:
 with readme.open('a',encoding='utf-8') as f:f.write('\n\n## Step16：最终整合与Release\n\nUI四分辨率精修、前向E提示、统一模态输入、原创短音/雨声与三室内无碰撞地毯，保留SaveData v1和全部稳定ID。24配置+27API+26边界、80连续真实输入、17个Release双进程断言通过；Windows非Development产物为Builds/Step16-Windows/Step16.exe。文档/截图/实测性能与夹具范围见[Step16 README](Assets/Docs/Step16/README.md)和[DELIVERY](Assets/Docs/Step16/DELIVERY.md)。人工试玩/听感尚未执行；沿用原型Editor F8工具准备，F5后在Release F9继续，Release没有Editor注入键。\n')
manifest=[]
for p in sorted(native.glob('*.png')):
 manifest.append(dict(file=p.name,size=Image.open(p).size,sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
assert len(manifest)==98,len(manifest)
(r/'Logs/Step16-Screenshots.json').write_text(json.dumps(manifest,indent=2))
# Preserve isolated business evidence before eventual clone cleanup.
for folder in ['Step16-ContinuousFixture','Step16-BoundaryFixture']:
 if(c/'Logs'/folder).exists():shutil.copytree(c/'Logs'/folder,r/'Logs'/folder,dirs_exist_ok=True)
print('8 docs finished,98 native screenshots,isolated fixtures copied; build bytes',size)
