---
id: F-07-03
name: Xác nhận đã khai báo, xử lý lỗi và khai báo lại
module: StayDeclaration
module_no: 7
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.6 §3 K46 K47 K48 K49, doc/modules/MOD-07_khai-bao-luu-tru/04_F03_xac-nhan-da-khai-bao-xu-ly-loi-va-khai.md, doc/modules/MOD-07_khai-bao-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md, doc/modules/MOD-07_khai-bao-luu-tru/06_tich-hop.md, doc/modules/MOD-07_khai-bao-luu-tru/07_nghiem-thu_F03.md, doc/modules/MOD-07_khai-bao-luu-tru/08_diem-mo.md, A-09, A-10, A-34, A-35, A-36, A-55, A-59, A-60, A-63, A-67, A-70, Q-05, Q-62, Q-63, BR-M07-001, BR-M07-002, BR-M07-003, BR-M07-004, BR-M07-005, BR-M07-006, BR-M07-007, BR-M07-008, BR-M07-009, BR-M07-017, BR-M07-035, BR-M07-036, BR-M07-037, BR-M07-038, BR-M07-039, BR-M07-040, BR-M07-041, BR-M07-050, BR-M07-058, BR-M07-059, BR-M07-096, BR-M07-099, DC-08, DC-14, GAP-11, SM-07, XF-15, D85, D91]
tables:
  - sql-table/StayDeclaration.sql | doc-ghi
  - sql-table/StayDeclarationHistory.sql | ghi
  - sql-table/StayDeclarationExport.sql | chi-doc
  - sql-table/StayDeclarationSetting.sql | chi-doc
  - sql-table/Customer.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EStayDeclarationStatus, EStayDeclarationErrorCode, EStayDeclarationTrigger, EProcessLogAction]
open: [Q-05]
---

# F-07-03 — Xác nhận đã khai báo, xử lý lỗi và khai báo lại

## Mục tiêu
Cho Lễ tân xác nhận hồ sơ **đã khai báo** sau khi nộp file lên cổng, ghi **lỗi** khi cổng từ chối, **thử lại** hồ sơ Lỗi và **khai báo lại** khi khai báo sai hoặc xác nhận nhầm. Phần mềm không kiểm chứng với cổng: trạng thái Đã khai báo là lời xác nhận của người dùng (GAP-11). Mọi lệnh chạy trên một hoặc nhiều hồ sơ đã chọn, mỗi hồ sơ xử lý độc lập.

Chức năng thuộc bốn key của luồng 6 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.6 và §3), tác nhân Lễ tân (`LE_TAN`, A-34):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K46** | Xác nhận đã khai báo | `ConfirmDeclared` | `KB.DaXuat` → `KB.DaKhaiBao` | `Declaration/Confirm` |
| **K47** | Báo lỗi xuất hoặc gửi | `ReportDeclarationError` | `KB.DaXuat` → `KB.Loi` | `Declaration/ReportError` |
| **K48** | Thử lại sau lỗi | `RetryDeclaration` | `KB.Loi` → `KB.SanSang` | `Declaration/Retry` |
| **K49** | Khai báo lại (lý do bắt buộc) | `RedeclareStay` | `KB.DaKhaiBao` → `KB.SanSang` | `Declaration/Redeclare` |

K49 là hành động nhạy cảm (mục 12 hợp đồng). Phần xem hồ sơ Đã xuất, Lỗi, Đã khai báo là thao tác chỉ xem (`M07-F03-VIEW`), không phải key. Xuất file (K45) là F-07-02; làm mới hồ sơ khi dữ liệu khách đổi (K44) là F-07-01.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Lễ tân; quyền theo `Controller/Action` ở SSO, giai đoạn 1 luồng phẳng nên vai trò quản trị có mọi quyền (A-09, D12). Khách sạn đang mở (A-10).
- Khách sạn có hồ sơ ở `KB.DaXuat` (K46, K47), `KB.Loi` (K48) hoặc `KB.DaKhaiBao` (K49).
- Mỗi lệnh ghi mang `RequestId` do giao diện sinh MỘT lần cho mỗi ý định thao tác (DC-08).
- Đọc được dữ liệu khách, phòng-đơn và danh sách khách trong phòng để chạy bước làm mới của F-07-01 trước khi ghi.
- **Chưa có** `EventInbox` / `EventOutbox` (chờ outbox ở lõi, A-55); chức năng này không phát hay nhận sự kiện.

## Luồng chính
**Xem hồ sơ chờ xử lý** (M07-F03-VIEW; thao tác chỉ xem, không phải key)
1. Người dùng mở màn: bộ lọc Trạng thái mặc định "Chờ xử lý" (Đã xuất và Lỗi), kèm lọc Đã xuất, Lỗi, Đã khai báo, mã lô, khoảng ngày đến; máy chủ trả trang đầu gồm hồ sơ của khách sạn đang mở, KHÔNG gồm hồ sơ có `ErasureRequestedAt`.

**Xác nhận đã khai báo — key K46 `ConfirmDeclared` (`KB.DaXuat` → `KB.DaKhaiBao`)** (M07-F03-CONFIRM)
1. Người dùng chọn hồ sơ Đã xuất, bấm Xác nhận đã khai báo: hộp thoại nêu số hồ sơ và ô Ghi chú (không bắt buộc); giao diện sinh một `RequestId` khi mở hộp.
2. Bấm Xác nhận: máy chủ tra `RequestId` (đã Thành công thì trả kết quả cũ), kiểm quyền; với từng hồ sơ chạy bước làm mới của F-07-01 cho phòng-đơn rồi kiểm `Status` Đã xuất, `MissingCodes` rỗng, `ExportedContentVersion` bằng `ContentVersion`, so sánh-rồi-ghi.
3. Hồ sơ đạt: ghi `Status` Đã khai báo, `DeclaredAt`, `DeclaredBy`, `DeclaredContentVersion`, `Note`, lịch sử `CONFIRM`; lõi ghi nhật ký. Hồ sơ không đạt bị loại kèm lý do hoặc nhận `ERR-STATE`; hồ sơ khác tiếp tục.
4. Giao diện hiện bảng kết quả từng dòng.

**Báo lỗi — key K47 `ReportDeclarationError` (`KB.DaXuat` → `KB.Loi`)** (M07-F03-REPORT_ERROR)
1. Người dùng chọn hồ sơ Đã xuất, bấm Báo lỗi, nhập Lý do cổng từ chối (bắt buộc) rồi bấm Lưu lỗi.
2. Với từng hồ sơ: kiểm `Status` Đã xuất rồi ghi `Status` Lỗi, `ErrorCode` `CONG_TU_CHOI`, `ErrorMessage` là lý do, lịch sử `REPORT_ERROR`; `ERR-STATE` nếu `Status` đã đổi; hồ sơ khác tiếp tục.

**Thử lại — key K48 `RetryDeclaration` (`KB.Loi` → `KB.SanSang`)** (M07-F03-RETRY)
1. Người dùng chọn hồ sơ Lỗi, bấm Thử lại.
2. Với từng hồ sơ: chạy bước làm mới của F-07-01 cho phòng-đơn rồi kiểm `Status` Lỗi và `MissingCodes` rỗng; không đạt thì loại và liệt kê mã thiếu.
3. Đạt: ghi `Status` Sẵn sàng, xoá `ErrorCode` và `ErrorMessage`, ghi lịch sử `RETRY` (mã lỗi giữ ở `Detail`); hồ sơ xuất lại ở F-07-02.

**Khai báo lại — key K49 `RedeclareStay` (`KB.DaKhaiBao` → `KB.SanSang`)** (M07-F03-REDECLARE)
1. Người dùng lọc Trạng thái Đã khai báo, chọn hồ sơ, bấm Khai báo lại, nhập Lý do (bắt buộc), bấm Xác nhận khai báo lại; giao diện sinh `RequestId` khi mở hộp.
2. Máy chủ kiểm quyền `M07-F03-REDECLARE`; với từng hồ sơ chạy bước làm mới của F-07-01 rồi kiểm `Status` Đã khai báo, `IsObsolete` false, `IsPersonalDataCleared` false, `ErasureRequestedAt` trống, `CheckinRevertedAt` trống, so sánh-rồi-ghi.
3. Hồ sơ đạt: ghi `Status` Sẵn sàng, `DeadlineBasisAt` bằng thời điểm khai báo lại, lịch sử `REDECLARE` (`FromStatus` 3, `ToStatus` 1); lõi ghi nhật ký kèm lý do và nhật ký trước, sau; sau đó xuất lại ở F-07-02 và xác nhận lại ở chức năng này. Khai báo lại KHÔNG gọi cổng.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-07-03-1 | K46 `ConfirmDeclared`: `KB.DaXuat → KB.DaKhaiBao`; tác nhân Lễ tân, quyền `Declaration/Confirm`; chỉ từ Đã xuất, không có đường tắt tới Đã khai báo. | 16_NEW_BusinessFlow §3 K46, A-34, BR-M07-040 |
| R-07-03-2 | K47 `ReportDeclarationError`: `KB.DaXuat → KB.Loi`; tác nhân Lễ tân, quyền `Declaration/ReportError`; ghi `ErrorCode` `CONG_TU_CHOI`, `ErrorMessage` là lý do người dùng nhập. | 16_NEW_BusinessFlow §3 K47, A-34, BR-M07-038 |
| R-07-03-3 | K48 `RetryDeclaration`: `KB.Loi → KB.SanSang`; tác nhân Lễ tân, quyền `Declaration/Retry`; chỉ cho hồ sơ Lỗi có `MissingCodes` rỗng. | 16_NEW_BusinessFlow §3 K48, A-34, BR-M07-039 |
| R-07-03-4 | K49 `RedeclareStay`: `KB.DaKhaiBao → KB.SanSang`; tác nhân Lễ tân, quyền `Declaration/Redeclare`; hành động nhạy cảm mã truy vết `M07-F03-REDECLARE` (mục 12 hợp đồng), lý do bắt buộc, nhật ký trước và sau. | 16_NEW_BusinessFlow §3 K49, A-34, BR-M07-059 |
| R-07-03-5 | Mọi lệnh và truy vấn mang `HotelId`; `SelectedIds` phải cùng khách sạn đã chọn; máy chủ từ chối hồ sơ khác khách sạn, kể cả khi gọi thẳng API. | BR-M07-001, A-10, INV-05 |
| R-07-03-6 | Màn xem hồ sơ Đã xuất, Lỗi và Đã khai báo của khách sạn, KHÔNG gồm hồ sơ có `ErasureRequestedAt` (máy chủ loại khỏi danh sách, tìm kiếm và đếm kể cả khi gọi thẳng API); bộ lọc Trạng thái mặc định "Chờ xử lý" (Đã xuất và Lỗi); lọc thêm theo mã lô và khoảng ngày đến; phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14). | BR-M07-099, BR-M07-037, DC-14, OQ-M07-009 |
| R-07-03-7 | Xác nhận chỉ áp cho hồ sơ có `Status` Đã xuất, `MissingCodes` rỗng và `ExportedContentVersion` bằng `ContentVersion`; trước khi ghi chạy bước làm mới của F-07-01 cho phòng-đơn của hồ sơ; hồ sơ sau lần làm mới không còn ở Đã xuất (dữ liệu khách đã đổi nên về Sẵn sàng hoặc Chưa đủ) bị loại với "Dữ liệu của khách đã thay đổi sau lần xuất file, hãy xuất lại". | BR-M07-035, BR-M07-017 |
| R-07-03-8 | Xác nhận thành công ghi `Status` Đã khai báo, `DeclaredAt` là thời điểm xác nhận, `DeclaredBy` là người bấm, `DeclaredContentVersion` bằng `ContentVersion`, `Note` bằng ô Ghi chú (tối đa 500 ký tự, có thể trống), lịch sử `CONFIRM`; `DeclaredContentVersion` là mốc để F-07-01 phát hiện dữ liệu khách đổi sau lần khai báo. | BR-M07-035, BR-M07-017 |
| R-07-03-9 | Xác nhận là lời của người dùng rằng đã nộp file lên cổng; hệ thống KHÔNG kiểm chứng với cổng và không gọi cổng; xác nhận sau hạn khai báo vẫn được chấp nhận và `DeclaredAt` ghi thời điểm thật. | BR-M07-036, GAP-11, BR-M07-008 |
| R-07-03-10 | Không có đường tắt tới Đã khai báo: lệnh xác nhận cho hồ sơ Chưa đủ, Sẵn sàng, Lỗi hoặc Đã khai báo trả `ERR-STATE`; hồ sơ Đã khai báo chỉ rời trạng thái này theo hai đường là dữ liệu khách đổi (K44, F-07-01) hoặc Khai báo lại có lý do (K49); KHÔNG có thao tác tay nào khác. | BR-M07-040, BR-M07-006 |
| R-07-03-11 | Giai đoạn 1 KHÔNG có lối miễn khai báo trong phần mềm: hồ sơ không thể khai báo (cổng từ chối, khách không thuộc diện phải khai) xử lý ngoài phần mềm (D85); hướng dẫn vận hành: xuất file (hồ sơ Lỗi bấm Thử lại trước), xử lý với cơ quan công an, rồi bấm Xác nhận đã khai báo kèm ô Ghi chú nêu lý do thật (không nhập số giấy tờ) để hồ sơ không chặn ẩn danh hoá và gộp khách. | BR-M07-040, D85, D91, OQ-M07-030 (đã đóng) |
| R-07-03-12 | Báo lỗi chỉ cho hồ sơ Đã xuất: `Status` Lỗi, `ErrorCode` `CONG_TU_CHOI`, `ErrorMessage` là lý do bắt buộc 1 đến 500 ký tự, lịch sử `REPORT_ERROR`; hộp thoại nhắc không nhập số giấy tờ vào ô này. | BR-M07-038, SM-07 |
| R-07-03-13 | Thử lại cho hồ sơ Lỗi có `MissingCodes` rỗng: `Status` Sẵn sàng, `ErrorCode` và `ErrorMessage` về trống, lịch sử `RETRY` giữ mã lỗi ở `Detail`; trước khi ghi chạy bước làm mới của F-07-01; hồ sơ sau đó không còn ở Lỗi (dữ liệu thiếu lại nên về Chưa đủ) hoặc có `MissingCodes` không rỗng bị từ chối và hiện danh sách mã thiếu; người dùng sửa dữ liệu khách ở module chủ rồi làm mới ở F-07-01. | BR-M07-039, SM-07 |
| R-07-03-14 | Khai báo lại chỉ áp cho hồ sơ có `Status` Đã khai báo, `IsObsolete` false, `IsPersonalDataCleared` false, `ErasureRequestedAt` trống và `CheckinRevertedAt` trống; trước khi ghi chạy bước làm mới của F-07-01; hồ sơ sau đó không còn ở Đã khai báo (dữ liệu khách đã đổi nên về Chưa đủ hoặc Sẵn sàng) bị loại với "Hồ sơ đã thay đổi trạng thái, hãy tải lại rồi làm lại". | BR-M07-059, BR-M07-017, BR-M07-058, BR-M07-099, OQ-M07-012 |
| R-07-03-15 | Khai báo lại thành công: `Status` Sẵn sàng (so sánh-rồi-ghi), `DeadlineBasisAt` bằng thời điểm khai báo lại (hạn tính theo cùng quy tắc của F-07-04), `DeclaredAt`, `DeclaredBy`, `DeclaredContentVersion` giữ giá trị của lần khai báo trước làm bằng chứng (chỉ có nghĩa khi `Status` là Đã khai báo), lịch sử `REDECLARE` (`FromStatus` 3, `ToStatus` 1, `Detail` trống); sau đó xuất lại ở F-07-02 rồi xác nhận lại. | BR-M07-059, BR-M07-041, OQ-M07-002 |
| R-07-03-16 | Lý do Khai báo lại bắt buộc, 1 đến 500 ký tự, ghi vào nhật ký thao tác của lõi kèm nhật ký trước và sau; lý do KHÔNG được lưu vào `StayDeclaration` hay `StayDeclarationHistory` vì là văn bản tự do có thể chứa dữ liệu cá nhân. | BR-M07-059, BR-M07-002, mục 12 hợp đồng |
| R-07-03-17 | Mọi lệnh đổi trạng thái nêu trạng thái mong đợi và so sánh-rồi-ghi; lệch thì trả `ERR-STATE` với "Dữ liệu đã thay đổi, vui lòng tải lại rồi làm lại" và không đổi gì; hai lệnh hoặc hai lần làm mới trên cùng hồ sơ chạy lần lượt nhờ khoá hàng. | BR-M07-006, CR-11 |
| R-07-03-18 | Khi chọn nhiều hồ sơ, mỗi hồ sơ xử lý độc lập: hồ sơ bị loại hoặc gặp `ERR-STATE` không chặn hồ sơ khác; hệ thống hiện bảng kết quả từng dòng gồm mã hồ sơ, họ tên, kết quả (đã xử lý hoặc bị loại) và lý do loại; hồ sơ bị loại giữ nguyên. | BR-M07-037, QĐ #23 |
| R-07-03-19 | `RequestId` (DC-08): giao diện sinh MỘT lần cho mỗi ý định thao tác (khi mở hộp thoại; với Thử lại là khi bấm nút), giữ khi bấm lại, gửi lại hoặc tải lại, sinh mới sau kết quả Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác; máy chủ lưu (`HotelId`, `RequestId`, kết quả) ở `CommandRequest` và trả kết quả cũ khi gửi lại, không ghi lần hai. | BR-M07-009, DC-08, INV-19 |
| R-07-03-20 | Ô văn bản tự do KHÔNG nhận chuỗi số giấy tờ: `Note` của Xác nhận, `ErrorMessage` của Báo lỗi và lý do Khai báo lại; ô có chuỗi từ 9 chữ số liên tiếp trở lên thì hiện "Không nhập số giấy tờ vào ô này" kèm ô tick "Đây không phải số giấy tờ", chưa tick thì nút Xác nhận, Lưu lỗi hoặc Xác nhận khai báo lại khoá, và máy chủ từ chối lệnh với cùng thông điệp kể cả khi gọi thẳng API không kèm cờ; chuỗi dưới 9 chữ số hoặc bị ngắt bởi ký tự khác (ví dụ "CV-0123/PC06") không bị chặn. | BR-M07-096, D32, D90, BR-M07-004, OQ-M07-034 |
| R-07-03-21 | Mỗi thao tác sinh nhật ký thao tác của lõi kèm người thực hiện và `HotelId`, hành động theo key (`ConfirmDeclared`, `ReportDeclarationError`, `RetryDeclaration`, `RedeclareStay`), ghi cùng giao dịch với dữ liệu nghiệp vụ (A-67): mỗi hồ sơ đổi MỘT dòng, `ObjectType` / `ObjectId` là chức năng / hồ sơ, `DepartmentId` là khách sạn, `Action` ghi "Trạng thái: cũ → mới" (cột không phải cá nhân). | BR-M07-002, A-67, A-56, A-63 |
| R-07-03-22 | Mỗi lần đổi `Status` ghi MỘT dòng `StayDeclarationHistory` với `Trigger` (`CONFIRM`, `REPORT_ERROR`, `RETRY`, `REDECLARE`), người thực hiện và `Detail` chỉ chứa mã; lịch sử và nhật ký KHÔNG chứa họ tên hay số giấy tờ. | BR-M07-002, BR-M07-004 |
| R-07-03-23 | Dữ liệu cá nhân trong nhật ký (Q-62): `Note` và `ErrorMessage` là văn bản tự do bị dọn khi ẩn danh hoá hoặc hết thời hạn lưu (BR-M07-050) nên nhật ký của lõi CHỈ ghi "Ghi chú: đã đổi", "Thông điệp lỗi: đã đổi", KHÔNG ghi nội dung cũ hay mới; không bao giờ ghi `FullName`, `IdentificationCard`. Ngoại lệ có chủ đích theo SRS: lý do Khai báo lại ghi vào nhật ký (R-07-03-16) vì mục 12 hợp đồng đòi, được chặn số giấy tờ ở R-07-03-20. | Q-62, Q-05, A-67, BR-M07-050, BR-M07-059 [AI đề xuất] |
| R-07-03-24 | Số giấy tờ ở lưới hiện nguyên văn như đã lưu ở hồ sơ (bản chụp lúc làm mới, D90) cho người đã vào được màn, KHÔNG che, KHÔNG xuất hiện trong lịch sử, nhật ký, thông điệp lỗi hay tên file. | BR-M07-004, D90, OQ-M07-033 |
| R-07-03-25 | Hồ sơ có `CheckinRevertedAt` (Check-in bị hoàn tác sau khi Đã khai báo) hiện nhãn "Cần huỷ khai báo" ở cột Ghi chú, không quá hạn và KHÔNG Khai báo lại được; xử lý thủ công ngoài hệ thống, MOD-07 không có chức năng huỷ khai báo đã nộp. | BR-M07-058, BR-M07-059, OQ-M07-012 |
| R-07-03-26 | Hồ sơ đã dọn dữ liệu cá nhân (`IsPersonalDataCleared` true) hiện họ tên "ĐÃ ẨN DANH" và số giấy tờ trống, chỉ đọc; Khai báo lại bị loại với lý do; hồ sơ đã dọn không xuất lại được. | BR-M07-018, BR-M07-059 |
| R-07-03-27 | Số hồ sơ mỗi lệnh theo hồ sơ đã chọn trong trang hiện tại (tối đa 100 theo DC-14, khung chọn dòng chỉ chọn trong trang); SRS không nêu trần riêng cho Xác nhận, Báo lỗi, Thử lại, Khai báo lại. | DC-14, list.md [AI đề xuất] |
| R-07-03-28 | Cột Hạn và Thời điểm khai báo hiển thị tính theo quy tắc hạn của F-07-04 (không lặp ở đây); mọi so sánh giờ dùng đồng hồ UTC+7. | BR-M07-041, BR-M07-003 |
| R-07-03-29 | Mã hành động SRS (`M07-F03-VIEW`, `-CONFIRM`, `-REPORT_ERROR`, `-RETRY`, `-REDECLARE`) chỉ là cột truy vết; quyền theo `Controller/Action` ở SSO, luồng phẳng giai đoạn 1 cấp tất cả quyền cho vai trò quản trị. | A-09, D12 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Status` của hồ sơ đã đổi so với lúc chọn (hai Lễ tân cùng xử lý) | ERR-STATE | "Dữ liệu đã thay đổi, vui lòng tải lại rồi làm lại"; không đổi gì; hồ sơ khác tiếp tục; lưu theo `RequestId` |
| Xác nhận hồ sơ Chưa đủ, Sẵn sàng, Lỗi hoặc Đã khai báo | ERR-STATE | Từ chối kể cả gọi thẳng API; không hồ sơ nào thành Đã khai báo |
| Xác nhận hồ sơ mà dữ liệu khách đã đổi sau lần xuất | CONTENT_CHANGED | Loại với "Dữ liệu của khách đã thay đổi sau lần xuất file, hãy xuất lại" [AI đề xuất tên mã] |
| Thử lại hồ sơ có `MissingCodes` không rỗng hoặc không còn ở Lỗi | RETRY_NOT_ALLOWED | Loại kèm danh sách mã thiếu; người dùng sửa dữ liệu khách rồi làm mới ở F-07-01 [AI đề xuất tên mã] |
| Khai báo lại hồ sơ không còn Đã khai báo sau khi làm mới | ERR-STATE | Loại với "Hồ sơ đã thay đổi trạng thái, hãy tải lại rồi làm lại" |
| Khai báo lại hồ sơ có `IsObsolete`, `IsPersonalDataCleared`, `ErasureRequestedAt` hoặc `CheckinRevertedAt` | REDECLARE_NOT_ALLOWED | Loại kèm lý do; hồ sơ giữ nguyên [AI đề xuất tên mã] |
| Lý do báo lỗi hoặc khai báo lại trống hoặc quá 500 ký tự | REQUIRED / LENGTH | Nút Lưu lỗi hoặc Xác nhận khai báo lại khoá; máy chủ từ chối, không ghi |
| `Note` quá 500 ký tự | LENGTH | Giới hạn ở ô; máy chủ từ chối, không ghi |
| Ô văn bản có chuỗi từ 9 chữ số liên tiếp, chưa tick "Đây không phải số giấy tờ" | ID_NUMBER_IN_TEXT | "Không nhập số giấy tờ vào ô này"; nút khoá; máy chủ từ chối cùng thông điệp, kể cả gọi API không kèm cờ [AI đề xuất tên mã] |
| `SelectedIds` chứa hồ sơ khách sạn khác | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả cũ, không ghi lần hai (theo DC-08) |
| Mở hoặc xử lý hồ sơ có `ErasureRequestedAt`, hoặc hồ sơ không còn | NOT_FOUND | "Dữ liệu không tồn tại"; loại khỏi lệnh |
| Gọi xoá hồ sơ, lô hoặc lịch sử; gọi API miễn khai báo | NOT_SUPPORTED | Từ chối; không có nút hay API xoá hoặc miễn khai báo |

## Phạm vi dữ liệu & quyền
- Lễ tân thấy và xử lý hồ sơ của khách sạn đang mở (A-10, D13); không thấy hồ sơ khách sạn khác và hồ sơ có `ErasureRequestedAt`. Giai đoạn 1 luồng phẳng, mọi người dùng vào được mọi khách sạn (D12).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K46 `Declaration/Confirm`, K47 `Declaration/ReportError`, K48 `Declaration/Retry`, K49 `Declaration/Redeclare`; màn xem là thao tác chỉ xem, tệp luồng không khai quyền, tên [AI đề xuất] `Declaration/PendingIndex`. Mã truy vết SRS (không dùng làm tên quyền): `M07-F03-VIEW`, `-CONFIRM`, `-REPORT_ERROR`, `-RETRY`, `-REDECLARE`.
- Khai báo lại là hành động nhạy cảm (mục 12 hợp đồng): lý do bắt buộc, nhật ký trước và sau.
- Số giấy tờ nguyên văn hiện cho người đã vào được màn; không có hành động riêng để xem số (BR-M07-004).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StayDeclaration` | SELECT | Cột hiển thị (họ tên, số giấy tờ, `ArrivedAt`, `RoomId`, `Status`, `LastExportId`, `ErrorCode`, `ErrorMessage`, `DeadlineBasisAt`, `DeclaredAt`, `Note`, `CheckinRevertedAt`, `IsObsolete`, `IsPersonalDataCleared`), lọc `HotelId` và `ErasureRequestedAt` trống; điều kiện từng lệnh |
| `StayDeclaration` | UPDATE | K46: `Status`, `DeclaredAt`, `DeclaredBy`, `DeclaredContentVersion`, `Note`; K47: `Status`, `ErrorCode`, `ErrorMessage`; K48: `Status`, `ErrorCode`, `ErrorMessage` (xoá); K49: `Status`, `DeadlineBasisAt`; cùng `UpdatedDate`, `UpdatedUser`; kèm cột nội dung do bước làm mới trước khi ghi (xem F-07-01); không DELETE |
| `StayDeclarationHistory` | INSERT | `HotelId`, `StayDeclarationId`, `FromStatus`, `ToStatus`, `Trigger` (`CONFIRM`, `REPORT_ERROR`, `RETRY`, `REDECLARE`), `Detail` (mã lỗi khi `RETRY`, trống khi `REDECLARE`), `CreatedDate`, `CreatedUser` — mỗi hồ sơ đổi `Status`; chỉ ghi thêm |
| `StayDeclarationExport` | SELECT | `Id`, `CreatedDate` — lô xuất gần nhất (`LastExportId`) và lọc theo mã lô |
| `StayDeclarationSetting` | SELECT | `DomesticCutoffTime`, `DomesticNextDayDeadlineTime`, `ForeignDeadlineHours` (cột Hạn), `NoIdAgeThreshold` (bước làm mới); chưa có dòng thì dùng mặc định |
| `Customer` | SELECT | Cột của khung nhìn khách dùng cho bước làm mới (xem F-07-01); không ghi |
| `ReservationRoom` | SELECT | `Id`, `Status`, `RoomId`, `ActualCheckInTime`, `ActualCheckOutTime`, `StatusDateSystem` — bước làm mới; không ghi |
| `ReservationRoomCustomer` | SELECT | `ReservationRoomId`, `CustomerId`, `CheckOutTime`, `NoIdDocument` — bước làm mới; không ghi |
| `Room` | SELECT | `Id`, `Code` — số phòng ở lưới |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT do lõi | Một dòng hành động mỗi hồ sơ đổi trạng thái; lý do Khai báo lại kèm nhật ký trước và sau; không ghi họ tên, số giấy tờ hay nội dung `Note`, `ErrorMessage` (R-07-03-23) |

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp, nút và thông báo lấy từ khung FE (`list`, `confirm`, `form-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `confirm.md`, `form-dialog.md`); cột, bộ lọc, nút, ô và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F03_xac-nhan-da-khai-bao-xu-ly-loi-va-khai`). **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Hộp lõi `confirmWithNote` không có ô tick "Đây không phải số giấy tờ" và nút phụ viết cứng "Hủy" nên ba hộp có ô văn bản là hộp tự dựng (chưa kiểm template khung khớp hoàn toàn).

**Màn và luồng.** M1 Xác nhận đã khai báo (`list`, có hộp chọn) đứng ở hàng tab của module (cùng F-07-01, F-07-02, F-07-04). Chọn hồ sơ rồi bấm một mục của menu "Hành động (N)": `Xác nhận đã khai báo` → M2 Hộp xác nhận (`confirm` tự dựng, `dialog-md`); `Báo lỗi` → M3 Hộp báo lỗi (`confirm` tự dựng có ô nhập, `dialog-md`); `Thử lại` → chạy ngay, không hộp; `Khai báo lại` → M4 Hộp khai báo lại (`confirm` tự dựng, `dialog-md`). Mọi lệnh xong → M5 Kết quả từng dòng (hộp tự dựng, `dialog-lg`) khi có hồ sơ bị loại, nếu không thì toast. Nút `Mở xuất file` chuyển sang màn F-07-02. **Màn xem (D11):** hồ sơ nhiều trường hơn lưới và mở từ nơi khác, nhưng đã có hộp chi tiết chỉ đọc M2 của F-07-01 nên bấm đúp dòng mở lại hộp đó (UI-07-03-8), không dựng màn xem riêng.

**M1 — Xác nhận đã khai báo.**
- Đầu trang: hàng tab của module; bên phải `Mở xuất file` (`pageBtn`) và menu ⋮ (`Cấu hình cột`, trợ giúp).
- Hàng chip trạng thái (`g-status-chips`, kèm số đếm qua `Count`): *Chờ xử lý (Đã xuất + Lỗi) · Đã xuất · Lỗi · Đã khai báo*, mặc định "Chờ xử lý" (đặt bằng `initParams` chuỗi phẩy; Xóa bộ lọc KHÔNG khôi phục lọc mặc định này).
- Lưới (hộp chọn + STT + 7 cột): Họ tên (dòng phụ: số giấy tờ nguyên văn; hồ sơ đã dọn "ĐÃ ẨN DANH") · Ngày giờ đến · Số phòng · Trạng thái (pill có viền: Đã xuất `primary`, Lỗi đỏ, Đã khai báo xanh lá; dòng phụ "Khai báo dd/MM HH:mm" khi Đã khai báo; nhãn nhỏ "Cần huỷ khai báo" khi có `CheckinRevertedAt`) · Lô xuất gần nhất (mã lô) · Lỗi (chữ đỏ thường: nhãn của `ErrorCode`, `title` là thông điệp lỗi đầy đủ) · Hạn (ngày giờ). Ẩn mặc định: Thông điệp lỗi, Thời điểm khai báo, Ghi chú. Hàng tìm ở tiêu đề cột: Họ tên (chữ), Ngày giờ đến (khoảng ngày, mặc định trống), Lô xuất gần nhất (nhập mã lô). Sắp mặc định ngày đến tăng dần; phân trang 20, 50 hoặc 100 dòng (mặc định 50).
- Menu "Hành động (N)" (khung chọn dòng, ✕ Bỏ chọn): `Xác nhận đã khai báo (N)` (chính), `Báo lỗi`, `Thử lại`, `Khai báo lại` (cuối, mục nhạy cảm); khoá cả menu khi chưa chọn hồ sơ hoặc đang xử lý. Hồ sơ không hợp lệ với lệnh vẫn chọn được và bị loại khi xử lý, kèm lý do (SRS).
- Trạng thái: rỗng chưa có dữ liệu: "Chưa có hồ sơ chờ xử lý. Hồ sơ vào đây sau khi xuất file." kèm nút "Mở xuất file"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp xác nhận đã khai báo (`dialog-md`).** Tiêu đề "Xác nhận đã khai báo?". Thứ tự thân hộp theo khung `confirm`: (1) `g-note` tông `info`: "[N] hồ sơ sẽ chuyển sang Đã khai báo. Phần mềm không kiểm chứng với cổng: chỉ xác nhận khi đã nộp file lên cổng."; (2) khung đối tượng `ct-info layout="table" [bordered]="true" labelWidth="96px"`: Số hồ sơ; (3) ô `Ghi chú` (không bắt buộc, nhiều dòng, ≤ 500 ký tự, đếm ký tự) với dòng cảnh báo "Không nhập số giấy tờ vào ô này" kèm ô tick "Đây không phải số giấy tờ" khi có chuỗi từ 9 chữ số; (4) footer: `Xác nhận` (chính; khoá khi đang xử lý hoặc ô chưa hợp lệ), `Hủy`.

**M3 — Hộp báo lỗi (`dialog-md`).** Tiêu đề "Báo lỗi khai báo?". `g-note` tông `warn`: "[N] hồ sơ sẽ chuyển sang Lỗi; xử lý xong bấm Thử lại rồi xuất lại."; khung đối tượng (Số hồ sơ); ô `Lý do cổng từ chối*` (nhiều dòng, 1 đến 500 ký tự, đếm ký tự) kèm dòng nhắc "Không nhập số giấy tờ vào ô này" và ô tick như M2; footer `Lưu lỗi` (chính; khoá khi lý do trống, quá 500 ký tự hoặc đang xử lý), `Hủy`.

**M4 — Hộp khai báo lại (`dialog-md`).** Tiêu đề "Khai báo lại?". `g-note` tông `warn`: "Chỉ dùng khi khai báo sai hoặc xác nhận nhầm; không nhập số giấy tờ vào lý do. [N] hồ sơ về Sẵn sàng, phải xuất lại và xác nhận lại; hạn tính lại từ lúc này."; khung đối tượng (Số hồ sơ); ô `Lý do*` (nhiều dòng, 1 đến 500 ký tự) kèm cảnh báo số giấy tờ và ô tick như M2; footer `Xác nhận khai báo lại` (màu `warn`, không phải nút nguy hiểm; khoá khi lý do trống, quá 500 ký tự hoặc đang xử lý), `Hủy`.

**M5 — Kết quả từng dòng (`dialog-lg`).** Tiêu đề theo lệnh ("Kết quả xác nhận", "Kết quả báo lỗi"…); thanh tóm tắt "[x] đã xử lý, [y] bị loại"; bảng (STT · Họ tên · Kết quả (pill: Đã xử lý xanh lá, Bị loại cam) · Lý do loại); nút `Đóng`. Toàn thành công thì chỉ toast `success` "Đã xử lý [N] hồ sơ".

**Hình phác (M1 / M2).**
```
 [Danh sách khách][Xuất file][Xác nhận & lỗi][Nhắc quá hạn] ...                       [Mở xuất file] [⋮]
 (Chờ xử lý 12) Đã xuất 9 | Lỗi 3 | Đã khai báo 40                         [Hành động (2) v] ✕ Bỏ chọn
 [x] STT Họ tên           Ngày giờ đến     Phòng Trạng thái   Lô xuất  Lỗi                Hạn
 [x]  1  Nguyễn Văn A      14/11/2026 15:30  301   Đã xuất     Lô 12    —                  14/11 23:00
         079123456789
 [ ]  2  John O'Neil       14/11/2026 16:05  302   Lỗi         Lô 12    Cổng từ chối       15/11 04:05
 M2 (md)  Xác nhận đã khai báo?
  [i] 2 hồ sơ sẽ chuyển sang Đã khai báo. Phần mềm không kiểm chứng với cổng.
  Số hồ sơ 2
  Ghi chú [                         ]  (0/500)
                                          [Hủy] [Xác nhận]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, A-81)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-07-03-1 | Một màn `list` có hộp chọn với bốn lệnh trong menu "Hành động (N)" (khung chọn dòng chuẩn, mục nhạy cảm Khai báo lại ở cuối); ba hộp có ô nhập là hộp `confirm` tự dựng vì `confirmWithNote` không có ô tick số giấy tờ và nút phụ viết cứng "Hủy" (chưa kiểm template khung) | Bốn nút ở `pageActions` thay menu (dễ bấm nhầm khi chưa chọn); dùng `confirmWithNote` và mất cảnh báo số giấy tờ ở ô lý do |
| UI-07-03-2 | Bộ lọc Trạng thái là hàng chip với "Chờ xử lý" (Đã xuất và Lỗi) mặc định bằng `initParams`; "Xóa bộ lọc" không đưa về mặc định mà về "tất cả trạng thái" (đúng khung, chưa kiểm hiển thị chip ghép hai trạng thái) | Ô lọc chọn nhiều ở cột Trạng thái (trùng chip, trái L1) hoặc hai chip "Đã xuất" và "Lỗi" tách biệt kèm chip "Tất cả chờ" |
| UI-07-03-3 | Thử lại chạy NGAY khi bấm, không hộp xác nhận (thao tác vô hại, hồ sơ chỉ về Sẵn sàng và xuất lại được; khung cấm xác nhận cho thao tác vô hại); `RequestId` sinh khi bấm nút và giữ khi bấm lại | Hộp xác nhận ngắn `dialog-sm` có số hồ sơ (an toàn hơn khi chọn nhầm nhưng thêm một bước) |
| UI-07-03-4 | Xác nhận đã khai báo là hộp `confirm` có `g-note` "Phần mềm không kiểm chứng với cổng" để Lễ tân không xác nhận khi chưa nộp; Ghi chú không bắt buộc | Bắt buộc tick "Tôi đã nộp file lên cổng" trước khi `Xác nhận` (ngoài SRS, tránh xác nhận nhầm) |
| UI-07-03-5 | Kết quả từng dòng: hộp M5 chỉ mở khi có hồ sơ bị loại, toàn thành công thì toast (đúng khung `confirm`); bảng gồm họ tên theo SRS | Luôn mở hộp kết quả (đúng chữ SRS "Hiện bảng kết quả từng dòng", thêm một lần bấm Đóng); dùng `BulkResultDialog` của lõi (thanh phần trăm, gom theo lý do, "Thử lại N lỗi", chưa kiểm có cột Họ tên) |
| UI-07-03-6 | Chín chữ số liên tiếp trong ô văn bản chặn nút tới khi tick "Đây không phải số giấy tờ" (BR-M07-096); cảnh báo hiện dưới ô, ô tick chỉ hiện khi có cảnh báo | Bỏ ô tick và chặn cứng (số điện thoại 10 chữ số không nhập được); bỏ quy tắc (OQ-M07-034, số giấy tờ vào nhật ký lõi) |
| UI-07-03-7 | Số giấy tờ nguyên văn ở dòng phụ cột Họ tên (D90); cột Lỗi là chữ đỏ thường (một cột màu mạnh là Trạng thái) | Cột Số giấy tờ riêng (thêm một cột, 8 cột mặc định); pill đỏ cho mã lỗi (hai cột màu mạnh) |
| UI-07-03-8 | Bấm đúp dòng mở hộp chi tiết chỉ đọc M2 của F-07-01 (dùng chung, không dựng màn xem riêng) | Không mở được hộp từ màn này (Lễ tân sang Danh sách khách để xem lịch sử đổi trạng thái) |
| UI-07-03-9 | Không có Xuất Excel, Nhập Excel hay nút Lịch sử của danh mục ở màn này (SRS không đòi; chuẩn `list` đòi Xuất Excel nên cần dev duyệt ngoại lệ `listStandard.exclude`); lịch sử đổi trạng thái xem ở hộp chi tiết F-07-01 | Thêm `Lịch sử` ở đầu trang mở nhật ký lõi lọc bốn hành động của luồng 6; thêm Xuất Excel (ngoài SRS, lộ số giấy tờ ra tệp) |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) (đợt 3 MOD-07); điểm khung chưa kiểm: UI-07-03-1 (template hộp tự dựng), UI-07-03-2 (chip ghép hai trạng thái bằng `initParams`).
- **OQ-M07-002** (PC-3): hạn của phần khai báo lại (sau khi dữ liệu khách đổi hoặc sau Khai báo lại) tính từ thời điểm đổi hoặc thời điểm khai báo lại theo cùng quy tắc CF-04; chờ pháp chế xác nhận hạn và có phải khai báo lại khi đổi phòng hoặc Check-out sớm.
- **OQ-M07-009** (PC-4 câu (e)): hồ sơ Đã khai báo có `ErasureRequestedAt` giữ nguyên văn nhưng ẩn khỏi màn này (BR-M07-099); chờ pháp chế xác nhận cách ẩn có đủ không.
- **OQ-M07-012** (PC-9): hồ sơ có `CheckinRevertedAt` không Khai báo lại được, xử lý thủ công ngoài hệ thống; chờ pháp chế.
- **OQ-M07-033** (liên quan Q-05, A-81): số giấy tờ nguyên văn hiện ở lưới; nhật ký của lõi không ghi nội dung `Note`, `ErrorMessage` dù SRS chỉ cấm số giấy tờ trong nhật ký (R-07-03-23, [AI đề xuất] theo cách thống nhất ở A-81); lý do Khai báo lại vẫn ghi nguyên văn vào nhật ký lõi theo mục 12 hợp đồng, bị chặn số giấy tờ bằng R-07-03-20; văn bản tự do trong `adm.Log` không xoá được nên còn nguy cơ chứa dữ liệu cá nhân, chờ pháp chế (Q-05).
- **OQ-M07-034**: giữ cảnh báo "Không nhập số giấy tờ vào ô này" ở Ghi chú, thông điệp lỗi và lý do Khai báo lại (vệ sinh nhập liệu, không phải biện pháp bảo mật); mặc định giữ.
- OQ-M07-030 (lối miễn khai báo) ĐÃ ĐÓNG: giai đoạn 1 không có lối miễn trong phần mềm (R-07-03-11); muốn thêm thì thêm hành động nhạy cảm `M07-F03-WAIVE` và đổi SM-07 ở hợp đồng, rồi sửa tệp luồng trước (luật E4).
- **Trần số hồ sơ mỗi lệnh** (R-07-03-27) SRS không nêu; đang theo hồ sơ đã chọn trong trang (tối đa 100) [AI đề xuất]; xử lý hàng nghìn hồ sơ một lần sẽ cần chọn theo bộ lọc (chưa có ở SRS).
- Mỗi hồ sơ đổi trạng thái ghi một dòng nhật ký của lõi (A-67): một lệnh chọn 100 hồ sơ ghi tới 100 dòng; cân nhắc ghi gộp ở GĐ 6 [AI đề xuất].
- Chưa có outbox / inbox của lõi (A-55): chức năng này không phát hay nhận sự kiện nên không bị chặn.
- Tên quyền `Declaration/PendingIndex` và tên mã lỗi là [AI đề xuất], chốt ở GĐ 6.
