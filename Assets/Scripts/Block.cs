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

    Board _board;
    Vector2 _visualPos;
    readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();

    public void Init(Board board, BlockColor color, Vector2Int cell, BlockRotation rotation = BlockRotation.None)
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
        // Dời các ô con để ô dưới-trái nằm đúng gốc của khối.
        if (minX != 0 || minY != 0)
            foreach (Transform child in transform) child.localPosition -= new Vector3(minX, minY, 0);

        foreach (var sr in _renderers)
        {
            sr.color = Palette.Get(color);
            sr.sortingOrder = 10;
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask; // trượt ra khỏi bàn thì bị che
        }

        GridPos = _visualPos = cell;
        ApplyPosition();
    }

    public void SetLifted(bool lifted)
    {
        foreach (var sr in _renderers) sr.sortingOrder = lifted ? 20 : 10;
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
