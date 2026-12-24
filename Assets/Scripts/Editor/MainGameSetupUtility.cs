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

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            EnsureFolders();

            RunEventsSO runEvents = GetOrCreateAsset<RunEventsSO>($"{EventsDir}/RunEvents.asset");
            EconomyEventsSO economyEvents = GetOrCreateAsset<EconomyEventsSO>($"{EventsDir}/EconomyEvents.asset");
            UIRequestEventsSO uiRequests = GetOrCreateAsset<UIRequestEventsSO>($"{EventsDir}/UIRequestEvents.asset");

            CarConfigSO carConfig = GetOrCreateAsset<CarConfigSO>($"{ConfigsDir}/CarConfig.asset");
            ChargeConfigSO chargeConfig = GetOrCreateAsset<ChargeConfigSO>($"{ConfigsDir}/ChargeConfig.asset");
            chargeConfig.ApplyV3Defaults();
            EditorUtility.SetDirty(chargeConfig);
            GameFeelConfigSO gameFeelConfig = RecreateOrLoadFreshV1<GameFeelConfigSO>($"{ConfigsDir}/GameFeelConfig.asset");
            UIPaletteSO uiPalette = RecreateOrLoadFreshV1<UIPaletteSO>($"{ConfigsDir}/UIPalette.asset");
            EconomyConfigSO economyConfig = RecreateOrLoadFreshV1<EconomyConfigSO>($"{ConfigsDir}/EconomyConfig.asset");
            UpgradeCatalogSO upgradeCatalog = RecreateOrLoadFreshV1<UpgradeCatalogSO>($"{ConfigsDir}/UpgradeCatalog.asset");
            ZoneCatalogSO zoneCatalog = RecreateOrLoadFreshV1<ZoneCatalogSO>($"{ConfigsDir}/ZoneCatalog.asset");
            WorldObjectCatalogSO worldObjectCatalog = RecreateOrLoadFreshV1<WorldObjectCatalogSO>($"{ConfigsDir}/WorldObjectCatalog.asset");
            VehicleCatalogSO vehicleCatalog = RecreateOrLoadFreshV1<VehicleCatalogSO>($"{ConfigsDir}/VehicleCatalog.asset");
            StuntConfigSO stuntConfig = RecreateOrLoadFreshV1<StuntConfigSO>($"{ConfigsDir}/StuntConfig.asset");
            MissionCatalogSO missionCatalog = GetOrCreateAsset<MissionCatalogSO>($"{ConfigsDir}/MissionCatalog.asset");
            SkillTreeCatalogSO skillTreeCatalog = RecreateOrLoadFreshV1<SkillTreeCatalogSO>($"{ConfigsDir}/SkillTreeCatalog.asset");
            PrestigeConfigSO prestigeConfig = RecreateOrLoadFreshV1<PrestigeConfigSO>($"{ConfigsDir}/PrestigeConfig.asset");

            ConfigureUpgradeCatalogIcons(upgradeCatalog);
            ConfigureZoneCatalogPrefabs(zoneCatalog);
            ConfigureWorldPrefabsAndCatalog(worldObjectCatalog);
            ConfigureVehicleCatalogPrefabs(vehicleCatalog);
            ConfigureDistanceSignPrefab();

            ChunkDefinitionSO[] chunks = CreateV1Chunks15();
            AssetDatabase.SaveAssets();

            string[] objectsToRemove =
            {
                "--- 3-BIOME TEST TRACK ---",
                "--- WORLD OBJECTS SHOWCASE ---",
                "--- VEHICLES ---",
                "GameSystems",
                "PF_StarterTruck",
                "PlayerVehicleRoot",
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

            // Reuse existing Main Camera (preserves URP setup & ArtShowcase sky/fog).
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
            if (cam.farClipPlane < 450f) cam.farClipPlane = 450f;
            FollowCameraController followCam = GetOrAdd<FollowCameraController>(camGo);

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
            StuntComboTracker stuntTracker = systemsGo.AddComponent<StuntComboTracker>();
            MissionManager missionManager = systemsGo.AddComponent<MissionManager>();
            SkillTreeManager skillTreeManager = systemsGo.AddComponent<SkillTreeManager>();
            PrestigeManager prestigeManager = systemsGo.AddComponent<PrestigeManager>();
            AudioManager audioManager = systemsGo.AddComponent<AudioManager>();
            HapticsService hapticsService = systemsGo.AddComponent<HapticsService>();

            // PlayerVehicleRoot — hosts any of the 11 vehicles dynamically without breaking scene references.
            GameObject carRootGo = new GameObject("PlayerVehicleRoot");
            carRootGo.transform.position = Vector3.zero;
            BoxCollider rootCol = carRootGo.AddComponent<BoxCollider>();
            rootCol.center = new Vector3(0f, 1.05f, 0.05f);
            rootCol.size = new Vector3(2.15f, 1.85f, 4.25f);

            Rigidbody rb = carRootGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            CarController carController = carRootGo.AddComponent<CarController>();
            CarVisualsController carVisuals = carRootGo.AddComponent<CarVisualsController>();
            carRootGo.AddComponent<CarTriggerSensor>();
            VehicleVisualHost visualHost = carRootGo.AddComponent<VehicleVisualHost>();

            SetField(carVisuals, "carController", carController);
            SetField(carVisuals, "stockWheelMesh", LoadMeshFromFbx("Assets/Art/Models/Vehicle/wheel_stock.fbx"));
            SetField(carVisuals, "bigWheelMesh", LoadMeshFromFbx("Assets/Art/Models/Vehicle/wheel_big.fbx"));
            SetField(carVisuals, "runEvents", runEvents);
            SetField(carVisuals, "economyEvents", economyEvents);

            SetField(visualHost, "vehicleCatalog", vehicleCatalog);
            SetField(visualHost, "upgradeManager", upgradeManager);
            SetField(visualHost, "visualsController", carVisuals);
            SetField(visualHost, "rootCollider", rootCol);
            SetField(visualHost, "modelAnchor", carRootGo.transform);
            SetField(visualHost, "runEvents", runEvents);
            SetField(visualHost, "economyEvents", economyEvents);

            // FollowZTarget for Ocean_Plane & SKY CLOUDS
            GameObject oceanGo = GameObject.Find("Ocean_Plane");
            if (oceanGo != null)
            {
                Collider oceanCol = oceanGo.GetComponent<Collider>();
                if (oceanCol != null) Object.DestroyImmediate(oceanCol);
                FollowZTarget oceanFollow = GetOrAdd<FollowZTarget>(oceanGo);
                SetField(oceanFollow, "target", carRootGo.transform);
                SetField(oceanFollow, "zOffset", oceanGo.transform.position.z);
            }

            GameObject cloudsGo = GameObject.Find("--- SKY CLOUDS ---");
            if (cloudsGo != null)
            {
                FollowZTarget cloudsFollow = GetOrAdd<FollowZTarget>(cloudsGo);
                SetField(cloudsFollow, "target", carRootGo.transform);
                SetField(cloudsFollow, "zOffset", cloudsGo.transform.position.z);
            }

            // Wire GameSystems
            SetField(upgradeManager, "carConfig", carConfig);
            SetField(upgradeManager, "chargeConfig", chargeConfig);
            SetField(upgradeManager, "upgradeCatalog", upgradeCatalog);
            SetField(upgradeManager, "vehicleCatalog", vehicleCatalog);
            SetField(upgradeManager, "prestigeConfig", prestigeConfig);
            SetField(upgradeManager, "economyEvents", economyEvents);
            SetField(upgradeManager, "uiRequests", uiRequests);
            SetField(upgradeManager, "localizationTable", AssetDatabase.LoadAssetAtPath<LocalizationTableSO>($"{ConfigsDir}/LocalizationTable.asset"));

            SetField(skillTreeManager, "catalog", skillTreeCatalog);
            SetField(skillTreeManager, "upgradeManager", upgradeManager);
            SetField(skillTreeManager, "economyEvents", economyEvents);
            SetField(skillTreeManager, "uiRequests", uiRequests);

            SetField(prestigeManager, "prestigeConfig", prestigeConfig);
            SetField(prestigeManager, "upgradeManager", upgradeManager);
            SetField(prestigeManager, "economyEvents", economyEvents);
            SetField(prestigeManager, "uiRequests", uiRequests);

            SetField(stuntTracker, "stuntConfig", stuntConfig);
            SetField(stuntTracker, "carController", carController);
            SetField(stuntTracker, "upgradeManager", upgradeManager);
            SetField(stuntTracker, "runEvents", runEvents);

            SetField(missionManager, "missionCatalog", missionCatalog);
            SetField(missionManager, "upgradeManager", upgradeManager);
            SetField(missionManager, "stuntTracker", stuntTracker);
            SetField(missionManager, "runEvents", runEvents);
            SetField(missionManager, "economyEvents", economyEvents);
            SetField(missionManager, "uiRequests", uiRequests);

            SetField(economyTracker, "upgradeManager", upgradeManager);
            SetField(economyTracker, "economyConfig", economyConfig);
            SetField(economyTracker, "chargeConfig", chargeConfig);
            SetField(economyTracker, "zoneCatalog", zoneCatalog);
            SetField(economyTracker, "stuntTracker", stuntTracker);
            SetField(economyTracker, "rewardedAdServiceComponent", mockAdService);
            SetField(economyTracker, "runEvents", runEvents);
            SetField(economyTracker, "economyEvents", economyEvents);
            SetField(economyTracker, "uiRequests", uiRequests);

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

            SetField(stateMachine, "upgradeManager", upgradeManager);
            SetField(stateMachine, "gameFeelConfig", gameFeelConfig);
            SetField(followCam, "carController", carController);
            SetField(followCam, "targetCamera", cam);
            SetField(followCam, "upgradeManager", upgradeManager);
            SetField(followCam, "feelConfig", gameFeelConfig);
            SetField(followCam, "runEvents", runEvents);
            SetField(followCam, "uiRequests", uiRequests);

            SetField(zoneTracker, "zoneCatalog", zoneCatalog);
            SetField(zoneTracker, "carController", carController);
            SetField(zoneTracker, "runEvents", runEvents);

            SetField(chunkSpawner, "zoneCatalog", zoneCatalog);
            SetField(chunkSpawner, "worldObjectCatalog", worldObjectCatalog);
            SetObjectArrayField(chunkSpawner, "chunkDefinitions", chunks);
            GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/World/PF_DistanceSign.prefab");
            SetField(chunkSpawner, "distanceSignPrefab", signPrefab);
            SetField(chunkSpawner, "carTransform", carRootGo.transform);
            SetField(chunkSpawner, "upgradeManager", upgradeManager);
            SetField(chunkSpawner, "bestMarkerPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/World/PF_BestMarker.prefab"));
            SetField(chunkSpawner, "runEvents", runEvents);

            // AudioManager & HapticsService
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

            BuildAndWireUI(runEvents, economyEvents, uiRequests, upgradeManager, missionManager, skillTreeManager, prestigeManager, carController, visualHost);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AddSceneToBuildSettings(MainScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[MainGameSetupUtility] MainGame.unity v1.0 (11 vehicles, 15 chunks, Stunts, Missions, Audio, UI) wired successfully.");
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
            if (!AssetDatabase.IsValidFolder(full)) AssetDatabase.CreateFolder(parent, name);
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

        // Ensures v1.0 balance defaults are refreshed into existing SO assets while keeping asset GUID intact.
        private static T RecreateOrLoadFreshV1<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            T fresh = ScriptableObject.CreateInstance<T>();
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                return fresh;
            }
            EditorUtility.CopySerialized(fresh, existing);
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
            return existing;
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
                    item.FindPropertyRelative("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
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
                    item.FindPropertyRelative("roadChunkPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static void ConfigureVehicleCatalogPrefabs(VehicleCatalogSO catalog)
        {
            SerializedObject so = new SerializedObject(catalog);
            SerializedProperty list = so.FindProperty("vehicles");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                string prefabName = item.FindPropertyRelative("prefabName").stringValue;
                string path = $"Assets/Art/Prefabs/Vehicle/{prefabName}.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                item.FindPropertyRelative("prefab").objectReferenceValue = prefab;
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
                { "coin", "Assets/Art/Prefabs/World/PF_Coin.prefab" },
                { "tire_stack", "Assets/Art/Prefabs/World/PF_Obs_TireStack.prefab" },
                { "oil_barrel", "Assets/Art/Prefabs/World/PF_Obs_OilBarrel.prefab" },
                { "road_sign_warning", "Assets/Art/Prefabs/World/PF_Obs_RoadSignWarning.prefab" },
                { "road_sign_arrow", "Assets/Art/Prefabs/World/PF_Obs_RoadSignArrow.prefab" },
                { "construction_gate", "Assets/Art/Prefabs/World/PF_Obs_ConstructionGate.prefab" },
                { "jersey_barrier", "Assets/Art/Prefabs/World/PF_Obs_JerseyBarrier.prefab" },
                { "hay_bale", "Assets/Art/Prefabs/World/PF_Obs_HayBale.prefab" },
                { "stunt_ring", "Assets/Art/Prefabs/World/PF_Obs_StuntRing.prefab" }
            };

            foreach (var kvp in prefabMap)
            {
                if (!File.Exists(kvp.Value)) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(kvp.Value);
                WorldInteractable wi = GetOrAdd<WorldInteractable>(root);

                SerializedObject wiSo = new SerializedObject(wi);
                wiSo.FindProperty("objectId").stringValue = kvp.Key;
                if (kvp.Key == "wall_low" || kvp.Key == "jersey_barrier")
                {
                    wiSo.FindProperty("obstacleKnockSpeed").floatValue = 0f;
                }
                ParticleSystem impactPs = root.GetComponentInChildren<ParticleSystem>(true);
                if (impactPs != null) wiSo.FindProperty("impactVfx").objectReferenceValue = impactPs;
                wiSo.ApplyModifiedPropertiesWithoutUndo();

                Collider[] cols = root.GetComponentsInChildren<Collider>(true);
                for (int c = 0; c < cols.Length; c++) cols[c].isTrigger = true;

                PrefabUtility.SaveAsPrefabAsset(root, kvp.Value);
                PrefabUtility.UnloadPrefabContents(root);
            }

            var biomeOverridesMap = new Dictionary<string, (string zoneId, string prefabPath, bool isStaticWall)[]>
            {
                { "cone", new[] {
                    ("desert", "Assets/Art/Prefabs/World/Desert/PF_Desert_CactusHazard.prefab", false),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_SlalomGate.prefab", false)
                }},
                { "road_sign_warning", new[] {
                    ("desert", "Assets/Art/Prefabs/World/Desert/PF_Desert_SignRoute.prefab", false),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_SignAvalanche.prefab", false)
                }},
                { "road_sign_arrow", new[] {
                    ("desert", "Assets/Art/Prefabs/World/Desert/PF_Desert_SignRoute.prefab", false),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_SignAvalanche.prefab", false)
                }},
                { "crate", new[] {
                    ("desert", "Assets/Art/Prefabs/World/Desert/PF_Desert_SandCrate.prefab", false),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_Snowman.prefab", false)
                }},
                { "hay_bale", new[] {
                    ("desert", "Assets/Art/Prefabs/World/Desert/PF_Desert_SandCrate.prefab", false),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_Snowman.prefab", false)
                }},
                { "tire_stack", new[] {
                    ("desert", "Assets/Art/Prefabs/World/PF_Obs_OilBarrel.prefab", false),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_IceBlocks.prefab", false)
                }},
                { "wall_low", new[] {
                    ("desert", "Assets/Art/Prefabs/World/Desert/PF_Desert_BoulderWall.prefab", true),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_GlacierWall.prefab", true)
                }},
                { "jersey_barrier", new[] {
                    ("desert", "Assets/Art/Prefabs/World/Desert/PF_Desert_BoulderWall.prefab", true),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_GlacierWall.prefab", true)
                }},
                { "boost_pad", new[] {
                    ("desert", "Assets/Art/Prefabs/World/Desert/PF_Desert_BoostPad.prefab", false),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_BoostPad.prefab", false)
                }},
                { "ramp_small", new[] {
                    ("desert", "Assets/Art/Prefabs/World/Desert/PF_Desert_RampSmall.prefab", false),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_RampSmall.prefab", false)
                }},
                { "ramp_big", new[] {
                    ("desert", "Assets/Art/Prefabs/World/Desert/PF_Desert_RampBig.prefab", false),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_RampBig.prefab", false)
                }},
                { "launch_station", new[] {
                    ("desert", "Assets/Art/Prefabs/World/Desert/PF_Desert_LaunchStation.prefab", false),
                    ("snow",   "Assets/Art/Prefabs/World/Snow/PF_Snow_LaunchStation.prefab", false)
                }}
            };

            // Prepare all Desert/Snow biome override prefabs with trigger colliders, WorldInteractable, and impact VFX.
            var preparedPaths = new HashSet<string>();
            foreach (var kvp in biomeOverridesMap)
            {
                for (int b = 0; b < kvp.Value.Length; b++)
                {
                    var ov = kvp.Value[b];
                    if (!File.Exists(ov.prefabPath) || !preparedPaths.Add(ov.prefabPath)) continue;

                    GameObject root = PrefabUtility.LoadPrefabContents(ov.prefabPath);
                    WorldInteractable wi = GetOrAdd<WorldInteractable>(root);

                    SerializedObject wiSo = new SerializedObject(wi);
                    wiSo.FindProperty("objectId").stringValue = kvp.Key;
                    if (ov.isStaticWall) wiSo.FindProperty("obstacleKnockSpeed").floatValue = 0f;
                    ParticleSystem impactPs = root.GetComponentInChildren<ParticleSystem>(true);
                    if (impactPs != null) wiSo.FindProperty("impactVfx").objectReferenceValue = impactPs;
                    wiSo.ApplyModifiedPropertiesWithoutUndo();

                    Collider[] cols = root.GetComponentsInChildren<Collider>(true);
                    for (int c = 0; c < cols.Length; c++) cols[c].isTrigger = true;

                    PrefabUtility.SaveAsPrefabAsset(root, ov.prefabPath);
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            SerializedObject so = new SerializedObject(catalog);
            SerializedProperty list = so.FindProperty("objects");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                string id = item.FindPropertyRelative("id").stringValue;
                if (prefabMap.TryGetValue(id, out string prefabPath))
                {
                    item.FindPropertyRelative("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                }

                if (biomeOverridesMap.TryGetValue(id, out var overrides))
                {
                    SerializedProperty ovProp = item.FindPropertyRelative("biomeOverrides");
                    ovProp.arraySize = overrides.Length;
                    for (int b = 0; b < overrides.Length; b++)
                    {
                        SerializedProperty el = ovProp.GetArrayElementAtIndex(b);
                        el.FindPropertyRelative("zoneId").stringValue = overrides[b].zoneId;
                        el.FindPropertyRelative("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(overrides[b].prefabPath);
                    }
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
            DistanceSignView view = GetOrAdd<DistanceSignView>(root);
            TMP_Text tmp = root.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) SetField(view, "distanceLabel", tmp);
            PrefabUtility.SaveAsPrefabAsset(root, signPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // GDD v1.0 §6.2: 15 chunks (5 Easy, 5 Mid, 5 Hard) — 3 ObstacleOnly, 1 StuntRamp, 1 BoostOrLaunch per tier.
        // 4 ghost lanes of 2.75m (L1..L4). Narrow obstacles take one lane, wide ones (hay_bale, construction_gate,
        // wall_low, jersey_barrier) take two (LW = L1+L2, C = L2+L3, RW = L3+L4). Every row keeps at least one lane free
        // and inside a chunk the free lane of the next row is never more than one lane away.
        private static ChunkDefinitionSO[] CreateV1Chunks15()
        {
            const float L1 = -4.125f, L2 = -1.375f, L3 = 1.375f, L4 = 4.125f;
            const float LW = -2.75f, C = 0f, RW = 2.75f;
            var list = new List<ChunkDefinitionSO>(15)
            {
                // --- EASY (5): 3 ObstacleOnly (4-5 obs), 1 StuntRamp (+StuntRing), 1 BoostOrLaunch ---
                CreateOrUpdateChunk("Chunk_Easy_01", ChunkDifficulty.Easy, ChunkType.ObstacleOnly, new[]
                {
                    Place("road_sign_warning", L1, 18f, 0f), Place("coin", L3, 18f, 0.8f), Place("coin", L3, 24f, 0.8f),
                    Place("hay_bale", RW, 42f, 0f), Place("cone", L1, 65f, 0f), Place("tire_stack", L2, 85f, 0f),
                    Place("coin", L4, 85f, 0.8f)
                }),
                CreateOrUpdateChunk("Chunk_Easy_02", ChunkDifficulty.Easy, ChunkType.ObstacleOnly, new[]
                {
                    Place("hay_bale", C, 20f, 0f), Place("coin", L1, 20f, 0.8f), Place("coin", L1, 26f, 0.8f),
                    Place("road_sign_arrow", L1, 45f, 0f), Place("crate", L4, 68f, 0f), Place("cone", L1, 88f, 0f),
                    Place("fuel_can", L4, 88f, 0.8f)
                }),
                CreateOrUpdateChunk("Chunk_Easy_03", ChunkDifficulty.Easy, ChunkType.ObstacleOnly, new[]
                {
                    Place("cone", L4, 16f, 0f), Place("road_sign_warning", L1, 36f, 0f), Place("tire_stack", L3, 56f, 0f),
                    Place("coin", L4, 56f, 0.8f), Place("coin", L4, 62f, 0.8f),
                    Place("road_sign_arrow", L4, 78f, 0f), Place("hay_bale", LW, 90f, 0f)
                }),
                CreateOrUpdateChunk("Chunk_Easy_04", ChunkDifficulty.Easy, ChunkType.StuntRamp, new[]
                {
                    Place("road_sign_warning", L1, 16f, 0f), Place("hay_bale", RW, 16f, 0f),
                    Place("ramp_small", C, 38f, 0f),
                    Place("stunt_ring", C, 47f, -2.7f),
                    Place("coin", C, 44f, 2.0f), Place("coin", C, 47f, 2.2f), Place("coin", C, 50f, 2.0f),
                    Place("cone", L1, 84f, 0f), Place("tire_stack", L4, 84f, 0f)
                }),
                CreateOrUpdateChunk("Chunk_Easy_05", ChunkDifficulty.Easy, ChunkType.BoostOrLaunch, new[]
                {
                    Place("tire_stack", L1, 18f, 0f), Place("road_sign_arrow", L4, 38f, 0f),
                    Place("boost_pad", C, 56f, 0f),
                    Place("coin", C, 66f, 0.8f), Place("coin", C, 72f, 0.8f),
                    Place("cone", L1, 86f, 0f), Place("hay_bale", RW, 86f, 0f)
                }),

                // --- MID (5): 3 ObstacleOnly (6-8 obs), 1 StuntRamp (+StuntRing), 1 BoostOrLaunch ---
                CreateOrUpdateChunk("Chunk_Mid_01", ChunkDifficulty.Mid, ChunkType.ObstacleOnly, new[]
                {
                    Place("oil_barrel", L1, 16f, 0f), Place("construction_gate", RW, 16f, 0f),
                    Place("crate", L2, 40f, 0f), Place("road_sign_arrow", L4, 40f, 0f),
                    Place("wall_low", LW, 64f, 0f), Place("tire_stack", L3, 64f, 0f),
                    Place("coin", L4, 64f, 0.8f), Place("coin", L4, 70f, 0.8f),
                    Place("oil_barrel", L1, 88f, 0f)
                }),
                CreateOrUpdateChunk("Chunk_Mid_02", ChunkDifficulty.Mid, ChunkType.ObstacleOnly, new[]
                {
                    Place("construction_gate", C, 18f, 0f), Place("road_sign_warning", L4, 18f, 0f),
                    Place("oil_barrel", L1, 42f, 0f), Place("hay_bale", RW, 42f, 0f),
                    Place("fuel_can", L2, 48f, 0.8f),
                    Place("jersey_barrier", LW, 68f, 0f), Place("cone", L3, 68f, 0f),
                    Place("tire_stack", L4, 90f, 0f)
                }),
                CreateOrUpdateChunk("Chunk_Mid_03", ChunkDifficulty.Mid, ChunkType.ObstacleOnly, new[]
                {
                    Place("tire_stack", L1, 16f, 0f), Place("road_sign_arrow", L2, 16f, 0f),
                    Place("construction_gate", RW, 38f, 0f), Place("oil_barrel", L1, 38f, 0f),
                    Place("crate", L2, 62f, 0f), Place("jersey_barrier", RW, 62f, 0f),
                    Place("coin", L1, 62f, 0.8f), Place("coin", L1, 68f, 0.8f),
                    Place("oil_barrel", L1, 86f, 0f), Place("road_sign_warning", L4, 86f, 0f)
                }),
                CreateOrUpdateChunk("Chunk_Mid_04", ChunkDifficulty.Mid, ChunkType.StuntRamp, new[]
                {
                    Place("construction_gate", LW, 16f, 0f), Place("oil_barrel", L4, 16f, 0f),
                    Place("ramp_big", C, 38f, 0f),
                    Place("stunt_ring", C, 60f, 2.1f),
                    Place("coin", C, 54f, 4.0f), Place("coin", C, 62f, 4.4f), Place("coin", C, 70f, 3.8f),
                    Place("tire_stack", L1, 86f, 0f), Place("jersey_barrier", RW, 86f, 0f), Place("cone", L3, 94f, 0f)
                }),
                CreateOrUpdateChunk("Chunk_Mid_05", ChunkDifficulty.Mid, ChunkType.BoostOrLaunch, new[]
                {
                    Place("jersey_barrier", LW, 16f, 0f), Place("oil_barrel", L3, 16f, 0f),
                    Place("boost_pad", RW, 36f, 0f),
                    Place("construction_gate", LW, 56f, 0f), Place("wall_low", RW, 66f, 0f),
                    Place("launch_station", C, 78f, 0f),
                    Place("coin", C, 92f, 3.8f)
                }),

                // --- HARD (5): 3 ObstacleOnly (8-11 obs), 1 StuntRamp (+StuntRing), 1 BoostOrLaunch ---
                CreateOrUpdateChunk("Chunk_Hard_01", ChunkDifficulty.Hard, ChunkType.ObstacleOnly, new[]
                {
                    Place("jersey_barrier", LW, 12f, 0f), Place("wall_low", RW, 22f, 0f),
                    Place("oil_barrel", L2, 36f, 0f), Place("construction_gate", RW, 36f, 0f),
                    Place("tire_stack", L1, 58f, 0f), Place("jersey_barrier", RW, 58f, 0f),
                    Place("wall_low", C, 76f, 0f), Place("oil_barrel", L4, 76f, 0f),
                    Place("fuel_can", L1, 80f, 0.8f),
                    Place("road_sign_arrow", L1, 94f, 0f), Place("jersey_barrier", RW, 94f, 0f)
                }),
                CreateOrUpdateChunk("Chunk_Hard_02", ChunkDifficulty.Hard, ChunkType.ObstacleOnly, new[]
                {
                    Place("oil_barrel", L1, 15f, 0f), Place("jersey_barrier", C, 15f, 0f),
                    Place("construction_gate", LW, 32f, 0f), Place("jersey_barrier", RW, 42f, 0f),
                    Place("tire_stack", L2, 55f, 0f), Place("wall_low", RW, 55f, 0f),
                    Place("coin", L1, 55f, 0.8f), Place("coin", L1, 61f, 0.8f),
                    Place("oil_barrel", L1, 75f, 0f), Place("construction_gate", RW, 75f, 0f),
                    Place("jersey_barrier", C, 92f, 0f)
                }),
                CreateOrUpdateChunk("Chunk_Hard_03", ChunkDifficulty.Hard, ChunkType.ObstacleOnly, new[]
                {
                    Place("oil_barrel", L1, 14f, 0f), Place("jersey_barrier", C, 14f, 0f),
                    Place("construction_gate", LW, 34f, 0f), Place("tire_stack", L4, 34f, 0f),
                    Place("jersey_barrier", LW, 54f, 0f), Place("oil_barrel", L4, 54f, 0f),
                    Place("wall_low", LW, 70f, 0f), Place("construction_gate", RW, 80f, 0f),
                    Place("road_sign_warning", L1, 92f, 0f), Place("crate", L3, 92f, 0f)
                }),
                CreateOrUpdateChunk("Chunk_Hard_04", ChunkDifficulty.Hard, ChunkType.StuntRamp, new[]
                {
                    Place("jersey_barrier", LW, 10f, 0f), Place("jersey_barrier", RW, 20f, 0f),
                    Place("oil_barrel", L1, 32f, 0f), Place("construction_gate", RW, 32f, 0f),
                    Place("ramp_big", C, 44f, 0f),
                    Place("stunt_ring", C, 64f, 2.1f),
                    Place("coin", C, 60f, 4.2f), Place("coin", C, 68f, 4.5f),
                    Place("jersey_barrier", LW, 82f, 0f), Place("cone", L4, 82f, 0f),
                    Place("oil_barrel", L1, 92f, 0f), Place("wall_low", RW, 92f, 0f)
                }),
                CreateOrUpdateChunk("Chunk_Hard_05", ChunkDifficulty.Hard, ChunkType.BoostOrLaunch, new[]
                {
                    Place("jersey_barrier", C, 14f, 0f), Place("oil_barrel", L4, 14f, 0f),
                    Place("boost_pad", LW, 32f, 0f),
                    Place("jersey_barrier", RW, 48f, 0f), Place("construction_gate", LW, 58f, 0f),
                    Place("launch_station", C, 68f, 0f),
                    Place("tire_stack", L1, 88f, 0f), Place("wall_low", RW, 88f, 0f), Place("fuel_can", L2, 92f, 0.8f)
                })
            };

            return list.ToArray();
        }

        private static ChunkObjectPlacement Place(string id, float x, float z, float y)
        {
            return new ChunkObjectPlacement { objectId = id, localX = x, localY = y, localZ = z, yawDegrees = 0f };
        }

        private static ChunkDefinitionSO CreateOrUpdateChunk(
            string id, ChunkDifficulty difficulty, ChunkType chunkType, ChunkObjectPlacement[] placements)
        {
            ChunkDefinitionSO asset = GetOrCreateAsset<ChunkDefinitionSO>($"{ChunksDir}/{id}.asset");
            SerializedObject so = new SerializedObject(asset);
            so.FindProperty("chunkId").stringValue = id;
            so.FindProperty("difficulty").enumValueIndex = (int)difficulty;
            so.FindProperty("chunkType").enumValueIndex = (int)chunkType;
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

        private static void BuildAndWireUI(
            RunEventsSO runEvents,
            EconomyEventsSO economyEvents,
            UIRequestEventsSO uiRequests,
            UpgradeManager upgradeManager,
            MissionManager missionManager,
            SkillTreeManager skillTreeManager,
            PrestigeManager prestigeManager,
            CarController carController,
            VehicleVisualHost visualHost)
        {
            RemoveLegacyPanelUpgradesFromGaragePrefab();
            ApplyConceptResetsLayoutToPrestigePrefab();

            GameObject rootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/UI/PF_UI_CanvasRoot.prefab");
            GameObject uiRootGo = (GameObject)PrefabUtility.InstantiatePrefab(rootPrefab);
            uiRootGo.name = "PF_UI_CanvasRoot";

            Transform hudSafeArea = uiRootGo.transform.Find("Canvas_HUD/SafeArea");
            Transform canvasMenu = uiRootGo.transform.Find("Canvas_Menu");
            Transform overlaySafe = uiRootGo.transform.Find("Canvas_Overlay/SafeArea");
            Transform canvasOverlay = uiRootGo.transform.Find("Canvas_Overlay");

            if (hudSafeArea != null) GetOrAdd<SafeAreaFitter>(hudSafeArea.gameObject);
            if (overlaySafe != null) GetOrAdd<SafeAreaFitter>(overlaySafe.gameObject);

            GameObject garageGo = FindOrInstantiateUI(canvasMenu, "Screen_Garage", "Assets/Art/Prefabs/UI/PF_Screen_Garage.prefab");
            GameObject skillTreeGo = FindOrInstantiateUI(canvasMenu, "Screen_SkillTree", "Assets/Art/Prefabs/UI/PF_Screen_SkillTree.prefab");
            GameObject prestigeModalGo = FindOrInstantiateUI(canvasMenu, "Modal_Prestige", "Assets/Art/Prefabs/UI/PF_Modal_Prestige.prefab");
            GameObject chargeGo = FindOrInstantiateUI(hudSafeArea, "HUD_Charge", "Assets/Art/Prefabs/UI/PF_HUD_Charge.prefab");
            GameObject drivingGo = FindOrInstantiateUI(hudSafeArea, "HUD_Driving", "Assets/Art/Prefabs/UI/PF_HUD_Driving.prefab");
            GameObject pauseGo = FindOrInstantiateUI(canvasMenu, "Modal_Pause", "Assets/Art/Prefabs/UI/PF_Modal_Pause.prefab");
            GameObject resultsGo = FindOrInstantiateUI(canvasMenu, "Modal_Results", "Assets/Art/Prefabs/UI/PF_Modal_Results.prefab");

            AttachSafeAreaAndButtonFeedback(uiRootGo);

            // --- GarageView + CarShop + Missions ---
            GarageView garageView = GetOrAdd<GarageView>(garageGo);
            SetField(garageView, "upgradeManager", upgradeManager);
            SetField(garageView, "missionManager", missionManager);
            SetField(garageView, "skillTreeManager", skillTreeManager);
            SetField(garageView, "prestigeManager", prestigeManager);
            SetField(garageView, "vehicleVisualHost", visualHost);
            SetField(garageView, "economyEvents", economyEvents);
            SetField(garageView, "uiRequests", uiRequests);
            SetField(garageView, "totalCoinsText", FindComp<TMP_Text>(garageGo, "SafeArea/TopBar/CoinBadge/TXT_TotalCoins"));
            SetField(garageView, "bestDistanceText", FindComp<TMP_Text>(garageGo, "SafeArea/TopBar/BestBadge/TXT_BestDistance"));
            SetField(garageView, "launchButton", FindComp<Button>(garageGo, "SafeArea/BTN_Launch"));
            SetField(garageView, "settingsButton", FindComp<Button>(garageGo, "SafeArea/TopBar/BTN_Settings"));

            // ActionDock (v2.0 Garage layout: BTN_OpenSkills / BTN_OpenCars / BTN_OpenMissions + separate Panels).
            Transform actionDock = garageGo.transform.Find("SafeArea/ActionDock");
            Transform panelCars = garageGo.transform.Find("SafeArea/Panel_Cars");
            Transform panelMissions = garageGo.transform.Find("SafeArea/Panel_Missions");

            if (actionDock != null)
            {
                SetField(garageView, "tabUpgradesButton", FindComp<Button>(actionDock.gameObject, "BTN_OpenSkills"));
                SetField(garageView, "tabCarsButton", FindComp<Button>(actionDock.gameObject, "BTN_OpenCars"));
                SetField(garageView, "tabMissionsButton", FindComp<Button>(actionDock.gameObject, "BTN_OpenMissions"));

                Transform upgDot = actionDock.Find("BTN_OpenSkills/IMG_NotifyDot");
                Transform carsDot = actionDock.Find("BTN_OpenCars/IMG_NotifyDot");
                Transform missionsDot = actionDock.Find("BTN_OpenMissions/IMG_NotifyDot");
                if (upgDot != null) SetField(garageView, "upgradesNotifyDot", upgDot.gameObject);
                if (carsDot != null) SetField(garageView, "carsNotifyDot", carsDot.gameObject);
                if (missionsDot != null) SetField(garageView, "missionsNotifyDot", missionsDot.gameObject);
            }

            if (panelCars != null)
            {
                SetField(garageView, "tabCarsContent", panelCars.gameObject);
                SetField(garageView, "closeCarsButton", FindDeepComp<Button>(panelCars, "BTN_CloseCars"));
                Transform tabCars = panelCars.Find("TabContent_Cars");
                WireCarShopView(tabCars != null ? tabCars.gameObject : panelCars.gameObject, upgradeManager, visualHost, economyEvents, uiRequests);
            }

            if (panelMissions != null)
            {
                SetField(garageView, "tabMissionsContent", panelMissions.gameObject);
                SetField(garageView, "closeMissionsButton", FindDeepComp<Button>(panelMissions, "BTN_CloseMissions"));
                Transform missionsDimmerTr = panelMissions.Find("IMG_Dimmer");
                if (missionsDimmerTr != null)
                {
                    Button missionsDimmerBtn = GetOrAdd<Button>(missionsDimmerTr.gameObject);
                    missionsDimmerBtn.transition = Selectable.Transition.None;
                    SetField(garageView, "missionsDimmerButton", missionsDimmerBtn);
                }
                Transform tabMissions = FindDeepTransform(panelMissions, "TabContent_Missions");
                WireMissionsView(tabMissions != null ? tabMissions.gameObject : panelMissions.gameObject, missionManager, economyEvents, uiRequests);
            }

            // --- SkillTreeView & PrestigeModalView ---
            WireSkillTreeView(skillTreeGo, upgradeManager, skillTreeManager, prestigeManager, runEvents, economyEvents, uiRequests);
            WirePrestigeModalView(prestigeModalGo, prestigeManager, upgradeManager, runEvents, uiRequests);

            // --- ChargeHUDView (v3.0 3-Segment Multiplier Gauge) ---
            ChargeHUDView chargeView = GetOrAdd<ChargeHUDView>(chargeGo);
            ChargeConfigSO chargeConfigAsset = AssetDatabase.LoadAssetAtPath<ChargeConfigSO>($"{ConfigsDir}/ChargeConfig.asset");
            UIPaletteSO uiPaletteAsset = AssetDatabase.LoadAssetAtPath<UIPaletteSO>($"{ConfigsDir}/UIPalette.asset");
            GameFeelConfigSO feelConfigAsset = AssetDatabase.LoadAssetAtPath<GameFeelConfigSO>($"{ConfigsDir}/GameFeelConfig.asset");
            SetField(chargeView, "upgradeManager", upgradeManager);
            SetField(chargeView, "chargeConfig", chargeConfigAsset);
            SetField(chargeView, "uiPalette", uiPaletteAsset);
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
            SetField(chargeView, "pauseButton", FindDeepComp<Button>(chargeGo.transform, "BTN_Pause"));
            Transform seg1Tr = FindDeepTransform(chargeGo.transform, "MultSeg_1");
            Transform seg2Tr = FindDeepTransform(chargeGo.transform, "MultSeg_2");
            Transform seg3Tr = FindDeepTransform(chargeGo.transform, "MultSeg_3");
            Image[] segFills =
            {
                seg1Tr != null ? FindDeepComp<Image>(seg1Tr, "IMG_Fill") : null,
                seg2Tr != null ? FindDeepComp<Image>(seg2Tr, "IMG_Fill") : null,
                seg3Tr != null ? FindDeepComp<Image>(seg3Tr, "IMG_Fill") : null
            };
            SetObjectArrayField(chargeView, "segmentFillImages", segFills);
            Transform badgeTr = FindDeepTransform(chargeGo.transform, "CoinMultBadge");
            if (badgeTr != null) SetField(chargeView, "coinMultBadgeTransform", badgeTr.GetComponent<RectTransform>());
            SetField(chargeView, "coinMultText", FindDeepComp<TMP_Text>(chargeGo.transform, "TXT_CoinMult"));
            Transform chargeSbTr = FindDeepTransform(chargeGo.transform, "VFX_Starburst");
            if (chargeSbTr != null) SetField(chargeView, "starburstTransform", chargeSbTr.GetComponent<RectTransform>());
            Transform chargeTierTr = chargeGo.transform.Find("Dynamic_SubCanvas/TierPopup");
            if (chargeTierTr != null) chargeTierTr.gameObject.SetActive(false);

            // --- DrivingHUDView ---
            DrivingHUDView drivingView = GetOrAdd<DrivingHUDView>(drivingGo);
            SetField(drivingView, "upgradeManager", upgradeManager);
            SetField(drivingView, "carController", carController);
            SetField(drivingView, "uiPalette", uiPaletteAsset);
            SetField(drivingView, "runEvents", runEvents);
            SetField(drivingView, "economyEvents", economyEvents);
            SetField(drivingView, "uiRequests", uiRequests);
            SetField(drivingView, "distanceText", FindComp<TMP_Text>(drivingGo, "Dynamic_SubCanvas/TXT_Distance"));
            SetField(drivingView, "coinsText", FindComp<TMP_Text>(drivingGo, "Static_Layer/CoinBadge/TXT_Coins"));
            SetField(drivingView, "fuelFillImage", FindComp<Image>(drivingGo, "Static_Layer/FuelBar/IMG_FuelFrame/IMG_FuelFill"));
            SetField(drivingView, "fuelIconImage", FindComp<Image>(drivingGo, "Static_Layer/FuelBar/IMG_FuelCan"));
            SetField(drivingView, "nitroButton", FindComp<Button>(drivingGo, "Static_Layer/BTN_Nitro"));
            SetField(drivingView, "nitroIconTransform", drivingGo.transform.Find("Static_Layer/BTN_Nitro/IMG_NitroIcon"));
            SetField(drivingView, "nitroCooldownFill", FindDeepComp<Image>(drivingGo.transform, "IMG_CooldownFill"));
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
                Image holdFill = FindDeepComp<Image>(endRunBtn.transform, "IMG_HoldProgress");
                if (holdFill != null) SetField(hold, "progressFillImage", holdFill);
                SetField(drivingView, "endRunHoldConfirm", hold);
            }

            Transform zoneBanner = drivingGo.transform.Find("Dynamic_SubCanvas/ZoneBanner");
            if (zoneBanner != null) SetField(drivingView, "zoneBannerRoot", zoneBanner.gameObject);
            SetField(drivingView, "zoneNameText", FindComp<TMP_Text>(drivingGo, "Dynamic_SubCanvas/ZoneBanner/TXT_ZoneName"));

            Transform stuntGroup = drivingGo.transform.Find("Dynamic_SubCanvas/StuntCombo_Group");
            if (stuntGroup != null)
            {
                SetField(drivingView, "stuntComboRoot", stuntGroup.gameObject);
                SetField(drivingView, "stuntComboMultText", FindDeepComp<TMP_Text>(stuntGroup, "TXT_ComboMult"));
                SetField(drivingView, "stuntComboDecayFill", FindDeepComp<Image>(stuntGroup, "IMG_ComboDecayFill"));
            }

            // --- PauseModalView ---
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
            SetField(pauseView, "languageButton", FindComp<Button>(pauseGo, "SafeArea/Panel_Pause/Accessibility_Section/Controls_List/Row_Language/BTN_Language"));
            SetField(pauseView, "languageValueText", FindComp<TMP_Text>(pauseGo, "SafeArea/Panel_Pause/Accessibility_Section/Controls_List/Row_Language/BTN_Language/TXT_LanguageValue"));

            // --- ResultsModalView ---
            ResultsModalView resultsView = GetOrAdd<ResultsModalView>(resultsGo);
            SetField(resultsView, "upgradeManager", upgradeManager);
            SetField(resultsView, "missionManager", missionManager);
            SetField(resultsView, "skillTreeManager", skillTreeManager);
            SetField(resultsView, "economyEvents", economyEvents);
            SetField(resultsView, "uiRequests", uiRequests);
            SetField(resultsView, "tierBannerImage", FindComp<Image>(resultsGo, "SafeArea/Panel_Results/IMG_TierBanner"));
            SetField(resultsView, "tierTitleText", FindComp<TMP_Text>(resultsGo, "SafeArea/Panel_Results/IMG_TierBanner/TXT_TierTitle"));
            SetField(resultsView, "distanceResultText", FindComp<TMP_Text>(resultsGo, "SafeArea/Panel_Results/TXT_DistanceResult"));
            Transform bestRowTr = resultsGo.transform.Find("SafeArea/Panel_Results/BestRow");
            if (bestRowTr != null) SetField(resultsView, "bestDistanceText", bestRowTr.GetComponentInChildren<TMP_Text>(true));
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
            Transform garageDot = resultsGo.transform.Find("SafeArea/Panel_Results/BTN_Garage/IMG_NotifyDot");
            if (garageDot != null) SetField(resultsView, "garageNotifyDot", garageDot.gameObject);

            SetField(resultsView, "doubleCoinsButton", FindComp<Button>(resultsGo, "SafeArea/Panel_Results/BTN_DoubleCoins"));
            SetField(resultsView, "doubleCoinsLabelText", FindDeepComp<TMP_Text>(resultsGo.transform, "TXT_DoubleCoins"));
            Transform unlockBanner = resultsGo.transform.Find("SafeArea/NewCarUnlocked_Banner");
            if (unlockBanner != null)
            {
                SetField(resultsView, "newCarUnlockedBanner", unlockBanner.gameObject);
                SetField(resultsView, "newCarUnlockedText", FindDeepComp<TMP_Text>(unlockBanner, "TXT_CarUnlocked"));
            }

            ParticleSystem confettiPs = SetupNewBestConfetti();
            if (confettiPs != null) SetField(resultsView, "newBestConfettiVfx", confettiPs);

            // --- UIRootController & Overlay (Toast, TierPopup, StuntPop_Pool) ---
            UIRootController rootCtrl = GetOrAdd<UIRootController>(uiRootGo);
            GetOrAdd<LocalizedTextGroup>(uiRootGo);
            SetField(rootCtrl, "runEvents", runEvents);
            SetField(rootCtrl, "economyEvents", economyEvents);
            SetField(rootCtrl, "uiRequests", uiRequests);
            SetField(rootCtrl, "upgradeManager", upgradeManager);
            SetField(rootCtrl, "feelConfig", feelConfigAsset);
            SetField(rootCtrl, "garageScreen", garageGo);
            SetField(rootCtrl, "garageView", garageView);
            SetField(rootCtrl, "skillTreeScreen", skillTreeGo);
            SetField(rootCtrl, "prestigeModal", prestigeModalGo);
            SetField(rootCtrl, "chargeHud", chargeGo);
            SetField(rootCtrl, "drivingHud", drivingGo);
            SetField(rootCtrl, "pauseModal", pauseView);
            SetField(rootCtrl, "resultsModal", resultsView);
            SetField(rootCtrl, "screenFadeImage", FindComp<Image>(uiRootGo, "Canvas_Overlay/IMG_ScreenFade"));

            Transform overlaySearchRoot = overlaySafe != null ? overlaySafe : canvasOverlay;
            Transform toastTr = overlaySearchRoot != null ? overlaySearchRoot.Find("Toast_Banner") : null;
            if (toastTr != null)
            {
                SetField(rootCtrl, "toastRoot", toastTr.gameObject);
                SetField(rootCtrl, "toastText", toastTr.GetComponentInChildren<TMP_Text>(true));
            }

            Transform tierTr = overlaySearchRoot != null ? overlaySearchRoot.Find("TierPopup") : null;
            if (tierTr != null)
            {
                SetField(rootCtrl, "tierPopupRoot", tierTr.gameObject);
                SetField(rootCtrl, "tierBannerImage", FindDeepComp<Image>(tierTr, "IMG_TierBanner"));
                SetField(rootCtrl, "tierLabelText", FindDeepComp<TMP_Text>(tierTr, "TXT_TierLabel"));
                Transform sb = FindDeepTransform(tierTr, "VFX_Starburst");
                if (sb != null) SetField(rootCtrl, "tierStarburstTransform", sb);
                WireTierSprites(rootCtrl);
            }

            Transform stuntPoolTr = overlaySearchRoot != null ? overlaySearchRoot.Find("StuntPop_Pool") : null;
            if (stuntPoolTr != null)
            {
                var popSlots = new List<Object>();
                var popTexts = new List<Object>();
                for (int i = 0; i < stuntPoolTr.childCount; i++)
                {
                    Transform ch = stuntPoolTr.GetChild(i);
                    popSlots.Add(ch.gameObject);
                    popTexts.Add(ch.GetComponentInChildren<TMP_Text>(true));
                }
                SetObjectArrayField(rootCtrl, "stuntPopSlots", popSlots.ToArray());
                SetObjectArrayField(rootCtrl, "stuntPopTexts", popTexts.ToArray());
            }

            SetPrefabInstanceActive(garageGo, true);
            SetPrefabInstanceActive(skillTreeGo, false);
            SetPrefabInstanceActive(prestigeModalGo, false);
            SetPrefabInstanceActive(chargeGo, false);
            SetPrefabInstanceActive(drivingGo, false);
            SetPrefabInstanceActive(pauseGo, false);
            SetPrefabInstanceActive(resultsGo, false);
        }

        private static void RemoveLegacyPanelUpgradesFromGaragePrefab()
        {
            const string prefabPath = "Assets/Art/Prefabs/UI/PF_Screen_Garage.prefab";
            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;

            bool dirty = false;
            Transform legacy = contents.transform.Find("SafeArea/Panel_Upgrades");
            if (legacy != null)
            {
                Object.DestroyImmediate(legacy.gameObject);
                dirty = true;
            }

            if (dirty)
            {
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                Debug.Log("[MainGameSetupUtility] Removed legacy SafeArea/Panel_Upgrades from PF_Screen_Garage.prefab.");
            }
            PrefabUtility.UnloadPrefabContents(contents);
        }

        private static void ApplyConceptResetsLayoutToPrestigePrefab()
        {
            const string prefabPath = "Assets/Art/Prefabs/UI/PF_Modal_Prestige.prefab";
            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (contents == null) return;

            Transform resetCard = FindDeepTransform(contents.transform, "ResetCard");
            Transform oldDescTr = resetCard != null ? resetCard.Find("TXT_ResetDesc") : null;
            if (resetCard == null || oldDescTr == null)
            {
                PrefabUtility.UnloadPrefabContents(contents);
                return;
            }

            // Rebuild cleanly so layout stays idempotent across re-runs.
            Transform existingList = resetCard.Find("ResetItems_List");
            if (existingList != null) Object.DestroyImmediate(existingList.gameObject);

            TMP_Text templateTxt = oldDescTr.GetComponent<TMP_Text>();
            RectTransform oldRect = oldDescTr.GetComponent<RectTransform>();
            oldDescTr.gameObject.SetActive(false);

            GameObject listGo = new GameObject("ResetItems_List", typeof(RectTransform), typeof(VerticalLayoutGroup));
            listGo.transform.SetParent(resetCard, false);
            RectTransform listRect = listGo.GetComponent<RectTransform>();
            listRect.anchorMin = oldRect.anchorMin;
            listRect.anchorMax = oldRect.anchorMax;
            listRect.pivot = oldRect.pivot;
            listRect.anchoredPosition = oldRect.anchoredPosition + new Vector2(0f, -4f);
            listRect.sizeDelta = oldRect.sizeDelta;

            VerticalLayoutGroup vlg = listGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Sprite coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Icons/ICON_Coin.png");
            Sprite hexSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/SkillTree/UI_Hex_Base.png");

            CreateResetRow(listGo.transform, "Row_ResetCoins", "Coins", coinSprite, hexSprite, isTreeCluster: false, templateTxt);
            CreateResetRow(listGo.transform, "Row_ResetTree", "Tree Levels", coinSprite, hexSprite, isTreeCluster: true, templateTxt);

            PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
            Debug.Log("[MainGameSetupUtility] Updated PF_Modal_Prestige.prefab ResetCard to 2-row icon concept layout.");
        }

        private static void CreateResetRow(
            Transform parent,
            string rowName,
            string label,
            Sprite coinSprite,
            Sprite hexSprite,
            bool isTreeCluster,
            TMP_Text templateTxt)
        {
            GameObject rowGo = new GameObject(rowName, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowGo.transform.SetParent(parent, false);
            RectTransform rowRect = rowGo.GetComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(360f, 44f);

            HorizontalLayoutGroup hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            GameObject iconSlot = new GameObject("Icon_Slot", typeof(RectTransform));
            iconSlot.transform.SetParent(rowGo.transform, false);
            RectTransform iconSlotRect = iconSlot.GetComponent<RectTransform>();
            iconSlotRect.sizeDelta = new Vector2(40f, 40f);

            if (!isTreeCluster)
            {
                Image img = iconSlot.AddComponent<Image>();
                img.sprite = coinSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            else
            {
                // 3-node mini tree cluster (top sky-blue, bottom-left mint, bottom-right coral) matching concept.
                CreateMiniNode(iconSlot.transform, "Node_Top", hexSprite, new Vector2(0f, 9f), new Color(0.22f, 0.74f, 0.97f, 1f));
                CreateMiniNode(iconSlot.transform, "Node_Left", hexSprite, new Vector2(-9f, -8f), new Color(0.20f, 0.83f, 0.60f, 1f));
                CreateMiniNode(iconSlot.transform, "Node_Right", hexSprite, new Vector2(9f, -8f), new Color(0.98f, 0.57f, 0.24f, 1f));
            }

            GameObject txtGo = new GameObject("TXT_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(rowGo.transform, false);
            RectTransform txtRect = txtGo.GetComponent<RectTransform>();
            txtRect.sizeDelta = new Vector2(280f, 42f);

            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 30f;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;
            if (templateTxt != null)
            {
                tmp.font = templateTxt.font;
                tmp.color = templateTxt.color;
                tmp.fontStyle = templateTxt.fontStyle;
            }
            else
            {
                tmp.color = new Color(0.15f, 0.20f, 0.28f, 1f);
            }
        }

        private static void CreateMiniNode(Transform parent, string name, Sprite sprite, Vector2 pos, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(18f, 18f);
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static void WireSkillTreeView(
            GameObject skillTreeGo,
            UpgradeManager upgradeManager,
            SkillTreeManager skillTreeManager,
            PrestigeManager prestigeManager,
            RunEventsSO runEvents,
            EconomyEventsSO economyEvents,
            UIRequestEventsSO uiRequests)
        {
            if (skillTreeGo == null) return;

            GameFeelConfigSO feelConfig = AssetDatabase.LoadAssetAtPath<GameFeelConfigSO>($"{ConfigsDir}/GameFeelConfig.asset");
            UIPaletteSO uiPalette = AssetDatabase.LoadAssetAtPath<UIPaletteSO>($"{ConfigsDir}/UIPalette.asset");
            AudioManager audioMgr = Object.FindAnyObjectByType<AudioManager>();

            SkillTreeView view = GetOrAdd<SkillTreeView>(skillTreeGo);
            SetField(view, "upgradeManager", upgradeManager);
            SetField(view, "skillTreeManager", skillTreeManager);
            SetField(view, "prestigeManager", prestigeManager);
            SetField(view, "feelConfig", feelConfig);
            SetField(view, "uiPalette", uiPalette);
            if (audioMgr != null) SetField(view, "audioServiceComponent", audioMgr);
            SetField(view, "runEvents", runEvents);
            SetField(view, "economyEvents", economyEvents);
            SetField(view, "uiRequests", uiRequests);

            Transform mapViewport = FindDeepTransform(skillTreeGo.transform, "MapViewport");
            Transform mapContent = FindDeepTransform(skillTreeGo.transform, "MapContent");
            if (mapViewport != null && mapContent != null)
            {
                SkillTreeMapPanZoom panZoom = GetOrAdd<SkillTreeMapPanZoom>(mapViewport.gameObject);
                SetField(panZoom, "mapContent", mapContent.GetComponent<RectTransform>());
                SetField(panZoom, "feelConfig", feelConfig);
                SetField(view, "mapPanZoom", panZoom);
            }

            SetField(view, "coinsText", FindDeepComp<TMP_Text>(skillTreeGo.transform, "TXT_Coins"));
            SetField(view, "coinBadgeImage", FindDeepComp<Image>(skillTreeGo.transform, "CoinBadge"));
            SetField(view, "ppText", FindDeepComp<TMP_Text>(skillTreeGo.transform, "TXT_PP"));
            SetField(view, "prestigeLevelText", FindDeepComp<TMP_Text>(skillTreeGo.transform, "TXT_PrestigeLevel"));
            SetField(view, "openPrestigeButton", FindDeepComp<Button>(skillTreeGo.transform, "BTN_OpenPrestige"));
            SetField(view, "openPrestigeLabelText", FindDeepComp<TMP_Text>(skillTreeGo.transform, "TXT_Prestige"));
            SetField(view, "closeButton", FindDeepComp<Button>(skillTreeGo.transform, "BTN_Close"));
            SetField(view, "centerMapButton", FindDeepComp<Button>(skillTreeGo.transform, "BTN_CenterMap"));

            SetField(view, "tabTreeButton", FindDeepComp<Button>(skillTreeGo.transform, "BTN_Tab_Tree"));
            SetField(view, "tabCoreButton", FindDeepComp<Button>(skillTreeGo.transform, "BTN_Tab_Core"));
            Transform tabTree = FindDeepTransform(skillTreeGo.transform, "TabContent_SkillTree");
            Transform tabCore = FindDeepTransform(skillTreeGo.transform, "TabContent_PrestigeCore");
            if (tabTree != null) SetField(view, "tabTreeContent", tabTree.gameObject);
            if (tabCore != null) SetField(view, "tabCoreContent", tabCore.gameObject);

            Transform detailPanel = FindDeepTransform(skillTreeGo.transform, "NodeDetailPanel");
            if (detailPanel != null) SetField(view, "detailPanelRoot", detailPanel.gameObject);
            SetField(view, "detailNameText", FindDeepComp<TMP_Text>(skillTreeGo.transform, "TXT_NodeName"));
            SetField(view, "detailMetaText", FindDeepComp<TMP_Text>(skillTreeGo.transform, "TXT_NodeMeta"));
            SetField(view, "detailEffectText", FindDeepComp<TMP_Text>(skillTreeGo.transform, "TXT_NodeEffect"));
            SetField(view, "buyNodeButton", FindDeepComp<Button>(skillTreeGo.transform, "BTN_BuyNode"));
            SetField(view, "buyNodeLabelText", FindDeepComp<TMP_Text>(skillTreeGo.transform, "TXT_BuyLabel"));

            // Bind all HexNodeViews (Node_<nodeId>) + §3.7 Juice VFX layers
            var nodeViews = new List<Object>();
            Transform nodesLayer = FindDeepTransform(skillTreeGo.transform, "Nodes_Layer");
            if (nodesLayer != null)
            {
                for (int i = 0; i < nodesLayer.childCount; i++)
                {
                    Transform ch = nodesLayer.GetChild(i);
                    if (!ch.name.StartsWith("Node_")) continue;
                    string nodeId = ch.name.Substring("Node_".Length);

                    HexNodeView hnv = GetOrAdd<HexNodeView>(ch.gameObject);
                    SetStringField(hnv, "nodeId", nodeId);
                    SetField(hnv, "button", ch.GetComponent<Button>());
                    SetField(hnv, "backgroundImage", ch.GetComponent<Image>());
                    SetField(hnv, "levelText", FindDeepComp<TMP_Text>(ch, "TXT_Level"));
                    Transform fMax = FindDeepTransform(ch, "IMG_FrameMax");
                    Transform fSel = FindDeepTransform(ch, "IMG_FrameSelected");
                    Transform alert = FindDeepTransform(ch, "IMG_AlertBadge");
                    Transform lck = FindDeepTransform(ch, "IMG_LockIcon");
                    Transform gate = FindDeepTransform(ch, "PrestigeGatePill");
                    if (fMax != null) SetField(hnv, "frameMax", fMax.gameObject);
                    if (fSel != null) SetField(hnv, "frameSelected", fSel.gameObject);
                    if (alert != null) SetField(hnv, "alertBadge", alert.gameObject);
                    if (lck != null) SetField(hnv, "lockIcon", lck.gameObject);
                    if (gate != null) SetField(hnv, "prestigeGatePill", gate.gameObject);
                    SetField(hnv, "gateText", FindDeepComp<TMP_Text>(ch, "TXT_Gate"));

                    SetField(hnv, "pulseGlowImage", FindDeepComp<Image>(ch, "VFX_PulseGlow"));
                    Transform burstTr = FindDeepTransform(ch, "VFX_BurstStarburst");
                    if (burstTr != null) SetField(hnv, "burstStarburstRect", burstTr.GetComponent<RectTransform>());
                    Transform shineRoot = FindDeepTransform(ch, "VFX_MaxShineSweep");
                    if (shineRoot != null) SetField(hnv, "maxShineRoot", shineRoot.gameObject);
                    Transform shineBar = FindDeepTransform(ch, "IMG_ShineBar");
                    if (shineBar != null) SetField(hnv, "maxShineBarRect", shineBar.GetComponent<RectTransform>());

                    nodeViews.Add(hnv);
                }
            }
            SetObjectArrayField(view, "hexNodes", nodeViews.ToArray());

            // Bind all HexLineViews (Lines_Layer/Line_<childNodeId> + IMG_LineEnergy)
            var lineViews = new List<Object>();
            Transform linesLayer = FindDeepTransform(skillTreeGo.transform, "Lines_Layer");
            if (linesLayer != null)
            {
                for (int i = 0; i < linesLayer.childCount; i++)
                {
                    Transform ch = linesLayer.GetChild(i);
                    if (!ch.name.StartsWith("Line_")) continue;
                    string childId = ch.name.Substring("Line_".Length);

                    HexLineView hlv = GetOrAdd<HexLineView>(ch.gameObject);
                    SetStringField(hlv, "childNodeId", childId);
                    Image lineEnergyImg = FindDeepComp<Image>(ch, "IMG_LineEnergy");
                    SetField(hlv, "energyFillImage", lineEnergyImg != null ? lineEnergyImg : ch.GetComponent<Image>());
                    lineViews.Add(hlv);
                }
            }
            SetObjectArrayField(view, "hexLines", lineViews.ToArray());

            // Bind all 6 PrestigePerkCardViews (Perk_<perkId>) + VFX_CosmicWave
            var perkViews = new List<Object>();
            Transform[] allTr = skillTreeGo.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allTr.Length; i++)
            {
                if (!allTr[i].name.StartsWith("Perk_")) continue;
                string perkId = allTr[i].name.Substring("Perk_".Length);

                PrestigePerkCardView card = GetOrAdd<PrestigePerkCardView>(allTr[i].gameObject);
                SetStringField(card, "perkId", perkId);
                SetField(card, "nameText", FindDeepComp<TMP_Text>(allTr[i], "TXT_PerkName"));
                SetField(card, "descText", FindDeepComp<TMP_Text>(allTr[i], "TXT_PerkDesc"));
                SetField(card, "buyButton", FindDeepComp<Button>(allTr[i], "BTN_BuyPP"));
                SetField(card, "costPPText", FindDeepComp<TMP_Text>(allTr[i], "TXT_CostPP"));
                SetField(card, "cosmicWaveImage", FindDeepComp<Image>(allTr[i], "VFX_CosmicWave"));
                perkViews.Add(card);
            }
            SetObjectArrayField(view, "perkCards", perkViews.ToArray());

            // Bind §3.7 Juice Pools (FloatingStatPop_Pool, VFX_SparkBurst_Pool, VFX_RebirthFlash, RebirthCelebration_Banner)
            Transform statPoolTr = FindDeepTransform(skillTreeGo.transform, "FloatingStatPop_Pool");
            if (statPoolTr != null)
            {
                var pops = new List<Object>();
                for (int i = 0; i < statPoolTr.childCount; i++)
                {
                    TMP_Text txt = statPoolTr.GetChild(i).GetComponent<TMP_Text>();
                    if (txt != null) pops.Add(txt);
                }
                SetObjectArrayField(view, "floatingStatPopPool", pops.ToArray());
            }

            Transform sparkPoolTr = FindDeepTransform(skillTreeGo.transform, "VFX_SparkBurst_Pool");
            if (sparkPoolTr != null)
            {
                var sparks = new List<Object>();
                for (int i = 0; i < sparkPoolTr.childCount; i++)
                {
                    Image img = sparkPoolTr.GetChild(i).GetComponent<Image>();
                    if (img != null) sparks.Add(img);
                }
                SetObjectArrayField(view, "sparkBurstPool", sparks.ToArray());
            }

            SetField(view, "rebirthFlashImage", FindDeepComp<Image>(skillTreeGo.transform, "VFX_RebirthFlash"));
            Transform rebirthBanner = FindDeepTransform(skillTreeGo.transform, "RebirthCelebration_Banner");
            if (rebirthBanner != null)
            {
                SetField(view, "rebirthBannerRoot", rebirthBanner.gameObject);
                SetField(view, "rebirthBannerText", FindDeepComp<TMP_Text>(rebirthBanner, "TXT_RebirthReward"));
            }
        }

        private static void WirePrestigeModalView(
            GameObject modalGo,
            PrestigeManager prestigeManager,
            UpgradeManager upgradeManager,
            RunEventsSO runEvents,
            UIRequestEventsSO uiRequests)
        {
            if (modalGo == null) return;

            PrestigeModalView view = GetOrAdd<PrestigeModalView>(modalGo);
            SetField(view, "prestigeManager", prestigeManager);
            SetField(view, "upgradeManager", upgradeManager);
            SetField(view, "runEvents", runEvents);
            SetField(view, "uiRequests", uiRequests);

            SetField(view, "modalTitleText", FindDeepComp<TMP_Text>(modalGo.transform, "TXT_ModalTitle"));
            Transform rowPP = FindDeepTransform(modalGo.transform, "Row_PP");
            Transform rowCoin = FindDeepTransform(modalGo.transform, "Row_CoinMult");
            Transform rowCar = FindDeepTransform(modalGo.transform, "Row_NewCar");
            Transform rowBiome = FindDeepTransform(modalGo.transform, "Row_NewBiome");
            if (rowPP != null) SetField(view, "ppGainText", FindDeepComp<TMP_Text>(rowPP, "TXT_Line"));
            if (rowCoin != null) SetField(view, "coinMultGainText", FindDeepComp<TMP_Text>(rowCoin, "TXT_Line"));
            if (rowCar != null) SetField(view, "newCarGainText", FindDeepComp<TMP_Text>(rowCar, "TXT_Line"));
            if (rowBiome != null) SetField(view, "newBiomeGainText", FindDeepComp<TMP_Text>(rowBiome, "TXT_Line"));
            SetField(view, "resetDescText", FindDeepComp<TMP_Text>(modalGo.transform, "TXT_ResetDesc"));
            SetField(view, "holdLabelText", FindDeepComp<TMP_Text>(modalGo.transform, "TXT_HoldLabel"));
            SetField(view, "starburstTransform", FindDeepTransform(modalGo.transform, "VFX_Starburst"));
            Transform vortexTr = FindDeepTransform(modalGo.transform, "VFX_HoldVortex");
            if (vortexTr != null) SetField(view, "holdVortexRect", vortexTr.GetComponent<RectTransform>());

            Button confirmBtn = FindDeepComp<Button>(modalGo.transform, "BTN_ConfirmHold");
            SetField(view, "confirmHoldButton", confirmBtn);
            if (confirmBtn != null)
            {
                HoldToConfirmButton hold = GetOrAdd<HoldToConfirmButton>(confirmBtn.gameObject);
                SetField(hold, "holdDurationSeconds", 1.0f);
                Image holdFill = FindDeepComp<Image>(confirmBtn.transform, "IMG_HoldProgress");
                if (holdFill != null) SetField(hold, "progressFillImage", holdFill);
                SetField(view, "confirmHoldTrigger", hold);
            }

            SetField(view, "cancelButton", FindDeepComp<Button>(modalGo.transform, "BTN_Cancel"));
            SetField(view, "closeXButton", FindDeepComp<Button>(modalGo.transform, "BTN_CloseX"));
            Transform dimmer = FindDeepTransform(modalGo.transform, "IMG_Dimmer");
            if (dimmer != null)
            {
                Button dBtn = GetOrAdd<Button>(dimmer.gameObject);
                dBtn.transition = Selectable.Transition.None;
                SetField(view, "dimmerButton", dBtn);
            }
        }

        private static void WireCarShopView(
            GameObject tabCarsGo,
            UpgradeManager upgradeManager,
            VehicleVisualHost visualHost,
            EconomyEventsSO economyEvents,
            UIRequestEventsSO uiRequests)
        {
            GarageCarShopView shop = GetOrAdd<GarageCarShopView>(tabCarsGo);
            SetField(shop, "upgradeManager", upgradeManager);
            SetField(shop, "vehicleVisualHost", visualHost);
            SetField(shop, "uiPalette", AssetDatabase.LoadAssetAtPath<UIPaletteSO>($"{ConfigsDir}/UIPalette.asset"));
            SetField(shop, "economyEvents", economyEvents);
            SetField(shop, "uiRequests", uiRequests);

            SetField(shop, "carNameText", FindDeepComp<TMP_Text>(tabCarsGo.transform, "TXT_CarName"));
            SetField(shop, "carTierText", FindDeepComp<TMP_Text>(tabCarsGo.transform, "TXT_CarTier"));
            Transform starsRow = FindDeepTransform(tabCarsGo.transform, "TuneStars_Row");
            if (starsRow != null)
            {
                SetField(shop, "tuneStarsRow", starsRow.gameObject);
                var stars = new List<Object>();
                for (int i = 1; i <= 5; i++)
                {
                    Image img = FindDeepComp<Image>(starsRow, $"IMG_Star_{i}");
                    if (img != null) stars.Add(img);
                }
                SetObjectArrayField(shop, "tuneStarImages", stars.ToArray());
            }

            Transform statSpeed = FindDeepTransform(tabCarsGo.transform, "Stat_Speed");
            Transform statFuel = FindDeepTransform(tabCarsGo.transform, "Stat_Fuel");
            Transform statArmor = FindDeepTransform(tabCarsGo.transform, "Stat_Armor");
            if (statSpeed != null) SetField(shop, "statSpeedFill", FindFilledImage(statSpeed));
            if (statFuel != null) SetField(shop, "statFuelFill", FindFilledImage(statFuel));
            if (statArmor != null) SetField(shop, "statArmorFill", FindFilledImage(statArmor));
            SetField(shop, "perkDescText", FindDeepComp<TMP_Text>(tabCarsGo.transform, "TXT_PerkDesc"));

            var thumbs = new List<Object>();
            Transform[] carTabChildren = tabCarsGo.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < 11; i++)
            {
                string prefix = $"CarThumb_{i:00}";
                for (int c = 0; c < carTabChildren.Length; c++)
                {
                    if (carTabChildren[c].name.StartsWith(prefix))
                    {
                        Button btn = carTabChildren[c].GetComponent<Button>();
                        if (btn != null)
                        {
                            thumbs.Add(btn);
                            break;
                        }
                    }
                }
            }
            SetObjectArrayField(shop, "carThumbButtons", thumbs.ToArray());

            Transform lockedBtn = FindDeepTransform(tabCarsGo.transform, "BTN_CarLocked");
            if (lockedBtn != null) SetField(shop, "lockedButtonRoot", lockedBtn.gameObject);
            SetField(shop, "unlockDistText", FindDeepComp<TMP_Text>(tabCarsGo.transform, "TXT_UnlockDist"));
            SetField(shop, "buyButton", FindDeepComp<Button>(tabCarsGo.transform, "BTN_CarBuy"));
            SetField(shop, "carCostText", FindDeepComp<TMP_Text>(tabCarsGo.transform, "TXT_CarCost"));
            Transform ownedRow = FindDeepTransform(tabCarsGo.transform, "OwnedActions_Row");
            if (ownedRow != null) SetField(shop, "ownedActionsRow", ownedRow.gameObject);
            SetField(shop, "equipButton", FindDeepComp<Button>(tabCarsGo.transform, "BTN_CarEquip"));
            SetField(shop, "equipButtonText", FindDeepComp<TMP_Text>(tabCarsGo.transform, "TXT_Equip"));
            SetField(shop, "tuneButton", FindDeepComp<Button>(tabCarsGo.transform, "BTN_CarTune"));
            SetField(shop, "tuneButtonText", FindDeepComp<TMP_Text>(tabCarsGo.transform, "TXT_Tune"));
        }

        private static void WireMissionsView(
            GameObject tabMissionsGo,
            MissionManager missionManager,
            EconomyEventsSO economyEvents,
            UIRequestEventsSO uiRequests)
        {
            GarageMissionsView view = GetOrAdd<GarageMissionsView>(tabMissionsGo);
            SetField(view, "missionManager", missionManager);
            SetField(view, "economyEvents", economyEvents);
            SetField(view, "uiRequests", uiRequests);

            SerializedObject so = new SerializedObject(view);
            SerializedProperty slotsProp = so.FindProperty("slots");
            slotsProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                Transform slotTr = FindDeepTransform(tabMissionsGo.transform, $"MissionSlot_{i}");
                if (slotTr == null) continue;
                SerializedProperty el = slotsProp.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("root").objectReferenceValue = slotTr.gameObject;
                el.FindPropertyRelative("descText").objectReferenceValue = FindDeepComp<TMP_Text>(slotTr, "TXT_MissionDesc");
                el.FindPropertyRelative("progressFill").objectReferenceValue = FindDeepComp<Image>(slotTr, "IMG_ProgressFill");
                el.FindPropertyRelative("progressText").objectReferenceValue = FindDeepComp<TMP_Text>(slotTr, "TXT_Progress");
                el.FindPropertyRelative("rewardText").objectReferenceValue = FindDeepComp<TMP_Text>(slotTr, "TXT_Reward");
                el.FindPropertyRelative("claimButton").objectReferenceValue = FindDeepComp<Button>(slotTr, "BTN_Claim");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Image FindFilledImage(Transform root)
        {
            Image[] imgs = root.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < imgs.Length; i++)
            {
                if (imgs[i].type == Image.Type.Filled || imgs[i].name.Contains("Fill")) return imgs[i];
            }
            return null;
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

        private static GameObject FindOrInstantiateUI(Transform parent, string existingChildName, string prefabPath)
        {
            if (parent != null)
            {
                Transform existing = parent.Find(existingChildName);
                if (existing != null) return existing.gameObject;
            }
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = existingChildName;
            return instance;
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

        private static Transform FindDeepTransform(Transform root, string targetName)
        {
            if (root == null) return null;
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == targetName) return children[i];
            }
            return null;
        }

        private static T FindDeepComp<T>(Transform root, string targetName) where T : Component
        {
            Transform tr = FindDeepTransform(root, targetName);
            return tr != null ? tr.GetComponent<T>() : null;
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

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == scenePath || !File.Exists(s.path) || s.path.EndsWith("SampleScene.unity"));
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
