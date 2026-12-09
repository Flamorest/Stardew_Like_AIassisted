using UnityEngine;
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
