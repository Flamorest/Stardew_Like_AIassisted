using UnityEngine;

namespace FarmLab
{
    public sealed class SleepInteractable : MonoBehaviour, IInteractable
    {
        public GameTime clock;
        public DayTransitionUI transition;
        public event System.Action Slept;
        public void Interact(InteractionUI ui)
        {
            if (transition.IsTransitioning) return;
            clock.AdvanceToNextDay();
            Slept?.Invoke();
        }
    }
}
