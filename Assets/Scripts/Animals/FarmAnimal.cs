using System.Collections.Generic;
using UnityEngine;
namespace FarmLab
{
    public enum AnimalState {Idle,Wander,Eat,Rest}
    [RequireComponent(typeof(Rigidbody2D),typeof(BoxCollider2D),typeof(SpriteRenderer))]
    public sealed class FarmAnimal:MonoBehaviour,IInteractable
    {
        public AnimalHusbandry owner;
        public AnimalDefinition definition;
        public AnimalSave data;
        public AnimalState State{get;private set;}
        public int Facing{get;private set;}
        Rigidbody2D body;BoxCollider2D shape;SpriteRenderer visual;
        List<Vector3Int> route=new List<Vector3Int>();int next,version;Vector3Int destination;
        float timer,animationTime;bool eating;
        readonly RaycastHit2D[] hits=new RaycastHit2D[8];
        public Vector2 Position=>body.position;
        void Awake(){body=GetComponent<Rigidbody2D>();shape=GetComponent<BoxCollider2D>();visual=GetComponent<SpriteRenderer>();}
        public void RefreshBody()
        {shape.size=definition.IsAdult(data.ageDays)?definition.adultBody:definition.youngBody;shape.offset=new Vector2(0,shape.size.y*.5f);}
        public void SetPosition(Vector2 p){body.position=p;transform.position=p;data.position=p;body.linearVelocity=Vector2.zero;route.Clear();next=0;timer=0;}
        public void RefreshVisibility()
        {bool visible=owner.Visible(data.roomId);visual.enabled=shape.enabled=visible;route.Clear();timer=0;}
        public void Eating(){eating=true;timer=0;route.Clear();}
        public bool WalkTo(Vector3Int goal)
        {destination=goal;route=owner.Route(this,goal);next=0;timer=1;State=route.Count>1?AnimalState.Wander:AnimalState.Idle;return route.Count>0;}
        public void Interact(InteractionUI ui)=>owner.Interact(this,ui);
        void FixedUpdate()
        {
            if(owner.game.IsRestoring||!owner.Visible(data.roomId))return;
            // A rapid next-day transition must not retain yesterday's unfinished meal.
            if(eating&&!data.fedToday){eating=false;route.Clear();next=0;timer=0;}
            if(version!=owner.NavigationVersion)
            {version=owner.NavigationVersion;for(int i=next;i<route.Count;i++)if(!owner.CanWalk(this,route[i])){route=owner.Route(this,destination);next=0;timer=1;break;}}
            bool resting=owner.Resting;timer-=Time.fixedDeltaTime;
            if(next<route.Count)
            {
                var target=(Vector2)owner.game.farm.grid.GetCellCenterWorld(route[next]);var delta=target-body.position;
                if(delta.magnitude<.01f){next++;return;}
                var direction=Mathf.Abs(delta.x)>.005f?new Vector2(Mathf.Sign(delta.x),0):new Vector2(0,Mathf.Sign(delta.y));
                float distance=Mathf.Min(Mathf.Abs(direction.x!=0?delta.x:delta.y),definition.speed*Time.fixedDeltaTime);
                var filter=new ContactFilter2D();filter.SetLayerMask(1);filter.useTriggers=false;int count=shape.Cast(direction,filter,hits,distance+.02f);
                for(int i=0;i<count;i++)if(hits[i].collider.GetComponent<NpcInteractable>()==null){timer=.5f;State=AnimalState.Idle;return;}
                if(!owner.CanStand(this,body.position+direction*distance)){route.Clear();next=0;timer=1;State=AnimalState.Idle;return;}
                Facing=NpcScheduleMover.Direction(direction);State=eating?AnimalState.Eat:AnimalState.Wander;body.MovePosition(body.position+direction*distance);return;
            }
            if(timer>0)return;
            if(eating)
            {
                var goal=owner.FeedingGoal(this);
                if(Vector2.Distance(body.position,owner.game.farm.grid.GetCellCenterWorld(goal))>.1f)
                {destination=goal;route=owner.Route(this,goal);next=0;if(route.Count>0){State=AnimalState.Eat;return;}}
                eating=false;State=AnimalState.Eat;timer=1.2f;return;
            }
            if(resting){State=AnimalState.Rest;timer=1;return;}
            if(State!=AnimalState.Idle){State=AnimalState.Idle;timer=Random.Range(1.2f,2.5f);return;}
            var area=owner.Building(data.buildingId).Area(data.roomId);var candidate=new Vector3Int(Random.Range(area.xMin,area.xMax),Random.Range(area.yMin,area.yMax));
            WalkTo(candidate);
        }
        void Update()
        {
            if(owner==null||data==null)return;animationTime+=Time.deltaTime;var frames=definition.Frames(data);bool mirror=frames.Length==12&&Facing==3;int direction=mirror?1:Facing;
            int phase=State==AnimalState.Wander||State==AnimalState.Eat&&next<route.Count?(int)(animationTime*5)%4:0;
            visual.sprite=frames[direction*4+phase];visual.flipX=mirror;data.position=body.position;
        }
    }
}
