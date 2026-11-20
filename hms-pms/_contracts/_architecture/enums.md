# Enum — giá trị và ý nghĩa (tên trong tài liệu ↔ tên trong mã)

> **Mục đích:** một chỗ tra giá trị enum của hệ thống nghiệp vụ. Viết **bằng tay** khi chốt dữ liệu (2026-11-20 khởi tạo).
> **Tên khác nhau giữa tài liệu và mã là CHỦ ĐỊNH** (theo luật đặt tên enum của khung): cột 1 là tên trong tài liệu, cột 2 là tên trong mã. Cột 1 PHẢI nằm trong dấu `` ` `` và bắt đầu bằng chữ `E` — `check-features.mjs` đối chiếu tên enum ở mục `enums:` của từng chức năng với cột này.

| Tên trong tài liệu | Tên trong mã | Cột dùng | Số giá trị | Đối chiếu |
|---|---|---|---|---|
| `EAdvancedNoteType` | `EAdvancedNoteType` | `AdvancedNote.Type` | 2 (cột cho phép trống) | — (chưa có mã) |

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
