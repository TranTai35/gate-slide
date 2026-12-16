# Gate Slide

Game giải đố kéo khối: đưa từng khối màu ra đúng **cổng cùng màu** trước khi hết giờ.
Làm bằng **Unity 6** (URP 2D), chạy trên trình duyệt (WebGL).

- 🎮 **Chơi trên web:** https://trantai35.itch.io/gate-slide
- 🎬 **Video gameplay:** https://youtu.be/oML6w1FbHik
- 🤖 **AI log:** [AI_LOG.md](AI_LOG.md)

---

## Trả lời 4 câu hỏi

### 1. Bạn chọn game nào, và vì sao?

**Block Out! – Color Sort Puzzle.** Luật của game rõ ràng và dựa hoàn toàn trên lưới ô vuông: khối trượt, va chạm, và 4 điều kiện để thoát cổng đều kiểm tra được bằng một mảng 2 chiều, không cần vật lý. Nhờ vậy mình tin dựng được cơ chế chính trong 72 giờ, rồi còn thời gian làm phần khó nhất là cảm giác kéo thả. Lưới rời rạc cũng cho phép viết solver tìm số nước ít nhất, phần điểm cộng của đề.

### 2. Bạn làm được gì, chưa làm được gì?

**Làm được:**
- Cơ chế chính: kéo khối liên tục theo tay, va chạm theo lưới, 4 luật thoát cổng, hiệu ứng khối bị hút ra.
- Thắng, thua (hết giờ), chơi lại, sang màn tiếp, về menu.
- 6 màn, dữ liệu mỗi màn là một ScriptableObject riêng; thêm màn không phải sửa code.
- Lưu tiến độ, menu chọn màn, nhạc và hiệu ứng âm thanh, bàn tự co theo màn hình.
- Solver A* tìm số nước ít nhất, chạy ngay trong Editor.

**Chưa làm được / còn yếu:**
- **Đường cong độ khó chưa đều:** màn 2 và màn 3 cùng cần 3 nước, màn 3 chỉ có 2 khối nên không khó hơn màn 2. Bước nhảy từ màn 3 (3 nước) lên màn 4 (8 nước) lại quá lớn.
- **Chưa có các loại khối đặc biệt** để tăng độ khó theo kiểu khác ngoài việc thêm khối.
- **Chưa có Undo và gợi ý.** Đi sai thì chỉ có cách chơi lại cả màn.
- **Chưa thử kỹ trên điện thoại:** kéo bằng ngón tay chạy được, nhưng bố cục ngang 16:9 nên trên màn hình dọc bàn chơi bị nhỏ.
- Solver chậm với màn lớn khi chạy trong Unity Editor so với chạy ngoài .NET.
- Thời gian mỗi màn đặt theo cảm tính, chưa dựa trên số nước.

### 3. Màn 5 khó hơn màn 1 ở chỗ nào? Bạn tăng độ khó bằng cách nào?

| | Màn 1 | Màn 5 |
|---|:---:|:---:|
| Bàn | 5×5 | 6×6 |
| Số khối | 2 | 9 |
| Số nước ít nhất (theo solver) | 2 | 12 |

- **Màn 1:** mỗi khối kéo thẳng ra cổng là xong. Người mới hiểu luật ngay sau một lần kéo.
- **Màn 5:** 9 khối mà cần ít nhất 12 nước, tức là có những nước chỉ để **dọn đường**: phải dời khối này sang chỗ khác thì khối kia mới ra được. Người chơi phải nghĩ trước **thứ tự** đưa khối ra, đi sai thứ tự là tự chặn mình và hết giờ.

**Cách tăng độ khó:**
- Bàn lớn hơn và nhiều khối hơn, để các khối chắn đường nhau.
- Khối hình chữ L, T và khối xoay, khó lách qua khe hơn khối vuông.
- Cổng hẹp, chỉ vừa đúng một chiều của khối.
- Thời gian ngắn hơn (màn 2 và màn 6 chỉ có 1:45).
- Dùng **solver** để đo: số nước ít nhất là thước đo độ khó, và để chắc chắn mọi màn đều giải được.

### 4. Nếu có thêm 1 tuần, bạn làm gì trước tiên?

**Sửa đường cong độ khó bằng solver.** Đây là chỗ yếu nhất hiện giờ, và mình đã có công cụ để sửa:
1. Thiết kế lại màn 3 để cần khoảng 5 nước, chèn thêm màn trung gian giữa màn 3 và màn 4, sao cho số nước tăng đều.
2. Cho solver báo thêm "số nước dọn đường" (số nước không đưa khối ra), vì đó mới là thứ làm người chơi phải suy nghĩ.
3. Đặt thời gian mỗi màn theo số nước ít nhất, thay vì đoán.
4. Cho vài người chơi thử, ghi lại họ kẹt ở màn nào.

Sau đó: thêm **Undo** và nút **gợi ý** (lấy nước tiếp theo từ solver), rồi tới các loại khối đặc biệt.

---

## Cách chơi

- **Nhấn giữ và kéo** một khối để trượt nó trên bàn. Khối không đi xuyên qua khối khác hay tường.
- Đưa khối tới **cổng cùng màu**: khi đủ điều kiện, khối tự bị hút ra ngoài.
- Dọn sạch bàn trước khi đồng hồ về **0:00** thì thắng, hết giờ thì thua.

### Luật thoát

Khối chỉ thoát qua một cổng khi đúng **cả 4 điều kiện**:

1. **Cùng màu** với cổng.
2. **Chạm** vào bức tường có cổng.
3. **Vừa khe**: bề ngang khối (với cổng trên/dưới) hoặc bề cao khối (với cổng trái/phải) không lớn hơn độ dài cổng, và cả khối nằm gọn trong đoạn cổng.
4. **Đường ra trống**: từ khối tới cổng không bị khối nào chắn.

---

## Tính năng

- **6 màn** khó dần, từ bàn 5×5 lên 7×7, mỗi màn có đồng hồ đếm ngược riêng.
- **Thắng / thua / chơi lại**: bảng WIN (Replay, Next) và bảng LOSE (Replay, Menu). Có nút Replay và Exit trong lúc chơi.
- **Lưu tiến độ**: lần đầu bấm PLAY là vào thẳng màn 1. Đã mở thêm màn thì PLAY sẽ mở bảng chọn màn, màn chưa mở bị khoá.
- **Kéo thả mượt**:
  - khối đi liên tục theo tay, không nhảy từng ô;
  - tự hút về đúng hàng khi lách vào khe hẹp;
  - kéo chéo thì khối trượt dọc theo cạnh khối khác.
- **Viền theo hình khối**: hai khối cùng màu đặt sát nhau vẫn phân biệt được.
- **Tự co bàn chơi** cho vừa màn hình, nằm dưới đồng hồ, và co lại theo khi đổi cỡ cửa sổ.
- **Âm thanh**: nhạc nền riêng cho menu và màn chơi, tiếng bấm nút, tiếng đặt khối, tiếng khối bị hút vào cổng, tiếng thắng và thua.
- **Solver**: kiểm tra màn có giải được không và tìm số nước đi ít nhất (xem bên dưới).

---

## Các màn

Số nước ít nhất do solver của project tính ra. Một nước là một lần nhấn giữ rồi kéo một khối.

| Màn | Bàn | Số khối | Thời gian | Số nước ít nhất |
|:---:|:---:|:---:|:---:|:---:|
| 1 | 5×5 | 2 | 2:00 | 2 |
| 2 | 5×5 | 3 | 1:45 | 3 |
| 3 | 5×5 | 2 | 2:00 | 3 |
| 4 | 5×5 | 6 | 2:00 | 8 |
| 5 | 6×6 | 9 | 2:00 | 12 |
| 6 | 7×7 | 14 | 1:45 | 20 |

---

## Thêm màn mới (không cần sửa code)

Mỗi màn là một file **ScriptableObject** `LevelData`, tách hẳn khỏi code.

1. Trong cửa sổ Project: chuột phải → **Create → Gate Slide → Level**.
2. Điền thông tin cho màn:

   | Mục | Ý nghĩa |
   |---|---|
   | `width`, `height` | Kích thước bàn |
   | `timeLimitSeconds` | Thời gian chơi (giây) |
   | `blocks` | Mỗi khối gồm: `prefab` (hình khối trắng trong `Prefabs/block`), `cell` (ô đặt góc dưới-trái), `color`, `rotation` (xoay 0/90/180/270) |
   | `gates` | Mỗi cổng gồm: `side` (Top/Bottom/Left/Right), `start` (ô bắt đầu dọc theo tường), `length`, `color` |

   Toạ độ: `x` sang phải, `y` lên trên, ô `(0,0)` ở góc dưới-trái.
3. Kéo file vừa tạo vào cuối danh sách trong `Assets/Levels/LevelList`.

Menu chọn màn tự sinh thêm nút cho màn mới. Hình khối mới chỉ cần một prefab gồm các ô vuông con đặt cách nhau đúng 1 đơn vị.

---

## Solver

Solver chạy ngay trong Unity Editor và không có trong bản build.

- **Gate Slide → Solve All Levels**: giải mọi màn trong `LevelList`, in bảng kết quả ra Console.
- Chọn một file `LevelData` → nút **Solve** ở cuối Inspector: hiện số nước ít nhất và lời giải từng bước.
- Nếu màn **không giải được** hoặc **sai dữ liệu** (khối chồng nhau, nằm ngoài bàn, thiếu prefab), solver sẽ báo rõ.

**Cách hoạt động:**
- Solver dùng **A\***. Chi phí của một trạng thái = số nước đã đi + số khối còn lại. Mỗi khối còn lại cần ít nhất 1 nước nữa, nên kết quả vẫn là số nước ít nhất.
- Trong một nước, khối có thể đi tới bất kỳ chỗ nào nó trượt tới được.
- Kéo ngang qua chỗ thoả luật thoát thì khối bị hút ra ngay, giống hệt lúc chơi.
- Luật thoát nằm trong `GateRules`, game và solver dùng chung đúng một luật.

---

## Cấu trúc project

```
Assets/
├── Levels/          LevelData của từng màn + LevelList (thứ tự màn)
├── Prefabs/
│   ├── block/       Các hình khối trắng (tô màu lúc chạy)
│   ├── AudioManager, LevelButton, BG
├── Scenes/
│   ├── MainMenu     Menu chính + bảng chọn màn
│   └── Game         Một scene dùng chung cho mọi màn
├── Scripts/
│   ├── Board.cs              Dựng bàn, kéo thả, va chạm theo lưới, kiểm tra luật thoát
│   ├── Block.cs              Hình khối, viền, hiệu ứng thoát
│   ├── LevelData.cs          Dữ liệu một màn (ScriptableObject)
│   ├── LevelList.cs          Danh sách màn
│   ├── LevelTimer.cs         Đồng hồ đếm ngược
│   ├── ResultPanels.cs       Bảng thắng / thua
│   ├── MainMenuController.cs Nút PLAY, bảng chọn màn
│   ├── LevelButton.cs        Nút chọn màn (mở / khoá)
│   ├── Progress.cs           Lưu tiến độ (PlayerPrefs)
│   ├── GameSession.cs        Màn đang chọn khi chuyển scene
│   ├── AudioManager.cs       Nhạc nền và hiệu ứng âm thanh
│   ├── SceneLoader.cs        Chuyển scene
│   ├── Solver/               GateRules (luật thoát), LevelSolver (A*)
│   └── Editor/               Menu và nút Solve trong Editor
└── Sound/           Nhạc nền và hiệu ứng (.wav)
Tools/
└── make_sounds.py   Script tổng hợp toàn bộ âm thanh
```

**Hướng thiết kế:**
- Va chạm dùng **mảng lưới** (ô nào đang có khối nào), không dùng vật lý, nên chính xác và không bị kẹt hay rung.
- Mọi màn chạy trong **một scene `Game`**: `Board` đọc `LevelData` rồi tự dựng khung, cổng, khối.

---

## Mở và build

- **Unity 6.7 LTS** (6000.7.0f1), Input System, TextMeshPro.
- Mở scene `Assets/Scenes/MainMenu` rồi bấm Play.
  - Muốn test nhanh một màn: mở scene `Game`, gán màn vào ô **Test Level** của object `Board`, rồi bấm Play.
- **Build web:**
  1. Vào **File → Build Profiles → Web**, chọn Switch Platform.
  2. Trong Player Settings → Publishing Settings, đặt **Compression Format = Disabled** (hoặc bật Decompression Fallback) để chạy được trên itch.io.
  3. Build, rồi nén thư mục build thành zip để upload.
- **Xoá tiến độ để test lại từ đầu:** chọn object có `Main Menu Controller`, chuột phải tiêu đề component → **Reset Progress**.

---

## Âm thanh

Toàn bộ nhạc và hiệu ứng được **tổng hợp bằng code**, không dùng file mẫu nào: [`Tools/make_sounds.py`](Tools/make_sounds.py) (Python + NumPy).

Tạo lại âm thanh:

```
python Tools/make_sounds.py Assets/Sound
```

---

## Nguồn tài nguyên

- **Font chữ:** DynaPuff (Google Fonts, SIL Open Font License).
- **Âm thanh:** tự tổng hợp bằng `Tools/make_sounds.py`.
- Không dùng code hay tài nguyên nào của game gốc, chỉ dựng lại cơ chế.
