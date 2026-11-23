---
id: F-07-02
name: Xuất file khai báo
module: StayDeclaration
module_no: 7
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.6 §3 K45, doc/modules/MOD-07_khai-bao-luu-tru/04_F02_xuat-file-khai-bao.md, doc/modules/MOD-07_khai-bao-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md, doc/modules/MOD-07_khai-bao-luu-tru/06_tich-hop.md, doc/modules/MOD-07_khai-bao-luu-tru/07_nghiem-thu_F02.md, doc/modules/MOD-07_khai-bao-luu-tru/08_diem-mo.md, A-09, A-10, A-34, A-35, A-55, A-59, A-60, A-63, A-67, A-70, Q-05, Q-62, Q-63, BR-M07-001, BR-M07-002, BR-M07-003, BR-M07-004, BR-M07-005, BR-M07-006, BR-M07-007, BR-M07-008, BR-M07-009, BR-M07-024, BR-M07-025, BR-M07-026, BR-M07-027, BR-M07-028, BR-M07-029, BR-M07-030, BR-M07-031, BR-M07-032, BR-M07-033, BR-M07-034, BR-M07-048, BR-M07-051, BR-M07-058, BR-M07-068, BR-M07-087, BR-M07-093, BR-M07-094, BR-M07-099, DC-08, DC-14, GAP-11, GAP-31, CF-04, VW-18, SM-07, XF-15]
tables:
  - sql-table/StayDeclarationExport.sql | doc-ghi
  - sql-table/StayDeclaration.sql | doc-ghi
  - sql-table/StayDeclarationHistory.sql | ghi
  - sql-table/StayDeclarationSetting.sql | chi-doc
  - sql-table/Customer.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EStayDeclarationStatus, EStayDeclarationExportResult, EStayDeclarationErrorCode, EStayDeclarationTrigger, EIdentificationType, EProcessLogAction]
open: [Q-05]
---

# F-07-02 — Xuất file khai báo

## Mục tiêu
Tạo file khai báo lưu trú (XML theo định dạng cổng nhận khai báo; lược đồ của cổng còn chờ) từ các hồ sơ đã đủ dữ liệu để Lễ tân nộp lên cổng. Mỗi lần xuất (tối đa 500 hồ sơ một lô) đặt hồ sơ sang **Đã xuất**, ghi một lô `StayDeclarationExport` và một file tạm tự xoá sau thời hạn cấu hình (mặc định 4 giờ, tối đa 24 giờ). Phần mềm KHÔNG gửi trực tiếp tới cổng: giai đoạn 1 chỉ xuất file, người dùng tự nộp rồi xác nhận ở F-07-03. Xuất lại (lô mới) cũng ở chức năng này.

Chức năng thuộc một key của luồng 6 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.6 và §3), tác nhân Lễ tân (`LE_TAN`, A-34):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K45** | Xuất file khai báo (kể cả xuất lại với lô mới) | `ExportDeclaration` | `KB.SanSang` → `KB.DaXuat` · `KB.DaXuat` → `KB.DaXuat` | `Declaration/Export` |

K45 gom "xuất" và "xuất lại" thành một key (A-35). Xem hồ sơ đủ điều kiện, xem lô đã xuất và tải file là thao tác chỉ xem hoặc tải (`M07-F02-VIEW`, `M07-F02-DOWNLOAD`), không phải key; tải file có hành động riêng và nhật ký mỗi lần. Hồ sơ vào file sang `KB.Loi` ngay trong lệnh xuất (không đọc được số giấy tờ, lỗi dựng file) là hệ quả của K45 nhưng cạnh `KB.DaXuat → KB.Loi` ở tệp luồng chỉ gắn K47 (người báo lỗi, F-07-03): xem Còn mở.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Lễ tân; quyền theo `Controller/Action` ở SSO, giai đoạn 1 luồng phẳng nên vai trò quản trị có mọi quyền (A-09, D12). Khách sạn đang mở (A-10).
- Khách sạn có ít nhất một hồ sơ `KB.SanSang` hoặc `KB.DaXuat` có `MissingCodes` rỗng (do F-07-01 lập và làm mới).
- Đọc được cấu hình của khách sạn (thời gian giữ file `ExportFileRetentionHours`, mã bộ chuyển đổi `FormatCode`); chưa có dòng cấu hình thì dùng mặc định (4 giờ, bộ chuyển đổi mặc định chạy thử).
- Giao diện sinh MỘT `RequestId` cho ý định xuất khi mở hộp xác nhận (DC-08).
- Số giấy tờ và loại giấy tờ của khách đọc được qua khung nhìn số giấy tờ của MOD-03 (VW-18); file tạm lưu ở kho tệp tạm của ứng dụng.
- **Chưa có** `EventInbox` / `EventOutbox` (chờ outbox ở lõi, A-55); chức năng này không phát hay nhận sự kiện.

## Luồng chính
**Xem hồ sơ đủ điều kiện xuất và lô đã xuất** (M07-F02-VIEW; thao tác chỉ xem, không phải key)
1. Người dùng mở màn Xuất file: lưới "Hồ sơ đủ điều kiện xuất" liệt kê hồ sơ `KB.SanSang` hoặc `KB.DaXuat` có `MissingCodes` rỗng; có bộ lọc khoảng ngày đến, loại khách; lưới thứ hai "Lô đã xuất" liệt kê lô của khách sạn, mới nhất trước.
2. Khi mở danh sách lô, lô có `Result` Đang tạo quá 15 phút được chuyển sang Lỗi (xem R-07-02-17).

**Xuất file — key K45 `ExportDeclaration` (`KB.SanSang` → `KB.DaXuat`, `KB.DaXuat` → `KB.DaXuat`)** (M07-F02-EXPORT)
1. Người dùng lọc, chọn hồ sơ (từng dòng, tối đa 500; hoặc Xuất tất cả theo bộ lọc) rồi bấm Xuất file khai báo: hộp xác nhận nêu số hồ sơ đã chọn, số lô sẽ tạo và dòng "File tự xoá sau tối đa [N] giờ"; giao diện sinh MỘT `RequestId` khi mở hộp và giữ khi bấm lại hoặc tải lại.
2. Bấm Xác nhận xuất: máy chủ tra `RequestId` (đã Thành công thì trả kết quả cũ, không tạo lô thứ hai), kiểm quyền và `HotelId`.
3. Máy chủ chốt tập hồ sơ lúc bấm, rồi với phòng-đơn của từng hồ sơ chạy bước làm mới của F-07-01 (mỗi phòng-đơn một lần) để bắt thay đổi chưa kịp xử lý, rồi kiểm lại từng hồ sơ; hồ sơ không còn đủ điều kiện bị loại kèm lý do; không còn hồ sơ nào thì hiện "Không có hồ sơ đủ điều kiện để xuất" và không tạo lô.
4. Cắt tập hồ sơ còn lại thành các lô tối đa 500 (sắp `ArrivedAt` tăng dần rồi mã hồ sơ) và chạy lần lượt từng lô. Mỗi lô, **giao dịch A**: ghi `StayDeclarationExport` với `Result` Đang tạo; đặt hồ sơ sang Đã xuất (Sẵn sàng → Đã xuất; Đã xuất giữ), ghi `ExportedContentVersion` bằng `ContentVersion` và `LastExportId` bằng mã lô; ghi `StayDeclarationHistory` `Trigger` `EXPORT`; commit.
5. Sau giao dịch A, máy chủ đọc số giấy tờ và loại giấy tờ của các khách của lô qua VW-18 kèm `HotelId` (một lệnh theo lô, trừ hồ sơ được miễn số giấy tờ). Khách không đọc được: hồ sơ chuyển Đã xuất → Lỗi `KHONG_DOC_DUOC_GIAY_TO` kèm "Không đọc được số giấy tờ của khách", ghi lịch sử `EXPORT`; hồ sơ khác của lô tiếp tục.
6. Bộ chuyển đổi định dạng dựng nội dung và ghi file tạm; ghi `FileName`, `FileExpiresAt`, `RowCount`, `FailedCount`, `Result` Thành công hoặc Thành công một phần. Lỗi dựng hoặc ghi file (**giao dịch C**): hồ sơ của lô còn ở Đã xuất sang Lỗi `LOI_TAO_FILE`, `Result` Lỗi, không có file.
7. Lõi ghi nhật ký thao tác của lô (hành động `ExportDeclaration`); lô lỗi KHÔNG dừng lô sau.
8. Giao diện hiện kết quả từng lô (mã lô, số hồ sơ vào file, số hồ sơ Lỗi, hạn xoá file, nút Tải file), danh sách hồ sơ bị loại kèm lý do và nút Mở xác nhận đã khai báo (sang F-07-03).

**Tải file** (M07-F02-DOWNLOAD)
1. Người dùng bấm Tải file trên dòng lô: máy chủ kiểm quyền, `Result`, `FileDeletedAt`, `FileExpiresAt` và `HotelId` của lô.
2. Còn hạn: trả file qua đường dẫn có xác thực và ghi một dòng nhật ký. Quá hạn hoặc đã xoá: "File đã hết hạn và đã bị xoá. Hãy xuất lại." và xoá file nếu còn.

**Xoá file hết hạn** (tác vụ nền riêng của MOD-07, hệ thống làm, chạy ít nhất mỗi 5 phút)
1. Tìm lô có `FileExpiresAt` không sau giờ hiện tại và `FileDeletedAt` trống, hoặc lô mà mọi hồ sơ có `LastExportId` là lô đó đã sang Đã khai báo hoặc Lỗi.
2. Xoá file tạm của từng lô, ghi `FileDeletedAt`; lô và hồ sơ giữ nguyên các cột khác.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-07-02-1 | K45 `ExportDeclaration`: `KB.SanSang → KB.DaXuat` và `KB.DaXuat → KB.DaXuat` (xuất lại ghi lô mới, giữ `Status`); tác nhân Lễ tân, quyền `Declaration/Export`; mỗi lô một dòng nhật ký, kể cả khi một lần xác nhận tạo nhiều lô. | 16_NEW_BusinessFlow §3 K45, A-34, A-35, BR-M07-025 |
| R-07-02-2 | Mọi lệnh và truy vấn mang `HotelId`; mỗi lô chỉ chứa hồ sơ của MỘT khách sạn; máy chủ từ chối hồ sơ khác khách sạn trong `SelectedIds` và từ chối tải file của lô khác khách sạn, kể cả gọi thẳng API; `HotelId` của lô không đổi. | BR-M07-001, A-10, INV-05 |
| R-07-02-3 | Hồ sơ vào lô khi cùng khách sạn, `Status` Sẵn sàng (1) hoặc Đã xuất (2), `MissingCodes` rỗng, `IsObsolete` false, `IsPersonalDataCleared` false; hồ sơ có `ErasureRequestedAt` hoặc `CheckinRevertedAt` không vào lô và không hiện ở lưới chọn. | BR-M07-024, BR-M07-099, BR-M07-058 |
| R-07-02-4 | Tối đa 500 hồ sơ mỗi lô; chọn từng dòng vượt 500 thì chặn với "Mỗi lần xuất tối đa 500 hồ sơ"; chọn theo bộ lọc vượt 500 thì chia nhiều lô liên tiếp (R-07-02-19). | BR-M07-024, BR-M07-068 |
| R-07-02-5 | Khi bấm Xác nhận xuất, máy chủ chạy bước làm mới của F-07-01 cho phòng-đơn của từng hồ sơ đã chọn (mỗi phòng-đơn một lần) để bắt họ tên, quốc tịch, loại giấy tờ hoặc ngày sinh vừa đổi mà sự kiện chưa kịp xử lý, rồi kiểm lại từng hồ sơ theo R-07-02-3; hồ sơ không còn đủ điều kiện bị loại khỏi lô kèm lý do; hồ sơ có `Status` đã đổi so với lúc chọn trả `ERR-STATE`; không còn hồ sơ nào thì hiện "Không có hồ sơ đủ điều kiện để xuất" và không tạo lô. | BR-M07-024, BR-M07-006, M5-17 |
| R-07-02-6 | Giao dịch A (tạo lô): ghi `StayDeclarationExport` với `Result` `Creating`; đặt hồ sơ sang Đã xuất (hồ sơ đã Đã xuất giữ `Status`); `ExportedContentVersion` bằng `ContentVersion`; `LastExportId` bằng mã lô; ghi `StayDeclarationHistory` `Trigger` `EXPORT`. Giao dịch A commit TRƯỚC khi đọc bất kỳ số giấy tờ nào. | BR-M07-026, SM-07 |
| R-07-02-7 | Sau giao dịch A, với mỗi hồ sơ có `CustomerId` (trừ hồ sơ được miễn số giấy tờ theo tuổi) máy chủ đọc số giấy tờ nguyên văn và loại giấy tờ của khách qua VW-18 kèm `HotelId` của hồ sơ, MỘT lệnh theo lô cho các khách của lô, không mục đích đọc; MOD-03 không ghi nhật ký riêng cho lệnh. Số vừa đọc chỉ nằm trong bộ nhớ của lệnh và trong file tạm. | BR-M07-027, VW-18, D90, D75 |
| R-07-02-8 | Khách không đọc được số giấy tờ (đã ẩn danh hoá, không còn số, hoặc VW-18 lỗi): hồ sơ chuyển `KB.DaXuat → KB.Loi` với `ErrorCode` `KHONG_DOC_DUOC_GIAY_TO` và `ErrorMessage` "Không đọc được số giấy tờ của khách", ghi lịch sử `EXPORT`; các hồ sơ khác của lô tiếp tục. | BR-M07-027, SM-07 |
| R-07-02-9 | Hồ sơ được miễn số giấy tờ theo tuổi (khách tick Không có giấy tờ và dưới ngưỡng `NoIdAgeThreshold`) không có số để đọc: KHÔNG gọi VW-18, KHÔNG bị lỗi `KHONG_DOC_DUOC_GIAY_TO`; file ghi số giấy tờ trống và loại giấy tờ "Không có giấy tờ". | BR-M07-094, BR-M07-027, BR-M07-028, OQ-M07-007 |
| R-07-02-10 | Bộ chuyển đổi định dạng (`FormatCode`) nhận danh sách dòng khai báo (họ tên, quốc tịch, số giấy tờ, loại giấy tờ, ngày đến, cùng số phòng và ngày đi nếu định dạng đòi) và ghi file tạm của lô; đồng thời khai danh sách cột nội dung của file (quyết định khi nào `ContentVersion` tăng) và bộ mã `MissingCodes`; đổi bộ chuyển đổi chỉ đổi nội dung và đuôi file, không đổi trạng thái hay màn hình. | BR-M07-028, BR-M07-008, BR-M07-093, OQ-M07-001 |
| R-07-02-11 | Bộ chuyển đổi mặc định (chạy thử, lược đồ của cổng chưa có): ghi tệp XML mã hoá UTF-8, đuôi `xml`, phần tử gốc `KhaiBaoLuuTru`, mỗi khách một phần tử `Khach` gồm đúng năm phần tử con theo thứ tự `HoTen`, `QuocTich`, `SoGiayTo`, `LoaiGiayTo`, `NgayDen` (tên phần tử là tên tạm, thay bằng lược đồ của cổng khi có); `NgayDen` dạng yyyy-MM-dd theo ngày đồng hồ UTC+7 của `ArrivedAt`; loại giấy tờ ghi bằng tên loại. Ngày sinh và giới tính chưa có trong file chạy thử. | BR-M07-028, BR-M07-087, OQ-M07-001 |
| R-07-02-12 | Ký tự `&`, `<`, `>` trong nội dung văn bản của file được mã hoá thành `&amp;`, `&lt;`, `&gt;` để tệp luôn đọc được bằng trình đọc XML; họ tên và quốc tịch lấy từ cột của hồ sơ đã được làm mới ngay trước giao dịch A, số giấy tờ và loại lấy từ VW-18 cùng lần đọc ở R-07-02-7. | BR-M07-028, BR-M07-024 |
| R-07-02-13 | Phần mềm KHÔNG gửi dữ liệu trực tiếp tới cổng dịch vụ công trong giai đoạn 1: khai báo là xuất file rồi người dùng tự nộp; thêm gửi trực tiếp sau này là thay bộ chuyển đổi, không đổi `KB.*`, hồ sơ hay màn hình. | BR-M07-008, GAP-11 |
| R-07-02-14 | File tạm nằm trong kho tệp tạm của ứng dụng, KHÔNG nằm trong cơ sở dữ liệu và không nằm trong thư mục truy cập công khai; tên file dạng `KhaiBaoLuuTru_<HotelId>_<yyyyMMdd_HHmmss>.<đuôi do bộ chuyển đổi quy định>` (mặc định `xml`), không chứa dữ liệu cá nhân. | BR-M07-029, BR-M07-004 |
| R-07-02-15 | `FileExpiresAt` bằng thời điểm tạo file cộng `ExportFileRetentionHours` của khách sạn (CF-04, mặc định 4, tối đa 24 giờ); đổi cấu hình chỉ áp cho lô tạo sau, lô đã xuất giữ `FileExpiresAt` đã tính; mỗi lô giữ `FormatCode` đã dùng khi đổi cấu hình. | BR-M07-029, BR-M07-048, BR-M07-093, OQ-M07-002 |
| R-07-02-16 | Tác vụ nền riêng của MOD-07 (không qua EV-17), chạy ít nhất mỗi 5 phút, xoá file khi hết hạn hoặc SỚM HƠN khi mọi hồ sơ có `LastExportId` là lô đó đã sang Đã khai báo hoặc Lỗi (lô không còn hồ sơ Đã xuất), rồi ghi `FileDeletedAt`; yêu cầu tải sau hạn bị từ chối rồi xoá ngay. Việc xoá ngay file của khách vừa ẩn danh hoá do F-07-06 làm (BR-M07-051). | BR-M07-029, BR-M07-051, GAP-31 |
| R-07-02-17 | `Result` của lô: 0 `Creating` (từ giao dịch A đến khi dựng xong); 1 `Succeeded` (mọi hồ sơ vào file); 2 `PartiallySucceeded` (có hồ sơ vào file và có hồ sơ Lỗi); 3 `Failed` (không hồ sơ nào vào file hoặc lỗi dựng file); `RowCount` là số hồ sơ vào file, `FailedCount` là số hồ sơ Lỗi. Lô `Result` 0 quá 15 phút (sự cố giữa giao dịch A và C) chuyển `Result` 3 và hồ sơ Đã xuất có `LastExportId` là lô đó chuyển Lỗi khi người dùng mở danh sách lô. | BR-M07-031, BR-M07-030 |
| R-07-02-18 | Lỗi dựng hoặc ghi file (giao dịch C): mọi hồ sơ của lô còn ở Đã xuất chuyển `KB.Loi` với `ErrorCode` `LOI_TAO_FILE`, lô có `Result` 3 và không có file; màn hình hiện "Xuất file không thành công, các hồ sơ chuyển sang trạng thái Lỗi. Hãy thử lại sau." | BR-M07-030, SM-07 |
| R-07-02-19 | Chọn Chọn tất cả theo bộ lọc mà số hồ sơ đủ điều kiện vượt 500: một lần Xác nhận xuất tạo nhiều lô liên tiếp; máy chủ chốt tập hồ sơ lúc bấm, sắp `ArrivedAt` tăng dần rồi mã hồ sơ, cắt lô 500 (lô cuối là phần còn lại) và chạy lần lượt R-07-02-6…R-07-02-18 cho từng lô (mỗi lô một giao dịch A, một file, một `Result`, một dòng nhật ký); một lô lỗi KHÔNG dừng các lô sau; hộp xác nhận nêu "Sẽ tạo [k] lô". | BR-M07-068, BR-M07-024, DC-13 |
| R-07-02-20 | `RequestId` (DC-08): giao diện sinh MỘT lần cho mỗi ý định xuất (khi mở hộp xác nhận), giữ nguyên khi bấm lại, gửi lại hoặc tải lại, sinh mới sau kết quả Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác; máy chủ lưu (`HotelId`, `RequestId`, kết quả) ở `CommandRequest` và trả kết quả cũ khi gửi lại, không tạo lô thứ hai và không đọc số giấy tờ lần hai. | BR-M07-009, DC-08, INV-19 |
| R-07-02-21 | Lệnh xuất nhiều lô dùng MỘT `RequestId` cho cả lần xác nhận kèm khoá con là số thứ tự lô; gửi lại cùng `RequestId` trả bảng kết quả các lô đã tạo và chỉ tạo các lô chưa có. | BR-M07-068, DC-08 |
| R-07-02-22 | Tải file chỉ khi `Result` là 1 hoặc 2, `FileDeletedAt` trống và giờ hiện tại nhỏ hơn `FileExpiresAt`; đi qua đường dẫn có xác thực, máy chủ kiểm `HotelId` của lô; quá hạn thì từ chối "File đã hết hạn và đã bị xoá. Hãy xuất lại."; lô `Result` 0 hoặc 3 không có nút Tải file. | BR-M07-032, BR-M07-025 |
| R-07-02-23 | Hồ sơ Đã xuất được xuất lại khi file đã hết hạn hoặc cần lô mới: tạo lô mới, `Status` giữ Đã xuất (dòng `KB.DaXuat → KB.DaXuat`), `LastExportId` đổi sang lô mới, `ExportedContentVersion` bằng `ContentVersion` hiện tại; hồ sơ mà dữ liệu khách đổi sau lần xuất đã về Sẵn sàng (F-07-01) và xuất như hồ sơ Sẵn sàng. | BR-M07-033, SM-07 |
| R-07-02-24 | Xuất file KHÔNG đặt hồ sơ sang Đã khai báo; chỉ người dùng xác nhận ở F-07-03 mới đặt `KB.DaKhaiBao`. | BR-M07-034, SM-07 |
| R-07-02-25 | Xuất file là hành động nhạy cảm theo mục 12 hợp đồng: mã truy vết `M07-F02-EXPORT`, KHÔNG yêu cầu lý do; lõi ghi nhật ký người thực hiện, thời điểm, `HotelId`, mã lô và số hồ sơ, MỘT dòng mỗi lô. Tải file có mã `M07-F02-DOWNLOAD`, MỖI lần tải một dòng nhật ký. | BR-M07-025, D32, OQ-M07-035 |
| R-07-02-26 | Nhật ký của lõi ghi cùng giao dịch với dữ liệu nghiệp vụ (A-67): mỗi lô một dòng hành động `ExportDeclaration`, `ObjectType` / `ObjectId` là chức năng / mã lô, `DepartmentId` là khách sạn; mỗi hồ sơ đổi `Status` thì thêm dòng "Trạng thái: Sẵn sàng → Đã xuất" (tới 500 dòng mỗi lô, cân nhắc ghi gộp ở GĐ 6) [AI đề xuất]. | A-67, A-56, BR-M07-002 [AI đề xuất] |
| R-07-02-27 | Nhật ký của lõi, `StayDeclarationHistory.Detail`, `StayDeclarationExport.ErrorMessage` và tên file KHÔNG chứa họ tên hay số giấy tờ (kể cả của hồ sơ bị loại hoặc lỗi); thông điệp lỗi chỉ dùng mã và câu cố định; nhật ký không ghi giá trị cũ hay mới của `FullName`, `IdentificationCard` (Q-62: chỉ "Tên trường: đã đổi" nếu cần ghi thay đổi trường). | BR-M07-004, BR-M07-002, Q-62, Q-05, A-67 |
| R-07-02-28 | Danh sách hồ sơ đủ điều kiện và danh sách lô phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14, mặc định 50, tối đa 100 dòng); lô sắp mới nhất trước; mỗi hồ sơ trong lô nối với lô bằng `LastExportId` và `StayDeclarationHistory.ExportId`, lô không có cột trỏ ngược. | DC-14, StayDeclarationExport.sql |
| R-07-02-29 | Mọi so sánh giờ (giờ tạo lô, `FileExpiresAt`, hạn xoá file, lô quá 15 phút) dùng đồng hồ UTC+7; giao diện nhắc "File tự xoá sau tối đa [N] giờ" với [N] là `ExportFileRetentionHours` hiện hành. | BR-M07-003, BR-M07-029 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chọn từng dòng vượt 500 hồ sơ | SELECT_TOO_MANY | "Mỗi lần xuất tối đa 500 hồ sơ"; nút Xuất khoá, không tạo lô |
| Chưa chọn hồ sơ nào | (nút khoá) | Nút Xuất file khai báo khoá; máy chủ từ chối `SelectedIds` rỗng [AI đề xuất tên mã] |
| Không còn hồ sơ đủ điều kiện sau khi làm mới và kiểm lại | NO_ELIGIBLE | "Không có hồ sơ đủ điều kiện để xuất"; không tạo lô |
| Hồ sơ không còn đủ điều kiện (đổi trạng thái, thiếu dữ liệu, đã dọn, `ErasureRequestedAt`, `CheckinRevertedAt`) | ERR-STATE | Loại khỏi lô và liệt kê kèm lý do; hồ sơ khác tiếp tục |
| Hồ sơ hoặc `SelectedIds` thuộc khách sạn khác | HOTEL_MISMATCH | Từ chối ở máy chủ, không tạo lô [AI đề xuất tên mã] |
| Không đọc được số giấy tờ của khách | KHONG_DOC_DUOC_GIAY_TO | Hồ sơ Đã xuất → Lỗi, "Không đọc được số giấy tờ của khách"; hồ sơ khác của lô tiếp tục; lô `Result` 2 hoặc 3 |
| Lỗi dựng hoặc ghi file | LOI_TAO_FILE | Hồ sơ còn ở Đã xuất → Lỗi; lô `Result` 3, không file; "Xuất file không thành công, các hồ sơ chuyển sang trạng thái Lỗi. Hãy thử lại sau." |
| Lô `Result` 0 quá 15 phút | (tự chuyển) | Khi mở danh sách lô: lô sang `Result` 3, hồ sơ Đã xuất của lô sang Lỗi `LOI_TAO_FILE` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả cũ, không tạo lô, không đọc số giấy tờ lần hai (theo DC-08 trả kết quả cũ, AC-M07-009) |
| Tải file quá hạn hoặc đã xoá | FILE_EXPIRED | "File đã hết hạn và đã bị xoá. Hãy xuất lại."; xoá file nếu còn |
| Tải file của lô `Result` 0 hoặc 3, hoặc của khách sạn khác | FILE_NOT_AVAILABLE | Từ chối; lô lỗi không có nút Tải file [AI đề xuất tên mã] |
| Xuất hồ sơ chưa có dòng cấu hình | (không lỗi) | Dùng mặc định CF-04, bộ chuyển đổi mặc định chạy thử |
| Gọi xoá lô, hồ sơ hoặc lịch sử | NOT_SUPPORTED | Từ chối; không có nút hay API xoá |

## Phạm vi dữ liệu & quyền
- Lễ tân thấy hồ sơ đủ điều kiện và lô của khách sạn đang mở (A-10, D13); không thấy hồ sơ hay lô của khách sạn khác. Giai đoạn 1 luồng phẳng, mọi người dùng vào được mọi khách sạn (D12).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K45 `Declaration/Export`. Xem hồ sơ đủ điều kiện và danh sách lô là thao tác chỉ xem, tệp luồng không khai quyền; tên [AI đề xuất] `Declaration/ExportIndex`. Tải file là hành động riêng có nhật ký mỗi lần, tên [AI đề xuất] `Declaration/Download`. Mã truy vết SRS (không dùng làm tên quyền): `M07-F02-VIEW`, `M07-F02-EXPORT`, `M07-F02-DOWNLOAD`.
- Xuất và tải file là hành động nhạy cảm (mục 12 hợp đồng): luôn có nhật ký, không cần lý do (OQ-M07-035).
- File tạm chứa số giấy tờ đầy đủ chỉ tải được qua đường dẫn có xác thực, trong thời hạn `FileExpiresAt`.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StayDeclarationExport` | INSERT | `HotelId`, `ArrivalDateFrom`, `ArrivalDateTo`, `RowCount`, `FailedCount`, `FormatCode`, `Result`, `CreatedDate`, `CreatedUser` — một dòng mỗi lô ở giao dịch A (`Result` `Creating`) |
| `StayDeclarationExport` | UPDATE | `FileName`, `FileExpiresAt`, `RowCount`, `FailedCount`, `Result`, `ErrorMessage` (không chứa dữ liệu cá nhân) — sau khi dựng file hoặc lỗi dựng; `FileDeletedAt` — tác vụ xoá file; không DELETE (cột kiểm toán `UpdatedDate`, `UpdatedUser` không có ở bảng này) |
| `StayDeclarationExport` | SELECT | Mọi cột của lô (lọc `HotelId`) — danh sách lô và kiểm tải file |
| `StayDeclaration` | SELECT | Cột hiển thị ở lưới (họ tên, loại giấy tờ, số giấy tờ, `ArrivedAt`, `RoomId`, `Status`, `LastExportId`, `MissingCodes`), điều kiện R-07-02-3 và `NationalityId` để tính loại khách |
| `StayDeclaration` | UPDATE | `Status` (`KB.SanSang` → `KB.DaXuat`; `KB.DaXuat` → `KB.Loi`), `ExportedContentVersion`, `LastExportId`, `ErrorCode`, `ErrorMessage`, `UpdatedDate`, `UpdatedUser`; kèm cột nội dung do bước làm mới trước khi xuất (xem F-07-01) |
| `StayDeclarationHistory` | INSERT | `HotelId`, `StayDeclarationId`, `FromStatus`, `ToStatus`, `Trigger` `EXPORT`, `ExportId`, `Detail` (chỉ mã), `CreatedDate`, `CreatedUser` — mỗi hồ sơ đổi `Status` ở giao dịch A, giao dịch C và khi đọc số giấy tờ lỗi |
| `StayDeclarationSetting` | SELECT | `ExportFileRetentionHours`, `FormatCode`, `NoIdAgeThreshold` — thời hạn file, bộ chuyển đổi, ngưỡng miễn số giấy tờ; chưa có dòng thì dùng mặc định |
| `Customer` | SELECT | `Id`, `HotelId`, `IdentificationCard`, `IdentificationType` (khung nhìn số giấy tờ, một lệnh theo lô, không mục đích đọc) và cột làm mới trước khi xuất (xem F-07-01); không ghi |
| `ReservationRoom` | SELECT | `Id`, `Status`, `RoomId`, `ActualCheckInTime`, `ActualCheckOutTime`, `StatusDateSystem` — bước làm mới trước khi xuất; không ghi |
| `ReservationRoomCustomer` | SELECT | `ReservationRoomId`, `CustomerId`, `CheckOutTime`, `NoIdDocument` — bước làm mới trước khi xuất; không ghi |
| `Room` | SELECT | `Id`, `Code` — số phòng ở lưới |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId` (và khoá con theo số thứ tự lô), `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công hoặc `ERR-STATE` |
| `adm.Log` (lõi) | INSERT do lõi | Một dòng `ExportDeclaration` mỗi lô, một dòng mỗi lần tải file; không ghi họ tên hay số giấy tờ |
| Kho tệp tạm của ứng dụng | Ghi / đọc / xoá file | File khai báo tạm; không nằm trong cơ sở dữ liệu; không phải bảng nên không khai ở `tables:` |

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp, nút và thông báo lấy từ khung FE (`list`, `confirm`, `detail-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `confirm.md`, `detail-dialog.md`); cột, bộ lọc, nút lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F02_xuat-file-khai-bao`); thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Hai thứ khung chưa có tiền lệ sống, ghi "chưa kiểm": chọn "tất cả theo bộ lọc" qua nhiều trang (khung chỉ chọn trong trang hiện tại) và hai lưới trong một màn.

**Màn và luồng.** M1 Xuất file khai báo (`list`) đứng ở hàng tab của module (cùng F-07-01, F-07-03, F-07-04) với ô chuyển hai lưới "Hồ sơ đủ điều kiện xuất" và "Lô đã xuất". Chọn hồ sơ rồi bấm `Xuất file khai báo` (hoặc `Xuất tất cả theo bộ lọc`) → M2 Hộp xác nhận xuất (`confirm` tự dựng, `dialog-md`) → Xác nhận → M3 Kết quả xuất (hộp tự dựng, `dialog-lg`) → `Mở xác nhận đã khai báo` chuyển sang màn F-07-03. Lưới Lô đã xuất có nút `Tải file` trên dòng. **Màn xem (D11):** hồ sơ nhiều trường hơn lưới và mở từ nơi khác (tiêu chí a, f), nhưng đã có hộp chi tiết M2 của F-07-01 nên bấm đúp dòng hồ sơ mở lại hộp đó (UI-07-02-8); lô xuất chỉ có tám trường, lưới đã hiện đủ nên không dựng màn xem lô.

**M1 — Xuất file khai báo.**
- Đầu trang: hàng tab của module; bên phải cùng hàng `Xuất file khai báo (n)` (`pageBtn`, chính; khoá khi chưa chọn hồ sơ, khi chọn quá 500 hoặc đang xử lý, tooltip nêu lý do), `Xuất tất cả theo bộ lọc (N)` (khoá khi N = 0 hoặc đang xử lý) và menu ⋮ (`Cấu hình cột`, trợ giúp).
- Ô chuyển (`g-tabs` kiểu segmented chỉ dựng đầu tab, tiền lệ `features/main/port-statistics`): "Hồ sơ đủ điều kiện xuất (N)" và "Lô đã xuất".
- **Lưới Hồ sơ đủ điều kiện xuất** (hộp chọn + STT + 6 cột): Họ tên (dòng phụ: loại giấy tờ và số giấy tờ nguyên văn) · Loại khách (pill xám) · Ngày giờ đến · Số phòng · Trạng thái (pill: Sẵn sàng `info`, Đã xuất `primary`) · Lần xuất gần nhất (mã lô và thời điểm; trống khi chưa xuất). Hàng tìm ở tiêu đề cột: Họ tên (chữ), Ngày giờ đến (khoảng ngày, mặc định trống), Loại khách (chọn một), Trạng thái (chọn). Hộp chọn ở tiêu đề chọn cả trang hiện tại; bỏ chọn khi đổi trang, lọc hoặc sắp (khung). Phân trang 20, 50 hoặc 100 dòng (mặc định 50), sắp mặc định ngày đến tăng dần.
- **Lưới Lô đã xuất** (STT + 7 cột): Mã lô · Thời điểm · Người xuất · Số hồ sơ vào file · Số hồ sơ lỗi · Kết quả (pill có viền: Đang tạo xám, Thành công xanh lá, Thành công một phần cam, Lỗi đỏ) · File ("Còn đến HH:mm" / "Đã xoá HH:mm" / "—"). Cột tác vụ: `Tải file` (khoá khi `Result` Đang tạo hoặc Lỗi, khi file đã xoá hoặc quá hạn, tooltip nêu lý do). Mới nhất trước, phân trang 50 dòng.
- Trạng thái: rỗng chưa có dữ liệu (lưới hồ sơ): "Chưa có hồ sơ đủ điều kiện xuất. Hồ sơ phải ở Sẵn sàng hoặc Đã xuất và đủ dữ liệu." kèm nút "Mở danh sách khách"; rỗng lưới lô: "Chưa có lô xuất nào"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp xác nhận xuất (`dialog-md`).** Tiêu đề "Xuất file khai báo?". Thứ tự thân hộp theo khung `confirm`: (1) `g-note` hậu quả, tông `info`: "[n] hồ sơ sẽ chuyển sang Đã xuất. File chứa số giấy tờ đầy đủ của khách và tự xoá sau tối đa [N] giờ; nộp file lên cổng rồi xác nhận ở Xác nhận đã khai báo."; khi dùng bộ chuyển đổi mặc định thêm `g-note` tông `warn`: "Định dạng chạy thử, chưa theo lược đồ của cổng." (OQ-M07-001); (2) khung đối tượng `ct-info layout="table" [bordered]="true" labelWidth="96px"`: Số hồ sơ · Sẽ tạo (k lô, "Sẽ tạo [k] lô") · Khoảng ngày đến · Bộ chuyển đổi; (3) không có ô nhập. Nút: `Xác nhận xuất` (chính), `Hủy`; khoá cả hai khi đang xử lý.

**M3 — Kết quả xuất (`dialog-lg`).** Khi đang chạy: vòng quay và "Đang tạo lô [k]/[tổng]", không đóng được. Xong: bảng kết quả từng lô (STT · Mã lô · Hồ sơ vào file · Hồ sơ lỗi · Hạn xoá file · `Tải file`); khối "Hồ sơ bị loại" (Họ tên · Lý do) nếu có; `g-note` `error` khi lô lỗi: "Xuất file không thành công, các hồ sơ chuyển sang trạng thái Lỗi. Hãy thử lại sau."; `g-note` `warn` khi không còn hồ sơ: "Không có hồ sơ đủ điều kiện để xuất". Nút: `Mở xác nhận đã khai báo` (chính, sang F-07-03), `Đóng`.

**Hình phác (M1 / M2).**
```
 [Danh sách khách][Xuất file][Xác nhận & lỗi][Nhắc quá hạn] ...   [Xuất file khai báo (3)] [Xuất tất cả theo bộ lọc (1.200)] [⋮]
 ( Hồ sơ đủ điều kiện xuất (1.200) | Lô đã xuất )
 [x] STT Họ tên           Loại khách  Ngày giờ đến     Phòng Trạng thái Lần xuất gần nhất
 [x]  1  Nguyễn Văn A      Việt Nam    14/11/2026 15:30  301   Sẵn sàng   —
         Căn cước công dân 079123456789
 [ ]  2  John O'Neil       Nước ngoài  14/11/2026 16:05  302   Đã xuất    Lô 12 · 14/11 16:20
 M2 (md)  Xuất file khai báo?
  [i] 3 hồ sơ sẽ chuyển sang Đã xuất. File chứa số giấy tờ đầy đủ, tự xoá sau tối đa 4 giờ.
  [!] Định dạng chạy thử, chưa theo lược đồ của cổng.
  Số hồ sơ 3 | Sẽ tạo 1 lô | Khoảng ngày đến — | Bộ chuyển đổi Mặc định (chạy thử)
                                              [Hủy] [Xác nhận xuất]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, A-81)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-07-02-1 | Hai lưới (hồ sơ đủ điều kiện, lô đã xuất) trong MỘT màn bằng ô chuyển segmented chỉ dựng đầu tab (tiền lệ `port-statistics`; chưa kiểm cho lưới có hộp chọn) | Lô đã xuất là hộp `dialog-2xl` mở từ nút `Lô đã xuất` (thêm một lớp, khó tải file lại sau khi xuất); hai màn riêng ở hàng tab (thêm một tab) |
| UI-07-02-2 | "Chọn tất cả theo bộ lọc" thay bằng nút trang `Xuất tất cả theo bộ lọc (N)` mở cùng hộp xác nhận M2; hộp chọn ở tiêu đề chỉ chọn cả trang (khung chỉ chọn trong trang hiện tại) | Hộp chọn ở tiêu đề kèm `g-note` "Đã chọn 50 hồ sơ. Chọn tất cả [N] hồ sơ theo bộ lọc" đúng chữ SRS (cần mở rộng khung chọn dòng, chưa có tiền lệ, chưa kiểm) |
| UI-07-02-3 | Hộp xác nhận xuất là hộp `confirm` tự dựng (có `g-note` hậu quả, khung đối tượng) vì `confirmAndCall` chỉ nhận một chuỗi và `confirmWithNote` đòi ô ghi chú | Dùng `confirmAndCall` với một câu (bỏ khung đối tượng, mất số lô và cảnh báo định dạng chạy thử) |
| UI-07-02-4 | Hộp kết quả M3 hiện bảng từng lô và hồ sơ bị loại; có nút `Mở xác nhận đã khai báo` (SRS) | Toast `success` cho xuất trọn vẹn và chỉ mở hộp khi có lô lỗi hoặc hồ sơ bị loại (ít thao tác nhưng dễ sót nút tải file) |
| UI-07-02-5 | Lệnh chạy ĐỒNG BỘ (SRS): hộp chờ hiện tiến độ "lô k/tổng", không đóng được; xuất hàng nghìn hồ sơ có thể lâu | Chạy nền và hiện thông báo khi xong (ngoài SRS, cần tác vụ nền và trạng thái lô); giới hạn số lô mỗi lần |
| UI-07-02-6 | Cảnh báo "định dạng chạy thử, chưa theo lược đồ của cổng" hiện ở hộp xác nhận khi `FormatCode` trống (OQ-M07-001) để Lễ tân không nộp nhầm file chạy thử | Chỉ ghi chú ở trợ giúp (dễ nộp file chạy thử lên cổng) |
| UI-07-02-7 | Không có Xuất Excel, Nhập Excel hay nút Lịch sử của danh mục ở màn này (SRS không đòi; chuẩn `list` đòi Xuất Excel nên cần dev duyệt ngoại lệ `listStandard.exclude`); nhật ký xuất xem ở nhật ký lõi và ở danh sách lô | Thêm nút `Lịch sử` ở đầu trang mở nhật ký lõi lọc `ExportDeclaration`; thêm Xuất Excel danh sách lô (ngoài SRS) |
| UI-07-02-8 | Bấm đúp dòng hồ sơ mở lại hộp chi tiết chỉ đọc M2 của F-07-01 (dùng chung, không dựng màn xem riêng) | Không mở được hộp từ màn này (Lễ tân phải sang Danh sách khách để xem chi tiết) |
| UI-07-02-9 | Số giấy tờ nguyên văn hiện ở dòng phụ cột Họ tên (D90, BR-M07-004) để Lễ tân đối chiếu trước khi xuất; không che | Che một phần số ở lưới này (trái D90) hoặc bỏ số khỏi lưới (Lễ tân không đối chiếu được) |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) (đợt 3 MOD-07); hai điểm khung chưa có tiền lệ: UI-07-02-1 (hai lưới một màn) và UI-07-02-2 (chọn theo bộ lọc qua nhiều trang).
- **Tệp luồng thiếu cạnh trạng thái (cần dev quyết, chưa sửa):** K45 chỉ ghi `KB.SanSang → KB.DaXuat · KB.DaXuat → KB.DaXuat`, trong khi SRS cho lệnh xuất tự chuyển hồ sơ `KB.DaXuat → KB.Loi` (`KHONG_DOC_DUOC_GIAY_TO`, `LOI_TAO_FILE`, ghi lịch sử `EXPORT`); cạnh này ở tệp luồng chỉ gắn K47 (Lễ tân báo lỗi). Đang theo SRS (R-07-02-8, R-07-02-18); đề nghị thêm cạnh vào K45 hoặc ghi chú ở §5 (luật E4: sửa tệp luồng trước khi sinh mã).
- **OQ-M07-001** (định dạng file của cổng, chưa có lược đồ hay file mẫu): bộ chuyển đổi mặc định chỉ chạy thử, tên phần tử là tên tạm, ngày sinh, giới tính, thị thực và ngày nhập cảnh chưa có; giới hạn 500 hồ sơ mỗi lô là mặc định; thêm cột vào bộ chuyển đổi kéo theo thêm trường vào `ChangedFields` của EV-29 và bản chụp hồ sơ.
- **OQ-M07-002**: thời gian giữ file (mặc định 4 giờ, tối đa 24 giờ) chờ pháp chế; đang dùng mặc định của CF-04.
- **OQ-M07-007**: hồ sơ được miễn số giấy tờ theo tuổi ghi số giấy tờ trống và loại "Không có giấy tờ" vào file; ngưỡng tuổi và giấy tờ thay thế chờ pháp chế (PC-1, PC-2).
- **OQ-M07-033** (liên quan Q-05, A-81): số giấy tờ nguyên văn nằm trong file tạm trong thời hạn giữ file; nhật ký của lõi và lịch sử không chứa số; pháp chế có yêu cầu thời hạn hay cách xoá khác thì đổi cấu hình.
- **OQ-M07-035**: Xuất và tải file vẫn được coi là hành động nhạy cảm có nhật ký dù lý do cũ (file chứa số đầy đủ) đã bỏ ở D90; mặc định giữ hai mã `M07-F02-EXPORT`, `M07-F02-DOWNLOAD`.
- Cách ghi `RequestId` của lệnh nhiều lô vào `CommandRequest` (khoá con theo số thứ tự lô, độ dài cột `RequestId` 64) là suy luận từ DC-08 và ghi chú của `CommandRequest.sql` [AI đề xuất], chốt ở GĐ 6.
- Chưa có outbox / inbox của lõi (A-55): chức năng này không phát hay nhận sự kiện nên không bị chặn.
- Tên quyền `Declaration/ExportIndex`, `Declaration/Download` và tên mã lỗi là [AI đề xuất], chốt ở GĐ 6.
