using UnityEngine;
namespace FarmLab
{
    public enum QuestObjectiveKind { DeliverItems, VisitArea }
    [System.Serializable]
    public struct QuestMaterial { public ItemDefinition item; [Min(1)] public int count; }
    [CreateAssetMenu(menuName="Farm Lab/Quest")]
    public sealed class QuestDefinition : ScriptableObject
    {
        public string id, displayName, giverNpcId;
        [TextArea] public string description, acceptText, completionText;
        public QuestObjectiveKind objectiveKind;
        public QuestMaterial[] requiredItems;
        public string areaId;
        [Min(0)] public int rewardCoins, rewardFriendship;
        public string ConfigurationError()
        {
            if(string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(giverNpcId) || string.IsNullOrWhiteSpace(displayName) || rewardCoins<0 || rewardFriendship<0)
                return "Quest: assign stable ID, giver ID, title and nonnegative rewards.";
            if(objectiveKind==QuestObjectiveKind.VisitArea)
                return string.IsNullOrWhiteSpace(areaId) ? "Quest: assign an exploration area ID." : null;
            if(requiredItems==null || requiredItems.Length==0)return "Quest: delivery requires materials.";
            for(int i=0;i<requiredItems.Length;i++)
            {
                if(requiredItems[i].item==null || requiredItems[i].count<1)return "Quest: assign positive material quantities.";
                for(int j=0;j<i;j++)if(requiredItems[j].item==requiredItems[i].item)return "Quest: merge duplicate material rows.";
            }
            return null;
        }
    }
}
