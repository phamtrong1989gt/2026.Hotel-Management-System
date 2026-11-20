# sql-table — DDL từng bảng (MỘT tệp một bảng)

> **Mục đích:** nguồn DDL duy nhất để prompt module chỉ cần ghi **đường dẫn** thay vì dán nguyên câu `CREATE TABLE` (dán nguyên văn vẫn dùng được). Mỗi tệp = `CREATE TABLE` + chỉ mục của đúng bảng đó (+ dữ liệu seed nếu có). Khởi tạo 2026-11-20.
> Sửa DDL → sửa **tệp bảng ở đây** rồi viết script migration theo ngày; đừng sửa chỉ ở prompt module.
> **Thứ tự dòng trong bảng dưới = thứ tự bảng trong script cài đặt** (`node scripts/sql-table/build-install-script.mjs --app <Mã>` — chạy ở thư mục DỰ ÁN, không phải ở repo phần mềm; xem [README](../README.md)). Thiếu / thừa so với các tệp `.sql` thì công cụ báo lỗi.
> Cấu hình riêng dự án (tên script, bảng guard, collation, câu kiểm seed): [`_config.json`](_config.json).

| Bảng | Tệp | Câu (chỉ mục) | Module | Đối chiếu DB |
|---|---|---|---|---|
| `SeedLedger` | [SeedLedger.sql](SeedLedger.sql) | 1 (0) | MOD-01 | chưa |
| `GuestClass` | [GuestClass.sql](GuestClass.sql) | 3 (2) | MOD-01 | chưa |
| `Unit` | [Unit.sql](Unit.sql) | 3 (2) | MOD-01 | chưa |
| `BookingStatus` | [BookingStatus.sql](BookingStatus.sql) | 3 (2) | MOD-01 | chưa |
| `AdvancedNote` | [AdvancedNote.sql](AdvancedNote.sql) | 3 (2) | MOD-01 | chưa |
| `ComplaintCategory` | [ComplaintCategory.sql](ComplaintCategory.sql) | 3 (2) | MOD-01 | chưa |
| `Payment` | [Payment.sql](Payment.sql) | 3 (2) | MOD-01 | chưa |

<!-- Mỗi bảng một dòng, đúng định dạng (công cụ đọc bằng regex ở cột 1–2):
| `Order` | [Order.sql](Order.sql) | 3 (2) | #1 Order | chưa |
-->
