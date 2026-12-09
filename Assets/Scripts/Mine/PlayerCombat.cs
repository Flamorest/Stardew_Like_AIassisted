using UnityEngine;
namespace FarmLab
{
    public sealed class PlayerCombat:MonoBehaviour
    {
        public SaveSystem game;public SpriteRenderer blade;public float immunity=.6f;public int maxHP=100,damage=2;public float cooldown=.5f;float invulnerable,nextSwing;string returnMessage;
        public void MessageOnReturn(string text)=>returnMessage=text;
        public bool CanSwing(){if(Time.time<nextSwing)return false;nextSwing=Time.time+cooldown;return true;}
        public MineLevel Level=>game.interiors.CurrentRoom==null?null:game.interiors.CurrentRoom.mine;
        public void Hit(){if(Level==null)return;var point=(Vector2)transform.position+game.interiors.player.FacingVector;var visited=new System.Collections.Generic.HashSet<MineEnemy>();foreach(var c in Physics2D.OverlapBoxAll(point,new Vector2(1.3f,1.3f),0)){var enemy=c.GetComponent<MineEnemy>();if(enemy!=null&&visited.Add(enemy))enemy.Hit(damage);}}
        public void Hurt(int amount){if(Level==null||game.IsBusy||Time.time<invulnerable||game.mine.hp<=0)return;game.mine.hp=Mathf.Max(0,game.mine.hp-amount);invulnerable=Time.time+immunity;if(game.mine.hp==0)Level.Defeat();}
        void LateUpdate(){if(returnMessage!=null&&Level==null&&!game.interiors.IsTransitioning){game.interiors.prompt.Show("Mine",returnMessage);returnMessage=null;}bool sword=game.tools.IsSwordSwing;blade.enabled=sword;if(sword){blade.transform.position=transform.position+(Vector3)game.interiors.player.FacingVector*.7f+Vector3.up*.6f;blade.transform.rotation=Quaternion.Euler(0,0,-game.interiors.player.Facing*90+Mathf.Sin(Time.time*18)*30);}GetComponent<SpriteRenderer>().color=Level!=null&&Time.time<invulnerable?new Color(1,.4f,.4f):Color.white;}
        void OnGUI(){if(Level==null)return;GUI.Label(new Rect(12,72,320,32),"Mine "+game.mine.floor+"F | HP "+game.mine.hp+"/"+maxHP+" | E stairs/entrance");}
    }
}
