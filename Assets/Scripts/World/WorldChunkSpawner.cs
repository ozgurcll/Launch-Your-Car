using System.Collections.Generic;
using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Economy;
using LaunchYourCar.Events;
using LaunchYourCar.Pooling;
using LaunchYourCar.Vehicle;

namespace LaunchYourCar.World
{
    public static class ChunkSelectionUtility
    {
        public static ChunkDifficulty RollDifficulty(ZoneDefinition zone, float distanceMeters, float random01, float overdriveDensityBonus = 0f)
        {
            if (zone == null) return ChunkDifficulty.Easy;

            int easy = zone.easyWeight;
            int mid = zone.midWeight;
            int hard = zone.hardWeight;

            if (overdriveDensityBonus > 0.001f)
            {
                int shift = Mathf.RoundToInt(overdriveDensityBonus * 100f);
                hard += shift;
                easy = Mathf.Max(0, easy - shift / 2);
            }

            int total = easy + mid + hard;
            if (total <= 0) return ChunkDifficulty.Easy;

            float roll = Mathf.Clamp01(random01) * total;
            if (roll < easy) return ChunkDifficulty.Easy;
            if (roll < easy + mid) return ChunkDifficulty.Mid;
            return ChunkDifficulty.Hard;
        }

        // GDD v1.0 §6.2: 60% ObstacleOnly, 25% StuntRamp, 15% BoostOrLaunch.
        public static ChunkType RollChunkType(float random01, int obstacleWeight = 60, int stuntWeight = 25, int boostWeight = 15)
        {
            int total = obstacleWeight + stuntWeight + boostWeight;
            if (total <= 0) return ChunkType.ObstacleOnly;

            float roll = Mathf.Clamp01(random01) * total;
            if (roll < obstacleWeight) return ChunkType.ObstacleOnly;
            if (roll < obstacleWeight + stuntWeight) return ChunkType.StuntRamp;
            return ChunkType.BoostOrLaunch;
        }

        public static bool IsRamp(string objectId) => objectId == "ramp_small" || objectId == "ramp_big";

        // Stunt rings float above the road and are only reachable from a ramp launch (GDD v1.0 §6.2).
        public static bool RequiresRampLaunch(string objectId) => objectId == "stunt_ring";

        // Ramp skills multiply the launch velocity, which lifts the flight path by the same amount at every speed.
        // A raised ring is lifted with it so ramp upgrades never turn the ring into a wall.
        public static float GetRingRaiseMeters(float distanceFromRamp, float launchAngleDegrees, float rampBoostMultiplier)
        {
            if (distanceFromRamp <= 0f || rampBoostMultiplier <= 1f) return 0f;
            return distanceFromRamp * Mathf.Sin(launchAngleDegrees * Mathf.Deg2Rad) * (rampBoostMultiplier - 1f);
        }

        public static ChunkDefinitionSO SelectChunk(
            IReadOnlyList<ChunkDefinitionSO> definitions,
            string zoneId,
            ChunkDifficulty preferredDifficulty,
            string lastChunkId,
            int consecutiveCount,
            int maxConsecutiveSameType,
            List<ChunkDefinitionSO> reusableBuffer,
            int randomIndexSeed,
            ChunkType? preferredType = null)
        {
            if (definitions == null || definitions.Count == 0 || reusableBuffer == null) return null;

            bool blockLast = !string.IsNullOrEmpty(lastChunkId) && consecutiveCount >= maxConsecutiveSameType;
            string excludedId = blockLast ? lastChunkId : null;

            // Pass 1: exact difficulty + chunk type + zone + consecutive guard.
            if (preferredType.HasValue)
            {
                FillCandidates(definitions, zoneId, preferredDifficulty, true, preferredType, excludedId, reusableBuffer);
                if (reusableBuffer.Count > 0)
                {
                    return reusableBuffer[Mathf.Abs(randomIndexSeed) % reusableBuffer.Count];
                }
            }

            // Pass 2: exact difficulty + zone + consecutive guard.
            FillCandidates(definitions, zoneId, preferredDifficulty, true, null, excludedId, reusableBuffer);
            if (reusableBuffer.Count > 0)
            {
                return reusableBuffer[Mathf.Abs(randomIndexSeed) % reusableBuffer.Count];
            }

            // Pass 3: any difficulty + zone + consecutive guard.
            FillCandidates(definitions, zoneId, preferredDifficulty, false, null, excludedId, reusableBuffer);
            if (reusableBuffer.Count > 0)
            {
                return reusableBuffer[Mathf.Abs(randomIndexSeed) % reusableBuffer.Count];
            }

            // Pass 4: fallback ignoring consecutive guard so spawning never stalls.
            FillCandidates(definitions, zoneId, preferredDifficulty, false, null, null, reusableBuffer);
            if (reusableBuffer.Count > 0)
            {
                return reusableBuffer[Mathf.Abs(randomIndexSeed) % reusableBuffer.Count];
            }

            return definitions[0];
        }

        private static void FillCandidates(
            IReadOnlyList<ChunkDefinitionSO> definitions,
            string zoneId,
            ChunkDifficulty difficulty,
            bool filterDifficulty,
            ChunkType? filterType,
            string excludedChunkId,
            List<ChunkDefinitionSO> buffer)
        {
            buffer.Clear();
            for (int i = 0; i < definitions.Count; i++)
            {
                ChunkDefinitionSO def = definitions[i];
                if (def == null) continue;
                if (!def.SupportsZone(zoneId)) continue;
                if (filterDifficulty && def.Difficulty != difficulty) continue;
                if (filterType.HasValue && def.ChunkType != filterType.Value) continue;
                if (!string.IsNullOrEmpty(excludedChunkId) && def.ChunkId == excludedChunkId) continue;

                buffer.Add(def);
            }
        }
    }

    public class WorldChunkSpawner : MonoBehaviour
    {
        private struct SpawnedObjectRecord
        {
            public string ObjectId;
            public GameObject Instance;
        }

        private class ActiveChunkRecord
        {
            public string ZoneId;
            public float StartZ;
            public float EndZ;
            public GameObject RoadInstance;
            public GameObject SignInstance;
            public readonly List<SpawnedObjectRecord> Objects = new List<SpawnedObjectRecord>(24);
        }

        [Header("Configs")]
        [SerializeField] private ZoneCatalogSO zoneCatalog;
        [SerializeField] private WorldObjectCatalogSO worldObjectCatalog;
        [SerializeField] private ChunkDefinitionSO[] chunkDefinitions;
        [SerializeField] private GameObject distanceSignPrefab;
        [SerializeField] private GameObject bestMarkerPrefab;

        [Header("Target & Events")]
        [SerializeField] private Transform carTransform;
        [SerializeField] private UpgradeManager upgradeManager;
        [SerializeField] private RunEventsSO runEvents;

        [Header("Streaming Settings (GDD v1.0 §6.2)")]
        [SerializeField, Min(10f)] private float chunkLengthMeters = 100f;
        [SerializeField, Min(2)] private int visibleChunksAhead = 4;
        [SerializeField, Min(1)] private int chunksKeptBehind = 1;
        [SerializeField, Min(1)] private int noSameTypeMoreThan = 1;
        [SerializeField] private float distanceSignOffsetX = 8.4f;

        [Header("Chunk Type Weights (60 / 25 / 15)")]
        [SerializeField, Min(0)] private int obstacleOnlyWeight = 60;
        [SerializeField, Min(0)] private int stuntRampWeight = 25;
        [SerializeField, Min(0)] private int boostOrLaunchWeight = 15;

        [Header("Global Helper Object Distance Cooldowns (m)")]
        [SerializeField, Min(0f)] private float rampSmallMinDistance = 300f;
        [SerializeField, Min(0f)] private float fuelCanMinDistance = 400f;
        [SerializeField, Min(0f)] private float boostPadMinDistance = 450f;
        [SerializeField, Min(0f)] private float rampBigMinDistance = 600f;
        [SerializeField, Min(0f)] private float launchStationMinDistance = 1200f;

        [Header("Personal Best Marker")]
        [SerializeField, Min(0f)] private float bestMarkerMinDistance = 50f;

        [Header("Roll-Out Rescue Fuel Can")]
        [SerializeField, Min(0)] private int rescueFuelCansPerRun = 1;
        [SerializeField, Min(0.1f)] private float rescueFuelCanLeadSeconds = 1.2f;
        [SerializeField, Min(1f)] private float rescueFuelCanMinAhead = 15f;
        [SerializeField, Min(1f)] private float rescueFuelCanMaxAhead = 45f;
        [SerializeField, Min(0f)] private float rescueFuelCanMinSpeed = 12f;
        [SerializeField, Min(0f)] private float rescueFuelCanLaneWidth = 2.75f;
        [SerializeField, Min(0f)] private float rescueFuelCanClearanceX = 2.6f;
        [SerializeField, Min(0f)] private float rescueFuelCanClearanceZ = 6f;
        [SerializeField, Min(0f)] private float rescueFuelCanHeight = 0.8f;

        private const int RescueFuelCanLaneCount = 4;
        private const int RescueFuelCanRowAttempts = 3;

        private Transform _poolRoot;
        private Transform _activeWorldRoot;

        private readonly Dictionary<string, GameObjectPool> _roadPools = new Dictionary<string, GameObjectPool>(4);
        private readonly Dictionary<string, GameObjectPool> _objectPools = new Dictionary<string, GameObjectPool>(12);
        private readonly Dictionary<string, float> _lastSpawnedObjectZ = new Dictionary<string, float>(8);
        private GameObjectPool _signPool;

        private readonly Queue<ActiveChunkRecord> _activeChunks = new Queue<ActiveChunkRecord>(8);
        private readonly Stack<ActiveChunkRecord> _recordPool = new Stack<ActiveChunkRecord>(8);
        private readonly List<ChunkDefinitionSO> _candidateBuffer = new List<ChunkDefinitionSO>(16);

        private float _nextSpawnZ;
        private string _lastChunkId;
        private int _consecutiveSameCount;
        private bool _initialized;
        private bool _trackAtOrigin;
        private GamePhase _currentPhase = GamePhase.Garage;
        private CarController _carController;
        private GameObject _bestMarkerInstance;
        private float _bestMarkerZ;
        private int _rescueFuelCansSpawned;
        private bool _rescueFuelCanPending;

        private void Awake()
        {
            InitializePools();
            if (carTransform != null)
            {
                carTransform.TryGetComponent(out _carController);
            }
        }

        private void OnEnable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged += HandlePhaseChanged;
            }
        }

        private void OnDisable()
        {
            if (runEvents != null)
            {
                runEvents.PhaseChanged -= HandlePhaseChanged;
            }
        }

        private void Start()
        {
            if (!_trackAtOrigin)
            {
                ResetTrack();
            }
        }

        private void Update()
        {
            if (!_initialized || carTransform == null || zoneCatalog == null || chunkLengthMeters <= 1f) return;

            if (_currentPhase != GamePhase.Driving && _currentPhase != GamePhase.RollOut) return;

            // A can dropped under a flying car would be flown over, so it waits for the landing.
            if (_rescueFuelCanPending && (_carController == null || _carController.IsGrounded))
            {
                _rescueFuelCanPending = false;
                TrySpawnRescueFuelCan();
            }

            float carZ = carTransform.position.z;
            float spawnHorizon = carZ + visibleChunksAhead * chunkLengthMeters;
            int safetyCounter = 0;
            bool trackChanged = false;
            while (_nextSpawnZ <= spawnHorizon && safetyCounter++ < 16)
            {
                if (!SpawnNextChunk(isSafeStart: false)) break;
                trackChanged = true;
            }

            float despawnThreshold = carZ - chunksKeptBehind * chunkLengthMeters;
            safetyCounter = 0;
            while (_activeChunks.Count > 0 && _activeChunks.Peek().EndZ < despawnThreshold && safetyCounter++ < 16)
            {
                ReleaseChunk(_activeChunks.Dequeue());
                trackChanged = true;
            }

            if (trackChanged)
            {
                UpdateBestMarkerVisibility();
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            _currentPhase = phase;
            _rescueFuelCanPending = phase == GamePhase.RollOut;
            if (phase == GamePhase.Driving)
            {
                _trackAtOrigin = false;
            }
            else if ((phase == GamePhase.Garage || phase == GamePhase.Charging) && !_trackAtOrigin)
            {
                ResetTrack();
            }

            // Save data may load after the first ResetTrack, so the marker is re-read every time a run starts.
            if (phase == GamePhase.Charging)
            {
                RefreshBestMarker();
            }
        }

        public void ResetTrack()
        {
            if (!_initialized) InitializePools();

            while (_activeChunks.Count > 0)
            {
                ReleaseChunk(_activeChunks.Dequeue());
            }

            _nextSpawnZ = 0f;
            _lastChunkId = null;
            _consecutiveSameCount = 0;
            _lastSpawnedObjectZ.Clear();
            _rescueFuelCansSpawned = 0;

            for (int i = 0; i < visibleChunksAhead + 1; i++)
            {
                SpawnNextChunk(isSafeStart: i == 0);
            }

            _trackAtOrigin = true;
            RefreshBestMarker();
        }

        private void RefreshBestMarker()
        {
            _bestMarkerZ = upgradeManager != null ? upgradeManager.BestDistanceMeters : 0f;
            UpdateBestMarkerVisibility();
        }

        // The marker is a single instance, shown only while the road chunk under it is alive.
        private void UpdateBestMarkerVisibility()
        {
            if (bestMarkerPrefab == null || _activeWorldRoot == null) return;

            bool show = _bestMarkerZ >= bestMarkerMinDistance && FindActiveChunkAt(_bestMarkerZ) != null;
            if (show && _bestMarkerInstance == null)
            {
                _bestMarkerInstance = Instantiate(bestMarkerPrefab, _activeWorldRoot);
            }
            if (_bestMarkerInstance == null) return;

            if (show)
            {
                _bestMarkerInstance.transform.SetPositionAndRotation(new Vector3(0f, 0f, _bestMarkerZ), Quaternion.identity);
            }
            if (_bestMarkerInstance.activeSelf != show)
            {
                _bestMarkerInstance.SetActive(show);
            }
        }

        private ActiveChunkRecord FindActiveChunkAt(float worldZ)
        {
            foreach (ActiveChunkRecord record in _activeChunks)
            {
                if (worldZ >= record.StartZ && worldZ < record.EndZ) return record;
            }
            return null;
        }

        // Roll-Out rescue: one fuel_can drops ahead when fuel runs dry, so a Clutch Save is always within reach.
        private void TrySpawnRescueFuelCan()
        {
            if (_rescueFuelCansSpawned >= rescueFuelCansPerRun || carTransform == null) return;

            float speed = _carController != null ? _carController.ForwardSpeed : 0f;
            if (speed < rescueFuelCanMinSpeed) return;

            float ahead = Mathf.Clamp(speed * rescueFuelCanLeadSeconds, rescueFuelCanMinAhead, rescueFuelCanMaxAhead);

            // Same 4 ghost lanes as the V1 chunks. Start on a random lane and take the first one that is clear;
            // a fully blocked row is skipped by stepping further down the road.
            int startLane = Random.Range(0, RescueFuelCanLaneCount);
            for (int step = 0; step < RescueFuelCanRowAttempts; step++)
            {
                float worldZ = carTransform.position.z + ahead + step * rescueFuelCanClearanceZ;
                ActiveChunkRecord record = FindActiveChunkAt(worldZ);
                if (record == null) return;

                for (int i = 0; i < RescueFuelCanLaneCount; i++)
                {
                    int lane = (startLane + i) % RescueFuelCanLaneCount;
                    float laneX = (lane - (RescueFuelCanLaneCount - 1) * 0.5f) * rescueFuelCanLaneWidth;
                    if (IsRescueSpotBlocked(record, laneX, worldZ)) continue;

                    Vector3 worldPos = new Vector3(laneX, rescueFuelCanHeight, worldZ);
                    if (SpawnWorldObject("fuel_can", record.ZoneId, worldPos, Quaternion.identity, record))
                    {
                        _rescueFuelCansSpawned++;
                    }
                    return;
                }
            }
        }

        private bool IsRescueSpotBlocked(ActiveChunkRecord record, float laneX, float worldZ)
        {
            for (int i = 0; i < record.Objects.Count; i++)
            {
                GameObject instance = record.Objects[i].Instance;
                if (instance == null || !instance.activeInHierarchy) continue;

                // Coins and cans mark the free lane, so pickups never block the spot.
                WorldObjectDefinition def = worldObjectCatalog != null ? worldObjectCatalog.FindById(record.Objects[i].ObjectId) : null;
                if (def != null && def.category == WorldObjectCategory.Pickup) continue;

                Vector3 pos = instance.transform.position;
                if (Mathf.Abs(pos.z - worldZ) <= rescueFuelCanClearanceZ && Mathf.Abs(pos.x - laneX) <= rescueFuelCanClearanceX)
                {
                    return true;
                }
            }
            return false;
        }

        private void InitializePools()
        {
            if (_initialized) return;

            _poolRoot = new GameObject("_WorldPools").transform;
            _poolRoot.SetParent(transform, false);

            _activeWorldRoot = new GameObject("_ActiveTrack").transform;
            _activeWorldRoot.SetParent(transform, false);

            if (zoneCatalog != null)
            {
                for (int i = 0; i < zoneCatalog.Count; i++)
                {
                    ZoneDefinition zone = zoneCatalog.GetAt(i);
                    if (zone == null || zone.roadChunkPrefab == null || _roadPools.ContainsKey(zone.id)) continue;

                    var pool = new GameObjectPool(zone.roadChunkPrefab, _poolRoot, defaultCapacity: 6, maxSize: 12);
                    pool.Prewarm(i == 0 ? 5 : 2);
                    _roadPools.Add(zone.id, pool);
                }
            }

            if (worldObjectCatalog != null)
            {
                for (int i = 0; i < worldObjectCatalog.Count; i++)
                {
                    WorldObjectDefinition def = worldObjectCatalog.GetAt(i);
                    if (def == null) continue;

                    int warm = def.id == "coin" ? 28 : (def.category == WorldObjectCategory.Obstacle ? 12 : 4);
                    if (def.prefab != null && !_objectPools.ContainsKey(def.id))
                    {
                        var pool = new GameObjectPool(def.prefab, _poolRoot, defaultCapacity: warm, maxSize: 96);
                        pool.Prewarm(warm);
                        _objectPools.Add(def.id, pool);
                    }

                    // Prewarm biome-specific prefab override pools (Desert / Snow / future biomes).
                    if (def.biomeOverrides != null)
                    {
                        for (int b = 0; b < def.biomeOverrides.Length; b++)
                        {
                            BiomePrefabOverride ov = def.biomeOverrides[b];
                            if (ov.prefab == null || string.IsNullOrEmpty(ov.zoneId)) continue;
                            string key = GetBiomePoolKey(def.id, ov.zoneId);
                            if (_objectPools.ContainsKey(key)) continue;

                            int biomeWarm = def.category == WorldObjectCategory.Obstacle ? 6 : 2;
                            var bPool = new GameObjectPool(ov.prefab, _poolRoot, defaultCapacity: biomeWarm, maxSize: 48);
                            bPool.Prewarm(biomeWarm);
                            _objectPools.Add(key, bPool);
                        }
                    }
                }
            }

            if (distanceSignPrefab != null)
            {
                _signPool = new GameObjectPool(distanceSignPrefab, _poolRoot, defaultCapacity: 6, maxSize: 12);
                _signPool.Prewarm(5);
            }

            _initialized = true;
        }

        private bool SpawnNextChunk(bool isSafeStart)
        {
            if (zoneCatalog == null) return false;

            ZoneDefinition zone = zoneCatalog.GetZoneForDistance(_nextSpawnZ);
            if (zone == null) return false;

            ActiveChunkRecord record = _recordPool.Count > 0 ? _recordPool.Pop() : new ActiveChunkRecord();
            record.ZoneId = zone.id;
            record.StartZ = _nextSpawnZ;
            record.EndZ = _nextSpawnZ + chunkLengthMeters;
            record.Objects.Clear();
            record.RoadInstance = null;
            record.SignInstance = null;

            if (_roadPools.TryGetValue(zone.id, out GameObjectPool roadPool))
            {
                record.RoadInstance = roadPool.Get(new Vector3(0f, 0f, _nextSpawnZ), Quaternion.identity, _activeWorldRoot);
            }

            if (_signPool != null && _nextSpawnZ >= chunkLengthMeters)
            {
                Vector3 signPos = new Vector3(distanceSignOffsetX, 0f, _nextSpawnZ);
                GameObject signGo = _signPool.Get(signPos, Quaternion.identity, _activeWorldRoot);
                record.SignInstance = signGo;

                if (signGo.TryGetComponent(out DistanceSignView signView))
                {
                    signView.SetDistance(Mathf.RoundToInt(_nextSpawnZ));
                }
            }

            if (!isSafeStart && chunkDefinitions != null && chunkDefinitions.Length > 0)
            {
                float overdriveBonus = zoneCatalog.GetOverdriveDensityBonus(_nextSpawnZ);
                ChunkDifficulty difficulty = ChunkSelectionUtility.RollDifficulty(zone, _nextSpawnZ, Random.value, overdriveBonus);
                ChunkType preferredType = ChunkSelectionUtility.RollChunkType(
                    Random.value, obstacleOnlyWeight, stuntRampWeight, boostOrLaunchWeight);

                ChunkDefinitionSO chosen = ChunkSelectionUtility.SelectChunk(
                    chunkDefinitions,
                    zone.id,
                    difficulty,
                    _lastChunkId,
                    _consecutiveSameCount,
                    noSameTypeMoreThan,
                    _candidateBuffer,
                    Random.Range(0, 10000),
                    preferredType);

                if (chosen != null)
                {
                    if (chosen.ChunkId == _lastChunkId)
                    {
                        _consecutiveSameCount++;
                    }
                    else
                    {
                        _lastChunkId = chosen.ChunkId;
                        _consecutiveSameCount = 1;
                    }

                    SpawnChunkObjects(chosen, zone.id, _nextSpawnZ, record);
                }
            }

            _activeChunks.Enqueue(record);
            _nextSpawnZ += chunkLengthMeters;
            return true;
        }

        private void SpawnChunkObjects(ChunkDefinitionSO chunkDef, string zoneId, float startZ, ActiveChunkRecord record)
        {
            ChunkObjectPlacement[] placements = chunkDef.Placements;
            if (placements == null || worldObjectCatalog == null) return;

            bool hasRamp = HasSpawnableRamp(placements, startZ);

            for (int i = 0; i < placements.Length; i++)
            {
                ChunkObjectPlacement p = placements[i];
                float worldZ = startZ + p.localZ;

                // Enforce global distance cooldowns for helper objects (GDD v1.0 §6.2).
                if (!CanSpawnWithGlobalCooldown(p.objectId, worldZ)) continue;

                // A ring whose ramp was culled by its cooldown cannot be reached, so it is culled too.
                if (!hasRamp && ChunkSelectionUtility.RequiresRampLaunch(p.objectId)) continue;

                Vector3 worldPos = new Vector3(p.localX, p.localY, worldZ);
                if (p.localY > 0f && ChunkSelectionUtility.RequiresRampLaunch(p.objectId))
                {
                    worldPos.y += GetRingRaise(placements, p.localZ);
                }

                Quaternion worldRot = Quaternion.Euler(0f, p.yawDegrees, 0f);
                if (SpawnWorldObject(p.objectId, zoneId, worldPos, worldRot, record))
                {
                    RecordCooldownSpawn(p.objectId, worldZ);
                }
            }
        }

        // Rings standing above the road follow the flight path of the closest ramp before them (arch rings sunk into the road stay put).
        private float GetRingRaise(ChunkObjectPlacement[] placements, float ringLocalZ)
        {
            if (_carController == null) return 0f;

            int rampIndex = -1;
            for (int i = 0; i < placements.Length; i++)
            {
                ChunkObjectPlacement p = placements[i];
                if (!ChunkSelectionUtility.IsRamp(p.objectId) || p.localZ >= ringLocalZ) continue;
                if (rampIndex < 0 || p.localZ > placements[rampIndex].localZ) rampIndex = i;
            }
            if (rampIndex < 0) return 0f;

            ChunkObjectPlacement ramp = placements[rampIndex];
            WorldObjectDefinition rampDef = worldObjectCatalog.FindById(ramp.objectId);
            if (rampDef == null) return 0f;

            return ChunkSelectionUtility.GetRingRaiseMeters(
                ringLocalZ - ramp.localZ, rampDef.launchAngleDegrees, _carController.ActiveStats.RampBoostMultiplier);
        }

        private bool HasSpawnableRamp(ChunkObjectPlacement[] placements, float startZ)
        {
            for (int i = 0; i < placements.Length; i++)
            {
                ChunkObjectPlacement p = placements[i];
                if (ChunkSelectionUtility.IsRamp(p.objectId) && CanSpawnWithGlobalCooldown(p.objectId, startZ + p.localZ))
                {
                    return true;
                }
            }
            return false;
        }

        private bool SpawnWorldObject(string objectId, string zoneId, Vector3 worldPos, Quaternion worldRot, ActiveChunkRecord record)
        {
            WorldObjectDefinition def = worldObjectCatalog != null ? worldObjectCatalog.FindById(objectId) : null;
            if (def == null) return false;

            string poolKey = GetBiomePoolKey(objectId, zoneId);
            if (!_objectPools.TryGetValue(poolKey, out GameObjectPool objPool))
            {
                poolKey = objectId;
                if (!_objectPools.TryGetValue(poolKey, out objPool)) return false;
            }

            GameObject go = objPool.Get(worldPos, worldRot, _activeWorldRoot);

            WorldInteractable interactable = go.GetComponent<WorldInteractable>();
            if (interactable == null)
            {
                interactable = go.AddComponent<WorldInteractable>();
            }
            interactable.Configure(def);
            interactable.ResetInteractable();

            record.Objects.Add(new SpawnedObjectRecord
            {
                ObjectId = poolKey,
                Instance = go
            });
            return true;
        }

        private static string GetBiomePoolKey(string objectId, string zoneId)
        {
            return string.IsNullOrEmpty(zoneId) ? objectId : $"{objectId}__{zoneId}";
        }

        private bool CanSpawnWithGlobalCooldown(string objectId, float worldZ)
        {
            float minDist = GetMinDistanceCooldown(objectId);
            if (minDist <= 0f) return true;

            if (_lastSpawnedObjectZ.TryGetValue(objectId, out float lastZ))
            {
                return (worldZ - lastZ) >= minDist;
            }
            // Also gate very early launch_station / ramp_big spawns from 0m.
            return objectId != "launch_station" || worldZ >= 400f;
        }

        private void RecordCooldownSpawn(string objectId, float worldZ)
        {
            if (GetMinDistanceCooldown(objectId) > 0f)
            {
                _lastSpawnedObjectZ[objectId] = worldZ;
            }
        }

        private float GetMinDistanceCooldown(string objectId)
        {
            return objectId switch
            {
                "ramp_small" => rampSmallMinDistance,
                "fuel_can" => fuelCanMinDistance,
                "boost_pad" => boostPadMinDistance,
                "ramp_big" => rampBigMinDistance,
                "launch_station" => launchStationMinDistance,
                _ => 0f
            };
        }

        private void ReleaseChunk(ActiveChunkRecord record)
        {
            if (record.RoadInstance != null && _roadPools.TryGetValue(record.ZoneId, out GameObjectPool roadPool))
            {
                roadPool.Release(record.RoadInstance);
            }

            if (record.SignInstance != null && _signPool != null)
            {
                _signPool.Release(record.SignInstance);
            }

            for (int i = 0; i < record.Objects.Count; i++)
            {
                SpawnedObjectRecord obj = record.Objects[i];
                if (obj.Instance != null && _objectPools.TryGetValue(obj.ObjectId, out GameObjectPool objPool))
                {
                    objPool.Release(obj.Instance);
                }
            }

            record.Objects.Clear();
            record.RoadInstance = null;
            record.SignInstance = null;
            _recordPool.Push(record);
        }
    }
}
