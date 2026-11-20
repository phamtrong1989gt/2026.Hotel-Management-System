# Enum — giá trị và ý nghĩa (tên trong tài liệu ↔ tên trong mã)

> **Mục đích:** một chỗ tra giá trị enum của hệ thống nghiệp vụ. Viết **bằng tay** khi chốt dữ liệu (2026-11-20 khởi tạo).
> **Tên khác nhau giữa tài liệu và mã là CHỦ ĐỊNH** (theo luật đặt tên enum của khung): cột 1 là tên trong tài liệu, cột 2 là tên trong mã. Cột 1 PHẢI nằm trong dấu `` ` `` và bắt đầu bằng chữ `E` — `check-features.mjs` đối chiếu tên enum ở mục `enums:` của từng chức năng với cột này.

| Tên trong tài liệu | Tên trong mã | Cột dùng | Số giá trị | Đối chiếu |
|---|---|---|---|---|
| `EAdvancedNoteType` | `EAdvancedNoteType` | `AdvancedNote.Type` | 2 (cột cho phép trống) | — (chưa có mã) |
| `EZoneType` | `EZoneType` | `Zone.Type` | 4 | — (chưa có mã) |
| `EServiceNature` | `EServiceNature` | `ServiceType.Nature` | 2 | — (chưa có mã) |
| `EPaymentKind` | `EPaymentKind` | `ServiceType.PaymentKind` | 4 | — (chưa có mã) |
| `EBillType` | `EBillType` | `Service.BillType` | 2 | — (chưa có mã) |
| `ERoomBlockType` | `ERoomBlockType` | `RoomBlock.Type` | 2 | — (chưa có mã) |
| `EHousekeepingStatus` | `EHousekeepingStatus` | `Room.HousekeepingStatus` | 5 | — (chưa có mã) |
| `ETaxServiceChargeType` | `ETaxServiceChargeType` | `TaxAndServiceCharge.Type` | 2 | — (chưa có mã) |
| `EBindingCode` | `EBindingCode` | `HotelServiceBinding.BindingCode` | 6 | — (chưa có mã) |

<!-- Mỗi enum thêm một dòng ở bảng trên, ví dụ:
| `EOrderStatus` | `EOrderStatus` | `Order.Status` | 4 | — (chưa có mã) |
rồi một mục chi tiết dưới đây (giá trị — tên — nghĩa).
-->

## Chi tiết từng enum

### `EAdvancedNoteType` — loại ghi chú nâng cao (MOD-01, BR-M01-026; `tinyint`, cột cho phép trống)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Chưa phân loại; MOD-02 hiển thị "Chưa phân loại" (BR-M02-054) |
| 0 | `GuestFacing` | Khách thấy được (giai đoạn 1 chưa có màn hình cho khách) |
| 1 | `InternalOnly` | Chỉ nhân viên thấy |

### `EZoneType` — loại khu vực (MOD-02, BR-M02-023; `tinyint`, mặc định 3)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Hotel` | Khu phòng nghỉ — chỉ loại này hiện trên sơ đồ phòng |
| 1 | `Kitchen` | Bếp |
| 2 | `SPA` | SPA |
| 3 | `Other` | Khác (cảnh báo mềm khi lưu, BR-M02-024) |

### `EServiceNature` — bản chất loại dịch vụ (MOD-02, BR-M02-056; `tinyint`) ◐ tên enum do AI đặt theo quy ước, SRS chỉ ghi `Nature`

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Revenue` | Dịch vụ khách dùng (doanh thu) |
| 1 | `Payment` | Thanh toán |

### `EPaymentKind` — dấu thanh toán của loại dịch vụ Payment (MOD-02, BR-M02-057; `tinyint`, trống khi `Nature` = 0) ◐ tên enum do AI đặt

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Payment` | Thanh toán |
| 1 | `Deposit` | Đặt cọc |
| 2 | `Refund` | Hoàn tiền |
| 3 | `Receivable` | Công nợ phải thu |

### `EBillType` — cách ghi bill của dịch vụ (MOD-02, BR-M02-062; `tinyint`)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Default` | Ghi một dòng theo dịch vụ |
| 1 | `BillItems` | Ghi theo từng sản phẩm gắn dịch vụ (`ProductsService`) |

### `ERoomBlockType` — loại khoá phòng (MOD-02, BR-M02-039; `tinyint`)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `OutOfOrder` | Hỏng tạm thời — bắt buộc có ngày cuối dự kiến (D92) |
| 1 | `OutOfService` | Ngừng phục vụ dài hạn — không có ngày cuối |

### `EHousekeepingStatus` — trạng thái buồng phòng của phòng (MOD-02 lưu, MOD-05 ghi; BR-M02-035; `tinyint`, mặc định 0)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Dirty` | Bẩn (mặc định khi tạo phòng) |
| 1 | `Cleaning` | Đang dọn |
| 2 | `Clean` | Đã dọn |
| 3 | `Inspected` | Đã kiểm tra |
| 4 | `DoNotDisturb` | Không làm phiền |

### `ETaxServiceChargeType` — loại mức thuế / phí (MOD-02, BR-M02-085; `tinyint`)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Tax` | Thuế — chỉ nhận 0, 5, 8, 10 (D92) |
| 1 | `ServiceCharge` | Phí dịch vụ — 0..100 |

### `EBindingCode` — mã gán dịch vụ cấu hình (MOD-02, BR-M02-078, BR-M02-090; `varchar`, danh mục cố định) ◐ tên enum do AI đặt

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| `ROOM_DAY` | `RoomDay` | Tiền phòng theo ngày |
| `ROOM_HOUR` | `RoomHour` | Tiền phòng theo giờ |
| EAL_IN | `EalIn` | Phụ phí đến sớm |
| EAL_OUT | `EalOut` | Phụ phí về muộn |
| `CANCEL_FEE` | `CancelFee` | Phí huỷ phòng |
| `COMPENSATION` | `Compensation` | Đền bù cho khách |
