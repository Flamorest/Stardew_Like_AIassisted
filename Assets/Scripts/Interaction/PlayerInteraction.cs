using UnityEngine;
using UnityEngine.InputSystem;

namespace FarmLab
{
    [RequireComponent(typeof(PlayerMovement2D))]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        public InteractionUI ui;
        public InventoryUI inventoryUI;
        public float reach = 1f, radius = .55f;
        PlayerMovement2D movement;
        readonly Collider2D[] nearby = new Collider2D[16];
        readonly ContactFilter2D filter = new ContactFilter2D().NoFilter();
        float nextHint;
        IInteractable FindTarget()
        {
            Vector2 point = (Vector2)transform.position + movement.FacingVector * reach;
            IInteractable nearest = null;
            float distance = float.PositiveInfinity;
            int count = Physics2D.OverlapCircle(point, radius, filter, nearby);
            for (int i = 0; i < count; i++)
            {
                var collider = nearby[i];
                var target = collider.GetComponent<IInteractable>();
                float candidate = ((Vector2)collider.transform.position-point).sqrMagnitude;
                if (target != null && candidate < distance) { nearest = target; distance = candidate; }
            }
            return nearest;
        }
        static string Hint(IInteractable target)
        {
            if (target is MinePortal) return "E  NEXT FLOOR / COMPLETE";
            if (target is InteriorDoor) return "E  DOOR";
            if (target is ProcessingMachine) return "E  PROCESS";
            if (target is StorageChest) return "E  CHEST";
            if (target is CraftingStation) return "E  WORKBENCH";
            if (target is ShopStation) return "E  SHOP";
            if (target is NpcInteractable) return "E  TALK";
            if (target is FarmAnimal) return "E  CARE / COLLECT";
            if (target is AnimalStation point) return point.market?"E  ANIMALS":"E  FEEDER";
            if (target is SleepInteractable) return "E  BED";
            if (target is InteriorAction action) return action.kind == InteriorActionKind.Sleep ? "E  BED" : "E  SHOP";
            return "";
        }
        void Awake() => movement = GetComponent<PlayerMovement2D>();
        void Update()
        {
            if (movement.ActionLocked || (inventoryUI != null && inventoryUI.IsWorldInputBlocked)) { ui.SetHint(""); return; }
            bool pressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            if (!pressed && Time.unscaledTime < nextHint) return;
            nextHint = Time.unscaledTime + .12f;
            var target = FindTarget();
            ui.SetHint(Hint(target));
            if (pressed) target?.Interact(ui);
        }
        void OnDisable() { if (ui != null) ui.SetHint(""); }
    }
}
