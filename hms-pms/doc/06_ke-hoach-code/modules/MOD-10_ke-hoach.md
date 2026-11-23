---
id: PLAN-MOD-10
type: plan
module: MOD-10
title: Kế hoạch code MOD-10 Ca làm việc
version: 0.1
status: draft
srs_version: 0.12
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---
# Kế hoạch code MOD-10 Ca làm việc

Giả định công nghệ (người dùng đã đồng ý, không phải điều SRS quy định): backend .NET 10 kiến trúc modular monolith, mỗi MOD là một module có ranh giới dữ liệu và giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE; giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho công ty, nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký (`AuditLog`) do core của người dùng cung cấp qua một adapter. Cách core thực hiện chưa biết.

Cách đọc file này: mã BR, AC, OQ, VW, CMD, EV, TX, GATE, NA, XF, CF, INV, DC, GAP trỏ vào `SRS/docs/modules/MOD-10_ca-lam-viec/` (file chức năng `04_F01` đến `04_F09`, `05_du-lieu.md`, `06_tich-hop.md`, `07_nghiem-thu*.md`, `08_diem-mo.md`) và hợp đồng `SRS/docs/03_luong-xuyen-module.md` (mục 3.4 cổng, mục 3.5 danh mục NA, mục 7 khoá). Kích cỡ story: S khoảng một ngày, M hai đến ba ngày, L bốn đến sáu ngày cho một người; không có XL vì XL đã tách. Nhóm `F00` là việc nền chung của module, không phải chức năng của SRS. Tên điểm vào API và tên lớp trong file này là đề xuất.

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt | Tầng 3 Vệ tinh (mục 3.1 hợp đồng); đợt 4 cùng MOD-12 và MOD-13, sau MOD-08 (đợt 3) |
| Phụ thuộc xuống | MOD-02 (VW-07: tên khách sạn, CF-31) và MOD-08 (VW-05: sổ giao dịch theo `ShiftId`). MOD-11 KHÔNG nằm trong `depends_on`: MOD-10 nhận EV-10 và EV-11 do MOD-11 phát và đăng ký kiểm vào GATE-05 và GATE-06 do MOD-11 làm chủ; MOD-10 không đọc VW-01 vì ca độc lập với ngày kinh doanh |
| Module phụ thuộc vào module này | Không có (`used_by` rỗng). Quan hệ ngược chỉ qua cổng và sự kiện: MOD-08 chạy kiểm của MOD-10 ở GATE-09 và GATE-07, MOD-11 chạy kiểm ở GATE-05 và GATE-06, MOD-14 nhận EV-14, MOD-15 sẽ đọc VW-11 khi có báo cáo ca (EP-06) |
| Quy mô SRS | 9 chức năng (M10-F01 đến M10-F09), 115 BR, 161 AC, 46 OQ trong đó 8 còn mở, 2 luồng LF, 27 mã hành động (5 mã nhạy cảm; hai mã khoản chi khai `inherit_from` của mã duyệt ca; năm mã danh mục ca khai `inherit_from` của mã cấu hình) |
| Mức rủi ro | Cao: tiền mặt thật của quầy được đối soát ở đây (chênh lệch, đếm mù, hai người duyệt), ca giữ khoá `Shift` độc quyền hai chiều với khoá chia sẻ `Shift` của MOD-08 nên sai thứ tự khoá gây khoá chết hoặc ghi tiền vào ca đã đóng |
| Việc nền tảng phải có trước | `CommandRequest` có cột phụ do MOD-10 khai, `EventOutbox` và `EventInbox` giao ít nhất một lần, bộ chạy cổng GATE-05 và GATE-06 của MOD-11 (xem mục 8 dòng N-1) |
| Story trong file này | 45 story: 9 S, 23 M, 13 L, không có XL (chi tiết mục 6) |

## 2. Mô hình dữ liệu cần cài

### 2.1 Bảng do MOD-10 làm chủ (bảy bảng mới)

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `Shift` (định danh và trạng thái) | `Id`; `HotelId`; `UserId` (chủ ca, mã người dùng của core); `Status` 0 Open, 1 Closed, 2 PendingClose; `OpenedAt`; `ClosedAt`; `CloseKind` 0 Normal hoặc 1 Forced; `ClosedByUserId`; `ApprovedByUserId`; `ShiftDefinitionId` trống được, bất biến sau Mở ca (0.4.46) | Duy nhất có điều kiện: (`HotelId`, `UserId`) khi `Status` khác 1, tức tối đa một ca chưa đóng mỗi người mỗi khách sạn (INV-18) | `05_du-lieu.md`; BR-M10-003, BR-M10-004, BR-M10-113; INV-18 | Ca Closed bất biến: không sửa, không xoá, không mở lại (BR-M10-005). Giờ là giờ máy chủ UTC+7, không có cột múi giờ (D28) |
| `Shift` (tiền và số đếm) | `OpeningCash` decimal(15,2) từ 0; `OpeningReason`; `OpenNote`; `ExpectedCash` (chỉ lưu khi Closed); `CountedCash`; `Difference`; `DifferenceReason`; `ForceReason`; `CloseNote`; `FirstCountedCash`; `FirstCountedAt`; `RecountCount` int mặc định 0; `LastViewedCountedCash`; `SuggestedOpeningCash` | Không | BR-M10-010, BR-M10-011, BR-M10-073, BR-M10-102, BR-M10-104 | `ExpectedCash` của ca chưa đóng luôn tính ra, không lưu (BR-M10-010). Ca cũ trước 0.4.0 có `FirstCountedCash` trống và `RecountCount` bằng 0 (CR-14) |
| `Shift` (ngưỡng đã áp, cột mới 0.4.46 và 0.4.47) | `ThresholdAtClose` decimal(15,2) trống được; `ThresholdAtCloseSet` bit mặc định 0: MOD-10 đặt 1 lúc đóng ca kể cả khi chưa đặt CF-05 | Không | BR-M10-106, BR-M10-087; OQ-M10-046 đã đóng | `ThresholdAtCloseSet` bằng 1 và `ThresholdAtClose` trống nghĩa là lúc đóng chưa đặt ngưỡng nên NA-13 (b) không xét; bằng 0 là ca cũ, so với CF-05 hiện hành |
| `ShiftCloseRequest` | `Id`; `HotelId`; `ShiftId`; `Status` 0 Pending, 1 Approved, 2 Rejected, 3 Withdrawn; `CountedCash`; `ExpectedCash`; `Difference`; `DifferenceReason`; `CloseNote`; `ThresholdAtRequest`; `DecisionNote`; bốn cột audit | Duy nhất có điều kiện: `ShiftId` khi `Status` bằng 0 (một yêu cầu chờ duyệt mỗi ca) | BR-M10-030, BR-M10-031, BR-M10-037 | Chuyển trạng thái đúng một lần từ Pending, không xoá. Nội bộ, không công bố |
| `ShiftCashMovement` | `Id`; `HotelId`; `ShiftId`; `Type` 0 NopKet hoặc 1 ChiTienMat; `Amount` số nguyên đồng từ 1, tối đa 13 chữ số; `Reason`; `IsVoided`; `VoidReason`; `ApprovalStatus` trống, 0 Pending, 1 Confirmed, 2 Rejected (chỉ khoản Chi); `DecidedByUserId`; `DecidedAt`; `DecisionNote`; `Recipient` nvarchar(200) | Chỉ mục (`ShiftId`) và (`HotelId`, `ApprovalStatus`) cho bảng chờ xác nhận | BR-M10-066 đến 071, BR-M10-079 đến 082, BR-M10-094 | Không xoá dòng: huỷ khoản là đặt `IsVoided` khi ca còn Open. Khoản Chi chờ xác nhận vẫn tính vào tiền kỳ vọng, khoản Bị từ chối thì không (BR-M10-081) |
| `ShiftOpeningEdit` | `Id`; `HotelId`; `ShiftId`; `OldOpeningCash`; `NewOpeningCash`; `EditReason`; `CreatedDate`; `CreatedUser` | Chỉ mục (`ShiftId`) | BR-M10-024; INV-01 | Chỉ ghi thêm, không sửa, không xoá; mỗi lần sửa một dòng |
| `ShiftDayCut` | `Id`; `HotelId`; `NightAuditLogId` (tham chiếu mềm tới `NightAuditLog` của MOD-11); `Action` 0 Close hoặc 1 Reopen; `BusinessDate` và `CutByUserId` trống được; `CutAt`; `EventId`; `CreatedDate` | Duy nhất (`HotelId`, `NightAuditLogId`) và duy nhất `EventId` | BR-M10-061, BR-M10-105; INV-01 | Chỉ ghi thêm; ghi đúng một dòng cho mỗi sự kiện, gặp lại sự kiện thì bỏ qua. Không có khoá ngoại tới bảng của MOD-11 |
| `ShiftSetting` | `Id`; `HotelId` duy nhất; `DifferenceThreshold` (CF-05); `PayoutApprovalLimit` (CF-19); `MaxRecountCount` (CF-20); `AllowOtherShiftCarryOver` bit mặc định 1 (CF-24); `SharedCashDrawer` bit mặc định 0 (CF-44); `MaxShiftHours` int trống nghĩa là 24, từ 1 đến 168 (CF-45); bốn cột audit | Duy nhất (`HotelId`) | BR-M10-051 đến 053, BR-M10-076 đến 078, BR-M10-097, BR-M10-098 | Thiếu dòng nghĩa là không ngưỡng, không hạn mức, không giới hạn đếm lại, CF-24 bật, CF-44 Tắt, CF-45 bằng 24 (CR-07). Lưu so `ExpectedUpdatedDate`; `UpdatedDate` bằng `CreatedDate` khi tạo dòng |
| `ShiftDefinition` | `Id`; `HotelId` bất biến; `Name` nvarchar(100); `StartTime` và `EndTime` kiểu giờ phút (giờ kết thúc nhỏ hơn giờ bắt đầu là ca qua nửa đêm); `IsActive` mặc định 1; `Order` int từ 0 đến 9999; bốn cột audit | Duy nhất (`HotelId`, `Name`) không phân biệt hoa thường sau khi cắt khoảng trắng | BR-M10-107 đến 111, BR-M10-115 | Bảng mới 0.4.46. Không xoá, chỉ ngừng dùng. Chỉ `Shift.ShiftDefinitionId` công bố qua VW-11 |

### 2.2 Bảng MOD-10 chỉ đọc hoặc dùng chung

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `Transaction` (MOD-08) | Qua VW-05: `Id`, `ReservationId`, `ServiceId`, `ServiceName`, `Nature`, `PaymentKind`, `IsCash`, `Total`, `ShiftId`, `ReferentId`, `ReferentType`, `DateSystem`, `PaymentRef`, `HasRealCash`, `CreatedDate`, `CreatedUser` | - | BR-M10-009, BR-M10-012, BR-M10-091 | Không ghi, không sửa, không gỡ `ShiftId`. NA-12 đọc `Shift` theo `ShiftId` của giao dịch không lọc `HotelId`, chỉ để so; đây là ngoại lệ có tên của INV-05 (BR-M10-086) |
| `Hotel` (MOD-02) | `Name`, `GateRunTimeoutSeconds` (CF-31) | - | VW-07; BR-M10-015 | Đọc mỗi lệnh ghi để đặt thời hạn chờ khoá |
| `CommandRequest`, `EventOutbox`, `EventInbox`, `AuditLog` | Hạ tầng nền tảng và core; `CommandRequest` có các cột phụ do MOD-10 khai cho Đóng ca và Đóng cưỡng bức: mã nguyên nhân của `ERR-STATE` (`EXPECTED_CASH_DOI` hoặc `SO_DEM_KHAC_LAN_XEM`), `ShiftId`, `CountedCash`, cờ đã dùng của `RejectedCloseRequestId` | Duy nhất (`HotelId`, `RequestId`) | DC-08, DC-10; BR-M10-014, BR-M10-093, BR-M10-102 | MOD-10 không sở hữu các bảng này. Cột phụ của `CommandRequest` cần nền tảng cho phép mở rộng |

### 2.3 Dữ liệu khởi tạo (seed)

MOD-10 không có dữ liệu khởi tạo bắt buộc: không tạo trước dòng `ShiftSetting` (CR-07) và không tạo trước ca định nghĩa (khách sạn tự khai ở M10-F09, ví dụ ca sáng, chiều, đêm). Mọi giá trị mặc định khi thiếu dòng cấu hình nằm ở mô tả `ShiftSetting` phía trên và phải do mã đọc cấu hình trả về, không ghi vào bảng.

## 3. Lệnh ghi và giao diện lập trình đề xuất

Tên điểm vào dưới đây là đề xuất. Tiền tố chung `/api/hotels/{hotelId}`; `hotelId` khớp ngữ cảnh khách sạn đã chọn (INV-05). Mọi lệnh ghi mang `requestId` do giao diện sinh khi mở hộp thoại (BR-M10-014; riêng Xem chênh lệch sinh theo BR-M10-101) và chạy trong TX-14: khoá chia sẻ `TimeSystem` rồi khoá độc quyền dòng `Shift` (BR-M10-015). Máy chủ kiểm đầu vào độc lập với giao diện trước khi lấy khoá (BR-M10-103). MOD-10 không có lệnh CMD công bố cho module khác. Các hàng ghi "trong tiến trình" là giao diện nội bộ giữa module.

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| `GET /shifts/mine` | M10-F01-VIEW, M10-F02-VIEW | - | - | Không | Ca chưa đóng của người dùng ở khách sạn đang chọn; không trả tiền kỳ vọng (BR-M10-025, BR-M10-065) |
| `POST /shifts` | M10-F01-OPEN | `openingCash` từ 0, `openingReason` khi khác số bàn giao, `shiftDefinitionId` tuỳ chọn, `openNote` | `ERR-STATE` (đã có ca chưa đóng; ca của người khác còn mở khi CF-44 bật), `ERR-BUSY`, "Tiền mặt đầu ca phải là số nguyên không âm" | TX-14: `TimeSystem` chia sẻ; khi CF-44 bật thêm khoá độc quyền theo phạm vi các dòng `Shift` của khách sạn | Ràng buộc duy nhất (INV-18) là chốt cuối cho hai thiết bị mở cùng lúc (BR-M10-004, BR-M10-021, BR-M10-092) |
| `PUT /shifts/{shiftId}/opening-cash` | M10-F01-EDIT_OPENING | `newOpeningCash`, lý do 1 đến 500 ký tự | `ERR-STATE` (ca PendingClose hoặc đã đóng) | TX-14 | Chỉ chủ ca, chỉ khi `Status` bằng 0; ghi `ShiftOpeningEdit` (BR-M10-024) |
| `POST /shifts/{shiftId}/count-previews` | M10-F02-CLOSE (bước Xem chênh lệch), M10-F04-FORCE_CLOSE | `countedCash`, `requestId`, `rejectedCloseRequestId` tuỳ chọn | `ERR-STATE`; chặn khi còn khoản Chi chờ xác nhận; chặn khi Đếm lại vượt CF-20 | TX-14; chủ ca ghi `FirstCountedCash`, `FirstCountedAt`, `LastViewedCountedCash` và tăng `RecountCount`; quản lý ở đóng cưỡng bức chỉ tính, không ghi vào ca | Lệnh ghi vì phải lưu số đếm và nhật ký; trả sáu số tiền chỉ trong kết quả lệnh này (đếm mù, BR-M10-028, BR-M10-065, BR-M10-101) |
| `POST /shifts/{shiftId}/closures` | M10-F02-CLOSE | `countedCash` đúng bằng số đã Xem, `expectedCashSeen`, `differenceReason`, `closeNote`, `rejectedCloseRequestId` | `ERR-STATE` ("Số đếm khác số bạn đã xem chênh lệch", `ExpectedCash` đã đổi, còn khoản Chi chờ xác nhận), `ERR-BUSY` | TX-14: khoá độc quyền `Shift` nên chờ các giao dịch ghi tiền giữ khoá chia sẻ `Shift` | Không vượt CF-05: đóng ngay (Closed, EV-14); vượt CF-05: ghi `ShiftCloseRequest` Pending và `Status` sang PendingClose (BR-M10-029 đến 032, BR-M10-102) |
| `POST /shift-close-requests/{requestId}/withdrawals` | M10-F02-WITHDRAW | Lý do rút | `ERR-STATE` | TX-14 | Ca về Open để làm tiếp (BR-M10-031) |
| `GET /shift-close-requests` | M10-F03-VIEW | Trạng thái, trang | - | Không | Mặc định lọc Chờ duyệt, cũ nhất trước (BR-M10-038) |
| `POST /shift-close-requests/{requestId}/approvals` và `.../rejections` | M10-F03-APPROVE, M10-F03-REJECT | `decisionNote` 1 đến 500 ký tự | `ERR-STATE`; "Người duyệt phải khác người đóng ca" | TX-14: tính lại số liệu rồi đóng | Duyệt đóng ca theo số đã đếm, `ApprovedByUserId` là người duyệt; từ chối đưa ca về Open (BR-M10-033 đến 037) |
| `GET /shifts?status=unclosed` | M10-F04-VIEW | Trang | - | Không | Cảnh báo ca mở quá `MaxShiftHours` giờ (BR-M10-064) |
| `POST /shifts/{shiftId}/forced-closures` | M10-F04-FORCE_CLOSE | `countedCash`, `forceReason`, `requestId` | `ERR-STATE`, `ERR-BUSY` | TX-14 | Chặn ca của chính mình và ca PendingClose; không áp CF-05 và CF-20; hành động nhạy cảm (BR-M10-039 đến 043) |
| `GET /shifts` và `GET /shifts/{shiftId}/handover-report` | M10-F05-VIEW, M10-F05-VIEW_DETAIL | Khoảng ngày theo giờ mở, người dùng, trạng thái; mặc định 7 ngày; `includeTransactions` | - | Không | Báo cáo sáu khối; ca Closed dùng số đã lưu, ca chưa đóng tính ra (BR-M10-044 đến 049) |
| `POST /shifts/{shiftId}/handover-report/prints` | M10-F05-PRINT | `includeTransactions` | - | Không | Chỉ ghi nhật ký in; bản in dựng ở giao diện (BR-M10-096) |
| `GET /shift-settings` và `PUT /shift-settings` | M10-F06-VIEW, M10-F06-EDIT | CF-05, CF-19, CF-20, CF-24, CF-44, CF-45, `expectedUpdatedDate`, `requestId` | `ERR-STATE` ("Cấu hình ca đã được người khác đổi"); cảnh báo mềm khi khách sạn một người dùng | TX-14 nhẹ: không khoá `Shift` | Đổi chỉ áp cho thao tác mới (CR-09, BR-M10-053) |
| `GET /shift-day-cuts` | M10-F07-VIEW | Khoảng ngày theo `CutAt`, mặc định 7 ngày | - | Không | Chỉ đọc, không có nút sửa hoặc xoá (BR-M10-099) |
| `GET /shifts/{shiftId}/cash-movements`, `POST /shifts/{shiftId}/cash-movements` | M10-F08-VIEW, M10-F08-ADD | `type`, `amount`, `reason`, `recipient` (chỉ Nộp két) | `ERR-STATE` (ca không Open); `Amount` sai bị từ chối | TX-14 | Khoản Chi vượt CF-19 ghi Chờ xác nhận, vẫn tính vào tiền kỳ vọng (BR-M10-066 đến 070, BR-M10-079) |
| `POST /cash-movements/{movementId}/voids` | M10-F08-VOID | `voidReason` | `ERR-STATE` | TX-14 | Đặt `IsVoided`, không xoá dòng (BR-M10-069) |
| `GET /cash-movements/pending`, `POST /cash-movements/{movementId}/confirmations` và `.../rejections` | M10-F08-VIEW, M10-F08-CONFIRM, M10-F08-REJECT | `decisionNote` | `ERR-STATE`; "người xác nhận phải khác người chi" | TX-14 | Xác nhận hoặc từ chối bởi người thứ hai, khoản Bị từ chối không còn tính vào tiền kỳ vọng (BR-M10-080 đến 082) |
| `GET /shift-definitions`, `POST /shift-definitions`, `PUT /shift-definitions/{id}` | M10-F09-VIEW, M10-F09-ADD, M10-F09-EDIT | `name`, `startTime`, `endTime`, `order`, `expectedUpdatedDate`, `confirmUsed` | `ERR-STATE`; trùng tên | Không khoá `Shift` | Sửa tên hoặc giờ của ca đã được chọn cần xác nhận kèm `ConfirmUsed` (BR-M10-112) |
| `POST /shift-definitions/{id}/deactivation` và `.../reactivation` | M10-F09-DEACTIVATE, M10-F09-REACTIVATE | - | `ERR-STATE` | Không khoá `Shift` | Ca Ngừng dùng không hiện ở Mở ca và Mở ca không nhận mã đó (BR-M10-111) |
| Trong tiến trình: `IShiftGateCheck` cho GATE-09, GATE-07, GATE-05, GATE-06 | Kiểm của MOD-10 (M10-F07) | Ngữ cảnh của cổng: người thực hiện, `HotelId`, loại thao tác, `Nature`, `IsCash`, danh sách mã giao dịch gốc | Vướng `CA_CHUA_MO`, `CA_CHO_DUYET` và các mã NA (mục 4.4) | Khoá chia sẻ `Shift` giữ tới hết giao dịch của MOD-08 (TX-05, TX-07, TX-21) | Trả `ShiftId` và `SourceShiftClosed` theo từng mã gốc trong một lần gọi (BR-M10-054 đến 058) |

## 4. Khung nhìn đọc công bố và tiêu thụ (VW), sự kiện phát và nhận (EV), cổng đăng ký (GATE), kiểm Đóng ngày (NA)

### 4.1 Khung nhìn MOD-10 công bố

| Khung nhìn | Nội dung | Người đọc | Nguồn mã |
|---|---|---|---|
| VW-11 | Ca đang mở của một người dùng trong một khách sạn; số liệu thu chi của một ca (`TotalCashIn`, `TotalCashOut`, `TotalDrop`, `TotalPayout`, `ExpectedCash`); `ShiftDefinitionId` | Chưa có người đọc ở giai đoạn 1; báo cáo mới thêm qua EP-06 (MOD-15) | BR-M10-062 |

### 4.2 Khung nhìn MOD-10 tiêu thụ

| Khung nhìn | Dùng để | Chủ | Nguồn mã |
|---|---|---|---|
| VW-05 dạng gom theo `ShiftId` | Một lần, không phân trang, trả hai tổng tách dấu `TotalPositive` và `TotalNegative` theo nhóm (`IsCash`, `HasRealCash`) để tính `TotalCashIn`, `TotalCashOut`, `ExpectedCash` | MOD-08 | BR-M10-009, BR-M10-072, BR-M10-091 |
| VW-05 dạng danh sách theo `ShiftId` | Từng trang tối đa 100 dòng cho bảng tổng hợp theo phương thức, bảng theo ngày kinh doanh và bảng Giao dịch của ca; không dùng khoá nhóm `ServiceId` của dạng gom | MOD-08 | BR-M10-046, BR-M10-049, BR-M10-072 |
| VW-05 lọc cho NA | Theo `DateSystem` (một ngày), `IsCash`, `ShiftId` kể cả trống, `HotelId` | MOD-08 | BR-M10-085 đến 087 |
| VW-07 | `Hotel.Name` cho báo cáo; `Hotel.GateRunTimeoutSeconds` (CF-31) | MOD-02 | BR-M10-015 |
| VW-01 | Không đọc: ca độc lập với ngày kinh doanh, danh sách ca lọc theo ngày đồng hồ UTC+7 | MOD-11 | `06_tich-hop.md` |

### 4.3 Sự kiện

| Sự kiện | Chiều | Payload chính | Nguồn mã |
|---|---|---|---|
| EV-14 Ca được đóng | Phát, không đồng bộ, ghi vào `EventOutbox` trong chính giao dịch đóng ca; MOD-14 nhận | Mã ca, `UserId` (chủ ca), `ClosedByUserId` (người bấm lệnh làm ca sang Closed, ở đường duyệt là người duyệt), `CloseKind`, `Difference`, `DifferenceReason`, `FirstCountedCash`, `RecountCount` | BR-M10-063 |
| EV-10 Ngày được đóng | Nhận, không đồng bộ, từ MOD-11 | `NightAuditLogId` (mã đối tượng), ngày, người thực hiện và thời điểm đóng trong phong bì; `WarningCount`, `HighWarningCount` MOD-10 không đọc | BR-M10-061, BR-M10-105 |
| EV-11 Ngày được mở lại | Nhận, không đồng bộ, từ MOD-11 | `NightAuditLogId`, ngày được mở lại, người thực hiện và thời điểm trong phong bì | BR-M10-061, BR-M10-105 |

Mỗi sự kiện nhận ghi đúng một dòng `ShiftDayCut`; gặp lại thì bỏ qua theo `EventId`; phong bì thiếu trường vẫn ghi dòng với cột trống (BR-M10-105).

### 4.4 Cổng GATE và kiểm NA

| Cổng hoặc kiểm | Vai trò MOD-10 | Điều kiện và mã vướng | Nguồn mã |
|---|---|---|---|
| GATE-09 Ghi giao dịch tiền | Đăng ký kiểm | Dịch vụ `IsCash` cần ca Open của người thực hiện, thiếu thì chặn `CA_CHUA_MO` "Bạn chưa mở ca"; Payment khác gán `ShiftId` nếu có ca; trả `ShiftId`, `SourceShiftClosed` | BR-M10-054 đến 057 |
| GATE-07 Huỷ giao dịch | Đăng ký kiểm | Huỷ giao dịch tiền mặt cần ca Open của người huỷ; ca PendingClose của người huỷ bị chặn `CA_CHO_DUYET`; trả `ShiftId` cho giao dịch đảo dấu | BR-M10-058 |
| GATE-06 Mở lại ngày, Sửa ngày | Đăng ký kiểm | Mở lại ngày: chưa có ca nào mở sau thời điểm Close (ca mở từ trước Close của mọi người được miễn kể cả đóng sau Close); Sửa ngày: chưa có ca mở hoặc đóng từ 00:00 của `FromDate`; vướng `CA_SAU_DONG_NGAY`, `CA_CHUA_NHAN_SU_KIEN` | BR-M10-060, BR-M10-084, BR-M10-105 |
| NA-08 | GATE-05 | `CA_CON_MO`: ca chưa đóng của người dùng khác; Cảnh báo khi CF-24 bật và ca mở không quá `MaxShiftHours`, Chặn khi CF-24 tắt hoặc ca mở quá `MaxShiftHours` giờ | BR-M10-059 |
| NA-11 | GATE-05 | `TIEN_MAT_KHONG_CA` mức Chặn: giao dịch tiền mặt ngày D không có `ShiftId`; bỏ dòng `HasRealCash` bằng 0 khỏi tiền kỳ vọng nhưng vẫn phải có ca | BR-M10-085 |
| NA-12 | GATE-05 | (a) `GIAO_DICH_GAN_CA_SAI` Cảnh báo cần lý do: gắn ca đã đóng trước thời điểm ghi hoặc ca khác khách sạn; (b) `GIAO_DICH_KHAC_CHU_CA` Cảnh báo: gắn ca của người khác | BR-M10-086 |
| NA-13 | GATE-05 | Ca có `ClosedAt` trong khoảng nửa mở (`DayStartAt`, `DayEndAt`]: (a) `CA_DONG_LECH_SO_LIEU` Cảnh báo cần lý do; (b) `CA_THIEU_GIAI_TRINH` Cảnh báo, so ngưỡng đã lưu `ThresholdAtClose`; (c) `CA_GHI_SAU_DEM_DAU` Cảnh báo, khoản ghi sau lần đếm đầu | BR-M10-087, BR-M10-095, BR-M10-106 |
| NA-14 | GATE-05 | `CA_NGUOI_DONG_QUA_24H` Cảnh báo: ca của chính người đóng ngày mở quá `MaxShiftHours` giờ | BR-M10-088 |

NA-11, NA-12, NA-13 chạy cả ở Rà soát dữ liệu theo từng ngày (XF-33); NA-08 và NA-14 không. Mỗi kiểm viết dạng tập (một truy vấn theo khách sạn), trả đúng một dòng kết quả kể cả khi đạt, tối đa 200 dòng vướng chi tiết, mỗi vướng mang `ActorUser`, `ActedAt`, `FixLink` (BR-M10-083, BR-M10-089, BR-M10-090). Ở chế độ Rà soát không khoá `TimeSystem`.

## 5. Màn hình và thành phần giao diện

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M10-F01 | Màn trạng thái ca của tôi; hộp thoại Mở ca | Trạng thái, giờ mở, thời gian đã mở, tiền đầu ca, ô Ca định nghĩa, nút Dùng số bàn giao, ô Lý do khác số bàn giao, ô Ghi chú | Nút Mở ca khoá khi đã có ca chưa đóng, hoặc khi CF-44 bật và còn ca của người khác; chưa có ca thì hiện "Bạn chưa mở ca"; không hiện tiền kỳ vọng | Ô Ca là gợi ý theo giờ UTC+7, không ràng buộc giờ mở và giờ đóng (BR-M10-113) |
| M10-F01 | Hộp thoại Sửa tiền đầu ca | Ô tiền đầu ca, ô Lý do | Chỉ hiện khi người dùng có ca Open; khoá khi form chưa hợp lệ | Tiền chỉ nhận số nguyên không âm, tối đa 13 chữ số, hiển thị có dấu phân cách |
| M10-F02 | Màn Đóng ca | Ô tiền mặt cuối ca, nút Xem chênh lệch, nút Đếm lại, các số sau khi Xem, ô Lý do chênh lệch, ô Ghi chú, nút Đóng ca, hộp xác nhận, bảng khoản nộp két và chi | Số kỳ vọng ẩn tới khi Xem chênh lệch; sau khi Xem ô số đếm khoá, Đếm lại ẩn số và mở khoá ô; nút Đóng ca khoá khi `Difference` khác 0 mà thiếu lý do hoặc còn khoản Chi chờ xác nhận | Đếm mù có bản chất phía máy chủ: số chỉ có trong kết quả lệnh Xem (BR-M10-065) |
| M10-F02 | Hộp thoại Rút yêu cầu đóng ca | Ô Lý do rút | Chỉ hiện khi ca PendingClose của chính người dùng | - |
| M10-F03 | Bảng yêu cầu đóng ca; hộp thoại Duyệt; hộp thoại Từ chối | Bộ lọc trạng thái, cột chủ ca, giờ gửi, tiền đầu ca, tiền kỳ vọng, tiền đếm, chênh lệch, lý do, ô ghi chú | Nút Duyệt và Từ chối khoá trên dòng của chính người dùng; xác nhận khoá khi thiếu ghi chú | Mặc định lọc Chờ duyệt (BR-M10-038) |
| M10-F04 | Bảng ca chưa đóng; hộp thoại Đóng cưỡng bức | Cột mã ca, người dùng, giờ mở, thời gian đã mở, tiền đầu ca, trạng thái; ô tiền đếm, Xem chênh lệch, Đếm lại, ô lý do | Nút khoá trên ca của chính người dùng và ca Chờ duyệt đóng | Quản lý vẫn thấy tiền kỳ vọng ở Danh sách ca (OQ-M10-036) |
| M10-F05 | Danh sách ca; màn Báo cáo bàn giao ca | Bộ lọc ngày, người dùng, trạng thái; cột Mã ca; sáu khối báo cáo; tuỳ chọn In kèm danh sách giao dịch; nút In | In chỉ hiện trong màn báo cáo | Ca Closed cho cùng một bộ số ở mọi lần xem và in (BR-M10-048) |
| M10-F06 | Màn Ngưỡng chênh lệch và tham số kiểm soát | Công tắc và ô cho CF-05, CF-19, CF-20, CF-24, CF-44, CF-45 | Lưu khoá khi giá trị sai | Cảnh báo mềm khi khách sạn chỉ có một người dùng (OQ-M10-030) |
| M10-F07 | Màn nhật ký mốc đóng ngày đã nhận | Bộ lọc ngày, bảng `ShiftDayCut` (loại, ngày, thời điểm, người thực hiện) | Chỉ đọc | Mặc định 7 ngày gần nhất; hiện "Không rõ" khi phong bì thiếu người (BR-M10-099) |
| M10-F08 | Bảng khoản nộp két và chi; hộp thoại Nộp két và Chi tiền mặt; hộp thoại Huỷ khoản; bảng Khoản chi chờ xác nhận | Số tiền, lý do, người nhận (chỉ Nộp két), nhãn "Đã huỷ", nút Xác nhận và Từ chối | Huỷ khoản chỉ ở ca Open của chủ ca; xác nhận khoá khi người dùng là người chi | Dòng chữ "Khoản chi chỉ để đối soát tiền mặt của ca, không thay chứng từ chi" |
| M10-F09 | Màn Danh mục ca | Bảng tên, giờ bắt đầu, giờ kết thúc, qua nửa đêm, thứ tự, trạng thái, số ca đã chọn; hộp thoại Thêm hoặc Sửa; Ngừng dùng; Dùng lại | Lưu khoá khi form sai; sửa tên hoặc giờ của ca đã chọn cần xác nhận | Mặc định lọc Tất cả, sắp theo Thứ tự |

## 6. Danh sách story

| Mã story | Tiêu đề | Loại | Phụ thuộc | Kích cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M10-F00-01 | Lược đồ bảy bảng của ca và ràng buộc duy nhất có điều kiện INV-18 | dữ liệu | Nền tảng migration | L | BR-M10-001 đến 007; AC-M10-001 đến 004, 012 đến 014, 046 | Ràng buộc duy nhất là chốt cuối cho hai lần Mở ca cùng lúc |
| ST-M10-F00-02 | Khung lệnh TX-14: `RequestId`, kiểm đầu vào máy chủ, khoá `TimeSystem` rồi `Shift`, `ERR-BUSY` | lệnh | Nền tảng `CommandRequest`; MOD-02 VW-07 | L | BR-M10-014, 015, 016, 103; AC-M10-006, 101, 103, 118, 122, 125, 128 | Thứ tự khoá và thời hạn chờ CF-31 cộng 5 giây; lỗi nhập phải bị từ chối trước khi lấy khoá |
| ST-M10-F00-03 | Bộ tính số liệu ca (LF-M10-01) từ VW-05 dạng gom và dạng danh sách | khung nhìn | ST-M08-F01-03, ST-M08-F01-04 (VW-05 của MOD-08) | L | BR-M10-008 đến 013, 046, 049, 072, 091; AC-M10-009 đến 012, 086, 106, 139, 143, 145 | Tiền kỳ vọng bằng đầu ca cộng thu trừ chi trừ nộp két trừ chi tiền mặt; bỏ dòng `HasRealCash` bằng 0 |
| ST-M10-F00-04 | Đăng ký 27 mã hành động, khai `inherit_from`, adapter core, AuditLog | lệnh | Adapter core | S | BR-M10-016, 018, 114; AC-M10-019, 025, 072, 161 | Năm mã nhạy cảm bắt buộc lý do và nhật ký trước và sau |
| ST-M10-F00-05 | Bộ kiểm thử đồng thời của ca: hai phiên có rào chắn, giữ khoá giả lập | kiểm thử | F00-02 | M | AC-M10-046, 062, 101, 118, 128; INV-18 | Phải xong trước các story kiểm thử của F01 đến F08; chạy trên đúng loại CSDL sản xuất |
| ST-M10-F01-01 | Lệnh Mở ca (TX-14) và kiểm một ca chưa đóng | lệnh | F00-01, F00-02 | M | BR-M10-019 đến 021, 023, 113; AC-M10-001 đến 003, 005, 101, 126, 154, 156 | Hai thiết bị cùng mở: một ca, lệnh kia nhận `ERR-STATE` |
| ST-M10-F01-02 | Lệnh Sửa tiền đầu ca và `ShiftOpeningEdit` | lệnh | F01-01 | S | BR-M10-024; AC-M10-006, 085, 102, 127 | Ca PendingClose không sửa được |
| ST-M10-F01-03 | Số bàn giao đầu ca và két chung CF-44 (khoá theo phạm vi dòng `Shift`) | lệnh | F01-01, F06-01 | M | BR-M10-022, 092, 097, 104; AC-M10-004, 066, 100, 111, 127, 128 | Hai lệnh Mở ca cùng lúc khi CF-44 bật chỉ một qua; lấy số bàn giao ở ca Closed gần nhất của chính người mở, hoặc của khách sạn khi CF-44 bật |
| ST-M10-F01-04 | Giao diện Mở ca, Sửa tiền đầu ca và ô chọn ca định nghĩa | giao diện | F01-01, F01-02, F09-01 | M | BR-M10-019 đến 022, 025, 113; AC-M10-001 đến 007, 154, 156 đến 158 | Nút Dùng số bàn giao; lý do bắt buộc khi khác số bàn giao |
| ST-M10-F01-05 | Kiểm thử F01 | kiểm thử | F01-01 đến 04 | M | AC-M10-001 đến 007, 066, 085, 100 đến 102, 118, 126 đến 128, 154 đến 158 | Nhóm T-1 và T-12 mục 7 |
| ST-M10-F02-01 | Lệnh Xem chênh lệch: đếm mù, `FirstCountedCash`, `RecountCount`, CF-20, `LastViewedCountedCash` | lệnh | F00-03, F00-02 | L | BR-M10-027, 028, 065, 073 đến 075, 101; AC-M10-009, 016, 046, 064, 067 đến 070, 075, 103 đến 105, 120 đến 124, 148 | Số kỳ vọng chỉ nằm trong kết quả của chính lệnh Xem; chủ ca ghi vào ca, quản lý thì không |
| ST-M10-F02-02 | Lệnh Đóng ca không cần duyệt (LF-M10-02): lưu `ExpectedCash`, `Difference`, ngưỡng đã áp, EV-14 | lệnh | F02-01 | L | BR-M10-026, 029, 032, 093, 102, 106; AC-M10-009, 010, 015 đến 017, 103, 123, 124, 148, 150, 151 | Đóng ca chờ các giao dịch ghi tiền đang giữ khoá chia sẻ `Shift`; số đếm khác số đã Xem là `ERR-STATE` |
| ST-M10-F02-03 | Lệnh gửi yêu cầu duyệt khi vượt CF-05 và Rút yêu cầu | lệnh | F02-02, F06-01 | M | BR-M10-030, 031; AC-M10-013, 014, 081, 114 | Ca sang PendingClose, tối đa một yêu cầu Pending; đổi CF-05 sau không đổi yêu cầu đang chờ (BR-M10-037) |
| ST-M10-F02-04 | Chặn đóng khi còn khoản Chi chờ xác nhận và ERR-STATE do `RejectedCloseRequestId` | lệnh | F02-01, F08-01 | M | BR-M10-075, 093, 101; AC-M10-103, 120, 121, 124, 148 | Cột phụ `CommandRequest` do MOD-10 khai (mục 2.2) |
| ST-M10-F02-05 | Giao diện Đóng ca: đếm mù, Xem chênh lệch, Đếm lại, lý do, hộp xác nhận, Rút yêu cầu | giao diện | F02-01 đến 04 | L | BR-M10-025, 027, 028, 029, 065, 102; AC-M10-009, 010, 016, 017, 067 đến 070, 104 | Không cache số kỳ vọng ở giao diện ngoài kết quả lệnh Xem |
| ST-M10-F02-06 | Kiểm thử F02 và nhóm đếm mù, ngưỡng, đồng thời | kiểm thử | F02-01 đến 05 | M | AC-M10-009, 010, 013 đến 017, 046, 062, 064, 067 đến 070, 081, 103 đến 105, 114, 117, 119 đến 124, 129, 148, 150, 151 | Nhóm T-2, T-3, T-4 mục 7 |
| ST-M10-F03-01 | Lệnh Duyệt và Từ chối chênh lệch (người thứ hai) | lệnh | F02-03 | M | BR-M10-033 đến 037; AC-M10-019 đến 022, 024, 069, 114, 119, 150 | Người duyệt khác chủ ca; ghi chú bắt buộc; duyệt tính lại số liệu dưới khoá |
| ST-M10-F03-02 | Giao diện danh sách yêu cầu và hộp thoại duyệt, từ chối | giao diện | F03-01 | M | BR-M10-033, 034, 038; AC-M10-019, 020, 023, 114 | Khoá nút trên dòng của chính người dùng |
| ST-M10-F03-03 | Kiểm thử F03 | kiểm thử | F03-01, F03-02 | S | AC-M10-019 đến 024 | Nhóm T-4 mục 7 |
| ST-M10-F04-01 | Lệnh Đóng cưỡng bức (không áp CF-05 và CF-20) | lệnh | F02-01 | L | BR-M10-039 đến 043; AC-M10-025 đến 030, 069, 081, 087, 094, 119, 121, 123 | Hành động nhạy cảm; Xem chênh lệch của quản lý không ghi vào ca; ca chưa có số đếm đầu thì lệnh đóng ghi bằng số đếm của chính nó |
| ST-M10-F04-02 | Giao diện bảng ca chưa đóng và hộp thoại Đóng cưỡng bức | giao diện | F04-01 | M | BR-M10-039, 040, 042, 064; AC-M10-025 đến 030, 087 | Cảnh báo ca mở quá số giờ cấu hình |
| ST-M10-F04-03 | Kiểm thử F04 | kiểm thử | F04-01, F04-02 | S | AC-M10-025 đến 030, 087, 094, 121 | Nhóm T-5 mục 7 |
| ST-M10-F05-01 | Khung nhìn danh sách ca: bộ lọc, phân trang, cột `ShiftId` | khung nhìn | F00-01 | M | BR-M10-044, 050, 100; AC-M10-031, 032, 054, 106, 115, 120, 129 đến 132 | Mặc định 7 ngày theo `OpenedAt`; phân trang DC-14 |
| ST-M10-F05-02 | Khung nhìn báo cáo bàn giao ca: sáu khối, tổng hợp theo phương thức, theo ngày kinh doanh, bảng giao dịch | khung nhìn | F00-03, F05-01 | L | BR-M10-045 đến 049, 096; AC-M10-033 đến 036, 063, 064, 086, 105, 106, 115 | Ca Closed dùng số đã lưu; chia theo `DateSystem` chứ không theo ngày mở ca (BR-M10-013) |
| ST-M10-F05-03 | Giao diện danh sách ca, báo cáo bàn giao ca và in | giao diện | F05-01, F05-02 | L | BR-M10-044 đến 049, 096; AC-M10-031 đến 036, 054, 130 đến 132 | Tuỳ chọn In kèm danh sách giao dịch, phụ lục phân trang |
| ST-M10-F05-04 | Kiểm thử F05 | kiểm thử | F05-01 đến 03 | M | AC-M10-031 đến 036, 054, 063, 064, 086, 105, 106, 115, 120, 129 đến 132 | Quy mô ca 250 giao dịch (T-13 mục 7) |
| ST-M10-F06-01 | Lệnh lưu `ShiftSetting` (CF-05, CF-19, CF-20, CF-24, CF-44, CF-45) | lệnh | F00-01, F00-02 | M | BR-M10-051 đến 053, 076 đến 078, 097, 098; AC-M10-022, 038 đến 041, 074, 076 đến 078, 095, 104, 111, 112, 126, 133 | So `ExpectedUpdatedDate`; chưa có dòng thì hai người lưu cùng lúc chỉ một dòng được tạo |
| ST-M10-F06-02 | Giao diện tham số kiểm soát ca | giao diện | F06-01 | S | BR-M10-051, 052, 076, 077; AC-M10-038 đến 041, 076 đến 078 | Cảnh báo khách sạn một người dùng cần số người dùng từ core (OQ-M10-030) |
| ST-M10-F06-03 | Kiểm thử F06 | kiểm thử | F06-01, F06-02 | S | AC-M10-038 đến 041, 074, 076 đến 078, 095, 111, 112, 133 | Nhóm T-11 mục 7 |
| ST-M10-F07-01 | Kiểm GATE-09 và GATE-07: `ShiftId`, `CA_CHUA_MO`, `CA_CHO_DUYET`, `SourceShiftClosed` theo danh sách mã | lệnh | F00-01; MOD-08 GATE-09, GATE-07 | L | BR-M10-054 đến 058; AC-M10-014, 042 đến 047, 084, 108, 135, 137, 139, 146, 147 | Khoá chia sẻ `Shift` giữ tới hết giao dịch của MOD-08; ca đóng giữa lúc kiểm và lúc ghi thì `ERR-STATE` |
| ST-M10-F07-02 | Kiểm GATE-06 và nhận EV-10, EV-11 ghi `ShiftDayCut` | lệnh | F00-01; MOD-11 GATE-06 | L | BR-M10-060, 061, 084, 105; AC-M10-050 đến 054, 079, 136, 141, 149 | Miễn ca mở từ trước Close của mọi người dùng; phong bì thiếu trường |
| ST-M10-F07-03 | Kiểm NA-08 và NA-14 theo CF-24 và CF-45 | lệnh | F07-07, F06-01 | M | BR-M10-059, 064, 088; AC-M10-048, 049, 065, 077, 078, 095, 096, 111, 113, 144 | Ca của người đóng ngày kéo qua ngày mới không chặn |
| ST-M10-F07-04 | Kiểm NA-11 và NA-12 | lệnh | F07-07 | M | BR-M10-085, 086; AC-M10-088 đến 092, 160 | NA-12 đọc `Shift` không lọc `HotelId` chỉ để so (ngoại lệ INV-05) |
| ST-M10-F07-05 | Kiểm NA-13 (a), (b), (c) với ngưỡng đã lưu | lệnh | F07-07, F02-02 | L | BR-M10-087, 095; AC-M10-093, 094, 097, 098, 107, 109, 110, 140, 151 | Tính lại `ExpectedCash` bỏ dòng `HasRealCash` 0; ca cũ so CF-05 hiện hành |
| ST-M10-F07-06 | Công bố VW-11 và phát EV-14 | khung nhìn | F02-02 | M | BR-M10-062, 063; AC-M10-055, 056, 083, 117, 119, 142, 158 | Payload thêm `FirstCountedCash`, `RecountCount`; `ClosedByUserId` ở đường duyệt là người duyệt |
| ST-M10-F07-07 | Khung chung của kiểm dạng tập, ngữ cảnh GATE-05, `ActorUser`, `ActedAt`, `FixLink`, chế độ Scan | lệnh | F00-01; MOD-11 bộ chạy cổng | M | BR-M10-083, 089, 090; AC-M10-048, 079, 080, 088 đến 091, 093, 096 đến 099, 110, 131 | Mỗi kiểm một dòng kết quả kể cả khi đạt; tối đa 200 dòng chi tiết |
| ST-M10-F07-08 | Giao diện nhật ký mốc đóng ngày đã nhận | giao diện | F07-02 | S | BR-M10-061, 099; AC-M10-052 đến 054, 116, 136, 138, 141 | - |
| ST-M10-F07-09 | Kiểm thử F07 và nhóm cổng, NA, mốc đóng ngày | kiểm thử | F07-01 đến 08 | L | AC-M10-014, 042 đến 056, 065, 077 đến 080, 083 đến 084, 088 đến 099, 107 đến 110, 113, 116, 117, 119, 131, 135 đến 142, 144, 146, 147, 149, 151, 158, 160 | Nhóm T-8, T-9, T-10 mục 7 |
| ST-M10-F08-01 | Lệnh ghi và huỷ khoản Nộp két và Chi tiền mặt, hạn mức CF-19 | lệnh | F00-02 | M | BR-M10-066 đến 070, 079, 094; AC-M10-011, 057 đến 063, 070 đến 075, 102, 109, 121, 126, 134 | Khoản vượt CF-19 ghi Chờ xác nhận nhưng vẫn trừ tiền kỳ vọng vì tiền đã ra khỏi két |
| ST-M10-F08-02 | Lệnh xác nhận và từ chối khoản Chi (người thứ hai) | lệnh | F08-01 | M | BR-M10-080 đến 082; AC-M10-072, 073, 075, 085 | Khoản Bị từ chối không còn tính vào `TotalPayout` (OQ-M10-021) |
| ST-M10-F08-03 | Giao diện khoản nộp két, chi tiền mặt, huỷ khoản, bảng chờ xác nhận | giao diện | F08-01, F08-02 | M | BR-M10-066, 067, 069, 071, 082; AC-M10-057 đến 063, 071, 072 | Dòng nhắc khoản chi không thay chứng từ |
| ST-M10-F08-04 | Kiểm thử F08 | kiểm thử | F08-01 đến 03 | S | AC-M10-011, 057 đến 063, 070 đến 075, 085, 109, 134 | Nhóm T-7 mục 7 |
| ST-M10-F09-01 | Lệnh Thêm, Sửa, Ngừng dùng, Dùng lại ca định nghĩa, `UsedCount`, xác nhận khi đổi | lệnh | F00-01, F00-02 | M | BR-M10-107 đến 112, 115; AC-M10-152 đến 156, 159 | Sửa tên hoặc giờ của ca đã chọn cần `ConfirmUsed` |
| ST-M10-F09-02 | Giao diện danh mục ca | giao diện | F09-01 | M | BR-M10-107 đến 112; AC-M10-152 đến 156, 159, 161 | Cột "Số ca làm việc đã chọn" |
| ST-M10-F09-03 | Kiểm thử F09 | kiểm thử | F09-01, F09-02 | S | AC-M10-152 đến 159, 161 | Nhóm T-11 mục 7 |

## 7. Nhóm kiểm thử khó phải có

Điều kiện chung của mục này. Thứ nhất, chạy trên đúng loại cơ sở dữ liệu sản xuất vì khoá chia sẻ `Shift`, khoá độc quyền `Shift` và ràng buộc duy nhất có điều kiện của INV-18 là hành vi của cơ sở dữ liệu. Thứ hai, bộ dựng hai phiên có rào chắn, mỗi kịch bản lặp ít nhất 200 lần. Thứ ba, sau mỗi kịch bản kiểm bất biến: không giao dịch nào mang `ShiftId` của ca Closed được ghi sau khi ca đóng (trừ giao dịch gốc đã có), mỗi (`HotelId`, `UserId`) có tối đa một ca chưa đóng, `ExpectedCash` lưu của ca Closed bằng số tính lại từ VW-05 bỏ dòng `HasRealCash` bằng 0. Tiền dùng đúng số VND nguyên đồng của AC.

| Nhóm | Kịch bản và ví dụ số | Kết quả bắt buộc | Dải AC | Cách kiểm |
|---|---|---|---|---|
| T-1 Mở ca đồng thời | A mở ca trên hai thiết bị cùng lúc với hai `RequestId` khác nhau; khách sạn bật CF-44 có ca S6 của B Open, B đóng S6 rồi D và E gửi Mở ca cùng lúc; quản lý tắt CF-44 khi D đã có ca Open | Đúng một ca được tạo, lệnh còn lại `ERR-STATE` "Bạn đang có ca chưa đóng từ [giờ mở]"; với CF-44 chỉ một trong D và E qua; không có ca thứ hai | AC-M10-101, 128 | Hai phiên có rào chắn; kiểm ràng buộc duy nhất bằng chèn trực tiếp |
| T-2 Đóng ca xen với ghi tiền hoặc ghi khoản | A có ca S1; phiên 1 ghi thanh toán tiền mặt 200,000 (giữ khoá chia sẻ `Shift`), phiên 2 bấm Đóng ca; làm lại với lệnh Ghi khoản 100,000 thay cho ghi tiền | Một trong hai kết quả: giao dịch xong trước (Đóng ca chờ rồi `ERR-STATE` vì `ExpectedCash` đã đổi, ca vẫn Open, giao dịch thuộc ca) hoặc Đóng ca xong trước (giao dịch bị chặn "Bạn chưa mở ca"); không bao giờ có giao dịch mang `ShiftId` ca Closed | AC-M10-046, 062; AC-M08-126 | Hai phiên có rào chắn; phối hợp MOD-08 (TX-05) |
| T-3 Đếm mù, đếm lại và số đã Xem | Tiền đầu ca 2,000,000, thu 2,200,000 nên `ExpectedCash` 4,200,000; CF-20 bằng 1; A Xem lần đầu với 4,200,000, rồi một giao dịch thu 100,000 xen vào (4,300,000), A đóng với số cũ; gọi thẳng lệnh Đóng ca với số 4,100,000 khác số đã Xem | `ERR-STATE` "Số đếm khác số bạn đã xem chênh lệch" hoặc `ExpectedCash` đã đổi, kèm mã nguyên nhân (`SO_DEM_KHAC_LAN_XEM` hoặc `EXPECTED_CASH_DOI`) trong `CommandRequest`; chỉ khi nguyên nhân là `EXPECTED_CASH_DOI` thì lần Xem kế tiếp mang `RejectedCloseRequestId` không tăng `RecountCount` và không bị CF-20 chặn, còn sau `SO_DEM_KHAC_LAN_XEM` lần Xem vẫn tính là đếm lại; số kỳ vọng không lộ trước khi Xem | AC-M10-009, 010, 103, 104, 148 | Kiểm tích hợp; kiểm máy chủ không trả số kỳ vọng ở mọi điểm vào trước khi Xem |
| T-4 Ngưỡng, duyệt, từ chối và rút | CF-05 bằng 100,000; ca có `ExpectedCash` 4,000,000 đếm 3,850,000 (chênh −150,000) thì PendingClose; đếm 3,900,000 (−100,000) đóng ngay; ca khách sạn chưa có ngưỡng đếm 3,000,000 đóng ngay; quản lý M khác chủ ca duyệt; quản lý đổi CF-05 sang 500,000 sau khi gửi | Yêu cầu giữ `ThresholdAtRequest` 100,000 và vẫn cần duyệt; duyệt đóng theo số đã đếm, `ApprovedByUserId` là M; chính chủ ca không duyệt được; từ chối hoặc rút đưa ca về Open | AC-M10-013, 019 đến 024, 081, 114, 150 | Kiểm tích hợp, thêm hai phiên duyệt cùng một yêu cầu |
| T-5 Đóng cưỡng bức | Ca S3 của B Open từ 22:00 hôm qua, `ExpectedCash` 3,100,000; quản lý M đếm 3,000,000 | Xem chênh lệch của M không ghi `FirstCountedCash` hay `RecountCount` của ca; sau Xem hiện `Difference` −100,000; không áp CF-05, CF-20; chặn ca của chính M và ca PendingClose; ca chưa có số đếm đầu thì lệnh đóng ghi hai cột bằng số của chính nó | AC-M10-025 đến 030, 087, 094, 121 | Kiểm tích hợp |
| T-6 Tiền kỳ vọng và `HasRealCash` | Đầu ca 2,000,000, thanh toán 1,500,000 và đặt cọc 500,000 cho `ExpectedCash` 4,000,000; 250 giao dịch tiền mặt thu 100,000 cộng đầu ca 1,000,000 cho 26,000,000; dòng đảo dấu +500,000 `HasRealCash` 1 và +5,000,000 `HasRealCash` 0 cho 1,500,000 | Dòng `HasRealCash` bằng 0 không vào `TotalCashIn`, `TotalCashOut`, `ExpectedCash`; NA-13 (a) tính lại bỏ dòng này nên không báo lệch giả; một lần đọc VW-05 dạng gom, không phân trang | AC-M10-009, 012, 086, 106, 107, 139, 143, 145 | Kiểm tích hợp với VW-05 thật của MOD-08 |
| T-7 Khoản chi vượt hạn mức | CF-19 bằng 500,000: Chi 500,000 ghi thẳng, Chi 500,001 và 2,000,000 chờ xác nhận, Nộp két 5,000,000 không áp hạn mức; người chi tự xác nhận; khoản Bị từ chối; Đóng ca khi còn khoản chờ | Khoản bằng hạn mức không cần xác nhận; người xác nhận phải khác người chi; Đóng ca bị chặn khi còn khoản Chờ xác nhận; khoản Bị từ chối không tính vào tiền kỳ vọng | AC-M10-057 đến 063, 070 đến 075, 085 | Kiểm tích hợp |
| T-8 Cổng ghi và huỷ tiền mặt | Huỷ giao dịch tiền mặt thu 500,000 ghi ở ca S1 đã Closed: B có ca S2 Open, C không có ca, E có ca PendingClose | B được trả `ShiftId` S2 cho giao dịch đảo dấu; C bị chặn "Bạn chưa mở ca"; E bị chặn `CA_CHO_DUYET`; giao dịch gốc giữ S1; `SourceShiftClosed` đúng cho Closed và PendingClose theo từng mã gốc trong một lần gọi | AC-M10-042 đến 047, 084, 108, 135, 137, 146, 147 | Kiểm tích hợp với MOD-08 thật hoặc bản giả có cùng hợp đồng cổng |
| T-9 Mở lại ngày và sửa ngày | Dòng Close mới nhất lúc T bằng 01:00; ca của B mở 22:00 trước T và còn Open, hoặc đóng 03:00 sau T; ca của C mở 02:00 sau T; phong bì thiếu `CutByUserId` hoặc `NightAuditLogId` hoặc `BusinessDate` | Ca mở từ trước Close của mọi người được miễn kể cả đóng sau Close; ca mở sau Close vướng; thiếu trường vẫn ghi `ShiftDayCut` với cột trống; sự kiện gặp lại bỏ qua | AC-M10-050 đến 054, 079, 136, 141, 149 | Kiểm tích hợp với MOD-11 thật hoặc bản giả có cùng phong bì |
| T-10 Kiểm NA-08, NA-11 đến NA-14 | CF-24 bật và tắt; ca mở quá `MaxShiftHours`; giao dịch tiền mặt ngày D không có `ShiftId`; giao dịch gắn ca khác khách sạn; ca có số liệu lưu lệch số tính lại; ca ghi sau lần đếm đầu; ngưỡng đã lưu so ngưỡng hiện hành | Mỗi kiểm một dòng kết quả kể cả khi đạt; đúng mức và mã vướng của mục 4.4; tối đa 200 dòng chi tiết; ở Rà soát chỉ NA-11, NA-12, NA-13 chạy theo từng ngày và không khoá `TimeSystem` | AC-M10-048, 049, 088 đến 099, 107, 109, 110, 140, 144, 151, 160 | Kiểm tích hợp với bộ chạy cổng của MOD-11 |
| T-11 Cấu hình và danh mục nhiều người cùng lưu | Hai quản lý cùng mở M10-F06 với cùng `UpdatedDate`, khách sạn chưa có dòng `ShiftSetting`; hai quản lý cùng sửa ca "Chiều" đã được chọn ở 3 ca làm việc | Lệnh sau nhận `ERR-STATE`; không tạo dòng thứ hai; không ghi đè; sửa tên hoặc giờ của ca đã chọn cần xác nhận, chỉ đổi `Order` thì không | AC-M10-111, 112, 133, 155 | Hai phiên có rào chắn |
| T-12 Thời hạn chờ khoá | Đóng ngày giữ khoá độc quyền `TimeSystem` quá CF-31 giây cộng 5 giây; A bấm Mở ca; sau khi nhả khoá gửi lại cùng `RequestId` | `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút", không có ca nào được tạo, `RequestId` giữ nguyên; gửi lại sau khi nhả chạy thật và thành công một lần | AC-M10-118 | Đặt CF-31 ngắn trong kiểm thử; kết quả `ERR-BUSY` không lưu theo `RequestId` |
| T-13 Quy mô | Ca có 250 giao dịch; danh sách ca yêu cầu 500 dòng mỗi trang; kiểm NA trả hơn 200 vướng | Không truy vấn nào trả toàn bộ; trang bị cắt về 100 dòng; vướng chi tiết cắt ở 200 kèm tổng số đúng và liên kết xem đầy đủ phân trang | AC-M10-086, 105, 130 đến 132 | Kiểm tải với dữ liệu mô phỏng |
| T-14 Đa khách sạn | Người dùng có ca ở hai khách sạn, mỗi khách sạn một ca; lệnh mang `HotelId` khác với ca; NA-12 với giao dịch trỏ ca của khách sạn khác | Mọi lệnh và truy vấn đối chiếu `HotelId` và bị từ chối khi sai; NA-12 là chỗ duy nhất đọc `Shift` không lọc `HotelId` và chỉ để so | AC-M10-088 đến 092; INV-05 | Kiểm tích hợp và quét mã tìm truy vấn thiếu `HotelId` |

## 8. Điểm mở chặn việc cài và giả định tạm

### 8.1 Điểm mở của SRS ảnh hưởng thiết kế (OQ còn mở)

| Điểm | Ảnh hưởng thiết kế | Mặc định đề xuất cho cài đặt |
|---|---|---|
| OQ-M10-021 | Khoản Chi Bị từ chối có còn trừ vào tiền kỳ vọng không | Không trừ, đúng BR-M10-081 (tiền đã ra khỏi két nhưng không được công nhận nên hiện thành thiếu lúc đối soát) |
| OQ-M10-022 | Mã `M10-F08-CONFIRM` và `M10-F08-REJECT` kế thừa quyền của mã duyệt ca hay `default: deny` | Kế thừa theo `inherit_from` như BR-M10-018; khai trong dữ liệu mã hành động để core đổi được |
| OQ-M10-030 | Cảnh báo khách sạn chỉ có một người dùng cần số người dùng của core gán cho khách sạn | Gọi qua adapter core; nếu core không cung cấp thì bỏ cảnh báo mềm, không chặn lưu |
| OQ-M10-034 | Huỷ giao dịch tiền mặt thuộc ca đang mở của người khác có cần ô `HasRealCash` | Không có ô; chủ ca kia đối chiếu khi đóng ca |
| OQ-M10-036 | Đếm mù của đóng cưỡng bức chỉ bảo vệ trong hộp thoại; quản lý thấy `ExpectedCash` ở Danh sách ca (luồng phẳng, D12) | Giữ như SRS; thiết kế để core ẩn được số kỳ vọng ở danh sách khi bật phân quyền (tách quyền xem số kỳ vọng) |
| OQ-M10-043 | Khách sạn có dòng Close từ trước khi có `ShiftDayCut`: Mở lại ngày luôn vướng `CA_CHUA_NHAN_SU_KIEN` cho tới khi có Close mới | Không phát sinh với cơ sở dữ liệu trắng (xem 8.3 dòng S-2); chưa cần cài đường nâng cấp |
| OQ-M10-044 | Lịch phân ca chưa làm | Không làm; chỉ danh mục ca gợi ý |
| OQ-M10-045 | `Shift.ShiftDefinitionId` bất biến, danh sách và báo cáo chưa hiện cột Ca | Không làm ở đợt này; thêm cột về sau không phá hợp đồng |

### 8.2 Điều chặn hoặc rủi ro ngoài danh sách OQ

| Mã | Điều cần chốt | Ảnh hưởng | Mặc định đề xuất |
|---|---|---|---|
| N-1 | Nền tảng ứng dụng: `CommandRequest` có cột phụ, `EventOutbox`, `EventInbox` giao ít nhất một lần, bộ chạy cổng của MOD-11 chưa có chủ | Chặn F00-02, F02-04, F07-02, F07-06, F07-07 | Kiến trúc BMAD tạo module nền tảng trước đợt 1; MOD-10 chỉ khai cột phụ dưới dạng cấu hình mở rộng |
| N-2 | MOD-08 ở đợt 3 phải gọi kiểm ca ở GATE-09 và GATE-07 trước khi MOD-10 (đợt 4) có | MOD-08 không thể thử đầy đủ ghi tiền mặt | Đợt 3 dùng bản giả `IShiftGateCheck` trả `ShiftId` cố định; đợt 4 thay bằng F07-01 |
| N-3 | Khoá chia sẻ `Shift` giữ tới hết giao dịch của MOD-08 và khoá độc quyền `Shift` của TX-14 là hai nửa của cùng một bất biến | Cài sai một nửa là ghi vào ca đã đóng hoặc đóng ca khi còn đang ghi | Dùng chung `ILockManager` và bộ kiểm thử đồng thời với MOD-08 (ST-M08-F00-05 và ST-M08-F00-10) |
| N-4 | Danh sách người dùng và vai trò từ core cho người thứ hai duyệt (khác chủ ca, khác người chi) | Điều kiện "người thứ hai" so theo mã người dùng, không cần vai trò ở giai đoạn 1 (luồng phẳng, D12) | So theo mã người dùng; vai trò do core cấu hình sau |

### 8.3 Mâu thuẫn hoặc chỗ chưa khớp trong SRS (mỗi điều một dòng)

| Mã | Điều thấy | Cách tạm xử lý |
|---|---|---|
| S-1 | OQ-M10-021 vẫn ở trạng thái mở dù BR-M10-081 đã nêu rõ khoản Bị từ chối không tính vào tiền kỳ vọng và AC-M10-072 đến 075 kiểm điều đó | Cài theo BR-M10-081 |
| S-2 | OQ-M10-043 và BR-M10-105 lo trường hợp Close có từ trước `ShiftDayCut`, trong khi hệ thống mới bắt đầu bằng cơ sở dữ liệu trắng (`01_tong-quan-va-quy-uoc.md` mục 1) | Không cài đường nâng cấp; chỉ cài phần phong bì thiếu trường |
| S-3 | Tên mã vướng `CA_NGUOI_DONG_QUA_24H` của NA-14 còn chữ 24 trong khi ngưỡng giờ do CF-45 cấu hình (`MaxShiftHours`); SRS đã ghi rõ giữ tên | Giữ tên mã vướng, thông điệp hiện số giờ cấu hình |

### 8.4 Phần chưa đọc

Chưa đọc toàn văn: phần Luồng và Hậu điều kiện của M10-F01 đến M10-F09, toàn văn BR dài của M10-F07 (chỉ đọc phần đầu của đa số BR), `09_truy-vet.md`, `10_kiem-tra.md`, các OQ đã đóng; `07_nghiem-thu*.md` chỉ đọc khoảng 40 AC mẫu, dải AC ở mục 6 lấy tự động theo cột "Quy tắc liên quan" của từng AC; mục 3.2 và 3.3 của hợp đồng ngoài các hàng được `06_tich-hop.md` trích.

## 9. Thứ tự cài đề xuất trong module

| Bước | Việc | Story hoặc nhóm story | Điều kiện để sang bước sau |
|---|---|---|---|
| 1 | Chốt nền tảng (mục 8.2 N-1) và lược đồ, khung lệnh TX-14, mã hành động, bộ kiểm thử đồng thời | F00-01, F00-02, F00-04, F00-05 | Hai phiên Mở ca xen nhau cho đúng một ca (T-1) |
| 2 | Cấu hình ngưỡng và tham số | F06-01 | Đọc được CF-05, CF-19, CF-20, CF-24, CF-44, CF-45 |
| 3 | Mở ca, sửa tiền đầu ca, số bàn giao | F01-01, F01-02, F01-03 | Mở ca chạy được |
| 4 | Kiểm GATE-09 và GATE-07 thật để thay bản giả của MOD-08 | F07-01 | MOD-08 ghi và huỷ tiền mặt có `ShiftId` thật; T-8 xanh |
| 5 | Bộ tính số liệu ca | F00-03 | Tiền kỳ vọng khớp ví dụ số của T-6 |
| 6 | Khoản nộp két và chi tiền mặt, xác nhận khoản chi | F08-01, F08-02 | T-7 xanh |
| 7 | Xem chênh lệch, Đóng ca, yêu cầu duyệt, Rút | F02-01 đến F02-04 | T-2, T-3 xanh |
| 8 | Duyệt, từ chối, đóng cưỡng bức | F03-01, F04-01 | T-4, T-5 xanh |
| 9 | Danh sách ca và báo cáo bàn giao | F05-01, F05-02 | Báo cáo khớp số lưu của ca Closed |
| 10 | Danh mục ca và ô chọn ca ở Mở ca | F09-01 | T-11 xanh |
| 11 | Nhận EV-10 và EV-11, kiểm GATE-06, công bố VW-11, phát EV-14 | F07-02, F07-06 | T-9 xanh cùng MOD-11 |
| 12 | Kiểm NA của GATE-05 khi MOD-11 đã có bộ chạy cổng (đợt 4) | F07-07, F07-03, F07-04, F07-05 | T-10 xanh |
| 13 | Giao diện của mọi chức năng | F01-04, F02-05, F03-02, F04-02, F05-03, F06-02, F07-08, F08-03, F09-02 | Kiểm thử giao diện từng chức năng |
| 14 | Kiểm thử từng chức năng và toàn module | F01-05, F02-06, F03-03, F04-03, F05-04, F06-03, F07-09, F08-04, F09-03 | Nhóm T-1 đến T-14 xanh |
