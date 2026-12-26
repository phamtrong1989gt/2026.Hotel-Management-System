---
module: RoomBlock
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-23
generator: /spec-prep (pt-dev, gen-module #12)
status: reviewed
---

# PRD — RoomBlock (Khoá phòng) — MOD-02 · F-02-06 (Quản lý khách sạn) + khoá phòng hàng loạt (R-02-05-40, Quản trị viên)

> Đầu vào: `prep-prompt.md` «DEV CHỐT 2026-11-23» (THẮNG prompt module và mục Giao diện cũ) · `_architecture/features/F-02-06-khoa-phong.md` (R-02-06-1…29 — KHÔNG chép lại, trích mã) · `F-02-05` (R-02-05-36 / 40 / 43 / 44: khoá hàng loạt) · decisions **A-91** (phạm vi BỘ SINH của #12, kế thừa A-90) · DDL `sql-table/RoomBlock.sql` + `CommandRequest.sql`.
> MỘT module / MỘT controller `RoomBlock` (route `api/main/RoomBlock`): Index · Export · Create · Extend · Close · BatchCreate. KHÔNG sửa / xoá khoá (R-02-06-6). Điều AI suy thêm gắn `[AI-PROPOSED]`; điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION]`.

## 0. Executive Summary
- **Mục đích:** ghi và đóng khoá phòng của MỘT khách sạn — khoá `OutOfOrder` (hỏng tạm thời, có ngày cuối dự kiến) và `OutOfService` (dài hạn, không có ngày cuối); khoá CHỈ thêm và đóng; gia hạn = đóng khoá cũ rồi ghi khoá mới trong MỘT giao dịch; khoá nhiều phòng một lần (Quản trị viên).
- **Độ phức tạp:** Complex — chống gửi trùng `RequestId` + `CommandRequest` (DC-08), cổng GATE-08 (`IRoomChangeGate.CheckBlockAsync`), EV-21, ba cột tính ra (`EffectiveFrom` · `EffectiveTo` · `IsOverdue`) là HỢP ĐỒNG cho MOD-05 / MOD-06, hàng loạt chuẩn lõi.
- **Rủi ro chính:** (1) ~~GATE-08 chưa có bên đăng ký thật~~ — SỬA 2026-12-26: bản THẬT `ReservationRoomChangeGate` (MOD-06, R-06-03-18) đã đăng ký từ 2026-12-09; bản «cho qua» chỉ còn ở test; (2) ~~KHÔNG làm TX-11 / `ERR-BUSY`~~ — SỬA 2026-12-26 (đề bài «tồn phòng», dev «ok làm theo mặc định»; R-02-06-12 / 13 / 26): phần GIỮ KHOÁ đã làm cho khoá lẻ, gia hạn và khoá hàng loạt (khoá tồn của khách sạn + khoá độc quyền hàng `Room` ĐẦU giao dịch ghi, rồi GATE-08 TRONG giao dịch), chờ quá hạn ⇒ `ERR-BUSY`; CHƯA làm: `ERR-DAY` và khoá hàng cho ĐÓNG khoá (đóng khoá làm TĂNG phòng bán); chốt cuối vẫn là chỉ mục `UX_RoomBlock_RoomId_Type_Open` (A-91 mục 5); (3) EV-21 hiện chỉ ghi log (outbox chờ A-55).

## 1. Mục đích
Hộp «Khoá phòng [Mã] · [Loại phòng] · [Tầng] · [Khu vực]» (dialog-xl) mở từ menu ⋮ của dòng phòng ở màn Room (#11): danh sách khoá của phòng đó (chip Tất cả · Đang hiệu lực · Đã đóng; mới nhất trước) + các hộp Khoá phòng (M2) · Gia hạn (M3) · Xác nhận Mở khoá (M4) · Cảnh báo đơn đặt phòng trùng (M5). Hộp Khoá phòng HÀNG LOẠT (B6) mở từ thanh hàng loạt của màn Room. Controller KHÔNG có menu riêng (đăng ký chức năng ẨN `IsShow = 0`). Phòng thuộc khách sạn của vai trò (A-83); `HotelId` của khoá SAO từ phòng.

## 2. Schema (tóm tắt — DDL ở `sql-table/RoomBlock.sql` · `CommandRequest.sql`)
`RoomBlock(Id, HotelId, RoomId, Type tinyint 0/1, Reason nvarchar(500), StartDate, PlannedEndDate NULL, ActualEndDate NULL, CreatedDate/User, UpdatedDate/User)`; chỉ mục duy nhất LỌC `UX_RoomBlock_RoomId_Type_Open (RoomId, Type) WHERE ActualEndDate IS NULL` (R-02-06-9, chốt cuối); `CK_RoomBlock_PlannedEnd` (Type 0 ⇒ có ngày cuối ≥ ngày bắt đầu; Type 1 ⇒ trống). Model + EF + `IRoomBlockRepository` ĐÃ CÓ từ #11 (chỉ `CountByRoomAsync`): DÙNG NGUYÊN, chỉ THÊM phương thức + khai chỉ mục duy nhất vào cấu hình EF.
`CommandRequest(HotelId, RequestId varchar(64), ResultCode 'OK'|'ERR-STATE', ReasonCode, ResultJson, IsUsed, CreatedDate)` khoá chính `(HotelId, RequestId)` — model + EF + repository TẠO MỚI ở #12 (lõi KHÔNG có cơ chế chống trùng cho lệnh đơn lẻ; chỉ có `BatchActionRequest.IdempotencyKey` cho hàng loạt — đã kiểm `be-core-api.md`, `core-utilities.yaml`).
Ba cột tính ra (không lưu): `EffectiveFrom` · `EffectiveTo` · `IsOverdue` (R-02-06-22 / 23) — hàm THUẦN `RoomBlockRules` (có test), HỢP ĐỒNG cho MOD-05 / MOD-06 (xem `module.yaml → notes.contract`).

## 5. Functions / Endpoints (8 action)
| Action (route) | Quyền | Luật |
|---|---|---|
| SearchPaged · Count · GetSystemDate | Index | R-02-06-28 (50 / tối đa 100; `StartDate` giảm dần rồi `Id` giảm dần), chip đếm; `GetSystemDate` = ngày hệ thống cho ô «Ngày bắt đầu» mặc định [AI-PROPOSED] |
| CreateRoomBlock (`POST CreateRoomBlock`) | Create | K78 · R-02-06-1…5, 9…11, 13, 14, 24, 25, 27 |
| ExtendRoomBlock (`POST ExtendRoomBlock`) | Extend | K79 · R-02-06-9…11, 13, 14, 17…21, 24 |
| CloseRoomBlock (`POST CloseRoomBlock`) | Close | K80 · R-02-06-15, 16, 24 |
| BatchCreate | BatchCreate | R-02-05-36 / 40 / 44 (khoá hàng loạt, Quản trị viên) |
| Export | Export | A-91 mục 4; cột «Người tạo» qua `IExportRowsEnricher` (lessons #11) |

Quyền `Create` / `Extend` / `Close` / `BatchCreate` là quyền RIÊNG (A-91): action `Create` bị bảng R67 ép về `Edit` ⇒ đặt tên action `CreateRoomBlock` (cũng là tên hành động nhật ký K78) + `permission: Create` tường minh, cùng khuôn `Hotel/CreateHotel` (GAP khung, dev chấp nhận). KHÔNG action `Edit` / `Delete` (R-02-06-6).

## 6. Validation / 9. Edge cases
- **Thứ tự kiểm của K78** (không lưu `RequestId` cho các từ chối KHÔNG phải `ERR-STATE`): hình dạng lệnh (Phòng · Loại · Lý do · Ngày bắt đầu · `RequestId` ≤ 64) → tra `RequestId` (đã có ⇒ trả kết quả cũ, KHÔNG ghi lần hai) → phòng cùng khách sạn (`RequireSameHotelAsync`: khác ⇒ 403; không còn ⇒ «Dữ liệu không tồn tại») → ngày hệ thống (`TimeSystem`, không có ⇒ NO_SYSTEM_DATE) → luật ngày R-02-06-2…5 → khoá cùng loại đang hiệu lực ⇒ `ERR-STATE` «Phòng đã có khoá loại này đang hiệu lực» (LƯU) → GATE-08 (`CheckBlockAsync`) → giao dịch ghi (khoá + nhật ký `CreateRoomBlock` + EV-21 «đặt» + `CommandRequest` `OK`). Chỉ mục duy nhất vỡ đồng thời ⇒ cùng `ERR-STATE` (bắt `IsUniqueViolation()`); trước khi báo lỗi tra lại `RequestId` (lần gửi song song đã thắng ⇒ trả kết quả cũ).
- **ERR-DUP:** gửi lại cùng `RequestId` đã `OK` ⇒ trả đúng kết quả lần đầu (`Status = true`, `IsDuplicate = true`, `ResultCode = "ERR-DUP"`), KHÔNG ghi lần hai, KHÔNG phát EV-21 [AI-PROPOSED: coi là thành công để bấm đúp không hiện lỗi; mã `ERR-DUP` nằm trong dữ liệu]. Đã `ERR-STATE` ⇒ trả lại ĐÚNG câu lỗi cũ (`Status = false`). Mọi từ chối khác (ngày, Chặn của cổng, 403, không tìm thấy) KHÔNG lưu — bấm lại vẫn chạy.
- **Ngày (R-02-06-4 / 5 / 18):** ô ngày chỉ NGÀY, ghi 00:00, so sánh THEO NGÀY với ngày hệ thống của khách sạn (không dùng đồng hồ máy). `OutOfService` gửi `PlannedEndDate` ⇒ PLANNED_END_NOT_ALLOWED [AI-PROPOSED câu chữ].
- **GATE-08 (R-02-06-13 / 14):** `Chặn` ⇒ KHÔNG ghi, trả thông điệp bên đăng ký nguyên văn; cổng ném lỗi / trả `null` ⇒ Chặn «Không kiểm tra được phòng này; hãy thử lại»; `Cảnh báo` ⇒ VẪN ghi, trả danh sách (mã đặt phòng + khoảng ngày) cho hộp M5. ~~Bản mặc định `AllowAllRoomChangeGate` cho qua (lệch chữ R-02-06-14 có chủ đích).~~ SỬA 2026-12-26 (đề bài «tồn phòng»; R-02-06-13, R-06-03-18 mục d): (a) cổng chạy TRONG giao dịch ghi, SAU khi lấy khoá tồn của khách sạn + khoá độc quyền hàng `Room` (`IRoomStockLock`) và đúng MỘT lần mỗi lệnh — Chặn ⇒ thoát KHÔNG ghi (không `RoomBlock`, không EV-21, không lưu theo `RequestId`); K79 Gia hạn: khoá → đọc lại khoá cũ → cổng; (b) khoá làm loại phòng thiếu chỗ cho đơn đã đặt vẫn chỉ là CẢNH BÁO (phòng hỏng thật vẫn phải khoá được): thêm một dòng chỉ có `Message` «Sau khi khoá, loại phòng [tên loại] thiếu [n] phòng từ ngày [dd/MM/yyyy] cho các đơn đã đặt» vào `Warnings`, đặt SAU các dòng đơn (giao diện đã tự hiện dòng không gắn đơn); (c) khoá hàng loạt: bước cả tập một lần rồi trong giao dịch của TỪNG phòng: khoá → chạy LẠI cổng cho phòng đó (Chặn ⇒ dòng lỗi `GATE_BLOCKED` / `GATE_UNAVAILABLE`) → ghi; Cảnh báo (kể cả ghi chú thiếu tồn) ⇒ chỉ log; (d) `IRoomStockLock.LockAsync` trả ngày hệ thống đọc dưới khoá chia sẻ: khác ngày đã đọc trước giao dịch (Đóng ngày xong trong lúc chờ khoá) ⇒ xử như chờ khoá quá hạn — `ERR-BUSY`, không ghi, không lưu `RequestId`, khoá cũ của K79 còn mở; dòng lô ⇒ dòng Lỗi `ERR-BUSY`; bấm lại chạy với ngày mới.
- **Gia hạn (R-02-06-17…21):** chỉ khoá `OutOfOrder` chưa đóng; lý do kế thừa sửa được (bắt buộc ≤ 500); ngày mới > ngày cuối hiện tại và ≥ ngày hệ thống (NEW_END_INVALID); ĐÓNG khoá cũ TRƯỚC (một lần lưu riêng) rồi mới ghi khoá mới (một lần lưu khác) vì chỉ mục duy nhất; khoá mới `StartDate` = ngày hệ thống (khoá cũ chưa bắt đầu ⇒ giữ `StartDate` của khoá cũ); `CreatedUser` / `CreatedDate` của người gia hạn; đúng MỘT EV-21 «gia hạn».
- **Đóng (R-02-06-15 / 16):** `ActualEndDate` = ngày lớn hơn trong hai ngày (ngày hệ thống, ngày của `StartDate`) — khoá chưa bắt đầu đóng thì bằng ngày `StartDate` (hiệu lực rỗng); đã đóng ⇒ `ERR-STATE` «Khoá này đã được đóng» (không lưu — lệnh Đóng không mang `RequestId`); chỉ điền `ActualEndDate` · `UpdatedDate` · `UpdatedUser`.
- **Hàng loạt (R-02-05-36 / 40 / 44):** `BatchActionRequest` + MỘT bộ giá trị (Loại · Lý do · Ngày bắt đầu · Ngày cuối dự kiến) — kiểm giá trị TRƯỚC khi chạm phòng nào (sai ⇒ lỗi cả lô); tối đa 100 phòng / lô (= cỡ trang); GATE-08 chạy MỘT lần cho cả tập; phòng Chặn / đã có khoá cùng loại ⇒ dòng lỗi (`GATE_BLOCKED` · `GATE_UNAVAILABLE` · `ERR-STATE`) còn phòng khác vẫn ghi; MỖI phòng một giao dịch (khoá + nhật ký `CreateRoomBlock` + EV-21 «đặt»); phòng lỗi không hoàn lại phòng khác; khoá idempotency ghép HASH của bộ giá trị (lessons #12). Cảnh báo (Warning) KHÔNG chặn và KHÔNG có chỗ trong `BatchActionResult` ⇒ chỉ ghi log máy chủ [AI-PROPOSED].
- **Không làm ở #12 (đã SỬA 2026-12-26 — phần giữ khoá + `ERR-BUSY` của khoá lẻ / gia hạn / khoá hàng loạt đã làm: R-02-06-12 / 13 / 26, `ERR-BUSY` «Hệ thống đang đóng ngày, thử lại sau ít phút.» KHÔNG lưu theo `RequestId` nên gửi lại cùng `RequestId` vẫn chạy; dòng lô ⇒ dòng Lỗi `ERR-BUSY`; còn lại `ERR-DAY` và khoá cho Đóng khoá):** `ERR-DAY`; khung lô DC-13 (`BatchOperation` …, R-02-05-31…37, 41); Nhập Excel; sửa / xoá khoá; chọn dòng / hàng loạt trong hộp M1 (R-02-05-43: mở khoá từng khoá).

## 7. Permission matrix
`RoomBlock/Index · Export · Create (K78) · Extend (K79) · Close (K80) · BatchCreate` — mỗi action ĐÚNG MỘT quyền (R67 / R73). Chức năng ẨN (`IsShow = 0`, RouterLink rỗng) dưới nhóm «Cấu hình khách sạn»; script `scripts/sql/2026-11-23_sso-074_room-block.sql` (dev tự chạy; KHÔNG cấp quyền cho vai trò nào). Vai trò: `Index` · `Export` · `Create` · `Extend` · `Close` cho Quản lý khách sạn; `BatchCreate` cho Quản trị viên (luồng phẳng D12 — cấp ở màn Vai trò).

## 10. Notes
Nhật ký `adm.Log` (hành động K78 / K79 / K80) cùng giao dịch (A-67; R-02-06-27); chữ nhật ký dùng `ChangeLogText`. Cỡ trang / cột sắp dùng `ListStandard`; lọc dựng bằng `SearchBuilder`; chip bằng `StatusCountBuilder`. Dịch vụ KHÔNG `UpdateWhereAsync` / `ExecuteUpdate`, KHÔNG `IPmsDbContext` (đóng khoá = nạp bản ghi có phạm vi rồi sửa). EV-21 qua `IEventPublisher` SẴN CÓ (H3; hiện ghi log).

## 11. CategoryData
Hai enum qua `[CategoryEnum]`: `ERoomBlockType` → `RoomBlockTypes`; `ERoomBlockState` (Open / Closed — chỉ để lọc / chip) → `RoomBlockStates`. KHÔNG sqlCache (entity theo khách sạn).

## 12. Screen inventory
| Màn | Loại | uses |
|---|---|---|
| RoomBlockList (M1) | list trong hộp `dialog-xl` (B17) + hàng chip · Xuất Excel | SearchPaged · Count · Export |
| RoomBlockForm (M2) | form-dialog·create `dialog-md` | GetSystemDate · CreateRoomBlock |
| RoomBlockExtendForm (M3) | form-dialog·create `dialog-md` | ExtendRoomBlock |
| RoomBlockBatchForm (B6) | form-dialog·create `dialog-md` + bảng kết quả lõi | GetSystemDate · BatchCreate |
| RoomBlockCloseConfirm (M4) | confirm `dialog-md` (extraScreens) | CloseRoomBlock |
| RoomBlockWarningNotice (M5) | confirm thông báo `dialog-md` (extraScreens) | — (dữ liệu từ kết quả CreateRoomBlock / ExtendRoomBlock) |

Mọi màn ĐƠN GIẢN ⇒ KHÔNG nợ UI/UX, KHÔNG `ui-debt.md`, KHÔNG CSS riêng. FE: thêm «Khoá phòng» vào thanh hàng loạt + menu ⋮ của màn Room (sửa THÊM `features/main/room`, lượt FE riêng).

## 📋 Dev verify checklist
- [ ] Chạy `scripts/sql/2026-11-23_sso-074_room-block.sql` (DryRun trước), cấp quyền cho vai trò; tạo bảng `CommandRequest` ở CSDL PMS (`_architecture/sql-table/CommandRequest.sql`) + chỉ mục `UX_RoomBlock_RoomId_Type_Open` nếu chưa có; chạy lại `gen-baseline.ps1`.
- [ ] Khoá phòng thử: cùng loại lần hai ⇒ «Phòng đã có khoá loại này đang hiệu lực»; bấm đúp Lưu không ghi hai khoá.
- [ ] Gia hạn `OutOfOrder`, đóng khoá chưa bắt đầu (`ActualEndDate` = ngày bắt đầu); khoá hàng loạt từ màn Room.
