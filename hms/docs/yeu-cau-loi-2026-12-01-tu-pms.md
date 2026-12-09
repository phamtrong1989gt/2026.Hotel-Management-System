# Yêu cầu sửa LÕI — phát sinh khi sinh module PMS ngày 2026-12-01

Phiên PMS không được ghi vào `0.Core` (hook «LÕI LÀ CHUẨN»). Ba việc dưới đây do review các module PMS phát hiện; PMS đã có cách tránh tạm, lõi nên sửa tận gốc.

## 1. `ct-money` không chuyển tiếp validator (FE platform)

- Tệp: `src/Core/FE/platform/ui/forms/ct-money/ct-money.component.ts:40-46` (chỉ khai `NG_VALUE_ACCESSOR`, không khai `NG_VALIDATORS`); `ct-money-input.directive.ts:171-182` đẩy chuỗi sai ra thành `null`.
- Hậu quả: `NgModel` / `FormControl` đặt trên thẻ `ct-money` không bao giờ `invalid`; gõ «-1», «1,2345», «abc» thì giá trị thành `null` mà form vẫn hợp lệ ⇒ lưu đè mất số cũ.
- PMS tránh tạm (#39 StockCount, A-139): dùng FormGroup / formControlName theo dòng để validator của `ctMoneyInput` có hiệu lực.
- Đề nghị: `ct-money` khai `NG_VALIDATORS` và chuyển tiếp lỗi `moneyInput` của ô bên trong; thêm test.

## 2. Cổng `check-ui-rules` UI-06 báo nhầm định danh `can*Date`

- Ví dụ: `night-audit-set-date.component.html:38` dùng `preview.canSetDate` (boolean) bị coi là giá trị ngày giờ ⇒ cổng đỏ.
- PMS tránh tạm (#24 đợt 3, A-138): đưa điều kiện ra getter `bandOk` / `bandIcon`.
- Đề nghị: UI-06 bỏ qua định danh boolean (`can*`, `is*`, `has*`) hoặc chỉ xét khi giá trị là kiểu ngày.

## 3. `r84-role-actions` bỏ sót quyền khác controller

- Tệp: `_bmad/tests/r84-role-actions.mjs:136` (giả định một controller cho mỗi spec).
- Trường hợp: #39 StockCount có endpoint `SetThreshold` dùng `[AuthorizePermission("Edit","StockSetting")]`, api.yaml khai `permission: Edit` + `permissionController: StockSetting`; r84 không kiểm cặp này với script sso.
- Đề nghị: r84 đọc `permissionController` của từng endpoint và đối chiếu RoleAction tương ứng trong script sso.

## 4. Lô Atomic: lỗi gốc hiện thành dòng «Id 0» trong hộp kết quả (BE + FE)

- Chỗ: `BatchActionExecutor` (lõi). Khi `ValidateInTransaction` của lô Atomic ném lỗi (vd bế tắc 1205), executor ghi lỗi gốc với `Id 0` (mang câu MapFailure, mã CONCURRENT_WRITE) và `ATOMIC_ROLLBACK` cho từng dòng.
- Hậu quả: hộp kết quả lô hiện một dòng «Id 0» không gắn với bản ghi nào.
- Gặp ở: #28 NotificationTemplate (Tắt lô không cờ, Xoá lô); decisions #28 và backlog của module. Test PMS đang khẳng định đúng hành vi hiện tại, nên khi lõi đổi thì phải cập nhật test.
- Đề nghị: lỗi gốc hiện ở phần tóm tắt của hộp kết quả, không thành một dòng.

## Ghi chú khác (không cần sửa lõi, để biết)

- Lõi commit `db0bbca` (2026-11-28, `CatalogImportBase.WithDuplicateCheck` chỉ nhớ dòng được nhận) đã làm đỏ một test PMS cũ — PMS đã cập nhật test (#16 Product, decisions #20).
- Lõi chưa có: hàng đợi tác vụ nền theo khách sạn (Scan của NightAudit chạy đồng bộ), `GroupBy` trong repository chuẩn (báo cáo MOD-15 phải cộng trong bộ nhớ có trần), xuất CSV, danh sách người dùng theo khách sạn cho ô chọn (OQ-M15-046), dòng con mở rộng ở `g-simple-table`.
