# prep-prompt — ServiceType (dev chốt 2026-11-22)

> Ráp bởi `/gen-module 08 10 13` từ: prompt `_plan/prompts/13-ServiceType.md`, chức năng `_architecture/features/F-02-09-loai-dich-vu.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M4; quy tắc R-02-09-1…23), DDL `_architecture/sql-table/ServiceType.sql` (+ `Service.sql` chỉ đọc), enum `EServiceNature`, `EPaymentKind` (`_architecture/enums.md`), `MODULES.md` §9.13. Dev nói «chốt hết» (2026-11-22) cho phỏng vấn `/sql-interview` — mọi điểm dưới đây là CHỐT. Mẫu so sánh: `BookingStatus` (#3) cho bộ list chuẩn; khác ở: bảng THEO KHÁCH SẠN (H1), hai enum, ô phụ thuộc (Bản chất ⇒ Loại thanh toán + Gắn phòng), ba thuộc tính KHOÁ khi đã có dịch vụ, `bool` bắt buộc chọn (không điền sẵn).

## DEV CHỐT 2026-11-22 (khác tệp chức năng / prompt module — nêu ở «KHÁC VỚI BẢN DEV ĐÃ OK»)
1. **Vị trí màn = MÀN RIÊNG trong menu** (route FE `service-type`), KHÔNG phải «khung trái» của tab 2 «Mã giao dịch - Dịch vụ» trong hộp khách sạn (UI-02-09-1). **KHÔNG chia đôi `.g-split`, KHÔNG ngoại lệ `SPLIT-OK`** lượt này: khung phải (Dịch vụ F-02-10) thuộc module #15 CHƯA có ⇒ màn chỉ có lưới loại dịch vụ; chọn một dòng chưa nạp gì. Ghép khung phải ở phần 2 / khi #15 có (ghi `backlog`).
2. **Bộ list chuẩn ĐẦY ĐỦ**: CÓ Xuất Excel · Nhập Excel · ô chọn dòng · hàng loạt (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt) — trái UI-02-09-5 / điểm chung C3 và dòng «KHÔNG Export / Import» của prompt module (luật A-81; `MODULES.md` §9.13 «CRUD + Export/Import»). **Nếu khung Nhập Excel không đi qua được lớp H1** ⇒ `GAPS`, KHÔNG tự chế đường ghi ngoài H1, `listStandard.exclude: [import]` + `DEVIATIONS`.
3. **UI/UX: M2 là màn PHỨC TẠP** (ô phụ thuộc: Bản chất quyết định Loại thanh toán hiện / ẩn và Gắn phòng điền sẵn hay không) ⇒ **HOÃN thiết kế UI/UX** (mặc định Bước 1b): sinh bản CƠ BẢN theo `ux/kinds` (modal, không trang mới) + control / style có sẵn của lõi, KHÔNG tự thiết kế thêm, KHÔNG CSS riêng; ghi NỢ vào `ui-debt.md` ở Bước 5. Số đo: 6 ô · 2 nhóm có tiêu đề · 2 ô phụ thuộc · 3 ô khoá khi sửa.
4. Mở hộp Sửa: máy chủ trả luôn số tham chiếu và khoá sẵn ba ô thuộc tính khoá kèm lý do (UI-02-09-4 theo mặc định). Lưu xong đóng hộp, nạp lại danh sách (UI-02-09-6).

```
Module: ServiceType             (→ sinh vào App.Modules.PMS, moduleName: Main — S1; tên spec = thư mục spec = controller = ServiceType; route api/main/ServiceType; entity gốc `ServiceType`)
Các bảng liên quan:
- ServiceType → (chính, OWNED — chu-dinh-nghia)  DDL: sql-table/ServiceType.sql (đọc từ tệp, KHÔNG dán)
- Service → (lookup, external — chi-doc)           `Service.ServiceTypeId`; model + repository ĐÃ CÓ (entity-reuse-check: ĐỦ) ⇒ DÙNG NGUYÊN, KHÔNG sinh lại; để đếm dịch vụ đang Sử dụng (chặn Ngừng sử dụng) + đếm tham chiếu (DC-12: khoá ba thuộc tính, xoá, ngừng sử dụng)
- ApplicationUser → Core (lookup, external)      (cột kiểm toán CreatedUser / UpdatedUser)

── DB TABLE ──
sql-table/ServiceType.sql   (Id, HotelId, Code, Name, Nature tinyint 0|1, RequireRoom bit, PaymentKind tinyint NULL 0..3, Status + AUD4; UX_ServiceType_HotelId_Code, UX_ServiceType_HotelId_Name; CK_ServiceType_Nature; CK_ServiceType_PaymentKind: (Nature = 1 AND PaymentKind IN (0..3)) OR (Nature = 0 AND PaymentKind IS NULL))
sql-table/Service.sql       (chỉ đọc)

── MÀN HÌNH ──                          (đã [dev duyệt 2026-11-21]; chi tiết ở mục Giao diện của F-02-09; M5–M6 thêm theo quyết định dev 2026-11-22 = hộp chuẩn của khung, mẫu BookingStatus #3)
1. Danh sách [list]  (M1, F-02-09)  — MÀN RIÊNG (route `service-type`), KHÔNG chia đôi
   Cột: ô chọn dòng (colSelect, ĐẦU TIÊN) · STT · Mã · Tên · Bản chất (pill xám: Doanh thu / Thanh toán) · Gắn phòng (Có / Không) · Loại thanh toán (Thanh toán / Đặt cọc / Hoàn tiền / Ghi công nợ đối tác; "-" ở loại Doanh thu) · Trạng thái
   Lọc: chip Trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); tìm ở TIÊU ĐỀ CỘT (Mã, Tên; Bản chất = ô chọn Revenue / Payment; Trạng thái) — KHÔNG ô tìm nhanh riêng (luật L4)
   Sắp xếp mặc định `Code` tăng dần (R-02-09-22); phân trang MẶC ĐỊNH 50 dòng, tối đa 100
   Nút trang: Thêm loại, Xuất Excel, Nhập Excel, Lịch sử · Nút dòng: Sửa (bấm đúp cũng mở); Xoá một bản ghi = nút Xoá ở footer hộp Sửa M2 (batch_gate như #3)
   Chọn dòng ⇒ menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (CUỐI)
   Rỗng chưa có dữ liệu: "Khách sạn chưa có loại dịch vụ" + nút "Thêm loại"
2. Thêm/Sửa [form-dialog·dual, dialog-lg]  (M2, F-02-09) — 6 ô, hai nhóm có tiêu đề (C30)
   Nhóm "Bản chất" (đứng đầu, chọn trước — BR-M02-056): Bản chất* (ô chọn hai giá trị cố định: Dịch vụ khách dùng (doanh thu) = 0 / Thanh toán = 1) · Gắn phòng* (ô chọn Có / Không; nhãn "Yêu cầu gắn phòng"; ghi chú dưới ô "Có: mọi giao dịch của loại này phải gắn một phòng. Không: có thể để trống, ví dụ Đặt cọc") · Loại thanh toán* (ô chọn Thanh toán 0 / Đặt cọc 1 / Hoàn tiền 2 / Ghi công nợ đối tác 3; CHỈ HIỆN khi Bản chất = Thanh toán, mặc định Thanh toán)
   Nhóm "Thông tin": Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200) · Trạng thái (công tắc, bật sẵn)
   Phụ thuộc: chọn Bản chất = Thanh toán ⇒ ô Loại thanh toán HIỆN (giá trị Thanh toán) và ô Gắn phòng ĐIỀN SẴN Không; chọn Bản chất = Doanh thu ⇒ ô Loại thanh toán ẨN và để trống, ô Gắn phòng KHÔNG điền sẵn (bắt buộc chọn Có hoặc Không).
   Khi sửa và loại đã có dịch vụ (đếm > 0): ba ô Bản chất · Gắn phòng · Loại thanh toán KHOÁ thật (`disabled`), ghi chú dưới ô "Đã có N dịch vụ thuộc loại này nên không đổi được; muốn đổi hãy tạo loại và dịch vụ mới". Tắt công tắc bị chặn (còn dịch vụ đang Sử dụng) ⇒ lỗi nêu số dịch vụ. Lỗi hiện dưới đúng ô.
   Nút: Lưu (chính), Đóng, Xoá (chỉ khi sửa)
3. Xác nhận xoá [confirm, dialog-sm]  (M3)
4. Cảnh báo ngừng sử dụng khi còn tham chiếu [confirm, dialog-md, Xác nhận / Từ chối]  (M4) — nêu số theo từng bảng
5. Nhập Excel [hộp nhập của lõi — GImportDialog]  (M5) — tệp mẫu Mã · Tên · Bản chất · Gắn phòng · Loại thanh toán · Trạng thái
6. Xác nhận đặt Ngừng sử dụng hàng loạt [confirm, dialog-md]  (M6) — mẫu BookingStatus #3; xoá hàng loạt = hộp lõi `bulkDelete()` / `BulkResultDialog`

── NGUỒN DỮ LIỆU ──
(a) Operational (mặc định) — THEO KHÁCH SẠN: `ServiceType` có `HotelId` ⇒ `IHotelScoped`, repository kế thừa `HotelScopedRepository<,>` (H1, A-84, conventions.md §3). `HotelId` suy từ vai trò (A-83), client KHÔNG gửi. KHÔNG `[CategorySql]` / `ICategoryCacheService`; ô chọn loại dịch vụ cho module khác (Service #15) nạp qua API có phạm vi. Dịch vụ KHÔNG tiêm `IPmsDbContext`; không `UpdateWhereAsync` / `ExecuteUpdate`.

── RULE (nghiệp vụ) ──   (nguồn đầy đủ: F-02-09 R-02-09-1…23)
- Mọi truy vấn / lệnh chỉ trong khách sạn đang mở; `HotelId` bất biến (R-02-09-1).
- Code ≤ 50, Name ≤ 200, bắt buộc, bỏ khoảng trắng đầu / cuối (R-02-09-2/3); KHÔNG luật tập ký tự. Code và Name duy nhất vĩnh viễn theo HotelId, không phân biệt hoa thường, tính cả Ngừng sử dụng (R-02-09-4/5); đã XOÁ thật dùng lại được, chỉ Ngừng sử dụng thì KHÔNG (R-02-09-6); trùng ⇒ lỗi dưới đúng ô (R-02-09-7).
- Nature ∈ {0 Revenue, 1 Payment}, bắt buộc (R-02-09-8). RequireRoom: BẮT BUỘC chọn Có / Không — KHÔNG điền sẵn khi Nature = 0, điền sẵn false khi Nature = 1 (R-02-09-9; dùng kiểu cho phép «chưa chọn» ở DTO, ví dụ `bool?` + `[Required]`, theo bài học Newtonsoft của PMS). PaymentKind ∈ {0 Payment, 1 Deposit, 2 Refund, 3 Receivable}: BẮT BUỘC khi Nature = 1 (mặc định 0), PHẢI trống khi Nature = 0; máy chủ từ chối thiếu / thừa / ngoài 0..3 "Loại thanh toán không hợp lệ" (R-02-09-10, cùng điều kiện CHECK bảng). Giá trị PaymentKind mới chỉ thêm cuối (R-02-09-11).
- Ba thuộc tính KHOÁ: khi DC-12 đếm tham chiếu tới loại (`Service.ServiceTypeId`, kể cả dịch vụ đã Ngừng sử dụng) > 0 thì KHÔNG đổi `Nature`, `RequireRoom`, `PaymentKind`; máy chủ trả "Không thể đổi vì đã có N bản ghi khác sử dụng; hãy tạo loại dịch vụ và dịch vụ mới với thuộc tính cần dùng" kèm bảng + số lượng, KEY_ATTRIBUTE_LOCKED, kể cả gọi thẳng API (R-02-09-12/13). Loại chưa có dịch vụ nào thì đổi tự do.
- Status true → false: còn dịch vụ `Status` true ⇒ CHẶN, nêu số (R-02-09-16, HAS_ACTIVE_CHILD); không còn nhưng DC-12 > 0 ⇒ cảnh báo M4 nêu số theo từng bảng, chỉ ghi khi xác nhận (R-02-09-17). Bật lại (false → true) làm được ngay, không điều kiện cha (R-02-09-18). Status mặc định true khi thêm (R-02-09-15).
- Xoá: DC-12 đếm trước (mọi dịch vụ thuộc loại, kể cả đã ngừng); > 0 ⇒ chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" (IN_USE), chỉ cho Ngừng sử dụng khi mọi dịch vụ con đã ngừng; = 0 ⇒ xác nhận rồi xoá thật (R-02-09-19).
- KHÔNG có bảng `ServiceGroup` (R-02-09-14). KHÔNG có dữ liệu khởi tạo (R-02-09-23). Bốn cột kiểm toán (R-02-09-20). Nhật ký adm.Log một dòng mỗi trường đổi, cùng giao dịch (A-67, R-02-09-21).
- XUẤT EXCEL: `POST /Export`, quyền `Export`, xuất TOÀN BỘ bản ghi khớp bộ lọc + tìm; cột Mã · Tên · Bản chất · Gắn phòng · Loại thanh toán · Trạng thái · Ngày tạo · Ngày sửa [AI-PROPOSED].
- NHẬP EXCEL: `GET /ImportTemplate` + `POST /Import` (CatalogImportBase, mẫu #3); cột Mã · Tên · Bản chất · Gắn phòng (BẮT BUỘC Có / Không) · Loại thanh toán (BẮT BUỘC khi Bản chất = Thanh toán, PHẢI trống khi Doanh thu) · Trạng thái (trống = true) [AI-PROPOSED]; kiểm toàn bộ trước, lỗi theo số dòng, xác nhận mới ghi; trùng Code / Name với CSDL (cùng khách sạn) VÀ giữa các dòng; CHỈ THÊM mới.
- HÀNG LOẠT: TỪNG dòng độc lập; quyền như hành động đơn (Xoá = `Delete`; Đặt Sử dụng / Ngừng sử dụng = `Edit`; Xuất đã chọn = `Export`); mỗi dòng áp đúng luật như thao tác đơn (Ngừng sử dụng: còn dịch vụ đang Sử dụng ⇒ HAS_ACTIVE_CHILD; tổng đếm > 0 ⇒ MỘT hộp xác nhận chung M6; Xoá: còn tham chiếu ⇒ IN_USE).
- listStandard: KHÔNG khai `exclude` (trừ quyết định 2) + `pageSize: { default: 50, max: 100 }`.
- Quyền: ServiceType/Index · Detail · Edit · Delete · Export (Import theo khung — mẫu #3 dùng `Edit`; nếu khung sinh quyền `Import` riêng thì đăng ký đủ và ghi `DEVIATIONS`).

Hint: Danh mục THEO KHÁCH SẠN, 12 cột, có ô phụ thuộc + thuộc tính khoá (lần đầu của PMS). `Service` đã có model + repository ⇒ dùng nguyên. Khung phải (dịch vụ của loại) KHÔNG làm lượt này.
```
