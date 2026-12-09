using UnityEngine;
namespace FarmLab
{
    public sealed class QuestAreaTrigger : MonoBehaviour
    {
        public QuestJournal journal;
        public string areaId="farm_forest";
        void OnTriggerEnter2D(Collider2D other)
        {if(other.GetComponent<PlayerInventory>()==journal.inventory)journal.VisitArea(areaId);}
    }
}
