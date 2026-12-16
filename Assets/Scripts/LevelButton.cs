using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Gắn lên prefab nút màn (Image + Button + chữ TMP con).
// MainMenuController sinh nút rồi gọi Setup().
[RequireComponent(typeof(Button))]
public class LevelButton : MonoBehaviour
{
    [SerializeField] private Image image;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Sprite unlockedSprite;
    [SerializeField] private Sprite lockedSprite;
    [Tooltip("Ẩn số màn khi còn khoá (ví dụ sprite khoá đã có hình ổ khoá)")]
    [SerializeField] private bool hideNumberWhenLocked = false;

    Button _button;

    public void Setup(int index, bool unlocked, Action<int> onClick)
    {
        if (_button == null) _button = GetComponent<Button>();
        if (image == null) image = GetComponent<Image>();
        if (label == null) label = GetComponentInChildren<TMP_Text>();

        if (label != null)
        {
            label.text = (index + 1).ToString();
            label.gameObject.SetActive(unlocked || !hideNumberWhenLocked);
        }
        if (image != null)
        {
            var s = unlocked ? unlockedSprite : lockedSprite;
            if (s != null) image.sprite = s;
        }

        _button.interactable = unlocked;
        _button.onClick.RemoveAllListeners();
        if (unlocked) _button.onClick.AddListener(() => onClick?.Invoke(index));
        AudioManager.HookButton(_button);   // nút sinh ra sau khi nạp scene nên phải tự gắn tiếng bấm
    }
}
