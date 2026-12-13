using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ActionDemo.Editor
{
    /// <summary>
    /// Editor utility and auto-initializer to assemble/upgrade Assets/Scenes/SampleScene.scene (v4 Combat Demo):
    /// - Wide flat square arena (120m x 120m, zero terrain) + 4 invisible perimeter air walls
    /// - Center super-armor EnemyDummyController at (0, 0, 0) (larger than player, 3s red-eye flash -> 0.5s large red-box attack)
    /// - Stylized crimson Player character at (0, 0, -4.2) facing the center enemy
    /// - StaminaWheelUI (BotW wheel to right of character) + OverheadComboUI (combo stage digit above head during attacks)
    /// - Main Camera configured with ThirdPersonCamera & DemoHudOverlay
    /// </summary>
    [InitializeOnLoad]
    public static class DemoSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.scene";
        private const string MaterialsDir = "Assets/Materials";
        private const string TexturesDir = "Assets/Textures";
        private const string BadgeMaterialPath = MaterialsDir + "/CharBadgeGold.mat";

        private const float ArenaSize = 120f;
        private const float ArenaThickness = 2f;
        private const float AirWallHeight = 30f;
        private const float AirWallThickness = 2f;

        static DemoSceneBuilder()
        {
            EditorApplication.delayCall += AutoInitializeIfNeeded;
        }

        private static void AutoInitializeIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            if (!File.Exists(BadgeMaterialPath))
            {
                BuildSceneInternal();
                Debug.Log("[DemoSceneBuilder] Auto-built SampleScene (v4 Combat Demo).");
                return;
            }

            // In-place v4 upgrade if SampleScene is open in Editor without CenterEnemy or OverheadComboUI yet
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || activeScene.path != ScenePath)
            {
                return;
            }

            bool dirty = false;
            ActionCharacterController activePlayer = UnityEngine.Object.FindObjectOfType<ActionCharacterController>();
            EnemyDummyController enemy = UnityEngine.Object.FindObjectOfType<EnemyDummyController>();

            if (activePlayer != null)
            {
                if (enemy == null)
                {
                    enemy = EnemyDummyController.EnsureExistsInScene(activePlayer);
                    dirty = true;
                }
                else
                {
                    if (Mathf.Abs(enemy.redEyeLeadTime - 0.70f) > 0.01f || Mathf.Abs(enemy.perfectDodgeWindowStartDelay - 0.20f) > 0.01f)
                    {
                        enemy.redEyeLeadTime = 0.70f;
                        enemy.perfectDodgeWindowStartDelay = 0.20f;
                        EditorUtility.SetDirty(enemy);
                        dirty = true;
                    }
                    enemy.EnsureVisualHierarchy();
                }

                if (activePlayer.targetEnemy != enemy)
                {
                    activePlayer.targetEnemy = enemy;
                    EditorUtility.SetDirty(activePlayer);
                    dirty = true;
                }

                if (Mathf.Abs(activePlayer.plungeHeightThreshold - 1.0f) > 0.01f)
                {
                    activePlayer.plungeHeightThreshold = 1.0f;
                    EditorUtility.SetDirty(activePlayer);
                    dirty = true;
                }

                // Move player back from (0,0,0) so player doesn't overlap the center enemy at (0,0,0)
                Vector3 diff = activePlayer.transform.position - enemy.transform.position;
                diff.y = 0f;
                if (diff.sqrMagnitude < 1.0f)
                {
                    activePlayer.transform.position = new Vector3(0f, 0f, -4.2f);
                    activePlayer.transform.rotation = Quaternion.identity;
                    EditorUtility.SetDirty(activePlayer.transform);

                    ThirdPersonCamera tpc = UnityEngine.Object.FindObjectOfType<ThirdPersonCamera>();
                    if (tpc != null)
                    {
                        tpc.transform.position = new Vector3(0f, 2.5f, -8.8f);
                        tpc.transform.LookAt(activePlayer.transform.position + tpc.pivotOffset);
                        EditorUtility.SetDirty(tpc.transform);
                    }
                    dirty = true;
                }

                StaminaWheelUI staminaUi = UnityEngine.Object.FindObjectOfType<StaminaWheelUI>();
                if (staminaUi != null)
                {
                    if (staminaUi.GetComponent<OverheadComboUI>() == null)
                    {
                        OverheadComboUI comboUi = OverheadComboUI.EnsureExistsOnCanvas(staminaUi.transform, activePlayer);
                        comboUi.worldCamera = Camera.main;
                        EditorUtility.SetDirty(staminaUi.gameObject);
                        dirty = true;
                    }
                    if (staminaUi.GetComponent<EnemyStatusTopBarUI>() == null)
                    {
                        EnemyStatusTopBarUI.EnsureExistsOnCanvas(staminaUi.transform, enemy);
                        EditorUtility.SetDirty(staminaUi.gameObject);
                        dirty = true;
                    }
                    if (staminaUi.GetComponent<SkillIconsHudUI>() == null)
                    {
                        SkillIconsHudUI.EnsureExistsOnCanvas(staminaUi.transform, activePlayer);
                        EditorUtility.SetDirty(staminaUi.gameObject);
                        dirty = true;
                    }
                    if (staminaUi.GetComponent<DragonFormTimerUI>() == null)
                    {
                        DragonFormTimerUI.EnsureExistsOnCanvas(staminaUi.transform, activePlayer);
                        EditorUtility.SetDirty(staminaUi.gameObject);
                        dirty = true;
                    }
                }
            }

            if (dirty)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
                Debug.Log("[DemoSceneBuilder] Synced SampleScene to v4 Combat Demo (CenterEnemy + OverheadComboUI).");
            }
        }

        [MenuItem("ActionDemo/Rebuild Demo Scene")]
        public static void BuildDemoSceneMenu()
        {
            BuildSceneInternal();
            Debug.Log("[DemoSceneBuilder] Demo scene (v4) rebuilt successfully!");
        }

        public static void BuildAndVerifyBatch()
        {
            try
            {
                BuildSceneInternal();
                VerifySceneInternal();
                Debug.Log("[DemoSceneBuilder] Batch build & verification PASSED.");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError("[DemoSceneBuilder] Batch build FAILED: " + ex);
                EditorApplication.Exit(1);
            }
        }

        private static void BuildSceneInternal()
        {
            EnsureFolder("Assets", "Materials");
            EnsureFolder("Assets", "Textures");
            EnsureFolder("Assets", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                UnityEngine.Object.DestroyImmediate(rootGo);
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.66f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.50f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.28f, 0.32f);
            RenderSettings.fog = false;

            // Directional Light
            GameObject lightGo = new GameObject("Directional Light");
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1.0f, 0.97f, 0.92f);
            dirLight.intensity = 1.15f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.75f;
            lightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.sun = dirLight;

            // Materials
            Material floorMat = CreateFloorGridMaterial();
            Material borderLineMat = CreateSolidMaterial("ArenaBorderTrim.mat", new Color(0.86f, 0.22f, 0.28f), 0.15f, 0.6f, true);
            Material bodyDarkMat = CreateSolidMaterial("CharDarkSuit.mat", new Color(0.14f, 0.15f, 0.19f), 0.2f, 0.45f, false);
            Material crimsonMat = CreateSolidMaterial("CharCrimson.mat", new Color(0.85f, 0.14f, 0.22f), 0.25f, 0.55f, false);
            Material skinLightMat = CreateSolidMaterial("CharLight.mat", new Color(0.94f, 0.90f, 0.88f), 0.05f, 0.35f, false);
            Material visorMat = CreateSolidMaterial("CharVisor.mat", new Color(0.20f, 0.82f, 0.98f), 0.4f, 0.8f, true);
            Material badgeGoldMat = CreateSolidMaterial("CharBadgeGold.mat", new Color(1.0f, 0.92f, 0.36f), 0.15f, 0.85f, true);
            Material trailMat = CreateTrailMaterial();

            // 1. Arena (120m x 120m flat square floor + 4 invisible perimeter air walls)
            BuildArena(floorMat, borderLineMat);

            // 2. Stylized Player Character at (0, 0, -4.2) facing the center enemy
            ActionCharacterController player = BuildPlayer(bodyDarkMat, crimsonMat, skinLightMat, visorMat, trailMat, badgeGoldMat);
            player.transform.position = new Vector3(0f, 0f, -4.2f);
            player.transform.rotation = Quaternion.identity;

            // 3. Center Super-Armor Enemy at (0, 0, 0) facing the player
            EnemyDummyController enemy = EnemyDummyController.EnsureExistsInScene(player);
            player.targetEnemy = enemy;

            // 4. Main Camera with ThirdPersonCamera & HUD
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 600f;
            cam.fieldOfView = 58f;
            camGo.AddComponent<AudioListener>();

            ThirdPersonCamera tpc = camGo.AddComponent<ThirdPersonCamera>();
            tpc.target = player.transform;
            tpc.pivotOffset = new Vector3(0f, 1.38f, 0f);
            tpc.defaultDistance = 4.6f;
            camGo.transform.position = new Vector3(0f, 2.5f, -8.8f);
            camGo.transform.LookAt(player.transform.position + tpc.pivotOffset);

            player.cameraController = tpc;

            DemoHudOverlay hud = camGo.AddComponent<DemoHudOverlay>();
            hud.player = player;
            hud.cameraController = tpc;

            // 5. BotW-style Circular Stamina Wheel UI + Overhead Combo Stage UI + Top Boss Bar + Bottom-Right E/Q Icons
            StaminaWheelUI staminaUi = StaminaWheelUI.CreateStaminaCanvas(player);
            staminaUi.worldCamera = cam;
            OverheadComboUI comboUi = OverheadComboUI.EnsureExistsOnCanvas(staminaUi.transform, player);
            comboUi.worldCamera = cam;
            EnemyStatusTopBarUI.EnsureExistsOnCanvas(staminaUi.transform, enemy);
            SkillIconsHudUI.EnsureExistsOnCanvas(staminaUi.transform, player);
            DragonFormTimerUI.EnsureExistsOnCanvas(staminaUi.transform, player);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
        }

        private static void BuildArena(Material floorMat, Material borderTrimMat)
        {
            GameObject arenaRoot = new GameObject("Arena");

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "SquareFloor";
            floor.transform.SetParent(arenaRoot.transform, false);
            floor.transform.position = new Vector3(0f, -ArenaThickness * 0.5f, 0f);
            floor.transform.localScale = new Vector3(ArenaSize, ArenaThickness, ArenaSize);
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

            float half = ArenaSize * 0.5f;
            float stripWidth = 0.25f;
            CreateFloorTrimStrip(arenaRoot.transform, "FloorEdgeIndicator_North", new Vector3(0f, 0.004f, half - stripWidth * 0.5f), new Vector3(ArenaSize, 0.008f, stripWidth), borderTrimMat);
            CreateFloorTrimStrip(arenaRoot.transform, "FloorEdgeIndicator_South", new Vector3(0f, 0.004f, -half + stripWidth * 0.5f), new Vector3(ArenaSize, 0.008f, stripWidth), borderTrimMat);
            CreateFloorTrimStrip(arenaRoot.transform, "FloorEdgeIndicator_East", new Vector3(half - stripWidth * 0.5f, 0.004f, 0f), new Vector3(stripWidth, 0.008f, ArenaSize), borderTrimMat);
            CreateFloorTrimStrip(arenaRoot.transform, "FloorEdgeIndicator_West", new Vector3(-half + stripWidth * 0.5f, 0.004f, 0f), new Vector3(stripWidth, 0.008f, ArenaSize), borderTrimMat);

            GameObject wallsRoot = new GameObject("AirWalls");
            wallsRoot.transform.SetParent(arenaRoot.transform, false);

            float wallOffset = half + AirWallThickness * 0.5f;
            float wallCenterY = AirWallHeight * 0.5f - 1f;
            float spanLength = ArenaSize + AirWallThickness * 2f;

            CreateInvisibleAirWall(wallsRoot.transform, "AirWall_North", new Vector3(0f, wallCenterY, wallOffset), new Vector3(spanLength, AirWallHeight, AirWallThickness));
            CreateInvisibleAirWall(wallsRoot.transform, "AirWall_South", new Vector3(0f, wallCenterY, -wallOffset), new Vector3(spanLength, AirWallHeight, AirWallThickness));
            CreateInvisibleAirWall(wallsRoot.transform, "AirWall_East", new Vector3(wallOffset, wallCenterY, 0f), new Vector3(AirWallThickness, AirWallHeight, spanLength));
            CreateInvisibleAirWall(wallsRoot.transform, "AirWall_West", new Vector3(-wallOffset, wallCenterY, 0f), new Vector3(AirWallThickness, AirWallHeight, spanLength));
        }

        private static void CreateFloorTrimStrip(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = name;
            strip.transform.SetParent(parent, false);
            strip.transform.position = pos;
            strip.transform.localScale = scale;
            strip.GetComponent<MeshRenderer>().sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(strip.GetComponent<Collider>());
        }

        private static void CreateInvisibleAirWall(Transform parent, string name, Vector3 center, Vector3 size)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.position = center;
            BoxCollider col = wall.AddComponent<BoxCollider>();
            col.size = size;
        }

        private static ActionCharacterController BuildPlayer(
            Material darkMat,
            Material crimsonMat,
            Material lightMat,
            Material visorMat,
            Material trailMat,
            Material badgeGoldMat)
        {
            GameObject playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(0f, 0f, -4.2f);

            CharacterController cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.76f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.88f, 0f);
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.04f;
            cc.minMoveDistance = 0f;

            ActionCharacterController controller = playerGo.AddComponent<ActionCharacterController>();
            CharacterVisualBuilder.BuildVisualHierarchy(controller, darkMat, crimsonMat, lightMat, visorMat, trailMat, badgeGoldMat);

            return controller;
        }

        private static Material CreateFloorGridMaterial()
        {
            string texAssetPath = TexturesDir + "/ArenaGrid.png";
            Texture2D tex = CharacterVisualBuilder.GenerateCheckerGridTexture();

            byte[] pngBytes = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(texAssetPath, pngBytes);
            AssetDatabase.ImportAsset(texAssetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(texAssetPath) as TextureImporter;
            if (importer != null)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }

            Texture2D importedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texAssetPath);

            string matPath = MaterialsDir + "/ArenaFloor.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, matPath);
            }

            mat.mainTexture = importedTex;
            mat.mainTextureScale = new Vector2(ArenaSize / 4f, ArenaSize / 4f);
            mat.SetFloat("_Glossiness", 0.25f);
            mat.SetFloat("_Metallic", 0.05f);
            EditorUtility.SetDirty(mat);

            return mat;
        }

        private static Material CreateSolidMaterial(string fileName, Color albedo, float metallic, float smoothness, bool emissive)
        {
            string matPath = MaterialsDir + "/" + fileName;
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, matPath);
            }

            mat.color = albedo;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);

            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", albedo * 0.8f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTrailMaterial()
        {
            string matPath = MaterialsDir + "/DashTrail.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static void VerifySceneInternal()
        {
            Scene opened = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!opened.IsValid())
                throw new Exception("Failed to open saved SampleScene.");

            if (GameObject.Find("SquareFloor") == null)
                throw new Exception("SquareFloor missing.");
            if (UnityEngine.Object.FindObjectOfType<ActionCharacterController>() == null)
                throw new Exception("ActionCharacterController missing.");
            if (UnityEngine.Object.FindObjectOfType<EnemyDummyController>() == null)
                throw new Exception("EnemyDummyController missing.");
            if (UnityEngine.Object.FindObjectOfType<StaminaWheelUI>() == null)
                throw new Exception("StaminaWheelUI missing.");
            if (UnityEngine.Object.FindObjectOfType<OverheadComboUI>() == null)
                throw new Exception("OverheadComboUI missing.");
        }
    }
}
