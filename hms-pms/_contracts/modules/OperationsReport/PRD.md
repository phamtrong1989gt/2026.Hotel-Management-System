# PRD — OperationsReport (Báo cáo vận hành) — MOD-15 · module #47 (A-128)

> Nguồn: `_plan/prompts/47-OperationsReport.md` · `prep-prompt.md` «DEV CHỐT (A-128)» (chép ở `_session/decisions.md`) · tệp chức năng F-15-05, F-15-06, F-15-07, F-15-09, F-15-10, F-15-12 ở `_architecture/features/` (quy tắc `R-…` là nguồn chuẩn — trích mã, KHÔNG chép) · conventions.md (H1, A-83). Khuôn #46 RevenueReport (A-124).

## 0. Mục tiêu

Lễ tân, Kế toán và Quản lý khách sạn xem số liệu vận hành của MỘT khách sạn (khách sạn của vai trò đang dùng — A-83): công nợ đang mở (Guest Ledger, tiền cọc nhận trước, City Ledger), khách đến và đi của một ngày, báo cáo nhanh cuối ngày, tồn kho, Dashboard của quản lý và kiểm soát nội bộ. Xem, Xuất Excel, In. Module KHÔNG ghi bảng nghiệp vụ nào, KHÔNG lưu số liệu (R-15-05-2, R-15-06-1, R-15-07-1, R-15-09-1, R-15-10-1, R-15-12-1).

## 1. Màn hình

| # | Màn | Chức năng | Endpoint |
|---|---|---|---|
| M1 | Sổ công nợ đang mở (thẻ Guest Ledger / City Ledger / Tiền cọc nhận trước) | F-15-05 | GetContext · GetPartners · GetGuestLedger · GetCityLedger · GetDeposits · Export · Print |
| M2 | Hộp chi tiết tiền cọc (dialog-md, chỉ đọc) | F-15-05 | GetDepositDetail |
| M3 | Hộp chi tiết công nợ đối tác (dialog-lg, chỉ đọc) | F-15-05 | GetCityLedgerDetail |
| M4 | Khách đến và đi | F-15-06 | GetArrivalDeparture · Export · Print |
| M5 | Hộp phòng-đơn của một đơn (khi Gom theo đơn) | F-15-06 | GetArrivalDepartureRooms |
| M6 | Báo cáo nhanh cuối ngày | F-15-07 | GetDailyFlash · Export · Print |
| M7 | Báo cáo tồn kho | F-15-09 | GetStock · Export · Print |
| M8 | Hộp biến động kho của sản phẩm | F-15-09 | GetStockMovements |
| M9 | Dashboard của quản lý khách sạn (ô số, 7 ngày, 14 đêm tới, dịch vụ doanh thu cao, phòng trống đêm mai, khách đến và đi, tình trạng phòng, cần chú ý; tiền chỉ khi có quyền `RevenueReport/Index`) | F-15-10 | GetDashboard · GetOverview (tự nạp, song song; không Xuất / In) |
| M10 | Kiểm soát nội bộ (hai bảng) | F-15-12 | GetInternalControl · Export (không In; bản in ở màn «Báo cáo», R-15-12-39) |

Mở màn KHÔNG tự chạy báo cáo (R-15-05-50, R-15-06-34, R-15-07-31, R-15-09-32, UI-15-12-3) — trừ Dashboard tự nạp (R-15-10-6).

## 2. Kiểm bộ lọc

- Khoảng ngày (F-15-09, F-15-12), lỗi đầu tiên: ngày trống «Hãy chọn Từ ngày và Đến ngày» · Từ > Đến «Từ ngày phải nhỏ hơn hoặc bằng Đến ngày» · Đến > D (F-15-09 «Tồn kho chỉ tính tới ngày hệ thống.»; F-15-12 «Đến ngày không được lớn hơn ngày hệ thống [D]») · > 366 ngày «Khoảng ngày tối đa là 366 ngày» (R-15-09-6, R-15-12-7).
- Một ngày: F-15-07 / F-15-10 trống ⇒ mặc định, > D «Ngày không được lớn hơn ngày hệ thống [D]» (R-15-07-6, R-15-10-6); F-15-06 mọi ngày, trống ⇒ D (R-15-06-6); City Ledger trống ⇒ D, sau D tính như D + chú thích (R-15-05-31).
- Tìm kiếm (F-15-05, 06, 09): cắt khoảng trắng, có nhập thì 2–100 ký tự (< 2 ⇒ «Từ khoá tối thiểu 2 ký tự»), khớp một phần không phân biệt hoa thường và dấu. F-15-06 nhánh đơn khớp > 100 ⇒ «Từ khoá quá rộng, hãy gõ thêm» (R-15-06-9).
- Tham số ngoài miền (`BalanceKind`, `Tab`, `Statuses`, `ViewMode`, cỡ trang ∉ {20, 50, 100}, > 100 kho) ⇒ «Tham số không hợp lệ». Mã đối tác / đơn / loại phòng / kho / sản phẩm không thuộc khách sạn ⇒ «Không tìm thấy dữ liệu.» cho CẢ yêu cầu. Chưa có `TimeSystem` ⇒ «Khách sạn chưa có ngày hệ thống».

## 3. Định nghĩa chỉ số (theo SRS — công thức dùng trong mã `OperationsReportMath`)

Ký hiệu: D = ngày hệ thống (VW-01); đêm X = [X, X+1); `RR` = phòng-đơn; `T` = giao dịch; bill = (đơn, Folio, trang) của VW-22.

| Chỉ số | Công thức | Nguồn |
|---|---|---|
| Guest Ledger | mỗi bill có số dư ≠ 0 của đơn `Status` Checkin; Dư nợ = số dư > 0; Dư có = −(số dư < 0); hàng Tổng: số bill, Σ Dư nợ, Σ Dư có (KHÔNG bù trừ) | R-15-05-13, 17, 18 |
| Tiền cọc nhận trước | đơn `Status` Booked có ≥ 1 bill âm: Tiền cọc = Σ |bill âm|; Dư nợ chưa nhận phòng = Σ bill dương (KHÔNG bù trừ) | R-15-05-22, 23 |
| City Ledger | số của VW-20 tại Đến ngày: Công nợ phải thu, Dư chưa phân bổ, bốn thẻ tuổi nợ (0–30, 31–60, 61–90, > 90 ngày từ `DateSystem` tới Đến ngày); Số đơn / Số giao dịch / ngày cũ nhất / gần nhất từ dòng phần còn nợ > 0; phép kiểm Σ bốn thẻ − Dư chưa phân bổ = Công nợ phải thu | R-15-05-28…34 |
| Khách đến (F-15-06) | RR có date(`CheckInTime`) = Ngày; Dự kiến = Booked + Checkin + Checkout + NoShow; Đã nhận = Checkin + Checkout; Chưa đến = Booked; Không đến = NoShow | R-15-06-10, 22 |
| Khách đi (F-15-06) | RR Checkout có `StatusDateSystem` = Ngày ∪ RR Checkin có date(`CheckOutTime`) = Ngày; Dự kiến = Checkin + Checkout; Đã trả = Checkout; Chờ trả = Checkin | R-15-06-11, 22 |
| Khách của RR tại X | dòng VW-21 có date(giờ vào riêng ?? giờ vào RR) ≤ X ≤ date(giờ rời riêng ?? giờ rời RR) | R-15-06-15, R-15-07-18 |
| Trạng thái ngày X | `Tạm tính`: X = D, hoặc X < D và dòng Close/Reopen Id lớn nhất là Reopen · `Đã chốt`: X < D, mới nhất Close, có `NightAuditAvailability` · `Chưa có số chốt`: còn lại | R-15-07-7, R-15-10-14 |
| Phòng khả dụng(X) | `Đã chốt` ⇒ Σ `AvailableRooms` của dòng Close; còn lại ⇒ Σ `TotalRooms` của VW-02 cho [X, X+1) | R-15-07-9, R-15-10-7 |
| Phòng bán(X) | #RR `RentalType` Day, `Status` ∈ {Checkin, Checkout}, date(`CheckInTime`) ≤ X < date(`CheckOutTime`) | R-15-07-10 |
| Công suất % | round½↑(Phòng bán ÷ Phòng khả dụng × 100, 1); mẫu 0 ⇒ «-» | R-15-07-10, 22 |
| Doanh thu phòng(X) | Σ `T.Total`, `Nature` 0, `DateSystem` = X, `BindingCode` ∈ {ROOM_DAY, EAL_IN, EAL_OUT} | R-15-07-11, R-15-10-8 |
| ADR / RevPAR | round½↑(Doanh thu phòng ÷ Phòng bán | ÷ Phòng khả dụng, 0); mẫu 0 ⇒ «-»; chưa gán ROOM_DAY VÀ X không có T ROOM_DAY ⇒ «-» + cảnh báo | R-15-07-11, 12 |
| Tổng doanh thu(X) | Σ `T.Total` `Nature` 0 (cặp huỷ tự triệt tiêu, KHÔNG lọc `Page`) = Tiền phòng (3 mã) + Thuê giờ (ROOM_HOUR) + Dịch vụ khác (phép kiểm); ba số phụ Σ `TotalFirstTax` / `TotalService` / `TotalTax` — lệch ⇒ dải cảnh báo, KHÔNG chặn | R-15-07-13…15 |
| Phòng đến / đi | Phòng đến: RR (mọi `RentalType`) Checkin/Checkout, date(`CheckInTime`) = X; Phòng đi: RR Checkout, `StatusDateSystem` = X; Khách đến / đi: số `CustomerId` khác nhau của RR đó (định nghĩa khách tại X) | R-15-07-16…18 |
| Top 5 dịch vụ | Σ `Total` theo `ServiceId` (`Nature` 0, loại ROOM_DAY, EAL_IN, EAL_OUT, ROOM_HOUR, CANCEL_FEE), > 0, giảm dần rồi `Service.Code` | R-15-07-19 |
| Lũy kế tháng (F-15-10) | Σ phòng-đêm bán ÷ Σ phòng-đêm khả dụng (và Σ Doanh thu phòng ÷ …) từ ngày đầu của kỳ tới X (ngày 1 của tháng, hoặc ngày khách sạn bắt đầu hoạt động khi muộn hơn — Close sớm nhất, chưa có thì D); lũy kế Tổng doanh thu luôn từ ngày 1; ngày chưa đóng có Phòng bán > 0 mà Doanh thu phòng = 0 ⇒ ADR / RevPAR «-» + «Chưa ghi tiền phòng của ngày», lũy kế tới ngày liền trước | R-15-10-7, 9, 11, 48 |
| Phòng trống đêm mai | theo loại phòng VW-02 cho [D+1, D+2): Free = max(0, Total − Held); Vượt N = Held − Total | R-15-10-12 |
| Số ngày liền trước (Dashboard) | Công suất, ADR, RevPAR, Tổng doanh thu, nhãn số liệu của X − 1, cùng công thức và luật «-» | R-15-10-25 |
| 7 ngày / 14 đêm (Dashboard) | X − 6 … X: Công suất, Tổng doanh thu, nhãn; D+1 … D+14: Σ TotalRooms / Σ HeldRooms của VW-02, còn trống / vượt tính theo từng loại phòng rồi cộng (không phải dự báo) | R-15-10-26, 27 |
| Phòng bị loại khỏi mẫu số | số phòng của khách sạn − Σ TotalRooms VW-02 của đêm X (không âm); ngày đã chốt ⇒ không có | R-15-10-30 |
| Khách đến / đi (Dashboard) | cùng phép đếm của Khách đến và đi (F-15-06) cho Ngày xem, theo phòng-đơn | R-15-10-34 |
| Đơn đến chưa xếp phòng / Quá hạn trả phòng (Dashboard) | số ĐƠN có phòng-đơn Booked chưa gán phòng, nhận trong ngày D (lối tắt «Chưa xếp hôm nay» của Đặt phòng) · số phòng-đơn Checkin có ngày trả < D | R-15-10-35, 36 |
| Bộ đếm của module khác (Dashboard) | Sơ đồ phòng (số hiện tại), Đóng ngày (`LagDays`), Ca (Mở / yêu cầu Chờ duyệt), Đặt phòng (giữ chỗ quá hạn), Khiếu nại (đang mở / mức cao), Tồn kho ngày D (dòng Âm / Dưới định mức); thiếu quyền nguồn ⇒ không đọc, không trả | R-15-10-37…41 |
| Tồn (F-15-09) | Tồn tại X = Σ Import + Σ Adjustment − Σ Export (`Date` ≤ X) — VW-13; Đầu kỳ = tồn tại Từ − 1; Cuối kỳ = tồn tại Đến; phép kiểm Cuối = Đầu + Nhập + Điều chỉnh − Xuất | R-15-09-10…12 |
| Đền bù / điều chỉnh (F-15-12) | Đền bù: `Nature` 0, `BindingCode` COMPENSATION, `Page` ≠ 100; Điều chỉnh: `Nature` 0, ≠ COMPENSATION, `Page` ≠ 100, (`PostMode` 1) ∪ (`ReferentType` 2 ∧ `PostMode` 0/trống); Tổng cộng / Trong đó thuần = số đối của Σ `Total` / Σ `TotalFirstTax`; Giảm trừ = Tổng cộng đền bù + Tổng cộng điều chỉnh; Tỷ lệ = round½↑(Giảm trừ ÷ Doanh thu phòng × 100, 1) | R-15-12-9…19 |
| Điều chỉnh kiểm kê | `StockMovement` Adjustment trong kỳ nối `StockCountLine.StockMovementId` ⇒ phiếu (Người lập = `CreatedUser`, Người duyệt = `ResolvedUser`); nhóm (Người lập, Người duyệt, Tuần thứ Hai); giá trị = Σ |Quantity| × `UnitPrice` | R-15-12-23…27 |

Cộng cột tiền đã lưu, KHÔNG tính lại DC-04, KHÔNG làm tròn lại. «Nửa lên» = `AwayFromZero`.

## 4. Đọc nhất quán, lỗi và trần (OQ-M15-021)

- F-15-07 / 10 / 12: `ReadMark` = `Id` lớn nhất của `Transaction` khách sạn lúc đọc đầu; ngày < D lọc `Id ≤ mốc`; ngày D đọc lặp tới khi hai lượt giống nhau, tối đa 5 (R-15-07-21, R-15-10-19, R-15-12-29). F-15-05 / 06 / 09 không có `ReadMark` (R-15-05-40, R-15-09-24).
- Một truy vấn lỗi, quá 60 giây, phép kiểm cộng sai, VW-22 từ chối ⇒ «Lỗi tính báo cáo, vui lòng thử lại.», KHÔNG trả số nào; ghi nhật ký máy chủ (ILogger) tên phép kiểm, khách sạn, bộ lọc.
- Xuất ≤ 50.000 dòng, In ≤ 2.000 dòng; vượt ⇒ «Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc», không tệp, không nhật ký.
- Xuất / In ghi MỘT dòng `adm.Log` của PMS TRƯỚC (mã truy vết `M15-Fnn-EXPORT|PRINT`, bộ lọc bằng ngày và mã, «Tìm kiếm: có nhập», số dòng; KHÔNG họ tên khách) — không ghi được ⇒ «Không ghi được nhật ký thao tác, vui lòng thử lại.»; Xem / Xem chi tiết / Dashboard KHÔNG ghi.

## 5. Quyền (A-128 mục 4; SSO `Controller/Action`)

`OperationsReport/Index` (xem sáu báo cáo + Dashboard + ô lọc; số tiền trên Dashboard cần thêm `RevenueReport/Index`, máy chủ chặn — R-15-10-29; bộ đếm của module khác trên Dashboard cần thêm quyền `Index` của đúng nguồn: `RoomPlan`, `NightAudit`, `Shift`, `Reservation`, `Complaint` — R-15-10-41) · `OperationsReport/Detail` (M2, M3, M8) · `OperationsReport/Export` · `OperationsReport/Print`. Mã SRS `M15-Fnn-VIEW|VIEW_DETAIL|EXPORT|PRINT` chỉ là cột truy vết (A-09). Script `scripts/sql/2026-12-01_sso-112_operations-report.sql` (menu «Nghiệp vụ ▸ Báo cáo ▸ Vận hành», KHÔNG cấp quyền). Gộp quyền: decisions #3 chờ coder chốt.

## 6. Dữ liệu cá nhân

Chỉ họ tên khách (`FullName` VW-09; ẩn danh thì giá trị ẩn danh) ở Guest Ledger và Khách đến / đi; KHÔNG số giấy tờ, liên hệ, `FolioPageInfo`, VW-18 (R-15-05-20, R-15-06-31). F-15-07 / F-15-10 chỉ đếm. Ghi chú biến động kho (M8) hiện ở màn, KHÔNG xuất / in (R-15-09-23). Nhật ký chỉ có bộ lọc bằng mã + «Tìm kiếm: có nhập» + số dòng (R-15-05-47, R-15-06-29).

## 12. Ngoài phạm vi

Bảng đệm / chỉ mục báo cáo (R-15-05-49) · dự báo công suất, so sánh cùng kỳ, theo kênh bán (R-15-10-17) · thẻ riêng cho đơn chưa Check-in chỉ có dư nợ (OQ-M15-044) · F-15-01…04, 08, 13 (#46).
