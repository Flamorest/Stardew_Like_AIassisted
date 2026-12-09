using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FarmLab
{
    public enum NpcMotionState { Idle=0, Moving=1, Walking=Moving, Talking=2, Acting=3, Blocked=4 }
    [RequireComponent(typeof(Rigidbody2D),typeof(CapsuleCollider2D),typeof(SpriteRenderer))]
    public sealed class NpcScheduleMover : MonoBehaviour
    {
        [Serializable] public struct ScheduleEntry { public Vector3Int targetCell; [Range(0,3)] public int idleFacing; }
        public GameTime clock;
        public WeatherSystem weather;
        public ScheduleEntry shelter;
        public NpcInteractable npc;
        public NpcDialogueUI dialogueUI;
        public Grid grid;
        public Tilemap ground, details;
        public TileBase boardTile;
        public GridPathfinder navigation;
        public LayerMask obstacleMask=1;
        public RectInt searchBounds=new RectInt(0,0,96,80);
        public Vector3Int homeCell;
        public ScheduleEntry[] schedule;
        [Min(.1f)] public float moveSpeed=2.5f;
        [Min(1)] public float framesPerSecond=7;
        [Min(.001f)] public float waypointTolerance=.005f;
        [Min(.001f)] public float targetTolerance=.005f;
        [Range(0,3)] public int maxGoalSearchRadius=3;
        [Min(.05f)] public float repathCooldown=.3f;
        public Sprite[] down, right, up, left;
        public NpcMotionState State { get; private set; }
        public int Facing { get; private set; }
        public int CurrentPeriod { get; private set; }=-1;
        public Vector3Int TargetCell => destination.targetCell;
        public int RoutePlans { get; private set; }
        public int RemainingSteps => route.Count-next;
        public IReadOnlyList<Vector3Int> Route => route;
        public Vector3Int ResolvedGoal {get;private set;}
        public bool IsSuspended { get; set; }
        public void RestoreMotion(NpcSave data)
        {
            body.position=data.position;transform.position=data.position;body.linearVelocity=Vector2.zero;
            CurrentPeriod=-1;RefreshSchedule();Facing=data.facing;animationTime=0;
        }
        Rigidbody2D body;
        CapsuleCollider2D shape;
        SpriteRenderer visual;
        NpcGridPath path;
        List<Vector3Int> route=new List<Vector3Int>();
        int next, previousFacing=-1;
        NpcMotionState previousState;
        float animationTime;
        bool pendingPlan;
        int obstacleVersion;
        float nextPlanTime;
        ScheduleEntry destination;
        int plannedYear, plannedDay;
        Season plannedSeason;
        readonly RaycastHit2D[] hits=new RaycastHit2D[16];
        public static int PeriodAt(int hour) => hour>=18 || hour<6 ? 2 : hour>=12 ? 1 : 0;
        bool Talking => dialogueUI.IsOpen && dialogueUI.Current==npc;
        public string ConfigurationError()
        {
            if(clock==null || npc==null || dialogueUI==null || grid==null || ground==null || details==null || boardTile==null || obstacleMask.value==0)
                return "Assign clock/NPC/dialogue/Grid/ground/details/board and solid obstacle mask";
            if(schedule==null || schedule.Length!=3 || moveSpeed<=0 || framesPerSecond<=0 || searchBounds.width<=0 || searchBounds.height<=0)
                return "Use three schedule entries and positive speed/FPS/search bounds";
            foreach(var frames in new[]{down,right,up,left})
                if(frames==null || frames.Length==0 || Array.Exists(frames,s=>s==null))return "Assign valid frames for all four directions";
            if(GetComponent<Rigidbody2D>().bodyType!=RigidbodyType2D.Kinematic)return "NPC movement requires the configured kinematic Rigidbody2D";
            return null;
        }
        void Awake()
        {
            var error=ConfigurationError();if(error!=null)throw new InvalidOperationException(name+": "+error);
            body=GetComponent<Rigidbody2D>();shape=GetComponent<CapsuleCollider2D>();visual=GetComponent<SpriteRenderer>();
            path=new NpcGridPath(grid,ground,details,boardTile,searchBounds,shape,obstacleMask);
        }
        void OnEnable()
        {
            clock.HourChanged+=RefreshSchedule;clock.DayChanged+=NewDay;
            if(weather!=null)weather.WeatherChanged+=WeatherChanged;
            dialogueUI.ConversationChanged+=ConversationChanged;
            CurrentPeriod=-1;RefreshSchedule();
        }
        void OnDisable()
        {
            if(clock!=null){clock.HourChanged-=RefreshSchedule;clock.DayChanged-=NewDay;}
            if(weather!=null)weather.WeatherChanged-=WeatherChanged;
            if(dialogueUI!=null)dialogueUI.ConversationChanged-=ConversationChanged;
            if(body!=null)body.linearVelocity=Vector2.zero;
        }
        public void RefreshSchedule()
        {
            if(weather!=null)weather.EnsureWeatherForDate();
            int period=PeriodAt(clock.Hour);
            var goal=weather!=null && weather.CurrentWeather!=WeatherKind.Sunny && period<2 ? shelter : schedule[period];
            if(period==CurrentPeriod && goal.targetCell==destination.targetCell && goal.idleFacing==destination.idleFacing)return;
            destination=goal;plannedYear=clock.Year;plannedSeason=clock.Season;plannedDay=clock.Day;
            CurrentPeriod=period;pendingPlan=true;if(!Talking)PlanRoute();
        }
        void WeatherChanged()
        {
            // Date events settle before the new-day handler chooses the morning destination.
            if(CurrentPeriod>=0 && plannedYear==clock.Year && plannedSeason==clock.Season && plannedDay==clock.Day)RefreshSchedule();
        }
        void NewDay()
        {
            // Keep the original resident and actual feet position, including while conversing.
            CurrentPeriod=-1;RefreshSchedule();
        }
        void ConversationChanged(NpcInteractable who,bool open)
        {
            if(who!=npc)return;
            body.linearVelocity=Vector2.zero;
            if(open){State=NpcMotionState.Talking;Facing=Direction((Vector2)npc.inventory.transform.position-body.position);}
            else
            {
                int before=RoutePlans;RefreshSchedule();
                if(RoutePlans==before){pendingPlan=true;if(!IsSuspended)PlanRoute();}
            }
        }
        void PlanRoute()
        {
            Physics2D.SyncTransforms();var start=grid.WorldToCell(body.position);
            route=navigation!=null?navigation.FindPath(start,TargetCell,maxGoalSearchRadius):path.FindPath(start,TargetCell);
            next=0;RoutePlans++;pendingPlan=false;nextPlanTime=Time.time+repathCooldown;
            obstacleVersion=navigation!=null?navigation.ObstacleVersion:0;
            ResolvedGoal=route.Count>0?route[route.Count-1]:start;
            State=Talking?NpcMotionState.Talking:route.Count>0?NpcMotionState.Moving:NpcMotionState.Blocked;
        }
        public static int Direction(Vector2 delta) => Mathf.Abs(delta.x)>Mathf.Abs(delta.y) ? delta.x>0?1:3 : delta.y>0?2:0;
        void FixedUpdate()
        {
            if(IsSuspended)return;
            if(Talking){State=NpcMotionState.Talking;Facing=Direction((Vector2)npc.inventory.transform.position-body.position);return;}
            if(navigation!=null&&obstacleVersion!=navigation.ObstacleVersion)
            {
                obstacleVersion=navigation.ObstacleVersion;
                if(route.Count==0 || ResolvedGoal!=TargetCell&&navigation.CanWalk(TargetCell))pendingPlan=true;
                for(int i=next;i<route.Count&&!pendingPlan;i++)if(!navigation.CanWalk(route[i]))pendingPlan=true;
            }
            if(pendingPlan){if(Time.time>=nextPlanTime)PlanRoute();else{State=NpcMotionState.Idle;return;}}
            if(route.Count==0){State=NpcMotionState.Blocked;return;}
            while(next<route.Count && Vector2.Distance(body.position,grid.GetCellCenterWorld(route[next]))<(next==route.Count-1?targetTolerance:waypointTolerance))next++;
            if(next==route.Count){State=NpcMotionState.Acting;Facing=destination.idleFacing;return;}
            if(navigation!=null&&!navigation.CanWalk(route[next])){pendingPlan=true;State=NpcMotionState.Blocked;return;}
            Vector2 target=grid.GetCellCenterWorld(route[next]),delta=target-body.position;
            // Original integer spawn points align to their cell centre along one axis at a time.
            Vector2 direction=Mathf.Abs(delta.x)>.005f ? new Vector2(Mathf.Sign(delta.x),0) : new Vector2(0,Mathf.Sign(delta.y));
            float distance=Mathf.Min(Mathf.Abs(direction.x!=0?delta.x:delta.y),moveSpeed*Time.fixedDeltaTime);
            var filter=new ContactFilter2D();filter.SetLayerMask(obstacleMask);filter.useTriggers=false;
            int count=shape.Cast(direction,filter,hits,distance+.025f);
            for(int i=0;i<count;i++)
            {
                var collider=hits[i].collider;if(NpcGridPath.IsNpc(collider))continue;
                State=NpcMotionState.Blocked;
                // Player waits keep the same route; obstacle events are the only retry trigger.
                return;
            }
            Facing=Direction(direction);State=NpcMotionState.Walking;body.MovePosition(body.position+direction*distance);
        }
        void Update()
        {
            if(IsSuspended)return;
            if(Facing!=previousFacing || State!=previousState){animationTime=0;previousFacing=Facing;previousState=State;}
            animationTime+=Time.deltaTime;
            var frames=Facing==0?down:Facing==1?right:Facing==2?up:left;
            visual.sprite=frames[State==NpcMotionState.Walking ? (int)(animationTime*framesPerSecond)%frames.Length : 0];
        }
    }
}
