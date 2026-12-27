# Backlog — ServiceType

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] Ô chọn loại dịch vụ cho module Dịch vụ (#15): API CÓ PHẠM VI (`MinServiceTypeDTO` đã có + ánh xạ; lọc `Status = true` khi tạo mới, trả cả Ngừng sử dụng khi tra lịch sử — R-02-09-15) — làm cùng #15 · VIBE · BE/FE. ⟶ ĐÓNG 2026-12-27 (A-238): module Dịch vụ đã có ô chọn loại dịch vụ theo khách sạn (`ServiceService`).
- [x] (xong / lỗi thời — rà lô 4, A-140 C8 2026-12-01: `Service` đã `IHotelScoped`, `ServiceRepository.CountByServiceTypeAsync` đã dùng `ScopedQueryAsync`) #15 Service chuyển `IHotelScoped` ⇒ `ServiceRepository.CountByServiceTypeAsync` (đang `_context.Set<Service>()`) phải viết lại bằng `ScopedQueryAsync`; gate `HotelScopeArchitectureTests` sẽ đỏ nếu quên (hàm hiện đếm theo Id loại, không lọc khách sạn — vẫn đúng vì Id duy nhất toàn bảng) · VIBE · BE.
- [ ] Khung phải «Dịch vụ của loại đang chọn» (F-02-10) ghép vào màn `service-type` khi #15 có · VIBE · FE.
- [→] Tab 2 «Mã giao dịch - Dịch vụ» của hộp khách sạn (phần 2 của Hotel #7) · SPEC/VIBE · FE. ⟶ theo dõi ở sổ Hotel, mục F-02-14 + F-02-15 (hộp khách sạn nay một thân, không tab; chờ dev quyết có còn làm không).
- [x] Danh sách tham chiếu logic DC-12 (QP-5): khi module khác (Transaction MOD-08…) thêm cột `ServiceTypeId`, thêm MỘT khối ở `CountReferenceItemsAsync` / `GetUsageAsync` · VIBE · BE. ⟶ ĐÓNG 2026-12-27 (A-238 mục 3): vẫn khai tại chỗ nhưng nay có test canh `Architecture/CatalogReferenceColumnsTests.cs` — cột mới trỏ về danh mục mà quên khai thì test đỏ.
- [x] `ExcelImportService.Convert` gọi `Enum.IsDefined(Type, int)` ném với enum nền `byte` (số 0/1 của cột enum bị báo «giá trị không hợp lệ») — đề xuất cho LÕI: dùng `Enum.IsDefined(t, Enum.ToObject(t, n))` hoặc so theo `Convert.ToInt64`; tới lúc đó mỗi cột enum `byte` tự khai `Resolver` · LÕI · BE.
- [ ] FE: chưa dùng `titleParams` cho hộp M4 (khối ghi chú viết tay đã bỏ). Phần BE (`ListStandard` / `ChangeLogText`) đã xong · VIBE · FE
- [ ] **UI/UX M2 (nợ):** `/ui-design ServiceType --tra-no` — màn phức tạp (ô phụ thuộc), xem `ui-debt.md`. Lượt «dễ nhập» 2026-12-09 đã làm trên màn thật.
- Đóng 2026-11-22: mục FE đã sinh; mục LÕI `ExcelImportService.Convert` (enum nền `byte` + ô số) đã sửa ở lõi (`_pending/_done`) — nhánh số của `Resolver` riêng của module còn lại là nợ nhỏ, bỏ khi dev chạy `/vibe`.
- [x] **(2026-12-09)** Khoá đổi Mã ở MÁY CHỦ (Edit) — mới khoá ở giao diện; chờ kết quả rà toàn vẹn danh mục và dev chốt · BE. ⟶ ĐÓNG 2026-12-27 (A-238): `ServiceTypeService.Write.cs:108` gọi `CatalogCodeLock.Check`: đổi Mã bị từ chối ở máy chủ.
- [→] **(2026-12-09)** Công cụ thăm dò form không tính `radio` là ô nên báo nhầm «con trỏ không ở ô lỗi đầu» ở hộp Thêm — đề xuất lõi · LÕI. ⟶ chờ lõi: nhóm 12 ở `_contracts/_plan/de-nghi-loi.md`.
