using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace FarmLab.Editor
{
    public static class Step14Validation
    {
        const string Report = "Assets/Docs/Step14/VALIDATION.md";
        static StringBuilder report; static int failures;
        [MenuItem("Tools/Farm Lab/Validate Step 14")]
        public static void Run()
        {
            Step14Setup.Setup(); report = new StringBuilder("# Step14 Editor / API 验证\n\nUnity " + Application.unityVersion + " / " + DateTime.UtcNow.ToString("u") + " UTC\n\nEditor 原生配置/素材/碰撞检查；Play中的API夹具结果追加在下方，真实输入另见PLAYMODE_VALIDATION。\n\n"); failures = 0;
            var w = UnityEngine.Object.FindFirstObjectByType<WeatherSystem>(); var s = w.GetComponent<SeasonalVisuals>(); var v = w.GetComponentInChildren<WeatherVFX>();
            var field = UnityEngine.Object.FindFirstObjectByType<FarmField>(); var movers = Step11Setup.Objects.Select(n => GameObject.Find(n).GetComponent<NpcScheduleMover>()).ToArray();
            Check("One WeatherSystem / SeasonalVisuals / WeatherVFX on main world",UnityEngine.Object.FindObjectsByType<WeatherSystem>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<SeasonalVisuals>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<WeatherVFX>(FindObjectsSortMode.None).Length==1 && w.gameObject.scene.path==Step14Setup.ScenePath);
            Check("Original player/camera/clock/wallet/EventSystem/4 NPCs/2 Canvases remain unique",UnityEngine.Object.FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<GameTime>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<PlayerWallet>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1 && movers.Length==4 && UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==2);
            Check("Explicit existing clock/farm/camera/interior references; no new input/time owner",w.clock==field.clock && s.clock==w.clock && field.weather==w && v.weather==w && v.interiors!=null && v.worldCamera==UnityEngine.Object.FindFirstObjectByType<Camera>() && movers.All(m=>m.weather==w));
            Check("Default probabilities and seed; original clock rates/calendar untouched",w.seed==1414 && w.springRain==.30f && w.summerRain==.20f && w.fallRain==.35f && w.winterSnow==.40f && w.clock.initialYear==1 && w.clock.initialSeason==Season.Spring && w.clock.initialDay==1 && w.clock.secondsPerTick==1 && w.clock.daysPerSeason==28);
            foreach(var cut in Step14Setup.Cuts.rows)
            {
                bool valid=cut.variants.All(a=>{
                    var importer=(TextureImporter)AssetImporter.GetAtPath(a.file); var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(a.file);
                    return sprite!=null && importer.spritePixelsPerUnit==16 && importer.filterMode==FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression==TextureImporterCompression.Uncompressed && Vector2.Distance(sprite.pivot/sprite.rect.size,new Vector2(cut.pivot[0],cut.pivot[1]))<.0001f;
                });
                Check("All4 exact derived sprites/importers/pivots: "+cut.name,valid);
            }
            Check("11 explicit tile sets and cached original prop references, whole/stump pairs",s.tiles.Length==11 && s.tilemaps.Length==2 && s.tilemaps[0].name=="Ground" && s.tilemaps[1].name=="Paths" && s.props.Count(p=>p.stumps.Length==4)==36 && s.props.All(p=>p.renderer!=null && p.seasons.Length==4 && p.seasons.All(a=>a!=null)));
            Check("All44 new tiles preserve collider type; soil/crops/deep water not mapped",s.tiles.All(t=>t.seasons.Length==4 && t.seasons.All(a=>((Tile)a).colliderType==((Tile)t.original).colliderType)) && !s.tilemaps.Contains(field.soilTilemap) && s.tilemaps.All(m=>m.name!="DeepWaterCollision") && field.originCell==new Vector3Int(38,62) && field.width==12 && field.height==8);
            Physics2D.SyncTransforms();
            for(int i=0;i<4;i++)
            {
                var m=movers[i];var path=Step11Setup.PathFor(m.npc);
                Check("Shelter distinct safe land/clear original collider + routes from home and all3 sunny goals: "+m.npc.profile.id,path.CanWalk(m.shelter.targetCell) && path.FindPath(m.homeCell,m.shelter.targetCell).Count>0 && m.schedule.All(e=>path.FindPath(e.targetCell,m.shelter.targetCell).Count>0) && movers.Count(n=>n.shelter.targetCell==m.shelter.targetCell)==1);
                Check("Shelter outside three entrances with original NPC identity/profile/schedule: "+m.npc.profile.id,UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).All(d=>Vector2.Distance(m.grid.GetCellCenterWorld(m.shelter.targetCell),d.transform.position)>1.25f) && m.schedule.Select(e=>e.targetCell).SequenceEqual(Enumerable.Range(0,3).Select(j=>Step11Setup.Goals[i,j])));
            }
            Check("Bounded native particles, original camera untouched, HUD on original Canvas",v.rain.main.maxParticles==256 && v.snow.main.maxParticles==192 && !v.rain.main.playOnAwake && !v.snow.main.playOnAwake && v.weatherText.GetComponentInParent<Canvas>()==UnityEngine.Object.FindFirstObjectByType<InventoryUI>().GetComponent<Canvas>() && v.weatherText.transform.parent.GetComponent<TimeHUD>()!=null && !v.weatherText.raycastTarget);
            var rooms=Enumerable.Range(0,3).Select(i=>File.ReadAllBytes(Step12Setup.ScenePath(i))).ToArray();
            int seed=w.seed;float chance=w.springRain,rate=v.rainRate;var shelter=movers[0].shelter;var pos=v.weatherText.rectTransform.anchoredPosition;
            w.seed+=9;w.springRain=.87f;v.rainRate+=17;movers[0].shelter=new NpcScheduleMover.ScheduleEntry{targetCell=shelter.targetCell+Vector3Int.right,idleFacing=1};v.weatherText.rectTransform.anchoredPosition+=Vector2.right*3;
            Step14Setup.Setup();Step14Setup.Setup();
            Check("Repeated Setup preserves hand edited seed/probability/density/shelter/HUD and room bytes",w.seed==seed+9 && w.springRain==.87f && v.rainRate==rate+17 && movers[0].shelter.targetCell==shelter.targetCell+Vector3Int.right && v.weatherText.rectTransform.anchoredPosition==pos+Vector2.right*3 && Enumerable.Range(0,3).All(i=>rooms[i].SequenceEqual(File.ReadAllBytes(Step12Setup.ScenePath(i)))) && UnityEngine.Object.FindObjectsByType<WeatherSystem>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==2);
            w.seed=seed;w.springRain=chance;v.rainRate=rate;movers[0].shelter=shelter;v.weatherText.rectTransform.anchoredPosition=pos;
            EditorUtility.SetDirty(w);EditorUtility.SetDirty(v);EditorUtility.SetDirty(movers[0]);EditorUtility.SetDirty(v.weatherText.rectTransform);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            File.WriteAllText(Report,report.ToString());AssetDatabase.Refresh();if(failures>0)throw new InvalidOperationException("Step14 Editor failures="+failures);Debug.Log("STEP14_EDITOR_COMPLETE failures=0");
        }
        static void Check(string text,bool ok){report.Append("- "+(ok?"PASS":"FAIL")+": "+text+"\n");if(!ok)failures++;}
    }
}
