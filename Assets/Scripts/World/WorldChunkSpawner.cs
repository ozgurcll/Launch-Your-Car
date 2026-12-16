using System.Collections.Generic;
using UnityEngine;
using LaunchYourCar.Core;
using LaunchYourCar.Data;
using LaunchYourCar.Events;
using LaunchYourCar.Pooling;

namespace LaunchYourCar.World
{
    public static class ChunkSelectionUtility
    {
        public static ChunkDifficulty RollDifficulty(ZoneDefinition zone, float distanceMeters, float random01)
        {
            if (zone == null) return ChunkDifficulty.Easy;

            int easy = zone.easyWeight;
            int mid = zone.midWeight;
            int hard = zone.hardWeight;

            // GDD §3: Beyond 4000m, keep scaling hard chunk density.
            if (distanceMeters > 4000f)
            {
                int extraSteps = Mathf.FloorToInt((distanceMeters - 4000f) / 1000f) + 1;
                hard += extraSteps * 15;
                easy = Mathf.Max(0, easy - extraSteps * 5);
            }

            int total = easy + mid + hard;
            if (total <= 0) return ChunkDifficulty.Easy;

            float roll = Mathf.Clamp01(random01) * total;
            if (roll < easy) return ChunkDifficulty.Easy;
            if (roll < easy + mid) return ChunkDifficulty.Mid;
            return ChunkDifficulty.Hard;
        }

        public static ChunkDefinitionSO SelectChunk(
            IReadOnlyList<ChunkDefinitionSO> definitions,
            string zoneId,
            ChunkDifficulty preferredDifficulty,
            string lastChunkId,
            int consecutiveCount,
            int maxConsecutiveSameType,
            List<ChunkDefinitionSO> reusableBuffer,
            int randomIndexSeed)
        {
            if (definitions == null || definitions.Count == 0 || reusableBuffer == null) return null;

            bool blockLast = !string.IsNullOrEmpty(lastChunkId) && consecutiveCount >= maxConsecutiveSameType;

            // Pass 1: exact difficulty + zone match + consecutive guard.
            FillCandidates(definitions, zoneId, preferredDifficulty, true, blockLast ? lastChunkId : null, reusableBuffer);
            if (reusableBuffer.Count > 0)
            {
                return reusableBuffer[Mathf.Abs(randomIndexSeed) % reusableBuffer.Count];
            }

            // Pass 2: any difficulty + zone match + consecutive guard.
            FillCandidates(definitions, zoneId, preferredDifficulty, false, blockLast ? lastChunkId : null, reusableBuffer);
            if (reusableBuffer.Count > 0)
            {
                return reusableBuffer[Mathf.Abs(randomIndexSeed) % reusableBuffer.Count];
            }

            // Pass 3: fallback ignoring consecutive guard so spawning never stalls.
            FillCandidates(definitions, zoneId, preferredDifficulty, false, null, reusableBuffer);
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

        [Header("Target & Events")]
        [SerializeField] private Transform carTransform;
        [SerializeField] private RunEventsSO runEvents;

        [Header("Streaming Settings (GDD §3)")]
        [SerializeField, Min(10f)] private float chunkLengthMeters = 100f;
        [SerializeField, Min(2)] private int visibleChunksAhead = 4;
        [SerializeField, Min(1)] private int chunksKeptBehind = 1;
        [SerializeField, Min(1)] private int noSameTypeMoreThan = 3;
        [SerializeField] private float distanceSignOffsetX = 8.4f;

        private Transform _poolRoot;
        private Transform _activeWorldRoot;

        private readonly Dictionary<string, GameObjectPool> _roadPools = new Dictionary<string, GameObjectPool>(4);
        private readonly Dictionary<string, GameObjectPool> _objectPools = new Dictionary<string, GameObjectPool>(12);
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

        private void Awake()
        {
            InitializePools();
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

            // Only stream/despawn chunks while actively driving; prevents stale pre-teleport carZ from despawning 0..300m on Launch Again.
            if (_currentPhase != GamePhase.Driving && _currentPhase != GamePhase.RollOut) return;

            float carZ = carTransform.position.z;
            float spawnHorizon = carZ + visibleChunksAhead * chunkLengthMeters;
            int safetyCounter = 0;
            while (_nextSpawnZ <= spawnHorizon && safetyCounter++ < 16)
            {
                if (!SpawnNextChunk(isSafeStart: false)) break;
            }

            float despawnThreshold = carZ - chunksKeptBehind * chunkLengthMeters;
            safetyCounter = 0;
            while (_activeChunks.Count > 0 && _activeChunks.Peek().EndZ < despawnThreshold && safetyCounter++ < 16)
            {
                ReleaseChunk(_activeChunks.Dequeue());
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            _currentPhase = phase;
            if (phase == GamePhase.Driving)
            {
                _trackAtOrigin = false;
            }
            else if ((phase == GamePhase.Garage || phase == GamePhase.Charging) && !_trackAtOrigin)
            {
                ResetTrack();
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

            for (int i = 0; i < visibleChunksAhead + 1; i++)
            {
                SpawnNextChunk(isSafeStart: i == 0);
            }

            _trackAtOrigin = true;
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
                    if (def == null || def.prefab == null || _objectPools.ContainsKey(def.id)) continue;

                    int warm = def.id == "coin" ? 24 : 6;
                    var pool = new GameObjectPool(def.prefab, _poolRoot, defaultCapacity: warm, maxSize: 64);
                    pool.Prewarm(warm);
                    _objectPools.Add(def.id, pool);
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
                ChunkDifficulty difficulty = ChunkSelectionUtility.RollDifficulty(zone, _nextSpawnZ, Random.value);
                ChunkDefinitionSO chosen = ChunkSelectionUtility.SelectChunk(
                    chunkDefinitions,
                    zone.id,
                    difficulty,
                    _lastChunkId,
                    _consecutiveSameCount,
                    noSameTypeMoreThan,
                    _candidateBuffer,
                    Random.Range(0, 10000));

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

                    SpawnChunkObjects(chosen, _nextSpawnZ, record);
                }
            }

            _activeChunks.Enqueue(record);
            _nextSpawnZ += chunkLengthMeters;
            return true;
        }

        private void SpawnChunkObjects(ChunkDefinitionSO chunkDef, float startZ, ActiveChunkRecord record)
        {
            ChunkObjectPlacement[] placements = chunkDef.Placements;
            if (placements == null || worldObjectCatalog == null) return;

            for (int i = 0; i < placements.Length; i++)
            {
                ChunkObjectPlacement p = placements[i];
                if (!_objectPools.TryGetValue(p.objectId, out GameObjectPool objPool)) continue;

                WorldObjectDefinition def = worldObjectCatalog.FindById(p.objectId);
                if (def == null) continue;

                Vector3 worldPos = new Vector3(p.localX, p.localY, startZ + p.localZ);
                Quaternion worldRot = Quaternion.Euler(0f, p.yawDegrees, 0f);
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
                    ObjectId = p.objectId,
                    Instance = go
                });
            }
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
