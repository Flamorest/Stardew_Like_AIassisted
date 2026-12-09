using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using static FarmLab.Editor.Step17Input;
namespace FarmLab.Editor
{
    public static class Step17AnimationCheck
    {
        public static void Before()=>Start("Before");
        public static void Run()=>Start("A");
        public static IEnumerator Exercise(bool before)
        {
            Step16Capture.Size(640,360);game.clock.IsPaused=true;foreach(var n in game.npcs)n.IsSuspended=true;
            var player=game.interiors.player;var bag=game.inventory;var renderer=player.GetComponent<SpriteRenderer>();var animator=player.GetComponent<Animator>();
            foreach(string id in new[]{"axe","pickaxe","hoe","watering_can"})bag.AddItem(game.Item(id),1);
            string prefix=before?"Old":"New";var centre=new Vector2(42.5f,65.5f);
            for(int d=0;d<4;d++)
            {
                At(centre);Keys(new[]{Key.S,Key.D,Key.W,Key.A}[d]);foreach(var i in Wait(.18f))yield return i;
                Check(prefix+" four-direction Walk "+d,player.Facing==d&&animator.GetCurrentAnimatorStateInfo(0).IsName("Walk_"+Step17AnimationSetup.Directions[d]));foreach(var i in Photo(prefix+"-Walk-"+d))yield return i;
                Keys();foreach(var i in Wait(.08f))yield return i;Check(prefix+" Idle retains facing "+d,player.Facing==d&&animator.GetCurrentAnimatorStateInfo(0).IsName("Idle_"+Step17AnimationSetup.Directions[d]));
                for(int tool=0;tool<4;tool++)
                {
                    foreach(var i in Face(d,centre))yield return i;foreach(var i in Tap((Key)((int)Key.Digit1+tool)))yield return i;
                    ToolTargetProbe probe=null;var targetCell=game.farm.grid.WorldToCell(centre+player.FacingVector);
                    if(tool<2)
                    {
                        var go=new GameObject("Step17_TemporaryHitFixture",typeof(SpriteRenderer),typeof(BoxCollider2D));go.transform.position=centre+player.FacingVector;
                        go.GetComponent<SpriteRenderer>().sprite=game.Item(tool==0?"wood":"stone").icon;go.GetComponent<BoxCollider2D>().size=new Vector2(.3f,.3f);probe=go.AddComponent<ToolTargetProbe>();probe.acceptedTool=(ToolKind)(tool+1);Physics2D.SyncTransforms();
                    }
                    if(tool==3)game.farm.Till(targetCell);
                    int hits=0;System.Action<ToolKind,Vector3Int> count=(t,c)=>hits++;game.tools.GridToolHit+=count;
                    foreach(var i in PressWorld())yield return i;foreach(var i in Wait(.13f))yield return i;
                    Check(prefix+" action locks position/facing "+tool+"/"+d,game.tools.IsActing&&player.ActionLocked&&player.Facing==d&&Vector2.Distance(player.transform.position,centre)<.01f);
                    foreach(var i in Photo(prefix+"-Tool-"+tool+"-"+d))yield return i;
                    foreach(var i in Wait(.30f))yield return i;
                    game.farm.TryGetCell(targetCell,out var cell);
                    Check(prefix+" valid hit once "+tool+"/"+d,tool<2?probe.HitCount==1:hits==1&&(tool==2?cell.tilled:cell.watered));
                    Check(prefix+" action ends/unlocks "+tool+"/"+d,!game.tools.IsActing&&!player.ActionLocked);
                    if(probe!=null)UnityEngine.Object.Destroy(probe.gameObject);
                    if(!before)
                    {
                        foreach(var i in Face(d,new Vector2(34.5f,60.5f)))yield return i;
                        int sounds=UnityEngine.Object.FindFirstObjectByType<GameAudio>().PlayedCount;foreach(var i in PressWorld())yield return i;foreach(var i in Wait(.5f))yield return i;
                        Check("No target/invalid farm gives no success sound "+tool+"/"+d,UnityEngine.Object.FindFirstObjectByType<GameAudio>().PlayedCount==sounds);
                    }
                    game.tools.GridToolHit-=count;
                }
            }
            if(!before)
            {
                foreach(var clip in animator.runtimeAnimatorController.animationClips)
                {
                    var refs=AnimationUtility.GetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"));
                    Check("Production clip uses only Step17 frames "+clip.name,refs.All(k=>AssetDatabase.GetAssetPath(k.value).StartsWith(Step17AnimationSetup.Art)));
                }
                FileAppend("Fishing stage pictures below are Animator-only fixtures, before fishing gameplay is attached.");
                At(centre);player.SetActionLocked(true);animator.SetBool("Fishing",true);
                for(int d=0;d<4;d++)foreach(string action in new[]{"Casting","Waiting","Reeling","Catch"})
                {
                    player.SetFacing(d);animator.Play(action+"_"+Step17AnimationSetup.Directions[d],0,0);
                    foreach(var i in Wait(action=="Catch"?.42f:action=="Casting"?.33f:.25f))yield return i;
                    Check("Native fishing-stage pose "+action+"/"+d,animator.GetCurrentAnimatorStateInfo(0).IsName(action+"_"+Step17AnimationSetup.Directions[d])&&AssetDatabase.GetAssetPath(renderer.sprite).StartsWith(Step17AnimationSetup.Art));
                    foreach(var i in Photo("New-Stage-"+action+"-"+d))yield return i;
                }
                animator.SetBool("Fishing",false);player.SetActionLocked(false);
                // Existing real resources, not just isolated probe fixtures.
                for(int i=0;i<2;i++)
                {
                    var r=game.resources.First(r=>r.acceptedTool==(i==0?ToolKind.Axe:ToolKind.Pickaxe)&&r.Stage==ResourceStage.Whole&&(i!=0||r.stumpSprite!=null));int hp=r.RemainingHits;
                    foreach(var n in Face(2,(Vector2)r.transform.position+Vector2.down*1.1f))yield return n;foreach(var n in Tap(i==0?Key.Digit1:Key.Digit2))yield return n;foreach(var n in PressWorld())yield return n;foreach(var n in Wait(.5f))yield return n;
                    Check("Original resource HP decrements once with new clip "+r.name,r.RemainingHits==hp-1);
                }
            }
        }
        static void FileAppend(string text)=>System.IO.File.AppendAllText(Report,"\n"+text+"\n\n");
    }
}
