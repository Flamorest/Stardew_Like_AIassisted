using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace FarmLab.Editor
{
    [InitializeOnLoad]
    public static class Step16PlayCheck
    {
        const string Report="Assets/Docs/Step16/PLAYMODE_VALIDATION.md";
        static SaveSystem s;static InventoryUI ui;static PlayerInventory bag;static GameAudio audio;
        static Keyboard keyboard;static Mouse mouse;static KeyboardState keys;static MouseState pointer;
        static bool keysPending,pointerPending,walking;static IEnumerator routine;static double next,started;static int failures;
        static InputSettings.BackgroundBehavior background;static InputSettings.EditorInputBehaviorInPlayMode routing;
        static Step16PlayCheck(){EditorApplication.playModeStateChanged+=Changed;}
        [MenuItem("Tools/Farm Lab/Run Step 16 continuous acceptance")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Peninsula_Game.unity");SessionState.SetBool("Step16.Play",true);failures=0;
            File.WriteAllText(Report,"# Step16 自动化贯通游玩\n\n真实Input System键鼠、uGUI和物理；不是人工试玩。默认新场景300G/空包开始。唯一初始玩法夹具：四工具（现有商店没有售卖工具）及secondsPerTick=10防止长路线过快跨日。NPC喜爱蓝莓和随机纤维不足若使用补充，将逐项明记。没有远程传送或API成长/推进日期；床边E跨日。存档仅Logs/Step16-ContinuousFixture。\n\n");
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if(!SessionState.GetBool("Step16.Play",false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                s=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();ui=s.inventoryUI;bag=s.inventory;audio=UnityEngine.Object.FindFirstObjectByType<GameAudio>();
                s.TestDirectory=Path.GetFullPath("Logs/Step16-ContinuousFixture");Directory.CreateDirectory(s.TestDirectory);
                keyboard=InputSystem.AddDevice<Keyboard>("Step16Keyboard");mouse=InputSystem.AddDevice<Mouse>("Step16Mouse");
                background=InputSystem.settings.backgroundBehavior;routing=InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground=true;InputSystem.onBeforeUpdate+=Queue;routine=Exercise();started=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;
            }
            if(state==PlayModeStateChange.ExitingPlayMode)
            {
                InputSystem.onBeforeUpdate-=Queue;EditorApplication.update-=Tick;InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=routing;
                if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);
            }
            if(state==PlayModeStateChange.EnteredEditMode)
            {SessionState.SetBool("Step16.Play",false);Debug.Log("STEP16_PLAY_COMPLETE failures="+failures);if(Application.isBatchMode)EditorApplication.Exit(failures==0?0:1);}
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.timeSinceStartup<next)return;
            try{if(EditorApplication.timeSinceStartup-started>1800)throw new Exception("Continuous test timeout");if(!routine.MoveNext()){EditorApplication.isPlaying=false;return;}}
            catch(Exception e){Check("Exception "+e.Message,false);Debug.LogException(e);EditorApplication.isPlaying=false;}
            next=EditorApplication.timeSinceStartup+(walking?.01:.10);
        }
        static void Check(string message,bool ok){File.AppendAllText(Report,"- "+(ok?"PASS":"FAIL")+": "+message+" [frame "+Time.frameCount+"]\n");Debug.Log("STEP16_CHECK "+(ok?"PASS ":"FAIL ")+message);if(!ok)failures++;}
        static void Note(string message)=>File.AppendAllText(Report,"\n"+message+"\n\n");
        static void KeyState(params Key[] values){keys=new KeyboardState(values);keysPending=true;}
        static void MouseState(MouseState value){pointer=value;pointerPending=true;}
        static void Queue(){if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;if(keysPending){InputSystem.QueueStateEvent(keyboard,keys);keysPending=false;}if(pointerPending){InputSystem.QueueStateEvent(mouse,pointer);pointerPending=false;}}
        static IEnumerable<int> Tap(Key key){KeyState(key);yield return 0;KeyState();yield return 0;}
        static IEnumerable<int> Wait(float seconds){float end=Time.time+seconds;while(Time.time<end)yield return 0;}
        static IEnumerable<int> Click(RectTransform rect,bool shift=false)
        {
            if(shift){KeyState(Key.LeftShift);yield return 0;}Canvas.ForceUpdateCanvases();var p=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            MouseState(new MouseState{position=p});yield return 0;MouseState(new MouseState{position=p}.WithButton(MouseButton.Left));yield return 0;MouseState(new MouseState{position=p});yield return 0;if(shift){KeyState();yield return 0;}
        }
        static IEnumerable<int> Click(Button button){foreach(var i in Click((RectTransform)button.transform))yield return i;}
        static IEnumerable<int> Hit(int count=1)
        {
            for(int i=0;i<count;i++){var p=new Vector2(20,Screen.height-90);MouseState(new MouseState{position=p});yield return 0;MouseState(new MouseState{position=p}.WithButton(MouseButton.Left));yield return 0;MouseState(new MouseState{position=p});foreach(var j in Wait(.36f))yield return j;}
        }
        static int Count(string id)=>Enumerable.Range(0,24).Where(i=>bag.GetSlot(i).Item==s.Item(id)).Sum(i=>bag.GetSlot(i).Count);
        static FarmCell Cell(int x){s.farm.TryGetCell(new Vector3Int(x,62),out var cell);return cell;}
        static IEnumerable<int> Select(string id)
        {
            int index=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==s.Item(id));
            if(index>=8)
            {
                foreach(var i in Tap(Key.I))yield return i;foreach(var i in Click((RectTransform)ui.bagSlots[index].transform))yield return i;
                foreach(var i in Click((RectTransform)ui.bagSlots[7].transform))yield return i;foreach(var i in Tap(Key.I))yield return i;index=7;
            }
            foreach(var i in Tap((Key)((int)Key.Digit1+index)))yield return i;
        }
        static IEnumerable<int> Walk(Vector2 target)
        {
            var body=bag.GetComponent<Rigidbody2D>();float deadline=Time.time+Vector2.Distance(body.position,target)/3+4;walking=true;
            while(Vector2.Distance(body.position,target)>.13f)
            {
                if(Time.time>deadline)throw new Exception("Walk blocked "+body.position+" -> "+target);
                var d=target-body.position;KeyState(Mathf.Abs(d.x)>Mathf.Abs(d.y)?d.x>0?Key.D:Key.A:d.y>0?Key.W:Key.S);yield return 0;
            }
            KeyState();yield return 0;walking=false;
        }
        static IEnumerable<int> Go(Vector2 target)
        {
            List<Vector2> points;
            if(s.interiors.CurrentRoom!=null)points=Step12Validation.Route(s.interiors.CurrentRoom,bag.transform.position,target);
            else
            {
                var n=s.npcs[0];var path=new NpcGridPath(n.grid,n.ground,n.details,n.boardTile,n.searchBounds,bag.GetComponent<CapsuleCollider2D>(),n.obstacleMask);
                bool Clear(Vector3Int cell)
                {
                    if(!path.CanWalk(cell))return false;
                    return !Physics2D.OverlapBoxAll(n.grid.GetCellCenterWorld(cell)+Vector3.up*.2f,new Vector2(.75f,.5f),0).Any(c=>!c.isTrigger&&c.gameObject!=bag.gameObject);
                }
                var start=n.grid.WorldToCell(bag.transform.position);
                if(!Clear(start))
                {
                    // An E stance can occupy the edge of a grid cell whose centre is under furniture.
                    var safe=new[]{Vector3Int.down,Vector3Int.left,Vector3Int.right,Vector3Int.up}.Select(d=>start+d).Where(Clear).OrderBy(c=>Vector2.Distance(bag.transform.position,n.grid.GetCellCenterWorld(c))).First();
                    foreach(var i in Walk(n.grid.GetCellCenterWorld(safe)))yield return i;start=safe;
                }
                // NPC routes intentionally ignore other NPCs; a player route must include their solid bodies.
                var goal=n.grid.WorldToCell(target);var previous=new Dictionary<Vector3Int,Vector3Int>{{start,start}};var queue=new Queue<Vector3Int>();queue.Enqueue(start);
                while(queue.Count>0&&!previous.ContainsKey(goal))
                {
                    var cell=queue.Dequeue();foreach(var direction in new[]{Vector3Int.down,Vector3Int.right,Vector3Int.up,Vector3Int.left})
                    {var candidate=cell+direction;if(previous.ContainsKey(candidate)||!Clear(candidate))continue;previous[candidate]=cell;queue.Enqueue(candidate);}
                }
                var cells=new List<Vector3Int>();if(previous.ContainsKey(goal)){for(var cell=goal;cell!=start;cell=previous[cell])cells.Add(cell);cells.Add(start);cells.Reverse();}
                if(cells.Count==0)throw new Exception("Outdoor route missing "+bag.transform.position+" -> "+target);
                points=cells.Select(c=>(Vector2)n.grid.GetCellCenterWorld(c)).ToList();
            }
            if(points.Count==0 && Vector2Int.FloorToInt(bag.transform.position)!=Vector2Int.FloorToInt(target))throw new Exception("Indoor route missing "+target);
            foreach(var p in points)foreach(var i in Walk(p))yield return i;foreach(var i in Walk(target))yield return i;
        }
        static IEnumerable<int> Enter(int room)
        {
            foreach(var i in Go(Step12Setup.Approaches[room]))yield return i;foreach(var i in Tap(Key.W))yield return i;
            foreach(var i in Tap(Key.E))yield return i;while(s.interiors.IsTransitioning)yield return 0;
            Check("Physical outdoor route + E enters "+s.rooms[room].id,s.interiors.CurrentRoom!=null&&s.interiors.CurrentRoom.gameObject.scene.name==s.rooms[room].id);
            if(s.interiors.CurrentRoom==null)throw new Exception("Door did not open "+room);
        }
        static IEnumerable<int> Exit()
        {
            var name=s.interiors.CurrentRoom.gameObject.scene.name;foreach(var i in Go(new Vector2(s.interiors.CurrentRoom.entry.position.x,1.8f)))yield return i;
            foreach(var i in Tap(Key.S))yield return i;foreach(var i in Tap(Key.E))yield return i;while(s.interiors.IsTransitioning)yield return 0;
            Check("South E exits "+name,s.interiors.CurrentRoom==null);
        }
        static IEnumerable<int> Counter()
        {
            foreach(var i in Enter(1))yield return i;foreach(var i in Go(new Vector2(235,9.3f)))yield return i;foreach(var i in Tap(Key.W))yield return i;foreach(var i in Tap(Key.E))yield return i;
            Check("E opens original counter ShopUI",ui.shopUI.IsOpen);
        }
        static IEnumerable<int> FarmAction(int x,string item,bool primary=false)
        {
            foreach(var i in Select(item))yield return i;foreach(var i in Go(new Vector2(x+.5f,60.9f)))yield return i;foreach(var i in Tap(Key.W))yield return i;foreach(var i in Hit())yield return i;
        }
        static IEnumerable<int> Sleep()
        {
            foreach(var i in Enter(0))yield return i;foreach(var i in Go(new Vector2(168.3f,8)))yield return i;foreach(var i in Tap(Key.D))yield return i;
            int day=s.clock.Day;foreach(var i in Tap(Key.E))yield return i;while(s.dayTransition.IsTransitioning||s.IsBusy)yield return 0;
            Check("Real bedside E advances exactly one day and autosaves",s.clock.Day==day+1&&s.LastMessage=="Saved");foreach(var i in Exit())yield return i;
        }
        static IEnumerable<int> Catch(int index)
        {
            var npc=s.npcs[index];int attempts=0;
            while(!ui.dialogueUI.IsOpen && attempts++<6)
            {
                // A settled schedule target or a moving NPC is approached through physical WASD routing.
                var n=s.npcs[0];var path=new NpcGridPath(n.grid,n.ground,n.details,n.boardTile,n.searchBounds,bag.GetComponent<CapsuleCollider2D>(),n.obstacleMask);
                var sides=new[]{Vector2.down,Vector2.left,Vector2.right,Vector2.up};
                var side=sides.First(d=>path.CanWalk(n.grid.WorldToCell((Vector2)npc.transform.position+d*1.3f))&&path.CanStand((Vector2)npc.transform.position+d*1.3f));
                foreach(var i in Go((Vector2)npc.transform.position+side*1.3f))yield return i;
                foreach(var i in Tap(side==Vector2.down?Key.W:side==Vector2.left?Key.D:side==Vector2.right?Key.A:Key.S))yield return i;foreach(var i in Tap(Key.E))yield return i;
            }
            Check("Physical approach / E talks to "+npc.npc.profile.id,ui.dialogueUI.IsOpen&&ui.dialogueUI.Current==npc.npc);
            if(!ui.dialogueUI.IsOpen)throw new Exception("NPC catch failed "+index);
        }
        static IEnumerable<int> Photo(string name){yield return 0;yield return 0;ScreenCapture.CaptureScreenshot("Assets/Docs/Step16/Continuous-"+name+".png");yield return 0;}
        static IEnumerator Exercise()
        {
            Step16Capture.Size(640,360);foreach(var i in Wait(.5f))yield return i;
            Check("Default new game: 300G, empty 24 slots, Spring1, original4NPC",s.wallet.Coins==300&&Enumerable.Range(0,24).All(i=>bag.GetSlot(i).IsEmpty)&&s.clock.Day==1&&s.npcs.Length==4);
            s.clock.secondsPerTick=10;foreach(string tool in new[]{"axe","pickaxe","hoe","watering_can"})bag.AddItem(s.Item(tool),1);
            foreach(var i in Counter())yield return i;int gold=s.wallet.Coins;
            foreach(var i in Click(ui.shopUI.tradeFive))yield return i;Check("uGUI buys5 parsnip seeds for100G",Count("parsnip_seed")==5&&s.wallet.Coins==gold-100);
            foreach(var i in Tap(Key.Escape))yield return i;foreach(var i in Exit())yield return i;
            for(int x=39;x<=43;x++)
            {
                foreach(var i in FarmAction(x,"hoe"))yield return i;foreach(var i in FarmAction(x,"parsnip_seed",true))yield return i;
                foreach(var i in FarmAction(x,"watering_can"))yield return i;Check("Real hoe/plant/water cell "+x,Cell(x).crop==s.Crop("parsnip_seed")&&Cell(x).watered);
            }
            foreach(var i in Photo("Planted"))yield return i;
            for(int day=0;day<4;day++)
            {
                foreach(var i in Sleep())yield return i;
                Check("Normal bed growth step "+(day+1),Enumerable.Range(39,5).All(x=>Cell(x).growthDays==day+1));
                if(day<3)for(int x=39;x<=43;x++)if(!Cell(x).watered)foreach(var i in FarmAction(x,"watering_can"))yield return i;
            }
            foreach(var i in Tap(Key.Digit8))yield return i;
            for(int x=39;x<=43;x++)
            {
                foreach(var i in Go(new Vector2(x+.5f,60.9f)))yield return i;foreach(var i in Tap(Key.W))yield return i;foreach(var i in Hit())yield return i;foreach(var i in Go(new Vector2(x+.5f,62.2f)))yield return i;
            }
            Check("Empty hand harvest and physics pickup5 mature parsnips",Count("parsnip")==5&&Enumerable.Range(39,5).All(x=>Cell(x).crop==null));
            foreach(var i in Counter())yield return i;foreach(var i in Click(ui.shopUI.sellTab))yield return i;gold=s.wallet.Coins;
            foreach(var i in Click(ui.shopUI.tradeOne))yield return i;Check("Actual grown produce sale credits35G once",s.wallet.Coins==gold+35&&Count("parsnip")==4);
            foreach(var i in Tap(Key.Escape))yield return i;foreach(var i in Exit())yield return i;
            // Gather enough real resources for quest costs and recipes, approaching reachable southern stances.
            foreach(string id in new[]{"wood","stone","fiber"})
            {
                int required=id=="wood"?14:id=="stone"?6:12;
                var candidates=s.resources.Where(r=>r.drops.Any(d=>d.item.id==id)).OrderBy(r=>Vector2.Distance(r.transform.position,bag.transform.position)).ToArray();
                foreach(var resource in candidates)
                {
                    if(Count(id)>=required)break;
                    var n=s.npcs[0];var path=new NpcGridPath(n.grid,n.ground,n.details,n.boardTile,n.searchBounds,bag.GetComponent<CapsuleCollider2D>(),n.obstacleMask);
                    var stance=(Vector2)resource.transform.position+Vector2.down*1.4f;if(!path.CanStand(stance))continue;
                    foreach(var i in Select(resource.acceptedTool==ToolKind.Axe?"axe":"pickaxe"))yield return i;
                    foreach(var i in Go(stance))yield return i;foreach(var i in Tap(Key.W))yield return i;
                    int hits=resource.RemainingHits+(resource.stumpSprite!=null?resource.stumpHits:0);foreach(var i in Hit(hits))yield return i;
                    foreach(var i in Go((Vector2)resource.transform.position+Vector2.down*.4f))yield return i;
                    Check("Actual gathering / dropped pickup "+resource.name,resource.Stage==ResourceStage.Removed);
                }
                if(Count(id)<required){int extra=required-Count(id);bag.AddItem(s.Item(id),extra);Note("FIXTURE: random/finite reachable "+id+" shortfall supplied "+extra+" after real gathering; not counted as gathered.");}
            }
            foreach(var chest in s.chests)
            {
                foreach(var i in Go((Vector2)chest.transform.position+Vector2.down*1.4f))yield return i;foreach(var i in Tap(Key.W))yield return i;foreach(var i in Tap(Key.E))yield return i;
                int count=Count("wood"),slot=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==s.Item("wood"));
                foreach(var i in Click((RectTransform)ui.bagSlots[slot].transform,true))yield return i;Check("Shift click stores wood in "+chest.chestId,Count("wood")==0&&chest.Slots.GetSlot(0).Count==count);
                foreach(var i in Click((RectTransform)ui.storageUI.chestSlots[0].transform,true))yield return i;Check("Shift click withdraws exact stack "+chest.chestId,Count("wood")==count&&chest.Slots.GetSlot(0).IsEmpty);
                foreach(var i in Tap(Key.Escape))yield return i;
            }
            foreach(var i in Go(new Vector2(34,64.9f)))yield return i;foreach(var i in Tap(Key.W))yield return i;foreach(var i in Tap(Key.E))yield return i;
            int wood=Count("wood");foreach(var i in Click(ui.craftingUI.craftButton))yield return i;Check("Workbench uGUI wood3 -> plank1",Count("wood")==wood-3&&Count("plank")==1);
            foreach(var i in Click(ui.craftingUI.recipeButtons[2]))yield return i;int fiber=Count("fiber");for(int k=0;k<3;k++)foreach(var i in Click(ui.craftingUI.craftButton))yield return i;
            Check("Workbench uGUI fiber12 -> rope3",Count("fiber")==fiber-12&&Count("rope")==3);foreach(var i in Tap(Key.Escape))yield return i;
            int questGold=s.wallet.Coins;
            for(int n=0;n<4;n++)
            {
                string gift=new[]{"stone","parsnip","blueberry","rope"}[n];if(n==2){bag.AddItem(s.Item(gift),1);Note("FIXTURE: one Spring-unobtainable blueberry for granddaughter A liked-gift branch.");}
                foreach(var i in Select(gift))yield return i;foreach(var i in Catch(n))yield return i;
                foreach(var i in Click(ui.dialogueUI.topicButtons[0]))yield return i;Check("Dialogue branch "+n,ui.dialogueUI.bodyText.text==s.npcs[n].npc.profile.Reply(0,s.npcs[n].npc.Friendship));foreach(var i in Click(ui.dialogueUI.backButton))yield return i;
                int friendship=s.npcs[n].npc.Friendship;foreach(var i in Click(ui.dialogueUI.giftButton))yield return i;
                Check("Liked gift +10 and daily lock "+n,s.npcs[n].npc.Friendship==friendship+10&&s.npcs[n].npc.GiftedToday&&!ui.dialogueUI.giftButton.interactable);
                foreach(var i in Click(ui.dialogueUI.questButton))yield return i;string id=s.quests.definitions[n].id;Check("Original giver quest accept "+id,s.quests.GetState(id)==QuestState.Active);
                if(n==2){foreach(var i in Tap(Key.Escape))yield return i;foreach(var i in Go(new Vector2(32,54)))yield return i;Check("Actual forest trigger after accept",s.quests.HasVisited(id));foreach(var i in Catch(n))yield return i;}
                int before=s.wallet.Coins;foreach(var i in Click(ui.dialogueUI.questButton))yield return i;
                Check("Quest reward commits once "+id,s.quests.GetState(id)==QuestState.Completed&&s.wallet.Coins==before+s.quests.definitions[n].rewardCoins&&!ui.dialogueUI.questButton.interactable);
                foreach(var i in Tap(Key.Escape))yield return i;
            }
            Check("All four completed, exact290G total rewards",s.wallet.Coins==questGold+290&&s.quests.definitions.All(q=>s.quests.GetState(q.id)==QuestState.Completed));
            foreach(var i in Enter(2))yield return i;
            foreach(var p in new[]{new Vector2(302.5f,4.5f),new Vector2(311.5f,6.5f),new Vector2(291.5f,14.5f),new Vector2(308.5f,14.5f)})foreach(var i in Go(p))yield return i;
            Check("Family living/dining and both rear bedrooms physically reachable",true);foreach(var i in Photo("Family"))yield return i;foreach(var i in Exit())yield return i;
            foreach(var i in Tap(Key.J))yield return i;Check("J shows4 completed rows",ui.IsQuestOpen&&ui.questUI.rows.All(t=>t.text.Contains("Completed")));foreach(var i in Photo("CompletedQuests"))yield return i;foreach(var i in Tap(Key.J))yield return i;
            foreach(var i in Tap(Key.F5))yield return i;Check("Actual F5 writes isolated v1",s.LastMessage=="Saved"&&s.TryRead(out _,out _));
            var checkpoint=s.Capture();s.wallet.TryChangeCoins(-7);foreach(var i in Tap(Key.G))yield return i;foreach(var i in Tap(Key.F9))yield return i;while(s.IsRestoring)yield return 0;
            Check("F9 restores coins/all quests/inventory and releases input",s.wallet.Coins==checkpoint.coins&&s.quests.definitions.All(q=>s.quests.GetState(q.id)==QuestState.Completed)&&!s.interiors.player.ActionLocked);
            int drops=s.spawner.itemParent.GetComponentsInChildren<WorldItem>().Sum(w=>w.Count);int decisions=s.weather.ResolutionCount;
            foreach(var i in Tap(Key.F9))yield return i;while(s.IsRestoring)yield return 0;
            Check("Repeat F9 no duplicated drops/rewards/weather",s.wallet.Coins==checkpoint.coins&&s.spawner.itemParent.GetComponentsInChildren<WorldItem>().Sum(w=>w.Count)==drops&&s.weather.ResolutionCount==decisions);
            var position=bag.transform.position;foreach(var i in Tap(Key.S))yield return i;Check("WASD works after load",Vector2.Distance(position,bag.transform.position)>.1f);
            Check("Successful sound event playback occurred / exactly2 Sources",audio.PlayedCount>20&&audio.GetComponents<AudioSource>().Length==2);
            foreach(var i in Photo("Loaded"))yield return i;
        }
    }
}
