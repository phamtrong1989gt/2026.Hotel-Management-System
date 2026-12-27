# Backlog — RoomType

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] FE `features/main/room-type` — màn danh sách + hộp Thêm/Sửa + hộp xác nhận M3/M4/M6 + Nhập Excel (bước `/fe-developer` của `/gen-module 10`) · VIBE · FE
- [x] API CÓ PHẠM VI nạp ô chọn loại phòng cho Phòng / Đặt phòng / Bảng giá (dùng `MinRoomTypeDTO`, giữ cả Ngừng sử dụng) — làm ở module dùng (#11 Phòng, MOD-06, MOD-04) · VIBE · BE ⟶ ĐÓNG 2026-12-27 (A-238): ô chọn có phạm vi khách sạn đã có ở module Phòng (`RoomService.Read.cs`: `SearchFloors`, `SearchRoomTypes`).
- [ ] Lối «Ngừng sử dụng các phòng của loại phòng» (hộp M4 gợi ý) làm ở phần 2 cùng #11 · VIBE · BE+FE
- [x] Danh sách tham chiếu logic DC-12 chưa chốt nơi giữ (QP-5): hiện `RoomTypeReferenceCounts` hard-code 8 cột; thêm bảng tham chiếu mới là thêm MỘT từ điển + MỘT dòng · SPEC · BE ⟶ ĐÓNG 2026-12-27 (A-238 mục 3): vẫn khai tại chỗ nhưng nay có test canh `Architecture/CatalogReferenceColumnsTests.cs` — cột mới trỏ về danh mục mà quên khai thì test đỏ.
- [ ] #15 / module Room khi chuyển `Room` (hoặc entity chi-doc nào) sang `IHotelScoped` hoặc sửa `IRoomRepository`: `CountByRoomTypeAsync` (đếm RoomType) phải đọc lại và giữ nguyên hợp đồng «chỉ trong khách sạn của request, Total + Active theo `RoomTypeId`». `NightAuditAvailability` không `HotelId` ⇒ đếm theo `RoomTypeId` đúng CHỈ VÌ loại phòng đã nạp qua đường có phạm vi (`ExistsAsync` / `GetByIdsAsync` / entity đã tải) — đừng gọi `INightAuditAvailabilityRepository.CountByRoomTypeAsync` với Id chưa kiểm phạm vi · VIBE · BE
- [ ] `export.xlsx` (mẫu có tiêu đề + độ rộng) do dev cung cấp ở `App.Api.PMS/Export/RoomType/` — chưa có ⇒ lõi sinh trang tính trần (R47.G WARN); khi có, khai `startRow` / `startColumn` ở model.yaml · SPEC · BE
- [ ] Khi module Đặt phòng / Bảng giá / Đóng ngày sinh: chuyển các repository chi-doc của module này (`ReservationRoom`, `TicketPrice*`, `RoomMoveHistory`, `NightAuditAvailability`) sang module chủ — KHÔNG sinh lại, KHÔNG ghi đè (luật B2) · VIBE · BE
- [ ] FE: hộp Sửa còn khối `g-field__note--warn` viết tay, chưa dùng `titleParams` cho hộp M4. Phần BE (`ListStandard` / `ChangeLogText`) đã xong · VIBE · FE
- Đóng 2026-11-22: mục FE đã sinh; mục LÕI `ExcelImportService.Convert` (enum nền `byte` + ô số) đã sửa ở lõi (`_pending/_done`) — nhánh số của `Resolver` riêng của module còn lại là nợ nhỏ, bỏ khi dev chạy `/vibe`.
- [ ] Cột «Không lưu trú» ở danh sách, Xuất / Nhập Excel chưa có (A-190) · VIBE · BE+FE
- [→] **[LÕI — đề xuất, không tự vá] Hộp xác nhận xoá của lõi (`count-confirm`) chỉ truyền `{n}` vào chữ chặn xoá** — LÕI — LÕI — FE đã bọc `countApi` ở 5 hộp Sửa (RoomType… ⟶ chờ lõi: nhóm 14 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] **[SPEC/FE] (2026-12-26, vòng sửa «tồn phòng»; chủ đề T10) Câu R-02-04-23 «Không đổi được ô Không lưu trú: loại phòng đang có N phòng-đơn đã đặt hoặc đang ở» còn chữ «phòng-đơn» hiện cho người dùng** — câu STAY_ACTIVE mới của ngừng sử dụng đã viết «phòng đã đặt hoặc đang ở» (decisions #23); đổi câu cũ cho đồng bộ cần dev chốt chữ — SPEC · BE.
