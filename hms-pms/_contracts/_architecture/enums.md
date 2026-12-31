# Enum — giá trị và ý nghĩa (tên trong tài liệu ↔ tên trong mã)

> **Mục đích:** một chỗ tra giá trị enum của hệ thống nghiệp vụ. Giá trị và ý nghĩa viết **bằng tay** khi chốt dữ liệu (2026-11-20 khởi tạo); cột «Đối chiếu» do máy điền khi so với mã, lần gần nhất 2026-12-27 (A-238): ✓ = có enum trong mã và cùng giá trị, ✗ = mã không khai enum.
> **Tên khác nhau giữa tài liệu và mã là CHỦ ĐỊNH** (theo luật đặt tên enum của khung): cột 1 là tên trong tài liệu, cột 2 là tên trong mã. Cột 1 PHẢI nằm trong dấu `` ` `` và bắt đầu bằng chữ `E` — `check-features.mjs` đối chiếu tên enum ở mục `enums:` của từng chức năng với cột này.

| Tên trong tài liệu | Tên trong mã | Cột dùng | Số giá trị | Đối chiếu |
|---|---|---|---|---|
| `EAdvancedNoteType` | `EAdvancedNoteType` | `AdvancedNote.Type` | 2 (cột cho phép trống) | ✓ `Domain/AdvancedNote.cs`, 2 giá trị |
| `EZoneType` | `EZoneType` | `Zone.Type` | 4 | ✓ `Domain/Zone.cs`, 4 giá trị |
| `EServiceNature` | `EServiceTypeNature` | `ServiceType.Nature`, `Transaction.Nature` | 2 | ✓ `Domain/ServiceType.cs`, 2 giá trị |
| `EPaymentKind` | `EServiceTypePaymentKind` | `ServiceType.PaymentKind`, `Transaction.PaymentKind` | 4 | ✓ `Domain/ServiceType.cs`, 4 giá trị |
| `EBillType` | `EBillType` | `Service.BillType`, `Transaction.BillType` | 2 | ✓ `Domain/Service.cs`, 2 giá trị |
| `ERoomBlockType` | `ERoomBlockType` | `RoomBlock.Type` | 2 | ✓ `Domain/ERoomBlockType.cs`, 2 giá trị |
| `EHousekeepingStatus` | `EHousekeepingStatus` | `Room.HousekeepingStatus` | 5 | ✓ `Domain/Room.cs`, 5 giá trị |
| `ETaxServiceChargeType` | `ETaxServiceChargeType` | `TaxAndServiceCharge.Type` | 2 | ✓ `Domain/TaxAndServiceCharge.cs`, 2 giá trị |
| `EBindingCode` | `EBindingCode` | `HotelServiceBinding.BindingCode`, `Transaction.BindingCode` | 7 | ✗ không có enum trong mã: cột lưu chuỗi; bảy hằng ở `Domain/HotelServiceBindingCodes.cs` |
| `EBatchStatus` | `EBatchStatus` | BatchOperation.Status | 5 | ✓ `Domain/EBatchStatus.cs`, 5 giá trị |
| `EBatchItemResult` | `EBatchItemResult` | BatchOperationItem.Result | 4 | ✓ `Domain/EBatchItemResult.cs`, 4 giá trị |
| `EProcessLogAction` | `EProcessLogAction` | cột "Hành động nhật ký" của §3 ở 16_NEW_BusinessFlow.md | 68 | ✗ không có enum trong mã: chỉ là từ vựng của lưu đồ (để `check-flow-keys` đối chiếu); mã ghi nhật ký bằng câu chữ |
| `ESex` | `ESex` | `Customer.Sex` | 3 | ✓ `Domain/Customer.cs`, 3 giá trị |
| `EIdentificationType` | `EIdentificationType` | `Customer.IdentificationType`, `StayDeclaration.IdentificationType` | 5 (cột cho phép trống) | ✓ `Domain/Customer.cs`, 5 giá trị |
| `EConsentSource` | `EConsentSource` | `CustomerChannelConsent.ConsentSource` | 3 (cột cho phép trống) | ✓ `Domain/EConsentSource.cs`, 3 giá trị |
| `ENotificationChannel` | `ENotificationChannel` | `CustomerChannelConsent.Channel` (MOD-03), `NotificationTemplate.Channel`, `NotificationRule.Channel`, `NotificationLog.Channel` (MOD-14) | 3 | ✓ `Domain/ENotificationChannel.cs`, 3 giá trị |
| `EHourTierMode` | `EHourTierMode` | `TicketPriceHourSetting.HourTierMode` | 2 | ✓ `Domain/TicketPriceHourSetting.cs`, 2 giá trị |
| `ETicketPriceEALCheckInItemType` | `ETicketPriceEALCheckInItemType` | `TicketPriceEALCheckInItem.Type` | 2 | ✓ `Domain/TicketPriceEALCheckInItem.cs`, 2 giá trị |
| `ENightAuditAction` | `ENightAuditAction` | `NightAuditLog.Action`, `ShiftDayCut.Action` (chỉ 0 và 1) | 3 | ✓ `Domain/ENightAuditAction.cs`, 3 giá trị |
| `EReservationRoomStatus` | `EReservationRoomStatus` | `Reservation.Status`, `ReservationRoom.Status`, `ReservationRoomPrice.Status`, `NotificationBatchItem.CancelType` (chỉ 0 và 2) | 5 | ✓ `Domain/Reservation.cs`, 5 giá trị |
| `ERentalType` | `ERentalType` | `Reservation.RentalType`, `ReservationRoom.RentalType` | 2 | ✓ `Domain/Reservation.cs`, 2 giá trị |
| `EStayDeclarationStatus` | `EStayDeclarationStatus` | `StayDeclaration.Status`, `StayDeclarationHistory.FromStatus` (cột cho phép trống), `StayDeclarationHistory.ToStatus` | 5 | ✓ `Domain/EStayDeclarationStatus.cs`, 5 giá trị |
| `EStayDeclarationExportResult` | `EStayDeclarationExportResult` | `StayDeclarationExport.Result` | 4 | ✓ `Domain/EStayDeclarationExportResult.cs`, 4 giá trị |
| `EStayDeclarationErrorCode` | `EStayDeclarationErrorCode` | `StayDeclaration.ErrorCode` | 3 (cột cho phép trống) | ✗ không có enum trong mã: cột lưu chuỗi; hằng ở `Application/StayDeclarationErrorCodes.cs` — mã có thêm `KY_TU_KHONG_HOP_LE`, chưa có trong CHECK của DDL (sổ Declaration) |
| `EStayDeclarationTrigger` | `EStayDeclarationTrigger` | `StayDeclarationHistory.Trigger` | 19 | ✗ không có enum trong mã: cột lưu chuỗi; bảy hằng ở `Application/StayDeclarationTriggers.cs`, các mã `EV-..` ghi thẳng ở bên nhận sự kiện |
| `EReferentType` | `EReferentType` | `Transaction.ReferentType` | 5 (cột cho phép trống) | ✗ không có enum trong mã: cột `byte?`; mỗi nơi tự khai hằng số (`FolioRules.cs`, `FolioService.Adjust.cs`, `StockRules.cs`, các kiểm Đóng ngày…) |
| `EPostMode` | `EPostMode` | `Transaction.PostMode` | 3 (cột cho phép trống) | ✗ không có enum trong mã: cột `byte?`; mỗi nơi tự khai hằng số (`FolioRules.cs`, `FolioRules.Dot3.cs`, các kiểm Đóng ngày…) |
| `EPartnerReceiptKind` | `EPartnerReceiptKind` | `PartnerReceipt.Kind` | 2 | ✗ không có enum trong mã: cột `byte`; hai hằng ở `Application/PartnerReceiptRules.cs` |
| `EShiftStatus` | `EShiftStatus` | `Shift.Status` | 3 | ✓ `Domain/EShiftStatus.cs`, 3 giá trị |
| `EShiftCloseKind` | `EShiftCloseKind` | `Shift.CloseKind` | 2 (cột cho phép trống) | ✓ `Domain/EShiftCloseKind.cs`, 2 giá trị |
| `EShiftCloseRequestStatus` | `EShiftCloseRequestStatus` | `ShiftCloseRequest.Status` | 4 | ✓ `Domain/EShiftCloseRequestStatus.cs`, 4 giá trị |
| `EShiftCashMovementType` | `EShiftCashMovementType` | `ShiftCashMovement.Type` | 2 | ✓ `Domain/EShiftCashMovementType.cs`, 2 giá trị |
| `EShiftCashApprovalStatus` | `EShiftCashApprovalStatus` | `ShiftCashMovement.ApprovalStatus` | 3 (cột cho phép trống) | ✓ `Domain/EShiftCashApprovalStatus.cs`, 3 giá trị |
| `EStockMovementType` | `EStockMovementType` | `StockMovement.Type` | 3 | ✓ `Domain/StockMovement.cs`, 3 giá trị |
| `EStockReceiptStatus` | `EStockReceiptStatus` | `StockReceipt.Status` | 2 | ✓ `Domain/EStockReceiptStatus.cs`, 2 giá trị |
| `EStockCountStatus` | `EStockCountStatus` | `StockCount.Status` | 4 | ✓ `Domain/StockCount.cs`, 4 giá trị |
| `EStockCountLineResult` | `EStockCountLineResult` | `StockCountLine.Result` | 5 | ✓ `Domain/EStockCountLineResult.cs`, 5 giá trị |
| `EComplaintSeverity` | `EComplaintSeverity` | `Complaint.Severity` | 3 | ✓ `Domain/EComplaintSeverity.cs`, 3 giá trị |
| `EComplaintStatus` | `EComplaintStatus` | `Complaint.Status` | 3 | ✓ `Domain/EComplaintStatus.cs`, 3 giá trị |
| `EInvoiceType` | `EInvoiceType` | `EInvoice.InvoiceType` | 2 | ✓ `Domain/EInvoiceType.cs`, 2 giá trị |
| `EInvoiceStatus` | `EInvoiceStatus` | `EInvoice.Status` | 6 | ✓ `Domain/EInvoiceStatus.cs`, 6 giá trị |
| `EInvoiceRelationType` | `EInvoiceRelationType` | `EInvoice.RelationType` | 2 (cột cho phép trống) | ✓ `Domain/EInvoiceRelationType.cs`, 2 giá trị |
| `ETaxRateType` | `ETaxRateType` | `EInvoiceItem.TaxRateType`, `EInvoiceTaxSummary.TaxRateType`, `EInvoiceTaxRateMap.TaxRateType` | 6 | ✓ `Domain/ETaxRateType.cs`, 6 giá trị |
| `EPaymentMethodType` | `EPaymentMethodType` | `EInvoice.PaymentMethod` | 2 | ✓ `Domain/EPaymentMethodType.cs`, 2 giá trị |
| `EInvoiceProviderLogAction` | `EInvoiceProviderLogAction` | `EInvoiceProviderLog.Action` | 9 | ✓ `Domain/EInvoiceProviderLogAction.cs`, 9 giá trị |
| `EInvoiceBuyerSourceType` | `EInvoiceBuyerSourceType` | `EInvoice.BuyerSourceType` | 3 | ✓ `Domain/EInvoiceBuyerSourceType.cs`, 3 giá trị |
| `EInvoiceBuyerIdType` | `EInvoiceBuyerIdType` | `EInvoice.BuyerIdType` | 2 (cột cho phép trống; giá trị bắt đầu từ 1) | ✓ `Domain/EInvoiceBuyerIdType.cs`, 2 giá trị |
| `EChannelChangeStatus` | `EChannelChangeStatus` | `ChannelChange.Status` | 5 | ✓ `Domain/EChannelChangeStatus.cs`, 5 giá trị |
| `EChannelMode` | `EChannelMode` | `ChannelConnection.Mode` | 2 | ✓ `Domain/EChannelMode.cs`, 2 giá trị |
| `EChannelOrderStatus` | `EChannelOrderStatus` | `ChannelOrder.Status` | 8 | ✓ `Domain/EChannelOrderStatus.cs`, 8 giá trị |
| `EChannelNotificationType` | `EChannelNotificationType` | `ChannelOrder.NotificationType` | 3 (bắt đầu từ 1) | ✓ `Domain/EChannelNotificationType.cs`, 3 giá trị |
| `EChannelReceivedVia` | `EChannelReceivedVia` | `ChannelOrder.ReceivedVia` | 3 (bắt đầu từ 1) | ✓ `Domain/EChannelReceivedVia.cs`, 3 giá trị |
| `EChannelAckState` | `EChannelAckState` | `ChannelOrder.AckState` | 3 | ✓ `Domain/EChannelAckState.cs`, 3 giá trị |
| `EChannelSyncOp` | `EChannelSyncOp` | `ChannelSyncLog.Operation` | 4 (bắt đầu từ 1) | ✓ `Domain/EChannelSyncOp.cs`, 4 giá trị |
| `EChannelSyncResult` | `EChannelSyncResult` | `ChannelSyncLog.Result` | 3 (bắt đầu từ 1) | ✓ `Domain/EChannelSyncResult.cs`, 3 giá trị |
| `EInvoiceBuyerKind` | `EInvoiceBuyerKind` | `EInvoice.BuyerKind` | 3 (cột cho phép trống; 0 Cá nhân · 1 Đơn vị · 2 Người tiêu dùng) — EInvoice #38 | ✓ `Domain/EInvoiceBuyerKind.cs`, 3 giá trị |
| `EInvoiceTaxLookupMethod` | `EInvoiceTaxLookupMethod` | `EInvoiceTaxLookupSource.Method` | 2 (0 GET · 1 POST) — EInvoice #41 | ✓ `Domain/EInvoiceTaxLookupMethod.cs`, 2 giá trị |
| `EInvoiceEnvironment` | `EInvoiceEnvironment` | `EInvoice.ProviderEnvironment`, `EInvoiceProviderConfig.EnvironmentLabel` | 2 (cả hai cột cho phép trống) | ✓ `Domain/EInvoiceEnvironment.cs`, 2 giá trị |
| `ENotificationLogStatus` | `ENotificationLogStatus` | `NotificationLog.Status` | 5 (giá trị 0 Pending không được ghi) | ✓ `Domain/ENotificationLogStatus.cs`, 5 giá trị |
| `ENotificationTriggerCode` | `ENotificationTriggerCode` | `NotificationTemplate.TriggerCode`, `NotificationRule.TriggerCode`, `NotificationLog.TriggerCode`, `NotificationBatchItem.TriggerCode` (chỉ EV-03, EV-09, EV-20), `NotificationScheduleState.TriggerCode` (chỉ bốn loại mốc) | 14 | ✓ `Domain/ENotificationTriggerCode.cs`, 14 giá trị |
| `ENotificationReasonCode` | `ENotificationReasonCode` | `NotificationLog.ReasonCode` | 17 (cột cho phép trống) | ✗ không có enum trong mã: cột lưu chuỗi; 17 hằng ở `Domain/NotificationReasonCodes.cs` |

<!-- Mỗi enum thêm một dòng ở bảng trên, ví dụ:
| `EOrderStatus` | `EOrderStatus` | `Order.Status` | 4 | — (chưa có mã) |
rồi một mục chi tiết dưới đây (giá trị — tên — nghĩa).
-->

<!-- enums-sync: bắt đầu bảng máy điền -->
## Enum chỉ có trong mã

Máy quét từ mã ngày 2026-12-27 (A-238). Các enum này phục vụ tham số lệnh, bộ lọc và chữ hiển thị; không ứng với cột nào trong CSDL nên không có mục chi tiết. Xem giá trị ở tệp mã.

| Tên trong mã | Tệp (trong `BE/Modules/App.Modules.PMS`) | Số giá trị |
|---|---|---|
| EComplaintCompensationFilter | `Domain/EComplaintCompensationFilter.cs` | 3 |
| ECustomerCommandMode | `Application/Command/ECustomerCommandMode.cs` | 2 |
| ECustomerCommandOutcome | `Application/DTO/ECustomerCommandOutcome.cs` | 4 |
| ECustomerCopyOutcome | `Application/DTO/ECustomerCopyOutcome.cs` | 5 |
| ECustomerCopyResult | `Application/DTO/ECustomerCopyResult.cs` | 3 |
| ECustomerDuplicatePolicy | `Application/Command/ECustomerDuplicatePolicy.cs` | 3 |
| ECustomerDuplicateType | `Application/DTO/ECustomerDuplicateType.cs` | 4 |
| ECustomerGateLevel | `Application/DTO/ECustomerGateLevel.cs` | 2 |
| ECustomerGateOperation | `Application/ECustomerGateOperation.cs` | 2 |
| ECustomerReader | `Application/Command/ECustomerReader.cs` | 10 |
| EDayPriceAdjustDirection | `Domain/EDayPriceAdjustDirection.cs` | 2 |
| EDayPriceAdjustMode | `Domain/EDayPriceAdjustMode.cs` | 3 |
| EDayPriceOverwriteMode | `Domain/EDayPriceOverwriteMode.cs` | 2 |
| EFolioLinkKind | `Application/EFolioLinkKind.cs` | 2 |
| EGuestReportKind | `Domain/EGuestReportKind.cs` | 6 |
| EInvoiceAdapterOutcome | `Application/EInvoiceAdapterOutcome.cs` | 3 |
| EInvoiceIssueLevel | `Application/EInvoiceIssueLevel.cs` | 2 |
| EInvoiceIssueMode | `Application/EInvoiceIssueMode.cs` | 2 |
| EInvoiceListView | `Application/Command/EInvoiceListView.cs` | 4 |
| EInvoiceNightCheckFilter | `Domain/EInvoiceNightCheckFilter.cs` | 4 |
| EInvoiceQueryState | `Application/EInvoiceQueryState.cs` | 4 |
| EInvoiceSecretAction | `Application/EInvoiceSecretAction.cs` | 3 |
| ENotificationLeadUnit | `Domain/ENotificationLeadUnit.cs` | 3 |
| ENotificationTemplateTokenKind | `Application/ENotificationTemplateTokenKind.cs` | 3 |
| ENotificationTriggerGroup | `Domain/ENotificationTriggerGroup.cs` | 3 |
| EOperationsDataState | `Domain/EOperationsDataState.cs` | 3 |
| EOperationsReportKind | `Domain/EOperationsReportKind.cs` | 7 |
| EPartnerDebtState | `Domain/EPartnerDebtState.cs` | 2 |
| EReservationBatchOperation | `Application/Command/EReservationBatchOperation.cs` | 8 |
| EReservationBatchRowLevel | `Application/DTO/EReservationBatchRowLevel.cs` | 4 |
| EReservationShortcut | `Application/DTO/EReservationShortcut.cs` | 6 |
| ERevenueReportKind | `Domain/ERevenueReportKind.cs` | 6 |
| ERoomBlockState | `Domain/ERoomBlockState.cs` | 2 |
| ERoomChangeKind | `Application/RoomChange/ERoomChangeKind.cs` | 2 |
| ERoomGateVerdict | `Application/RoomChange/ERoomGateVerdict.cs` | 3 |
| ERoomPlanDisplayStatus | `Domain/ERoomPlanDisplayStatus.cs` | 9 |
| ERoomPlanOutOfSetReason | `Domain/ERoomPlanOutOfSetReason.cs` | 2 |
| ERoomPlanStatus | `Domain/ERoomPlanStatus.cs` | 5 |
| EStockLevel | `Domain/EStockLevel.cs` | 5 |
| EStockOperation | `Domain/EStockOperation.cs` | 9 |
| EStockOperationGroup | `Domain/EStockOperationGroup.cs` | 4 |
| EStockSourceKind | `Domain/EStockSourceKind.cs` | 4 |
<!-- enums-sync: hết bảng máy điền -->

## Chi tiết từng enum

### `EAdvancedNoteType` — loại ghi chú nâng cao (MOD-01, BR-M01-026; `tinyint`, cột cho phép trống)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Chưa phân loại; MOD-02 hiển thị "Chưa phân loại" (BR-M02-054) |
| 0 | `GuestFacing` | Khách thấy được (giai đoạn 1 chưa có màn hình cho khách) |
| 1 | `InternalOnly` | Chỉ nhân viên thấy |

### `EZoneType` — loại khu vực (MOD-02, BR-M02-023; `tinyint`, mặc định 3)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Hotel` | Khu phòng nghỉ — chỉ loại này hiện trên sơ đồ phòng |
| 1 | `Kitchen` | Bếp |
| 2 | `SPA` | SPA |
| 3 | `Other` | Khác (cảnh báo mềm khi lưu, BR-M02-024) |

### `EServiceNature` — bản chất loại dịch vụ (MOD-02, BR-M02-056; `tinyint`) ◐ tên enum do AI đặt theo quy ước, SRS chỉ ghi `Nature`

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Revenue` | Dịch vụ khách dùng (doanh thu) |
| 1 | `Payment` | Thanh toán |

### `EPaymentKind` — dấu thanh toán của loại dịch vụ Payment (MOD-02, BR-M02-057; `tinyint`, trống khi `Nature` = 0) ◐ tên enum do AI đặt

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Payment` | Thanh toán |
| 1 | `Deposit` | Đặt cọc |
| 2 | `Refund` | Hoàn tiền |
| 3 | `Receivable` | Công nợ phải thu |

### `EBillType` — cách ghi bill của dịch vụ (MOD-02, BR-M02-062; `tinyint`)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Default` | Ghi một dòng theo dịch vụ |
| 1 | `BillItems` | Ghi theo từng sản phẩm gắn dịch vụ (`ProductsService`) |

### `ERoomBlockType` — loại khoá phòng (MOD-02, BR-M02-039; `tinyint`)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `OutOfOrder` | Hỏng tạm thời — bắt buộc có ngày cuối dự kiến (D92) |
| 1 | `OutOfService` | Ngừng phục vụ dài hạn — không có ngày cuối |

### `EHousekeepingStatus` — trạng thái buồng phòng của phòng (MOD-02 lưu, MOD-05 ghi; BR-M02-035; `tinyint`, mặc định 0)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Dirty` | Bẩn (mặc định khi tạo phòng) |
| 1 | `Cleaning` | Đang dọn |
| 2 | `Clean` | Đã dọn |
| 3 | `Inspected` | Đã kiểm tra |
| 4 | `DoNotDisturb` | Không làm phiền |

### `ETaxServiceChargeType` — loại mức thuế / phí (MOD-02, BR-M02-085; `tinyint`)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Tax` | Thuế — chỉ nhận 0, 5, 8, 10 (D92) |
| 1 | `ServiceCharge` | Phí dịch vụ — 0..100 |

### `EBindingCode` — mã gán dịch vụ cấu hình (MOD-02, BR-M02-078, BR-M02-090; `varchar`, danh mục cố định) ◐ tên enum do AI đặt

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| `ROOM_DAY` | `RoomDay` | Tiền phòng theo ngày |
| `ROOM_HOUR` | `RoomHour` | Tiền phòng theo giờ |
| EAL_IN | `EalIn` | Phụ phí đến sớm |
| EAL_OUT | `EalOut` | Phụ phí về muộn |
| `CANCEL_FEE` | `CancelFee` | Phí huỷ phòng |
| `COMPENSATION` | `Compensation` | Đền bù cho khách |
| `DEPOSIT` | `Deposit` | Đặt cọc — dịch vụ chọn sẵn ô «Phương thức cọc» của form Tạo đơn (thêm cuối 2026-12-03 theo dev; F-02-12 R-02-12-20; chỉ ở `HotelServiceBinding`, giao dịch cọc để `Transaction.BindingCode` trống) |

### `EBatchStatus` — trạng thái lô thao tác hàng loạt (nền tảng, SM-09; `tinyint`) ◐ số và tên do AI đặt, SRS chỉ có tên tiếng Việt

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `AwaitingConfirm` | Chờ xác nhận (đã xem trước, chưa ghi gì vào dữ liệu nghiệp vụ) |
| 1 | `Running` | Đang chạy |
| 2 | `Completed` | Hoàn tất (không còn dòng Lỗi hoặc Chưa xử lý) |
| 3 | `CompletedWithErrors` | Hoàn tất có lỗi (còn ít nhất một dòng Lỗi) |
| 4 | `StoppedByDayError` | Dừng do `ERR-DAY` |

### `EBatchItemResult` — kết quả của một dòng trong lô (nền tảng, SM-09; `tinyint`) ◐ số và tên do AI đặt

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `NotProcessed` | Chưa xử lý (kèm mã, vd. `ERR-DAY`) |
| 1 | `Processed` | Đã xử lý |
| 2 | `Skipped` | Bỏ qua (kèm lý do): dòng không cần xử lý |
| 3 | `Error` | Lỗi (kèm mã): sửa được thì Thử lại |

### `EProcessLogAction` — hành động nhật ký của key quy trình (cột "Hành động nhật ký" của §3 ở `16_NEW_BusinessFlow.md`; `check-flow-keys` đối chiếu qua `flow.logEnum`) ◐ AI dựng từ tệp luồng; số đánh theo thứ tự xuất hiện, giá trị mới chỉ thêm ở cuối (CR-02)

| Giá trị | Tên trong mã | Key và ý nghĩa |
|---|---|---|
| 1 | Create | K01, K02 — Tạo đơn theo loại phòng |
| 2 | AddRoom | K03 — Thêm phòng vào đơn |
| 3 | AssignRoom | K04 — Xếp phòng (thủ công hoặc tự động) |
| 4 | CheckIn | K05 — Check-in |
| 5 | ChangeRoom | K06 — Đổi phòng |
| 6 | CheckOut | K07 — Check-out |
| 7 | Cancel | K08 — Huỷ phòng-đơn |
| 8 | NoShow | K09 — Đánh dấu không đến (NoShow) |
| 9 | UndoCheckIn | K10 — Hoàn tác Check-in |
| 10 | UndoCheckOut | K11 — Hoàn tác Check-out |
| 11 | UndoCancel | K12 — Hoàn tác Huỷ hoặc NoShow |
| 12 | PostService | K13 — Ghi dịch vụ hoặc bán sản phẩm |
| 13 | PostRoomCharge | K14 — Tính tiền phòng (theo ngày, theo giờ, phụ phí đến sớm, phụ phí về muộn) |
| 14 | PostPayment | K15 — Ghi thanh toán, đặt cọc, hoàn tiền hoặc công nợ đối tác |
| 15 | CancelTransaction | K16 — Huỷ giao dịch |
| 16 | MoveTransaction | K17 — Chuyển trang hoặc chuyển Folio |
| 17 | ReplaceTransaction | (ĐÃ BỎ 2026-12-11, Folio #68) K18 — Huỷ và ghi lại giao dịch; số 17 không dùng lại |
| 18 | AdjustTransaction | K19 — Điều chỉnh sau Check-out hoặc sau đóng ngày |
| 19 | CreatePartnerReceipt | K20 — Thu công nợ đối tác (ghi phiếu thu) |
| 20 | ReversePartnerReceipt | K21 — Đảo phiếu thu công nợ |
| 21 | CloseDay | K23 — Đóng ngày |
| 22 | ReopenDay | K24 — Mở lại ngày |
| 23 | SetSystemDate | K25 — Sửa ngày hệ thống |
| 24 | OpenShift | K26 — Mở ca |
| 25 | CloseShift | K27 — Đóng ca (nhập tiền đếm thực tế; Đã đóng hoặc Chờ duyệt đóng tuỳ ngưỡng CF-05) |
| 26 | WithdrawClose | K28 — Rút yêu cầu đóng ca |
| 27 | ApproveShift | K29 — Duyệt chênh lệch ca |
| 28 | RejectShift | K30 — Từ chối duyệt chênh lệch ca |
| 29 | ForceCloseShift | K31 — Đóng ca cưỡng bức (ca của người khác quên đóng) |
| 30 | AddCashMovement | K32 — Ghi khoản nộp két hoặc chi tiền mặt (chi vượt hạn mức CF-19 thì Chờ xác nhận) |
| 31 | VoidCashMovement | K33 — Huỷ khoản nộp két hoặc chi |
| 32 | ConfirmCashMovement | K34 — Xác nhận khoản chi vượt hạn mức |
| 33 | RejectCashMovement | K35 — Từ chối khoản chi vượt hạn mức |
| 34 | CreateInvoiceDraft | K37 — Lập hoá đơn nháp từ bill của đơn hoàn tất (hoá đơn thường, hoá đơn điều chỉnh hoặc hoá đơn thay thế) |
| 35 | DeleteInvoiceDraft | K38 — Xoá bản nháp |
| 36 | SignInvoice | K39 — Ký hoá đơn |
| 37 | IssueInvoice | K40 — Phát hành hoá đơn qua nhà cung cấp (phát hành hoá đơn điều chỉnh hoặc thay thế thì hoá đơn gốc chuyển sang ... |
| 38 | CancelSignedInvoice | K41 — Huỷ hoá đơn đã ký (chưa phát hành) |
| 39 | CancelIssuedInvoice | K42 — Huỷ hoá đơn đã phát hành |
| 40 | ExportDeclaration | K45 — Xuất file khai báo (kể cả xuất lại với lô mới) |
| 41 | ConfirmDeclared | K46 — Xác nhận đã khai báo |
| 42 | ReportDeclarationError | K47 — Báo lỗi xuất hoặc gửi |
| 43 | RetryDeclaration | K48 — Thử lại sau lỗi |
| 44 | RedeclareStay | K49 — Khai báo lại (lý do bắt buộc) |
| 45 | CreateComplaint | K51 — Ghi khiếu nại (chọn loại khiếu nại và đơn) |
| 46 | StartComplaint | K52 — Nhận xử lý và chỉ định người phụ trách |
| 47 | ResolveComplaint | K53 — Đóng khiếu nại (ghi chú kết quả bắt buộc; đóng ngay không cần xử lý hoặc đóng sau xử lý) |
| 48 | ReopenComplaint | K54 — Mở lại khiếu nại (lý do bắt buộc) |
| 49 | CompensateComplaint | K55 — Ghi đền bù bằng tiền từ khiếu nại |
| 50 | ReceiveStock | K57 — Lập phiếu nhập kho vào một kho, nhiều sản phẩm một phiếu (mỗi dòng ghi một dòng Import) |
| 51 | TransferStock | K58 — Chuyển kho: một phiếu một sản phẩm, ghi Export ở kho nguồn và Import ở kho đích trong một giao dịch |
| 52 | CreateStockCount | K60 — Lập phiếu kiểm kê và nhập số đếm (phiếu thuộc đúng một kho) |
| 53 | PostStockCount | K61 — Ghi phiếu kiểm kê (Đã ghi ngay, hoặc Chờ duyệt khi có dòng lệch vượt ngưỡng CF-21) |
| 54 | DeleteStockCount | K62 — Xoá phiếu kiểm kê nháp |
| 55 | ApproveStockCount | K63 — Duyệt phiếu kiểm kê (người thứ hai) |
| 56 | RejectStockCount | K64 — Từ chối phiếu kiểm kê (người thứ hai) |
| 57 | UpdateHousekeeping | K65 — Cập nhật trạng thái buồng phòng và ghi chú của một hoặc nhiều phòng (chuyển tự do giữa năm trạng thái, GAP-15) |
| 58 | CreateCustomer | K68 — Tạo hồ sơ khách (kể cả tạo hoặc tìm khách khi gán khách vào phòng-đơn, và tạo đối tác từ khách) |
| 59 | CopyCustomer | K69 — Sao chép hồ sơ khách từ khách sạn khác (tạo hồ sơ mới ở khách sạn đang làm việc) |
| 60 | DeleteCustomer | K70 — Xoá hồ sơ khách chưa được tham chiếu |
| 61 | AnonymizeCustomer | K71 — Ẩn danh hoá khách (một khách hoặc theo lô; lý do bắt buộc, không hoàn tác) |
| 62 | MergeCustomer | K72 — Gộp hai hồ sơ khách trùng (lý do bắt buộc, không hoàn tác) |
| 63 | ResendNotification | K74 — Gửi lại thông báo bằng tay (dòng Failed hoặc Bounced; hoặc gửi tới địa chỉ khác — lý do bắt buộc), ghi dòng... |
| 64 | CreateHotel | K77 — Tạo khách sạn (tên, mã, giờ chuẩn nhận và trả phòng, ngày hệ thống bắt đầu, tham số vận hành; kèm Kho chính... |
| 65 | CreateRoomBlock | K78 — Khoá phòng (hỏng tạm thời hoặc ngừng phục vụ dài hạn; một hoặc nhiều phòng) |
| 66 | ExtendRoomBlock | K79 — Gia hạn khoá phòng tạm thời: đóng khoá cũ và mở khoá mới cùng lý do trong một giao dịch (khoá mới là hồ sơ ... |
| 67 | CloseRoomBlock | K80 — Đóng khoá phòng |
| 68 | CancelStockReceipt | K81 — Huỷ phiếu nhập kho (lý do bắt buộc): ghi dòng Export đối ứng cho từng dòng của phiếu, không xoá dòng cũ |

### `ESex` — giới tính khách (MOD-03, BR-M03-041, SRS DB Phần E; `tinyint`) ◐ tên giá trị trong mã do AI đặt, SRS chỉ ghi nghĩa tiếng Việt và số

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Male` | Nam |
| 1 | `Female` | Nữ |
| 2 | `Other` | Khác |

### `EIdentificationType` — loại giấy tờ của khách (MOD-03, BR-M03-150, D88; `tinyint`, cột cho phép trống) ◐ tên enum và tên giá trị do AI đặt, SRS chỉ ghi nghĩa và số; giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Khách chưa có số giấy tờ (có số thì phải có loại, BR-M03-151; khách đã ẩn danh hoá hoặc đã gộp có thể còn loại mà không còn số, BR-M03-156) |
| 0 | `CitizenId` | Căn cước công dân (dùng cho cả căn cước) |
| 1 | `IdentityCard` | Chứng minh nhân dân |
| 2 | `Passport` | Hộ chiếu |
| 3 | `DrivingLicense` | Giấy phép lái xe |
| 9 | `Other` | Khác |

### `EConsentSource` — nguồn ghi nhận đồng ý nhận thông báo (MOD-03, BR-M03-168, D89; `nvarchar(30)`, cột cho phép trống) ◐ tên enum và tên giá trị trong mã do AI đặt; giá trị lưu là chuỗi mã của SRS; giá trị mới chỉ thêm ở cuối (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Dòng mặc định chưa đồng ý, dòng tắt đồng ý và dòng cũ |
| `HOP_THOAI` | `ConsentDialog` | Hộp thoại Đồng ý nhận thông báo của M03-F04 |
| `FORM_KHACH` | `GuestForm` | Ô tick ở form thêm khách (M03-F03, qua CMD-09) |
| `CHECK_IN` | `CheckIn` | Ô tick ở hộp thoại Check-in của MOD-06 (qua CMD-09) |

### `ENotificationChannel` — kênh gửi thông báo (dùng chung MOD-03 và MOD-14, BR-M03-073, BR-M14-004; `tinyint`) ◐ AI ghi chung vì MOD-03 cần trước; tên giá trị trong mã do AI đặt, MOD-14 bổ sung khi viết bảng của nó

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Email` | Gửi qua nhà cung cấp email, cần địa chỉ nhận |
| 1 | `Sms` | Gửi qua nhà cung cấp SMS, cần số điện thoại |
| 2 | `Internal` | Kênh nội bộ, hiển thị trong ứng dụng cho quản lý (M14-F06); chỉ MOD-14 dùng, MOD-03 chỉ lưu Email và SMS (CHECK Channel IN (0, 1)) |

### `EHourTierMode` — cách chọn mốc giờ khi tra giá giờ và phụ phí (MOD-04, BR-M04-039, BR-M04-068, CF-18; `tinyint`, mặc định 0) ◐ tên enum và tên giá trị do AI đặt theo quy ước, SRS chỉ ghi nghĩa của từng số; giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `SmallestNotBelow` | Chọn mốc có `Hour` nhỏ nhất không nhỏ hơn số giờ tính (mặc định); số giờ tính 0 chọn mốc `Hour` nhỏ nhất (chỉ giá giờ) |
| 1 | `LargestNotAbove` | Chọn mốc có `Hour` lớn nhất không vượt quá số giờ tính; số giờ tính 0 vẫn chọn mốc `Hour` nhỏ nhất (chỉ giá giờ) |

### `ETicketPriceEALCheckInItemType` — loại mốc phụ phí đến sớm và về muộn (MOD-04, BR-M04-047; `tinyint`; SRS DB Phần E)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `CheckInSom` | Đến sớm: khách đến sớm hơn giờ chuẩn nhận phòng; dịch vụ tính tiền theo mã gán `EAL_IN`; `EalType` 0 của VW-08 |
| 1 | `CheckOutMuon` | Về muộn: khách trả phòng muộn hơn giờ chuẩn trả phòng; dịch vụ tính tiền theo mã gán `EAL_OUT`; `EalType` 1 của VW-08 |

### `ENightAuditAction` — loại dòng nhật ký đóng ngày (MOD-11, BR-M11-051, mục 2.3 hợp đồng; `tinyint`) ◐ tên enum do AI đặt theo quy ước, SRS chỉ ghi `Action` và ba giá trị; giá trị mới chỉ thêm ở cuối, không đổi số (CR-02) và phải khai nhóm (CR-11)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Close` | Đóng ngày — nhóm Đóng ngày; `Date` là ngày vừa đóng; chỉ dòng này mang cột kết quả kiểm và niêm phong; điều kiện "dòng mới nhất là Close" của GATE-06 viết theo danh sách cho phép (chỉ nhóm Đóng ngày), giá trị chưa khai nhóm bị từ chối an toàn |
| 1 | `Reopen` | Mở lại ngày — nhóm Mở lại ngày; `Date` là ngày được mở lại; `Note` là lý do bắt buộc |
| 2 | `SetDate` | Sửa ngày hệ thống — nhóm Sửa ngày; `Date` là ngày mới N, `PreviousDate` là ngày hệ thống trước khi sửa, `Note` là lý do bắt buộc |

### `EReservationRoomStatus` — trạng thái đơn và phòng-đơn (MOD-06, BR-M06-003, SM-01; `tinyint`; dùng chung cho `Reservation.Status`, `ReservationRoom.Status` và `ReservationRoomPrice.Status` — dòng giá luôn đồng bộ theo phòng-đơn cha) ◐ tên giá trị trong mã lấy theo SRS (`DB_CoSoDuLieu.md` Phần E); giá trị mới chỉ thêm ở cuối, kèm nhóm, không đổi số (CR-02, CR-11); gặp giá trị chưa khai nhóm thì từ chối an toàn

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `NoShow` | Khách không đến — nhóm Cuối (mã trạng thái luồng `RR.NoShow`; K09; hoàn tác cùng ngày về Booked, K12) |
| 1 | `Booked` | Đã đặt — nhóm Giữ chỗ (`RR.Booked`; K01, K02, K03 tạo ra; K04 xếp phòng giữ nguyên trạng thái; đơn tạm giữ `IsHold` vẫn là Booked, BR-M06-227) |
| 2 | `Cancel` | Hủy phòng — nhóm Cuối (`RR.Cancel`; K08; hoàn tác cùng ngày về Booked, K12) |
| 3 | `Checkin` | Khách đã CheckIn — nhóm Đang ở (`RR.Checkin`; K05; K06 đổi phòng giữ nguyên trạng thái; hoàn tác K10 về Booked) |
| 4 | `Checkout` | Khách đã checkOut — nhóm Cuối (`RR.Checkout`; K07; hoàn tác cùng ngày về Checkin, K11) |

### `ERentalType` — hình thức thuê phòng (MOD-06, BR-M06-021, BR-M06-026; `tinyint`; `Reservation.RentalType` và `ReservationRoom.RentalType`, bằng nhau trong một đơn) ◐ tên enum và tên giá trị trong mã lấy theo SRS (`DB_CoSoDuLieu.md` Phần E ghi `ERentalType`); giá trị mới chỉ thêm ở cuối (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Day` | Thuê theo ngày: giá chốt từng đêm ở dòng giá; đổi sang ngày chỉ một chiều từ giờ (BR-M06-120) |
| 1 | `Hour` | Thuê theo giờ: không có dòng giá chốt từng đêm (BR-M06-050); tiền giờ ghi qua giao dịch `ROOM_HOUR` của MOD-08 khi Check-out (BR-M06-077) |

### `EStayDeclarationStatus` — trạng thái hồ sơ khai báo lưu trú (MOD-07, BR-M07-006, SM-07, luồng 6 KB.*; `tinyint`) ◐ tên enum và tên giá trị trong mã do AI đặt, SRS chỉ ghi nghĩa tiếng Việt và số; giá trị mới chỉ thêm ở cuối, không đổi số (CR-02) và phải khai nhóm (CR-11)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Incomplete` | Chưa đủ (KB.ChuaDu) — `MissingCodes` không rỗng (thiếu khách, giấy tờ, loại giấy tờ, ngày đến hoặc quốc tịch không tra được), hoặc nội dung đã khai báo đổi sau khi Đã khai báo |
| 1 | `Ready` | Sẵn sàng (KB.SanSang) — dữ liệu đủ, chờ xuất file (K45) |
| 2 | `Exported` | Đã xuất (KB.DaXuat) — đã nằm trong một lô xuất, chờ xác nhận đã khai báo (K46) hoặc báo lỗi (K47); xuất lại ghi lô mới và giữ Đã xuất |
| 3 | `Declared` | Đã khai báo (KB.DaKhaiBao) — người dùng xác nhận đã nộp lên cổng; giữ tới hết thời hạn lưu CF-25 rồi chỉ làm trống cột cá nhân (K50) |
| 4 | `Error` | Lỗi (KB.Loi) — xuất hoặc nộp lỗi (`ErrorCode`); chờ Thử lại (K48) hoặc về Chưa đủ khi dữ liệu thiếu lại |

### `EStayDeclarationExportResult` — kết quả của một lô xuất file khai báo (MOD-07, BR-M07-031; `tinyint`) ◐ tên enum và tên giá trị trong mã do AI đặt, SRS chỉ ghi nghĩa tiếng Việt và số; giá trị mới chỉ thêm ở cuối (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Creating` | Đang tạo — từ giao dịch A đến khi dựng xong file; khoá nút Tải file |
| 1 | `Succeeded` | Thành công — mọi hồ sơ của lô vào file |
| 2 | `PartiallySucceeded` | Thành công một phần — có ít nhất một hồ sơ vào file và ít nhất một hồ sơ Lỗi |
| 3 | `Failed` | Lỗi — không hồ sơ nào vào file hoặc lỗi dựng file; không có file, khoá nút Tải file |

### `EStayDeclarationErrorCode` — mã lỗi trên hồ sơ khai báo (MOD-07, BR-M07-027, BR-M07-030, BR-M07-038; `nvarchar(50)`, cột cho phép trống) ◐ tên enum và tên giá trị trong mã do AI đặt; giá trị lưu là chuỗi mã của SRS; giá trị mới chỉ thêm ở cuối (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Hồ sơ không ở Lỗi, hoặc đã Thử lại (mã lỗi giữ ở `Detail` của lịch sử) |
| `KHONG_DOC_DUOC_GIAY_TO` | `IdDocumentUnreadable` | Xuất file không đọc được số giấy tờ của khách (khách đã ẩn danh hoá hoặc VW-18 không trả số) |
| `LOI_TAO_FILE` | `FileBuildFailed` | Lỗi dựng hoặc ghi file của lô; mọi hồ sơ của lô còn Đã xuất chuyển sang Lỗi |
| `CONG_TU_CHOI` | `PortalRejected` | Người dùng báo cổng từ chối hoặc lỗi nộp ở M07-F03 (kèm thông điệp lỗi do người dùng nhập) |

### `EStayDeclarationTrigger` — nguyên nhân đổi trạng thái hồ sơ khai báo, ghi ở lịch sử (MOD-07, BR-M07-002; `nvarchar(50)`) ◐ tên enum và tên giá trị trong mã do AI đặt; giá trị lưu là chuỗi mã của SRS (mã sự kiện EV-xx hoặc tên thao tác); giá trị mới chỉ thêm ở cuối (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| `EV-03` | `RoomCheckedIn` | Phòng Check-in (MOD-06) — lập hồ sơ lần đầu hoặc làm mới (K43, K44) |
| `EV-04` | `RoomChanged` | Phòng được đổi (MOD-06) — làm mới |
| `EV-08` | `RoomCheckedOut` | Phòng Check-out (MOD-06) — làm mới |
| `EV-19` | `GuestAssigned` | Khách được gán hoặc gỡ khỏi phòng-đơn, hoặc đổi cờ Không có giấy tờ (MOD-06) — làm mới |
| `EV-20` | `ReservationEdited` | Đơn được sửa (MOD-06) — làm mới |
| `EV-24` | `GuestAnonymized` | Khách được ẩn danh hoá (MOD-03) — dọn dữ liệu cá nhân hoặc đánh dấu `ErasureRequestedAt` |
| `EV-25` | `CheckInReverted` | Check-in được hoàn tác (MOD-06) — đánh dấu lỗi thời hoặc ghi chú "Cần huỷ khai báo" |
| `EV-27` | `CheckOutReverted` | Check-out được hoàn tác (MOD-06) — phục hồi hồ sơ |
| `EV-28` | `CancelOrNoShowReverted` | Huỷ hoặc NoShow được hoàn tác (MOD-06) — làm mới |
| `EV-29` | `GuestIdDocChanged` | Giấy tờ khách được sửa (MOD-03) — làm mới theo `IdDocRevision` mới |
| `EV-30` | `GuestsMerged` | Khách được gộp (MOD-03) — đổi `CustomerId` sang khách giữ hoặc đánh dấu lỗi thời |
| `REFRESH` | `Refresh` | Lễ tân bấm Làm mới dữ liệu (M07-F01) |
| `EXPORT` | `Export` | Xuất file khai báo (K45, BR-M07-026) |
| `CONFIRM` | `Confirm` | Xác nhận đã khai báo (K46) |
| `REPORT_ERROR` | `ReportError` | Báo lỗi xuất hoặc gửi (K47) |
| `RETRY` | `Retry` | Thử lại sau lỗi (K48) |
| `REDECLARE` | `Redeclare` | Khai báo lại, lý do bắt buộc (K49) |
| `OBSOLETE` | `Obsolete` | Đánh dấu hồ sơ không còn dùng (BR-M07-010) |
| `RETENTION` | `Retention` | Tác vụ nền dọn dữ liệu cá nhân khi hết thời hạn lưu CF-25 (K50, BR-M07-067) |

### `EReferentType` — loại liên kết huỷ hoặc điều chỉnh của giao dịch (MOD-08, BR-M08-048, BR-M08-061, BR-M08-155; SRS DB Phần E `EReferentType`; `tinyint`, cột cho phép trống; thêm ở bản 0.4.9 theo CR-01); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Giao dịch thường, chưa có liên kết huỷ hay điều chỉnh (kể cả dữ liệu cũ) |
| 0 | `Cancel` | Giao dịch gốc đã bị huỷ: `ReferentId` trỏ giao dịch đảo dấu, `Page` 100. Dòng điều chỉnh một phần hoặc dòng đối ứng (Edit) bị huỷ cùng ngày cũng đổi sang giá trị này (D91) |
| 1 | `CreateCancel` | Giao dịch đảo dấu do huỷ sinh ra: `ReferentId` trỏ giao dịch gốc, `Page` 100; mỗi gốc tối đa một dòng (INV-25) |
| 2 | `Edit` | Dòng điều chỉnh một phần, dòng điều chỉnh của Điều chỉnh sau Check-out hoặc dòng đối ứng của Đảo dấu thanh toán: `ReferentId` trỏ giao dịch gốc |
| 3 | `Replace` | Giao dịch mới của Huỷ và ghi lại (M08-F04-REPLACE): `ReferentId` trỏ giao dịch cũ; giao dịch cũ đã huỷ cùng giữ giá trị này khi tự nó là giao dịch Replace |
| 4 | `Split` | «Chia cho các phòng»: phiếu bị chia và dòng đảo của nó, cùng `Page` 100, `ReferentId` trỏ nhau; hai dòng tổng bằng 0 và KHÔNG vào thu / chi. Các phần mới mang 3 `Replace`, `ReferentId` trỏ phiếu bị chia |

### `EPostMode` — chế độ ghi của dòng giao dịch (MOD-08, BR-M08-137; hợp đồng 0.4.2, CR-14; `tinyint`, cột cho phép trống, mặc định 0)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Đọc là `Normal` (bản ghi trước hợp đồng 0.4.2) |
| 0 | `Normal` | Dòng ghi bình thường: mọi dòng của M08-F02, M08-F03, M08-F06, phí huỷ phòng, đền bù và giao dịch mới của Huỷ và ghi lại |
| 1 | `Adjustment` | Dòng của Điều chỉnh sau Check-out hoặc sau đóng ngày (M08-F08): dòng điều chỉnh, dòng bổ sung, dòng đối ứng đảo dấu Payment, dòng cân |
| 2 | `Split` | Dòng do lệnh «Chia cho các phòng» sinh ra (dòng đảo và các phần); niêm phong ngày không đếm các dòng này |

### `EPartnerReceiptKind` — loại phiếu thu công nợ đối tác (MOD-08, BR-M08-128; `tinyint`, mặc định 0) ◐ tên giá trị trong mã do AI đặt, SRS chỉ ghi "0 là phiếu thu, 1 là phiếu đảo"

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Receipt` | Phiếu thu công nợ; `ReversesReceiptId` để trống |
| 1 | `Reversal` | Phiếu đảo: `Amount` bằng phiếu thu gốc, `ReversesReceiptId` trỏ phiếu thu bị đảo, `Note` là lý do bắt buộc |

### `EShiftStatus` — trạng thái ca làm việc (MOD-10, BR-M10-003, SM-05, luồng 3 CA.*; `tinyint`) ◐ tên enum và tên giá trị trong mã lấy theo SRS (`Open`, `Closed`, `PendingClose`); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Open` | Đang mở (CA.Mo) — chủ ca ghi giao dịch tiền mặt, khoản nộp két và chi tiền mặt; mặc định lúc Mở ca; còn là ca chưa đóng (vướng chỉ mục duy nhất BR-M10-004) |
| 1 | `Closed` | Đã đóng (CA.Dong) — trạng thái cuối, BẤT BIẾN (BR-M10-005, INV-01); lưu `ExpectedCash`, `CountedCash`, `Difference` |
| 2 | `PendingClose` | Chờ duyệt đóng (CA.ChoDuyet) — chênh lệch vượt ngưỡng CF-05, có một `ShiftCloseRequest` Pending; người thứ hai duyệt (sang Closed) hoặc từ chối / chủ ca rút (về Open); vẫn là ca chưa đóng |

### `EShiftCloseKind` — cách đóng ca (MOD-10, BR-M10-032, BR-M10-043; `tinyint`, cột cho phép trống: trống khi ca chưa đóng) ◐ tên enum và tên giá trị trong mã lấy theo SRS (`Normal`, `Forced`); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Ca chưa đóng (Open hoặc PendingClose) |
| 0 | `Normal` | Đóng thường: chủ ca đóng không cần duyệt, hoặc người thứ hai duyệt yêu cầu đóng (khi đó `ApprovedByUserId` có giá trị) |
| 1 | `Forced` | Đóng cưỡng bức: quản lý đóng ca Open của người khác quên đóng; `ForceReason` bắt buộc (BR-M10-039, BR-M10-043) |

### `EShiftCloseRequestStatus` — trạng thái yêu cầu đóng ca chờ duyệt (MOD-10, BR-M10-031, BR-M10-035, BR-M10-036; `tinyint`) ◐ tên enum và tên giá trị trong mã lấy theo SRS (`Pending`, `Approved`, `Rejected`, `Withdrawn`); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Pending` | Chờ duyệt — tối đa một yêu cầu Pending mỗi ca; ca ở PendingClose (CA.ChoDuyet) |
| 1 | `Approved` | Đã duyệt — người thứ hai khác chủ ca duyệt; ca sang Closed; `DecisionNote` là ghi chú duyệt |
| 2 | `Rejected` | Từ chối — người thứ hai từ chối; ca về Open; `DecisionNote` là lý do từ chối |
| 3 | `Withdrawn` | Đã rút — chủ ca rút yêu cầu; ca về Open; `DecisionNote` là lý do rút |

### `EShiftCashMovementType` — loại khoản tiền mặt trong ca (MOD-10, BR-M10-066, BR-M10-067; `tinyint`) ◐ tên enum lấy theo quy ước, tên giá trị trong mã lấy theo SRS (`NopKet`, `ChiTienMat`); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `NopKet` | Nộp két — tiền mặt đưa từ két sang két sắt hoặc về kế toán; có ô `Recipient` tuỳ chọn; không áp hạn mức CF-19; vào `TotalDrop` |
| 1 | `ChiTienMat` | Chi tiền mặt — tiền mặt chi ra kèm lý do; chỉ để đối soát tiền mặt, không tạo giao dịch; vào `TotalPayout` (trừ khoản Bị từ chối); chi vượt hạn mức CF-19 thì chờ người thứ hai xác nhận |

### `EShiftCashApprovalStatus` — trạng thái xác nhận khoản chi vượt hạn mức (MOD-10, BR-M10-079, BR-M10-080, BR-M10-081; `tinyint`, cột cho phép trống; chỉ khoản Chi) ◐ tên enum và tên giá trị trong mã lấy theo SRS (`Pending`, `Confirmed`, `Rejected`); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02); khác `EShiftStatus` (trạng thái ca)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Không cần xác nhận: khoản Nộp két, khoản Chi không vượt hạn mức hoặc khi CF-19 trống (KT.HieuLuc) |
| 0 | `Pending` | Chờ xác nhận (KT.ChoXacNhan) — khoản Chi vượt hạn mức; vẫn tính vào `TotalPayout`; còn khoản này thì chưa đóng được ca (BR-M10-075) |
| 1 | `Confirmed` | Đã xác nhận (KT.DaXacNhan) — người thứ hai khác người chi xác nhận; tính vào `TotalPayout` như khoản ghi thẳng |
| 2 | `Rejected` | Bị từ chối (KT.BiTuChoi) — trạng thái cuối, không huỷ được; KHÔNG tính vào `TotalPayout` và `ExpectedCash` (BR-M10-081) |

### `EStockMovementType` — loại dòng sổ kho (MOD-12, BR-M12-004; SRS DB Phần E `EStockMovementType`; `tinyint`); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Import` | Nhập kho: `Quantity` lớn hơn 0, cộng vào tồn. Sinh từ phiếu nhập kho (F03, có `StockReceiptId`), từ dòng đối ứng khi huỷ hoặc trả hàng (F05) và từ dòng Import của phiếu chuyển kho (F07, kho đích, có `TransferId`) |
| 1 | `Export` | Xuất kho: `Quantity` lưu số dương, trừ khi tính tồn. Sinh từ bán hàng ở Folio (F05, `ReferenceTransactionItemId` có giá trị), từ dòng Export của phiếu chuyển kho (F07, kho nguồn, có `TransferId`) và từ dòng đối ứng khi huỷ phiếu nhập kho (F03, có `StockReceiptId`) |
| 2 | `Adjustment` | Điều chỉnh kiểm kê: `Quantity` khác 0, có dấu (âm giảm tồn, dương tăng tồn); do phiếu kiểm kê sinh (F04, F06); `Note` bắt buộc |

### `EStockReceiptStatus` — trạng thái phiếu nhập kho (MOD-12, F-12-03; `tinyint`, mặc định 1) ◐ tên enum do AI đặt theo quy ước; giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 1 | `Posted` | Đã nhập (`PN.DaNhap`): mọi dòng đã vào kho; huỷ được một lần (K81) |
| 2 | `Cancelled` | Đã huỷ (`PN.DaHuy`): đã ghi dòng Export đối ứng cho từng dòng; trạng thái cuối, không có đường quay lại |

### `EStockCountStatus` — trạng thái phiếu kiểm kê (MOD-12, BR-M12-049, SM-10 hợp đồng; `tinyint`, mặc định 0) ◐ tên enum do AI đặt theo quy ước, SRS chỉ ghi cột `Status` và bốn giá trị; giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Draft` | Nháp (`KK.Nhap`): phiếu sửa được, thêm và bỏ dòng được, xoá được khi không có dòng Đã ghi, Khớp hoặc Bỏ qua (BR-M12-050). Xoá phiếu nháp (`KK.Bo`, K62) là xoá thật cả phiếu lẫn dòng, nên `KK.Bo` KHÔNG có giá trị trong cột `Status` |
| 1 | `PendingApproval` | Chờ duyệt (`KK.ChoDuyet`): đã gửi vì có dòng cần ghi vượt CF-21 (BR-M12-053); không ghi dòng kho nào cho tới khi duyệt; không sửa, không xoá (BR-M12-050) |
| 2 | `Posted` | Đã ghi (`KK.DaGhi`): mọi dòng Đã ghi, Khớp hoặc Bỏ qua; trạng thái cuối |
| 3 | `Rejected` | Từ chối (`KK.TuChoi`): người thứ hai từ chối, không ghi `StockMovement` nào; trạng thái cuối (đếm lại thì lập phiếu mới) |

### `EStockCountLineResult` — kết quả của một dòng phiếu kiểm kê (MOD-12, BR-M12-054, BR-M12-055, SM-10 hợp đồng 0.4.43; `tinyint`, mặc định 0) ◐ tên enum do AI đặt theo quy ước; SRS đặt tên giá trị và số (SM-10); là chi tiết của dòng, KHÔNG phải trạng thái của phiếu nên không có mã `KK.*`; giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `NotPosted` | Chưa ghi: dòng cần ghi, chưa chạy ghi hoặc lệch vượt giới hạn một dòng kho (BR-M12-076) |
| 1 | `Posted` | Đã ghi: lệch khác 0, đã sinh đúng một dòng Adjustment; `StockMovementId` có giá trị |
| 2 | `Matched` | Khớp: số đếm bằng tồn lúc ghi, không sinh dòng kho |
| 3 | `StockChanged` | Tồn đã đổi: tồn lúc ghi khác `ExpectedStock`, KHÔNG ghi; người dùng xem lại rồi Xác nhận tồn mới (BR-M12-055) |
| 4 | `Skipped` | Bỏ qua do sản phẩm không còn theo dõi kho (thêm ở cuối theo CR-02, hợp đồng 0.4.43); tính như Khớp khi xét trạng thái phiếu |

### `EComplaintSeverity` — mức độ khiếu nại (MOD-13, BR-M13-008, F01; `tinyint`) ◐ tên giá trị trong mã do AI đặt, SRS chỉ ghi nhãn tiếng Việt; bắt buộc, không có mặc định

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Low` | Thấp |
| 1 | `Medium` | Trung bình |
| 2 | `High` | Cao — đếm ở thẻ "trong đó mức Cao" của danh sách (BR-M13-047) |

### `EComplaintStatus` — trạng thái khiếu nại (MOD-13, BR-M13-007, SM-08, CR-02, CR-11; `tinyint`) giá trị 2 thêm ở cuối theo CR-02 nên thứ tự số khác thứ tự luồng (Open 0, InProgress 2, Resolved 1); mã trạng thái luồng KN.Mo, KN.DangXuLy, KN.DaXong; nhóm Chưa xử lý xong gồm Open và InProgress, nhóm Đã đóng gồm Resolved (giá trị chưa khai nhóm thì từ chối an toàn); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02), phải khai nhóm (CR-11) và sửa CHECK `CK_Complaint_Status`

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Open` | Mới ghi nhận (KN.Mo) — nhóm Chưa xử lý xong; đến InProgress khi có người phụ trách, đến Resolved khi ghi chú kết quả; khi thêm luôn là 0 |
| 1 | `Resolved` | Đã xử lý xong (KN.DaXong) — nhóm Đã đóng; có `ResolvedNote` và `ResolvedDate`; chỉ mở lại về Open (lý do bắt buộc), không xoá dòng (BR-M13-006) |
| 2 | `InProgress` | Đang xử lý (KN.DangXuLy) — nhóm Chưa xử lý xong; luôn có `AssignedUserId`; không có đường về Open |

### `EInvoiceType` — loại hoá đơn (MOD-09, BR-M09-029, F01; SRS DB Phần E `EInvoiceType`; `tinyint`, mặc định 0); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `GTGT` | Hoá đơn giá trị gia tăng (khấu trừ) — mặc định |
| 1 | `BanHang` | Hoá đơn bán hàng (bán hàng trực tiếp) |

### `EInvoiceStatus` — trạng thái hoá đơn điện tử (MOD-09, BR-M09-003, SM-02, luồng 5 mã HD.*, K37–K42; SRS DB Phần E `EInvoiceStatus`; `tinyint`, mặc định 0); nhóm theo CR-11: Còn hiệu lực gồm Signed, Issued, Adjusted (giữ khoá bill, INV-13); Không còn hiệu lực gồm Cancelled, Replaced (mở khoá bill); Draft không khoá bill (giá trị chưa khai nhóm thì từ chối an toàn); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02), phải khai nhóm (CR-11) và sửa CHECK `CK_EInvoice_Status` cùng các CHECK `CK_EInvoice_Draft`, `CK_EInvoice_Signed`, `CK_EInvoice_Issued`, `CK_EInvoice_Cancelled`

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Draft` | Nháp (HD.Draft) — chưa ký, chưa khoá bill, sửa được; ký (K39) sang Signed, xoá (K38) là xoá CỨNG nên sang HD.Bo (KHÔNG có giá trị lưu cho HD.Bo: dòng không còn, BR-M09-033) |
| 1 | `Signed` | Đã ký (HD.Signed) — nội dung bất biến, đã khoá bill (`IsLocked` true), chưa có `InvoiceNumber`; phát hành (K40) sang Issued, huỷ (K41) sang Cancelled; phát hành lỗi hoặc không rõ kết quả thì giữ Signed |
| 2 | `Issued` | Đã phát hành (HD.Issued) — nhà cung cấp đã cấp `InvoiceNumber`; còn khoá bill; huỷ (K42) sang Cancelled; phát hành hoá đơn điều chỉnh (K40) sang Adjusted, hoá đơn thay thế (K40) sang Replaced |
| 3 | `Cancelled` | Đã huỷ (HD.Cancelled) — trạng thái cuối, mở khoá bill; có `CancelledAt`, `CancelledBy`, `CancelReason`; đến từ Signed (K41) hoặc Issued (K42) |
| 4 | `Adjusted` | Đã điều chỉnh (HD.Adjusted) — hoá đơn gốc đã có ít nhất một hoá đơn điều chỉnh phát hành; còn khoá bill; Adjusted sang Adjusted khi phát hành thêm hoá đơn điều chỉnh (K40); không thay thế hay huỷ được |
| 5 | `Replaced` | Đã thay thế (HD.Replaced) — trạng thái cuối, hoá đơn gốc đã được hoá đơn thay thế phát hành; mở khoá bill (bill đi theo hoá đơn thay thế, BR-M09-065) |

### `EInvoiceRelationType` — loại quan hệ của hoá đơn với hoá đơn gốc (MOD-09, BR-M09-067, F03; SRS DB Phần E `EInvoiceRelationType`; `tinyint`, cột cho phép trống); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Hoá đơn thường, không có hoá đơn gốc (`RelatedInvoiceId` trống) |
| 0 | `Adjustment` | Hoá đơn điều chỉnh — chỉ thêm dòng lấy từ bill điều chỉnh, tổng có thể âm hoặc 0; khi phát hành hoá đơn gốc sang Adjusted |
| 1 | `Replacement` | Hoá đơn thay thế — nhận lại bill của hoá đơn gốc, tổng PHẢI lớn hơn 0; khi phát hành hoá đơn gốc sang Replaced |

### `ETaxRateType` — loại thuế suất trên hoá đơn (MOD-09, BR-M09-023, BR-M09-078, BR-M09-079, F05; SRS DB Phần E `ETaxRateType`; `tinyint`); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Percent0` | Thuế suất 0% (chịu thuế) — chỉ ánh xạ với mức `TaxRate` 0 |
| 1 | `Percent5` | Thuế suất 5% — chỉ ánh xạ với mức 5 |
| 2 | `Percent8` | Thuế suất 8% — chỉ ánh xạ với mức 8 |
| 3 | `Percent10` | Thuế suất 10% — chỉ ánh xạ với mức 10 |
| 4 | `KCT_KhongChiuThue` | Không chịu thuế — chỉ ánh xạ với mức 0 |
| 5 | `KKKNT_KhongKeKhai` | Không kê khai, không nộp thuế — chỉ ánh xạ với mức 0 |

### `EPaymentMethodType` — hình thức thanh toán ghi trên hoá đơn (MOD-09, BR-M09-029, BR-M09-147, F01; SRS DB Phần E `EPaymentMethodType`; `tinyint`, bắt buộc chọn, không có mặc định); giá trị kết hợp tiền mặt và chuyển khoản chưa có (OQ-M09-063); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `TienMat` | Tiền mặt |
| 1 | `ChuyenKhoan` | Chuyển khoản |

### `EInvoiceProviderLogAction` — hành động gọi nhà cung cấp ở nhật ký (MOD-09, BR-M09-013, BR-M09-134, F06; SRS DB Phần E `EInvoiceProviderLogAction`; `tinyint`); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Create` | Lệnh tạo nháp ở nhà cung cấp (bộ chuyển đổi hai bước) |
| 1 | `Sign` | Lệnh ký; lệnh một bước gộp tạo, ký và phát hành cũng ghi Sign (BR-M09-123) |
| 2 | `Send` | Lệnh gửi riêng |
| 3 | `Cancel` | Huỷ hoá đơn đã phát hành |
| 4 | `Adjust` | Phát hành hoá đơn điều chỉnh |
| 5 | `Replace` | Phát hành hoá đơn thay thế |
| 6 | `Query` | Tra cứu (đối soát) |
| 7 | `PreviewDraft` | Xem trước hoá đơn nháp — chỉ dòng tóm tắt, `RequestPayload` trống, không có nội dung file (BR-M09-134) |
| 8 | `ViewIssued` | Xem hoá đơn đã phát hành — chỉ dòng tóm tắt, `RequestPayload` trống, không có nội dung file (BR-M09-134) |

### `EInvoiceBuyerSourceType` — nguồn người mua của hoá đơn (MOD-09, BR-M09-025, BR-M09-026, BR-M09-027, F01; `tinyint`, mặc định 0) ◐ tên enum và tên giá trị trong mã do AI đặt, SRS chỉ ghi nghĩa tiếng Việt và số; giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Manual` | Nhập tay (kể cả giá trị điền sẵn từ thông tin khách của bill, BR-M09-096) — `BuyerSourceId` trống |
| 1 | `Partner` | Đối tác (MOD-03, VW-09) — `BuyerSourceId` là mã `Partner`; bắt buộc có mã số thuế và địa chỉ (BR-M09-143) |
| 2 | `Customer` | Khách cá nhân (MOD-03, VW-09) — `BuyerSourceId` là mã `Customer`; nháp bị EV-24 che khi khách ẩn danh hoá (BR-M09-038) |

### `EInvoiceBuyerIdType` — loại giấy tờ của người mua (MOD-09, BR-M09-129, F01; `tinyint`, cột cho phép trống; giá trị bắt đầu từ 1 theo SRS, không có giá trị 0) ◐ tên enum do AI đặt, tên giá trị `CitizenId`, `Passport` lấy theo SRS; giá trị mới chỉ thêm ở cuối, không đổi số (CR-02). KHÁC `EIdentificationType` của khách (MOD-03): ánh xạ hai chiều ở BR-M09-129

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Chưa khai loại giấy tờ; số giấy tờ (nếu có) không gửi nhà cung cấp |
| 1 | `CitizenId` | Căn cước hoặc CCCD — `BuyerIdCard` tối đa 12 ký tự (BR-M09-129) |
| 2 | `Passport` | Hộ chiếu — `BuyerIdCard` tối đa 20 ký tự |

### `EInvoiceEnvironment` — nhãn môi trường của cấu hình nhà cung cấp và của hoá đơn (MOD-09, BR-M09-117, D81, HD-4, F04; `tinyint`, cột cho phép trống: dòng cấu hình có nhãn trống được coi là Thử; hoá đơn trống khi chưa phát hành lần nào) ◐ tên enum do AI đặt, tên giá trị `Thu`, `That` lấy theo SRS; giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Thu` | Thử — hoá đơn phát hành lúc này đi vào môi trường thử của nhà cung cấp, không phải hoá đơn thật; màn hình hiện thanh cảnh báo đỏ |
| 1 | `That` | Thật |

### `ENotificationLogStatus` — kết quả của một dòng nhật ký gửi thông báo (MOD-14, BR-M14-052, BR-M14-086; `tinyint`) ◐ tên enum và tên giá trị trong mã lấy theo SRS (`DB_CoSoDuLieu.md` Phần E ghi `ENotificationLogStatus`); Pending (0) giữ số nhưng KHÔNG được ghi (dòng không sửa được sau khi ghi) nên CHECK `CK_NotificationLog_Status` chỉ nhận 1 đến 4; Skipped (3) và Bounced (4) là giá trị mới thêm ở cuối (CR-02, CR-11); đây là KẾT QUẢ của dòng, không phải trạng thái chuyển của luồng (luồng chỉ có `TB.DaGhi`, A-50)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Pending` | Đang chờ — giữ số của enum cũ nhưng KHÔNG BAO GIỜ ghi vào nhật ký (BR-M14-052, OQ-M14-007) |
| 1 | `Sent` | Đã gửi — nhà cung cấp nhận (Email, SMS) hoặc cảnh báo đã tạo (Internal); có `SentDate` với Email và SMS; `ReasonCode` trống |
| 2 | `Failed` | Gửi lỗi — nhà cung cấp lỗi hoặc quá hạn (`NHA_CUNG_CAP_LOI`) hoặc không đọc được dữ liệu để dựng nội dung (`KHONG_DOC_DUOC_DU_LIEU`); Email và SMS tự thử lại theo `RetryCount` (BR-M14-084) và gửi lại bằng tay (BR-M14-085) |
| 3 | `Skipped` | Bỏ qua — không gửi vì một trong 12 lý do Skipped của `ENotificationReasonCode`; `Channel` và `TemplateId` trống được; `RecipientAddress` luôn trống |
| 4 | `Bounced` | Thư trả lại — nhà cung cấp báo thư không tới (`THU_TRA_LAI`, BR-M14-086); ghi dòng MỚI nối `PreviousLogId` tới dòng Sent, không sửa dòng Sent |

### `ENotificationTriggerCode` — loại thông báo (MOD-14, BR-M14-005, bảng "Danh mục loại thông báo" ở `01_quy-tac-chung.md`; `nvarchar(50)`) ◐ tên enum và tên giá trị trong mã do AI đặt (SRS ghi "TriggerCode (thay `ENotificationEventType`)", không đặt tên enum; bảy tên giá trị đầu lấy từ giá trị cũ của `ENotificationEventType`); giá trị lưu là chuỗi mã của SRS, không có số; giá trị mới chỉ thêm ở cuối (CR-02) kèm nhóm, kênh cho phép, người nhận, nguồn kích hoạt (CR-11) và nới CHECK `CK_NotificationTemplate_TriggerCode`, `CK_NotificationLog_TriggerCode` bằng script migration; `NotificationRule.TriggerCode` KHÔNG có CHECK miền vì dòng đăng ký loại mốc của module khác (BR-M14-068) dùng chuỗi ngoài danh sách

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| `EV-01` | `BookingConfirmed` | Đặt phòng thành công (nhóm Giao dịch; Email, SMS; người đặt của đơn; sự kiện EV-01 của MOD-06) |
| `CHECKIN_REMINDER` | `CheckInReminder` | Nhắc trước ngày Check-in (nhóm Nhắc và tiếp thị; Email, SMS; người đặt; loại mốc của EV-17; `LeadOffset` là số ngày) |
| `EV-03` | `WelcomeCheckIn` | Chào mừng khi Check-in (nhóm Nhắc và tiếp thị; Email, SMS; từng khách trong phòng-đơn, hoặc người đặt khi gộp lô từ `GroupThreshold` phòng-đơn; sự kiện EV-03 của MOD-06) |
| `CHECKOUT_REMINDER` | `CheckOutReminder` | Nhắc trước giờ Check-out (nhóm Nhắc và tiếp thị; Email, SMS; người đặt; loại mốc của EV-17; `LeadOffset` là số phút) |
| `EV-12` | `InvoiceIssued` | Hoá đơn điện tử đã phát hành (nhóm Giao dịch; chỉ Email; người mua; sự kiện EV-12 của MOD-09) |
| `EV-09` | `ReservationCancelled` | Phòng-đơn bị huỷ hoặc không đến (nhóm Giao dịch; Email, SMS; người đặt; một thông báo cho mỗi lần thao tác huỷ hoặc mỗi lô; gom cả Cancel và NoShow; sự kiện EV-09 của MOD-06) |
| `BIRTHDAY_GREETING` | `BirthdayGreeting` | Chúc mừng sinh nhật, tuỳ chọn (nhóm Nhắc và tiếp thị; Email, SMS; khách có sinh nhật đang ở khách sạn; loại mốc của EV-17; `LeadOffset` là số ngày) |
| `EV-13` | `StockNegativeAlert` | Cảnh báo tồn kho âm (nhóm Vận hành; chỉ Internal; sự kiện EV-13 của MOD-12) — mới của bản 0.4.0 |
| `EV-23` | `NightAuditFailedAlert` | Cảnh báo đóng ngày lỗi (nhóm Vận hành; chỉ Internal; sự kiện EV-23 của MOD-11) — mới của bản 0.4.0 |
| `EV-20` | `ReservationChanged` | Đơn đã thay đổi (nhóm Giao dịch; chỉ Email; người đặt; mặc định tắt; sự kiện EV-20 của MOD-06) — mới của bản 0.4.0 |
| `EV-14` | `ShiftDifferenceAlert` | Cảnh báo ca đóng có chênh lệch (nhóm Vận hành; chỉ Internal; sự kiện EV-14 của MOD-10) — mới của bản 0.4.0 |
| `HOLD_UNTIL` | `HoldUntilAlert` | Nhắc hạn giữ phòng (nhóm Vận hành; chỉ Internal; loại mốc của EV-17; `LeadOffset` là số phút) — mới của bản 0.4.0 |
| `EV-10` | `NightAuditWarningAlert` | Cảnh báo đóng ngày có cảnh báo (nhóm Vận hành; chỉ Internal; sự kiện EV-10 của MOD-11; dòng nhật ký có `IsHighAlert` khi `HighWarningCount` lớn hơn 0) — mới của bản 0.6 |
| `EV-32` | `ChannelNoRoomAlert` | Cảnh báo đơn kênh bán hết phòng (nhóm Vận hành; chỉ Internal; sự kiện EV-32 của MOD-16 khi lý do là `HET_PHONG`) — mới của bản 0.7 |

### `ENotificationReasonCode` — lý do của dòng nhật ký Failed, Skipped hoặc Bounced (MOD-14, BR-M14-055; `nvarchar(50)`, cột cho phép trống: Sent luôn trống) ◐ tên enum và tên giá trị trong mã do AI đặt (SRS ghi "`ReasonCode`", không đặt tên enum); giá trị lưu là chuỗi mã của SRS, không có số; giá trị mới chỉ thêm ở cuối (CR-02) và nới CHECK `CK_NotificationLog_ReasonCode` bằng script migration

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| `KHONG_CO_QUY_TAC` | `NoRule` | Skipped — không có quy tắc hoạt động cho loại thông báo (CF-03); `Channel` và `TemplateId` luôn trống |
| `KHONG_CO_NHA_CUNG_CAP` | `NoProvider` | Skipped — không có cấu hình nhà cung cấp đang hoạt động cho khách sạn và kênh (CF-03) |
| `KHONG_CO_BO_CHUYEN_DOI` | `NoAdapter` | Skipped — `ProviderCode` chưa có bộ chuyển đổi (BR-M14-041) |
| `MAU_KHONG_HOAT_DONG` | `TemplateInactive` | Skipped — mẫu không hoạt động hoặc không còn (BR-M14-014) |
| `KHONG_CO_NGUOI_NHAN` | `NoRecipient` | Skipped — không xác định được người nhận |
| `KHONG_CO_DIA_CHI` | `NoAddress` | Skipped — địa chỉ trống hoặc sai dạng (BR-M14-100) |
| `KHONG_DONG_Y` | `NoConsent` | Skipped — khách không đồng ý kênh này, hoặc không có hồ sơ khách để có đồng ý, với nhóm Nhắc và tiếp thị |
| `DA_AN_DANH` | `Anonymized` | Skipped — khách đã ẩn danh hoá |
| `DA_DOI_TRANG_THAI` | `StateChanged` | Skipped — đối tượng đã đổi trạng thái từ lúc tới mốc (BR-M14-098) |
| `NHA_CUNG_CAP_LOI` | `ProviderError` | Failed — nhà cung cấp lỗi hoặc quá thời gian chờ `ProviderTimeoutSeconds` (BR-M14-051) |
| `KHONG_DOC_DUOC_DU_LIEU` | `DataUnreadable` | Failed — không đọc được dữ liệu để dựng nội dung (BR-M14-050); với kênh Internal hiện ở M14-F06 là "Lỗi dựng nội dung" (BR-M14-104) |
| `THU_TRA_LAI` | `Bounced` | Bounced — nhà cung cấp báo thư trả lại (BR-M14-086); mới của bản 0.4.0 |
| `QUA_HAN` | `Expired` | Skipped — đã quá hạn gửi: quá ngày mục tiêu hoặc quá giờ chuẩn trả phòng (BR-M14-098); mới của bản 0.9 |
| `DON_KENH_BAN` | `ChannelOrder` | Skipped — đơn kênh bán khi `SendChannelOrderNotices` tắt (BR-M14-105); mới của bản 0.9 |
| `DON_TAM_GIU` | `HeldOrder` | Skipped — EV-01 của đơn tạm giữ (BR-M14-035); mới của bản 0.16 (hợp đồng 0.4.47) |
| `KHONG_RO_KET_QUA` | `SubmissionUnknown` | Failed — lõi gửi tin trả `SubmissionUnknown` (không rõ đã gửi chưa) ⇒ KHÔNG tự thử lại (tránh gửi trùng), gửi lại tay được; thêm 2026-12-03 (A-147, CR-02) |
| `CHUA_CAU_HINH_TUYEN` | `RouteNotConfigured` | Skipped — lõi trả `route_not_configured` (chưa có tuyến gửi cho mục đích `pms.notification`); thêm 2026-12-03 (A-147, CR-02) |

### `EChannelChangeStatus` — trạng thái dòng hàng đợi đẩy kênh bán (MOD-16, SM-11; `tinyint`, mặc định 0)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Pending` | Chờ đẩy |
| 1 | `InProgress` | Job đang xử lý, có hạn thuê `LeaseUntil` |
| 2 | `Done` | Đã đẩy, hoặc số trên kênh đã khớp |
| 3 | `Failed` | Kênh từ chối hoặc hết số lần thử |
| 4 | `Skipped` | Bỏ qua |

### `EChannelMode` — chế độ của kết nối kênh bán (`tinyint`, mặc định 0)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Test` | Chạy thử: chỉ đọc từ Hotel Link, không đẩy số phòng, không tạo đặt phòng |
| 1 | `Live` | Chạy thật |

### `EChannelOrderStatus` — trạng thái đơn kênh trong hộp thư (`tinyint`, mặc định 0)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Pending` | Vừa nhận, chờ áp (vài giây) |
| 1 | `Applied` | Đã vào đặt phòng |
| 2 | `NeedAction` | Cần xử lý: vướng nghiệp vụ, chờ người |
| 3 | `Failed` | Lỗi hệ thống, đã hết số lần tự thử lại |
| 4 | `Handled` | Đã xử lý tay |
| 5 | `TestOnly` | Nhận lúc Chạy thử, không áp |
| 6 | `Ignored` | Bỏ qua, có lý do |
| 7 | `Superseded` | Đã có phiên bản mới hơn thay, không áp |

### `EChannelNotificationType` — loại thông báo của đơn kênh (`tinyint`)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 1 | `New` | Đơn mới |
| 2 | `Modified` | Sửa |
| 3 | `Cancelled` | Huỷ |

### `EChannelReceivedVia` — cách nhận đơn (`tinyint`)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 1 | `Webhook` | Hotel Link gọi webhook nên PMS kéo ngay |
| 2 | `Schedule` | Kéo theo lịch |
| 3 | `Manual` | Người dùng bấm Kéo ngay |

### `EChannelAckState` — đã báo «đã nhận» cho Hotel Link chưa (`tinyint`, mặc định 0)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Waiting` | Chờ báo (tự báo lại ở lượt kéo sau) |
| 1 | `Acked` | Đã báo |
| 2 | `NotNeeded` | Không báo (đơn Chạy thử) |

### `EChannelSyncOp` — việc ghi ở nhật ký Hotel Link (`tinyint`)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 1 | `Push` | Đẩy phòng trống |
| 2 | `Receive` | Nhận đơn |
| 3 | `Ack` | Báo đã nhận |
| 4 | `Catalog` | Lấy loại phòng / kiểm tra kết nối |

### `EChannelSyncResult` — kết quả ở nhật ký Hotel Link (`tinyint`)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 1 | `Success` | Thành công |
| 2 | `Failed` | Lỗi |
| 3 | `Test` | Chạy thử, không gửi |
