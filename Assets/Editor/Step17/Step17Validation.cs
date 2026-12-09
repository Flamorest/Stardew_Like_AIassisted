using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
namespace FarmLab.Editor
{
    public static class Step17Validation
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene(Step17AnimationSetup.ScenePath);var s=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();var f=s.fishing;var audio=UnityEngine.Object.FindFirstObjectByType<GameAudio>();int failed=0;
            void Check(string label,bool ok){File.AppendAllText("Assets/Docs/Step17/VALIDATION.md","- "+(ok?"PASS":"FAIL")+": "+label+"\n");if(!ok)failed++;}
            File.AppendAllText("Assets/Docs/Step17/VALIDATION.md","\n## Fishing native configuration / pure API\n\n");
            Check("Original unique player/4NPC/58resource/2chest/2canvas/1EventSystem",UnityEngine.Object.FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None).Length==1&&s.npcs.Length==4&&s.resources.Length==58&&s.chests.Length==2&&UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==2&&UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1);
            Check("31 legal items preserve original21 and add exactly9fish +rod",s.items.Length==31&&s.items.Select(i=>i.id).Distinct().Count()==31&&s.items.Skip(21).Select(i=>i.id).OrderBy(x=>x).SequenceEqual(Step17Setup.Ids.OrderBy(x=>x)));
            Check("Enum ordinal0-4 unchanged; rod5/max1; fishmax99",(int)ToolKind.WateringCan==4&&(int)ToolKind.FishingRod==5&&s.Item("fishing_rod").maxStack==1&&f.fishes.All(d=>d.item.maxStack==99&&d.item.toolKind==ToolKind.None));
            Check("Single fishing FSM/UI/water and existing two AudioSources",UnityEngine.Object.FindObjectsByType<FishingController>(FindObjectsSortMode.None).Length==1&&UnityEngine.Object.FindObjectsByType<FishingUI>(FindObjectsSortMode.None).Length==1&&UnityEngine.Object.FindObjectsByType<FishingWater>(FindObjectsSortMode.None).Length==1&&UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length==2);
            Check("Explicit shared input/audio/save wiring +transient blocked inputs",s.inventoryUI.fishing==f&&s.tools.fishing==f&&audio.fishing==f&&s.blockedInputs.Contains(f)&&s.interiors.blockedInputs.Contains(f));
            Check("Nine complete profiles,6sea/3fresh,positive weights/durations",f.fishes.Length==9&&f.fishes.Count(d=>d.region==FishingRegion.Sea)==6&&f.fishes.Count(d=>d.region==FishingRegion.Freshwater)==3&&f.fishes.All(d=>d.item.icon!=null&&d.weight>0&&Enumerable.Range(0,4).All(i=>d.stateDurations[i]>0)));
            var shop=s.interiors.originalShop.catalog;
            Check("Original16 shop entries retain order; rod buy100 and all9 sell",shop.entries.Length==26&&shop.entries.Take(16).Select(e=>e.item.id).SequenceEqual(Step09Setup.Ids)&&shop.entries.Single(e=>e.item.id=="fishing_rod").buyPrice==100&&f.fishes.All(d=>shop.entries.Any(e=>e.item==d.item&&e.sellPrice>0&&e.buyPrice==0)));
            var random=new System.Random(20261025);
            foreach(var region in new[]{FishingRegion.Sea,FishingRegion.Freshwater})
            {
                var selected=new HashSet<FishDefinition>();bool correct=true;for(int i=0;i<5000;i++){var fish=f.RollFish(region,(float)random.NextDouble());selected.Add(fish);correct&=fish.region==region;}
                Check("Deterministic5000 weighted draws cover correct region only "+region,correct&&selected.Count==(region==FishingRegion.Sea?6:3));
            }
            var ids=s.resources.Select(r=>r.persistentId).ToArray();var rooms=s.rooms.Select(r=>File.ReadAllBytes(r.scenePath)).ToArray();float weight=f.fishes[0].weight,volume=audio.effectsVolume;var pos=((RectTransform)f.ui.panel.transform).anchoredPosition;
            f.fishes[0].weight=17.25f;audio.effectsVolume=.123f;((RectTransform)f.ui.panel.transform).anchoredPosition+=Vector2.right*3;EditorUtility.SetDirty(f.fishes[0]);EditorUtility.SetDirty(audio);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Step17Setup.Setup();Step17Setup.Setup();
            Check("Repeat Setup preserves unsaved weight/volume/UI/IDs/three interiors",f.fishes[0].weight==17.25f&&audio.effectsVolume==.123f&&((RectTransform)f.ui.panel.transform).anchoredPosition==pos+Vector2.right*3&&ids.SequenceEqual(s.resources.Select(r=>r.persistentId))&&s.rooms.Select((r,i)=>File.ReadAllBytes(r.scenePath).SequenceEqual(rooms[i])).All(x=>x));
            f.fishes[0].weight=weight;audio.effectsVolume=volume;((RectTransform)f.ui.panel.transform).anchoredPosition=pos;EditorUtility.SetDirty(f.fishes[0]);EditorUtility.SetDirty(audio);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Physics2D.SyncTransforms();var n=s.npcs[0];var path=new NpcGridPath(n.grid,n.ground,n.details,n.boardTile,n.searchBounds,s.inventory.GetComponent<CapsuleCollider2D>(),n.obstacleMask);var points=new List<Shore>();
            foreach(var region in new[]{FishingRegion.Sea,FishingRegion.Freshwater})
            {
                var candidates=new List<Shore>();
                for(int x=1;x<95;x++)for(int y=1;y<79;y++)
                {
                    var p=new Vector2(x+.5f,y+.5f);if(!path.CanStand(p))continue;
                    for(int d=0;d<4;d++)
                    {
                        var dir=new[]{Vector2.down,Vector2.right,Vector2.up,Vector2.left}[d];
                        if(f.water.TryLanding(p,dir,s.inventory.GetComponent<Collider2D>(),out var landing,out var found)&&found==region)candidates.Add(new Shore{x=p.x,y=p.y,facing=d,landingX=landing.x,landingY=landing.y,region=(int)region});
                    }
                }
                var best=candidates.OrderBy(p=>Vector2.Distance(new Vector2(p.x,p.y),region==FishingRegion.Sea?new Vector2(74,24):new Vector2(44,49))).First();points.Add(best);
                Check("Native real tiles/solids yield reachable casting shores "+region,candidates.Count>0);
            }
            File.WriteAllText("../Logs/Step17-Shores.json",JsonUtility.ToJson(new Shores{points=points.ToArray()},true));
            Check("Inland farm rejects all four casting directions",new[]{Vector2.down,Vector2.right,Vector2.up,Vector2.left}.All(dir=>!f.water.TryLanding(new Vector2(31,63),dir,s.inventory.GetComponent<Collider2D>(),out _,out _)));
            Debug.Log("STEP17_CONFIGURATION_COMPLETE failures="+failed);if(failed>0)throw new Exception("Step17 config failures "+failed);
        }
        [Serializable]public sealed class Shore{public float x,y,landingX,landingY;public int facing,region;}
        [Serializable]public sealed class Shores{public Shore[] points;}
    }
}
