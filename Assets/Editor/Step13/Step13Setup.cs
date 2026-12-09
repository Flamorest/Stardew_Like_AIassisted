using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace FarmLab.Editor
{
    public static class Step13Setup
    {
        public const string ScenePath="Assets/Scenes/Peninsula_Game.unity";
        public static readonly string[] Files={"RepairPier","FamilyDinner","ForestTrip","LittleCrafter"};
        public static readonly string[] Ids={"repair_pier","family_dinner","forest_trip","little_crafter"};
        public static readonly string[] GiverIds={"grandpa","grandma","granddaughter_a","granddaughter_b"};
        public static readonly string[] Titles={"Repair the old pier","Family dinner","Forest adventure","Little crafter"};
        static readonly int[] Coins={100,80,50,60},Friendship={0,10,0,10};
        static readonly Color Ink=new Color(.085f,.14f,.14f,.98f),Gold=new Color(.91f,.75f,.43f);
        static Font Font=>Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        static void Open(){if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");if(SceneManager.GetActiveScene().path!=ScenePath)EditorSceneManager.OpenScene(ScenePath);}
        [MenuItem("Tools/Farm Lab/Setup Step 13")]
        public static void Menu(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())Setup();}
        public static void Inspect()
        {
            Open();Physics2D.SyncTransforms();var npc=GameObject.Find("NPC_Grandpa").GetComponent<NpcInteractable>();var path=Step11Setup.PathFor(npc);
            var text="# Step13 read-only forest scan: walkable feet, original Ground/Board and collider queries\n";
            for(int y=59;y>=49;y--){text+=y+" ";for(int x=23;x<=36;x++)text+=path.CanWalk(new Vector3Int(x,y))?'.':'#';text+="\n";}
            var p=new Vector2(32,54);var solids=Physics2D.OverlapBoxAll(p,new Vector2(2.8f,2.8f),0).Where(a=>!a.isTrigger).ToArray();
            text+="Candidate centre="+p+" size2x2 +foot margin2.8 => solids="+string.Join(",",solids.Select(a=>a.name))+"\n";
            text+="Grid route spawn31,63 ->32,54 nodes="+path.FindPath(new Vector3Int(31,63),new Vector3Int(32,54)).Count+"\n";
            foreach(var r in UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Where(r=>Vector2.Distance(r.transform.position,p)<8))text+=r.name+" "+r.transform.position+"\n";
            foreach(var r in UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Where(r=>r.stumpSprite!=null || r.maxHits==2).OrderBy(r=>Vector2.Distance(r.transform.position,new Vector2(26,61))).Take(16))
                text+="Gather candidate "+r.name+" "+r.transform.position+" tool="+r.acceptedTool+" hits="+r.maxHits+" southStanceClear="+path.CanStand((Vector2)r.transform.position+Vector2.down*1.1f)+"\n";
            File.WriteAllText("Logs/Step13-ForestScan.txt",text);Debug.Log("STEP13_FOREST_SCAN_COMPLETE");
        }
        public static void Setup()
        {
            Open();Directory.CreateDirectory("Assets/Data/Quests");Directory.CreateDirectory("Assets/Docs/Step13");AssetDatabase.Refresh();
            var owner=UnityEngine.Object.FindFirstObjectByType<InventoryUI>();var journal=owner.inventory.GetComponent<QuestJournal>();
            if(journal==null)journal=owner.inventory.gameObject.AddComponent<QuestJournal>();
            if(journal.inventory==null)journal.inventory=owner.inventory;if(journal.wallet==null)journal.wallet=owner.inventory.GetComponent<PlayerWallet>();
            var definitions=new QuestDefinition[4];for(int i=0;i<4;i++)definitions[i]=Definition(i);
            if(journal.definitions==null || journal.definitions.Length==0)journal.definitions=definitions;
            if(journal.givers==null || journal.givers.Length==0)journal.givers=GiverIds.Select(id=>UnityEngine.Object.FindObjectsByType<NpcInteractable>(FindObjectsSortMode.None).Single(n=>n.profile!=null && n.profile.id==id)).ToArray();
            var ui=owner.GetComponent<QuestUI>();if(ui==null)ui=BuildJournal(owner,journal);if(owner.questUI==null)owner.questUI=ui;
            var dialogue=owner.dialogueUI;if(dialogue.quests==null)dialogue.quests=journal;
            if(dialogue.questPanel==null)
            {
                var strip=Rect("Step13_Quest",dialogue.panel.transform,new Vector2(0,80),new Vector2(740,74));strip.gameObject.AddComponent<Image>().color=Ink;dialogue.questPanel=strip.gameObject;
                dialogue.questButton=Button("QuestAction",strip,"ACCEPT QUEST",new Vector2(14,-16),new Vector2(202,42),out dialogue.questLabel);
                dialogue.questProgress=Label("QuestProgress",strip,"Quest",17,new Vector2(230,-8),new Vector2(496,60));
            }
            var area=GameObject.Find("Step13_FarmForest");
            if(area==null)
            {
                // Read-only native scan verified this clear forest clearing, outside field/buildings/road interactions.
                area=new GameObject("Step13_FarmForest");area.transform.position=new Vector3(32,54,0);var collider=area.AddComponent<BoxCollider2D>();collider.isTrigger=true;collider.size=new Vector2(2,2);
                var trigger=area.AddComponent<QuestAreaTrigger>();trigger.journal=journal;trigger.areaId="farm_forest";
            }
            EditorUtility.SetDirty(journal);EditorUtility.SetDirty(owner);EditorUtility.SetDirty(dialogue);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());Debug.Log("STEP13_SETUP_COMPLETE");
        }
        public static QuestDefinition Definition(int i)
        {
            string path="Assets/Data/Quests/"+Files[i]+".asset";var q=AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);if(q!=null)return q;
            q=ScriptableObject.CreateInstance<QuestDefinition>();q.id=Ids[i];q.giverNpcId=GiverIds[i];q.displayName=Titles[i];q.rewardCoins=Coins[i];q.rewardFriendship=Friendship[i];q.requiredItems=Array.Empty<QuestMaterial>();
            q.description=i==0?"Bring 10 wood and 5 stone to Grandpa.":i==1?"Bring 3 parsnips to Grandma.":i==2?"Visit forest clearing (32,54) after accepting.":"Bring 2 ropes. Craft each from 4 fiber at the workbench.";
            q.acceptText=i==2?"Visit the forest clearing near (32,54), then come back!":"Accepted. Bring the materials in your bag.";q.completionText="Thank you! +"+q.rewardCoins+" G"+(q.rewardFriendship>0?", friendship +"+q.rewardFriendship:"");
            if(i==2){q.objectiveKind=QuestObjectiveKind.VisitArea;q.areaId="farm_forest";}
            else
            {
                var items=i==0?new[]{"wood","stone"}:i==1?new[]{"parsnip"}:new[]{"rope"};var counts=i==0?new[]{10,5}:i==1?new[]{3}:new[]{2};
                q.requiredItems=items.Select((id,n)=>new QuestMaterial{item=AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/"+id+".asset"),count=counts[n]}).ToArray();
            }
            AssetDatabase.CreateAsset(q,path);return q;
        }
        static QuestUI BuildJournal(InventoryUI owner,QuestJournal journal)
        {
            var ui=owner.gameObject.AddComponent<QuestUI>();ui.journal=journal;ui.inventoryUI=owner;
            var panel=Rect("Step13_QuestJournal",owner.transform,Vector2.zero,new Vector2(1040,400));panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(.5f,.5f);panel.gameObject.AddComponent<Image>().color=Ink;ui.panel=panel.gameObject;
            Label("Title",panel,"QUEST JOURNAL",25,new Vector2(22,-12),new Vector2(760,38));ui.closeButton=Button("Close",panel,"CLOSE",new Vector2(866,-10),new Vector2(152,34),out _);
            ui.rows=new Text[4];for(int i=0;i<4;i++)ui.rows[i]=Label("Quest"+i,panel,"Quest",20,new Vector2(22,-60-i*67),new Vector2(996,62));
            Label("Help",panel,"J / ESC / I / TAB: close  |  Talk to the original giver to accept / turn in",16,new Vector2(22,-365),new Vector2(996,24));panel.gameObject.SetActive(false);return ui;
        }
        static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
        {var go=new GameObject(name,typeof(RectTransform));var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;return r;}
        static Text Label(string name,Transform parent,string value,int size,Vector2 pos,Vector2 dimensions)
        {var r=Rect(name,parent,pos,dimensions);var label=r.gameObject.AddComponent<Text>();label.font=Font;label.fontSize=size;label.color=Gold;label.text=value;label.raycastTarget=false;return label;}
        static Button Button(string name,Transform parent,string value,Vector2 pos,Vector2 size,out Text label)
        {var r=Rect(name,parent,pos,size);var image=r.gameObject.AddComponent<Image>();image.color=new Color(.22f,.32f,.28f);var button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;button.navigation=new Navigation{mode=Navigation.Mode.None};label=Label("Label",r,value,18,Vector2.zero,size);label.alignment=TextAnchor.MiddleCenter;return button;}
    }
}


