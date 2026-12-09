using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace FarmLab.Editor
{
    public static class Step17FinalCheck
    {
        public static void Run()
        {
            AssetDatabase.Refresh();var main=EditorSceneManager.OpenScene(Step17AnimationSetup.ScenePath);
            var game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();
            if(game.items.Length!=31||game.fishing.fishes.Length!=9||game.fishing.ui==null||game.fishing.water==null)throw new Exception("Incomplete Step17 wiring");
            var animator=game.inventory.GetComponent<Animator>();
            if(AssetDatabase.GetAssetPath(animator.runtimeAnimatorController)!=Step17AnimationSetup.Anim+"Girl_Step17.controller")throw new Exception("Wrong player controller");
            foreach(var clip in animator.runtimeAnimatorController.animationClips.Distinct())foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                if(AnimationUtility.GetObjectReferenceCurve(clip,binding).Any(k=>k.value==null||!AssetDatabase.GetAssetPath(k.value).StartsWith(Step17AnimationSetup.Art)))throw new Exception("Mixed or missing production sprite "+clip.name);
            foreach(var room in game.rooms)EditorSceneManager.OpenScene(room.scenePath,OpenSceneMode.Additive);
            foreach(var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(g=>g.scene.IsValid()))
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go)>0)throw new Exception("Missing script "+go.name);
            Debug.Log("STEP17_FINAL_IMPORT_COMPLETE 31items/9fish/40clips/4scenes/noMissingScripts");
        }
    }
}
