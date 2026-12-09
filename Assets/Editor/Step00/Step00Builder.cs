using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace FarmLab.Editor
{
    public static class Step00Builder
    {
        public const string ScenePath = "Assets/Scenes/Peninsula_01.unity";
        public const int Width = 96, Height = 80;
        static Dictionary<string, Sprite> art;
        static readonly Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        static Material material;
        static Transform environment;
        static readonly Vector2[] coast = {
            new Vector2(12,77), new Vector2(26,78), new Vector2(38,76), new Vector2(51,76),
            new Vector2(60,72), new Vector2(70,67), new Vector2(76,61), new Vector2(74,54),
            new Vector2(80,47), new Vector2(83,39), new Vector2(87,31), new Vector2(86,22),
            new Vector2(81,15), new Vector2(73,12), new Vector2(65,13), new Vector2(56,17),
            new Vector2(47,19), new Vector2(42,25), new Vector2(35,28), new Vector2(29,35),
            new Vector2(22,40), new Vector2(23,46), new Vector2(17,52), new Vector2(13,61)
        };
        static readonly Vector2[] road = {
            new Vector2(31,63), new Vector2(36,58), new Vector2(38,53), new Vector2(32,47),
            new Vector2(35,41), new Vector2(46,38), new Vector2(53,32), new Vector2(58,27),
            new Vector2(63,23), new Vector2(70,21), new Vector2(76,18), new Vector2(76,14)
        };

        [MenuItem("Tools/Farm Lab/Build Step 00 (replace generated scene)")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        // Command line: -batchmode -projectPath ... -executeMethod FarmLab.Editor.Step00Builder.BuildBatch -quit
        public static void BuildBatch() => Build();

        public static void Build()
        {
            foreach (var folder in new[] { "Assets/Art/Tiles/Step00", "Assets/Art/Sprites/Step00",
                "Assets/Animation/Step00", "Assets/Prefabs/Characters/Step00", "Assets/Prefabs/Environment/Step00",
                "Assets/Prefabs/Buildings/Step00", "Assets/Scenes", "Assets/Docs/Step00" })
                Step00Art.EnsureFolder(folder);
            art = Step00Art.Import();
            tiles.Clear();
            prefabs.Clear();
            material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Sprites/Step00/PixelUnlit.mat");
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) throw new InvalidOperationException("URP 2D unlit shader missing.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, "Assets/Art/Sprites/Step00/PixelUnlit.mat");
            }
            foreach (var key in new[] { "Grass", "GrassVariant", "PathNW", "PathN", "PathNE", "PathW", "Path",
                "PathE", "PathSW", "PathS", "PathSE", "Sand", "SandSpeckles", "Sea", "ShallowSea", "Surf", "Board" })
                CreateTile(key);
            var block = CreateTile("DeepWaterCollision", "Sea", true);
            var controller = BuildAnimation();
            EnvironmentPrefabs();
            CharacterPrefab("Player", "Player_Down_0", controller);
            CharacterPrefab("NPC_Grandpa", "Grandpa");
            CharacterPrefab("NPC_Grandma", "Grandma");
            CharacterPrefab("NPC_Granddaughter_A", "GranddaughterA");
            CharacterPrefab("NPC_Granddaughter_B", "GranddaughterB");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var grid = new GameObject("PeninsulaGrid_16px", typeof(Grid));
            var sea = Map(grid.transform, "Water", -500);
            var ground = Map(grid.transform, "Ground", -400);
            var paths = Map(grid.transform, "Paths", -300);
            var details = Map(grid.transform, "GroundDetails", -200);
            var collision = Map(grid.transform, "DeepWaterCollision", -600);
            collision.GetComponent<TilemapRenderer>().enabled = false;
            var body = collision.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            var composite = collision.gameObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            var tileCollider = collision.gameObject.AddComponent<TilemapCollider2D>();
            tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            var land = new bool[Width, Height];
            var grass = new bool[Width, Height];
            var path = new bool[Width, Height];
            for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                land[x, y] = InsideCoast(p) && !Pond(p);
                grass[x, y] = land[x, y] && p.y > 32 + Mathf.Sin(p.x * .18f) * 2 && CoastDistance(p) > 3;
                path[x, y] = grass[x, y] && RoadDistance(p) < 1.65f;
            }
            for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                var cell = new Vector3Int(x, y);
                sea.SetTile(cell, tiles[!Pond(new Vector2(x+.5f,y+.5f)) && CoastDistance(new Vector2(x+.5f,y+.5f)) < 1.8f ? "ShallowSea" : "Sea"]);
                if (!land[x, y])
                {
                    if (!Dock(x, y)) collision.SetTile(cell, block);
                }
                else
                {
                    bool variation = (x * 73 + y * 31) % 37 == 0;
                    ground.SetTile(cell, tiles[grass[x, y] ? variation ? "GrassVariant" : "Grass" : variation ? "SandSpeckles" : "Sand"]);
                    if (path[x, y]) paths.SetTile(cell, tiles[PathName(path, x, y)]);
                    // A single source surf strip is rotated to face each open-water edge.
                    int turn = !Cell(land, x, y - 1) ? 0 : !Cell(land, x + 1, y) ? 1 :
                               !Cell(land, x, y + 1) ? 2 : !Cell(land, x - 1, y) ? 3 : -1;
                    if (turn >= 0)
                    {
                        details.SetTile(cell, tiles["Surf"]);
                        details.SetTileFlags(cell, TileFlags.None);
                        details.SetTransformMatrix(cell, Matrix4x4.Rotate(Quaternion.Euler(0, 0, turn * 90)));
                    }
                }
                if (Dock(x, y)) details.SetTile(cell, tiles["Board"]);
                if (x >= 38 && x <= 49 && y >= 62 && y <= 69)
                {
                    paths.SetTile(cell, tiles["Path"]);
                    paths.SetTileFlags(cell, TileFlags.None);
                    paths.SetColor(cell, new Color(.78f, .67f, .5f));
                }
            }
            environment = new GameObject("Environment_PrefabInstances").transform;
            var farm = new GameObject("North_Farm").transform;
            var forest = new GameObject("Central_Woodland").transform;
            var village = new GameObject("South_BeachFamily").transform;
            farm.SetParent(environment); forest.SetParent(environment); village.SetParent(environment);
            Place("Farmhouse", 28, 65, farm);
            Place("BeachHome", 58, 27, village);
            Place("FishShop", 75, 25, village);
            Place("Crate", 23, 64, farm);
            Place("Crate", 24.8f, 64, farm);
            Place("OakStump", 22, 61, farm);
            Place("PineStump", 24, 60, farm);
            Place("Ore", 22, 58, farm);
            Place("Stone", 24, 57, farm);
            for (int x = 38; x < 50; x++) Place("Fence", x + .5f, 70.3f, farm);
            Place("WoodSign", 36, 60, farm, "Farm_NoTurnipsInTheSea");
            Place("WoodSign", 49, 36, forest, "Sign_BeachToTheSouthEast");
            Place("WoodSign", 79, 19, village, "FishingTax_OneImaginaryCoin");
            Place("BeachRock", 82, 18, village);
            Place("Crate", 69, 25, village, "VeryImportantBarrel_ActuallyACrate");
            // Fixed hash placement, with clear route, farm, and building exclusion areas.
            for (int x = 17; x < 82; x += 3)
            for (int y = 32; y < 74; y += 3)
            {
                var p = new Vector2(x + ((y * 13) % 7) * .12f, y);
                if (!InsideCoast(p) || CoastDistance(p) < 4 || Pond(p) ||
                    Vector2.Distance(p, new Vector2(44,49)) < 7 || RoadDistance(p) < 4 ||
                    new Rect(20,56,34,18).Contains(p)) continue;
                int hash = (x * 37 + y * 19) % 13;
                if (hash < 4) Place(hash % 2 == 0 ? "Oak" : "Pine", p.x, p.y, forest);
                else if (hash == 5) Place("Bush", p.x, p.y, forest);
                else if (hash == 8) Place("Weed", p.x, p.y, forest);
                else if (hash == 10) Place("Stone", p.x, p.y, forest);
            }
            foreach (var p in new[] { new Vector2(20,69), new Vector2(20,64), new Vector2(51,71),
                new Vector2(52,64), new Vector2(18,59), new Vector2(54,59) })
                Place(p.x < 30 ? "Oak" : "Pine", p.x, p.y, farm);
            Place("NPC_Grandpa", 57, 24, village);
            Place("NPC_Grandma", 69, 22, village);
            Place("NPC_Granddaughter_A", 63, 20, village);
            Place("NPC_Granddaughter_B", 79, 17, village);
            var player = Place("Player", 31, 63, null);
            player.name = "Player_Blonde";
            SetupCamera(player.transform);
            tileCollider.ProcessTilemapChanges();
            composite.GenerateGeometry();
            Physics2D.SyncTransforms();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            // Keep any existing scenes; add only this generated scene if not already present.
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath)) scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Step00Validation.Validate();
            Selection.activeGameObject = player;
            Debug.Log("STEP00_BUILD_COMPLETE: " + ScenePath);
        }

        static bool Cell(bool[,] cells, int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && cells[x,y];
        static bool Dock(int x, int y) => x >= 74 && x <= 77 && y >= 8 && y <= 18;
        static bool Pond(Vector2 p) => Mathf.Pow((p.x - 44) / 4.8f, 2) + Mathf.Pow((p.y - 49) / 3.2f, 2) < 1;
        static bool InsideCoast(Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = coast.Length - 1; i < coast.Length; j = i++)
                if ((coast[i].y > p.y) != (coast[j].y > p.y) &&
                    p.x < (coast[j].x - coast[i].x) * (p.y - coast[i].y) / (coast[j].y - coast[i].y) + coast[i].x)
                    inside = !inside;
            return inside;
        }
        static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            return Vector2.Distance(p, a + (b - a) * t);
        }
        static float CoastDistance(Vector2 p)
        {
            float distance = float.MaxValue;
            for (int i = 0; i < coast.Length; i++) distance = Mathf.Min(distance, SegmentDistance(p, coast[i], coast[(i+1)%coast.Length]));
            return distance;
        }
        static float RoadDistance(Vector2 p)
        {
            float distance = float.MaxValue;
            for (int i = 1; i < road.Length; i++) distance = Mathf.Min(distance, SegmentDistance(p, road[i-1], road[i]));
            return distance;
        }
        static string PathName(bool[,] path, int x, int y)
        {
            bool n = !Cell(path,x,y+1), s = !Cell(path,x,y-1), w = !Cell(path,x-1,y), e = !Cell(path,x+1,y);
            if (n) return w ? "PathNW" : e ? "PathNE" : "PathN";
            if (s) return w ? "PathSW" : e ? "PathSE" : "PathS";
            return w ? "PathW" : e ? "PathE" : "Path";
        }

        static Tile CreateTile(string name, string sprite = null, bool solid = false)
        {
            string path = "Assets/Art/Tiles/Step00/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile,path); }
            tile.sprite = art[sprite ?? name];
            tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            tiles[name] = tile;
            return tile;
        }
        static Tilemap Map(Transform parent, string name, int order)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(parent);
            var renderer = go.GetComponent<TilemapRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return go.GetComponent<Tilemap>();
        }
        static GameObject Visual(string name, string sprite)
        {
            var go = new GameObject(name, typeof(SpriteRenderer), typeof(FootSorting));
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = art[sprite];
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            renderer.sharedMaterial = material;
            return go;
        }
        static void Box(GameObject go, float width, float height, float centerY)
        {
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(width, height);
            collider.offset = new Vector2(0, centerY);
        }
        static void SavePrefab(GameObject go, string folder)
        {
            string path = "Assets/Prefabs/" + folder + "/Step00/" + go.name + ".prefab";
            prefabs[go.name] = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
        }
        static void EnvironmentPrefabs()
        {
            foreach (string name in new[] { "Oak", "Pine", "OakStump", "PineStump", "Stone", "Ore", "Bush", "Weed", "Crate", "WoodSign", "Fence", "BeachRock" })
            {
                var go = Visual(name,name);
                if (name == "Oak" || name == "Pine") Box(go,.75f,.55f,.15f);
                else if (name == "BeachRock") Box(go,2.3f,1.2f,.5f);
                else if (name != "Weed") Box(go,name == "Bush" || name == "Crate" ? 1.4f : .65f,.5f,.15f);
                SavePrefab(go,"Environment");
            }
            foreach (string name in new[] { "Farmhouse", "BeachHome", "FishShop" })
            {
                var go = Visual(name,name);
                Box(go,name == "Farmhouse" ? 7.2f : name == "FishShop" ? 8.7f : 4.5f, 2.8f,1.5f);
                SavePrefab(go,"Buildings");
            }
        }
        static void CharacterPrefab(string name, string sprite, RuntimeAnimatorController controller = null)
        {
            var go = Visual(name,sprite);
            if (controller != null)
            {
                var body = go.AddComponent<Rigidbody2D>();
                body.gravityScale = 0;
                body.freezeRotation = true;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                go.AddComponent<Animator>().runtimeAnimatorController = controller;
                go.AddComponent<PlayerMovement2D>();
            }
            var collider = go.AddComponent<CapsuleCollider2D>();
            collider.direction = CapsuleDirection2D.Horizontal;
            collider.size = new Vector2(.65f,.4f);
            collider.offset = new Vector2(0,.2f);
            SavePrefab(go,"Characters");
        }
        static AnimatorController BuildAnimation()
        {
            string folder = "Assets/Animation/Step00/";
            var clips = new Dictionary<string,AnimationClip>();
            foreach (string direction in new[] { "Down", "Right", "Up", "Left" })
            foreach (bool walking in new[] { false,true })
            {
                string name = (walking ? "Walk_" : "Idle_") + direction;
                string path = folder + name + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip,path); }
                clip.frameRate = 8;
                var keys = new ObjectReferenceKeyframe[walking ? 5 : 2];
                for (int i = 0; i < keys.Length; i++) keys[i] = new ObjectReferenceKeyframe {
                    time = walking ? i / 8f : i / 8f, value = art["Player_" + direction + "_" + (walking ? i % 4 : 0)] };
                AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip,settings);
                EditorUtility.SetDirty(clip);
                clips[name] = clip;
            }
            string controllerPath = folder + "Player.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller != null) return controller;
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Direction",AnimatorControllerParameterType.Int);
            controller.AddParameter("Walking",AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            string[] directions = { "Down", "Right", "Up", "Left" };
            for (int d = 0; d < 4; d++)
            foreach (bool walking in new[] { false,true })
            {
                var state = machine.AddState((walking ? "Walk_" : "Idle_") + directions[d]);
                state.motion = clips[state.name];
                if (d == 0 && !walking) machine.defaultState = state;
                var transition = machine.AddAnyStateTransition(state);
                transition.hasExitTime = false; transition.duration = 0; transition.canTransitionToSelf = false;
                transition.AddCondition(AnimatorConditionMode.Equals,d,"Direction");
                transition.AddCondition(walking ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot,0,"Walking");
            }
            return controller;
        }
        static GameObject Place(string prefab, float x, float y, Transform parent, string name = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[prefab]);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(x,y);
            go.name = name ?? prefab;
            go.GetComponent<SpriteRenderer>().sortingOrder = FootSorting.Order(y);
            return go;
        }
        static void SetupCamera(Transform player)
        {
            var go = new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
            go.tag = "MainCamera";
            go.transform.position = player.position + new Vector3(0,1.5f,-10);
            var camera = go.GetComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = 7.5f;
            camera.backgroundColor = new Color(.1f,.32f,.45f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.nearClipPlane = .1f; camera.farClipPlane = 100;
            camera.transparencySortMode = UnityEngine.TransparencySortMode.CustomAxis;
            camera.transparencySortAxis = Vector3.up;
            var pixel = go.AddComponent<PixelPerfectCamera>();
            pixel.assetsPPU = 16; pixel.refResolutionX = 426; pixel.refResolutionY = 240;
            pixel.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            pixel.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;
            go.AddComponent<PixelCameraFollow>().target = player;
        }
    }
}
