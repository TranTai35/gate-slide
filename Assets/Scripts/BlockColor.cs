using UnityEngine;

// Màu là dữ liệu logic (so sánh khối với cổng bằng enum), Palette chỉ để tô.
public enum BlockColor { Red, Blue, Green, Yellow, Purple, Orange }
public enum BlockRotation { None = 0, Rotate90 = 1, Rotate180 = 2, Rotate270 = 3 }   // ngược chiều kim đồng hồ

public enum GateSide { Top, Bottom, Left, Right }

public static class Palette
{
    public static Color Get(BlockColor c)
    {
        switch (c)
        {
            case BlockColor.Red: return new Color(0.93f, 0.22f, 0.25f);
            case BlockColor.Blue: return new Color(0.22f, 0.56f, 0.96f);
            case BlockColor.Green: return new Color(0.30f, 0.80f, 0.40f);
            case BlockColor.Yellow: return new Color(0.99f, 0.80f, 0.20f);
            case BlockColor.Purple: return new Color(0.62f, 0.40f, 0.92f);
            case BlockColor.Orange: return new Color(0.99f, 0.55f, 0.18f);
        }
        return Color.white;
    }
}
