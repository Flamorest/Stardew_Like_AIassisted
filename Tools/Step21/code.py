from pathlib import Path
r=Path.cwd()
def put(p,s):
 p=r/p;p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8')
put('Assets/Scripts/Processing/ProcessingRecipe.cs','''using UnityEngine;
namespace FarmLab
{
    [CreateAssetMenu(menuName="Farm Lab/Processing Recipe")]
    public sealed class ProcessingRecipe:ScriptableObject
    {
        public string recipeId,machineType;
        public ItemDefinition input,output;
        [Min(1)] public int inputCount=1,outputCount=1,durationGameMinutes=120;
        public static long AbsoluteMinute(int year,Season season,int day,int minute,int daysPerSeason)
            =>(((long)year-1)*4*daysPerSeason+(int)season*daysPerSeason+day-1)*1440+minute;
    }
}
''')
put('Assets/Scripts/Processing/ProcessingMachine.cs','''using System;
using UnityEngine;
namespace FarmLab
{
    public enum ProcessingState { Idle,Processing,Ready }
    public sealed class ProcessingMachine:MonoBehaviour,IInteractable
    {
        public string machineType;
        public ProcessingRecipe[] recipes;
        public SpriteRenderer readyIcon;
        public SaveSystem Game {get;private set;}
        public ProcessingUI UI {get;private set;}
        public ProcessingRecipe Recipe {get;private set;}
        public long StartMinute {get;private set;}
        public long Now=>ProcessingRecipe.AbsoluteMinute(Game.clock.Year,Game.clock.Season,Game.clock.Day,Game.clock.MinuteOfDay,Game.clock.daysPerSeason);
        public ProcessingState State=>Recipe==null?ProcessingState.Idle:Now-StartMinute>=Recipe.durationGameMinutes?ProcessingState.Ready:ProcessingState.Processing;
        public long Remaining=>Recipe==null?0:Math.Max(0,Recipe.durationGameMinutes-(Now-StartMinute));
        public float Progress=>Recipe==null?0:Mathf.Clamp01((float)(Now-StartMinute)/Recipe.durationGameMinutes);
        public void Bind(SaveSystem game){Game=game;UI=game.inventoryUI.processing;}
        void OnEnable(){if(Game!=null){Game.clock.TimeChanged+=RefreshState;RefreshState();}}
        void OnDisable(){if(Game!=null)Game.clock.TimeChanged-=RefreshState;if(UI!=null&&UI.Current==this)UI.Close();}
        public void Interact(InteractionUI ui)=>UI.Open(this);
        public bool TryStart(ProcessingRecipe recipe)
        {
            if(Game.IsBusy||State!=ProcessingState.Idle||Array.IndexOf(recipes,recipe)<0)return false;
            var trial=Game.inventory.Slots.Clone();if(!trial.TryRemoveItem(recipe.input,recipe.inputCount))return false;
            Game.inventory.Slots.CopyFrom(trial,()=>{Recipe=recipe;StartMinute=Now;});Game.inventory.NotifyPickup();RefreshState();return true;
        }
        public bool TryCollect()
        {
            if(Game.IsBusy||State!=ProcessingState.Ready)return false;
            var trial=Game.inventory.Slots.Clone();if(trial.AddItem(Recipe.output,Recipe.outputCount)!=0)return false;
            Game.inventory.Slots.CopyFrom(trial,()=>{Recipe=null;StartMinute=0;});Game.inventory.NotifyPickup();RefreshState();return true;
        }
        public void RefreshState()
        {
            readyIcon.enabled=State==ProcessingState.Ready;if(Recipe!=null)readyIcon.sprite=Recipe.output.icon;
            if(UI!=null&&UI.Current==this)UI.Refresh();
        }
        public void Capture(PlacedRecord record){record.processingRecipe=Recipe==null?"":Recipe.recipeId;record.processingStart=StartMinute;}
        public void Restore(PlacedRecord record){Recipe=Array.Find(recipes,r=>r.recipeId==record.processingRecipe);StartMinute=Recipe==null?0:record.processingStart;RefreshState();}
        public string Validate(PlacedRecord record,long now)
        {
            if(string.IsNullOrEmpty(record.processingRecipe))return record.processingStart==0?null:"Idle machine has timestamp";
            var recipe=Array.Find(recipes,r=>r.recipeId==record.processingRecipe);
            return recipe==null||record.processingStart<0||record.processingStart>now?"Invalid processing recipe/time":null;
        }
    }
}
''')
put('Assets/Scripts/Processing/ProcessingUI.cs','''using UnityEngine;
using UnityEngine.UI;
namespace FarmLab
{
    public sealed class ProcessingUI:MonoBehaviour
    {
        public SaveSystem game;
        public GameObject panel;
        public Text title,details;
        public Button[] rows;
        public Text[] labels;
        public Button start,collect,close;
        public Image output,progress;
        public ProcessingMachine Current {get;private set;}
        int selected;
        public bool IsOpen=>panel.activeSelf;
        void Start()
        {
            for(int i=0;i<rows.Length;i++){int index=i;rows[i].onClick.AddListener(()=>{selected=index;Refresh();});}
            start.onClick.AddListener(()=>{if(Current!=null&&!Current.TryStart(Current.recipes[selected]))game.interiors.prompt.Show("Processing","Not enough ingredients or machine busy");Refresh();});
            collect.onClick.AddListener(()=>{if(Current!=null&&!Current.TryCollect())game.interiors.prompt.Show("Processing","Bag full; product kept");Refresh();});close.onClick.AddListener(Close);
        }
        void OnEnable(){game.clock.TimeChanged+=Refresh;game.inventory.OnChanged+=Refresh;}
        void OnDisable(){game.clock.TimeChanged-=Refresh;game.inventory.OnChanged-=Refresh;}
        public void Open(ProcessingMachine machine){game.inventoryUI.SetOpen(false);Current=machine;selected=0;panel.SetActive(true);Refresh();}
        public void Close(){panel.SetActive(false);Current=null;}
        void Update(){if(IsOpen&&(Current==null||game.IsBusy||game.interiors.IsTransitioning||game.dayTransition.IsTransitioning||game.interiors.CurrentRoom!=null||Vector2.Distance(Current.transform.position,game.inventory.transform.position)>3.5f))Close();}
        public void Refresh()
        {
            if(!IsOpen||Current==null)return;var state=Current.State;bool idle=state==ProcessingState.Idle;
            title.text=Current.GetComponent<PlacedObject>().definition.item.displayName+" | "+state;
            for(int i=0;i<rows.Length;i++){rows[i].gameObject.SetActive(idle&&i<Current.recipes.Length);if(i>=Current.recipes.Length)continue;var r=Current.recipes[i];int count=0;for(int n=0;n<24;n++){var s=game.inventory.GetSlot(n);if(s.Item==r.input)count+=s.Count;}labels[i].text=(selected==i?"> ":"")+r.input.displayName+" x"+r.inputCount+" [bag "+count+"]";}
            var recipe=idle?Current.recipes[selected]:Current.Recipe;output.sprite=recipe.output.icon;output.preserveAspect=true;
            details.text=recipe.output.displayName+" x"+recipe.outputCount+" | "+(idle?recipe.durationGameMinutes+" game min":state==ProcessingState.Ready?"Ready to collect":Mathf.RoundToInt(Current.Progress*100)+"% | "+Current.Remaining+" game min left");
            progress.fillAmount=Current.Progress;start.gameObject.SetActive(idle);start.interactable=idle&&game.inventory.Slots.Clone().TryRemoveItem(recipe.input,recipe.inputCount);collect.gameObject.SetActive(state==ProcessingState.Ready);
        }
    }
}
''')
p=r/'Assets/Scripts/Inventory/InventoryUI.cs';s=p.read_text();s=s.replace('public AnimalHusbandry husbandry;','public AnimalHusbandry husbandry;\n        public ProcessingUI processing;');s=s.replace('IsOpen || IsDialogueOpen','(processing!=null&&processing.IsOpen) || IsOpen || IsDialogueOpen');s=s.replace('if (husbandry!=null&&husbandry.IsOpen)','if(processing!=null&&processing.IsOpen)\n            {if(keys.iKey.wasPressedThisFrame||keys.tabKey.wasPressedThisFrame||keys.escapeKey.wasPressedThisFrame)processing.Close();}\n            else if (husbandry!=null&&husbandry.IsOpen)');s=s.replace('if(husbandry!=null)husbandry.Close();','if(processing!=null)processing.Close();\n            if(husbandry!=null)husbandry.Close();');p.write_text(s)
p=r/'Assets/Scripts/Placement/PlacedObject.cs';s=p.read_text().replace('if(definition.storage){','if(TryGetComponent<ProcessingMachine>(out var machine))machine.Bind(owner.game);\n            if(definition.storage){',1).replace('return record;','if(TryGetComponent<ProcessingMachine>(out var machine))machine.Capture(record);\n            return record;');p.write_text(s)
p=r/'Assets/Scripts/Save/SaveData.cs';s=p.read_text().replace('public List<SlotSave> chestItems;','public List<SlotSave> chestItems;\n        public string processingRecipe;\n        public long processingStart;');p.write_text(s)
p=r/'Assets/Scripts/Placement/PlacementController.cs';s=p.read_text().replace('existing.ChestEmpty&&existing.definition.removable','existing.ChestEmpty&&(!existing.TryGetComponent<ProcessingMachine>(out var previewMachine)||previewMachine.State==ProcessingState.Idle)&&existing.definition.removable');s=s.replace('var item=instance.definition.item;Erase(instance);','if(instance.TryGetComponent<ProcessingMachine>(out var machine)&&machine.State!=ProcessingState.Idle){LastMessage="Collect product before removal";help.text=LastMessage;return false;}\n            var item=instance.definition.item;Erase(instance);');s=s.replace('if(p.definition.storage)p.Chest','if(p.TryGetComponent<ProcessingMachine>(out var machine))machine.Restore(r);if(p.definition.storage)p.Chest');s=s.replace('ValidateRecords(List<PlacedRecord> records)','ValidateRecords(List<PlacedRecord> records,long gameMinute=long.MaxValue)');s=s.replace('if(def.storage&&!game.SlotsValid', 'var machine=def.prefab==null?null:def.prefab.GetComponent<ProcessingMachine>();\n                if(machine!=null){var error=machine.Validate(r,gameMinute);if(error!=null)return error;}else if(!string.IsNullOrEmpty(r.processingRecipe)||r.processingStart!=0)return "Processing data on non machine";\n                if(def.storage&&!game.SlotsValid');p.write_text(s)
p=r/'Assets/Scripts/Save/SaveSystem.cs';s=p.read_text().replace('placement.ValidateRecords(d.placedRecords)','placement.ValidateRecords(d.placedRecords,ProcessingRecipe.AbsoluteMinute(t.year,t.season,t.day,t.minute,clock.daysPerSeason))');p.write_text(s)
p=r/'Assets/Scripts/Interaction/PlayerInteraction.cs';s=p.read_text().replace('if (target is StorageChest)','if (target is ProcessingMachine) return "E  PROCESS";\n            if (target is StorageChest)');p.write_text(s)
