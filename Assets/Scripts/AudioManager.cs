using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Quản lý âm thanh cho cả game. Đặt prefab AudioManager vào CẢ MainMenu và Game:
// bản đầu tiên được giữ lại khi chuyển scene (nhạc không bị ngắt), bản thừa tự huỷ.
// Gọi từ code khác: AudioManager.PlayDrop(); AudioManager.PlayWin(); ...
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Nhạc nền")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip gameMusic;
    [SerializeField] private string menuScene = "MainMenu";
    [SerializeField] private string gameScene = "Game";
    [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.35f;
    [Tooltip("Thời gian nhỏ dần / to dần khi đổi bài (giây)")]
    [SerializeField] private float fadeTime = 0.6f;

    [Header("Hiệu ứng")]
    [SerializeField] private AudioClip buttonClick;
    [SerializeField] private AudioClip blockDrop;
    [SerializeField] private AudioClip blockExit;
    [SerializeField] private AudioClip winSound;
    [SerializeField] private AudioClip loseSound;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.8f;
    [Tooltip("Lúc hiện bảng thắng/thua thì nhạc nền nhỏ lại để nghe rõ tiếng")]
    [Range(0f, 1f)] [SerializeField] private float musicDuckWhenResult = 0.3f;

    AudioSource _music;
    AudioSource _sfx;
    float _musicTarget;      // âm lượng nhạc đang hướng tới
    AudioClip _pendingClip;  // bài sẽ phát sau khi nhỏ dần bài cũ

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _music = gameObject.AddComponent<AudioSource>();
        _music.loop = true;
        _music.playOnAwake = false;
        _music.volume = 0f;
        _sfx = gameObject.AddComponent<AudioSource>();
        _sfx.playOnAwake = false;

        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == menuScene) SwitchMusic(menuMusic);
        else if (scene.name == gameScene) SwitchMusic(gameMusic);
        HookButtons();
    }

    void Update()
    {
        // Đổi bài: nhỏ dần về 0 rồi mới phát bài mới; còn lại thì tiến dần tới âm lượng đích.
        float speed = fadeTime > 0f ? musicVolume / fadeTime : 999f;
        if (_pendingClip != null)
        {
            _music.volume = Mathf.MoveTowards(_music.volume, 0f, speed * Time.unscaledDeltaTime);
            if (_music.volume <= 0f || !_music.isPlaying)
            {
                _music.clip = _pendingClip;
                _pendingClip = null;
                _music.Play();
            }
        }
        else
        {
            _music.volume = Mathf.MoveTowards(_music.volume, _musicTarget, speed * Time.unscaledDeltaTime);
        }
    }

    void SwitchMusic(AudioClip clip)
    {
        _musicTarget = musicVolume;
        if (clip == null || _music.clip == clip) return;   // cùng bài => phát tiếp, không ngắt
        _pendingClip = clip;
    }

    // Gắn tiếng bấm cho mọi nút có trong scene (kể cả nút đang ẩn trong bảng Win/Lose).
    void HookButtons()
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include))
            HookButton(b);
    }

    public static void HookButton(Button b)
    {
        if (b == null) return;
        b.onClick.RemoveListener(PlayClick);   // tránh gắn 2 lần
        b.onClick.AddListener(PlayClick);
    }

    void Play(AudioClip clip, float volumeScale = 1f)
    {
        if (clip != null) _sfx.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    // Nhạc nhỏ lại khi hiện bảng kết quả; nạp màn mới thì gọi RestoreMusic.
    public static void DuckMusic() { if (Instance) Instance._musicTarget = Instance.musicVolume * Instance.musicDuckWhenResult; }
    public static void RestoreMusic() { if (Instance) Instance._musicTarget = Instance.musicVolume; }

    public static void PlayClick() { if (Instance) Instance.Play(Instance.buttonClick); }
    public static void PlayDrop() { if (Instance) Instance.Play(Instance.blockDrop); }
    public static void PlayExit() { if (Instance) Instance.Play(Instance.blockExit); }
    public static void PlayWin() { if (Instance) { DuckMusic(); Instance.Play(Instance.winSound); } }
    public static void PlayLose() { if (Instance) { DuckMusic(); Instance.Play(Instance.loseSound); } }
}
