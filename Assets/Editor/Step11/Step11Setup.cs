using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace FarmLab.Editor
{
    public static class Step11Setup
    {
        public const string ScenePath="Assets/Scenes/Peninsula_Game.unity";
        public static readonly string[] Names={"Grandpa","Grandma","GranddaughterA","GranddaughterB"};
        public static readonly string[] Objects={"NPC_Grandpa","NPC_Grandma","NPC_Granddaughter_A","NPC_Granddaughter_B"};
        public static readonly Vector3Int[] Homes={new Vector3Int(56,24),new Vector3Int(60,24),new Vector3Int(54,24),new Vector3Int(62,24)};
        public static readonly Vector3Int[,] Goals={
            {new Vector3Int(75,16),new Vector3Int(66,21),new Vector3Int(56,25)},
            {new Vector3Int(71,22),new Vector3Int(62,22),new Vector3Int(60,25)},
            {new Vector3Int(65,18),new Vector3Int(51,36),new Vector3Int(54,25)},
            {new Vector3Int(61,21),new Vector3Int(77,18),new Vector3Int(62,25)}};
        static readonly int[,] Facings={{0,3,2},{3,0,2},{1,2,2},{3,0,2}};
        [MenuItem("Tools/Farm Lab/Setup Step 11")]
        public static void Menu()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;Setup();
        }
        static void Open()
        {
            if(EditorApplication.isPlaying || !File.Exists(ScenePath))throw new InvalidOperationException("Existing Game scene in Edit Mode required.");
            if(SceneManager.GetActiveScene().path!=ScenePath)EditorSceneManager.OpenScene(ScenePath);
        }
        public static NpcGridPath PathFor(NpcInteractable npc)
        {
            var grid=GameObject.Find("PeninsulaGrid_16px").GetComponent<Grid>();
            return new NpcGridPath(grid,grid.transform.Find("Ground").GetComponent<Tilemap>(),grid.transform.Find("GroundDetails").GetComponent<Tilemap>(),
                AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Art/Tiles/Step00/Board.asset"),new RectInt(0,0,96,80),npc.GetComponent<CapsuleCollider2D>(),1);
        }
        // Read-only native scan before accepting any candidate schedule coordinates.
        public static void Inspect()
        {
            Open();Physics2D.SyncTransforms();Directory.CreateDirectory("Logs");var grid=GameObject.Find("PeninsulaGrid_16px").GetComponent<Grid>();
            var path=PathFor(GameObject.Find(Objects[0]).GetComponent<NpcInteractable>());var rows=new string[80];
            for(int y=0;y<80;y++){var chars=new char[96];for(int x=0;x<96;x++)chars[x]=path.CanWalk(new Vector3Int(x,y))?'.':'#';rows[y]=new string(chars);}
            var text="# Native Step11 scene scan / "+DateTime.UtcNow.ToString("u")+" UTC\nGrid: "+grid.cellSize+"\n. = land/explicit board AND solid footprint clear; # = blocked\n";
            for(int y=79;y>=0;y--)text+=y.ToString("D2")+" "+rows[y]+"\n";
            for(int i=0;i<4;i++)
            {
                var npc=GameObject.Find(Objects[i]).GetComponent<NpcInteractable>();var p=PathFor(npc);text+=Objects[i]+" spawn="+npc.transform.position+" collider="+npc.GetComponent<CapsuleCollider2D>().size+" home="+Homes[i]+" valid="+p.CanWalk(Homes[i])+"\n";
                var from=grid.WorldToCell(npc.transform.position);
                for(int j=0;j<3;j++){var route=p.FindPath(from,Goals[i,j]);text+="  "+from+" -> "+Goals[i,j]+" clear="+p.CanWalk(Goals[i,j])+" nodes="+route.Count+" seconds@2.5="+((route.Count-1)/2.5f)+"\n";from=Goals[i,j];}
            }
            File.WriteAllText("Logs/Step11-SceneScan.txt",text);Debug.Log("STEP11_READONLY_SCAN_COMPLETE");
        }
        public static void Setup()
        {
            Open();Directory.CreateDirectory("Assets/Docs/Step11");AssetDatabase.Refresh();Physics2D.SyncTransforms();
            var grid=GameObject.Find("PeninsulaGrid_16px").GetComponent<Grid>();var clock=UnityEngine.Object.FindFirstObjectByType<GameTime>();var dialogue=UnityEngine.Object.FindFirstObjectByType<NpcDialogueUI>();
            for(int i=0;i<4;i++)
            {
                var npc=GameObject.Find(Objects[i]).GetComponent<NpcInteractable>();var mover=npc.GetComponent<NpcScheduleMover>();bool created=mover==null;
                if(created)
                {
                    var path=PathFor(npc);if(!path.CanWalk(Homes[i]))throw new InvalidOperationException(Objects[i]+" home candidate blocked: "+Homes[i]);
                    var from=grid.WorldToCell(npc.transform.position);
                    for(int j=0;j<3;j++){if(path.FindPath(from,Goals[i,j]).Count==0)throw new InvalidOperationException(Objects[i]+" route candidate blocked: "+Goals[i,j]);from=Goals[i,j];}
                }
                for(int d=0;d<4;d++)for(int f=0;f<4;f++)ImportFrame(i,d,f);
                var body=npc.GetComponent<Rigidbody2D>();
                if(body==null){body=npc.gameObject.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.gravityScale=0;body.constraints=RigidbodyConstraints2D.FreezeRotation;body.interpolation=RigidbodyInterpolation2D.Interpolate;}
                if(created)mover=npc.gameObject.AddComponent<NpcScheduleMover>();
                if(mover.clock==null)mover.clock=clock;if(mover.npc==null)mover.npc=npc;if(mover.dialogueUI==null)mover.dialogueUI=dialogue;if(mover.grid==null)mover.grid=grid;
                if(mover.ground==null)mover.ground=grid.transform.Find("Ground").GetComponent<Tilemap>();if(mover.details==null)mover.details=grid.transform.Find("GroundDetails").GetComponent<Tilemap>();
                if(mover.boardTile==null)mover.boardTile=AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Art/Tiles/Step00/Board.asset");
                if(created)mover.homeCell=Homes[i];
                if(mover.schedule==null || mover.schedule.Length==0){mover.schedule=new NpcScheduleMover.ScheduleEntry[3];for(int j=0;j<3;j++)mover.schedule[j]=new NpcScheduleMover.ScheduleEntry{targetCell=Goals[i,j],idleFacing=Facings[i,j]};}
                if(mover.down==null || mover.down.Length==0)mover.down=Frames(i,0);if(mover.right==null || mover.right.Length==0)mover.right=Frames(i,1);
                if(mover.up==null || mover.up.Length==0)mover.up=Frames(i,2);if(mover.left==null || mover.left.Length==0)mover.left=Frames(i,3);
                EditorUtility.SetDirty(mover);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("STEP11_SETUP_COMPLETE: four original NPC roots, cached BFS, independent schedules and direct Sprite animation.");
        }
        static readonly string[] Directions={"Down","Right","Up","Left"};
        static string FramePath(int person,int direction,int frame)=>"Assets/Art/NPC/Step11/"+Names[person]+"/"+Directions[direction]+"_"+frame+".png";
        public static Sprite[] Frames(int person,int direction)=>Enumerable.Range(0,4).Select(f=>AssetDatabase.LoadAssetAtPath<Sprite>(FramePath(person,direction,f))).ToArray();
        static void ImportFrame(int person,int direction,int frame)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(FramePath(person,direction,frame));if(importer.userData=="FarmLab.Step11.v1")return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=16;
            importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;
            importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(.5f,0);settings.spriteGenerateFallbackPhysicsShape=false;importer.SetTextureSettings(settings);
            importer.userData="FarmLab.Step11.v1";importer.SaveAndReimport();
        }
    }
}
