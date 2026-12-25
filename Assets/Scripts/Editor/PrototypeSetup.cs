using System;
using System.IO;
using Layers.Economy;
using Layers.Scraper;
using Layers.UI;
using Layers.Walls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Layers.EditorTools
{
    /// <summary>
    /// Menu item that creates the scraping prototype: placeholder sprites, data assets, prefabs and scene.
    /// Safe to re-run: existing sprites, data assets and prefabs are kept so your tuning is never overwritten
    /// (prefabs only get components that a newer prototype step added).
    /// Only the scene is rebuilt (after asking).
    /// </summary>
    public static class PrototypeSetup
    {
        private const string ArtFolder = "Assets/Art/Placeholder";
        private const string WallDataFolder = "Assets/Data/Walls";
        private const string PrefabFolder = "Assets/Prefabs";
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/ScrapePrototype.unity";
        private const string SquareSpritePath = ArtFolder + "/Square.png";
        private const string WallSettingsPath = WallDataFolder + "/WallSettings.asset";
        private const string ChunkPrefabPath = PrefabFolder + "/WallChunk.prefab";

        private const string ScraperDataFolder = "Assets/Data/Scraper";
        private const string InputFolder = "Assets/Input";
        private const string CircleSpritePath = ArtFolder + "/Circle.png";
        private const string ScraperSettingsPath = ScraperDataFolder + "/ScraperSettings.asset";
        private const string InputActionsPath = InputFolder + "/LayersInput.inputactions";
        private const string ScraperPrefabPath = PrefabFolder + "/Scraper.prefab";
        private const int ScraperSortingOrder = 100;

        private const string UiFolder = "Assets/UI";
        private const string ThemePath = UiFolder + "/LayersRuntimeTheme.tss";
        private const string PanelSettingsPath = UiFolder + "/LayersPanelSettings.asset";
        private const string MoneyHudLayoutPath = UiFolder + "/HUD/MoneyHud.uxml";
        private const string MoneyHudPrefabPath = PrefabFolder + "/MoneyHud.prefab";
        private static readonly Vector2Int UiReferenceResolution = new Vector2Int(1920, 1080);

        [MenuItem("Layers/Prototype/Build Scraping Prototype")]
        public static void Build()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog(
                    "Rebuild ScrapePrototype scene?",
                    "The scene will be rebuilt from scratch. Data assets and prefabs are kept; " +
                    "prefabs only get components they are missing.",
                    "Rebuild", "Cancel"))
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(ArtFolder);
            EnsureFolder(WallDataFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(SceneFolder);
            EnsureFolder(ScraperDataFolder);
            EnsureFolder(InputFolder);

            Sprite square = GetOrCreateSprite("Square", 32, false);
            GetOrCreateSprite("Circle", 128, true);
            CreateWallData();
            GetOrCreateChunkPrefab(square);

            GetOrCreateAsset<ScraperSettings>(ScraperSettingsPath, _ => { });
            GetOrCreateInputActions();
            AssetDatabase.SaveAssets();
            GetOrCreateScraperPrefab();

            EnsureFolder(UiFolder);
            GetOrCreatePanelSettings();
            AssetDatabase.SaveAssets();
            GetOrCreateMoneyHudPrefab();

            AssetDatabase.SaveAssets();
            BuildScene();

            Debug.Log($"Scraping prototype ready: {ScenePath}");
        }

        private static WallSettings CreateWallData()
        {
            WallMaterialDefinition cheapPaper = GetOrCreateAsset<WallMaterialDefinition>(
                $"{WallDataFolder}/CheapPaper.asset", so =>
                {
                    so.FindProperty("displayName").stringValue = "Cheap Paper";
                    so.FindProperty("chunkHp").floatValue = 15f;
                    so.FindProperty("chunkValue").floatValue = 1f;
                    so.FindProperty("freshColor").colorValue = new Color(0.93f, 0.86f, 0.70f);
                    so.FindProperty("damagedColor").colorValue = new Color(0.68f, 0.56f, 0.40f);
                });

            WallMaterialDefinition vinyl = GetOrCreateAsset<WallMaterialDefinition>(
                $"{WallDataFolder}/Vinyl.asset", so =>
                {
                    so.FindProperty("displayName").stringValue = "Vinyl";
                    so.FindProperty("chunkHp").floatValue = 60f;
                    so.FindProperty("chunkValue").floatValue = 4f;
                    so.FindProperty("freshColor").colorValue = new Color(0.36f, 0.62f, 0.58f);
                    so.FindProperty("damagedColor").colorValue = new Color(0.18f, 0.36f, 0.34f);
                });

            return GetOrCreateAsset<WallSettings>(WallSettingsPath, so =>
            {
                SerializedProperty layers = so.FindProperty("layers");
                layers.arraySize = 2;
                layers.GetArrayElementAtIndex(0).objectReferenceValue = cheapPaper;
                layers.GetArrayElementAtIndex(1).objectReferenceValue = vinyl;
            });
        }

        private static WallChunkView GetOrCreateChunkPrefab(Sprite square)
        {
            string path = ChunkPrefabPath;
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<WallChunkView>();

            var go = new GameObject("WallChunk");
            var spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = square;
            var view = go.AddComponent<WallChunkView>();
            SetReference(view, "spriteRenderer", spriteRenderer);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<WallChunkView>();
        }

        private static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Load assets only after NewScene: opening a scene unloads unused assets,
            // which turns references grabbed earlier into empty ones.
            var wallSettings = AssetDatabase.LoadAssetAtPath<WallSettings>(WallSettingsPath);
            var chunkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChunkPrefabPath).GetComponent<WallChunkView>();
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);

            // Camera
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = cameraGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.07f, 0.07f);
            cameraGo.AddComponent<AudioListener>();

            // Lighting: one global 2D light so lit sprites show their true colors.
            var lightGo = new GameObject("Global Light 2D");
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = Color.white;
            light.intensity = 1f;

            // Wall (logic + view on the same object, backdrop as a child)
            var wallGo = new GameObject("Wall");
            var wall = wallGo.AddComponent<Wall>();
            SetReference(wall, "settings", wallSettings);

            var backdropGo = new GameObject("Backdrop");
            backdropGo.transform.SetParent(wallGo.transform, false);
            backdropGo.transform.localScale = new Vector3(
                wallSettings.Columns * wallSettings.ChunkSize, wallSettings.Rows * wallSettings.ChunkSize, 1f);
            var backdrop = backdropGo.AddComponent<SpriteRenderer>();
            backdrop.sprite = square;
            backdrop.color = wallSettings.BareWallColor;

            var wallView = wallGo.AddComponent<WallView>();
            SetReference(wallView, "chunkPrefab", chunkPrefab);
            SetReference(wallView, "backdrop", backdrop);

            var fitter = cameraGo.AddComponent<WallCameraFitter>();
            SetReference(fitter, "wall", wall);

            // Scraper (prefab instance; the camera is a scene object, so it is wired here)
            var scraperPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ScraperPrefabPath);
            var scraperGo = (GameObject)PrefabUtility.InstantiatePrefab(scraperPrefab, scene);
            SetReference(scraperGo.GetComponent<ScraperInput>(), "worldCamera", cam);
            SetReference(scraperGo.GetComponent<ScraperDamage>(), "surface", wall);

            // Money: the wallet, and the payout that fills it from cleared chunks
            var moneyGo = new GameObject("Money");
            var wallet = moneyGo.AddComponent<Wallet>();
            var payout = moneyGo.AddComponent<ChunkPayout>();
            SetReference(payout, "wall", wall);
            SetReference(payout, "wallet", wallet);

            // HUD (prefab instance; the wallet is a scene object, so it is wired here)
            var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MoneyHudPrefabPath);
            var hudGo = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
            SetReference(hudGo.GetComponent<MoneyLabel>(), "wallet", wallet);

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // ---------- UI ----------

        // Same content as the theme Unity creates with a new Panel Settings asset.
        private static ThemeStyleSheet GetOrCreateTheme()
        {
            if (!File.Exists(ThemePath))
            {
                File.WriteAllText(ThemePath, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(ThemePath);
            }
            return AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
        }

        private static void GetOrCreatePanelSettings()
        {
            if (AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath) != null) return;

            var panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.themeStyleSheet = GetOrCreateTheme();
            panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution = UiReferenceResolution;
            panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panelSettings.match = 0.5f;
            AssetDatabase.CreateAsset(panelSettings, PanelSettingsPath);
        }

        private static void GetOrCreateMoneyHudPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MoneyHudPrefabPath) != null) return;

            var layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(MoneyHudLayoutPath);
            if (layout == null) Debug.LogError($"HUD layout not found at {MoneyHudLayoutPath}.");

            var go = new GameObject("MoneyHud");
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            document.visualTreeAsset = layout;
            go.AddComponent<MoneyLabel>();

            PrefabUtility.SaveAsPrefabAsset(go, MoneyHudPrefabPath);
            Object.DestroyImmediate(go);
        }

        private static void GetOrCreateInputActions()
        {
            if (File.Exists(InputActionsPath)) return;

            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "LayersInput";
            InputActionMap map = asset.AddActionMap("Scraper");
            map.AddAction("Scrape", InputActionType.Button, "<Mouse>/leftButton");
            map.AddAction("Point", InputActionType.Value, "<Pointer>/position", expectedControlLayout: "Vector2");

            File.WriteAllText(InputActionsPath, asset.ToJson());
            Object.DestroyImmediate(asset);
            AssetDatabase.ImportAsset(InputActionsPath);
        }

        private static InputActionReference LoadActionReference(string actionName)
        {
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(InputActionsPath))
            {
                if (obj is InputActionReference reference && reference.action != null &&
                    reference.action.name == actionName)
                {
                    return reference;
                }
            }
            Debug.LogError($"Input action '{actionName}' not found in {InputActionsPath}.");
            return null;
        }

        // Creates the Scraper prefab, or adds any components a newer prototype step needs to the existing one.
        private static void GetOrCreateScraperPrefab()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ScraperSettings>(ScraperSettingsPath);
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(ScraperPrefabPath) != null;
            GameObject root = exists
                ? PrefabUtility.LoadPrefabContents(ScraperPrefabPath)
                : CreateScraperObject(settings);

            if (root.GetComponent<ScraperDamage>() == null)
            {
                var damage = root.AddComponent<ScraperDamage>();
                SetReference(damage, "settings", settings);
                SetReference(damage, "input", root.GetComponent<ScraperInput>());
                SetReference(damage, "movement", root.GetComponent<ScraperMovement>());
            }

            PrefabUtility.SaveAsPrefabAsset(root, ScraperPrefabPath);
            if (exists) PrefabUtility.UnloadPrefabContents(root);
            else Object.DestroyImmediate(root);
        }

        private static GameObject CreateScraperObject(ScraperSettings settings)
        {
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);

            var root = new GameObject("Scraper");

            var input = root.AddComponent<ScraperInput>();
            SetReference(input, "scrapeAction", LoadActionReference("Scrape"));
            SetReference(input, "pointAction", LoadActionReference("Point"));

            var movement = root.AddComponent<ScraperMovement>();
            SetReference(movement, "settings", settings);
            SetReference(movement, "input", input);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var spriteRenderer = visual.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = circle;
            spriteRenderer.sortingOrder = ScraperSortingOrder;

            var view = root.AddComponent<ScraperView>();
            SetReference(view, "settings", settings);
            SetReference(view, "input", input);
            SetReference(view, "spriteRenderer", spriteRenderer);

            return root;
        }

        // ---------- Helpers ----------

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static T GetOrCreateAsset<T>(string path, Action<SerializedObject> initialize) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            T asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            var so = new SerializedObject(asset);
            initialize(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void SetReference(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Generates a white placeholder sprite (square or anti-aliased circle), 1 world unit across.
        private static Sprite GetOrCreateSprite(string name, int size, bool circle)
        {
            string path = $"{ArtFolder}/{name}.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                float radius = size * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float alpha = 1f;
                        if (circle)
                        {
                            float dx = x + 0.5f - radius;
                            float dy = y + 0.5f - radius;
                            alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy));
                        }
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                    }
                }
                texture.SetPixels32(pixels);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = size;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
