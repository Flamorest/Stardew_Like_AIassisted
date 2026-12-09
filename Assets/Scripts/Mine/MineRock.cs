using UnityEngine;
namespace FarmLab
{
    public sealed class MineRock:MonoBehaviour,IToolTarget
    {
        public MineLevel level;public int id,kind,hp;
        public bool Accepts(ToolKind tool)=>tool==ToolKind.Pickaxe&&hp>0;
        public void OnToolHit(ToolKind tool){if(!Accepts(tool))return;hp--;level.Record(id,false,hp);if(hp>0)return;GetComponent<Collider2D>().enabled=false;gameObject.SetActive(false);var ids=new[]{"stone","ore","copper_ore","iron_ore","crystal"};level.game.spawner.Spawn(level.game.Item(ids[kind]),1,transform.position);}
    }
}
