# Backlog — NightAudit

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Đợt 2 (A-114): F-11-02 / 03 / 04 — spec + BE xong 2026-12-01 (pt-dev); FE xong. Đợt 3 (A-135): F-11-05 Sửa ngày hệ thống, F-11-06 Rà soát dữ liệu — spec + BE + FE 2026-12-01 (pt-dev), chờ review.
- [ ] (A-114 mục 2 — chỗ cắm; A-122 / A-123(2)) Kiểm GATE-05 CHƯA cài — NA-32: module chủ đã đăng ký ≥ 1 kiểm mà thiếu cặp ⇒ CHẶN (MOD-06 NA-25/26, MOD-08 NA-15…24, MOD-10 NA-11…14); module chưa đăng ký kiểm nào ⇒ chỉ CẢNH BÁO: MOD-06 NA-25, NA-26 · MOD-07 NA-05, NA-31 (#chưa sinh) · MOD-08 NA-15…NA-24 (Folio #31 — module chủ cài `INightAuditCheck`) · MOD-10 NA-11…NA-14 (F-10-07) · MOD-12 NA-21, NA-27…NA-29 (#38) · MOD-09 NA-30 (#34) · MOD-05 NA-35 (#30) · VIBE · BE (module chủ).
- [ ] (A-114 mục 2 — chỗ cắm GATE-06) MOD-10 (cần `ShiftDayCut` + bên nhận EV-10 / EV-11 của F-10-07), MOD-12, MOD-09 · VIBE · BE (module chủ).
- [ ] [waiting A-55] EV-10 / EV-11 phát SAU commit (A-123(1)); bên nhận lỗi (vd `HousekeepingDayClosedHandler` #30) chỉ ghi log — CHƯA thử lại / chống trùng; EV-23 chưa chống trùng theo (khách sạn, ngày, mã). Làm khi có outbox lõi A-55 · LÕI / VIBE.
- [ ] NA-33 thật (đếm sự kiện chưa giao DC-18) khi có outbox lõi (A-55) — hiện trả Đạt vì bộ phát đồng bộ (decisions #21) · LÕI.
- [x] (review #24 A-123(3)) NA-06 nay một truy vấn tập theo ngày D (định nghĩa «đủ tiền phòng» giữ như VW-06) — 2026-12-01.
- [ ] NA-07: người thực hiện của bill (người ghi giao dịch mới nhất) VW-22 chưa trả ⇒ đang để trống · VIBE · BE (Folio).
- [ ] VW-14 (MOD-15 đọc NightAuditLog + NightAuditAvailability) chưa làm — chưa có bên đọc · VIBE · BE.
- [ ] `FixLink` của các kiểm (`/main/reservation?…`, `/main/shift?…`, `/main/folio…`) là [AI-PROPOSED]; khớp route FE thật ở lượt FE · FIX · FE.
- [ ] Chip ngày hệ thống ở thanh đầu ứng dụng (UI-11-01-1, hoãn theo DEV CHỐT 4) — LÕI FE nếu khung chưa có điểm gắn.
- [ ] Spec Hotel (#7) PRD §9.3 / §10 còn ghi «H3 chỉ ghi log, chưa bên nhận» — đồng bộ bằng `/spec-update` của module Hotel (không sửa từ lượt này).
- [x] (review vòng một M2) Hồ sơ H1b đã theo mã (2026-11-26): `A-95`, `A-86` trỏ sang, `conventions.md` §3, README module · dev chốt.
- [ ] (review vòng một M6; ngoại lệ A-96, dev chốt 2026-11-26) `RoomBlockService` (#12) + `ServiceService` (#15) đọc thẳng `ITimeSystemRepository` — chuyển sang `ITimeSystemView` (R-11-01-18) bằng `/vibe` của module chủ · VIBE · BE.
- [ ] Quy tắc ngày bắt đầu (đổi UTC+7, cận 2000-01-01, hôm nay + 1) khai ở HAI nơi: `NightAuditDateRules` và `HotelService.Validation` (#7) — gom một nơi khi sửa #7 · VIBE · BE.
- [ ] Hai câu của F-11-01 lệch nhau khi chưa có dòng: R-11-01-17 «các ô còn lại để trống» ↔ mục Giao diện M1 «thay toàn bộ thân bằng g-empty-state (các ô không hiện)». Mã theo mục Giao diện — sửa tệp chức năng · SPEC.
- [ ] Kiểu ngày ở model FE: `businessDate` / `clockDate` khai `string` — lý do: giá trị chạy thật là chuỗi ISO, hiển thị qua `ct-info` `type: date`, cùng cách `room-block.model.ts` / `partner.model.ts`; `type-mapping.yaml` (DateTime → `Date`) và đa số model khác khai `Date` — dev chốt có gom về một kiểu không · FIX · FE.
- [x] Chú thích «hai repository» ở `WarehouseRepository.cs`, `TaxAndServiceChargeRepository.cs`, `TestSoftDeleteRepository.cs` đã sửa (2026-11-26).
- [ ] (review #24 m5) Các kiểm MOD-06 / NA-08 / GATE-06 vẫn nạp dòng chiếu cột (phạm vi ngày D / đối tượng đang mở) để đếm theo người — repository lõi chưa có GroupBy; Seal / CountByAction đã Count / Sum trong CSDL · VIBE · BE.
- [ ] (A-135, decisions #32) NA-21 phần kho (MOD-12 `StockWrongDateNightAuditCheck`) CHƯA hỗ trợ Rà soát: phần (a) «Date > D» sai với ngày đã qua — cần nhánh Scan so `CreatedDate` với dòng Close của D (R-11-06-15) ở lượt của MOD-12 · VIBE · BE (Stock).
- [ ] (decisions #31) Rà soát chạy nền + tiến độ + Dừng (R-11-06-23, 26) khi lõi có hàng đợi việc nền theo khách sạn — hiện chạy đồng bộ trong request · LÕI / VIBE.
- [ ] (decisions #33) Xuất CSV của Rà soát (R-11-06-30) — `IExportService` của lõi chỉ Excel · LÕI.
- [ ] (A-138 (4)) Cổng UI-06 (`check:ui-rules`) nhận nhầm định danh `canSetDate` / `canReopen` là ngày ⇒ đã tránh bằng getter `bandOk` ở mã PMS; đề xuất LÕI sửa cổng bỏ qua `can*Date` (điều phối chuyển) · LÕI.
- [ ] (decisions #37) Dấu «đang chạy» nguyên tử (một lượt mỗi người dùng × khách sạn trên nhiều máy chủ) — `IDistributedCache` không có «đặt nếu chưa có» · LÕI.
- [ ] (A-135) Kiểm GATE-05 của module chưa sinh (NA-15…20, 22, 23 MOD-08; NA-25 / 26 MOD-06; NA-30 MOD-09; NA-36 MOD-16) — Rà soát hiện dòng UNSUPPORTED «chưa đăng ký» tới khi module chủ đăng ký + khai `SupportsScan` · VIBE · BE (module chủ).
