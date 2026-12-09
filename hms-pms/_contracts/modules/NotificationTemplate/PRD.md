---
module: NotificationTemplate
status: reviewed
version: 1
source: F-14-01-mau-thong-bao (A-101) · prep-prompt.md (dev chốt 2026-11-29) · _plan/prompts/42-NotificationTemplate.md
---

# PRD — NotificationTemplate (Mẫu thông báo)

> Quy tắc, lỗi, tác động bảng, giao diện: **nguồn chuẩn là** `../../_architecture/features/F-14-01-mau-thong-bao.md` (`R-14-01-n`). PRD chỉ trỏ mã, không chép lại.

## 0. Executive Summary
MOD-14, module #42. Quản trị viên (`QUAN_TRI`) quản lý mẫu nội dung thông báo của khách sạn đang mở: xem, thêm, sửa, xoá, xem trước, Bật / Tắt / Xoá hàng loạt. Một entity `NotificationTemplate` theo khách sạn. Không gửi (F-14-04), không quy tắc (F-14-02, chỉ đếm), không Xuất / Nhập Excel. Bộ 17 mẫu mặc định nạp bằng script SQL.

## 1. Mục đích
Giữ chữ của thông báo (biến `{{Tên}}`) cho 14 loại thông báo (`TriggerCode`) và 3 kênh (Email, SMS, Internal), để quy tắc thông báo (#43) chọn và việc gửi (#45) dựng nội dung (R-14-01-20).

## 2. Schema attributes (vocabulary)
- audit: AUD4 (`CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser`; R-14-01-28).
- scope: theo khách sạn (`IHotelScoped`; R-14-01-1).
- naturalKey: (`HotelId`, `Code`) (R-14-01-3).
- concurrency: `RowVersion` (R-14-01-17).
- permission: Index · Edit · Delete (R67).
- crud: list + create / edit / delete + batch Activate / Deactivate / Delete; delete cứng có chặn (R-14-01-14).
- volume: nhỏ (17 mẫu mỗi khách sạn + mẫu tự thêm).

## 3. SQL DDL
Nguồn chép nguyên văn: `../../_architecture/sql-table/NotificationTemplate.sql` (14 cột; `UX_NotificationTemplate_HotelId_Code`; `IX_NotificationTemplate_HotelId_TriggerCode_Channel`; CHECK Code / Name / TriggerCode / Channel / cặp / Subject / Body). Không sửa DDL.

### Bảng dùng chung (tự tạo nếu thiếu)
| Bảng | Vai trò | Mã |
|---|---|---|
| `NotificationRule` (#43 sở hữu) | đếm theo `TemplateId` (R-14-01-13, -14, -37) | TẠO model + EF + repository + DbSet + DI; không controller / dịch vụ / DTO |
| `NotificationLog` (#45 sở hữu) | đếm theo `TemplateId` (R-14-01-14) | đã có |
| `Hotel` | script nạp duyệt `Id` (R-14-01-23) | đã có |

## 4. Entity tree
`NotificationTemplate` (root, một entity). Không cây con.

## 5. Functions / Endpoints
Chi tiết ở `api.yaml` (13 action). Danh mục cố định ở mã (loại, kênh cho phép, biến, giá trị xem trước) lộ qua `Catalog`; xem trước qua `Preview`.

## 6. Validation rules
| Trường / thao tác | Luật | Lỗi | Nguồn |
|---|---|---|---|
| `Code` | trim + chữ hoa; `A-Z 0-9 _`; 1..50; bất biến; duy nhất theo khách sạn | CODE_INVALID · DUPLICATE · IMMUTABLE_FIELD | R-14-01-2, -3 |
| `Name` | trim; 1..200 | REQUIRED / LENGTH | R-14-01-4 |
| `TriggerCode` | 1 trong 14; bất biến | IMMUTABLE_FIELD | R-14-01-5 |
| `Channel` | thuộc kênh cho phép của loại; bất biến | CHANNEL_NOT_ALLOWED | R-14-01-6 |
| `Subject` | Email / Internal: bắt buộc, ≤ 200, một dòng, không ký tự điều khiển; SMS: trống ⇒ NULL | SUBJECT_INVALID | R-14-01-7 |
| `BodyTemplate` | bắt buộc; ≤ 20000 Email / 500 SMS / 2000 Internal (ký tự Unicode) | BODY_INVALID | R-14-01-8 |
| Biến `{{Tên}}` | trong danh sách của loại; `BookingTerms` chỉ ở nội dung Email của EV-01; `{{` / `}}` lẻ bị chặn | VARIABLE_INVALID | R-14-01-9, -10, -11 |
| Thiếu `{{OptOutText}}` (4 loại nhắc) | cảnh báo, máy chủ đòi `ConfirmMissingOptOut` | CONFIRM_REQUIRED | R-14-01-12 |
| Tắt mẫu đang được dùng | máy chủ đòi `ConfirmDeactivate` (đơn) / `ConfirmInUse` (lô) | CONFIRM_REQUIRED | R-14-01-13, -37 |
| `RowVersion` lệch | không ghi đè | CONCURRENT_EDIT | R-14-01-17 |
| Xoá | không hoạt động và không tham chiếu | TEMPLATE_ACTIVE · IN_USE | R-14-01-14, -38 |

## 7. Permission matrix
| Hành động | Quyền |
|---|---|
| SearchPaged · Count · GetById · Catalog · Preview · CountReferences · CountReferencesBatch | `NotificationTemplate/Index` |
| Create · Edit · BatchActivate · BatchDeactivate | `NotificationTemplate/Edit` |
| Delete · BatchDelete | `NotificationTemplate/Delete` |
Không cấp quyền cho vai trò ở script (D12). Không có `Create` / `Preview` / `Export` / `Import` / `CopyShared` (R-14-01-34, A-101).

## 8. State machine
Không (cờ `IsActive` không là vòng đời).

## 9. Edge cases
- 9.1 Hai người cùng thêm trùng mã: chỉ mục duy nhất chặn ⇒ "Mã đã tồn tại" (R-14-01-3).
- 9.2 Sửa mẫu đã bị xoá ⇒ "Dữ liệu không tồn tại"; đã bị sửa ⇒ CONCURRENT_EDIT (R-14-01-17). Hàng đổi / bị xoá giữa lúc nạp và lúc lưu ⇒ đọc lại: còn ⇒ CONCURRENT_EDIT, mất ⇒ "Dữ liệu không tồn tại".
- 9.9 Bế tắc (deadlock 1205): lượt TẮT mẫu (SERIALIZABLE) và Xoá đơn (SERIALIZABLE) bị chọn làm nạn nhân ⇒ "Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại", không ghi (Sửa: Field = RowVersion ⇒ hộp hiện dải «Nạp lại») (A-140); trong lô ⇒ dòng CONCURRENT_WRITE cùng câu.
- 9.10 Lô Bật / Tắt không so RowVersion đã nạp, nhưng dòng bị người khác sửa / xoá chen giữa lúc bộ chạy lô nạp và lúc ghi ⇒ dòng đó CONCURRENT_WRITE "tải lại" (không "Lỗi xử lý bản ghi" chung); lượt Tắt không cờ là atomic nên cả lô rollback (A-145).
- 9.3 Gọi thẳng API với mẫu khách sạn khác ⇒ 403; trong lô ⇒ dòng đó NOT_FOUND (R-14-01-1; khuôn dự án).
- 9.4 Lô Tắt thiếu cờ ⇒ không ghi dòng nào, kể cả dòng không có quy tắc (R-14-01-37); phép kiểm nằm trong giao dịch ghi nên lượt không cờ là atomic (lỗi lúc ghi ⇒ rollback cả lô).
- 9.7 Xoá lô atomic (luật khung): dòng bị chặn loại từng dòng; lỗi lúc ghi ⇒ rollback cả lô.
- 9.8 Danh sách không trả `BodyTemplate`; hộp sửa chưa nạp được bản đầy đủ thì không cho lưu.
- 9.5 Mẫu mặc định đã xoá được thêm lại ở lần chạy script sau (R-14-01-26).
- 9.6 Khách sạn mới chưa có mẫu (R-14-01-24; EV-18 HOÃN R-14-01-25).

## 10. Notes
- Giai đoạn 1 không lưu phiên bản mẫu (R-14-01-21).
- Quy tắc BỎ theo A-101, không hiện thực: R-14-01-15, -16, -19, -24, -30; HOÃN: -25.

## 11. CategoryData
Enum `ENotificationChannel`, `ENotificationTriggerCode` (`[CategoryEnum]`). Không `sqlCache` (entity theo khách sạn).

## 12. Screen inventory — [dev duyệt 2026-11-29] (A-101), phần giữ [dev duyệt 2026-11-21]
| # | Màn | Loại | Nội dung | `uses` |
|---|---|---|---|---|
| M1 | `NotificationTemplateList` | list | mẫu của khách sạn đang mở; chip trạng thái; tìm ở tiêu đề cột; Thêm mới; chọn dòng + Bật / Tắt / Xoá hàng loạt; Lịch sử | SearchPaged, Count, Catalog, BatchActivate, BatchDeactivate, BatchDelete |
| M2 | `NotificationTemplateForm` | form-dialog dual, `dialog-lg` | hai nhóm ô; ô phụ thuộc theo loại / kênh; chip biến; bộ đếm | GetById, Catalog, Create, Edit, Delete |
| M3 | `NotificationTemplatePreview` | detail-dialog, `dialog-lg`, mở chồng M2 | tiêu đề + nội dung đã dựng | Preview |
| M4 | `NotificationTemplateDeleteConfirm` | confirm | xác nhận xoá | CountReferences, Delete |
| M6 | `NotificationTemplateWarningConfirm` | confirm | cảnh báo khi lưu do máy chủ trả (R-14-01-12, -13; `Field` = tên cờ) | Edit |
| M7 | `NotificationTemplateDeactivateBulkConfirm` | confirm | tắt hàng loạt | CountReferencesBatch, BatchDeactivate |
M8 (xoá hàng loạt + kết quả) = hộp của lõi. KHÔNG M0, M5. Chi tiết cột / ô / nút: F-14-01 mục Giao diện. UI/UX phức tạp HOÃN (A-101).
