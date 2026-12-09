---
module: EInvoiceProvider
module_no: 9
plan_no: 33
features: [F-09-04, F-09-05]
version: 1
updated: 2026-11-28
nguon: prep-prompt.md (DEV CHOT 1-6) · F-09-04 · F-09-05 · A-100
---

# PRD — EInvoiceProvider (Cấu hình hoá đơn điện tử + Ánh xạ mức thuế) — MOD-09 · F-09-04 · F-09-05

> Quy tắc KHÔNG chép lại: nguồn chuẩn là `_architecture/features/F-09-04-cau-hinh-nha-cung-cap-va-thiet-lap.md` (R-09-04-1…42, bảng mã lỗi) và `F-09-05-anh-xa-muc-thue.md` (R-09-05-1…24, bảng mã lỗi), đã sửa theo A-100.
> Một module spec, HAI controller. Khung buộc một tên cho thư mục spec / `module:` / controller (screens-check C26 / C34, R84) ⇒ phần của controller thứ hai nằm ở thư mục con `EInvoiceTaxRateMap/` (api.yaml · screens.yaml · model.yaml · module.yaml) — GAP báo ở báo cáo sinh.

## 0. Executive Summary
Quản trị viên khai nhà cung cấp hoá đơn điện tử của khách sạn đang mở (một dòng mỗi lần đổi, khoá mã hoá ở cột, không hiện lại), lưu thiết lập của module và xem bảng khả năng bốn bộ chuyển đổi (ba nhà cung cấp thật + bộ giả lập SIMULATOR, #34 — bản khai báo tĩnh). Kế toán khai ánh xạ mức thuế sang loại thuế suất và xem khung mức chưa ánh xạ. KHÔNG gọi nhà cung cấp qua mạng, KHÔNG Kiểm tra kết nối (đợt sau, D87).

## 1. Mục đích
CF-02 (nhà cung cấp), CF-09 / CF-14 / CF-23 (thiết lập), BR-M09-078…083 (ánh xạ). Chuẩn bị dữ liệu cho lập, ký và phát hành hoá đơn (F-09-01, F-09-02 — chưa sinh).

## 2. Schema (DDL ở `_architecture/sql-table/` là nguồn chuẩn)
| Bảng | Vai trò | Ghi chú |
|---|---|---|
| `EInvoiceProviderConfig` | sở hữu | `ApiSecretEnc` varbinary(3072) `[EncryptedColumn]`; không xoá (R-09-04-15) |
| `EInvoiceProviderConfigValue` | sở hữu (con) | `ValueEnc` varbinary(6144) `[EncryptedColumn]`; duy nhất (ProviderConfigId, KeyName); không xoá dòng |
| `EInvoiceSetting` | sở hữu | một dòng mỗi khách sạn (R-09-04-27) |
| `EInvoiceTaxRateMap` | sở hữu | xoá cứng (R-09-05-14) |
| `EInvoice` | CHỈ ĐỌC | model đủ cột; chỉ đọc `Id`, `Status`, `InvoiceNumber`, `ProviderConfigId` (R-09-04-14, -39) |
| `Transaction`, `Hotel` | chỉ đọc | khung chưa ánh xạ (R-09-05-16), tên khách sạn |
| `CommandRequest` | đọc-ghi | `RequestId` (R-09-04-33, R-09-05-19) |

Cột mã hoá trên CSDL dev đã chuyển bằng `scripts/sql/2026-11-28_einvoice-ma-hoa-khoa-nha-cung-cap.sql` (không viết lại).

## 5. Functions / Endpoints (14 action, hai controller)
| Controller / action | Quyền | Quy tắc |
|---|---|---|
| EInvoiceProvider `GetOverview` | Index | R-09-04-20, -22, -42 |
| EInvoiceProvider `SearchPaged` | Index | R-09-04-39, -40 |
| EInvoiceProvider `GetById/{id}` | Index | R-09-04-9, -16, -38 |
| EInvoiceProvider `GetAdapters` | Index | R-09-04-8, -26 |
| EInvoiceProvider `GetSetting` | Index | R-09-04-27 |
| EInvoiceProvider `CreateEInvoiceProvider` | Create | R-09-04-3…8, -11…14, -19, -33, -34, -36, -37, -41 |
| EInvoiceProvider `Edit` | Edit | R-09-04-3…12, -16, -18, -23, -33…37 |
| EInvoiceProvider `EditSetting` | EditSetting | R-09-04-27…33, -36 |
| EInvoiceTaxRateMap `GetOverview` | Index | R-09-05-16, -17 |
| EInvoiceTaxRateMap `GetById/{id}` | Index | R-09-05-1 |
| EInvoiceTaxRateMap `CreateEInvoiceTaxRateMap` | Create | R-09-05-3…7, -19, -22 |
| EInvoiceTaxRateMap `Edit` | Edit | R-09-05-6, -13, -19, -22 |
| EInvoiceTaxRateMap `Delete/{id}` | Delete | R-09-05-14, -19, -22 |
| EInvoiceTaxRateMap `SeedDefault` | SeedDefault | R-09-05-9, -10, -19, -22 |

KHÔNG có: Xoá cấu hình (R-09-04-15 — không khai route, gọi thẳng bị khung từ chối 404 / 405), `TestConnection` (R-09-04-24, -25), Xuất / Nhập Excel, hàng loạt (DEV CHỐT 5).

## 6. Validation
- Cấu hình: R-09-04-3 (bắt buộc, độ dài, bỏ khoảng trắng) · R-09-04-4 (https; ngoại lệ máy cục bộ khi Thử; [AI-PROPOSED] từ chối địa chỉ chứa `tên:mật khẩu@`) · R-09-04-5…8 (bộ chuyển đổi, khoá bắt buộc, khoá ngoài danh sách) · R-09-04-11, -12 (khoảng hiệu lực) · R-09-04-16 (ô khoá).
- Khoá: null = giữ · chuỗi rỗng = xoá · chỉ khoảng trắng = để trống (giữ) · đổi `ProviderCode` thì giá trị cũ không còn tính (R-09-04-9).
- Thiết lập: R-09-04-28. Ánh xạ: R-09-05-3…7, -13.

## 7. Permission matrix
`EInvoiceProvider/Index · Create · Edit · EditSetting`; `EInvoiceTaxRateMap/Index · Create · Edit · Delete · SeedDefault` (DEV CHỐT 3; SSO `hms`, script `2026-11-28_sso-089_einvoice-provider.sql`; không cấp quyền cho vai trò).

## 9. Edge cases
- Hai lệnh đồng thời thêm cấu hình: giao dịch Serializable đọc lại dòng của khách sạn; lệnh sau thấy dòng mở đã đổi ⇒ `ERR-STATE`, hoặc deadlock ⇒ câu «thử lại» ([AI-PROPOSED], không lưu `RequestId`).
- Hộp sửa mở trước khi dòng bị đóng / tắt, hoặc người khác đã sửa dòng (bất kỳ trường nào) ⇒ `ERR-STATE` «Trạng thái hoá đơn đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại.», không ghi (lệnh Sửa mang `ExpectedEffectiveTo`, `ExpectedIsActive` và `ExpectedUpdatedDate` — mốc `UpdatedDate`, chưa sửa thì `CreatedDate`, so theo tick; thiếu mốc ⇒ từ chối «Mốc thời gian lúc mở hộp không được để trống»; A-140 C2 ✅ Cert) [AI-PROPOSED].
- Mức 0 chỉ một loại (R-09-05-11); mức lạ vẫn liệt kê, không ánh xạ được (R-09-05-12, -16).
- Sửa ánh xạ có khoá lạc quan (A-145 — dev chốt): hộp gửi `ExpectedUpdatedDate` của dòng lúc mở; người khác đã đổi loại thuế suất ⇒ `ERR-STATE` «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại», hộp nạp lại dòng; Xoá gặp ghi chen ⇒ `ERR-STATE`, không xoá.
- Lưu thiết lập khi khách sạn đổi giữa chừng (đọc lại / gửi) ⇒ dừng, báo «khách sạn đã đổi», nạp lại theo khách sạn mới — không ghi giá trị của khách sạn cũ sang khách sạn mới (A-145, lessons #25).
- Thiếu khoá chủ ⇒ lệnh ghi lỗi, không lưu bản rõ (R-09-04-9). Lệnh đọc chỉ lấy cờ «đã đặt», không giải mã.

## 10. Notes
- R-09-04-17 (bỏ token đệm): đợt 1 chưa có token đệm (không gọi nhà cung cấp) ⇒ không có gì để bỏ; làm cùng F-09-02.
- Giao diện: cơ bản, UI/UX HOÃN (`ui-debt.md`, DEV CHỐT 6).

## 11. CategoryData
Enum `[CategoryEnum]`: `EInvoiceEnvironment` (khoá `InvoiceEnvironments`), `ETaxRateType` (khoá `TaxRateTypes`). Không `[CategorySql]` (entity theo khách sạn).

## 12. Screen inventory
`screens.yaml` (M1 trang cấu hình, M2 hộp cấu hình, M3 xác nhận đóng dòng cũ, M4 xác nhận xoá khoá, M5 hộp bảng khả năng) · `EInvoiceTaxRateMap/screens.yaml` (M6 màn ánh xạ, M7 hộp ánh xạ, M8 xác nhận xoá).
