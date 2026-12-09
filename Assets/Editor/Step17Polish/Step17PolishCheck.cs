using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static FarmLab.Editor.Step17Input;
namespace FarmLab.Editor
{
    public static class Step17PolishCheck
    {
        public static void Run()=>Start("Rapid");
        public static void Strategies()
        {
            var f=game.fishing;var rows=new System.Collections.Generic.List<string>{"fish,strategy,hz,result,seconds"};
            foreach(var fish in f.fishes)for(int policy=0;policy<3;policy++)
            {
                ReelResult previous=ReelResult.Running;float previousSeconds=0;
                foreach(int hz in new[]{30,60,120})
                {
                    f.ui.Begin(fish);ReelResult result=ReelResult.Running;int ticks=0;
                    while(result==ReelResult.Running&&ticks<hz*120)
                    {
                        bool held=policy==0|| (policy==1?(ticks/(hz*.3f))%2<1:(f.ui.Mood==FishMood.Normal||f.ui.Mood==FishMood.Tired)&&f.ui.Tension<.78f);
                        result=f.ui.Step(1f/hz,held);ticks++;
                    }
                    float seconds=ticks/(float)hz;rows.Add(fish.item.id+","+policy+","+hz+","+result+","+seconds.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
                    Check("Strategy "+policy+" /"+hz+"Hz /"+fish.item.id,policy==0?result==ReelResult.Broken:result==ReelResult.Caught);
                    if(hz>30)Check("Rate consistency policy"+policy+" /"+fish.item.id,result==previous&&Mathf.Abs(seconds-previousSeconds)<1.0f);
                    previous=result;previousSeconds=seconds;f.ui.Hide();
                }
            }
            System.IO.File.WriteAllLines("../Logs/Step17Polish/Strategies.csv",rows);
        }
        public static System.Collections.Generic.IEnumerable<int> Rooms()
        {
            if(game.interiors.CurrentRoom!=null){game.interiors.CurrentRoom.exit.Interact(game.interiors.prompt);while(game.interiors.IsTransitioning)yield return 0;}
            foreach(var room in game.rooms)
            {
                var door=System.Linq.Enumerable.First(UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None),d=>!d.isExit&&d.scenePath==room.scenePath);
                door.Interact(game.interiors.prompt);while(game.interiors.IsTransitioning)yield return 0;
                Check("Existing additive room loads /"+room.id,game.interiors.CurrentRoom.gameObject.scene.path==room.scenePath&&!game.fishing.IsActive&&!game.fishing.splash.enabled);
                foreach(var i in Tap(Key.J))yield return i;Check("Original journal works in room /"+room.id,game.inventoryUI.IsQuestOpen);foreach(var i in Tap(Key.J))yield return i;
                game.interiors.CurrentRoom.exit.Interact(game.interiors.prompt);while(game.interiors.IsTransitioning)yield return 0;
                Check("Existing room exit unlocks /"+room.id,game.interiors.CurrentRoom==null&&!game.interiors.player.ActionLocked);
            }
        }
        public static IEnumerator Exercise()
        {
            game.clock.IsPaused=true;game.inventory.AddItem(game.Item("watering_can"),1);game.inventory.SelectHotbar(0);
            var player=game.interiors.player;var centre=new Vector2(42.5f,65.5f);
            for(int d=0;d<4;d++)
            {
                At(centre);player.SetFacing(d);var cell=game.farm.grid.WorldToCell(centre+player.FacingVector);game.farm.Till(cell);
                int hits=0,success=0;System.Action<ToolKind,Vector3Int> hit=(k,c)=>hits++;System.Action<ToolKind> wet=k=>{if(k==ToolKind.WateringCan)success++;};game.tools.GridToolHit+=hit;game.farm.ToolSucceeded+=wet;
                float began=Time.time;foreach(var i in PressWorld())yield return i;foreach(var i in Wait(.07f))yield return i;
                Check("Water no early contact before .28s /"+d,hits==0);
                foreach(var i in PressWorld())yield return i;Keys(Key.W);foreach(var i in Wait(.15f))yield return i;
                Check("Rapid click/move preserves one hit + fixed facing /"+d,hits==1&&game.tools.IsActing&&player.Facing==d&&Vector2.Distance(centre,player.transform.position)<.01f);
                Keys();while(game.tools.IsActing)yield return 0;
                Check("Water ends .75-.9s and wets once /"+d,Time.time-began>=.75f&&Time.time-began<.95f&&hits==1&&success==1&&!player.ActionLocked);
                Keys(Key.D);foreach(var i in Wait(.12f))yield return i;Keys();yield return 0;Check("Movement immediately restored /"+d,Vector2.Distance(centre,player.transform.position)>.1f);
                At(centre);player.SetFacing(d);hits=success=0;foreach(var i in PressWorld())yield return i;foreach(var i in Wait(.85f))yield return i;
                Check("Already wet cell no duplicate success /"+d,hits==1&&success==0&&!game.tools.IsActing);
                game.tools.GridToolHit-=hit;game.farm.ToolSucceeded-=wet;
            }
        }
    }
}
