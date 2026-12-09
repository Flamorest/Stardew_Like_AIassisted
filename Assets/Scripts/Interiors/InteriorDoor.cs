using UnityEngine;
namespace FarmLab
{
    public sealed class InteriorDoor : MonoBehaviour, IInteractable
    {
        public InteriorTransition transition;
        public string doorId;
        public string scenePath;
        public bool isExit;
        public void Interact(InteractionUI ui) => transition.UseDoor(this);
    }
}
