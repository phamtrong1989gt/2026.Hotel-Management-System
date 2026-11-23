# prep-prompt — Floor (dev chốt 2026-11-22)

> Ráp bởi `/gen-module 04 09 14` từ: prompt `_plan/prompts/09-Floor.md`, chức năng `_architecture/features/F-02-03-tang.md` (giao diện `[dev duyệt 2026-11-21]`; quy tắc R-02-03-1…19 là NGUỒN ĐẦY ĐỦ — dưới đây chỉ nêu điểm then chốt), DDL `_architecture/sql-table/*.sql`, quy ước dự án `_architecture/_session/conventions.md`. Dev nói «Đồng ý và ko có xuất nhập excel» (2026-11-22).

## DEV CHỐT 2026-11-22 (khác tệp chức năng / prompt module — nêu ở «KHÁC VỚI BẢN DEV ĐÃ OK»)
1. **Vị trí màn = MÀN RIÊNG trong menu «Cấu hình khách sạn»** (route FE `floor`), KHÔNG phải tab 4 của hộp khách sạn (UI-02-03-7 phương án khác) — cùng quyết định #8 / #10 / #13; tab nhúng làm ở «phần 2» của Hotel (#7).
2. **KHÔNG Xuất Excel, KHÔNG Nhập Excel** (dev 2026-11-22: «ko có xuất nhập excel») ⇒ `listStandard.exclude: [export, import]` (lý do: dev chốt tường minh 2026-11-22; trái luật A-81 «SRS không đòi ≠ cấm» nhưng dev đã nói rõ ⇒ được tắt); KHÔNG endpoint `Export` / `ImportTemplate` / `Import`, KHÔNG nút Xuất / Nhập ở M1, KHÔNG menu «Xuất đã chọn», KHÔNG màn M5 Nhập Excel, KHÔNG `Export/{Entity}/export.json`, KHÔNG quyền `Export`. CÒN: ô chọn dòng + hàng loạt (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt, mục phá huỷ cuối) — dev «Đồng ý» bản tóm tắt 2026-11-22 có hàng loạt. (UI-02-03-4 / điểm chung C3 cũng «không có» — nay trùng ý dev.)
3. **«Ngừng sử dụng các phòng của tầng»** (R-02-03-12, lối sang màn Phòng #11 CHƯA có): KHÔNG làm nút / menu / chuyển màn lượt này (hoãn cùng #11 như #8 / #10). Khi bị chặn vì còn phòng đang Sử dụng chỉ hiện lỗi nêu số phòng (CHILD_ACTIVE).
4. Ô chọn **Khu vực**: CHỈ khu vực CÙNG khách sạn, Status = true khi thêm tầng mới (R-02-03-11 — thêm dưới khu vực đang Ngừng sử dụng bị từ chối); nạp bằng endpoint đọc RÚT GỌN CÓ PHẠM VI đặt trong controller Floor (vd `SearchZones` / min-list — điều phối chốt, KHÔNG sửa ZoneController nếu tránh được), máy chủ vẫn kiểm `ZoneId` cùng khách sạn (`RequireSameHotelAsync`, A-84).
5. OQ-M02-028 theo MẶC ĐỊNH: `Code` duy nhất theo KHÁCH SẠN (khớp DDL `UX_Floor_HotelId_Code`); `Name` duy nhất theo (khách sạn, khu vực) (`UX_Floor_HotelId_ZoneId_Name`).
6. UI/UX: M2 đơn giản (5 ô gồm Khu vực, 1–2 nhóm, KHÔNG ô phụ thuộc phức tạp) ⇒ KHÔNG có nợ UI/UX.

```
Module: Floor                    (→ sinh vào App.Modules.PMS, moduleName: Main — S1; tên spec = thư mục spec = controller = Floor; route api/main/Floor; entity gốc `Floor`)
Các bảng liên quan:
- Floor → (chính, OWNED — chu-dinh-nghia)  DDL: sql-table/Floor.sql (đọc từ tệp, KHÔNG dán) — model + EF + repository ĐÃ CÓ (chuỗi Zone #8 tạo): DÙNG NGUYÊN, KHÔNG ghi đè; chỉ THÊM service / controller / DTO / test
- Zone → (lookup, external — chi-doc)  DDL: sql-table/Zone.sql — ĐÃ CÓ (đầy đủ module #8): dùng nguyên; để nạp ô chọn Khu vực, kiểm `ZoneId` cùng khách sạn và Status
- Room → (lookup, external — chi-doc)  DDL: sql-table/Room.sql — model + repository ĐÃ CÓ (Zone #8 / RoomType #10): dùng nguyên; THÊM hàm đọc `CountByFloorAsync` vào `IRoomRepository` / `RoomRepository` (tổng + đang Sử dụng theo `FloorId`, MỘT GROUP BY, trong khách sạn của request) — chỉ THÊM, không đổi thành viên khác
- ApplicationUser → Core (lookup, external) (CreatedUser / UpdatedUser)

── DB TABLE ──
sql-table/Floor.sql  (Id, HotelId, ZoneId, Code, Name, [Order] 0..9999, Status + AUD4; UX_Floor_HotelId_Code, UX_Floor_HotelId_ZoneId_Name, IX_Floor_ZoneId)
sql-table/Zone.sql · sql-table/Room.sql  (chỉ đọc)

── MÀN HÌNH ──                          (đã [dev duyệt 2026-11-21]; chi tiết ở mục Giao diện của tệp chức năng; M6 = hộp chuẩn của khung, mẫu #8 / #10 / #13)
1. Danh sách [list]  (M1, F-02-03) — MÀN RIÊNG (route `floor`)
   Cột: ô chọn dòng (colSelect, ĐẦU TIÊN) · STT · Khu vực (lọc chọn nhiều ở tiêu đề cột) · Thứ tự · Mã · Tên · Trạng thái (cột icon `cell: status`, `preset: active`, `find: bool`) · Ngày tạo · Ngày sửa
   Lọc: chip Trạng thái (kèm số đếm); tìm ở TIÊU ĐỀ CỘT (Khu vực, Mã, Tên) — KHÔNG ô tìm nhanh riêng; sắp xếp mặc định `Order` tăng dần rồi `Code` (R-02-03-18); phân trang 50 / tối đa 100
   Nút trang: Thêm mới, Lịch sử (KHÔNG Xuất / Nhập) · Nút dòng: Sửa; Xoá một bản ghi = nút Xoá ở footer hộp Sửa
   Chọn dòng ⇒ menu "Hành động (N)": Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (KHÔNG «Xuất đã chọn»); Đặt Sử dụng hàng loạt: tầng dưới khu vực đang Ngừng sử dụng bị CHẶN theo dòng (R-02-03-11)
2. Thêm/Sửa [form-dialog·dual, dialog-md]  (M2, F-02-03) — Khu vực* (ô chọn, điền sẵn theo bộ lọc khu vực của lưới nếu chọn đúng MỘT) · Mã* (≤ 50) · Tên* (≤ 200) · Thứ tự* (số 0..9999; điền sẵn khi mở hộp THÊM = Order lớn nhất của khu vực + 1, đổi khu vực trong hộp thêm khi chưa sửa tay Order thì tính lại — GetNextOrder theo khu vực) · Trạng thái (công tắc, bật sẵn). Khi sửa: có thể đổi Khu vực? KHÔNG nêu cấm ⇒ cho đổi, kiểm cùng khách sạn + Name unique theo khu vực mới (điều phối chốt)
3. Xác nhận xoá [confirm, dialog-sm] (M3) «Xoá tầng [Tên] của [Khu vực]?» · 4. Cảnh báo ngừng sử dụng khi còn tham chiếu (M4) nêu số theo bảng (Phòng n) · 6. Xác nhận đặt Ngừng sử dụng hàng loạt (M6); (BỎ M5 Nhập Excel)

── NGUỒN DỮ LIỆU ──
(a) Operational — THEO KHÁCH SẠN: `Floor` có cột `HotelId` ⇒ `IHotelScoped`, repository kế thừa `HotelScopedRepository<,>` (H1, A-84, conventions.md §3); `HotelId` suy từ vai trò, KHÔNG client gửi, KHÔNG trong lệnh / DTO; hàm theo Id gặp Id khách sạn khác ⇒ 403 (A-84 §3). KHÔNG `[CategorySql]` / `ICategoryCacheService`. Khoá ngoại tới Zone (`ZoneId`) qua `RequireSameHotelAsync`.

── RULE (nghiệp vụ) ──   (nguồn đầy đủ: R-02-03-1…19 ở tệp chức năng — dưới đây là các điểm then chốt)
- Mọi thao tác chỉ trong khách sạn đang mở; `HotelId` bất biến (R-02-03-1). Code ≤ 50, Name ≤ 200 bắt buộc, bỏ khoảng trắng (R-02-03-2…5); `Code` duy nhất theo HotelId; `Name` duy nhất theo (HotelId, ZoneId); không phân biệt hoa thường; tính cả Ngừng sử dụng (R-02-03-4, -6, -7). `Order` bắt buộc nguyên 0..9999, không duy nhất (R-02-03-8, ORDER_INVALID). Floor KHÔNG có cột Type.
- Status true → false: còn phòng ĐANG Sử dụng ⇒ CHẶN (CHILD_ACTIVE, R-02-03-12); không còn nhưng DC-12 (`Room.FloorId`) > 0 ⇒ cảnh báo M4 (R-02-03-13). Bật lại Status true khi khu vực cha đang Ngừng sử dụng ⇒ từ chối «Hãy dùng lại khu vực [Code] trước» (R-02-03-11). Xoá: DC-12 đếm trước; > 0 ⇒ chặn IN_USE; = 0 ⇒ xác nhận rồi xoá (R-02-03-14).
- Không dữ liệu khởi tạo (R-02-03-19). Bốn cột kiểm toán + nhật ký `adm.Log` MỘT dòng mỗi trường (A-67); hàng loạt = MỘT dòng tổng kết. Hộp M6 theo MỘT cách thống nhất của PMS: đếm CẢ dòng sẽ bị chặn + «sẽ bị chặn (còn N phòng đang Sử dụng)» (`createGuardedBulkConfirm` + `blockedBy` / `lineParams` như Zone #8).
- Quyền: Floor/Index · Detail · Edit · Delete (KHÔNG Export). Script SSO `scripts/sql/2026-11-22_sso-070_floor.sql` — nhóm menu `CHKS` «Cấu hình khách sạn» đã có (sso-064); icon / thứ tự theo #8 / #10 / #13 — KHÔNG chạy SQL.
- listStandard: `exclude: [export, import]` (dev chốt 2026-11-22) + `pageSize: { default: 50, max: 100 }`; bulk: Delete · Activate · Deactivate; `CountReferences` / `CountReferencesBatch` theo khuôn #8 / #10 / #13.
- Danh sách SSO: nhóm menu, icon, thứ tự do script `sso-070` quyết theo mẫu các module cùng nhóm (điều phối chốt, ghi `decisions.md`).
```
