# prep-prompt — EInvoiceProvider (dev chốt 2026-11-28)

> Ráp ở Bước 1 của `/gen-module 33 36 40` từ: prompt `_plan/prompts/33-EInvoiceProvider.md`, chức năng `F-09-04-cau-hinh-nha-cung-cap-va-thiet-lap` (R-09-04-1…42) và `F-09-05-anh-xa-muc-thue` (R-09-05-1…24) — nguồn chuẩn của quy tắc và giao diện, đã sửa theo A-100; DDL ở `_architecture/sql-table/`. Dev nói «chốt hết theo đề xuất» (2026-11-28) — mọi mục DEV CHỐT là CHỐT (đã chép sang `_session/decisions.md`).

```
Module: EInvoiceProvider   (moduleName: Main; spec = thư mục = EInvoiceProvider; HAI controller: EInvoiceProvider (route api/main/EInvoiceProvider) và EInvoiceTaxRateMap (route api/main/EInvoiceTaxRateMap); FE features/main/einvoice-provider (+ einvoice-tax-rate-map nếu tách thư mục); entity gốc EInvoiceProviderConfig)
Các bảng liên quan:
- EInvoiceProviderConfig → (chính, OWNED)        sql-table/EInvoiceProviderConfig.sql (CHƯA có model; ApiSecret [EncryptedColumn(3072)] cột ApiSecretEnc)
- EInvoiceProviderConfigValue → (con, OWNED)     sql-table/EInvoiceProviderConfigValue.sql (Value [EncryptedColumn(6144)] cột ValueEnc)
- EInvoiceSetting → (OWNED, một hàng mỗi khách sạn)
- EInvoiceTaxRateMap → (OWNED, xoá cứng)
- EInvoice → (external, CHỈ ĐỌC: đếm hoá đơn dùng cấu hình, hoá đơn Signed chưa phát hành; CHƯA có model ⇒ tạo model + repository đọc)
- Transaction, Hotel → (external — chỉ đọc)
- CommandRequest → (external, đọc-ghi theo RequestId)

── MÀN HÌNH ──
M1 Trang «Cấu hình hoá đơn điện tử» [settings-page ba thẻ: lưới cấu hình · thiết lập (lưu riêng) · bộ chuyển đổi đã cài]
M2 Hộp cấu hình [form-dialog dialog-lg, một hộp thêm và sửa]
M3 Xác nhận đóng dòng cũ [confirm md] · M4 Xác nhận xoá giá trị khoá [confirm md] · hộp bảng khả năng [detail-dialog xl] (F-09-04 mục Giao diện M6)
M5/M7/M8 theo F-09-05: màn «Ánh xạ mức thuế» [list không phân trang + khung chưa ánh xạ] · hộp ánh xạ [form-dialog md] · xác nhận xoá [confirm sm]

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId)

── RULE ── theo F-09-04 R-09-04-1…42, F-09-05 R-09-05-1…24 và hai bảng «Ngoại lệ & mã lỗi».

DEV CHỐT
1. Khoá nhà cung cấp mã hoá ở cột bằng cơ chế lõi (utilities.EncryptedColumn); API KHÔNG trả giá trị; null = giữ, chuỗi rỗng = xoá; nhật ký chỉ «đã đổi» (R-09-04-9, -10, -37, -38).
2. Mức thuế lạ: liệt kê ở khung chưa ánh xạ kèm «Sửa tay trên hoá đơn», không nút Thêm ánh xạ.
3. Quyền: EInvoiceProvider/Index · Create · Edit · EditSetting; EInvoiceTaxRateMap/Index · Create · Edit · Delete · SeedDefault.
4. Hai màn đứng riêng, mỗi màn một mục menu.
5. KHÔNG Xuất / Nhập Excel, KHÔNG hàng loạt; cấu hình KHÔNG Xoá. Mục «Quyền cần seed» của prompt (bộ list chuẩn) không áp.
6. M2 phức tạp ⇒ HOÃN UI/UX: sinh bản cơ bản theo ux/kinds + control có sẵn, không CSS riêng; ghi nợ.
KHÔNG sinh: Kiểm tra kết nối (đợt sau, D87) và mọi lời gọi mạng tới nhà cung cấp.
```
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`; không `[CategorySql]` / cache danh mục cho entity theo khách sạn).
- Cột mã hoá đã đổi trên HMS.OPER bằng `scripts/sql/2026-11-28_einvoice-ma-hoa-khoa-nha-cung-cap.sql` (đã chạy). Khoá chủ `Crypto__PartnerKeyEncryptionKey` đã có dòng trong `BE/App.Api.PMS/.env` (không đọc, không in giá trị).
- Danh sách bộ chuyển đổi (MINVOICE, FAST, VIETTEL) là bản KHAI BÁO tĩnh trong mã: khoá riêng, cờ bắt buộc, bảng khả năng (R-09-04-8, -26).
