using System;
using UnityEngine;

namespace FarmLab
{
    public interface IInteractable { void Interact(InteractionUI ui); }

    public sealed class NpcInteractable : MonoBehaviour, IInteractable
    {
        public string speaker;
        [TextArea] public string line;
        public NpcProfile profile;
        public PlayerInventory inventory;
        public GameTime clock;
        public NpcDialogueUI dialogueUI;
        [Range(0,100)] public int initialFriendship;
        [SerializeField] int friendship;
        [SerializeField] bool giftedToday;
        (int year, Season season, int day) giftDate;
        public int Friendship => friendship;
        public bool GiftedToday => giftedToday;
        public event Action FriendshipChanged;
        public event Action GiftGiven;
        public void CaptureRelationship(NpcSave data)
        { data.friendship=friendship;data.giftedToday=giftedToday;data.giftYear=giftDate.year;data.giftSeason=giftDate.season;data.giftDay=giftDate.day; }
        public void RestoreRelationship(NpcSave data)
        { friendship=data.friendship;giftedToday=data.giftedToday;giftDate=(data.giftYear,data.giftSeason,data.giftDay); }
        public void NotifyRestored() => FriendshipChanged?.Invoke();
        // Paired quest rewards can credit the wallet before either reward event is published.
        public void ChangeFriendship(int delta, Action beforeNotify = null)
        {
            int next = (int)Math.Max(0L, Math.Min(100L, (long)friendship + delta));
            bool changed = next != friendship;
            friendship = next;
            beforeNotify?.Invoke();
            if (changed) FriendshipChanged?.Invoke();
        }
        void Awake()
        {
            // Legacy scenes without a profile keep the original timed prompt.
            if (profile == null) return;
            if (inventory == null || clock == null || dialogueUI == null || profile.ConfigurationError() != null)
                throw new InvalidOperationException(name+": assign valid NPC profile, player inventory, clock and shared dialogue UI.");
            friendship = Mathf.Clamp(initialFriendship,0,100); giftedToday = false;
        }
        void OnEnable()
        {
            if (clock == null) return;
            clock.DayChanged += NewDay;
            if (giftedToday && giftDate != (clock.Year,clock.Season,clock.Day)) NewDay();
        }
        void OnDisable()
        {
            if (clock != null) clock.DayChanged -= NewDay;
            if (dialogueUI != null && dialogueUI.Current == this) dialogueUI.Close();
        }
        void NewDay()
        { if (!giftedToday) return; giftedToday = false; FriendshipChanged?.Invoke(); }
        public void Interact(InteractionUI ui)
        { if (profile == null) ui.Show(speaker,line); else dialogueUI.Open(this); }
        public bool CanGiveGift(out string reason)
        {
            if (giftedToday) { reason = "Already gifted today"; return false; }
            var slot = inventory.GetSlot(inventory.SelectedHotbar);
            if (slot.IsEmpty || slot.Count < 1) { reason = "Select a gift in hotbar 1-8"; return false; }
            if (slot.Item.toolKind != ToolKind.None) { reason = "Tools cannot be gifts"; return false; }
            reason = "Ready to give one item"; return true;
        }
        public bool TryGiveGift(out string feedback)
        {
            if (!CanGiveGift(out feedback)) return false;
            int index = inventory.SelectedHotbar;
            if (!inventory.TryRemoveFromSlot(index,1,out var item)) { feedback = "Gift is no longer available"; return false; }
            int effect = profile.GiftEffect(item);
            friendship = Mathf.Clamp(friendship+effect,0,100); giftedToday = true; giftDate = (clock.Year,clock.Season,clock.Day);
            feedback = effect == 10 ? profile.displayName+" loved it! +10" : effect == -5 ? "Not a favorite. -5" : "It's okay. +3";
            FriendshipChanged?.Invoke(); GiftGiven?.Invoke(); return true;
        }
    }
}
