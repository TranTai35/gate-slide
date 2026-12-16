using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Hiện bảng WIN / LOSE của màn chơi.
//  - Thắng: REPLAY hoặc NEXT. Nếu là màn cuối thì nút NEXT đổi thành MENU.
//  - Thua (hết giờ): REPLAY hoặc MENU.
// Tự đăng ký sự kiện của Board và LevelTimer bằng code, không cần nối trong Inspector.
public class ResultPanels : MonoBehaviour
{
    [SerializeField] private Board board;
    [SerializeField] private LevelTimer timer;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;
    [Tooltip("Chữ trên nút Next của WinPanel, để đổi thành MENU ở màn cuối")]
    [SerializeField] private TMP_Text nextButtonLabel;
    [SerializeField] private string nextText = "NEXT";
    [SerializeField] private string lastLevelText = "MENU";
    [SerializeField] private string menuScene = "MainMenu";

    void Awake()
    {
        HideAll();
    }

    void OnEnable()
    {
        if (board != null)
        {
            board.LevelLoaded += HideAll;
            board.onLevelComplete.AddListener(ShowWin);
        }
        if (timer != null) timer.onTimeUp.AddListener(ShowLose);
    }

    void OnDisable()
    {
        if (board != null)
        {
            board.LevelLoaded -= HideAll;
            board.onLevelComplete.RemoveListener(ShowWin);
        }
        if (timer != null) timer.onTimeUp.RemoveListener(ShowLose);
    }

    void HideAll()
    {
        AudioManager.RestoreMusic();
        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);
    }

    void ShowWin()
    {
        if (timer != null) timer.Pause();
        board.Interactive = false;   // Board đọc chuột trực tiếp, nên phải khoá để bấm nút không kéo khối bên dưới
        if (nextButtonLabel != null) nextButtonLabel.text = board.HasNextLevel ? nextText : lastLevelText;
        if (losePanel != null) losePanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(true);
        AudioManager.PlayWin();
    }

    void ShowLose()
    {
        if (board.IsCleared) return;   // phòng trường hợp vừa thắng đúng lúc hết giờ
        board.Interactive = false;
        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(true);
        AudioManager.PlayLose();
    }

    // ---- Gắn vào On Click của các nút trên 2 bảng ----

    public void Replay() => board.Restart();   // Restart dựng lại màn => LevelLoaded => tự ẩn bảng

    public void NextOrMenu()
    {
        if (board.HasNextLevel) board.LoadNextLevel();
        else GoToMenu();
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }
}
