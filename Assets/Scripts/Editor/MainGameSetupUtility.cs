using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LaunchYourCar.Audio;
using LaunchYourCar.Camera;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;
using LaunchYourCar.Gameplay;
using LaunchYourCar.Input;
using LaunchYourCar.Services;
using LaunchYourCar.UI;
using LaunchYourCar.Vehicle;
using LaunchYourCar.World;

namespace LaunchYourCar.Editor
{
    public static class MainGameSetupUtility
    {
        private const string SoRoot = "Assets/ScriptableObjects";
        private const string EventsDir = SoRoot + "/Events";
        private const string ConfigsDir = SoRoot + "/Configs";
        private const string ChunksDir = SoRoot + "/Chunks";
        private const string MainScenePath = "Assets/Scenes/MainGame.unity";

        [MenuItem("Tools/Launch Your Car/Wire Existing MainGame Scene")]
        public static void WireExistingMainGameScene()
        {
            if (!File.Exists(MainScenePath))
            {
                Debug.LogError($"[MainGameSetupUtility] Scene not found at {MainScenePath}");
                return;
            }

            // Open target scene BEFORE loading ScriptableObject assets so references are not unloaded by OpenScene.
            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            EnsureFolders();

            RunEventsSO runEvents = GetOrCreateAsset<RunEventsSO>($"{EventsDir}/RunEvents.asset");
            EconomyEventsSO economyEvents = GetOrCreateAsset<EconomyEventsSO>($"{EventsDir}/EconomyEvents.asset");
            UIRequestEventsSO uiRequests = GetOrCreateAsset<UIRequestEventsSO>($"{EventsDir}/UIRequestEvents.asset");

            CarConfigSO carConfig = GetOrCreateAsset<CarConfigSO>($"{ConfigsDir}/CarConfig.asset");
            ChargeConfigSO chargeConfig = GetOrCreateAsset<ChargeConfigSO>($"{ConfigsDir}/ChargeConfig.asset");
            EconomyConfigSO economyConfig = GetOrCreateAsset<EconomyConfigSO>($"{ConfigsDir}/EconomyConfig.asset");
            UpgradeCatalogSO upgradeCatalog = GetOrCreateAsset<UpgradeCatalogSO>($"{ConfigsDir}/UpgradeCatalog.asset");
            ZoneCatalogSO zoneCatalog = GetOrCreateAsset<ZoneCatalogSO>($"{ConfigsDir}/ZoneCatalog.asset");
            WorldObjectCatalogSO worldObjectCatalog = GetOrCreateAsset<WorldObjectCatalogSO>($"{ConfigsDir}/WorldObjectCatalog.asset");

            ConfigureUpgradeCatalogIcons(upgradeCatalog);
            ConfigureZoneCatalogPrefabs(zoneCatalog);
            ConfigureWorldPrefabsAndCatalog(worldObjectCatalog);
            ConfigureDistanceSignPrefab();

            ChunkDefinitionSO[] chunks = CreateDefaultChunks();
            AssetDatabase.SaveAssets();

            // Remove static ArtShowcase display groups & any previous runtime setup to stay idempotent.
            string[] objectsToRemove =
            {
                "--- 3-BIOME TEST TRACK ---",
                "--- WORLD OBJECTS SHOWCASE ---",
                "--- VEHICLES ---",
                "GameSystems",
                "PF_StarterTruck",
                "PF_UI_CanvasRoot",
                "EventSystem"
            };

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                for (int r = 0; r < objectsToRemove.Length; r++)
                {
                    if (roots[i].name == objectsToRemove[r])
                    {
                        Object.DestroyImmediate(roots[i]);
                        break;
                    }
                }
            }

            // Reuse existing Main Camera (preserves URP UniversalAdditionalCameraData & ArtShowcase setup).
            GameObject camGo = GameObject.Find("Main Camera");
            UnityEngine.Camera cam;
            if (camGo == null)
            {
                camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<UnityEngine.Camera>();
                camGo.AddComponent<AudioListener>();
            }
            else
            {
                cam = camGo.GetComponent<UnityEngine.Camera>();
                if (cam == null) cam = camGo.AddComponent<UnityEngine.Camera>();
                if (camGo.GetComponent<AudioListener>() == null) camGo.AddComponent<AudioListener>();
            }
            // Align camera far clip with visible chunk horizon (QA O-2).
            if (cam.farClipPlane < 450f) cam.farClipPlane = 450f;

            FollowCameraController followCam = camGo.GetComponent<FollowCameraController>();
            if (followCam == null) followCam = camGo.AddComponent<FollowCameraController>();

            // EventSystem (Input System)
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // GameSystems
            GameObject systemsGo = new GameObject("GameSystems");
            GameStateMachine stateMachine = systemsGo.AddComponent<GameStateMachine>();
            UpgradeManager upgradeManager = systemsGo.AddComponent<UpgradeManager>();
            RunEconomyTracker economyTracker = systemsGo.AddComponent<RunEconomyTracker>();
            GameplayInputReader inputReader = systemsGo.AddComponent<GameplayInputReader>();
            ChargeController chargeController = systemsGo.AddComponent<ChargeController>();
            MockRewardedAdService mockAdService = systemsGo.AddComponent<MockRewardedAdService>();
            ZoneTracker zoneTracker = systemsGo.AddComponent<ZoneTracker>();
            WorldChunkSpawner chunkSpawner = systemsGo.AddComponent<WorldChunkSpawner>();
            AudioManager audioManager = systemsGo.AddComponent<AudioManager>();
            HapticsService hapticsService = systemsGo.AddComponent<HapticsService>();

            // Vehicle (PF_StarterTruck)
            GameObject truckPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Vehicle/PF_StarterTruck.prefab");
            GameObject truckGo = (GameObject)PrefabUtility.InstantiatePrefab(truckPrefab);
            truckGo.name = "PF_StarterTruck";
            truckGo.transform.position = Vector3.zero;

            Rigidbody rb = truckGo.GetComponent<Rigidbody>();
            if (rb == null) rb = truckGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            CarController carController = truckGo.GetComponent<CarController>();
            if (carController == null) carController = truckGo.AddComponent<CarController>();
            CarVisualsController carVisuals = truckGo.GetComponent<CarVisualsController>();
            if (carVisuals == null) carVisuals = truckGo.AddComponent<CarVisualsController>();
            if (truckGo.GetComponent<CarTriggerSensor>() == null) truckGo.AddComponent<CarTriggerSensor>();

            WireCarVisuals(carVisuals, truckGo, carController, runEvents, economyEvents);

            // Keep existing Ocean_Plane and SKY CLOUDS from ArtShowcase and make them follow car Z.
            GameObject oceanGo = GameObject.Find("Ocean_Plane");
            if (oceanGo != null)
            {
                Collider oceanCol = oceanGo.GetComponent<Collider>();
                if (oceanCol != null) Object.DestroyImmediate(oceanCol);
                FollowZTarget oceanFollow = oceanGo.GetComponent<FollowZTarget>();
                if (oceanFollow == null) oceanFollow = oceanGo.AddComponent<FollowZTarget>();
                SetField(oceanFollow, "target", truckGo.transform);
                SetField(oceanFollow, "zOffset", oceanGo.transform.position.z);
            }

            GameObject cloudsGo = GameObject.Find("--- SKY CLOUDS ---");
            if (cloudsGo != null)
            {
                FollowZTarget cloudsFollow = cloudsGo.GetComponent<FollowZTarget>();
                if (cloudsFollow == null) cloudsFollow = cloudsGo.AddComponent<FollowZTarget>();
                SetField(cloudsFollow, "target", truckGo.transform);
                SetField(cloudsFollow, "zOffset", cloudsGo.transform.position.z);
            }

            // Wire GameSystems
            SetField(upgradeManager, "carConfig", carConfig);
            SetField(upgradeManager, "chargeConfig", chargeConfig);
            SetField(upgradeManager, "upgradeCatalog", upgradeCatalog);
            SetField(upgradeManager, "economyEvents", economyEvents);
            SetField(upgradeManager, "uiRequests", uiRequests);

            SetField(economyTracker, "upgradeManager", upgradeManager);
            SetField(economyTracker, "economyConfig", economyConfig);
            SetField(economyTracker, "chargeConfig", chargeConfig);
            SetField(economyTracker, "runEvents", runEvents);
            SetField(economyTracker, "economyEvents", economyEvents);

            SetField(stateMachine, "economyTracker", economyTracker);
            SetField(stateMachine, "runEvents", runEvents);
            SetField(stateMachine, "uiRequests", uiRequests);

            SetField(chargeController, "chargeConfig", chargeConfig);
            SetField(chargeController, "upgradeManager", upgradeManager);
            SetField(chargeController, "inputReader", inputReader);
            SetField(chargeController, "runEvents", runEvents);

            SetField(carController, "carConfig", carConfig);
            SetField(carController, "economyConfig", economyConfig);
            SetField(carController, "stateMachine", stateMachine);
            SetField(carController, "upgradeManager", upgradeManager);
            SetField(carController, "inputReader", inputReader);
            SetField(carController, "rewardedAdServiceComponent", mockAdService);
            SetField(carController, "runEvents", runEvents);
            SetField(carController, "economyEvents", economyEvents);
            SetField(carController, "uiRequests", uiRequests);

            SetField(followCam, "carController", carController);
            SetField(followCam, "targetCamera", cam);
            SetField(followCam, "runEvents", runEvents);

            SetField(zoneTracker, "zoneCatalog", zoneCatalog);
            SetField(zoneTracker, "carController", carController);
            SetField(zoneTracker, "runEvents", runEvents);

            SetField(chunkSpawner, "zoneCatalog", zoneCatalog);
            SetField(chunkSpawner, "worldObjectCatalog", worldObjectCatalog);
            SetObjectArrayField(chunkSpawner, "chunkDefinitions", chunks);
            GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/World/PF_DistanceSign.prefab");
            SetField(chunkSpawner, "distanceSignPrefab", signPrefab);
            SetField(chunkSpawner, "carTransform", truckGo.transform);
            SetField(chunkSpawner, "runEvents", runEvents);

            // Wire AudioManager & HapticsService
            AudioMixer mainMixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/Mixer/MainAudioMixer.mixer");
            AudioEventCatalogSO audioCatalog = AudioCatalogSyncUtility.SyncAudioCatalog();
            SetField(audioManager, "mainMixer", mainMixer);
            SetField(audioManager, "catalog", audioCatalog);
            SetField(audioManager, "upgradeManager", upgradeManager);
            SetField(audioManager, "carController", carController);
            SetField(audioManager, "runEvents", runEvents);
            SetField(audioManager, "economyEvents", economyEvents);
            SetField(audioManager, "uiRequests", uiRequests);

            SetField(hapticsService, "upgradeManager", upgradeManager);
            SetField(hapticsService, "runEvents", runEvents);
            SetField(hapticsService, "uiRequests", uiRequests);

            BuildAndWireUI(runEvents, economyEvents, uiRequests, upgradeManager, carController);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AddSceneToBuildSettings(MainScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[MainGameSetupUtility] Existing MainGame.unity (based on ArtShowcase) wired successfully.");
        }

        [MenuItem("Tools/Launch Your Car/Build Assets and MainGame Scene")]
        public static void BuildAll()
        {
            EnsureFolders();

            RunEventsSO runEvents = GetOrCreateAsset<RunEventsSO>($"{EventsDir}/RunEvents.asset");
            EconomyEventsSO economyEvents = GetOrCreateAsset<EconomyEventsSO>($"{EventsDir}/EconomyEvents.asset");
            UIRequestEventsSO uiRequests = GetOrCreateAsset<UIRequestEventsSO>($"{EventsDir}/UIRequestEvents.asset");

            CarConfigSO carConfig = GetOrCreateAsset<CarConfigSO>($"{ConfigsDir}/CarConfig.asset");
            ChargeConfigSO chargeConfig = GetOrCreateAsset<ChargeConfigSO>($"{ConfigsDir}/ChargeConfig.asset");
            EconomyConfigSO economyConfig = GetOrCreateAsset<EconomyConfigSO>($"{ConfigsDir}/EconomyConfig.asset");
            UpgradeCatalogSO upgradeCatalog = GetOrCreateAsset<UpgradeCatalogSO>($"{ConfigsDir}/UpgradeCatalog.asset");
            ZoneCatalogSO zoneCatalog = GetOrCreateAsset<ZoneCatalogSO>($"{ConfigsDir}/ZoneCatalog.asset");
            WorldObjectCatalogSO worldObjectCatalog = GetOrCreateAsset<WorldObjectCatalogSO>($"{ConfigsDir}/WorldObjectCatalog.asset");

            ConfigureUpgradeCatalogIcons(upgradeCatalog);
            ConfigureZoneCatalogPrefabs(zoneCatalog);
            ConfigureWorldPrefabsAndCatalog(worldObjectCatalog);
            ConfigureDistanceSignPrefab();

            ChunkDefinitionSO[] chunks = CreateDefaultChunks();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            BuildMainGameScene(
                runEvents,
                economyEvents,
                uiRequests,
                carConfig,
                chargeConfig,
                economyConfig,
                upgradeCatalog,
                zoneCatalog,
                worldObjectCatalog,
                chunks);

            AddSceneToBuildSettings(MainScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[MainGameSetupUtility] All ScriptableObjects and MainGame.unity built and wired successfully.");
        }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets", "ScriptableObjects");
            CreateFolderIfMissing(SoRoot, "Events");
            CreateFolderIfMissing(SoRoot, "Configs");
            CreateFolderIfMissing(SoRoot, "Chunks");
        }

        private static void CreateFolderIfMissing(string parent, string name)
        {
            string full = $"{parent}/{name}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void ConfigureUpgradeCatalogIcons(UpgradeCatalogSO catalog)
        {
            var iconMap = new Dictionary<string, string>
            {
                { "fuel", "Assets/Art/UI/Icons/ICON_FuelCan.png" },
                { "speed", "Assets/Art/UI/Icons/ICON_Speedometer.png" },
                { "income", "Assets/Art/UI/Icons/ICON_Coin.png" },
                { "launch", "Assets/Art/UI/Icons/ICON_Launch.png" },
                { "wings", "Assets/Art/UI/Icons/ICON_Wings.png" },
                { "big_tires", "Assets/Art/UI/Icons/ICON_BigTire.png" },
                { "nitro", "Assets/Art/UI/Icons/ICON_NitroFlame.png" }
            };

            SerializedObject so = new SerializedObject(catalog);
            SerializedProperty list = so.FindProperty("upgrades");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                string id = item.FindPropertyRelative("id").stringValue;
                if (iconMap.TryGetValue(id, out string spritePath))
                {
                    Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                    item.FindPropertyRelative("icon").objectReferenceValue = sp;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static void ConfigureZoneCatalogPrefabs(ZoneCatalogSO catalog)
        {
            var chunkMap = new Dictionary<string, string>
            {
                { "meadow", "Assets/Art/Prefabs/Environment/PF_Chunk_Meadow_100m.prefab" },
                { "desert", "Assets/Art/Prefabs/Environment/PF_Chunk_Desert_100m.prefab" },
                { "snow", "Assets/Art/Prefabs/Environment/PF_Chunk_Snow_100m.prefab" }
            };

            SerializedObject so = new SerializedObject(catalog);
            SerializedProperty list = so.FindProperty("zones");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                string id = item.FindPropertyRelative("id").stringValue;
                if (chunkMap.TryGetValue(id, out string prefabPath))
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    item.FindPropertyRelative("roadChunkPrefab").objectReferenceValue = prefab;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static void ConfigureWorldPrefabsAndCatalog(WorldObjectCatalogSO catalog)
        {
            var prefabMap = new Dictionary<string, string>
            {
                { "cone", "Assets/Art/Prefabs/World/PF_Cone.prefab" },
                { "crate", "Assets/Art/Prefabs/World/PF_Crate.prefab" },
                { "wall_low", "Assets/Art/Prefabs/World/PF_WallLow.prefab" },
                { "ramp_small", "Assets/Art/Prefabs/World/PF_RampSmall.prefab" },
                { "ramp_big", "Assets/Art/Prefabs/World/PF_RampBig.prefab" },
                { "boost_pad", "Assets/Art/Prefabs/World/PF_BoostPad.prefab" },
                { "launch_station", "Assets/Art/Prefabs/World/PF_LaunchStation.prefab" },
                { "fuel_can", "Assets/Art/Prefabs/World/PF_FuelCan.prefab" },
                { "coin", "Assets/Art/Prefabs/World/PF_Coin.prefab" }
            };

            foreach (var kvp in prefabMap)
            {
                if (!File.Exists(kvp.Value)) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(kvp.Value);
                WorldInteractable wi = root.GetComponent<WorldInteractable>();
                if (wi == null) wi = root.AddComponent<WorldInteractable>();

                SerializedObject wiSo = new SerializedObject(wi);
                wiSo.FindProperty("objectId").stringValue = kvp.Key;
                ParticleSystem impactPs = root.GetComponentInChildren<ParticleSystem>(true);
                if (impactPs != null)
                {
                    wiSo.FindProperty("impactVfx").objectReferenceValue = impactPs;
                }
                wiSo.ApplyModifiedPropertiesWithoutUndo();

                // Ensure all colliders on interactable prefabs are triggers for kinematic arcade driving.
                Collider[] cols = root.GetComponentsInChildren<Collider>(true);
                for (int c = 0; c < cols.Length; c++)
                {
                    cols[c].isTrigger = true;
                }

                PrefabUtility.SaveAsPrefabAsset(root, kvp.Value);
                PrefabUtility.UnloadPrefabContents(root);
            }

            SerializedObject so = new SerializedObject(catalog);
            SerializedProperty list = so.FindProperty("objects");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                string id = item.FindPropertyRelative("id").stringValue;
                if (prefabMap.TryGetValue(id, out string prefabPath))
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    item.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static void ConfigureDistanceSignPrefab()
        {
            const string signPath = "Assets/Art/Prefabs/World/PF_DistanceSign.prefab";
            if (!File.Exists(signPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(signPath);
            if (root.GetComponent<DistanceSignView>() == null)
            {
                root.AddComponent<DistanceSignView>();
            }
            PrefabUtility.SaveAsPrefabAsset(root, signPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static ChunkDefinitionSO[] CreateDefaultChunks()
        {
            var result = new List<ChunkDefinitionSO>();

            result.Add(CreateOrUpdateChunk("Chunk_Easy_01", ChunkDifficulty.Easy, new[]
            {
                Place("coin", 0f, 18f, 0.8f),
                Place("coin", 0f, 24f, 0.8f),
                Place("coin", 0f, 30f, 0.8f),
                Place("cone", -3.2f, 48f, 0f),
                Place("boost_pad", 2.2f, 65f, 0f),
                Place("fuel_can", 2.2f, 82f, 0.8f)
            }));

            result.Add(CreateOrUpdateChunk("Chunk_Easy_02", ChunkDifficulty.Easy, new[]
            {
                Place("ramp_small", 0f, 22f, 0f),
                Place("coin", 0f, 36f, 2.2f),
                Place("coin", 0f, 42f, 2.6f),
                Place("coin", 0f, 48f, 2.0f),
                Place("cone", 3.5f, 68f, 0f),
                Place("crate", -3.2f, 84f, 0f)
            }));

            result.Add(CreateOrUpdateChunk("Chunk_Easy_03", ChunkDifficulty.Easy, new[]
            {
                Place("coin", -2.5f, 16f, 0.8f),
                Place("coin", -2.5f, 22f, 0.8f),
                Place("coin", -2.5f, 28f, 0.8f),
                Place("crate", 2.4f, 42f, 0f),
                Place("fuel_can", -2.5f, 58f, 0.8f),
                Place("ramp_small", 2.2f, 76f, 0f)
            }));

            result.Add(CreateOrUpdateChunk("Chunk_Mid_01", ChunkDifficulty.Mid, new[]
            {
                Place("crate", -2.8f, 18f, 0f),
                Place("crate", 2.8f, 18f, 0f),
                Place("boost_pad", 0f, 35f, 0f),
                Place("ramp_big", 0f, 52f, 0f),
                Place("coin", 0f, 68f, 4.0f),
                Place("coin", 0f, 75f, 4.4f),
                Place("fuel_can", -3.0f, 88f, 0.8f)
            }));

            result.Add(CreateOrUpdateChunk("Chunk_Mid_02", ChunkDifficulty.Mid, new[]
            {
                Place("wall_low", -2.5f, 22f, 0f),
                Place("coin", 3.2f, 20f, 0.8f),
                Place("coin", 3.2f, 26f, 0.8f),
                Place("cone", 3.2f, 46f, 0f),
                Place("wall_low", 2.5f, 62f, 0f),
                Place("boost_pad", -2.8f, 78f, 0f),
                Place("fuel_can", -2.8f, 90f, 0.8f)
            }));

            result.Add(CreateOrUpdateChunk("Chunk_Mid_03", ChunkDifficulty.Mid, new[]
            {
                Place("launch_station", 0f, 24f, 0f),
                Place("coin", 0f, 46f, 4.5f),
                Place("coin", 0f, 54f, 5.0f),
                Place("coin", 0f, 62f, 4.2f),
                Place("crate", -3.2f, 80f, 0f),
                Place("cone", 2.6f, 88f, 0f)
            }));

            result.Add(CreateOrUpdateChunk("Chunk_Hard_01", ChunkDifficulty.Hard, new[]
            {
                Place("wall_low", 0f, 18f, 0f),
                Place("crate", -3.8f, 34f, 0f),
                Place("crate", 3.8f, 34f, 0f),
                Place("boost_pad", 0f, 48f, 0f),
                Place("wall_low", -2.4f, 68f, 0f),
                Place("wall_low", 2.8f, 84f, 0f),
                Place("fuel_can", -3.2f, 92f, 0.8f)
            }));

            result.Add(CreateOrUpdateChunk("Chunk_Hard_02", ChunkDifficulty.Hard, new[]
            {
                Place("ramp_big", -2.6f, 20f, 0f),
                Place("wall_low", 2.6f, 26f, 0f),
                Place("coin", -2.6f, 38f, 4.0f),
                Place("coin", -2.6f, 45f, 4.3f),
                Place("crate", 0f, 60f, 0f),
                Place("launch_station", 2.4f, 74f, 0f),
                Place("cone", -3.0f, 90f, 0f)
            }));

            result.Add(CreateOrUpdateChunk("Chunk_Hard_03", ChunkDifficulty.Hard, new[]
            {
                Place("cone", -3.2f, 16f, 0f),
                Place("crate", 0f, 26f, 0f),
                Place("wall_low", 2.6f, 42f, 0f),
                Place("boost_pad", -2.8f, 54f, 0f),
                Place("ramp_big", -2.8f, 66f, 0f),
                Place("fuel_can", 2.8f, 82f, 0.8f),
                Place("wall_low", -1.8f, 92f, 0f)
            }));

            return result.ToArray();
        }

        private static ChunkObjectPlacement Place(string id, float x, float z, float y)
        {
            return new ChunkObjectPlacement
            {
                objectId = id,
                localX = x,
                localY = y,
                localZ = z,
                yawDegrees = 0f
            };
        }

        private static ChunkDefinitionSO CreateOrUpdateChunk(string id, ChunkDifficulty difficulty, ChunkObjectPlacement[] placements)
        {
            ChunkDefinitionSO asset = GetOrCreateAsset<ChunkDefinitionSO>($"{ChunksDir}/{id}.asset");
            SerializedObject so = new SerializedObject(asset);
            so.FindProperty("chunkId").stringValue = id;
            so.FindProperty("difficulty").enumValueIndex = (int)difficulty;
            so.FindProperty("lengthMeters").floatValue = 100f;

            SerializedProperty list = so.FindProperty("placements");
            list.arraySize = placements.Length;
            for (int i = 0; i < placements.Length; i++)
            {
                SerializedProperty el = list.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("objectId").stringValue = placements[i].objectId;
                el.FindPropertyRelative("localX").floatValue = placements[i].localX;
                el.FindPropertyRelative("localY").floatValue = placements[i].localY;
                el.FindPropertyRelative("localZ").floatValue = placements[i].localZ;
                el.FindPropertyRelative("yawDegrees").floatValue = placements[i].yawDegrees;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void BuildMainGameScene(
            RunEventsSO runEvents,
            EconomyEventsSO economyEvents,
            UIRequestEventsSO uiRequests,
            CarConfigSO carConfig,
            ChargeConfigSO chargeConfig,
            EconomyConfigSO economyConfig,
            UpgradeCatalogSO upgradeCatalog,
            ZoneCatalogSO zoneCatalog,
            WorldObjectCatalogSO worldObjectCatalog,
            ChunkDefinitionSO[] chunks)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Art Bible §2 & §3: Lighting, sky horizon, fog.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = HexColor("#B8D8F0");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = HexColor("#D8F0FF");
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 380f;

            GameObject lightGo = new GameObject("Directional Light");
            Light sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = HexColor("#FFF8EB");
            sun.shadows = LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject volumeGo = new GameObject("Global Volume");
            Volume volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DefaultVolumeProfile.asset");
            if (profile != null) volume.sharedProfile = profile;

            // Main Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = HexColor("#6CC4F2");
            cam.fieldOfView = 58f;
            cam.farClipPlane = 500f;
            camGo.AddComponent<AudioListener>();
            FollowCameraController followCam = camGo.AddComponent<FollowCameraController>();

            // EventSystem (Input System)
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // GameSystems
            GameObject systemsGo = new GameObject("GameSystems");
            GameStateMachine stateMachine = systemsGo.AddComponent<GameStateMachine>();
            UpgradeManager upgradeManager = systemsGo.AddComponent<UpgradeManager>();
            RunEconomyTracker economyTracker = systemsGo.AddComponent<RunEconomyTracker>();
            GameplayInputReader inputReader = systemsGo.AddComponent<GameplayInputReader>();
            ChargeController chargeController = systemsGo.AddComponent<ChargeController>();
            MockRewardedAdService mockAdService = systemsGo.AddComponent<MockRewardedAdService>();
            ZoneTracker zoneTracker = systemsGo.AddComponent<ZoneTracker>();
            WorldChunkSpawner chunkSpawner = systemsGo.AddComponent<WorldChunkSpawner>();
            AudioManager audioManager = systemsGo.AddComponent<AudioManager>();
            HapticsService hapticsService = systemsGo.AddComponent<HapticsService>();

            // Vehicle (PF_StarterTruck)
            GameObject truckPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Vehicle/PF_StarterTruck.prefab");
            GameObject truckGo = (GameObject)PrefabUtility.InstantiatePrefab(truckPrefab);
            truckGo.name = "PF_StarterTruck";
            truckGo.transform.position = Vector3.zero;

            Rigidbody rb = truckGo.GetComponent<Rigidbody>();
            if (rb == null) rb = truckGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            CarController carController = truckGo.GetComponent<CarController>();
            if (carController == null) carController = truckGo.AddComponent<CarController>();
            CarVisualsController carVisuals = truckGo.GetComponent<CarVisualsController>();
            if (carVisuals == null) carVisuals = truckGo.AddComponent<CarVisualsController>();
            if (truckGo.GetComponent<CarTriggerSensor>() == null) truckGo.AddComponent<CarTriggerSensor>();

            WireCarVisuals(carVisuals, truckGo, carController, runEvents, economyEvents);

            // Ocean Plane
            GameObject oceanGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            oceanGo.name = "Ocean_Plane";
            Object.DestroyImmediate(oceanGo.GetComponent<Collider>());
            oceanGo.transform.position = new Vector3(0f, -2.5f, 150f);
            oceanGo.transform.localScale = new Vector3(60f, 1f, 80f);
            Material waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/MAT_Water_Stylized.mat");
            if (waterMat != null) oceanGo.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            FollowZTarget oceanFollow = oceanGo.AddComponent<FollowZTarget>();
            SetField(oceanFollow, "target", truckGo.transform);
            SetField(oceanFollow, "zOffset", 150f);

            // Wire GameSystems
            SetField(upgradeManager, "carConfig", carConfig);
            SetField(upgradeManager, "chargeConfig", chargeConfig);
            SetField(upgradeManager, "upgradeCatalog", upgradeCatalog);
            SetField(upgradeManager, "economyEvents", economyEvents);
            SetField(upgradeManager, "uiRequests", uiRequests);

            SetField(economyTracker, "upgradeManager", upgradeManager);
            SetField(economyTracker, "economyConfig", economyConfig);
            SetField(economyTracker, "chargeConfig", chargeConfig);
            SetField(economyTracker, "runEvents", runEvents);
            SetField(economyTracker, "economyEvents", economyEvents);

            SetField(stateMachine, "economyTracker", economyTracker);
            SetField(stateMachine, "runEvents", runEvents);
            SetField(stateMachine, "uiRequests", uiRequests);

            SetField(chargeController, "chargeConfig", chargeConfig);
            SetField(chargeController, "upgradeManager", upgradeManager);
            SetField(chargeController, "inputReader", inputReader);
            SetField(chargeController, "runEvents", runEvents);

            SetField(carController, "carConfig", carConfig);
            SetField(carController, "economyConfig", economyConfig);
            SetField(carController, "stateMachine", stateMachine);
            SetField(carController, "upgradeManager", upgradeManager);
            SetField(carController, "inputReader", inputReader);
            SetField(carController, "rewardedAdServiceComponent", mockAdService);
            SetField(carController, "runEvents", runEvents);
            SetField(carController, "economyEvents", economyEvents);
            SetField(carController, "uiRequests", uiRequests);

            SetField(followCam, "carController", carController);
            SetField(followCam, "targetCamera", cam);
            SetField(followCam, "runEvents", runEvents);

            SetField(zoneTracker, "zoneCatalog", zoneCatalog);
            SetField(zoneTracker, "carController", carController);
            SetField(zoneTracker, "runEvents", runEvents);

            SetField(chunkSpawner, "zoneCatalog", zoneCatalog);
            SetField(chunkSpawner, "worldObjectCatalog", worldObjectCatalog);
            SetObjectArrayField(chunkSpawner, "chunkDefinitions", chunks);
            GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/World/PF_DistanceSign.prefab");
            SetField(chunkSpawner, "distanceSignPrefab", signPrefab);
            SetField(chunkSpawner, "carTransform", truckGo.transform);
            SetField(chunkSpawner, "runEvents", runEvents);

            // UI Setup
            BuildAndWireUI(runEvents, economyEvents, uiRequests, upgradeManager, carController);

            EditorSceneManager.SaveScene(scene, MainScenePath);
        }

        private static void WireCarVisuals(
            CarVisualsController visuals,
            GameObject truckGo,
            CarController carController,
            RunEventsSO runEvents,
            EconomyEventsSO economyEvents)
        {
            SetField(visuals, "carController", carController);
            SetField(visuals, "bodyTransform", truckGo.transform.Find("Body"));
            SetField(visuals, "blobShadowTransform", truckGo.transform.Find("BlobShadow"));

            var wheels = new Object[]
            {
                truckGo.transform.Find("Wheel_FL"),
                truckGo.transform.Find("Wheel_FR"),
                truckGo.transform.Find("Wheel_RL"),
                truckGo.transform.Find("Wheel_RR")
            };
            SetObjectArrayField(visuals, "wheelTransforms", wheels);

            Transform wingL = truckGo.transform.Find("Slot_Wing_L");
            Transform wingR = truckGo.transform.Find("Slot_Wing_R");
            Transform nitroL = truckGo.transform.Find("Slot_Nitro_L");
            Transform nitroR = truckGo.transform.Find("Slot_Nitro_R");

            if (wingL != null) SetField(visuals, "wingLeft", wingL.gameObject);
            if (wingR != null) SetField(visuals, "wingRight", wingR.gameObject);
            if (nitroL != null) SetField(visuals, "nitroLeft", nitroL.gameObject);
            if (nitroR != null) SetField(visuals, "nitroRight", nitroR.gameObject);

            Mesh stockWheel = LoadMeshFromFbx("Assets/Art/Models/Vehicle/wheel_stock.fbx");
            Mesh bigWheel = LoadMeshFromFbx("Assets/Art/Models/Vehicle/wheel_big.fbx");
            SetField(visuals, "stockWheelMesh", stockWheel);
            SetField(visuals, "bigWheelMesh", bigWheel);
            // Wire VFX children placed by Technical/3D Artist on PF_StarterTruck.
            SetField(visuals, "exhaustSmokeVfx", FindDeepComp<ParticleSystem>(truckGo.transform, "VFX_ExhaustSmoke"));
            SetField(visuals, "nitroFlameLeftVfx", FindDeepComp<ParticleSystem>(truckGo.transform, "VFX_NitroFlame_L"));
            SetField(visuals, "nitroFlameRightVfx", FindDeepComp<ParticleSystem>(truckGo.transform, "VFX_NitroFlame_R"));
            SetField(visuals, "landingDustVfx", FindDeepComp<ParticleSystem>(truckGo.transform, "VFX_LandingDust"));

            SetField(visuals, "runEvents", runEvents);
            SetField(visuals, "economyEvents", economyEvents);
        }

        private static void BuildAndWireUI(
            RunEventsSO runEvents,
            EconomyEventsSO economyEvents,
            UIRequestEventsSO uiRequests,
            UpgradeManager upgradeManager,
            CarController carController)
        {
            GameObject rootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/UI/PF_UI_CanvasRoot.prefab");
            GameObject uiRootGo = (GameObject)PrefabUtility.InstantiatePrefab(rootPrefab);
            uiRootGo.name = "PF_UI_CanvasRoot";

            Transform hudSafeArea = uiRootGo.transform.Find("Canvas_HUD/SafeArea");
            Transform canvasMenu = uiRootGo.transform.Find("Canvas_Menu");
            Transform canvasOverlay = uiRootGo.transform.Find("Canvas_Overlay");

            if (hudSafeArea != null && hudSafeArea.GetComponent<SafeAreaFitter>() == null)
            {
                hudSafeArea.gameObject.AddComponent<SafeAreaFitter>();
            }

            // Reuse existing nested screens inside PF_UI_CanvasRoot instead of instantiating duplicates (QA K-1).
            GameObject garageGo = FindOrInstantiateUI(canvasMenu, "Screen_Garage", "Assets/Art/Prefabs/UI/PF_Screen_Garage.prefab");
            GameObject chargeGo = FindOrInstantiateUI(hudSafeArea, "HUD_Charge", "Assets/Art/Prefabs/UI/PF_HUD_Charge.prefab");
            GameObject drivingGo = FindOrInstantiateUI(hudSafeArea, "HUD_Driving", "Assets/Art/Prefabs/UI/PF_HUD_Driving.prefab");
            GameObject pauseGo = FindOrInstantiateUI(canvasMenu, "Modal_Pause", "Assets/Art/Prefabs/UI/PF_Modal_Pause.prefab");
            GameObject resultsGo = FindOrInstantiateUI(canvasMenu, "Modal_Results", "Assets/Art/Prefabs/UI/PF_Modal_Results.prefab");

            AttachSafeAreaAndButtonFeedback(uiRootGo);

            // Wire GarageView
            GarageView garageView = GetOrAdd<GarageView>(garageGo);
            SetField(garageView, "upgradeManager", upgradeManager);
            SetField(garageView, "economyEvents", economyEvents);
            SetField(garageView, "uiRequests", uiRequests);
            SetField(garageView, "totalCoinsText", FindComp<TMP_Text>(garageGo, "SafeArea/TopBar/CoinBadge/TXT_TotalCoins"));
            SetField(garageView, "bestDistanceText", FindComp<TMP_Text>(garageGo, "SafeArea/TopBar/BestBadge/TXT_BestDistance"));
            SetField(garageView, "launchButton", FindComp<Button>(garageGo, "SafeArea/BTN_Launch"));
            SetField(garageView, "settingsButton", FindComp<Button>(garageGo, "SafeArea/TopBar/BTN_Settings"));

            var cardMap = new (string cardName, string upgradeId)[]
            {
                ("Card_Fuel", "fuel"),
                ("Card_Speed", "speed"),
                ("Card_Income", "income"),
                ("Card_Launch", "launch"),
                ("Card_Wings", "wings"),
                ("Card_BigTires", "big_tires"),
                ("Card_Nitro", "nitro")
            };

            var cardViews = new List<Object>();
            Transform content = garageGo.transform.Find("SafeArea/Panel_Upgrades/ScrollView_Upgrades/Viewport/Content");
            if (content != null)
            {
                for (int i = 0; i < cardMap.Length; i++)
                {
                    Transform cardTr = content.Find(cardMap[i].cardName);
                    if (cardTr == null) continue;

                    UpgradeCardView cv = GetOrAdd<UpgradeCardView>(cardTr.gameObject);
                    SetStringField(cv, "upgradeId", cardMap[i].upgradeId);
                    SetField(cv, "iconImage", FindComp<Image>(cardTr.gameObject, "IMG_Icon"));
                    SetField(cv, "nameText", FindComp<TMP_Text>(cardTr.gameObject, "TXT_Name"));
                    SetField(cv, "descText", FindComp<TMP_Text>(cardTr.gameObject, "TXT_Desc"));
                    SetField(cv, "buyButton", FindComp<Button>(cardTr.gameObject, "BTN_Buy"));
                    SetField(cv, "costText", FindComp<TMP_Text>(cardTr.gameObject, "BTN_Buy/TXT_Cost"));
                    Transform coinIcon = cardTr.Find("BTN_Buy/IMG_Coin");
                    if (coinIcon != null) SetField(cv, "coinIconObject", coinIcon.gameObject);
                    cardViews.Add(cv);
                }
            }
            SetObjectArrayField(garageView, "upgradeCards", cardViews.ToArray());

            // Wire ChargeHUDView (QA K-3: bind IMG_Needle with bottom pivot 0.5,0.125 directly).
            ChargeHUDView chargeView = GetOrAdd<ChargeHUDView>(chargeGo);
            SetField(chargeView, "upgradeManager", upgradeManager);
            SetField(chargeView, "runEvents", runEvents);
            SetField(chargeView, "uiRequests", uiRequests);
            RectTransform imgNeedle = FindComp<RectTransform>(chargeGo, "Dynamic_SubCanvas/Needle_Root/IMG_Needle");
            SetField(chargeView, "needleTransform", imgNeedle != null ? imgNeedle : FindComp<RectTransform>(chargeGo, "Dynamic_SubCanvas/Needle_Root"));
            SetField(chargeView, "greenZoneArc", FindComp<Image>(chargeGo, "Static_Layer/Gauge_Static/IMG_Arc_GreenZone"));
            SetField(chargeView, "redZoneArc", FindComp<Image>(chargeGo, "Static_Layer/Gauge_Static/IMG_Arc_RedZone"));
            SetField(chargeView, "greenZoneGlow", FindComp<Image>(chargeGo, "Static_Layer/Gauge_Static/VFX_GreenZoneGlow"));
            SetField(chargeView, "countdownText", FindComp<TMP_Text>(chargeGo, "Dynamic_SubCanvas/TXT_Countdown"));
            Transform hintTr = chargeGo.transform.Find("Static_Layer/TXT_ChargeHint");
            if (hintTr != null) SetField(chargeView, "chargeHintObject", hintTr.gameObject);

            // Disable in-HUD TierPopup and clone it into Canvas_Overlay so it stays visible after ChargeHUD closes (QA K-5).
            Transform chargeTierTr = chargeGo.transform.Find("Dynamic_SubCanvas/TierPopup");
            GameObject overlayTierGo = null;
            if (chargeTierTr != null)
            {
                chargeTierTr.gameObject.SetActive(false);
                if (canvasOverlay != null)
                {
                    overlayTierGo = Object.Instantiate(chargeTierTr.gameObject, canvasOverlay);
                    overlayTierGo.name = "TierPopup_Overlay";
                    overlayTierGo.SetActive(false);
                }
            }

            // Wire DrivingHUDView
            DrivingHUDView drivingView = GetOrAdd<DrivingHUDView>(drivingGo);
            SetField(drivingView, "upgradeManager", upgradeManager);
            SetField(drivingView, "carController", carController);
            SetField(drivingView, "runEvents", runEvents);
            SetField(drivingView, "economyEvents", economyEvents);
            SetField(drivingView, "uiRequests", uiRequests);
            SetField(drivingView, "distanceText", FindComp<TMP_Text>(drivingGo, "Dynamic_SubCanvas/TXT_Distance"));
            SetField(drivingView, "coinsText", FindComp<TMP_Text>(drivingGo, "Static_Layer/CoinBadge/TXT_Coins"));
            SetField(drivingView, "fuelFillImage", FindComp<Image>(drivingGo, "Static_Layer/FuelBar/IMG_FuelFrame/IMG_FuelFill"));
            SetField(drivingView, "fuelIconImage", FindComp<Image>(drivingGo, "Static_Layer/FuelBar/IMG_FuelCan"));
            SetField(drivingView, "nitroButton", FindComp<Button>(drivingGo, "Static_Layer/BTN_Nitro"));
            SetField(drivingView, "nitroIconTransform", drivingGo.transform.Find("Static_Layer/BTN_Nitro/IMG_NitroIcon"));
            SetField(drivingView, "nitroChargesText", FindComp<TMP_Text>(drivingGo, "Static_Layer/BTN_Nitro/ChargeBadge/TXT_NitroCharges"));
            Transform nitroGlow = drivingGo.transform.Find("Static_Layer/BTN_Nitro/VFX_NitroGlow");
            if (nitroGlow != null) SetField(drivingView, "nitroGlowObject", nitroGlow.gameObject);
            SetField(drivingView, "nitroRefillButton", FindComp<Button>(drivingGo, "Static_Layer/BTN_NitroRefill"));
            SetField(drivingView, "nitroRefillCostText", FindComp<TMP_Text>(drivingGo, "Static_Layer/BTN_NitroRefill/TXT_RefillCost"));
            SetField(drivingView, "extraFuelButton", FindComp<Button>(drivingGo, "Static_Layer/BTN_ExtraFuel"));
            SetField(drivingView, "extraFuelLabelText", FindComp<TMP_Text>(drivingGo, "Static_Layer/BTN_ExtraFuel/TXT_ExtraFuel"));
            SetField(drivingView, "pauseButton", FindComp<Button>(drivingGo, "Static_Layer/BTN_Pause"));

            Button endRunBtn = FindComp<Button>(drivingGo, "Static_Layer/BTN_EndRunHere");
            SetField(drivingView, "endRunButton", endRunBtn);
            if (endRunBtn != null)
            {
                HoldToConfirmButton hold = GetOrAdd<HoldToConfirmButton>(endRunBtn.gameObject);
                SetField(drivingView, "endRunHoldConfirm", hold);
            }

            Transform zoneBanner = drivingGo.transform.Find("Dynamic_SubCanvas/ZoneBanner");
            if (zoneBanner != null) SetField(drivingView, "zoneBannerRoot", zoneBanner.gameObject);
            SetField(drivingView, "zoneNameText", FindComp<TMP_Text>(drivingGo, "Dynamic_SubCanvas/ZoneBanner/TXT_ZoneName"));

            // Wire PauseModalView
            PauseModalView pauseView = GetOrAdd<PauseModalView>(pauseGo);
            SetField(pauseView, "upgradeManager", upgradeManager);
            SetField(pauseView, "uiRequests", uiRequests);
            SetField(pauseView, "titleText", FindComp<TMP_Text>(pauseGo, "SafeArea/Panel_Pause/TXT_PauseTitle"));
            SetField(pauseView, "resumeButton", FindComp<Button>(pauseGo, "SafeArea/Panel_Pause/Buttons_List/BTN_Resume"));
            SetField(pauseView, "resumeLabelText", FindComp<TMP_Text>(pauseGo, "SafeArea/Panel_Pause/Buttons_List/BTN_Resume/TXT_Label"));
            SetField(pauseView, "restartButton", FindComp<Button>(pauseGo, "SafeArea/Panel_Pause/Buttons_List/BTN_Restart"));
            SetField(pauseView, "garageButton", FindComp<Button>(pauseGo, "SafeArea/Panel_Pause/Buttons_List/BTN_Garage"));
            Transform dimmerTr = pauseGo.transform.Find("IMG_Dimmer");
            if (dimmerTr != null)
            {
                Button dimmerBtn = GetOrAdd<Button>(dimmerTr.gameObject);
                dimmerBtn.transition = Selectable.Transition.None;
                SetField(pauseView, "dimmerButton", dimmerBtn);
            }
            SetField(pauseView, "soundToggle", FindComp<Toggle>(pauseGo, "SafeArea/Panel_Pause/Toggles_Row/Toggle_Sound/Toggle"));
            SetField(pauseView, "hapticsToggle", FindComp<Toggle>(pauseGo, "SafeArea/Panel_Pause/Toggles_Row/Toggle_Haptics/Toggle"));

            // Wire ResultsModalView
            ResultsModalView resultsView = GetOrAdd<ResultsModalView>(resultsGo);
            SetField(resultsView, "upgradeManager", upgradeManager);
            SetField(resultsView, "economyEvents", economyEvents);
            SetField(resultsView, "uiRequests", uiRequests);
            SetField(resultsView, "tierBannerImage", FindComp<Image>(resultsGo, "SafeArea/Panel_Results/IMG_TierBanner"));
            SetField(resultsView, "tierTitleText", FindComp<TMP_Text>(resultsGo, "SafeArea/Panel_Results/IMG_TierBanner/TXT_TierTitle"));
            SetField(resultsView, "distanceResultText", FindComp<TMP_Text>(resultsGo, "SafeArea/Panel_Results/TXT_DistanceResult"));
            Transform newBest = resultsGo.transform.Find("SafeArea/Panel_Results/NewBestBadge");
            if (newBest != null) SetField(resultsView, "newBestBadge", newBest.gameObject);
            SetField(resultsView, "starburstTransform", resultsGo.transform.Find("SafeArea/Panel_Results/VFX_Starburst"));
            WireTierSprites(resultsView);

            SetField(resultsView, "distanceCoinsText", FindComp<TMP_Text>(resultsGo, "SafeArea/Panel_Results/Breakdown_List/Row_Distance/TXT_Value"));
            SetField(resultsView, "pickupCoinsText", FindComp<TMP_Text>(resultsGo, "SafeArea/Panel_Results/Breakdown_List/Row_Pickups/TXT_Value"));
            Transform bonusRow = resultsGo.transform.Find("SafeArea/Panel_Results/Breakdown_List/Row_Bonus");
            if (bonusRow != null) SetField(resultsView, "bonusRowObject", bonusRow.gameObject);
            SetField(resultsView, "bonusCoinsText", FindComp<TMP_Text>(resultsGo, "SafeArea/Panel_Results/Breakdown_List/Row_Bonus/TXT_Value"));
            SetField(resultsView, "totalCoinsText", FindComp<TMP_Text>(resultsGo, "SafeArea/Panel_Results/Breakdown_List/Row_Total/TXT_Value"));

            Transform suggestedCard = resultsGo.transform.Find("SafeArea/Panel_Results/SuggestedUpgrade_Card");
            if (suggestedCard != null) SetField(resultsView, "suggestedCardRoot", suggestedCard.gameObject);
            SetField(resultsView, "suggestedIconImage", FindComp<Image>(resultsGo, "SafeArea/Panel_Results/SuggestedUpgrade_Card/IMG_UpgradeIcon"));
            SetField(resultsView, "suggestedNameText", FindComp<TMP_Text>(resultsGo, "SafeArea/Panel_Results/SuggestedUpgrade_Card/TXT_UpgradeName"));
            SetField(resultsView, "suggestedDescText", FindComp<TMP_Text>(resultsGo, "SafeArea/Panel_Results/SuggestedUpgrade_Card/TXT_UpgradeDesc"));
            SetField(resultsView, "quickUpgradeButton", FindComp<Button>(resultsGo, "SafeArea/Panel_Results/SuggestedUpgrade_Card/BTN_QuickUpgrade"));
            SetField(resultsView, "quickUpgradeCostText", FindComp<TMP_Text>(resultsGo, "SafeArea/Panel_Results/SuggestedUpgrade_Card/BTN_QuickUpgrade/TXT_Cost"));
            SetField(resultsView, "launchAgainButton", FindComp<Button>(resultsGo, "SafeArea/Panel_Results/BTN_LaunchAgain"));
            SetField(resultsView, "garageButton", FindComp<Button>(resultsGo, "SafeArea/Panel_Results/BTN_Garage"));

            // Attach PF_VFX_NewBestConfetti in front of Main Camera and wire to ResultsModalView.
            ParticleSystem confettiPs = SetupNewBestConfetti();
            if (confettiPs != null) SetField(resultsView, "newBestConfettiVfx", confettiPs);

            // Create lightweight Toast pill under Canvas_Overlay using existing UI_Pill_Badge sprite
            GameObject toastGo = CreateOverlayToast(canvasOverlay);
            TMP_Text toastTmp = toastGo != null ? toastGo.GetComponentInChildren<TMP_Text>(true) : null;

            // Wire UIRootController
            UIRootController rootCtrl = GetOrAdd<UIRootController>(uiRootGo);
            SetField(rootCtrl, "runEvents", runEvents);
            SetField(rootCtrl, "economyEvents", economyEvents);
            SetField(rootCtrl, "garageScreen", garageGo);
            SetField(rootCtrl, "chargeHud", chargeGo);
            SetField(rootCtrl, "drivingHud", drivingGo);
            SetField(rootCtrl, "pauseModal", pauseView);
            SetField(rootCtrl, "resultsModal", resultsView);
            SetField(rootCtrl, "screenFadeImage", FindComp<Image>(uiRootGo, "Canvas_Overlay/IMG_ScreenFade"));
            if (toastGo != null) SetField(rootCtrl, "toastRoot", toastGo);
            if (toastTmp != null) SetField(rootCtrl, "toastText", toastTmp);

            if (overlayTierGo != null)
            {
                SetField(rootCtrl, "tierPopupRoot", overlayTierGo);
                SetField(rootCtrl, "tierBannerImage", FindComp<Image>(overlayTierGo, "IMG_TierBanner"));
                SetField(rootCtrl, "tierLabelText", FindComp<TMP_Text>(overlayTierGo, "IMG_TierBanner/TXT_TierLabel"));
                SetField(rootCtrl, "tierStarburstTransform", overlayTierGo.transform.Find("VFX_Starburst"));
                WireTierSprites(rootCtrl);
            }

            // Initial visibility matches Garage startup phase
            SetPrefabInstanceActive(garageGo, true);
            SetPrefabInstanceActive(chargeGo, false);
            SetPrefabInstanceActive(drivingGo, false);
            SetPrefabInstanceActive(pauseGo, false);
            SetPrefabInstanceActive(resultsGo, false);
        }

        private static GameObject FindOrInstantiateUI(Transform parent, string existingChildName, string prefabPath)
        {
            if (parent != null)
            {
                Transform existing = parent.Find(existingChildName);
                if (existing != null) return existing.gameObject;
            }
            return InstantiateUI(prefabPath, parent, existingChildName);
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }

        private static void SetPrefabInstanceActive(GameObject go, bool active)
        {
            if (go == null) return;
            go.SetActive(active);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            EditorUtility.SetDirty(go);
        }

        private static GameObject CreateOverlayToast(Transform overlayParent)
        {
            if (overlayParent == null) return null;

            GameObject toastGo = new GameObject("Toast_Banner", typeof(RectTransform), typeof(Image));
            toastGo.transform.SetParent(overlayParent, false);
            RectTransform rt = toastGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.78f);
            rt.anchorMax = new Vector2(0.5f, 0.78f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(560f, 96f);

            Image img = toastGo.GetComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Panels/UI_Pill_Badge.png");
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;

            GameObject txtGo = new GameObject("TXT_Toast", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(toastGo.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(24f, 8f);
            trt.offsetMax = new Vector2(-24f, -8f);

            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 40f;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            tmp.text = "+50";

            toastGo.SetActive(false);
            return toastGo;
        }

        private static void WireTierSprites(Object target)
        {
            SetField(target, "weakBannerSprite", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Banners/UI_Banner_Weak.png"));
            SetField(target, "goodBannerSprite", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Banners/UI_Banner_Good.png"));
            SetField(target, "greatBannerSprite", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Banners/UI_Banner_Great.png"));
            SetField(target, "perfectBannerSprite", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Banners/UI_Banner_Perfect.png"));
        }

        private static void AttachSafeAreaAndButtonFeedback(GameObject root)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "SafeArea" && all[i].GetComponent<SafeAreaFitter>() == null)
                {
                    all[i].gameObject.AddComponent<SafeAreaFitter>();
                }
            }

            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].GetComponent<UIButtonFeedback>() == null)
                {
                    buttons[i].gameObject.AddComponent<UIButtonFeedback>();
                }
            }
        }

        private static GameObject InstantiateUI(string prefabPath, Transform parent, string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            return instance;
        }

        private static ParticleSystem SetupNewBestConfetti()
        {
            GameObject camGo = GameObject.Find("Main Camera");
            if (camGo == null) return null;

            Transform existing = camGo.transform.Find("VFX_NewBestConfetti");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            GameObject confettiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/VFX/PF_VFX_NewBestConfetti.prefab");
            if (confettiPrefab == null) return null;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(confettiPrefab, camGo.transform);
            instance.name = "VFX_NewBestConfetti";
            instance.transform.localPosition = new Vector3(0f, 2.2f, 6.5f);
            instance.transform.localRotation = Quaternion.identity;
            return instance.GetComponentInChildren<ParticleSystem>(true);
        }

        private static T FindDeepComp<T>(Transform root, string targetName) where T : Component
        {
            if (root == null) return null;
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == targetName)
                {
                    return children[i].GetComponent<T>();
                }
            }
            return null;
        }

        private static T FindComp<T>(GameObject root, string relativePath) where T : Component
        {
            Transform tr = root.transform.Find(relativePath);
            return tr != null ? tr.GetComponent<T>() : null;
        }

        private static Mesh LoadMeshFromFbx(string path)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Mesh mesh) return mesh;
            }
            return null;
        }

        private static void SetField(Object target, string fieldName, Object value)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetField(Object target, string fieldName, float value)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.floatValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetStringField(Object target, string fieldName, string value)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.stringValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetObjectArrayField(Object target, string fieldName, Object[] values)
        {
            if (target == null || values == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null && prop.isArray)
            {
                prop.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Color HexColor(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            // Keep only existing scenes and remove missing entries like legacy SampleScene.unity (QA D-1).
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == scenePath || !File.Exists(s.path) || s.path.EndsWith("SampleScene.unity"));
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
