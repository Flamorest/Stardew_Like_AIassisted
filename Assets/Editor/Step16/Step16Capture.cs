using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmLab.Editor
{
    // Editor-only fixed render target selection. No reflection is used in game code.
    [InitializeOnLoad]
    public static class Step16Capture
    {
        static IEnumerator routine; static double next; static SaveSystem save;
        static Step16Capture(){EditorApplication.playModeStateChanged+=Changed;}
        public static void Before(){Start("Before");}
        public static void After(){Start("After");}
        static void Start(string phase)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Peninsula_Game.unity");
            SessionState.SetString("Step16.Capture",phase);EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if(string.IsNullOrEmpty(SessionState.GetString("Step16.Capture","")))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                save=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();save.TestDirectory=Path.GetFullPath("Logs/Step16-CaptureFixture");save.clock.IsPaused=true;
                foreach(var n in save.npcs)n.IsSuspended=true;
                Application.runInBackground=true;routine=Capture();EditorApplication.update+=Tick;
            }
            if(state==PlayModeStateChange.EnteredEditMode)
            {EditorApplication.update-=Tick;SessionState.SetString("Step16.Capture","");Debug.Log("STEP16_CAPTURE_COMPLETE");if(Application.isBatchMode)EditorApplication.Exit(0);}
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.timeSinceStartup<next)return;
            try {if(!routine.MoveNext()){EditorApplication.isPlaying=false;return;}}
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
            next=EditorApplication.timeSinceStartup+.15;
        }
        public static void Size(int width,int height)
        {
            var assembly=typeof(UnityEditor.Editor).Assembly;
            var sizesType=assembly.GetType("UnityEditor.GameViewSizes");var single=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes=single.GetProperty("instance").GetValue(null);
            var group=sizesType.GetMethod("GetGroup").Invoke(sizes,new object[]{sizesType.GetProperty("currentGroupType").GetValue(sizes)});
            var sizeType=assembly.GetType("UnityEditor.GameViewSize");var kind=assembly.GetType("UnityEditor.GameViewSizeType");
            var size=Activator.CreateInstance(sizeType,new object[]{Enum.ToObject(kind,1),width,height,"Step16 "+width+"x"+height});
            int count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
            var view=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));view.Show();
            view.GetType().GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(view,count);
            view.Repaint();
        }
        static void At(Vector2 p){var body=save.inventory.GetComponent<Rigidbody2D>();body.position=p;save.inventory.transform.position=p;body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
        static IEnumerable<int> Photo(string name)
        {
            for(int i=0;i<4;i++)yield return 0;
            string p="Assets/Docs/Step16/"+SessionState.GetString("Step16.Capture","")+"-"+Screen.width+"x"+Screen.height+"-"+name+".png";
            ScreenCapture.CaptureScreenshot(p);yield return 0;Debug.Log("STEP16_PHOTO "+p);
        }
        static IEnumerator Capture()
        {
            Directory.CreateDirectory("Assets/Docs/Step16");
            foreach(var size in new[]{new Vector2Int(491,262),new Vector2Int(640,360),new Vector2Int(960,540),new Vector2Int(1280,720)})
            {
                Size(size.x,size.y);for(int j=0;j<4;j++)yield return 0;
                var ui=save.inventoryUI;ui.SetOpen(false);At(new Vector2(31,63));
                foreach(var _ in Photo("HUD"))yield return 0;
                save.inventory.AddItem(save.Item("wood"),23);save.inventory.AddItem(save.Item("stone"),12);
                ui.SetOpen(true);foreach(var _ in Photo("Bag"))yield return 0;ui.SetOpen(false);
                foreach(var chest in save.chests){At((Vector2)chest.transform.position+Vector2.down);ui.storageUI.Open(chest);foreach(var _ in Photo(chest.chestId))yield return 0;ui.SetOpen(false);}
                var station=UnityEngine.Object.FindFirstObjectByType<CraftingStation>();At(station.transform.position);ui.craftingUI.Open(station);
                foreach(var _ in Photo("Craft"))yield return 0;ui.SetOpen(false);
                var shop=save.interiors.originalShop;At(shop.transform.position);ui.shopUI.Open(shop);
                foreach(var _ in Photo("Shop"))yield return 0;ui.SetOpen(false);
                At((Vector2)save.npcs[0].transform.position+Vector2.down);ui.dialogueUI.Open(save.npcs[0].npc);
                foreach(var _ in Photo("Talk"))yield return 0;ui.SetOpen(false);
                ui.questUI.Open();foreach(var _ in Photo("Journal"))yield return 0;ui.SetOpen(false);
                for(int i=0;i<save.rooms.Length;i++)
                {
                    var room=save.rooms[i];var operation=SceneManager.LoadSceneAsync(room.scenePath,LoadSceneMode.Additive);while(!operation.isDone)yield return 0;
                    var scene=SceneManager.GetSceneByPath(room.scenePath);InteriorRoom interior=null;
                    foreach(var root in scene.GetRootGameObjects()){interior=root.GetComponentInChildren<InteriorRoom>();if(interior!=null)break;}
                    save.interiors.cameraFollow.mapBounds=interior.cameraBounds;At(interior.entry.position+Vector3.up*4);
                    foreach(var _ in Photo(room.id))yield return 0;
                    var unload=SceneManager.UnloadSceneAsync(scene);while(!unload.isDone)yield return 0;
                }
                save.interiors.cameraFollow.mapBounds=new Rect(0,0,96,80);
                if(SessionState.GetString("Step16.Capture","")=="After")
                {At(new Vector2(23,62.8f));save.interiors.player.SetFacing(2);foreach(var _ in Photo("Hint"))yield return 0;}
            }
        }
    }
}

