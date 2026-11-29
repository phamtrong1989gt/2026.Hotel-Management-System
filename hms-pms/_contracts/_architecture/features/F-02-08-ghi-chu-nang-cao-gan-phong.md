---
id: F-02-08
name: Ghi chú nâng cao gắn phòng
module: HotelConfig
module_no: 2
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F08_ghi-chu-nang-cao-gan-phong.md, doc/modules/MOD-02_cau-hinh-khach-san/01_quy-tac-chung.md, A-09, A-10, A-65, A-84, A-97, VW-10]
tables:
  - sql-table/RoomAdvancedNote.sql | doc-ghi
  - sql-table/AdvancedNote.sql | chi-doc
  - sql-table/Room.sql | chi-doc
enums: [EAdvancedNoteType]
open: []
---

# F-02-08 — Ghi chú nâng cao gắn phòng

## Mục tiêu
Gắn các nhãn ghi chú nâng cao của MOD-01 (ví dụ "View đẹp", "Gần thang máy") cho từng phòng của khách sạn đang mở: xem nhãn đã gắn, gắn thêm, gỡ. Danh sách nhãn là danh mục riêng của từng khách sạn (MOD-01, F-01-05, chỉ đọc ở đây; A-97): phòng chỉ gắn được nhãn của chính khách sạn đó. Là liên kết cấu hình (không đổi trạng thái hồ sơ, không thuộc key nào ở tệp luồng).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý khách sạn (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Có ít nhất một ghi chú nâng cao đang Sử dụng của khách sạn đang mở ở MOD-01; phòng cần gắn thuộc khách sạn đang mở (A-10) và đã có `Id` (đã lưu ở F-02-05).

## Luồng chính
**Xem danh sách** (M02-F08-VIEW)
1. Người dùng mở hộp sửa phòng (F-02-05) và xem mục Ghi chú nâng cao: hệ thống hiện các nhãn đã gắn cho phòng, mỗi dòng nêu `Code`, `Name` và `Type` của nhãn (`Type` trống hiện "Chưa phân loại"). Nhãn đã gắn rồi mới Ngừng sử dụng ở MOD-01 vẫn hiện. Không có ô tìm nhanh và không có bộ lọc Trạng thái.

**Gắn nhãn** (M02-F08-ADD)
1. Người dùng bấm Gắn ghi chú: hộp thoại có một ô chọn nhãn; ô chỉ liệt kê nhãn đang Sử dụng của khách sạn đang mở (đọc qua VW-10) và chưa gắn cho phòng này.
2. Chọn một nhãn rồi bấm Lưu (nút khoá khi chưa chọn nhãn hoặc đang xử lý): máy chủ kiểm phòng thuộc khách sạn đang mở, nhãn đang Sử dụng và cùng khách sạn với phòng, cặp (phòng, nhãn) chưa có.
3. Có lỗi thì hiện thông báo, không ghi. Hợp lệ: ghi MỘT dòng nối; lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách. Một phòng gắn được nhiều nhãn, kể cả nhãn `GuestFacing`, `InternalOnly` và nhãn chưa phân loại.

**Gỡ nhãn** (M02-F08-DELETE)
1. Người dùng bấm Gỡ trên dòng nhãn: hộp thoại xác nhận.
2. Xác nhận: xoá thật dòng nối (không cần đếm tham chiếu), lõi ghi nhật ký, nạp lại danh sách; bản ghi `AdvancedNote` ở MOD-01 còn nguyên. Từ chối thì không gỡ.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-08-1 | Chỉ nhãn có `Status` true ở MOD-01 và có `HotelId` bằng khách sạn của phòng mới được gắn (đọc qua VW-10); nhãn Ngừng sử dụng hoặc của khách sạn khác không có trong danh sách chọn và bị máy chủ từ chối. | BR-M02-053, VW-10, A-97 |
| R-02-08-2 | Mỗi cặp (phòng, nhãn) chỉ có MỘT dòng (khoá chính ghép `RoomId`, `AdvancedNoteId`): gắn trùng bị từ chối "Phòng đã có ghi chú này" (câu của BR-M02-053, cho gắn lẻ ở chức năng này). Gán hàng loạt ở F-02-05 thì phòng đã có nhãn là kết quả Bỏ qua với lý do "Đã gắn ghi chú này" (câu của BR-M02-105, R-02-05-38): SRS dùng hai câu cho hai kết quả khác nhau. | BR-M02-053, BR-M02-105 [AI đề xuất: nêu rõ hai câu của SRS, soát chéo Q-73] |
| R-02-08-3 | Nhãn đã gắn rồi mới Ngừng sử dụng ở MOD-01 vẫn hiển thị ở phòng đã gắn (chỉ không còn chọn được khi gắn mới). | BR-M02-053 |
| R-02-08-4 | Một phòng gắn được nhiều nhãn. `Type` của nhãn do MOD-01 quản lý: trống (chưa phân loại), 0 `GuestFacing` (khách thấy được) hoặc 1 `InternalOnly` (chỉ nhân viên thấy). `Type` trống KHÔNG là lỗi: nhãn vẫn gắn, hiển thị và gỡ như mọi nhãn, cột `Type` hiện "Chưa phân loại". | BR-M02-054, EAdvancedNoteType |
| R-02-08-5 | MOD-02 KHÔNG được suy ra `GuestFacing` hay `InternalOnly` từ giá trị trống và KHÔNG được tự ẩn nhãn theo `Type`; việc ẩn nhãn `InternalOnly` khỏi khách và cách hiển thị nhãn chưa phân loại do module hiển thị thực hiện; giai đoạn 1 chưa có màn hình cho khách. | BR-M02-054 |
| R-02-08-6 | Gỡ nhãn là xoá thật dòng nối sau khi người dùng xác nhận; không đếm tham chiếu và KHÔNG đổi bản ghi `AdvancedNote` của MOD-01. | BR-M02-055, BR-M02-011 |
| R-02-08-7 | Phòng của dòng nối phải thuộc khách sạn đang mở: máy chủ từ chối khi phòng thuộc khách sạn khác (kể cả gọi thẳng API); bảng nối không có `HotelId`, phạm vi thừa hưởng từ `Room`. Nhãn là danh mục theo khách sạn: nhãn gắn vào phòng PHẢI cùng `HotelId` với phòng, máy chủ kiểm trước khi ghi (không có khoá ngoại vật lý), kể cả gọi thẳng API. | BR-M02-002, BR-M02-003, A-97, A-84 |
| R-02-08-8 | Không có thao tác sửa: nhãn chỉ gắn và gỡ; không dùng luồng sửa bản ghi. | BR-M02-053 (LF-M02-03 không áp dụng) |
| R-02-08-9 | Bảng là bảng nối thuần: không có `Id`, không có `HotelId`, không có cột kiểm toán; mỗi thao tác gắn, gỡ vẫn sinh nhật ký thao tác do lõi ghi cùng giao dịch. Khi xoá thật phòng ở F-02-05, các dòng nối của phòng bị xoá cùng. | BR-M02-013, BR-M02-004, BR-M02-011 |
| R-02-08-10 | Gắn một nhãn cho nhiều phòng một lần (gán ghi chú hàng loạt) thuộc F-02-05 (`M02-F05-BULK_NOTE`), cùng bảng `RoomAdvancedNote`; chức năng này chỉ gắn và gỡ theo từng phòng. | BR-M02-105 |
| R-02-08-11 | Công bố qua VW-07 hai cột `RoomId`, `AdvancedNoteId` của bảng nối (MOD-05 cần nhãn gắn phòng); `Type` của nhãn đọc qua VW-10. | 05_du-lieu, OQ-M02-019 (đã đóng) |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Phòng đã có nhãn này | DUPLICATE | "Phòng đã có ghi chú này", không ghi |
| Nhãn đã Ngừng sử dụng hoặc không còn | NOTE_INACTIVE | Từ chối, không ghi [AI đề xuất câu chữ: "Chỉ gắn được ghi chú đang sử dụng"] |
| Phòng hoặc nhãn thuộc khách sạn khác, hoặc phòng không tồn tại | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Chưa chọn nhãn | REQUIRED | Nút Lưu khoá |
| Gỡ nhãn không còn gắn (đã bị gỡ bởi người khác) | NOT_FOUND | "Dữ liệu không tồn tại"; nạp lại danh sách |

## Phạm vi dữ liệu & quyền
- Quản lý khách sạn xem và sửa nhãn gắn của mọi phòng thuộc khách sạn đang mở; không thấy phòng của khách sạn khác (A-10). Danh sách nhãn của MOD-01 chỉ gồm nhãn của khách sạn đang mở (A-97), chỉ đọc ở đây.
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F08-VIEW, -ADD, -DELETE. Khối này nằm trong hộp sửa phòng của F-02-05 (Quản trị viên) nhưng nút Gắn và Gỡ hiện theo quyền của chức năng này.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `RoomAdvancedNote` | SELECT | `RoomId`, `AdvancedNoteId` — các nhãn đã gắn cho phòng đang mở; kiểm trùng |
| `RoomAdvancedNote` | INSERT | `RoomId`, `AdvancedNoteId` |
| `RoomAdvancedNote` | DELETE | một dòng theo (`RoomId`, `AdvancedNoteId`) |
| `AdvancedNote` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `Type`, `Status` — danh sách chọn nhãn (chỉ đang Sử dụng, của khách sạn đang mở), kiểm cùng khách sạn và hiển thị nhãn đã gắn; MOD-02 KHÔNG ghi bảng này |
| `Room` | SELECT | `Id`, `HotelId`, `Code` — kiểm phòng thuộc khách sạn đang mở |

Không phát sự kiện.

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`master-detail-dialog` với khối `child-grid`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/master-detail-dialog.md`, `form-dialog.md`, `confirm.md`); cột và nút lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F08_ghi-chu-nang-cao-gan-phong`). **SRS chỉ mô tả bằng chữ ("mục Ghi chú nâng cao trong hộp thoại sửa phòng"), không có mockup**, nên bố cục là thiết kế mới của AI (D10). `master-detail-dialog` chưa có mẫu biên dịch sống (chưa kiểm).

**Màn và luồng.** M1 Khối "Ghi chú nâng cao" (`child-grid` phân trang máy chủ, nằm trong hộp sửa phòng của F-02-05) → bấm **Gắn ghi chú** → M2 Hộp chọn nhãn (`form-dialog`, `dialog-sm`) → Lưu: ghi một dòng, nạp lại khối. Bấm **Gỡ** trên dòng → M3 Xác nhận gỡ nhãn (`confirm`, `dialog-sm`). Không có màn xem riêng, không có nút Sửa.

**M1 — Khối Ghi chú nâng cao.** Đầu khối: một dòng mô tả "Nhãn gắn cho phòng [Mã]. Nhãn do MOD-01 quản lý; ở đây chỉ gắn và gỡ" và nút `Gắn ghi chú` (cỡ `sm`, hiện theo quyền). Lưới (≤ 8 cột): STT · Mã · Tên · Loại (pill xám có icon: Chưa phân loại / Khách thấy được / Chỉ nhân viên thấy; không tô màu mạnh) · Trạng thái của nhãn (pill; nhãn đã Ngừng sử dụng vẫn hiện, mờ kèm "Ngừng sử dụng"); cột tác vụ `Gỡ` (nút icon có `ariaLabel`, màu nguy hiểm). Sắp theo `Code` tăng dần; phân trang máy chủ. Không ẩn nhãn nào theo Loại. Rỗng: "Phòng này chưa có ghi chú nâng cao" + nút "Gắn ghi chú" (nếu khách sạn đang mở chưa có nhãn Sử dụng nào thì nút khoá kèm "Hãy tạo ghi chú nâng cao ở danh mục Ghi chú nâng cao trước" [AI đề xuất câu chữ, A-97]); lỗi tải: "Thử lại". Khi hộp phòng đang ở chế độ thêm (phòng chưa có `Id`): khối `disabled` thật kèm "Lưu phòng trước để gắn ghi chú".

**M2 — Hộp chọn nhãn (`dialog-sm`, `compact`, không có "Lưu và thêm mới").** Một ô: Ghi chú nâng cao* (ô chọn có tìm, hiện "Mã — Tên" kèm Loại của nhãn; chỉ nhãn đang Sử dụng và chưa gắn cho phòng). Nút: `Lưu` (chính; khoá khi chưa chọn nhãn hoặc đang xử lý), `Đóng`. Lỗi từ máy chủ ("Phòng đã có ghi chú này") hiện dưới ô và giữ hộp.

**M3 — Xác nhận gỡ (`dialog-sm`).** Tiêu đề "Gỡ ghi chú [Tên] khỏi phòng [Mã]?"; câu hậu quả "Nhãn không còn gắn với phòng này; nhãn trong danh mục Ghi chú nâng cao không bị đổi"; nút `Gỡ ghi chú` (nguy hiểm, không nhận focus mặc định) / `Huỷ`.

**Hình phác (M1 / M2).**
```
 M1 (khối trong hộp sửa phòng 201)                             M2 (sm)
 Ghi chú nâng cao                          [Gắn ghi chú]         Gắn ghi chú
 STT Mã     Tên           Loại              Trạng thái           Ghi chú nâng cao* [ HBIEN — Hướng biển v ]
  1  HBIEN  Hướng biển    Khách thấy được   Sử dụng   [Gỡ]       [Đóng]                     [Lưu]
  2  GTMAY  Gần thang máy Chưa phân loại    Sử dụng   [Gỡ]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-08-1 | Khối nằm TRONG hộp sửa phòng của F-02-05 (đúng chữ SRS F08: "mục trong hộp thoại sửa phòng"), cùng khung `master-detail-dialog` với F-02-07 (xem UI-02-05-3) | Hộp riêng mở từ menu ⋮ của dòng phòng ("các nút thao tác của M02-F08" ở SRS F05): gọn hộp phòng nhưng thêm một cấp hộp |
| UI-02-08-2 | Mỗi lần gắn MỘT nhãn (đúng "chọn một nhãn đang Sử dụng và gắn"); gắn nhiều nhãn thì bấm nhiều lần, hoặc gắn một nhãn cho nhiều phòng ở F-02-05 (gán hàng loạt) | Ô chọn nhiều nhãn, lưu nhiều dòng một lần: ngoài SRS |
| UI-02-08-3 | Cột Loại là pill xám có icon, KHÔNG tô màu mạnh và KHÔNG ẩn nhãn nào (BR-M02-054; `list.md`: màu mạnh chỉ ở cột trạng thái) | Tô `InternalOnly` màu cảnh báo để nhân viên nhận ra nhãn nội bộ: cần ngoại lệ có lý do ở `decisions.md` |
| UI-02-08-4 | Nhãn đã gắn rồi mới Ngừng sử dụng vẫn hiện, kèm pill "Ngừng sử dụng" mờ (BR-M02-053) | Hiện như nhãn thường, không dấu hiệu: ít nhiễu hơn nhưng không báo nhãn đã ngừng |
| UI-02-08-5 | Không có hàng tìm ở cột và không có Xuất / Nhập Excel (lưới con ít dòng; điểm chung C1, C3; SRS Luồng: không có ô tìm nhanh) | Thêm hàng tìm theo mã nếu một phòng gắn rất nhiều nhãn |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- Đã sửa theo soát chéo 2026-11-21 (mặc định ◐ của AI, dev đã duyệt gộp theo mặc định ngày 2026-11-21 (A-81)): R-02-08-2 nêu rõ hai câu của SRS cho gắn lẻ (từ chối "Phòng đã có ghi chú này") và gán hàng loạt (Bỏ qua "Đã gắn ghi chú này"), khớp R-02-05-38.
