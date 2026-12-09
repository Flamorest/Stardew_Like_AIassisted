using System.Collections.Generic;
using UnityEngine;
namespace FarmLab
{
    public enum MineEnemyState { Idle,Chase,Warning,Dash,Cooldown,Windup }
    public sealed class MineEnemy:MonoBehaviour
    {
        public MineLevel level;public int id,kind,hp;public Sprite[] frames;public MineEnemyState State {get;private set;}
        float nextPath,timer;Vector2 dash;List<Vector3Int> route=new List<Vector3Int>();int step;SpriteRenderer visual;
        void Awake()=>visual=GetComponent<SpriteRenderer>();
        public void Hit(int damage){if(hp<=0)return;hp=Mathf.Max(0,hp-damage);level.Record(id,true,hp);visual.color=Color.red;if(hp>0)return;gameObject.SetActive(false);level.game.spawner.Spawn(level.game.Item("ore"),1,transform.position);}
        void FixedUpdate()
        {
            var g=level.game;if(g.IsBusy||g.interiors.IsTransitioning||g.dayTransition.IsTransitioning||g.inventoryUI.IsWorldInputBlocked||hp<=0)return;var target=(Vector2)g.inventory.transform.position;var pos=(Vector2)transform.position;float distance=Vector2.Distance(pos,target);timer-=Time.fixedDeltaTime;visual.sprite=frames[(int)(Time.time*6)%frames.Length];visual.color=State==MineEnemyState.Warning||State==MineEnemyState.Windup?Color.yellow:Color.white;visual.flipX=target.x<pos.x;
            if(State==MineEnemyState.Cooldown){if(timer<=0)State=MineEnemyState.Idle;return;}
            if(State==MineEnemyState.Warning){if(timer<=0){State=MineEnemyState.Dash;timer=.45f;}return;}
            if(State==MineEnemyState.Windup){if(timer<=0){if(distance<1.6f)g.inventory.GetComponent<PlayerCombat>().Hurt(level.Config.damage);State=MineEnemyState.Cooldown;timer=1;}return;}
            if(State==MineEnemyState.Dash){Move(pos+dash*4*Time.fixedDeltaTime);if(distance<1)g.inventory.GetComponent<PlayerCombat>().Hurt(level.Config.damage);if(timer<=0){State=MineEnemyState.Cooldown;timer=1.2f;}return;}
            if(distance>7){State=MineEnemyState.Idle;return;}
            if(kind==1&&distance<4){State=MineEnemyState.Warning;timer=.4f;dash=(target-pos).normalized;return;}
            if(distance<1.2f){if(kind==2){State=MineEnemyState.Windup;timer=.5f;}else{g.inventory.GetComponent<PlayerCombat>().Hurt(level.Config.damage);State=MineEnemyState.Cooldown;timer=.8f;}return;}
            State=MineEnemyState.Chase;if(Time.time>=nextPath){nextPath=Time.time+.7f;route=GridPathfinder.Search((Vector3Int)level.Cell(pos),(Vector3Int)level.Cell(target),c=>level.Map.Walk((Vector2Int)c)&&level.Walk(level.World((Vector2Int)c)),out _);step=1;}
            if(step<route.Count){var goal=level.World((Vector2Int)route[step]);Move(Vector2.MoveTowards(pos,goal,level.Config.speed*Time.fixedDeltaTime));if(Vector2.Distance(transform.position,goal)<.08f)step++;}
        }
        void Move(Vector2 point){if(level.Walk(point))GetComponent<Rigidbody2D>().MovePosition(point);}
    }
}
