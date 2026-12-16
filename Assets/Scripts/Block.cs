using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Gắn vào khối lúc tạo ra từ prefab. Hình dạng khối đọc từ vị trí các ô con (Square),
// nên prefab mới chỉ cần các ô con cách nhau đúng 1 đơn vị là dùng được, không phải khai báo thêm.
public class Block : MonoBehaviour
{
    public BlockColor Color { get; private set; }
    public List<Vector2Int> Cells { get; } = new List<Vector2Int>();   // ô tương đối so với ô (0,0)
    public Vector2 GridPos;                                            // vị trí trên lưới, lẻ khi đang kéo
    public bool Exiting { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public int[] CellX { get; private set; }   // Cells tách thành mảng x / y cho GateRules
    public int[] CellY { get; private set; }

    Board _board;
    Vector2 _visualPos;
    readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
    // Mọi hình của khối (viền, mặt, góc) kèm thứ tự vẽ gốc; nhấc lên thì cộng thêm LiftOrder.
    readonly List<(SpriteRenderer sr, int order)> _layers = new List<(SpriteRenderer, int)>();
    const int BaseOrder = 10, LiftOrder = 10;

    public void Init(Board board, BlockColor color, Vector2Int cell,
                     BlockRotation rotation = BlockRotation.None, float border = 0.07f, float borderDarken = 0.6f)
    {
        _board = board;
        Color = color;

        // Xoay vị trí các ô con (không xoay cả khối, để Width/Height và toạ độ vẫn tính theo lưới).
        if (rotation != BlockRotation.None)
        {
            var rot = Quaternion.Euler(0, 0, 90f * (int)rotation);
            foreach (Transform child in transform)
            {
                child.localPosition = rot * child.localPosition;
                child.localRotation = rot * child.localRotation;
            }
        }

        // Đọc hình dạng từ các ô con.
        GetComponentsInChildren(_renderers);
        var raw = new List<Vector2Int>();
        foreach (var sr in _renderers)
        {
            Vector3 p = transform.InverseTransformPoint(sr.transform.position);
            raw.Add(new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)));
        }
        int minX = int.MaxValue, minY = int.MaxValue;
        foreach (var c in raw) { minX = Mathf.Min(minX, c.x); minY = Mathf.Min(minY, c.y); }
        foreach (var c in raw)
        {
            var n = new Vector2Int(c.x - minX, c.y - minY);
            if (!Cells.Contains(n)) Cells.Add(n);
            Width = Mathf.Max(Width, n.x + 1);
            Height = Mathf.Max(Height, n.y + 1);
        }
        CellX = new int[Cells.Count];
        CellY = new int[Cells.Count];
        for (int i = 0; i < Cells.Count; i++) { CellX[i] = Cells[i].x; CellY[i] = Cells[i].y; }

        // Dời các ô con để ô dưới-trái nằm đúng gốc của khối.
        if (minX != 0 || minY != 0)
            foreach (Transform child in transform) child.localPosition -= new Vector3(minX, minY, 0);

        BuildLook(Palette.Get(color), border, borderDarken);

        GridPos = _visualPos = cell;
        ApplyPosition();
    }

    // Vẽ khối có viền bao quanh cả hình:
    //  - lớp dưới: mỗi ô một hình vuông đủ 1x1 màu tối (chính là viền);
    //  - lớp mặt: ô màu chính, cạnh nào giáp ngoài khối thì thụt vào "border", cạnh giáp ô cùng khối thì giữ liền;
    //  - góc lõm (hình L, T): thêm ô tối nhỏ để viền chạy liền qua góc.
    void BuildLook(Color fill, float border, float darken)
    {
        var dark = new Color(fill.r * darken, fill.g * darken, fill.b * darken, fill.a);
        _layers.Clear();
        var faces = new List<SpriteRenderer>(_renderers);
        foreach (var sr in faces)
        {
            var t = sr.transform;
            t.localRotation = Quaternion.identity;   // tránh scale méo khi khối đã bị xoay
            var c = new Vector2Int(Mathf.RoundToInt(t.localPosition.x), Mathf.RoundToInt(t.localPosition.y));
            bool l = Has(c, -1, 0), r = Has(c, 1, 0), d = Has(c, 0, -1), u = Has(c, 0, 1);

            float x0 = -0.5f + (l ? 0 : border), x1 = 0.5f - (r ? 0 : border);
            float y0 = -0.5f + (d ? 0 : border), y1 = 0.5f - (u ? 0 : border);
            Place(sr, c, new Rect(x0, y0, x1 - x0, y1 - y0), fill, BaseOrder);

            AddPiece(sr, "Border", c, new Rect(-0.5f, -0.5f, 1f, 1f), dark, BaseOrder - 1);

            // Góc lõm: có 2 ô kề nhưng thiếu ô chéo => phần góc của ô này phải là viền.
            if (r && u && !Has(c, 1, 1)) AddPiece(sr, "Corner", c, new Rect(0.5f - border, 0.5f - border, border, border), dark, BaseOrder + 1);
            if (l && u && !Has(c, -1, 1)) AddPiece(sr, "Corner", c, new Rect(-0.5f, 0.5f - border, border, border), dark, BaseOrder + 1);
            if (r && d && !Has(c, 1, -1)) AddPiece(sr, "Corner", c, new Rect(0.5f - border, -0.5f, border, border), dark, BaseOrder + 1);
            if (l && d && !Has(c, -1, -1)) AddPiece(sr, "Corner", c, new Rect(-0.5f, -0.5f, border, border), dark, BaseOrder + 1);
        }
    }

    bool Has(Vector2Int c, int dx, int dy) => Cells.Contains(new Vector2Int(c.x + dx, c.y + dy));

    void AddPiece(SpriteRenderer template, string name, Vector2Int c, Rect r, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = template.sprite;
        Place(sr, c, r, color, order);
        _renderers.Add(sr);
    }

    // Đặt sprite phủ đúng hình chữ nhật r (toạ độ tính từ tâm ô c).
    void Place(SpriteRenderer sr, Vector2Int c, Rect r, Color color, int order)
    {
        Vector2 size = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
        Vector2 off = sr.sprite != null ? (Vector2)sr.sprite.bounds.center : Vector2.zero;
        var sc = new Vector3(r.width / size.x, r.height / size.y, 1f);
        sr.transform.localScale = sc;
        sr.transform.localPosition = new Vector3(c.x + r.center.x - off.x * sc.x, c.y + r.center.y - off.y * sc.y, 0f);
        sr.color = color;
        sr.sortingOrder = order;
        sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask; // trượt ra khỏi bàn thì bị che
        _layers.Add((sr, order));
    }

    public void SetLifted(bool lifted)
    {
        foreach (var (sr, order) in _layers) sr.sortingOrder = order + (lifted ? LiftOrder : 0);
    }

    void Update()
    {
        if (Exiting || _board == null) return;
        // Hình đi theo vị trí logic thật nhanh => cảm giác mượt mà không trễ.
        _visualPos = Vector2.Lerp(_visualPos, GridPos, 1f - Mathf.Exp(-30f * Time.deltaTime));
        ApplyPosition();
    }

    void ApplyPosition() => transform.position = _board.GridToWorld(_visualPos);

    // Trượt ra qua cổng rồi tự huỷ.
    public void PlayExit(GateSide side, System.Action onDone)
    {
        Exiting = true;
        StartCoroutine(ExitRoutine(side, onDone));
    }

    IEnumerator ExitRoutine(GateSide side, System.Action onDone)
    {
        Vector2 dir = side == GateSide.Top ? Vector2.up : side == GateSide.Bottom ? Vector2.down
                    : side == GateSide.Left ? Vector2.left : Vector2.right;
        float distance = (dir.x != 0 ? Width : Height) + 0.5f;
        Vector2 start = GridPos;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.35f;
            float e = Mathf.Clamp01(t);
            _visualPos = start + dir * (distance * e * e);
            ApplyPosition();
            yield return null;
        }
        onDone?.Invoke();
        Destroy(gameObject);
    }
}
