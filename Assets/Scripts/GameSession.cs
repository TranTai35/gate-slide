// Giữ lựa chọn giữa các scene: menu đặt màn rồi mới nạp scene Game.
//   GameSession.SelectLevel(2);            // màn thứ 3 (đếm từ 0)
//   SceneManager.LoadScene("Game");
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]   // reset khi bấm Play lại trong Editor
public static partial class GameSession
{
    public static int SelectedLevel { get; private set; }

    // false khi bấm Play thẳng từ scene Game trong Editor => Board dùng ô "Test Level" nếu có.
    public static bool HasSelection { get; private set; }

    public static void SelectLevel(int index)
    {
        SelectedLevel = index;
        HasSelection = true;
    }
}
