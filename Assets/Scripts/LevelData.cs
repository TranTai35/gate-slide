using System;
using System.Collections.Generic;
using UnityEngine;

// Mỗi màn là một file LevelData. Toạ độ: x sang phải, y lên trên, (0,0) là ô dưới-trái.
[CreateAssetMenu(fileName = "Level_", menuName = "Gate Slide/Level")]
public class LevelData : ScriptableObject
{
    [Serializable]
    public class BlockSpawn
    {
        public GameObject prefab;        // prefab khối trắng (2block, 4big, Lblock...)
        public Vector2Int cell;          // ô đặt ô (0,0) của prefab
        public BlockColor color;
        [Tooltip("Xoay ngược chiều kim đồng hồ. Sau khi xoay, ô (0,0) là ô dưới-trái của hình.")]
        public BlockRotation rotation;
    }

    [Serializable]
    public class GateData
    {
        public GateSide side;
        [Tooltip("Ô bắt đầu dọc theo tường: x với Top/Bottom, y với Left/Right")]
        public int start;
        public int length = 1;
        public BlockColor color;
    }

    public int width = 5;
    public int height = 5;
    public float timeLimitSeconds = 120f;
    public List<BlockSpawn> blocks = new List<BlockSpawn>();
    public List<GateData> gates = new List<GateData>();
}
