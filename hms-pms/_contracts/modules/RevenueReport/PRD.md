# PRD — RevenueReport (Báo cáo doanh thu) — MOD-15 · module #46 (A-124)

> Nguồn: `_plan/prompts/46-RevenueReport.md` · `prep-prompt.md` «DEV CHỐT (A-124)» (chép ở `_session/decisions.md`) · tệp chức năng F-15-01, F-15-02, F-15-03, F-15-04, F-15-08, F-15-13 ở `_architecture/features/` (quy tắc `R-…` là nguồn chuẩn — trích mã, KHÔNG chép) · conventions.md (H1, A-83). F-15-11 (M8) HOÃN.

## 0. Mục tiêu

Lễ tân, Quản lý khách sạn và Kế toán xem số liệu kinh doanh của MỘT khách sạn (khách sạn của vai trò đang dùng — A-83) trong một khoảng ngày kinh doanh không vượt ngày hệ thống D: công suất phòng, ADR, RevPAR, doanh thu theo nhóm dịch vụ, báo cáo một ngày đã đóng (Night Audit) và doanh thu / số đêm theo nhóm nguồn khách và đối tác. Xem, Xuất Excel, In. Module KHÔNG ghi bảng nghiệp vụ nào, KHÔNG lưu số liệu (R-15-01-2, R-15-04-2, R-15-08-1, R-15-13-1).

## 1. Màn hình

| # | Màn | Chức năng | Endpoint |
|---|---|---|---|
| M1 | Báo cáo công suất phòng (Theo ngày / Theo loại phòng) | F-15-01 | GetContext · GetOccupancy · Export · Print |
| M2 | Hộp chi tiết Phòng bán của một ngày (dialog-xl, chỉ đọc) | F-15-01 | GetOccupancyDetail |
| M3 | Báo cáo ADR (Theo ngày / Theo tháng) | F-15-02 | GetAdr · Export · Print |
| M4 | Báo cáo RevPAR (Theo ngày / Theo tháng) | F-15-03 | GetRevpar · Export · Print |
| M5 | Doanh thu theo nhóm dịch vụ (Theo loại dịch vụ / Theo dịch vụ, chia theo ngày) | F-15-04 | GetServiceRevenue · Export · Print |
| M6 | Hộp chi tiết giao dịch của một dòng (dialog-fullscreen, chỉ đọc) | F-15-04 | GetServiceRevenueDetail |
| M7 | Báo cáo Night Audit của một ngày đã đóng | F-15-08 | GetClosedDays · GetNightAudit · GetNightAuditTransactions · Export · Print |
| M9 | Doanh thu và số đêm theo nhóm nguồn khách / đối tác | F-15-13 | GetPartners · GetRevenueBySource · Export · Print |

Mở màn KHÔNG tự chạy báo cáo (R-15-01-44, R-15-02-42, R-15-04-45, R-15-08-35).

## 2. Kiểm bộ lọc (mọi báo cáo theo khoảng ngày — R-15-01-10, R-15-02-10, R-15-13-7)

Thứ tự, lỗi đầu tiên: (1) ngày trống «Hãy chọn Từ ngày và Đến ngày» · (2) Từ > Đến «Từ ngày phải nhỏ hơn hoặc bằng Đến ngày» · (3) Đến > D «Đến ngày không được lớn hơn ngày hệ thống [D]» (F-15-01: «Công suất chỉ tính tới ngày hệ thống; dự báo công suất không nằm trong phạm vi.») · (4) > 366 ngày «Khoảng ngày tối đa là 366 ngày». `ViewMode` / `DiscountFilter` ngoài miền, cỡ trang ngoài {20, 50, 100} ⇒ «Tham số không hợp lệ» (R-15-01-11). Chưa có `TimeSystem` ⇒ «Khách sạn chưa có ngày hệ thống». Mã loại phòng / loại dịch vụ / nhóm / đối tác không thuộc khách sạn ⇒ «Không tìm thấy dữ liệu.» cho CẢ yêu cầu (R-15-01-6, R-15-04-6, R-15-13-4).

## 3. Định nghĩa chỉ số (OQ-M15-033: theo SRS — công thức dùng trong mã `RevenueReportMath`)

Ký hiệu: đêm X = [X, X+1); D = ngày hệ thống (VW-01); `RR` = phòng-đơn; `T` = giao dịch.

| Chỉ số | Công thức | Nguồn |
|---|---|---|
| Trạng thái ngày X < D | dòng `NightAuditLog` Close/Reopen có `Id` lớn nhất của X (bỏ SetDate): Close ⇒ đã đóng; Reopen ⇒ đã mở lại chưa đóng lại | R-15-01-13, R-15-08-8 |
| Tạm tính(X) | X = D, HOẶC X < D và dòng mới nhất là Reopen | R-15-01-13, R-15-02-14 |
| Phòng khả dụng(X, t) | nhóm (a): X < D, mới nhất là Close, dòng Close đó có `NightAuditAvailability` ⇒ `AvailableRooms` của t (thiếu dòng của t ⇒ 0); nhóm (b) còn lại ⇒ `TotalRooms` của VW-02 (`IReservationAvailability.GetNightlyAsync`, một lần cho cả khoảng) | R-15-01-14…17, R-15-03-20 |
| Phòng bán(X, t) | #RR: `RentalType` Day, `Status` ∈ {Checkin 3, Checkout 4}, date(`CheckInTime`) ≤ X < date(`CheckOutTime`), `RoomTypeId` HIỆN TẠI = t | R-15-01-18…21, 26 |
| Đã đặt chưa đến(X, t) | như Phòng bán nhưng `Status` Booked 1 (gồm đơn tạm giữ) — không vào công thức | R-15-01-24 |
| Phòng chưa bán | Phòng khả dụng − Phòng bán (có thể âm) | R-15-01-22, 33 |
| Công suất % | round½↑(Σ Phòng bán ÷ Σ Phòng khả dụng × 100, 1); mẫu 0 ⇒ «-»; KHÔNG cắt 100; tổng = tổng ÷ tổng, không trung bình % | R-15-01-23 |
| Doanh thu phòng | Σ `T.Total` với `Nature` 0, `IsDiscountTrans` false, `BindingCode` ∈ {ROOM_DAY, EAL_IN, EAL_OUT} (mã chép lúc ghi); = Tiền phòng (ROOM_DAY) + Phụ phí đến sớm (EAL_IN) + Phụ phí về muộn (EAL_OUT) | R-15-02-15…18 |
| Doanh thu thuê giờ | Σ `T.Total`, `Nature` 0, `BindingCode` ROOM_HOUR (cột riêng, không vào ADR) | R-15-02-27 |
| Giảm giá toàn đơn | Σ `T.Total`, `Nature` 0, `IsDiscountTrans` true (thường âm; không vào Doanh thu phòng / ADR / RevPAR) | R-15-02-29, R-15-03-28 |
| Chưa cấu hình ROOM_DAY | khách sạn chưa gán `HotelServiceBinding` ROOM_DAY VÀ kỳ không có T mang ROOM_DAY ⇒ cảnh báo, Doanh thu phòng / ADR / RevPAR «-» | R-15-02-28, R-15-03-27, R-15-08-12 |
| ADR | round½↑(Doanh thu phòng ÷ Phòng-đêm bán, 0); mẫu 0 ⇒ «-»; âm giữ dấu | R-15-02-25, 26 |
| RevPAR | round½↑(Doanh thu phòng ÷ Phòng-đêm khả dụng, 0) — tính TRỰC TIẾP, không nhân ADR × Công suất | R-15-03-23, 26 |
| Doanh thu nhóm dịch vụ | theo `Service.ServiceTypeId` của `T.ServiceId`: Σ `TotalFirstTax` (thuần), `TotalService`, `TotalTax`, `Total` (Tổng cộng); Tỷ trọng = round½↑(Total ÷ Σ Total × 100, 1); Lệch = Total − (thuần + phí + thuế) ⇒ nhãn «Lệch n đồng», KHÔNG chặn | R-15-04-14…28 |
| Doanh thu nguồn khách | Σ `T.Total` `Nature` 0 theo `ReservationId` ⇒ (`Reservation.PartnerGroupId`, `PartnerId`) của ĐƠN; Số đêm = Σ Phòng bán theo đơn; tỷ trọng như trên | R-15-13-10…22 |

Giao dịch: ngày doanh thu = `DateSystem`; cặp huỷ (gốc + đảo dấu, trang 100, cùng `DateSystem`) KHÔNG lọc `Page` — tự triệt tiêu (R-15-02-19, R-15-04-22, R-15-13-10). Cộng cột tiền đã lưu, KHÔNG tính lại DC-04, KHÔNG làm tròn lại (R-15-04-19).

## 4. Đọc nhất quán, lỗi và trần (OQ-M15-021)

- `ReadMark` = `Id` lớn nhất của `Transaction` khách sạn lúc đọc đầu; phần ngày < D lọc `Id ≤ mốc`; phần ngày D đọc lặp tới khi hai lượt liền nhau giống nhau, tối đa 5 lượt, không ổn định ⇒ lỗi (R-15-02-21, 22).
- Một truy vấn lỗi, quá 60 giây, hoặc phép kiểm cộng sai (tổng các dòng ≠ hàng Tổng) ⇒ «Lỗi tính báo cáo, vui lòng thử lại.», KHÔNG trả số nào; ghi nhật ký máy chủ (ILogger) tên phép kiểm, khách sạn, bộ lọc (R-15-01-35).
- Trần CỨNG số dòng đọc về một lần (A-131 mục 2; G1 tổng hợp trong bộ nhớ): giao dịch ≤ 200.000 (`RevenueReportRules.MaxScanTransactions`, AC-M15-182 = 120.000 vẫn chạy), phòng-đơn ≤ 100.000 (`MaxScanStays`) mỗi lần đọc; vượt ⇒ RANGE_TOO_HEAVY «Kỳ quá dài, … hãy thu hẹp khoảng ngày», không trả số nào; vòng cộng kiểm token huỷ (trần 60 giây).
- Danh sách mã của query GET gửi dạng «3,1» (binder dấu phẩy của lõi — A-131 mục 1); body Xuất / In nhận chuỗi hoặc mảng.
- Phân trang ở máy chủ: cỡ 20 / 50 / 100 (mặc định 50); hàng Tổng trên TOÀN kết quả (R-15-01-27).
- Xuất ≤ 50.000 dòng, In ≤ 2.000 dòng; vượt ⇒ «Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc», không tệp, không nhật ký (R-15-01-37). F-15-08: trần Xuất áp cho trang tính Giao dịch; In không gồm bảng giao dịch (R-15-08-30, 31).
- Xuất / In ghi MỘT dòng `adm.Log` của PMS TRƯỚC (mã truy vết `M15-Fnn-EXPORT|PRINT`, bộ lọc bằng ngày và mã, số dòng; KHÔNG họ tên khách) — không ghi được ⇒ «Không ghi được nhật ký thao tác, vui lòng thử lại.»; Xem / Xem chi tiết KHÔNG ghi (R-15-01-39, 40).

## 5. Quyền (A-124 mục 5; SSO `Controller/Action`)

`RevenueReport/Index` (xem sáu báo cáo + ô lọc) · `RevenueReport/Detail` (M2, M6, bảng giao dịch M7) · `RevenueReport/Export` · `RevenueReport/Print`. Mã SRS `M15-Fnn-VIEW|VIEW_DETAIL|EXPORT|PRINT` chỉ là cột truy vết (A-09). Script `scripts/sql/2026-12-01_sso-110_revenue-report.sql` (menu «Nghiệp vụ ▸ Báo cáo ▸ Doanh thu», KHÔNG cấp quyền).

## 6. Dữ liệu cá nhân

KHÔNG số giấy tờ, KHÔNG liên hệ khách (BR-M15-012). M2 hiện `OrdererFullName` (đã ẩn danh thì giá trị ẩn danh). Bảng giao dịch M7 hiện Ghi chú ở màn nhưng KHÔNG xuất / in (R-15-08-24). Nhật ký chỉ có bộ lọc bằng mã + số dòng (R-15-13-28).

## 12. Ngoài phạm vi

F-15-11 (M8 đối chiếu doanh thu – hoá đơn, #34 tạm dừng) · bảng đệm / chỉ mục báo cáo (R-15-01-43) · Dashboard F-15-10.
