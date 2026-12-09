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
    public static class Step15Setup
    {
        public const string ScenePath="Assets/Scenes/Peninsula_Game.unity";
        [MenuItem("Tools/Farm Lab/Setup Step 15")]
        public static void Menu(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())Setup();}
        public static void Setup()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            if(SceneManager.GetActiveScene().path!=ScenePath)EditorSceneManager.OpenScene(ScenePath);
            var s=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();if(s==null)s=new GameObject("Step15_Save").AddComponent<SaveSystem>();
            if(s.inventory==null)s.inventory=UnityEngine.Object.FindFirstObjectByType<PlayerInventory>();
            if(s.wallet==null)s.wallet=s.inventory.GetComponent<PlayerWallet>();
            if(s.clock==null)s.clock=UnityEngine.Object.FindFirstObjectByType<GameTime>();
            if(s.weather==null)s.weather=UnityEngine.Object.FindFirstObjectByType<WeatherSystem>();
            if(s.seasonal==null)s.seasonal=s.weather.GetComponent<SeasonalVisuals>();
            if(s.weatherVFX==null)s.weatherVFX=s.weather.GetComponentInChildren<WeatherVFX>();
            if(s.farm==null)s.farm=UnityEngine.Object.FindFirstObjectByType<FarmField>();
            if(s.chests==null || s.chests.Length==0)s.chests=UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).OrderBy(c=>c.chestId).ToArray();
            if(s.resources==null || s.resources.Length==0)s.resources=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None);
            foreach(var r in s.resources)
            {if(string.IsNullOrEmpty(r.persistentId)){r.persistentId="res_"+Guid.NewGuid().ToString("N").Substring(0,12);EditorUtility.SetDirty(r);}}
            if(s.npcs==null || s.npcs.Length==0)s.npcs=Step11Setup.Objects.Select(n=>GameObject.Find(n).GetComponent<NpcScheduleMover>()).ToArray();
            if(s.quests==null)s.quests=s.inventory.GetComponent<QuestJournal>();
            if(s.interiors==null)s.interiors=UnityEngine.Object.FindFirstObjectByType<InteriorTransition>();
            if(s.dayTransition==null)s.dayTransition=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();
            if(s.tools==null)s.tools=s.inventory.GetComponent<PlayerToolController>();
            if(s.inventoryUI==null)s.inventoryUI=UnityEngine.Object.FindFirstObjectByType<InventoryUI>();
            if(s.spawner==null)s.spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
            if(s.items==null || s.items.Length==0)s.items=AssetDatabase.FindAssets("t:ItemDefinition",new[]{"Assets/Data/Items"}).Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).OrderBy(i=>i.id).ToArray();
            if(s.rooms==null || s.rooms.Length==0)
            {
                s.rooms=new SaveRoom[3];for(int i=0;i<3;i++)
                {
                    var scene=EditorSceneManager.OpenScene(Step12Setup.ScenePath(i),OpenSceneMode.Additive);var room=scene.GetRootGameObjects().Select(r=>r.GetComponent<InteriorRoom>()).Single(r=>r!=null);
                    var door=UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).Single(d=>!d.isExit && d.scenePath==Step12Setup.ScenePath(i));
                    s.rooms[i]=new SaveRoom{id=scene.name,scenePath=scene.path,doorId=door.doorId,bounds=room.cameraBounds};EditorSceneManager.CloseScene(scene,true);
                }
            }
            if(s.blockedInputs==null || s.blockedInputs.Length==0)s.blockedInputs=new Behaviour[]{s.interiors.player,s.inventory.GetComponent<PlayerInteraction>(),s.tools,s.inventory.GetComponent<PlayerDropInput>(),s.inventoryUI,UnityEngine.Object.FindFirstObjectByType<InventoryDebugInput>()};
            if(s.feedback==null)
            {
                var go=new GameObject("Step15_SaveFeedback",typeof(RectTransform),typeof(Text));var rect=go.GetComponent<RectTransform>();rect.SetParent(s.inventoryUI.transform,false);
                rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,-13);rect.sizeDelta=new Vector2(420,28);
                var text=go.GetComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=17;text.alignment=TextAnchor.MiddleCenter;
                text.color=new Color(.91f,.75f,.43f);text.raycastTarget=false;text.text="F5 SAVE  |  F9 LOAD";s.feedback=text;
            }
            var hint=UnityEngine.Object.FindFirstObjectByType<InventoryDebugInput>().editorHint.GetComponent<Text>();
            if(hint.text.Contains("F9:") && !hint.text.Contains("Shift+F9:")){hint.text=hint.text.Replace("F9:","Shift+F9:");EditorUtility.SetDirty(hint);}
            if(s.feedback.transform.parent.name!="Step15_SaveFeedbackPanel")
            {
                var panel=new GameObject("Step15_SaveFeedbackPanel",typeof(RectTransform),typeof(Image));var rect=panel.GetComponent<RectTransform>();rect.SetParent(s.inventoryUI.transform,false);
                rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,-48);rect.sizeDelta=new Vector2(420,30);
                panel.GetComponent<Image>().color=new Color(.085f,.14f,.14f,.94f);panel.GetComponent<Image>().raycastTarget=false;
                var label=s.feedback.rectTransform;label.SetParent(rect,false);label.anchorMin=Vector2.zero;label.anchorMax=Vector2.one;label.offsetMin=label.offsetMax=Vector2.zero;s.feedback.fontSize=20;
            }
            EditorUtility.SetDirty(s);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("STEP15_SETUP_COMPLETE resources="+s.resources.Length+" items="+s.items.Length);
        }
    }
}
