---
module: NotificationRule
status: reviewed
version: 1
source: F-14-02-quy-tac-thong-bao (A-101, A-102) · prep-prompt.md (dev chốt 2026-11-29) · _plan/prompts/43-NotificationRule.md
---

# PRD — NotificationRule (Quy tắc thông báo) — đợt 1

> Quy tắc, lỗi, tác động bảng, giao diện: **nguồn chuẩn là** `../../_architecture/features/F-14-02-quy-tac-thong-bao.md` (`R-14-02-n`). PRD chỉ trỏ mã, không chép lại.

## 0. Executive Summary
MOD-14, module #43. Quản trị viên (`QUAN_TRI`) khai cho khách sạn đang mở: với từng loại thông báo (`TriggerCode`) và kênh (`Channel`) dùng mẫu nào (`TemplateId`), bốn loại mốc nhắc thì nhắc trước bao lâu (`LeadOffset`) và gửi lúc mấy giờ (`SendAtTime`). Xem, thêm, sửa, xoá, Bật / Tắt / Xoá hàng loạt. Một entity `NotificationRule` theo khách sạn. Bộ 17 quy tắc mặc định nạp bằng script SQL.

**Phạm vi đợt 1 (A-102):** R-14-02-1…30 và R-14-02-72…74. R-14-02-31…71 (xử lý sự kiện, người nhận, đồng ý, vùng đệm, gộp lô) HOÃN đợt 2 — không dựng, không tạo model `NotificationBatchItem`. Prompt giữ `chua-sinh`.

## 1. Mục đích
Thay enum loại sự kiện và hằng số mốc nhắc cũ; định nghĩa tập quy tắc áp dụng (R-14-02-11) mà F-14-04 / F-14-05 dùng về sau.

## 2. Schema attributes (vocabulary)
- audit: AUD4 (`CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser`; R-14-02-27).
- scope: theo khách sạn (`IHotelScoped`; R-14-02-1).
- naturalKey: (`HotelId`, `TriggerCode`, `Channel`) (R-14-02-2).
- concurrency: không `RowVersion` (bảng không có cột); lượt ghi chạy giao dịch SERIALIZABLE (bài học #26); lệnh Sửa có khoá lạc quan `ExpectedUpdatedDate` (mốc `UpdatedDate`, chưa sửa thì `CreatedDate`; A-140 C2); `UpdatedDate` là concurrency token của EF (A-145).
- permission: Index · Edit · Delete (R67).
- crud: list + create / edit / delete + batch Activate / Deactivate / Delete; delete cứng có chặn (R-14-02-12).
- volume: nhỏ (17 quy tắc mỗi khách sạn).

## 3. SQL DDL
Nguồn: `../../_architecture/sql-table/NotificationRule.sql` (12 cột; `UX_NotificationRule_HotelId_TriggerCode_Channel`; `IX_NotificationRule_TemplateId`; CHECK Channel / cặp Channel-TemplateId / cặp loại-kênh / LeadOffset / SendAtTime). Không sửa DDL.

### Bảng dùng chung
| Bảng | Vai trò | Mã |
|---|---|---|
| `NotificationTemplate` (#42) | chỉ đọc: danh sách chọn, kiểm khớp và còn hoạt động | đã có |
| `NotificationHotelSetting` (#44) | chỉ đọc `ScanIntervalMinutes` (R-14-02-9) | đã có |
| `Hotel` (#7) | chỉ đọc `Phone`, `Email` (R-14-02-18) | đã có |
| `NotificationLog`, `NotificationBatchItem`, `Reservation`… | đợt 2 | KHÔNG dùng, KHÔNG tạo |

`NotificationRule` model + cấu hình EF + repository do #42 tạo: module này DÙNG LẠI, chỉ thêm hàm.

## 4. Entity tree
`NotificationRule` (root, một entity). Không cây con.

## 5. Functions / Endpoints
Chi tiết ở `api.yaml` (11 action). Danh mục loại / kênh dùng `NotificationTriggerCatalog` của #42; luật số nhắc / giờ gửi ở `NotificationRuleRules` (hàm thuần), lộ qua `Catalog`.

## 6. Validation rules
| Trường / thao tác | Luật | Lỗi | Nguồn |
|---|---|---|---|
| `TriggerCode` | 1 trong 14; bất biến | IMMUTABLE_FIELD | R-14-02-3 |
| `Channel` | thuộc kênh cho phép của loại; bất biến | CHANNEL_NOT_ALLOWED | R-14-02-4 |
| (`HotelId`, loại, kênh) | duy nhất, kể cả quy tắc không hoạt động | DUPLICATE | R-14-02-2 |
| `TemplateId` mới chọn | cùng khách sạn, cùng loại, cùng kênh, đang hoạt động | TEMPLATE_MISMATCH | R-14-02-5, -6 |
| `TemplateId` giữ nguyên, quy tắc để hoạt động | mẫu đang hoạt động, kiểm TRONG giao dịch ghi | TEMPLATE_INACTIVE | R-14-02-72 |
| `LeadOffset` | bắt buộc và đúng khoảng ở 4 loại mốc; trống ở 10 loại còn lại | LEAD_OFFSET_INVALID · LEAD_OFFSET_NOT_ALLOWED | R-14-02-7 |
| `SendAtTime` | HH:mm, bắt buộc ở `CHECKIN_REMINDER`, `BIRTHDAY_GREETING`; trống ở loại khác | SEND_AT_INVALID · SEND_AT_NOT_ALLOWED | R-14-02-8 |
| Số phút nhắc < 2 lần chu kỳ quét | cảnh báo, máy chủ đòi `ConfirmWarnings` | CONFIRM_REQUIRED | R-14-02-9 |
| Quy tắc nhắc / tiếp thị hoạt động, khách sạn không điện thoại và email | cảnh báo, máy chủ đòi `ConfirmWarnings` | CONFIRM_REQUIRED | R-14-02-18 |
| Dòng đăng ký của module khác | chỉ đọc | REGISTERED_READONLY | R-14-02-16 |
| Xoá quy tắc đang hoạt động | chặn | RULE_ACTIVE | R-14-02-12 |

## 7. Permission matrix
| Hành động | Quyền |
|---|---|
| SearchPaged · Count · GetById · Catalog · TemplateOptions | `NotificationRule/Index` |
| Create · Edit · BatchActivate · BatchDeactivate | `NotificationRule/Edit` |
| Delete · BatchDelete | `NotificationRule/Delete` |
Không cấp quyền cho vai trò ở script (D12). Không có `Create` / `ViewEffective` / `CopyShared` / `Export` / `Import` (R-14-02-73, A-102).

## 8. State machine
Không (cờ `IsActive` không là vòng đời; F-14-02 R-14-02-30).

## 9. Edge cases
- 9.1 Hai người cùng thêm trùng bộ ba: kiểm trong giao dịch + chỉ mục duy nhất ⇒ DUPLICATE.
- 9.2 Sửa / xoá quy tắc đã bị xoá ⇒ "Dữ liệu không tồn tại"; khách sạn khác ⇒ 403 (R-14-02-1).
- 9.3 Tắt mẫu (#42) chạy đồng thời với bật quy tắc: hai chiều đều đọc trong giao dịch nên không lọt cặp «quy tắc hoạt động + mẫu vừa tắt không xác nhận»; bên thua deadlock được báo «Dữ liệu vừa thay đổi» (R-14-02-72).
- 9.4 Lô Bật thiếu cờ mà có cảnh báo ⇒ không dòng nào bật (R-14-02-74); lượt không cờ là atomic (lỗi lúc ghi ⇒ rollback cả lô).
- 9.5 Xoá lô atomic: dòng đang hoạt động / dòng đăng ký bị loại, dòng còn lại vẫn xoá (R-14-02-74).
- 9.6 Quy tắc mặc định đã xoá được thêm lại ở lần chạy script sau (R-14-02-24).
- 9.7 Khách sạn mới được nạp sẵn quy tắc chuẩn khi tạo khách sạn (A-107 — thay «EV-18 HOÃN» của R-14-02-22).
- 9.8 Sửa quy tắc người khác vừa đổi (A-140 C2):
  - **Trigger:** giữa lúc giao diện đọc lại quy tắc (ngay trước Lưu) và lúc máy chủ ghi, người khác Sửa / Bật / Tắt hàng loạt quy tắc đó.
  - **Detection:** lệnh Sửa mang `ExpectedUpdatedDate` = `UpdatedDate` (chưa sửa ⇒ `CreatedDate`) của bản vừa đọc lại; máy chủ so theo tick TRONG giao dịch SERIALIZABLE; mọi lượt ghi (Sửa, Bật / Tắt hàng loạt) đặt mốc mới luôn tăng.
  - **Handling:** Reject ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (Field = `ExpectedUpdatedDate`), KHÔNG ghi, KHÔNG nhật ký. Thiếu mốc ⇒ «Thiếu mốc thời gian của bản ghi — hãy tải lại rồi làm lại». Ô người dùng chưa chạm lấy giá trị mới khi đọc lại (bài học #20) — ô đã chạm thắng thay đổi của người khác ở cùng ô (ghi backlog).
  - **Confidence:** ✅ Cert (A-140, dev «chốt hết theo đề xuất»)
- 9.9 Ghi chen giữa lúc nạp và lúc ghi (A-145): `UpdatedDate` là concurrency token ⇒ câu UPDATE / DELETE chạm 0 hàng. Sửa / Xoá ⇒ đọc lại: còn ⇒ ERR-STATE (Field = `ExpectedUpdatedDate`, hộp hiện dải «Nạp lại» như hộp Mẫu), mất ⇒ «Dữ liệu không tồn tại»; lô Bật / Tắt ⇒ dòng ERR-STATE, dòng khác vẫn ghi (Bật không cờ là atomic ⇒ rollback cả lượt). Bế tắc (1205) ⇒ «Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại» (lô: CONCURRENT_WRITE).

## 10. Notes
- Nhật ký: thêm / xoá một dòng; sửa một dòng mỗi trường đổi (`TemplateId`, `LeadOffset`, `SendAtTime`, `IsActive`) (R-14-02-28).
- Giá trị mới áp dụng cho thông báo xử lý sau thời điểm lưu (R-14-02-30).

## 11. CategoryData
Enum `ENotificationChannel`, `ENotificationTriggerCode` (`[CategoryEnum]`, đã có). Không `sqlCache` (entity theo khách sạn).

## 12. Screen inventory — [dev duyệt 2026-11-29] (A-102), phần giữ [dev duyệt 2026-11-21]
| # | Màn | Loại | Nội dung | `uses` |
|---|---|---|---|---|
| M1 | `NotificationRuleList` | list | quy tắc của khách sạn đang mở; chip trạng thái; lọc ở tiêu đề cột; Thêm mới; chọn dòng + Bật / Tắt / Xoá hàng loạt; Lịch sử | SearchPaged, Count, Catalog, BatchActivate, BatchDeactivate, BatchDelete |
| M2 | `NotificationRuleForm` | form-dialog dual, `dialog-lg` | hai nhóm ô; Kênh theo Loại; Số nhắc / Giờ gửi khoá theo Loại; Mẫu theo Loại + Kênh | GetById, Catalog, TemplateOptions, Create, Edit, Delete |
| M3 | `NotificationRuleDeleteConfirm` | confirm | xác nhận xoá | GetById, Delete |
| M6 | `NotificationRuleWarningConfirm` | confirm | cảnh báo khi lưu / bật hàng loạt do máy chủ trả (`Field` = `ConfirmWarnings`) | Create, Edit, BatchActivate |
KHÔNG M0 (chọn phạm vi), M4 (Tuỳ biến), M5 (Quy tắc đang áp dụng). Chi tiết cột / ô / nút: F-14-02 mục Giao diện. M2 phức tạp ⇒ UI/UX HOÃN (A-102).
