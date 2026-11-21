---
id: F-07-01
name: Danh sách khách cần khai báo
module: StayDeclaration
module_no: 7
actor: Hệ thống — Hệ thống
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.6 §3 K43 K44, doc/modules/MOD-07_khai-bao-luu-tru/04_F01_danh-sach-khach-can-khai-bao.md, doc/modules/MOD-07_khai-bao-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md, doc/modules/MOD-07_khai-bao-luu-tru/06_tich-hop.md, doc/modules/MOD-07_khai-bao-luu-tru/07_nghiem-thu_F01.md, doc/modules/MOD-07_khai-bao-luu-tru/08_diem-mo.md, A-09, A-10, A-15, A-34, A-35, A-36, A-55, A-58, A-59, A-60, A-63, A-67, A-70, Q-05, Q-62, Q-63, BR-M07-001, BR-M07-002, BR-M07-003, BR-M07-004, BR-M07-005, BR-M07-006, BR-M07-007, BR-M07-010, BR-M07-011, BR-M07-012, BR-M07-013, BR-M07-014, BR-M07-015, BR-M07-016, BR-M07-017, BR-M07-018, BR-M07-019, BR-M07-020, BR-M07-021, BR-M07-022, BR-M07-023, BR-M07-057, BR-M07-058, BR-M07-060, BR-M07-061, BR-M07-062, BR-M07-065, BR-M07-072, BR-M07-087, BR-M07-088, BR-M07-089, BR-M07-094, BR-M07-097, BR-M07-099, BR-M07-100, BR-M07-101, BR-M07-102, DC-14, GATE-06, TX-17, VW-15, EV-03, EV-04, EV-08, EV-19, EV-20, EV-25, EV-27, EV-28, EV-29]
tables:
  - sql-table/StayDeclaration.sql | doc-ghi
  - sql-table/StayDeclarationHistory.sql | doc-ghi
  - sql-table/StayDeclarationExport.sql | chi-doc
  - sql-table/StayDeclarationSetting.sql | chi-doc
  - sql-table/Customer.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
enums: [EStayDeclarationStatus, EStayDeclarationErrorCode, EStayDeclarationTrigger, EIdentificationType, EReservationRoomStatus]
open: [OQ-M07-001, OQ-M07-002, OQ-M07-007, OQ-M07-009, OQ-M07-012, OQ-M07-031, OQ-M07-032, OQ-M07-033, OQ-M07-036, OQ-M07-038, Q-05, Q-64]
---

# F-07-01 — Danh sách khách cần khai báo

## Mục tiêu
Lập và hiển thị danh sách khách đã đến cần khai báo lưu trú theo giờ Check-in thực: họ tên, quốc tịch, số giấy tờ cùng loại giấy tờ, ngày đến, trạng thái khai báo (năm trạng thái `KB.*`) và các mục còn thiếu. Hồ sơ luôn được TÍNH LẠI từ dữ liệu phòng-đơn và khách đang có; sự kiện chỉ cho biết phòng-đơn nào cần làm mới. Chức năng cũng làm chủ việc lập và làm mới hồ sơ (bên nhận sự kiện), kiểm GATE-06 khi sửa ngày hệ thống và công bố VW-15.

Chức năng thuộc hai key của luồng 6 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.6 và §3), cả hai do **Hệ thống** làm, tình trạng `he-thong`, hành động nhật ký "—" và quyền "—" ở §3:

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K43** | Lập hồ sơ khai báo khi khách vào phòng (nhận sự kiện Check-in, EV-03) | — | — → `KB.ChuaDu` | — |
| **K44** | Làm mới hồ sơ theo dữ liệu khách (nhận sự kiện khách vào, rời, đổi phòng, đổi giấy tờ…; Lễ tân có nút Làm mới) | — | `KB.ChuaDu` → `KB.SanSang` · `KB.SanSang` → `KB.ChuaDu` · `KB.Loi` → `KB.ChuaDu` · `KB.DaXuat` → `KB.SanSang` · `KB.DaKhaiBao` → `KB.ChuaDu` | — |

K43 tách khỏi K44 vì K43 không có trạng thái nguồn (A-35). Phần xem danh sách (`M07-F01-VIEW`) là thao tác chỉ xem, không phải key. Xuất file (K45, F-07-02), xác nhận, báo lỗi, thử lại, khai báo lại (K46…K49, F-07-03) và xoá dữ liệu cá nhân khi hết thời hạn lưu (K50, F-07-06) là chức năng khác; nhắc quá hạn là F-07-04 (không key, §4).

## Tiền điều kiện
- **Xem và Làm mới dữ liệu:** người dùng đã đăng nhập qua SSO và có vai trò Lễ tân; quyền theo `Controller/Action` ở SSO, giai đoạn 1 luồng phẳng nên vai trò quản trị có mọi quyền (A-09, D12). Khách sạn đã chọn là khách sạn đang mở (A-10), chọn rồi không đổi.
- **K43, K44 (hệ thống làm):** phòng-đơn có `Status` Checkin hoặc Checkout; MOD-06 đã phát sự kiện cùng giao dịch của mình; MOD-07 nhận không đồng bộ sau commit. Không người dùng thao tác và không cần quyền riêng cho hai key này (tình trạng `he-thong`).
- Bộ lọc ngày mặc định lấy ngày hệ thống (VW-01, bảng `TimeSystem`); khách sạn chưa có dòng `TimeSystem` thì hai ô ngày để trống và nút Làm mới khoá.
- Bảng đã có: bốn bảng `StayDeclaration*` (A-70) và bảng của MOD-03, MOD-06, MOD-02 mà chức năng chỉ đọc. **Chưa có** `EventInbox` / `EventOutbox` (chờ outbox ở lõi, A-55): việc nhận EV-03, EV-04, EV-08, EV-19, EV-20, EV-25, EV-27, EV-28, EV-29 qua inbox của lõi [chờ A-55].
- Quốc tịch và nội tệ là bảng `adm.Nationality` của lõi (A-58), không có tệp ở `sql-table/`.
- Việc nhận EV-24 (khách ẩn danh hoá) và EV-30 (khách được gộp) do F-07-06 xử lý, không thuộc chức năng này; chức năng chỉ tôn trọng kết quả của chúng (hồ sơ đã dọn, hồ sơ có `ErasureRequestedAt`).

## Luồng chính
**Xem danh sách** (M07-F01-VIEW; thao tác chỉ xem, không phải key)
1. Người dùng mở màn Danh sách khách: giao diện đọc ngày hệ thống D làm Từ ngày đến và Đến ngày đến; máy chủ trả trang đầu (50 dòng) gồm hồ sơ của khách sạn đang mở, KHÔNG gồm hồ sơ `IsObsolete` true và hồ sơ có `ErasureRequestedAt`; dòng thiếu khách đứng đầu, rồi `ArrivedAt` tăng dần. Thẻ đếm quá hạn theo loại khách hiện ở đầu màn.
2. Người dùng đổi khoảng ngày đến, trạng thái, loại khách, hai công tắc Hiện hồ sơ hết hiệu lực và Chỉ hiện hồ sơ Cần huỷ khai báo, nhập ô tìm ở cột, đổi trang hoặc đổi chiều sắp xếp: máy chủ lọc, sắp, đếm và phân trang.
3. Người dùng bấm đúp dòng hoặc Xem chi tiết: hộp chi tiết chỉ đọc hiện mọi cột của hồ sơ, số phòng, mã đặt phòng, lịch sử đổi trạng thái và lô xuất gần nhất.
4. Người dùng bấm Xuất file khai báo: chuyển sang F-07-02 mang bộ lọc đang chọn; không tự xuất.

**Lập hồ sơ — key K43 (— → `KB.ChuaDu`), nhận EV-03** (hệ thống làm)
1. MOD-06 Check-in phòng-đơn rồi phát EV-03 vào hộp thư sự kiện trong giao dịch của mình (mang `ActualCheckInTime`, `BatchId` nếu thuộc lô). MOD-07 nhận không đồng bộ sau commit; lỗi ở MOD-07 không làm lỗi lệnh Check-in của MOD-06.
2. MOD-07 kiểm `EventId` (đã xử lý thì bỏ qua) và phong bì (thiếu mã phòng-đơn hoặc thời điểm phát thì không làm mới), rồi gom các sự kiện chưa xử lý cùng `BatchId` thành một nhóm.
3. Chạy bước làm mới chung (mục dưới) cho phòng-đơn của nhóm: mỗi khách trong danh sách khách của phòng-đơn có một hồ sơ; phòng-đơn chưa có khách có đúng một dòng thiếu khách.
4. Hồ sơ mới có `ContentVersion` 1, `DeadlineBasisAt` bằng `ArrivedAt`, `Status` theo quy tắc ở mục Quy tắc nghiệp vụ; ghi một dòng `StayDeclarationHistory` (`FromStatus` trống, `Trigger` `EV-03`).

**Làm mới — key K44 (`KB.ChuaDu` ↔ `KB.SanSang`, `KB.Loi` → `KB.ChuaDu`, `KB.DaXuat` → `KB.SanSang`, `KB.DaKhaiBao` → `KB.ChuaDu`)** (hệ thống làm; Lễ tân có nút Làm mới)
1. Điểm khởi phát: EV-04, EV-08, EV-19 (kể cả loại `DOI_NO_ID_DOCUMENT`), EV-20, EV-27, EV-28, EV-29, hoặc Lễ tân bấm Làm mới dữ liệu. Với EV-29 máy chủ tìm mọi hồ sơ có `CustomerId` bằng mã khách trong phong bì và `HotelId` bằng `HotelId` của phong bì, chưa đóng băng, rồi làm mới từng phòng-đơn của chúng.
2. Máy chủ đọc phòng-đơn (trạng thái, `RoomId`, `ActualCheckInTime`, `ActualCheckOutTime`, `StatusDateSystem`), danh sách khách trong phòng kèm `CheckOutTime` riêng và cờ `NoIdDocument` (một lần cho cả nhóm), lấy khoá chia sẻ `Customer` của các khách theo mã tăng dần rồi đọc khách theo lô tối đa 100 mã kèm `HotelId` của phòng-đơn, tra quốc tịch theo `Id`.
3. Với từng khách ghi nội dung khai báo và `MissingCodes`; cột nội dung khác giá trị đã lưu thì `ContentVersion` tăng 1; đánh giá `Status` theo các quy tắc K44; mỗi lần đổi `Status` ghi một dòng lịch sử.
4. Cả nhóm ghi trong MỘT giao dịch (TX-17), khoá chia sẻ `Customer` giữ tới commit; lỗi đọc hoặc ghi thì không ghi gì và sự kiện được giao lại.

**Nút Làm mới dữ liệu** (M07-F01-REFRESH; Lễ tân bấm, chạy bước làm mới của K44)
1. Người dùng chọn khoảng ngày đến (tối đa 31 ngày) rồi bấm Làm mới dữ liệu.
2. Máy chủ đọc phòng-đơn của khách sạn có `Status` Checkin hoặc Checkout mà khoảng [ngày nhận, ngày trả] giao khoảng ngày đến (phân trang), chạy bước làm mới lần lượt theo từng đơn (mọi phòng-đơn của một đơn là một nhóm, một giao dịch TX-17); nhóm lỗi ghi mã và bỏ qua, nhóm khác tiếp tục.
3. Giao diện hiện kết quả: số hồ sơ mới, số hồ sơ cập nhật, số hồ sơ hết hiệu lực, số phòng-đơn lỗi, rồi nạp lại danh sách; lõi ghi một dòng nhật ký thao tác.

**Nhận EV-25 (hoàn tác Check-in) — không phải key**
1. Máy chủ đọc lại phòng-đơn: vẫn hoặc lại thuộc tập Checkin, Checkout thì chỉ làm mới.
2. Không thuộc tập: hồ sơ chưa Đã khai báo (kể cả dòng thiếu khách) đặt `IsObsolete` true, giữ `Status`, ghi lịch sử `EV-25`; hồ sơ Đã khai báo giữ nguyên, ghi `CheckinRevertedAt` và thêm tiền tố "Cần huỷ khai báo; " vào `Note`, ghi lịch sử `EV-25`.

**Kiểm GATE-06 khi sửa ngày hệ thống và công bố VW-15 (chỉ đọc)**
1. MOD-11 gọi kiểm đã đăng ký của MOD-07 với `HotelId` và `FromDate`: máy chủ đếm hồ sơ `IsObsolete` false có ngày đồng hồ của `ArrivedAt` không nhỏ hơn `FromDate`; lớn hơn 0 thì trả vướng Chặn `KHAI_BAO_CO_DU_LIEU` kèm tối đa 200 dòng nhóm theo đơn và đường dẫn tới màn này lọc từ `FromDate`.
2. MOD-15 đọc VW-15: các cột công bố, không kèm họ tên hay số giấy tờ.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-07-01-1 | K43 `— → KB.ChuaDu`: khi nhận EV-03 (phòng-đơn Check-in) hệ thống lập hồ sơ cho từng khách và dòng thiếu khách của phòng-đơn; tác nhân Hệ thống, tình trạng `he-thong`, hành động nhật ký "—", quyền "—" ở §3; hồ sơ nào đủ dữ liệu ngay từ đầu đi thẳng vào `KB.SanSang` theo R-07-01-18 (SRS lệch tệp luồng, xem R-07-01-24 và Còn mở). | 16_NEW_BusinessFlow §3 K43, A-34, A-35, BR-M07-019 |
| R-07-01-2 | K44 gom MỌI chuyển trạng thái do dữ liệu khách đổi: `KB.ChuaDu → KB.SanSang`, `KB.SanSang → KB.ChuaDu`, `KB.Loi → KB.ChuaDu`, `KB.DaXuat → KB.SanSang`, `KB.DaKhaiBao → KB.ChuaDu`; tác nhân Hệ thống, hành động nhật ký "—", quyền "—" ở §3; một lần làm mới có thể đi qua hai trạng thái liên tiếp, mỗi lần đổi một dòng lịch sử. | 16_NEW_BusinessFlow §3 K44, A-35, BR-M07-017 |
| R-07-01-3 | Mọi lệnh và truy vấn mang `HotelId`; máy chủ đối chiếu `HotelId` của hồ sơ với `HotelId` của lệnh và của phòng-đơn rồi từ chối khi sai, kể cả khi gọi thẳng API; `HotelId` của hồ sơ không đổi sau khi tạo; chỉ đọc và chỉ ghi bảng của MOD-07 trên hồ sơ cùng `HotelId`. | BR-M07-001, A-10, INV-05, INV-16 |
| R-07-01-4 | Phòng-đơn có hồ sơ khi `Status` là Checkin (3) hoặc Checkout (4); Booked, Cancel, NoShow và giá trị chưa khai nhóm không tạo hồ sơ. Phòng-đơn rời tập này thì hồ sơ chưa Đã khai báo đặt `IsObsolete` true và giữ `Status`; quay lại tập thì đặt `IsObsolete` false. | BR-M07-010, CR-11 |
| R-07-01-5 | Mỗi khách trong danh sách khách trong phòng của phòng-đơn có đúng một hồ sơ, khoá duy nhất (`HotelId`, `ReservationRoomId`, `CustomerId`); khách đã gỡ khỏi phòng (có `CheckOutTime` riêng) vẫn có hồ sơ; gán lại cùng khách không tạo hồ sơ thứ hai. | BR-M07-011, StayDeclaration.sql |
| R-07-01-6 | Khách có `IsAnonymized` true mà chưa có hồ sơ thì KHÔNG tạo hồ sơ; sau khi lấy khoá chia sẻ `Customer` máy chủ đọc lại `IsAnonymized`, true thì không ghi hay tạo hồ sơ của khách đó. | BR-M07-011, BR-M07-018 |
| R-07-01-7 | Hồ sơ chỉ trỏ tới khách cùng `HotelId`: khách mà khung nhìn khách (VW-09) không trả trong khách sạn đó thì không tạo hồ sơ, các khách khác của nhóm vẫn làm mới; máy chủ từ chối mọi lệnh ghi hồ sơ có `CustomerId` thuộc khách sạn khác, kể cả gọi thẳng API. | BR-M07-072, INV-37, D75 |
| R-07-01-8 | Phòng-đơn thuộc tập mà không có khách nào: tạo MỘT dòng thiếu khách (`CustomerId` trống, `MissingCodes` bằng `THIEU_KHACH`, `Status` `Incomplete`, `ArrivedAt` bằng `ActualCheckInTime`, trống thì `CheckInTime` của phòng-đơn, `DeadlineBasisAt` bằng `ArrivedAt`); mỗi phòng-đơn tối đa một dòng thiếu khách; dòng này vẫn có hạn và tính vào quá hạn (F-07-04) cho tới khi có khách. | BR-M07-012, CR-14, OQ-M07-031 |
| R-07-01-9 | Phòng-đơn đã có khách thì dòng thiếu khách đặt `IsObsolete` true; hồ sơ của khách đang có mà `IsObsolete` true đặt lại false; hồ sơ có `CheckinRevertedAt` đặt lại trống và gỡ chữ "Cần huỷ khai báo" khỏi `Note`; `ArrivedAt` của khách bằng của dòng thiếu khách nên hạn không dời vì gán khách muộn. | BR-M07-012, BR-M07-058 |
| R-07-01-10 | Nội dung khai báo lấy từ dữ liệu đang có, KHÔNG tin payload sự kiện: `FullName`, `NationalityId`, `IdentificationCard`, `IdentificationType`, `IdDocRevision` đọc từ khách (VW-09, kèm `HotelId` của hồ sơ); `NoIdDocument` từ khách trong phòng (VW-21); `NationalityCode` từ quốc tịch (VW-10); `RoomId` từ phòng-đơn (VW-03). Sự kiện chỉ cho biết phòng-đơn hoặc khách nào cần làm mới. | BR-M07-007, BR-M07-013, BR-M07-087 |
| R-07-01-11 | `ArrivedAt` của MỌI khách và của dòng thiếu khách là `ActualCheckInTime` của phòng-đơn (trống, dữ liệu cũ, thì `CheckInTime` của phòng-đơn); KHÔNG lấy `CheckInTime` riêng của khách hay giờ nhận dự kiến khi đã có giờ thực. Ngày đến là ngày đồng hồ của `ArrivedAt`, không phải ngày hệ thống; mọi so sánh giờ dùng UTC+7. | BR-M07-003, BR-M07-013, CR-14, GAP-36 |
| R-07-01-12 | `DepartedOn` là ngày của `CheckOutTime` riêng của khách; trống mà phòng-đơn đã Checkout thì lấy `StatusDateSystem` của phòng-đơn; phòng-đơn đang Checkin thì trống. | BR-M07-013 |
| R-07-01-13 | `MissingCodes` do bộ chuyển đổi định dạng định nghĩa; bộ mặc định có năm mã: `THIEU_KHACH` (R-07-01-8); `THIEU_GIAY_TO` khi số giấy tờ của khách trống (kể cả khách tick Không có giấy tờ, trừ khách được miễn theo R-07-01-26); `THIEU_LOAI_GIAY_TO` khi có số giấy tờ mà loại trống (khi đó không sinh thêm `THIEU_GIAY_TO`); `THIEU_NGAY_DEN` khi không có giờ đến nào theo R-07-01-11; `QUOC_TICH_KHONG_TRA_DUOC` khi tra quốc tịch theo `NationalityId` không trả bản ghi (quốc tịch Ngừng sử dụng vẫn tra được). `MissingCodes` rỗng nghĩa là dữ liệu đủ; họ tên luôn có vì bắt buộc ở khách. | BR-M07-014, BR-M07-088, BR-M07-028, OQ-M07-001 |
| R-07-01-14 | Lỗi đọc quốc tịch hoặc khách làm cả lần làm mới lỗi: không ghi gì, không sinh mã thiếu, sự kiện được giao lại; ở nút Làm mới thì nhóm lỗi được ghi mã và bỏ qua. | BR-M07-014, BR-M07-007, BR-M07-100 |
| R-07-01-15 | `GuestKind` (không lưu) tính từ quốc tịch của khách: 0 Việt Nam khi quốc tịch là nội tệ (`IsMainCurrency`, A-15; SRS ghi `IsDomestic`), 1 Nước ngoài, trống khi không tra được quốc tịch; KHÔNG so mã quốc tịch với danh sách mã; đổi cờ ở danh mục có hiệu lực ở lần truy vấn kế tiếp, không đổi `Status` hay `ContentVersion`. | BR-M07-015, A-15, 16_NEW_BusinessFlow §6 |
| R-07-01-16 | Nội dung khai báo mặc định gồm năm cột `FullName`, `NationalityId`, số giấy tờ, `IdentificationType`, `ArrivedAt`, so TRỰC TIẾP với cột đã lưu (số giấy tờ lưu nguyên văn); khác thì `ContentVersion` tăng 1 (một lần mỗi lần làm mới), không đổi thì không tăng; KHÔNG so `IdDocRevision`; hồ sơ cũ có `IdDocRevision` trống thì lần làm mới đầu chỉ ghi `IdDocRevision`. | BR-M07-016, OQ-M07-001, CR-14 |
| R-07-01-17 | `RoomId`, `DepartedOn`, `NoIdDocument` được cập nhật để hiển thị nhưng KHÔNG làm `ContentVersion` tăng; đổi phòng và Check-out không đưa hồ sơ Đã khai báo về Chưa đủ, trừ khi bộ chuyển đổi khai số phòng hoặc ngày đi là có trong file; đổi `Birthday` chỉ đánh giá lại `MissingCodes`. | BR-M07-016, OQ-M07-001, OQ-M07-002 |
| R-07-01-18 | Trạng thái hồ sơ mới tạo: `ContentVersion` 1, `DeadlineBasisAt` bằng `ArrivedAt`; `MissingCodes` rỗng thì `Status` `Ready` (`KB.SanSang`) ngay, ngược lại `Incomplete` (`KB.ChuaDu`); ghi lịch sử với `FromStatus` trống. | BR-M07-017, LF-M07-02 bước 1 |
| R-07-01-19 | `KB.ChuaDu` mà `MissingCodes` rỗng thì chuyển `KB.SanSang`; `KB.SanSang` mà `MissingCodes` không rỗng (khách đổi hoặc gỡ giấy tờ, thiếu lại ngày đến) thì chuyển `KB.ChuaDu`. | BR-M07-017, LF-M07-02 bước 2, 3 |
| R-07-01-20 | `KB.DaXuat` mà `ContentVersion` lớn hơn `ExportedContentVersion` (dữ liệu khách đổi trước khi xác nhận) thì chuyển `KB.SanSang` để xuất lại, rồi áp R-07-01-19 trong cùng lần làm mới; `KB.DaXuat` mà dữ liệu không đổi giữ nguyên. | BR-M07-017, LF-M07-02 bước 5 |
| R-07-01-21 | `KB.DaKhaiBao` mà `ContentVersion` lớn hơn `DeclaredContentVersion` (khách đổi họ tên, quốc tịch, số giấy tờ, loại giấy tờ hoặc ngày đến sau lần khai báo) thì chuyển `KB.ChuaDu`, đặt `DeadlineBasisAt` bằng thời điểm làm mới phát hiện thay đổi, rồi áp R-07-01-19 trong cùng lần (hai dòng lịch sử); đổi phòng và Check-out không thuộc trường hợp này. | BR-M07-017, LF-M07-02 bước 4, OQ-M07-002 |
| R-07-01-22 | `KB.Loi`: `MissingCodes` không rỗng thì chuyển `KB.ChuaDu` và xoá `ErrorCode`, `ErrorMessage` (mã lỗi giữ ở `Detail` của lịch sử); `MissingCodes` rỗng thì giữ `KB.Loi` cho tới khi người dùng Thử lại (F-07-03). | BR-M07-017, LF-M07-02 bước 6 |
| R-07-01-23 | Mỗi lần đổi `Status` ghi MỘT dòng `StayDeclarationHistory` (`FromStatus`, `ToStatus`, `Trigger` là mã sự kiện `EV-03`…`EV-29` hoặc `REFRESH`, người thực hiện, `Detail` chỉ chứa mã); `Status` không đổi thì không ghi dòng, trừ dòng `EV-25` của R-07-01-32. Sự kiện thiếu người thực hiện thì `CreatedUser` bằng 0 (Hệ thống, A-59). | BR-M07-002, BR-M07-007, A-59 |
| R-07-01-24 | SRS lệch tệp luồng: tệp luồng §3 ghi K43 chỉ `— → KB.ChuaDu`, còn LF-M07-02 bước 1 cho hồ sơ mới đủ dữ liệu vào thẳng `KB.SanSang`; chức năng theo SRS (R-07-01-18) và đề nghị dev sửa K43 ở tệp luồng trước khi sinh mã (luật E4). | BR-M07-017, A-35 [AI đề xuất] |
| R-07-01-25 | Làm mới một nhóm phòng-đơn là MỘT giao dịch (TX-17): nhóm là một phòng-đơn (sự kiện đơn lẻ), mọi phòng-đơn có sự kiện chưa xử lý cùng `BatchId` khác trống (kết quả bằng chạy lần lượt từng sự kiện), hoặc mọi phòng-đơn của một đơn (nút Làm mới, tối đa CF-10 phòng-đơn); khoá chia sẻ `Customer` lấy theo mã tăng dần và giữ tới commit; hai lần làm mới cùng hồ sơ chạy lần lượt nhờ khoá hàng. | BR-M07-061, BR-M07-006, BR-M07-018, TX-17, XF-26 |
| R-07-01-26 | Miễn số giấy tờ theo tuổi: áp cho khách trong phòng có `NoIdDocument` true và chưa có số giấy tờ; tuổi là số năm tròn từ `Birthday` tới ngày đến (ngày đồng hồ UTC+7 của `ArrivedAt`); nhỏ hơn `NoIdAgeThreshold` (mặc định 12) thì không sinh `THIEU_GIAY_TO` và `THIEU_LOAI_GIAY_TO`, hồ sơ có thể `KB.SanSang`; không có ngày sinh hoặc từ ngưỡng trở lên thì giữ `THIEU_GIAY_TO`; khách không tick giữ `THIEU_GIAY_TO`; khách đã có số giấy tờ thì ô tick không còn tác dụng. | BR-M07-089, BR-M07-094, CF-47, OQ-M07-007 |
| R-07-01-27 | `Birthday` chỉ đọc trong bộ nhớ của lần làm mới, KHÔNG lưu vào hồ sơ; hồ sơ được miễn không đọc số giấy tờ ở khung nhìn số giấy tờ (VW-18) vì không có số; đổi `NoIdAgeThreshold` chỉ có hiệu lực với hồ sơ làm mới sau đó, không đổi hồ sơ đã đánh giá. | BR-M07-094, BR-M07-027 |
| R-07-01-28 | EV-19 loại `DOI_NO_ID_DOCUMENT` (bật hoặc tắt cờ Không có giấy tờ sau Check-in): cờ của hồ sơ lấy từ khách trong phòng lúc làm mới, KHÔNG lấy từ phong bì (sự kiện giao lại hoặc đến muộn không đưa cờ về giá trị cũ); `MissingCodes` được đánh giá lại ngay; cờ không thuộc nội dung khai báo nên `ContentVersion` không tăng, hồ sơ `KB.DaXuat` và `KB.DaKhaiBao` giữ `Status`, không có dòng lịch sử khi `Status` không đổi. | BR-M07-097, BR-M07-089, OQ-M07-032 |
| R-07-01-29 | EV-29 (giấy tờ khách được sửa): tìm hồ sơ theo (`CustomerId`, `HotelId` của phong bì) chưa đóng băng và làm mới từng phòng-đơn; phong bì không mang số giấy tờ, số mới đọc lại từ khách; `ChangedFields` chỉ gồm `Birthday` thì `ContentVersion` KHÔNG tăng và chỉ đánh giá lại `MissingCodes`; lịch sử ghi `Trigger` `EV-29`. | BR-M07-060, BR-M07-016, BR-M07-094, D75 |
| R-07-01-30 | EV-27 (hoàn tác Check-out): phòng-đơn về Checkin, `DepartedOn` trở về theo `CheckOutTime` riêng của khách, hồ sơ giữ `Status`; EV-28 (hoàn tác Huỷ hoặc NoShow): phòng-đơn về Booked không thuộc tập nên không tạo hồ sơ, hồ sơ còn lại xử lý như EV-25; lịch sử ghi `EV-27` hoặc `EV-28`; MOD-07 KHÔNG chép lý do của sự kiện vào hồ sơ hay lịch sử vì lý do là văn bản tự do. | BR-M07-062, GAP-43, D32 |
| R-07-01-31 | EV-25 (hoàn tác Check-in): phòng-đơn không còn thuộc tập thì mọi hồ sơ chưa `IsObsolete` của phòng-đơn (kể cả dòng thiếu khách) ở `KB.ChuaDu`, `KB.SanSang`, `KB.DaXuat`, `KB.Loi` đặt `IsObsolete` true, giữ `Status`, ghi lịch sử `EV-25`; hồ sơ bị huỷ không còn ở danh sách mặc định, không vào lô xuất, không chặn kiểm của MOD-03; không chép lý do hoàn tác. | BR-M07-057, GAP-21, CR-12 |
| R-07-01-32 | Hồ sơ `KB.DaKhaiBao` của phòng-đơn có EV-25 được giữ: `IsObsolete` vẫn false, `Status` giữ, `CheckinRevertedAt` ghi thời điểm xử lý, `Note` thêm tiền tố "Cần huỷ khai báo; " (giữ ghi chú cũ, cắt tối đa 500 ký tự), ghi lịch sử `EV-25` với `FromStatus` trống và `ToStatus` bằng `Status`; hồ sơ này không quá hạn, không vào lô xuất, không Khai báo lại được; việc thông báo huỷ lưu trú với cơ quan công an xử lý ngoài hệ thống. | BR-M07-058, PC-9, OQ-M07-012 |
| R-07-01-33 | Sự kiện giao ít nhất một lần và xử lý lặp lại được theo `EventId` (gặp lại thì bỏ qua, không sinh hồ sơ trùng); phong bì thiếu mã đối tượng hoặc thời điểm phát thì KHÔNG làm mới, ghi một dòng lỗi vào nhật ký vận hành của nền tảng kèm `EventId` và báo đã xử lý xong; thiếu người thực hiện hoặc ngày thì vẫn làm mới, người thực hiện của dòng lịch sử để trống. Nhận qua inbox của lõi [chờ A-55]. | BR-M07-007, DC-10, CR-12, A-55 |
| R-07-01-34 | MOD-07 chỉ đọc dữ liệu khách, phòng-đơn và danh sách khách trong phòng, KHÔNG ghi `ReservationRoomCustomer`, `Customer` hay `ReservationRoom`; không tạo, sửa hay hoàn tác lô thao tác của MOD-06. | BR-M07-019, BR-M07-061 |
| R-07-01-35 | Khai báo cột của khung nhìn khách theo ba loại lời gọi, mọi lời gọi kèm `HotelId` của hồ sơ và chia lô tối đa 100 mã khách mỗi lệnh (mỗi khách chỉ đọc một lần cho cả nhóm): làm mới hồ sơ xin chín cột (`Id`, `HotelId`, `FullName`, `NationalityId`, `IdentificationType`, `IdentificationCard`, `IdDocRevision`, `IsAnonymized`, `Birthday`); lời nhắc ngày sinh xin ba cột (`Id`, `HotelId`, `Birthday`); MOD-07 KHÔNG đọc hay lưu cột ngoài danh sách (không `Phone`, `Email`, `GuestClassId`, đồng ý nhận thông báo). | BR-M07-100, BR-M07-102, D75 |
| R-07-01-36 | Hồ sơ có `IsPersonalDataCleared` true bị đóng băng: làm mới bỏ qua, danh sách hiện họ tên "ĐÃ ẨN DANH" và số giấy tờ trống, chỉ đọc. Hồ sơ `KB.DaKhaiBao` có `ErasureRequestedAt` cũng đóng băng với làm mới và KHÔNG hiện ở danh sách này, hộp chi tiết, tìm nhanh, thẻ đếm (kể cả khi bật hai công tắc), F-07-03 và F-07-04. | BR-M07-018, BR-M07-099, OQ-M07-009, OQ-M07-036 |
| R-07-01-37 | Nút Làm mới dữ liệu chạy bước làm mới cho phòng-đơn thuộc tập có khoảng [ngày nhận, ngày trả] giao khoảng ngày đến đang lọc; khoảng tối đa 31 ngày, vượt thì từ chối "Khoảng ngày đến tối đa 31 ngày"; nút khoá khi vượt 31 ngày, khi hai ô ngày trống hoặc khi đang xử lý; nút bù cho sự kiện trễ hoặc mất, không phải đường chính, và là lối sửa của kiểm đóng ngày NA-31 (F-07-04). | BR-M07-020, XF-15 |
| R-07-01-38 | Kết quả Làm mới dữ liệu gồm bốn số: hồ sơ mới, hồ sơ cập nhật, hồ sơ hết hiệu lực (`IsObsolete` true), phòng-đơn lỗi; mỗi lần bấm lõi ghi MỘT dòng nhật ký thao tác (người, `HotelId`, khoảng ngày, bốn số), không kèm họ tên hay số giấy tờ; lịch sử của hồ sơ ghi `Trigger` `REFRESH` cho hồ sơ đổi `Status`. Tên hành động nhật ký [AI đề xuất] vì K44 không khai hành động ở §3. | BR-M07-020, BR-M07-002, A-67 [AI đề xuất] |
| R-07-01-39 | Bộ lọc mặc định: Từ ngày đến và Đến ngày đến bằng ngày hệ thống (VW-01; chưa có thì trống), Trạng thái và Loại khách là Tất cả (Loại khách: Việt Nam, Nước ngoài, Chưa có khách), công tắc Hiện hồ sơ hết hiệu lực tắt (ẩn `IsObsolete` true), công tắc Chỉ hiện hồ sơ Cần huỷ khai báo tắt (bật thì chỉ hồ sơ có `CheckinRevertedAt`). Ô tìm khớp `FullName` hoặc mã đặt phòng chứa chuỗi nhập (tối đa 100 ký tự). | BR-M07-021, BR-M07-058, DC-01 |
| R-07-01-40 | Sắp xếp mặc định: dòng thiếu khách đứng đầu, rồi `ArrivedAt` tăng dần; phân trang theo DC-14 (mặc định 50 dòng, chọn 20, 50 hoặc 100); lọc, sắp xếp và đếm ở máy chủ. | BR-M07-021, DC-14 |
| R-07-01-41 | Cột hiển thị: họ tên, quốc tịch, loại khách, loại giấy tờ (tên loại; "Không có giấy tờ" khi `NoIdDocument` true và chưa có số, thêm "(dưới [N] tuổi)" khi được miễn), số giấy tờ, ngày giờ đến, ngày đi, số phòng, mã đặt phòng, trạng thái, mục còn thiếu, hạn, lần xuất gần nhất, ghi chú kèm nhãn Cần huỷ khai báo; dòng thiếu khách hiện "Chưa có khách" kèm giờ Check-in thực; hạn tính theo F-07-04. Nhãn mục thiếu: "Thiếu giấy tờ", "Thiếu loại giấy tờ", [AI đề xuất] "Chưa có khách", "Thiếu ngày đến", "Không tra được quốc tịch". | BR-M07-014, BR-M07-088, BR-M07-089, BR-M07-094, BR-M07-041 |
| R-07-01-42 | Lời nhắc nhập ngày sinh ("Nhập ngày sinh để được miễn giấy tờ (nếu dưới [N] tuổi)", [N] là `NoIdAgeThreshold`) chỉ hiện khi `NoIdDocument` true, `MissingCodes` có `THIEU_GIAY_TO` và khách chưa có ngày sinh; là nhãn tính ra mỗi lần truy vấn, KHÔNG là mã của `MissingCodes`, không đổi `Status`, hạn hay `ContentVersion`, không chặn Check-in; đọc khách theo lô cho các khách thuộc diện nhắc của trang đang xem; khung nhìn khách lỗi thì không hiện lời nhắc, các cột khác giữ nguyên. | BR-M07-101, BR-M07-094, BR-M07-100 |
| R-07-01-43 | Hộp chi tiết chỉ đọc hiện mọi cột của hồ sơ trừ `Id` và `HotelId`, số phòng (từ phòng), mã đặt phòng (từ đơn), danh sách lịch sử của hồ sơ theo thời gian giảm dần (từ trạng thái, đến trạng thái, nguyên nhân, người, thời điểm) và lô xuất gần nhất; hồ sơ thuộc R-07-01-42 hiện thêm lời nhắc nhập ngày sinh. | BR-M07-022, D90 |
| R-07-01-44 | Số giấy tờ hiện NGUYÊN VĂN, không che, ở danh sách và hộp chi tiết cho người có quyền vào màn; đó là bản chụp lúc làm mới nên có thể trễ so với khách tới khi xử lý EV-29 (cửa sổ lệch được chấp nhận); số giấy tờ KHÔNG xuất hiện trong `StayDeclarationHistory`, `StayDeclarationExport`, VW-15, nhật ký thao tác, thông điệp lỗi hay tên file. | BR-M07-004, D90, INV-22, OQ-M07-033 |
| R-07-01-45 | Dữ liệu cá nhân trong nhật ký (Q-62): các cột của hồ sơ chép dữ liệu cá nhân của khách (`FullName`, `IdentificationCard`) và hai cột văn bản tự do bị dọn cùng (`Note`, `ErrorMessage`) khi đổi thì nhật ký của lõi CHỈ ghi "Tên trường: đã đổi", KHÔNG ghi giá trị cũ hay mới; `StayDeclarationHistory.Detail` chỉ chứa mã. Hai key hệ thống K43, K44 không khai hành động nhật ký ở §3 (chỉ nút Làm mới của Lễ tân ghi một dòng thao tác, R-07-01-38). Chống lặp `EventId` chờ inbox của lõi. | Q-62, Q-05, A-67, BR-M07-002, BR-M07-004 [AI đề xuất] |
| R-07-01-46 | VW-15 công bố cho MOD-15 đúng các cột `HotelId`, `CustomerId`, `ReservationRoomId`, `ArrivedAt`, `GuestKind`, `NationalityId`, `Status`, `IsObsolete`, `DeclaredAt`, `Deadline` (tính ra, trống khi chưa xác định hạn) và `IsPersonalDataCleared`; KHÔNG công bố `FullName`, `IdentificationCard`, `Note`, `ErrorMessage`. | BR-M07-023, VW-15 |
| R-07-01-47 | Kiểm GATE-06 chỉ đăng ký cho sửa ngày hệ thống (không áp cho Mở lại ngày): đếm hồ sơ `IsObsolete` false có ngày đồng hồ UTC+7 của `ArrivedAt` không nhỏ hơn `FromDate`; hồ sơ `IsObsolete` true không tính, hồ sơ có `ErasureRequestedAt` vẫn tính; đếm lớn hơn 0 thì trả vướng mức Chặn `KHAI_BAO_CO_DU_LIEU`, thông điệp "Đã có [N] hồ sơ khai báo lưu trú mang ngày đến từ [FromDate]; không sửa được ngày hệ thống.", tối đa 200 dòng chi tiết nhóm theo đơn (mã đặt phòng, số hồ sơ, ngày đến sớm nhất; KHÔNG kèm họ tên hay số giấy tờ) và đường dẫn tới màn này lọc từ `FromDate`. | BR-M07-065, GATE-06, XF-31, OQ-M07-038 |
| R-07-01-48 | Kiểm GATE-06 viết dạng tập (một truy vấn theo khách sạn), chỉ đọc, trả lời trong CF-12 giây; kiểm lỗi hoặc quá hạn do chủ cổng tính là vướng Chặn; đếm bằng 0 thì không trả vướng. | BR-M07-065, GATE-06, CF-12 |
| R-07-01-49 | KHÔNG có nút, lệnh hay API xoá dòng hồ sơ khai báo, lô xuất hay lịch sử; hồ sơ chưa `KB.DaKhaiBao` mà nguồn không còn chỉ đặt `IsObsolete` true, hồ sơ `KB.DaKhaiBao` được giữ; dòng không bị xoá kể cả khi hết thời hạn lưu (chỉ làm trống cột cá nhân, F-07-06). | BR-M07-005, CF-25 |
| R-07-01-50 | Mã hành động SRS (`M07-F01-VIEW`, `M07-F01-REFRESH`) chỉ là cột truy vết; quyền theo `Controller/Action` ở SSO, luồng phẳng giai đoạn 1 cấp tất cả quyền cho vai trò quản trị. | A-09, D12 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khoảng ngày đến vượt 31 ngày khi bấm Làm mới | RANGE_TOO_LARGE | "Khoảng ngày đến tối đa 31 ngày"; không chạy |
| Làm mới khi hai ô ngày trống | RANGE_REQUIRED | Nút khoá kèm tooltip "Chọn khoảng ngày đến (tối đa 31 ngày)"; máy chủ từ chối, không chạy [AI đề xuất] |
| `HotelId` của lệnh lệch với hồ sơ hoặc phòng-đơn | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi, kể cả gọi thẳng API |
| Lệnh ghi hồ sơ có `CustomerId` thuộc khách sạn khác | HOTEL_MISMATCH | Từ chối, không ghi (INV-37) |
| Khách mà khung nhìn khách không trả trong khách sạn của hồ sơ | (không lỗi) | Không tạo hồ sơ khách đó; các khách khác của nhóm vẫn làm mới |
| Một lệnh đọc khách hoặc quốc tịch lỗi hoặc bị từ chối (quá 100 mã) | READ_FAILED | Cả lần làm mới lỗi, không ghi gì; sự kiện được giao lại; ở nút Làm mới nhóm lỗi tính vào số phòng-đơn lỗi |
| Phong bì sự kiện thiếu mã đối tượng hoặc thời điểm phát | ENVELOPE_INVALID | Không làm mới; ghi dòng lỗi vào nhật ký vận hành kèm `EventId`; báo đã xử lý xong |
| Sự kiện có `EventId` đã xử lý | (bỏ qua) | Không xử lý lại, không sinh hồ sơ trùng |
| Hồ sơ đã dọn hoặc có `ErasureRequestedAt` | FROZEN | Làm mới bỏ qua; danh sách hiện "ĐÃ ẨN DANH" (hồ sơ đã dọn) hoặc không hiện (có `ErasureRequestedAt`) |
| Khách `IsAnonymized` true khi đã có khoá chia sẻ | (bỏ qua) | Không ghi hay tạo hồ sơ của khách đó |
| Phòng-đơn có `Status` ngoài Checkin, Checkout | (không hồ sơ) | Không tạo hồ sơ; hồ sơ còn lại xử lý theo R-07-01-31 |
| Mở chi tiết hồ sơ không còn, có `ErasureRequestedAt` hoặc thuộc khách sạn khác | NOT_FOUND | "Dữ liệu không tồn tại" |
| Gọi xoá hồ sơ, lô hoặc lịch sử | NOT_SUPPORTED | Từ chối; không có nút hay API xoá |
| Kiểm GATE-06 lỗi hoặc quá CF-12 | (do chủ cổng ghi) | Tính là vướng Chặn |

## Phạm vi dữ liệu & quyền
- Lễ tân thấy hồ sơ của khách sạn đang mở (A-10, D13); không thấy hồ sơ khách sạn khác, hồ sơ `IsObsolete` true (trừ khi bật công tắc) và hồ sơ có `ErasureRequestedAt`. Giai đoạn 1 luồng phẳng, mọi người dùng vào được mọi khách sạn (D12).
- K43, K44 do Hệ thống làm: không quyền, không `[AuthorizePermission]` (tình trạng `he-thong`); chạy dưới ngữ cảnh của sự kiện hoặc của người bấm Làm mới.
- Quyền theo `Controller/Action` ở SSO (A-09): màn xem danh sách và hộp chi tiết là thao tác chỉ xem, tệp luồng không khai quyền cho chúng; tên [AI đề xuất] `Declaration/Index`, `Declaration/Detail`. Nút Làm mới của Lễ tân cần một quyền, tệp luồng ghi "—" cho K44 (xem Còn mở); tên [AI đề xuất] `Declaration/Refresh`. Mã truy vết SRS (không dùng làm tên quyền): `M07-F01-VIEW`, `M07-F01-REFRESH`.
- Số giấy tờ nguyên văn chỉ hiện cho người đã vào được màn; không có hành động hay lý do riêng để xem số (BR-M07-004).
- Cột công bố qua VW-15 cho MOD-15 theo R-07-01-46.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StayDeclaration` | SELECT | Mọi cột trừ `Id`, `HotelId` trong danh sách và chi tiết (lọc `HotelId`, `IsObsolete`, `ErasureRequestedAt`, ngày của `ArrivedAt`, `Status`, `CheckinRevertedAt`); `GuestKind`, `Deadline`, `BirthdayHint` tính ra khi đọc, không lưu |
| `StayDeclaration` | INSERT | `HotelId`, `ReservationId`, `ReservationRoomId`, `CustomerId` (trống ở dòng thiếu khách), `RoomId`, `FullName`, `NationalityId`, `NationalityCode`, `IdentificationCard`, `IdentificationType`, `NoIdDocument`, `ArrivedAt`, `DepartedOn`, `MissingCodes`, `IdDocRevision`, `Status`, `ContentVersion`, `DeadlineBasisAt`, `CreatedDate`, `CreatedUser` — K43 và hồ sơ mới của K44 |
| `StayDeclaration` | UPDATE | `RoomId`, `FullName`, `NationalityId`, `NationalityCode`, `IdentificationCard`, `IdentificationType`, `NoIdDocument`, `ArrivedAt`, `DepartedOn`, `MissingCodes`, `IdDocRevision`, `Status`, `ContentVersion`, `DeadlineBasisAt`, `ErrorCode`, `ErrorMessage` (xoá khi về `KB.ChuaDu`), `IsObsolete`, `CheckinRevertedAt`, `Note` (tiền tố "Cần huỷ khai báo; "), `UpdatedDate`, `UpdatedUser` — K44, EV-25, EV-27, EV-28; không DELETE |
| `StayDeclarationHistory` | INSERT | `HotelId`, `StayDeclarationId`, `FromStatus`, `ToStatus`, `Trigger`, `Detail` (chỉ mã), `CreatedDate`, `CreatedUser` — mỗi lần đổi `Status` và dòng `EV-25`; chỉ ghi thêm |
| `StayDeclarationHistory` | SELECT | `FromStatus`, `ToStatus`, `Trigger`, `CreatedDate`, `CreatedUser` — danh sách lịch sử của hộp chi tiết, mới nhất trước |
| `StayDeclarationExport` | SELECT | `Id`, `CreatedDate`, `Result` — lô xuất gần nhất (`LastExportId`) ở cột và hộp chi tiết |
| `StayDeclarationSetting` | SELECT | `DomesticCutoffTime`, `DomesticNextDayDeadlineTime`, `ForeignDeadlineHours` (cột Hạn, thẻ đếm quá hạn), `NoIdAgeThreshold` (miễn tuổi, lời nhắc ngày sinh); chưa có dòng thì dùng mặc định |
| `Customer` | SELECT | `Id`, `HotelId`, `FullName`, `NationalityId`, `IdentificationType`, `IdentificationCard`, `IdDocRevision`, `IsAnonymized`, `Birthday` (khung nhìn khách, chia lô 100 mã); khoá chia sẻ `Customer` theo mã tăng dần giữ tới commit (TX-17); không ghi |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `Status`, `RoomId`, `CheckInTime`, `ActualCheckInTime`, `ActualCheckOutTime`, `StatusDateSystem`, ngày nhận và ngày trả (khung nhìn phòng-đơn) — không ghi |
| `ReservationRoomCustomer` | SELECT | `ReservationRoomId`, `CustomerId`, `CheckOutTime`, `NoIdDocument` (khung nhìn khách trong phòng); không ghi |
| `Reservation` | SELECT | `Id`, `BookingReference` — mã đặt phòng ở danh sách, ô tìm và chi tiết; `BookingReference` không phải cột của hồ sơ |
| `Room` | SELECT | `Id`, `Code` — số phòng hiển thị |
| `Hotel` | SELECT | `MaxRoomsPerReservation` (CF-10, tối đa phòng-đơn mỗi nhóm làm mới theo đơn), `GateCheckTimeoutSeconds` (CF-12, thời hạn kiểm GATE-06) |
| `TimeSystem` | SELECT | `Date` — ngày hệ thống làm giá trị mặc định của bộ lọc ngày (VW-01) |
| `adm.Log` (lõi) | INSERT do lõi | Một dòng thao tác mỗi lần bấm Làm mới (R-07-01-38); không ghi giá trị cá nhân (R-07-01-45) |
| `adm.Nationality` (lõi, A-58) | SELECT | `Id`, `Code`, `Name`, `IsMainCurrency` — mã, tên quốc tịch và cờ nội tệ để tính `GuestKind`; không có tệp ở `sql-table/` nên không khai ở `tables:` |
| `EventInbox` (lõi) | SELECT / INSERT do lõi | Nhận biết `EventId` đã xử lý của EV-03, EV-04, EV-08, EV-19, EV-20, EV-25, EV-27, EV-28, EV-29 [chờ A-55]; PMS chưa có bảng này nên không khai ở `tables:` |

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-64] Căn cứ: loại màn, cỡ hộp, nút và thông báo lấy từ khung FE (`list`, `detail-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `detail-dialog.md`, `confirm.md`); cột, bộ lọc, nút lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F01_danh-sach-khach-can-khai-bao`); thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Điểm chung C1–C5 của danh mục (chip trạng thái, nút Lịch sử, không Xuất Excel, form dùng chung, tìm ở tiêu đề cột) chỉ áp phần phù hợp với màn nghiệp vụ chỉ đọc. Ô lọc ở cột đang ẩn, chip lọc nhanh bật / tắt và dải thẻ đếm L6 chưa kiểm qua gate của khung (ghi "chưa kiểm" ở bảng Điểm cần dev quyết).

**Màn và luồng.** M1 Danh sách khách cần khai báo (`list`), đứng ở hàng tab đầu trang chung của module (cùng F-07-02, F-07-03, F-07-04; luật U21 nên không có tiêu đề trang riêng). Bấm đúp dòng hoặc `Xem chi tiết` → M2 Hộp chi tiết hồ sơ (`detail-dialog`, `dialog-xl`, chỉ đọc, footer chỉ nút `Đóng`). Bấm `Làm mới dữ liệu` → M3 Kết quả làm mới (`confirm` kiểu thông báo, `dialog-md`, chỉ nút `Đóng`). Bấm `Xuất file khai báo` → chuyển sang màn F-07-02 mang bộ lọc. Bấm ô thẻ đếm quá hạn → chuyển sang màn F-07-04 đã lọc. **Màn xem (D11):** hồ sơ nhiều hơn 30 trường (tiêu chí a), người dùng chủ yếu đối chiếu (b) và hộp được mở từ nơi khác (f: đường dẫn của kiểm đóng ngày); SRS đã nêu rõ hộp Xem chi tiết (BR-M07-022) nên đây là M2, không đề xuất thêm màn nào khác.

**M1 — Danh sách khách cần khai báo.**
- Đầu trang: hàng tab của module; bên phải cùng hàng hai nút chính `Làm mới dữ liệu` (`pageBtn` biểu tượng làm mới) và `Xuất file khai báo`, còn lại vào menu ⋮ (`Cấu hình cột`, trợ giúp `?` mô tả năm trạng thái và cách đọc cột Hạn).
- Dải thẻ đếm (L6, luôn hiện đủ ba ô, mặc định "0", gọi API sau khi vẽ rồi điền, tải lại giữ số cũ, lỗi giữ ô kèm "Thử lại"): "Quá hạn · Việt Nam", "Quá hạn · Nước ngoài", "Quá hạn · Chưa có khách"; bấm ô mở F-07-04 với bộ lọc Quá hạn và loại khách tương ứng. Số đếm tính toàn khách sạn theo định nghĩa quá hạn của F-07-04, không đổi theo bộ lọc của lưới.
- Hàng chip: `g-status-chips` trạng thái *Tất cả · Chưa đủ · Sẵn sàng · Đã xuất · Đã khai báo · Lỗi* (kèm số đếm qua endpoint `Count`, mặc định "Tất cả"); cụm phải hai chip lọc nhanh *Hồ sơ hết hiệu lực* (bật thì hiện cả hồ sơ `IsObsolete` true) và *Cần huỷ khai báo* (chỉ hồ sơ có `CheckinRevertedAt`), kèm nút `Xóa bộ lọc (n)` khi đang lọc.
- Lưới (STT + 7 cột hiện mặc định): STT · Họ tên (dòng phụ: mã đặt phòng; hồ sơ đã dọn "ĐÃ ẨN DANH" dòng mờ; dòng thiếu khách "Chưa có khách" kèm giờ Check-in thực) · Giấy tờ (dòng 1 số giấy tờ nguyên văn, dòng 2 loại giấy tờ hoặc nhãn "Không có giấy tờ", "Không có giấy tờ (dưới [N] tuổi)") · Loại khách (pill xám: Việt Nam, Nước ngoài, Chưa có khách; `title` là tên quốc tịch) · Ngày giờ đến (dd/MM/yyyy HH:mm) · Số phòng · Trạng thái (pill có viền: Chưa đủ cam, Sẵn sàng `info`, Đã xuất `primary`, Đã khai báo xanh lá, Lỗi đỏ; thêm nhãn nhỏ "Cần huỷ khai báo" khi có `CheckinRevertedAt`) · Mục còn thiếu (các nhãn thiếu, kèm dòng nhắc ngày sinh). Ẩn mặc định, bật ở `Cấu hình cột`: Quốc tịch, Ngày đi, Hạn, Lần xuất gần nhất (mã lô), Ghi chú. Hàng tìm ở tiêu đề cột: Họ tên (chữ, khớp họ tên hoặc mã đặt phòng), Ngày giờ đến (khoảng ngày, mặc định ngày hệ thống), Loại khách (chọn một), Số phòng (chọn), Mã đặt phòng khi bật cột. Sắp mặc định: dòng thiếu khách đầu rồi ngày đến tăng dần; phân trang 20, 50 hoặc 100 dòng (mặc định 50).
- Cột tác vụ: `Xem chi tiết` (biểu tượng); menu ⋮: `Xem chi tiết`, `Lịch sử` (nhật ký của lõi). Không có nút sửa, xoá hay xuất từng dòng.
- Trạng thái: rỗng chưa có dữ liệu: "Chưa có hồ sơ khai báo trong khoảng ngày này. Hồ sơ được lập khi khách vào phòng." kèm nút "Làm mới dữ liệu"; rỗng do lọc: câu riêng "Không có hồ sơ khớp bộ lọc" + "Xóa bộ lọc"; lỗi tải: "Thử lại". Khách sạn chưa có ngày hệ thống: hai ô ngày trống, nút Làm mới khoá kèm tooltip.

**M2 — Hộp chi tiết hồ sơ (`dialog-xl`, chỉ đọc).** Đầu hộp: tên khách (hoặc "Chưa có khách"), pill trạng thái, nút `Lịch sử` (nhật ký lõi của hồ sơ). Thân: `ct-info layout="table" [bordered]="true" columns="2"` ba nhóm: "Khai báo" (họ tên, quốc tịch, loại khách, loại giấy tờ, số giấy tờ nguyên văn, ngày giờ đến, ngày đi, số phòng, mã đặt phòng), "Trạng thái" (trạng thái, mục còn thiếu kèm lời nhắc ngày sinh, hạn, lần xuất gần nhất và thời điểm, mã lỗi, thông điệp lỗi, thời điểm khai báo, người khai báo, ghi chú kèm "Cần huỷ khai báo", hồ sơ hết hiệu lực, đã dọn dữ liệu cá nhân) và "Phiên bản" (phiên bản nội dung, phiên bản đã xuất, phiên bản đã khai báo, bản sao `IdDocRevision`); cuối thân là khối "Lịch sử đổi trạng thái" (lưới con chỉ đọc: STT, từ trạng thái, đến trạng thái, nguyên nhân, người, thời điểm; mới nhất trước). Ô rỗng hiện "—"; cờ hiện "Có" / "Không". Footer chỉ `Đóng`. Hộp chỉ đọc cả với hồ sơ đã dọn (số giấy tờ trống, tên "ĐÃ ẨN DANH").

**M3 — Kết quả làm mới (`confirm` thông báo, `dialog-md`).** Tiêu đề "Làm mới xong"; bốn số (hồ sơ mới, hồ sơ cập nhật, hồ sơ hết hiệu lực, phòng-đơn lỗi); khi có phòng-đơn lỗi thêm bảng nhỏ (Mã đặt phòng · Mã lỗi) và dòng "Hãy bấm Làm mới dữ liệu lại sau ít phút". Nút `Đóng`; đóng xong danh sách nạp lại.

**Hình phác (M1).**
```
 [Danh sách khách][Xuất file][Xác nhận & lỗi][Nhắc quá hạn] ...         [Làm mới dữ liệu] [Xuất file khai báo] [⋮]
 Quá hạn  [Việt Nam 2] [Nước ngoài 1] [Chưa có khách 0]
 (Tất cả 41) Chưa đủ 6 | Sẵn sàng 20 | Đã xuất 8 | Đã khai báo 5 | Lỗi 2     [Hồ sơ hết hiệu lực] [Cần huỷ khai báo]
 STT Họ tên            Giấy tờ                 Loại khách  Ngày giờ đến     Phòng Trạng thái   Mục còn thiếu
  1  Chưa có khách     —                       —           14/11/2026 15:30  301   Chưa đủ      Chưa có khách
     (BK-2026-00012)
  2  Nguyễn Văn A      079123456789            Việt Nam    14/11/2026 15:30  301   Sẵn sàng     —
     (BK-2026-00012)   Căn cước công dân
  3  Bé B              Không có giấy tờ        Nước ngoài  14/11/2026 16:05  302   Chưa đủ      Thiếu giấy tờ · Nhập ngày sinh …
```

**Điểm cần dev quyết** (chờ dev duyệt, Q-64)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-07-01-1 | Bốn chức năng F-07-01…04 là các màn cùng MỘT hàng tab đầu trang của module "Khai báo lưu trú" (luật U21: không `g-header` tiêu đề riêng); tập tab cuối cùng chốt ở cấp module cùng F-07-05…07 | Mỗi chức năng một mục menu riêng với `g-header` (bớt một hàng tab, thêm một hàng tiêu đề lặp tên mục) |
| UI-07-01-2 | Lọc đặt ở tiêu đề cột (luật L4): khoảng ngày đến là ô lọc của cột Ngày giờ đến, mặc định ngày hệ thống đặt bằng `initParams` (Xóa bộ lọc về "tất cả ngày", khi đó nút Làm mới khoá vì khoảng không giới hạn); Loại khách là ô lọc của cột Loại khách | Dùng `defaultTimeWindow` để Xóa bộ lọc về lại ngày hệ thống (chưa kiểm khung cho lọc khoảng ngày kiểu này); hoặc popup lọc `filter-popup` đúng chữ SRS "bộ lọc" |
| UI-07-01-3 | Hai công tắc của SRS thành hai chip lọc nhanh ở cụm phải hàng chip (L1) kèm số đếm qua `Count`; chưa kiểm khung cho chip lọc nhanh dạng bật / tắt nhiều lần | Hai công tắc trong popup lọc; hoặc hai ô lọc ở cột Trạng thái (chọn "Hết hiệu lực", "Cần huỷ khai báo") |
| UI-07-01-4 | Tám cột hiện mặc định kể cả STT; số giấy tờ nguyên văn không che, gộp với loại giấy tờ trong một cột (D90, BR-M07-004); Hạn, Ngày đi, Quốc tịch, Lần xuất gần nhất, Ghi chú ẩn mặc định | Hạn thay Số phòng ở cột hiện mặc định (cần thấy hạn ngay ở danh sách); tách Số giấy tờ và Loại giấy tờ hai cột (vượt trần 8); che một phần số khi hiển thị (trái D90) |
| UI-07-01-5 | Dải thẻ đếm quá hạn ba ô theo L6 (mặc định "0", không đổi bố cục khi tải); số 0 trước khi tải xong có thể làm lễ tân tưởng không có hồ sơ quá hạn nên ô mờ nhẹ và `aria-busy` khi đang tải; bấm ô mở F-07-04 | Đánh `STAT-NA` và hiện "—" khi đang tải (đúng nghĩa nguy hiểm của số 0 nhưng khung nhảy); bỏ dải, chỉ giữ liên kết "Nhắc quá hạn" ở hàng tab |
| UI-07-01-6 | Hộp chi tiết `dialog-xl` chỉ đọc, footer `Đóng`; lịch sử đổi trạng thái là khối ở cuối thân hộp (đúng chữ BR-M07-022); nút `Lịch sử` ở đầu hộp mở nhật ký của lõi | Nút «Dòng thời gian» ở đầu hộp mở hộp chồng (đúng D1 của khung, hộp gọn hơn); `dialog-fullscreen` không footer (hộp quá lớn so với nhu cầu đọc) |
| UI-07-01-7 | Làm mới dữ liệu là nút ở `pageActions`; kết quả hiện hộp thông báo M3 (bốn số và danh sách phòng-đơn lỗi) | Toast bốn số và chỉ mở hộp khi có lỗi (ít thao tác hơn, dễ bỏ sót phòng-đơn lỗi); `BulkResultDialog` của lõi (có thanh phần trăm và "Thử lại N lỗi", chưa kiểm có hiện mã đặt phòng) |
| UI-07-01-8 | Không có Xuất Excel, Nhập Excel hay Xoá hàng loạt ở màn này: SRS "Không làm" gửi dữ liệu ra ngoài ở chức năng này và xuất danh sách giao cơ quan công an là F-07-07; chuẩn `list` đòi Xuất Excel nên cần dev duyệt ngoại lệ (`listStandard.exclude`) | Thêm Xuất Excel (ngoài SRS, đưa số giấy tờ nguyên văn ra tệp); thêm Xoá (trái BR-M07-005) |
| UI-07-01-9 | Bấm đúp mở được cả hồ sơ đã dọn (chỉ đọc); hồ sơ có `ErasureRequestedAt` không có trong danh sách nên không có dòng để bấm | Khoá bấm đúp ở hồ sơ đã dọn (đúng chữ "chỉ đọc" nhưng không xem được lịch sử) |
| UI-07-01-10 | Nhãn "Cần huỷ khai báo" là nhãn nhỏ cạnh pill Trạng thái (không thêm cột Ghi chú mặc định); lời nhắc ngày sinh là dòng chữ phụ xám ở ô Mục còn thiếu | Cột Ghi chú riêng hiện mặc định (vượt trần 8); đưa lời nhắc ngày sinh vào `title` (không thấy khi không rê chuột) |

## Còn mở
- Giao diện: chờ dev duyệt, câu **Q-64** (đợt 3 MOD-07); điểm khung FE chưa kiểm: lọc khoảng ngày bằng `initParams`, chip lọc nhanh bật / tắt, dải thẻ đếm L6 (UI-07-01-2, -3, -5).
- **Tệp luồng lệch SRS (cần dev quyết, chưa sửa):** (1) K43 chỉ ghi `— → KB.ChuaDu` còn LF-M07-02 bước 1 cho hồ sơ mới đủ dữ liệu vào thẳng `KB.SanSang`; đang theo SRS (R-07-01-18, R-07-01-24); nếu giữ tệp luồng thì phải tạo hồ sơ ở `KB.ChuaDu` rồi đổi ngay sang `KB.SanSang` bằng K44. (2) K44 ghi quyền "—" và tác nhân Hệ thống nhưng SRS có nút Làm mới (`M07-F01-REFRESH`) cho Lễ tân; đang đề xuất quyền `Declaration/Refresh` [AI đề xuất]; cần thêm quyền vào tệp luồng hoặc coi nút là không cần quyền riêng. (3) Tệp luồng mục 2.6 liên kết `F-07-03-xac-nhan-xu-ly-loi-va-khai-bao-lai.md` khác tên tệp thật của chức năng F-07-03 (`F-07-03-xac-nhan-da-khai-bao-xu-ly-loi-va-khai.md`).
- **OQ-M07-001** (định dạng file của cổng, chưa có lược đồ): ảnh hưởng cột nội dung khai báo (`ContentVersion`, R-07-01-16, R-07-01-17) và bộ mã `MissingCodes` (R-07-01-13); đang dùng bộ chuyển đổi mặc định chạy thử với năm cột; số phòng và ngày đi không thuộc nội dung nên đổi chúng không đưa hồ sơ Đã khai báo về Chưa đủ.
- **OQ-M07-002** (PC-3): có phải khai báo lại khi đổi phòng hoặc Check-out sớm; đang dùng: không, hạn của phần khai báo lại tính từ thời điểm làm mới phát hiện thay đổi.
- **OQ-M07-007** (PC-1, PC-2): khách không giấy tờ và trẻ em; đang dùng ngưỡng tuổi `NoIdAgeThreshold` mặc định 12 theo ngày sinh, không có ngày sinh hoặc từ ngưỡng thì giữ Chưa đủ.
- **OQ-M07-009**, **OQ-M07-036** (PC-4 câu (e), (f)): hồ sơ `KB.DaKhaiBao` của khách yêu cầu xoá giữ nguyên văn tới hết CF-25 nhưng ẩn khỏi ba màn thường; việc cơ quan có thẩm quyền xem nội dung đó xử lý ngoài phần mềm (D85); danh sách cột phải dọn chờ pháp chế.
- **OQ-M07-012** (PC-9): hồ sơ đã khai báo mà Check-in bị hoàn tác chỉ được giữ kèm ghi chú "Cần huỷ khai báo", MOD-07 không có chức năng huỷ khai báo đã nộp.
- **OQ-M07-031**: dòng thiếu khách giữ làm lưới an toàn có chủ đích; chờ MOD-06 trả lời có cho gỡ khách cuối cùng khỏi phòng-đơn đang Checkin hay không.
- **OQ-M07-032**: tắt cờ Không có giấy tờ ở hồ sơ đã Đã xuất hoặc Đã khai báo mà chưa nhập số giấy tờ thì hồ sơ giữ `Status`; chờ pháp chế.
- **OQ-M07-033** và **Q-05** (liên quan Q-62): số giấy tờ lưu nguyên văn (D90) trong hồ sơ tới hết CF-25; nhật ký của lõi chỉ ghi "Tên trường: đã đổi" cho cột cá nhân của hồ sơ nên không giữ giá trị cũ (R-07-01-45); lệch cách ghi nguyên văn của SRS ở nhật ký, chờ pháp chế.
- **OQ-M07-038**: kiểm GATE-06 vẫn đếm hồ sơ có `ErasureRequestedAt` dù không hiện ở màn này; chấp nhận có điều kiện vì sửa ngày hệ thống chỉ dùng khi chưa có dữ liệu nghiệp vụ.
- Chưa có `EventInbox` của lõi (A-55): việc nhận và chống lặp `EventId` của chín loại sự kiện chờ thiết kế outbox / inbox ở lõi.
- Tên hành động nhật ký của nút Làm mới, tên quyền `Declaration/Index`, `Declaration/Detail`, `Declaration/Refresh` và tên mã lỗi là [AI đề xuất], chốt ở GĐ 6.
