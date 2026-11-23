---
id: F-02-07
name: Phòng thông nhau
module: HotelConfig
module_no: 2
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F07_phong-thong-nhau.md, doc/modules/MOD-02_cau-hinh-khach-san/01_quy-tac-chung.md, A-09, A-10, A-60, A-62, A-65, INV-16]
tables:
  - sql-table/RoomConnection.sql | doc-ghi
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Floor.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
enums: []
open: []
---

# F-02-07 — Phòng thông nhau

## Mục tiêu
Đánh dấu hai phòng thông nhau (cùng một lối đi riêng): xem các phòng thông nhau với một phòng, thêm liên kết, xoá liên kết. Module đặt phòng dùng cặp này để ưu tiên xếp phòng cho đơn đoàn hoặc gia đình, nhưng cặp KHÔNG chặn thao tác nào. Là quan hệ cấu hình giữa hai phòng (không đổi trạng thái hồ sơ, không thuộc key nào ở tệp luồng).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý khách sạn (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở (A-10) có ít nhất hai phòng; phòng đang thao tác đã có `Id` (đã lưu ở F-02-05).

## Luồng chính
**Xem danh sách** (M02-F07-VIEW)
1. Người dùng mở hộp sửa phòng (F-02-05) và xem mục Phòng thông nhau: hệ thống hiện các phòng đang thông nhau với phòng đang mở (đọc cả hai chiều của cặp), mỗi dòng nêu `Code` của phòng kia, loại phòng và tầng. Không có ô tìm nhanh và không có bộ lọc Trạng thái (bảng không có `Status`).

**Thêm** (M02-F07-ADD)
1. Người dùng bấm Thêm phòng thông nhau: hộp thoại có một ô chọn phòng; ô chỉ liệt kê phòng đang Sử dụng, cùng khách sạn, khác chính phòng đang mở, và chưa thông nhau với phòng đang mở; tìm theo mã phòng ở máy chủ.
2. Chọn một phòng rồi bấm Lưu (nút khoá khi chưa chọn phòng hoặc đang xử lý): máy chủ kiểm hai phòng cùng khách sạn, khác nhau, phòng được chọn đang Sử dụng, và cặp chưa có (theo cặp không thứ tự).
3. Có lỗi thì hiện thông báo, không ghi. Hợp lệ: ghi MỘT dòng với `RoomId` nhỏ hơn đứng trước; lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách. Một phòng có thể thông nhau với nhiều phòng.

**Xoá liên kết** (M02-F07-DELETE)
1. Người dùng bấm Xoá trên dòng liên kết: hộp thoại xác nhận.
2. Xác nhận: xoá thật dòng nối (không cần đếm tham chiếu vì không có bản ghi nào tham chiếu `RoomConnection`), lõi ghi nhật ký, nạp lại danh sách; đơn đã xếp phòng không đổi. Từ chối thì không xoá.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-07-1 | Liên kết KHÔNG định hướng: mỗi cặp hai phòng chỉ có MỘT dòng. Máy chủ ghi cặp theo thứ tự `RoomId` nhỏ hơn đứng trước (hoán đổi nếu người dùng chọn phòng có `Id` nhỏ hơn) và kiểm trùng theo cặp không thứ tự; thêm cặp đã có, kể cả thứ tự ngược, bị từ chối "Hai phòng này đã thông nhau". | BR-M02-049 |
| R-02-07-2 | Ràng buộc `CK_RoomConnection_Order` (`RoomId` < `ConnectedRoomId`) của CSDL chặn cả cặp ghi ngược thứ tự lẫn cặp nối phòng với chính nó; đây là lưới an toàn, máy chủ vẫn sắp thứ tự và kiểm trước khi ghi. Khoá chính ghép (`RoomId`, `ConnectedRoomId`) chặn cặp trùng. | BR-M02-049, BR-M02-050, A-62 |
| R-02-07-3 | Một phòng KHÔNG được thông nhau với chính nó: danh sách chọn không có phòng đang mở; lệnh nối phòng với chính nó gửi thẳng API bị từ chối. | BR-M02-050, INV-16 |
| R-02-07-4 | Hai phòng của một cặp PHẢI cùng khách sạn (và là khách sạn đang mở): máy chủ từ chối cặp có phòng của khách sạn khác (kể cả gọi thẳng API); bảng không có `HotelId`, phạm vi thừa hưởng từ `Room`. | BR-M02-002, BR-M02-003, BR-M02-050, INV-16 |
| R-02-07-5 | Khi thêm, chỉ phòng có `Status` true (đang Sử dụng) được chọn làm phòng thông nhau; phòng Ngừng sử dụng không có trong danh sách chọn và bị máy chủ từ chối. Một phòng có thể thông nhau với nhiều phòng. | BR-M02-051 |
| R-02-07-6 | Phòng thông nhau chỉ là thông tin ưu tiên khi xếp phòng cho đơn đoàn (XF-02 bước 6): KHÔNG chặn thao tác nào, thiếu hay có cặp đều không chặn việc xếp phòng. | BR-M02-052 |
| R-02-07-7 | Xoá liên kết là xoá thật dòng nối sau khi người dùng xác nhận; không đếm tham chiếu (luôn bằng 0); việc xoá không đổi đơn đã xếp phòng. Khi xoá thật một phòng ở F-02-05, các dòng nối của phòng bị xoá cùng. | BR-M02-052, BR-M02-011 |
| R-02-07-8 | Không có thao tác sửa: cặp chỉ thêm và xoá; không dùng luồng sửa bản ghi. | BR-M02-049 (LF-M02-03 không áp dụng) |
| R-02-07-9 | Đọc phòng thông nhau của phòng X phải tra cả hai chiều (`RoomId` = X hoặc `ConnectedRoomId` = X), vì mỗi cặp chỉ ghi một dòng. Cột công bố qua VW-07: `RoomId`, `ConnectedRoomId`. | 05_du-lieu, VW-07 [AI đề xuất cách đọc hai chiều] |
| R-02-07-10 | Bảng là bảng nối thuần: không có `Id`, không có `HotelId`, không có cột kiểm toán; mỗi thao tác thêm, xoá vẫn sinh nhật ký thao tác do lõi ghi cùng giao dịch. | BR-M02-013, BR-M02-004 |
| R-02-07-11 | Danh sách chọn phòng của hộp Thêm phân trang, tìm theo mã và đếm ở máy chủ (DC-14, mặc định 50 dòng, tối đa 100), không có truy vấn trả toàn bộ phòng của khách sạn. | DC-14, BR-M02-098 [AI đề xuất áp cho ô chọn] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Cặp đã có (kể cả thứ tự ngược) | DUPLICATE | "Hai phòng này đã thông nhau", không ghi |
| Nối phòng với chính nó | SELF_CONNECT | Từ chối, không ghi [AI đề xuất câu chữ: "Một phòng không thể thông nhau với chính nó"] |
| Phòng kia thuộc khách sạn khác hoặc không tồn tại | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Phòng kia đã Ngừng sử dụng | ROOM_INACTIVE | Từ chối, không ghi [AI đề xuất câu chữ: "Chỉ chọn được phòng đang sử dụng"] |
| Chưa chọn phòng | REQUIRED | Nút Lưu khoá |
| Xoá liên kết không còn (đã bị xoá bởi người khác) | NOT_FOUND | "Dữ liệu không tồn tại"; nạp lại danh sách |

## Phạm vi dữ liệu & quyền
- Quản lý khách sạn xem và sửa liên kết của mọi phòng thuộc khách sạn đang mở; không thấy phòng của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F07-VIEW, -ADD, -DELETE. Khối này nằm trong hộp sửa phòng của F-02-05 (Quản trị viên) nhưng nút Thêm và Xoá hiện theo quyền của chức năng này.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `RoomConnection` | SELECT | `RoomId`, `ConnectedRoomId` — các cặp có phòng đang mở ở một trong hai cột |
| `RoomConnection` | INSERT | `RoomId` (nhỏ hơn), `ConnectedRoomId` (lớn hơn) |
| `RoomConnection` | DELETE | một dòng theo (`RoomId`, `ConnectedRoomId`) |
| `Room` | SELECT | `Id`, `HotelId`, `Code`, `RoomTypeId`, `FloorId`, `Status` — kiểm phòng cùng khách sạn, đang Sử dụng; hiện `Code`, loại phòng, tầng của phòng kia |
| `RoomType` | SELECT | `Id`, `Name` — tên loại phòng của phòng kia để hiển thị (không ghi) |
| `Floor` | SELECT | `Id`, `ZoneId`, `Name` — tên tầng của phòng kia để hiển thị (không ghi) |
| `Zone` | SELECT | `Id`, `Name` — tên khu vực cho cột Khu vực của lưới ở mục Giao diện (không ghi) |

Không phát sự kiện. Loại phòng và tầng hiện ở cột là tên đọc từ `RoomType`, `Floor` (hiển thị, không ghi); ba bảng này được khai ở `tables:` là chỉ đọc.

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`master-detail-dialog` với khối `child-grid`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/master-detail-dialog.md`, `form-dialog.md`, `confirm.md`); cột và nút lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F07_phong-thong-nhau`). **SRS chỉ mô tả bằng chữ ("mục Phòng thông nhau trong hộp thoại sửa phòng"), không có mockup**, nên bố cục là thiết kế mới của AI (D10). `master-detail-dialog` chưa có mẫu biên dịch sống (chưa kiểm).

**Màn và luồng.** M1 Khối "Phòng thông nhau" (`child-grid` phân trang máy chủ, nằm trong hộp sửa phòng của F-02-05) → bấm **Thêm phòng thông nhau** → M2 Hộp chọn phòng (`form-dialog`, `dialog-sm`) → Lưu: ghi một dòng, nạp lại khối. Bấm **Gỡ** trên dòng → M3 Xác nhận gỡ liên kết (`confirm`, `dialog-sm`). Không có màn xem riêng, không có nút Sửa (không có thao tác sửa).

**M1 — Khối Phòng thông nhau.** Đầu khối: một dòng mô tả "Các phòng thông nhau với phòng [Mã]. Chỉ là thông tin ưu tiên khi xếp phòng cho đơn đoàn, không chặn thao tác nào" và nút `Thêm phòng thông nhau` (cỡ `sm`, hiện theo quyền). Lưới (≤ 8 cột): STT · Phòng (mã) · Loại phòng · Tầng · Khu vực; cột tác vụ `Gỡ` (nút icon có `ariaLabel`, màu nguy hiểm). Sắp theo mã phòng kia tăng dần; phân trang máy chủ. Rỗng: "Phòng này chưa thông nhau với phòng nào" + nút "Thêm phòng thông nhau"; lỗi tải: "Thử lại". Khi hộp phòng đang ở chế độ thêm (phòng chưa có `Id`): khối `disabled` thật kèm "Lưu phòng trước để thêm phòng thông nhau".

**M2 — Hộp chọn phòng (`dialog-sm`, `compact`, không có "Lưu và thêm mới").** Một ô: Phòng thông nhau* (ô chọn có tìm theo mã phòng, tải từng trang từ máy chủ; hiện "Mã — Loại phòng — Tầng"; chỉ phòng đang Sử dụng, cùng khách sạn, khác phòng đang mở, chưa thông nhau). Nút: `Lưu` (chính; khoá khi chưa chọn phòng hoặc đang xử lý), `Đóng`. Lỗi từ máy chủ ("Hai phòng này đã thông nhau"…) hiện dưới ô và giữ hộp.

**M3 — Xác nhận gỡ (`dialog-sm`).** Tiêu đề "Gỡ liên kết phòng [A] — phòng [B]?"; câu hậu quả "Hai phòng không còn thông nhau; đơn đã xếp phòng không đổi"; nút `Gỡ liên kết` (nguy hiểm, không nhận focus mặc định) / `Huỷ`.

**Hình phác (M1 / M2).**
```
 M1 (khối trong hộp sửa phòng 201)                              M2 (sm)
 Phòng thông nhau                       [Thêm phòng thông nhau]   Phòng thông nhau
 Chỉ là thông tin ưu tiên khi xếp phòng đoàn.                     Phòng* [ 202 — Deluxe — Tầng 2 v ]
 STT Phòng  Loại phòng  Tầng    Khu vực   .                       [Đóng]            [Lưu]
  1  202    Deluxe      Tầng 2  Toà A     [Gỡ]
  2  203    Deluxe      Tầng 2  Toà A     [Gỡ]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-07-1 | Khối nằm TRONG hộp sửa phòng của F-02-05 (đúng chữ SRS F07: "mục trong hộp thoại sửa phòng"), cùng khung `master-detail-dialog` với F-02-08 (xem UI-02-05-3) | Hộp riêng mở từ menu ⋮ của dòng phòng ("các nút thao tác của M02-F07" ở SRS F05): gọn hộp phòng nhưng thêm một cấp hộp |
| UI-02-07-2 | Ô chọn phòng kia là ô chọn có tìm và tải theo trang ở máy chủ (khách sạn có thể hơn một trăm phòng; không nạp cả danh sách, BR-M02-098) | Ô chọn thường nạp một lần tối đa 100 phòng: nhanh hơn nhưng thiếu phòng ở khách sạn lớn |
| UI-02-07-3 | Mỗi lần thêm MỘT phòng (đúng "chọn một phòng khác và lưu cặp"); muốn nối nhiều phòng thì bấm Thêm nhiều lần | Ô chọn nhiều phòng, lưu nhiều cặp một lần: ngoài SRS, cần xử lý lỗi từng cặp |
| UI-02-07-4 | Gỡ liên kết qua hộp xác nhận `confirm` `dialog-sm` (SRS: "sau khi xác nhận") | Gỡ ngay kèm toast "Hoàn tác": trái chữ SRS, và khung chỉ cho Hoàn tác khi máy chủ khôi phục được |
| UI-02-07-5 | Không có hàng tìm ở cột và không có Xuất / Nhập Excel (lưới con ít dòng; điểm chung C1, C3; SRS Luồng: không có ô tìm nhanh) | Thêm hàng tìm theo mã phòng kia nếu một phòng thông nhau với rất nhiều phòng |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- Đã sửa theo soát chéo 2026-11-21 (mặc định ◐ của AI, dev đã duyệt gộp theo mặc định ngày 2026-11-21 (A-81)): khai `RoomType`, `Floor` (đọc tên để hiển thị) và `Zone` (cột Khu vực của lưới) ở `tables:` là chỉ đọc.
