---
module: HotelServiceBinding
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep
status: reviewed
---

# PRD — HotelServiceBinding (Gán dịch vụ cấu hình) — module anh em của #15 Service

> Đầu vào: prep-prompt Service «DEV CHỐT 2026-11-22» mục 2 · `_architecture/features/F-02-12-gan-dich-vu-cau-hinh.md` (R-02-12-1…19, KHÔNG chép lại — trích mã) · DDL `sql-table/HotelServiceBinding.sql` · A-83 / A-84 / A-88.
> Tách khỏi module `Service` (DEVIATION D1): menu riêng ⇒ controller riêng ⇒ quyền riêng; controller Service đã 22 action (R35). Điều AI suy thêm gắn `[AI-PROPOSED]`; điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]` (Q-75).

## 0. Executive Summary
- **Mục đích:** gán bảy mã cấu hình (`ROOM_DAY` · `ROOM_HOUR` · `EAL_IN` · `EAL_OUT` · `CANCEL_FEE` · `COMPENSATION` cho dịch vụ Revenue; `DEPOSIT` — thêm cuối 2026-12-03 theo dev — cho dịch vụ Payment + PaymentKind Deposit, R-02-12-20, chỉ để CHỌN SẴN «Phương thức cọc» của form Tạo đơn F-06-02 R-06-02-37) của khách sạn để hệ thống tự ghi tiền (F-02-12 Mục tiêu). Thay bốn cột `*ServiceId` cũ của `Hotel`.
- **Độ phức tạp:** Simple về dữ liệu (1 bảng 7 cột, khoá tổ hợp, không `Id`); luật kiểm điều kiện dịch vụ R-02-12-4…8.
- **Rủi ro chính:** (1) lệnh nhận `hotelId` như LỰA CHỌN (A-88) — phải kiểm thuộc tập được phép, khác ⇒ 403; hiện tập = khách sạn của vai trò (Q-75 mở) `[NEEDS CONFIRMATION: Q-75]`; (2) khoá tổ hợp ⇒ không dùng hàm theo `Id` của repository.

## 1. Mục đích
Màn riêng route `hotel-service-binding`: bảng SÁU dòng cố định, Gán / Đổi / Bỏ gán từng mã. KHÔNG ô chọn Khách sạn (dev 2026-12-13, decisions #13): khách sạn = đơn vị của vai trò, máy chủ tự suy. Cột «Mã cấu hình» ẩn mặc định; hộp và câu báo nêu ý nghĩa, không nêu mã. Không Excel, không phân trang.

## 5. Functions / Endpoints (5 action)
| Action | Quyền | Luật |
|---|---|---|
| GetBindings | Index | R-02-12-19 (bảy dòng cố định, thứ tự theo danh mục), R-02-12-1 |
| SearchHotels | Index | A-88: khách sạn được phép |
| SearchEligibleServices | Index | R-02-12-10 |
| SaveBinding | Edit | R-02-12-2…9, 13, 15, 17, 18 (Gán + Đổi) |
| DeleteBinding | Delete | R-02-12-15…18 (Bỏ gán) |

## 6. Validation / 9. Edge cases
- `BindingCode` ngoài bảy mã ⇒ `BINDING_CODE_INVALID` (R-02-12-2). `ServiceId` trống ⇒ `REQUIRED` «Dịch vụ không được để trống».
- Dịch vụ khác khách sạn ⇒ 403; không đủ điều kiện (loại Revenue + RequireRoom, Status; riêng `DEPOSIT`: loại Payment + PaymentKind Deposit + loại / dịch vụ Status — R-02-12-20, câu «Dịch vụ phải thuộc khách sạn này, đang sử dụng và thuộc loại dịch vụ Payment có loại thanh toán Đặt cọc») ⇒ `SERVICE_NOT_ELIGIBLE`; `BillType` 1 ⇒ `SERVICE_BILL_ITEMS`; `IsDiscountTrans` ⇒ `SERVICE_DISCOUNT`; `CANCEL_FEE` / `COMPENSATION` cần `IsNET` ⇒ `SERVICE_ISNET_REQUIRED`; đã gán mã khác ⇒ `SERVICE_ALREADY_BOUND` (R-02-12-4…8).
- `hotelId` ngoài tập được phép ⇒ 403 (A-88). Đổi sang chính dịch vụ đang gán ⇒ không ghi. Hai request cùng gán một dịch vụ ⇒ chỉ mục duy nhất `(HotelId, ServiceId)` chặn ⇒ `SERVICE_ALREADY_BOUND`.
- Dịch vụ không xoá / không ngừng được khi đang gán — quy tắc ở module Service (R-02-10-36).

## 7. Permission matrix
`HotelServiceBinding/Index · Edit · Delete` (mỗi action ĐÚNG MỘT quyền; `Detail` BỎ 2026-12-03 — không endpoint / nút nào dùng, A-142, decisions #7; sso-072 không còn khai). Menu «Gán dịch vụ cấu hình» (route `hotel-service-binding`) ở «Thiết lập ▸ Dịch vụ và sản phẩm» (nhóm `DV`, thứ tự 3 — nguồn `scripts/sql/2026-11-29_sso-096_sap-xep-menu-pms.sql:81`, script sắp menu chạy SAU `2026-11-22_sso-072_service.sql` nơi khai chức năng / quyền).

## 10. Notes
Khoá tổ hợp `(HotelId, BindingCode)`, KHÔNG `Id` ⇒ nhật ký ghi bằng Id đối tượng `0` kèm mã gán trong chữ (R69). Chữ nhật ký dùng `ChangeLogText`. KHÔNG `UpdateWhereAsync` / `ExecuteUpdate` (A-85).

## 12. Screen inventory
| Màn | Loại | uses |
|---|---|---|
| HotelServiceBindingList (G1) | list cố định 6 dòng | GetBindings · DeleteBinding |
| HotelServiceBindingForm (G2) | form-dialog·dual `dialog-md` | SaveBinding · SearchEligibleServices |
| Xác nhận Bỏ gán (G3) | confirm `dialog-md` (extraScreens) | DeleteBinding |
