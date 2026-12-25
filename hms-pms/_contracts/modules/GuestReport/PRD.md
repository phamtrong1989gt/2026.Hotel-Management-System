# PRD — GuestReport (Báo cáo khách) — MOD-15 · module #48 (A-133)

> Nguồn: `_plan/prompts/48-GuestReport.md` · `prep-prompt.md` «DEV CHỐT (A-133)» (chép ở mục 7 và `_session/decisions.md`) · tệp chức năng F-15-14 … F-15-19 ở `_architecture/features/` (quy tắc `R-…` là nguồn chuẩn — trích mã, KHÔNG chép) · conventions.md (H1, A-83) · khuôn #46 RevenueReport / #47 OperationsReport (A-124, A-128, A-131).

## 0. Mục tiêu

Quản lý khách sạn và Chủ sở hữu xem sáu báo cáo về KHÁCH của MỘT khách sạn (khách sạn của vai trò đang dùng — A-83) trong một khoảng ngày không vượt ngày hệ thống D: cơ cấu khách theo quốc tịch / hạng, tỷ lệ huỷ và không đến, số đêm và số khách trung bình, danh sách dịch vụ đã dùng, thanh toán của khách, báo cáo theo đơn (+ hộp chi tiết một đơn). Xem, Xuất Excel, In. Module KHÔNG sở hữu bảng, KHÔNG ghi bảng nghiệp vụ nào, KHÔNG lưu số liệu (R-15-14-1, R-15-15-1, BR-M15-004).

## 1. Màn hình

| # | Màn | Chức năng | Endpoint |
|---|---|---|---|
| M1 | Khách theo quốc tịch và hạng khách (khối tổng hợp + bảng) | F-15-14 | GetContext · GetGuestsByNationality · Export · Print |
| M2 | Tỷ lệ huỷ và NoShow (Theo loại phòng / Theo nhóm nguồn khách; Tính theo Ngày nhận / Ngày đặt) | F-15-15 | GetCancelNoShow · Export · Print |
| M3 | Số đêm lưu trú trung bình và số khách (theo loại phòng) | F-15-16 | GetStayLength · Export · Print |
| M4 | Danh sách dịch vụ sử dụng (một dòng một giao dịch, dòng con sản phẩm) | F-15-17 | GetServiceUsage · Export · Print |
| M5 | Báo cáo thanh toán của khách (bảng theo hình thức + bảng tiền mặt theo ca + bảng giao dịch) | F-15-18 | GetGuestPayments · Export · Print |
| M6 | Báo cáo theo đơn (+ cột Trạng thái đơn — DEV CHỐT 5) | F-15-19 | GetPartners · GetOrders · GetOrderRows · Export · Print |
| M7 | Hộp chi tiết một đơn (dialog-fullscreen, chỉ đọc) | F-15-19 | GetOrderDetail |

Mở màn KHÔNG tự chạy báo cáo (UI-15-xx-3). Một route FE `guest-report` + thanh chọn sáu báo cáo (khuôn #46 — DEV CHỐT 8); HOÃN UI/UX.

## 2. Kiểm bộ lọc (chung — R-15-14-7, R-15-15-7, R-15-16-9, R-15-17-7, R-15-18-7, R-15-19-7)

Thứ tự, lỗi đầu tiên: (1) ngày trống «Hãy chọn Từ ngày và Đến ngày» · (2) Từ > Đến «Từ ngày phải nhỏ hơn hoặc bằng Đến ngày» · (3) Đến > D «Đến ngày không được lớn hơn ngày hệ thống [D]» · (4) > 366 ngày «Khoảng ngày tối đa là 366 ngày». `ViewMode` / `BasisMode` / `OrderStatus` / `PaymentKinds` ngoài miền, cỡ trang ngoài {20, 50, 100} ⇒ «Tham số không hợp lệ». Chưa có `TimeSystem` ⇒ «Khách sạn chưa có ngày hệ thống». Mã loại phòng / loại dịch vụ / dịch vụ / đối tác / đơn không thuộc khách sạn ⇒ «Không tìm thấy dữ liệu.» cho CẢ yêu cầu (R-15-15-4, R-15-16-4, R-15-17-4, R-15-18-4, R-15-19-4). Riêng: F-15-18 ô Loại rỗng ⇒ «Hãy chọn ít nhất một loại» (R-15-18-9); ô Ca ≤ 0 ⇒ «Mã ca phải là số nguyên dương» (R-15-18-10); F-15-19 ô Số phòng không khớp phòng nào ⇒ «Không có phòng này trong khách sạn» (R-15-19-9). Ô tìm kiếm ≤ 50 ký tự, cắt khoảng trắng.

## 3. Định nghĩa chỉ số (DEV CHỐT 2 — theo đề xuất SRS OQ-M15-033 (a–f), OQ-M15-039 (a–c), OQ-M15-052; mã: `GuestReportMath`)

Ký hiệu: `RR` = phòng-đơn (VW-03); `G` = dòng khách của phòng-đơn (VW-21 = `ReservationRoomCustomer`); `T` = giao dịch (VW-05); date(x) = phần ngày; khoảng [Từ, Đến] tính cả hai đầu.

| Chỉ số | Công thức | Nguồn |
|---|---|---|
| Tập phòng-đơn lưu trú (F14) | `RR.Status` ∈ {Checkin 3, Checkout 4}, date(`CheckInTime`) ≤ Đến VÀ date(`CheckOutTime`) ≥ Từ (cả thuê giờ; trả đúng Từ vẫn vào) | R-15-14-10, 24 |
| Khách lưu trú (F14) | `CustomerId` KHÁC NHAU của `G` thuộc tập trên với date(`G.CheckInTime`) ≤ Đến và date(`G.CheckOutTime` ?? `RR.CheckOutTime`) ≥ Từ (khách đã gỡ trước Từ không tính) | R-15-14-11, 12 |
| Trong nước / Nước ngoài / Đã ẩn danh hoá (F14) | `IsAnonymized` ⇒ dòng «Đã ẩn danh hoá» (không chia); còn lại theo `Nationality.IsMainCurrency` (DEV CHỐT 3, A-15, A-58) | R-15-14-16, 19, 21 |
| Phòng-đơn lưu trú chưa gán khách (F14) | số `RR` của tập − số `ReservationRoomId` khác nhau có `G` được tính | R-15-14-14 |
| Tỷ trọng % | round½↑(Số dòng ÷ Tổng × 100, 1); Tổng 0 ⇒ «-» | R-15-14-22 |
| Tập phòng-đơn (F15, Ngày nhận) | date(`CheckInTime`) ∈ [Từ, Đến], `Status` ∈ {0…4}, mọi `RentalType`, loại phòng của ô (nếu chọn) | R-15-15-10, 21 |
| Tập phòng-đơn (F15, Ngày đặt) | phòng-đơn (Status 0…4) của đơn có `Reservation.CreatedDate` (giờ UTC+7) ∈ [Từ, Đến] | R-15-15-13, 22 |
| Đã đặt / Huỷ / Không đến | #tập / #`Status` Cancel 2 / #`Status` NoShow 0; đơn tạm giữ (`IsHold`) đếm như Booked (DEV CHỐT 2, OQ-M15-059) | R-15-15-11, 12 |
| Tỷ lệ huỷ / không đến / cả hai | round½↑(tử ÷ Đã đặt × 100, 1), mẫu 0 ⇒ «-»; hàng Tổng = tổng ÷ tổng | R-15-15-17 |
| Phí huỷ ghi trong kỳ | Σ `T.Total`, `Nature` 0, `BindingCode` CANCEL_FEE, `DateSystem` ∈ kỳ (NGÀY GHI SỔ, không đổi theo Tính theo); dòng = loại phòng của `UseReservationRoomId` / nhóm của đơn; chưa gán CANCEL_FEE và không có giao dịch ⇒ «-» + cảnh báo | R-15-15-18…20, 23 |
| Tập phòng-đơn (F16) | `Status` Checkout, `RentalType` Day, date(`CheckOutTime`) ∈ kỳ, loại phòng của ô | R-15-16-8 |
| Số đêm (F16, F19) | max(0, date(`CheckOutTime`) − date(`CheckInTime`)); trả cùng ngày ⇒ 0 vẫn trong mẫu; thuê giờ ⇒ 0 (F19) | R-15-16-12, R-15-19-17 |
| Số khách (F16) | `GuestCount` = số `G` chưa gỡ (`CheckOutTime` trống) của phòng-đơn; 0 vẫn trong mẫu | R-15-16-14 |
| Trung bình (F16) | Tổng ÷ Số phòng-đơn, round½↑ 2 chữ số; hàng Tổng = tổng ÷ tổng | R-15-16-13…17 |
| Thuê giờ không tính (F16) | đếm `RR` Checkout, `RentalType` Hour, date(`CheckOutTime`) ∈ kỳ (không đọc dòng) | R-15-16-10, 19 |
| Phạm vi giao dịch (F17) | `T.Nature` 0, `DateSystem` ∈ kỳ; hộp huỷ TẮT ⇒ `Page` ≠ 100 | R-15-17-12…14 |
| Nhãn Loại giao dịch | trang 100: `ReferentType` 1 «Giao dịch đảo dấu», còn lại «Đã huỷ»; khác: trống «Giao dịch thường», 2 «Điều chỉnh», 3 «Ghi lại» (OQ-M15-039 a) | R-15-17-16 |
| Hàng Tổng (F17) | số giao dịch + Σ `TotalDiscount`, `TotalFirstTax`, `TotalService`, `TotalTax`, `Total` (gom ở CSDL — `CountAsync` / `SumAsync`); dòng con sản phẩm KHÔNG cộng | R-15-17-24, 26 |
| Lệch (F17) | `Total` ≠ `TotalFirstTax` + `TotalService` + `TotalTax` ⇒ nhãn «Lệch n đồng» + dải ≤ 20 dòng + tổng số dòng lệch, KHÔNG chặn | R-15-17-20 |
| Số tiền (F18) | −`T.Total` (Thanh toán / Đặt cọc / Ghi công nợ dương, Hoàn tiền âm — OQ-M15-052) | R-15-18-17, 31 |
| Thực thu (F18) | Thanh toán + Đặt cọc + Hoàn tiền (số đối); Ghi công nợ KHÔNG vào (OQ-M15-039 b) | R-15-18-24, 25 |
| Thu / Chi theo ca (F18) | chỉ `IsCash` true, KHÔNG lọc trang: Thu = Σ \|Total\| của T âm, Chi = Σ Total của T dương, nhóm `HasRealCash` = 0 ⇒ dòng «Sửa sổ không có tiền thật» của ca; Thực thu tiền mặt = Thu − Chi | R-15-18-26…28 |
| Kiểm chéo (F18) | Σ Thực thu tiền mặt (bảng ca) = Σ Thực thu dòng «Tiền mặt: Có» (bảng hình thức); KHÔNG chạy khi có ô Ca và hộp huỷ tắt (kèm chú thích) | R-15-18-29 |
| Tập đơn (F19) | Ngày trả / Ngày nhận: đơn có ≥ 1 `RR` (Booked, Checkin, Checkout) có date(Check-out / Check-in) ∈ kỳ; Ngày ghi giao dịch: đơn có ≥ 1 `T` `DateSystem` ∈ kỳ; + Trạng thái đơn (Checkin / Checkout / tất cả), Đối tác, Số phòng (OQ-M15-039 c) | R-15-19-10…13 |
| Tiền đơn (F19, cả đời đơn) | Tiền phòng = Σ Revenue `BindingCode` ∈ {ROOM_DAY, ROOM_HOUR, EAL_IN, EAL_OUT} (không giảm giá) · Giảm giá toàn đơn = Σ Revenue `IsDiscountTrans` · Dịch vụ khác = Revenue còn lại · Tổng cộng = Σ Revenue · Đã thanh toán = −Σ Payment kind 0, 1, 2 · Ghi công nợ đối tác = −Σ kind 3 · Còn lại = Tổng cộng − Đã thanh toán | R-15-19-19…21 |
| Kiểm `Balance` (F19) | Còn lại − Ghi công nợ = Σ `Balance` các bill của đơn (VW-22 `GetBillsAsync`); lệch ở lần Xem ⇒ chạy lại MỘT lần với mốc mới, vẫn lệch ⇒ lỗi (DEV CHỐT 2, OQ-M15-051) | R-15-19-22 |
| Công nợ đối tác còn lại (F19) | Σ `Outstanding` của dòng công nợ (VW-20 `PartnerDebtReader`, tại D) thuộc đơn; CHỈ ĐỂ XEM | R-15-19-23 |

Cộng cột tiền ĐÃ LƯU, KHÔNG tính lại DC-04, KHÔNG làm tròn lại. Thứ tự dòng: F14 số khách ↓ rồi tên, «Chưa phân hạng», «Đã ẩn danh hoá» cuối; F15 Đã đặt ↓ rồi tên, «Chưa xếp nhóm» cuối; F16 Số phòng-đơn ↓ rồi tên; F17 / F18 `DateSystem`, `Id`; F19 theo R-15-19-14.

## 4. Đọc nhất quán, lỗi và trần (DEV CHỐT 1, OQ-M15-021, OQ-M15-056)

- `ReadMark` = `Id` lớn nhất của `Transaction` khách sạn lúc đọc đầu (khuôn #46); phần ngày < D lọc `Id ≤ mốc`; phần ngày D đọc LẶP tới khi hai lượt liền nhau cùng chữ ký, tối đa 5 lượt, không ổn định ⇒ «Lỗi tính báo cáo, vui lòng thử lại.» (R-15-15-25, R-15-17-31, R-15-18-34). F-15-19 dùng một mốc cho mọi lô, không tách ngày D (R-15-19-32).
- Lật trang F-15-17 / F-15-18 / F-15-19 gửi lại `ReadMark` (0 ≤ mốc ≤ hiện tại — 0 = khách sạn chưa có giao dịch lúc Xem; sai ⇒ PARAM_INVALID); hàng Tổng chỉ tính ở lần gọi đầu. F-15-19 lật trang mà lệch `Balance` ⇒ «Lỗi tính báo cáo…» (KHÔNG đổi mốc ngầm — người dùng bấm Xem lại; điều phối chốt sau review #48); tên khách đại diện (VW-09 FullName) chỉ tra cho đơn của TRANG đang xem và cho Xuất / In.
- Gom ở CSDL khi làm được (`CountAsync` / `SumAsync` / `SearchPagedAsync` — hàng Tổng F17, số dòng F18, trang chi tiết F19); còn lại cộng trong bộ nhớ trên PHÉP CHIẾU cột với TRẦN CỨNG đếm TRƯỚC khi đọc: phòng-đơn ≤ 100.000, dòng khách ≤ 200.000, giao dịch ≤ 200.000 mỗi lần đọc; vượt ⇒ RANGE_TOO_HEAVY «Kỳ quá dài, dữ liệu vượt giới hạn tính một lần — hãy thu hẹp khoảng ngày», không trả nửa vời (A-131 mục 2). Vòng cộng kiểm token huỷ; trần 60 giây.
- Danh sách mã của query GET / body gửi dạng «3,1» (`CommaSeparatedIntListBinder` + `CommaSeparatedListJsonConverter` — A-131 mục 1).
- Phân trang ở máy chủ: cỡ 20 / 50 / 100 (mặc định 50); hàng Tổng trên TOÀN kết quả.
- Xuất ≤ 50.000 dòng (F17: kể cả dòng con), In ≤ 2.000 dòng; vượt ⇒ «Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc» (dấu chấm nghìn vi-VN), không tệp, không nhật ký.
- Một truy vấn lỗi / quá 60 giây / phép kiểm cộng sai ⇒ «Lỗi tính báo cáo, vui lòng thử lại.», KHÔNG trả số nào; ghi nhật ký MÁY CHỦ (ILogger) tên phép kiểm + khách sạn + bộ lọc + ≤ 20 mã; thông điệp riêng của khung nhìn KHÔNG chuyển cho người dùng.

## 5. Quyền (DEV CHỐT 7; SSO `Controller/Action`)

`GuestReport/Index` (sáu báo cáo + ô lọc) · `GuestReport/Detail` (hộp chi tiết đơn M7) · `GuestReport/Export` · `GuestReport/Print`. Mã SRS `M15-F14…F19-VIEW|VIEW_DETAIL|EXPORT|PRINT` chỉ là cột truy vết (A-09); tên `Reporting/…` của tệp chức năng là đề xuất cũ, thay bằng bốn quyền này (A-131 gộp quyền). Script `scripts/sql/2026-12-01_sso-114_guest-report.sql` (menu «Nghiệp vụ ▸ Báo cáo ▸ Khách», nhóm «Báo cáo» đã có — KHÔNG cấp quyền).

## 6. Dữ liệu cá nhân (DEV CHỐT 4)

KHÔNG số giấy tờ, KHÔNG liên hệ khách, KHÔNG `FolioPageInfo` (BR-M15-012, R-15-17-33). F-15-14 / F-15-15 / F-15-16 KHÔNG hiện họ tên ⇒ VW-09 chỉ xin `NationalityId`, `GuestClassId`, `IsAnonymized` (bỏ `FullName`). F-15-17 / 18 / 19 hiện `RepresentativeGuestName` (VW-09 `FullName`) / `OrdererFullName`. Ghi chú tự do (F-15-17 `Note`) hiện ở màn, KHÔNG xuất / KHÔNG in (OQ-M15-043). Nhật ký Xuất / In chỉ có ngày + mã + cờ + số dòng; ô tìm kiếm ghi «Tìm kiếm: có nhập» (R-15-17-38, R-15-18-41, R-15-19-40).

## 7. DEV CHỐT (A-133) — chép nguyên từ prep-prompt.md

1. Khuôn #46 RevenueReport / #47 OperationsReport (A-124, A-128, A-131): đọc qua dịch vụ / view có sẵn (VW-01, 03, 04, 05, 06, 07, 09, 10, 20 của module chủ), KHÔNG sửa tệp module khác; tổng hợp ở CSDL, hoặc nếu cộng trong bộ nhớ thì trần quét cứng, đếm trước khi đọc, vượt trần trả lỗi rõ (RANGE_TOO_HEAVY); trần Xuất 50.000 / In 2.000 / 60 giây; mọi List<int> / List<enum> trên query / body có CommaSeparated*ListBinder + JsonConverter, kèm test bind thật.
2. Định nghĩa chỉ số theo đề xuất SRS: OQ-M15-033 (a–f), OQ-M15-039 (a–c), OQ-M15-052 quy ước dấu; đơn tạm giữ đếm như Booked (OQ-M15-059); đọc lặp phần ngày D tối đa 5 lượt (OQ-M15-056); F-15-19 chạy lại một lần với mốc đọc mới trước khi báo lệch (OQ-M15-051).
3. «Trong nước» = Nationality.IsMainCurrency (A-15, A-58), khách đã ẩn danh vào dòng riêng.
4. Ghi chú tự do (F-15-17): hiện ở màn, KHÔNG xuất / KHÔNG in (OQ-M15-043). Nhật ký không chứa dữ liệu cá nhân. Báo cáo không hiện họ tên ⇒ không đọc FullName của VW-09.
5. F-15-19 THÊM cột Trạng thái đơn. F-15-18 không có ô lọc Người ghi (theo bảng Trường dữ liệu). Ô Ca nhập mã ca (D89 phương án A).
6. Không thêm chỉ mục (BR-M15-004 chưa đo); ghi backlog.
7. Quyền GuestReport/Index · Detail · Export · Print; script 2026-12-01_sso-114_guest-report.sql, menu «Báo cáo ▸ Khách» dưới nhóm «Báo cáo» ĐÃ CÓ trong HMS.SSO (con của «Nghiệp vụ», khớp cách sso-110 khai), KHÔNG cấp quyền, KHÔNG tạo nhóm gốc thừa.
8. FE: route con theo khuôn #46 (6 báo cáo + thanh chọn), control có sẵn, HOÃN UI/UX; lối mở đơn / Folio chỉ hiện khi có quyền.
9. Test số liệu trên dữ liệu gieo + đột biến công thức; hai lượt (spec,be rồi fe), một review.

## 12. Ngoài phạm vi

Ghi bất kỳ bảng nghiệp vụ nào; bảng đệm EP-06 / chỉ mục mới (DEV CHỐT 6 — backlog); chọn ca từ danh sách VW-11 (D89 phương án B); tách nhãn «Tạm giữ» (OQ-M15-059); dựng PDF ở máy chủ (In = xem trước của trình duyệt). **Đổi 2026-12-20** (dev, QP-11): «In» nay tải PDF dựng ở dịch vụ báo cáo DevExpress, nên mục PDF ở máy chủ không còn ngoài phạm vi.
