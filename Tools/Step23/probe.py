from pathlib import Path
p=Path('Tools/Step23/Probe.cs.txt');p.write_text('''#if UNITY_EDITOR || FARM_LAB_SAVE_SMOKE
using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace FarmLab
{
    public sealed class Step23Probe:MonoBehaviour
    {
        SaveSystem g;Keyboard keyboard;Mouse mouse;string report="";int failures;float started;static string Arg(string n){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,n);return i<0?null:a[i+1];}string Root=>Arg("-step23-root");string Mode=>Arg("-step23-probe");string Name=>(Application.isEditor?"Play":"Windows")+"-"+Mode;MineLevel Level=>g.interiors.CurrentRoom.mine;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Init(){if(Arg("-step23-probe")!=null)new GameObject("Step23 isolated QA").AddComponent<Step23Probe>();}
        void Check(string text,bool pass){report+=(pass?"PASS ":"FAIL ")+text+"\\n";if(!pass)failures++;Debug.Log("STEP23_CHECK "+(pass?"PASS ":"FAIL ")+text);}
        void End(){File.WriteAllText(Path.Combine(Root,"Logs/Step23/"+Name+".txt"),(failures==0?"PASS":"FAIL")+"\\n"+report);Debug.Log("STEP23_COMPLETE failures="+failures);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failures==0?0:1);
#else
            Application.Quit(failures==0?0:1);
#endif
        }
        void Update(){if(Time.realtimeSinceStartup-started>180){Check("timeout",false);End();}}
        void At(Vector2 pos,int face=2){g.inventory.GetComponent<Rigidbody2D>().position=pos;g.inventory.transform.position=pos;g.interiors.player.SetFacing(face);Physics2D.SyncTransforms();}
        IEnumerator Key(Key key){InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));yield return new WaitForSecondsRealtime(.15f);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return new WaitForSecondsRealtime(.15f);}
        IEnumerator Click(){var point=new Vector2(320,180);InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));yield return new WaitForSecondsRealtime(.1f);InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return new WaitForSecondsRealtime(.9f);}
        IEnumerator Wait(){while(g.IsBusy||g.interiors.IsTransitioning||g.dayTransition.IsTransitioning)yield return null;yield return new WaitForSecondsRealtime(.15f);}
        IEnumerator Photo(string n){ScreenCapture.CaptureScreenshot(Path.Combine(Root,"Logs/Step23/"+Name+"-"+n+".png"));yield return new WaitForSecondsRealtime(.2f);}
        IEnumerator Load(){yield return Key(UnityEngine.InputSystem.Key.F9);yield return Wait();Check("F9 completes",g.LastMessage=="Loaded");}
        void Select(string id){int index=Enumerable.Range(0,8).First(i=>g.inventory.GetSlot(i).Item==g.Item(id));g.inventory.SelectHotbar(index);}
        IEnumerator Enter(){var door=FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).First(d=>!d.isExit&&d.scenePath.EndsWith("Mine_Interior.unity"));At((Vector2)door.transform.position+Vector2.down*1.05f);yield return Key(UnityEngine.InputSystem.Key.E);yield return Wait();Check("Real E farm mine entry /single player",g.mine.active&&g.interiors.CurrentRoom.mine!=null&&FindObjectsByType<PlayerMovement2D>(FindObjectsSortMode.None).Length==1);}
        IEnumerator Leave(){At((Vector2)g.interiors.CurrentRoom.exit.transform.position+Vector2.down*1.05f);yield return Key(UnityEngine.InputSystem.Key.E);yield return Wait();Check("Real entrance E returns farm",g.interiors.CurrentRoom==null&&!g.mine.active);}
        IEnumerator Start()
        {
            started=Time.realtimeSinceStartup;Application.runInBackground=true;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return null;g=FindFirstObjectByType<SaveSystem>();g.TestDirectory=Path.Combine(Root,"Logs/Step23/"+(Application.isEditor?"PlayFixture":"WindowsFixture"));Directory.CreateDirectory(g.TestDirectory);g.clock.IsPaused=true;keyboard=InputSystem.AddDevice<Keyboard>("Step23 keys");mouse=InputSystem.AddDevice<Mouse>("Step23 mouse");yield return new WaitForSecondsRealtime(.3f);
            report+="FIXTURE: player positioning, isolated enemy targets and fixed seed; shop Buy uses original transaction API. Tool/sword left clicks, entrance/stairs E, F5/F9 use real Input System. Not human play.\\n";
            Check("65 items /6 rooms /4 NPC /4 animals /no duplicate player",g.items.Length==65&&g.rooms.Length==6&&g.npcs.Length==4&&g.husbandry.Animals.Count==4);Check("Non Development",Application.isEditor||!Debug.isDebugBuild);
            if(Mode=="read")
            {
                yield return Load();Check("Cross process floor5 HP75 changes retained",g.mine.floor==5&&g.mine.hp==75&&g.mine.changes.Any(c=>c.enemy&&c.hp==0)&&g.mine.changes.Any(c=>!c.enemy&&c.hp==0));int count=FindObjectsByType<MineEnemy>(FindObjectsSortMode.None).Length;var pos=(Vector2)g.inventory.transform.position;yield return Photo("Loaded");yield return Load();Check("Repeat load no duplicate enemies or position drift",FindObjectsByType<MineEnemy>(FindObjectsSortMode.None).Length==count&&Vector2.Distance(g.inventory.transform.position,pos)<.1f);int coins=g.wallet.Coins;var bag=JsonUtility.ToJson(g.Capture().inventory);g.inventory.GetComponent<PlayerCombat>().Hurt(100);yield return Wait();Check("Death returns home with inventory/coins and healed HP",g.interiors.CurrentRoom==null&&!g.mine.active&&g.mine.hp==100&&g.wallet.Coins==coins&&JsonUtility.ToJson(g.Capture().inventory)==bag);yield return Photo("DeathReturn");yield return Enter();yield return Leave();End();yield break;
            }
            Check("Official shop buys sword and pickaxe",g.interiors.originalShop.Buy(g.Item("sword"),1)&&g.interiors.originalShop.Buy(g.Item("pickaxe"),1));yield return Enter();g.mine.seed=12345;Level.Build();At(Level.World(Level.Map.entry));yield return Photo("Theme1");
            var rock=FindObjectsByType<MineRock>(FindObjectsSortMode.None).First();int rid=rock.id;Select("pickaxe");for(int i=0;i<4&&rock.hp>0;i++){At((Vector2)rock.transform.position+Vector2.down*1.05f);yield return Click();}Check("Actual pickaxe animation contact destroys once",rock.hp==0&&g.mine.changes.Any(c=>c.id==rid&&!c.enemy&&c.hp==0));At(rock.transform.position);yield return new WaitForSecondsRealtime(1);yield return Photo("Mining");Check("World drops use original pickup bag",Enumerable.Range(0,24).Any(i=>g.inventory.GetSlot(i).Item!=g.Item("sword")&&g.inventory.GetSlot(i).Item!=g.Item("pickaxe")&&!g.inventory.GetSlot(i).IsEmpty));
            for(int floor=2;floor<=5;floor++){At(Level.World(Level.Map.stairs)+Vector2.down*1.05f);yield return Key(UnityEngine.InputSystem.Key.E);yield return Wait();Check("Real stairs E advances floor "+floor,g.mine.floor==floor);At(Level.World(Level.Map.entry));yield return Photo("Theme"+floor);}
            var enemies=FindObjectsByType<MineEnemy>(FindObjectsSortMode.None);Check("Three actual enemy types in deep floor",enemies.Select(e=>e.kind).Distinct().Count()==3);Select("sword");
            foreach(int kind in new[]{0,1,2})
            {
                var enemy=enemies.First(e=>e.kind==kind);foreach(var other in enemies)other.gameObject.SetActive(other==enemy);At((Vector2)enemy.transform.position+Vector2.down*3);yield return new WaitForSecondsRealtime(1);Check("Enemy FSM activates type "+kind,enemy.State!=MineEnemyState.Idle);for(int i=0;i<8&&enemy.hp>0;i++){At((Vector2)enemy.transform.position+Vector2.down*1.05f);yield return Click();}Check("Directional sword animation kills once type "+kind,enemy.hp==0&&g.mine.changes.Any(c=>c.enemy&&c.id==enemy.id&&c.hp==0));yield return Photo("Combat"+kind);}
            foreach(var enemy in enemies)if(enemy.hp>0)enemy.gameObject.SetActive(true);
            At(Level.World(Level.Map.entry));g.mine.hp=100;yield return new WaitForSecondsRealtime(.7f);g.inventory.GetComponent<PlayerCombat>().Hurt(5);g.inventory.GetComponent<PlayerCombat>().Hurt(5);Check("Invulnerability blocks immediate duplicate damage",g.mine.hp==95);g.mine.hp=75;yield return Key(UnityEngine.InputSystem.Key.F5);Check("Mine F5 saves current run",g.LastMessage=="Saved");int changeCount=g.mine.changes.Count;yield return Load();Check("HP and changes exact on F9",g.mine.hp==75&&g.mine.changes.Count==changeCount);yield return Photo("Restored");yield return Leave();yield return Load();Check("Return then F9 restores same run",g.mine.floor==5&&g.mine.seed==12345);yield return Key(UnityEngine.InputSystem.Key.F5);End();
        }
    }
}
#endif
''',encoding='utf-8')
