using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// Bàn chơi: đọc LevelData, tạo khung + cổng + khối, xử lý kéo thả và luật thoát.
// Va chạm dùng mảng lưới _occ (ô nào đang có khối nào), không dùng vật lý.
public class Board : MonoBehaviour
{
    [Tooltip("Danh sách màn theo thứ tự chơi")]
    [SerializeField] private LevelList levelList;
    [Tooltip("Chỉ để test: bấm Play thẳng từ scene này (không qua menu) thì chơi màn này. Để trống = màn 1 trong danh sách.")]
    [FormerlySerializedAs("level")]
    [SerializeField] private LevelData testLevel;
    [Tooltip("Sprite vuông dùng vẽ nền, khung, cổng. Để trống thì lấy sprite của khối đầu tiên.")]
    [SerializeField] private Sprite tileSprite;
    [Tooltip("Độ dày viền quanh mỗi khối (1 = một ô)")]
    [Range(0f, 0.2f)] [SerializeField] private float blockBorder = 0.07f;
    [Tooltip("Màu viền = màu khối nhân với số này (nhỏ = tối hơn)")]
    [Range(0f, 1f)] [SerializeField] private float blockBorderDarken = 0.6f;
    [SerializeField] private Color frameColor = new Color(0.42f, 0.27f, 0.72f);
    [SerializeField] private Color floorColor = new Color(0.17f, 0.15f, 0.30f);
    [SerializeField] private Color cellColor = new Color(0.22f, 0.20f, 0.38f);

    [Header("Tự co bàn cho vừa màn hình")]
    [Tooltip("Bàn lớn thì tự thu nhỏ và nằm dưới phần UI phía trên")]
    [SerializeField] private bool fitToScreen = true;
    [Tooltip("UI ở mép trên (TimerText). Bàn sẽ nằm dưới mép dưới của nó.")]
    [SerializeField] private RectTransform topUI;
    [Tooltip("Phần màn hình chừa ở trên khi chưa gán Top UI (0.12 = 12%)")]
    [Range(0f, 0.5f)] [SerializeField] private float topReserve = 0.12f;
    [Range(0f, 0.3f)] [SerializeField] private float bottomReserve = 0.04f;
    [Tooltip("Khoảng trống quanh khung bàn (đơn vị ô)")]
    [SerializeField] private float screenPadding = 0.3f;
    [Tooltip("Không phóng to hơn mức này (1 = cỡ gốc, bàn nhỏ giữ nguyên cỡ)")]
    [SerializeField] private float maxScale = 1f;

    public UnityEvent onLevelComplete;   // gắn UI thắng màn vào đây

    public int CurrentIndex { get; private set; }            // -1 nếu đang chơi testLevel ngoài danh sách
    public bool HasNextLevel => levelList != null && CurrentIndex >= 0 && CurrentIndex + 1 < levelList.Count;
    public LevelData CurrentLevel => _level;

    // Gọi mỗi khi dựng xong một màn (lần đầu, Restart, Next) => đồng hồ, UI đặt lại theo màn mới.
    public event System.Action LevelLoaded;

    // false = khoá kéo thả (ví dụ hết giờ). Tự bật lại khi nạp màn mới.
    public bool Interactive { get; set; } = true;

    // true ngay khi khối cuối cùng bắt đầu được hút ra (trước khi hiệu ứng chạy xong).
    public bool IsCleared
    {
        get
        {
            if (_occ == null) return false;
            foreach (var b in _blocks) if (b != null && !b.Exiting) return false;
            return true;
        }
    }

    const float FrameThickness = 0.4f;
    const float MaxStep = 0.2f;          // chia nhỏ mỗi lần kéo để khối không xuyên qua khối khác

    LevelData _level;
    int _w, _h;
    int[,] _occ;                          // -1 = trống, >= 0 = chỉ số khối
    readonly List<Block> _blocks = new List<Block>();
    readonly List<Vector2Int> _cellPos = new List<Vector2Int>();   // vị trí đã căn ô của từng khối
    Camera _cam;

    Block _drag;
    int _dragIndex;
    Vector2 _grabOffset;
    Vector2Int _dragStartCell;
    int _blocksLeft;
    Vector3 _homePos;
    Vector2Int _lastScreen;

    void Start()
    {
        _cam = Camera.main;
        _homePos = transform.position;
        if (GameSession.HasSelection && levelList != null)
            LoadLevel(GameSession.SelectedLevel);         // vào từ menu
        else if (testLevel != null)
            LoadLevel(testLevel);                         // bấm Play thẳng trong Editor
        else
            LoadLevel(0);
    }

    // ---------------- Nạp màn ----------------

    // Nạp màn thứ index (đếm từ 0) trong LevelList.
    public void LoadLevel(int index)
    {
        var data = levelList != null ? levelList.Get(index) : null;
        if (data == null) { Debug.LogError($"Board: không có màn số {index} trong LevelList"); return; }
        CurrentIndex = index;
        Build(data);
    }

    // Nạp một LevelData bất kỳ (dùng khi test). Nếu nó có trong danh sách thì vẫn biết đang ở màn mấy.
    public void LoadLevel(LevelData data)
    {
        CurrentIndex = levelList != null ? levelList.levels.IndexOf(data) : -1;
        Build(data);
    }

    public void Restart()
    {
        if (_level != null) LoadLevel(_level);
    }

    public void LoadNextLevel()
    {
        if (HasNextLevel) LoadLevel(CurrentIndex + 1);
    }

    // Xoá bàn đang có (khung, cổng, khối) trước khi dựng màn mới.
    void Clear()
    {
        _drag = null;
        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);
        _blocks.Clear();
        _cellPos.Clear();
        _occ = null;
    }

    // ---------------- Dựng bàn ----------------

    void Build(LevelData data)
    {
        Clear();
        _level = data;
        _w = _level.width;
        _h = _level.height;
        if (tileSprite == null && _level.blocks.Count > 0 && _level.blocks[0].prefab != null)
            tileSprite = _level.blocks[0].prefab.GetComponentInChildren<SpriteRenderer>().sprite;

        MakeSprite("Frame", new Vector2((_w - 1) * 0.5f, (_h - 1) * 0.5f), new Vector2(_w + FrameThickness * 2, _h + FrameThickness * 2), frameColor, 1);
        MakeSprite("Floor", new Vector2((_w - 1) * 0.5f, (_h - 1) * 0.5f), new Vector2(_w, _h), floorColor, 2);
        for (int x = 0; x < _w; x++)
            for (int y = 0; y < _h; y++)
                MakeSprite("Cell", new Vector2(x, y), new Vector2(0.92f, 0.92f), cellColor, 3);

        foreach (var g in _level.gates) BuildGate(g);

        // Mask = lòng bàn chơi, khối trượt qua tường sẽ biến mất như bị hút vào cổng.
        var mask = new GameObject("BoardMask").AddComponent<SpriteMask>();
        mask.transform.SetParent(transform, false);
        mask.sprite = tileSprite;
        mask.transform.position = GridToWorld(new Vector2((_w - 1) * 0.5f, (_h - 1) * 0.5f));
        var ms = (Vector2)tileSprite.bounds.size;
        mask.transform.localScale = new Vector3(_w / ms.x, _h / ms.y, 1);

        _occ = new int[_w, _h];
        for (int i = 0; i < _level.blocks.Count; i++)
        {
            var spawn = _level.blocks[i];
            var go = Instantiate(spawn.prefab, transform);
            go.name = $"{spawn.prefab.name} ({spawn.color})";
            var block = go.AddComponent<Block>();
            block.Init(this, spawn.color, spawn.cell, spawn.rotation, blockBorder, blockBorderDarken);
            _blocks.Add(block);
            _cellPos.Add(spawn.cell);
        }
        _blocksLeft = _blocks.Count;
        RebuildOccupancy();
        Interactive = true;
        FitToScreen();
        LevelLoaded?.Invoke();
    }

    void BuildGate(LevelData.GateData g)
    {
        float t = FrameThickness;
        Vector2 center, size;
        // Toạ độ lưới: ô (x,y) có tâm tại (x,y); mép bàn ở -0.5 và w-0.5.
        float mid = g.start + (g.length - 1) * 0.5f;
        switch (g.side)
        {
            case GateSide.Top: center = new Vector2(mid, _h - 0.5f + t * 0.5f); size = new Vector2(g.length - 0.1f, t); break;
            case GateSide.Bottom: center = new Vector2(mid, -0.5f - t * 0.5f); size = new Vector2(g.length - 0.1f, t); break;
            case GateSide.Left: center = new Vector2(-0.5f - t * 0.5f, mid); size = new Vector2(t, g.length - 0.1f); break;
            default: center = new Vector2(_w - 0.5f + t * 0.5f, mid); size = new Vector2(t, g.length - 0.1f); break;
        }
        MakeSprite($"Gate {g.side} {g.color}", center, size, Palette.Get(g.color), 5);
    }

    SpriteRenderer MakeSprite(string name, Vector2 gridCenter, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = GridToWorld(gridCenter);
        var sprSize = tileSprite != null ? (Vector2)tileSprite.bounds.size : Vector2.one;
        go.transform.localScale = new Vector3(size.x / sprSize.x, size.y / sprSize.y, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = tileSprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    // Bàn được căn giữa tại vị trí của object Board; tính cả scale của Board (khi tự co cho vừa màn hình).
    Vector2 HalfSize => new Vector2((_w - 1) * 0.5f, (_h - 1) * 0.5f);

    public Vector3 GridToWorld(Vector2 grid) => transform.TransformPoint(grid - HalfSize);

    Vector2 WorldToGrid(Vector2 world) => (Vector2)transform.InverseTransformPoint(world) + HalfSize;

    // Co bàn (không bao giờ to hơn maxScale) và đặt vào giữa vùng trống bên dưới UI phía trên.
    void FitToScreen()
    {
        _lastScreen = new Vector2Int(Screen.width, Screen.height);
        if (!fitToScreen || _cam == null || !_cam.orthographic || _w == 0) return;

        float camH = 2f * _cam.orthographicSize, camW = camH * _cam.aspect;
        float top = topReserve;
        if (topUI != null && Screen.height > 0)
        {
            Canvas.ForceUpdateCanvases();
            var canvas = topUI.GetComponentInParent<Canvas>();
            Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var corners = new Vector3[4];
            topUI.GetWorldCorners(corners);
            float bottomPx = Mathf.Min(RectTransformUtility.WorldToScreenPoint(uiCam, corners[0]).y,
                                       RectTransformUtility.WorldToScreenPoint(uiCam, corners[3]).y);
            top = Mathf.Clamp01(1f - bottomPx / Screen.height);
        }

        float availH = camH * Mathf.Max(0.1f, 1f - top - bottomReserve);
        float boardW = _w + 2 * FrameThickness + 2 * screenPadding;
        float boardH = _h + 2 * FrameThickness + 2 * screenPadding;
        float s = Mathf.Min(maxScale, availH / boardH, camW / boardW);
        transform.localScale = new Vector3(s, s, 1f);

        float camTop = _cam.transform.position.y + camH * 0.5f;
        float bandCenterY = camTop - camH * top - availH * 0.5f;
        transform.position = new Vector3(_homePos.x, bandCenterY, _homePos.z);
    }

    void RebuildOccupancy()
    {
        for (int x = 0; x < _w; x++) for (int y = 0; y < _h; y++) _occ[x, y] = -1;
        for (int i = 0; i < _blocks.Count; i++)
        {
            if (_blocks[i] == null || _blocks[i].Exiting) continue;
            foreach (var c in _blocks[i].Cells) _occ[_cellPos[i].x + c.x, _cellPos[i].y + c.y] = i;
        }
    }

    // ---------------- Kéo thả ----------------

    void Update()
    {
        // Đổi cỡ cửa sổ (trình duyệt, xoay điện thoại) thì co lại bàn cho vừa.
        if (Screen.width != _lastScreen.x || Screen.height != _lastScreen.y) FitToScreen();

        var pointer = Pointer.current;
        if (pointer == null || _cam == null || _occ == null) return;
        if (!Interactive) { if (_drag != null) EndDrag(); return; }   // đang kéo dở thì thả xuống

        Vector2 screen = pointer.position.ReadValue();
        Vector2 grid = WorldToGrid(_cam.ScreenToWorldPoint(screen));

        if (_drag == null && pointer.press.wasPressedThisFrame) TryBeginDrag(grid);
        if (_drag != null)
        {
            if (pointer.press.isPressed) DragTo(grid);
            else EndDrag();
        }
    }

    void TryBeginDrag(Vector2 grid)
    {
        int cx = Mathf.RoundToInt(grid.x), cy = Mathf.RoundToInt(grid.y);
        if (cx < 0 || cy < 0 || cx >= _w || cy >= _h) return;
        int index = _occ[cx, cy];
        if (index < 0) return;
        _drag = _blocks[index];
        _dragIndex = index;
        _dragStartCell = _cellPos[index];
        _grabOffset = grid - _drag.GridPos;
        _drag.SetLifted(true);
    }

    void DragTo(Vector2 grid)
    {
        Vector2 pos = _drag.GridPos;
        Vector2 target = grid - _grabOffset;

        for (int i = 0; i < 60; i++)
        {
            Vector2 delta = target - pos;
            if (delta.sqrMagnitude < 1e-6f) break;

            // Trục chính = hướng người chơi đang kéo nhiều hơn. Đi trục chính trước.
            bool majorX = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
            float sMajor = Mathf.Clamp(majorX ? delta.x : delta.y, -MaxStep, MaxStep);
            float sMinor = Mathf.Clamp(majorX ? delta.y : delta.x, -MaxStep, MaxStep);

            bool movedMajor = false, movedMinor = false;
            if (Mathf.Abs(sMajor) > 1e-5f)
            {
                movedMajor = majorX ? TryMove(ref pos, sMajor, 0) : TryMove(ref pos, 0, sMajor);
                // Bị chặn vì hơi lệch hàng (ví dụ đang lách vào khe giữa 2 khối): hút thẳng về hàng gần nhất
                // rồi đi tiếp, dù tay đang lệch hướng nào. Không đi được thì giữ nguyên như cũ.
                if (!movedMajor) movedMajor = AlignAndMove(ref pos, majorX, sMajor);
            }
            if (Mathf.Abs(sMinor) > 1e-5f)
                movedMinor = majorX ? TryMove(ref pos, 0, sMinor) : TryMove(ref pos, sMinor, 0);

            _drag.GridPos = pos;
            if (TryExitWhileDragging()) return;
            if (!movedMajor && !movedMinor) break;
        }
    }

    bool TryMove(ref Vector2 pos, float dx, float dy)
    {
        var t = new Vector2(pos.x + dx, pos.y + dy);
        if (FitsContinuous(t)) { pos = Clean(t); return true; }
        // Bị chặn: đi tới sát mép ô theo hướng đó.
        if (dx > 0) t.x = Mathf.Floor(t.x); else if (dx < 0) t.x = Mathf.Ceil(t.x);
        if (dy > 0) t.y = Mathf.Floor(t.y); else if (dy < 0) t.y = Mathf.Ceil(t.y);
        float progress = (t.x - pos.x) * dx + (t.y - pos.y) * dy;
        if (progress > 1e-5f && FitsContinuous(t)) { pos = Clean(t); return true; }
        return false;
    }

    // Căn trục phụ về hàng/cột gần nhất (lệch tối đa AlignAssist ô) rồi thử đi trục chính.
    // Chỉ giữ kết quả nếu nhờ căn mà đi được; không thì trả khối về chỗ cũ.
    const float AlignAssist = 0.45f;
    bool AlignAndMove(ref Vector2 pos, bool majorX, float step)
    {
        float v = majorX ? pos.y : pos.x;
        float r = Mathf.Floor(v + 0.5f);
        if (Mathf.Abs(r - v) < 1e-4f || Mathf.Abs(r - v) > AlignAssist) return false;
        // Lệch dưới 1 ô nên chỉ cần kiểm chỗ đích là đủ (chỗ đang đứng vốn đã trống).
        var aligned = majorX ? new Vector2(pos.x, r) : new Vector2(r, pos.y);
        if (!FitsContinuous(aligned)) return false;
        bool moved = majorX ? TryMove(ref aligned, step, 0) : TryMove(ref aligned, 0, step);
        if (moved) pos = aligned;
        return moved;
    }

    static Vector2 Clean(Vector2 p)
    {
        if (Mathf.Abs(p.x - Mathf.Round(p.x)) < 1e-3f) p.x = Mathf.Round(p.x);
        if (Mathf.Abs(p.y - Mathf.Round(p.y)) < 1e-3f) p.y = Mathf.Round(p.y);
        return p;
    }

    // Khối nằm lệch giữa các ô: mọi ô nó chạm một phần đều phải trống.
    bool FitsContinuous(Vector2 p)
    {
        const float eps = 1e-4f;
        foreach (var c in _drag.Cells)
        {
            float x = p.x + c.x, y = p.y + c.y;
            int x0 = Mathf.FloorToInt(x + eps), x1 = Mathf.CeilToInt(x - eps);
            int y0 = Mathf.FloorToInt(y + eps), y1 = Mathf.CeilToInt(y - eps);
            for (int gx = x0; gx <= x1; gx++)
                for (int gy = y0; gy <= y1; gy++)
                    if (!IsFree(gx, gy, _dragIndex)) return false;
        }
        return true;
    }

    bool FitsAt(int index, Vector2Int p)
    {
        foreach (var c in _blocks[index].Cells)
            if (!IsFree(p.x + c.x, p.y + c.y, index)) return false;
        return true;
    }

    bool IsFree(int x, int y, int self)
    {
        if (x < 0 || y < 0 || x >= _w || y >= _h) return false;
        return _occ[x, y] < 0 || _occ[x, y] == self;
    }

    bool TryExitWhileDragging()
    {
        Vector2 p = _drag.GridPos;
        var cell = new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
        if (Mathf.Abs(p.x - cell.x) > 0.3f || Mathf.Abs(p.y - cell.y) > 0.3f) return false;
        if (!FitsAt(_dragIndex, cell)) return false;
        int gate = FindExitGate(_dragIndex, cell);
        if (gate < 0) return false;
        var block = _drag;
        int index = _dragIndex;
        _drag = null;
        block.GridPos = cell;
        Exit(index, gate);
        return true;
    }

    void EndDrag()
    {
        var block = _drag;
        _drag = null;
        block.SetLifted(false);
        var p = block.GridPos;
        var cell = new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
        if (!FitsAt(_dragIndex, cell)) cell = _dragStartCell;   // phòng hờ, bình thường không xảy ra
        block.GridPos = cell;
        _cellPos[_dragIndex] = cell;
        RebuildOccupancy();

        int gate = FindExitGate(_dragIndex, cell);
        if (gate >= 0) Exit(_dragIndex, gate);
        else AudioManager.PlayDrop();   // tiếng "cốc" khi đặt khối xuống
    }

    // ---------------- Luật thoát ----------------

    int FindExitGate(int index, Vector2Int p)
    {
        for (int g = 0; g < _level.gates.Count; g++)
            if (CanExit(index, p, _level.gates[g])) return g;
        return -1;
    }

    // Đủ 4 điều kiện: cùng màu, chạm cổng, vừa khe (nằm gọn trong đoạn cổng), đường thoát trống.
    bool CanExit(int index, Vector2Int p, LevelData.GateData gate)
    {
        var b = _blocks[index];
        if (b.Color != gate.color) return false;                          // 1. cùng màu

        int minX = p.x, maxX = p.x + b.Width - 1;
        int minY = p.y, maxY = p.y + b.Height - 1;
        int end = gate.start + gate.length - 1;
        Vector2Int dir;
        switch (gate.side)
        {
            case GateSide.Top:
                if (maxY != _h - 1) return false;                         // 2. chạm tường có cổng
                if (minX < gate.start || maxX > end) return false;        // 3. vừa khe
                dir = Vector2Int.up; break;
            case GateSide.Bottom:
                if (minY != 0) return false;
                if (minX < gate.start || maxX > end) return false;
                dir = Vector2Int.down; break;
            case GateSide.Left:
                if (minX != 0) return false;
                if (minY < gate.start || maxY > end) return false;
                dir = Vector2Int.left; break;
            default:
                if (maxX != _w - 1) return false;
                if (minY < gate.start || maxY > end) return false;
                dir = Vector2Int.right; break;
        }

        foreach (var c in b.Cells)                                        // 4. đường thoát trống
        {
            var q = p + c + dir;
            while (q.x >= 0 && q.y >= 0 && q.x < _w && q.y < _h)
            {
                if (!IsFree(q.x, q.y, index)) return false;
                q += dir;
            }
        }
        return true;
    }

    void Exit(int index, int gateIndex)
    {
        var block = _blocks[index];
        block.SetLifted(false);
        AudioManager.PlayExit();        // tiếng vỡ khi khối bị hút vào cổng
        block.PlayExit(_level.gates[gateIndex].side, () =>
        {
            _blocksLeft--;
            if (_blocksLeft == 0)
            {
                Debug.Log("Level complete!");
                Progress.CompleteLevel(CurrentIndex);   // mở khoá màn kế tiếp
                onLevelComplete?.Invoke();
            }
        });
        RebuildOccupancy();   // khối đang thoát được bỏ khỏi lưới ngay
    }
}
