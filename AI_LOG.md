# Nhật ký dùng AI

| Việc | Công cụ | AI làm gì | Bạn phải sửa gì |
|---|---|---|---|
| Lên kế hoạch kiến trúc | Claude Code | Đề xuất một scene `Game` dùng chung, mỗi màn là một ScriptableObject `LevelData`, gom thứ tự màn vào `LevelList` | Lần đầu AI tự làm cả game khi mình chưa yêu cầu. Mình revert hết, từ đó chỉ nhờ làm từng phần |
| Kéo thả và va chạm | Claude Code | Viết `Board`/`Block`: va chạm bằng mảng lưới, kéo liên tục có chia bước nhỏ để không xuyên khối | Mình định dùng collider, AI giải thích vì sao lưới hợp hơn. Mình tự làm prefab các hình khối |
| Luật thoát cổng | Claude Code | Code 4 luật: cùng màu, chạm tường, vừa khe, đường ra trống | Không phải sửa |
| Lỗi kéo 1: khối sát nhau | Claude Code | Tìm ra bước "đẩy về hàng" triệt tiêu bước đi ngang khi kéo chéo, rồi sửa | Mình phát hiện khi chơi thử và quay video gửi AI |
| Lỗi kéo 2: lách vào khe | Claude Code | Mô phỏng tay lệch hàng 0.3 ô, viết `AlignAndMove` hút khối về đúng hàng | Mình phát hiện khi chơi thử |
| Đồng hồ, bảng thắng/thua | Claude Code | Viết `LevelTimer`, `ResultPanels`; nút Next tự đổi thành Menu ở màn cuối | Mình tự làm UI (chữ, nút, bảng) và nối nút trong Unity |
| Menu chọn màn, lưu tiến độ | Claude Code | Viết `Progress` (PlayerPrefs), `MainMenuController`, `LevelButton` tự sinh nút từ `LevelList` | Mình sửa bố cục UI khi nút sinh ra lệch giữa, chữ bị mất (do Scale = 10, Grid sai anchor) |
| Dữ liệu màn | Claude Code | Dựng màn 1–2 theo ảnh mình gửi; thêm ô xoay khối để một prefab dùng cho 4 hướng | Mình tự thiết kế màn 3–6 |
| Hiển thị | Claude Code | Viền theo hình khối; bàn tự co cho vừa màn hình | Mình phát hiện hai khối cùng màu đứng sát không phân biệt được, và bàn 7×7 đè lên đồng hồ |
| Âm thanh | Claude Code | Viết `AudioManager` và script Python tổng hợp toàn bộ nhạc và hiệu ứng | Mình mô tả từng tiếng cần có, nghe thử rồi chọn giữ lại |
| Solver (điểm cộng) | Claude Code | Viết `LevelSolver` (A*, số lần kéo ít nhất), tách luật thoát ra `GateRules` dùng chung với game | Lần đầu chạy trong Unity bị treo hơn 13 phút; AI phải giảm cấp phát bộ nhớ và thêm nút Cancel |
| Build web, itch.io | Claude Code | Hướng dẫn cấu hình build Web; tìm ra lỗi màn hình đen do `Compress-Archive` ghi đường dẫn bằng `\` | Mình chỉnh nhầm Player Settings chung thay vì của profile; AI sửa thẳng file profile |
| Tài liệu | Claude Code | Soạn README, mô tả trang itch.io, nhật ký này | Mình đọc lại và sửa phần tự đánh giá |
