using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// Công cụ trong Editor (không có trong bản build):
//  - Menu "Gate Slide > Solve All Levels": giải mọi màn trong LevelList, in bảng kết quả ra Console.
//  - Nút "Solve" trên Inspector của từng LevelData: giải màn đó và hiện lời giải.
[CustomEditor(typeof(LevelData))]
public class LevelSolverEditor : Editor
{
    LevelSolver.Result _result;
    double _ms;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space(8);
        if (GUILayout.Button("Solve (tìm số nước ít nhất)", GUILayout.Height(28)))
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            try { _result = SolveLevel((LevelData)target, target.name); }
            finally { EditorUtility.ClearProgressBar(); }
            _ms = sw.Elapsed.TotalMilliseconds;
        }
        if (_result != null)
            EditorGUILayout.HelpBox(Describe(_result, _ms, true), _result.Solvable ? MessageType.Info : MessageType.Warning);
    }

    [MenuItem("Gate Slide/Solve All Levels")]
    static void SolveAll()
    {
        var guids = AssetDatabase.FindAssets("t:LevelList");
        if (guids.Length == 0) { Debug.LogWarning("Không tìm thấy LevelList nào"); return; }
        var list = AssetDatabase.LoadAssetAtPath<LevelList>(AssetDatabase.GUIDToAssetPath(guids[0]));

        var sb = new StringBuilder("<b>Gate Slide – kết quả solver</b>\n");
        bool allOk = true;
        try
        {
            for (int i = 0; i < list.Count; i++)
            {
                var level = list.Get(i);
                if (level == null) { sb.AppendLine($"Màn {i + 1}: (trống)"); allOk = false; continue; }
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var r = SolveLevel(level, $"Màn {i + 1}/{list.Count} ({level.name})");
                allOk &= r.Solvable;
                sb.AppendLine($"Màn {i + 1} ({level.name}, {level.width}x{level.height}, {level.blocks.Count} khối, " +
                              $"{level.timeLimitSeconds:0}s): {Describe(r, sw.Elapsed.TotalMilliseconds, false)}");
                if (r.Cancelled) { sb.AppendLine("(đã huỷ, các màn sau chưa giải)"); break; }
            }
        }
        finally { EditorUtility.ClearProgressBar(); }
        if (allOk) Debug.Log(sb.ToString()); else Debug.LogWarning(sb.ToString());
    }

    // Chuyển LevelData (prefab + xoay) sang dữ liệu thuần cho LevelSolver.
    const int MaxStates = 1_000_000;

    public static LevelSolver.Result SolveLevel(LevelData level, string title)
    {
        var blocks = new List<LevelSolver.Block>();
        for (int i = 0; i < level.blocks.Count; i++)
        {
            var spawn = level.blocks[i];
            if (spawn.prefab == null)
                return new LevelSolver.Result { Error = $"Khối số {i} chưa gán prefab" };
            var cells = ReadShape(spawn.prefab, spawn.rotation);
            var b = new LevelSolver.Block
            {
                Name = $"{spawn.color} {spawn.prefab.name}#{i}",
                CellX = new int[cells.Count], CellY = new int[cells.Count],
                Color = (int)spawn.color, StartX = spawn.cell.x, StartY = spawn.cell.y,
            };
            for (int k = 0; k < cells.Count; k++)
            {
                b.CellX[k] = cells[k].x; b.CellY[k] = cells[k].y;
                b.Width = Mathf.Max(b.Width, cells[k].x + 1);
                b.Height = Mathf.Max(b.Height, cells[k].y + 1);
            }
            blocks.Add(b);
        }

        var gates = new List<LevelSolver.Gate>();
        foreach (var g in level.gates)
            gates.Add(new LevelSolver.Gate { Side = (int)g.side, Start = g.start, Length = g.length, Color = (int)g.color });

        // Thanh tiến trình có nút Cancel: bấm Cancel là dừng ngay, Unity không bị treo.
        return LevelSolver.Solve(level.width, level.height, blocks, gates, MaxStates, states =>
            !EditorUtility.DisplayCancelableProgressBar("Gate Slide Solver",
                $"{title}: đã thử {states:N0} trạng thái", Mathf.Clamp01((float)states / MaxStates)));
    }

    // Đọc hình khối giống hệt Block.Init: vị trí các ô con, xoay, làm tròn, dời về (0,0).
    static List<Vector2Int> ReadShape(GameObject prefab, BlockRotation rotation)
    {
        var rot = Quaternion.Euler(0, 0, 90f * (int)rotation);
        var raw = new List<Vector2Int>();
        foreach (var sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Vector3 p = rot * prefab.transform.InverseTransformPoint(sr.transform.position);
            raw.Add(new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)));
        }
        int minX = int.MaxValue, minY = int.MaxValue;
        foreach (var c in raw) { minX = Mathf.Min(minX, c.x); minY = Mathf.Min(minY, c.y); }
        var cells = new List<Vector2Int>();
        foreach (var c in raw)
        {
            var n = new Vector2Int(c.x - minX, c.y - minY);
            if (!cells.Contains(n)) cells.Add(n);
        }
        return cells;
    }

    static string Describe(LevelSolver.Result r, double ms, bool withSteps)
    {
        if (r.Error != null) return "LỖI DỮ LIỆU: " + r.Error;
        if (r.Cancelled) return $"Đã huỷ (sau {r.StatesExplored:N0} trạng thái)";
        if (r.HitStateLimit) return $"Chưa kết luận (quá {r.StatesExplored:N0} trạng thái)";
        if (!r.Solvable) return $"KHÔNG GIẢI ĐƯỢC (đã thử hết {r.StatesExplored:N0} trạng thái)";
        var s = $"giải được, ít nhất {r.MinMoves} nước ({r.StatesExplored:N0} trạng thái, {ms:0} ms)";
        if (withSteps)
            for (int i = 0; i < r.Steps.Count; i++) s += $"\n{i + 1}. {r.Steps[i]}";
        return s;
    }
}
