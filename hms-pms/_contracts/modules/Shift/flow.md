# Flow — Shift (K26 `OpenShift` · K27 `CloseShift` · K28 `WithdrawClose` · K29 `ApproveShift` · K30 `RejectShift` · K31 `ForceCloseShift`; F-10-01…04)

Nguồn: F-10-01…04 «Luồng chính» + R-10-01-18…21, R-10-02-32…34, R-10-03-7, R-10-04-17. Trạng thái ca (`Shift.Status`): `CA.Mo` 0 · `CA.Dong` 1 · `CA.ChoDuyet` 2.

## Máy trạng thái

```
(—) --Open--> CA.Mo --Close (|chênh lệch| ≤ ngưỡng)--> CA.Dong          [EV-14]
CA.Mo --Close (|chênh lệch| > ngưỡng)--> CA.ChoDuyet (ShiftCloseRequest Pending)
CA.ChoDuyet --Approve (người thứ hai)--> CA.Dong                         [EV-14]
CA.ChoDuyet --Reject (người thứ hai) / WithdrawClose (chủ ca)--> CA.Mo
CA.Mo --ForceClose (quản lý, người khác)--> CA.Dong (CloseKind 1)        [EV-14]
CA.Dong: bất biến.   CA.ChoDuyet KHÔNG đóng cưỡng bức được.
```

## Khung chung của mọi lệnh ghi (TX-14)

1. Hình dạng `RequestId` → tra `CommandRequest`: `OK` ⇒ trả kết quả cũ (`ERR-DUP`); `ERR-STATE` ⇒ đúng câu cũ.
2. Kiểm đầu vào độc lập giao diện (số tiền, độ dài lý do) — sai ⇒ lỗi theo ô, không lấy khoá, không lưu.
3. Thời hạn khoá = `Hotel.GateRunTimeoutSeconds` (mặc định 60) + 5 giây.
4. Giao dịch `ReadCommitted`: (1) khoá CHIA SẺ hàng `TimeSystem` → (2) khoá ĐỘC QUYỀN hàng `Shift` (Mở ca khi CF-44 bật: mọi ca khách sạn) → kiểm → ghi → nhật ký → `CommandRequest`. Quá hạn khoá ⇒ `ERR-BUSY` (không lưu). Lõi từ chối nhật ký ⇒ lùi cả lượt.
5. `ERR-STATE` lưu `CommandRequest` ở giao dịch RIÊNG sau khi giao dịch chính kết thúc không ghi gì.

## Open (K26)
_Ngày hệ thống (decisions #43):_ Mở ca và đóng ca đọc VW-01 (`ITimeSystemView`, không khoá) và chép ngày vào `Shift.BusinessDate` / `Shift.ClosedBusinessDate` CHỈ để hiển thị «ngày hệ thống + giờ»; KHÔNG so, KHÔNG chặn (R-10-01-4 vẫn «không ERR-DAY»); khách sạn chưa có ngày hệ thống ⇒ để trống.
Kiểm `OpeningCash` → khoá chia sẻ `TimeSystem` → (CF-44) khoá mọi ca → còn ca chưa đóng của mình? `ALREADY_OPEN` → (CF-44) ca chưa đóng của người khác? `SHARED_DRAWER_BUSY` → số bàn giao (CF-44 tắt: ca Closed gần nhất của CHÍNH mình; bật: của khách sạn) → khác số bàn giao ⇒ cần `OpeningReason` → ca định nghĩa cùng khách sạn và đang dùng → INSERT `Shift` (Status 0, `SuggestedOpeningCash`) → nhật ký `OpenShift`. Hai lệnh cùng lúc: chỉ mục `UX_Shift_HotelId_UserId_Open` ⇒ lệnh thua nhận `ERR-STATE`.

## EditOpening
_Ngày hệ thống (decisions #45):_ dòng `ShiftOpeningEdit` chép thêm `BusinessDate` (VW-01) CHỈ để hiển thị; khách sạn chưa có ngày hệ thống ⇒ trống.
Khoá `Shift` → ca còn `Open`? (không ⇒ `ERR-STATE`) → số mới ≠ số cũ → UPDATE `OpeningCash` + INSERT đúng MỘT `ShiftOpeningEdit` → nhật ký số cũ → mới + lý do.

## GetCloseSheet (phiếu đóng ca của chủ ca) — decisions #39
Chỉ đọc, quyền Close: ca chưa đóng của mình còn `Open` → tính thu / hoàn / nộp / chi (kèm số dòng từng khoản, decisions #52) / tiền mặt phải có trong két + ngưỡng CF-05. Không ghi dấu đếm, không nhật ký. Màn của chủ ca gọi mỗi lần nạp ca đang mở (vào trang, làm mới, sau mỗi thay đổi khoản / tiền đầu ca) và khi bấm «Đóng ca» (decisions #40); lệnh Close gửi lại số này ở `ExpectedCashSeen`. Ngày giờ (decisions #43, thay #42): mọi dòng trả `DateSystem` (ngày hệ thống) cạnh `CreatedDate` (giờ thật) — thu / hoàn từ `Transaction.DateSystem`, nộp két / chi từ `ShiftCashMovement.BusinessDate` (trống với khoản cũ). Màn hiện «ngày hệ thống + giờ trong ngày».

## GetCashLines (chi tiết một khoản của «Tiền trong ca») — decisions #41, #52
Chỉ đọc, quyền Close: ca chưa đóng của mình còn `Open` (không có ⇒ «Bạn chưa mở ca»; chờ duyệt ⇒ từ chối) → `Kind` 0…3 và ô lọc hợp lệ (chữ ≤ 100, số tiền 0…CashMax; sai ⇒ «Bộ lọc không hợp lệ») → thu / hoàn: giao dịch của ca qua `ITransactionCashReader.ListCashLinesAsync` (cùng điều kiện với `AggregateAsync`) nối trái `Reservation` + `Room` cùng khách sạn (mã đặt phòng, người đặt, số phòng); nộp két / chi: khoản qua `ShiftMovementTotals.Drop / Payout` (cùng luật với tổng) → lọc theo cột (bỏ hoa thường + dấu: `AccentInsensitiveFilter`) → sắp time / who / amount (cùng giá trị theo mã dòng) → trang (10, tối đa 50) kèm số dòng + tổng khớp lọc và của cả khoản. Màn gọi khi mở hộp «Chi tiết», đổi thẻ / lọc / sắp / trang; không ghi, không nhật ký.

## ViewDifference (màn chủ ca không còn gọi, #39) · ForceViewDifference (bước một K31)
Khoá `Shift` → `Open`? → không còn khoản chi chờ xác nhận → (chủ ca) CF-20: `FirstCountedCash` đã có và `RecountCount ≥ N` ⇒ `RECOUNT_LIMIT` (trừ lượt miễn `RejectedCloseRequestId`) → tính `TotalCashIn/Out`, `TotalDrop/Payout`, `ExpectedCash`, `Difference` → (chủ ca) ghi dấu đếm; (quản lý) KHÔNG ghi vào ca → nhật ký → lưu kết quả theo `RequestId`. Chủ ca nhận thêm `DifferenceThreshold` (ngưỡng CF-05 đang dùng, D3 — decisions #32); quản lý (Force) không nhận.

## Close (K27)
_Ngày hệ thống (decisions #45):_ nhánh chờ duyệt chép `ShiftCloseRequest.BusinessDate`; lần đếm đầu chép `Shift.FirstCountedBusinessDate` (cũng ở `ViewDifference`); Approve / Reject / WithdrawClose chép `ShiftCloseRequest.DecidedBusinessDate`. Chỉ để hiển thị — không so, không chặn; mốc «sau lần đếm đầu» vẫn so giờ thật.
Khoá `Shift` → `Open`? → khoản chi chờ? → tính lại `ExpectedCash`: khác `ExpectedCashSeen` ⇒ `ERR-STATE` (`EXPECTED_CASH_DOI`, lưu thêm `ShiftId` + `CountedCash`) (không đòi Xem trước, decisions #39) → `Difference` ≠ 0 mà thiếu lý do ⇒ lỗi ô → so ngưỡng CF-05:
- ≤ ngưỡng (hoặc không ngưỡng): ca → Closed (`CloseKind` 0, `ThresholdAtClose(Set)`), EV-14, nhật ký `CloseShift`.
- > ngưỡng: INSERT `ShiftCloseRequest` Pending + ca → `CA.ChoDuyet` (ghi `FirstCountedCash` / `FirstCountedAt` nếu còn trống), KHÔNG EV-14.

## WithdrawClose (K28) · Approve (K29) · Reject (K30)
Khoá `Shift` → ca còn `CA.ChoDuyet` và yêu cầu còn Pending (không ⇒ `ERR-STATE`). Approve/Reject: người quyết định ≠ chủ ca (`SAME_USER`). Approve tính lại `ExpectedCash` và so với yêu cầu (khác ⇒ `ERR-STATE`, yêu cầu giữ Pending) rồi đóng ca (`ClosedBy = ApprovedBy`, `ThresholdAtClose = ThresholdAtRequest`) + EV-14. Reject / Withdraw: yêu cầu → Rejected / Withdrawn, ca → `CA.Mo`.

## ForceClose (K31)
Ca của NGƯỜI KHÁC, `Open` (`OWN_SHIFT_BLOCKED` · `PENDING_CLOSE_BLOCKED` · `ERR-STATE`) → khoản chi chờ? → so `ExpectedCashSeen` → đóng ngay (không CF-05, không người duyệt): `CloseKind` 1, `ForceReason`, `DifferenceReason` = lý do khi chênh lệch ≠ 0, `FirstCountedCash` chỉ khi còn trống → EV-14.

## SaveSetting (F-10-06) — KHÔNG TX-14
Kiểm năm giá trị → tra `RequestId` → so `ExpectedUpdatedDate` (lệch ⇒ `ERR-STATE`) → tạo dòng (`UpdatedDate` = `CreatedDate`) hoặc cập nhật cả năm giá trị → y nguyên ⇒ OK không nhật ký → nhật ký một dòng mỗi trường.

## Đọc: «Tra cứu ca» (SearchPaged · Count · SearchUsers) — decisions #32 (D1, D6), #54, #58
Điều kiện = bộ lọc theo cột + «Bộ lọc nâng cao» (chỉ Id, OpenedAt, ClosedAt, Status, OpeningCash, RecountCount; trường khác ⇒ HTTP 400) VÀ chủ ca / «Chưa đóng» VÀ (ca chưa đóng HOẶC `COALESCE(BusinessDate, OpenedAt)` trong khoảng ngày — ngày hệ thống lúc mở ca, ca cũ chưa có thì ngày thật; decisions #44; mở đúng một ca bằng `Id` thì bỏ khoảng ngày). Sắp: chưa đóng trước, rồi cột người dùng chọn (mặc định `OpenedAt` giảm dần), `Id` giảm dần. `Count` dùng cùng điều kiện, bỏ trạng thái. Cột «Mở ca» / «Đóng ca» hiện ngày hệ thống + giờ (`systemAt`); khoảng lọc mặc định kết thúc ở Ngày HT của thanh trên cùng (chưa nạp xong ⇒ ngày máy). «Bộ lọc nâng cao» theo `OpenedAt` / `ClosedAt` vẫn là giờ thật (trong hộp lõi không dựng nút). Lọc `ClosedAtFrom` / `ClosedAtTo` (ngày hệ thống lúc đóng) hoặc `CloseKind` thì chỉ còn ca đã đóng; màn bỏ khoảng ngày mở còn mặc định khi bắt đầu lọc ngày đóng và đặt lại khi thôi lọc (#58). `SearchUsers` = người có ca ở khách sạn đang làm việc (Id + tên) cho ô lọc «Người dùng» / «Chủ ca».

## Đọc: «Yêu cầu đóng ca» (SearchCloseRequests · CountCloseRequests) — decisions #54, #56
Lọc `Status` (mở sẵn Chờ duyệt) · `ShiftId` · `UserId` (chủ ca) · `CreatedDateFrom` / `CreatedDateTo` (ngày hệ thống lúc gửi; yêu cầu cũ chưa có thì ngày thật); cũ nhất trước. `CountCloseRequests` cùng điều kiện, bỏ `Status`.

## K36 — nhận mốc đóng ngày (F-10-07, A-126) — HỆ THỐNG, không quyền, không nhật ký, giữ `CA.Mo` (R-10-07-1, 38)
MOD-11 commit TX-08 (Đóng ngày / Mở lại ngày) → phát EV-10 `NightAuditClosedEvent` / EV-11 `NightAuditReopenedEvent` SAU commit (A-123) → `ShiftDayClosedHandler` / `ShiftDayReopenedHandler` → `ShiftDayCutRecorder`:
kiểm phong bì (thiếu `NightAuditLogId` / `CutAt` ⇒ log lỗi kèm `EventId`, dừng — R-10-07-6) → khách sạn sự kiện ≠ khách sạn request ⇒ log, dừng (R-10-07-39) → giao dịch RIÊNG { đã có `EventId` hoặc (`HotelId`, `NightAuditLogId`) ⇒ bỏ qua; chưa có ⇒ INSERT đúng MỘT `ShiftDayCut` (`Action` 0/1, `BusinessDate`, `CutAt`, `CutByUserId`, `EventId`, `CreatedDate` = giờ nhận) } → vỡ chỉ mục duy nhất ⇒ coi như đã ghi; lỗi khác ⇒ log, KHÔNG ném. KHÔNG sửa `Shift` nào (R-10-07-5).

## Kiểm cổng MOD-11 (F-10-07) — CHỈ ĐỌC, không khoá ghi, không sự kiện (R-10-07-11)
- GATE-05 (Đóng ngày): NA-08 (#24; từ #47 luôn Chặn khi còn ca đang mở của người khác — mô hình OPERA «đóng hết ca rồi mới sang ngày», không còn CF-24 / «kéo qua ngày mới») · NA-11 tiền mặt ngày D không gắn ca (Chặn) · NA-12 gắn ca sai (Cảnh báo cần lý do) / khác chủ ca (Cảnh báo) · NA-13 ca đóng trong (`DayStartAt`, `DayEndAt`] lệch số liệu (cần lý do) / thiếu giải trình / ghi sau lần đếm đầu · NA-14 ca đang mở của chính người đóng ngày (Chặn từ #47, trước đó Cảnh báo khi quá CF-45 giờ).
- GATE-06 (Mở lại ngày): T = `CutAt` của `ShiftDayCut` có `NightAuditLogId` lớn nhất → chưa có dòng nào ⇒ Cảnh báo `CA_CHUA_NHAN_SU_KIEN` (A-126, OQ-M10-043) · dòng mới nhất Reopen ⇒ Chặn `CA_CHUA_NHAN_SU_KIEN` · ngược lại mỗi ca `OpenedAt` > T ⇒ Chặn `CA_SAU_DONG_NGAY`. Sửa ngày hệ thống (`SetDate`, khi MOD-11 có): ca mở / đóng từ 00:00 `FromDate` ⇒ Chặn `CA_TU_NGAY_SUA`.

## Giao diện (M1…M18)
Một trang «Ca của tôi» và hai hộp «Tra cứu ca», «Yêu cầu đóng ca» (decisions #53) — xem `screens.yaml`, `ui-design.md`; hộp xác nhận / cờ xác nhận và `RequestId` theo ý định (`features/shared/request-intent.util.ts`); dừng sau mỗi `await` khi trang bị huỷ hoặc hộp «bỏ thay đổi» lõi đang mở (bài học #25).
