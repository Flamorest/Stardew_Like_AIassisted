using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class InventorySlotUI : MonoBehaviour, IPointerClickHandler
    {
        public Image background, icon, highlight;
        public Text countLabel, indexLabel;
        public InventoryUI owner;
        public int index;
        public bool isHotbar;
        public bool isChest;

        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left && data.button != PointerEventData.InputButton.Right) return;
            bool right = data.button == PointerEventData.InputButton.Right;
            if (owner.storageUI != null && owner.storageUI.IsOpen)
            {
                var keys = Keyboard.current;
                bool quick = !right && keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
                owner.storageUI.ClickSlot(isChest, index, right, quick);
            }
            else owner.ClickSlot(index, right);
        }

        public void Refresh(InventorySlot slot, bool source, bool split, bool selected)
        {
            icon.sprite = slot.Item == null ? null : slot.Item.icon;
            icon.enabled = !slot.IsEmpty && icon.sprite != null;
            countLabel.text = slot.Count > 1 ? slot.Count.ToString() : "";
            highlight.enabled = source || selected;
            highlight.color = source ? split ? new Color(1,.48f,.26f) : new Color(.55f,.92f,.8f) : new Color(1,.82f,.35f);
            background.color = slot.IsEmpty ? new Color(.15f,.22f,.22f) : new Color(.23f,.31f,.29f);
        }
    }
}
