# Quyết định đã bị thay — Reservation

> Chữ gốc NGUYÊN VĂN của các mục trong [decisions.md](decisions.md) đã bị thay hẳn (tách ra 2026-12-27, A-238 / K6-13). KHÔNG áp dụng; chỉ để tra vì sao từng làm thế. Mục mới bị thay thì chuyển chữ gốc xuống bảng thứ nhất và để lại một dòng `**thay bởi #n**` ở decisions.md.

## Bị thay hẳn

| # | Quyết định / mặc định | Lý do | Phương án khác | Trạng thái |
|---|---|---|---|---|
| 2 | **[DEV CHỐT 2]** KHÔNG thanh toán / đặt cọc lúc tạo đơn (làm cùng #31) | A-104 | Ghi cọc ở F-08-03 ngay | đã thay bằng #85 (dev chốt 2026-12-03: đặt cọc lúc tạo đơn; thanh toán lúc tạo đơn vẫn KHÔNG) |
| 15 | [AI-PROPOSED] Mã nhạy cảm `M06-F02-SET_MANUAL_PRICE` / `OVERRIDE_PRICE_GROUP` giai đoạn 1 luồng phẳng (D12): chưa kiểm riêng ở máy chủ (người có quyền `Create` nhập được giá tay và đổi nhóm giá) | D12, R-06-02-5/12 | Thêm quyền `SetManualPrice`, `OverridePriceGroup` | đã thay bằng #96 (dev chốt 2026-12-04 câu 1: giá tay CÓ quyền riêng `SetManualPrice` — sso-122; `OverridePriceGroup` vẫn chưa làm, backlog) |
| 18 | [AI-PROPOSED] Số dư Folio (`ReservationRoomDTO.FolioBalance`) trả null; cột «Số dư Folio» chờ MOD-08 (#31) | R-06-01-14, VW-06 | Ẩn cột | mặc định theo luật R-06-01-14 |
| 40 | [AI-PROPOSED] Hoàn tác Check-out KHÔNG khôi phục đêm đã cắt / ngày trả (R-06-14-11: dòng giá `IsEffective` false giữ nguyên, `CheckOutTime` không đổi; khách ở tiếp ⇒ kéo dài bằng F-06-04). Lời giao «khôi phục đêm đã cắt / giá theo đặc tả» hiểu là THEO ĐẶC TẢ (đặc tả cấm khôi phục) | R-06-14-11, BR-M06-148, BR-M06-151 | Khôi phục đêm cắt (trái R-06-14-11) | mặc định theo luật R-06-14-11 |
| 41 | [AI-PROPOSED] GATE-12 điều kiện (4) — hoá đơn còn hiệu lực của MOD-09 (R-06-14-6, R-06-15-7): BỎ QUA vì #34 tạm dừng, như decisions #26 | decisions #26, A-103 | Chặn mọi hoàn tác tới khi có #34 | đã đổi 2026-12-03 — thay bởi #61 (A-146: MOD-09 đã có, BẬT kiểm) |
| 53 | [AI-PROPOSED] AssignRoom / AddGuest đơn lẻ không mang `ExpectedDate` ⇒ lô so ngày VW-01 trong giao dịch dòng (KHÔNG dưới khoá S TimeSystem) — kẽ hở nhỏ khi Đóng ngày chen giữa lúc so và lúc lệnh khoá | không sửa lệnh đơn lẻ | thêm ExpectedDate tuỳ chọn cho AssignRoom / AddGuest | đã đổi 2026-12-03 — đã thay bằng #70 (A-146) |
| 94.4 | **dev chốt 2026-12-04 — KHỐI TIỀN thay Tiền phòng / Số dư cũ:** Tiền phòng (dự kiến) · Dịch vụ · Tổng (= tiền phòng + dịch vụ, đậm) · Đã TT (= thanh toán + đặt cọc − hoàn tiền, dương, KHÔNG gồm công nợ đối tác; tooltip «gồm cọc x») · Còn lại (= Tổng − Đã TT − công nợ đối tác; > 0 warn «Khách còn phải trả» · < 0 success «−» «Khách đang dư» · 0 muted) — MÁY CHỦ tính (VW-06 GetPaymentTotalsAsync, gộp cả trang), FE không cộng trừ; Số dư Folio chỉ còn ở dải đầu hộp chi tiết (cùng hàm màu). Điện thoại thành dòng phụ của Người đặt (ô lọc Người đặt khớp tên HOẶC SĐT; cột Điện thoại ẩn mặc định); Phòng · Khách thành dòng phụ của Lưu trú; tác vụ dòng MỘT nút, bỏ ⋮ (bề rộng 1920 — Folio mở từ hộp chi tiết). Tiêu đề cột gọn; lõi chưa có tooltip tiêu đề cột (GAP). | tin điều phối 2026-12-04 (dev: «Thường các đơn phòng sẽ có cột Tiền dịch vụ, Tiền thanh toán, Tổng») | giữ cột Số dư Folio | đã chốt 2026-12-04 |
| 94.5 | **dev / điều phối chốt 2026-12-04 (soi ảnh snap-list-8):** (1) chip «Còn nợ» dùng CÙNG định nghĩa cột «Còn lại» (> 0 = tiền phòng dự kiến + dịch vụ − đã thu − công nợ đối tác), KHÔNG dùng số dư Folio — đếm / lọc bằng hai câu gom (repository PlannedRoomAmountsAsync + VW-06 GetChargeNetsAsync, thay GetOwingReservationIdsAsync); (2) tiêu đề «Đã TT» ⇒ «Đã thu» (cả tệp xuất), ô giữ tooltip «gồm cọc x»; (3) gợi ý ô lọc NGẮN: Mã đặt phòng «Mã đơn», Người đặt «Tên / SĐT» (ct-textbox lõi ở #findTpl, cùng khoá cột — g-cell-find chưa nhận placeholder: GAP). Trả lời câu hỏi #94 / #94.3: phí huỷ (CANCEL_FEE) TÍNH vào Dịch vụ — CÓ; KHÔNG trả menu ⋮ trên dòng; pill trạng thái nhãn NGẮN. | tin điều phối 2026-12-04 | — | đã chốt 2026-12-04 |
| 98 | **DEV CHỐT 2026-12-04 — THUÊ NGÀY: giờ nhận / trả lấy từ CẤU HÌNH, KHÔNG nhập** («check-in tiêu chuẩn 14h, check-out hôm sau 12h, tuỳ từng hotel»): (1) máy chủ là nguồn đúng — CreateReservation (K01, mọi dòng kể cả ngày riêng của dòng), AddRoom (K03), EditRoom (đổi ngày), CreateByRoom (Sơ đồ phòng, cả bước kiểm khoá / trùng lịch) với `RentalType` = Day BỎ QUA giờ client gửi: mốc = phần ngày + `Hotel.SettingCheckInTime` / `SettingCheckOutTime` (CF-07) đọc LÚC LƯU (`ReservationRules.StayStamp`; trống / sai ⇒ 14:00 / 12:00 — `StandardTimes`). EditRoom: ngày GIỮ nguyên ⇒ giữ mốc đang lưu (không đụng giờ cũ / giờ thực của phòng-đơn Checkin), ngày ĐỔI ⇒ giờ chuẩn (`EditStamp`). Thuê GIỜ giữ giờ gửi. Nhận sớm / trả muộn thật vẫn qua EAL ở Check-in / Check-out (không đổi). (2) FE: ô Giờ nhận / Giờ trả GIỮ chỗ (không nhảy bố cục khi đổi Theo ngày ↔ Theo giờ) nhưng KHOÁ qua `options.disabled` (đối tượng mới — `stayTimeLocks` + `withDisabled`), giá trị = giờ chuẩn (`standardTimes`), labelTooltip «Giờ chuẩn của khách sạn — đổi ở Cấu hình khách sạn; nhận sớm / trả muộn tính phụ thu khi Check-in / Check-out»; thuê giờ: Giờ nhận nhập được. Hộp Thêm phòng / Sửa phòng-đơn cùng cách (sửa đổi ngày ⇒ giờ chuẩn, giữ ngày ⇒ giờ đang lưu — `editDayTime`); phòng-đơn Checkin khoá Ngày / Giờ nhận cũng qua options (thay control.disable). [AI-PROPOSED] Hộp LÔ «Thêm phòng» vẫn là ô ngày-giờ (máy chủ đã chuẩn hoá) — backlog. | dev chốt 2026-12-04 (điều phối chuyển) | Cho nhập giờ tự do (cũ) | đã chốt 2026-12-04 |
| 119 | **DEV CHỐT 2026-12-08 («trang list tôi chốt như thế, làm thôi ghép thực tế») — CHỈ trang Danh sách đơn theo bản mẫu thiết kế lại.** (1) 6 cột hiện: Mã (+ «Đặt dd/MM HH:mm») · Trạng thái (+ Đến / Đi hôm nay) · Người đặt (+ icon đoàn, điện thoại) · Đối tác (+ nhóm) · Lưu trú (+ Phòng · Khách) · Số dư Folio (+ «DV x · Đã thu y», Đã thu hiện số DƯƠNG). Cột đã gộp ẩn mặc định, giữ ô lọc, bật lại ở «Cấu hình cột». (2) Bảng GIỮ kiểu của lõi (dev «trang list table theo core») — không lớp Material. (3) Nút (?) hướng dẫn (`reservation.helpTitle` / `helpBody`); icon cạnh chữ cỡ 16. (4) Thay bộ cột hiện của #94.x (cột Nhóm đối tác riêng, 3 cột tiền). Hộp Chi tiết và Tạo đơn CHƯA chốt — vẫn ở bản mẫu. | Vừa khổ 1366 không cuộn ngang; lễ tân đọc một dòng đủ ý. Không dữ liệu mới, không đổi BE. | Giữ 12 cột cũ (phải cuộn ngang ở 1366); bảng kiểu Material cho trang danh sách (dev bỏ) | đã chốt 2026-12-08; nới «Lưu trú» 156 → 168, «Người đặt» 172 → 168 khi ghép vì dữ liệu thật có kỳ hai chữ số đêm |

## Bị thay một phần (chữ vẫn để ở decisions.md vì phần còn lại đang áp dụng)

| Mục | Phần không còn áp dụng | Theo mục |
|---|---|---|
| #23 | so CF-16 «được đặt vượt» | #95 |
| #74 | bố cục Phương án A của hộp Tạo đơn | #75, rồi #105, #120 |
| #75 | Đối tác nằm trong khối lưu trú; công tắc ở «Tuỳ chọn thêm» | #120 |
| #76 | điểm (1) khoảng ngày; điểm (4) ghi chú nổi | #77; #80 |
| #81 | cảnh báo số chữ số điện thoại đặt trên ô | #82 |
| #82 | ô «Giữ phòng đến» luôn có chỗ, khoá | #83 |
| #92 | màu nút Hoàn tác | #122 |
| #93 | Q2 «vẫn cho đơn lệch nhóm của đối tác» | #100 |
| #102 | mục (4) giờ thực tế khi đồng hồ chưa tới ngày hệ thống | #158 |
| #105 | S2 ẩn «Mã đặt phòng trực tuyến» theo nhóm OTA | #107 mục 8 |
| #109 | mục (11) thẻ thông tin bảng hai cột | #121 |
| #111 | mục 9 màu số dư | #174 |
| #121 | mục (5) cột Nhận / Trả khi Sửa giá; mục (7) giờ dự kiến hai dòng | #121c; #121b |
| #134 | các cột hiện mặc định | #176 |
| #140 | hai danh sách của cửa sổ toàn đơn | #141 |
| #145 | số Đã thu và Số dư theo Folio phòng | #147 |
