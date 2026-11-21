# Enum — giá trị và ý nghĩa (tên trong tài liệu ↔ tên trong mã)

> **Mục đích:** một chỗ tra giá trị enum của hệ thống nghiệp vụ. Viết **bằng tay** khi chốt dữ liệu (2026-11-20 khởi tạo).
> **Tên khác nhau giữa tài liệu và mã là CHỦ ĐỊNH** (theo luật đặt tên enum của khung): cột 1 là tên trong tài liệu, cột 2 là tên trong mã. Cột 1 PHẢI nằm trong dấu `` ` `` và bắt đầu bằng chữ `E` — `check-features.mjs` đối chiếu tên enum ở mục `enums:` của từng chức năng với cột này.

| Tên trong tài liệu | Tên trong mã | Cột dùng | Số giá trị | Đối chiếu |
|---|---|---|---|---|
| `EAdvancedNoteType` | `EAdvancedNoteType` | `AdvancedNote.Type` | 2 (cột cho phép trống) | — (chưa có mã) |
| `EZoneType` | `EZoneType` | `Zone.Type` | 4 | — (chưa có mã) |
| `EServiceNature` | `EServiceNature` | `ServiceType.Nature`, `Transaction.Nature` | 2 | — (chưa có mã) |
| `EPaymentKind` | `EPaymentKind` | `ServiceType.PaymentKind`, `Transaction.PaymentKind` | 4 | — (chưa có mã) |
| `EBillType` | `EBillType` | `Service.BillType`, `Transaction.BillType` | 2 | — (chưa có mã) |
| `ERoomBlockType` | `ERoomBlockType` | `RoomBlock.Type` | 2 | — (chưa có mã) |
| `EHousekeepingStatus` | `EHousekeepingStatus` | `Room.HousekeepingStatus` | 5 | — (chưa có mã) |
| `ETaxServiceChargeType` | `ETaxServiceChargeType` | `TaxAndServiceCharge.Type` | 2 | — (chưa có mã) |
| `EBindingCode` | `EBindingCode` | `HotelServiceBinding.BindingCode`, `Transaction.BindingCode` | 6 | — (chưa có mã) |
| `EBatchStatus` | `EBatchStatus` | BatchOperation.Status | 5 | — (chưa có mã) |
| `EBatchItemResult` | `EBatchItemResult` | BatchOperationItem.Result | 4 | — (chưa có mã) |
| `EProcessLogAction` | `EProcessLogAction` | cột "Hành động nhật ký" của §3 ở 16_NEW_BusinessFlow.md | 67 | — (chưa có mã) |
| `ESex` | `ESex` | `Customer.Sex` | 3 | — (chưa có mã) |
| `EIdentificationType` | `EIdentificationType` | `Customer.IdentificationType`, `StayDeclaration.IdentificationType` | 5 (cột cho phép trống) | — (chưa có mã) |
| `EConsentSource` | `EConsentSource` | `CustomerChannelConsent.ConsentSource` | 3 (cột cho phép trống) | — (chưa có mã) |
| `ENotificationChannel` | `ENotificationChannel` | `CustomerChannelConsent.Channel` (MOD-03), `NotificationTemplate.Channel` (MOD-14) | 3 | — (chưa có mã) |
| `EHourTierMode` | `EHourTierMode` | `TicketPriceHourSetting.HourTierMode` | 2 | — (chưa có mã) |
| `ETicketPriceEALCheckInItemType` | `ETicketPriceEALCheckInItemType` | `TicketPriceEALCheckInItem.Type` | 2 | — (chưa có mã) |
| `ENightAuditAction` | `ENightAuditAction` | `NightAuditLog.Action` | 3 | — (chưa có mã) |
| `EReservationRoomStatus` | `EReservationRoomStatus` | `Reservation.Status`, `ReservationRoom.Status`, `ReservationRoomPrice.Status` | 5 | — (chưa có mã) |
| `ERentalType` | `ERentalType` | `Reservation.RentalType`, `ReservationRoom.RentalType` | 2 | — (chưa có mã) |
| `EStayDeclarationStatus` | `EStayDeclarationStatus` | `StayDeclaration.Status`, `StayDeclarationHistory.FromStatus` (cột cho phép trống), `StayDeclarationHistory.ToStatus` | 5 | — (chưa có mã) |
| `EStayDeclarationExportResult` | `EStayDeclarationExportResult` | `StayDeclarationExport.Result` | 4 | — (chưa có mã) |
| `EStayDeclarationErrorCode` | `EStayDeclarationErrorCode` | `StayDeclaration.ErrorCode` | 3 (cột cho phép trống) | — (chưa có mã) |
| `EStayDeclarationTrigger` | `EStayDeclarationTrigger` | `StayDeclarationHistory.Trigger` | 19 | — (chưa có mã) |
| `EReferentType` | `EReferentType` | `Transaction.ReferentType` | 4 (cột cho phép trống) | — (chưa có mã) |
| `EPostMode` | `EPostMode` | `Transaction.PostMode` | 2 (cột cho phép trống) | — (chưa có mã) |
| `EPartnerReceiptKind` | `EPartnerReceiptKind` | `PartnerReceipt.Kind` | 2 | — (chưa có mã) |

<!-- Mỗi enum thêm một dòng ở bảng trên, ví dụ:
| `EOrderStatus` | `EOrderStatus` | `Order.Status` | 4 | — (chưa có mã) |
rồi một mục chi tiết dưới đây (giá trị — tên — nghĩa).
-->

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
| 17 | ReplaceTransaction | K18 — Huỷ và ghi lại giao dịch |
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
| 50 | ReceiveStock | K57 — Nhập kho vào một kho (ghi dòng Import) |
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

### `EPostMode` — chế độ ghi của dòng giao dịch (MOD-08, BR-M08-137; hợp đồng 0.4.2, CR-14; `tinyint`, cột cho phép trống, mặc định 0)

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| (trống) | — | Đọc là `Normal` (bản ghi trước hợp đồng 0.4.2) |
| 0 | `Normal` | Dòng ghi bình thường: mọi dòng của M08-F02, M08-F03, M08-F06, phí huỷ phòng, đền bù và giao dịch mới của Huỷ và ghi lại |
| 1 | `Adjustment` | Dòng của Điều chỉnh sau Check-out hoặc sau đóng ngày (M08-F08): dòng điều chỉnh, dòng bổ sung, dòng đối ứng đảo dấu Payment, dòng cân |

### `EPartnerReceiptKind` — loại phiếu thu công nợ đối tác (MOD-08, BR-M08-128; `tinyint`, mặc định 0) ◐ tên giá trị trong mã do AI đặt, SRS chỉ ghi "0 là phiếu thu, 1 là phiếu đảo"

| Giá trị | Tên trong mã | Ý nghĩa |
|---|---|---|
| 0 | `Receipt` | Phiếu thu công nợ; `ReversesReceiptId` để trống |
| 1 | `Reversal` | Phiếu đảo: `Amount` bằng phiếu thu gốc, `ReversesReceiptId` trỏ phiếu thu bị đảo, `Note` là lý do bắt buộc |
