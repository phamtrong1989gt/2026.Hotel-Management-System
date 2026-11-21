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

## Đã đo ở GuestClass (2026-11-21, `/gen-module 01`) — DANH SÁCH KHOÁ của PMS

Tệp mà bộ sinh THẬT SỰ sửa khi thêm một module (mỗi tab giữ khoá `tab-lock.mjs acquire --file <tệp>` khi sửa):

| Lớp | Tệp (tính từ `hms-pms/`) | Sửa gì |
|---|---|---|
| BE | `BE/Modules/App.Modules.PMS/PmsModule.cs` | using + `AddRoutedRepository` / `AddRoleService` + `AddOperationalCategoryCache<T>` mỗi entity |
| BE | `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` | `DbSet` mỗi entity |
| BE | `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` | khối ánh xạ mỗi module (tệp dùng chung) |
| BE | `BE/Modules/App.Modules.PMS/Application/PmsCategoryRegistry.cs` | registry danh mục (tệp dùng chung) |
| BE | `BE/Modules/App.Modules.PMS/README.md` | bảng "Hiện có gì" |
| BE test | `BE/Tests/App.Tests.PMS/Architecture/AppLogObjectIdRulesTests.cs` | dòng Allow LOG-01 (chỉ khi dịch vụ con ghi nhật ký theo cha) |
| BE test | `BE/Tests/App.Tests.PMS/README.md` · `Architecture/AppSchemaRulesTests.cs` | bảng "Hiện có" (chỉ module đầu tiên đã sửa `AppSchemaRulesTests`) |
| FE | `FE/src/app/features/main/main.routes.ts` | một khối route mỗi module |
| Kế hoạch | `_contracts/_plan/MODULES.md` · `_contracts/_plan/prompts/README.md` | cột TT, nhật ký D-xx — CHỈ sửa ở Bước 5 của `/gen-module`, MỘT tab một lúc |

Khoá khác: `build` (mọi `dotnet build` / `dotnet test` / `npm run check:all` / `tsc` / `ngc`). Cách dùng: `node ../hms/scripts/tab-lock.mjs status` xem ai đang giữ gì.
