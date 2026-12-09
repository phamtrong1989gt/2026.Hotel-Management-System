# Review độc lập — hộp «Tạo đơn đặt phòng» (2026-12-04)

Người review: pt-rev (chỉ đọc, không tham gia dựng form). Yêu cầu dev: «rất buồn cười luôn, vui lòng review lại form tạo này».
Ảnh đã soi: `.local/ui-snap/20261204-0246/manage-quan-tri-2038-reservation-1920-them.jpg` (+ lượt 0216).
Tổng: **3 blocker · 9 major · 19 minor**. Test node create / deposit / form 52/52 xanh trong khi #2, #4, #5 vẫn còn ⇒ test chưa kiểm hành vi đủ (#12).

## Phát hiện (sắp theo mức)

| # | Mức | Loại | Tệp:dòng | Mô tả | Đề xuất |
|---|---|---|---|---|---|
| 1 | blocker | nghiệp vụ / quyền | create/…component.html:165-168 · BE ReservationService.Create.cs:340-348 | Ai có quyền Create cũng thấy ✎ và gửi `useManualPrice` (kể cả 0 đ); máy chủ không kiểm quyền (R-06-02-12 `M06-F02-SET_MANUAL_PRICE`, decisions #15 còn «chờ chốt»). Đường tiền. | Quyền `Reservation/SetManualPrice` (script SSO); BE từ chối khi thiếu quyền; FE ẩn ✎ theo quyền; test BE số dòng ghi = 0 |
| 2 | blocker | validate | …component.ts:496 · reservation.create.util.ts:455-459 | Ô Người kiểm 0–100 trên TỔNG người của dòng thay vì MỖI PHÒNG (R-06-02-26) ⇒ 26 phòng Family (104 người) bị chặn sai; stepper lại cho tới ≥ 99; test reservation-detail.test.mjs:757 khoá luật sai | ceil(guests / count) ≤ 100 (khớp rowsToDraftLines); sửa test |
| 3 | blocker | UI-gate | .local/ui-snap/…/report.md | 4 lỗi 404 LẶP LẠI ở vỏ ứng dụng (assets/i18n/vi.json, favicon.ico, img/back_login.jpg, img/users/default-user.jpg) — không ở hộp Tạo đơn | Sửa tài nguyên thiếu hoặc ghi chấp nhận có lý do |
| 4 | major | UI / lõi | …component.ts:513,523,528-533 · lõi ct-form-control-base.ts:83-88,132-136 | «Ô Người khoá khi Số phòng = 0» (dòng 40) KHÔNG chạy: `control.disable()` bị ct-* lõi `enable()` lại ở ngOnInit / ngOnChanges ⇒ ảnh vẫn bấm + được | Khoá qua `options.disabled` (đối tượng mới); test hành vi; chụp lại |
| 5 | major | validate | …component.ts:945-948 · util:402-405 | BE trả field CheckInTime / CheckOutTime / Lines / ManualPrice(Reason) — form không có control tên đó ⇒ rơi lên dải đầu hộp | Ánh xạ: CheckInTime→stayFrom; CheckOutTime→stayTo (giờ: stayHours); Lines[i]→ô Số phòng dòng; test |
| 6 | major | nghiệp vụ / validate | ts:691,947-948 · html:15-19,287-289 · BE Create.cs:152,158-163 | Dòng thiếu giá không báo trên dòng; Lưu ⇒ THIEU_GIA không field ⇒ hộp đỏ đầu hộp | Validator dòng «Chưa có giá — bấm ✎»; BE trả field Lines[i].Count |
| 7 | major | UI / nghiệp vụ | html:43 · ts:578 | Không hiện ngày hệ thống: đồng hồ 04/12 mà Ngày nhận mặc định 01/12 ⇒ dễ đặt nhầm | Chữ mờ «Ngày hệ thống dd/MM/yyyy» đầu khối 1 |
| 8 | major | UI | html:175,184 · 228-238 · 15-19 | Lỗi dòng chèn chữ dưới stepper ⇒ dòng cao lên; câu HET_PHONG dài 3–4 dòng; gợi ý khách / pill đẩy khối Đặt cọc + Tóm tắt; dải đầu đẩy mọi khối (trái «không nhảy bố cục») | Câu ngắn «Chỉ còn n» + tooltip; gợi ý khách thành bảng nổi; chỗ dành sẵn |
| 9 | major | UI · cần dev | html:26,195,218-219 · util:296-302 | Số khối 1·2·4 (trái) 3·5 (phải) không khớp thứ tự đọc lẫn Tab; Tab qua 4 công tắc + Ghi chú TRƯỚC Họ tên*; #75 ≠ ui-design 9.1 | Dev chọn — mặc định bỏ số khối, ghi MỘT thứ tự Tab |
| 10 | major | nghiệp vụ | ts:246 · html:59 · BE Lookup.cs:102 · ReservationService.cs:25 | Ô Nhóm đối tác nạp một lần, máy chủ cắt 20 ⇒ nhóm thứ 21+ không chọn được | ct-select-for-api có tìm hoặc nạp đủ |
| 11 | major | lõi | lõi _custom.scss:6838-6908 | Lõi ẩn câu lỗi mat-form-field (chỉ hiện khi rê / focus) ⇒ bấm Lưu chỉ thấy viền + icon; lỗi dòng tự vẽ luôn hiện ⇒ hai kiểu lỗi | Phiếu lõi «câu lỗi dưới ô» |
| 12 | major | test | reservation-detail.test.mjs:757,812 · deposit.test:98-128 · create.test:252-261 | Test xanh dù #2/#4/#5 còn: regex chuỗi, khoá luật sai, thiếu ca field | Test hành vi hàm thuần + đột biến |
| 13 | minor | UI | ui.util:101 · html:87 | «KHACH_LE · Khách lẻ» (mã kỹ thuật) + lặp 3 lần | Chỉ tên; bỏ «Bảng giá …» đầu khối 2 |
| 14 | minor | UI | html:85-88 | Đầu khối 2 lặp khoảng ngày (4 chỗ) | Chỉ «Còn trống N phòng» + ⟳ |
| 15 | minor | validate | ts:165,169 | Thanh toán / Họ tên dùng câu required chung, câu nghiệp vụ không hiện | createFieldError riêng |
| 16 | minor | validate | BE Rules.cs:18,134 | > 366 đêm chỉ máy chủ chặn | Validator Ngày trả |
| 17 | minor | nghiệp vụ | util:438-440 | Giữ phòng đến sau ngày nhận không cảnh báo (R-06-02-23) | [warning] ô Giữ đến |
| 18 | minor | UI | html:121,134-136 · ts:682-685 | Icon ⚠ «Vượt n phòng trống» (luật cũ) còn cùng lỗi đỏ | Bỏ nhánh overbook |
| 19 | minor | validate | ts:874-900 | Lỗi ở dòng bất kỳ ⇒ focus ô Số phòng ĐẦU bảng | Focus stepper đúng dòng |
| 20 | minor | chú thích | ts / html / util | Chú thích cũ mâu thuẫn; getter systemDate không dùng | Làm mới |
| 21 | minor | nghiệp vụ | util:174-188 · html:93-95,268-274 | Tổng ước tính bỏ qua isNET; chưa gán ROOM_DAY vẫn hiện | Ẩn khi thiếu binding; ghi chú |
| 22 | minor | nghiệp vụ | backlog:8,30 | Cảnh báo đơn trùng (đối tác / ĐT, khoảng ngày) chưa làm | Ghi «chưa làm» ở F-06-02 |
| 23 | minor | thiếu ô | F-06-02 UI-06-02-3/4/6/8 | Màu lịch, ngày riêng theo dòng, giá tay theo đêm, «Thêm mới người đặt» không có mà không ghi ai duyệt bỏ | Thêm vào ui-design mục 3 |
| 24 | minor | lõi | html:134,150,181 | `[style.visibility]` thay vì lớp lõi `is-invisible` | Dùng lớp lõi |
| 25 | minor | UI | html:68,222-226 | Icon tiền tố không đều | Thống nhất |
| 26 | minor | UI | html:202-213 | Ghi chú nửa hàng cạnh công tắc; cột 4 hàng 1 trống tới khi bật Tạm giữ | Ghi chú cả hàng |
| 27 | minor | BE | Create.cs:211 | Nhật ký «đặt cọc 500,000» dạng en-US | Dạng vi |
| 28 | minor | hiệu năng | ts:458-461 | Đổi ngày / nhóm gọi 1 + N báo giá | Báo giá theo lô |
| 29 | minor | nghiệp vụ / UI | html:252 · DepositPoster.cs:53 | Cọc tiền mặt chưa mở ca chỉ biết khi bấm Lưu | Ngữ cảnh trả hasOpenShift + [warning] |
| 30 | minor | quyền | ts:914 | Thiếu quyền Create ⇒ Lưu thoát im lặng | Khoá nút / báo |
| 31 | minor | quy trình | _session | S4 / S5 FAIL | Ghi history sau sửa |

## Đã đúng
HET_PHONG cộng dồn loại × đêm dưới khoá tồn · cọc cùng giao dịch, rollback cả đơn, lỗi về đúng ô · nhóm trước / đối tác lọc theo nhóm / mặc định Khách lẻ · «ĐT hoặc email» trên cả hai ô · chọn sẵn phương thức cọc · tiền formatMoneyVi · Lưu không khoá vì lỗi, đánh dấu mọi ô · RequestId theo ý định · chỉ control lõi, không ::ng-deep · g-note--error chỉ cho lỗi không gắn ô.

## Câu hỏi cho dev (mặc định)
1. Giá tay có quyền riêng? — CÓ (SetManualPrice; BE chặn, FE ẩn ✎).
2. Số khối + thứ tự Tab? — bỏ số; Tab theo cột như hiện tại; ghi lại #75.
3. Ô Nhóm đối tác hiện mã (KHACH_LE)? — chỉ tên.
4. Ngày hệ thống hiện ở đâu? — chữ mờ đầu khối 1.
5. Giờ chuẩn 13:00 / 13:00 của khách sạn mẫu? — sửa DỮ LIỆU thành 14:00 / 12:00, không đổi mã.
