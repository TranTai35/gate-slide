using System.Collections.Generic;

// Bộ giải màn: tìm số lần KÉO ít nhất để đưa hết khối ra khỏi bàn (BFS), hoặc báo màn không giải được.
// Viết bằng C# thuần (không phụ thuộc Unity) để chạy được cả trong Editor lẫn ngoài Unity.
//
// Một "nước" = một lần nhấn giữ và kéo một khối, giống hệt lúc chơi:
//  - trong một lần kéo, khối đi tới bất kỳ chỗ nào nó trượt tới được (đi vòng cũng được);
//  - kéo ngang qua chỗ thoả 4 luật thoát thì khối bị hút ra ngay (game làm vậy), nên không đi xuyên qua chỗ đó được;
//  - khối đã đứng sẵn ở chỗ thoát được thì chỉ cần chạm vào là ra (vẫn tính 1 nước).
// Thu gọn để giải được màn lớn:
//  - nếu có khối thoát được ngay thì cho nó thoát luôn: khối nào cũng phải tốn ít nhất 1 nước để ra,
//    ra sớm chỉ làm bàn trống hơn, nên không làm lời giải dài thêm;
//  - các khối giống hệt nhau (cùng hình, cùng màu) đổi chỗ cho nhau được coi là cùng một trạng thái.
public static class LevelSolver
{
    public class Block
    {
        public string Name;
        public int[] CellX, CellY;      // ô tương đối, đã chuẩn hoá về (0,0) dưới-trái
        public int Width, Height, Color;
        public int StartX, StartY;
    }

    public class Gate
    {
        public int Side, Start, Length, Color;   // Side: 0 Top, 1 Bottom, 2 Left, 3 Right
    }

    public class Result
    {
        public bool Solvable;
        public bool HitStateLimit;      // dừng vì quá nhiều trạng thái => chưa kết luận được
        public bool Cancelled;          // người dùng bấm Cancel
        public int MinMoves = -1;
        public int StatesExplored;
        public List<string> Steps = new List<string>();
        public string Error;
    }

    const int Exited = -1;

    // progress(số trạng thái) được gọi định kỳ; trả về false để huỷ.
    public static Result Solve(int boardW, int boardH, IList<Block> blocks, IList<Gate> gates,
                               int maxStates = 1_000_000, System.Func<int, bool> progress = null)
    {
        var result = new Result();
        int n = blocks.Count;
        if (n == 0) { result.Solvable = true; result.MinMoves = 0; return result; }

        // Kiểm tra dữ liệu màn trước: khối nằm ngoài bàn hoặc chồng lên nhau.
        var occ0 = new int[boardW * boardH];
        for (int i = 0; i < occ0.Length; i++) occ0[i] = -1;
        for (int i = 0; i < n; i++)
        {
            var b = blocks[i];
            for (int k = 0; k < b.CellX.Length; k++)
            {
                int x = b.StartX + b.CellX[k], y = b.StartY + b.CellY[k];
                if (x < 0 || y < 0 || x >= boardW || y >= boardH)
                { result.Error = $"{b.Name} nằm ngoài bàn ở ô ({x},{y})"; return result; }
                if (occ0[y * boardW + x] >= 0)
                { result.Error = $"{b.Name} chồng lên {blocks[occ0[y * boardW + x]].Name} ở ô ({x},{y})"; return result; }
                occ0[y * boardW + x] = i;
            }
        }

        // Nhóm khối giống hệt nhau, dùng khi tạo khoá trạng thái.
        var group = new int[n];
        var sigs = new List<string>();
        for (int i = 0; i < n; i++)
        {
            var b = blocks[i];
            var cells = new List<int>();
            for (int k = 0; k < b.CellX.Length; k++) cells.Add(b.CellY[k] * 64 + b.CellX[k]);
            cells.Sort();
            string sig = b.Color + ":" + string.Join(",", cells);
            int gi = sigs.IndexOf(sig);
            if (gi < 0) { gi = sigs.Count; sigs.Add(sig); }
            group[i] = gi;
        }
        var keyParts = new long[n];
        var keyChars = new char[n * 2];
        string Key(int[] st)
        {
            for (int i = 0; i < n; i++) keyParts[i] = ((long)group[i] << 16) | (uint)(st[i] + 2);
            System.Array.Sort(keyParts);
            for (int i = 0; i < n; i++) { keyChars[2 * i] = (char)(keyParts[i] >> 16); keyChars[2 * i + 1] = (char)(keyParts[i] & 0xFFFF); }
            return new string(keyChars);
        }

        var start = new int[n];
        for (int i = 0; i < n; i++) start[i] = blocks[i].StartY * boardW + blocks[i].StartX;

        // A*: chi phí = số nước đã đi + số khối còn lại (mỗi khối còn lại cần ít nhất 1 nước nữa,
        // nên ước lượng này không bao giờ vượt quá thật => kết quả vẫn là số nước ít nhất).
        // Mỗi trạng thái = vị trí từng khối (Exited nếu đã ra).
        var states = new List<int[]> { start };
        var parent = new List<int> { -1 };
        // Nước đi lưu bằng số (khối nào, tới ô nào); chỉ đổi ra chữ cho lời giải cuối cùng.
        var moveBlock = new List<int> { -1 };
        var moveTo = new List<int> { -1 };
        var moveExit = new List<bool> { false };
        var depth = new List<int> { 0 };
        var seen = new HashSet<string> { Key(start) };
        // Hàng đợi theo từng mức chi phí; cùng mức thì lấy trạng thái mới nhất trước (đi sâu, mau tới đích).
        var buckets = new List<Stack<int>>();
        void Push(int id)
        {
            int f = depth[id] + Remaining(states[id]);
            while (buckets.Count <= f) buckets.Add(new Stack<int>());
            buckets[f].Push(id);
        }
        Push(0);
        int bucket = 0;
        var occ = new int[boardW * boardH];
        var visited = new bool[boardW * boardH];
        var queue = new Queue<int>();
        bool IsFree(int x, int y) => x >= 0 && y >= 0 && x < boardW && y < boardH && occ[y * boardW + x] < 0;
        System.Func<int, int, bool> isFree = IsFree;   // tạo delegate một lần, không tạo lại mỗi lần kiểm
        int expanded = 0;

        var reachOf = new List<int>[n];
        while (true)
        {
            while (bucket < buckets.Count && buckets[bucket].Count == 0) bucket++;
            if (bucket >= buckets.Count) break;          // hết trạng thái để thử
            int head = buckets[bucket].Pop();
            int[] s = states[head];
            if (progress != null && ++expanded % 2000 == 0 && !progress(states.Count))
            {
                result.Cancelled = true;
                result.StatesExplored = states.Count;
                return result;
            }
            int exitBlock = -1, exitWhere = -1;
            for (int i = 0; i < n && exitBlock < 0; i++)
            {
                reachOf[i] = null;
                if (s[i] == Exited) continue;
                var b = blocks[i];

                // Lưới chiếm chỗ của các khối KHÁC khối đang kéo.
                for (int c = 0; c < occ.Length; c++) occ[c] = -1;
                for (int j = 0; j < n; j++)
                {
                    if (j == i || s[j] == Exited) continue;
                    int jx = s[j] % boardW, jy = s[j] / boardW;
                    for (int k = 0; k < blocks[j].CellX.Length; k++)
                        occ[(jy + blocks[j].CellY[k]) * boardW + jx + blocks[j].CellX[k]] = j;
                }
                // Loang mọi chỗ khối trượt tới được trong một lần kéo.
                System.Array.Clear(visited, 0, visited.Length);
                queue.Clear();
                queue.Enqueue(s[i]);
                visited[s[i]] = true;
                bool canExit = false;
                int exitAt = -1;
                var reachable = new List<int>();
                while (queue.Count > 0)
                {
                    int p = queue.Dequeue();
                    int px = p % boardW, py = p / boardW;
                    if (ExitGate(b, px, py, gates, boardW, boardH, isFree) >= 0)
                    {
                        if (!canExit) { canExit = true; exitAt = p; }
                        continue;                       // tới đây là bị hút ra, không đi xuyên qua được
                    }
                    if (p != s[i]) reachable.Add(p);
                    TryVisit(px + 1, py); TryVisit(px - 1, py); TryVisit(px, py + 1); TryVisit(px, py - 1);
                }

                void TryVisit(int x, int y)
                {
                    if (x < 0 || y < 0 || x + b.Width > boardW || y + b.Height > boardH) return;
                    int q = y * boardW + x;
                    if (visited[q]) return;
                    for (int k = 0; k < b.CellX.Length; k++)
                        if (!IsFree(x + b.CellX[k], y + b.CellY[k])) return;
                    visited[q] = true;
                    queue.Enqueue(q);
                }

                if (canExit) { exitBlock = i; exitWhere = exitAt; }
                else reachOf[i] = reachable;
            }

            if (exitBlock >= 0)
            {
                // Có khối ra được: chỉ đi nước này.
                var next = (int[])s.Clone();
                next[exitBlock] = Exited;
                Add(next, head, exitBlock, exitWhere, true, out bool solved);
                if (solved) return Finish(states.Count - 1);
                continue;
            }
            for (int i = 0; i < n; i++)
            {
                if (reachOf[i] == null) continue;
                foreach (int p in reachOf[i])
                {
                    var next = (int[])s.Clone();
                    next[i] = p;
                    Add(next, head, i, p, false, out _);
                }
            }
            if (states.Count > maxStates)
            {
                result.HitStateLimit = true;
                result.StatesExplored = states.Count;
                return result;
            }
        }

        result.StatesExplored = states.Count;
        return result;   // duyệt hết mà không dọn sạch được => không giải được

        bool Add(int[] next, int from, int blockIndex, int to, bool exits, out bool solved)
        {
            solved = false;
            if (!seen.Add(Key(next))) return false;
            states.Add(next); parent.Add(from); depth.Add(depth[from] + 1);
            moveBlock.Add(blockIndex); moveTo.Add(to); moveExit.Add(exits);
            Push(states.Count - 1);
            bool empty = true;
            foreach (int v in next) if (v != Exited) { empty = false; break; }
            solved = empty;
            return true;
        }

        Result Finish(int goal)
        {
            result.Solvable = true;
            result.MinMoves = depth[goal];
            result.StatesExplored = states.Count;
            for (int i = goal; parent[i] >= 0; i = parent[i])
                result.Steps.Add($"Kéo {blocks[moveBlock[i]].Name} tới ({moveTo[i] % boardW},{moveTo[i] / boardW})" +
                                 (moveExit[i] ? " => thoát" : ""));
            result.Steps.Reverse();
            return result;
        }
    }

    static int ExitGate(Block b, int px, int py, IList<Gate> gates, int w, int h, System.Func<int, int, bool> isFree)
    {
        for (int g = 0; g < gates.Count; g++)
        {
            var gate = gates[g];
            if (GateRules.CanExit(b.CellX, b.CellY, b.Width, b.Height, b.Color, px, py,
                                  gate.Side, gate.Start, gate.Length, gate.Color, w, h, isFree))
                return g;
        }
        return -1;
    }

    static int Remaining(int[] s)
    {
        int r = 0;
        foreach (int v in s) if (v != Exited) r++;
        return r;
    }

}
