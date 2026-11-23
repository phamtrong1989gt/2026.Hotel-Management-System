---
id: F-07-06
name: Dữ liệu cá nhân khi ẩn danh hoá và gộp khách
module: StayDeclaration
module_no: 7
actor: Hệ thống — Hệ thống
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.6 §2.14 §2.15 §3 §4 (K50), doc/modules/MOD-07_khai-bao-luu-tru/04_F06_du-lieu-ca-nhan-khi-an-danh-hoa-va-gop.md, doc/modules/MOD-07_khai-bao-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md, doc/modules/MOD-07_khai-bao-luu-tru/07_nghiem-thu_F06.md, K50, A-09, A-10, A-34, A-35, A-55, A-58, A-59, A-60, A-63, A-67, A-70, Q-05, Q-08, Q-62, Q-63, XF-24, XF-29, XF-15, EV-24, EV-29, EV-30, GATE-11, GATE-06, TX-09, TX-17, TX-20, CF-04, CF-12, CF-25, DC-10, DC-14, CR-12, INV-05, INV-22, INV-37, D75, D90, D91, GAP-23, PC-4, OQ-M07-002, OQ-M07-009, OQ-M07-033, OQ-M07-036, OQ-M07-038]
tables:
  - sql-table/StayDeclaration.sql | doc-ghi
  - sql-table/StayDeclarationHistory.sql | ghi
  - sql-table/StayDeclarationExport.sql | doc-ghi
  - sql-table/StayDeclarationSetting.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [EStayDeclarationStatus, EStayDeclarationTrigger]
open: [Q-05]
---

# F-07-06 — Dữ liệu cá nhân khi ẩn danh hoá và gộp khách

## Mục tiêu
Bảo vệ dữ liệu cá nhân trong hồ sơ khai báo lưu trú khi khách bị ẩn danh hoá hoặc gộp (Nghị định 13/2023): dọn bản sao họ tên, số giấy tờ, ghi chú và thông điệp lỗi trong hồ sơ chưa khai báo khi nhận EV-24; giữ hồ sơ Đã khai báo tới hết thời hạn lưu CF-25 rồi làm trống cột cá nhân; đổi tham chiếu khách của hồ sơ khi nhận EV-30; chặn ẩn danh hoá và gộp khi còn hồ sơ chưa gửi (kiểm của MOD-07 đăng ký vào GATE-11); cho quản trị viên xem việc đã dọn và hồ sơ hết thời hạn lưu.

Chức năng này là chức năng của key K50 ở luồng 6 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.6 và §3), tác nhân Hệ thống (`Hệ thống`, tác vụ nền, A-34):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K50** | Xoá dữ liệu cá nhân của hồ sơ Đã khai báo khi hết thời hạn lưu (tác vụ nền) | — (tệp luồng không đặt hành động; dấu vết là dòng `RETENTION` của `StayDeclarationHistory`) | `KB.DaKhaiBao` → giữ (`Status` vẫn là Đã khai báo; chỉ cột cá nhân bị làm trống) | — (không có quyền; chạy bởi hệ thống) |

K50 là key hệ thống với trạng thái "giữ" (A-35, tình trạng `he-thong`). Phần còn lại của chức năng — xử lý EV-24 và EV-30, kiểm GATE-11, màn xem ba thẻ — **không đổi `Status`** nên không phải key: chúng là phần của MOD-07 trong K71 (F-03-05) và K72 (F-03-07) ở luồng 10. Việc đánh giá lại `Status` sau khi đổi khách (Đã khai báo về Chưa đủ rồi Sẵn sàng) thuộc K44 của F-07-01. ⚠ **Q-05**: ẩn danh hoá mâu thuẫn với nhật ký bất biến của lõi và hồ sơ Đã khai báo còn giữ nguyên văn họ tên, số giấy tờ trong thời hạn lưu; tệp viết đúng SRS, chờ pháp chế (xem Còn mở).

## Tiền điều kiện
- Hồ sơ khai báo đã được lập bởi K43 (F-07-01); khách đã bị ẩn danh hoá (K71, F-03-05) hoặc gộp (K72, F-03-07) ở MOD-03.
- EV-24 và EV-30 do MOD-03 phát qua outbox dùng chung của lõi, MOD-07 nhận qua inbox của lõi [chờ A-55]; GATE-11 do MOD-03 làm chủ gọi kiểm của MOD-07 (F-03-05, F-03-07).
- Khách sạn có ngày hệ thống (MOD-11, VW-01, bảng `TimeSystem`); thiếu hàng cấu hình thì `RecordRetentionYears` lấy mặc định 10 năm (F-07-05).
- Màn xem: người dùng đã đăng nhập qua SSO, vai trò Quản trị viên, đang mở một khách sạn (A-10; quyền theo `Controller/Action`, A-09).

## Luồng chính
**Nhận EV-24 — khách được ẩn danh hoá** (phần MOD-07 của K71; không đổi `Status`)
1. MOD-03 ẩn danh hoá thành công (F-03-05) rồi phát EV-24 vào outbox của lõi; phong bì mang `HotelId` của khách và mã khách.
2. MOD-07 nhận EV-24, kiểm `EventId` đã xử lý chưa (đã xử lý thì bỏ qua). Phong bì thiếu mã khách hoặc thời điểm phát thì không xử lý, ghi một dòng lỗi vào nhật ký vận hành của nền tảng kèm `EventId` và báo đã xử lý xong.
3. Tìm mọi hồ sơ có `CustomerId` bằng mã khách VÀ `HotelId` bằng `HotelId` của phong bì. Không có hồ sơ: kết thúc, không đổi gì.
4. Hồ sơ chưa Đã khai báo (`Status` 0, 1, 2, 4), và hồ sơ Đã khai báo đã đủ thời hạn lưu: làm trống `FullName`, `IdentificationCard`, `Note`, `ErrorMessage` và `IdDocRevision`; đặt `IsPersonalDataCleared` true và `PersonalDataClearedAt`; ghi một dòng lịch sử `EV-24`.
5. Hồ sơ Đã khai báo còn trong thời hạn lưu: giữ nguyên mọi cột nội dung, chỉ đặt `ErasureRequestedAt` (nếu chưa có) và ghi một dòng lịch sử `EV-24`; hồ sơ bị đóng băng và biến mất khỏi F-07-01, F-07-03, F-07-04.
6. Xoá file tạm còn hạn của mọi lô có chứa hồ sơ của khách và ghi `FileDeletedAt`.

**Nhận EV-30 — khách được gộp** (phần MOD-07 của K72; không đổi `Status`)
1. MOD-03 gộp thành công (F-03-07) rồi phát EV-30; phong bì mang `HotelId` của hai khách (cùng khách sạn), mã khách giữ và mã khách bị gộp.
2. MOD-07 nhận EV-30, kiểm `EventId` (đã xử lý thì bỏ qua), tìm mọi hồ sơ có `CustomerId` bằng mã khách bị gộp và `HotelId` bằng `HotelId` của phong bì, chưa đóng băng.
3. Phòng-đơn của hồ sơ CHƯA có hồ sơ của khách giữ (mọi `Status`, kể cả Đã khai báo): đổi `CustomerId` sang khách giữ, giữ nguyên `Status` và mọi cột đã khai, KHÔNG tạo hồ sơ mới cho khách giữ, ghi lịch sử `EV-30`; rồi làm mới phòng-đơn theo F-07-01 (K44) để so nội dung với khách giữ.
4. Phòng-đơn ĐÃ có hồ sơ của khách giữ (trùng khoá duy nhất): không đổi `CustomerId`, đặt `IsObsolete` true, ghi lịch sử `EV-30`; hồ sơ chưa Đã khai báo còn được dọn dữ liệu cá nhân như bước 4 của EV-24; hồ sơ Đã khai báo giữ nguyên văn tới hết thời hạn lưu.

**Kiểm GATE-11 (đăng ký vào cổng của MOD-03)**
1. MOD-03 chạy GATE-11 cho một khách (ẩn danh hoá) hoặc cho từng khách trong hai khách của một lần gộp, gọi kiểm của MOD-07 với mã khách, `HotelId` và `Operation`.
2. MOD-07 đếm hồ sơ của khách trong khách sạn đó có `IsObsolete` false và `Status` Sẵn sàng, Đã xuất hoặc Lỗi. Lớn hơn 0: trả MỘT vướng mức Chặn `KHAI_BAO_CHUA_GUI` kèm danh sách (ngày đến, trạng thái); bằng 0: không trả vướng.
3. Ẩn danh hoá theo lô vì hết thời hạn lưu: thêm kiểm "còn bản ghi trong thời hạn lưu", trả vướng Chặn `CON_TRONG_THOI_HAN_LUU` khi khách còn hồ sơ trong thời hạn CF-25.

**Dọn khi hết thời hạn lưu — key K50 (`KB.DaKhaiBao` → giữ)**
1. Tác vụ nền riêng của MOD-07 (không qua EV-17) chạy ít nhất mỗi 24 giờ; với từng khách sạn đọc ngày hệ thống và `RecordRetentionYears`.
2. Tìm hồ sơ Đã khai báo có `IsPersonalDataCleared` false mà ngày của `ArrivedAt` cộng `RecordRetentionYears` năm không sau ngày hệ thống, có hoặc không có `ErasureRequestedAt`.
3. Với mỗi hồ sơ: làm trống `FullName`, `IdentificationCard`, `Note`, `ErrorMessage`; đặt `IsPersonalDataCleared` true, `PersonalDataClearedAt`; ghi lịch sử `RETENTION` (`ToStatus` Đã khai báo, `Detail` trống). Giữ `Status`, `ArrivedAt`, `NationalityId`, `CustomerId`.
4. Lần chạy sau bỏ qua hồ sơ đã dọn; không xoá dòng nào.

**Xem việc đã dọn** (M07-F06-VIEW)
1. Quản trị viên mở chức năng với khách sạn đang mở: hiện ba thẻ **Đã dọn**, **Chờ dọn khi hết thời hạn lưu**, **Hết thời hạn lưu**, mỗi thẻ một danh sách phân trang, chỉ đọc.
2. Lọc theo mã khách (cả ba thẻ) và theo khoảng ngày dọn (thẻ Đã dọn); đổi trang. Không thẻ nào hiện họ tên hay số giấy tờ.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-07-06-1 | Chức năng là chức năng của key K50 (tác nhân Hệ thống, `KB.DaKhaiBao` → giữ, hành động nhật ký "—", không có quyền, tình trạng `he-thong`): tác vụ nền dọn các cột dữ liệu cá nhân của hồ sơ Đã khai báo khi hết thời hạn lưu, KHÔNG đổi `Status` và KHÔNG xoá dòng. | 16_NEW_BusinessFlow §3 K50, §2.6, A-34, A-35, BR-M07-067 |
| R-07-06-2 | Xử lý EV-24, EV-30 và kiểm GATE-11 không đổi `Status` nên không phải key; là phần MOD-07 của K71 và K72 (luồng 10). Việc đánh giá lại `Status` sau khi đổi khách thuộc K44 của F-07-01. | 16_NEW_BusinessFlow §2.6, A-18, F-03-05, F-03-07, F-07-01 |
| R-07-06-3 | Mọi truy vấn và ghi của chức năng chỉ xử lý hồ sơ cùng khách sạn: bộ xử lý EV-24, EV-30 và kiểm GATE-11 luôn tìm hồ sơ theo cặp (`HotelId` của phong bì hoặc của lần kiểm, mã khách), không còn truy vấn theo mã khách không kèm `HotelId`; chỉ đọc và chỉ ghi bảng của MOD-07 trên hồ sơ cùng `HotelId`. Màn xem chỉ hiện khách sạn đang mở. | BR-M07-001, D75, INV-05, INV-37, A-10 |
| R-07-06-4 | Nhận EV-24: hồ sơ chưa Đã khai báo (`Status` 0, 1, 2, 4) của khách đó (cùng `HotelId`) bị làm trống `FullName`, `IdentificationCard`, `Note`, `ErrorMessage` và `IdDocRevision`, đặt `IsPersonalDataCleared` true, `PersonalDataClearedAt` bằng thời điểm xử lý, ghi lịch sử `EV-24` (`FromStatus` trống, `ToStatus` bằng `Status` hiện tại). | BR-M07-050, EV-24, AC-M07-053 |
| R-07-06-5 | Nhận EV-24: hồ sơ Đã khai báo mà ngày của `ArrivedAt` đã cách ngày hệ thống của khách sạn từ `RecordRetentionYears` năm trở lên được dọn như R-07-06-4 (không chờ tác vụ nền). | BR-M07-050, CF-25 |
| R-07-06-6 | Nhận EV-24: hồ sơ Đã khai báo còn trong thời hạn CF-25 GIỮ NGUYÊN mọi cột nội dung, chỉ đặt `ErasureRequestedAt` bằng thời điểm xử lý (nếu chưa có) và ghi lịch sử `EV-24`; hồ sơ bị đóng băng với làm mới, không xuất lại, không Khai báo lại, và KHÔNG hiện ở F-07-01, F-07-03, F-07-04 trong mọi tổ hợp bộ lọc (kể cả công tắc "Hiện hồ sơ hết hiệu lực"), thẻ đếm, tìm nhanh và Xem chi tiết; chỉ còn ở thẻ "Chờ dọn khi hết thời hạn lưu". Việc giữ hồ sơ, danh sách cột phải xoá và cách ẩn chờ pháp chế (PC-4 câu (e)). | BR-M07-050, BR-M07-099, BR-M07-018, BR-M07-059, D91, OQ-M07-009 [CẦN XÁC NHẬN] |
| R-07-06-7 | Bốn cột cá nhân bị dọn là `FullName`, `IdentificationCard`, `Note`, `ErrorMessage` (cùng `IdDocRevision` về trống khi dọn qua EV-24). Giữ nguyên `Status`, `ArrivedAt`, `DepartedOn`, `NationalityId`, `CustomerId` và các cột kỹ thuật; `IdentificationType` và `NoIdDocument` không phải dữ liệu cá nhân nên không bị dọn; `ErrorCode` là mã nên giữ [AI đề xuất]. DB không đặt CHECK trạng thái "đã dọn" vì danh sách cột còn chờ pháp chế. | BR-M07-050, BR-M07-087, Q-63, OQ-M07-009 [CẦN XÁC NHẬN] |
| R-07-06-8 | Khi nhận EV-24, xoá ngay file tạm còn hạn của mọi lô có chứa hồ sơ của khách (hồ sơ có `LastExportId` là mã lô và `CustomerId` là mã khách) và ghi `FileDeletedAt`, vì file chứa số giấy tờ đầy đủ; hồ sơ khác của lô không đổi và xuất lại được. File nằm ngoài CSDL nên việc xoá làm sau khi ghi và lặp lại được [AI đề xuất cách làm]. | BR-M07-051, INV-22, CF-04 |
| R-07-06-9 | Sự kiện giao ít nhất một lần nên xử lý lặp lại được theo `EventId`: gặp lại `EventId` đã xử lý thì bỏ qua, không dọn hay đổi lần hai; chống lặp dùng inbox của lõi [chờ A-55]. Phong bì thiếu mã khách hoặc thời điểm phát thì KHÔNG xử lý, ghi dòng lỗi vận hành kèm `EventId` và báo đã xử lý xong; thiếu người thực hiện thì vẫn xử lý, người thực hiện của dòng lịch sử là Hệ thống (`CreatedUser` = 0). | BR-M07-007, CR-12, DC-10, A-55, A-59 |
| R-07-06-10 | Hồ sơ đã dọn (`IsPersonalDataCleared` true) hoặc có `ErasureRequestedAt` bị đóng băng: làm mới bỏ qua, kể cả khi nhận EV-29 (giấy tờ khách sửa). Ẩn danh hoá và gộp khách KHÔNG tăng `IdDocRevision` và KHÔNG phát EV-29; làm mới do EV-29 thuộc F-07-01. | BR-M07-018, BR-M07-060, EV-29, F-03-05 R-03-05-14, F-03-07 R-03-07-16 |
| R-07-06-11 | Làm mới hồ sơ (F-07-01) giữ khoá chia sẻ `Customer` của khách từ lúc đọc tới commit (TX-17) nên ẩn danh hoá hoặc gộp khách của khách đó chờ làm mới xong; sau khi có khoá, khách có `IsAnonymized` true thì KHÔNG tạo hay ghi hồ sơ của khách đó, nên dữ liệu cá nhân không bị chép lại vào hồ sơ sau khi đã dọn. | BR-M07-018, BR-M07-011, TX-17, F-07-01 |
| R-07-06-12 | Nhận EV-30, phòng-đơn chưa có hồ sơ của khách giữ: đổi `CustomerId` sang mã khách giữ ở MỌI `Status` của hồ sơ khách bị gộp (kể cả Đã khai báo), giữ `Status`, `DeclaredAt`, `DeclaredBy`, `DeclaredContentVersion` và mọi cột đã khai, KHÔNG tạo hồ sơ mới cho khách giữ, ghi lịch sử `EV-30` (`FromStatus` trống, `ToStatus` bằng `Status`). | BR-M07-063, D91, AC-M07-076, AC-M07-128 |
| R-07-06-13 | Sau khi đổi `CustomerId` (R-07-06-12), làm mới phòng-đơn theo F-07-01 để so nội dung với khách giữ qua khung nhìn: cột nội dung khác thì `ContentVersion` tăng, hồ sơ Đã khai báo về Chưa đủ rồi Sẵn sàng (cần khai báo lại đúng người) và hồ sơ Đã xuất về Sẵn sàng; giống nhau thì `Status` giữ nguyên, hồ sơ Đã khai báo không bị nhắc lại và kiểm quá hạn của cổng đóng ngày không báo giả. MOD-06 KHÔNG phát EV-19 cho việc đổi khách này nên nếu danh sách khách của phòng-đơn chưa đổi thì hồ sơ giữ nguyên tới lần làm mới sau; hai bộ xử lý EV-30 của MOD-06 và MOD-07 chạy thứ tự nào cũng cho cùng kết quả cuối. | BR-M07-063, BR-M07-016, BR-M07-017, AC-M07-129, AC-M07-137 |
| R-07-06-14 | Nhận EV-30, phòng-đơn đã có hồ sơ của khách giữ (trùng khoá duy nhất `HotelId`, `ReservationRoomId`, `CustomerId`): KHÔNG đổi `CustomerId`, đặt `IsObsolete` true, ghi lịch sử `EV-30`; hồ sơ chưa Đã khai báo còn được dọn dữ liệu cá nhân như R-07-06-4; hồ sơ Đã khai báo giữ nguyên văn và `Status` tới hết thời hạn lưu (chỉ đặt cờ); hồ sơ của khách giữ ở phòng-đơn đó không đổi. | BR-M07-063, OQ-M07-016 (đã đóng), AC-M07-076, AC-M07-130 |
| R-07-06-15 | EV-30 chỉ tác động hồ sơ chưa đóng băng (`IsPersonalDataCleared` false và không có `ErasureRequestedAt`); EV-30 lặp lại được theo `EventId`, nhận lại thì bỏ qua. | BR-M07-063, BR-M07-018, CR-12 |
| R-07-06-16 | Kiểm của MOD-07 ở GATE-11 (chỉ MOD-03 là chủ cổng): với mã khách và `HotelId` MOD-03 truyền, đếm hồ sơ của khách trong khách sạn đó có `IsObsolete` false và `Status` Sẵn sàng (1), Đã xuất (2) hoặc Lỗi (4); lớn hơn 0 thì trả MỘT vướng mức Chặn `KHAI_BAO_CHUA_GUI` với "Khách còn [N] hồ sơ khai báo lưu trú đang chờ khai báo (trạng thái Sẵn sàng, Đã xuất hoặc Lỗi). Hãy xác nhận đã khai báo hoặc xử lý trước khi ẩn danh hoá." (gộp khách kết thúc bằng "trước khi gộp khách.") kèm danh sách (ngày đến, trạng thái; KHÔNG kèm họ tên hay số giấy tờ). Bằng 0 thì không trả vướng. Hồ sơ Chưa đủ (không có dữ liệu để khai) và Đã khai báo KHÔNG chặn; hồ sơ Lỗi chặn. | BR-M07-052, GATE-11, XF-24 bước 2, XF-29 bước 2, AC-M07-055 |
| R-07-06-17 | Khi gộp khách, kiểm GATE-11 chạy riêng cho từng hồ sơ khách trong hai hồ sơ (giữ và bị gộp); khi ẩn danh hoá, kiểm chạy cho khách bị ẩn danh hoá. Hồ sơ của khách ở khách sạn khác không tính. | BR-M07-052, XF-29, D75, AC-M07-077 |
| R-07-06-18 | Khi ẩn danh hoá theo lô vì hết thời hạn lưu, GATE-11 thêm kiểm "còn bản ghi trong thời hạn lưu": khách có ít nhất một hồ sơ (mọi `Status`, kể cả Đã khai báo và `IsObsolete` true) mà ngày của `ArrivedAt` cách ngày hệ thống chưa đủ `RecordRetentionYears` năm thì trả vướng Chặn `CON_TRONG_THOI_HAN_LUU` ("Khách còn [N] hồ sơ khai báo lưu trú trong thời hạn lưu [Y] năm." kèm danh sách ngày đến, trạng thái, không họ tên hay số giấy tờ). Kiểm này KHÔNG chạy khi ẩn danh hoá từng khách theo yêu cầu của chủ thể dữ liệu và khi gộp khách. | BR-M07-066, GATE-11, CF-25, AC-M07-077 |
| R-07-06-19 | Mọi kiểm của MOD-07 ở GATE-11 chỉ đọc, không ghi, dạng tập, trả lời trong CF-12 giây (`Hotel.GateCheckTimeoutSeconds`); MOD-03 chạy lại kiểm trong giao dịch ẩn danh hoá (TX-09) hoặc gộp (TX-20) nên MOD-07 chỉ cần trả đúng tại lúc được gọi; kiểm lỗi hoặc quá thời gian do chủ cổng tính là vướng mức Chặn. | BR-M07-053, GATE-11, TX-09, TX-20, CF-12, AC-M07-056 |
| R-07-06-20 | Tác vụ nền K50 là tác vụ riêng của MOD-07 (không qua EV-17), chạy ít nhất mỗi 24 giờ; dọn mọi hồ sơ Đã khai báo có `IsPersonalDataCleared` false mà ngày của `ArrivedAt` cách ngày hệ thống của khách sạn từ `RecordRetentionYears` năm trở lên, có hoặc không có `ErasureRequestedAt`: làm trống bốn cột cá nhân, đặt `IsPersonalDataCleared` true và `PersonalDataClearedAt`, ghi lịch sử `RETENTION` (`ToStatus` Đã khai báo, `Detail` trống); giữ `Status`, `ArrivedAt`, `NationalityId`, `CustomerId`. Chạy lại được (hồ sơ đã dọn bị bỏ qua); lỗi ở một hồ sơ không chặn hồ sơ khác và lần chạy sau thử lại [AI đề xuất]. | BR-M07-067, XF-15, CF-25, GAP-23, AC-M07-075, OQ-M07-009 [CẦN XÁC NHẬN] |
| R-07-06-21 | Mốc hết thời hạn lưu của MỘT hồ sơ là ngày đồng hồ UTC+7 của `ArrivedAt` cộng `RecordRetentionYears` năm của khách sạn đó (`RetentionDueDate`, tính ra, không lưu); so với ngày hệ thống của khách sạn (`TimeSystem`), không so với ngày đồng hồ. Khách sạn chưa có hàng cấu hình dùng 10 năm; khách sạn chưa có ngày hệ thống thì tác vụ nền bỏ qua khách sạn đó ở lần chạy [AI đề xuất]. | BR-M07-054, BR-M07-003, BR-M07-046, VW-01 |
| R-07-06-22 | Hồ sơ chưa Đã khai báo mà hết thời hạn lưu KHÔNG bị tự dọn và không tự ẩn danh hoá: chỉ hiện ở thẻ "Hết thời hạn lưu" để quản trị viên xử lý bằng ẩn danh hoá khách ở MOD-03 theo F-03-05 (từng khách hoặc theo lô). Hồ sơ Đã khai báo hết thời hạn lưu do tác vụ K50 dọn nên chỉ nằm ở thẻ tới lần chạy kế tiếp. | BR-M07-054, BR-M07-067, XF-24, OQ-M07-002 [CẦN XÁC NHẬN] |
| R-07-06-23 | Không có nút, lệnh hay API xoá dòng hồ sơ, lô xuất hay lịch sử: hết thời hạn lưu chỉ làm trống cột cá nhân; `StayDeclarationHistory` chỉ ghi thêm; xoá file tạm không phải xoá hồ sơ. | BR-M07-005, BR-M07-002 |
| R-07-06-24 | MOD-07 KHÔNG sửa hay xoá dữ liệu khách ở MOD-03 hoặc bản sao ở module khác (`Reservation.Orderer*`, hoá đơn, nhật ký gửi thông báo, `FolioPageInfo`): mỗi module tự xử lý bản sao của mình khi nhận EV-24 hoặc EV-30. | BR-M07-055, GAP-23, F-03-05 R-03-05-22 |
| R-07-06-25 | Nhật ký: K50 và việc xử lý EV-24, EV-30 do hệ thống làm không ghi dòng nhật ký lõi (`adm.Log`) riêng vì tệp luồng §3 K50 để hành động nhật ký là "—" và SRS chỉ đòi nhật ký lõi cho thao tác của người dùng; bằng chứng việc dọn là các dòng `EV-24`, `EV-30`, `RETENTION` của `StayDeclarationHistory` (chỉ ghi mã, không chứa dữ liệu cá nhân). Nếu dev muốn có dòng nhật ký lõi cho K50 thì thêm hành động ở tệp luồng trước (E4). | BR-M07-002, BR-M07-056, 16_NEW_BusinessFlow §3, A-67 [AI đề xuất] |
| R-07-06-26 | Dữ liệu cá nhân trong nhật ký (Q-62 điểm 1): `StayDeclarationHistory.Detail` chỉ chứa mã; mọi dòng nhật ký của lõi mà chức năng này hay F-07-01, F-07-02, F-07-03 ghi về hồ sơ khai báo CHỈ ghi dạng "Tên trường: đã dọn" hoặc "đã đổi" cho bốn cột `FullName`, `IdentificationCard`, `Note`, `ErrorMessage`, KHÔNG ghi giá trị cũ hay mới của chúng; không đưa các giá trị đó vào thông điệp lỗi, tên tệp hay nhật ký vận hành. Ngoại lệ có chủ đích của quy tắc "một dòng mỗi trường đổi, cũ → mới" (A-67): nhật ký của lõi chỉ ghi thêm, không xoá, nên bản chép trong nhật ký sẽ còn lại sau khi dọn. | Q-62, A-67, Q-05, Q-08 (CO-3), BR-M07-002, BR-M07-004 [AI đề xuất] |
| R-07-06-27 | Thẻ "Đã dọn" liệt kê hồ sơ có `IsPersonalDataCleared` true của khách sạn đang mở, sắp theo `PersonalDataClearedAt` giảm dần, lọc theo mã khách và khoảng ngày dọn (từ ngày không sau đến ngày; cho phép một đầu); KHÔNG hiện họ tên hay số giấy tờ vì đã trống. | BR-M07-056, AC-M07-058 |
| R-07-06-28 | Thẻ "Chờ dọn khi hết thời hạn lưu" liệt kê hồ sơ Đã khai báo có `ErasureRequestedAt` và `IsPersonalDataCleared` false, sắp theo `RetentionDueDate` tăng dần, không hiện họ tên hay số giấy tờ; đây là màn duy nhất (cùng lịch sử `EV-24` và nhật ký lõi) còn hiện hồ sơ có `ErasureRequestedAt`. | BR-M07-056, BR-M07-099, AC-M07-131 |
| R-07-06-29 | Thẻ "Hết thời hạn lưu" liệt kê hồ sơ có `IsPersonalDataCleared` false mà ngày của `ArrivedAt` cách ngày hệ thống từ `RecordRetentionYears` năm trở lên, kèm số năm đã lưu (`YearsStored`, số năm tròn từ ngày của `ArrivedAt` đến ngày hệ thống); đổi `RecordRetentionYears` thì hồ sơ vào hoặc ra thẻ ngay. Hồ sơ chưa Đã khai báo ở thẻ này không bị tự dọn. Thứ tự mặc định `ArrivedAt` tăng dần (cũ nhất trước) [AI đề xuất]. | BR-M07-054, AC-M07-057 |
| R-07-06-30 | Ba danh sách phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14): mặc định 50 dòng, tối đa 100 dòng mỗi trang. | DC-14, LF-M07-03 |
| R-07-06-31 | Hồ sơ Đã khai báo có `ErasureRequestedAt` vẫn tính vào vướng `KHAI_BAO_CO_DU_LIEU` của GATE-06 khi sửa ngày hệ thống dù ba màn thường không hiện: chấp nhận có điều kiện vì sửa ngày hệ thống chỉ dùng khi chưa có dữ liệu nghiệp vụ; số trong thông điệp lớn hơn số hồ sơ xem được ở F-07-01 thì phần chênh là hồ sơ của khách đã yêu cầu xoá, xử lý ngoài phần mềm. | BR-M07-099, BR-M07-065, OQ-M07-038 [CẦN XÁC NHẬN] |
| R-07-06-32 | Khi cơ quan có thẩm quyền yêu cầu xem nội dung đã khai báo của khách đã yêu cầu xoá (hồ sơ có `ErasureRequestedAt`), việc đọc làm ngoài phần mềm bởi người có quyền kỹ thuật, có nhật ký của lõi; giai đoạn 1 không có màn xem nội dung hay hành động mới. | OQ-M07-036 [CẦN XÁC NHẬN], BR-M07-099, D85 |
| R-07-06-33 | Số giấy tờ lưu nguyên văn ở `IdentificationCard` tới khi dọn (D90) là bản chụp lúc làm mới; cột này và `FullName` là dữ liệu cá nhân duy nhất mà chức năng làm trống cho tới hết thời hạn lưu. Thời hạn và cách xoá có cần khác với số giấy tờ đầy đủ không còn chờ pháp chế. | BR-M07-004, D90, OQ-M07-033 [CẦN XÁC NHẬN] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Phong bì sự kiện thiếu mã khách hoặc thời điểm phát | ENVELOPE_INCOMPLETE | Không xử lý; ghi dòng lỗi vào nhật ký vận hành kèm `EventId`; báo đã xử lý xong để sự kiện không giao lại mãi |
| Sự kiện có `EventId` đã xử lý | (bỏ qua) | Không đổi gì, không ghi lịch sử lần hai |
| Không có hồ sơ nào của khách trong khách sạn của phong bì | (không đổi) | Kết thúc, không ghi |
| Lỗi ghi khi xử lý một sự kiện | (lỗi chung) | Hoàn tác phần ghi của sự kiện; sự kiện được giao lại |
| Khách còn hồ sơ Sẵn sàng, Đã xuất hoặc Lỗi (kiểm GATE-11) | KHAI_BAO_CHUA_GUI | Vướng mức Chặn với thông điệp ở R-07-06-16; MOD-03 chặn ẩn danh hoá hoặc gộp |
| Ẩn danh hoá theo lô mà khách còn hồ sơ trong thời hạn lưu | CON_TRONG_THOI_HAN_LUU | Vướng mức Chặn; MOD-03 loại khách khỏi lô |
| Kiểm GATE-11 lỗi hoặc quá CF-12 giây | (chủ cổng tính Chặn) | MOD-03 dừng ẩn danh hoá hoặc gộp; kiểm của MOD-07 không ghi gì |
| Xem chi tiết hoặc Khai báo lại hồ sơ có `ErasureRequestedAt` (gọi thẳng API) | NOT_FOUND / ERASURE_REQUESTED | Từ chối, không lộ nội dung [AI đề xuất tên mã]; xử lý ở F-07-01 và F-07-03 |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | Tác vụ nền bỏ qua khách sạn ở lần chạy đó [AI đề xuất]; thẻ Hết thời hạn lưu hiện câu "Khách sạn chưa có ngày hệ thống" |
| Lỗi dọn một hồ sơ trong tác vụ nền | (lỗi chung) | Không đổi hồ sơ đó, tiếp hồ sơ khác, thử lại ở lần chạy sau |
| Từ ngày dọn sau Đến ngày dọn | DATE_RANGE_INVALID | Lỗi dưới ô lọc ngày, không gọi API; gọi thẳng API thì từ chối [AI đề xuất] |

## Phạm vi dữ liệu & quyền
- Quản trị viên (xem) thấy ba thẻ của khách sạn đang mở, không thấy khách sạn khác (A-10); không thẻ nào hiện họ tên hay số giấy tờ. Hệ thống (xử lý sự kiện, kiểm GATE-11, tác vụ K50) làm việc theo cặp (`HotelId`, mã khách), không vượt khách sạn của phong bì.
- K50 không có quyền ở tệp luồng (tác vụ nền, không qua người dùng). Quyền xem theo `Controller/Action` ở SSO (A-09), tên `Declaration/ErasureIndex` (cùng controller `Declaration` với K45…K49) [AI đề xuất, chốt ở GĐ 6]; giai đoạn 1 luồng phẳng (D12). Mã truy vết SRS (không dùng làm tên quyền): M07-F06-VIEW.
- Người thực hiện của các dòng lịch sử do hệ thống ghi là Hệ thống (`CreatedUser` = 0, A-59) khi phong bì không mang người làm; kiểm GATE-11 không ghi dòng nào.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StayDeclaration` | SELECT | `Id`, `HotelId`, `CustomerId`, `ReservationRoomId`, `Status`, `ArrivedAt`, `IsObsolete`, `IsPersonalDataCleared`, `PersonalDataClearedAt`, `ErasureRequestedAt`, `LastExportId` — tìm hồ sơ theo (`HotelId`, `CustomerId`), đếm cho GATE-11, ba thẻ xem, tìm hồ sơ hết hạn cho K50 |
| `StayDeclaration` | UPDATE | EV-24 và K50: `FullName`, `IdentificationCard`, `Note`, `ErrorMessage` (về NULL), `IsPersonalDataCleared`, `PersonalDataClearedAt`, thêm `IdDocRevision` (về NULL) khi dọn qua EV-24; EV-24 hồ sơ còn trong hạn: chỉ `ErasureRequestedAt`; EV-30: `CustomerId`, `IsObsolete` (cộng bốn cột cá nhân khi dọn hồ sơ trùng khoá chưa Đã khai báo); `UpdatedDate`, `UpdatedUser` [AI đề xuất] — KHÔNG đổi `Status`, `ArrivedAt`, `DepartedOn`, `NationalityId`, `HotelId`; không DELETE |
| `StayDeclarationHistory` | INSERT | `HotelId`, `StayDeclarationId`, `FromStatus` (NULL), `ToStatus`, `[Trigger]` (`EV-24`, `EV-30`, `RETENTION`), `Detail` (NULL), `CreatedDate`, `CreatedUser` — chỉ ghi thêm, không chứa dữ liệu cá nhân |
| `StayDeclarationExport` | SELECT / UPDATE | `Id`, `HotelId`, `FileExpiresAt`, `FileDeletedAt` (SELECT); `FileDeletedAt` (UPDATE) — lô có hồ sơ của khách ẩn danh hoá (qua `LastExportId`) |
| `StayDeclarationSetting` | SELECT | `HotelId`, `RecordRetentionYears` — mốc hết thời hạn lưu |
| `TimeSystem` | SELECT | `HotelId`, `Date` — ngày hệ thống của khách sạn (VW-01) |
| `Hotel` | SELECT | `Id`, `GateCheckTimeoutSeconds` (CF-12) — thời hạn kiểm GATE-11; danh sách khách sạn cho tác vụ nền |
| `adm.Log` (lõi) | Không ghi riêng | Xem R-07-06-25: dấu vết ở `StayDeclarationHistory`; thao tác ẩn danh hoá và gộp ghi nhật ký ở F-03-05, F-03-07 |

Nhận EV-24, EV-30 (và chống lặp theo `EventId`) dùng inbox của lõi [chờ A-55]; chưa có bảng `EventInbox` ở PMS nên không khai ở `tables:`. Chức năng KHÔNG đọc và KHÔNG ghi bảng của module khác (`Customer`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, hoá đơn, khiếu nại): đọc dữ liệu khách để làm mới thuộc F-07-01; bản sao ở module khác do module chủ tự xử lý khi nhận EV-24 (MOD-06 ở F-06-09, MOD-09 ở F-09-01, MOD-13 ở F-13-01); bảng của ba module đó đã có ở `sql-table/` (A-70, A-74, A-72).

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, nút và thông báo lấy từ khung FE (`list` với `colStt`, `findSelect`, `findDateRange`, `cellPill`, `g-empty-state` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md` mục Khung chuẩn, L4 và L5); cột, bộ lọc, thứ tự và câu chữ lấy từ bảng Hành động, Trường dữ liệu và BR-M07-056 của SRS (`04_F06_du-lieu-ca-nhan-khi-an-danh-hoa-va-gop`), AC-M07-057, 058, 131. **SRS chỉ mô tả bằng chữ (ba thẻ, bộ lọc, cột từng thẻ), không có mockup**, nên bố cục là thiết kế mới của AI (D10). Điểm khung chưa kiểm: thanh chuyển giữa ba màn `list` cùng một chức năng (có tiền lệ "màn là MỘT trong nhiều màn của module", chưa kiểm cho ba thẻ cột khác nhau). **Màn xem thông tin (D11):** không đề xuất — mỗi dòng 5–6 cột đã hiện hết trên lưới, không có họ tên hay số giấy tờ, không có dữ liệu con nên không đạt hai tiêu chí của `detail-dialog.md`. Phần xử lý sự kiện, kiểm GATE-11 và tác vụ K50 không có giao diện.

**Màn và luồng.** Ba màn `list` chỉ đọc của cùng chức năng. Chúng đứng ở hàng tab đầu trang chung của module "Khai báo lưu trú" (UI-07-01-1; luật U21 nên không có tiêu đề trang riêng); để hàng tab của module không dài thêm ba mục, ba màn gom dưới MỘT mục tab "Dữ liệu cá nhân" có hàng tab con (UI-07-06-1): M1 **Đã dọn** → M2 **Chờ dọn khi hết thời hạn lưu** → M3 **Hết thời hạn lưu**. Không có màn thêm, sửa, xoá; không có hộp xác nhận; không có nút trên dòng.

**M1 — Đã dọn.** Hàng tab con (ba tab, kèm số đếm). Lưới (6 cột): STT · Mã hồ sơ · Mã khách · Ngày giờ đến (dd/MM/yyyy HH:mm) · Trạng thái (pill có viền theo `EStayDeclarationStatus`: Chưa đủ cam, Sẵn sàng và Đã xuất xanh dương, Đã khai báo xanh lá, Lỗi đỏ) · Thời điểm dọn (dd/MM/yyyy HH:mm). Hàng tìm ở tiêu đề cột: Mã khách (số), Thời điểm dọn (khoảng từ–đến, cho phép một đầu; lỗi "Từ ngày không được lớn hơn Đến ngày." dưới ô, chặn gọi). Sắp mặc định thời điểm dọn giảm dần; phân trang 50 dòng (tối đa 100). Rỗng chưa có dữ liệu: "Chưa có hồ sơ khai báo nào được dọn dữ liệu cá nhân"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Chờ dọn khi hết thời hạn lưu.** Lưới (7 cột): STT · Mã hồ sơ · Mã khách · Ngày giờ đến · Trạng thái · Thời điểm yêu cầu ẩn danh hoá (`ErasureRequestedAt`) · Ngày hết thời hạn lưu (`RetentionDueDate`, dd/MM/yyyy). Hàng tìm: Mã khách. Sắp mặc định ngày hết thời hạn lưu tăng dần. Rỗng: "Không có hồ sơ Đã khai báo nào đang chờ dọn".

**M3 — Hết thời hạn lưu.** Lưới (6 cột): STT · Mã hồ sơ · Mã khách · Ngày giờ đến · Trạng thái · Số năm đã lưu (số nguyên). Hàng tìm: Mã khách. Sắp mặc định ngày đến tăng dần. Dòng thiếu khách (không có mã khách) hiện "—" ở Mã khách. Dải `g-note` dưới tab: "Hồ sơ chưa Đã khai báo hết thời hạn lưu không tự bị dọn; xử lý bằng Ẩn danh hoá khách (theo lô)". Rỗng: "Không có hồ sơ nào hết thời hạn lưu"; khách sạn chưa có ngày hệ thống: "Khách sạn chưa có ngày hệ thống".

Không có Xuất Excel, Nhập Excel, Thêm mới, Sửa, Xoá; không có nút Lịch sử của lõi (màn chỉ đọc, bản thân hồ sơ lịch sử là dấu vết).

**Hình phác (M1 / M2).**
```
 [ Đã dọn (37) ]  Chờ dọn khi hết thời hạn lưu (4)  Hết thời hạn lưu (12)
 STT Mã hồ sơ Mã khách Ngày giờ đến      Trạng thái   Thời điểm dọn
  1   10452    3301     12/11/2026 14:35  Chưa đủ      18/11/2026 09:02
  2   10453    3301     12/11/2026 14:35  Sẵn sàng     18/11/2026 09:02
 Mã khách [   ]   Thời điểm dọn [ từ ] – [ đến ]          Trang 1/1  [50 v]

 Đã dọn  [ Chờ dọn khi hết thời hạn lưu (4) ]  Hết thời hạn lưu (12)
 STT Mã hồ sơ Mã khách Ngày giờ đến      Trạng thái    Yêu cầu ẩn danh hoá Hết thời hạn lưu
  1    8120     2210     03/02/2017 10:10  Đã khai báo   18/11/2026 09:02    03/02/2027
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-07-06-1 | Ba thẻ của SRS là ba màn `list` chỉ đọc đổi qua hàng tab con dưới mục tab "Dữ liệu cá nhân" của module (tập tab cuối cùng chốt ở cấp module, UI-07-01-1), mỗi màn một bộ cột (SRS nêu cột khác nhau cho từng thẻ); dùng đủ lưới của khung (STT, hàng tìm ở cột, phân trang) | MỘT màn `analytics-dashboard` có ba khối `readonly-table` mỗi khối một tab (như F-11-06): gọn một route nhưng mất hàng tìm ở cột của lưới `list`; hoặc một `list` có chip đổi tập dữ liệu và cột: chưa kiểm khung đổi bộ cột theo chip |
| UI-07-06-2 | Bộ lọc nằm ở tiêu đề cột (luật L4): Mã khách ở cả ba thẻ, khoảng ngày dọn chỉ ở thẻ Đã dọn (SRS nêu hai bộ lọc ngày chỉ trong BR-M07-056 của thẻ Đã dọn nhưng liệt kê chung "Mã khách, Từ ngày dọn, Đến ngày dọn") | Hàng lọc riêng trên đầu trang với ba ô dùng chung cho cả ba thẻ (đúng chữ SRS): trái L4 và hai ô ngày vô nghĩa ở thẻ Chờ dọn và Hết thời hạn lưu |
| UI-07-06-3 | Ba tab hiện số đếm bên cạnh tên (cần endpoint `Count` theo L2, ngoài SRS) | Tab chỉ có tên: đơn giản hơn, mất cái nhìn nhanh "có bao nhiêu hồ sơ hết thời hạn" |
| UI-07-06-4 | KHÔNG có nút xem nội dung đã khai báo và KHÔNG có hộp xem lịch sử từng hồ sơ: theo OQ-M07-036 việc xem nội dung hồ sơ có `ErasureRequestedAt` làm ngoài phần mềm | Thêm nút `Xem lịch sử` mở hộp `detail-dialog` chỉ đọc các dòng `StayDeclarationHistory` của hồ sơ (bằng chứng `EV-24`, `RETENTION`, không dữ liệu cá nhân; ngoài SRS, cần endpoint); hoặc nút `Xem nội dung` ở thẻ Chờ dọn là hành động nhạy cảm có nhật ký nếu pháp chế đòi (PC-4 câu (e), (f)) |
| UI-07-06-5 | Cột Mã khách hiện số thuần, không liên kết sang hồ sơ khách (khách đã ẩn danh hoá không còn họ tên để đối chiếu) | Liên kết mở hồ sơ khách chỉ đọc ở F-03-03 (hiện "ĐÃ ẨN DANH"): tiện đối chiếu nhưng thêm quyền xem khách cho người chỉ xem việc dọn |
| UI-07-06-6 | Thẻ Hết thời hạn lưu liệt kê cả dòng thiếu khách (không có mã khách) vì SRS không loại (R-07-06-29); sắp ngày đến tăng dần | Loại dòng thiếu khách (không có dữ liệu cá nhân để xử lý): danh sách gọn hơn nhưng lệch chữ SRS |
| UI-07-06-7 | Không có Xuất / Nhập Excel (điểm chung C3) và không có nút `Lịch sử` của lõi; cột Trạng thái dùng pill màu theo quy ước §7 của khung | Thêm `Xuất Excel` danh sách hồ sơ hết thời hạn: cần endpoint `Export`, mã hành động và xét xuất mã khách có phải dữ liệu cá nhân không |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); chưa duyệt thì không tự chốt các điểm UI-07-06-1…7.
- ⚠ Q-05 (pháp chế, Nghị định 13/2023; GAP-23, PC-4): hồ sơ Đã khai báo của khách đã yêu cầu ẩn danh hoá vẫn giữ nguyên văn họ tên và số giấy tờ trong `StayDeclaration` tới hết CF-25 (chỉ đánh dấu `ErasureRequestedAt` và ẩn khỏi ba màn thường), cộng với nhật ký lõi của MOD-03 còn giá trị cũ ở các lần sửa trước đó (F-03-05 R-03-05-20). Tệp viết đúng SRS và không tự quyết; hướng giảm thiểu đã đưa vào R-07-06-26: từ nay nhật ký không ghi giá trị cá nhân (lệch quy tắc nhật ký chung A-67 "cũ → mới", chờ dev xác nhận ở A-81 điểm 1).
- OQ-M07-009 (SRS, chờ pháp chế PC-4 câu (e)): giữ hồ sơ Đã khai báo tới hết CF-25 rồi dọn có đúng pháp luật không; cột nào phải xoá và cột nào giữ (GAP-23); cách ẩn ở ba màn thường (D91) có đủ không. Đang dùng mặc định của SRS (R-07-06-6, R-07-06-7, R-07-06-20).
- OQ-M07-002 (SRS): `RecordRetentionYears` 10 năm có đúng luật không; hồ sơ chưa Đã khai báo hết thời hạn lưu không tự dọn mà chờ ẩn danh hoá khách (R-07-06-22). Đang dùng mặc định.
- OQ-M07-033 (SRS, PC-4, PC-6): số giấy tờ nguyên văn giữ tới hết CF-25 rồi dọn (D90) hay pháp chế yêu cầu thời hạn hoặc cách xoá khác (R-07-06-33).
- OQ-M07-036 (SRS, PC-4 câu (f)): khi cơ quan có thẩm quyền yêu cầu xem nội dung hồ sơ có `ErasureRequestedAt` thì đọc ở đâu; đang truy xuất ngoài phần mềm, không thêm màn (R-07-06-32, UI-07-06-4).
- OQ-M07-038 (SRS, nối PC-4 câu (e)): hồ sơ có `ErasureRequestedAt` vẫn tính vào vướng của GATE-06 khi sửa ngày hệ thống; đang chấp nhận có điều kiện (R-07-06-31).
- Chống lặp sự kiện theo `EventId` cần inbox của lõi, và việc nhận EV-24, EV-30 cần outbox của lõi [chờ A-55]; GATE-11 chỉ chạy kiểm của MOD-07 khi MOD-03 gọi (F-03-05, F-03-07). Bên đăng ký khác (MOD-06 ở F-06-09, MOD-09 ở F-09-01, MOD-13 ở F-13-01) và việc dọn bản sao ở module khác do module chủ tự làm: ba module này đã có tệp chức năng và bảng ở `sql-table/` (A-70, A-74, A-72).
- SRS tự lệch hoặc chưa nêu, đang dùng mặc định [AI đề xuất]: (a) bộ lọc "Mã khách, Từ ngày dọn, Đến ngày dọn" của SRS không nói áp cho thẻ nào ngoài thẻ Đã dọn (UI-07-06-2); (b) thẻ Hết thời hạn lưu không nêu thứ tự và có hiện dòng thiếu khách hay không (R-07-06-29, UI-07-06-6); (c) `ErrorCode` không nằm trong bốn cột bị dọn (R-07-06-7); (d) khách sạn chưa có ngày hệ thống ở tác vụ nền (R-07-06-21); (e) EV-29 không có bộ xử lý riêng ở F06 của SRS nên chỉ ghi quy tắc đóng băng ở đây, việc làm mới thuộc F-07-01 (R-07-06-10).
- Các điểm AI tự đặt ở `StayDeclaration.sql` và `StayDeclarationHistory.sql` (không CHECK trạng thái đã dọn, CHECK miền `Trigger`, chỉ mục thường) đã gom ở A-81; tệp này theo đúng chúng. Tên quyền `Declaration/ErasureIndex` và các mã lỗi là [AI đề xuất]; GĐ 6 chốt.
- Tên tệp: tệp luồng §2.6 gợi ý `F-07-06-du-lieu-ca-nhan-khi-an-danh-hoa-va-gop-khach.md` (liên kết chưa mở được); tệp này dùng tên `…-gop.md` theo tên thư mục SRS, đổi lại nếu dev muốn khớp tệp luồng.
