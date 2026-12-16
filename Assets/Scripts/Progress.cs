using UnityEngine;

// Tiến độ người chơi, lưu bằng PlayerPrefs (trên WebGL lưu trong trình duyệt).
// UnlockedCount = số màn đã mở: 1 = mới chơi lần đầu, chỉ có màn 1.
public static class Progress
{
    const string Key = "UnlockedLevel";

    public static int UnlockedCount => Mathf.Max(1, PlayerPrefs.GetInt(Key, 1));

    // index đếm từ 0.
    public static bool IsUnlocked(int index) => index < UnlockedCount;

    // Gọi khi thắng màn index (đếm từ 0) => mở màn kế tiếp.
    public static void CompleteLevel(int index)
    {
        if (index < 0) return;
        int next = index + 2;                 // thắng màn 0 => mở được 2 màn
        if (next <= UnlockedCount) return;
        PlayerPrefs.SetInt(Key, next);
        PlayerPrefs.Save();                   // WebGL cần Save() để ghi ngay
    }

    // Dùng khi test: xoá tiến độ về như lần đầu chơi.
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
