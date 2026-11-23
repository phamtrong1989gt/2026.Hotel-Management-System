# Prep-prompt — PartnerGroup (#18) — DEV CHỐT 2026-11-23

> Ráp ở Bước 1 của `/gen-module 17 18 25` (dev: «hốt hết theo đề xuất»). Nguồn: `_plan/prompts/18-PartnerGroup.md` + `_architecture/features/F-03-01-nhom-nguon-khach.md` + `_architecture/_session/decisions.md` **A-93**. Tệp này THẮNG prompt module và mục Giao diện cũ khi lệch. Chức năng đã có khối chú thích «Giai đoạn bộ sinh #18».

Module: Main                       (MỘT module / MỘT thư mục spec `PartnerGroup`; controller chính `PartnerGroup`; route `api/main/PartnerGroup`)

Các bảng liên quan:
- `PartnerGroup` → (chính; sở hữu — model + EF + repository CHƯA CÓ ⇒ TỰ TẠO, `IHotelScoped`)
- `Partner` → (chi-doc; model + EF + repository CHƯA CÓ ⇒ TỰ TẠO tối thiểu, CHỈ để ĐẾM `PartnerGroupId`; module #19 sẽ sở hữu — KHÔNG controller / dịch vụ / DTO)
- `Hotel` · `Reservation` · `TicketPriceForDay` · `TicketPriceForHour` · `TicketPriceEALCheckIn` → (lookup, external) — ĐÃ CÓ; dùng nguyên

── DB TABLE ──   (đọc `_architecture/sql-table/`, KHÔNG dán DDL)
PartnerGroup.sql · Partner.sql · Hotel.sql · Reservation.sql · TicketPriceForDay.sql · TicketPriceForHour.sql · TicketPriceEALCheckIn.sql

── DEV CHỐT 2026-11-23 (ghi đè prompt module / Giao diện cũ; chi tiết ở A-93) ──
1. **Ô «Khách sạn» ở bộ lọc = ĐỌC CHÉO tường minh CHỈ-ĐỌC** (R-03-01-2; Q-74(b)): máy chủ trả danh sách mọi khách sạn đang Sử dụng (VW-07); chọn khách sạn khác khách sạn đang mở ⇒ màn CHỈ ĐỌC (nhãn «Đang xem khách sạn <tên> (chỉ đọc)»; khoá Thêm mới · Sửa · Xoá · Lưu · hàng loạt · Nhập Excel); đổi về khách sạn đang mở ⇒ mở lại nút ghi. Lệnh GHI mang `HotelId` khác khách sạn của vai trò ⇒ 403 (A-84); đọc chéo đi bằng đường TƯỜNG MINH của H1 (kiểm quyền `Index`) — agent tìm đường có sẵn trong `HotelScopedRepository` / `HotelContextExtensions` (cách `HotelServiceBinding` #15 làm ô lọc Khách sạn; Q-74(b) nêu `GetAllFromHotelAsync`); KHÔNG nới repository mặc định, KHÔNG sửa `HotelContext`; thiếu đường ⇒ THÊM phương thức vào repository của module + `GAPS`. Test: đọc khách sạn khác được ở `SearchPaged`, GHI khách sạn khác ⇒ 403.
2. **Danh sách chuẩn ĐẦY ĐỦ** (Xuất · Nhập Excel · ô chọn dòng + hàng loạt Đặt Sử dụng / Ngừng sử dụng / Xoá). Xoá và hàng loạt Xoá: đếm DC-12 ở `Partner.PartnerGroupId` · `Reservation.PartnerGroupId` · `TicketPriceForDay` / `ForHour` / `EALCheckIn.PartnerGroupId` bằng `createCountConfirm` / `createGuardedBulkConfirm` (recipe B24; chặn «Không thể xoá vì đã có N bản ghi khác sử dụng»). **Ngừng sử dụng KHÔNG cảnh báo đếm** (R-03-01-12 — khác Zone / Floor): thao tác đơn và hàng loạt Ngừng sử dụng chỉ cần xác nhận thường.
3. Cờ `IsOta` (ô tick «Nhóm OTA», mặc định false, sửa mọi lúc); `Code` ≤ 50 + `Name` ≤ 200, bỏ khoảng trắng đầu cuối, duy nhất trong khách sạn KHÔNG phân biệt hoa thường kể cả Ngừng sử dụng (R-03-01-5 / 6 / 8; tự pre-check như Floor + bắt `IsUniqueViolation`); `Code` đổi được khi sửa (R-03-01-9); KHÔNG ô Ghi chú (R-03-01-22); KHÔNG dữ liệu khởi tạo (R-03-01-21).
4. Tìm `Code` / `Name` (chứa, không phân biệt hoa thường); lọc Trạng thái; sắp `Id` giảm dần; 50 dòng, tối đa 100 (R-03-01-20).
5. Mọi màn ĐƠN GIẢN (M2 bốn ô) ⇒ KHÔNG nợ UI/UX, KHÔNG `ui-debt.md`.

── MÀN HÌNH ──   (→ /analyst; API DERIVE từ màn)
G1. Danh sách Nhóm đối tác [list] — ô lọc Khách sạn (mục 1) + chip Trạng thái + tìm ở tiêu đề cột; cột STT · Mã · Tên · Nhóm OTA · Trạng thái · Ngày tạo · Ngày sửa; nút trang Thêm mới · Xuất Excel · Nhập Excel · Lịch sử; hàng loạt như mục 2.
G2. Hộp thêm / sửa [form-dialog·dual] — Mã* · Tên* · Nhóm OTA (tick) · Trạng thái (bật sẵn); Xoá chỉ khi sửa.
G3. Xác nhận xoá [confirm] — hộp đếm tham chiếu B24.
G4. Hộp Nhập Excel (lõi).

── QUYỀN (mỗi action đúng MỘT quyền — R67/R73; `permission_registry: sso`) ──
`PartnerGroup/Index · Detail · Edit · Delete · Export · Import(=Edit)` (`Index` cũng cho đọc chéo khách sạn); hàng loạt dùng quyền hành động đơn. Script SSO `scripts/sql/2026-11-23_sso-076_partner-group.sql` (menu «Nhóm đối tác» trong nhóm của MOD-03 / đối tác theo khuôn script; sau `sso-075`; dev tự chạy).

── RULE ──
- Nguồn chân lý: các dòng `R-03-01-*` (22) — KHÔNG chép lại, trích mã. Đối chiếu R-… TRƯỚC khi viết spec (lessons #4).
- Danh mục THEO KHÁCH SẠN (`IHotelScoped`; A-83 / A-84 / A-85): `HotelId` suy từ vai trò; `HotelId` bất biến; KHÔNG `UpdateWhereAsync` / `ExecuteUpdate`; nhật ký đổi giá trị MỘT dòng mỗi trường cũ → mới (A-67).
- Dùng helper lõi trước khi tự viết (lessons #2): `ListStandard`, `ChangeLogText`, `ToDisplayName`, `StatusCountBuilder` (chip), `IExportRowsEnricher` nếu `export.json` có cột tra cứu (lessons #11), `createCountConfirm` / `createGuardedBulkConfirm` (lessons #5); hàng lọc dựng khoá `<cột>_find` (lessons #1); đếm test bằng filter có dấu chấm cuối (lessons #10); lệnh Sửa có bool / enum: nullable + `[Required]` (lessons #13); hàng loạt «nhập một giá trị» khoá idempotency mang giá trị (lessons #12).
- **Tra cứu rẻ:** xem mẫu bằng `module-outline.mjs` (mặc định `--budget 14` KB); tìm kiếm bằng `code-find.mjs` (trần 30 dòng) thay `grep -rn`; tệp chức năng đọc theo mục bằng `feature-section.mjs <F-NN-NN> --for be|fe`; tóm tắt sinh từ mã: `be-core-api.md` · `fe-platform-api.md` · `fe-control-inputs.md`; GỘP các lệnh độc lập vào MỘT lượt.
- Mẫu: `Zone` (khuôn H1 + list chuẩn + đếm + hàng loạt), `HotelServiceBinding` (ô lọc Khách sạn do máy chủ trả, A-88).

Hint: PartnerGroup #18 — nhóm đối tác của MỘT khách sạn (cờ OTA); mở khoá #19 Partner và #21–#23 bảng giá vé.
