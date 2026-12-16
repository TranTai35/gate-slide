using UnityEngine;
using UnityEngine.SceneManagement;

// Gắn lên một object trong scene rồi trỏ On Click của nút vào các hàm dưới đây.
public class SceneLoader : MonoBehaviour
{
    [Tooltip("Tên scene menu, phải khớp tên trong Build Settings")]
    [SerializeField] private string menuScene = "MainMenu";

    // Nút Exit trong màn chơi: về menu.
    public void ExitToMenu()
    {
        Time.timeScale = 1f;   // phòng khi sau này có pause bằng timeScale
        SceneManager.LoadScene(menuScene);
    }

    // Nạp scene bất kỳ theo tên (gõ tên vào ô tham số trong On Click).
    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
