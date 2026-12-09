using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
namespace FarmLab.Editor
{
    public static class Step15Validation
    {
        static StringBuilder report;static int failures;
        [MenuItem("Tools/Farm Lab/Validate Step 15")]
        public static void Run()
        {
            Step15Setup.Setup();report=new StringBuilder("# Step15 Editor / API 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n配置检查；下面的运行数据检查在单独Play会话中以API/文件fixture执行，不声称玩家按键。\n\n");failures=0;
            var s=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();
            Check("One SaveSystem with original unique player/camera/clock/wallet/4NPC/journal/weather/EventSystem/2Canvases",UnityEngine.Object.FindObjectsByType<SaveSystem>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<GameTime>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<PlayerWallet>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<NpcScheduleMover>(FindObjectsSortMode.None).Length==4 && UnityEngine.Object.FindObjectsByType<QuestJournal>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<WeatherSystem>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==2);
            Check("Explicit original state owners and6 input references",s.inventory==s.wallet.GetComponent<PlayerInventory>() && s.quests==s.inventory.GetComponent<QuestJournal>() && s.farm.clock==s.clock && s.weather.clock==s.clock && s.interiors.player==s.inventory.GetComponent<PlayerMovement2D>() && s.tools==s.inventory.GetComponent<PlayerToolController>() && s.dayTransition.clock==s.clock && s.blockedInputs.Length==6 && s.blockedInputs.All(b=>b!=null));
            Check("21 unique item IDs/icons,4 crops resolve by original seed IDs",s.items.Length==21 && s.items.All(i=>!string.IsNullOrEmpty(i.id) && i.icon!=null) && s.items.Select(i=>i.id).Distinct().Count()==21 && s.farm.crops.Length==4 && s.farm.crops.All(c=>s.Item(c.seedItem.id)==c.seedItem && s.Crop(c.seedItem.id)==c));
            Check("Both original chest IDs and independent instances",s.chests.Length==2 && s.chests.Select(c=>c.chestId).OrderBy(x=>x).SequenceEqual(new[]{"chest_beach","chest_farm"}) && s.chests[0]!=s.chests[1]);
            Check("All58 original resources have unique persistent scene IDs",s.resources.Length==58 && s.resources.All(r=>r!=null && r.persistentId.StartsWith("res_")) && s.resources.Select(r=>r.persistentId).Distinct().Count()==58);
            Check("4 original NPC and4 original quest IDs",s.npcs.Select(n=>n.npc.profile.id).SequenceEqual(Step13Setup.GiverIds) && s.quests.definitions.Select(q=>q.id).SequenceEqual(Step13Setup.Ids));
            Check("Three registered existing room scenes/doors/bounds, main remains sole loaded scene",s.rooms.Length==3 && s.rooms.Select(r=>r.id).SequenceEqual(Step12Setup.Rooms) && s.rooms.All(r=>EditorBuildSettings.scenes.Any(b=>b.enabled && b.path==r.scenePath) && r.bounds.width>0 && UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).Any(d=>!d.isExit && d.doorId==r.doorId && d.scenePath==r.scenePath)) && SceneManager.sceneCount==1);
            Check("Drops use persistent world parent; feedback on original Canvas without raycast",s.spawner.itemParent.gameObject.scene.path==Step15Setup.ScenePath && s.feedback.GetComponentInParent<Canvas>()==s.inventoryUI.GetComponent<Canvas>() && !s.feedback.raycastTarget && s.feedback.text=="F5 SAVE  |  F9 LOAD");
            var ids=s.resources.Select(r=>r.persistentId).ToArray();var poses=s.resources.Select(r=>r.transform.position).ToArray();var roomBytes=s.rooms.Select(r=>File.ReadAllBytes(r.scenePath)).ToArray();float seconds=s.feedbackSeconds;var pos=s.feedback.rectTransform.anchoredPosition;
            s.feedbackSeconds+=3;s.feedback.rectTransform.anchoredPosition+=Vector2.right*5;s.resources[0].transform.position+=Vector3.right*.125f;
            Step15Setup.Setup();Step15Setup.Setup();
            Check("Repeated Setup preserves allIDs, manually moved resource/HUD, duration and room bytes",ids.SequenceEqual(s.resources.Select(r=>r.persistentId)) && s.resources[0].transform.position==poses[0]+Vector3.right*.125f && s.feedbackSeconds==seconds+3 && s.feedback.rectTransform.anchoredPosition==pos+Vector2.right*5 && s.rooms.Select((r,i)=>File.ReadAllBytes(r.scenePath).SequenceEqual(roomBytes[i])).All(b=>b) && UnityEngine.Object.FindObjectsByType<SaveSystem>(FindObjectsSortMode.None).Length==1);
            s.feedbackSeconds=seconds;s.feedback.rectTransform.anchoredPosition=pos;s.resources[0].transform.position=poses[0];EditorUtility.SetDirty(s);EditorUtility.SetDirty(s.feedback.rectTransform);EditorUtility.SetDirty(s.resources[0].transform);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            File.WriteAllText("Assets/Docs/Step15/VALIDATION.md",report.ToString());AssetDatabase.Refresh();if(failures>0)throw new InvalidOperationException("Step15 Editor failures="+failures);Debug.Log("STEP15_EDITOR_COMPLETE failures=0");
        }
        static void Check(string text,bool ok){report.Append("- "+(ok?"PASS":"FAIL")+": "+text+"\n");if(!ok)failures++;}
    }
}
