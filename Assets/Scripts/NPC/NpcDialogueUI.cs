using UnityEngine;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class NpcDialogueUI : MonoBehaviour
    {
        public InventoryUI inventoryUI;
        public InteractionUI promptUI;
        public GameObject panel;
        public Image portrait, giftIcon;
        public Text nameText, bodyText, friendshipText, giftText, feedbackText;
        public Button[] topicButtons;
        public Text[] topicLabels;
        public Button backButton, giftButton, closeButton;
        public float closeDistance = 3.5f;
        public QuestJournal quests;
        public GameObject questPanel;
        public Button questButton;
        public Text questLabel, questProgress;
        public NpcInteractable Current { get; private set; }
        public bool IsOpen => panel.activeSelf;
        public event System.Action<NpcInteractable,bool> ConversationChanged;
        int topic = -1;
        string feedback;
        void Awake()
        {
            if (inventoryUI == null || promptUI == null || panel == null || portrait == null || giftIcon == null || nameText == null || bodyText == null ||
                friendshipText == null || giftText == null || feedbackText == null || topicButtons.Length != 2 || topicLabels.Length != 2 ||
                backButton == null || giftButton == null || closeButton == null || closeDistance <= 0)
                throw new System.InvalidOperationException("NpcDialogueUI: assign original UI, panel, images/texts/two topic rows/buttons and positive distance.");
            for (int i = 0; i < 2; i++) { int index = i; topicButtons[i].onClick.AddListener(() => SelectTopic(index)); }
            backButton.onClick.AddListener(Back); giftButton.onClick.AddListener(GiveGift); closeButton.onClick.AddListener(Close);
            if (quests != null) questButton.onClick.AddListener(UseQuest);
        }
        bool InRange(NpcInteractable npc) => npc != null && npc.isActiveAndEnabled &&
            ((Vector2)(inventoryUI.inventory.transform.position-npc.transform.position)).sqrMagnitude <= closeDistance*closeDistance;
        void Update() { if (IsOpen && !InRange(Current)) Close(); }
        public void Open(NpcInteractable npc)
        {
            if (!InRange(npc)) return;
            Close(); inventoryUI.SetOpen(false); promptUI.panel.SetActive(false);
            Current = npc; topic = -1; feedback = ""; panel.SetActive(true);
            Current.FriendshipChanged += Refresh; Current.clock.TimeChanged += Refresh; inventoryUI.inventory.OnChanged += Refresh;
            if (quests != null) quests.Changed += Refresh;
            Refresh();
            ConversationChanged?.Invoke(Current,true);
        }
        public void Close()
        {
            if (!IsOpen) return;
            Current.FriendshipChanged -= Refresh; Current.clock.TimeChanged -= Refresh; inventoryUI.inventory.OnChanged -= Refresh;
            if (quests != null) quests.Changed -= Refresh;
            var previous=Current;panel.SetActive(false); Current = null; topic = -1; feedback = "";
            ConversationChanged?.Invoke(previous,false);
        }
        void OnDisable() { if (panel != null) Close(); }
        public void SelectTopic(int index)
        { if (!IsOpen || index < 0 || index >= 2) return; topic = index; feedback = ""; Refresh(); }
        public void Back() { if (!IsOpen) return; topic = -1; feedback = ""; Refresh(); }
        void GiveGift()
        {
            if (!IsOpen) return;
            if (!InRange(Current)) { Close(); return; }
            Current.TryGiveGift(out feedback); Refresh();
        }
        void UseQuest()
        {
            if (!IsOpen) return;
            if (!InRange(Current)) { Close(); return; }
            var quest = quests.ForNpc(Current);
            if (quests.GetState(quest.id) == QuestState.NotStarted) quests.TryAccept(quest.id, Current, out feedback);
            else quests.TryTurnIn(quest.id, Current, out feedback);
            Refresh();
        }
        void RefreshQuest()
        {
            var quest = quests.ForNpc(Current); questPanel.SetActive(quest != null);
            if (quest == null) return;
            var state = quests.GetState(quest.id);
            questLabel.text = state == QuestState.NotStarted ? "ACCEPT QUEST" : state == QuestState.Completed ? "COMPLETED" : "TURN IN";
            questButton.interactable = state == QuestState.NotStarted ? quests.CanAccept(quest.id, Current, out _) : quests.CanTurnIn(quest.id, Current, out _);
            questProgress.text = quest.displayName + " [" + quests.Status(quest.id) + "]\n" + quests.Progress(quest.id);
        }
        public void Refresh()
        {
            if (!IsOpen) return;
            var profile = Current.profile;
            nameText.text = profile.displayName; portrait.sprite = profile.portrait; portrait.enabled = profile.portrait != null;
            bodyText.text = topic < 0 ? profile.Greeting(Current.clock.Hour,Current.Friendship) : profile.Reply(topic,Current.Friendship);
            friendshipText.text = "Friendship "+Current.Friendship+"/100   |   "+(Current.GiftedToday ? "Gifted today" : "Gift available today");
            for (int i = 0; i < 2; i++) { topicLabels[i].text = profile.topics[i].title; topicButtons[i].gameObject.SetActive(topic < 0); }
            backButton.gameObject.SetActive(topic >= 0);
            var slot = inventoryUI.inventory.GetSlot(inventoryUI.inventory.SelectedHotbar);
            giftIcon.enabled = !slot.IsEmpty; giftIcon.sprite = slot.Item == null ? null : slot.Item.icon;
            giftText.text = slot.IsEmpty ? "Gift: empty hotbar slot (1-8 to select)" : "Gift: "+slot.Item.displayName+" x"+slot.Count+"  (give 1)";
            giftButton.interactable = Current.CanGiveGift(out string reason); feedbackText.text = string.IsNullOrEmpty(feedback) ? reason : feedback;
            if (quests != null) RefreshQuest();
        }
    }
}
