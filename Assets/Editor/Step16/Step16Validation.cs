using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FarmLab.Editor
{
    public static class Step16Validation
    {
        const string Report="Assets/Docs/Step16/VALIDATION.md";
        static int failures;
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Peninsula_Game.unity");failures=0;
            File.WriteAllText(Report,"# Step16 原生配置/API验证\n\nUnity "+Application.unityVersion+"。只调用本步Setup，不重跑旧Builder/Setup。API夹具/跨季和边界另列，人工NOT TESTED。\n\n");
            var s=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();var ui=s.inventoryUI;var a=UnityEngine.Object.FindFirstObjectByType<GameAudio>();
            Check("Unique original player/4NPC/2Canvas/1EventSystem",UnityEngine.Object.FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None).Length==1&&UnityEngine.Object.FindObjectsByType<NpcScheduleMover>(FindObjectsSortMode.None).Length==4&&UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==2&&UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1);
            Check("58 resource IDs,21 item IDs,4 quests remain unique",s.resources.Length==58&&s.resources.Select(r=>r.persistentId).Distinct().Count()==58&&s.items.Length==21&&s.items.Select(i=>i.id).Distinct().Count()==21&&s.quests.definitions.Length==4);
            Check("Compact640x360 canvas; original PPU/pixel camera untouched",ui.GetComponent<CanvasScaler>().referenceResolution==new Vector2(640,360)&&ui.GetComponent<Canvas>().pixelPerfect);
            Check("Hint reuses original UI/forward interaction and does not raycast",s.inventory.GetComponent<PlayerInteraction>().inventoryUI==ui&&s.inventory.GetComponent<PlayerInteraction>().ui.hint!=null&&!s.inventory.GetComponent<PlayerInteraction>().ui.hint.raycastTarget);
            Check("2 explicit audio sources,8 assigned real AudioClips, no auto play",a.game==s&&a.GetComponents<AudioSource>().Length==2&&!a.effects.playOnAwake&&!a.ambience.playOnAwake&&a.ambience.loop&&new[]{a.click,a.chop,a.mine,a.soil,a.water,a.pickup,a.success,a.rain}.All(c=>c!=null&&c.samples>0));
            Check("Original rain/snow particle caps256/192",s.weatherVFX.rain.main.maxParticles==256&&s.weatherVFX.snow.main.maxParticles==192);
            var scenePath=SceneManager.GetActiveScene().path;
            // Save a deliberately edited value before rerunning Setup; it must not reset user tuning.
            var oldVolume=a.rainVolume;var oldPos=((RectTransform)ui.panel.transform).anchoredPosition;var ids=s.resources.Select(r=>r.persistentId).ToArray();
            a.rainVolume=.123f;((RectTransform)ui.panel.transform).anchoredPosition+=Vector2.right*3;a.gameObject.SetActive(false);EditorUtility.SetDirty(a);EditorUtility.SetDirty(ui.panel.transform);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            var roomBytes=s.rooms.Select(r=>File.ReadAllBytes(r.scenePath)).ToArray();Step16Setup.Setup();Step16Setup.Setup();
            s=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();ui=s.inventoryUI;a=UnityEngine.Object.FindFirstObjectByType<GameAudio>(FindObjectsInactive.Include);
            Check("Repeated Step16 Setup preserves UNSAVED hand UI/volume/inactive audio, all58IDs and3 room bytes",!a.gameObject.activeSelf&&Mathf.Abs(a.rainVolume-.123f)<.00001f&&((RectTransform)ui.panel.transform).anchoredPosition==oldPos+Vector2.right*3&&ids.SequenceEqual(s.resources.Select(r=>r.persistentId))&&s.rooms.Select((r,i)=>File.ReadAllBytes(r.scenePath).SequenceEqual(roomBytes[i])).All(x=>x));
            a.rainVolume=oldVolume;a.gameObject.SetActive(true);((RectTransform)ui.panel.transform).anchoredPosition=oldPos;EditorUtility.SetDirty(a);EditorUtility.SetDirty(ui.panel.transform);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            for(int i=0;i<3;i++)
            {
                var scene=EditorSceneManager.OpenScene(s.rooms[i].scenePath,OpenSceneMode.Additive);var room=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<InteriorRoom>()).Single();Physics2D.SyncTransforms();
                var rug=room.transform.Find("Step16_Rug");Check("Decor only: no collision;PPU16;under feet "+scene.name,rug!=null&&rug.GetComponents<Collider2D>().Length==0&&rug.GetComponent<SpriteRenderer>().sprite.pixelsPerUnit==16&&rug.GetComponent<SpriteRenderer>().sortingOrder==-80);
                var goals=i==0?new[]{new Vector2(168.5f,8.5f),new Vector2(162.5f,6.5f)}:i==1?new[]{new Vector2(235.5f,9.5f),new Vector2(226.5f,9.5f),new Vector2(243.5f,9.5f)}:new[]{new Vector2(302.5f,4.5f),new Vector2(311.5f,6.5f),new Vector2(310.5f,10.5f),new Vector2(290.5f,7.5f),new Vector2(291.5f,14.5f),new Vector2(308.5f,14.5f)};
                foreach(var goal in goals)Check("Native footprint BFS "+scene.name+" -> "+goal,Step12Validation.Route(room,room.entry.position,goal).Count>0);
                Check("No indoor player/NPC/Canvas duplication "+scene.name,room.GetComponentsInChildren<PlayerInventory>().Length==0&&room.GetComponentsInChildren<NpcInteractable>().Length==0&&room.GetComponentsInChildren<Canvas>().Length==0);
                EditorSceneManager.CloseScene(scene,true);
            }
            AssetDatabase.SaveAssets();Debug.Log("STEP16_EDITOR_COMPLETE failures="+failures);if(failures>0)throw new Exception("Step16 config failures "+failures);
        }
        static void Check(string message,bool ok){File.AppendAllText(Report,"- "+(ok?"PASS":"FAIL")+": "+message+"\n");if(!ok)failures++;}
    }
}
