# Backlog — RevenueReport

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] FE lượt 2: M1–M7, M9 (route `revenue-report` + 5 route con, bảng điều khiển dùng control có sẵn, KHÔNG CSS riêng — DEV CHỐT 7) · VIBE · FE — 2026-12-01, nợ UI ở `../ui-debt.md`
- [ ] `GetPartners` đọc `Keyword` nhưng `ct-select-for-api` gửi `key` ⇒ ô Đối tác M9 đang nạp ≤ 1.000 đối tác rồi tìm ở máy khách; thêm `Key` (bí danh) vào `RevenueReportPartnerQuery` để tìm trên máy chủ · FIX · BE+FE
- [ ] Lõi: `g-simple-table` vẽ hàng Tổng chỉ khi có dòng (đặc tả MOD-15 muốn «hàng Tổng 0» khi rỗng) và không có cấu hình cột ẩn / `title` tiêu đề cột; `g-table-template` không có hàng Tổng chân bảng · LÕI · FE
- [ ] Khi #28 / #31 / #24 công bố VW-03 / VW-05 / VW-14 dạng tổng gom (GROUP BY ở CSDL, phân trang nhóm): đổi `RevenueReportReader` sang khung nhìn, bỏ cộng trong bộ nhớ (decisions #5) · VIBE · BE
- [ ] Lõi: `IExportService.ExportRowsAsync` chưa có dòng tiêu đề (khách sạn, logo, bộ lọc, «Số liệu lúc», người thực hiện) và nhiều trang tính (F-15-08 R-15-08-30) — decisions #10 · LÕI · BE
- [ ] Lõi: `ExportRowsAsync` tự ghi thêm một dòng nhật ký «Kết xuất dữ liệu» ⇒ mỗi lần Xuất có HAI dòng (PMS + lõi) trong khi R-15-01-39 nói MỘT dòng · LÕI · BE
- [ ] Đo hiệu năng AC-M15-182 (300 phòng, 366 ngày, 120.000 giao dịch) trước khi cân nhắc chỉ mục / bảng đệm (R-15-01-43, R-15-04-44) · VIBE · BE
- [ ] TRƯỚC khi lên quy mô lớn (A-131 mục 2): tổng gom GROUP BY / SUM ở CSDL cho VW-03 / VW-05 / VW-14 và đo AC-M15-182 (300 phòng, 366 ngày, 120.000 giao dịch); bỏ trần MaxScanTransactions / MaxScanStays khi xong · VIBE · BE
- [ ] Lõi: chưa có lớp dùng chung «hàng lọc xuất sổ» (hàng ô rộng theo nội dung + hàng nút) — hiện dùng `FE/src/app/features/main/report-filter/report-filter.scss` cục bộ cho ba báo cáo; khi lõi có thì bỏ tệp này · LÕI · FE
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. · FIX · FE
- [ ] (2026-12-16, lượt Dashboard của OperationsReport) Nút «Xem chi tiết» ở Dashboard mở báo cáo doanh thu nhưng không mang theo khoảng ngày: cần màn nhận khoảng ngày từ đường dẫn · VIBE · FE
- [ ] (2026-12-21; dev CHỐT: chỉ người có quyền xuất, báo cáo tự tạo dùng quyền mới `ReportCenter/Export`) Dev muốn menu «Export To» của trình xem có đủ định dạng DevExpress (kể cả ảnh), hiện chỉ PDF (XLSX / DOCX theo quyền Export, báo cáo tự tạo chưa có quyền xuất): việc của LÕI — phiếu `_bmad/_pending/2026-12-21_ReportCenter_trinh-xem-bao-cao-chi-cho-tai-pdf-mo-du-dinh-dang-devexpress-theo-quyen-xuat.prompt.md`; PMS chỉ truyền cờ `officeDownload` · LÕI · BE+FE
- [ ] (2026-12-21, lượt Hotel «logo khách sạn», A-216) Bản in PDF và «Xem bản in» của module này nay có LOGO khách sạn ở đầu trang (gắn chung ở `PmsReportPrinter`, không đổi mã của module); ba DTO đầu trang báo cáo trên MÀN HÌNH (`*ReportHeaderDTO.Logo`) vẫn mang đường dẫn cũ, chưa dùng ảnh — chỉ đổi nếu màn cần hiện logo · VIBE · BE+FE
- [ ] (2026-12-24, review UX S1b) `RevenueReportShiftRowDTO` chỉ có mã ca — cần BE trả nhãn ca (người mở ca · giờ mở) để cột Ca hiện tên thay «Ca {{n}}» · BE+FE
