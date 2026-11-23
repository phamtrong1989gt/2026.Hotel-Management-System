---
id: PLAN-MOD-16
type: plan
module: MOD-16
title: Kế hoạch code MOD-16 Kết nối kênh bán
version: 0.1
status: draft
srs_version: 0.16
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---
# Kế hoạch code MOD-16 Kết nối kênh bán

> Giả định công nghệ (người dùng đồng ý, chưa phải quyết định thiết kế của SRS): backend .NET 10 theo kiến trúc modular monolith, mỗi MOD là một module có ranh giới dữ liệu và giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE; giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho công ty với nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký thao tác (`AuditLog`) do core của người dùng cung cấp qua một giao diện (adapter), chưa gắn cách core thực hiện. Tên điểm vào API, tên lớp và mã lỗi mới trong file này là đề xuất của người lập kế hoạch.

Đây là phác thảo mức epic cho giai đoạn 2 (D51), theo yêu cầu: story ở mục 6 còn thô (nhiều story cỡ L), chưa tách tới một đến vài ngày, vì giao diện lập trình của Hotel Link chưa có tài liệu chính thức (mục 8.1). Khi các điểm chặn HL-1 đến HL-8 gỡ xong thì tách lại các story chạm Hotel Link trước khi cài. Mã `BR-M16-nnn`, `AC-M16-nnn`, `OQ-M16-nnn`, `LF-M16-nn` và `M16-Fnn` chỉ có nghĩa trong thư mục `modules/MOD-16_ket-noi-kenh-ban/`; mã `VW`, `CMD`, `EV`, `GATE`, `NA`, `TX`, `DC`, `INV`, `CF`, `XF`, `SM`, `HL`, `KT`, `PC` tra ở `03_luong-xuyen-module.md` (mục 3 đến 8, 11, 14). Đọc `00_index.md`, `01_quy-tac-chung.md`, `05_du-lieu.md`, `06_tich-hop.md` trước, rồi chỉ file chức năng cần làm.

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt | Tầng 3 Vệ tinh (mục 3.1 hợp đồng), cùng nhóm MOD-05 là module gọi MOD-06 (MOD-16 gọi CMD-08). Giai đoạn 2, không thuộc đợt xây dựng 1 đến 5; chỉ bắt đầu khi MOD-01, MOD-02, MOD-03, MOD-04, MOD-06 và MOD-11 của giai đoạn 1 đã xong và đã công bố các khung nhìn, lệnh, sự kiện mà MOD-16 dùng (mục 4). Phạm vi `per_hotel`, chỉ chạy khi khách sạn bật CF-33 (INV-31). |
| Phụ thuộc xuống | MOD-01 (VW-10), MOD-02 (VW-07, EV-21, EV-31), MOD-03 (VW-09), MOD-04 (VW-08 dạng khoảng ngày, EV-22), MOD-06 (VW-02, VW-03, VW-04, CMD-08, EV-01, EV-04, EV-08, EV-09, EV-20, EV-27, EV-28), MOD-11 (VW-01, GATE-05 với kiểm NA-36). Sự kiện nhận bằng bên nhận đăng ký (EP-04), không khai phụ thuộc (CR-05, CR-06). |
| Module phụ thuộc vào MOD-16 | Không có (`used_by` rỗng). MOD-14 nhận EV-32 để báo quản lý khi hết phòng (đề xuất, OQ-M16-036); MOD-15 có thể thêm báo cáo theo kênh bán sau qua EP-06, đọc VW-04. |
| Quy mô đặc tả | 8 chức năng (M16-F01 đến M16-F08), 160 quy tắc BR, 167 điều kiện AC, 59 điểm mở OQ trong đó 44 còn mở, 44 mã hành động, 15 bảng `Channel*`, 8 luồng LF, hai máy trạng thái SM-11 và SM-12. |
| Cách cài đề xuất | Mọi giao tiếp với Hotel Link đi qua một cổng bộ chuyển đổi (adapter) có bảng khả năng theo DC-21; viết trước một bộ chuyển đổi giả có cùng bảng khả năng như Hotel Link đã chạy thật, để toàn bộ module cài và kiểm thử được mà không chờ tài liệu. Job nền (đẩy, kéo, áp, đối soát, dọn dẹp) chạy riêng theo từng khách sạn với thuê hạn, không giữ giao dịch hay khoá khi gọi kênh hoặc CMD-08 (TX-23, TX-24). |
| Điều Hotel Link hiện làm được | Theo bằng chứng từ mã Hotel Link người dùng tự làm (D82, mục 8.1): lấy token, lấy danh sách loại phòng, kéo đơn, xác nhận đã nhận, đẩy số phòng trống, lấy số phòng trống hiện có. Chưa có hoặc chưa xác nhận: đẩy giá, đẩy Stop Sell, danh sách gói giá, danh sách nguồn, môi trường thử riêng (BR-M16-138, BR-M16-139, BR-M16-140). |
| Mức rủi ro | Cao: giao diện của Hotel Link chưa có tài liệu chính thức nên 8 điểm chặn HL-1 đến HL-8 và 44 điểm mở quyết định nhiều chi tiết, và module phải không làm chậm hay hỏng luồng đặt phòng của giai đoạn 1 (BR-M16-003). |

## 2. Mô hình dữ liệu cần cài

Mười lăm bảng `Channel*`, mọi bảng mang `HotelId` bắt buộc và bất biến, bằng `HotelId` của loại phòng, đơn, đối tác tham chiếu (BR-M16-001, INV-16); không xoá cứng dữ liệu có lịch sử (không xoá dòng ánh xạ, quy tắc đóng bán, cấu hình). Bảng AUD4 có `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` và `UpdatedDate` dùng làm giá trị so sánh-rồi-ghi (BR-M16-006); bảng AUD0 không có bốn cột đó. Nguồn mã chung: `05_du-lieu.md`.

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `ChannelConnection` (AUD4) | `ProviderCode` mặc định `HOTELLINK`; `ConnectionMode` 0 Thử 1 Chạy thật; `CloseWhenNoPrice`; `PriceGroupId`, `DefaultPartnerId`, `DefaultBookingStatusId`, `DefaultPaymentId`; tham số CF-34, `SyncWindowDays` (CF-35), `InboxPersonalDataDays` và `SyncLogDays` (CF-37), `PullMode` (CF-39), `ApplyMode` (CF-40), `ManualHandlingWarnHours` (CF-41), `MaxDaysPerCall` 1 đến 31 mặc định 10, `ProviderTimeoutSeconds` | duy nhất `HotelId` | BR-M16-025, BR-M16-028, BR-M16-128; CF-33 đến CF-41 | Chỉ người dùng ghi (job không ghi nên `UpdatedDate` chỉ đổi khi lưu cấu hình); tạo cùng `ChannelConnectionState` trong một giao dịch; mặc định CF khi tạo dòng |
| `ChannelConnectionState` (AUD0) | `IsPaused`, `PauseReason`, `LastAuthResult` 0 đến 2, `LastAuthCheckAt`, `PullCursor`, `BaselineAt`, `LastPushAt`, `LastPullAt`, `LastReconcileAt`, `LastStaleAlertAt`, `UpdatedAt` | duy nhất `HotelId` | BR-M16-128, BR-M16-013 | Mốc và trạng thái do job ghi, tách khỏi `ChannelConnection` để job không làm lệch so sánh-rồi-ghi của cấu hình |
| `ChannelCredential` (AUD0) | `ProviderAccountId` (Property ID), `AuthKey` nguyên văn không mã hoá (D90), `KeyVersion`, `RotatedAt`, `RotatedBy` | duy nhất `HotelId` | BR-M16-129, BR-M16-158 | Tạo ở lần nhập khoá đầu; xoá khoá chỉ bằng `M16-F01-CLEAR_CREDENTIAL` (OQ-M16-056) |
| `ChannelCatalog` (AUD0) | `ItemType` 0 loại phòng 1 gói giá, `Code`, `Name`, `IsPresent`, `FetchedAt` | duy nhất (`HotelId`, `ItemType`, `Code`) | BR-M16-037 | Bản sao lần lấy gần nhất; Hotel Link chỉ có loại phòng |
| `ChannelRoomMap` (AUD4) | `RoomTypeId`, `ChannelRoomTypeCode` và `ChannelRoomTypeName`, `ChannelRatePlanCode` và `ChannelRatePlanName` (trống được), `ReserveRooms` không âm, `IsActive` | duy nhất (`HotelId`, `RoomTypeId`) khi `IsActive`; duy nhất (`HotelId`, `ChannelRoomTypeCode`, `ChannelRatePlanCode`) khi `IsActive` (chỉ mục duy nhất có điều kiện) | BR-M16-039, BR-M16-047, BR-M16-132 | Ánh xạ một-một; không xoá dòng, gỡ ánh xạ là đặt `IsActive` false |
| `ChannelSourceMap` (AUD4) | `ChannelSourceCode`, `ChannelSourceName`, `BookingStatusId`, `PartnerId`, `IsActive` | duy nhất (`HotelId`, `ChannelSourceCode`) khi `IsActive` | BR-M16-045 | Tuỳ chọn; thiếu thì dùng nguồn mặc định của kết nối (CF-38) |
| `ChannelStopSell` (AUD4) | `RoomTypeId` (trống là mọi loại đã ánh xạ), `StartDate`, `EndDate`, `Reason`, `IsActive`, `ClosedAt`, `ClosedBy` | không có (các quy tắc được chồng nhau) | BR-M16-050, BR-M16-053 | Không xoá dòng; Hotel Link hiện khoá (BR-M16-148) |
| `ChannelChange` (AUD0) | `RoomTypeId`, `DateFrom`, `DateTo`, `ChangeKind` 0 đến 2, `SourceEventCode`, `SourceEventId`, `ForceAll`, `RunId`, `Status` (SM-11), `Attempts`, `NextAttemptAt`, `LeaseUntil`, `LastErrorCode`, `LastErrorMessage`, `CreatedDate`, `ProcessedDate` | duy nhất (`HotelId`, `SourceEventId`, `RoomTypeId`) khi `SourceEventId` khác trống; chỉ mục gợi ý (`HotelId`, `Status`, `NextAttemptAt`) | SM-11; BR-M16-064, BR-M16-065 | Hàng đợi thay đổi đi; chống lặp sự kiện bằng ràng buộc duy nhất (TX-22) |
| `ChannelAriState` (AUD0) | `RoomTypeId`, `StayDate`, `PushedAvailable`, `PushedPrice`, `PushedStopSell`, `PushedAt` | duy nhất (`HotelId`, `RoomTypeId`, `StayDate`) | INV-32; BR-M16-017, BR-M16-070 | Chỉ ghi sau khi kênh xác nhận đã nhận; dòng nhỏ hơn ngày hệ thống bị xoá |
| `ChannelInbox` (AUD0) | `ChannelOrderCode`, `OrderVersion`, `MessageType` 0 đến 2, `ChannelSourceCode`, `ReceivedSeq`, `IsTest`, `Status` 0 đến 8 (SM-12), `Attempts`, `NextAttemptAt`, `LeaseUntil`, `ReasonCode`, `ReservationId`, họ tên, điện thoại, email người đặt, `RawMessage`, `RawHash`, `AckState`, `ApprovedBy`, `LastActionBy`, các cột tiền tham khảo | duy nhất (`HotelId`, `ChannelOrderCode`, `OrderVersion`); chỉ mục gợi ý (`HotelId`, `Status`, `ArrivalDate`) | SM-12; DC-19; BR-M16-018, BR-M16-087, BR-M16-130 | Dữ liệu cá nhân được che sau `InboxPersonalDataDays` (CF-37), `RawMessage` đặt trống và giữ `RawHash` |
| `ChannelInboxRoom`, `ChannelInboxRoomNight`, `ChannelInboxExtra` (AUD0) | Dòng phòng: `LineNo`, mã loại phòng và gói giá của kênh, ngày nhận và trả, người lớn, trẻ em, `Quantity`; giá từng đêm: `StayDate`, `SourceAmount`, `Amount` (VND); dịch vụ thêm chỉ để tham khảo | duy nhất (`InboxId`, `LineNo`); (`InboxRoomId`, `StayDate`); (`InboxId`, `LineNo`) | BR-M16-131, BR-M16-135, BR-M16-155, BR-M16-156 | Giá từng đêm của kênh là giá phòng-đơn (D57), ngoại tệ quy đổi theo `Nationality.Exchange` (D58) |
| `ChannelSyncLog` (AUD0) | `Direction` 0 đi 1 về, `Operation`, `Scope`, `ItemCount`, `Result` 0 đến 2, `ErrorClass`, `ErrorCode`, `WarnCode`, `Message`, `DurationMs`, `Attempt`, `RunId`, `IsTest`, `TriggeredBy`, `CreatedDate` | chỉ ghi thêm | BR-M16-022, BR-M16-145 | Không chứa thân yêu cầu hay phản hồi của lệnh kéo đơn và xác nhận (BR-M16-145) |
| `ChannelJobLease` (AUD0) | `JobType` 0 Push, 1 Pull, 2 Apply, 3 Reconcile, 4 Purge, `LeaseUntil`, `RunId` | duy nhất (`HotelId`, `JobType`) | BR-M16-003, BR-M16-065 | Thuê hạn theo thời gian, không phải khoá cơ sở dữ liệu |
| Cột và cấu hình ở module khác mà MOD-16 cần | `Hotel.ChannelSyncEnabled` và `Hotel.ChannelSyncChangedAt` (MOD-02, CF-33); `Reservation.OnlineCode` kèm ràng buộc duy nhất khi khác trống (MOD-06, INV-30); `Nationality.Currency`, `Nationality.Exchange` (MOD-01) | do module chủ | INV-30, INV-31; mục 2.3 hợp đồng | Trước khi bật ràng buộc duy nhất của `OnlineCode` phải chạy truy vấn rà dữ liệu trùng (INV-30) |

Dữ liệu khởi tạo (seed): không có dữ liệu mẫu. Dòng `ChannelConnection` và `ChannelConnectionState` tạo tự động ở lần đầu mở màn khi CF-33 bật, với mặc định CF-34 đến CF-41 (5 phút, 5 phút, 5 lần, 5 phút, 6 giờ, 3 lần, 60 phút, 30 phút, 30 giây, 10 ngày; cửa sổ 365 ngày; Thử; lưu 30 và 180 ngày; kéo Tự động; áp Tự động; nhắc 12 giờ) theo BR-M16-025.

## 3. Lệnh ghi và giao diện lập trình đề xuất

Điểm vào dưới đây là đề xuất; tiền tố chung `/api/v1/hotels/{hotelId}/channel`. Mọi lệnh ghi do người dùng bấm mang `RequestId` (BR-M16-005) và giá trị `UpdatedDate` hoặc `Status` đã thấy để so sánh-rồi-ghi (lệch thì `ERR-STATE`, BR-M16-006), và sinh nhật ký thao tác của core (BR-M16-007). Lỗi của bộ chuyển đổi chia bốn lớp `TAM_THOI`, `VINH_VIEN`, `XAC_THUC`, `KHONG_RO` (BR-M16-011). Mã lý do của hộp thư đến gồm `DUYET_TAY`, `HET_PHONG`, `CHUA_ANH_XA_LOAI_PHONG`, `DU_LIEU_KHONG_HOP_LE`, `VUOT_GIOI_HAN`, `PHIEN_BAN_CU`, `KHONG_CO_DON_DE_HUY`, `TRUNG_MA_DON_KENH`, `DON_DA_CHECKIN` (đầy đủ ở XF-36 và BR-M16-102, BR-M16-103).

| Điểm vào đề xuất (verb và đường dẫn) | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| GET và PUT `/connection` | M16-F01-VIEW, M16-F01-EDIT | tham số CF-34, CF-35, nhóm nguồn khách tra giá, đối tác, nguồn đặt phòng và hình thức thanh toán mặc định, `UpdatedDate` | ERR-STATE | không có khoá nghiệp vụ | Chỉ hiện khi CF-33 bật (INV-31); khoảng cho phép ở AC-M16-025 |
| PUT `/connection/modes` | M16-F01-SET_MODES | `pullMode`, `applyMode` | ERR-STATE | như trên | Hành động nhạy cảm; không đổi thông điệp đã có (CF-39, CF-40) |
| PUT và DELETE `/connection/credential` | M16-F01-SET_CREDENTIAL, M16-F01-CLEAR_CREDENTIAL | Property ID, Authentication Key, lý do | ERR-STATE; ô khoá trống bị từ chối (BR-M16-159) | như trên | Xoá chỉ khi đã tạm dừng và không còn dòng đang đẩy hay đơn đang áp (BR-M16-032); ô trống không xoá ngầm (OQ-M16-056) |
| POST `/connection/test`, `/connection/pause`, `/connection/resume` | M16-F01-TEST_CONNECTION, M16-F01-PAUSE, M16-F01-RESUME | lý do khi tạm dừng | XAC_THUC, TAM_THOI | không có | Kiểm tra kết nối tối đa một lần mỗi 10 giây; tiếp tục khoá khi xác thực chưa hợp lệ |
| POST `/connection/go-live`, `/connection/back-to-test` | M16-F01-GO_LIVE, M16-F01-BACK_TO_TEST | xác nhận hai bên, lý do | ERR-STATE | một giao dịch xoá `BaselineAt`, `PullCursor`, `ChannelAriState` (BR-M16-034) | Điều kiện BR-M16-033; chờ HL-4 |
| GET `/catalog`, POST `/catalog/fetch` | M16-F02-VIEW, M16-F02-FETCH_CATALOG | không | XAC_THUC, TAM_THOI | không có | Tối đa một lần mỗi 30 giây |
| GET, POST, PUT `/room-maps`; POST `/room-maps/{id}/unmap`; GET, POST, PUT, DELETE `/source-maps` | M16-F02-ADD, EDIT, UNMAP, SOURCE_ADD, SOURCE_EDIT, SOURCE_REMOVE | loại phòng và mã kênh, `ReserveRooms`, nguồn | ERR-STATE, ERR-DUP | một giao dịch ghi ánh xạ, xoá `ChannelAriState` của loại phòng và ghi dòng thay đổi (AC-M16-035) | Gỡ ánh xạ là đặt `IsActive` false |
| GET, POST, PUT `/stop-sells`; POST `/stop-sells/{id}/reopen` | M16-F03-VIEW, ADD, EDIT, REOPEN | loại phòng hoặc mọi loại, khoảng ngày, lý do | ERR-STATE | ghi quy tắc và dòng thay đổi một giao dịch | Khoá khi bộ chuyển đổi khai không đẩy đóng bán (BR-M16-148) |
| GET `/changes`; POST `/changes/run-now`, `/changes/{id}/retry`, `/changes/{id}/skip` | M16-F04-VIEW, RUN_NOW, RETRY, SKIP | bộ lọc, lý do khi bỏ qua, tối đa 100 dòng chọn | ERR-STATE | lấy thuê hạn Push (TX-23) | Đẩy ngay chỉ khi đã đồng bộ đầy đủ và kết nối sẵn sàng, cách nhau 10 giây |
| POST `/sync/preview`, `/sync/push-diff`, `/sync/push-all`, `/sync/full` | M16-F05-PREVIEW, PUSH_DIFF, PUSH_ALL, FULL_SYNC | loại phòng, khoảng ngày, nội dung đồng bộ | ERR-STATE | giao dịch ghi dòng `MANUAL` hoặc `FULL` kèm `RunId` | Đồng bộ đầy đủ đặt `BaselineAt` sau khi không còn dòng lỗi (AC-M16-068) |
| GET `/inbox`; POST `/inbox/pull-now` | M16-F06-VIEW, M16-F06-PULL_NOW | bộ lọc trạng thái, mã đơn kênh, khoảng ngày nhận | TAM_THOI, XAC_THUC | thuê hạn Pull (TX-23) | Kéo ngay cách nhau 30 giây; dùng được ở cả hai cách kéo |
| GET `/inbox?reason=` và POST `/inbox/{id}/approve`, `/inbox/approve-many`, `/inbox/{id}/reject`, `/inbox/{id}/retry`, `/inbox/{id}/apply-overbook`, `/inbox/{id}/mark-handled`, `/inbox/{id}/ignore` | M16-F07-VIEW, APPROVE, APPROVE_MANY, REJECT, RETRY, APPLY_OVERBOOK, MARK_HANDLED, IGNORE | mã thông điệp và `Status` đã thấy, lý do, danh sách tối đa CF-10 | ERR-STATE, VUOT_GIOI_HAN | thuê hạn hàng hộp thư (TX-24); CMD-08 tự lấy khoá nghiệp vụ | Duyệt kiểm lại còn phòng lúc bấm (INV-35); Áp dù hết phòng là hành động nhạy cảm chịu CF-16 |
| GET `/overview`, `/logs`, `/reconciliation`; POST `/logs/export` | M16-F08-VIEW, VIEW_LOG, RECONCILE, EXPORT | bộ lọc, loại phòng và khoảng ngày | không | không có | Đối soát 720 ngày nhân 30 loại phòng trong 10 giây (BR-M16-116); xuất tối đa 50,000 dòng |

## 4. Khung nhìn đọc công bố và tiêu thụ (VW), sự kiện (EV), cổng (GATE), kiểm Đóng ngày (NA)

MOD-16 không công bố khung nhìn VW (OQ-M16-024). Tiêu thụ và gọi:

| Mã | Chủ | MOD-16 dùng | Chức năng dùng | Ghi chú cài đặt |
|---|---|---|---|---|
| VW-01 | MOD-11 | Ngày hệ thống tính cửa sổ đồng bộ và so ngày nhận | F04, F05, F06, F07, F08 | Giờ job và nhật ký theo UTC+7 (BR-M16-009) |
| VW-02 | MOD-06 | Dạng bảng theo khách sạn và khoảng ngày: `TotalRooms`, `HeldRooms` (số phòng trống đẩy lên bằng số lớn hơn trong 0 và `TotalRooms` trừ `HeldRooms` trừ `ReserveRooms`) | F04, F05, F07, F08 | `HeldRooms` gồm cả phòng-đơn của phòng ngoài tập cho thuê nên số đẩy có thể thấp hơn ô Trống sơ đồ phòng (BR-M16-016) |
| VW-03, VW-04 | MOD-06 | Phòng-đơn theo mã đơn hoặc mã phòng-đơn; đơn lọc theo `OnlineCode` | F04, F07 | Phạm vi ảnh hưởng của sự kiện; chọn Create, Modify hoặc Cancel (BR-M16-097) |
| VW-07 | MOD-02 | Loại phòng, phòng, khoá phòng, CF-33, `ROOM_DAY` đã gán với thuế suất và phí, tham số CF-10 và CF-16 | F01 đến F08 | Giá đẩy tính lại tại lúc đẩy, không lấy từ sự kiện |
| VW-08 | MOD-04 | Tra giá dạng khoảng ngày kèm `IsNET` (tối đa 720 ngày một lần) | F04, F05, F08 | Chỉ chạy khi bộ chuyển đổi khai khả năng đẩy giá (BR-M16-139); Hotel Link hiện không |
| VW-09, VW-10 | MOD-03, MOD-01 | Nhóm nguồn khách và đối tác (kèm `HotelId`); nguồn đặt phòng, hình thức thanh toán, tiền tệ và tỷ giá của quốc tịch | F01, F02, F06, F07 | Không đọc nhóm cột (c) liên hệ và giấy tờ, không tạo hồ sơ khách |
| CMD-08 | MOD-06 | Áp đơn từ kênh: `Create`, `Modify`, `Cancel`, `RequestId` xác định theo bộ ba đơn | F07 | Kết quả `OK`, `DA_TON_TAI`, `CAN_XEP_LAI`, `HET_PHONG`, `DON_DA_CHECKIN`, `MOT_PHAN`, `ERR-STATE`, `ERR-DUP`, `ERR-BUSY` (BR-M16-099, BR-M16-160) |

Sự kiện và cổng:

| Mã | Chiều | Payload chính và việc làm | Chức năng |
|---|---|---|---|
| EV-01, EV-04, EV-08, EV-09, EV-20, EV-27, EV-28 | nhận từ MOD-06 | Mã đơn hoặc mã phòng-đơn; ghi dòng thay đổi cho loại phòng và khoảng ngày bị ảnh hưởng; EV-01 mang `IsHold` nhưng không lọc theo nó (đơn tạm giữ vẫn giữ phòng) | F04 |
| EV-21, EV-31 | nhận từ MOD-02 | Khoá phòng đặt hoặc đóng; phòng hoặc loại phòng đổi, kể cả `XOA_PHONG`; ghi dòng thay đổi cho loại phòng | F04 |
| EV-22 | nhận từ MOD-04 | Chỉ khi `PriceSet` là Day; ghi dòng thay đổi loại Giá | F04 |
| EV-32 | phát tới MOD-14 | `ChannelOrderCode`, `OrderVersion`, mã lý do, ngày nhận, số phòng; với `HET_PHONG` thêm loại phòng, ngày đầu thiếu, số phòng thiếu; phát một lần mỗi lần vào NeedAction (BR-M16-102) | F07 |
| EV-33 | phát, chưa có bên nhận | Số dòng chưa xong, tuổi dòng cũ nhất, mã lỗi gần nhất; tối đa một lần mỗi `PushStaleAlertMinutes` | F04 |
| NA-36 (GATE-05) | đăng ký vào cổng của MOD-11 | Mức Cảnh báo, mã `DON_KENH_CHO_XU_LY`, không bắt buộc; đơn ở NeedAction quá `ManualHandlingWarnHours`; CF-33 tắt thì Đạt; người cập nhật là `LastActionBy` | F08 |

Phong bì sự kiện thiếu mã đối tượng hoặc thời điểm thì không xử lý, ghi nhật ký vận hành và báo đã xử lý xong (DC-10, BR-M16-060). Sự kiện không đồng bộ, giao ít nhất một lần; chống lặp bằng `EventInbox` theo `EventId` (CR-12).

## 5. Màn hình và thành phần giao diện

Tất cả màn chỉ hiện khi CF-33 bật (INV-31); khi tắt thì ẩn menu và nút, dữ liệu giữ nguyên. Huy hiệu số đơn Cần xử lý hiện ở menu và đầu mọi màn (BR-M16-115). Chức năng ở bảng dưới theo `04_Fnn_*.md`.

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M16-F01 | Màn Kết nối kênh bán | Cờ CF-33 chỉ đọc kèm chỗ đổi ở MOD-02; chế độ, tạm dừng và lý do, kết quả xác thực, các mốc; bảng Khả năng của nhà cung cấp chỉ đọc; hộp thoại khoá xác thực và hộp thoại chuyển chạy thật | Xoá khoá chỉ hiện khi đã tạm dừng; chuyển chạy thật khoá tới khi đủ điều kiện BR-M16-033 | Khoá xác thực hiện đầy đủ cho người core cho vào màn (D90) |
| M16-F02 | Màn Ánh xạ, hai thẻ Loại phòng và Nguồn đặt phòng | Danh sách mã lấy từ kênh, nút Ánh xạ, Đổi, Gỡ; ô `ReserveRooms` | Lấy danh sách mã khoá khi xác thực chưa hợp lệ | Hotel Link chỉ có loại phòng (BR-M16-147) |
| M16-F03 | Màn Đóng bán | Bộ lọc, danh sách quy tắc, hộp thoại thêm, sửa, mở bán lại | Nút ghi khoá khi bộ chuyển đổi khai không đẩy đóng bán | Hotel Link hiện khoá toàn màn |
| M16-F04 | Màn Hàng đợi đẩy | Bộ lọc, bốn thẻ đếm, danh sách có chọn nhiều, nút Đẩy ngay, Thử lại, Bỏ qua | Dòng quá `PushStaleAlertMinutes` tô đỏ; Thử lại chỉ dòng Failed | Chọn tối đa 100 dòng |
| M16-F05 | Màn Đồng bộ thủ công | Ô loại phòng, khoảng ngày, nội dung đồng bộ; Xem trước chênh lệch; ba nút đẩy | Khoá khi kết nối chưa sẵn sàng hoặc chưa có `BaselineAt` ở chế độ Chạy thật | Đồng bộ đầy đủ khoá khi chưa ánh xạ hoặc chưa chọn nhóm nguồn khách tra giá |
| M16-F06 | Màn Hộp thư đến kênh | Bộ lọc, danh sách, hộp thoại chi tiết đơn, nút Kéo ngay | Kéo ngay khoá 30 giây sau lần trước | Họ tên và liên hệ hiện cho người được core cho vào màn |
| M16-F07 | Màn Cần xử lý | Bộ lọc mã lý do và quá hạn; nút Duyệt, Duyệt nhiều, Từ chối, Thử áp lại, Áp dù hết phòng, Đã xử lý tay, Bỏ qua; hộp thoại so đơn kênh với đơn hiện có | Mỗi nút hiện theo mã lý do (BR-M16-103, BR-M16-123) | Hộp xác nhận Duyệt nhiều dự báo cộng dồn số phòng (AC-M16-115) |
| M16-F08 | Màn Tổng quan, Nhật ký đồng bộ, Đối soát phòng trống | Thẻ số liệu, bộ lọc nhật ký, bảng so số phòng trống tính lại với số đã đẩy, nguyên nhân gợi ý, nút Xuất | Xuất khi bảng có dòng; đối soát khoá khi ngoài cửa sổ | Xuất tối đa 50,000 dòng |

## 6. Danh sách story

Quy ước như file MOD-15: mã `ST-M16-Fnn-kk`; `F00` là khối nền chung (quy tắc BR-M16-001 đến BR-M16-024, BR-M16-137 đến BR-M16-145, các bảng và adapter); cỡ S, M, L (không XL ở mức phác thảo, nhưng story L chạm Hotel Link phải tách lại khi gỡ HL). Cột Phụ thuộc viết tắt `F00-04` là `ST-M16-F00-04`; "chặn" nghĩa là chỉ làm được với bộ chuyển đổi giả cho tới khi điểm HL được gỡ (mục 8.1).

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M16-F00-01 | Bảng cấu hình và khoá: `ChannelConnection`, `ChannelConnectionState`, `ChannelCredential`, `ChannelCatalog`, `ChannelRoomMap`, `ChannelSourceMap`, `ChannelStopSell` kèm ràng buộc duy nhất | dữ liệu | MOD-02 (Hotel, RoomType), MOD-03, MOD-01 | M | BR-M16-001, BR-M16-025, BR-M16-039, BR-M16-128, BR-M16-129; INV-16 | Chỉ mục duy nhất có điều kiện khi `IsActive` |
| ST-M16-F00-02 | Bảng vận hành và đơn kênh: `ChannelChange`, `ChannelAriState`, `ChannelInbox`, `ChannelInboxRoom`, `ChannelInboxRoomNight`, `ChannelInboxExtra`, `ChannelSyncLog`, `ChannelJobLease` | dữ liệu | F00-01 | M | BR-M16-018, BR-M16-022, BR-M16-064, BR-M16-087, BR-M16-130, BR-M16-131; SM-11, SM-12 | Ràng buộc duy nhất của hộp thư đến và dòng thay đổi là chốt chống trùng |
| ST-M16-F00-03 | Cổng bộ chuyển đổi và bảng khả năng DC-21 (13 mục), chuẩn hoá kết quả ba loại về bốn lớp lỗi; bộ chuyển đổi giả có cùng bảng khả năng như Hotel Link đã chạy thật | lệnh | F00-01 | L | BR-M16-010, BR-M16-011, BR-M16-137 đến BR-M16-140, BR-M16-144; AC-M16-148 | Là điều kiện để mọi story còn lại chạy không chờ tài liệu |
| ST-M16-F00-04 | Bộ chuyển đổi Hotel Link: xác thực hai lớp (Basic lấy token, Bearer cho lệnh sau), bộ nhớ đệm token theo kết nối, kiểm tra kết nối | lệnh | F00-03 | M | BR-M16-143, BR-M16-146; OQ-M16-043, OQ-M16-054 | Chặn: HL-1; token sống khoảng 3,600 giây suy từ nhật ký |
| ST-M16-F00-05 | Bộ chuyển đổi Hotel Link: lấy danh sách loại phòng, lấy và đẩy số phòng trống theo lô (10 ngày một lệnh, nghỉ 3 giây, một lệnh tại một thời điểm, HTTP 429 chờ 15 giây) | lệnh | F00-04 | L | BR-M16-141, BR-M16-142, BR-M16-149; AC-M16-154 | Chặn: HL-1, HL-3; giới hạn số ngày chưa rõ (OQ-M16-041) |
| ST-M16-F00-06 | Bộ chuyển đổi Hotel Link: kéo đơn theo khoảng ngày và loại bộ lọc ngày, chuẩn hoá đơn, dựng `OrderVersion`, xác nhận đã nhận từng đơn | lệnh | F00-04 | L | BR-M16-085, BR-M16-151 đến BR-M16-155; AC-M16-156 | Chặn: HL-1, HL-2, HL-5, HL-7, HL-8; không có con trỏ nên cửa sổ lùi 3 ngày |
| ST-M16-F00-07 | Hạ tầng job nền theo từng khách sạn: bộ lập lịch, thuê hạn `ChannelJobLease`, giãn cách thử lại gấp đôi tối đa 240 phút, tạm dừng và CF-33 | lệnh | F00-02 | L | BR-M16-003, BR-M16-009, BR-M16-012, BR-M16-065; AC-M16-010 | Phụ thuộc bộ lập lịch của nền tảng (OQ-M16-025) |
| ST-M16-F00-08 | Bộ nhận sự kiện: bên nhận đăng ký, `EventInbox` chống lặp, kiểm CF-33, phong bì DC-10 | sự kiện | F00-02 | M | BR-M16-002, BR-M16-059, BR-M16-060; INV-31; AC-M16-053 | Không làm chậm hay hỏng luồng của bên phát (BR-M16-003) |
| ST-M16-F00-09 | Quy tắc chung của lệnh: so sánh-rồi-ghi, `RequestId`, nhật ký core, mã hành động 44, cổng chặn khách sạn | lệnh | F00-01 | M | BR-M16-001, BR-M16-005 đến BR-M16-007, BR-M16-023, BR-M16-024 | Dùng cho mọi story lệnh |
| ST-M16-F00-10 | Kiểm thử hợp đồng và đồng thời với bộ chuyển đổi giả: chống trùng đơn, hai tiến trình áp cùng mã đơn, CF-33 tắt, `ReadMark` không liên quan | kiểm thử | F00-03 đến F00-09 | L | INV-30 đến INV-35; AC-M16-003, AC-M16-016, AC-M16-104, AC-M16-053 | Gồm truy vấn rà `OnlineCode` trùng trước khi bật ràng buộc duy nhất |
| ST-M16-F00-11 | Kiểm thử với Hotel Link thật ở chế độ Thử (chạy khô) rồi Chạy thật | kiểm thử | F00-05, F00-06 | M | BR-M16-014, BR-M16-033, BR-M16-140; AC-M16-012, AC-M16-144 | Chặn: HL-1, HL-4, HL-6 |
| ST-M16-F01-01 | Lệnh cấu hình: tạo kết nối, EDIT, SET_MODES, PAUSE, RESUME | lệnh | F00-09 | M | BR-M16-025, BR-M16-028, BR-M16-030, BR-M16-031, BR-M16-118; AC-M16-025, AC-M16-124 | Job không ghi `ChannelConnection` nên không gây `ERR-STATE` |
| ST-M16-F01-02 | Lệnh khoá xác thực, kiểm tra kết nối, chuyển Chạy thật và quay về Thử | lệnh | F01-01, F00-04 | L | BR-M16-026, BR-M16-027, BR-M16-029, BR-M16-032 đến BR-M16-035, BR-M16-158, BR-M16-159; AC-M16-028, AC-M16-030, AC-M16-003 | Chặn: HL-4; xoá `ChannelAriState` khi chuyển chạy thật |
| ST-M16-F01-03 | Màn Angular Kết nối kênh bán | giao diện | F01-02 | L | BR-M16-036, BR-M16-146; AC-M16-032 | Hiện khả năng nhà cung cấp chỉ đọc |
| ST-M16-F02-01 | Lấy danh sách mã, ánh xạ loại phòng một-một và nguồn đặt phòng, đặt lại đơn thiếu ánh xạ | lệnh | F00-01, F00-05, F00-09 | L | BR-M16-037 đến BR-M16-047, BR-M16-132; AC-M16-033 đến AC-M16-041 | Chặn: HL-7 (nguồn), HL-5 (dịch vụ không ánh xạ); ánh xạ đổi phải ghi dòng thay đổi cho loại phòng (AC-M16-035) |
| ST-M16-F02-02 | Màn Angular Ánh xạ | giao diện | F02-01 | M | BR-M16-044 đến BR-M16-046 | - |
| ST-M16-F03-01 | Lệnh quy tắc đóng bán và đưa Stop Sell vào tính ô đẩy | lệnh | F00-09, F04-03 | M | BR-M16-048 đến BR-M16-055, BR-M16-148; AC-M16-042 đến AC-M16-049 | Chặn: HL-3 và OQ-M16-048; với Hotel Link hiện khoá toàn bộ, làm sau khi khả năng đổi thành Có |
| ST-M16-F03-02 | Màn Angular Đóng bán | giao diện | F03-01 | S | BR-M16-148 | Khoá nút khi khả năng Không |
| ST-M16-F04-01 | Bộ xử lý sự kiện thành dòng thay đổi: phạm vi ảnh hưởng theo từng EV, cắt cửa sổ, bỏ loại phòng chưa ánh xạ, gộp dòng | sự kiện | F00-08, F02-01 | L | BR-M16-061 đến BR-M16-064; TX-22; AC-M16-053 đến AC-M16-058 | Gộp dòng Pending cùng loại phòng có khoảng ngày giao hoặc liền nhau |
| ST-M16-F04-02 | Job đẩy phần tính: lấy dòng, tính lại số phòng trống từ VW-02, VW-07, (giá từ VW-08 khi có khả năng), so `ChannelAriState` và số phòng trống kênh | khung nhìn | F04-01, F00-07 | L | BR-M16-016, BR-M16-017, BR-M16-065, BR-M16-066, BR-M16-149, BR-M16-150; AC-M16-154 | Số phòng không âm; đẩy là giá trị tuyệt đối nên ghi đè số nhân viên hạ tay ở kênh (BR-M16-150) |
| ST-M16-F04-03 | Job đẩy phần gửi: chia lô theo số ngày và số ô, gọi bộ chuyển đổi, ghi `ChannelAriState`, kết quả, thử lại, Failed | lệnh | F04-02, F00-05 | L | BR-M16-067 đến BR-M16-069, BR-M16-073, BR-M16-074, BR-M16-012; AC-M16-010, AC-M16-059 | 250 ô, giới hạn 100: ba lần gọi, 249 ô xác nhận (AC-M16-059); chặn một phần: HL-3 |
| ST-M16-F04-04 | Mở rộng cửa sổ, đối soát định kỳ, cảnh báo kéo dài EV-33, dọn dẹp hằng ngày | lệnh | F04-03 | M | BR-M16-070 đến BR-M16-072, BR-M16-117; AC-M16-013 | Cửa sổ tối đa 720 ngày (CF-35) |
| ST-M16-F04-05 | Lệnh Đẩy ngay, Thử lại, Bỏ qua và màn Angular hàng đợi | giao diện | F04-03 | M | BR-M16-056 đến BR-M16-058; AC-M16-050 đến AC-M16-052 | Tối đa 100 dòng chọn |
| ST-M16-F05-01 | Xem trước chênh lệch và các lệnh đẩy các dòng lệch, đẩy lại toàn bộ, Đồng bộ đầy đủ | lệnh | F04-03 | M | BR-M16-075 đến BR-M16-084; AC-M16-064 đến AC-M16-071, AC-M16-144 | Đồng bộ đầy đủ thay các dòng chờ cũ bằng dòng `FULL` và đặt `BaselineAt` (AC-M16-068) |
| ST-M16-F05-02 | Màn Angular Đồng bộ thủ công | giao diện | F05-01 | M | BR-M16-075 đến BR-M16-078 | - |
| ST-M16-F06-01 | Job kéo: `PullCursor`, lần kéo đầu, bắt kịp sau khởi động, Kéo ngay; ghi hộp thư đến một giao dịch cho cả trang, dời mốc và xác nhận sau commit | lệnh | F00-06, F00-02, F00-07 | L | BR-M16-086 đến BR-M16-091, BR-M16-119, BR-M16-151, BR-M16-154; AC-M16-073, AC-M16-075, AC-M16-077, AC-M16-108 | Chặn: HL-2; không bỏ sót đơn nào một cách im lặng (BR-M16-020) |
| ST-M16-F06-02 | Chuẩn hoá và lưu đơn: chống trùng bộ ba, chọn phiên bản mới nhất, giá từng đêm, quy đổi ngoại tệ theo `Nationality.Exchange`, chế độ Thử ghi TestOnly | dữ liệu | F06-01, F00-02 | L | BR-M16-092, BR-M16-093, BR-M16-130, BR-M16-131, BR-M16-135, BR-M16-152; AC-M16-016, AC-M16-018, AC-M16-072, AC-M16-074, AC-M16-079, AC-M16-127, AC-M16-132 | Chặn: HL-8; ví dụ AC-M16-132: 99.99 đêm EUR tỷ giá 25,431.275 thành 2,542,873 VND |
| ST-M16-F06-03 | Tác vụ che dữ liệu cá nhân sau 30 ngày và màn Angular hộp thư đến | giao diện | F06-02 | M | BR-M16-094, BR-M16-095; CF-37; AC-M16-082, AC-M16-126 | Chờ pháp chế PC-12; `RawMessage` đặt trống, giữ `RawHash` |
| ST-M16-F07-01 | Kiểm trước khi áp: ánh xạ, giá từng đêm, tiền tệ, số phòng, kiểm còn phòng (INV-35) | khung nhìn | F06-02, MOD-06 (VW-02) | L | BR-M16-096, BR-M16-120, BR-M16-133, BR-M16-134, BR-M16-136, BR-M16-157; AC-M16-111 | Không đủ phòng thì không gọi CMD-08 và vào Cần xử lý `HET_PHONG` |
| ST-M16-F07-02 | Chọn thao tác và gọi CMD-08, xử lý kết quả, thử lại, `ERR-BUSY`, mở dòng phòng nhiều phòng thành nhiều phòng-đơn | lệnh | F07-01, MOD-06 (CMD-08) | L | BR-M16-097 đến BR-M16-101, BR-M16-108, BR-M16-109, BR-M16-156, BR-M16-160; TX-24; AC-M16-084, AC-M16-086, AC-M16-104 | Chặn: OQ-M16-046, OQ-M16-052; mỗi mã đơn kênh một tiến trình, `RequestId` xác định |
| ST-M16-F07-03 | Danh sách Cần xử lý: vào NeedAction, EV-32, Duyệt tay (APPROVE, APPROVE_MANY, REJECT) và xử lý thủ công (RETRY, APPLY_OVERBOOK, MARK_HANDLED, IGNORE) | lệnh | F07-02 | L | BR-M16-102 đến BR-M16-107, BR-M16-121 đến BR-M16-126; INV-34; AC-M16-089, AC-M16-092, AC-M16-112, AC-M16-115 | Đơn `DUYET_TAY` chưa giữ phòng (GAP-52, OQ-M16-032) |
| ST-M16-F07-04 | Màn Angular Cần xử lý | giao diện | F07-03 | L | BR-M16-103, BR-M16-122; AC-M16-113, AC-M16-117 | So đơn kênh với đơn hiện có |
| ST-M16-F08-01 | Tổng quan, huy hiệu số đơn chờ, nhật ký đồng bộ và xuất | khung nhìn | F00-02, F04-03 | M | BR-M16-110, BR-M16-111, BR-M16-114, BR-M16-115; AC-M16-097, AC-M16-098, AC-M16-100, AC-M16-101, AC-M16-120 | Nhật ký chỉ ghi thêm, không chứa thân đơn (BR-M16-145) |
| ST-M16-F08-02 | Đối soát phòng trống: tính lại tại lúc bấm bằng VW-02, VW-07, VW-08 và `ChannelAriState`, nguyên nhân gợi ý | khung nhìn | F04-02 | L | BR-M16-112, BR-M16-113, BR-M16-116; AC-M16-099, AC-M16-102 | 720 ngày nhân 30 loại phòng (21,600 ô) trong 10 giây bằng một truy vấn khung nhìn theo khoảng ngày |
| ST-M16-F08-03 | Đăng ký kiểm Đóng ngày NA-36 vào GATE-05 và màn Angular theo dõi | sự kiện | F07-03, MOD-11 | M | BR-M16-127; NA-36; AC-M16-121 | Mức Cảnh báo, không bắt buộc; CF-33 tắt thì Đạt |

## 7. Nhóm kiểm thử khó phải có

| Nhóm kiểm thử khó | Vì sao khó | Ví dụ số hoặc kịch bản (từ AC) | Dải AC | Story |
|---|---|---|---|---|
| Chống trùng và đồng thời khi áp đơn | Hai tiến trình cùng một mã đơn kênh; ba lớp chống trùng | Kênh gửi cùng bộ ba (`HL-998`, phiên bản 2) hai lần: một dòng hộp thư, một đơn mang `OnlineCode` `HL-998`; hai tiến trình nhận `HL-4001`: chỉ một lấy được thuê hạn, cùng `RequestId` nên lần hai trả kết quả cũ | AC-M16-016, AC-M16-104 | F00-10, F07-02 |
| Kéo đơn không mất mốc | Trang kết quả ghi trong một giao dịch rồi mới dời `PullCursor` và xác nhận | Trang 20 đơn lỗi ở đơn thứ 12: không commit, mốc giữ nguyên, lượt sau ghi đủ 20; ứng dụng dừng 08:10 đến 09:30: lượt đầu sau khởi động kéo ngay và ghi đủ 7 đơn | AC-M16-018, AC-M16-075, AC-M16-077, AC-M16-108, AC-M16-156 | F06-01 |
| Đẩy chỉ ô lệch và chia lô | Giá trị tuyệt đối ghi đè số tay ở kênh; chia lô theo số ngày và số ô; một ô bị từ chối không làm hỏng ô khác | 250 ô cần đẩy, giới hạn 100: ba lần gọi tuần tự, ô thứ 7 bị từ chối `VINH_VIEN`: 249 ô ghi `ChannelAriState`, dòng chứa ô lỗi sang Failed | AC-M16-059, AC-M16-066, AC-M16-154 | F04-02, F04-03 |
| Thử lại và Failed | Giãn cách gấp đôi, lỗi vĩnh viễn sang Failed ngay | `MaxAttempts` 5, giãn cách 5 phút: 5, 10, 20, 40 phút rồi Failed ở lần 5 | AC-M16-010, AC-M16-148 | F00-07, F04-03 |
| CF-33 tắt rồi bật lại | Dữ liệu cũ phải giữ; job chỉ chạy sau Đồng bộ đầy đủ | `BaselineAt` nhỏ hơn `ChannelSyncChangedAt`: job không đẩy, hiện "Cần đồng bộ đầy đủ" | AC-M16-003 | F00-08, F01-02 |
| Cửa sổ 720 ngày và đối soát 21,600 ô | Quy mô và thời gian 10 giây | Cửa sổ lần đầu từ 2026-11-18 tới 2028-11-06 (720 ngày); lượt sau thêm dòng `WINDOW` | AC-M16-013, AC-M16-099, AC-M16-102 | F04-04, F08-02 |
| Kiểm còn phòng trước khi áp và Duyệt nhiều | Phải kiểm lại lúc bấm, dự báo cộng dồn theo thứ tự nhận | Deluxe 10 phòng, 2 khoá, 7 đơn giữ đêm: còn 1 nên đơn cần 2 phòng vào `HET_PHONG` và phát EV-32; Duyệt 60 đơn, 58 chuyển New theo hai lô con 50 và 8 | AC-M16-111, AC-M16-112, AC-M16-115, AC-M16-092 | F07-01, F07-03 |
| Quy đổi ngoại tệ và giá từng đêm | Làm tròn từng đêm và tỷ giá có phần thập phân | USD tỷ giá 25,000 và 100 mỗi đêm thành 2,500,000; EUR tỷ giá 25,431.275: 99.99 thành 2,542,873 và 0.50 thành 12,716 | AC-M16-132 | F06-02 |
| Kết quả bộ chuyển đổi sáu tình huống | HTTP 200 có cờ sai; từ chối không lý do; lỗi tạm thời và vĩnh viễn | Sáu tình huống chuẩn hoá về Thành công, Từ chối rõ (`VINH_VIEN`), `TU_CHOI_KHONG_LY_DO` (`TAM_THOI`) và các lớp còn lại | AC-M16-148 | F00-03 |
| Dữ liệu cá nhân và nhật ký | Không chép thân đơn vào nhật ký; che sau 30 ngày; không số giấy tờ, không số thẻ | Nhật ký APPLY_ORDER chỉ có mã đơn kênh, phiên bản, kết quả; không họ tên, điện thoại, email | AC-M16-019, AC-M16-082, AC-M16-096, AC-M16-126, AC-M16-149 | F06-03, F08-01 |
| Chế độ Thử là chạy khô | Hotel Link không có môi trường thử riêng | Mỗi lô ghi nhật ký `IsTest` true "Chạy khô: chưa gửi lên kênh" và kênh không nhận lệnh đẩy hay xác nhận nào | AC-M16-012, AC-M16-144 | F00-11 |

## 8. Điểm mở chặn việc cài và giả định tạm

### 8.1 Điểm chờ bên ngoài HL-1 đến HL-8 (mục 14 của hợp đồng)

Bằng chứng ghi theo D82: mã tích hợp Hotel Link do người dùng tự làm, đã chạy thật ở sáu thao tác. Chưa có tài liệu API chính thức; tài liệu công khai trả mã 403 với công cụ tự động nên người dùng cần tải về dạng tệp và đưa vào nguồn của dự án (OQ-M16-044).

| Mã | Điều chưa biết | Bằng chứng hiện có | Story chịu ảnh hưởng | Mặc định tạm khi cài |
|---|---|---|---|---|
| HL-1 | Định dạng truyền tin, cách xác thực chi tiết, tên thao tác, bảng mã lỗi, môi trường thử | API v2 dạng JSON qua HTTPS, mọi lệnh POST; xác thực Basic lấy token Bearer sống khoảng 3,600 giây; chưa có môi trường thử riêng, bảng mã lỗi, đẩy giá, đẩy Stop Sell, lấy gói giá | F00-03 đến F00-06, F01-02, F02-01, F00-11 | Viết theo bộ chuyển đổi giả; bảng khả năng khai Không cho điều chưa xác nhận (BR-M16-138) |
| HL-2 | Đơn về: xác nhận đã nhận, đơn sửa và huỷ gửi toàn bộ hay phần chênh, phiên bản so sánh được không, kéo theo mốc không | Đã chốt phần mềm tự kéo (D53); Hotel Link có xác nhận từng đơn, kéo bằng một lệnh theo khoảng ngày và bộ lọc ngày, không có con trỏ, mỗi phiên bản mang toàn bộ nội dung | F00-06, F06-01, F06-02 | `OrderVersion` dựng từ loại thông báo và băm nội dung (BR-M16-153); cửa sổ lùi 3 ngày; giả định có trả lại đơn ở các lượt chồng nhau (OQ-M16-042) |
| HL-3 | Giới hạn tần suất, kích thước lô, gửi toàn bộ hay phần thay đổi, xử lý dữ liệu trùng | Số phòng đẩy là giá trị tuyệt đối; một lệnh chứa mọi loại phòng, 10 ngày một lệnh, nghỉ 3 giây giữa lệnh, một lệnh tại một thời điểm, HTTP 429 chờ 15 giây; lấy 31 ngày từng bị từ chối | F00-05, F04-02, F04-03 | `MaxDaysPerCall` 10 (khoảng 1 đến 31), nhịp 3 giây (OQ-M16-041, OQ-M16-007) |
| HL-4 | Quy trình chứng nhận PMS, môi trường thử, thủ tục kích hoạt qua đối tác địa phương | Chưa có | F01-02, F00-11 | Thử là chạy khô; điều kiện chạy thật theo BR-M16-033 và XF-37 bước 5 |
| HL-5 | "Mã dịch vụ" của Hotel Link là gì | Đơn mang danh sách dịch vụ thêm có mã, tên, số lượng, tiền; chưa có thao tác lấy danh sách | F00-06, F02-01 | Không ánh xạ dịch vụ; lưu tham khảo ở `ChannelInboxExtra` (BR-M16-155, EP-22) |
| HL-6 | Đối tác địa phương của Hotel Link tại Việt Nam | Người dùng liên hệ; không ghi tên vào tài liệu | F00-11 | Không ảnh hưởng thiết kế; ảnh hưởng ngày chạy thật |
| HL-7 | Danh sách nguồn (OTA) kênh ghi trong đơn và cách lấy | Mỗi đơn mang mã và tên nguồn; không có thao tác lấy danh sách | F02-01, F06-02 | Ánh xạ nguồn tuỳ chọn, chỉ thành hình khi gặp nguồn mới ở đơn về; thiếu thì dùng nguồn mặc định (CF-38) |
| HL-8 | Cách kênh trả giá từng đêm, thuế và tiền kênh thu hộ | Giá từng đêm là cặp (ngày, giá) theo mã tiền tệ ISO; cấp đơn có tổng tiền, thuế phí, thuế phí thu tại khách sạn, phí thanh toán, đặt cọc, giảm giá, cờ trả tại khách sạn | F06-02, F07-01 | Chỉ lưu tham khảo (GAP-50); giá đẩy gồm thuế phí theo D61 chỉ khi khả năng đẩy giá Có; kế toán KT-14 |

### 8.2 Điểm mở OQ và điều kiện khác ảnh hưởng thiết kế

| Mã | Điều chưa chắc | Mặc định đề xuất và giả định tạm | Story chịu ảnh hưởng |
|---|---|---|---|
| OQ-M16-048 và OQ-M16-055 | Hotel Link có nhận đẩy giá và Stop Sell từ PMS không; có đóng bán bằng cách đẩy số phòng bằng 0 không | Khai Không cho tới khi xác nhận; không đóng bán bằng số 0; dùng số phòng giữ lại `ReserveRooms` hoặc khoá phòng | F03-01, F04-02 |
| OQ-M16-025 | Bộ lập lịch của nền tảng chạy job cho nhiều khách sạn thế nào | Mỗi khách sạn một lượt riêng theo thuê hạn; số lượt song song do nền tảng đặt | F00-07 |
| OQ-M16-046 | Dòng phòng có số lượng lớn hơn 1: giá một phòng hay cả số lượng | Mở thành đúng n phòng-đơn, giá từng đêm là giá một phòng | F07-02 |
| OQ-M16-052 | CMD-08 không có thao tác không đến | Áp đơn không đến bằng huỷ, ghi trạng thái kênh vào ghi chú; hệ quả: báo cáo tỷ lệ huỷ và NoShow của MOD-15 (M15-F15) đếm vào Huỷ chứ không vào Không đến; đề nghị MOD-06 xét thêm thao tác không đến ở CMD-08 | F07-02 |
| OQ-M16-053 | CF-38 vẫn bắt nhóm nguồn khách tra giá để chuyển Chạy thật dù chưa đẩy giá | Giữ bắt buộc theo hợp đồng (D23) và đề nghị hợp đồng thêm ngoại lệ | F01-02 |
| OQ-M16-032, OQ-M16-036, OQ-M16-022 | Đơn chờ duyệt chưa giữ phòng; MOD-14 báo khi nào; MOD-14 có bỏ qua thông báo cho đơn có `OnlineCode` | Không giữ phòng tạm; chỉ `HET_PHONG` qua kênh Internal; MOD-14 quyết định phần của mình | F07-03, F08-03 |
| OQ-M16-054, OQ-M16-056, OQ-M16-057, OQ-M16-058 | Cặp Basic thuộc phần mềm hay từng khách sạn; ô khoá trống; ghi token vào nhật ký; dữ liệu cá nhân trong nhật ký | Cặp Basic là cấu hình triển khai của ứng dụng; ô trống bị từ chối; token chỉ ở bộ nhớ đệm; nhật ký chỉ có mã đơn | F00-04, F01-02, F00-03 |
| KT-14 và PC-12 | Hạch toán đơn kênh, tiền kênh thu hộ; lưu bản sao dữ liệu cá nhân của khách và nhà cung cấp có thể ở nước ngoài | Đơn kênh không ghi thanh toán và không lập hoá đơn tự động (GAP-50); giữ bản sao 30 ngày rồi che | F06-02, F06-03 |
| Điều kiện từ module khác | CMD-08 và VW-04 lọc `OnlineCode`, VW-08 dạng khoảng ngày, VW-02 dạng bảng, EV-31, `Reservation.OnlineCode` duy nhất | Làm bộ chuyển đổi giả cho CMD-08 nếu MOD-06 chưa xong; chạy truy vấn rà dữ liệu trùng trước khi bật ràng buộc | F07-02, F04-02, F00-10 |

### 8.3 Điều ghi nhận khi đọc SRS

| Điều ghi nhận | Cách cài tạm | Nơi liên quan |
|---|---|---|
| Hợp đồng và module cho phép Hotel Link chỉ đẩy số phòng trống nhưng vẫn bắt chọn nhóm nguồn khách tra giá và có hành động Đóng bán (khoá) và đối soát giá | Cài đầy đủ nhưng khoá theo khả năng; không viết lệch hợp đồng | BR-M16-139, BR-M16-148; OQ-M16-053 |
| Tên và hành vi các thao tác Hotel Link đều suy từ mã người dùng tự làm, không từ tài liệu chính thức | Mọi story chạm Hotel Link kèm kiểm thử với bộ chuyển đổi giả và kiểm lại khi có tài liệu | HL-1; OQ-M16-044 |

Phần chưa đọc: không đọc từng file `04_Fnn_*.md` và `07_nghiem-thu_Fnn.md` của MOD-16, chỉ đọc `00_index.md`, `01_quy-tac-chung.md`, `05_du-lieu.md`, `06_tich-hop.md`, đầu đoạn các quy tắc BR của từng chức năng, bảng Hành động và một số AC; không đọc `09_truy-vet.md`, `10_kiem-tra.md`; mục 7 và mục 8 của hợp đồng chỉ đọc qua SM-11, SM-12, TX-22 đến TX-24, INV-30 đến INV-35. Ánh xạ AC đến story ở mục 6 và 7 theo dải của từng chức năng, cần đối chiếu lại khi tách story.

## 9. Thứ tự cài đề xuất trong module

Điều kiện vào: MOD-01, MOD-02, MOD-03, MOD-04, MOD-06, MOD-11 giai đoạn 1 đã xong, kèm CMD-08, VW-02 dạng bảng, VW-08 dạng khoảng ngày, VW-04 lọc `OnlineCode` và ràng buộc duy nhất của `Reservation.OnlineCode`. Mọi bước chạm Hotel Link làm với bộ chuyển đổi giả (F00-03) và ghép Hotel Link thật ở bước 9.

| Bước | Việc làm | Story hoặc nhóm story | Ghi chú |
|---|---|---|---|
| 1 | Bảng, quy tắc chung của lệnh, cổng bộ chuyển đổi kèm bộ chuyển đổi giả | F00-01, F00-02, F00-03, F00-09 | Điều kiện để các bước sau chạy không chờ tài liệu |
| 2 | Hạ tầng job và nhận sự kiện | F00-07, F00-08 | Cần xác nhận bộ lập lịch của nền tảng (OQ-M16-025) |
| 3 | Cấu hình kết nối và ánh xạ | F01-01, F01-02 (phần không chờ HL-4), F01-03, F02-01, F02-02 | Chạy trên bộ chuyển đổi giả |
| 4 | Luồng đẩy số phòng trống | F04-01, F04-02, F04-03, F04-04, F04-05, F05-01, F05-02 | Chỉ số phòng trống; giá và Stop Sell chờ khả năng (F03 để sau) |
| 5 | Luồng kéo đơn | F06-01, F06-02, F06-03 | Chế độ Thử trước, TestOnly |
| 6 | Luồng áp đơn và Cần xử lý | F07-01, F07-02, F07-03, F07-04 | Cần CMD-08 của MOD-06 |
| 7 | Theo dõi, nhật ký, đối soát, NA-36 | F08-01, F08-02, F08-03 | Làm sau khi đẩy và kéo ổn |
| 8 | Kiểm thử hợp đồng và đồng thời | F00-10 | Gồm rà `OnlineCode` trùng |
| 9 | Ghép Hotel Link thật, chế độ Thử rồi Chạy thật | F00-04, F00-05, F00-06, F01-02 (GO_LIVE), F00-11 | Chỉ sau khi HL-1, HL-2, HL-3, HL-4, HL-6 gỡ |
| 10 | Đóng bán và đẩy giá (khi khả năng đổi thành Có) | F03-01, F03-02, phần giá của F04-02 | Chờ HL-3 và OQ-M16-048; tách lại story trước khi làm |
