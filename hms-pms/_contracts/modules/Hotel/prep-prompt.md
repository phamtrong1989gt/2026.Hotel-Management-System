# prep-prompt — Hotel (dev chốt 2026-11-22)

> Ráp bởi `/gen-module 07` từ: prompt `_plan/prompts/07-Hotel.md`, chức năng `_architecture/features/F-02-01-khach-san.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M6, UI-02-01-1…13; quy tắc R-02-01-1…R-02-01-53), DDL `_architecture/sql-table/Hotel.sql` (+ `TaxAndServiceCharge.sql`, `Warehouse.sql`), `MODULES.md` §9.7, §6 (H1, H3), D-18. Dev nói «chốt» (2026-11-22) sau khi chọn ba điểm phạm vi và xác nhận năm điểm ⚠️ (xem «KHÁC VỚI BẢN DEV ĐÃ DUYỆT 2026-11-21» ở cuối). **Nguồn sự thật của quy tắc và giao diện là tệp F-02-01 — prep-prompt này chỉ chốt PHẠM VI và các điểm lệch; không chép lại 53 quy tắc.**

```
Module: Hotel                    (→ sinh vào App.Modules.PMS, moduleName: Main — S1; tên spec = thư mục spec = controller = Hotel; route api/main/Hotel; FE features/main/hotel; entity gốc `Hotel` — 38 cột, MỘT entity)
Các bảng liên quan:
- Hotel → (chính, OWNED — chu-dinh-nghia)         DDL: sql-table/Hotel.sql (đọc từ tệp, KHÔNG dán). KHÔNG có cột HotelId (A-10): KHÔNG phải IHotelScoped.
- TaxAndServiceCharge → (doc-ghi, external)         DDL: sql-table/TaxAndServiceCharge.sql; model + repository TẠO theo B2 (CHƯA có), KHÔNG controller / dịch vụ / DTO — K77 ghi ba dòng mức thuế phí mặc định; hai ô chọn mức mặc định đọc các dòng `Percentage` đang Sử dụng cùng khách sạn
- Warehouse → (doc-ghi, external)                   DDL: sql-table/Warehouse.sql; model + repository TẠO theo B2 (CHƯA có), KHÔNG controller / dịch vụ / DTO — K77 ghi Kho chính `KHO_CHINH`
- adm.Department → Core (lookup, external, chỉ đọc)  bảng lõi đồng bộ từ SSO (PMS KHÔNG ghi); chọn và kiểm đơn vị khi thêm / đổi Code (R-02-01-4, R-02-01-5)
- ApplicationUser → Core (lookup, external)         (cột kiểm toán CreatedUser / UpdatedUser)
- 17 bảng khác của prompt: 4 bảng ĐÃ ĐỦ (Customer, Product, Service, Unit — dùng nguyên, KHÔNG sửa) + 13 bảng CHƯA CÓ (Floor, HotelServiceBinding, NotificationRule, NotificationTemplate, Partner, ProductsService, Room, RoomBlock, RoomType, ServiceType, TimeSystem, Transaction, Zone) → KHÔNG TẠO model lượt này: chỉ cần cho F-02-14 / F-02-15 (HOÃN) và cho đếm tham chiếu DC-12 (đếm bằng truy vấn, không cần model — xem RULE). `entity-reuse-check` sau sinh sẽ vẫn báo 13 bảng này «CHƯA CÓ» — KỲ VỌNG, không phải lỗi.

── DB TABLE ──
sql-table/Hotel.sql   (Id, Code, Name, TaxCode, Address, Phone, Email, Fax, CompanyName, CompanyReportTitle1/2, Logo, SettingCheckInTime, SettingCheckOutTime, MinutesBlock, 13 tham số vận hành, ReservationRetentionYears, ChannelSyncEnabled, ChannelSyncChangedAt, DefaultServiceCharge, DefaultTaxRate, DepartmentMappingId, Status + AUD4; UX_Hotel_Code, UX_Hotel_Name, UX_Hotel_DepartmentMappingId)
sql-table/TaxAndServiceCharge.sql · sql-table/Warehouse.sql   (chỉ để tạo model + repository)

── PHẠM VI LƯỢT NÀY (dev chốt 2026-11-22; lệch kế hoạch MODULES §9.7 — nêu ở «KHÁC VỚI BẢN DEV ĐÃ OK») ──
CÓ: toàn bộ F-02-01 (M1 danh sách · M2 hộp thêm K77 · M3 hộp khách sạn CHỈ TAB 1 · M4 cảnh báo mềm · M5 cảnh báo Ngừng sử dụng · M6 lý do kênh bán) + `IHotelResolver` THẬT + giao diện H3 tối thiểu (`IEventPublisher` / `IEventHandler`, bản đầu GHI LOG).
HOÃN (ghi `MỘT PHẦN` ở MODULES.md, KHÔNG sinh): F-02-14 Kiểm tra sẵn sàng · F-02-15 Sao chép danh mục · nút «Kiểm tra sẵn sàng» / «Sao chép danh mục từ khách sạn khác» ở tab 1 (không hiện) · tab 2–7 của M3 (mỗi module sau — Zone, Floor, RoomType, Room, Service…, Product — tự thêm tab của mình, MỘT dòng ở tệp nối chung, có khoá) · EV-18 chưa có bên nhận (MOD-11 #24): chưa tạo `TimeSystem`.

── MÀN HÌNH ──                          (đã [dev duyệt 2026-11-21]; chi tiết ở mục Giao diện của F-02-01)
1. Danh sách [list]  (M1, F-02-01)
   Cột: ô chọn dòng (colSelect, ĐẦU TIÊN) · STT · Mã · Tên · Mã số thuế · Địa chỉ · Điện thoại · Email · Trạng thái (Ngày tạo, Ngày sửa ẩn) · Sắp xếp mặc định Code tăng dần (R-02-01-51) · phân trang 50, tối đa 100
   Lọc: chip Trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); tìm ở TIÊU ĐỀ CỘT (Mã, Tên, Mã số thuế, Điện thoại, Email — Địa chỉ không tìm) — KHÔNG ô tìm nhanh riêng (L4)
   Nút trang: Thêm mới, Xuất Excel, Lịch sử · Nút dòng: Sửa (bấm đúp cũng mở) · Chọn dòng ⇒ «Hành động (N)» chỉ có «Xuất đã chọn»
   KHÔNG Nhập Excel, KHÔNG Xoá (không endpoint), KHÔNG «Đặt Sử dụng / Ngừng sử dụng» hàng loạt
2. Thêm khách sạn [form-dialog, dialog-fullscreen, không footer]  (M2, K77) — thân = tab 1; nút chính ở đầu hộp «Thêm khách sạn»; công tắc Trạng thái bật + khoá; công tắc kênh bán khoá Tắt; hai ô thuế phí mặc định khoá 5% / 10%; ô «Đơn vị / Mã» là select-api đơn vị lõi (mã khác rỗng, Status true, chưa gắn khách sạn), điền sẵn Tên
3. Hộp khách sạn [multi-tab-dialog, dialog-fullscreen, không footer]  (M3) — CHỈ tab 1 «Thông tin chung» (6 nhóm, 13 tham số đúng thứ tự SRS); nút Lưu ở ĐẦU hộp (UI-02-01-4); dải tóm tắt (Mã · Trạng thái · Kết nối kênh bán · Sửa lần cuối); công tắc kênh bán NGOÀI form; Lịch sử, Tải lại
4. Cảnh báo trước khi lưu [confirm, dialog-md, Vẫn lưu / Quay lại sửa]  (M4) — gộp mọi cảnh báo mềm của lần lưu (MST, email, điện thoại, ngày lùi > 31 ngày, đổi Code của khách sạn đã có)
5. Cảnh báo Ngừng sử dụng [confirm, dialog-md, Ngừng sử dụng / Huỷ]  (M5) — bảng «bảng — số bản ghi tham chiếu» (DC-12); chặn trước nếu ChannelSyncEnabled
6. Lý do kết nối kênh bán [confirmWithNote, dialog-md]  (M6) — lý do bắt buộc 1–500 ký tự

── NGUỒN DỮ LIỆU ──
(a) Operational (mặc định). `Hotel` là dữ liệu CHUNG toàn công ty, KHÔNG lọc theo khách sạn (R-02-01-48, A-10). `TaxAndServiceCharge` / `Warehouse` có HotelId ⇒ `IHotelScoped` + repository kế thừa `HotelScopedRepository<T,TRepo>` (H1).

── RULE (nghiệp vụ — nguồn: F-02-01) ──
- Status = classification toggle (Sử dụng / Ngừng sử dụng). KHÔNG xoá (R-02-01-36). Ngừng sử dụng: chặn nếu ChannelSyncEnabled (R-02-01-38); đếm tham chiếu DC-12 theo danh sách logic ở `sql-table/_config.json` (mọi bảng mang cột HotelId, trừ Hotel — R-02-01-37) BẰNG TRUY VẤN ĐẾM (không cần model của module khác); tổng > 0 ⇒ M5, chỉ ghi khi xác nhận.
- Code / Name: bắt buộc, bỏ khoảng trắng đầu cuối, duy nhất VĨNH VIỄN không phân biệt hoa thường kể cả Ngừng sử dụng (R-02-01-1…3). Code = mã `adm.Department` + `DepartmentMappingId` = Id đơn vị (R-02-01-4, A-83); sửa Code ⇒ kiểm lại + cập nhật DepartmentMappingId + cảnh báo (R-02-01-5).
- K77 = MỘT giao dịch (R-02-01-30): ghi Hotel (Status true) + 3 dòng TaxAndServiceCharge (Tax 8 · Tax 10 · ServiceCharge 5; R-02-01-31) + `DefaultServiceCharge` 5 / `DefaultTaxRate` 10 + Kho chính `KHO_CHINH` (R-02-01-32) + phát EV-18 qua `IEventPublisher` (HotelId + InitialBusinessDate; R-02-01-33). Ngày bắt đầu: ≤ hôm nay + 1 ⇒ CHẶN; < 2000-01-01 ⇒ CHẶN; lùi > 31 ngày ⇒ cảnh báo (R-02-01-27…29). Bất kỳ phần nào lỗi ⇒ không tạo gì. Bản ghi con mang HotelId của khách sạn MỚI (khác ngữ cảnh hiện tại) ⇒ xem EXTRA («đường ghi tường minh của H1»).
- Tham số vận hành: miền giá trị do MÁY CHỦ kiểm (R-02-01-12…23); cột NOT NULL có DEFAULT mà để trống ⇒ lưu mặc định, không báo bắt buộc (R-02-01-13); `ChannelSyncEnabled` / `ChannelSyncChangedAt` CHỈ do action công tắc ghi, nút Lưu bỏ qua (R-02-01-40…42, 44).
- Cảnh báo mềm: lệnh mang cờ xác nhận (bit, không lưu ở Hotel, mặc định false); chưa xác nhận ⇒ máy chủ từ chối kèm danh sách cảnh báo (R-02-01-53).
- Lệnh Sửa: `Status` kiểu `bool?` + `[Required]` + guard `is null` (KHÔNG `required bool`, KHÔNG mặc định `= true` — host dùng Newtonsoft).
- Nhật ký: adm.Log MỘT dòng mỗi trường đổi, `Action` = «trường: cũ → mới» (A-67; R-02-01-26, 42); thêm = hành động `CreateHotel`.
- `IHotelResolver` THẬT (thay `NotConfiguredHotelResolver` của H1): đọc `Hotel.DepartmentMappingId` BẰNG DbContext / kết nối RIÊNG (KHÔNG `OperationalContext` của request, KHÔNG entity có phạm vi); cache bộ nhớ theo đơn vị, tối đa 5 phút, XOÁ cache khi K77 và khi đổi Code / DepartmentMappingId; đăng ký DI đè bản mặc định; test (đơn vị chưa gán ⇒ null ⇒ chặn; cache; xoá cache).
- H3 tối thiểu: `IEventPublisher` / `IEventHandler` trong Main (D-04), bản đầu ghi log, chưa outbox (A-55 chờ lõi); không bảng EventOutbox / EventInbox.
- XUẤT EXCEL: `POST /Export`, quyền `Export` RIÊNG, TOÀN BỘ bản ghi khớp bộ lọc + tìm; «Xuất đã chọn» theo Id. listStandard: `exclude: [import]` (lý do: tạo khách sạn là giao dịch K77, nhập Excel không thay được) + `pageSize: { default: 50, max: 100 }`.
- Quyền (Controller/Action, A-09): Hotel/Index · Detail · Edit · Export · Create (riêng, tệp luồng §3) + MỘT action riêng cho công tắc kênh bán (tên đề xuất `ChannelSync`, `default: deny` nếu SSO biểu diễn được; không ⇒ GAP + `_pending`). KHÔNG `Delete`, KHÔNG `Import`. Script đăng ký SSO `sso-NNN` (`@AppCode = hms`) — dev tự chạy.
- Logo: ct-upload-file + File API, lưu đường dẫn ≤ 200 (OQ-M02-009, UI-02-01-8).

Hint: Module lớn nhất đợt 1 (38 cột, K77 nhiều bảng, 53 quy tắc) + hạ tầng mở khoá H1. Quy ước dự án: `_architecture/_session/conventions.md`; H1: README `App.Modules.PMS/HotelScope`.
```

## KHÁC VỚI BẢN DEV ĐÃ DUYỆT 2026-11-21 (dev xác nhận «chốt» 2026-11-22)
1. **Phạm vi:** bỏ F-02-14, F-02-15 (HOÃN) và tab 2–7; thêm `IHotelResolver` thật + H3 tối thiểu (không có trong prompt `07-Hotel.md`).
2. **Bộ list (UI-02-01-3):** bản duyệt 2026-11-21 «không Xuất / Nhập / chọn dòng / hàng loạt (C3)»; nay **Xuất Excel CÓ + chọn dòng + Xuất đã chọn** (luật gen-module A-81: «SRS không đòi» không phải lý do tắt), **Nhập TẮT**, **Xoá TẮT**, **không bật/tắt hàng loạt** (lý do ở từng mục RULE).
3. **Controller `Hotel` không lọc theo khách sạn:** ai có quyền `Hotel/Edit` sửa được mọi khách sạn (R-02-01-48, D12).
4. **Quyền thêm** action riêng cho công tắc kênh bán (tên chưa có trong tệp luồng).
5. **EV-18** phát qua giao diện H3 tối thiểu, chưa có bên nhận ⇒ chưa tạo `TimeSystem`.
6. **Tab 2–7 không dựng** (UI-02-01 / `00_index` SRS: 7 tab).
7. **(dev, 2026-11-22, sau bước spec — GAP G2)** K77 ghi `TaxAndServiceCharge` / `Warehouse` cho khách sạn MỚI ⇒ **bổ sung vào H1 một đường GHI hẹp** (chỉ INSERT, chỉ cho Id của `Hotel` vừa được thêm TRONG CÙNG request và giao dịch, mặc định đóng), làm bằng chuỗi `H1 - BE` + review bảo mật TRƯỚC khi chạy `#7 - BE`. Không nới bộ lọc, không `IgnoreQueryFilters` / SQL thô.
8. **(dev, 2026-11-22)** KHÔNG thêm `ExportDetail`; chấp nhận cảnh báo r83 LS6 (D3 của agent spec).
9. **UI/UX:** M2 / M3 phức tạp (≈ 32 ô, 6 nhóm) — Bước 1b HOÃN, ghi nợ `ui-debt.md`; dùng nguyên thiết kế đã duyệt của F-02-01.
