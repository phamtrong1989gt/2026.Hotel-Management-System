# prep-prompt — RoomType (dev chốt 2026-11-22)

> Ráp bởi `/gen-module 08 10 13` từ: prompt `_plan/prompts/10-RoomType.md`, chức năng `_architecture/features/F-02-04-loai-phong.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M4; quy tắc R-02-04-1…20), DDL `_architecture/sql-table/RoomType.sql` (+ 7 bảng chỉ đọc), `MODULES.md` §9.10. Dev nói «chốt hết» (2026-11-22) cho phỏng vấn `/sql-interview` — mọi điểm dưới đây là CHỐT. Mẫu so sánh: `BookingStatus` (#3) cho bộ list chuẩn; khác ở: bảng THEO KHÁCH SẠN (H1), 5 ô chia 2 nhóm, ô số, `Order` điền sẵn, 7 bảng chi-doc. **Lưu ý:** prompt module ghi «10 cột» nhưng DDL thật có 11 cột (Id, HotelId, Code, Name, GuestNumber, Order, Status + 4 cột kiểm toán) — theo DDL.

## DEV CHỐT 2026-11-22 (khác tệp chức năng / prompt module — nêu ở «KHÁC VỚI BẢN DEV ĐÃ OK»)
1. **Vị trí màn = MÀN RIÊNG trong menu** (route FE `room-type`), KHÔNG phải tab 5 của hộp khách sạn (UI-02-04-6 phương án khác). Tab nhúng làm ở «phần 2» của Hotel (#7).
2. **Bộ list chuẩn ĐẦY ĐỦ**: CÓ Xuất Excel · Nhập Excel · ô chọn dòng · hàng loạt (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt) — trái UI-02-04-3 / điểm chung C3 và dòng «KHÔNG Export / Import» của prompt module (luật A-81; `MODULES.md` §9.10 «CRUD + Export/Import»). **Nếu khung Nhập Excel không đi qua được lớp H1** ⇒ `GAPS`, KHÔNG tự chế đường ghi ngoài H1, `listStandard.exclude: [import]` + `DEVIATIONS`.
3. Thứ tự (`Order`) trong tệp Nhập Excel: BẮT BUỘC (không tự điền lại — R-02-04-9 «KHÔNG tự tăng khi lưu»); Sức chứa trống = 2 [AI-PROPOSED — `chờ coder chốt — nghiệp vụ`].
4. UI/UX: M2 đơn giản (5 ô, 2 nhóm, không ô phụ thuộc) ⇒ KHÔNG có nợ UI/UX.
5. **Thứ tự dựng trong repo (điều phối giữ):** `Room` do chuỗi Zone (#8) tạo trước; chuỗi này dựng BE SAU khi BE của Zone xong và dùng nguyên `Room` (entity-reuse-check trước khi tạo; có rồi thì KHÔNG sinh lại, KHÔNG ghi đè).

```
Module: RoomType                (→ sinh vào App.Modules.PMS, moduleName: Main — S1; tên spec = thư mục spec = controller = RoomType; route api/main/RoomType; entity gốc `RoomType`)
Các bảng liên quan:
- RoomType → (chính, OWNED — chu-dinh-nghia)  DDL: sql-table/RoomType.sql (đọc từ tệp, KHÔNG dán)
- Room → (lookup, external — chi-doc)                  `Room.RoomTypeId`; đếm phòng đang Sử dụng (chặn Ngừng sử dụng) + đếm tham chiếu
- ReservationRoom → (lookup, external — chi-doc)       `RoomTypeId`; đếm phòng-đơn kể cả lịch sử
- RoomMoveHistory → (lookup, external — chi-doc)       `FromRoomTypeId`, `ToRoomTypeId`
- TicketPriceForDay · TicketPriceForHour · TicketPriceEALCheckIn → (lookup, external — chi-doc)   `RoomTypeId`
- NightAuditAvailability → (lookup, external — chi-doc)  `RoomTypeId`
  (mỗi bảng chi-doc: DDL ở sql-table/<Tên>.sql; model + repository tạo theo B2 nếu CHƯA có, KHÔNG controller / dịch vụ / DTO; chỉ để ĐẾM tham chiếu — DC-12)
- ApplicationUser → Core (lookup, external)           (cột kiểm toán CreatedUser / UpdatedUser)

── DB TABLE ──
sql-table/RoomType.sql   (Id, HotelId, Code, Name, GuestNumber int 1..20 default 2, [Order] int 0..9999, Status + AUD4; UX_RoomType_HotelId_Code, UX_RoomType_HotelId_Name; CK_RoomType_GuestNumber, CK_RoomType_Order)
sql-table/Room.sql · ReservationRoom.sql · RoomMoveHistory.sql · TicketPriceForDay.sql · TicketPriceForHour.sql · TicketPriceEALCheckIn.sql · NightAuditAvailability.sql   (chỉ đọc)

── MÀN HÌNH ──                          (đã [dev duyệt 2026-11-21]; chi tiết ở mục Giao diện của F-02-04; M5–M6 thêm theo quyết định dev 2026-11-22 = hộp chuẩn của khung, mẫu BookingStatus #3)
1. Danh sách [list]  (M1, F-02-04)  — MÀN RIÊNG (route `room-type`)
   Cột: ô chọn dòng (colSelect, ĐẦU TIÊN) · STT · Thứ tự · Mã · Tên · Sức chứa · Trạng thái · Ngày tạo · Ngày sửa
   Lọc: chip Trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); tìm ở TIÊU ĐỀ CỘT (Mã, Tên, Sức chứa, Trạng thái) — KHÔNG ô tìm nhanh riêng (luật L4)
   Sắp xếp mặc định `Order` tăng dần rồi `Code` (R-02-04-17); phân trang MẶC ĐỊNH 50 dòng, tối đa 100
   Nút trang: Thêm mới, Xuất Excel, Nhập Excel, Lịch sử · Nút dòng: Sửa (bấm đúp cũng mở); Xoá một bản ghi = nút Xoá ở footer hộp Sửa M2 (batch_gate như #3)
   Chọn dòng ⇒ menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (CUỐI)
   Rỗng chưa có dữ liệu: "Chưa có loại phòng" + nút "Thêm loại phòng"
2. Thêm/Sửa [form-dialog·dual, dialog-md]  (M2, F-02-04) — 5 ô chia 2 nhóm có tiêu đề (C30)
   Nhóm "Thông tin chính": Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200)
   Nhóm "Thiết lập": Sức chứa* (số nguyên 1–20, có nút tăng giảm, điền sẵn 2) · Thứ tự* (số nguyên 0–9999, điền sẵn = Order lớn nhất của loại phòng cùng khách sạn + 1 (1 khi chưa có); người dùng sửa được; xoá trắng thì Lưu khoá, KHÔNG điền lại) · Trạng thái (công tắc, bật sẵn)
   Tắt công tắc bị chặn (còn phòng đang Sử dụng) ⇒ `g-note` nêu số phòng đang Sử dụng. Lỗi hiện dưới đúng ô.
   Nút: Lưu (chính), Đóng, Xoá (chỉ khi sửa)
3. Xác nhận xoá [confirm, dialog-sm]  (M3) — "Xoá loại phòng [Tên]?" + câu hậu quả "Loại phòng chưa có phòng, đơn hay bảng giá nào tham chiếu; xoá xong mã và tên dùng lại được", nút Xoá / Huỷ
4. Cảnh báo ngừng sử dụng khi còn tham chiếu [confirm, dialog-md, Xác nhận / Từ chối]  (M4) — nêu số bản ghi còn tham chiếu theo từng bảng
5. Nhập Excel [hộp nhập của lõi — GImportDialog]  (M5) — tệp mẫu Mã · Tên · Sức chứa · Thứ tự · Trạng thái
6. Xác nhận đặt Ngừng sử dụng hàng loạt [confirm, dialog-md]  (M6) — mẫu BookingStatus #3; xoá hàng loạt = hộp lõi `bulkDelete()` / `BulkResultDialog`

── NGUỒN DỮ LIỆU ──
(a) Operational (mặc định) — THEO KHÁCH SẠN: `RoomType` có `HotelId` ⇒ `IHotelScoped`, repository kế thừa `HotelScopedRepository<,>` (H1, A-84, conventions.md §3). `HotelId` suy từ vai trò (A-83), client KHÔNG gửi. KHÔNG `[CategorySql]` / `ICategoryCacheService`; ô chọn loại phòng cho module khác nạp qua API có phạm vi (làm ở module đó). Dịch vụ KHÔNG tiêm `IPmsDbContext`; không `UpdateWhereAsync` / `ExecuteUpdate`.

── RULE (nghiệp vụ) ──   (nguồn đầy đủ: F-02-04 R-02-04-1…20)
- Mọi thao tác chỉ trong khách sạn đang mở; `HotelId` bất biến (R-02-04-1).
- Code ≤ 50, Name ≤ 200, bắt buộc, bỏ khoảng trắng đầu / cuối (R-02-04-2/3); KHÔNG luật tập ký tự. Code duy nhất + Name duy nhất theo HotelId, không phân biệt hoa thường, tính cả Ngừng sử dụng (R-02-04-4); mã / tên đã XOÁ thật dùng lại được, chỉ Ngừng sử dụng thì KHÔNG (R-02-04-5); trùng ⇒ lỗi dưới đúng ô (R-02-04-6).
- GuestNumber bắt buộc, số nguyên 1–20, mặc định 2: "Sức chứa phải là số nguyên từ 1 đến 20" ở giao diện LẪN máy chủ (R-02-04-7). Order bắt buộc, số nguyên 0–9999, KHÔNG bắt buộc duy nhất: "Thứ tự phải là số nguyên từ 0 đến 9999" (R-02-04-8). Điền sẵn Order = max + 1 khi mở hộp thêm — cần một hàm máy chủ trả giá trị này [AI-PROPOSED]; KHÔNG tự tăng khi lưu (R-02-04-9).
- RoomType KHÔNG có cột mã loại phòng của kênh bán (R-02-04-10).
- Status true → false: còn phòng đang Sử dụng ⇒ CHẶN, nêu số phòng (R-02-04-11, CHILD_ACTIVE); không còn nhưng DC-12 > 0 (phòng đã ngừng, phòng-đơn lịch sử, lịch sử đổi phòng, dòng bảng giá, dòng số phòng trống đã chốt) ⇒ cảnh báo M4 nêu số theo từng bảng, chỉ ghi khi xác nhận (R-02-04-12).
- Xoá: DC-12 đếm trước trên 8 cột: `Room.RoomTypeId`, `ReservationRoom.RoomTypeId`, `RoomMoveHistory.FromRoomTypeId` + `ToRoomTypeId`, `TicketPriceForDay.RoomTypeId`, `TicketPriceForHour.RoomTypeId`, `TicketPriceEALCheckIn.RoomTypeId`, `NightAuditAvailability.RoomTypeId` (R-02-04-13, R-02-04-20); > 0 ⇒ chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" (IN_USE); = 0 ⇒ xác nhận rồi xoá thật.
- Status mặc định true khi thêm; Ngừng sử dụng bị ẩn khỏi ô chọn tạo mới ở module khác (R-02-04-14). Bốn cột kiểm toán (R-02-04-15). Nhật ký adm.Log một dòng mỗi trường đổi, cùng giao dịch (A-67, R-02-04-16). Sau Lưu: đóng hộp thoại, nạp lại danh sách.
- KHÔNG phát sự kiện (R-02-04-18). KHÔNG có dữ liệu khởi tạo (R-02-04-19).
- XUẤT EXCEL: `POST /Export`, quyền `Export`, xuất TOÀN BỘ bản ghi khớp bộ lọc + tìm; cột Mã · Tên · Sức chứa · Thứ tự · Trạng thái · Ngày tạo · Ngày sửa [AI-PROPOSED].
- NHẬP EXCEL: `GET /ImportTemplate` + `POST /Import` (CatalogImportBase, mẫu #3); cột Mã · Tên · Sức chứa (trống = 2) · Thứ tự (BẮT BUỘC) · Trạng thái (trống = true); kiểm toàn bộ trước, lỗi theo số dòng, xác nhận mới ghi; trùng Code / Name với CSDL (cùng khách sạn) VÀ giữa các dòng; CHỈ THÊM mới.
- HÀNG LOẠT: TỪNG dòng độc lập; quyền như hành động đơn (Xoá = `Delete`; Đặt Sử dụng / Ngừng sử dụng = `Edit`; Xuất đã chọn = `Export`); mỗi dòng áp đúng luật như thao tác đơn (Ngừng sử dụng: còn phòng đang Sử dụng ⇒ CHILD_ACTIVE; tổng đếm > 0 ⇒ MỘT hộp xác nhận chung M6; Xoá: còn tham chiếu ⇒ IN_USE).
- listStandard: KHÔNG khai `exclude` (trừ quyết định 2) + `pageSize: { default: 50, max: 100 }`.
- Quyền: RoomType/Index · Detail · Edit · Delete · Export (Import theo khung — mẫu #3 dùng `Edit`; nếu khung sinh quyền `Import` riêng thì đăng ký đủ và ghi `DEVIATIONS`).

Hint: Danh mục THEO KHÁCH SẠN, 11 cột; tám bảng chi-doc chỉ để đếm tham chiếu. `Room` do chuỗi Zone (#8) tạo; không sinh lại.
```
