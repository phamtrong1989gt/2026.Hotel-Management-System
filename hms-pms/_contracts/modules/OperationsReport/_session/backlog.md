# Backlog — OperationsReport

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] FE lượt 2: M1–M10 (route `operations-report`, Dashboard dùng control có sẵn, KHÔNG CSS riêng — DEV CHỐT 3) · VIBE · FE — 2026-12-01
- [→] Khi #28 / #31 / #38 công bố VW-03 / VW-05 / VW-13 dạng tổng gom (GROUP BY ở CSDL): đổi phần đọc của OperationsReportService sang khung nhìn, bỏ cộng trong bộ nhớ… ⟶ theo dõi ở sổ RevenueReport, mục tổng gom (RevenueReport làm chủ).
- [ ] VW-06 chỉ có hàm theo MỘT đơn: thẻ Khách đi gọi một lần mỗi đơn — đề xuất #31 thêm bản theo lô (≤ 100 mã) · VIBE · BE
- [→] Lõi: `IExportService.ExportRowsAsync` chưa có dòng tiêu đề (khách sạn, logo, bộ lọc, «Số liệu lúc», người thực hiện) và nhiều trang tính (F-15-12 cần trang «Điều chỉnh… ⟶ chờ lõi: nhóm 4 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] Đo hiệu năng AC-M15-182 / AC-M15-194 trước khi cân nhắc chỉ mục / bảng đệm (R-15-05-49) · VIBE · BE
- [ ] M10 Kiểm soát nội bộ: đổi trang bảng «Điều chỉnh kiểm kê» chạy lại CẢ báo cáo (GetInternalControl đọc hai phần một lần — FE internal-control `onStockPage`); tách endpoint / tham số chỉ đọc phần kiểm kê khi cần (review #47 minor 13 — điều phối: ghi backlog, không sửa) · VIBE · BE+FE
- [ ] Trần đọc một lần (A-131 mục 2: giao dịch 200.000, biến động kho 200.000, đơn quét từ khoá 100.000 — `OperationsReportRules.MaxScan*`) là chặn tạm; bỏ khi tổng gom / tìm bỏ dấu chuyển xuống CSDL (cột tính sẵn đã bỏ dấu) · VIBE · BE
- [→] Lõi: chưa có lớp dùng chung «hàng lọc xuất sổ» — xem `report-filter/report-filter.scss` (dùng chung với RevenueReport / GuestReport); ô chọn nhiều của lõi cắt chữ «…»… ⟶ chờ lõi: nhóm 15 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. · FIX · FE
- [x] Dashboard Gói A — FE: dựng màn thật từ bản mẫu `features/sample/operations-dashboard` theo DTO `GetDashboard` mới (`revenueAllowed` false ⇒ không vẽ khối tiền; trường null có thể bị đường mã hoá bỏ hẳn ⇒ FE coi thiếu = null) · VIBE · FE ⟶ ĐÓNG 2026-12-27 (A-238): màn thật ở `FE/src/app/features/main/operations-report/dashboard` (A-234).
- [x] (2026-12-17) Dashboard Gói B (sau Gói A, dev D4): «Khách đến và đi», «Tình trạng phòng», đủ «Cần chú ý» — endpoint `GetOverview`; cần sửa R-15-10-4 hoặc module chủ công bố bộ đếm (ui-design mục 3 dòng 14) · SPEC+BE · R-15-10-32
- [→] Lõi: catalog `screens.yaml` chưa cho `status-band` / khối số-theo-mốc (`meta-list`, `chart-card`) ở `analytics-dashboard` — M9 đang khai bằng `detail`; đề xuất thêm vào… ⟶ chờ lõi: nhóm 12 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] Công thức Doanh thu phòng của `RevenueReportMath` còn khác Dashboard / Báo cáo nhanh (dòng giảm giá cả hoá đơn — decisions #21): dev quyết có thống nhất không · VIBE · BE
- [x] Dashboard «Xem chi tiết» không mang khoảng ngày sang báo cáo Doanh thu (chạm module RevenueReport) — review Gói A W2 · VIBE · FE — đóng 2026-12-24: mang `?date=` (D4b)
- [ ] Báo cáo nhanh cuối ngày chưa ẩn tiền theo quyền Doanh thu (Dashboard đã ẩn) — chờ dev chốt, review Gói A W5 · SPEC+BE · quyền
- [ ] Dashboard lỗi một nguồn là lỗi cả trang, chưa lỗi theo khối (Gói A một lệnh đọc) — làm cùng Gói B, review Gói A W6 · VIBE · BE+FE
- [ ] Bảng «Phòng trống đêm mai» thiếu loại phòng đã Ngừng (R-15-10-12 ghi «kể cả loại Ngừng»; VW-02 gọi mọi loại chỉ trả loại đang Sử dụng — có từ trước Gói A), review Gói A G3 · FIX · BE
- [ ] screens.yaml M9 khai `uses: GetContext` — rà lại, review Gói A G6 · SPEC
- [x] (2026-12-16, xem màn thật) Dashboard ẩn tiêu đề trang nên hàng tab nhảy lên khoảng 40px khi chuyển qua lại với 5 báo cáo còn lại (đúng bản mẫu đã chốt) · chờ dev quyết · FE ⟶ ĐÓNG 2026-12-27 (A-238): A-234 đổi Dashboard thành một trang riêng, bỏ hàng tab chung.
- [x] (2026-12-16, xem màn thật) Biểu đồ 7 ngày: chấm viền nét đứt của ngày «Chưa có số chốt» ở cỡ 8px nhìn như bị gãy · FE — đóng 2026-12-26: nét ngắn riêng
- [x] (2026-12-17, Gói B) «Xem danh sách» ở khối «Khách đến và đi» chưa mang Ngày xem sang báo cáo — báo cáo mở ở ngày hệ thống · VIBE · FE — đóng 2026-12-24: mang `?date=` (D4b)
- [ ] (2026-12-17, Gói B) Đo số truy vấn / thời gian GetOverview trên dữ liệu thật (ước ~30 truy vấn; dữ liệu dev nhỏ: 25 ms, 2026-12-26); CountShortcutsAsync và GetStockWarnings tính thừa để lấy một số — chậm thì thêm hàm đếm riêng · VIBE · BE
- [ ] (2026-12-17, Gói B) Lúc «Làm mới» khi không có việc: thẻ «Cần chú ý» trống tới khi số về (đúng R-15-10-42); ô số Gói A còn giữ ngày cũ khi khối đến / đi đã sang ngày mới — dev muốn khung chờ thì làm · VIBE · FE
- [→] (2026-12-21, lượt Hotel «logo khách sạn», A-216) Bản in PDF và «Xem bản in» của module này nay có LOGO khách sạn ở đầu trang (gắn chung ở `PmsReportPrinter`, không đổi… ⟶ theo dõi ở sổ Hotel, mục «ba DTO đầu trang báo cáo» (cùng một việc).
- [ ] (2026-12-24, review UX D4b) Các trang đích khác của «Đi tới» / «Xem danh sách» (Sơ đồ phòng, Khai báo lưu trú, Folio, Đóng ngày, Ca, Giữ chỗ) chưa nhận `?date=` từ Dashboard — CẦN CỤM KHÁC · FE
- [ ] (2026-12-24, review UX D4a) Quyền riêng cho Dashboard (hiện chung Index) — nếu cần «không có quyền Dashboard ⇒ về Sổ công nợ» thì thêm hành động quyền + script sso · BE+SQL · chờ dev
- [ ] (2026-12-24, review UX D12) KPI «Tổng doanh thu» của Dashboard chưa đổi nhãn «Tiền DV» (ngoài danh sách D12) — chờ dev chốt · FE
- [ ] (2026-12-24, review UX) Chưa làm: gom kiểu tab / hàng tab nhảy khi chuyển qua lại; phím tắt kỳ (Hôm nay · Tuần này · Tháng này) cho `ct-date-range` (`framework`, lõi); nhãn «Đã xử lý xong» (theo SRS); nhãn dựng bằng `translate.instant` khi đổi ngôn ngữ (app cố định tiếng Việt) · FE/lõi
- [ ] (2026-12-26, Dashboard một trang) Đo thời gian đọc bốn ô tiền trên dữ liệu THẬT (GetInternalControl đọc giao dịch cả tháng); chậm thì gom một lệnh đọc mới. Đã đo trên dữ liệu dev (20 phòng, 39 giao dịch): đủ ô tiền sau 151 ms, từng lệnh 21–32 ms — quá nhỏ để kết luận (`ui-design.md` 11.6) · VIBE · BE
- [ ] (2026-12-26, review) Bấm sang báo cáo rồi «‹ Dashboard» thì Dashboard về ngày hệ thống, không giữ Ngày xem đang chọn · VIBE · FE
- [ ] (2026-12-26, review) Chú giải ⓘ của ô chỉ số khi cả ô là liên kết: trình đọc màn hình đọc được, người chỉ dùng bàn phím chưa thấy hộp chú giải · VIBE · FE
- [ ] (2026-12-26, review BE) Bốn ô tiền gọi nguyên báo cáo gốc chỉ để lấy hàng tổng: Guest Ledger và Tiền cọc đọc mọi đơn (cọc: cả đơn đặt trước nhiều tháng, 100 đơn một lượt, không trần), City Ledger nạp mọi khoản phải thu / phiếu thu từ trước tới nay, Kiểm soát nội bộ đọc sổ cả tháng. Mức chậm với dữ liệu lớn CHƯA đo. Đề xuất: MỘT lệnh đọc chỉ trả hàng tổng, tính ở CSDL · VIBE · BE · chờ dev
- [ ] (2026-12-26, review BE) `OperationsReportService.Control.cs:133-139` đọc biến động kho của kỳ không đếm trước, không trần (trái A-131 mục 2; có từ trước) · FIX · BE
- [→] (2026-12-26, đo màn thật) Lõi: menu trái tính lại quyền ở MỖI lượt vẽ — `platform/layout/menu/vertical-menu/vertical-menu.component.ts:170` `checkRole` quét 285 quyền… ⟶ chờ lõi: nhóm 14 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] (2026-12-26, xem màn thật) Lõi: `ct-select-for-api` cỡ `input-sm` cao 36px, `ct-date` cùng cỡ cao 32px («Đối tác» và «Đến ngày» ở Sổ công nợ lệch 4px) · LÕI · FE · chờ… ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] (2026-12-28, review BE) Mẫu báo cáo khách sạn tự sửa không được áp ở màn «Báo cáo» cho MỌI báo cáo hệ thống của PMS (có từ khi lõi thêm `ReportHeading` 25/12): lõi bỏ các dòng thông tin đầu báo cáo rồi mới hỏi vị trí in, còn mẫu ở `PmsReportPrintSlots` vẫn có ba dòng đó nên `PmsReportLayoutFit` luôn báo lệch và ra mẫu gốc. Số liệu vẫn đúng. Sửa: cho dữ liệu mẫu đi qua cùng chuẩn đầu báo cáo, kèm test đi qua `ReportHeading` và thử một mẫu thật; mã băm của mẫu đổi nên bản riêng đang có sẽ hiện «Mẫu gốc đã đổi» · FIX · BE
