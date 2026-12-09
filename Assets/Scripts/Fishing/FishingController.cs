using System;
using UnityEngine;
using UnityEngine.InputSystem;
namespace FarmLab
{
    public enum FishingState { Idle,Casting,Waiting,BiteWindow,Minigame,Caught,Failed }
    public enum FishingCue { Cast,Bite,Caught,Failed }
    [RequireComponent(typeof(PlayerMovement2D),typeof(Animator))]
    public sealed class FishingController : MonoBehaviour
    {
        public SaveSystem game;
        public FishingWater water;
        public FishingUI ui;
        public FishDefinition[] fishes;
        public LineRenderer line,bobber;
        public LineRenderer splash;
        public Vector4 reelingSpeeds=new Vector4(1,1.15f,1.35f,.7f);
        public Vector2[] rodAnchors={new Vector2(.22f,.85f),new Vector2(.35f,.9f),new Vector2(.18f,1.05f),new Vector2(-.35f,.9f)};
        [Range(.01f,.15f)] public float struggleShake=.075f;
        public Vector2 biteDelay=new Vector2(2,5);
        [Range(.8f,1.2f)] public float biteSeconds=1.1f;
        public FishingState State { get; private set; }
        public bool IsActive=>State!=FishingState.Idle;
        public FishDefinition CurrentFish { get; private set; }
        public Vector2 Landing { get; private set; }
        public FishingRegion Region { get; private set; }
        public string LastResult { get; private set; }
        public int CatchCount { get; private set; }
        public event Action<FishingCue> Cue;
        PlayerMovement2D movement;Animator animator;Collider2D body;
        Vector2 shore;float elapsed,waitFor;
        static readonly string[] Directions={"Down","Right","Up","Left"};
        void Awake(){movement=GetComponent<PlayerMovement2D>();animator=GetComponent<Animator>();body=GetComponent<Collider2D>();}
        void OnEnable()=>game.clock.DayChanged+=DayChanged;
        void OnDisable(){game.clock.DayChanged-=DayChanged;Cancel("Fishing cancelled");}
        void DayChanged()=>Cancel("The day changed");
        public bool TryCast()
        {
            if(IsActive||movement.ActionLocked||game.inventoryUI.IsWorldInputBlocked||game.dayTransition.IsTransitioning||game.interiors.IsTransitioning||game.IsBusy)return false;
            var item=game.inventory.GetSlot(game.inventory.SelectedHotbar).Item;
            if(item==null||item.toolKind!=ToolKind.FishingRod){ui.Notice("Select your fishing rod (1-8)");return false;}
            if(game.interiors.CurrentRoom!=null||!water.TryLanding(transform.position,movement.FacingVector,body,out var target,out var region))
            {ui.Notice("Face clear water from the shore");return false;}
            Landing=target;Region=region;shore=transform.position;CurrentFish=null;LastResult="";elapsed=0;
            State=FishingState.Casting;movement.SetActionLocked(true);animator.SetBool("Fishing",true);Pose("Casting");ui.Status("CASTING...\nESC: cancel");Cue?.Invoke(FishingCue.Cast);return true;
        }
        public FishDefinition RollFish(FishingRegion region,float value)
        {
            float total=0;foreach(var f in fishes)if(f.region==region)total+=f.weight;
            float roll=Mathf.Clamp01(value)*total;FishDefinition last=null;
            foreach(var f in fishes)if(f.region==region&&f.weight>0){last=f;roll-=f.weight;if(roll<0)return f;}
            return last;
        }
        void Pose(string action){animator.speed=1;animator.Play(action+"_"+Directions[movement.Facing],0,0);}
        void Update()
        {
            if(!IsActive)return;
            var keys=Keyboard.current;var slot=game.inventory.GetSlot(game.inventory.SelectedHotbar);
            if(slot.IsEmpty||slot.Item.toolKind!=ToolKind.FishingRod||game.interiors.IsTransitioning||game.IsRestoring||game.dayTransition.IsTransitioning||!movement.ActionLocked)
            {Cancel("Fishing interrupted");return;}
            if(keys!=null&&keys.escapeKey.wasPressedThisFrame){Cancel("Fishing cancelled");return;}
            if(keys!=null&&(keys.f5Key.wasPressedThisFrame||keys.f9Key.wasPressedThisFrame))ui.Busy();
            elapsed+=Time.deltaTime;
            if(State==FishingState.Casting)
            {
                if(elapsed>=.3f){line.enabled=bobber.enabled=true;DrawLine(Mathf.InverseLerp(.3f,.5f,elapsed));}
                if(elapsed>=.5f)
                {
                    State=FishingState.Waiting;elapsed=0;waitFor=UnityEngine.Random.Range(biteDelay.x,biteDelay.y);CurrentFish=RollFish(Region,UnityEngine.Random.value);
                    Pose("Waiting");ui.Status("WAITING...\nPress SPACE when ! appears");
                }
            }
            else if(State==FishingState.Waiting&&elapsed>=waitFor)
            {State=FishingState.BiteWindow;elapsed=0;ui.Status("!  BITE!  Press SPACE now\nESC: cancel");Cue?.Invoke(FishingCue.Bite);}
            else if(State==FishingState.BiteWindow)
            {
                if(keys!=null&&keys.spaceKey.wasPressedThisFrame){State=FishingState.Minigame;elapsed=0;Pose("Reeling");ui.Begin(CurrentFish);}
                else if(elapsed>=biteSeconds)Finish(false,"Too late - the fish escaped");
            }
            else if(State==FishingState.Minigame)
            {
                var result=ui.Step(Time.deltaTime,keys!=null&&keys.spaceKey.isPressed);ui.Draw();
                animator.speed=reelingSpeeds[(int)ui.Mood];
                if(result!=ReelResult.Running)Finish(result==ReelResult.Caught,result==ReelResult.Broken?"Line broke - release during struggle":result==ReelResult.Escaped?"Fish escaped - reel toward shore":"Caught");
            }
            else if((State==FishingState.Caught||State==FishingState.Failed)&&elapsed>=(State==FishingState.Caught?.65f:.35f))ReturnToIdle();
            if(IsActive&&State!=FishingState.Casting)DrawLine(1);
        }
        void DrawLine(float cast)
        {
            Vector3 hand=transform.position+(Vector3)rodAnchors[movement.Facing];float shake=State==FishingState.Minigame?(ui.Mood==FishMood.Struggling?struggleShake:ui.Mood==FishMood.Warning?.05f:.015f):.025f;
            Vector3 point=Vector3.Lerp(hand,Landing,cast)+Vector3.up*(Mathf.Sin(Time.time*6)*shake-(State==FishingState.BiteWindow?.12f:0));
            line.SetPosition(0,hand);line.SetPosition(1,point);bobber.SetPosition(0,point-Vector3.up*.08f);bobber.SetPosition(1,point+Vector3.up*.08f);
            splash.enabled=(State==FishingState.Casting&&cast>.85f)||(State==FishingState.Waiting&&elapsed<.22f)||(State==FishingState.BiteWindow&&elapsed<.3f);
            if(splash.enabled)for(int i=0;i<5;i++){float x=(i-2)*.09f;float y=i==0||i==4?.08f:i==2?0:.04f;splash.SetPosition(i,(Vector3)Landing+new Vector3(x,y,0));}
        }
        void Finish(bool caught,string reason)
        {
            if(State!=FishingState.Minigame&&State!=FishingState.BiteWindow)return;
            elapsed=0;State=caught?FishingState.Caught:FishingState.Failed;LastResult=reason;line.enabled=bobber.enabled=splash.enabled=false;
            if(caught)
            {
                // One settlement path: remaining1 drops on the original shore; never both a bag fish and a drop.
                int remaining=game.inventory.AddItem(CurrentFish.item,1);
                if(remaining>0)game.spawner.Spawn(CurrentFish.item,remaining,shore-movement.FacingVector*.25f);
                CatchCount++;Pose("Catch");ui.Status("CAUGHT  "+CurrentFish.item.displayName+" x1",CurrentFish.item.icon);Cue?.Invoke(FishingCue.Caught);
            }
            else{Pose("Waiting");ui.Status(reason);Cue?.Invoke(FishingCue.Failed);}
        }
        public void Cancel(string reason="Fishing cancelled")
        {if(!IsActive)return;LastResult=reason;ReturnToIdle();}
        void ReturnToIdle()
        {
            State=FishingState.Idle;elapsed=0;
            if(line!=null)line.enabled=false;if(bobber!=null)bobber.enabled=false;if(ui!=null)ui.Hide();
            if(splash!=null)splash.enabled=false;
            if(animator!=null){animator.speed=1;animator.SetBool("Fishing",false);animator.Play("Idle_"+Directions[movement.Facing],0,0);}
            if(!game.interiors.IsTransitioning&&!game.IsRestoring)movement.SetActionLocked(false);
        }
    }
}
