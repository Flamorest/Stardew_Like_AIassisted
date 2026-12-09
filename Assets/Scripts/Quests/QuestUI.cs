using UnityEngine;
using UnityEngine.UI;
namespace FarmLab
{
    public sealed class QuestUI : MonoBehaviour
    {
        public QuestJournal journal;
        public InventoryUI inventoryUI;
        public GameObject panel;
        public Text[] rows;
        public Button closeButton;
        public bool IsOpen=>panel.activeSelf;
        void Awake()=>closeButton.onClick.AddListener(Close);
        void OnEnable(){journal.Changed+=Refresh;journal.inventory.OnChanged+=Refresh;}
        void OnDisable(){journal.Changed-=Refresh;journal.inventory.OnChanged-=Refresh;Close();}
        public void Toggle(){if(IsOpen)Close();else Open();}
        public void Open()
        {
            inventoryUI.SetOpen(false);
            journal.inventory.GetComponent<PlayerToolController>().OnToolAnimationEnd();
            panel.SetActive(true);Refresh();
        }
        public void Close()=>panel.SetActive(false);
        public void Refresh()
        {
            if(!IsOpen)return;
            for(int i=0;i<rows.Length;i++)
            {
                var q=journal.definitions[i];rows[i].text=q.displayName+"  ["+journal.Status(q.id)+"]\n"+journal.Progress(q.id)+"   |   "+q.rewardCoins+" G"+(q.rewardFriendship>0?" / Friendship +"+q.rewardFriendship:"");
            }
        }
    }
}
