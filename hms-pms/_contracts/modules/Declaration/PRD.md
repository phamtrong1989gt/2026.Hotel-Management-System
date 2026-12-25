---
bmad_artifact: PRD
module: Declaration
modulePrefix: App
moduleName: Main
version: 1
status: reviewed
source: prep-prompt.md (DEV CHỐT 1–7, A-120) · _plan/prompts/37-Declaration.md · features F-07-01, 02, 03, 04, 06, 07
---

# PRD — Declaration (Khai báo lưu trú)

> Ráp bởi pt-dev (gen-module #37, lượt 1 spec + be). Quy tắc nghiệp vụ CHUẨN nằm ở `_architecture/features/F-07-0n-*.md` (mã `R-07-0n-*`) — PRD chỉ trích mã, không chép lại. Quyết định của dev: `_session/decisions.md` #1–#7; mặc định AI: #8–#16.

## §0 Tóm tắt
Lễ tân xem danh sách khách đã đến (theo giờ Check-in thực) cần khai báo lưu trú với cơ quan công an, xuất FILE khai báo (không gửi cổng), xác nhận đã khai báo / báo lỗi / thử lại / khai báo lại, xem nhắc quá hạn, xem ba thẻ dữ liệu cá nhân và in / xuất danh sách khách lưu trú giao công an. Một hồ sơ (`StayDeclaration`) mỗi (phòng-đơn, khách), cộng một dòng «thiếu khách»; máy trạng thái SM-07 `KB.ChuaDu 0 · KB.SanSang 1 · KB.DaXuat 2 · KB.DaKhaiBao 3 · KB.Loi 4`.

## §1 Mục đích
- F-07-01: lập / làm mới hồ sơ từ dữ liệu phòng-đơn + khách (K43, K44), danh sách + chi tiết + lịch sử.
- F-07-02: xuất file theo bộ chuyển đổi (K45), lô ≤ 500, tải file trong hạn.
- F-07-03: Xác nhận (K46), Báo lỗi (K47), Thử lại (K48), Khai báo lại (K49).
- F-07-04: hạn + quá hạn tính khi truy vấn; thẻ đếm; NA-05 / NA-31 ở GATE-05.
- F-07-06: CHỖ CẮM ẩn danh / gộp khách (DEV CHỐT 3) + ba thẻ chỉ đọc (Đã dọn · Chờ dọn · Hết thời hạn lưu).
- F-07-07: danh sách khách lưu trú (xem · Xuất Excel · In), có nhật ký, không lưu tệp.

## §2 Thuộc tính lược đồ (vocabulary)
- audit: AUD4 ở `StayDeclaration`; AUD2 (CreatedDate, CreatedUser) ở `StayDeclarationHistory`, `StayDeclarationExport` (A-59).
- naturalKey: (HotelId, ReservationRoomId, CustomerId) — chỉ mục duy nhất, CustomerId NULL = dòng thiếu khách (R-07-01-5, R-07-01-8).
- permission: `Declaration/Index · Detail · Export · Confirm · Redeclare · ReportError · Retry` (DEV CHỐT 5); permission_registry = sso.
- volume: medium (mỗi khách mỗi lượt ở một dòng); crud: KHÔNG Create / Edit / Delete trực tiếp (R-07-01-49).
- hotelScope: THEO KHÁCH SẠN (H1, A-84) — mọi entity cài `IHotelScoped`, repository kế thừa `HotelScopedRepository`.

## §3 SQL
Đọc tại chỗ (không dán): `_architecture/sql-table/StayDeclaration.sql`, `StayDeclarationHistory.sql`, `StayDeclarationExport.sql`; chỉ đọc: `Customer`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `Room`, `Hotel`, `StayDeclarationSetting`, `TimeSystem`; ghi nền tảng `CommandRequest`.

## §4 Cây entity
```
StayDeclaration (root, IHotelScoped — model + repository ĐÃ CÓ từ #11, dùng nguyên + thêm truy vấn)
├── StayDeclarationHistory (con 1-N, CHỈ GHI THÊM; AUD2)            → TẠO MỚI
└── (lookup) StayDeclarationExport (lô xuất; hồ sơ trỏ qua LastExportId) → TẠO MỚI
(đọc) ReservationRoom · ReservationRoomCustomer · Customer · Reservation · Room · Hotel · StayDeclarationSetting · TimeSystem (VW-01) · Nationality (lõi)
(ghi nền tảng) CommandRequest (DC-08)
```

## §5 Chức năng
| Chức năng | Màn | Quy tắc |
|---|---|---|
| Danh sách, thẻ đếm, chip trạng thái, chi tiết, lịch sử | M1, M2 | R-07-01-36…44, R-07-04-15 |
| Làm mới dữ liệu (khoảng ngày ≤ 31) | M1, M3 | R-07-01-37, 38 · bước làm mới chung R-07-01-4…23, 25…29 |
| Xuất file (chọn ≤ 500 hoặc theo bộ lọc, cắt lô 500) · lô đã xuất · tải file | M4, M5, M6 | R-07-02-1…29 |
| Xác nhận · Báo lỗi · Thử lại · Khai báo lại (kết quả từng dòng) | M7…M11 | R-07-03-1…29 |
| Nhắc quá hạn (tình trạng hạn, thẻ đếm, phòng chưa có hồ sơ) | M12 | R-07-04-1…20 |
| Ba thẻ dữ liệu cá nhân (chỉ đọc) | M13…M15 | R-07-06-27…30 |
| Danh sách khách lưu trú (Xem, Xuất Excel, In) | M16 | R-07-07-1…35 |

## §6 Kiểm dữ liệu
Khoảng ngày Làm mới ≤ 31 ngày và bắt buộc (R-07-01-37); chọn từng dòng xuất ≤ 500 (R-07-02-4); Ghi chú ≤ 500; Lý do báo lỗi / khai báo lại bắt buộc 1–500 (R-07-03-12, 16); ô văn bản có ≥ 9 chữ số liền ⇒ cần xác nhận «không phải số giấy tờ» (R-07-03-20); `RequestId` bắt buộc ≤ 64 cho mọi lệnh ghi (R-07-02-20, R-07-03-19); F-07-07 khoảng ≤ 31 ngày, Xuất / In 1…5.000 dòng (R-07-07-11, 31).

## §7 Ma trận quyền
Index: mọi màn xem + Làm mới (decisions #8 [AI-PROPOSED]) · Detail: chi tiết + lịch sử · Export: xuất file, tải file, Xuất Excel / In danh sách khách · Confirm · ReportError · Retry · Redeclare (K46…K49).

## §8 Máy trạng thái (SM-07)
K43 `— → ChuaDu | SanSang` (R-07-01-18) · K44 `ChuaDu ↔ SanSang`, `Loi → ChuaDu`, `DaXuat → SanSang`, `DaKhaiBao → ChuaDu` (R-07-01-19…22) · K45 `SanSang → DaXuat`, `DaXuat → DaXuat`, `DaXuat → Loi` (lỗi đọc giấy tờ / tạo file) · K46 `DaXuat → DaKhaiBao` · K47 `DaXuat → Loi` · K48 `Loi → SanSang` · K49 `DaKhaiBao → SanSang`. Chi tiết: `flow.md`.

## §9 Trường hợp biên
### 9.1 Phòng-đơn chưa có khách
- Trigger: phòng-đơn Checkin không có dòng `ReservationRoomCustomer`. Detection: bước làm mới. Handling: một dòng thiếu khách `THIEU_KHACH`, có hạn chặt nhất (R-07-01-8, R-07-04-6). Confidence: cao.
### 9.2 Dữ liệu khách đổi sau khi Đã khai báo
- Trigger: họ tên / quốc tịch / số / loại giấy tờ / giờ đến đổi. Detection: `ContentVersion > DeclaredContentVersion`. Handling: về Chưa đủ, mốc hạn = lúc làm mới, rồi Sẵn sàng nếu đủ (R-07-01-21). Confidence: cao.
### 9.3 Không đọc được số giấy tờ khi xuất
- Trigger: khách đã ẩn danh / không còn số. Handling: hồ sơ `KB.Loi` `KHONG_DOC_DUOC_GIAY_TO`, hồ sơ khác của lô tiếp tục (R-07-02-8). Confidence: cao.
### 9.4 Gửi lại cùng RequestId
- Handling: trả kết quả đã lưu (`ERR-DUP`), không ghi lần hai (R-07-02-20, R-07-03-19). Confidence: cao.
### 9.5 Hồ sơ khách sạn khác (IDOR)
- Handling: repository có phạm vi ⇒ Id khách sạn khác ⇒ loại «Dữ liệu không tồn tại» / 403; không ghi (R-07-01-3, R-07-03-5). Confidence: cao.
### 9.6 Sự kiện EV-* chưa nối
- Handling: hồ sơ lập qua Làm mới và làm mới tự động trước mỗi lệnh ghi (decisions #9 [AI-PROPOSED]). Confidence: ⚠️ chờ dev.

## §10 Ghi chú
Dữ liệu cá nhân: nhật ký lõi chỉ «Tên trường: đã đổi» / mã; `CommandRequest.ResultJson` chỉ chứa mã hồ sơ + mã lý do (DEV CHỐT 4). Giờ so sánh UTC+7 = `AppClock.Now` (máy chủ chạy Local VN). RIÊNG so «bây giờ» với hạn khai báo và với giờ vào thực (quá hạn, thẻ đếm, NA-05, NA-31) dùng giờ nghiệp vụ của ngày hệ thống (`ReservationActualTimeRules.ActualNow`; R-07-04-16; Declaration #27, dev 2026-12-23).

## §11 CategoryData
Enum: `EStayDeclarationStatus` (đã có), `EStayDeclarationExportResult` (mới), `EIdentificationType` (đã có). Mã chuỗi (không enum vì giá trị dạng `EV-03`): Trigger, ErrorCode, MissingCodes — lớp hằng.

## §12 Màn hình (M1–M16; FE ở lượt 2)
| # | Màn | Loại | Action |
|---|---|---|---|
| M1 | Danh sách khách cần khai báo | list | SearchPaged, Count, GetOverdueCounts, GetFilterDefaults, Refresh |
| M2 | Chi tiết hồ sơ (dialog-xl, chỉ đọc) | detail-dialog | GetById, SearchHistory |
| M3 | Kết quả làm mới | confirm | Refresh |
| M4 | Xuất file khai báo (lưới hồ sơ + lưới lô) | list | SearchExportable, SearchExports, DownloadExport |
| M5 | Xác nhận xuất | confirm | Export |
| M6 | Kết quả xuất (dialog-lg) | detail-dialog | Export (kết quả) |
| M7 | Xác nhận đã khai báo | list | SearchProcessing |
| M8 / M9 / M10 | Hộp xác nhận / báo lỗi / khai báo lại | confirm | Confirm · ReportError · Redeclare |
| M11 | Kết quả từng dòng | detail-dialog | (kết quả lệnh) |
| M12 | Nhắc khai báo quá hạn | list | SearchOverdue, GetOverdueCounts |
| M13 / M14 / M15 | Đã dọn · Chờ dọn · Hết thời hạn lưu | list | SearchPersonalData |
| M16 | Danh sách khách lưu trú | list | SearchGuestList, ExportGuestList, PrintGuestList |

Cột trạng thái chip của M1: `status` (chọn nhiều). M7 có Retry ngay trên dòng. Màn phức tạp: HOÃN UI/UX (DEV CHỐT 7).

---
Dev verify: §5 / §12 khớp prompt 37; quyết định chờ chốt ở `_session/decisions.md` #8, #9, #11, #13. Lệnh kế: `/analyst Module:Declaration` (đã chạy trong cùng lượt pt-dev).
