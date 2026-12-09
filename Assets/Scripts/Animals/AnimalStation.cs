using UnityEngine;
namespace FarmLab
{
    public sealed class AnimalStation:MonoBehaviour,IInteractable
    {
        public AnimalHusbandry owner;
        public string buildingId;
        public bool market;
        public void Interact(InteractionUI ui)=>owner.Open(this);
    }
}
