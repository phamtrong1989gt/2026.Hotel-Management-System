# Backlog — Product

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] **(ĐÓNG 2026-11-26 — A-97, /vibe MeasureUnit: đơn vị tính theo khách sạn, xem decisions #6)** **MeasureUnit — đếm tham chiếu `Product.UnitId` LIÊN KHÁCH SẠN** — LÕI / FIX — BE: sau khi `Product` chuyển sang `IHotelScoped`, `UnitService.CountReferenceItemsAsync` chỉ thấy khách sạn của request (BR-M01-015: đếm toàn hệ thống) và ném khi đơn vị chưa gán khách sạn; gộp với mục cùng loại của module Service.
- [x] **(XONG 2026-11-26 — gen-module pha `fe`; 2026-11-27 tìm dịch vụ phía máy chủ)** **FE sản phẩm** (M1 · M2 · M3 + hộp xác nhận) — gen-module pha `fe` — FE. Chú ý: `EditProductCommand` phải gửi đủ `status`, `serviceIds`, hai ngưỡng tồn; hộp Sửa gộp `Services` của DTO với kết quả `SearchServices` để dịch vụ đã ngừng còn hiện và bỏ chọn được.
- [ ] **Hộp M2 — thiết kế UI/UX** — VIBE — FE: HOÃN theo DEV CHỐT 4 (`../ui-debt.md`).
- [ ] **Đăng ký tham chiếu DC-12 ở nền tảng** (QP-5) — LÕI — BE: bốn bảng đếm của sản phẩm đang khai tại chỗ trong `ProductReferenceCounts`.
- [ ] **Kho chính tạo đồng thời** — FIX — BE: hai lần lưu song song ở khách sạn chưa có kho nào ⇒ một lần vi phạm duy nhất `(HotelId, Code)` và nhận câu «Mã hoặc Tên sản phẩm đã tồn tại» (lưu lại là được); chỉ gặp ở dữ liệu nạp ngoài MOD-02.
- [ ] **Chỉ mục `ProductId` của `TransactionItem` / `StockMovement` / `StockTransfer`** — SPEC — BE: kiểm lại khi MOD-08 / MOD-12 sinh (đếm theo `ProductId`).
- [x] **(ĐÓNG 2026-12-01 — lõi db0bbca 2026-11-28 sửa bằng `ImportSpec.RowAccepted`; test đổi thành `…_KiemTraVaNhapCungNhanDongDuoi`, decisions #20)** **Nhập Excel: «Kiểm tra» và «Nhập» lệch khi dòng trên lỗi, dòng dưới cùng Mã** — LÕI / FIX — BE: `CatalogImportBase.WithDuplicateCheck` (chỉ lượt Kiểm tra) ghi nhớ Mã / Tên của cả dòng sẽ bị loại nên dòng dưới bị báo «trùng một dòng phía trên trong tệp», trong khi lượt Nhập ghi được dòng đó. Test mô tả hành vi thật: `ProductBatchExportImportTests.Nhap_DongTrenLoiRoiDongDuoiCungMa_…` (lõi sửa thì cập nhật).
- [x] **`ct-money` làm tròn chữ số lẻ vượt `maxDecimals`** — LÕI — FE: ĐÓNG 2026-11-28 — PMS bật chế độ từ chối của ô tiền; ngưỡng tồn hạ về 2 chữ số lẻ (decisions #18).
- [ ] **Ô chọn NHIỀU tìm phía máy chủ** — LÕI — FE: lõi chỉ có `ct-select-for-api` (chọn một) và `ct-select-for-storage` (tìm phía trình duyệt); module đang ghép ô tìm riêng + `ServiceChoicePicker`.
- [ ] **Ô lưới nhãn nhỏ nhiều mục «+N»** — LÕI — FE: `cellTags` chỉ nối «, »; M1 cột «Dịch vụ liên kết» chưa đúng mục Giao diện (nợ `../ui-debt.md`).
- [ ] **(A-142, review đợt 2 — để sau)** Lô per-row «Đặt Sử dụng» chỉ Serializable TỪNG dòng, CHƯA cả lô (như Room A-141) — FIX — BE: chấp nhận theo khuôn Room.
- [ ] **(A-142)** Serializable / bế tắc thật trên SQL Server chưa thử (test chạy SQLite: chỉ ghi mức cô lập + bế tắc giả 1205) — TEST — BE.
- [ ] **(A-142)** CHECK 48 WARN: 7 cột lưới chưa lọc nâng cao (khai `search.advancedFields` hoặc `advancedExclude` — A-140 C8) — SPEC / FE: chưa nằm trong việc dev giao đợt này.
- [ ] **(UI dễ nhập 2026-12-09)** Hộp SỬA Sản phẩm chưa kiểm trên trình duyệt (lưới dev trống ⇒ ui-snap không mở được) — TEST / FE: soi khi có dữ liệu mẫu (Mã khoá, ghi chú khoá Đơn vị `float`, ba ô chỉ đọc, probe chiều cao hộp).
- [ ] (review UX 2026-12-24, KHÔNG làm theo dev) Nút «Đổi giá…» ngay trong hộp Sửa sản phẩm + ô giá chỉ nhận số nguyên · VIBE · FE — dev chưa chốt.
