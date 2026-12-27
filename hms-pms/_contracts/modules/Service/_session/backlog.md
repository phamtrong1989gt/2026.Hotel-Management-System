# Backlog — Service

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] **(ĐÓNG 2026-11-26 — A-97, /vibe MeasureUnit: đơn vị tính theo khách sạn, xem decisions #23)** **MeasureUnit — đếm tham chiếu `Service.UnitId` LIÊN KHÁCH SẠN** — LÕI / FIX — BE: sau khi `Service` chuyển sang `IHotelScoped`, `UnitService.CountReferenceItemsAsync` chỉ thấy khách sạn của request (BR-M01-015: đếm toàn hệ thống) và ném khi đơn vị chưa gán khách sạn; cần hàm đếm TƯỜNG MINH liên khách sạn (A-84 mục 6b). KHÔNG sửa ở lượt #15 (module khác).
- [ ] **PMS chuyển sang dùng:** đổi thuế / phí hàng loạt — lõi đã có preset `SetValue` từ 29/11 (`batch-action-presets.yaml`, băm cả giá trị vào khoá chống trùng) và hộp FE nhập một giá trị; module đang tự viết `ServiceBatchRateRequest` + `BatchActionConfig` · VIBE · BE + FE
- [ ] **PMS chuyển sang dùng:** cột «Loại dịch vụ» lọc chọn NHIỀU theo API — lõi đã có từ 7.2.0 (`find` kiểu select-api `multi: true`), màn đang chọn MỘT · VIBE · FE.
- [→] **`dialog.size` theo `Nature`** — LÕI — FE: khung chỉ cho MỘT cỡ cố định ⇒ `dialog-xl` cho cả Revenue và Payment (GAP G2). ⟶ chờ lõi: nhóm 12 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] **Hộp M2 — thiết kế UI/UX** — VIBE — FE: HOÃN theo dev chốt 2026-11-22 (`ui-debt.md`).
- [x] **FE dịch vụ + gán cấu hình** — gen-module — FE: XONG 2026-11-22 (`pt-dev` PHASES fe).
- [x] **Chỉ mục lọc / bao phủ của `Transaction`** — SPEC — BE: module MOD-08 bổ sung khi sinh; ở #15 chỉ khai `IX_Transaction_ServiceId` / `RoomId` / `ReferentId`. ⟶ ĐÓNG 2026-12-27 (A-238): `IX_Transaction_*` đã có trong `_architecture/sql/schema.current.sql`.
- [ ] **XEM BẰNG MẮT** — còn hộp Đổi giá và hộp đổi thuế / phí hàng loạt; sắp theo cột Thuế / Phí. Lưới Dịch vụ, hộp Thêm và màn Gán dịch vụ đã mở thật 25/12/2026 (`.local/review-20261225/snap/e-gia-dich-vu/`) · VIBE · FE
- [ ] **TEST thêm:** guard `Edit` khi `BillType` / `IsAllowEditPrice` / `IsDiscountTrans` = null ở TẦNG DỊCH VỤ (`ServiceService.cs:251-256`); ~~test TRỰC TIẾP cho nhánh `continue` mới ở `HotelScopedDbContext.cs:287`~~ XONG 2026-12-03 (`HotelScope/HotelScopedDbContextCompositeKeyTests.cs`, A-143) — còn guard `Edit` · VIBE · BE test
- [ ] **FE dọn nhỏ:** `formatVnNumber` / `formatPercent` chép ở hai nơi (`service-payload.util.ts`, `hotel-service-binding.util.ts`), dựng bằng `Intl.NumberFormat` thay vì `formatNumber(v, 'vi-VN')` (fe-codegen-guide §10); `col('taxRateText', { field: 'taxRate' })` thay `override handleSortData` · cột ma ở «cấu hình cột» đã lưu của bản FE cũ (bấm «Khôi phục mặc định») · VIBE · FE
- [ ] **Tài liệu spec:** `api.yaml` / PRD ghi ba trường lệnh Sửa nay BẮT BUỘC (nullable + `[Required]`) — đã thêm một dòng ở `api.yaml`; PRD chưa · SPEC
- [→] **`deleteGate` một khoá** `service.deleteBlocked` (câu «đang được gán cho cấu hình [BindingCode]» của máy chủ không tới FE) — chấp nhận hoặc đề xuất lõi cho `deleteGate`… ⟶ chờ lõi: nhóm 12 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] Bốn điểm báo lõi ngày 22/11: preset một giá trị, khoá chống trùng, `ct-select-for-api [disabled]` lõi đã có (có trong bản lõi 7.3.0 PMS đang ghim); còn «cột ẩn mặc định» — nhóm 12 ở `_contracts/_plan/de-nghi-loi.md` · LÕI
- [x] **(ĐÓNG 2026-12-03 — A-143: PerRow «Đặt Ngừng sử dụng» đọc lại dòng gán trong Serializable; Đổi giá tắt IsNET chạy Serializable — decisions #29 / #30)** **(A-142, review đợt 2 — để sau)** «Đặt Ngừng sử dụng» hàng loạt kiểm BOUND_TO_CONFIG ở Validate (ngoài giao dịch) — chưa đọc lại trong PerRow như «Đặt Sử dụng»; Đổi giá BOUND_KEEP_ISNET vẫn ở RepeatableRead — FIX — BE: ngoài danh sách việc dev giao.
- [ ] **(A-142)** Serializable / bế tắc thật trên SQL Server chưa thử (SQLite) — TEST — BE.
- [ ] **(A-142)** CHECK 48 WARN: 12 cột lưới chưa lọc nâng cao (`advancedFields` / `advancedExclude` — A-140 C8) — SPEC / FE.
- [ ] **(2026-12-09)** Hộp Đổi giá còn hai ô «Chọn từ danh mục» — hỏi dev có bỏ như hộp Thêm không · VIBE · FE
- [ ] **(2026-12-09)** Hộp Sửa ở 1366×768 phải cuộn để thấy hàng Giảm giá / Sử dụng (dải ghi chú «Giá, thuế, phí chỉ xem» cao) — rút ghi chú còn một dòng nếu dev muốn · VIBE · FE
- [ ] **(2026-12-09)** Giao diện gọi «Một dòng theo dịch vụ», BE `Domain/Service.cs` vẫn Display «Mặc định» (hiện ở lịch sử / Excel) — đổi cùng chữ cần soát đường Nhập Excel · VIBE · BE
- [ ] **(2026-12-09)** Hộp Thêm: loại chỉ tìm ra bằng ô tìm (ngoài 50 mục đầu) không bao giờ có Bản chất (`onTypePicked` nạp lại đúng trang đầu) — có từ trước · VIBE · FE
- [x] **(2026-12-09)** `ct-radio-group` không vẽ dấu * cho ô bắt buộc («Vào tiền mặt của ca») — đề xuất lõi · LÕI ⟶ ĐÓNG 2026-12-27 (A-238): lõi đã có từ 7.3.0: `ct-radio-group` vẽ dấu * và chú thích.
- [ ] **[VIBE] Nút «Đổi giá, thuế, phí» ngay trong hộp Sửa dịch vụ** — VIBE — FE — D-review UX 2026-12-24 — CHƯA làm (hiện chỉ ở cột «Hành động» của lưới, quyền ChangePricing).
- [ ] **[BE] `SearchServiceTypes` trần 50 dòng cho ô lọc nạp sẵn** — BE — BE/FE — Hơn 50 loại thì ô lọc quay về gõ-tìm; nếu cần thì BE cho `pageSize` lớn hơn.
