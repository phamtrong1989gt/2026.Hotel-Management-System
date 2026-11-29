# prep-prompt — DeclarationSetting (dev chốt 2026-11-28)

> Ráp ở Bước 1 của `/gen-module 33 36 40` từ: prompt `_plan/prompts/36-DeclarationSetting.md`, chức năng `F-07-05-han-khai-bao-va-thoi-han-luu` (R-07-05-1…22, nguồn chuẩn của quy tắc và giao diện; đã sửa theo A-100), DDL ở `_architecture/sql-table/`. Dev nói «chốt hết theo đề xuất» (2026-11-28) — mọi mục DEV CHỐT là CHỐT (đã chép sang `_session/decisions.md`).

```
Module: DeclarationSetting   (moduleName: Main; spec = thư mục = controller = DeclarationSetting; route api/main/DeclarationSetting; FE features/main/declaration-setting; entity gốc StayDeclarationSetting)
Các bảng liên quan:
- StayDeclarationSetting → (chính, OWNED)   sql-table/StayDeclarationSetting.sql (CHƯA có model ⇒ tạo model + repository)
- StayDeclaration, Hotel → (lookup, external — chỉ đọc; đếm ba số theo loại)
- CommandRequest → (external, đọc-ghi theo RequestId)
- adm.Nationality (lõi) → chỉ đọc

── MÀN HÌNH ──
M1 Trang cấu hình [settings-page, hai thẻ: bảy tham số một nút Lưu · «Số khách theo loại» chỉ đọc] — màn đứng riêng, mục menu riêng

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId); mỗi khách sạn tối đa một hàng, chưa có hàng thì dùng mặc định

── RULE ── theo F-07-05 R-07-05-1…22 và bảng «Ngoại lệ & mã lỗi».

DEV CHỐT
1. KHÔNG Xuất / Nhập Excel, KHÔNG hàng loạt, KHÔNG Xoá, KHÔNG danh sách (khai listStandard.exclude nếu spec đòi). Mục «Quyền cần seed» của prompt (bộ list chuẩn) không áp.
2. Quyền: DeclarationSetting/Index · Edit.
3. Màn đứng riêng, mục menu riêng, có tiêu đề trang.
4. Trang M1 phức tạp ⇒ HOÃN UI/UX: sinh bản cơ bản theo ux/kinds/settings-page + control có sẵn, không CSS riêng; ghi nợ.
```
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`; không `[CategorySql]` / cache danh mục cho entity theo khách sạn).
- Bộ chuyển đổi định dạng giai đoạn 1 chỉ một mục «Mặc định (chạy thử)» (`FormatCode` NULL).
