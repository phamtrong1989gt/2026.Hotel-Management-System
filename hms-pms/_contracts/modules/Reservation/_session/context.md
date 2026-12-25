---
module: Reservation
project: PMS          # App.Modules.PMS
feModule: main        # features/main/reservation
scope:
  - _contracts/modules/Reservation/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Reservation*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/IBookingReferenceSequence.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/IFolioCancelFeePoster.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/FolioCancelFeeRequest.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/FolioService.CancelFee.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Command/ChangeRoomCommand.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Command/CheckOutCommand.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Command/ConfirmHoldCommand.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Command/ChargeCancelFeeCommand.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Command/EditRoomPrices*.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Reservation/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/Reservation/**
  - src/Apps/PMS/FE/src/app/features/main/reservation/**
  - src/Apps/PMS/FE/scripts/tests/reservation-*.test.mjs
  - src/Apps/PMS/FE/scripts/tests/_rsv-create-harness.mjs
  - src/Apps/PMS/scripts/sql/*reservation*
  - src/Apps/PMS/scripts/sql/2026-12-01_lo-dat-phong-them-cot-batch-operation.sql
---

# Context — Reservation

## Ý nghĩa module

Đơn đặt phòng của MỘT khách sạn (MOD-06, module #28, ĐỢT 1 — A-104): Lễ tân xem / tìm đơn và phòng-đơn, tạo đơn theo loại phòng (K01, không thanh toán); đặt cọc lúc tạo đơn qua Folio từ 2026-12-03 (decisions #85), xếp phòng (K04), Check-in (K05) và quản lý khách trong phòng (F-06-09). Nghiệp vụ đặc thù: năm giao dịch có khoá hàng (TX-01/02/03/10), chống trùng `RequestId`, INV-15 (không trùng lịch phòng), tra giá VW-08, cấp `BookingReference` toàn hệ thống. Đợt 2 (A-113), đợt 3 hoàn tác (A-127) và đợt 4 khung lô (A-137 — hàng loạt, xếp tự động, nhập khách; lượt spec,be) đã làm.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (21 endpoint) · screens (9 màn) · flow · ui-debt (2026-11-29) | — |
| BE | `ReservationService` (.Read · .Lookup · .Export · .Create · .Assign · .CheckIn · .Guests · .Helpers) · `ReservationRules` · `ReservationAvailability` (VW-02) · `ReservationRepository` (.Search · .Locks · .Sequence) · lệnh / DTO / sự kiện EV-01, 02, 03, 19 · controller (21 action) | — |
| FE | CHƯA (lượt 2) | — |
| Test | BE `Tests/App.Tests.PMS/Modules/Reservation` (xem history) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-06 Đặt phòng»: `IReservationRowLock`, `IBookingReferenceSequence` (cùng thể hiện `ReservationRepository`), `IReservationAvailability`, `IReservationService`.
- `BE/Modules/App.Modules.PMS/Domain/Reservation.cs` — thêm `IHotelScoped`; `Persistence/ReservationRepository.cs` — chuyển sang `HotelScopedRepository` (constructor thêm `IHotelContext`); `IReservationRepository.cs` — thêm `SearchFilteredAsync`, `CountOverdueHoldAsync`.
- Test module khác: 5 bộ dựng (BookingStatus, Customer, Partner, PartnerGroup, PaymentMethod) thêm `hotel` vào `new ReservationRepository(...)`; Partner / PartnerGroup gieo `Reservation` bằng SQL thô; `HotelScopeArchitectureTests` gỡ `typeof(Reservation)` khỏi `OutstandingReadOnlyModels`; `AppLogObjectIdRulesTests` thêm `Allow` cho `ReservationService.Helpers.cs`.
- `scripts/sql/2026-11-29_sso-095_reservation.sql` + dòng ở `scripts/sql/README.md`.

## ĐỢT 2 (A-113, 2026-12-01, lượt `spec,be`)

- Spec: api.yaml +16 endpoint (37), screens.yaml +9 màn (18), decisions #25–35. BE: partial `.Edit` · `.Rooms` · `.Sensitive` · `.Move` · `.CheckOut` · `.Cancel` · `.EditHelpers`, `ReservationEditRules`, 11 lệnh, 4 DTO (+ `UpdatedDate` / `ActualCheckOutTime` / `Warnings` ở DTO cũ), 4 sự kiện (EV-04 / 08 / 09 / 20).
- Điểm nối Folio (điểm nối chung): `IFolioCancelFeePoster` + `FolioCancelFeeRequest` + `FolioService.CancelFee.cs` (partial mới, không sửa tệp Folio cũ); `PmsModule.cs` thêm MỘT dòng `AddRoleService<IFolioCancelFeePoster, FolioService>`; `scripts/sql/README.md` thêm dòng sso-101.
- Constructor `ReservationService` thêm 4 phụ thuộc (IRoomMoveHistoryRepository, IFolioBalanceView, IFolioCheckoutGate, IFolioCancelFeePoster) ⇒ `ReservationRig` dùng Folio THẬT trên cùng SQLite.

## ĐỢT 3 (A-127, 2026-12-01, lượt `spec,be,fe`)

- Spec: api.yaml +4 endpoint (41: GetUndoPrecheck · UndoCheckIn · UndoCheckOut · UndoCancel), screens.yaml +1 màn (19, ReservationUndoDialog), flow K10–K12, decisions #37–44. BE: partial `.Undo`, `ReservationUndoRules`, lệnh `UndoReservationRoomCommand`, DTO `ReservationUndoPrecheckDTO`, sự kiện EV-25 / EV-27 / EV-28; `RunWriteAsync` bắt `EventRejectedException` (decisions #43). FE: `undo/` (một hộp ba loại), `reservation.undo.{model,util}.ts`, nút «Hoàn tác» ở hộp đơn theo quyền + ngày hệ thống (GetFormContext).
- Điểm nối dùng chung (chỉ THÊM, giữ khoá): `FolioRoomFacts.cs` +2 trường tuỳ chọn (`HasRoomHour`, `CancelFeeTotal`), `FolioBalanceView.cs` điền hai trường (decisions #38); `scripts/sql/README.md` dòng sso-111. KHÔNG sửa tệp Housekeeping (bên nhận EV-27 do #30).

## ĐỢT 4 (A-137, 2026-12-01, lượt `spec,be`; FE lượt sau)

- Spec: api.yaml +11 endpoint (52), screens.yaml +4 màn (23: hộp lô, tab nhật ký lô, gợi ý xếp phòng, nhập khách), flow.md khung lô, decisions #47–57. BE: dịch vụ RIÊNG `ReservationBatchService` (.Preview · .Run · .Rows · .Log · .Suggest · .Import) gọi `IReservationService` cho từng dòng; `ReservationBatchRules`, `ReservationBatchParams`, `ReservationBatchPermissions`, 11 lệnh, 10 DTO / enum, EV-26 `ReservationBatchFinishedEvent`; nhận lô `IReservationBatchClaim` (ReservationRepository.BatchClaim); tệp tạm `IReservationGuestImportFileStore` + `ReservationGuestImportFileSweeper` + `ReservationGuestImportReader` (CSV UTF-8 tự đọc, xlsx qua lõi).
- Điểm nối dùng chung (chỉ THÊM, giữ khoá dev28d): `Domain/BatchOperation.cs` (+ReservationId, ParamsJson), `Domain/BatchOperationItem.cs` (+FeeAmount, CustomerId), hai cấu hình EF BatchOperation* (+cột, +chỉ mục), `PmsModule.cs` (+5 dòng khối MOD-06), `AppLogObjectIdRulesTests` (+1 Allow), `ReservationControllerPermissionTests` (+11 dòng). Lô #20 / #30 không đổi hành vi (mọi truy vấn lọc tiền tố `M06-BATCH_` + ReservationId).
- FE (lượt 2, 2026-12-01): `reservation.batch.{model,util}.ts`, `batch/` (hộp lô + khung chung ReservationBatchBase + bảng kết quả + khối nhật ký lô), `auto-assign/`, `import-guests/`; hộp đơn thêm ô chọn (≤ CF-10), nút lô theo quyền, khối nhật ký; quyền +7 ở RESERVATION_ROLE_ACTIONS; test `scripts/tests/reservation-batch.test.mjs` (16) + sửa reservation-wiring (sso-117).
- SQL (CHƯA chạy — điều phối chạy): `scripts/sql/2026-12-01_lo-dat-phong-them-cot-batch-operation.sql` (OPER, chỉ THÊM, @DryRun = 1) · `scripts/sql/2026-12-01_sso-117_reservation-dot-4.sql` (SSO, 7 hành động, KHÔNG cấp quyền).

## Việc còn mở

- 2026-12-25: tab «Giao dịch» của chi tiết đơn đọc thuế suất / tỷ lệ phí phục vụ từ dòng sổ VW-05 của Folio (`FolioLedgerRow.TaxRate / ServiceRate`); luật hàng tổng (không cộng lẫn dịch vụ với thanh toán) nằm ở hàm thuần `txSummary` (#170).
- 2026-12-25: Đổi phòng khác loại đã kiểm Tồn loại đích (#169); luật «loại mà Tồn đếm phòng-đơn» nằm ở MỘT hàm `ReservationStockTimeline.StockTypeOf` — chỗ nào cần biết phòng-đơn thuộc loại nào của Tồn thì gọi hàm này, không tự tính.
- Lượt FE (lượt 2); GATE-11 / EV-24 / EV-30 / GATE-08 / VW-03 đếm nhóm / VW-04 / VW-21; cảnh báo đơn trùng đối tác / điện thoại; mã nhạy cảm giá nhập tay; bảng đếm `BookingReference` — xem `backlog.md`, `decisions.md` (#12, #13, #14, #20).

## HỘP CHI TIẾT ĐƠN thiết kế lại (2026-12-03, dev chốt UI-06-01-10…15; vibe `spec,be,test`; FE lượt sau)

- Spec: `ui-design-detail.md` (+ `.mock.html` dev duyệt) · F-06-01 R-06-01-11 / -16 + UI-06-01-10…15 · F-06-04 R-06-04-16 / -17 (ĐỔI: sửa giá theo đêm) / -18 / -20 · F-06-02 R-06-02-13 (IsManual) · api.yaml +6 endpoint (63) · screens.yaml ReservationDialog theo tab (C46 lưới ma trận) · decisions #86–#91.
- BE: B1 `ReservationService.PriceGrid.cs` (GetPriceGrid) · B2 `ReservationService.Prices.cs` (PreviewRoomPrices / EditRoomPrices, quyền EditRoomPrice) + `ReservationPriceGridRules` · B3 / B4 / B5 dịch vụ RIÊNG `ReservationDetailService` (+ `.History.cs`, `ReservationHistoryRules`, `IReservationLogRepository`) · B6 `ReservationService.Read.cs` (FolioBalance). Cột `ReservationRoomPrice.IsManual` (domain + EF + sql-table + script); Create / AddRoom / EditRoom / CheckIn ghi IsManual; `RepriceAsync` bỏ qua đêm IsManual.
- Điểm nối dùng chung (chỉ THÊM): Folio VW-06 `GetChargedNightsAsync`, VW-05 `ListPaymentsAsync` / `GetMoneyTotalsAsync` (+ 5 kiểu Folio*), `PmsModule.cs` +2 dòng, `ReservationControllerPermissionTests` +6 dòng, `ReservationRig.Request(spy:)`, `UnavailableRoomFactsView` +1 hàm, `scripts/sql/README.md` +2 dòng.
- SQL (CHƯA chạy — điều phối chạy): `scripts/sql/2026-12-03_reservation-room-price-is-manual.sql` (OPER, TRƯỚC bản API mới) · `scripts/sql/2026-12-03_sso-121_reservation-edit-room-price.sql` (SSO, không cấp quyền). · `scripts/sql/2026-12-04_sso-122_reservation-set-manual-price.sql` (SSO, quyền SetManualPrice — không cấp; TRƯỚC khi cấp, KHÔNG ai nhập được giá tay — decisions #96).

## TRANG DANH SÁCH đơn (2026-12-03, dev chốt brief 8 mục — decisions #94; vibe `spec,be,fe,test`)

- Spec: F-06-01 R-06-01-9 (thêm cột) · UI-06-01-2 / -3 / -5 (dev chốt) · screens.yaml ReservationList (statusChips, uses +Count, cột mới / ẩn) · api.yaml +Count (64 endpoint), ghi chú SearchPaged / GetRoomCounts / GetRoomGuests, hợp đồng IFolioBalanceView.
- BE: `ReservationService.Read.cs` CountAsync + ListFilter / CheckListInput dùng chung + ListFactsAsync (theo lô) · `ReservationRepository.Search.cs` FilteredAsync + CountByStatusAsync · DTO +6 trường danh sách · GetRoomCounts +Cancel / NoShow · GetRoomGuests +Capacity · controller +Count (Index) · `ReservationDetailDTO` bỏ BookingStatusName trùng (kế thừa).
- Điểm nối dùng chung (chỉ THÊM): `IFolioBalanceView` / `FolioBalanceView` +GetOrderBalancesAsync (VW-06, MỘT lần đọc cho cả trang) · test `UnavailableRoomFactsView` +1 hàm · `ReservationControllerPermissionTests` +1 dòng (Count = Index).
- FE: `reservation.list.util.ts` (MỚI — chip, pill dùng chung với hộp chi tiết, ô tìm, cột gộp, tiền) · `reservation.component.{ts,html}` · `reservation.service.ts` +count · `reservation.model.ts` · i18n vi / en (+3 tiêu đề, +khối `list`) · hộp chi tiết: statusTone / statusIcon đọc bảng chung, chip Huỷ / Không đến đọc số riêng, sức chứa đọc `capacity`.
- Test: BE `ReservationListTests` (8) · FE `scripts/tests/reservation-list.test.mjs` (11) + sửa reservation-detail / reservation-wiring.
- Vòng 2–4 (2026-12-03 / 04, decisions #94.1…#94.4): SearchPaged / Count / Export dùng SearchBuilder của lõi (tra cứu nâng cao, bộ lọc đã lưu); Count = LỐI TẮT (EReservationShortcut); POST Export (`App.Api.PMS/Export/ReservationList/export.json`); VW-06 +GetOwingReservationIdsAsync / GetServiceTotalsAsync / GetPaymentTotalsAsync (+ `FolioPaymentTotals`), ITransactionRepository +ReservationIdsWithPositiveBalanceAsync (Folio — chỉ THÊM); FE bộ cột chốt (khối tiền, Hôm nay, Lưu trú), ngăn «Bộ lọc» (otherSearchTemplate), dải đầu hộp chi tiết dùng balanceView chung.

## KHÔNG CHO ĐẶT VƯỢT (2026-12-04, dev chốt — decisions #95; vibe `spec,be,test`; FE do agent khác)

- Luật: số phòng mỗi (loại phòng, đêm) cộng dồn mọi dòng KHÔNG vượt Tồn THẬT VW-02 ở bất kỳ đêm nào, kiểm DƯỚI applock tồn (A-109; thứ tự khoá A-146 giữ nguyên) ⇒ thiếu = `HET_PHONG` «Loại [tên] chỉ còn n phòng trống từ dd/MM đến dd/MM», không ghi gì. CF-16 không còn nới (cột / form Khách sạn giữ).
- BE: partial MỚI `ReservationService.Stock.cs` (FindShortagesAsync · StockCheckAsync · NoRooms) thay `StockCheckAsync` cũ ở `.EditHelpers`; `ReservationRules.CodeNoRooms` + `MsgNoRooms`; DTO MỚI `ReservationStockShortageDTO`, `ReservationSaveResultDTO.StockShortages`; áp ở `.Create` (field `Lines[i].Count`), `.CreateByRoom` (`RoomIds`), `.Rooms` AddRoom (`RoomTypeId`) + EditRoom đêm MỚI cả phòng-đơn đã xếp (`CheckOutTime` / `CheckInTime`), `.Sensitive` ChangeRoomType (`RoomTypeId`), `.SatelliteB` PreviewChange (stockError), `.Undo` UndoCancel + GetUndoPrecheck (mọi phòng-đơn).
- Test: `ReservationNoOverbookTests` (MỚI) + sửa `ReservationUndoTests`, `ReservationReviewFixTests`, `ReservationCreateTests`, `ReservationEditTests` theo luật mới; rig: `FakeReservationRowLock.OnAvailability`, `ReservationRig.Request(join:)` (đua lấy phòng cuối trên cùng giao dịch).
- Spec: F-06-02 R-06-02-8 / -15 / -32 / UI-06-02-5 · F-06-04 R-06-04-12 / -15 / -20 · F-06-03 R-06-03-13 · F-06-15 R-06-15-8 · F-06-11 bảng lỗi · F-02-01 R-02-01-15 (CF-16 không dùng) · api.yaml · flow.md. screens.yaml / ui-design.md (trần CF-16, chip «Vượt») để lượt FE.
- #95.1 (dev 2026-12-04, cùng ngày): THUÊ GIỜ không chiếm Tồn — VW-02 (`ReservationAvailability`) bỏ phòng-đơn `RentalType` Hour khỏi HeldRooms; `StockNights` (Stock.cs) rỗng cho thuê giờ ⇒ không HET_PHONG; trùng phòng thật (INV-15 / Check-in) giữ nguyên. Ảnh hưởng ngoài module qua VW-02: RoomPlan % chiếm dụng (sửa 1 kỳ vọng `RoomPlanReadTests`), OperationsReport «phòng trống ngày mai».

## Danh sách đơn — đợt #129…#131 (2026-12-09 / 10, đã commit + push)

- #129: siết test lỏng — 42 khẳng định regex thành test chạy mã thật (`FE/scripts/tests/_grid-box.mjs`).
- #130: dòng phụ cột «Lưu trú» hiện mã phòng + «N chưa xếp» (`roomCodes` cắt 10, `unassignedRoomCount`, `ReservationListRooms`); chip 6 «Chưa xếp hôm nay» (Booked + chưa gán + nhận trong ngày hệ thống, một vị từ cho lọc và đếm); số dư âm hiện «Dư x» (chỉ danh sách).
- #131: sắp theo cột «Lưu trú» = giờ nhận sớm nhất của mọi phòng-đơn (`sortBy=Arrival`, `ReservationRepository.OrderByArrival`); chỉ mục `IX_ReservationRoom_ReservationId_HotelId_CheckInTime` (script 2026-12-10, đã chạy ở HMS.OPER dev).
