---
id: F-02-01
name: Khách sạn
module: HotelConfig
module_no: 2
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §2.12 §3 K77, doc/modules/MOD-02_cau-hinh-khach-san/04_F01_khach-san.md, doc/modules/MOD-02_cau-hinh-khach-san/01_quy-tac-chung.md, A-10, A-55, A-56, A-57, A-58, A-59, A-60, A-62, A-65, Q-56, Q-57, OQ-M02-005, OQ-M02-009, OQ-M02-027, OQ-M02-035, OQ-M02-037, OQ-M02-040, OQ-M02-054]
tables:
  - sql-table/Hotel.sql | doc-ghi
  - sql-table/TaxAndServiceCharge.sql | doc-ghi
  - sql-table/Warehouse.sql | doc-ghi
  - sql-table/GuestClass.sql | ghi
  - sql-table/Unit.sql | ghi
  - sql-table/BookingStatus.sql | ghi
  - sql-table/AdvancedNote.sql | ghi
  - sql-table/ComplaintCategory.sql | ghi
  - sql-table/Payment.sql | ghi
  - sql-table/ShiftDefinition.sql | ghi
  - sql-table/PartnerGroup.sql | ghi
  - sql-table/TimeSystem.sql | ghi
  - sql-table/NotificationTemplate.sql | ghi
  - sql-table/NotificationRule.sql | ghi
  - sql-table/Customer.sql | chi-doc
  - sql-table/Zone.sql | ghi
  - sql-table/Floor.sql | ghi
  - sql-table/RoomType.sql | ghi
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/ServiceType.sql | ghi
  - sql-table/Service.sql | ghi
  - sql-table/Product.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | ghi
  - sql-table/Partner.sql | ghi
enums: [EProcessLogAction, ETaxServiceChargeType]
open: []
---

# F-02-01 — Khách sạn

## Mục tiêu
Quản lý danh sách khách sạn của công ty và thông tin chung của từng khách sạn: liên hệ và pháp lý, giờ chuẩn nhận và trả phòng, phút ân hạn, mười ba tham số vận hành, công tắc kết nối kênh bán, mức thuế và phí dịch vụ mặc định. **Thêm khách sạn (K77, hành động nhật ký `CreateHotel`) là điểm khởi đầu cấu hình một khách sạn mới**: cùng một giao dịch tạo khách sạn, ba mức thuế phí mặc định, Kho chính và phát EV-18 (ngày hệ thống). Mỗi khách sạn tương ứng một `Department` của lõi, nối bằng **mã** (A-56, A-57). Hộp thoại của khách sạn là vỏ chung bảy tab của cả MOD-02; khách sạn không có chức năng xoá, chỉ Ngừng sử dụng.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- **Chỉ khi thêm:** quản trị đã tạo đơn vị tương ứng ở SSO và SSO đã đồng bộ về `adm.Department` của PMS (đến 5 phút); đơn vị có mã khác rỗng và chưa gắn khách sạn nào (A-57, A-58 mục 5). PMS không ghi `adm.Department`.
- Danh mục dùng chung của MOD-01 nên có sẵn (XF-01 bước 1) nhưng KHÔNG chặn việc tạo khách sạn.
- Danh sách khách sạn là dữ liệu chung: không yêu cầu chọn khách sạn. Các tab 2 đến 7 của hộp thoại thuộc phạm vi theo khách sạn đang mở (client gửi `HotelId`, A-10).
- Bảng của MOD-11 (`TimeSystem`) và MOD-14 (`NotificationTemplate`, `NotificationRule`) đã có (A-68, A-74); chưa có `EventOutbox` / `EventInbox` (A-55, chờ lõi): xem mục Tác động bảng.

## Luồng chính
**Xem danh sách** (M02-F01-VIEW)
1. Người dùng mở chức năng: hệ thống nạp mọi khách sạn, kể cả khách sạn Ngừng sử dụng, và hiện hồ sơ của khách sạn thuộc vai trò đang dùng.
2. Có từ hai khách sạn: người dùng chọn khách sạn khác ở cột bên trái, trang hiện hồ sơ của khách sạn đó. Tìm, lọc và phân trang vẫn có ở máy chủ nhưng giao diện không còn dùng (đổi 2026-12-27).

**Thêm khách sạn — K77** (M02-F01-ADD)
1. Người dùng bấm Thêm mới: hộp thoại mở với các ô trống hoặc giá trị mặc định (giờ nhận / giờ trả để trống, `MinutesBlock` 10, `InitialBusinessDate` = ngày đồng hồ hôm nay giờ Việt Nam, mười ba tham số vận hành ở giá trị mặc định, hai ô thuế phí mặc định khoá và hiện 5% và 10%, công tắc Kết nối kênh bán khoá ở Tắt).
2. Người dùng chọn đơn vị (mã), nhập các trường bắt buộc; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm bắt buộc, độ dài, miền giá trị, đơn vị tương ứng, trùng `Code` và `Name`, rồi ba điều kiện của ngày hệ thống bắt đầu; có lỗi thì hiện dưới đúng ô, không ghi. Có cảnh báo mềm (mã số thuế, email, điện thoại, ngày lùi quá 31 ngày) thì hiện hộp xác nhận; từ chối thì giữ hộp thoại.
4. Hợp lệ: MỘT giao dịch ghi `Hotel`; sao chép ba mức thuế phí mặc định; đặt `DefaultServiceCharge` 5 và `DefaultTaxRate` 10; tạo Kho chính; phát EV-18 (MOD-11 tạo `TimeSystem` đồng bộ; MOD-14 nhận không đồng bộ qua outbox của lõi [chờ A-55]); lõi ghi nhật ký `CreateHotel`.
5. Bước 4 lỗi ở bất kỳ phần nào: không tạo gì, hiện lỗi, giữ hộp thoại.
6. Thành công: khách sạn có `Id`, `Status` true; hộp đóng, trang chuyển sang hồ sơ của khách sạn vừa tạo với thẻ «Thiết lập tiếp theo» (đổi 2026-12-27, R-02-01-35).

**Sửa** (M02-F01-EDIT)
1. Bấm Sửa ở thẻ đầu, hoặc ✎ ở một thẻ của trang hồ sơ: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại ở đúng nhóm ô của thẻ đó (đổi 2026-12-27, R-02-01-35).
2. Đổi thông tin, giờ chuẩn, tham số vận hành hoặc hai ô thuế phí mặc định, bấm Lưu: kiểm như khi thêm (không có `InitialBusinessDate`, không có bước EV-18); ghi, điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký.
3. Giờ chuẩn mới chỉ áp cho phòng-đơn tạo sau; giá trị mới của tham số vận hành chỉ áp cho thao tác sau lúc lưu.

**Ngừng sử dụng và bật lại** (trong M02-F01-EDIT)
1. Tắt công tắc Trạng thái rồi Lưu: nếu `ChannelSyncEnabled` đang true thì chặn "Hãy tắt kết nối kênh bán trước khi ngừng sử dụng khách sạn".
2. Ngược lại hệ thống gọi DC-12, hiện cảnh báo nêu số lượng bản ghi tham chiếu theo từng bảng; xác nhận thì ghi `Status` false (không phát sự kiện), từ chối thì không đổi.
3. Khách sạn Ngừng sử dụng vẫn hiện ở trang khách sạn; hộp Sửa vẫn mở được và có câu nhắc ở đầu hộp, thẻ «Thiết lập tiếp theo» ẩn (đổi 2026-12-27 và 2026-12-28, Hotel decisions #34, #35). Bật lại công tắc rồi Lưu: `Status` true, khách sạn hiện lại ở danh sách chọn khách sạn.

**Bật hoặc tắt kết nối kênh bán** (M02-F01-SETTING_EDIT)
1. Trong hộp Sửa, nhóm «Thuế phí và kênh bán», gạt công tắc "Kết nối kênh bán": hộp xác nhận mở, nêu hậu quả và có ô lý do bắt buộc.
2. Xác nhận: một giao dịch ghi `ChannelSyncEnabled`, `ChannelSyncChangedAt` (giờ Việt Nam), `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký giá trị trước, giá trị sau và lý do. Đóng hộp xác nhận thì công tắc về giá trị cũ, không ghi gì.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-01-1 | `Code` bắt buộc, tối đa 50 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu; duy nhất toàn hệ thống vĩnh viễn, không phân biệt hoa thường, kể cả khách sạn Ngừng sử dụng (ràng buộc duy nhất thường, không lọc theo `Status`). Khách sạn không bao giờ bị xoá nên mã đã dùng không dùng lại được. | BR-M02-005, BR-M02-007, A-60 |
| R-02-01-2 | `Name` bắt buộc, tối đa 200 ký tự; cùng cách bỏ khoảng trắng, phạm vi duy nhất và cách so sánh với `Code`. | BR-M02-006, BR-M02-007 |
| R-02-01-3 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện "Mã đã tồn tại" / "Tên đã tồn tại" ngay dưới đúng ô, không ghi; khi sửa, kiểm trùng loại trừ chính bản ghi. | BR-M02-008 |
| R-02-01-4 | `Hotel.Code` = mã `Department` của lõi; khách sạn ↔ đơn vị nối bằng `Hotel.DepartmentMappingId` = `adm.Department.Id` (không khoá ngoại; mỗi đơn vị gắn đúng một khách sạn — chỉ mục duy nhất) — A-83 thay A-57 mục 1. Khi thêm, K77 chọn và kiểm: phải có đúng một `adm.Department` mang mã đó, mã khác rỗng (`Department.Code` của lõi không bắt buộc) và `Status` true (đang Sử dụng); KHÔNG lọc theo `AppId` (`adm.Department` ở CSDL PMS không có cột này, SCIM chỉ đồng bộ đơn vị của phần mềm này); đơn vị cấp công ty mã `HO` không gắn khách sạn: không liệt kê, chọn thì từ chối (dev chốt 2026-12-28); chưa có thì từ chối, không tạo; hợp lệ thì ghi `Code` = mã đơn vị VÀ `DepartmentMappingId` = `Id` của đơn vị đó. PMS KHÔNG ghi `adm.Department`. | A-56, A-57, A-83, A-58 mục 5 (đính chính 2026-11-21: lọc theo `Code` khác rỗng và `Status` true), 16_NEW §2.12 ghi chú K77 |
| R-02-01-5 | Khi sửa `Code` (SRS cho sửa khi tạo nhầm): kiểm lại như R-02-01-4 và cập nhật `DepartmentMappingId` theo đơn vị mới; đổi mã là nối sang đơn vị khác nên vai trò gắn theo `{mã vai trò}-{mã đơn vị}` đổi theo; hộp thoại nêu cảnh báo trước khi lưu. | BR-M02-005 (M02-F01-EDIT "kể cả `Code`, `Name` khi tạo nhầm"), A-56; [AI đề xuất] |
| R-02-01-6 | `HotelId` của mỗi request KHÔNG do client gửi: máy chủ suy từ `DepartmentId` của vai trò đang dùng (header `RoleCode` = `{mã vai trò}-{mã đơn vị}`) qua `Hotel.DepartmentMappingId`; đơn vị chưa gán khách sạn thì chức năng riêng theo khách sạn bị chặn («Đơn vị hiện tại chưa được gán khách sạn»). Không có header `HotelId` và không sửa lõi. | A-83 (thay A-57 mục 3, A-82 mục 1), A-10 |
| R-02-01-7 | `TaxCode` bắt buộc, tối đa 50 ký tự; sau khi bỏ khoảng trắng và gạch nối mà không đủ 10 hoặc 13 chữ số thì hiện cảnh báo mềm "Mã số thuế không đủ 10 hoặc 13 chữ số, hãy kiểm tra lại" và chỉ lưu khi người dùng xác nhận. | BR-M02-022 |
| R-02-01-8 | `Address` tối đa 1000, `Phone` 20, `Email` 100, `Fax` 100, `CompanyName` 200, `CompanyReportTitle1` 200, `CompanyReportTitle2` 200 ký tự (và ảnh logo `LogoImage` theo R-02-01-9); đều không bắt buộc. `Email` có dạng tên@miền.đuôi; `Phone` chỉ gồm chữ số, dấu cộng, khoảng trắng, dấu chấm, gạch nối; sai dạng thì cảnh báo mềm "Email không đúng dạng" / "Số điện thoại không đúng dạng", chỉ lưu khi xác nhận. | BR-M02-022 |
| R-02-01-9 | Logo khách sạn là ẢNH NHÚNG trong cột `LogoImage` (chuỗi `data:image/png;base64,…` hoặc `data:image/jpeg;base64,…`), KHÔNG lưu tệp ở File API; chọn ảnh bằng ô chọn ảnh của khung, không có bước tải lên riêng. Không bắt buộc (trống = không có logo, đầu trang báo cáo như cũ). Máy chủ kiểm khi lưu (gọi thẳng API cho cùng kết quả như nhập ở giao diện): chỉ nhận đúng hai loại PNG và JPEG; phần sau dấu phẩy là base64 hợp lệ; chuỗi tối đa 100.000 ký tự (khoảng 75 KB ảnh); chữ ký tệp khớp loại khai (PNG `89 50 4E 47 0D 0A 1A 0A`, JPEG `FF D8 FF`). Loại khác (GIF, WEBP, SVG, ICO — ô chọn ảnh vẫn cho chọn) hoặc sai chữ ký / quá cỡ ⇒ từ chối bằng câu tiếng Việt, không lưu. Cột `Logo` (đường dẫn, ≤ 200) là CŨ: giao diện không còn nhập, lưu hộp Sửa KHÔNG làm mất giá trị đã có; chỉ mục đích tương thích hợp đồng API cũ. Nhật ký thay đổi chỉ ghi «Logo: đã đặt» / «Logo: đã đổi» / «Logo: đã xoá», TUYỆT ĐỐI không ghi nội dung ảnh. Danh sách khách sạn và Xuất Excel KHÔNG mang ảnh; chỉ chi tiết / hộp Sửa mang `logoImage`. Báo cáo in qua Report Service lấy logo VÀ đầu trang của khách sạn đang chọn (một chỗ chung cho bản in sẵn có, báo cáo hệ thống ở trung tâm «Báo cáo» và báo cáo tự tạo — `PmsReportHeaderProvider`, A-226): tên hoặc `CompanyReportTitle1` (kèm `CompanyReportTitle2` và tên khách sạn ở dòng địa chỉ), `Address`, `TaxCode`, `Phone`, `Email`, `CompanyName` (không in nếu trùng chữ đã in ở tiêu đề / dòng địa chỉ; trường rỗng thì không in); không có logo / sai định dạng / lỗi đọc ⇒ đầu trang như cũ, không báo lỗi. | OQ-M02-009 (đóng 2026-12-21, dev: «oke theo đề xuất, logo lấy từ hồ sơ khách sạn») |
| R-02-01-10 | `SettingCheckInTime`, `SettingCheckOutTime` bắt buộc, dạng `HH:mm` 24 giờ, KHÔNG có mặc định; giờ sai dạng bị từ chối "Giờ phải có dạng HH:mm từ 00:00 đến 23:59" ở giao diện lẫn máy chủ. Mọi giờ trong ngày tính theo giờ Việt Nam UTC+7; `Hotel` không có cột múi giờ và không có bốn cột `*ServiceId` (dịch vụ cấu hình nằm ở `HotelServiceBinding`). | BR-M02-017, BR-M02-020, BR-M02-151 |
| R-02-01-11 | Sửa giờ chuẩn chỉ áp cho phòng-đơn tạo sau (module đặt phòng sao giờ chuẩn vào phòng-đơn lúc tạo); phòng-đơn đã tạo giữ giờ đã sao. | BR-M02-019, CR-14 |
| R-02-01-12 | `MinutesBlock` (nhãn "Phút ân hạn") bắt buộc, mặc định 10, số nguyên 0 đến 60; ngoài khoảng bị từ chối "Phút ân hạn phải từ 0 đến 60". Đổi giá trị áp cho mọi lần tính tiền sau lúc lưu, kể cả phòng-đơn đang ở; giao dịch đã ghi giữ nguyên. | BR-M02-018, CR-09 |
| R-02-01-13 | Mười ba tham số vận hành: KHÔNG tham số nào bắt buộc nhập, hộp thoại thêm hiện sẵn giá trị mặc định, thiếu thì dùng mặc định (CR-07). Sáu cột `NOT NULL` có `DEFAULT` ở DB (`MaxRoomsPerReservation`, `BatchChunkSize`, `GateCheckTimeoutSeconds`, `GuestImportFileRetentionHours`, `CleaningBufferMinutes`, `ResetHousekeepingOnDayClose`): ô để trống thì máy chủ lưu giá trị mặc định, không báo lỗi bắt buộc. | BR-M02-091, A-62; phần máy chủ lưu mặc định [AI đề xuất] |
| R-02-01-14 | Miền giá trị do MÁY CHỦ kiểm lại (gọi thẳng API cho cùng kết quả như nhập ở giao diện), không có CHECK khoảng ở DB: `MaxRoomsPerReservation` 1 đến 500 (mặc định 100), `BatchChunkSize` 10 đến 100 (50), `GateCheckTimeoutSeconds` 5 đến 120 giây (15), `GuestImportFileRetentionHours` 1 đến 72 giờ (24), `CleaningBufferMinutes` 0 đến 240 phút (0). Ngoài khoảng: nút Lưu khoá và lỗi dưới ô "Giá trị phải từ [min] đến [max]". | BR-M02-091, BR-M02-151, A-62; OQ-M02-027 (mở) |
| R-02-01-15 | `OverbookingLimit` số nguyên 0 đến 9999: trống = không giới hạn (mặc định), 0 = không cho đặt vượt tồn, lớn hơn 0 = số phòng vượt tồn tối đa; vượt 9999 bị từ chối "Giá trị phải từ 0 đến 9999". **ĐỔI 2026-12-04 theo dev: không cho đặt vượt** — MOD-06 KHÔNG còn đọc CF-16 để nới Tồn (Tạo đơn theo loại / theo phòng, Thêm phòng, đổi ngày làm dài thêm / gia hạn, đổi loại phòng, hoàn tác Huỷ / NoShow luôn chặn `HET_PHONG` khi vượt Tồn THẬT — F-06-02 R-06-02-8, module Reservation decisions #95). CF-16 không dùng theo dev 2026-12-04: cột `Hotel.OverbookingLimit`, khoảng kiểm và nhật ký ở máy chủ GIỮ NGUYÊN (không xoá cột / cấu hình); chỉ còn được trả ở GetFormContext của Đặt phòng (thông tin). **Ô nhập đã ẨN khỏi form Khách sạn 2026-12-27 (A-238)**, vì để ô thì Quản lý tưởng còn đặt vượt được; bấm Lưu giữ nguyên giá trị đang lưu. | BR-M02-091, BR-M02-092 |
| R-02-01-16 | `ResetHousekeepingOnDayClose` là công tắc, mặc định Bật khi thêm khách sạn; khách sạn đã tạo trước giữ giá trị đã lưu. MOD-02 chỉ lưu và công bố; KHÔNG ghi `Room.HousekeepingStatus`. | BR-M02-092, D93 |
| R-02-01-17 | `CompensationRequiresComplaint` ("Đền bù phải có khiếu nại") là công tắc, mặc định Tắt, không bắt buộc; cột trống đọc là Tắt ở mọi nơi đọc. Đổi giá trị chỉ áp cho lần ghi đền bù sau: giao dịch đền bù, liên kết khiếu nại và số dư bill đã có giữ nguyên. MOD-02 KHÔNG ghi giao dịch hay khiếu nại và KHÔNG kiểm dịch vụ gán `COMPENSATION` khi đổi công tắc. | BR-M02-123, BR-M02-124, BR-M02-125 |
| R-02-01-18 | `ReopenDayWithinHours` ("Mở lại ngày trong vòng (giờ)") số nguyên 0 đến 8760, mặc định 0 (không cho Mở lại ngày); xoá trắng ô = không giới hạn thời gian; số âm, lớn hơn 8760 hoặc có phần thập phân bị từ chối. Đổi giá trị không mở lại hay khoá lại ngày nào; nhật ký ghi giá trị trước và sau; MOD-02 KHÔNG ghi `NightAuditLog`. | BR-M02-126, BR-M02-127, D44, D93 |
| R-02-01-19 | `GateRunTimeoutSeconds` (CF-31) số nguyên 5 đến 295 giây, mặc định 60 (trống đọc là 60) và KHÔNG nhỏ hơn `GateCheckTimeoutSeconds` (CF-12); so theo giá trị hiệu lực (CF-31 trống tính 60, CF-12 trống tính 15), kiểm lúc Lưu kể cả khi chỉ sửa CF-12. Lỗi: "Thời hạn cả lần chạy phải từ 5 đến 295 giây" hoặc "Thời hạn cả lần chạy phải không nhỏ hơn thời hạn mỗi kiểm tra [CF-12] giây". Chú thích dưới ô nêu thêm thời hạn chờ của giao dịch ghi = CF-31 cộng 5 giây (mặc định 65). MOD-02 KHÔNG chạy kiểm hay ghi vướng. | BR-M02-128, BR-M02-158; OQ-M02-037 (mở) |
| R-02-01-20 | `DataScanMaxDays` (CF-32) số nguyên 1 đến 366 ngày (tính cả hai đầu), mặc định 31, trống đọc là 31; ngoài khoảng "Số ngày rà soát tối đa phải từ 1 đến 366". MOD-02 KHÔNG chạy Rà soát dữ liệu. | BR-M02-129; OQ-M02-037 (mở) |
| R-02-01-21 | `CheckInUndoWithinMinutes` (CF-48) số nguyên 1 đến 1440 phút (không nhận 0), mặc định 15, trống đọc là 15; ngoài khoảng hoặc có phần thập phân "Giá trị phải từ 1 đến 1440". MOD-02 KHÔNG ghi `ReservationRoom` và KHÔNG hoàn tác Check-in. | BR-M02-167 |
| R-02-01-22 | `BookingTerms` (CF-49 "Điều khoản chung và chính sách huỷ") tối đa 2000 ký tự tính cả xuống dòng, không bắt buộc, mặc định trống (trống = xác nhận đặt phòng không in phần này); vượt thì "Điều khoản tối đa 2000 ký tự"; ô chỉ có khoảng trắng và xuống dòng thì lưu trống; giữ nguyên xuống dòng trong văn bản; MOD-02 không kiểm nội dung. Đổi giá trị chỉ áp cho thông báo hoặc bản in tạo sau. | BR-M02-168, CR-09 |
| R-02-01-23 | `ReservationRetentionYears` (CF-28) có ở `Hotel`, mặc định 10, trống đọc là 10, công bố qua VW-07 ngay; CHƯA có ô nhập ở giao diện (chờ pháp chế). Lệnh `M02-F01-EDIT` nhận cột này ở API; ngoài 1 đến 50 bị từ chối "Thời hạn lưu đơn phải từ 1 đến 50 năm". | BR-M02-155; OQ-M02-035 (mở) |
| R-02-01-24 | Chưa có tham số "Ngưỡng cảnh báo giá bất thường" ở giai đoạn 1: MOD-04 dùng hằng 50,000,000; thêm tham số là việc chờ người dùng đồng ý và cần một mã CF mới ở hợp đồng. | OQ-M02-054 (mở) |
| R-02-01-25 | Giá trị mới của tham số vận hành chỉ áp cho đơn và thao tác tạo hoặc thêm sau lúc lưu; dữ liệu đã có không bị sửa hay xoá. Giảm `MaxRoomsPerReservation` xuống dưới số phòng-đơn của một đơn đã có thì đơn đó giữ nguyên và chỉ bị chặn thêm phòng-đơn. | BR-M02-093, BR-M02-130, CR-09 |
| R-02-01-26 | Sửa tham số vận hành là một lần sửa khách sạn (`M02-F01-EDIT`): điền `UpdatedDate`, `UpdatedUser`, lõi ghi nhật ký giá trị trước và sau theo A-67: MỘT dòng `adm.Log` cho mỗi trường đổi, `Action` = "trường: cũ → mới"; KHÔNG có mã hành động riêng và KHÔNG bắt buộc lý do. Cả mười ba tham số cùng `ReservationRetentionYears` công bố qua VW-07 cho mọi module. | BR-M02-125, BR-M02-127, BR-M02-130, BR-M02-167, BR-M02-168, BR-M02-004, A-67 [AI đề xuất: nêu cách ghi nhật ký như F-02-10, F-02-11; soát chéo Q-73] |
| R-02-01-27 | Khi thêm, `InitialBusinessDate` (ngày hệ thống bắt đầu) là bắt buộc, điền sẵn ngày đồng hồ hôm nay UTC+7 và sửa được; thiếu thì báo "Ngày hệ thống bắt đầu là bắt buộc" và không tạo. Ô này KHÔNG phải cột của `Hotel`: chuyển cho MOD-11 qua EV-18; khi sửa không có ô này (ngày hệ thống do MOD-11 quản lý). | BR-M02-014 |
| R-02-01-28 | Giới hạn ngày hệ thống bắt đầu, máy chủ kiểm lại cả ba điều kiện: lớn hơn ngày đồng hồ UTC+7 cộng một ngày thì CHẶN ("Ngày hệ thống bắt đầu [N] lớn hơn ngày hiện tại cộng một ngày [C cộng một]."); trước 2000-01-01 thì CHẶN ("Ngày hệ thống bắt đầu [N] trước 2000-01-01.", không hiện cảnh báo lùi); giá trị có phần giờ gọi thẳng API lấy phần ngày theo UTC+7 rồi mới so. | BR-M02-094, XF-01 bước 2, EV-18 |
| R-02-01-29 | Lùi quá 31 ngày so với ngày đồng hồ UTC+7 (và không trước 2000-01-01): hiện cảnh báo nêu số ngày lệch, chỉ tạo khách sạn khi người dùng xác nhận; lùi từ 31 ngày trở xuống thì không cảnh báo. | BR-M02-094 |
| R-02-01-30 | Thêm khách sạn là MỘT giao dịch: ghi `Hotel` (`Status` true), sao chép ba mức thuế phí mặc định, tạo Kho chính, phát EV-18. Bất kỳ phần nào lỗi (kể cả MOD-11 từ chối EV-18) thì không tạo khách sạn, không sao chép mức thuế phí, không tạo kho. | BR-M02-015, BR-M02-169, AC-M02-020 |
| R-02-01-31 | Ba mức thuế phí mặc định sao vào `TaxAndServiceCharge` của khách sạn mới, đang Sử dụng: `Type` Tax `Percentage` 8; Tax 10; ServiceCharge 5. Cùng giao dịch đặt `DefaultServiceCharge` 5 và `DefaultTaxRate` 10, trùng hai mức vừa sao. Mức thực tế do kế toán thuế xác nhận. | BR-M02-016, BR-M02-136; OQ-M02-005 (mở) |
| R-02-01-32 | Kho chính: mỗi khách sạn mới có đúng một kho `Code` `KHO_CHINH` (mã dành riêng), `Name` "Kho chính", `IsActive` true, `HotelId` của khách sạn mới, tạo trong cùng giao dịch; tạo kho lỗi thì không tạo khách sạn. | BR-M02-169 |
| R-02-01-33 | EV-18 mang `HotelId` và ngày hệ thống bắt đầu. MOD-11 nhận ĐỒNG BỘ, tạo đúng một dòng `TimeSystem` trong cùng giao dịch và từ chối (không tạo khách sạn) khi ngày lớn hơn hôm nay cộng một ngày hoặc trước 2000-01-01; phần MOD-14 nhận EV-18 (KHÔNG đồng bộ) để tự nạp mẫu và quy tắc thông báo cho khách sạn mới HOÃN theo A-101 (mẫu, quy tắc nay theo khách sạn, F-14-01, F-14-02). Bảng của cả hai nơi nhận đã có ở `sql-table/` (MOD-11 A-68, MOD-14 A-74; Q-57 đã đóng, A-75). Từ A-107: MOD-02 có thêm một bên nhận EV-18 ĐỒNG BỘ nạp bộ danh mục + cấu hình chuẩn và 17 mẫu + 17 quy tắc thông báo cho khách sạn mới (xem decisions A-107); phần «MOD-14 nhận không đồng bộ» ở trên không còn cần. | BR-M02-015, EV-18, INV-24, GAP-01, A-101 |
| R-02-01-34 | Phát EV-18 không đồng bộ dùng outbox dùng chung ở lõi, KHÔNG tự dựng bảng `EventOutbox` hay worker riêng của PMS: [chờ A-55]. Điểm EV-18 đồng bộ là giao diện do MOD-02 công bố, MOD-11 đăng ký qua DI. | A-55, rules B3 (ngoại lệ A-08) |
| R-02-01-35 | Sau khi thêm thành công: `Status` true; hộp đóng và trang khách sạn chuyển sang hồ sơ của khách sạn vừa tạo; làm tiếp ở thẻ «Thiết lập tiếp theo» (khoá khi khách sạn đó khác khách sạn của vai trò đang dùng). «Lưu và thêm mới» thì hộp giữ nguyên để thêm khách sạn kế tiếp. **ĐỔI 2026-12-27 (dev chốt, Hotel decisions #34):** thay «hộp chuyển sang chế độ sửa, các tab 2 đến 7 hết khoá». | OQ-M02-021 (đã đóng, D89), LF-M02-05 |
| R-02-01-36 | Khách sạn KHÔNG có chức năng Xoá (không nút, không endpoint): chỉ Ngừng sử dụng bằng công tắc Trạng thái; Ngừng sử dụng KHÔNG phát sự kiện nào. Khách sạn tạo nhầm thì sửa `Code`, `Name` hoặc Ngừng sử dụng. | BR-M02-021, GAP-35 |
| R-02-01-37 | Ngừng sử dụng: gọi DC-12, đếm qua danh sách tham chiếu logic (bảng, cột) do nền tảng đăng ký (A-60: không có khoá ngoại vật lý); với khách sạn danh sách là MỌI bảng mang cột `HotelId` ở `sql-table/` (trừ chính `Hotel`): 77 bảng (đếm lại 2026-12-28; danh sách chuẩn ở `HotelReferenceTables.cs`, có test giữ khớp với `sql-table/`) của MOD-02, MOD-03, MOD-04, MOD-06 đến MOD-14 và bảng nền tảng, kể cả `TaxAndServiceCharge` của MOD-02, hồ sơ khách và đối tác của MOD-03, `Reservation`, `Transaction`, `StockMovement`, `Shift`, các bảng `EInvoice*`, `Notification*`, `TimeSystem`; danh sách theo module ở mục Tác động bảng. Hiện cảnh báo nêu số lượng bản ghi tham chiếu theo từng bảng và chỉ lưu khi người dùng xác nhận; từ chối thì không đổi `Status`. MOD-02 chỉ lấy kết quả DC-12, không tự viết câu đếm cho bảng của module khác. Quy tắc cha–con (còn bản ghi con đang Sử dụng thì không ngừng được) KHÔNG áp cho khách sạn. | BR-M02-021, BR-M02-010, BR-M02-012, DC-12, D75, A-60 [AI đề xuất: danh sách đủ theo `sql-table/`, cách viết DC-12 theo C6, C7; soát chéo Q-73] |
| R-02-01-38 | Khách sạn đang bật kết nối kênh bán (`ChannelSyncEnabled` true) KHÔNG Ngừng sử dụng được: báo "Hãy tắt kết nối kênh bán trước khi ngừng sử dụng khách sạn" và không ghi (máy chủ kiểm lại, kể cả gọi thẳng API); phải tắt kết nối bằng `M02-F01-SETTING_EDIT` trước. | BR-M02-021 |
| R-02-01-39 | Khách sạn Ngừng sử dụng bị ẩn khỏi danh sách chọn khách sạn của mọi chức năng riêng theo khách sạn (báo cáo vẫn xem được dữ liệu cũ); trang khách sạn vẫn hiện khách sạn đó; hộp Sửa vẫn mở được và có câu nhắc ở đầu hộp, thẻ «Thiết lập tiếp theo» ẩn. **ĐỔI 2026-12-27 / 28 (dev chốt, Hotel decisions #34, #35):** thay «hộp thoại chỉ dùng được tab 1, các tab 2 đến 7 khoá» và bộ lọc Trạng thái. | BR-M02-021, BR-M02-009, OQ-M02-026 (đã đóng) |
| R-02-01-40 | `ChannelSyncEnabled` ("Kết nối kênh bán") mặc định Tắt, cột trống đọc là Tắt; chỉ `M02-F01-SETTING_EDIT` được ghi `ChannelSyncEnabled` và `ChannelSyncChangedAt`: nút Lưu (`M02-F01-ADD`, `M02-F01-EDIT`) KHÔNG ghi hai cột này kể cả khi lệnh gửi thẳng mang giá trị khác (máy chủ bỏ qua giá trị đó). Công tắc chỉ dùng được khi sửa khách sạn đã có `Id`; khi thêm khoá ở Tắt. **THÊM 2026-12-29 (A-251):** khi phần mềm chưa nối được với kênh bán thì chỉ TẮT được: công tắc khoá chiều bật kèm lý do, máy chủ từ chối bật (không ghi, không nhật ký). | BR-M02-132, A-251 |
| R-02-01-41 | Gạt công tắc mở hộp xác nhận có ô lý do bắt buộc (1 đến 500 ký tự sau khi bỏ khoảng trắng đầu cuối) và nêu hậu quả: bật thì màn hình kết nối kênh bán của khách sạn hiện và kết nối ở trạng thái chưa cấu hình; tắt thì mọi việc đồng bộ dừng, dữ liệu giữ nguyên và kênh giữ số cũ. Lý do trống thì Xác nhận khoá; đóng hộp xác nhận thì công tắc về giá trị cũ và không ghi gì. | BR-M02-132, XF-37 bước 1 và 6; OQ-M02-040 (mở) |
| R-02-01-42 | Xác nhận với giá trị khác giá trị hiện có: MỘT giao dịch ghi `ChannelSyncEnabled`, `ChannelSyncChangedAt` = thời điểm hiện tại giờ Việt Nam (mỗi lần đổi một lần, cả khi bật và khi tắt), `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký nêu giá trị trước, giá trị sau và lý do theo A-67: MỘT dòng `adm.Log` cho mỗi trường đổi (`ChannelSyncEnabled`, `ChannelSyncChangedAt`), `Action` = "trường: cũ → mới"; lý do của SRS đi kèm lần ghi này, chỗ đặt lý do trong dòng nhật ký chốt ở GĐ 6. Xác nhận với giá trị bằng giá trị hiện có thì không ghi gì, không nhật ký, không đổi `ChannelSyncChangedAt`. | BR-M02-133, D32, A-67 [AI đề xuất: nêu cách ghi nhật ký như F-02-10, F-02-11; soát chéo Q-73] |
| R-02-01-43 | Đổi công tắc KHÔNG gọi module nào, KHÔNG sửa, xoá hay phát sự kiện về dữ liệu đã có (phòng, loại phòng, khoá phòng, dữ liệu module khác giữ nguyên) và KHÔNG lưu mã hay thông tin kết nối của nhà cung cấp kênh bán ở bất kỳ bảng nào. Hai cột công bố qua VW-07. | BR-M02-133, CR-09 |
| R-02-01-44 | Bật hoặc tắt kết nối kênh bán là hành động nhạy cảm: mã hành động riêng `M02-F01-SETTING_EDIT` khai `default: deny`, lý do bắt buộc, nhật ký trước và sau; khi core chưa bật phân quyền theo nút thì mọi người dùng thực hiện được (D12). | BR-M02-132, CR-13, INV-31, D50 |
| R-02-01-45 | Hai cột mức mặc định `DefaultServiceCharge` ("Phí dịch vụ mặc định") và `DefaultTaxRate` ("Thuế mặc định") không bắt buộc; danh sách chọn gồm các `Percentage` đang Sử dụng của `TaxAndServiceCharge` cùng khách sạn theo đúng `Type` (ServiceCharge cho phí, Tax cho thuế) và mục "Không chọn"; giá trị ngoài danh sách (hoặc mức Ngừng sử dụng) bị từ chối "Chọn mức đang Sử dụng của khách sạn này". Khi thêm hai ô khoá và hiện 5% và 10%. | BR-M02-136 |
| R-02-01-46 | `DefaultTaxRate` chỉ nhận 0, 5, 8 hoặc 10 ("Thuế suất chỉ nhận 0, 5, 8 hoặc 10"); mức Tax đang Sử dụng có `Percentage` ngoài bốn giá trị này (dữ liệu có trước) không hiện trong danh sách chọn. `DefaultServiceCharge` nhận 0 đến 100. | BR-M02-136, BR-M02-163, BR-M02-151 |
| R-02-01-47 | Hai cột mức mặc định chỉ dùng điền sẵn ô thuế và phí khi thêm dịch vụ doanh thu: KHÔNG áp trực tiếp vào giá phòng hay giao dịch, KHÔNG đổi dịch vụ đã có, KHÔNG hồi tố; công bố qua VW-07 (MOD-06, MOD-08, MOD-16 không đọc). Sửa là một lần sửa khách sạn. | BR-M02-136, DC-04 |
| R-02-01-48 | Phạm vi dữ liệu: bảng `Hotel` KHÔNG có `HotelId`; danh sách khách sạn là dữ liệu chung không yêu cầu chọn khách sạn; khách sạn đã chọn trong hộp thoại không đổi (muốn làm việc với khách sạn khác thì đóng hộp thoại và mở khách sạn khác); tab 2 đến 7 chỉ xử lý khách sạn đang mở, máy chủ đối chiếu `HotelId` và từ chối khách sạn khác. | BR-M02-001, BR-M02-002, A-10 |
| R-02-01-49 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. Dữ liệu nạp bằng script ghi `CreatedUser` = 0 (A-59). Mọi dòng K77 và bên nhận EV-18 tạo cho khách sạn MỚI (Kho chính, mức thuế phí, bộ danh mục + cấu hình + mẫu / quy tắc thông báo chuẩn, A-107) mang người đang đăng nhập và thời điểm tạo khách sạn. | BR-M02-013, A-59; phần Kho chính và mức thuế phí [AI đề xuất] |
| R-02-01-50 | Mỗi thao tác thêm, sửa, Ngừng sử dụng, bật lại và đổi công tắc kết nối kênh bán sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi; thêm khách sạn mang hành động nhật ký `CreateHotel` (K77). Tắt công tắc Trạng thái là sửa, không phải key quy trình. | BR-M02-004, 16_NEW §3 K77 |
| R-02-01-51 | Danh sách phân trang, tìm, lọc Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100; tìm đồng thời trên `Code`, `Name`, `Email`, `Phone`, `TaxCode`; thứ tự mặc định `Code` tăng dần (mặc định của SRS cho các danh sách còn lại, chung cả module, chưa chốt). **ĐỔI 2026-12-27 (dev chốt, Hotel decisions #34):** giao diện là trang hồ sơ, không tìm / lọc / phân trang; nạp mọi khách sạn theo từng lượt 100 dòng, thứ tự `Code` tăng dần. Hợp đồng máy chủ giữ nguyên. | M02-F01-VIEW, DC-14, LF-M02-01; OQ-M02-022 (mở, chung module) |
| R-02-01-52 | Lệnh thêm khách sạn không dùng khoá chống lặp `CommandRequest` / `RequestId` (SRS không đòi, chưa có `HotelId` trước khi tạo): bấm đúp không tạo hai khách sạn vì `Code` và `Name` duy nhất. | A-61; [AI đề xuất] |
| R-02-01-53 | Cảnh báo mềm (mã số thuế, email, điện thoại, ngày lùi quá 31 ngày, ngừng sử dụng khi còn tham chiếu): lệnh mang cờ xác nhận tương ứng (bit, đầu vào của lệnh, không lưu ở `Hotel`, mặc định false); máy chủ từ chối khi cần xác nhận mà cờ chưa true, kể cả gọi thẳng API, và nêu danh sách cảnh báo cần xác nhận. | BR-M02-022, BR-M02-094, BR-M02-021; cờ xác nhận [AI đề xuất] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS khi SRS có nêu.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code`, `Name`, `TaxCode`, giờ nhận, giờ trả hoặc `MinutesBlock` rỗng | REQUIRED | "[Tên trường] không được để trống" dưới ô, không ghi |
| Vượt độ dài, ngoài khoảng, sai số chữ số thập phân | LENGTH · RANGE | "[Tên trường] phải từ [a] đến [b]" hoặc thông điệp riêng ở quy tắc, không ghi |
| Trùng `Code` hoặc `Name` | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng ô, không ghi |
| Mã không có đơn vị tương ứng hoặc đơn vị chưa có mã | DEPARTMENT_NOT_FOUND | "Chưa có đơn vị mang mã này ở SSO — hãy tạo đơn vị rồi chờ đồng bộ" (câu chữ [AI đề xuất]), không ghi |
| Giờ chuẩn sai dạng | TIME_FORMAT | "Giờ phải có dạng HH:mm từ 00:00 đến 23:59" |
| `GateRunTimeoutSeconds` nhỏ hơn `GateCheckTimeoutSeconds` | GATE_TIMEOUT_ORDER | "Thời hạn cả lần chạy phải không nhỏ hơn thời hạn mỗi kiểm tra [CF-12] giây", không ghi |
| Thiếu `InitialBusinessDate` | START_DATE_REQUIRED | "Ngày hệ thống bắt đầu là bắt buộc", không tạo |
| Ngày lớn hơn hôm nay cộng một ngày | START_DATE_TOO_LATE | "Ngày hệ thống bắt đầu [N] lớn hơn ngày hiện tại cộng một ngày [C cộng một].", không tạo |
| Ngày trước 2000-01-01 | START_DATE_TOO_EARLY | "Ngày hệ thống bắt đầu [N] trước 2000-01-01.", không tạo |
| Cảnh báo mềm chưa xác nhận (mã số thuế, email, điện thoại, ngày lùi quá 31 ngày) | WARNING_UNCONFIRMED | Hiện cảnh báo, chỉ ghi khi người dùng xác nhận |
| MOD-11 từ chối EV-18, hoặc bước sao chép thuế phí / tạo Kho chính lỗi | CREATE_ROLLBACK | Không tạo gì, hiện lỗi, giữ hộp thoại |
| Sửa hoặc mở khách sạn không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Ngừng sử dụng khi `ChannelSyncEnabled` true | CHANNEL_SYNC_ON | "Hãy tắt kết nối kênh bán trước khi ngừng sử dụng khách sạn", không ghi |
| Ngừng sử dụng khi còn tham chiếu mà chưa xác nhận | IN_USE_UNCONFIRMED | Hiện cảnh báo nêu số theo từng bảng, chỉ ghi khi xác nhận |
| Mức thuế phí mặc định ngoài danh sách | DEFAULT_RATE_INVALID | "Chọn mức đang Sử dụng của khách sạn này" |
| `DefaultTaxRate` ngoài 0, 5, 8, 10 | TAX_RATE_INVALID | "Thuế suất chỉ nhận 0, 5, 8 hoặc 10" |
| `ReservationRetentionYears` ngoài 1 đến 50 | RANGE | "Thời hạn lưu đơn phải từ 1 đến 50 năm", không ghi |
| `BookingTerms` quá 2000 ký tự | LENGTH | "Điều khoản tối đa 2000 ký tự" |
| Lý do kết nối kênh bán trống hoặc quá 500 ký tự | REASON_REQUIRED | Nút Xác nhận khoá; máy chủ từ chối kể cả gọi thẳng API |
| Xác nhận kết nối kênh bán với giá trị bằng giá trị hiện có | NO_CHANGE | Không ghi gì, không nhật ký, không đổi `ChannelSyncChangedAt` |
| Header đơn vị và `HotelId` lệch nhau | CONTEXT_MISMATCH | Từ chối, không ghi (A-57) |
| Gọi thẳng API xoá khách sạn | NOT_SUPPORTED | Không có endpoint xoá |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy mọi khách sạn (danh sách dùng chung, không lọc theo khách sạn); tab 2 đến 7 chỉ xử lý khách sạn đang mở. Giai đoạn 1 luồng phẳng: mọi người dùng vào được mọi khách sạn (D12); khi sau này bật phân quyền theo khách sạn thì danh sách giới hạn theo tập khách sạn đã gán (A-57 mục 3).
- Quyền theo `Controller/Action` ở SSO (A-09); K77 ứng với `Hotel/Create` ở tệp luồng. Mã truy vết SRS (không dùng làm tên quyền): M02-F01-VIEW, -ADD, -EDIT, -SETTING_EDIT; riêng `M02-F01-SETTING_EDIT` là hành động nhạy cảm khai `default: deny` (CR-13).
- Cột công bố qua VW-07 cho mọi module: `Id`, `Code`, `Name`, `Status`, thông tin liên hệ và pháp lý, giờ chuẩn, `MinutesBlock`, mười ba tham số vận hành, `ReservationRetentionYears`, `ChannelSyncEnabled`, `ChannelSyncChangedAt`, `DefaultTaxRate`, `DefaultServiceCharge` (cột trống đọc theo mặc định, CR-07).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `TaxCode`, `Address`, `Phone`, `Email`, `Status`, `CreatedDate`, `UpdatedDate` (danh sách; KHÔNG đọc `LogoImage`); đủ cột của hộp thoại khi mở một khách sạn (kể cả `LogoImage`); `LogoImage` của khách sạn ĐANG CHỌN cũng được đọc riêng (chỉ một cột) khi dựng đầu trang báo cáo in qua Report Service |
| `Hotel` | INSERT | `Code`, `Name`, `TaxCode`, `Address`, `Phone`, `Email`, `Fax`, `CompanyName`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` (cũ, giao diện không nhập), `LogoImage`, `SettingCheckInTime`, `SettingCheckOutTime`, `MinutesBlock`, mười ba cột tham số vận hành, `ReservationRetentionYears`, `DefaultServiceCharge` (5), `DefaultTaxRate` (10), `Status` (true), `CreatedDate`, `CreatedUser`; không ghi `ChannelSyncEnabled`, `ChannelSyncChangedAt` (để mặc định) |
| `Hotel` | UPDATE | cột thông tin, `LogoImage` (ảnh logo; cột `Logo` cũ giữ nguyên giá trị đã có), giờ chuẩn, `MinutesBlock`, tham số vận hành, `ReservationRetentionYears` (chỉ qua API), `DefaultServiceCharge`, `DefaultTaxRate`, `Status`, `UpdatedDate`, `UpdatedUser`; riêng `ChannelSyncEnabled`, `ChannelSyncChangedAt` chỉ do `M02-F01-SETTING_EDIT` ghi |
| `TaxAndServiceCharge` | INSERT | ba dòng của khách sạn mới: `HotelId`, `Type` + `Percentage` (Tax 8, Tax 10, ServiceCharge 5), `Status` (true), `CreatedDate`, `CreatedUser` |
| `TaxAndServiceCharge` | SELECT | `Id`, `Type`, `Percentage`, `Status` — nguồn của hai ô chọn mức mặc định |
| `Warehouse` | INSERT | một dòng Kho chính: `HotelId`, `Code` (`KHO_CHINH`), `Name` ("Kho chính"), `IsActive` (true), `CreatedDate`, `CreatedUser` |
| MOD-02: `Zone`, `Floor`, `RoomType`, `Room`, `RoomBlock`, `ServiceType`, `Service`, `Product`, `TaxAndServiceCharge`, `HotelServiceBinding`, `Warehouse` | SELECT COUNT (qua DC-12) | `HotelId` — đếm tham chiếu để cảnh báo khi Ngừng sử dụng khách sạn (R-02-01-37) |
| `adm.Department` (lõi, đồng bộ từ SSO) | SELECT | `Id`, `Code`, `Name`, `Status` — chọn và kiểm đơn vị theo mã khi thêm hoặc đổi `Code`; PMS KHÔNG ghi. Bảng lõi, không nằm ở `sql-table/` nên không khai ở `tables:` |
| `TimeSystem` (MOD-11) | INSERT do MOD-11 (F-11-01, K22) | MOD-11 tạo đúng một dòng khi nhận EV-18 đồng bộ, cùng giao dịch (R-02-01-33, F-11-01); bảng đã có ở `sql-table/` từ A-68 nên khai ở `tables:`; chống lặp theo `EventId` chờ `EventInbox` của lõi (A-55) |
| `NotificationTemplate`, `NotificationRule` (MOD-14, theo khách sạn, A-101) | INSERT do bên nhận EV-18 thứ hai (A-107), ĐỒNG BỘ | 17 mẫu rồi 17 quy tắc mặc định của khách sạn mới (F-14-01 R-14-01-22…27, F-14-02 R-14-02-19…25): `HotelId` = khách sạn vừa tạo, quy tắc trỏ `TemplateId` mẫu CÙNG khách sạn theo `Code`, `CreatedUser` = người đang tạo khách sạn (như bản ghi con của K77), `CreatedDate` = giờ của K77; cùng giao dịch K77, từ chối ⇒ rollback toàn bộ (thay cho «HOÃN, SAU commit» của A-101) |
| MOD-01: `GuestClass`, `Unit`, `BookingStatus`, `AdvancedNote`, `ComplaintCategory`, `Payment` (theo khách sạn, A-97) | INSERT do bên nhận EV-18 thứ hai (A-107) | `HotelId`, `Code`, `Name` (+ `Note`, `IsHighlighted` ở hạng khách; `Type` ở ghi chú nâng cao), `Status` (true), `CreatedDate`, `CreatedUser`; số dòng 8 / 19 / 14 / 15 / 12 / 8; dữ liệu ở danh mục `HotelStandardCatalog` (khớp script 2026-11-22 + dòng khởi tạo của SRS MOD-01) |
| MOD-02: `Warehouse`, `TaxAndServiceCharge` (bổ sung), `Zone`, `Floor`, `RoomType`, `ServiceType`, `Service`, `HotelServiceBinding` | INSERT do bên nhận EV-18 thứ hai (A-107) | Kho minibar + Kho buồng phòng và VAT 0 / 5 % (Kho chính, VAT 8 / 10 và phí dịch vụ 5 % do K77 nạp ở dòng riêng phía trên — KHÔNG ghi trùng); khu vực «Khối khách sạn» + 5 tầng; 5 loại phòng; 10 loại dịch vụ + 23 dịch vụ; 6 gán dịch vụ cấu hình (bộ chuẩn A-106). KHÔNG nạp `Room`, bảng giá |
| MOD-03 / MOD-10: `PartnerGroup`, `Partner`, `ShiftDefinition` | INSERT do bên nhận EV-18 thứ hai (A-107) | 4 nhóm đối tác + đối tác mặc định «Khách lẻ» (`IsDefault`; đổi R-03-02-23) và 3 ca làm việc; KHÔNG nạp `ShiftSetting`, `StockSetting`, `FolioSetting`, `StayDeclarationSetting`, `NotificationHotelSetting`, `TicketPriceHourSetting`, `EInvoiceSetting` (đặc tả để trống) |
| MOD-03: `Customer`, `Partner`, `PartnerGroup`, `CustomerChannelConsent` (`HotelId` trỏ `Hotel.Id`) | SELECT COUNT (qua DC-12) | `HotelId` — đã có ở `sql-table/` (A-68); tính vào cảnh báo Ngừng sử dụng, MOD-02 chỉ nhận kết quả của DC-12 |
| MOD-04: `TicketPriceForDay`, `TicketPriceForHour`, `TicketPriceHourSetting`, `TicketPriceEALCheckIn` | SELECT COUNT (qua DC-12) | `HotelId` — như dòng trên |
| MOD-06: `Reservation`, `ReservationRoom`, `ReservationRoomPrice`, `RoomMoveHistory`, `ReservationRoomCustomer` | SELECT COUNT (qua DC-12) | `HotelId` — như dòng trên |
| MOD-07: `StayDeclaration`, `StayDeclarationHistory`, `StayDeclarationExport`, `StayDeclarationSetting` | SELECT COUNT (qua DC-12) | `HotelId` — như dòng trên |
| MOD-08: `Transaction`, `TransactionItem`, `FolioPageInfo`, `FolioSetting`, `PartnerReceipt`, `PartnerReceiptAllocation` | SELECT COUNT (qua DC-12) | `HotelId` — như dòng trên |
| MOD-09: `EInvoice`, `EInvoiceItem`, `EInvoiceItemSource`, `EInvoiceReservation`, `EInvoiceTaxSummary`, `EInvoiceProviderRef`, `EInvoiceProviderConfig`, `EInvoiceProviderConfigValue`, `EInvoiceSetting`, `EInvoiceTaxRateMap`, `EInvoiceProviderLog` | SELECT COUNT (qua DC-12) | `HotelId` — như dòng trên |
| MOD-10: `Shift`, `ShiftOpeningEdit`, `ShiftCloseRequest`, `ShiftSetting`, `ShiftDayCut`, `ShiftCashMovement`, `ShiftDefinition` | SELECT COUNT (qua DC-12) | `HotelId` — như dòng trên |
| MOD-11: `TimeSystem`, `NightAuditLog` | SELECT COUNT (qua DC-12) | `HotelId` — như dòng trên (ngoài thao tác INSERT của `TimeSystem` ở dòng riêng bên dưới) |
| MOD-12: `StockMovement`, `StockCount`, `StockCountLine`, `StockSetting`, `StockTransfer` | SELECT COUNT (qua DC-12) | `HotelId` — như dòng trên |
| MOD-13: `Complaint` | SELECT COUNT (qua DC-12) | `HotelId` — như dòng trên |
| MOD-14: `NotificationTemplate`, `NotificationRule`, `NotificationBatchItem`, `NotificationHotelSetting`, `NotificationLog`, `NotificationScheduleState`, `NotificationAlertSeen` | SELECT COUNT (qua DC-12) | `HotelId` — như dòng trên; mẫu và quy tắc thông báo theo khách sạn nên được đếm như các bảng khác (A-101; bảng `NotificationProviderConfig` đã bỏ) |
| Nền tảng: `CommandRequest`, `BatchOperation` | SELECT COUNT (qua DC-12) | `HotelId` — như dòng trên |
| `EventOutbox` (lõi) | INSERT do lõi | Phát EV-18 không đồng bộ qua outbox của lõi [chờ A-55]; PMS không tự dựng bảng này nên không khai ở `tables:` |
| Nhật ký của lõi (`adm.Log`) | INSERT do lõi | Ghi cùng giao dịch cho mỗi thêm, sửa, Ngừng sử dụng, bật lại, đổi công tắc kết nối kênh bán |

## Giao diện
> **[dev chốt 2026-12-27] Giao diện hiện hành — thay phần M1, M2, M3, Tab 1 và hình phác bên dưới (giữ lại làm lịch sử).** Chi tiết: `_contracts/modules/Hotel/ui-design.md` §11.
> - **M1 là trang hồ sơ.** Thẻ đầu (logo, tên, trạng thái, mã, mã số thuế, `Lịch sử`, `Sửa`), bảy thẻ nhóm có ✎, thẻ «Thiết lập tiếp theo» (Khu vực, Tầng, Loại phòng, Phòng, Loại dịch vụ, Dịch vụ — theo quyền). Từ hai khách sạn có cột chọn bên trái. Tham số khác mặc định in đậm kèm «Mặc định …». Nút trang: `Thêm khách sạn`, `Xuất Excel`.
> - **M2 và M3 là một hộp `dialog-2xl`, tab dọc bên trái, bảy nhóm theo việc:** Thông tin chung · Giờ chuẩn (M2: và ngày hệ thống) · Công ty và báo cáo · Đặt phòng và nhận phòng · Buồng phòng và đền bù · Đóng ngày và hệ thống · Thuế phí và kênh bán. Tab còn ô trống hoặc ô sai có dấu; bấm Lưu thì nhảy tới nhóm lỗi. ✎ ở thẻ nào mở đúng nhóm đó.
> - **Các tab danh mục 2 đến 7 không dựng:** mỗi danh mục là một màn riêng.
> - **Nghiệm thu AC-M02-158, 162, 165** («đặt sau ô …»): ô vẫn đủ, thứ tự nay theo nhóm việc.
> - M4, M5, M6 không đổi.

[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `multi-tab-dialog`, `form-dialog` kiểu «EDIT FULL MODAL», `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `multi-tab-dialog.md`, `form-dialog.md`, `confirm.md`). **SRS có mô tả bố cục bằng chữ** (hộp thoại toàn màn hình bảy tab ở `00_index`; ô tìm nhanh và bộ lọc Trạng thái; vị trí nhóm Tham số vận hành, công tắc Kết nối kênh bán, nhóm Thuế và phí mặc định; thứ tự ô và chú thích dưới ô; các nút ở bảng Hành động) **nhưng không có mockup hay hình vẽ**, nên cách chia nhóm, cỡ, vị trí nút và bố cục lưới là thiết kế mới của AI (D10). Tab 1 có khoảng 32 ô nhập khi thêm (≥ 25) nên theo luật «≥ 25 ô nhập → fullscreen, không footer» của `fe-ui-catalog.yaml` và `form-dialog.md` (Chuẩn EDIT FULL MODAL).

**Màn và luồng.**
- M1 Danh sách khách sạn (`list`) → bấm **Thêm mới** → M2 Hộp thêm khách sạn (`form-dialog` kiểu EDIT FULL MODAL, `dialog-fullscreen`, không footer) → Lưu thành công → M3 Hộp khách sạn bảy tab (`multi-tab-dialog`, `dialog-fullscreen`, không footer), mở ngay trên khách sạn vừa tạo.
- M1 → bấm đúp hoặc nút Sửa trên dòng → M3 ở tab 1.
- M2 hoặc M3 → Lưu có cảnh báo mềm → M4 Hộp cảnh báo trước khi lưu (`confirm`, `dialog-md`).
- M3 tab 1, tắt công tắc Trạng thái rồi Lưu → M5 Cảnh báo Ngừng sử dụng (`confirm`, `dialog-md`, nêu số theo từng bảng của DC-12).
- M3 tab 1, gạt công tắc Kết nối kênh bán → M6 Hộp lý do (`confirmWithNote`, `dialog-md`).
- M3 tab 1 có hai nút mở chồng (hộp riêng của hai chức năng khác, không thuộc tệp này): Kiểm tra sẵn sàng và Sao chép danh mục từ khách sạn khác. Các tab 2 đến 7 và khung Gán dịch vụ cấu hình ở tab 1 do chức năng của chúng mô tả; tệp này chỉ sở hữu vỏ hộp và tab 1.
- Nút **Lịch sử** ở đầu M1 (nhật ký chung) và ở đầu M3 (nhật ký của khách sạn đang mở) mở popup lịch sử của lõi. Không có màn xem riêng (hộp sửa đã đủ; D11 — SRS không có chế độ xem tách khỏi sửa).

**M1 — Danh sách khách sạn.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Sử dụng · Ngừng sử dụng* (kèm số đếm). Lưới (8 cột hiện mặc định, `Ngày tạo` và `Ngày sửa` ẩn): STT · Mã · Tên · Mã số thuế · Địa chỉ · Điện thoại · Email · Trạng thái. Hàng tìm ở tiêu đề cột (Mã, Tên, Mã số thuế, Điện thoại, Email — đúng năm cột mà ô tìm nhanh của SRS quét; Địa chỉ không tìm); sắp xếp mặc định theo `Code` tăng dần; phân trang 50 dòng (tối đa 100). Trạng thái hiện bằng pill có viền ("Sử dụng" / "Ngừng sử dụng"). Bấm đúp hoặc nút Sửa mở M3. Không có nút Xoá, không chọn nhiều dòng, không thao tác hàng loạt (Ngừng sử dụng cần xác nhận riêng cho từng khách sạn). Rỗng chưa có dữ liệu: "Chưa có khách sạn" kèm câu "Khách sạn tương ứng một đơn vị ở SSO — tạo đơn vị ở SSO trước" và nút "Thêm khách sạn"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thêm khách sạn (K77).** `dialog-fullscreen`, không footer. Đầu hộp: tiêu đề "Thêm khách sạn", bên phải nút phụ `Đóng` (đóng có hỏi "Bỏ thay đổi chưa lưu?" khi form đã sửa) rồi MỘT nút chính `Thêm khách sạn` (khoá khi form chưa hợp lệ hoặc đang xử lý), biểu tượng hợp lệ. Dải tóm tắt ngay dưới đầu hộp: "Khách sạn mới — Trạng thái: Sử dụng · Kết nối kênh bán: Tắt" và "* Trường bắt buộc". Thân: các nhóm ô của bảng dưới theo bố cục tự động (≥ 1600px các nhóm thành cột cạnh nhau; 600–1599px xếp dọc với thanh neo; < 600px accordion). Mọi giá trị mặc định hiện sẵn như bảng; hai ô thuế phí mặc định khoá hiện 5% và 10%; công tắc Kết nối kênh bán khoá ở Tắt kèm chú thích "Bật được sau khi tạo khách sạn"; công tắc Trạng thái bật và khoá. Hộp này chính là thân tab 1 của M3 dùng ở chế độ thêm.

**M3 — Hộp khách sạn bảy tab (sửa).** `dialog-fullscreen`, không footer. Đầu hộp: tiêu đề "Khách sạn {Tên}" + pill Trạng thái; bên phải `Lịch sử`, `Tải lại`, rồi nút chính `Lưu` — **chỉ hiện khi đang ở tab 1** (các tab khác tự lưu từng dòng, SRS); đóng bằng × có `[canClose]` hỏi "Bỏ thay đổi chưa lưu?" khi form tab 1 đã sửa. Dải tóm tắt dưới đầu hộp: Mã · Trạng thái · Kết nối kênh bán (pill, kèm thời điểm đổi gần nhất nếu có) · Sửa lần cuối. Thanh tab (`<g-tabs variant="pill" lazy preserveContent>`, chọn tab theo id): 1 Thông tin chung · 2 Mã giao dịch - Dịch vụ · 3 Khu vực · 4 Tầng · 5 Loại phòng · 6 Phòng · 7 Mặt hàng. Khi khách sạn Ngừng sử dụng: tab 2 đến 7 `disabled` (không ẩn), tab 1 mở kèm `g-note` "Khách sạn đã ngừng sử dụng — chỉ sửa được thông tin chung; bật lại công tắc Trạng thái để dùng các tab còn lại."

**Tab 1 — Thông tin chung** (thân của M2 và của M3). Thanh công cụ trong tab: trái tiêu đề "Thông tin chung", phải hai nút `size="sm"` `Kiểm tra sẵn sàng` và `Sao chép danh mục từ khách sạn khác` (chỉ hiện khi khách sạn đã có `Id`; cả hai mở hộp chồng của chức năng riêng). Các nhóm theo thứ tự trên xuống:

| Nhóm | Ô (nhãn · cột) | Bắt buộc | Loại ô | Ghi chú dưới ô và giới hạn |
|---|---|---|---|---|
| Thông tin khách sạn | Đơn vị / Mã · `Code` | có | ô chọn có tìm (select-api) theo đơn vị của lõi | Chỉ liệt kê đơn vị có mã khác rỗng, chưa gắn khách sạn, trừ `HO` cấp công ty; chọn xong điền sẵn Tên; ≤ 50 |
| | Tên · `Name` | có | chữ | ≤ 200; điền sẵn từ đơn vị, sửa được |
| | Mã số thuế · `TaxCode` | có | chữ | ≤ 50; cảnh báo mềm 10 hoặc 13 chữ số |
| | Điện thoại · `Phone` · Email · `Email` · Fax · `Fax` | không | chữ | 20 · 100 · 100 |
| | Địa chỉ · `Address` | không | nhiều dòng, cả hàng | ≤ 1000 |
| | Trạng thái · `Status` | có | công tắc | bật sẵn; khoá khi thêm |
| Công ty và báo cáo | Tên công ty · `CompanyName` | không | chữ | ≤ 200 |
| | Tiêu đề báo cáo dòng 1, dòng 2 · `CompanyReportTitle1`, `CompanyReportTitle2` | không | chữ | ≤ 200 mỗi ô; "Tiêu đề dòng 1 / 2 của báo cáo" |
| | Logo · `LogoImage` | không | chọn ảnh PNG hoặc JPG + xem trước (ô chọn ảnh của khung; có thể dán base64) | ảnh nhúng ≤ 100.000 ký tự (≈ 75 KB), chỉ PNG / JPEG (R-02-01-9; OQ-M02-009 đóng 2026-12-21) |
| Giờ chuẩn và ngày hệ thống | Giờ nhận phòng chuẩn · `SettingCheckInTime`; Giờ trả phòng chuẩn · `SettingCheckOutTime` | có | ô giờ `HH:mm`, cùng một hàng | để trống khi thêm; chú thích "Chỉ áp cho đơn tạo sau" |
| | Phút ân hạn · `MinutesBlock` | có | số | 0 đến 60, mặc định 10 |
| | Ngày hệ thống bắt đầu · `InitialBusinessDate` | có (chỉ khi thêm) | ngày | điền sẵn hôm nay; chú thích "Chỉ nhập khi tạo khách sạn; sau đó MOD-11 quản lý"; ẩn khi sửa |
| Tham số vận hành (12 ô, đúng thứ tự SRS; ô `OverbookingLimit` đã ẩn 2026-12-27, A-238) | `MaxRoomsPerReservation` · `BatchChunkSize` · `GateCheckTimeoutSeconds` · `GuestImportFileRetentionHours` · `CleaningBufferMinutes` | không | số | khoảng và mặc định ở R-02-01-14 |
| | `ResetHousekeepingOnDayClose` · `CompensationRequiresComplaint` | không | công tắc | CF-29 có dòng chú thích "Tắt: nhân viên ghi đền bù thẳng ở Folio kèm lý do, khiếu nại chỉ để ghi nhớ. Bật: chỉ ghi đền bù qua khiếu nại." |
| | `ReopenDayWithinHours` · `GateRunTimeoutSeconds` · `DataScanMaxDays` · `CheckInUndoWithinMinutes` | không | số | chú thích đúng chữ của SRS (BR-M02-126, 128, 129, 167); CF-31 có hai dòng chú thích |
| | `BookingTerms` | không | nhiều dòng, cả hàng | ≤ 2000, đếm ký tự |
| Kết nối kênh bán | Kết nối kênh bán · `ChannelSyncEnabled` | — | công tắc ngoài form (không nằm trong lệnh Lưu) | ngay dưới nhóm Tham số vận hành; kèm pill thời điểm đổi gần nhất; khoá khi thêm |
| Thuế và phí dịch vụ mặc định | Phí dịch vụ mặc định · `DefaultServiceCharge`; Thuế mặc định · `DefaultTaxRate` | không | ô chọn (mức đang Sử dụng đúng `Type`, có "Không chọn") | khoá và hiện 5% và 10% khi thêm; ngay trên khung Gán dịch vụ cấu hình |
| Gán dịch vụ cấu hình | khung của chức năng gán dịch vụ cấu hình | — | — | chỉ ở M3 (khi đã có `Id`); không thuộc tệp này |

Nhóm lớn nhất ở bố cục wide là Tham số vận hành (12 ô); cân cột chênh ≤ 1 hàng (E2): Thông tin khách sạn + Công ty và báo cáo ở cột trái, Giờ chuẩn + Kết nối kênh bán + Thuế và phí ở cột giữa, Tham số vận hành ở cột phải [chưa kiểm: chuẩn E2 viết cho hộp form, chưa có mẫu áp trong thân một tab của `multi-tab-dialog`].

**M4 — Cảnh báo trước khi lưu** (`confirm`, `dialog-md`, nút `Vẫn lưu` / `Quay lại sửa`). Liệt kê mọi cảnh báo mềm của lần lưu, mỗi cảnh báo một dòng: "Mã số thuế không đủ 10 hoặc 13 chữ số, hãy kiểm tra lại", "Email không đúng dạng", "Số điện thoại không đúng dạng", "Ngày hệ thống bắt đầu [N] lùi [x] ngày so với hôm nay" (câu ngày lùi do AI đặt, SRS chỉ đòi "nêu số ngày lệch"); khi đổi `Code` của khách sạn đã có thêm dòng R-02-01-5.

**M5 — Cảnh báo Ngừng sử dụng** (`confirm`, `dialog-md`, tiêu đề "Ngừng sử dụng khách sạn?", nút `Ngừng sử dụng` (cảnh báo) / `Huỷ`). Nêu hậu quả (khách sạn bị ẩn khỏi danh sách chọn khách sạn của các chức năng riêng theo khách sạn; báo cáo vẫn xem được) và bảng "bảng — số bản ghi tham chiếu" lấy từ DC-12. Khi `ChannelSyncEnabled` true không mở M5 mà hiện lỗi "Hãy tắt kết nối kênh bán trước khi ngừng sử dụng khách sạn" ở công tắc Trạng thái và đặt công tắc về Bật.

**M6 — Hộp lý do Kết nối kênh bán** (`confirmWithNote`, `dialog-md`). Phần `facts`: khách sạn, giá trị hiện tại → giá trị mới; câu hậu quả đứng đầu theo hướng bật hoặc tắt (R-02-01-41); ô lý do bắt buộc ≤ 500 ký tự; nút chính `Xác nhận` khoá khi lý do trống hoặc đang xử lý; đóng hộp thì công tắc về giá trị cũ.

**Trạng thái và thông báo.** Nạp M3: `g-skeleton`; lỗi nạp: `g-error-state` + "Thử lại". Lỗi nhập hiện dưới đúng ô, tab 1 có lỗi thì Lưu khoá. Thành công: toast `success` "Đã thêm khách sạn" / "Đã lưu khách sạn" / "Đã bật (tắt) kết nối kênh bán". Không có chế độ chỉ đọc (giai đoạn 1 vai trò quản trị có tất cả quyền; khi sau này có quyền xem riêng thì ẩn nút Lưu).

**Hình phác.**
```
 M1  Khách sạn                                  [Thêm mới] [Lịch sử]
 Tất cả (3) | Sử dụng (2) | Ngừng sử dụng (1)
 STT  Mã  Tên           Mã số thuế  Địa chỉ      Điện thoại  Email     Trạng thái
  1   HD  KS Hải Đăng   0101234567  12 Trần Phú  0912...     hd@...    Sử dụng
  2   BX  KS Biển Xanh  0109876543  ...          ...         ...       Ngừng sử dụng

 M3  Khách sạn KS Hải Đăng [Sử dụng]               [Lịch sử] [Tải lại] [Lưu]  [x]
 Mã: HD | Trạng thái: Sử dụng | Kết nối kênh bán: Tắt | Sửa lần cuối: ...   * bắt buộc
 [Thông tin chung][Mã giao dịch - Dịch vụ][Khu vực][Tầng][Loại phòng][Phòng][Mặt hàng]
 Thông tin chung                        [Kiểm tra sẵn sàng] [Sao chép danh mục từ KS khác]
 +- Thông tin khách sạn -+ +- Giờ chuẩn -------+ +- Tham số vận hành (13) --------+
 | Mã* [HD v] Tên* [...]  | | Nhận* [14:00]     | | Số phòng tối đa/đơn [100]      |
 | MST* [...] ĐT [...]    | | Trả*  [12:00]     | | ... (theo thứ tự SRS)          |
 | Địa chỉ [............] | | Phút ân hạn* [10] | | Điều khoản [................]  |
 +- Công ty và báo cáo ---+ +- Kết nối kênh bán +  +--------------------------------+
 | Tên công ty / Tiêu đề  | | (o) Tắt  (đổi lúc) | 
 | Logo [Chọn ảnh]        | +- Thuế và phí mặc định: Phí DV [5%v] Thuế [10%v]
 +------------------------+ ----- Gán dịch vụ cấu hình (khung của chức năng khác) -----
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-01-1 | **ĐỔI 2026-12-27 (dev chốt, Hotel decisions #34):** lưu xong thì đóng hộp, trang chuyển sang khách sạn vừa tạo. Bản cũ: Khi **Thêm**, mở M2 chỉ có form tab 1 (không có thanh tab); Lưu xong mở ngay M3 của khách sạn vừa tạo, các tab hết khoá — người dùng thấy đúng kết quả "giữ mở, chuyển sang chế độ sửa" của SRS (OQ-M02-021). Lý do: `multi-tab-dialog.md` cấm "mở không gian nhiều tab cho bản ghi chưa lưu" | Làm đúng chữ của SRS: một hộp bảy tab ngay từ lúc thêm, tab 2 đến 7 `disabled` tới khi có `Id`: cần ngoại lệ có tên của luật cấm trên |
| UI-02-01-2 | **ĐỔI 2026-12-27 (dev chốt, Hotel decisions #34):** không còn tìm / lọc vì trang không có lưới. Bản cũ: Tìm ở **tiêu đề cột** (Mã, Tên, Mã số thuế, Điện thoại, Email) thay "ô tìm nhanh" của SRS (điểm chung C1); lọc Trạng thái bằng chip | Thêm một ô "Tìm nhanh" chung: trái luật L4 của khung FE, cần ngoại lệ có tên |
| UI-02-01-3 | Không có Xuất / Nhập Excel, không chọn nhiều dòng, không Xoá (điểm chung C3; SRS: không có xuất file hay in; BR-M02-021) | Thêm `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export` |
| UI-02-01-4 | **ĐỔI 2026-12-27 (dev chốt, Hotel decisions #34):** nút ở chân hộp theo chuẩn khung, nhóm nào cũng có. Bản cũ: Nút `Lưu` ở **đầu hộp**, chỉ hiện ở tab 1 (hộp fullscreen không footer; các tab khác tự lưu từng dòng) | Hiện `Lưu` ở mọi tab nhưng chỉ lưu tab 1 (dễ hiểu nhầm); hoặc thanh Lưu cuối tab 1 (trái luật không footer) |
| UI-02-01-5 | **ĐỔI 2026-12-27 (dev chốt, Hotel decisions #34):** bảy nhóm theo việc, tham số vận hành chia vào ba nhóm (phương án khác ở cột bên). Bản cũ: Tab 1 chia sáu nhóm (Thông tin khách sạn · Công ty và báo cáo · Giờ chuẩn · Tham số vận hành · Kết nối kênh bán · Thuế và phí mặc định), mười ba tham số giữ **đúng thứ tự SRS** trong MỘT nhóm có chú thích (nghiệm thu AC-M02-158, 162, 165 nói thứ tự "đặt sau ô …") | Chia mười ba tham số thành ba tiểu nhóm theo nghĩa (đặt phòng · đóng ngày · khác): dễ đọc hơn nhưng đổi thứ tự SRS, phải sửa nghiệm thu |
| UI-02-01-6 | Ô **Mã là ô chọn đơn vị** của lõi (có tìm), điền sẵn Tên — làm đúng A-57 "K77 chọn và kiểm đơn vị theo mã" | Ô gõ tay, máy chủ kiểm mã có đơn vị tương ứng (ít công FE, nhưng gõ sai mới biết); hoặc ô chọn nhưng không điền sẵn Tên |
| UI-02-01-7 | Khi sửa khách sạn đã có, `Code` vẫn sửa được (SRS) nhưng hiện cảnh báo ở M4 vì đổi mã là nối sang đơn vị khác (R-02-01-5) | Khoá `Code` sau khi tạo (an toàn hơn cho vai trò gắn theo mã; trái SRS "sửa `Code`, `Name` khi tạo nhầm", khách sạn tạo nhầm mã phải ngừng sử dụng rồi tạo khách sạn khác) |
| UI-02-01-8 | `Logo` (cột `LogoImage`): ô chọn ảnh có sẵn của khung (`g-image-picker`, [dev duyệt 2026-12-21]) — chọn tệp hoặc dán base64, xem trước, nút bỏ ảnh; gợi ý «PNG hoặc JPG, tối đa khoảng 75 KB»; ảnh lưu thẳng trong dữ liệu khách sạn (R-02-01-9, OQ-M02-009 đóng) | Tải tệp qua File API rồi lưu đường dẫn (khung chưa có tải ảnh đơn); ô chữ nhập đường dẫn (người dùng phải có sẵn URL) — ĐÃ BỎ |
| UI-02-01-9 | Mọi cảnh báo mềm của một lần Lưu gộp trong MỘT hộp M4 `Vẫn lưu` / `Quay lại sửa` | Từng cảnh báo một hộp riêng đúng từng câu của SRS (nhiều lần bấm hơn) |
| UI-02-01-10 | Hộp lý do M6 dùng `confirmWithNote` của khung: nhãn ô là "Ghi chú (bắt buộc)" và nút phụ "Hủy" viết cứng (khác chữ "Lý do" và "Đóng" của SRS); trần 500 ký tự khớp OQ-M02-040 | Hộp tự dựng (`fe-patterns` §B18) đúng nhãn "Lý do": tốn công hơn |
| UI-02-01-11 | **ĐỔI 2026-12-27 (dev chốt, Hotel decisions #34):** bỏ dải tóm tắt; trang hồ sơ đã nêu các mục này. Bản cũ: Dải tóm tắt một hàng dưới đầu hộp M3 (Mã · Trạng thái · Kết nối kênh bán · Sửa lần cuối) để tab 1 dùng hết bề ngang | Khung 1·2 của hộp bản ghi lớn: cột trái hẹp là thẻ hồ sơ chỉ đọc, cột phải là tab (thu hẹp chỗ cho form 32 ô) |
| UI-02-01-12 | Hai nút `Kiểm tra sẵn sàng`, `Sao chép danh mục từ khách sạn khác` nằm ở thanh công cụ trong tab 1 (`sm`) | Đưa vào menu ⋮ ở đầu hộp (đầu hộp đã có Lịch sử, Tải lại, Lưu) |
| UI-02-01-13 | Tên tab theo SRS ("Mã giao dịch - Dịch vụ" dài hơn mức 1–2 từ của khung) | Đặt tên ngắn "Dịch vụ" (đổi so với `00_index` của SRS) |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67); M1 đến M6 và mười ba điểm UI-02-01-1…13 ở trên.
- **Đồng bộ với `/gen-module 07` (dev chốt 2026-11-22; ghi lại để tài liệu khỏi lệch mã):** (1) UI-02-01-3 ĐỔI: danh sách CÓ **Xuất Excel** + ô chọn dòng + «Xuất đã chọn»; KHÔNG Nhập Excel, KHÔNG Xoá, KHÔNG bật/tắt hàng loạt (lý do: tạo khách sạn là giao dịch K77 mà nhập Excel không thay được; Ngừng sử dụng cần xác nhận riêng từng khách sạn); (2) nút Lưu theo luồng MẶC ĐỊNH của lõi (không khoá khi form chưa hợp lệ, bấm ⇒ nhảy tới ô lỗi đầu tiên) thay cho «Lưu khoá khi chưa hợp lệ»; (3) lượt đầu CHỈ dựng tab 1 của M3 — F-02-14, F-02-15 và tab 2–7 hoãn tới khi các module danh mục có mã (mỗi module sau tự thêm tab của mình); (4) K77 ghi bản ghi con (ba mức thuế phí, Kho chính) cho khách sạn MỚI qua đường ghi hẹp H1b (A-86 ◐); (5) bộ đếm DC-12 dùng kết nối riêng, danh sách 70 bảng tạm suy từ DDL (QP-5 chờ dev).
- ~~**A-75**~~ — **đã đóng 2026-11-21 (A-75)**: bảng của MOD-11 (A-68) và MOD-14 (A-74) đã có nên `tables:` khai `TimeSystem`, `NotificationTemplate`, `NotificationRule`; K77 vẫn chờ EV-18 có bên nhận đồng bộ (MOD-11, F-11-01) và bên nhận không đồng bộ (MOD-14); còn chờ `EventOutbox` / `EventInbox` của lõi (A-55).
- **OQ-M02-005** (SRS) — `TaxRate`, `ServiceCharge`, `Percentage` là phần trăm; ba mức mặc định (Tax 8, Tax 10, ServiceCharge 5) do kế toán thuế xác nhận. Đang dùng: bộ ba mức theo dữ liệu khởi tạo của nguồn; thuế suất chỉ 0, 5, 8, 10 (D92).
- ~~**OQ-M02-009**~~ (SRS) — cách tải `Logo` — **đã đóng 2026-12-21 (dev: «oke theo đề xuất, logo lấy từ hồ sơ khách sạn»)**: ảnh PNG / JPEG nhúng trong cột mới `LogoImage` (≤ 100.000 ký tự ≈ 75 KB), chọn bằng ô chọn ảnh của khung; không dùng File API; cột `Logo` đường dẫn giữ làm cột cũ (R-02-01-9).
- **OQ-M02-027** (SRS) — khoảng giá trị của các tham số vận hành (trừ CF-29, CF-31, CF-32, CF-48, CF-49). Đang dùng: các khoảng và mặc định ở R-02-01-14, R-02-01-15, R-02-01-18; trần CF-16 là 9999 và CF-30 là 8760 giờ đã là điều của hợp đồng.
- **OQ-M02-035** (SRS) — khi nào thêm ô nhập `ReservationRetentionYears` (chờ pháp chế, PC-6). Đang dùng: cột có và công bố, không có ô, nhận qua API (R-02-01-23).
- **OQ-M02-037** (SRS) — khoảng của CF-31 và CF-32 và việc CF-31 không nhỏ hơn CF-12. Đang dùng: CF-31 từ 5 đến 295 giây và không nhỏ hơn CF-12; CF-32 từ 1 đến 366.
- **OQ-M02-040** (SRS) — độ dài, nơi nhập lý do và việc công tắc dùng được khi thêm hoặc khi Ngừng sử dụng. Đang dùng: 1 đến 500 ký tự nhập ở hộp xác nhận; khoá khi thêm; dùng được khi Ngừng sử dụng (để tắt).
- **OQ-M02-054** (SRS) — thêm tham số "Ngưỡng cảnh báo giá bất thường" của bảng giá. Đang dùng: không thêm ở giai đoạn 1, MOD-04 giữ hằng 50,000,000.
- Vì còn các câu trên nên `trang_thai: de-xuat`.
- Đã sửa theo soát chéo 2026-11-21 (A-81, mặc định ◐ của AI, dev duyệt gộp): R-02-01-4 (không lọc `AppId`, nguồn A-58 mục 5), R-02-01-26 và R-02-01-42 (một dòng `adm.Log` mỗi trường đổi, A-67), R-02-01-37 (DC-12 đếm qua danh sách tham chiếu logic, mọi bảng mang `HotelId`), `tables:` và "Tác động bảng" khai đủ các bảng đó là `chi-doc` (C6, C7).
- Ghi nhận lệch để dev biết (không có mã câu hỏi): (a) A-58 mục 5 đã được đính chính (2026-11-21): K77 chọn đơn vị theo `Code` khác rỗng và `Status` true, KHÔNG lọc theo `AppId`, vì `adm.Department` ở CSDL PMS (script `2026-11-20_adm-tables-for-app-db.sql`) không có cột `AppId` và SCIM chỉ đồng bộ đơn vị của phần mềm này; R-02-01-4 đã viết theo đó; (b) SRS cho sửa `Code` ("khi tạo nhầm"); khách sạn nối với đơn vị bằng `DepartmentMappingId` (A-83, thay nối bằng mã của A-57) — xử lý theo R-02-01-5 và UI-02-01-7; (c) BR-M02-169 điểm (e) cho phép `CreatedUser` trống ở Kho chính do tập lệnh tạo, còn `Warehouse.CreatedUser` là `NOT NULL` và dữ liệu nạp ghi 0 (A-59); (d) thứ tự sắp xếp mặc định của danh sách (OQ-M02-022, chung cả module) đang dùng `Code` tăng dần; (e) sáu cột tham số `NOT NULL` ở `Hotel.sql` nhưng SRS ghi "không bắt buộc nhập" — đã xử lý ở R-02-01-13.
