using System;
using System.Text;
using UnityEngine;
namespace FarmLab
{
    public enum QuestState { NotStarted, Active, Completed }
    public sealed class QuestJournal : MonoBehaviour
    {
        public QuestDefinition[] definitions;
        public PlayerInventory inventory;
        public PlayerWallet wallet;
        public NpcInteractable[] givers;
        QuestState[] states;
        bool[] visited;
        bool committing;
        public event Action Changed;
        public event Action Completed;
        public bool IsRestoring { get; set; }
        public System.Collections.Generic.List<QuestSave> CaptureState()
        {
            var result=new System.Collections.Generic.List<QuestSave>();
            for(int i=0;i<definitions.Length;i++)result.Add(new QuestSave {id=definitions[i].id,state=states[i],visited=visited[i]});return result;
        }
        public void RestoreState(System.Collections.Generic.List<QuestSave> data)
        { foreach(var q in data){int i=Index(q.id);states[i]=q.state;visited[i]=q.visited;} }
        public void NotifyRestored() => Changed?.Invoke();
        void Awake()
        {
            string error=ConfigurationError();if(error!=null)throw new InvalidOperationException(error);
            states=new QuestState[definitions.Length];visited=new bool[definitions.Length];
        }
        public string ConfigurationError()
        {
            if(inventory==null || wallet==null || definitions==null || definitions.Length!=4 || givers==null || givers.Length!=4)
                return "QuestJournal: assign original inventory/wallet and four definitions/original givers.";
            for(int i=0;i<definitions.Length;i++)
            {
                if(definitions[i]==null)return "QuestJournal: missing definition.";
                string error=definitions[i].ConfigurationError();if(error!=null)return error;
                if(Giver(definitions[i])==null)return "QuestJournal: no original giver for "+definitions[i].giverNpcId;
                for(int j=0;j<i;j++)if(definitions[i].id==definitions[j].id || definitions[i].giverNpcId==definitions[j].giverNpcId)return "QuestJournal: quest/giver IDs must be unique.";
            }
            return null;
        }
        int Index(string id)
        {for(int i=0;i<definitions.Length;i++)if(definitions[i].id==id)return i;throw new ArgumentException("Unknown quest ID: "+id);}
        public QuestState GetState(string id)=>states[Index(id)];
        public bool HasVisited(string id)=>visited[Index(id)];
        public NpcInteractable Giver(QuestDefinition quest)
        {foreach(var npc in givers)if(npc!=null && npc.profile!=null && npc.profile.id==quest.giverNpcId)return npc;return null;}
        public QuestDefinition ForNpc(NpcInteractable npc)
        {foreach(var quest in definitions)if(Giver(quest)==npc)return quest;return null;}
        public bool CanAccept(string id,NpcInteractable npc,out string reason)
        {
            int i=Index(id);
            if(committing || npc==null || Giver(definitions[i])!=npc){reason="Return to the quest giver";return false;}
            if(states[i]!=QuestState.NotStarted){reason="Quest already accepted";return false;}
            reason="Ready to accept";return true;
        }
        public bool TryAccept(string id,NpcInteractable npc,out string feedback)
        {
            if(!CanAccept(id,npc,out feedback))return false;
            int i=Index(id);states[i]=QuestState.Active;visited[i]=false;feedback=definitions[i].acceptText;Changed?.Invoke();return true;
        }
        public void VisitArea(string areaId)
        {
            if(committing || IsRestoring)return;
            bool changed=false;
            for(int i=0;i<definitions.Length;i++)
                if(states[i]==QuestState.Active && definitions[i].objectiveKind==QuestObjectiveKind.VisitArea && definitions[i].areaId==areaId && !visited[i])
                {visited[i]=true;changed=true;}
            if(changed)Changed?.Invoke();
        }
        bool Prepare(string id,NpcInteractable npc,out InventorySlots trial,out string reason)
        {
            trial=null;int i=Index(id);var quest=definitions[i];
            if(committing || npc==null || Giver(quest)!=npc){reason="Return to the quest giver";return false;}
            if(quest.rewardCoins<0 || quest.rewardFriendship<0){reason="Quest reward configuration is invalid";return false;}
            if(states[i]!=QuestState.Active){reason=states[i]==QuestState.Completed?"Already completed":"Accept this quest first";return false;}
            if(quest.objectiveKind==QuestObjectiveKind.VisitArea)
            {if(!visited[i]){reason="Explore the farm forest first";return false;}}
            else
            {
                trial=inventory.Slots.Clone();
                foreach(var cost in quest.requiredItems)if(!trial.TryRemoveItem(cost.item,cost.count)){reason="More materials needed in your bag";return false;}
            }
            if((long)wallet.Coins+quest.rewardCoins>int.MaxValue){reason="Not enough room in wallet";return false;}
            reason="Ready to turn in";return true;
        }
        public bool CanTurnIn(string id,NpcInteractable npc,out string reason)=>Prepare(id,npc,out _,out reason);
        public bool TryTurnIn(string id,NpcInteractable npc,out string feedback)
        {
            if(!Prepare(id,npc,out var trial,out feedback))return false;
            int i=Index(id);var quest=definitions[i];committing=true;
            // All failure checks are finished. Slots are copied silently before this paired commit.
            void Rewards()
            {
                states[i]=QuestState.Completed;
                npc.ChangeFriendship(quest.rewardFriendship,()=>wallet.TryChangeCoins(quest.rewardCoins));
            }
            if(trial==null)Rewards();else inventory.Slots.CopyFrom(trial,Rewards);
            committing=false;feedback=quest.completionText;Changed?.Invoke();Completed?.Invoke();return true;
        }
        public string Progress(string id)
        {
            int i=Index(id);var quest=definitions[i];
            if(states[i]==QuestState.Completed)return "Completed";
            if(quest.objectiveKind==QuestObjectiveKind.VisitArea)return visited[i]?"Forest visited - return to giver":quest.description;
            var text=new StringBuilder();
            foreach(var cost in quest.requiredItems)
            {
                long count=0;for(int slot=0;slot<PlayerInventory.Capacity;slot++){var s=inventory.GetSlot(slot);if(s.Item==cost.item)count+=s.Count;}
                if(text.Length>0)text.Append(", ");text.Append(cost.item.displayName).Append(' ').Append(count).Append('/').Append(cost.count);
            }
            return text.ToString();
        }
        public string Status(string id)
        {
            var state=GetState(id);if(state==QuestState.NotStarted)return "Not accepted";if(state==QuestState.Completed)return "Completed";
            var quest=definitions[Index(id)];return CanTurnIn(id,Giver(quest),out _)?"Ready":"Active";
        }
    }
}
