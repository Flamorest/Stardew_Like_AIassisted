using UnityEngine;
namespace FarmLab
{
    public sealed class InteriorRoom : MonoBehaviour
    {
        public MineLevel mine;
        public Transform entry;
        public Rect cameraBounds;
        public InteriorDoor exit;
        public InteriorAction[] actions;
        // Named by the four existing NpcProfile IDs; no residents are cloned here.
        public Transform[] npcAnchors;
        public void Bind(InteriorTransition transition)
        {
            exit.transition=transition;
            if(mine!=null)mine.Bind(transition);
            foreach(var action in actions) action.transition=transition;
            foreach(var station in GetComponentsInChildren<AnimalStation>())station.owner=transition.husbandry;
        }
    }
}
