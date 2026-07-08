using Terrastar;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Terrastar.EditorTools
{
    public static class PrototypeSceneBuilder
    {
        private const string RootName = "Terrastar Prototype Root";
        private const string GeneratedFolder = "Assets/Terrastar/Generated";
        private const string WhitePixelPath = GeneratedFolder + "/WhitePixel.png";

        [MenuItem("Terrastar/Build Prototype Scene")]
        public static void BuildPrototypeScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "TerrastarPrototype";

            GameObject root = new GameObject(RootName);
            GameObject player = CreatePlayer(root.transform);
            CreateCamera(root.transform, player.transform);
            CreateGameManager(root.transform, player);
            CreateGround(root.transform);
            CreateFarm(root.transform);
            CreateResources(root.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Terrastar prototype scene created. Press Play to test the farm loop.");
        }

        private static GameObject CreatePlayer(Transform root)
        {
            GameObject player = CreateSquare("Player", new Vector2(0f, 1.2f), new Color(0.25f, 0.6f, 0.95f), root);
            player.transform.localScale = new Vector3(0.72f, 1.05f, 1f);
            SetSortingOrder(player, 20);

            CapsuleCollider2D collider = player.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(1f, 1f);

            Rigidbody2D body = player.AddComponent<Rigidbody2D>();
            body.gravityScale = 3f;
            body.freezeRotation = true;

            player.AddComponent<PlayerController2D>();
            player.AddComponent<Inventory>();
            player.AddComponent<PlayerToolController>();

            return player;
        }

        private static void CreateCamera(Transform root, Transform player)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.transform.SetParent(root);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            cameraObject.tag = "MainCamera";

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.48f, 0.72f, 0.92f);

            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<CameraFollow2D>().SetTarget(player);
        }

        private static void CreateGameManager(Transform root, GameObject player)
        {
            GameObject manager = new GameObject("Game Manager");
            manager.transform.SetParent(root);
            manager.AddComponent<GameClock>();

            GameHud hud = manager.AddComponent<GameHud>();
            hud.Configure(player.GetComponent<Inventory>(), player.GetComponent<PlayerToolController>());
        }

        private static void CreateGround(Transform root)
        {
            GameObject terrainRoot = new GameObject("Side View Terrain");
            terrainRoot.transform.SetParent(root);

            for (int x = -12; x <= 12; x++)
            {
                int surfaceY = GetSurfaceY(x);
                CreateTerrainBlock($"Grass {x}", new Vector2(x, surfaceY), new Color(0.18f, 0.48f, 0.18f), terrainRoot.transform);

                for (int y = surfaceY - 1; y >= -5; y--)
                {
                    Color color = y <= -4 ? new Color(0.42f, 0.38f, 0.33f) : new Color(0.36f, 0.25f, 0.14f);
                    CreateTerrainBlock($"Dirt {x},{y}", new Vector2(x, y), color, terrainRoot.transform);
                }
            }

            for (int x = -9; x <= -6; x++)
            {
                CreateTerrainBlock($"Wood Platform {x}", new Vector2(x, 2f), new Color(0.52f, 0.32f, 0.12f), terrainRoot.transform);
            }
        }

        private static void CreateFarm(Transform root)
        {
            GameObject farmRoot = new GameObject("Farm Plots");
            farmRoot.transform.SetParent(root);

            const int width = 6;

            for (int x = 0; x < width; x++)
            {
                int worldX = x - 3;
                int surfaceY = GetSurfaceY(worldX);
                Vector2 position = new Vector2(worldX, surfaceY + 0.54f);
                GameObject plot = CreateSquare($"Surface Plot {x}", position, new Color(0.36f, 0.25f, 0.14f), farmRoot.transform);
                plot.transform.localScale = new Vector3(0.92f, 0.18f, 1f);
                SetSortingOrder(plot, 10);
                plot.AddComponent<FarmPlot>();
            }
        }

        private static void CreateResources(Transform root)
        {
            CreateResourceOnSurface("Tree", -8, ToolType.Axe, "Wood", 5, 3, new Color(0.12f, 0.42f, 0.12f), root);
            CreateResourceOnSurface("Tree", 8, ToolType.Axe, "Wood", 5, 3, new Color(0.12f, 0.42f, 0.12f), root);
            CreateResourceOnSurface("Rock", -5, ToolType.Pickaxe, "Stone", 4, 3, new Color(0.45f, 0.46f, 0.48f), root);
            CreateResourceOnSurface("Rock", 6, ToolType.Pickaxe, "Stone", 4, 3, new Color(0.45f, 0.46f, 0.48f), root);
        }

        private static int GetSurfaceY(int x)
        {
            if (x <= -8)
            {
                return -1;
            }

            if (x >= 7)
            {
                return 1;
            }

            return 0;
        }

        private static void CreateTerrainBlock(string name, Vector2 position, Color color, Transform root)
        {
            GameObject block = CreateSquare(name, position, color, root);
            block.transform.localScale = Vector3.one;
            SetSortingOrder(block, -10);

            BoxCollider2D collider = block.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
        }

        private static void CreateResourceOnSurface(
            string name,
            int x,
            ToolType requiredTool,
            string dropItem,
            int dropAmount,
            int health,
            Color color,
            Transform root)
        {
            int surfaceY = GetSurfaceY(x);
            CreateResource(name, new Vector2(x, surfaceY + 1f), requiredTool, dropItem, dropAmount, health, color, root);
        }

        private static void CreateResource(
            string name,
            Vector2 position,
            ToolType requiredTool,
            string dropItem,
            int dropAmount,
            int health,
            Color color,
            Transform root)
        {
            GameObject resource = CreateSquare(name, position, color, root);
            resource.transform.localScale = Vector3.one * 0.9f;
            SetSortingOrder(resource, 15);
            resource.AddComponent<ResourceNode>().Configure(requiredTool, dropItem, dropAmount, health, color);
        }

        private static GameObject CreateSquare(string name, Vector2 position, Color color, Transform parent)
        {
            GameObject square = new GameObject(name);
            square.transform.SetParent(parent);
            square.transform.position = position;

            SpriteRenderer renderer = square.AddComponent<SpriteRenderer>();
            renderer.sprite = GetWhiteSprite();
            renderer.color = color;
            renderer.sortingOrder = 0;

            return square;
        }

        private static void SetSortingOrder(GameObject target, int order)
        {
            SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();

            if (renderer != null)
            {
                renderer.sortingOrder = order;
            }
        }

        private static Sprite GetWhiteSprite()
        {
            if (!AssetDatabase.IsValidFolder(GeneratedFolder))
            {
                AssetDatabase.CreateFolder("Assets/Terrastar", "Generated");
            }

            if (!File.Exists(WhitePixelPath))
            {
                Texture2D texture = new Texture2D(1, 1)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };

                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                File.WriteAllBytes(WhitePixelPath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(WhitePixelPath);
            }

            TextureImporter importer = AssetImporter.GetAtPath(WhitePixelPath) as TextureImporter;

            if (importer != null)
            {
                bool changed = importer.textureType != TextureImporterType.Sprite
                    || !Mathf.Approximately(importer.spritePixelsPerUnit, 1f)
                    || importer.filterMode != FilterMode.Point
                    || importer.textureCompression != TextureImporterCompression.Uncompressed;

                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 1f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(WhitePixelPath);
        }
    }
}
