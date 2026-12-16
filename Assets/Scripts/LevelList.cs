using System.Collections.Generic;
using UnityEngine;

// Danh sách các màn theo thứ tự chơi. Thêm màn mới: tạo LevelData rồi kéo vào cuối danh sách.
[CreateAssetMenu(fileName = "LevelList", menuName = "Gate Slide/Level List")]
public class LevelList : ScriptableObject
{
    public List<LevelData> levels = new List<LevelData>();

    public int Count => levels.Count;

    public LevelData Get(int index) =>
        index >= 0 && index < levels.Count ? levels[index] : null;
}
