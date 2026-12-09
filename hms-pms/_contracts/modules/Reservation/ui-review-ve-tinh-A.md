# Review + đề xuất thiết kế lại — hộp «vệ tinh» nhóm A (thao tác trên PHÒNG-ĐƠN) — Reservation

> Ngày 2026-12-03 · người viết: agent UI (`pt-ui`) · trạng thái: **ĐỀ XUẤT — chờ dev chốt**, chưa áp mã.
> Lý do làm: dev 2026-12-03 «review giao diện tất cả chức năng vệ tinh input ít của module, rất không vừa mắt, không đẹp, không đúng nghiệp vụ».
> Phạm vi: 8 thư mục FE `FE/src/app/features/main/reservation/` — `assign/` · `auto-assign/` · `move/` · `check-in/` · `check-out/` · `cancel/` · `undo/` · `batch/`. KHÔNG đụng `detail/` (agent khác đang sửa) — chỗ nào cần đổi ở `detail/` thì ghi ở mục 6 «Việc áp dụng» để điều phối gom.
> Đường dẫn `tệp:dòng` bên dưới tính từ thư mục trên (vd `assign/…ts:82`); `detail:1205` = `detail/reservation-detail.component.ts` dòng 1205.

## 0. Nguồn đã đọc và đã nhìn

- Mã: `.html` + `.ts` của 8 hộp, `batch/reservation-batch-result.*`, `batch/reservation-batch-log.*`, `reservation.write-base.ts`, các DTO ở `reservation.model.ts` / `reservation.edit.model.ts` / `reservation.undo.model.ts` / `reservation.batch.model.ts`, chuỗi vi ở `i18n/vi.json`, chỗ mở hộp `detail:1145–1206`, `detail:1388–1406`.
- Nghiệp vụ: mục «Giao diện» của F-06-03, F-06-05, F-06-06, F-06-07, F-06-08, F-06-10, F-06-11, F-06-12, F-06-14, F-06-15 (M*, UI-06-xx-n); `screens.yaml`; `ui-debt.md`.
- Chuẩn lõi: `ux/kinds/form-dialog.md` (khung, E4, E6, E7, E8), `ux/kinds/confirm.md` (thứ tự thân hộp xác nhận tự dựng), ví dụ doc-v3: `dialog/dialog-bespoke`, `dialog-parts/dialog-parts-size`, `ct-info/ct-info-layouts`, `cards/cards-note`, `form/form-group-icon`, `form/form-group-action`, `form/form-group-numbered`, `table/simple-table-rows`, `table/table-plain` (pill `g-status`), `lists/lists-meta-list`, `ct-misc/ct-misc-stepper`, `states/states-lifecycle`; CHANGELOG lõi mục 2026-12-03 (`[labelTooltip]` ở mọi ô, `ct-field [warning]` chỉ cho ô chữ, `ct-stepper [digits]`).
- Đã NHÌN doc-v3 (FE PMS dev đang chạy ở cổng 4900): `<lõi>/.local/ui-snap/20261203-2025-2/doc-v3-info-1366-focus.png` (ct-info 4 kiểu bố cục) · `<lõi>/.local/ui-snap/20261203-2026/doc-v3-cards-1366-focus.png` (g-note các tông). Nhận xét từ ảnh: nhiều `g-note` xếp liền nhau thành một cột hộp màu dày đặc (đúng cái các hộp vệ tinh đang làm); `ct-info layout="table" dense labelWidth="120px"` gọn và thẳng hàng nhất cho khối đối tượng.
- **Chưa nhìn màn THẬT của các hộp** (cần đăng nhập + đơn có dữ liệu): review từ mã + mô tả + mẫu sống. Đo vừa khung là ước lượng.

## 1. Yêu cầu UI của dev phải đạt (rút từ `ui-design.md` mục 9.1 + lessons #31) — mã Y dùng ở dưới

| Mã | Yêu cầu (nguồn) |
|---|---|
| Y1 | Ghi chú ngắn = ⓘ `labelTooltip` cạnh nhãn; KHÔNG dòng ghi chú dưới ô (9.1 #20, #25) |
| Y2 | Ô thiếu / sai = lỗi đỏ TRÊN ô; không lỗi đỏ khi vừa mở hộp (9.1 #16, #19, #25) |
| Y3 | Hộp `g-note--warn` CHỈ cho cảnh báo DÀI cần mô tả; không icon tạm trong ô (9.1 #25) |
| Y4 | Không nhảy bố cục: bề rộng cố định, chỗ dành sẵn; ô phụ thuộc công tắc nằm CÙNG hàng, ẩn khi không áp dụng; bật không thêm hàng (9.1 #21, #27) |
| Y5 | Nhập phụ = popup nhỏ (9.1 #23) |
| Y6 | Một lớp khoảng cách theo khuôn form chuẩn lõi (9.1 #24) |
| Y7 | Ô chọn mở ra có danh sách ngay (9.1 #15) |
| Y8 | Ngày theo NGÀY HỆ THỐNG khách sạn (9.1 #26) |
| Y9 | Ô quan trọng nhất đặt đầu; thứ tự Tab = thứ tự mắt (9.1 #2, #5) |
| Y10 | Ngữ cảnh để quyết định (phòng nào, khách nào, giá / số dư bao nhiêu) phải THẤY trong hộp (giao việc 2026-12-03) |
| Y11 | Không lệch lõi: chỉ lớp / control lõi; control thiếu ⇒ gần nhất + phiếu lõi (9.1 #6, lessons #31) |

---

## 2. Mẫu CHUNG cho cả nhóm (đọc trước — các hộp ở mục 3 dẫn về đây)

Các lỗi lặp lại ở gần như mọi hộp: (1) không có hoặc có khối ngữ cảnh không đọc được; (2) «dòng lỗi xám ở đáy» (`errorKey`) hiện ngay khi mở và trùng lỗi đỏ dưới ô; (3) mỗi cảnh báo / vướng một hộp màu riêng ⇒ chồng 3–6 hộp; (4) nút Làm mới / Mở Folio đặt lung tung (hàng riêng ở đáy, trong thẻ `h3`, hoặc hai chỗ); (5) tiêu đề lộ mã nội bộ phòng-đơn; (6) nút chính không nói rõ hành động, không bo pill như nút phụ; (7) ngày giờ mỗi hộp một kiểu (ISO, pipe `date`, `formatDateTime`). Sửa bằng 8 mẫu dưới — một lần, dùng cho cả nhóm.

### C1 — Khung thân hộp (một khuôn cho mọi hộp nhóm A)

```
g-dialog-header  [icon] ‹Động từ + đối tượng›  (vd «Check-out phòng 201»)            ✕
mat-dialog-content
  form.body-modal                          ← MỘT lớp khoảng cách 24 của lõi (Y6)
    [0] g-note--error  lỗi máy chủ của lần bấm gần nhất (topNote) — chỉ khi có
    [1] HẬU QUẢ  — MỘT g-note (info = thuận: xếp, check-in · warn = mất: huỷ, rời sớm, hoàn tác) — chỉ hộp loại «xác nhận» (confirm.md)
    [2] ĐỐI TƯỢNG — ct-info khối ngữ cảnh (C2)
    [3] DỮ LIỆU QUYẾT ĐỊNH — khối tiền / bảng (chỉ hộp cần: check-out, huỷ, gợi ý, lô)
    [4] CẦN LƯU Ý — MỘT g-note--warn gom MỌI cảnh báo mềm (C3), MỘT g-note--error gom mọi vướng chặn
    [5] Ô NHẬP — section.g-fg (tiêu đề icon chỉ khi ≥ 2 nhóm nghĩa — C30)
mat-dialog-actions align="end"   ← C4
```
- Hộp loại «form» (Xếp phòng, Đổi phòng) bỏ [1] — không phá huỷ.
- **Trạng thái CHẶN** (`blockCode`, NoShow chưa tới ngày, khách sạn đổi): CHỈ còn [2] + MỘT `g-note--error` nêu nguyên văn lý do + nút lối ra (Mở Folio / Mở khách trong phòng) + chân hộp chỉ «Đóng». Không vẽ ô nhập rồi khoá.
- **Đang nạp**: `g-skeleton` CÙNG hình khối cuối (khối ngữ cảnh + số hàng ô) để mở xong không nhảy (Y4). **Lỗi nạp**: `g-error-state` + Thử lại cho MỌI hộp (hiện `check-out/…html:12-14`, `cancel/…html:12-14`, `undo/…html:15-17` tự dựng `g-note` + nút — lệch `assign`/`move`).
- Ví dụ doc-v3: `dialog/dialog-bespoke` (khung + chân hộp), `states/states-lifecycle`, `confirm.md` «Thứ tự thân hộp xác nhận tự dựng».

### C2 — Khối ngữ cảnh phòng-đơn (dùng chung, KHÔNG cần component mới)

- Hàm thuần MỘT nơi `reservation.ui.util.ts → roomFacts(room, extra)` trả `CtInfoOption[]`; hộp in bằng `<ct-info [options]="facts" layout="table" [bordered]="true" dense labelWidth="96px" [columns]="1 | 2" />` (đúng khối ĐỐI TƯỢNG của `confirm.md`; ảnh `doc-v3-info-1366-focus.png` ô dưới phải).
- `dialog-md` ⇒ `[columns]="1"` (440 px thân: nhãn 96 + giá trị 344); `dialog-lg` trở lên ⇒ `[columns]="2"`. Hiện `undo` dùng 2 cột nhãn 160 trong `dialog-md` ⇒ giá trị còn ~60 px (lỗi A7-1).
- Thứ tự mục cố định (người lễ tân đọc từ trái sang phải): **Phòng** («201 · Deluxe» hoặc «Chưa xếp · Deluxe») · **Lưu trú** («21/11 14:00 → 23/11 12:00 · 2 đêm») · **Đơn** (mã đặt phòng) · **Người đặt / Khách đại diện** · **Ngày HT** (ngày hệ thống — Y8) · mục riêng của hộp (Check-in lúc, Còn hạn hoàn tác tới…). Nhãn ≤ 12 ký tự cho vừa 96 px.
- Ngày giờ MỘT kiểu: `formatDateTime(v, 'dd/MM/yyyy HH:mm')` của lõi, cùng năm hệ thống thì rút `dd/MM HH:mm` [AI-PROPOSED]; số đêm tính sẵn (`room.nights`).
- KHÔNG hiện mã nội bộ phòng-đơn (`ReservationRoom.Id`) ở tiêu đề / ngữ cảnh / bảng — người dùng nhận dòng bằng «phòng + loại + ngày» [AI-PROPOSED, hỏi Q2].
- Dữ liệu: `ReservationRoomDTO` hộp đã có (`roomCode`, `roomTypeName`, `checkInTime`, `checkOutTime`, `nights`, `representativeGuestName`); hộp đơn cần truyền thêm `bookingReference` + `ordererFullName` cho Xếp phòng và Check-in (hiện chỉ truyền `room` — `detail:1196`, `detail:1205`).

### C3 — Thông báo: ba tầng, KHÔNG chồng hộp

| Loại | Trình bày | Lõi |
|---|---|---|
| Lỗi của MỘT ô (thiếu lý do, phí sai, giờ tương lai) | lỗi đỏ dưới ô (validator mang câu `{ messageKey }`) — Y2 | `ct-field` + Validators |
| Cảnh báo mềm (nhiều câu) | MỘT `g-note--warn` có `g-note__title` «Cần lưu ý (n)» + `g-meta-list g-meta-list--wrap` mỗi câu một hàng | `cards/cards-note`, `lists/lists-meta-list` |
| Vướng chặn (bill, cổng) | MỘT `g-note--error` cùng khuôn, nút lối ra ở cuối hộp note | như trên |
| Trạng thái ngắn (VIP, tạm giữ, chưa sạch) | pill `g-status g-status--warn/info` trong khối ngữ cảnh hoặc cạnh dòng | `table/table-plain` |

- **Bỏ hẳn «dòng lỗi xám ở đáy»** (`errorKey` → `<p class="g-text--muted"><mat-icon>info…`) ở `move/…html:39-41`, `check-out/…html:71-73`, `cancel/…html:72-74`, `undo/…html:33-35`, `batch/…form.html:120-122`: lỗi ô ⇒ Validators trên ô; vướng không thuộc ô ⇒ đã có ở khối [3]/[4]; hiện câu này NGAY khi mở («Lý do không được để trống» khi người dùng chưa gõ gì) vi phạm Y2.

### C4 — Chân hộp

- `mat-dialog-actions align="end"`: nút phụ `g-button type="text" color="neutral" shape="pill"` → đúng MỘT nút chính `g-button shape="pill"` (tô đặc) CUỐI cụm (khuôn `dialog/dialog-bespoke`). Hiện nút chính các hộp thiếu `shape="pill"` trong khi nút phụ có ⇒ hai hình khác nhau cạnh nhau.
- Chữ nút chính = động từ + đối tượng: «Gán phòng 203», «Đổi sang phòng 205», «Check-in phòng 203», «Check-out phòng 201», «Huỷ phòng 201», «Hoàn tác Check-in». Nút phụ: «Huỷ» ở hộp nhập; «Đóng» ở hộp xác nhận phá huỷ và trạng thái chặn (tránh «Huỷ bỏ» cạnh «Huỷ phòng» — A6-1).
- Màu: chỉ «Huỷ phòng» `color="danger"`; NoShow giữ `accent` (g-button chưa có tông warn — ui-debt); hoàn tác, check-out, rời sớm = mặc định (đặc tả UI-06-07-6, F-06-10 M2, F-06-14 M1).
- Nút chính MỞ khi chỉ còn lỗi Ô: bấm ⇒ `markAllAsTouched()` + focus ô lỗi đầu (cùng hành vi «nhảy tới ô lỗi» C5 của lõi) [AI-PROPOSED]; nút chính KHOÁ chỉ khi vướng không thuộc ô (bill ≠ 0, cổng chặn, đang xử lý, khách sạn đổi) — lý do đã thấy ở khối [3]/[4].

### C5 — Nút Làm mới / Mở Folio / Xếp tay

- Đặt ở HÀNG ĐẦU của khối mà nó tác động: `div.g-cluster.g-cluster--between` gồm `h3.g-h6.g-m-0.g-cluster` (icon + tiêu đề) và cụm nút phải `g-button size="sm"` (ví dụ `form/form-group-action`). Làm mới = icon-only ⟳ có `ariaLabel` + `matTooltip`; Mở Folio = `type="outlined"` có chữ.
- KHÔNG đặt trong thẻ `h3` (hiện `check-out/…html:29-31`, `cancel/…html:29-31`), KHÔNG hàng riêng ở đáy thân (`assign/…html:21-23`, `move/…html:43-45`), KHÔNG hai chỗ (`undo/…html:10-12` + `:43-46`).

### C6 — Bảng trong hộp

- `g-simple-table dense fixed` (cột cố định bề rộng — Y4) thay `table.g-table` viết tay: bill, gợi ý, xem trước lô, kết quả lô, khách trong phòng. Cột tiền canh phải, định dạng `formatMoneyVi`; mức / kết quả = pill `g-status--success|warn|error|neutral` (không chữ thường). Ví dụ: `table/simple-table-rows`, `table/table-plain`.

### C7 — Chữ giao diện

- Một chính tả **«Huỷ»** (i18n đang lẫn «Hủy phòng» / «Huỷ bỏ» / «phí huỷ» trong cùng hộp — `vi.json → reservation.cancelRoom.*`) [hỏi Q2].
- «phòng-đơn» chỉ dùng trong câu hậu quả khi cần phân biệt với «phòng» vật lý; tiêu đề dùng mã phòng (hoặc loại phòng khi chưa xếp).
- Câu ngắn giải thích ô ⇒ `labelTooltip` (Y1): «Không ghi số giấy tờ hay số điện thoại của khách» (ô Lý do mọi hộp), «Các đêm trước ngày hệ thống không đổi giá» (Cách tính giá), «Chỉ hiện cho khách chưa đồng ý đủ Email và SMS» (cột đồng ý).

### C8 — Cỡ hộp (thang lõi: sm 360 · md 480 · lg 720 · xl 960 · 2xl 1200)

| Hộp | Hiện tại | Đề xuất | Lý do |
|---|---|---|---|
| Xếp phòng | md | **md** | 1 ô + ngữ cảnh (F-06-03 M1) |
| Gợi ý xếp phòng | lg (`detail:1397`) | **xl** | bảng 6 cột + ô chọn trong dòng (F-06-12 M1 `dialog-xl`) |
| Đổi phòng | lg | **lg** | hai ô cùng hàng (Phòng mới · Cách tính giá) + chỗ cho nhóm Khoá phòng cũ khi BE có |
| Check-in | lg (`detail:1205`) | **md** | xác nhận + bảng khách 3 cột (F-06-05 M2 `dialog-md`) [hỏi Q3] |
| Check-out | xl (`detail:1182`) | **lg** | xl cho một hộp xác nhận ⇒ khoảng trống lớn, ct-info 2 cột nhãn 160 lỏng lẻo [lệch UI-06-07-1 — hỏi Q3] |
| Huỷ / NoShow | lg | **lg** | F-06-08 M2 |
| Hoàn tác | md | **md** | F-06-10/14/15 |
| Hàng loạt | xl | **xl** | bước Tham số chỉ 1–2 ô ⇒ 2xl quá trống; bảng xem trước ≤ 7 cột vừa 960 [lệch UI-06-11-1 `2xl` — hỏi Q3] |
| Xác nhận ngắn (M3 đổi phòng, M2 gợi ý, M3 nhắc phí) | sm (`write-base:136`) | **sm** | `ConfirmationDialog` lõi |

---

## 3. Từng hộp

### A1 — Xếp phòng (`assign/`, F-06-03 M1)

**1. Hiện trạng.** `dialog-md`. Đầu hộp «Xếp phòng cho phòng-đơn 4512». Thân: (khi lỗi) `g-note`; skeleton / `g-error-state` / `g-empty-state` / MỘT `ct-select-for-storage` cỡ `input-sm` nhãn «Phòng trống» (tên lựa chọn «Thông nhau · 201 · Tầng 2 · Khu A»); dưới cùng một hàng riêng nút chữ «Làm mới phòng trống». Chân: «Đóng» (pill) · «Gán phòng» (không pill). Cùng hộp mở cho cả «Xếp phòng» và «Đổi phòng đã xếp» (`detail:1050-1051`).

**2. Lỗi.**

| # | Loại | Lỗi | Chỗ | Mức |
|---|---|---|---|---|
| A1-1 | a | Không có ngữ cảnh: không thấy loại phòng, ngày nhận → trả, phòng đang gán ⇒ chọn phòng mà không biết cho khoảng nào (F-06-03 M1 có dải chỉ đọc; Y10) | `assign/…html:17-19` | cao |
| A1-2 | a | Mở để ĐỔI phòng đã xếp (`reassign`) nhưng ô trống, không thấy phòng hiện tại, nút Gán vẫn mở khi chọn lại đúng phòng cũ (F-06-03: mặc định = phòng hiện tại, khoá khi trùng) | `assign/…ts:41`, `:110` | cao |
| A1-3 | a | Tiêu đề lộ mã nội bộ «phòng-đơn 4512» (F-06-03: «Xếp phòng — đơn ‹mã đặt phòng›») | `assign/…ts:82`, `vi.json reservation.assign.title` | vừa |
| A1-4 | a | Lựa chọn không có trạng thái buồng phòng dù DTO có `housekeepingStatus` (UI-06-03-3) | `assign/…ts:97` | vừa |
| A1-5 | a | Thiếu «Còn n phòng trống loại ‹tên› trong khoảng này» (UI-06-03-4) | `assign/…html` | vừa |
| A1-6 | c | Chữ «Thông nhau» đặt ĐẦU tên lựa chọn ⇒ không quét / gõ tìm theo số phòng; phòng thông nhau không được xếp lên đầu | `assign/…ts:97` | vừa |
| A1-7 | b | `ct-select-for-storage` trần `input-sm mb-0` + `ngModel`, không `form`: không dấu *, không lỗi đỏ, cỡ sm lệch ô form md (form-dialog.md «Khung chuẩn») | `assign/…html:18` | vừa |
| A1-8 | c | Nút Làm mới là một hàng chữ dài riêng DƯỚI ô, xa ô (F-06-03: nút icon cạnh ô) | `assign/…html:21-23` | vừa |
| A1-9 | c | Rỗng / đang tải / lỗi THAY chỗ ô bằng khối cao khác nhau ⇒ hộp đổi chiều cao (Y4) | `assign/…html:10-16` | vừa |
| A1-10 | c | Nút chính không pill, chữ không nêu phòng; `section.g-fg` bọc đúng 1 ô không tiêu đề | `assign/…html:17,28` | thấp |

**3. Thiết kế đề xuất — `dialog-md`.**

```
┌ ▣ Xếp phòng — đơn BK-2026-00123                                    ✕ ┐
│ ┌──────────────┬───────────────────────────────────────────────┐   │  ct-info table, 1 cột
│ │ Phòng        │ Chưa xếp · Deluxe        (đổi: «201 · Deluxe») │   │
│ │ Lưu trú      │ 21/11 14:00 → 23/11 12:00 · 2 đêm              │   │
│ │ Khách        │ Nguyễn Văn A                                    │   │
│ └──────────────┴───────────────────────────────────────────────┘   │
│ ▣ Phòng trống · còn 7 phòng                                    [⟳] │  head .g-cluster--between
│ Phòng mới* ⓘ [ 203 · Tầng 2 · Khu A · Đã dọn              ▾ ]      │  ct-field type=select
│                                                                    │
│                                       Huỷ     (✓ Gán phòng 203)    │
└────────────────────────────────────────────────────────────────────┘
```
- **Khối**: ngữ cảnh (C2, 1 cột: Phòng · Lưu trú · Khách) → nhóm «Phòng trống» (tiêu đề + «còn n phòng» chữ phụ muted + ⟳ ở đầu nhóm — C5) → MỘT ô.
- **Ô** `ct-field type="select"` có tìm, `[options]` có `required` (dấu *), `labelTooltip` «Phòng thông nhau xếp đầu; trạng thái buồng phòng chỉ để tham khảo, không chặn» (UI-06-03-3). Tên lựa chọn: «‹mã› · ‹tầng› · ‹khu› · ‹buồng phòng›» + hậu tố «· thông nhau»; danh sách sắp: thông nhau trước, rồi tầng / mã (UI-06-03-1). Nhóm tiêu đề «Thông nhau / Còn lại» và pill trong lựa chọn: lõi chưa có (PL-1) ⇒ hôm nay dùng hậu tố chữ.
- **Mặc định**: Xếp lần đầu ⇒ trống; Đổi phòng đã xếp ⇒ = phòng hiện tại (nếu còn trong danh sách) và nút chính khoá khi chọn đúng phòng hiện tại (F-06-03 M1).
- **Tiêu đề**: «Xếp phòng — đơn ‹mã đặt phòng›» / «Đổi phòng đã xếp — đơn ‹mã›» (cần `bookingReference` từ hộp đơn — mục 6).
- **Trạng thái (không nhảy)**: đang nạp ⇒ ô giữ nguyên chỗ, `g-skeleton [rows]="1" height="36px"` đúng chỗ ô; rỗng ⇒ ô khoá, lỗi trên ô «Không còn phòng trống đúng loại và khoảng ngày» + ⟳ vẫn ở đầu nhóm; lỗi nạp ⇒ `g-error-state` + Thử lại (đúng chỗ ô).
- **«còn n phòng»** = số phòng trong danh sách GetEmptyRooms [AI-PROPOSED]; số Tồn VW-02 (có thể âm «Vượt N phòng trống») cần BE trả thêm — mục 6.
- **Tab**: ô Phòng mới (con trỏ đầu) → ⟳ → Huỷ → Gán. Enter ở ô (khi đóng danh sách) = Gán.
- **Chân**: «Huỷ» · «Gán phòng ‹mã›» (chưa chọn: «Gán phòng»). Thành công: toast «Đã xếp phòng ‹mã›» (F-06-03).
- **Mức hộp: CAO** (A1-1, A1-2).

### A2 — Gợi ý xếp phòng (`auto-assign/`, F-06-12 M1/M2) — hai trạng thái Gợi ý › Kết quả

**1. Hiện trạng.** `dialog-lg`. Thân: hộp `g-note--warn` (icon info) «Gợi ý chỉ để tham khảo…»; bảng `table.g-table` 7 cột: [ô tick] · Mã phòng-đơn · Ngày nhận · Ngày trả · Phòng (chữ; bấm «Sửa tay» ⇒ thành ô chọn) · «Nhãn» (huy hiệu thông nhau) · [nút Sửa tay]; dưới bảng câu xám «Còn thiếu phòng: phòng-đơn 4512, 4513». Chân: Đóng · «Làm mới phòng trống» · «Áp dụng gợi ý». Kết quả: bảng kết quả lô chung + Thử lại / Tiếp tục.

**2. Lỗi.**

| # | Loại | Lỗi | Chỗ | Mức |
|---|---|---|---|---|
| A2-1 | a | Không có cột Loại phòng; cột nhận dạng là mã nội bộ phòng-đơn ⇒ không biết dòng nào là phòng gì để sửa tay | `auto-assign/…html:21,29` | cao |
| A2-2 | a | Phòng-đơn thiếu phòng chỉ là câu xám liệt kê mã nội bộ, không có lối «Xếp phòng tay» (UI-06-12-5, -7) | `auto-assign/…html:46-48` | cao |
| A2-3 | c | «Sửa tay» đổi ô chữ → ô chọn và huy hiệu «trùng» chen vào ô ⇒ dòng đổi cao / rộng (Y4) | `auto-assign/…html:32-41` | cao |
| A2-4 | a | Thiếu dải «Chưa có phòng N · Gợi ý được M · Thiếu K» (F-06-12 M1) | `auto-assign/…html` | vừa |
| A2-5 | a | Nút «Làm mới phòng trống» (mượn khoá của Xếp phòng) thực chất chạy lại gợi ý và XOÁ chỉnh tay mà không báo (UI-06-12-4) | `auto-assign/…html:58` | vừa |
| A2-6 | a | Nút / hộp xác nhận không nêu số phòng và hậu quả «phòng chưa giữ chỗ — dòng bị đơn khác giữ trước sẽ lỗi» (F-06-12 M2) | `auto-assign/…ts:117`, `vi.json autoAssign.confirm*` | vừa |
| A2-7 | b | Câu ngắn dùng `g-note--warn` + icon info (Y3) | `auto-assign/…html:17` | vừa |
| A2-8 | c | Không ô «chọn tất cả» ở tiêu đề; hai cột tiêu đề trống; cột «Nhãn» vô nghĩa | `auto-assign/…html:21-22` | vừa |
| A2-9 | b | Cỡ `lg` (F-06-12: `xl`) ⇒ bảng + ô chọn chật | `detail:1397` | vừa |
| A2-10 | a | Bước Kết quả thiếu «Gợi ý lại» và «Xếp phòng tay» ở dòng lỗi (UI-06-12-7) | `auto-assign/…html:54-56` | vừa |

**3. Thiết kế đề xuất — `dialog-xl`.**

```
┌ ✦ Gợi ý xếp phòng — đơn BK-2026-00600                                              ✕ ┐
│ Chưa có phòng 4 · Gợi ý được 3 · Thiếu phòng 1 · Ngày HT 16/11/2026                    │ ct-info inline dense
│ ▣ Phòng gợi ý ⓘ                                                    [⟳ Gợi ý lại]      │ head (C5)
│ ┌───┬────┬───────────┬─────────────────────────┬────────────────────┬──────────────┐ │
│ │☑ │STT │Loại phòng │Lưu trú                  │Phòng               │Ghi chú       │ │ g-simple-table dense fixed
│ ├───┼────┼───────────┼─────────────────────────┼────────────────────┼──────────────┤ │
│ │☑ │ 1  │Deluxe     │16/11 → 19/11 · 3 đêm    │[501 · Tầng 5    ▾] │(Thông nhau)  │ │
│ │☑ │ 2  │Deluxe     │16/11 → 19/11 · 3 đêm    │[502 · Tầng 5    ▾] │(Trùng 501)   │ │ pill warn
│ │☐ │ 4  │Deluxe     │16/11 → 21/11 · 5 đêm    │ —                  │(Thiếu phòng) [Xếp tay] │
│ └───┴────┴───────────┴─────────────────────────┴────────────────────┴──────────────┘ │
│ ⓘ Gợi ý có thể báo thiếu phòng dù còn cách xếp khác — sửa tay một dòng rồi xếp phòng còn thiếu. │ g-note--plain info (chỉ khi có thiếu)
│                                                         Đóng    (✓ Gán 3 phòng)        │
└────────────────────────────────────────────────────────────────────────────────────────┘
```
- **Khối**: dải tóm tắt (`ct-info layout="inline" dense`, một hàng) → nhóm «Phòng gợi ý» (ⓘ `labelTooltip`-kiểu trên tiêu đề: «Gợi ý chỉ để tham khảo, không giữ chỗ; khi gán mỗi dòng được kiểm lại» — thay hộp `g-note--warn`, Y1/Y3; ⟳ «Gợi ý lại» ở đầu nhóm) → bảng → câu giới hạn thuật toán (chỉ khi có dòng thiếu, R-06-12-9).
- **Bảng** cột CỐ ĐỊNH: ô tick 40 (tiêu đề có ô chọn tất cả) · STT 48 · Loại phòng (phần còn lại) · Lưu trú 190 · Phòng 220 · Ghi chú 160. Ô Phòng LUÔN là `ct-select-for-storage` cỡ `input-sm` (ô trong BẢNG — sm đúng UL6/UL9) có sẵn lựa chọn đang gợi ý; danh sách phòng trống của dòng nạp khi mở ô lần đầu [NEEDS CONFIRMATION: ct-select-for-storage có sự kiện «mở» không — không có thì giữ nút ✎ icon-only cùng ô, chiều rộng ô cố định 220 nên đổi chữ ↔ ô chọn không nhảy]. Cột Ghi chú = pill: «Thông nhau» (info), «Trùng ‹mã›» (warn), «Thiếu phòng» (error) + nút `size="sm"` «Xếp tay» (mở hộp A1 chồng lên, quay về chạy lại gợi ý cho dòng đó). Dòng thiếu phòng nằm CUỐI cùng bảng, ô tick khoá (UI-06-12-5).
- **Loại phòng**: `SuggestionRowDTO` chỉ có `roomTypeId` ⇒ hộp đơn truyền thêm `rooms` (như hộp lô đã làm, `detail:1388`) để tra tên — mục 6.
- **Mặc định**: tick mọi dòng đã có phòng (giữ `ts:82`).
- **Khoá nút chính**: chưa tick dòng nào / có pill «Trùng» / đang xử lý (giữ `applyBlocked`).
- **Xác nhận** (`ConfirmationDialog` sm): tiêu đề «Gán 3 phòng cho đơn BK-…?»; câu «Mỗi phòng-đơn nhận phòng đã chọn và vẫn ở trạng thái Đã đặt. Phòng chưa được giữ chỗ: dòng nào bị đơn khác giữ trước sẽ báo lỗi, các dòng khác vẫn được gán.»; nút «Gán 3 phòng» / «Huỷ» (F-06-12 M2).
- **«Gợi ý lại» khi đã sửa tay** ⇒ hỏi `ConfirmationDialog` «Bỏ N chỉnh tay và gợi ý lại?» [AI-PROPOSED].
- **Kết quả**: dải đổi thành «Đã xử lý N · Lỗi N» (pill); bảng kết quả chung (A9); dòng lỗi có «Xếp tay»; chân: «Gợi ý lại» · «Thử lại N dòng lỗi» · «Đóng» (chính khi lô xong).
- **Tab**: ô tick tất cả → từng dòng (ô tick → ô Phòng → Xếp tay) → Gợi ý lại → Đóng → Gán.
- **Mức hộp: CAO** (A2-1…3).

### A3 — Đổi phòng (`move/`, F-06-06 M2 + M3)

**1. Hiện trạng.** `dialog-lg` (720). Thân: dòng chữ xám «Phòng 201 · Standard · Đơn BK… · đến 17/11/2026»; nhóm «Phòng mới» (ô chọn 1 cột cả hàng; hộp `g-note--warn` «chưa sạch» chen giữa; ô Lý do textarea cả hàng); nhóm «Giá (khi phòng mới khác loại)» (ô chọn 2 lựa chọn + `<p>` xám ghi chú) — hiện mọi lúc khi thuê ngày; dòng lỗi xám ở đáy; hàng riêng nút «Làm mới phòng trống». Chân: Huỷ · «Xác nhận đổi» → hộp lõi sm «Đổi phòng 201 sang 205?».

**2. Lỗi.**

| # | Loại | Lỗi | Chỗ | Mức |
|---|---|---|---|---|
| A3-1 | a | Nhóm «Cách tính giá» hiện mọi lúc khi thuê ngày — cả khi chưa chọn phòng và khi phòng mới CÙNG loại (F-06-06 M2: chỉ khi khác loại) ⇒ người dùng chọn một tuỳ chọn vô nghĩa | `move/…html:30-38`, `ts:71` | cao |
| A3-2 | b/c | Dòng lỗi xám ở đáy hiện NGAY khi mở («Bạn chưa chọn phòng mới») và trùng lỗi đỏ dưới ô Lý do (Y2, C3) | `move/…html:39-41`, `ts:109` | cao |
| A3-3 | a | Ngữ cảnh là chữ xám một dòng, thiếu «từ ngày hệ thống», số đêm còn lại, khách đang ở (F-06-06 M2: «Khoảng còn lại ‹ngày HT› đến ‹ngày trả›») | `move/…html:10` | vừa |
| A3-4 | a | Lựa chọn phòng không có loại phòng (đổi khác loại ⇒ đổi giá) — DTO thiếu (ui-debt) | `move/…ts:98` | vừa |
| A3-5 | a | Thiếu nhóm «Khoá phòng cũ» (UI-06-06-5) — `ChangeRoomCommand` chưa có trường (GAP BE, đã ghi ui-debt) | `move/…ts` đầu tệp | vừa |
| A3-6 | c | Hộp 720 mà mọi ô một cột cả hàng ⇒ ô dài 680 px, khoảng trắng lớn; nút Làm mới ở đáy xa ô Phòng | `move/…html:20-27,43-45` | vừa |
| A3-7 | c | Hộp cảnh báo «chưa sạch» chen giữa hai ô ⇒ ô Lý do bị đẩy xuống khi chọn phòng (Y4, Y3) | `move/…html:23-25` | vừa |
| A3-8 | b | Ghi chú «Các đêm trước ngày hệ thống không đổi giá» là `<p>` xám rời, không nêu ngày (Y1) | `move/…html:36` | thấp |
| A3-9 | c | Nút chính «Xác nhận đổi» không nêu phòng | `move/…html:50` | thấp |

**3. Thiết kế đề xuất — `dialog-lg`.**

```
┌ ⇄ Đổi phòng 201                                                               ✕ ┐
│ ┌────────────┬──────────────────────────┬────────────┬────────────────────────┐ │ ct-info table 2 cột
│ │ Phòng      │ 201 · Standard            │ Đơn        │ BK-2026-00017          │ │
│ │ Còn lại    │ 14/11 → 17/11 · 3 đêm     │ Khách      │ Nguyễn Văn A           │ │
│ └────────────┴──────────────────────────┴────────────┴────────────────────────┘ │
│ ▣ Phòng mới                                                              [⟳]   │
│ Phòng mới* ⓘ [205 · Tầng 2 · Khu A · Đã dọn ▾]   Cách tính giá* ⓘ [Giữ giá đã bán ▾] │ .g-form-row--2
│   ⚠ Phòng 207 chưa sạch (Bẩn)  ← ghi chú NỔI một dòng, không đẩy hàng              │
│ Lý do* ⓘ [Điều hoà hỏng                                              ] 16/500      │ g-col-full
│ (khi BE có) [◯ Khoá phòng cũ]  Ngày cuối khoá* [18/11/2026]  Lý do khoá* [______]  │ .g-form-row--3, ẩn khi tắt
│                                                   Huỷ    (⇄ Đổi sang phòng 205)   │
└───────────────────────────────────────────────────────────────────────────────────┘
```
- **Ô và Tab**: Phòng mới* (con trỏ đầu — Y9) → Cách tính giá* → Lý do* → (Khoá phòng cũ → Ngày cuối khoá* → Lý do khoá*) → ⟳ → Huỷ → Đổi.
- **Cách tính giá** nằm CÙNG hàng Phòng mới (Y4: ô phụ thuộc cùng hàng, ẩn khi không áp dụng): chỉ hiện khi thuê ngày VÀ phòng mới khác loại phòng hiện tại. Lõi: `ct-field type="select"` 2 lựa chọn có nhãn đủ («Giữ giá đã bán» mặc định · «Tính lại theo loại mới từ ‹dd/MM› (ngày HT)») — E8 cho phép select khi nhãn cần đọc nghĩa (UI-06-06-4); `labelTooltip` «Các đêm trước ngày ‹ngày HT› không đổi giá». Hôm nay DTO chưa có loại phòng của phòng trống ⇒ tạm: hiện khi đã chọn phòng (thuê ngày) kèm tooltip «Chỉ áp dụng khi phòng mới khác loại» [AI-PROPOSED]; khi BE có `roomTypeId` ⇒ đúng luật.
- **Chưa sạch**: không hộp; tên lựa chọn đã có trạng thái buồng phòng; sau khi chọn ⇒ MỘT dòng ghi chú nổi tông cảnh báo dưới ô (`g-field__note--float` + `--warn`, không đẩy hàng) [chưa kiểm lớp ghép; phiếu PL-2 xin `[warning]` cho ô chọn].
- **Lý do**: `ct-field type="textarea" [rows]="2"`, `required`, `maxLength 500` + bộ đếm, `labelTooltip` «Không ghi số giấy tờ hay số điện thoại của khách». Lỗi đỏ trên ô chỉ sau khi chạm / bấm Đổi (Y2).
- **Rỗng / tải / lỗi**: như A1 (ô giữ chỗ).
- **Hộp xác nhận M3** giữ (UI-06-06-3): `ConfirmationDialog` sm, tiêu đề «Đổi phòng 201 sang 205?», câu «Giao dịch đã ghi giữ phòng 201; giao dịch ghi sau mang phòng 205.» + khi chọn «Tính lại» thêm «Giá các đêm từ ‹ngày HT› tính lại theo ‹loại mới›.» [AI-PROPOSED — nói rõ hậu quả tiền], nút «Đổi phòng» (primary, focus OK — không phá huỷ).
- **Chân**: «Huỷ» · «Đổi sang phòng ‹mã›» (chưa chọn: «Đổi phòng»).
- **Mức hộp: CAO** (A3-1, A3-2).

### A4 — Check-in (`check-in/`, F-06-05 M1 chặn + M2 xác nhận)

**1. Hiện trạng.** `dialog-lg`. Đầu «Check-in phòng-đơn 4512 203». Chặn: hộp đỏ thông điệp + câu xám «Mở mục khách trong phòng ở hộp đơn…»; chân «Huỷ». Đạt: mỗi khách VIP một hộp vàng ★, mỗi cảnh báo một hộp vàng, câu đậm «Vẫn Check-in?», nhóm «Khách» = mỗi khách một `g-cluster` (tên đậm · chữ «Đủ giấy tờ» · ô tick «Khách đồng ý nhận thông báo qua Email, SMS» lặp từng dòng). Chân: Huỷ · «Tiếp tục Check-in» / «Vẫn Check-in».

**2. Lỗi.**

| # | Loại | Lỗi | Chỗ | Mức |
|---|---|---|---|---|
| A4-1 | a | Không có khối đối tượng (Đơn · Phòng · Loại · Ngày nhận → trả · Ngày HT) và không câu hậu quả «chuyển sang Đang ở, bắt đầu ghi tiền phòng; giờ vào = giờ máy chủ» (F-06-05 M2 (2)(3)) | `check-in/…html:17-37` | cao |
| A4-2 | a | Chặn vì thiếu khách / giấy tờ: chỉ câu xám, không nút «Mở khách trong phòng» (M1, UI-06-05-2); chân vẫn «Huỷ» thay «Đóng»; tiêu đề vẫn «Check-in…» thay «Chưa Check-in được phòng ‹mã›» | `check-in/…html:14-16,41` | cao |
| A4-3 | a | Tiêu đề lộ mã nội bộ «phòng-đơn 4512» | `check-in/…ts:81` | vừa |
| A4-4 | c | Mỗi VIP + mỗi cảnh báo một hộp màu ⇒ 3–5 hộp vàng chồng nhau; VIP dùng tông cảnh báo (M2: tông thông tin) (Y3) | `check-in/…html:18-23` | vừa |
| A4-5 | c | Danh sách khách không thành cột: tên · giấy tờ · ô tick nhãn dài lặp từng dòng, không thẳng hàng; thiếu Giờ vào; khách đã đồng ý không hiện «Đã đồng ý» (M2 (5)) | `check-in/…html:27-35` | vừa |
| A4-6 | c | «Vẫn Check-in?» là đoạn đậm rời đứng TRƯỚC danh sách khách | `check-in/…html:24` | thấp |
| A4-7 | b | Cỡ `lg` (M2: `md`); nút chính không pill | `detail:1205`, `check-in/…html:43` | thấp |

**3. Thiết kế đề xuất — `dialog-md`, hai trạng thái cùng cỡ.**

Trạng thái ĐẠT:
```
┌ ⇥ Check-in phòng 203                                         ✕ ┐
│ ⓘ Phòng chuyển sang Đang ở và bắt đầu ghi tiền phòng;          │ g-note--info (hậu quả, 2 dòng)
│   giờ vào ghi theo giờ máy chủ.                                 │
│ Phòng    203 · Deluxe                                           │ ct-info table 1 cột, dense
│ Lưu trú  21/11 14:00 → 23/11 12:00 · 2 đêm                      │
│ Đơn      BK-2026-00123 · Ngày HT 21/11/2026                     │
│ Khách    Nguyễn Văn A  (★ VIP)                                  │ pill g-status--info cho hạng cao
│ ⚠ Cần lưu ý (2)                                                 │ MỘT g-note--warn
│   • Phòng 203 chưa sạch (Bẩn)                                   │   g-meta-list--wrap
│   • 1 khách đã gán, ít hơn số đặt (2 người lớn)                 │
│   Vẫn Check-in?                                                 │   dòng cuối, chữ đậm
│ ▣ Khách trong phòng (1)                                         │
│ Họ tên              │ Giấy tờ   │ Nhận thông báo ⓘ              │ g-simple-table dense fixed
│ Nguyễn Văn A        │ (Đủ)      │ ☐  / «Đã đồng ý»              │
│                                   Huỷ    (⇥ Vẫn Check-in)       │
└─────────────────────────────────────────────────────────────────┘
```
Trạng thái CHẶN: tiêu đề «Chưa Check-in được phòng 203»; khối ngữ cảnh như trên; MỘT `g-note--error` thông điệp nguyên văn (không số giấy tờ); khi chặn vì khách: danh sách khách thiếu (họ tên + lý do, tối đa 10) trong cùng note + nút `type="outlined"` «Mở khách trong phòng» (đóng hộp với kết quả `openGuests`, hộp đơn chọn phòng-đơn và mở khu khách — việc ở `detail/`, mục 6); chặn vì thiếu gán dịch vụ tiền phòng: nút «Mở gán dịch vụ» [NEEDS CONFIRMATION: đường tới F-02-12 trong PMS]; chân chỉ «Đóng».
- **Bảng khách** cột cố định: Họ tên (còn lại) · Giấy tờ 110 (pill «Đủ» success / «Không có giấy tờ» neutral / «Thiếu» warn) · Nhận thông báo 130 (ô `ct-checkbox` không nhãn, `ariaLabel` «Khách ‹tên› đồng ý nhận thông báo qua Email, SMS», mặc định KHÔNG tick, chỉ ở khách thuộc `consentCandidateIds`; khách đã đồng ý cả hai kênh ⇒ chữ muted «Đã đồng ý»). Tiêu đề cột có ⓘ «Khách đồng ý nhận thông báo qua Email, SMS — chỉ hiện cho khách chưa đồng ý đủ hai kênh» (UI-06-05-3; Y1).
- **Chân**: «Huỷ» · «Check-in phòng ‹mã›» (không cảnh báo) / «Vẫn Check-in» (có cảnh báo — giữ `confirmAnyway`).
- **Tab**: ô tick từng khách → Huỷ → nút chính (con trỏ ở khung hộp, không ở nút — `autoFocus:false`).
- **Dữ liệu**: Đơn / Khách đại diện cần hộp đơn truyền `bookingReference` (mục 6); Loại, ngày, số khách đặt có ở `data.room`.
- **Mức hộp: CAO** (A4-1, A4-2).

### A5 — Check-out (`check-out/`, F-06-07 M2 + M3 rời sớm)

**1. Hiện trạng.** `dialog-xl` (960). Thân: hộp vàng «Xác nhận Check-out phòng 201 của đơn BK…? Điều kiện…»; `ct-info` 2 cột nhãn 160 (6 mục); mỗi vướng một hộp đỏ, mỗi cảnh báo một hộp vàng; nhóm «Bill còn số dư» (nút Làm mới + Mở Folio NẰM TRONG `h3`; bảng Trang · Folio · Số dư); nhóm «Giờ rời thực» (ô ngày giờ + textarea lý do hiện bên cạnh khi sửa giờ); nhóm «Rút ngày trả» (công tắc 0 đêm; bật ⇒ thêm hộp vàng + textarea); bước hai «rời sớm» = hộp vàng + textarea mọc ở CUỐI thân sau khi bấm; dòng lỗi xám ở đáy. Chân: Huỷ / «Quay lại» · «Xác nhận Check-out» / «Xác nhận rời sớm».

**2. Lỗi.**

| # | Loại | Lỗi | Chỗ | Mức |
|---|---|---|---|---|
| A5-1 | a | Không có con số TỔNG còn phải xử lý và kết luận «đủ / chưa đủ điều kiện Check-out»; bảng bill không tổng, không đánh dấu cọc (`hasDeposit` có) ⇒ lễ tân tự cộng (Y10) | `check-out/…html:28-42` | cao |
| A5-2 | a | Rời sớm (bị cắt đêm) chỉ lộ ra ở BƯỚC HAI sau khi bấm, đặt ở cuối thân (phải cuộn) dù `precheck.isEarlyDeparture` / `earlyCutNights` đã biết lúc mở ⇒ người dùng quyết định khi chưa thấy hậu quả tiền | `check-out/…html:63-70`, `ts:161` | cao |
| A5-3 | b/c | Dòng lỗi xám ở đáy (C3) | `check-out/…html:71-73` | vừa |
| A5-4 | c | Câu hỏi trong thân lặp tiêu đề («Check-out phòng 201?» + «Xác nhận Check-out phòng 201…?») — `confirm.md`: tiêu đề đã nêu hành động ⇒ không lặp | `check-out/…html:19` | vừa |
| A5-5 | c | Nút Làm mới + Mở Folio nằm trong thẻ tiêu đề `h3` (C5) | `check-out/…html:29-31` | vừa |
| A5-6 | c | Sửa giờ ⇒ textarea 2 dòng mọc cạnh ô giờ, hàng cao lên; bật 0 đêm ⇒ thêm hộp + hàng (Y4) | `check-out/…html:46-49,57-60` | vừa |
| A5-7 | a | Thiếu so với M2: dòng tiền phòng (đêm đủ / thiếu, `ROOM_HOUR`), «Giờ chuẩn trả phòng», dòng «Buồng phòng đã đánh dấu … lúc …», nhóm tiền giờ nhập tay — DTO chưa có (GAP BE, mục 6) | `reservation.edit.model.ts:22-27` | vừa |
| A5-8 | c | `xl` + ct-info nhãn 160 hai cột ⇒ khoảng trống lớn; mỗi vướng / cảnh báo một hộp màu (Y3) | `detail:1182`, `check-out/…html:21-27` | vừa |
| A5-9 | b | Lỗi nạp dùng `g-note` + nút thay `g-error-state` (C1) | `check-out/…html:12-14` | thấp |

**3. Thiết kế đề xuất — `dialog-lg`, MỘT bước (rời sớm hiện ngay từ đầu) [AI-PROPOSED, lệch UI-06-07-2 — hỏi Q1].**

```
┌ ⇤ Check-out phòng 201                                                          ✕ ┐
│ Phòng    201 · Standard · Thuê ngày   │ Đơn       BK-2026-00017                    │ ct-info table 2 cột
│ Vào lúc  12/11 14:05                  │ Trả dự kiến 16/11 12:00 · Ngày HT 14/11    │
│ ⚠ Rời sớm: ngày trả 16/11 rút về 15/11, bỏ 1 đêm.                                  │ g-note--warn (chỉ khi rời sớm)
│ ▣ Thanh toán của phòng                              [⟳]  [↗ Mở Folio]             │ head (C5)
│ Còn phải xử lý  350.000 đ  ·  1 bill            (Chưa đủ điều kiện)                │ .g-cluster--between, số g-h4, pill error
│   Trang │ Folio          │ Số dư                                                   │ g-simple-table dense fixed
│   1     │ Phòng 201      │ 350.000                                                  │
│   (khi hết: ✓ Mọi bill đã về 0 — đủ điều kiện Check-out · pill success)            │
│ ✖ Vướng (1): Còn tiền phòng đêm 13/11 chưa ghi …                                    │ MỘT g-note--error (blocks)
│ ⚠ Cần lưu ý (1): …                                                                  │ MỘT g-note--warn (warnings)
│ ◷ Rời phòng                                                                         │
│ Giờ rời thực* ⓘ [14/11/2026 11:40]  Lý do sửa giờ* [______________] ← ẩn đến khi đổi giờ│ .g-form-row--2
│ [◯ Ra trong ngày nhận phòng (0 đêm)] ⓘ  Lý do rút ngày trả* [__________]            │ .g-form-row--2 (công tắc chỉ khi canSameDayCheckout)
│ hoặc (rời sớm) Lý do rút ngày trả* ⓘ [__________________________________]          │ g-col-full
│                                        Huỷ     (⇤ Check-out rời sớm · bỏ 1 đêm)    │
└─────────────────────────────────────────────────────────────────────────────────────┘
```
- **Thứ tự (confirm.md)**: hậu quả chỉ khi có mất mát (rời sớm / 0 đêm) → đối tượng (C2, 2 cột: Phòng+loại+kiểu thuê · Đơn · Vào lúc · Trả dự kiến · Ngày HT) → khối tiền → vướng / lưu ý (MỖI loại MỘT hộp) → nhóm «Rời phòng». Bỏ hộp câu hỏi lặp tiêu đề (A5-4); điều kiện «mọi bill về 0» chuyển thành KẾT LUẬN của khối tiền (pill «Đủ điều kiện» / «Chưa đủ điều kiện»).
- **Khối tiền**: dòng tổng «Còn phải xử lý ‹tổng số dư› đ · n bill» (cộng `bills` khác 0 — FE) + pill; bảng cột Trang 64 · Folio (còn lại) · Số dư 140 (canh phải) + pill «Cọc» khi `hasDeposit`; ⟳ + «Mở Folio» ở đầu khối (C5; Folio mở CHỒNG, quay về tự làm mới — giữ `openFolio`).
- **Giờ rời thực**: `ct-field type="datetime"`, mặc định giờ máy chủ, `labelTooltip` «Mặc định giờ máy chủ; sửa cần quyền sửa giờ rời và lý do» (khoá khi `actualTimeLocked` ⇒ tooltip nêu «Đã có giao dịch tiền giờ / phụ phí — giờ rời theo giờ ra đã dùng»; thay `[note]` dưới ô — Y1). «Lý do sửa giờ*» CÙNG hàng, `@if (actualEdited)` — ẩn / hiện không đổi chiều cao hàng vì ô giờ đã chiếm hàng (Y4); textarea `[rows]="1"` tự giãn [AI-PROPOSED]. Giờ sau hiện tại ⇒ lỗi đỏ trên ô giờ (validator), không dòng xám.
- **Rời sớm** (đã biết lúc mở): hộp `g-note--warn` ở ĐẦU thân (câu dài có ngày + số đêm — Y3 đúng chỗ) + ô «Lý do rút ngày trả*» luôn có trong nhóm Rời phòng; thiếu quyền ShortenStay ⇒ ô khoá + note lỗi trong hộp rời sớm «Chỉ người có quyền rút ngày trả mới Check-out sớm được; hoặc sửa ngày trả bằng Sửa đơn» + nút chính khoá. Bỏ bước hai «Quay lại» (bớt một lượt bấm và một lớp xác nhận — `confirm.md` «hai lớp chồng nhau»).
- **0 đêm** (`canSameDayCheckout`): công tắc + «Lý do rút ngày trả*» CÙNG hàng, ẩn khi tắt (Y4); câu nhắc «Ra trong ngày nhận phòng: hệ thống không tự tính tiền phòng, hãy ghi khoản phí trong ngày bằng dịch vụ ở Folio nếu có thu.» = `labelTooltip` của công tắc + nhắc lại trong toast thành công (máy chủ đã trả cảnh báo) [AI-PROPOSED: tránh hàng mới khi bật].
- **Chân**: «Huỷ» · «Check-out phòng ‹mã›» / «Check-out rời sớm · bỏ n đêm» / «Check-out 0 đêm». Khoá khi: vướng chặn, bill ≠ 0 theo lần đọc gần nhất, đang xử lý, khách sạn đổi.
- **Tab**: Giờ rời thực → Lý do sửa giờ → (công tắc 0 đêm →) Lý do rút ngày trả → ⟳ → Mở Folio → Huỷ → Check-out. (Ô nhập trước nút khối tiền vì nút khối tiền là lối phụ.)
- **Mức hộp: CAO** (A5-1, A5-2).

### A6 — Huỷ phòng / Khách không đến (`cancel/`, F-06-08 M2 + M3)

**1. Hiện trạng.** `dialog-lg`. Đầu «Hủy phòng 201?» / «Đánh dấu khách không đến phòng 201?». Thân: hộp vàng hậu quả; (NoShow sớm) hộp đỏ «Chưa đến ngày nhận phòng»; `ct-info` 2 cột nhãn 160; mỗi vướng một hộp đỏ; nhóm «Bill còn số dư» (nút trong `h3`); nhóm «Phí huỷ» (ô tiền · Ghi vào Folio · Trang 3 cột + nút chữ «Ghi phí huỷ» + chữ lỗi xám cạnh nút; sau khi ghi hộp vàng icon ✓; hộp hướng dẫn dài); nhóm không tiêu đề chứa ô Lý do (+ ghi chú «Lý do bắt buộc»); dòng lỗi xám ở đáy. Chân: «Huỷ bỏ» · «Xác nhận hủy phòng» (đỏ) / «Xác nhận không đến».

**2. Lỗi.**

| # | Loại | Lỗi | Chỗ | Mức |
|---|---|---|---|---|
| A6-1 | c/a | Nút đóng «Huỷ bỏ» ĐẶT CẠNH «Xác nhận hủy phòng» — hai chữ «huỷ» nghĩa ngược nhau ⇒ dễ bấm nhầm thao tác phá huỷ | `cancel/…html:79-81` | cao |
| A6-2 | a | NoShow chưa tới ngày nhận: vẫn vẽ đủ khối phí + lý do, nút «Xác nhận không đến» VẪN MỞ (`errorKey` không xét `noShowAllowed`) ⇒ bấm rồi máy chủ mới từ chối | `cancel/…html:21-23`, `ts:138-150` | cao |
| A6-3 | a | Luồng thật có 4 bước (Ghi phí huỷ → thu / bù ở Folio → Làm mới → Huỷ) nhưng chỉ có một câu hướng dẫn dài; người dùng không thấy mình đang ở bước nào | `cancel/…html:60-65` | cao |
| A6-4 | a | Bảng bill không đánh dấu dòng CỌC và không tổng ⇒ không thấy «khách đã cọc bao nhiêu» khi quyết số phí (phí gợi ý = |số dư âm|) (Y10) | `cancel/…html:35-40` | cao |
| A6-5 | b | Lỗi ô Phí huỷ / Trang là chữ xám cạnh nút, không trên ô (Y2) | `cancel/…html:57`, `ts:86` | vừa |
| A6-6 | b | «Lý do bắt buộc» là `[note]` dưới ô thay dấu * (Y1) | `cancel/…html:69` | vừa |
| A6-7 | c | Nút Làm mới / Mở Folio trong `h3`; dòng lỗi xám ở đáy (C3, C5) | `cancel/…html:29-31,72-74` | vừa |
| A6-8 | c | «Đã ghi phí» dùng `g-note--warn` với icon ✓ (sai tông — success) | `cancel/…html:61` | thấp |
| A6-9 | c | Chính tả lẫn «Hủy» / «Huỷ» trong cùng hộp | `vi.json reservation.cancelRoom.*` | thấp |

**3. Thiết kế đề xuất — `dialog-lg`.**

```
┌ ⊘ Huỷ phòng 201 — đơn BK-2026-00017                                               ✕ ┐
│ ⚠ Phòng chuyển sang Huỷ phòng và nhả lịch phòng. Chỉ hoàn tác được trong ngày HT     │ g-note--warn (hậu quả)
│   14/11 khi không còn phí huỷ.                                                       │
│ Phòng    201 · Standard  (Tạm giữ)   │ Người đặt  Nguyễn Văn A                       │ ct-info table 2 cột
│ Lưu trú  14/11 → 16/11 · 2 đêm       │ Ngày HT    14/11/2026                          │
│ ▣ Tiền của phòng                                           [⟳]  [↗ Mở Folio]        │
│ Đã cọc 3.000.000 đ  ·  Số dư cần về 0 trước khi huỷ        (Chưa huỷ được)           │
│   Trang │ Folio       │ Số dư         │                                              │ g-simple-table
│   2     │ Phòng 201   │ −3.000.000    │ (Cọc)                                         │
│ Các bước  ① Ghi phí huỷ ✓ 1.155.000 đ (GD-889)                                       │ g-meta-list
│           ② Thu / hoàn chênh lệch ở Folio  ⚠ còn −1.845.000 đ                         │   icon theo tông
│           ③ Bill về 0 → Huỷ phòng                                                    │
│ ₫ Phí huỷ                                                                            │ (ẩn ô: chưa cấu hình / tạm giữ → 1 câu muted)
│ Phí huỷ ⓘ [1.155.000]   Ghi vào [Phòng 201 ▾]   Trang [2]          [Ghi phí huỷ]     │ .g-form-row--4 (nút canh đáy ô)
│ Lý do* ⓘ [Khách báo hoãn chuyến                                       ] 22/500       │ g-col-full
│                                                      Đóng     (⊘ Huỷ phòng 201)      │ danger
└──────────────────────────────────────────────────────────────────────────────────────┘
```
- **Chặn trước** (`blockCode`, NoShow khi `!noShowAllowed`): trạng thái CHẶN của C1 — chỉ ngữ cảnh + `g-note--error` («Chưa đến ngày nhận phòng 16/11 — Khách không đến chỉ đánh dấu được từ ngày nhận») + «Đóng» (A6-2; thêm `noShowAllowed` vào `errorKey` dù hiện chặn).
- **Khối tiền**: dòng tóm «Đã cọc ‹tổng dòng hasDeposit› đ · Số dư cần về 0 trước khi huỷ» + pill «Huỷ được» / «Chưa huỷ được»; bảng có pill «Cọc».
- **Các bước** (thay câu hướng dẫn `guideKey`): `g-meta-list g-meta-list--wrap`, mỗi bước một hàng, icon theo trạng thái — xong (check_circle, muted) · đang chờ (`g-meta-list__row--warn`) · chưa tới (radio_button_unchecked). Chỉ hiện khi khối phí có ô (có quyền + đã cấu hình + không tạm giữ) hoặc có bill chặn [AI-PROPOSED]. Ví dụ `lists/lists-meta-list` mục 2.
- **Phí huỷ**: hàng 4 cột `.g-form-row--4`: Phí huỷ (`ct-field type="money" maxDecimals 0`, gợi ý = |số dư âm| điền lần đọc đầu, `labelTooltip` «Gợi ý bằng tiền cọc còn lại; ghi NGAY vào Folio, chưa huỷ phòng») · Ghi vào (select, có danh sách ngay — Y7) · Trang (`ct-field type="number" min 1`) · nút `type="outlined"` «Ghi phí huỷ» (thẳng đáy ô — lớp `g-self-end` [NEEDS CONFIRMATION: tên lớp canh đáy của lõi]). Lỗi ô = validator mang câu trên ĐÚNG ô (`feeIssue` → `{ messageKey }`) (A6-5). **ĐỔI 2026-12-06 (#117, review lần 7 W1): validator Phí / Trang CHỈ kiểm ĐỊNH DẠNG (ô trống không lỗi); nút phụ «Ghi phí huỷ» KHOÁ tới khi Phí + Trang đủ và hợp lệ (`cancelFeePostable`) — thay «bấm với phí trống ⇒ lỗi Nhập phí huỷ» (Y2); không cờ nhớ «đã bấm».** Sau khi ghi: các ô khoá, bước ① chuyển «✓ … đã ghi (GD-…)»; bỏ hộp «đã ghi» riêng (A6-8).
- **Lý do**: `required` động theo `reasonRequired` (dấu * qua `options.required`, không `[note]`), `labelTooltip` «Bắt buộc khi đơn từng hoàn tác Check-in hoặc huỷ đơn tạm giữ của người khác. Không ghi số giấy tờ / điện thoại.» (R-06-08-22).
- **Chân**: «Đóng» (đổi từ «Huỷ bỏ» — A6-1) · «Huỷ phòng ‹mã›» (`danger`, không nhận focus) / «Đánh dấu khách không đến» (`accent`). M3 nhắc «Phí huỷ đã ghi, phòng chưa huỷ» giữ nguyên (nút chính «Ở lại»).
- **Tab**: Phí huỷ → Ghi vào → Trang → Ghi phí huỷ → Lý do → ⟳ → Mở Folio → Đóng → Huỷ phòng.
- **Mức hộp: CAO** (A6-1…4).

### A7 — Hoàn tác Check-in / Check-out / Huỷ-NoShow (`undo/`, F-06-10, F-06-14, F-06-15)

**1. Hiện trạng.** `dialog-md`. Đầu «Hoàn tác Check-in phòng 201» / «… Huỷ / Khách không đến phòng 201». Thân: nút Làm mới (khi chặn / tải lại được) ở ĐẦU thân; hộp vàng hậu quả (câu dài theo loại); `ct-info` table 2 cột nhãn 160 (Mã đặt phòng · «Phòng · ngày nhận → ngày trả» «201 · 2026-11-14 → 2026-11-16» · Giờ vào / rời thực «2026-11-14 09:05» · Ngày HT «2026-11-14»); mỗi cảnh báo một hộp; ô Lý do + ghi chú dưới ô «Bắt buộc, tối đa 500 ký tự. Không ghi…»; dòng lỗi xám. Chân: «Đóng» · «Xác nhận hoàn tác» (ĐỎ) hoặc (chặn) «Làm mới phòng trống».

**2. Lỗi.**

| # | Loại | Lỗi | Chỗ | Mức |
|---|---|---|---|---|
| A7-1 | c | `dialog-md` + ct-info 2 cột nhãn 160 ⇒ cột giá trị ≈ 60 px, «201 · 2026-11-14 → 2026-11-16» gãy 3–4 dòng | `undo/…html:24` | cao |
| A7-2 | a | Ngày dạng ISO («2026-11-14», «2026-11-14 09:05») — mọi hộp khác dd/MM/yyyy | `undo/…ts:96-102` | vừa |
| A7-3 | a | Thiếu «Còn hạn hoàn tác tới hh:mm (n phút)» dù có `statusChangedAt` + `undoWithinMinutes` (UI-06-10-4) và «Đang ở → Đã đặt» (F-06-10 M2 (2)); F-06-15 thiếu «Loại cũ» | `undo/…ts:97-103` | vừa |
| A7-4 | b | Nút chính tô `danger` — đặc tả: «nút chính, không phải nút nguy hiểm» (F-06-10 M2, F-06-14 M1) | `undo/…html:42` | vừa |
| A7-5 | c | Nút Làm mới ở HAI chỗ (đầu thân + chân) khi chặn; chữ nút «Làm mới phòng trống» sai nghĩa (mượn khoá Xếp phòng) | `undo/…html:10-12,43-46` | vừa |
| A7-6 | a | Chặn `CON_PHI_HUY` / tiền giờ: không có nút «Mở Folio» (F-06-14 (3), F-06-15 (4)) | `undo/…html:19-20` | vừa |
| A7-7 | a | Tiêu đề Huỷ / NoShow gộp «Huỷ / Khách không đến» — không nói rõ loại cũ (DTO có `status`) | `undo/…ts:65`, `vi.json undo.title.UndoCancel` | vừa |
| A7-8 | b | Ghi chú dưới ô thay dấu * + bộ đếm + tooltip (Y1); dòng lỗi xám (C3) | `undo/…html:30,33-35` | vừa |

**3. Thiết kế đề xuất — `dialog-md`.**

```
┌ ↶ Hoàn tác Check-in phòng 201?                                  ✕ ┐
│ ⚠ Phòng-đơn trở lại Đã đặt: xoá giờ vào thực, giữ phòng, giá và   │ g-note--warn (hậu quả theo loại)
│   khách. Tiền phòng / dịch vụ đã ghi phải huỷ ở Folio trước.       │
│ Phòng        201 · Deluxe                                         │ ct-info table 1 cột, dense, 96px
│ Lưu trú      14/11 → 16/11 · 2 đêm                                 │
│ Đơn          BK-2026-00017                                         │
│ Trạng thái   Đang ở → Đã đặt                                       │
│ Check-in lúc 14/11 09:05 · còn hạn tới 09:20 (15 phút)            │ pill warn khi < 5 phút [AI-PROPOSED]
│ Ngày HT      14/11/2026                                            │
│ ⚠ Cần lưu ý (1): Vượt 1 phòng trống                               │ MỘT g-note--warn (chỉ khi có)
│ Lý do hoàn tác* ⓘ [Check-in nhầm phòng                    ] 18/500 │
│                                    Đóng     (↶ Hoàn tác Check-in)  │ primary, KHÔNG danger
└────────────────────────────────────────────────────────────────────┘
```
- **Theo loại**: Check-out ⇒ mục «Check-out lúc», «Ngày trả hiện tại»; Huỷ / NoShow ⇒ mục «Loại cũ: Huỷ phòng | Khách không đến», «Phòng: 201 | Chưa gán phòng»; tiêu đề «Hoàn tác Huỷ phòng 201?» / «Hoàn tác Khách không đến phòng 201?» theo `status` (A7-7).
- **Chặn**: trạng thái CHẶN (C1): `g-note--error` nguyên văn + nút `outlined` «Mở Folio» (khi `blockCode` thuộc phí huỷ / tiền giờ / giao dịch — dùng `openFolioOf`, quay về tự đọc lại) + ⟳ «Tải lại» MỘT chỗ ở chân; chân «Đóng» · «Tải lại».
- **Lý do**: `required`, `maxLength 500` + bộ đếm, `labelTooltip` «Không ghi số giấy tờ hay số điện thoại của khách» (bỏ `[note]`).
- **Tab**: Lý do (con trỏ đầu — ô duy nhất) → Đóng → Hoàn tác.
- **Mức hộp: CAO** (A7-1) — còn lại vừa.

### A8 — Thao tác hàng loạt (`batch/reservation-batch-form`, F-06-11 M2) — 6 loại × 3 bước

**1. Hiện trạng.** `dialog-xl`. Đầu «‹loại› — ‹n› dòng — đơn BK…». Bước Tham số: hộp vàng (icon info) câu giới thiệu; tham số theo loại (Check-out: ô giờ + ghi chú dưới ô + textarea lý do sửa giờ LUÔN hiện; Đổi ngày trả: một ô ngày nửa hàng; Thêm nhiều phòng: 8 ô 2 hàng × 4 + nút chữ «Thêm dòng» + chữ lỗi xám + bảng dòng 4 cột); ô «Lý do chung» (+ ghi chú dưới ô). KHÔNG có danh sách phòng đã chọn. Bước Xem trước: hộp «tham số đã đổi»; dòng chữ «Hợp lệ n · Cảnh báo n · Chặn n · Bỏ qua n»; ô «Phí huỷ áp cho mọi dòng» + nút; bảng 7–8 cột (Dòng · Mã phòng-đơn · Phòng · Mức (chữ) · Mã (thô) · Nội dung · Số dư bill · Phí huỷ ô nhập); DƯỚI bảng: hộp cảnh báo gộp + ô tick «Tôi đã đọc n cảnh báo»; dòng lỗi xám. Chân: Đóng · (Sửa tham số) · «Xem trước» (nút CHỮ) · «Xác nhận và chạy». Bước Kết quả: bảng kết quả chung (A9) + Làm mới · Tiếp tục · Thử lại.

**2. Lỗi.**

| # | Loại | Lỗi | Chỗ | Mức |
|---|---|---|---|---|
| A8-1 | a | Bước Tham số (Check-in, Check-out, Huỷ, NoShow, Đổi ngày trả) KHÔNG hiện phòng nào đã chọn — chỉ câu giới thiệu; người dùng không kiểm được tập dòng trước khi xem trước (Y10) | `batch/…form.html:18-19` | cao |
| A8-2 | c | Bước 1 không có nút chính (Xem trước là nút chữ); bước 2 vẫn còn «Xem trước» cạnh «Xác nhận và chạy» ⇒ hai hành động ngang hàng, không rõ bước tiếp | `batch/…form.html:133-136` | cao |
| A8-3 | a | Không có dải bước «1 Tham số › 2 Xem trước › 3 Kết quả» và «Đã chọn N · tối đa CF-10 · Ngày HT» (F-06-11 M2) | `batch/…form.html` | vừa |
| A8-4 | a | Khối «cần xác nhận» + ô «Tôi đã đọc» nằm DƯỚI bảng (M2: đầu bảng) ⇒ cuộn hết bảng mới thấy vì sao nút khoá | `batch/…form.html:113-119` | vừa |
| A8-5 | c | Bảng xem trước: Mức là chữ thường (không pill), Mã thô, cột mã nội bộ phòng-đơn; thiếu Loại phòng (M2) | `batch/…form.html:84-110` | vừa |
| A8-6 | a | Thêm nhiều phòng: ngày mặc định theo NGÀY HỆ THỐNG (M2: theo đơn), Người lớn trống (M2: điền sẵn); lỗi dòng là chữ xám cạnh nút (Y2); bảng dòng thiếu cột người / bữa sáng; không sửa dòng | `batch/…form.ts:142-143`, `html:42-58` | vừa |
| A8-7 | c | Check-out lô: ô «Lý do sửa giờ» LUÔN hiện (M2: chỉ khi giờ khác mặc định); ghi chú dưới ô giờ (Y1, Y4) | `batch/…form.html:21-24` | vừa |
| A8-8 | c | «Phí huỷ áp cho mọi dòng» là `ct-field` trong `g-cluster` lơ lửng trên bảng — nhập phụ nên là popup nhỏ (Y5) | `batch/…form.html:72-75` | vừa |
| A8-9 | c | Câu giới thiệu dùng `g-note--warn` icon info (Y3); dòng lỗi xám (C3) | `batch/…form.html:19,120-122` | thấp |
| A8-10 | c | Tiêu đề «Huỷ — 3 dòng — đơn BK…» («dòng» là từ của máy) | `vi.json batch.title` | thấp |
| A8-11 | b | `dialog-xl` (M2: `2xl`) | `detail:1388` | thấp (giữ xl — hỏi Q3) |

**3. Thiết kế đề xuất — `dialog-xl`, nội dung theo bước, khung cố định.**

```
┌ ☑ Huỷ 3 phòng — đơn BK-2026-00800                                                     ✕ ┐
│ (1) Tham số  ›  (2) Xem trước  ›  3 Kết quả           Đã chọn 3 / tối đa 50 · Ngày HT 21/11 │ .g-cluster--between: .g-badge đánh số | ct-info inline
│ ── BƯỚC 1 ────────────────────────────────────────────────────────────────────────────── │
│ ▣ Phòng đã chọn (3)                                                                      │ g-simple-table dense (chỉ đọc)
│   Phòng │ Loại     │ Lưu trú              │ Trạng thái │ Khách đại diện                    │
│   301   │ Deluxe   │ 21/11 → 23/11 · 2 đêm│ (Đã đặt)   │ Nguyễn Văn A                      │
│ Lý do chung* ⓘ [Khách đổi lịch                                         ] 15/500          │ (* khi ≥ 2 dòng)
│                                                          Đóng       (Xem trước ›)        │
│ ── BƯỚC 2 ────────────────────────────────────────────────────────────────────────────── │
│ (Hợp lệ 1) (Cảnh báo 1) (Chặn 1) (Bỏ qua 0)                                              │ pill g-status
│ ⚠ Cần xác nhận (2): • 302 rời sớm … • Vượt 1 phòng trống                                 │ MỘT g-note--warn ĐẦU bảng
│   ☐ Tôi đã đọc 2 cảnh báo                                                                │   ô tick trong note
│   STT │ Phòng │ Loại   │ Kết quả   │ Chi tiết                        │ Số dư    │ Phí huỷ [✎ Áp cho mọi dòng] │
│   1   │ 301   │ Deluxe │ (Hợp lệ)  │ Cọc −500.000 ở trang 1          │ −500.000 │ [200.000]   │
│   2   │ 302   │ Deluxe │ (Chặn)    │ Trang 1 còn +100.000 · SO_DU_BILL│ +100.000│  —          │
│ Lý do chung* ⓘ [Khách đổi lịch                                         ]                 │
│                                   ‹ Sửa tham số     Đóng     (Chạy 1 dòng)               │
└───────────────────────────────────────────────────────────────────────────────────────────┘
```
- **Dải bước** (mọi bước, hàng đầu thân): ba mục `.g-badge` đánh số + chữ (bước hiện tại `g-badge--primary` + chữ đậm; đã qua: muted; chưa tới: viền) nối bằng «›» — khuôn `form/form-group-numbered`, KHÔNG `mat-stepper` (UI-06-11-1); phải: «Đã chọn N / tối đa CF-10 · Ngày HT» (`ct-info inline dense`). Lõi chưa có dải bước gọn ⇒ PL-3.
- **Bước 1 theo loại** (ô đầu = ô quan trọng nhất — Y9):
  - Check-in · Huỷ · NoShow · Check-out · Đổi ngày trả: bảng «Phòng đã chọn» (chỉ đọc; dữ liệu `data.rooms` lọc theo `roomIds`, không gọi API) + tham số: Check-out: «Giờ rời thực chung» ⓘ (mặc định giờ máy chủ; trống = giờ máy chủ lúc chạy) + «Lý do sửa giờ*» CÙNG hàng, ẩn đến khi đổi giờ; Đổi ngày trả: «Ngày trả mới*» (`minDate` = ngày HT + 1 — Y8) + Lý do; Huỷ / NoShow: «Lý do chung» (* khi ≥ 2 dòng, tooltip «Một lý do cho cả lô; không ghi số giấy tờ / điện thoại»). Câu giới thiệu theo loại chuyển thành `labelTooltip` trên tiêu đề «Phòng đã chọn» (Y1/Y3).
  - Thêm nhiều phòng: một thẻ nhập dòng `section.g-card.g-fg` — hàng 1 `.g-form-row--4`: Loại phòng* (select, có danh sách ngay) · Số lượng* (`ct-stepper size="sm"`) · cặp Nhận* → Trả* một hàng (`.g-pair`, như Tạo đơn #17); hàng 2: Người lớn · Trẻ em · Em bé (`ct-stepper`) · Bữa sáng (công tắc) · nút `outlined` «+ Thêm dòng» canh đáy. Mặc định: ngày nhận / trả theo đơn, Người lớn = số khách / phòng của đơn (M2) [NEEDS CONFIRMATION: nguồn «GuestNumber» ở `ReservationFormContextDTO` / đơn]. Lỗi dòng trên ĐÚNG ô (validator), không chữ xám. Bảng dòng đủ cột (Loại · SL · Lưu trú · NL/TE/EB · Bữa sáng · 🗑 icon-only); dải «Đơn có M phòng, còn thêm tối đa K».
- **Bước 2**: hàng pill đếm theo mức (bấm pill = lọc bảng [AI-PROPOSED]) → MỘT `g-note--warn` «Cần xác nhận (n)» gom `preview.warnings` + ô tick «Tôi đã đọc n cảnh báo» TRONG note (M2) → `g-simple-table dense fixed` cột STT 48 · Phòng 72 · Loại 120 · Kết quả 104 (pill) · Chi tiết (còn lại; câu + mã muted cuối) · Số dư bill 120 (phải) · Phí huỷ 150 (chỉ Huỷ / NoShow có quyền; `ct-money input-sm`) → Lý do chung (chỉnh được, không làm cũ xem trước). «Áp cho mọi dòng» = nút ✎ ở tiêu đề cột Phí huỷ mở hộp nhỏ `dialog-sm` (một ô tiền + «Áp dụng») (Y5). «Tham số đã đổi» ⇒ nút chính đổi thành «Xem trước lại» (không hộp vàng riêng).
- **Chân theo bước**: B1 «Đóng» · «Xem trước ›» (CHÍNH). B2 «‹ Sửa tham số» (text, trái cụm) · «Đóng» · «Chạy n dòng» (CHÍNH; n = `runnableCount`) hoặc «Xem trước lại» khi cũ. B3 «Sao chép danh sách lỗi» · «Thử lại n dòng lỗi» · «Tiếp tục» · «Đóng» (CHÍNH khi lô đã kết thúc).
- **Tab**: dải bước không nhận Tab → ô đầu của bước → bảng (ô trong dòng) → Lý do → nút.
- **Mức hộp: CAO** (A8-1, A8-2).

### A9 — Kết quả lô (dùng chung) + Nhật ký lô

| # | Loại | Lỗi | Chỗ | Mức |
|---|---|---|---|---|
| A9-1 | a | Cột «Khách đã gán» hiện MÃ khách (`customerId`) thay họ tên | `batch/…result.html:32` | vừa |
| A9-2 | a | Thiếu «Sao chép danh sách lỗi», thanh tiến độ «đã xử lý X/Y» khi đang chạy, nút «Mở khách trong phòng» ở dòng `THIEU_GIAY_TO` (M2 bước 3) | `batch/…result.html` | vừa |
| A9-3 | c | Tổng là chuỗi «Đã xử lý n · Bỏ qua n · …» + huy hiệu trạng thái; kết quả từng dòng là chữ (không pill); cột Mã thô; cột mã nội bộ phòng-đơn | `batch/…result.html:3-5,16-30` | vừa |
| A9-4 | c | `batch/reservation-batch-log.*` KHÔNG còn được dùng ở đâu (tab Lịch sử ở `detail/` đã thay) — mã chết | grep `app-reservation-batch-log` = 0 chỗ dùng | thấp |

**Đề xuất.** Tổng = hàng pill (Đã xử lý success · Bỏ qua neutral · Chờ quyết định info · Lỗi error · Chưa xử lý neutral) + `mat-progress-bar` xác định «X/Y» khi lô `Running` (lõi `progress/progress-bar-determinate`; tiến độ cần đọc lại trạng thái lô định kỳ — UI-06-11-7 «chưa kiểm») · bảng `g-simple-table dense fixed`: STT · Phòng · Kết quả (pill) · Chi tiết (câu + mã muted) · Phí huỷ đã ghi / Khách đã gán (họ tên — BE trả thêm `customerName`, mục 6) · Tác vụ (nút sm «Mở khách trong phòng», «Xếp tay»). «Sao chép danh sách lỗi» ở chân (không chép số giấy tờ). Nhật ký lô: XOÁ thành phần mồ côi hoặc để agent `detail/` quyết (đề xuất xoá — tab Lịch sử đã có). **Mức: VỪA.**

---

## 4. Bảng tổng hợp ưu tiên

| Ưu tiên | Mục | Một dòng |
|---|---|---|
| 1 | A6-1 | «Huỷ bỏ» cạnh «Huỷ phòng» — đổi nút phụ thành «Đóng» (sửa một khoá i18n, rủi ro bấm nhầm phá huỷ) |
| 2 | A6-2 | NoShow trước ngày nhận: nút chính đang MỞ ⇒ trạng thái chặn |
| 3 | A5-2, A5-1 | Check-out: rời sớm + tổng tiền phải thấy TỪ ĐẦU; kết luận đủ / chưa đủ điều kiện |
| 4 | A1-1, A1-2 | Xếp phòng: ngữ cảnh + chế độ đổi phòng đã xếp (mặc định phòng hiện tại) |
| 5 | A4-1, A4-2 | Check-in: đối tượng + hậu quả; lối «Mở khách trong phòng» khi chặn |
| 6 | A3-1, A3-2 | Đổi phòng: Cách tính giá chỉ khi áp dụng; bỏ dòng lỗi xám |
| 7 | A6-3, A6-4 | Huỷ: các bước + cọc / tổng |
| 8 | A8-1, A8-2 | Lô: hiện phòng đã chọn; nút chính rõ theo bước |
| 9 | A2-1…3 | Gợi ý: cột loại phòng, dòng thiếu phòng có lối ra, không nhảy dòng |
| 10 | A7-1 | Hoàn tác: ct-info 1 cột (đang gãy chữ) |
| 11 | C1–C8 | Khuôn chung (ngữ cảnh, thông báo gộp, chân hộp, ngày giờ) — làm cùng lượt với từng hộp |
| 12 | còn lại | mức vừa / thấp theo bảng từng hộp |

**Đếm**: 9 khu vực (8 hộp + phần kết quả / nhật ký lô dùng chung); chế độ đã xét: Xếp lần đầu / đổi phòng đã xếp · Gợi ý / Kết quả · Check-in chặn / đạt · Check-out thường / rời sớm / 0 đêm · Huỷ / NoShow · Hoàn tác Check-in / Check-out / Huỷ-NoShow · Lô 3 bước × 6 loại. **77 mục lỗi: 18 cao · 47 vừa · 12 thấp** (A1 10 · A2 10 · A3 9 · A4 7 · A5 9 · A6 9 · A7 8 · A8 11 · A9 4).

## 5. GAP / dữ liệu còn thiếu (không chặn bản đề xuất — làm vòng bằng phương án tạm đã ghi)

| Mã | Thiếu | Nơi cần | Tạm hôm nay |
|---|---|---|---|
| G1 | `bookingReference`, `ordererFullName` truyền vào hộp Xếp phòng, Check-in | `detail:1196`, `detail:1205` (FE, agent `detail/`) | tiêu đề dùng mã phòng / loại phòng |
| G2 | Tồn VW-02 (có thể âm) cho «Còn n phòng trống» | BE `GetEmptyRooms` | đếm số phòng trong danh sách |
| G3 | `roomTypeId` / tên loại của phòng trống khi đổi phòng | BE `GetMoveRooms` (ui-debt) | Cách tính giá hiện khi đã chọn phòng + tooltip |
| G4 | Trường Khoá phòng cũ ở `ChangeRoomCommand` | BE (ui-debt) | không dựng nhóm |
| G5 | Tiền phòng theo đêm / `ROOM_HOUR`, giờ chuẩn trả, mốc buồng phòng, tiền giờ nhập tay | BE `GetCheckOutPrecheck` (F-06-07 M2 (3)(5)(7)) | khối tiền chỉ có bill + vướng |
| G6 | Tên loại phòng ở dòng gợi ý | FE: hộp đơn truyền `rooms` vào hộp Gợi ý (`detail:1397`) | — |
| G7 | Họ tên khách đã gán ở kết quả lô nhập | BE `BatchItemDTO.customerName` | ẩn cột thay vì hiện mã |
| G8 | Đóng hộp Check-in với kết quả «mở khách trong phòng» | FE `detail/` (nhận kết quả, chọn phòng-đơn, mở khu khách) | nút đóng hộp + toast hướng dẫn |

## 6. Việc áp dụng (cho `/vibe` SAU khi dev chốt — KHÔNG áp ở lượt này)

| Tệp | Thay đổi | Cách làm (lõi) | Rủi ro |
|---|---|---|---|
| `reservation.ui.util.ts` | + `roomFacts(room, extra)` → `CtInfoOption[]`; + `formatStay(in, out, nights)` | `formatDateTime` lõi | thấp — hàm thuần, thêm test |
| `assign/*` | A1 toàn bộ: form + `ct-field select` required, ngữ cảnh, ⟳ ở đầu nhóm, mặc định phòng hiện tại, khoá khi trùng, giữ chỗ ô khi tải / rỗng | `ct-field`, `ct-info`, `form-group-action` | vừa — đổi từ ngModel sang FormControl |
| `auto-assign/*` | A2: bảng `g-simple-table`, cột cố định, ô chọn luôn có, pill ghi chú, dòng thiếu phòng + «Xếp tay», hộp xác nhận nêu số + hậu quả, xl | `g-simple-table`, `g-status` | vừa |
| `move/*` | A3: hàng 2 cột Phòng mới · Cách tính giá, bỏ `errorKey` dòng xám, ghi chú nổi chưa sạch, tooltip | `.g-form-row--2`, `labelTooltip` | thấp |
| `check-in/*` | A4: hai trạng thái, ngữ cảnh, hậu quả, MỘT note cảnh báo, bảng khách, md | `g-simple-table`, `g-meta-list` | vừa |
| `check-out/*` | A5: một bước, khối tiền tổng + pill, ô cùng hàng, bỏ bước hai, lg | `g-simple-table`, `g-note`, `.g-form-row--2` | CAO — đổi luồng (chờ Q1); test hành vi lệnh `buildCheckOut` giữ nguyên |
| `cancel/*` | A6: chặn NoShow, khối tiền + cọc, các bước, lỗi trên ô phí, «Đóng» | `g-meta-list`, validator mang câu | vừa — đường ghi tiền: giữ `feeIssue` / `readMoney` (lessons #18), thêm test `errorKey` NoShow |
| `undo/*` | A7: ct-info 1 cột, ngày dd/MM, hạn hoàn tác, nút primary, Mở Folio, một nút Tải lại | `ct-info`, `openFolioOf` | thấp |
| `batch/*form*` | A8: dải bước, bảng phòng đã chọn, nút chính theo bước, note đầu bảng, popup «Áp cho mọi dòng», Thêm nhiều phòng đủ cột | `.g-badge`, `g-simple-table`, `ct-stepper`, `.g-pair` | vừa |
| `batch/*result*` | A9: pill, tiến độ, sao chép lỗi | `mat-progress-bar`, `g-status` | thấp |
| `batch/*log*` | xoá (mồ côi) hoặc giữ — dev / agent `detail/` quyết | — | thấp |
| `i18n/vi.json`, `en.json` | tiêu đề / nút / tooltip mới; «Huỷ» thống nhất; bỏ khoá `*.err.*` dòng xám khi chuyển thành lỗi ô | — | thấp — test i18n đủ khoá |
| `detail/` (agent khác) | truyền `bookingReference` / `ordererFullName` / `rooms`; nhận kết quả «mở khách»; cỡ: check-in md, check-out lg, auto-assign xl | — | phối hợp — không sửa ở lượt này |
| `screens.yaml` | cỡ hộp theo C8 (spec-update) | — | thấp |

## 7. Câu hỏi cho dev (mỗi câu có mặc định ĐÃ áp trong bản này)

| Mã | Câu hỏi | Mặc định đã áp | Phương án khác (hệ quả) |
|---|---|---|---|
| Q1 | Check-out rời sớm: gộp vào MỘT bước (hậu quả + ô lý do hiện ngay khi mở) thay hai bước UI-06-07-2? | Gộp — `precheck` đã biết rời sớm lúc mở | Giữ hai bước (đặc tả đã duyệt mặc định): người dùng chỉ thấy cắt đêm sau khi bấm |
| Q2 | Từ ngữ: bỏ mã nội bộ phòng-đơn khỏi tiêu đề / bảng (dùng «phòng 201 · Deluxe · ngày») và thống nhất chính tả «Huỷ» | Có cả hai | Giữ «phòng-đơn #4512» (đúng chữ SRS, khó nhận dòng) |
| Q3 | Cỡ hộp: Check-in md (đang lg) · Check-out lg (đang xl, đặc tả xl) · Gợi ý xl (đang lg) · Lô giữ xl (đặc tả 2xl) | Như bảng C8 | Giữ cỡ đặc tả: Check-out / Lô rộng hơn, bước tham số lô trống nhiều |
| Q4 | Nút chính hộp Huỷ / NoShow: nút đóng đổi «Huỷ bỏ» → «Đóng» | Đổi | Giữ «Huỷ bỏ» (đặc tả UI-06-08-3) — rủi ro bấm nhầm |
| Q5 | Hộp Huỷ: thay câu hướng dẫn bằng danh sách 3 bước có trạng thái (Ghi phí › Thu / hoàn ở Folio › Huỷ) | Có | Giữ câu hướng dẫn (ít chỗ hơn) |
| Q6 | Lô — bước Tham số hiện bảng «Phòng đã chọn» (chỉ đọc) | Có | Chỉ câu giới thiệu như hiện tại |
| Q7 | Gợi ý xếp phòng: ô chọn phòng LUÔN hiện trong dòng (nạp danh sách khi mở ô) thay nút «Sửa tay» | Luôn hiện (cột cố định 220) | Giữ ✎ «Sửa tay» (thêm một bấm mỗi dòng) |

## 8. Đề xuất nâng lên lõi (điều phối ghi `_pending`; không chặn màn)

| Mã | Đề xuất | Vì sao | Dùng lại | Hôm nay |
|---|---|---|---|---|
| PL-1 | `ct-field type="select"` có NHÓM lựa chọn (tiêu đề nhóm) + mẫu lựa chọn (mã đậm · chữ phụ · pill trạng thái) | chọn phòng (Xếp, Đổi, Gợi ý), chọn phòng trống ở màn sơ đồ phòng MOD-05 | PMS mọi ô chọn phòng | hậu tố chữ «· thông nhau», sắp thông nhau trước |
| PL-2 | `[warning]` (cảnh báo không chặn dưới ô) cho ô CHỌN / ngày (hiện chỉ ô chữ — CHANGELOG 12-03 mục 13) | «phòng chưa sạch», «ngày trả quá xa» | PMS, mọi FE | ghi chú nổi `.g-field__note--float` tông warn [chưa kiểm ghép lớp] |
| PL-3 | Dải bước gọn trong hộp (`g-step-strip`: số · nhãn · trạng thái, không nội dung) | hộp nhiều bước không dùng `mat-stepper` (lô, gợi ý, nhập khách — UI-06-11-1, UI-02-05-4) | PMS F-06-11/12/13, F-02-05 | `.g-badge` đánh số + «›» trong `.g-cluster` |
| PL-4 | `g-meta-list__row--success` | danh sách bước / kiểm tra có bước «đã xong» | mọi checklist | icon `check_circle` + muted |
| PL-5 | Khuôn «hộp xác nhận nhiều khối» (hậu quả · đối tượng · khối tiền · cảnh báo gộp · ô nhập) như component lõi có slot | 6 hộp PMS cùng dựng tay một khuôn; `confirmWithNote` chỉ có một ô | mọi app có thao tác trạng thái | template theo C1 |

## 9. Tự kiểm

- Mỗi hộp đối chiếu Y1–Y11: các thiết kế ở mục 3 không còn dòng ghi chú dưới ô (đổi thành `labelTooltip`), không dòng lỗi xám, mỗi loại thông báo MỘT hộp, ô phụ thuộc cùng hàng và ẩn khi không áp dụng, ô chọn có danh sách ngay (riêng ô Phòng trong dòng gợi ý: nạp khi mở — Q7), ngày theo ngày HT (minDate Đổi ngày trả, Thêm nhiều phòng), ô quan trọng nhất đầu, ngữ cảnh + tiền thấy trong hộp.
- Luật lõi đã đối chiếu: form-dialog «Khung chuẩn» (cỡ ↔ cột, `dialog-sm` chỉ cho xác nhận), E4 (không dòng phụ ở đầu hộp — dải đếm của Gợi ý / Lô là `ct-info` trong thân), E6 (nhịp 24, `labelTooltip`), E7 (cặp ngày một hàng — Thêm nhiều phòng `.g-pair`; công tắc đứng trước ô phụ thuộc), E8 (select có nhãn cho Cách tính giá), C30 (nhóm có tiêu đề + icon chỉ khi ≥ 2 nhóm nghĩa), confirm.md (thứ tự hậu quả → đối tượng → ô nhập; danger không nhận focus; không lặp câu hỏi của tiêu đề).
- Ví dụ doc-v3 dẫn ở mỗi khối đều tồn tại (đã `ls` / đọc): `dialog/dialog-bespoke`, `dialog-parts/dialog-parts-size`, `ct-info/ct-info-layouts`, `cards/cards-note`, `form/form-group-icon`, `form/form-group-action`, `form/form-group-numbered`, `form/form-group-pair`, `table/simple-table-rows`, `table/table-plain`, `lists/lists-meta-list`, `ct-misc/ct-misc-stepper`, `progress/progress-bar-determinate`, `states/states-lifecycle`.
- KHÔNG đổi quy tắc nghiệp vụ, tên trường, quyền, lệnh; các điểm lệch đặc tả giao diện đã duyệt (UI-06-07-2 gộp bước, cỡ hộp, nhãn «Đóng») nằm ở mục 7 chờ dev.
- Chưa kiểm trên trình duyệt: lớp ghép `g-field__note--float` + tông warn; `g-card` / ct-info trong `dialog-md`; ô chọn trong ô `g-simple-table` cỡ sm; sự kiện «mở danh sách» của `ct-select-for-storage`.
