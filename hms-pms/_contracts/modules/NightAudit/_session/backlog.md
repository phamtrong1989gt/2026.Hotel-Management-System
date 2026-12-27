# Backlog — NightAudit

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] Đợt 2 (A-114): F-11-02 / 03 / 04 — spec + BE xong 2026-12-01 (pt-dev); FE xong. Đợt 3 (A-135): F-11-05 Sửa ngày hệ thống, F-11-06 Rà soát dữ liệu — spec + BE + FE 2026-12-01 (pt-dev), chờ review. — soát BE↔FE và rà luật 2026-12-13 (decisions #47, #48).
- [x] (A-114 mục 2 — chỗ cắm; A-122 / A-123(2)) Kiểm GATE-05: ĐÃ đủ 31 cặp bắt buộc (2026-12-12, decisions #42: MOD-06 NA-25 / NA-26, MOD-08 NA-15…NA-24; MOD-10 NA-11…14 và các module khác đã cài trước đó) · BE
- [x] (A-114 mục 2 — chỗ cắm GATE-06) MOD-10 (cần `ShiftDayCut` + bên nhận EV-10 / EV-11 của F-10-07), MOD-12 · VIBE · BE (module chủ). (MOD-09 bỏ — decisions #49.) — **đã đủ** MOD-06, 07, 08, 10, 12.
- [x] (review #24 A-123(3)) NA-06 nay một truy vấn tập theo ngày D (định nghĩa «đủ tiền phòng» giữ như VW-06) — 2026-12-01.
- [x] NA-07: người thực hiện của bill (người ghi giao dịch mới nhất) VW-22 chưa trả ⇒ đang để trống · VIBE · BE (Folio). — **đã làm 2026-12-13** (decisions #50).
- [x] `FixLink` của các kiểm (`/main/reservation?…`, `/main/shift?…`, `/main/folio…`) là [AI-PROPOSED]; khớp route FE thật ở lượt FE · FIX · FE. — **đã khớp** (decisions #47, bài kiểm `night-audit-links`).
- [x] Chip ngày hệ thống ở thanh đầu ứng dụng (UI-11-01-1, hoãn theo DEV CHỐT 4) — LÕI FE nếu khung chưa có điểm gắn. — **đã có** «Ngày HT» trên thanh đầu (2026-12-13).
- [x] (review vòng một M2) Hồ sơ H1b đã theo mã (2026-11-26): `A-95`, `A-86` trỏ sang, `conventions.md` §3, README module · dev chốt.
- [x] Hai câu của F-11-01 lệch nhau khi chưa có dòng: R-11-01-17 «các ô còn lại để trống» ↔ mục Giao diện M1 «thay toàn bộ thân bằng g-empty-state (các ô không hiện)». Mã theo mục Giao diện — sửa tệp chức năng · SPEC. — **đã sửa câu R-11-01-17** 2026-12-13.
- [ ] Kiểu ngày ở model FE: `businessDate` / `clockDate` khai `string` — lý do: giá trị chạy thật là chuỗi ISO, hiển thị qua `ct-info` `type: date`, cùng cách `room-block.model.ts` / `partner.model.ts`; `type-mapping.yaml` (DateTime → `Date`) và đa số model khác khai `Date` — dev chốt có gom về một kiểu không · FIX · FE.
- [x] Chú thích «hai repository» ở `WarehouseRepository.cs`, `TaxAndServiceChargeRepository.cs`, `TestSoftDeleteRepository.cs` đã sửa (2026-11-26).
- [x] (A-135, decisions #32) NA-21 phần kho (MOD-12 `StockWrongDateNightAuditCheck`) CHƯA hỗ trợ Rà soát: phần (a) «Date > D» sai với ngày đã qua — cần nhánh Scan so `CreatedDate` với dòng Close của D (R-11-06-15) ở lượt của MOD-12 · VIBE · BE (Stock). — **đã làm 2026-12-13** theo R-12-05-37 (decisions #50).
- [x] (decisions #42, đã thêm 2026-12-12) Màn Đóng ngày chưa nhận hai đường sửa `/main/partner-receipt` (NA-21 phiếu thu, NA-23 a) và `/main/hotel-service-binding` (NA-24): thêm vào `NIGHT_AUDIT_FIX_ROUTES` (FE night-audit.util.ts) · VIBE · FE
- [ ] (soát 2026-12-12, chờ dev) NA-19 phòng đã Check-out thiếu tiền phòng đêm < D: link sang Folio nhưng không thao tác nào ghi được đêm đó (chỉ xảy ra với dữ liệu bất thường). Đề xuất: giữ Chặn, để `FixLink` trống («Cần hỗ trợ kỹ thuật») · VIBE · BE (Folio).
- [x] (soát 2026-12-12) NA-06 gắn nhãn «Phòng-đơn {id}» / «Đơn {id}», các kiểm khác dùng số phòng + mã đơn — dùng chung `StayLabelsAsync` / `BookingReferencesAsync` · VIBE · BE. — **đã sửa 2026-12-13**, cùng các kiểm NA-03, 07, 17, 20, 25 và GATE-06 MOD-06 (decisions #50).
- [x] (soát 2026-12-12) `NIGHT_AUDIT_FIX_ROUTES` chưa nhận `declaration`, `e-invoice`, `stock`, `stock-count`, `room-plan`; `folio?transactionId=` màn Folio chưa đọc · VIBE · FE. — **đã sửa 2026-12-13** (decisions #47, #48).
- [x] (soát BE↔FE 2026-12-13) Bổ sung mục liên kết: cả `room-plan` / `e-invoice-log` / `declaration/overdue` bị bỏ; khi mở thêm thì `e-invoice?id=`, `e-invoice-log?support&id=`, `stock?productId=` (màn đọc `key`), `declaration?fromDate=` (màn đọc `arrivalDateFrom`) cũng chưa được đọc; vướng mất nút còn có `groupKey` thì hiện nhầm «Cần hỗ trợ kỹ thuật» · FIX · FE + BE. — **đã sửa 2026-12-13** (decisions #47, #48).
- [x] (soát 2026-12-13) Sửa ngày: `ShiftDayCutReopenCheck.FromDateAsync` so giờ đồng hồ `OpenedAt` / `ClosedAt` với ngày hệ thống min(N, D) ⇒ ngày hệ thống trễ thì ca của ngày cũ chặn, không gỡ được. Đúng chữ R-10-07-34 cũ, không còn hợp Shift #43…#45 — đề xuất so `BusinessDate` / `ClosedBusinessDate`; **chờ dev chốt** · SPEC + BE. — **đã sửa 2026-12-13** (decisions #47, #48).
- [x] (soát 2026-12-13) Mở lại ngày khi điều kiện không đạt (chưa đóng / vừa mở lại / quá hạn) vẫn chạy mọi kiểm và hiện bảng điều kiện + «Tổng N vướng» của chính ngày đang mở (F-11-03: chỉ còn dải đỏ) · FIX · BE / FE. — **đã sửa 2026-12-13** (decisions #47, #48).
- [x] (soát 2026-12-13) Rà soát: chạy lại khi đang chọn 100 dòng/trang ⇒ máy chủ trả 50, `applyResult` không đặt lại `pageSize` ⇒ dòng 51…100 không hiện · FIX · FE. — **đã sửa 2026-12-13** (decisions #47, #48).
- [x] ~~(soát 2026-12-13) MOD-09 chưa đăng ký kiểm GATE-06~~ — BỎ: dev chốt hoá đơn điện tử không liên quan đến đóng ngày (decisions #49).
- [x] (soát 2026-12-13, nhỏ) Hộp xác nhận đóng ngày: × khi phát hiện Chặn mới không làm mới màn sau; chỉ liệt kê 100 cảnh báo đầu không ghi «n/N». Xem trước Mở lại không kiểm ngày dòng Close = D − 1 (R-11-03-5). Dấu nội dung mã lệnh Đóng ngày thiếu mốc nhật ký (đóng lại sau mở lại, mất phản hồi ⇒ lần đầu không đóng). Câu «trước khi mở lại ngày» hiện trong hộp Sửa ngày · FIX · BE / FE. — **đã sửa 2026-12-13** (decisions #47, #48).
- [ ] (2026-12-13, nhỏ) Thông điệp kiểm kho còn gọi «Dòng kho {Id}» / «Sản phẩm {Id}» (NA-21, 27, 28, 29) — đổi sang tên sản phẩm ở lượt của MOD-12 (tệp kho đang có phiên khác sửa) · VIBE · BE (Stock).
- [ ] (2026-12-13, nhỏ) Câu chặn Check-out / huỷ của Folio gọi Folio bằng Id phòng-đơn (`FolioRules.FolioName`, R-08-01-4) — đổi ở lượt của MOD-08 · VIBE · BE (Folio).

## Chờ lõi hoặc module khác (không chặn việc đóng module này)

- [→] [waiting A-55] EV-10 / EV-11 phát SAU commit (A-123(1)); bên nhận lỗi (vd `HousekeepingDayClosedHandler` #30) chỉ ghi log — CHƯA thử lại / chống trùng; EV-23 chưa chống… ⟶ chờ lõi: nhóm 1 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] NA-33 thật (đếm sự kiện chưa giao DC-18) khi có outbox lõi (A-55) — hiện trả Đạt vì bộ phát đồng bộ (decisions #21) · LÕI. ⟶ chờ lõi: nhóm 1 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] VW-14 (MOD-15 đọc NightAuditLog + NightAuditAvailability) chưa làm — chưa có bên đọc · VIBE · BE. ⟶ ĐÓNG 2026-12-27 (A-238): `RevenueReportService.Data.cs:170-182` đọc `NightAuditLog` và `NightAuditAvailability`.
- [ ] Spec Hotel (#7) PRD §9.3 / §10 còn ghi «H3 chỉ ghi log, chưa bên nhận» — đồng bộ bằng `/spec-update` của module Hotel (không sửa từ lượt này).
- [ ] (review vòng một M6; ngoại lệ A-96, dev chốt 2026-11-26) `RoomBlockService` (#12) + `ServiceService` (#15) đọc thẳng `ITimeSystemRepository` — chuyển sang `ITimeSystemView` (R-11-01-18) bằng `/vibe` của module chủ · VIBE · BE.
- [ ] Quy tắc ngày bắt đầu (đổi UTC+7, cận 2000-01-01, hôm nay + 1) khai ở HAI nơi: `NightAuditDateRules` và `HotelService.Validation` (#7) — gom một nơi khi sửa #7 · VIBE · BE.
- [ ] (review #24 m5) Các kiểm MOD-06 / NA-08 / GATE-06 vẫn nạp dòng chiếu cột (phạm vi ngày D / đối tượng đang mở) để đếm theo người — repository lõi chưa có GroupBy; Seal / CountByAction đã Count / Sum trong CSDL · VIBE · BE.
- [→] (decisions #31) Rà soát chạy nền + tiến độ + Dừng (R-11-06-23, 26) khi lõi có hàng đợi việc nền theo khách sạn — hiện chạy đồng bộ trong request · LÕI / VIBE. ⟶ chờ lõi: nhóm 2 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] (decisions #33) Xuất CSV của Rà soát (R-11-06-30) — `IExportService` của lõi chỉ Excel · LÕI. ⟶ chờ lõi: nhóm 4 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] (A-138 (4)) Cổng UI-06 (`check:ui-rules`) nhận nhầm định danh `canSetDate` / `canReopen` là ngày ⇒ đã tránh bằng getter `bandOk` ở mã PMS; đề xuất LÕI sửa cổng bỏ qua `can*Date` (điều phối chuyển) · LÕI. ⟶ ĐÓNG 2026-12-27 (A-238): cổng UI-06 của lõi đã bỏ qua `can* / is* / has*Date` (03/12).
- [→] (decisions #37) Dấu «đang chạy» nguyên tử (một lượt mỗi người dùng × khách sạn trên nhiều máy chủ) — `IDistributedCache` không có «đặt nếu chưa có» · LÕI. ⟶ chờ lõi: nhóm 14 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] (A-135) Rà soát: NA-15…20, 22, 23, 25, 26 đã đăng ký và khai `SupportsScan` (2026-12-12); còn NA-36 (MOD-16) hiện dòng UNSUPPORTED «chưa đăng ký» tới khi module chủ cài · VIBE · BE (module chủ).
- [ ] (soát 2026-12-12) NA-21 đọc `Transaction` theo `CreatedDate` không có chỉ mục: thêm `(HotelId, CreatedDate)` bằng script SQL khi dữ liệu lớn · VIBE · BE / SQL.
- [ ] (soát 2026-12-12) NA-26 khi chưa đóng ngày lần nào (`LastCloseAt` trống) nạp mọi đơn một lần — đọc theo lô · VIBE · BE (Reservation).
- [ ] (soát 2026-12-13, nhỏ) Mở /main/stock?productId= từ lối sửa: màn không có nhãn «đang lọc một sản phẩm», bỏ lọc phải qua ⋮ «Xóa bộ lọc» · VIBE · FE (Stock).
- [ ] (soát 2026-12-13, nhỏ) Người không có quyền Detail bấm «Mở chỗ sửa» sang Đặt phòng chỉ thấy danh sách, không có lời báo thiếu quyền · VIBE · FE (Reservation).
- [x] 2026-12-13 (lượt ShiftCashMovement, commit 5239830): test `night-audit-names` bỏ một dòng kiểm đọc tệp màn danh sách thu chi đã xoá. · VIBE · FE
- [x] 2026-12-14 (lượt TicketPriceEarlyLate) `PmsModule.cs` chỉ đổi ở khối phụ phí đến sớm / về muộn; khối của module này không đổi · VIBE · BE
- (2026-12-17) Dashboard (OperationsReport, lệnh GetOverview) đọc INightAuditService.GetCurrentDate (LagDays) của module này, chỉ đọc; đổi ý nghĩa / chữ ký thì chạy lại test OperationsReportOverview*.
- [ ] (dev 2026-12-24 chốt review UX, chưa làm) NA-36 chưa có TÊN ở BE `NightAuditCheckNames.cs` (FE đặt «Kiểm tra của kênh bán», cho phép riêng ở test check-names) — cần thêm tên ở BE rồi bỏ ngoại lệ FE_ONLY · VIBE · BE
- [ ] (dev 2026-12-24 chốt review UX, chưa làm) Nút chính hộp «Sửa ngày» còn khoá theo `lockReason` (thiếu N / có vướng) — nếu muốn bỏ khoá thì phải để lỗi hiện dưới ô N trước · VIBE · FE
- [ ] (dev 2026-12-24 chốt review UX, chưa làm) Hộp Rà soát / Đóng ngày: tự «Kiểm tra lại» khi người dùng quay lại tab; câu «ngày đồng hồ» ở dải lệch ngày chưa đổi chữ (test `night-audit-wiring` ghim); nhãn dựng bằng `translate.instant` chưa dựng lại khi đổi ngôn ngữ (app cố định tiếng Việt) · VIBE · FE
- [ ] (dev 2026-12-24 chốt review UX, chưa làm) Trạng thái «Trễ 1 ngày» ở trang «Ngày hệ thống» vẫn tông cam; ScreenSnapshot cho trang «Ngày hệ thống» · VIBE · FE
- [ ] (2026-12-28, A-238 K1-10) Nhật ký «Quét rà soát» còn mã chức năng `(M11-F06-RUN_SCAN)` / `(M11-F06-EXPORT)` trong câu (`NightAuditScanService*.cs`); test `UserTextRulesTests` đang cho qua hai chỗ này · VIBE · BE
