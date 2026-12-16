using UnityEngine;
using UnityEngine.SceneManagement;

// Main menu: nút PLAY và bảng chọn màn tự sinh nút từ LevelList.
//  - Chưa thắng màn nào  => PLAY vào thẳng màn 1.
//  - Đã mở từ màn 2 trở lên => PLAY mở bảng chọn màn.
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private LevelList levelList;
    [Tooltip("Bảng chọn màn (MenuLevel). Nên tắt sẵn trong scene.")]
    [SerializeField] private GameObject levelPanel;
    [Tooltip("Object chứa các nút, có Grid Layout Group")]
    [SerializeField] private Transform buttonContainer;
    [SerializeField] private LevelButton levelButtonPrefab;
    [SerializeField] private string gameScene = "Game";

    void Start()
    {
        if (levelPanel != null) levelPanel.SetActive(false);
    }

    // Gắn vào On Click của nút PLAY.
    public void OnPlayPressed()
    {
        if (Progress.UnlockedCount <= 1) PlayLevel(0);
        else OpenLevelPanel();
    }

    public void OpenLevelPanel()
    {
        BuildButtons();
        levelPanel.SetActive(true);
    }

    // Gắn vào nút đóng (X) của bảng.
    public void CloseLevelPanel()
    {
        levelPanel.SetActive(false);
    }

    public void PlayLevel(int index)
    {
        GameSession.SelectLevel(index);
        SceneManager.LoadScene(gameScene);
    }

    // Dựng lại toàn bộ nút mỗi lần mở bảng, để luôn khớp tiến độ mới nhất.
    void BuildButtons()
    {
        for (int i = buttonContainer.childCount - 1; i >= 0; i--)
            Destroy(buttonContainer.GetChild(i).gameObject);

        for (int i = 0; i < levelList.Count; i++)
        {
            var button = Instantiate(levelButtonPrefab, buttonContainer);
            button.name = $"Level {i + 1}";
            button.Setup(i, Progress.IsUnlocked(i), PlayLevel);
        }
    }

    // Chuột phải tên component trên Inspector => "Reset Progress" để test lại từ đầu.
    [ContextMenu("Reset Progress")]
    void ResetProgress() => Progress.ResetAll();
}
