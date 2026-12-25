# Nợ UI/UX — Reservation (đợt 1)

DEV CHỐT 7 (A-104): màn phức tạp ⇒ HOÃN UI/UX; dựng bằng `ux/kinds` + control có sẵn, KHÔNG CSS riêng. Nợ:

| Mã | Màn | Nợ |
|---|---|---|
| UI-06-01-1 | M2 hộp đơn | khung `master-detail-dialog` fullscreen chưa có mẫu biên dịch sống — dùng `g-form-sections` + bảng con; bốn khối I–IV |
| UI-06-02-2 | M5 form tạo | ĐÃ ĐỔI 2026-12-03 «Bản 2» (canvas dev duyệt, decisions #75): khối có viền `.g-card.g-fg` hai cột `.g-sidebar`; bảng `g-simple-table` ô số `.input-sm`. Còn nợ lõi: bộ chọn «− n +», lưới «ô | chip | ô», `[rowTone]`, dòng mở rộng (giá tay dưới bảng), dòng phụ của `g-dialog-header` |
| UI-06-02-6 | M5 form tạo | **ĐÓNG 2026-12-24 (D10)** — hết nhóm nút: «Thuê theo giờ» là công tắc; chưa gán dịch vụ giờ ⇒ bật bị trả về thuê ngày, công tắc tự tắt, tooltip nhãn «(chưa cấu hình)». (Trước đó: GAP lõi — ct-choice-group chưa khoá TỪNG nút) |
| UI-06-02-7 | M5 form tạo | (GAP lõi) ct-field type="select-api" chưa chuyển `placeholder` / `filteredOptions` ⇒ ô Đối tác dùng thẳng ct-select-for-api; nút −/+ đã bỏ (↑/↓ của ô số, trần = thuộc tính `max`) |
| UI-06-02-8 | M5 form tạo | (GAP lõi) chưa có ô tự hoàn thành nhập tự do + tìm API ⇒ «một ô tìm người đặt» làm bằng gợi ý hồ sơ (≤ 3 nút) dưới ô Họ tên / Điện thoại; ô lọc lưới `findSelectApi` chưa có danh sách ban đầu |
| UI-06-02-9 | M5 form tạo | (chờ BE) chưa đọc được đối tác / nguồn khách MẶC ĐỊNH («Khách lẻ» — Partner.IsDefault) và thanh toán mặc định ⇒ để trống, bắt buộc chọn; bậc giờ của bảng giá giờ chưa có API ⇒ ô Số giờ nguyên |
| UI-06-05-6 | M13 xác nhận Check-in | cần ô tick theo TỪNG khách — hộp lõi `confirmWithNote` không đủ ⇒ hộp tự dựng |
| UI-06-09-x | M21–M28 khách trong phòng | banner khách hạng cao, hộp trùng hồ sơ (M24) |
| — | Số dư Folio | cột «Số dư Folio» chờ MOD-08 (#31): BE trả null ⇒ cột ẨN ở bảng phòng-đơn (decisions #18, A-146) — hiện lại khi có số |

## Lượt FE 1 (2026-11-30) — đã dựng / chưa dựng

| Màn | Trạng thái |
|---|---|
| M1 danh sách đơn (lọc Trạng thái · Tìm kiếm · Ngày nhận / trả · Đối tác, dải tạm giữ quá hạn) | ✔ `features/main/reservation/reservation.component` |
| M2 hộp đơn (bốn khối, banner hạng cao, lược đồ giá, khách CHỈ XEM) | ✔ `detail/` (bảng HTML thường — chưa có khung master-detail fullscreen, UI-06-01-1) |
| M7 xếp phòng | ✔ `assign/` |
| M12 + M13 Check-in (chặn, cảnh báo, ô tick đồng ý theo khách) | ✔ `check-in/` |
| M4 xác nhận xuất + nút Xuất | ✔ ở hộp đơn (confirmWithNote, không bộ lọc riêng của bảng phòng-đơn; M3 bộ lọc nâng cao CHƯA) |
| M5 + M6 form tạo đơn, dòng loại phòng, giá nhập tay | ✔ `create/` — THIẾT KẾ LẠI 2026-12-03 (decisions #73): ① Thuê › ② bảng loại phòng › ③ Người đặt + Thanh toán › ④ thu gọn; chưa có ô giá theo từng đêm `ManualPrices` |
| M21–M28 ghi khách trong phòng | ✔ `guest/` (ứng viên trùng M24 hiện theo mã hồ sơ, chưa có họ tên / số giấy tờ ứng viên) |
| Nút «Thêm mới» ở danh sách | ✔ hiện, quyền Create |

## ĐỢT 2 (A-113) — HOÃN UI/UX (DEV CHỐT A-113 mục 9; luật bố cục lõi 7.2)

- UI-06-04-1: hộp Sửa đơn dùng chung hộp đơn M2 (một hộp xem + sửa) — lượt FE dựng form `ReservationEditForm` riêng mở từ khối I/II; ghép vào hộp đơn khi có mẫu `master-detail-dialog`.
- UI-06-04-2: ba hộp nhạy cảm (đổi nhóm / đối tác / loại phòng) cần hộp xác nhận nêu đêm đã có tiền phòng (câu cố định R-06-04-16) — dùng `confirmWithNote` của lõi; danh sách đêm dài ⇒ hộp tự dựng.
- UI-06-07-1: hộp Check-out (bảng bill còn số dư + giờ rời thực + công tắc Ra trong ngày nhận phòng + hộp rời sớm) tự dựng bằng control có sẵn.
- UI-06-08-1: hộp Huỷ / NoShow (bảng bill, ô Phí huỷ + nút Ghi phí huỷ, hộp «phí đã ghi nhưng chưa huỷ» R-06-08-15) tự dựng bằng control có sẵn.

## Lượt FE đợt 2 (2026-12-01) — đã dựng / còn nợ

| Màn | Trạng thái |
|---|---|
| F-06-04 sửa đơn + Xác nhận đặt phòng | ✔ `edit/` — form riêng dialog-lg (nợ UI-06-04-1: chưa sửa tại chỗ trong hộp đơn); hộp «đổi mã đặt phòng trực tuyến» = ConfirmationDialog lõi |
| F-06-04 M1 / M2 thêm + cập nhật phòng-đơn | ✔ `room/` (một component hai chế độ); ô Phòng tuỳ chọn khi thêm (UI-06-04-7) CHƯA — xếp sau ở F-06-03; giá tay, đổi RentalType, giờ vào thực HOÃN (decisions #32) |
| F-06-04 M3 / M4 ba hộp nhạy cảm | ✔ `sensitive/` — hậu quả câu cố định + ConfirmationDialog lõi; danh sách đêm đã có tiền phòng CHƯA liệt kê (nợ UI-06-04-2, máy chủ chặn NIGHT_HAS_CHARGE) |
| F-06-06 M2 / M3 đổi phòng + M4 lịch sử | ✔ `move/` + khối «Lịch sử đổi phòng» ở hộp đơn; nhóm «Khoá phòng cũ» KHÔNG dựng (ChangeRoomCommand chưa có trường); lựa chọn phòng chưa có loại phòng (ReservationEmptyRoomDTO thiếu); cột Người đổi hiện mã người dùng |
| F-06-07 M2 / M3 Check-out | ✔ `check-out/` — M3 rời sớm là bước hai trong cùng hộp; vướng GATE-03 đọc trước ở GetCheckOutPrecheck ⇒ khoá nút (phương án khác của UI-06-07-3); dòng «buồng phòng đã đánh dấu» và liên kết «Ghi tiền phòng» theo đêm CHƯA (chỉ nút Mở Folio) |
| F-06-08 M2 / M3 Huỷ / NoShow + phí huỷ | ✔ `cancel/` — phí huỷ lệnh riêng; Mở Folio chồng lên; nút NoShow dùng màu `accent` (g-button không có tông warn) |
| F-06-04 M2 đổi ngày trùng lịch phòng đã xếp (vòng sửa #28, Q1) | lối ra = mở Xếp phòng chồng lên (Booked) / hướng dẫn Đổi phòng (Checkin); NỢ: bước chọn phòng trống theo KHOẢNG NGÀY MỚI (GetEmptyRooms chỉ theo ngày đang lưu) |
| ĐỢT 3 F-06-10 / 14 / 15 hộp hoàn tác (A-127) | ✔ `undo/` — MỘT hộp tự dựng cho ba loại (UI-06-10-1); vướng xem trước từ GetUndoPrecheck khoá nút, máy chủ kiểm lại; toast «Xếp phòng» khi RoomId bị đặt trống (UI-06-15-3) CHƯA có nút mở thẳng Xếp phòng — chỉ câu cảnh báo; nút «Mở Folio» trong hộp hoàn tác KHÔNG dựng (đã có ở hộp đơn) |
| ĐỢT 4 F-06-11 hộp thao tác hàng loạt (A-137) | ✔ `batch/reservation-batch-form` (lượt FE 2026-12-01) — hộp tự dựng ba bước Tham số › Xem trước › Kết quả trong MỘT hộp (UI-06-11-1); bảng xem trước + ô Phí huỷ từng dòng + «Áp một số cho mọi dòng»; khối cảnh báo gộp + ô «Tôi đã đọc N cảnh báo»; nút Thử lại / Tiếp tục (hiện ngày cũ / mới) |
| ĐỢT 4 F-06-11 tab nhật ký lô | ✔ `batch/reservation-batch-log` — dựng là KHỐI cuối hộp đơn (hộp đơn chưa có tab — UI-06-01-1), LUÔN hiện kể cả đơn chỉ xem; chip trạng thái lô nhiều giá trị (binder dấu phẩy); bấm lô mở bước Kết quả của hộp lô |
| ĐỢT 4 F-06-12 hộp gợi ý xếp phòng | ✔ `auto-assign/` — sửa tay dòng bằng GetEmptyRooms của dòng; nhãn «thông nhau» tính lại theo phòng đang chọn (FE); chọn trùng phòng ⇒ khoá Áp dụng (máy chủ cũng chặn ROOM_DUPLICATE) |
| ĐỢT 4 F-06-13 hộp nhập danh sách khách | ✔ `import-guests/` — Nhập (chọn / thả tệp, Tải tệp mẫu CSV) › Xem trước (phân trang 100, lọc mức; số giấy tờ hiện nguyên văn, KHÔNG chép vào ô sao chép lỗi) › Chính sách trùng (bắt buộc) › Kết quả (Chờ quyết định tách khỏi Bỏ qua) |
| ĐỢT 4 D4 «Chọn tất cả N phòng khớp bộ lọc» (R-06-11-5) | NỢ: chưa có — chọn từng dòng (≤ CF-10) ở bảng phòng-đơn; máy chủ chưa nhận bộ lọc + số dòng mong đợi (decisions #49 / D4) |
| ĐỢT 4 nhãn «thông nhau» khi sửa tay (F-06-12) | [AI-PROPOSED] lấy cờ IsConnected của phòng trong GetEmptyRooms (phòng có phòng thông nhau trống), KHÔNG xét phòng của dòng cặp |
| ĐỢT 4 Thêm nhiều phòng | bảng dòng nhập một dòng mỗi lần (ô chung + «Thêm dòng»), không sửa dòng đã thêm (bỏ rồi thêm lại) |
| A-146 UI-06-02-5 tổng tách thuế phí (chốt 5) | NỢ: form tạo hiện «Tổng ước tính theo giá đang dùng (giá NET đã gồm thuế phí)» = tổng thô các đêm × số phòng; tổng TÁCH «chưa thuế phí / thuế phí / gồm thuế phí» cần BE trả VW-07 trong GetPriceQuote / ReservationFormContextDTO (backlog) — FE đổi nhãn khi có |
| A-146 hộp Sửa đơn — mục danh mục đã Ngừng | ✔ thanh toán / nguồn đặt phòng của đơn đã Ngừng hiện «… (Ngừng)» bị khoá; dùng `ct-select-for-storage disabledField="stopped"` trực tiếp vì `ct-field type="select"` CHƯA chuyển `disabledField` (phiếu lõi) |
| A-146 đổi nhóm nguồn khách | ô chọn nạp ≤ 20 nhóm đang Sử dụng (SearchPartnerGroups `key=''`) — khách sạn > 20 nhóm thì nhóm thứ 21+ chưa chọn được (chưa có ô tìm theo từ khoá cho ô `select`; `select-api` đòi gõ ≥ 2 ký tự) |
| A-146 bảng phòng-đơn | ✔ phân trang 100 / trang (nút Trước / Sau + «Trang n / m · tổng»); lô chọn qua nhiều trang (gộp dòng đã thấy); chưa có ô lọc của bảng phòng-đơn (Status / RoomType / Floor / Keyword của SearchRooms) |
| A-146 điền sẵn người đặt khi thêm khách | [AI-PROPOSED] GetById CHƯA trả cờ `ordererAnonymized` ⇒ FE lùi về so chữ thay thế «ĐÃ ẨN DANH» ở MỘT hàm (`ordererPrefillAllowed`); BE thêm cờ thì FE tự dùng cờ |
| A-146 cảnh báo tải lại cùng tệp nhập khách | ✔ nhớ tệp đã Áp dụng theo đơn trong PHIÊN (bộ nhớ trang, tên + dung lượng + lần sửa) — tải lại trang / máy khác không nhớ; máy chủ không nhận diện tệp lặp |

## Rà soát UX độc lập 2026-12-24 (cụm Đặt phòng) — nợ còn lại

| Mã | Nợ | Lý do chưa làm |
|---|---|---|
| UI-RV-1 | Ô lọc cột «Đối tác» (`findSelectApi`) mở ra RỖNG — chưa nạp sẵn danh sách | lõi chưa có `loadInitial` cho `findSelectApi` (`framework`); cột «Nhóm đối tác» đã nạp sẵn (S7). Máy chủ `SearchPartnerGroups` trả tối đa 20 nhóm — nhiều hơn thì bổ sung ô tìm (backlog) |
| UI-RV-2 | **ĐÓNG 2026-12-24 (R13-A)** — tiêu đề Excel danh sách đơn đã đổi «Tiền DV» / «Tiền thanh toán» (`BE/App.Api.PMS/Export/ReservationList/export.json:19-20`). (Trước đó: «Tổng tiền dịch vụ / Tổng tiền đã thu».) | `reservation-list.test.mjs` (ca đọc `export.json`, dòng 256-259) canh chữ mới |
| UI-RV-3 | Chữ «Tiền phòng» còn ở: tên dịch vụ cấu hình, tab «Tiền phòng hệ thống» của Folio, dòng trạng thái Check-out «Tiền phòng: đã ghi đủ …» | ngoài danh sách dev chốt 2026-12-24 — hỏi dev có đổi sang «Tiền DV» không |
| UI-RV-4 | **ĐÓNG 2026-12-24 (R13-A)** — bundle `assets/i18n-platform` đã dựng lại (`npm run i18n:build` do điều phối); `vi.json` + `en.json` có khoá mới của cụm A. (Trước đó: bundle CŨ so với nguồn.) | điều phối đã chạy; khoá kiểm: `reservation.label.roomRef`, `booking-status.chipOn`, `advanced-note.bulkDeactivate` |
