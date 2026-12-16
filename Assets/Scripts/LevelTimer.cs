using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Đồng hồ đếm ngược của màn. Thời gian lấy từ LevelData.timeLimitSeconds.
// Hết giờ mà chưa dọn hết khối => khoá bàn và gọi onTimeUp (gắn bảng thua vào đây).
public class LevelTimer : MonoBehaviour
{
    [SerializeField] private Board board;
    [SerializeField] private TMP_Text label;
    [Tooltip("Còn ít hơn số giây này thì chữ nhấp nháy màu cảnh báo")]
    [SerializeField] private float warningSeconds = 10f;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color warningColor = new Color(1f, 0.25f, 0.3f);

    public UnityEvent onTimeUp;

    public float TimeLeft { get; private set; }
    public bool Running { get; private set; }

    void OnEnable()
    {
        if (board != null) board.LevelLoaded += ResetTimer;
    }

    void OnDisable()
    {
        if (board != null) board.LevelLoaded -= ResetTimer;
    }

    void Start()
    {
        // Phòng khi Board đã nạp màn trước khi script này kịp đăng ký.
        if (board != null && board.CurrentLevel != null && !Running) ResetTimer();
    }

    public void ResetTimer()
    {
        TimeLeft = board.CurrentLevel != null ? board.CurrentLevel.timeLimitSeconds : 0f;
        Running = true;
        Refresh();
    }

    public void Pause() => Running = false;
    public void Resume() => Running = TimeLeft > 0f;

    void Update()
    {
        if (!Running || board == null) return;
        if (board.IsCleared) { Running = false; Refresh(); return; }   // thắng rồi thì dừng giờ

        TimeLeft -= Time.deltaTime;
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            Running = false;
            board.Interactive = false;
            Debug.Log("Time's up!");
            onTimeUp?.Invoke();
        }
        Refresh();
    }

    void Refresh()
    {
        if (label == null) return;
        int secs = Mathf.CeilToInt(TimeLeft);
        label.text = $"{secs / 60}:{secs % 60:00}";

        bool warn = Running && TimeLeft <= warningSeconds;
        label.color = warn
            ? Color.Lerp(normalColor, warningColor, 0.5f + 0.5f * Mathf.Sin(Time.time * 10f))
            : normalColor;
    }
}
