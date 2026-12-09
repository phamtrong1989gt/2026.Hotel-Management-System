---
module: ShiftDefinition
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-23
generator: /spec-prep (pt-dev, gen-module #25)
status: reviewed
---

# PRD — ShiftDefinition (Danh mục ca) — MOD-10 · F-10-09 (Quản lý khách sạn)

> Đầu vào: `prep-prompt.md` «DEV CHỐT 2026-11-23» (THẮNG prompt module và mục Giao diện cũ) · `_architecture/features/F-10-09-danh-muc-ca.md` (R-10-09-1…23 — KHÔNG chép lại, trích mã) · decisions **A-94** · mẫu chống gửi trùng `RoomBlock` (#12) · DDL `sql-table/ShiftDefinition.sql` + `Shift.sql` + `CommandRequest.sql`.
> MỘT module / MỘT controller `ShiftDefinition` (route `api/main/ShiftDefinition`): Index · Create · Edit · Deactivate · Reactivate · Export · Import. KHÔNG xoá (R-10-09-3), KHÔNG chọn dòng / hàng loạt. Điều AI suy thêm gắn `[AI-PROPOSED]`; điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION]`.

## 0. Executive Summary
- **Mục đích:** danh mục ca (Sáng · Chiều · Đêm …) của MỘT khách sạn: tên + khoảng giờ + thứ tự, để Mở ca (F-10-01) chọn nhãn và gợi ý theo giờ. KHÔNG phải lịch phân ca (OQ-M10-044, R-10-09-3 / 23).
- **Độ phức tạp:** Medium — danh mục nhỏ nhưng có ba cơ chế an toàn đồng thời: chống gửi trùng `RequestId` + `CommandRequest` (R-10-09-15, lớp DÙNG CHUNG MỚI `CommandRequestGuard`), khoá lạc quan `ExpectedUpdatedDate` (R-10-09-16) và xác nhận `ConfirmUsed` khi sửa nhãn ca đã được chọn (R-10-09-13); hai cột TÍNH RA (`IsOvernight`, `UsedCount`).
- **Rủi ro chính:** (1) `CommandRequestGuard` là lớp dùng chung đầu tiên trích từ cách làm đã review của `RoomBlock` — #12 chưa chuyển sang (việc `/vibe` sau); (2) `UsedCount` đọc bảng `Shift` (module #26 sở hữu, ở đây CHỈ ĐỌC, model tối thiểu); (3) `ExpectedUpdatedDate` là mốc thời gian `datetime2` — FE phải gửi lại NGUYÊN chuỗi nhận từ máy chủ, không đi qua `Date` của JavaScript.

## 1. Mục đích
Màn RIÊNG «Danh mục ca» (route FE `shift-definition`) trong menu nhóm «Ca làm việc»: lưới ca của khách sạn đang làm việc (chip Tất cả · Đang dùng · Ngừng dùng) + hộp Thêm / Sửa (4 ô) + hộp xác nhận đổi nhãn ca đã dùng + Xuất / Nhập Excel. `HotelId` suy từ vai trò (A-83), KHÔNG do client gửi.

## 2. Schema (tóm tắt — DDL ở `sql-table/ShiftDefinition.sql` · `Shift.sql` · `CommandRequest.sql`)
`ShiftDefinition(Id, HotelId, Name nvarchar(100), StartTime time(0), EndTime time(0), IsActive bit DEFAULT 1, [Order] int, CreatedDate, CreatedUser, UpdatedDate NOT NULL, UpdatedUser NULL)`; duy nhất `UX_ShiftDefinition_HotelId_Name (HotelId, Name)` — chỉ mục thường, KHÔNG lọc, so sánh không phân biệt hoa thường nhờ collation (A-60); `CK_ShiftDefinition_Name / _Time / _Order`; `IX_ShiftDefinition_HotelId_IsActive_Order`. `UpdatedDate` NOT NULL = `CreatedDate` khi tạo (lệch AUD4 đã được dev duyệt — KHÔNG sửa DDL).
`Shift` (chi-doc): model + EF + repository TỐI THIỂU ở module này (Id · HotelId · ShiftDefinitionId, `IHotelScoped`) CHỈ để đếm `UsedCount` theo `ShiftDefinitionId` (`IX_Shift_HotelId_ShiftDefinitionId`); KHÔNG controller / dịch vụ / DTO; module #26 sẽ bổ sung đủ cột và sở hữu. `CommandRequest` (đã có từ #12): dùng nguyên.
Hai cột TÍNH RA khi đọc (KHÔNG lưu): `IsOvernight` = `EndTime` < `StartTime` (R-10-09-7); `UsedCount` = số dòng `Shift` cùng khách sạn có `ShiftDefinitionId` = ca, kể cả ca đã đóng (R-10-09-12).

## 5. Functions / Endpoints (11 action)
| Action (route) | Quyền | Luật |
|---|---|---|
| SearchPaged · Count · GetById · GetNextOrder | Index | R-10-09-21 (50 / tối đa 100; `Order`, `StartTime`, `Id` tăng dần), chip đếm; `GetById` nạp lại bản ghi MỚI NHẤT trước khi mở hộp Sửa (R-10-09-16); `GetNextOrder` = Thứ tự điền sẵn max + 1 (R-10-09-9) [AI-PROPOSED: hàm riêng như RoomType #10] |
| CreateShiftDefinition (`POST CreateShiftDefinition`) | Create | R-10-09-4…10, 15, 17…19 |
| Edit (`PUT Edit`) | Edit | R-10-09-4…9, 13…19 |
| DeactivateShiftDefinition (`POST`) · ReactivateShiftDefinition (`POST`) | Deactivate · Reactivate | R-10-09-10, 15, 16, 19 |
| Export | Export | R-10-09-21 + prep-prompt mục 5 (cột Tên · Giờ bắt đầu · Giờ kết thúc · Qua nửa đêm · Thứ tự · Trạng thái · Số ca đã chọn · Ngày tạo) |
| ImportTemplate · Import | Edit (thuộc tính — R67) + Create (kiểm THÊM trong thân; A-140: Nhập = Thêm ca, thiếu ⇒ 403) | prep-prompt mục 5: mỗi dòng đi qua CÙNG kiểm đầu vào của Thêm |

Quyền `Create` / `Deactivate` / `Reactivate` là quyền RIÊNG theo prep-prompt: tên chuẩn `Create` / `Deactivate` bị bảng R67 ép về `Edit` ⇒ đặt tên action `CreateShiftDefinition` / `DeactivateShiftDefinition` / `ReactivateShiftDefinition` + `permission:` tường minh (cùng khuôn `CreateRoomBlock` #12). `Import` / `ImportTemplate` bị bảng R67 buộc về `Edit` (DEVIATION D2). KHÔNG action Delete / BatchDelete / Batch* (R-10-09-3).

## 6. Validation / 9. Edge cases
- **Thứ tự kiểm của lệnh ghi** (không lưu `RequestId` cho mọi từ chối KHÔNG phải `ERR-STATE`): hình dạng `RequestId` (không trống, ≤ 64) → tra `RequestId` (đã `OK` ⇒ `ERR-DUP` trả kết quả cũ, KHÔNG ghi lần hai; đã `ERR-STATE` ⇒ đúng câu cũ) → [Sửa · Ngừng dùng · Dùng lại] nạp ca (khách sạn khác ⇒ 403, không còn ⇒ «Dữ liệu không tồn tại») → [Sửa · Ngừng dùng · Dùng lại] `ExpectedUpdatedDate` ≠ `UpdatedDate` ⇒ `ERR-STATE` (LƯU) → [Ngừng dùng ca đã ngừng · Dùng lại ca đang dùng] `ERR-STATE` (LƯU) → [Thêm · Sửa] luật đầu vào R-10-09-4 / 6 / 7 / 9 (KHÔNG lưu) → [Thêm · Sửa] trùng `Name` NAME_DUPLICATE (KHÔNG lưu) → [Sửa] `ConfirmUsed` USED_CONFIRM_REQUIRED (KHÔNG lưu) → giao dịch ghi (dòng + nhật ký + `CommandRequest` `OK`). Chỉ mục duy nhất vỡ đồng thời ⇒ NAME_DUPLICATE (hoặc phát lại kết quả nếu lần gửi song song cùng `RequestId` đã thắng).
- **ERR-DUP:** gửi lại cùng `RequestId` đã `OK` ⇒ `Status = true`, `IsDuplicate = true`, `ResultCode = "ERR-DUP"`, trả kết quả lần đầu, KHÔNG ghi lần hai [AI-PROPOSED: coi là thành công — bấm đúp không hiện lỗi]. `ResultJson` CHỈ Id + trường nghiệp vụ (không tên người dùng / ảnh đại diện — dựng lại khi phát lại).
- **Sửa không đổi gì:** trả bản ghi hiện có, KHÔNG ghi, KHÔNG nhật ký, KHÔNG đổi `UpdatedDate`; vẫn lưu `CommandRequest` `OK`? ⇒ KHÔNG [AI-PROPOSED: không ghi gì].
- **Giờ (R-10-09-6 / 7):** chuỗi `HH:mm` 00:00…23:59, giây luôn 0; lệnh nhận chuỗi để máy chủ tự kiểm định dạng (TIME_INVALID) thay vì lỗi giải mã JSON. `EndTime` = `StartTime` ⇒ TIME_EQUAL.
- **Order (R-10-09-9):** Thêm không gửi `Order` ⇒ máy chủ đặt max + 1 (trần 9999) [AI-PROPOSED: chỉ phục vụ Nhập Excel bỏ trống cột]; Sửa bắt buộc `Order` (`int?` + `[Required]`, lessons #13).
- **ConfirmUsed (R-10-09-13):** thiếu khi đổi `Name` / `StartTime` / `EndTime` của ca có `UsedCount` > 0 ⇒ USED_CONFIRM_REQUIRED, KHÔNG lưu theo `RequestId`; chỉ đổi `Order` ⇒ không cần. `UsedCount` đọc lại TRONG giao dịch ghi (đổi giữa lúc mở và lúc lưu vẫn bị bắt).
- **Nhập Excel:** cột Tên · Giờ bắt đầu · Giờ kết thúc · Thứ tự (bỏ trống ⇒ max + 1); mỗi dòng gọi `CreateShiftDefinition` với `RequestId` sinh mới ⇒ cùng kiểm đầu vào, cùng nhật ký, cùng phạm vi khách sạn; `dryRun` kiểm trùng Tên trên repository có phạm vi (kể cả ca Ngừng dùng) và giữa các dòng trong tệp (R85).
- **Ghi đồng thời (A-145):** lệnh Thêm / Sửa / Ngừng dùng / Dùng lại bị SQL Server chọn làm nạn nhân deadlock (1205) ⇒ «Dữ liệu vừa được người khác đổi cùng lúc — chưa ghi gì. Hãy tải lại rồi thử lại.» (`ResponseMessages.ConcurrentWrite`, nhận qua `SqlConcurrencyErrors.IsDeadlock` của lõi), giao dịch đã huỷ cả dòng + nhật ký + `CommandRequest`, KHÔNG lưu theo `RequestId` (gửi lại cùng mã vẫn chạy). Mốc `UpdatedDate` so / sinh bằng helper chung `CatalogEditStamp.Matches` / `Next` (mốc mới luôn lớn hơn mốc cũ, kể cả khi mốc đang lưu ở tương lai).
- **Đổi khách sạn khi màn / hộp đang mở (A-140 C7 / A-145):** CHỈ khi đơn vị của vai trò thật sự đổi — lưới bỏ dòng + ý định Ngừng / Dùng lại + số đếm chip rồi tải khách sạn mới; hộp Nhập Excel mở trước đó KHÔNG gửi (kể cả kiểm thử), báo «Khách sạn đang làm việc đã đổi…»; hộp Thêm / Sửa không gửi (kiểm lại sau mỗi bước chờ, kể cả hộp M3), không điền Thứ tự / nạp lại ca của khách sạn cũ.
- **Không làm:** xoá (R-10-09-3); chọn dòng / hàng loạt (mỗi lệnh ghi cần `ExpectedUpdatedDate` riêng); `ERR-BUSY` / `ERR-DAY` / khoá `TimeSystem` / khoá `Shift` (R-10-09-20); lịch phân ca (R-10-09-23).

## 7. Permission matrix
`ShiftDefinition/Index · Create · Edit · Deactivate · Reactivate · Export` — mỗi action ĐÚNG MỘT quyền (R67 / R73); `Import` / `ImportTemplate` mang `Edit` ở thuộc tính (bảng R67) và kiểm THÊM `Create` trong thân action (A-140: Nhập = Thêm ca — thiếu một trong hai ⇒ 403; FE chỉ hiện nút khi đủ HAI quyền). Menu «Ca làm việc» (MOD-10) có route `shift-definition`; script `scripts/sql/2026-11-23_sso-077_shift-definition.sql` (dev tự chạy; KHÔNG cấp quyền cho vai trò nào). Vai trò: Quản lý khách sạn + Quản trị viên (luồng phẳng D12 — cấp ở màn Vai trò).

## 10. Notes
Nhật ký `adm.Log` (A-67; R-10-09-19) cùng giao dịch: Thêm MỘT dòng thao tác («Thêm ca 'Tên': 06:00 → 14:00, thứ tự n, Đang dùng»); Sửa MỘT dòng mỗi trường đổi (`Tên` · `Giờ bắt đầu` · `Giờ kết thúc` · `Thứ tự`: cũ → mới); Ngừng dùng / Dùng lại MỘT dòng `Trạng thái: Đang dùng → Ngừng dùng`. Chữ nhật ký dùng `ChangeLogText`; cỡ trang / cột sắp dùng `ListStandard`; lọc dựng bằng `SearchBuilder`; chip bằng `StatusCountBuilder.BuildBool` (nhãn FE «Đang dùng / Ngừng dùng»). Dịch vụ KHÔNG `UpdateWhereAsync` / `ExecuteUpdate` / `IPmsDbContext` (nạp bản ghi có phạm vi, sửa, lưu). Giờ nghiệp vụ lấy bằng `AppClock.Now` (UTC+7), KHÔNG đồng hồ máy của client.

## 11. CategoryData
KHÔNG enum, KHÔNG sqlCache (entity theo khách sạn — A-84 mục 4). Chip trạng thái dùng `EFlagStatus` của lõi.

## 12. Screen inventory
| Màn | Loại | uses |
|---|---|---|
| ShiftDefinitionList (S1) | list + hàng chip + Xuất / Nhập Excel (hộp lõi S3) | SearchPaged · Count · Export · ImportTemplate · Import · DeactivateShiftDefinition · ReactivateShiftDefinition |
| ShiftDefinitionForm (S2) | form-dialog·dual `dialog-md` (4 ô) | GetById · GetNextOrder · CreateShiftDefinition · Edit |
| ShiftDefinitionUsedConfirm (M3, extraScreens) | confirm `dialog-md` (STUB) | GetById · Edit |

Mọi màn ĐƠN GIẢN ⇒ KHÔNG nợ UI/UX, KHÔNG `ui-debt.md`, KHÔNG CSS riêng. Cột lưới: STT · Tên · Giờ bắt đầu · Giờ kết thúc · Qua nửa đêm · Thứ tự · Trạng thái · Số ca làm việc đã chọn (+ Ngày tạo / Ngày sửa mặc định ẩn). Hàng tìm ở tiêu đề cột: Tên, Trạng thái (UI-10-09-8).

## 📋 Dev verify checklist
- [ ] Chạy `scripts/sql/2026-11-23_sso-077_shift-definition.sql` (DryRun trước) trên CSDL SSO, cấp quyền cho vai trò; tạo bảng `ShiftDefinition` + `Shift` (nếu chưa) ở CSDL PMS từ `_architecture/sql-table/`; chạy lại `gen-baseline.ps1`.
- [ ] Thêm ca «Đêm» 22:00–06:00 ⇒ cột Qua nửa đêm = Có; thêm trùng tên khác hoa thường ⇒ «Đã có ca tên … ở khách sạn này.».
- [ ] Mở hộp Sửa ở hai tab, lưu tab 1 rồi tab 2 ⇒ «Ca đã được người khác đổi, vui lòng tải lại rồi làm lại.»; sửa tên ca đã được chọn ⇒ hộp xác nhận; bấm đúp Lưu không ghi hai dòng.
