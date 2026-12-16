# AI Log

Công cụ: **Claude (Claude Code)**, dùng như trợ lý lập trình. Thiết kế game, bố cục giao diện, hình ảnh và dựng scene trong Unity là mình tự làm. Mỗi lần mình chỉ nhờ AI làm một phần cụ thể, rồi tự gắn vào Unity và chơi thử.

1. **Lên kế hoạch:** liệt kê các phần game cần có theo đề và chọn kiến trúc: một scene `Game` dùng chung, mỗi màn là một ScriptableObject `LevelData`, gom thứ tự màn vào `LevelList`.
2. **Code lõi:** `Board` và `Block` dựng bàn từ `LevelData`, va chạm bằng mảng lưới thay vì collider, kéo thả liên tục, tự kiểm tra 4 luật thoát. Màn 1 và màn 2 dựng theo ảnh mẫu mình gửi.
3. **Sửa lỗi kéo thả**, mình phát hiện khi chơi thử: khối đứng sát khối khác thì kéo không đi, khối khó lách vào khe hẹp giữa 2 khối. AI dựng lại tình huống bằng mô phỏng để tìm nguyên nhân rồi sửa.
4. **Luồng game:** đồng hồ đếm ngược (`LevelTimer`), bảng Win/Lose (`ResultPanels`), nút Replay/Exit, lưu tiến độ (`Progress`), menu chọn màn tự sinh nút (`MainMenuController`, `LevelButton`).
5. **Xoay khối trong dữ liệu màn** để một prefab dùng được cho cả 4 hướng.
6. **Hiển thị:** viền theo hình khối để phân biệt hai khối cùng màu đứng sát nhau, bàn tự co cho vừa màn hình và nằm dưới đồng hồ.
7. **Âm thanh:** viết `AudioManager`, và script `Tools/make_sounds.py` tổng hợp toàn bộ nhạc nền và hiệu ứng bằng code, không lấy file âm thanh có sẵn.
8. **Điểm cộng – solver:** `LevelSolver` dùng A* tìm số nước ít nhất, chung luật thoát với game qua `GateRules`. Có thêm menu và nút Solve trong Editor. Kết quả: cả 6 màn giải được, ít nhất 2 / 3 / 3 / 8 / 12 / 20 nước.
9. **Build và phát hành:** hướng dẫn cấu hình build Web cho itch.io. AI cũng tìm ra lỗi màn hình đen là do `Compress-Archive` ghi đường dẫn bằng dấu `\`, rồi tạo lại file zip đúng chuẩn.
10. **Tài liệu:** soạn README, mô tả trang itch.io và file log này.

**Mình tự làm:** ý tưởng và luật chơi, thiết kế màn 3–6, toàn bộ hình ảnh và UI (menu, nút, bảng Win/Lose, bảng chọn màn), prefab các khối, gắn script và nối nút trong Unity, chơi thử và báo lỗi, build và đăng lên itch.io.
