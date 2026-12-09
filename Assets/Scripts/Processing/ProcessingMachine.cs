using System;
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
