# Tệp nối chung — thiết kế giảm xung đột khi nhiều dev song song

> **Chưa xác định cho dự án này** (khởi tạo 2026-11-20 bằng `/arch-init`). Điền khi có từ hai dev trở lên cùng sinh module (luật B5 trong [rules.md](rules.md)).

## Cần liệt kê (khi dự án đã có mã)
Các tệp mà **mọi module đều phải sửa** khi thêm một module / một entity, thường gồm:
- đăng ký DI của module · mapping DTO · `DbContext` (khai báo `DbSet`) · route FE · i18n vi/en · nhật ký tài liệu (`MODULES.md`…).

## Hướng giải thường dùng (chọn khi cần)
1. **Quét assembly** thay vì đăng ký tay (Mapster `IRegister`, đăng ký repository theo entity).
2. **`DbSet` / cấu hình EF theo entity**, mỗi entity một tệp — module thêm entity chỉ thêm tệp mới, không sửa tệp chung.
3. **Route FE sắp theo thứ tự chữ cái** hoặc mỗi module một tệp route con.
4. **i18n theo thư mục tính năng** (mỗi module một tệp dịch).
5. Nhật ký tài liệu: mỗi module ghi vào tệp riêng của mình, tổng hợp chỉ là mục lục.

Mỗi hướng làm đổi luật sinh mã của `_bmad` ⇒ ghi thành prompt trong `_bmad/_pending/` rồi `/pending` xử lý; quyết định ghi vào [decisions.md](decisions.md).
