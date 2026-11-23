# prep-prompt — Zone (dev chốt 2026-11-22)

> Ráp bởi `/gen-module 08 10 13` từ: prompt `_plan/prompts/08-Zone.md`, chức năng `_architecture/features/F-02-02-khu-vuc.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M4; quy tắc R-02-02-1…19), DDL `_architecture/sql-table/Zone.sql` (+ `Floor.sql`, `Room.sql` chỉ đọc), `MODULES.md` §9.8. Dev nói «chốt hết» (2026-11-22) cho phỏng vấn `/sql-interview` — mọi điểm dưới đây là CHỐT. Mẫu so sánh: `BookingStatus` (#3, đã sinh — bộ list chuẩn đầy đủ) — khác ở: bảng THEO KHÁCH SẠN (H1), có enum `Type`, chặn «còn con đang Sử dụng», hai bảng chi-doc.

## DEV CHỐT 2026-11-22 (khác tệp chức năng / prompt module — nêu ở «KHÁC VỚI BẢN DEV ĐÃ OK»)
1. **Vị trí màn = MÀN RIÊNG trong menu** (route FE `zone`, `RouterLink` = `zone`), KHÔNG phải tab 3 của hộp khách sạn (UI-02-02-6 phương án khác). Tab nhúng làm ở «phần 2» của Hotel (#7). Khách sạn đang làm việc suy từ vai trò (A-83) nên màn riêng chạy đúng.
2. **Bộ list chuẩn ĐẦY ĐỦ**: CÓ Xuất Excel · Nhập Excel · ô chọn dòng · hàng loạt (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt) — trái UI-02-02-3 / điểm chung C3 (luật A-81: «SRS không đòi» không phải lý do tắt; `MODULES.md` §9.8 «CRUD + Export/Import»). **Nếu khung Nhập Excel (`CatalogImportBase`) không đi qua được lớp phạm vi khách sạn H1 (HotelId)** ⇒ ghi `GAPS`, KHÔNG tự chế đường ghi ngoài H1, và đặt `listStandard.exclude: [import]` + nêu ở `DEVIATIONS`.
3. **«Ngừng sử dụng các phòng của khu vực»** (lối sang màn Phòng F-02-05, module #11 CHƯA có): KHÔNG làm nút / menu / chuyển màn trong lượt này. Khi bị chặn vì còn tầng / phòng đang Sử dụng, chỉ hiện lỗi nêu số tầng và số phòng đang Sử dụng. Lối chuyển làm ở phần 2 cùng #11 (ghi `backlog`).
4. Hai câu SRS còn mở theo MẶC ĐỊNH: OQ-M02-013 = chặn cứng đổi `Type` sang khác Hotel khi còn phòng (R-02-02-10); OQ-M02-051 = cảnh báo mềm CHỈ cho loại Khác (R-02-02-8).
5. UI/UX: M2 đơn giản (4 ô, 1 nhóm) ⇒ KHÔNG có nợ UI/UX.

```
Module: Zone                    (→ sinh vào App.Modules.PMS, moduleName: Main — S1; tên spec = thư mục spec = controller = Zone; route api/main/Zone; entity gốc `Zone`)
Các bảng liên quan:
- Zone → (chính, OWNED — chu-dinh-nghia)  DDL: sql-table/Zone.sql (đọc từ tệp, KHÔNG dán)
- Floor → (lookup, external — chi-doc)     DDL: sql-table/Floor.sql; model + repository tạo theo B2 (CHƯA có), KHÔNG controller / dịch vụ / DTO; để ĐẾM tầng đang Sử dụng + đếm tham chiếu `Floor.ZoneId` (DC-12)
- Room → (lookup, external — chi-doc)      DDL: sql-table/Room.sql; model + repository tạo theo B2 (CHƯA có; module #10 RoomType cũng cần — chuỗi Zone tạo TRƯỚC), KHÔNG controller / dịch vụ / DTO; để đếm phòng đang Sử dụng, đếm khi đổi `Type`, đếm tham chiếu `Room.ZoneId`
- ApplicationUser → Core (lookup, external) (cột kiểm toán CreatedUser / UpdatedUser)

── DB TABLE ──
sql-table/Zone.sql    (Id, HotelId, Code, Name, Type tinyint 0..3 default 3, Status + AUD4; UX_Zone_HotelId_Code, UX_Zone_HotelId_Name; CK_Zone_Type)
sql-table/Floor.sql   (chỉ đọc)
sql-table/Room.sql    (chỉ đọc)

── MÀN HÌNH ──                          (đã [dev duyệt 2026-11-21]; chi tiết ở mục Giao diện của F-02-02; M5–M6 thêm theo quyết định dev 2026-11-22 = hộp chuẩn của khung, mẫu BookingStatus #3)
1. Danh sách [list]  (M1, F-02-02)  — MÀN RIÊNG (route `zone`)
   Cột: ô chọn dòng (colSelect, ĐẦU TIÊN) · STT · Mã · Tên · Loại (pill xám: Khu phòng nghỉ / Bếp / SPA / Khác) · Trạng thái · Ngày tạo · Ngày sửa
   Lọc: chip Trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); tìm ở TIÊU ĐỀ CỘT (Mã, Tên, Loại chọn nhiều, Trạng thái) — KHÔNG ô tìm nhanh riêng (luật L4)
   Sắp xếp mặc định `Code` tăng dần (R-02-02-18); phân trang MẶC ĐỊNH 50 dòng, tối đa 100
   Nút trang: Thêm mới, Xuất Excel, Nhập Excel, Lịch sử · Nút dòng: Sửa (bấm đúp cũng mở); Xoá một bản ghi = nút Xoá ở footer hộp Sửa M2 (batch_gate như #3)
   Chọn dòng (trong trang hiện tại) ⇒ menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (mục phá huỷ CUỐI)
   Rỗng chưa có dữ liệu: "Chưa có khu vực" + nút "Thêm khu vực" + câu nhắc "Cần ít nhất một khu vực loại Hotel để tạo phòng"
2. Thêm/Sửa [form-dialog·dual, dialog-md]  (M2, F-02-02)
   Field: Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200) · Loại* (ô chọn: Khu phòng nghỉ (Hotel) · Bếp (Kitchen) · SPA · Khác (Other); MẶC ĐỊNH Khác) · Trạng thái (công tắc, bật sẵn)
   4 ô (< 5) ⇒ MỘT khối form không tiêu đề nhóm (C30). Khi Loại = Khác: dải `g-note` tông cảnh báo dưới ô Loại "Khu vực loại khác Hotel sẽ không hiện trên sơ đồ phòng" (không chặn); lưu thành công với Loại Khác ⇒ thêm toast cảnh báo cùng câu.
   Khi sửa: đổi Loại sang khác Hotel mà còn phòng ⇒ lỗi dưới ô Loại; tắt công tắc bị chặn ⇒ `g-note` nêu số tầng, số phòng đang Sử dụng (KHÔNG nút chuyển màn — quyết định 3).
   Nút: Lưu (chính), Đóng, Xoá (chỉ khi sửa)
3. Xác nhận xoá [confirm, dialog-sm]  (M3) — "Xoá khu vực [Mã]?", nút Xoá (nguy hiểm) / Huỷ
4. Cảnh báo ngừng sử dụng khi còn tham chiếu [confirm, dialog-md, Xác nhận / Từ chối]  (M4) — nêu số theo từng bảng (Tầng n; Phòng n)
5. Nhập Excel [hộp nhập của lõi — GImportDialog; kiểm trước, nhập sau]  (M5) — tệp mẫu Mã · Tên · Loại · Trạng thái
6. Xác nhận đặt Ngừng sử dụng hàng loạt [confirm, dialog-md]  (M6) — mẫu BookingStatus #3 (MỘT hộp chung nêu tổng + số từng dòng); xoá hàng loạt = hộp của lõi `bulkDelete()` / `BulkResultDialog`

── NGUỒN DỮ LIỆU ──
(a) Operational (mặc định) — THEO KHÁCH SẠN: entity `Zone` có cột `HotelId` ⇒ cài `IHotelScoped`, repository kế thừa `HotelScopedRepository<,>` (H1, A-84, conventions.md §3). `HotelId` KHÔNG do client gửi — suy từ vai trò đang dùng (A-83). KHÔNG `[CategorySql]` / `ICategoryCacheService` cho entity này; ô chọn khu vực cho module khác (Floor / Room) nạp qua API có phạm vi (làm ở module đó). Dịch vụ KHÔNG tiêm `IPmsDbContext`; không `UpdateWhereAsync` / `ExecuteUpdate`.

── RULE (nghiệp vụ) ──   (nguồn đầy đủ: F-02-02 R-02-02-1…19 — dưới đây là các điểm then chốt)
- Mọi thao tác chỉ trong khách sạn đang mở; `HotelId` ghi lúc tạo, bất biến (R-02-02-1).
- Code ≤ 50, Name ≤ 200, bắt buộc, BỎ khoảng trắng đầu / cuối rồi mới kiểm và lưu (R-02-02-2/3). KHÔNG có luật tập ký tự của Code (khác BookingStatus). Code SỬA ĐƯỢC sau khi tạo.
- Code duy nhất theo HotelId, Name duy nhất theo HotelId; không phân biệt hoa thường; tính cả bản ghi Ngừng sử dụng (R-02-02-4); mã / tên của bản ghi đã XOÁ thật dùng lại được, của bản ghi chỉ Ngừng sử dụng thì KHÔNG (R-02-02-5); trùng ⇒ lỗi dưới đúng ô "Mã đã tồn tại" / "Tên đã tồn tại" (R-02-02-6).
- Type ∈ {0 Hotel, 1 Kitchen, 2 SPA, 3 Other}, bắt buộc, mặc định 3; máy chủ kiểm miền (R-02-02-7). Cảnh báo mềm khi lưu Type = 3 (R-02-02-8). Chỉ Type = 0 và Status = true mới chọn được khi tạo phòng (R-02-02-9 — áp ở module Phòng).
- Còn phòng (`Room.ZoneId`) tham chiếu ⇒ KHÔNG đổi Type sang khác 0: "Khu vực đang có phòng, không thể đổi sang loại khác Hotel" (R-02-02-10, ZONE_HAS_ROOMS).
- Status true → false: (1) còn tầng HOẶC phòng đang Sử dụng ⇒ CHẶN, nêu số tầng + số phòng (R-02-02-11, CHILD_ACTIVE); (2) không còn nhưng DC-12 đếm (`Floor.ZoneId`, `Room.ZoneId`) > 0 ⇒ cảnh báo M4 nêu số theo từng bảng, chỉ ghi khi người dùng xác nhận (R-02-02-13). Status mặc định true khi thêm; bật lại làm được ngay.
- Xoá: DC-12 đếm trước; > 0 ⇒ chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" (IN_USE), chỉ cho Ngừng sử dụng; = 0 ⇒ xác nhận rồi xoá thật (R-02-02-14).
- Không có dữ liệu khởi tạo cho Zone (R-02-02-19) — KHÔNG seed.
- Bốn cột kiểm toán: CreatedDate / CreatedUser tự điền; UpdatedDate / UpdatedUser trống tới lần sửa đầu (R-02-02-16). Nhật ký: adm.Log một dòng mỗi trường đổi, cùng giao dịch (A-67, R-02-02-17). Sau Lưu: đóng hộp thoại, nạp lại danh sách.
- XUẤT EXCEL: `POST /Export`, quyền `Export`, xuất TOÀN BỘ bản ghi khớp bộ lọc + tìm đang áp; cột Mã · Tên · Loại · Trạng thái (`#bool(Sử dụng,Ngừng sử dụng)`) · Ngày tạo · Ngày sửa [AI-PROPOSED].
- NHẬP EXCEL: `GET /ImportTemplate` + `POST /Import` (khung lõi CatalogImportBase, mẫu #3); cột Mã · Tên · Loại (trống = Khác) · Trạng thái (trống = true) [AI-PROPOSED]; kiểm toàn bộ trước, báo lỗi theo số dòng, xác nhận mới ghi; mỗi dòng áp R-02-02-2…7; trùng Code / Name với CSDL (cùng khách sạn) VÀ giữa các dòng trong tệp; CHỈ THÊM mới; ghi nhật ký + CreatedDate / CreatedUser.
- HÀNG LOẠT: xử lý TỪNG dòng độc lập, kết quả từng dòng ở bảng kết quả hàng loạt; quyền như hành động đơn (Xoá = `Delete`; Đặt Sử dụng / Ngừng sử dụng = `Edit`; Xuất đã chọn = `Export`); mỗi dòng áp ĐÚNG luật như thao tác đơn (Ngừng sử dụng: dòng còn tầng / phòng đang Sử dụng ⇒ bị chặn CHILD_ACTIVE, dòng khác vẫn xử lý; tổng đếm > 0 ⇒ MỘT hộp xác nhận chung M6; Xoá: dòng còn tham chiếu ⇒ chặn IN_USE).
- listStandard: KHÔNG khai `exclude` (trừ trường hợp quyết định 2) + `pageSize: { default: 50, max: 100 }`.
- Quyền: Zone/Index · Detail · Edit · Delete · Export (Import theo khung — mẫu #3 dùng `Edit`; prompt module liệt kê `Import`: nếu khung sinh quyền `Import` riêng thì đăng ký đủ và ghi `DEVIATIONS`).
- Không phát sự kiện (R-02-02: «Không phát sự kiện»).

Hint: Danh mục THEO KHÁCH SẠN đầu tiên của PMS sinh bằng bộ sinh (H1 `HotelScopedRepository` thật, HotelId từ vai trò). Floor / Room chỉ là bảng chi-doc để đếm; chuỗi Zone là chuỗi TẠO model + repository `Floor` và `Room` (module #10 dùng lại `Room`).
```
