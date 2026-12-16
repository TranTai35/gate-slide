using System;

// 4 luật thoát của khối, viết bằng kiểu dữ liệu thuần (không phụ thuộc Unity)
// để Board (lúc chơi) và LevelSolver (lúc kiểm tra màn) dùng CHUNG một luật.
// side: 0 = Top, 1 = Bottom, 2 = Left, 3 = Right (cùng thứ tự với GateSide).
public static class GateRules
{
    public static bool CanExit(
        int[] cellX, int[] cellY, int blockW, int blockH, int blockColor, int px, int py,
        int side, int gateStart, int gateLength, int gateColor,
        int boardW, int boardH, Func<int, int, bool> isFree)
    {
        if (blockColor != gateColor) return false;                    // 1. cùng màu

        int minX = px, maxX = px + blockW - 1;
        int minY = py, maxY = py + blockH - 1;
        int end = gateStart + gateLength - 1;
        int dx, dy;
        switch (side)
        {
            case 0: // Top
                if (maxY != boardH - 1) return false;                 // 2. chạm tường có cổng
                if (minX < gateStart || maxX > end) return false;     // 3. vừa khe
                dx = 0; dy = 1; break;
            case 1: // Bottom
                if (minY != 0) return false;
                if (minX < gateStart || maxX > end) return false;
                dx = 0; dy = -1; break;
            case 2: // Left
                if (minX != 0) return false;
                if (minY < gateStart || maxY > end) return false;
                dx = -1; dy = 0; break;
            default: // Right
                if (maxX != boardW - 1) return false;
                if (minY < gateStart || maxY > end) return false;
                dx = 1; dy = 0; break;
        }

        for (int i = 0; i < cellX.Length; i++)                        // 4. đường thoát trống
        {
            int x = px + cellX[i] + dx, y = py + cellY[i] + dy;
            while (x >= 0 && y >= 0 && x < boardW && y < boardH)
            {
                if (!isFree(x, y)) return false;
                x += dx; y += dy;
            }
        }
        return true;
    }
}
