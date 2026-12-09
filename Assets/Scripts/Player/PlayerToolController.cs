using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace FarmLab
{
    [RequireComponent(typeof(PlayerMovement2D), typeof(Animator), typeof(PlayerInventory))]
    public sealed class PlayerToolController : MonoBehaviour
    {
        public InventoryUI inventoryUI;
        public FishingController fishing;
        public Grid grid;
        public LineRenderer cellMarker;
        public float reach = 1f, hitRadius = .45f;
        public bool IsActing { get; private set; }
        public bool IsSwordSwing {get;private set;}
        public ToolKind ActiveTool { get; private set; }
        public Vector3Int LastGridCell { get; private set; }
        // Step06 subscribes here; no Tilemap is changed by Step03.
        public event Action<ToolKind, Vector3Int> GridToolHit;
        public event Action<ItemDefinition, Vector3Int> GridPrimaryAction;
        PlayerMovement2D movement;
        PlayerInventory inventory;
        Animator animator;
        Vector2 actionDirection;
        bool hitDelivered;
        float markerUntil;
        readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        static readonly string[] Directions = { "Down", "Right", "Up", "Left" };

        void Awake()
        {
            movement = GetComponent<PlayerMovement2D>();
            inventory = GetComponent<PlayerInventory>();
            animator = GetComponent<Animator>();
        }
        void Update()
        {
            if (cellMarker.enabled && Time.time >= markerUntil) cellMarker.enabled = false;
            var mouse = Mouse.current;
            if(inventoryUI.placement!=null&&inventoryUI.placement.IsBuilding)return;
            if (IsActing || inventoryUI.IsWorldInputBlocked || mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            // Raycast the current press position; EventSystem's previous-frame hover may be stale.
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() }, uiHits);
            if (uiHits.Count != 0) return;
            var item = inventory.GetSlot(inventory.SelectedHotbar).Item;
            if (item != null && item.toolKind == ToolKind.FishingRod) { fishing.TryCast(); return; }
            if(item!=null&&item.id=="sword"){if(!GetComponent<PlayerCombat>().CanSwing())return;IsSwordSwing=true;ActiveTool=ToolKind.Hoe;}
            else if (item == null || item.toolKind == ToolKind.None)
            {
                GridPrimaryAction?.Invoke(item, ForwardCell(movement.FacingVector));
                return;
            }
            if(!IsSwordSwing)ActiveTool = item.toolKind;
            actionDirection = movement.FacingVector;
            hitDelivered = false;
            IsActing = true;
            movement.SetActionLocked(true);
            animator.SetBool("ToolActive", true);
            animator.Play(ActiveTool + "_" + Directions[movement.Facing], 0, 0);
        }

        // One contact event per action; the clip owns contact and finish times.
        public void OnToolAnimationHit()
        {
            if (!IsActing || hitDelivered) return;
            hitDelivered = true;
            if(IsSwordSwing){GetComponent<PlayerCombat>().Hit();return;}
            Vector2 point = (Vector2)transform.position + actionDirection * reach;
            if (ActiveTool == ToolKind.Hoe || ActiveTool == ToolKind.WateringCan)
            {
                LastGridCell = ForwardCell(actionDirection);
                Vector3 corner = grid.CellToWorld(LastGridCell);
                cellMarker.SetPositions(new[] { corner, corner+Vector3.right, corner+Vector3.right+Vector3.up, corner+Vector3.up });
                cellMarker.startColor = cellMarker.endColor = ActiveTool == ToolKind.Hoe ? new Color(1,.72f,.3f) : new Color(.3f,.85f,1);
                cellMarker.enabled = true; markerUntil = Time.time + .35f;
                GridToolHit?.Invoke(ActiveTool, LastGridCell);
                return;
            }
            var visited = new HashSet<IToolTarget>();
            foreach (var collider in Physics2D.OverlapCircleAll(point, hitRadius))
            {
                var target = collider.GetComponent<IToolTarget>();
                if (target != null && visited.Add(target) && target.Accepts(ActiveTool)) target.OnToolHit(ActiveTool);
            }
        }
        Vector3Int ForwardCell(Vector2 direction) => grid.WorldToCell((Vector2)transform.position + direction * reach);
        public void OnToolAnimationEnd()
        {
            if (!IsActing) return;
            IsActing = false; IsSwordSwing=false; ActiveTool = ToolKind.None;
            animator.SetBool("ToolActive", false);
            movement.SetActionLocked(false);
            animator.Play("Idle_" + Directions[movement.Facing], 0, 0);
        }
        void OnDisable()
        {
            if (IsActing) OnToolAnimationEnd();
        }
    }
}
