from pathlib import Path
p=Path('Tools/Step21/Probe.cs.txt');p.write_text('''#if UNITY_EDITOR || FARM_LAB_SAVE_SMOKE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
namespace FarmLab
{
    public sealed class Step21Probe:MonoBehaviour
    {
        SaveSystem g;ProcessingUI ui;Keyboard keys;Mouse mouse;string report="";int fails;float began;
        static string Arg(string name){var a=Environment.GetCommandLineArgs();int n=Array.IndexOf(a,name);return n<0?null:a[n+1];}
        string Root=>Arg("-step21-root");string Phase=>Arg("-step21-probe");string Output=>Path.Combine(Root,"Logs/Step21/"+(Application.isEditor?"Play": "Windows-"+Phase)+".txt");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Init(){if(Arg("-step21-probe")!=null)new GameObject("Step21 isolated QA").AddComponent<Step21Probe>();}
        void Check(string label,bool ok){report+=(ok?"PASS ":"FAIL ")+label+"\\n";if(!ok)fails++;Debug.Log("STEP21_CHECK "+(ok?"PASS ":"FAIL ")+label);}
        void Finish(){File.WriteAllText(Output,(fails==0?"PASS":"FAIL")+" phase="+Phase+"\\n"+report);Debug.Log("STEP21_PROBE_COMPLETE failures="+fails);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(fails==0?0:1);
#else
            Application.Quit(fails==0?0:1);
#endif
        }
        void Update(){if(Time.realtimeSinceStartup-began>240){Check("Timeout",false);Finish();}}
        IEnumerator Key(Key k){InputSystem.QueueStateEvent(keys,new KeyboardState(k));yield return new WaitForSecondsRealtime(.15f);InputSystem.QueueStateEvent(keys,new KeyboardState());yield return new WaitForSecondsRealtime(.15f);}
        IEnumerator Click(Button b){Canvas.ForceUpdateCanvases();var r=(RectTransform)b.transform;var p=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));InputSystem.QueueStateEvent(mouse,new MouseState{position=p});yield return new WaitForSecondsRealtime(.15f);InputSystem.QueueStateEvent(mouse,new MouseState{position=p}.WithButton(MouseButton.Left));yield return new WaitForSecondsRealtime(.15f);InputSystem.QueueStateEvent(mouse,new MouseState{position=p});yield return new WaitForSecondsRealtime(.15f);}
        void At(Vector2 p,int face=2){var b=g.inventory.GetComponent<Rigidbody2D>();b.position=p;b.linearVelocity=Vector2.zero;g.inventory.transform.position=p;g.interiors.player.SetFacing(face);Physics2D.SyncTransforms();}
        int Count(string id)=>Enumerable.Range(0,24).Where(i=>g.inventory.GetSlot(i).Item==g.Item(id)).Sum(i=>g.inventory.GetSlot(i).Count);
        IEnumerator Photo(string name){ScreenCapture.CaptureScreenshot(Path.Combine(Root,"Logs/Step21/"+(Application.isEditor?"Play":"Windows")+"-"+name+".png"));yield return new WaitForSecondsRealtime(.2f);}
        IEnumerator Wait(){while(g.IsRestoring||g.interiors.IsTransitioning||g.dayTransition.IsTransitioning)yield return null;yield return new WaitForSecondsRealtime(.15f);}
        IEnumerator Load(){yield return Key(UnityEngine.InputSystem.Key.F9);yield return Wait();Check("F9 completes",g.LastMessage=="Loaded");}
        IEnumerator Open(ProcessingMachine m){At((Vector2)m.transform.position+Vector2.down*1.05f);yield return Key(UnityEngine.InputSystem.Key.E);Check("Real E processing panel",ui.Current==m&&g.inventoryUI.IsWorldInputBlocked);}
        void Advance(int min){g.clock.IsPaused=false;g.clock.AdvanceTime(min/10*g.clock.secondsPerTick);g.clock.IsPaused=true;}
        ProcessingMachine First=>g.placement.Objects.Select(o=>o.GetComponent<ProcessingMachine>()).First(m=>m!=null);
        IEnumerator Start()
        {
            began=Time.realtimeSinceStartup;Application.runInBackground=true;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return null;g=FindFirstObjectByType<SaveSystem>();ui=g.inventoryUI.processing;g.TestDirectory=Path.Combine(Root,"Logs/Step21/"+(Application.isEditor?"PlayFixture":"WindowsFixture"));Directory.CreateDirectory(g.TestDirectory);g.clock.IsPaused=true;keys=InputSystem.AddDevice<Keyboard>("Step21 keys");mouse=InputSystem.AddDevice<Mouse>("Step21 mouse");yield return new WaitForSecondsRealtime(.3f);
            Check("61 unique items /16 placeables /20 crafts /Step20 intact",g.items.Length==61&&g.items.Select(x=>x.id).Distinct().Count()==61&&g.placement.definitions.Length==16&&g.placement.workbench.recipes.Length==20&&g.husbandry.Animals.Count==4&&g.npcs.Length==4);Check("Release is non Development",Application.isEditor||!Debug.isDebugBuild);
            report+="FIXTURE: isolated slot; supply wood/stone/raw products, position player and advance original clock API for exhaustive checks. E, recipe/start/collect clicks, B placement, F5/F9 and bed E use real Input System/uGUI. No human play claimed.\\n";
            if(Phase=="read"||Phase=="idle")
            {
                yield return Load();var m=First;Check("Fresh process restores one machine",g.placement.Objects.Count==1);
                if(Phase=="idle"){Check("Collected remains Idle and output only in bag",m.State==ProcessingState.Idle&&Count("mayonnaise")==1);yield return Load();Check("Repeated idle load no copy",Count("mayonnaise")==1&&First.State==ProcessingState.Idle);Finish();yield break;}
                Check("Processing resume same recipe/remaining no debit",m.State==ProcessingState.Processing&&m.Recipe.recipeId=="process_egg_brown"&&m.Remaining==90&&Count("egg_brown")==1);yield return Photo("LoadedProcessing");
                At(new Vector2(25.5f,64.8f));yield return Key(UnityEngine.InputSystem.Key.E);yield return Wait();Check("Real House E",g.interiors.CurrentRoom!=null);At(new Vector2(168.3f,8),1);yield return Key(UnityEngine.InputSystem.Key.E);yield return Wait();Check("Real bed sleep completes production",m.State==ProcessingState.Ready);yield return Photo("SleepReady");At((Vector2)g.interiors.CurrentRoom.exit.transform.position+Vector2.up*1.05f,0);yield return Key(UnityEngine.InputSystem.Key.E);yield return Wait();
                yield return Key(UnityEngine.InputSystem.Key.F5);yield return Load();Check("Ready persists",First.State==ProcessingState.Ready);yield return Open(First);yield return Photo("Ready");yield return Click(ui.collect);Check("Real collect exactly once",First.State==ProcessingState.Idle&&Count("mayonnaise")==1&&!First.TryCollect());yield return Photo("Collected");yield return Key(UnityEngine.InputSystem.Key.Escape);yield return Key(UnityEngine.InputSystem.Key.F5);Finish();yield break;
            }
            var p=g.placement;var original=g.Capture();var bench=p.workbench;g.inventory.AddItem(g.Item("wood"),40);g.inventory.AddItem(g.Item("stone"),15);At((Vector2)bench.transform.position+Vector2.down*1.05f);yield return Key(UnityEngine.InputSystem.Key.E);Check("Real E workbench",g.inventoryUI.craftingUI.IsOpen);var craftUI=g.inventoryUI.craftingUI;
            for(int i=0;i<4;i++){craftUI.SelectRecipe(16+i);yield return Photo("Craft-"+i);for(int retry=0;retry<3&&Count(new[]{"mayo_machine","cheese_press","preserves_jar","loom"}[i])==0;retry++)yield return Click(craftUI.craftButton);Check("Original craft creates machine "+i,Count(new[]{"mayo_machine","cheese_press","preserves_jar","loom"}[i])==1);}
            yield return Key(UnityEngine.InputSystem.Key.Escape);
            foreach(string id in new[]{"mayo_machine","cheese_press","preserves_jar","loom"})
            {
                var def=p.Definition(id);bool placed=false;
                foreach(var cell in p.zones[0].bounds.allPositionsWithin){At(new Vector2(31,63));if(!p.CanPlace(def,"",(Vector3Int)cell,out _))continue;int slot=Enumerable.Range(0,8).First(n=>g.inventory.GetSlot(n).Item==def.item);g.inventory.SelectHotbar(slot);yield return Key(UnityEngine.InputSystem.Key.B);var point=g.interiors.cameraFollow.GetComponent<Camera>().WorldToScreenPoint(p.World("",(Vector3Int)cell));InputSystem.QueueStateEvent(mouse,new MouseState{position=(Vector2)point});yield return new WaitForSecondsRealtime(.15f);InputSystem.QueueStateEvent(mouse,new MouseState{position=(Vector2)point}.WithButton(MouseButton.Left));yield return new WaitForSecondsRealtime(.15f);InputSystem.QueueStateEvent(mouse,new MouseState{position=(Vector2)point});yield return new WaitForSecondsRealtime(.15f);yield return Key(UnityEngine.InputSystem.Key.Escape);placed=p.Objects.Any(o=>o.definition==def);break;}
                Check("Real B/left click places "+id,placed&&Count(id)==0);
            }
            yield return Photo("Placed");Check("Illegal placement no debit",!p.TryPlace(p.Definition("mayo_machine"),"",new Vector3Int(38,64)));
            var machines=p.Objects.Select(o=>o.GetComponent<ProcessingMachine>()).ToArray();Check("Four independent instances",machines.Length==4);
            foreach(var m in machines)
            foreach(var recipe in m.recipes)
            {
                g.inventory.AddItem(recipe.input,2);yield return Open(m);yield return Click(ui.rows[Array.IndexOf(m.recipes,recipe)]);int before=Count(recipe.input.id);for(int retry=0;retry<3&&m.State==ProcessingState.Idle;retry++)yield return Click(ui.start);Check("Start debit once "+recipe.recipeId,m.State==ProcessingState.Processing&&Count(recipe.input.id)==before-1&&!m.TryStart(recipe));yield return Photo("Processing");ui.Close();Check("Busy removal refused "+recipe.recipeId,!p.Remove("",m.GetComponent<PlacedObject>().cell));Advance(recipe.durationGameMinutes);yield return Wait();Check("Time ready without auto output "+recipe.recipeId,m.State==ProcessingState.Ready);yield return Open(m);yield return Photo("Ready");int products=Count(recipe.output.id);yield return Click(ui.collect);Check("Real collect once "+recipe.recipeId,m.State==ProcessingState.Idle&&Count(recipe.output.id)==products+1&&!m.TryCollect());ui.Close();long coins=g.wallet.Coins;int sale=g.interiors.originalShop.catalog.entries.First(e=>e.item==recipe.output).sellPrice;Check("Original sale "+recipe.output.id,g.interiors.originalShop.Sell(recipe.output,1)&&g.wallet.Coins==coins+sale);
            }
            var first=machines[0];g.inventory.AddItem(g.Item("egg_brown"),3);Check("Start batch for full bag",first.TryStart(first.recipes[1]));Advance(120);yield return Wait();var bag=g.inventory.Slots.Clone();g.inventory.Slots.Clear();for(int i=0;i<24;i++)g.inventory.AddItem(g.Item("stone"),99);Check("Full bag retains Ready",!first.TryCollect()&&first.State==ProcessingState.Ready);g.inventory.Slots.CopyFrom(bag);Check("Freed bag collects",first.TryCollect());
            long end=ProcessingRecipe.AbsoluteMinute(1,Season.Winter,28,1550,28);long next=ProcessingRecipe.AbsoluteMinute(2,Season.Spring,1,360,28);Check("Extended day across year remains monotonic",next-end==250);Check("Season boundary exact",ProcessingRecipe.AbsoluteMinute(1,Season.Summer,1,360,28)-ProcessingRecipe.AbsoluteMinute(1,Season.Spring,28,1430,28)==370);
            var snapshot=g.Capture();var bad=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(snapshot));bad.placedRecords[0].processingRecipe="bad";Check("Reject unknown recipe",g.ValidateData(bad)!=null);bad=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(snapshot));bad.placedRecords[0].processingStart=long.MaxValue;Check("Reject invalid timestamp",g.ValidateData(bad)!=null);
            yield return Key(UnityEngine.InputSystem.Key.F5);yield return Load();yield return Load();Check("Repeated F9 no duplicate machines",p.Objects.Count==4&&FindObjectsByType<ProcessingMachine>(FindObjectsSortMode.None).Length==4);
            var oldPath=Path.Combine(Root,"Logs/Step20/WindowsFixture/save_01.json");var legacy=JsonUtility.FromJson<SaveData>(File.ReadAllText(oldPath));Check("Step20 old save accepted",g.ValidateData(legacy)==null);File.WriteAllText(g.SavePath,JsonUtility.ToJson(legacy));yield return Load();Check("Legacy animals preserved /no machines",g.husbandry.Animals.Count==4&&p.Objects.Count==0);
            // Final reproducible save fixture for a fresh Windows process.
            if(g.interiors.CurrentRoom!=null){At((Vector2)g.interiors.CurrentRoom.exit.transform.position+Vector2.up*1.05f,0);yield return Key(UnityEngine.InputSystem.Key.E);yield return Wait();}
            g.inventory.Slots.Clear();g.inventory.AddItem(g.Item("mayo_machine"),1);g.inventory.AddItem(g.Item("egg_brown"),2);At(new Vector2(31,63));bool final=false;foreach(var cell in p.zones[0].bounds.allPositionsWithin)if(p.TryPlace(p.Definition("mayo_machine"),"",(Vector3Int)cell)){final=true;break;}Check("Final legal fixture",final);Check("Final processing starts",First.TryStart(First.recipes[1]));Advance(30);yield return Wait();yield return Open(First);yield return Photo("MultiAndProcessing");ui.Close();yield return Key(UnityEngine.InputSystem.Key.F5);Check("F5 processing remaining90",g.LastMessage=="Saved"&&First.Remaining==90);Check("Isolated save",g.SavePath.Contains("Step21")&&!g.SavePath.Contains("LocalLow"));Finish();
        }
    }
}
#endif
''',encoding='utf-8')
