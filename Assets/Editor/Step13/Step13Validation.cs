using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
namespace FarmLab.Editor
{
    public static class Step13Validation
    {
        static StringBuilder report;static int failures;
        [MenuItem("Tools/Farm Lab/Validate Step 13")]
        public static void Run()
        {
            Step13Setup.Inspect();Step13Setup.Setup();report=new StringBuilder("# Step13 Editor / API 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\nEditor配置与原生碰撞检查；运行API边界在Play首轮追加，真实输入另见PLAYMODE_VALIDATION。\n\n");failures=0;
            var j=UnityEngine.Object.FindFirstObjectByType<QuestJournal>();var ui=UnityEngine.Object.FindFirstObjectByType<QuestUI>();var owner=ui.inventoryUI;var dialogue=owner.dialogueUI;var area=UnityEngine.Object.FindFirstObjectByType<QuestAreaTrigger>();
            Check("Exactly one journal/quest UI on original player and Canvas",UnityEngine.Object.FindObjectsByType<QuestJournal>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<QuestUI>(FindObjectsSortMode.None).Length==1 && j.gameObject==owner.inventory.gameObject && ui.transform==owner.transform && ui.journal==j && owner.questUI==ui);
            Check("Original unique wallet,player,camera,clock,EventSystem and4 NPC movers retained",UnityEngine.Object.FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<PlayerWallet>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<GameTime>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<NpcScheduleMover>(FindObjectsSortMode.None).Length==4 && UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==2);
            Check("All4 definitions unique, valid and mapped to original stable giver IDs",j.ConfigurationError()==null && j.definitions.Select(q=>q.id).SequenceEqual(Step13Setup.Ids) && j.givers.Select(n=>n.profile.id).SequenceEqual(Step13Setup.GiverIds));
            for(int i=0;i<4;i++)Check("Static SO has no runtime quest fields and correct giver: "+Step13Setup.Ids[i],j.definitions[i].giverNpcId==Step13Setup.GiverIds[i] && j.ForNpc(j.givers[i])==j.definitions[i] && j.definitions[i].rewardCoins>=0 && j.definitions[i].rewardFriendship>=0);
            Check("Original NPC topics/gift/back retained; quest strip only appended",dialogue.quests==j && dialogue.topicButtons.Length==2 && dialogue.giftButton!=null && dialogue.backButton!=null && dialogue.questButton.transform.parent==dialogue.questPanel.transform && dialogue.questPanel.transform.parent==dialogue.panel.transform && ui.rows.Length==4 && !ui.panel.activeSelf);
            var c=area.GetComponent<BoxCollider2D>();Physics2D.SyncTransforms();
            Check("Forest trigger explicit player journal, area ID and trigger collider",area.journal==j && area.areaId=="farm_forest" && c.isTrigger && c.size==new Vector2(2,2));
            Check("Forest entire trigger +foot margin is clear of solids",!Physics2D.OverlapBoxAll(area.transform.position,c.size+Vector2.one*.8f,0).Any(s=>!s.isTrigger));
            var path=Step11Setup.PathFor(j.givers[0]);var goal=Vector3Int.FloorToInt(area.transform.position);
            Check("Forest clear land route from farm spawn, outside12x8 field/house/pond",path.FindPath(new Vector3Int(31,63),goal).Count>0 && path.CanWalk(goal) && area.transform.position.x<38 && area.transform.position.y<62);
            Check("Three existing additive rooms remain in build list; main world stays active",Enumerable.Range(0,3).All(i=>EditorBuildSettings.scenes.Any(s=>s.enabled && s.path==Step12Setup.ScenePath(i))) && SceneManager.sceneCount==1);
            // A real Inspector-style adjustment: rerun must retain it, then restore the fixture.
            var q=j.definitions[0];int coins=q.rewardCoins;var p=area.transform.position;var size=c.size;var rect=(RectTransform)ui.panel.transform;var pos=rect.anchoredPosition;
            q.rewardCoins+=7;area.transform.position+=Vector3.right*.125f;c.size+=Vector2.one*.25f;rect.anchoredPosition+=Vector2.right*7;EditorUtility.SetDirty(q);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Step13Setup.Setup();Step13Setup.Setup();
            Check("Repeated Setup preserves edited rewards, trigger pose/size and UI layout without duplicates",q.rewardCoins==coins+7 && area.transform.position==p+Vector3.right*.125f && c.size==size+Vector2.one*.25f && rect.anchoredPosition==pos+Vector2.right*7 && UnityEngine.Object.FindObjectsByType<QuestJournal>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<QuestAreaTrigger>(FindObjectsSortMode.None).Length==1);
            q.rewardCoins=coins;area.transform.position=p;c.size=size;rect.anchoredPosition=pos;EditorUtility.SetDirty(q);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            File.WriteAllText("Assets/Docs/Step13/VALIDATION.md",report.ToString());AssetDatabase.Refresh();if(failures>0)throw new InvalidOperationException("Step13 configuration failures="+failures);Debug.Log("STEP13_EDITOR_COMPLETE failures=0");
        }
        static void Check(string label,bool ok){report.Append("- "+(ok?"PASS":"FAIL")+": "+label+"\n");if(!ok)failures++;}
    }
}

