using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Data
{
    [Serializable]
    public struct ChunkObjectPlacement
    {
        public string objectId;
        public float localX;
        public float localZ;
        public float localY;
        public float yawDegrees;
    }

    [CreateAssetMenu(fileName = "ChunkDefinition", menuName = "LaunchYourCar/World/Chunk Definition")]
    public class ChunkDefinitionSO : ScriptableObject
    {
        [SerializeField] private string chunkId = "chunk_easy_01";
        [SerializeField] private ChunkDifficulty difficulty = ChunkDifficulty.Easy;
        [SerializeField] private ChunkType chunkType = ChunkType.ObstacleOnly;
        [SerializeField, Min(10f)] private float lengthMeters = 100f;
        [SerializeField] private string[] allowedZoneIds;
        [SerializeField] private ChunkObjectPlacement[] placements;

        public string ChunkId => chunkId;
        public ChunkDifficulty Difficulty => difficulty;
        public ChunkType ChunkType => chunkType;
        public float LengthMeters => lengthMeters;
        public ChunkObjectPlacement[] Placements => placements;

        public bool SupportsZone(string zoneId)
        {
            if (allowedZoneIds == null || allowedZoneIds.Length == 0) return true;
            for (int i = 0; i < allowedZoneIds.Length; i++)
            {
                if (allowedZoneIds[i] == zoneId) return true;
            }
            return false;
        }
    }
}
