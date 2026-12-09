using UnityEngine;
namespace FarmLab
{
    public enum InteriorActionKind { Sleep, Shop }
    // An explicitly wired proxy, with no clock, inventory or trade state of its own.
    public sealed class InteriorAction : MonoBehaviour, IInteractable
    {
        public InteriorActionKind kind;
        [System.NonSerialized] public InteriorTransition transition;
        public void Interact(InteractionUI ui)
        {
            if(transition.IsTransitioning) return;
            if(kind==InteriorActionKind.Sleep) transition.originalSleep.Interact(ui);
            else transition.originalShop.shopUI.Open(transition.originalShop,transform);
        }
    }
}
