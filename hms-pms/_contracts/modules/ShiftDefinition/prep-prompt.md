# Prep-prompt — ShiftDefinition (#25) — DEV CHỐT 2026-11-23

> Ráp ở Bước 1 của `/gen-module 17 18 25` (dev: «hốt hết theo đề xuất»). Nguồn: `_plan/prompts/25-ShiftDefinition.md` + `_architecture/features/F-10-09-danh-muc-ca.md` + `_architecture/_session/decisions.md` **A-94** (+ `modules/RoomBlock/` làm mẫu chống gửi trùng `RequestId`). Tệp này THẮNG prompt module và mục Giao diện cũ khi lệch. Chức năng đã có khối chú thích «Giai đoạn bộ sinh #25».

Module: Main                       (MỘT module / MỘT thư mục spec `ShiftDefinition`; controller chính `ShiftDefinition`; route `api/main/ShiftDefinition`)

Các bảng liên quan:
- `ShiftDefinition` → (chính; sở hữu — model + EF + repository CHƯA CÓ ⇒ TỰ TẠO, `IHotelScoped`; `UpdatedDate` NOT NULL = `CreatedDate` khi tạo — lệch AUD4 đã được dev duyệt, KHÔNG sửa DDL)
- `Shift` → (chi-doc; model + EF + repository CHƯA CÓ ⇒ TỰ TẠO tối thiểu, CHỈ ĐỌC để tính `UsedCount` theo `ShiftDefinitionId`; module #26 sẽ sở hữu — KHÔNG controller / dịch vụ / DTO)
- `CommandRequest` → (doc-ghi; model + EF + repository ĐÃ CÓ từ #12; dùng nguyên)

── DB TABLE ──   (đọc `_architecture/sql-table/`, KHÔNG dán DDL)
ShiftDefinition.sql · Shift.sql · CommandRequest.sql

── DEV CHỐT 2026-11-23 (ghi đè prompt module / Giao diện cũ; chi tiết ở A-94) ──
1. **Chống gửi trùng `RequestId` + `CommandRequest`** cho Thêm · Sửa · Ngừng dùng · Dùng lại (R-10-09-15): TẠO lớp DÙNG CHUNG mới `CommandRequestGuard` ở `Application/` (CHỈ THÊM; API: tra (`HotelId`, `RequestId`) TRƯỚC khi ghi — đã Thành công ⇒ trả kết quả cũ `ERR-DUP` (Status true + IsDuplicate), không ghi lần hai; chỉ lưu `OK` và `ERR-STATE`; mọi từ chối khác KHÔNG lưu) và dùng cho #25. KHÔNG sửa code RoomBlock #12 (đổi #12 sang lớp chung là việc `/vibe` sau; đọc `module-outline.mjs RoomBlock --only be` để giữ ĐÚNG hành vi đã được review). Ghi thiết kế lớp vào `decisions.md`.
2. **Khoá lạc quan** `ExpectedUpdatedDate` (giá trị `UpdatedDate` lúc mở màn) cho Sửa · Ngừng dùng · Dùng lại; lệch ⇒ `ERR-STATE` «Ca đã được người khác đổi, vui lòng tải lại rồi làm lại.» (lưu theo `RequestId`; FE sinh `RequestId` MỚI sau `ERR-STATE`). Tra `RequestId` TRƯỚC khi so `ExpectedUpdatedDate` (R-10-09-15 / 16). Ngừng dùng ca đã ngừng / Dùng lại ca đang dùng ⇒ `ERR-STATE`.
3. **`ConfirmUsed`** khi sửa `Name` / `StartTime` / `EndTime` của ca có `UsedCount` > 0 (R-10-09-13): máy chủ từ chối thiếu xác nhận «Ca đã được dùng, hãy xác nhận lại.» (`USED_CONFIRM_REQUIRED`, KHÔNG lưu theo `RequestId`); FE hiện «Ca này đã được chọn ở [n] ca làm việc. Đổi tên hoặc giờ sẽ đổi nhãn hiển thị của các ca đó. Bạn có chắc muốn lưu?»; chỉ đổi `Order` thì không cần. `UsedCount` = số dòng `Shift` CÙNG khách sạn có `ShiftDefinitionId` = ca (kể cả ca đã đóng).
4. **KHÔNG xoá** (R-10-09-3): không action Delete, không nút Xoá. Chỉ Ngừng dùng / Dùng lại (không hộp xác nhận).
5. **Danh sách:** CÓ Xuất Excel + Nhập Excel (hộp lõi; cột Tên · Giờ bắt đầu · Giờ kết thúc · Thứ tự; mỗi dòng đi qua CÙNG kiểm đầu vào); KHÔNG ô chọn dòng / hàng loạt (mỗi lệnh ghi cần `ExpectedUpdatedDate` riêng) ⇒ `batchActions.presets: []` + ghi `DEVIATIONS`; nhãn trạng thái «Đang dùng / Ngừng dùng» (UI-10-09-1) thay chuẩn «Sử dụng / Ngừng sử dụng»; cột Qua nửa đêm (`IsOvernight` TÍNH RA, không lưu) và Số ca làm việc đã chọn (`UsedCount` TÍNH RA); chip Tất cả · Đang dùng · Ngừng dùng; sắp `Order`, `StartTime`, mã tăng dần; 50 dòng, tối đa 100.
6. `Name` 1–100 ký tự sau trim, duy nhất trong khách sạn KHÔNG phân biệt hoa thường kể cả ca Ngừng dùng («Đã có ca tên [tên] ở khách sạn này.»); giờ HH:mm từ 00:00 đến 23:59, `EndTime` ≠ `StartTime`; `EndTime` < `StartTime` = ca qua nửa đêm; `Order` 0..9999 mặc định max + 1 (R-10-09-4…9). Mỗi lệnh ghi là MỘT giao dịch thường, KHÔNG khoá `TimeSystem` / `Shift`, KHÔNG `ERR-BUSY` / `ERR-DAY` (R-10-09-20).
7. Mọi màn ĐƠN GIẢN (M2 bốn ô) ⇒ KHÔNG nợ UI/UX, KHÔNG `ui-debt.md`.

── MÀN HÌNH ──   (→ /analyst; API DERIVE từ màn)
S1. Danh sách Ca làm việc [list] — chip trạng thái; cột Tên · Giờ bắt đầu · Giờ kết thúc · Qua nửa đêm · Thứ tự · Trạng thái · Số ca làm việc đã chọn; nút trang Thêm ca · Xuất Excel · Nhập Excel · Làm mới · Lịch sử; nút dòng Sửa · Ngừng dùng / Dùng lại.
S2. Hộp thêm / sửa ca [form-dialog·dual] — Tên* · Giờ bắt đầu* · Giờ kết thúc* · Thứ tự*; + hộp xác nhận `ConfirmUsed`.
S3. Hộp Nhập Excel (lõi).

── QUYỀN (mỗi action đúng MỘT quyền — R67/R73; `permission_registry: sso`) ──
`ShiftDefinition/Index · Create · Edit · Deactivate · Reactivate · Export` + `Import` (khung ép về `Edit` nếu bảng R67 buộc — ghi `DEVIATIONS`); `Create` tên chuẩn ép về `Edit` như `CreateRoomBlock` ở #12 (đặt tên action `CreateShiftDefinition` + `permission: Create` nếu cần). Script SSO `scripts/sql/2026-11-23_sso-077_shift-definition.sql` (menu «Ca làm việc» theo khuôn; sau `sso-076`; dev tự chạy).

── RULE ──
- Nguồn chân lý: các dòng `R-10-09-*` (23) — KHÔNG chép lại, trích mã. Đối chiếu R-… TRƯỚC khi viết spec (lessons #4).
- Danh mục THEO KHÁCH SẠN (`IHotelScoped`; A-83 / A-84 / A-85): `HotelId` suy từ vai trò; `HotelId` bất biến; KHÔNG `UpdateWhereAsync` / `ExecuteUpdate`; nhật ký đổi giá trị MỘT dòng mỗi trường cũ → mới (A-67).
- Dùng helper lõi trước khi tự viết (lessons #2): `ListStandard`, `ChangeLogText`, `ToDisplayName`, `StatusCountBuilder` (chip), `IExportRowsEnricher` nếu `export.json` có cột tra cứu (lessons #11), `createCountConfirm` / `createGuardedBulkConfirm` (lessons #5); hàng lọc dựng khoá `<cột>_find` (lessons #1); đếm test bằng filter có dấu chấm cuối (lessons #10); lệnh Sửa có bool / enum: nullable + `[Required]` (lessons #13); hàng loạt «nhập một giá trị» khoá idempotency mang giá trị (lessons #12).
- **Tra cứu rẻ:** xem mẫu bằng `module-outline.mjs` (mặc định `--budget 14` KB); tìm kiếm bằng `code-find.mjs` (trần 30 dòng) thay `grep -rn`; tệp chức năng đọc theo mục bằng `feature-section.mjs <F-NN-NN> --for be|fe`; tóm tắt sinh từ mã: `be-core-api.md` · `fe-platform-api.md` · `fe-control-inputs.md`; GỘP các lệnh độc lập vào MỘT lượt.
- Mẫu: `RoomBlock` (`RequestId` + `CommandRequest`, ERR-STATE / ERR-DUP, cột tính ra bằng hàm thuần), `Zone` (khuôn H1 + list chuẩn).

Hint: ShiftDefinition #25 — danh mục ca (nhãn + gợi ý khi Mở ca) của MỘT khách sạn; không lịch phân ca (OQ-M10-044).
