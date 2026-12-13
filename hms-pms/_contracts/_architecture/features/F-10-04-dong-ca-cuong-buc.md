---
id: F-10-04
name: Đóng ca cưỡng bức
module: ShiftCash
module_no: 10
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.3 §3 K31, doc/modules/MOD-10_ca-lam-viec/04_F04_dong-ca-cuong-buc.md, doc/modules/MOD-10_ca-lam-viec/01_quy-tac-chung.md, doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md, doc/modules/MOD-10_ca-lam-viec/06_tich-hop.md, doc/modules/MOD-10_ca-lam-viec/07_nghiem-thu_F04.md, doc/modules/MOD-10_ca-lam-viec/08_diem-mo.md, A-09, A-10, A-55, A-56, A-59, A-60, A-63, A-67, Q-62, Q-66, Q-67, OQ-M10-036, BR-M10-039, BR-M10-040, BR-M10-041, BR-M10-042, BR-M10-043, DC-08, DC-14, TX-14, GATE-05, EV-14, XF-12, XF-13, SM-05, INV-18, GAP-28, CF-05, CF-20, CF-24, CF-45]
tables:
  - sql-table/Shift.sql | doc-ghi
  - sql-table/ShiftCashMovement.sql | chi-doc
  - sql-table/ShiftSetting.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EShiftStatus, EShiftCloseKind, EShiftCashMovementType, EShiftCashApprovalStatus, EProcessLogAction]
open: []
---

# F-10-04 — Đóng ca cưỡng bức

## Mục tiêu
Cho Quản lý đóng ca của NGƯỜI KHÁC đã quên đóng (ca `Open`), để ca không còn chặn Đóng ngày (vướng `CA_CON_MO` của kiểm NA-08 ở GATE-05, F-11-02). Quản lý BẮT BUỘC đếm tiền mặt thực tế và nhập lý do; việc đóng là hành động nhạy cảm, ghi nhật ký đầy đủ trước, sau và lý do. Đóng cưỡng bức KHÔNG áp ngưỡng chênh lệch CF-05 và không cần người duyệt thêm vì người thực hiện đã là người thứ hai khác chủ ca.

Chức năng này là chức năng của một key ở luồng 3 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.3 và §3), tác nhân Quản lý (`QUAN_LY`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K31** | Đóng ca cưỡng bức (ca của người khác quên đóng) | `ForceCloseShift` | `CA.Mo` → `CA.Dong` | `Shift/ForceClose` |

Màn xem "Ca chưa đóng" (`M10-F04-VIEW`) là thao tác chỉ xem, không phải key. Đóng ca của chính chủ ca (K27) thuộc F-10-02; duyệt hoặc từ chối chênh lệch của ca `PendingClose` (K29, K30) thuộc F-10-03; khoản Chi chờ xác nhận (K34, K35) thuộc F-10-08; kiểm NA-08 và vướng `CA_CON_MO` của Đóng ngày thuộc F-10-07 và F-11-02.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, có vai trò Quản lý khách sạn (quyền theo `Controller/Action` ở SSO, A-09; giai đoạn 1 luồng phẳng D12) và đã chọn khách sạn; client gửi `HotelId` mỗi request, chọn rồi không đổi (A-10, D13).
- Khách sạn có ít nhất một ca `Open` của người dùng KHÁC người thực hiện (tối đa một ca chưa đóng cho mỗi cặp khách sạn và người dùng, INV-18).
- Ca bị đóng không còn khoản Chi tiền mặt chưa huỷ ở trạng thái Chờ xác nhận (BR-M10-075).
- Đọc được giao dịch của ca theo `ShiftId` qua VW-05 của MOD-08, tên khách sạn và thời hạn chờ khoá CF-31 qua VW-07 của MOD-02. Ca độc lập với ngày kinh doanh nên chức năng không đọc VW-01 (ngày hệ thống).
- Phát EV-14 và chống lặp lệnh dùng hàng đợi sự kiện của lõi [chờ A-55] và bảng nền tảng `CommandRequest`.

## Luồng chính
**Xem ca chưa đóng** (M10-F04-VIEW)
1. Người dùng mở chức năng (từ menu, hoặc từ vướng `CA_CON_MO` trên màn Đóng ngày F-11-02 kèm `ShiftId`): hệ thống nạp ca chưa đóng (`Status` 0 hoặc 2) của khách sạn đang chọn, mọi người dùng, phân trang ở máy chủ. Mỗi dòng hiện Mã ca, Người dùng (chủ ca), Giờ mở, Thời gian đã mở, Tiền đầu ca, Trạng thái (Đang mở, Chờ duyệt đóng); KHÔNG có cột tiền kỳ vọng (BR-M10-065).
2. Có ca mở quá `MaxShiftHours` giờ (CF-45, mặc định 24): hiện cảnh báo "Ca đã mở quá [n] giờ, hãy đóng ca." (không chặn). Nút Làm mới nạp lại.
3. Dòng của chính người dùng hoặc dòng ca Chờ duyệt đóng: nút Đóng cưỡng bức khoá và hiện lý do (R-10-04-4, R-10-04-5).

**Đóng ca cưỡng bức — key K31 `ForceCloseShift` (`CA.Mo` → `CA.Dong`)** (M10-F04-FORCE_CLOSE)
1. Người dùng chọn một dòng, bấm Đóng cưỡng bức: hộp thoại hiện chủ ca, giờ mở, tiền đầu ca; giao diện sinh MỘT `RequestId` cho ý định đóng này (giữ khi bấm lại hoặc tải lại).
2. Quản lý đếm tiền mặt thực tế và nhập `CountedCash`. Thiếu hoặc sai: nút Xem chênh lệch khoá.
3. Bấm Xem chênh lệch (lệnh riêng, `RequestId` riêng): máy chủ chạy TX-14, kiểm ca còn `Open`, người thực hiện khác chủ ca, không còn khoản Chi chờ xác nhận, rồi tính theo LF-M10-01 (VW-05 dạng gom theo `ShiftId` và `ShiftCashMovement`) và trả `TotalCashIn`, `TotalCashOut`, `TotalDrop`, `TotalPayout`, `ExpectedCash`, `Difference`. Lệnh này KHÔNG ghi gì vào `Shift`, chỉ ghi nhật ký của lõi kèm số đã nhập. Hộp hiện các số và khoá ô số đếm.
4. Muốn đổi số đếm: bấm Đếm lại, các số ẩn lại, ô số đếm mở khoá, quay về bước 2 (lần Xem sau mang `RequestId` mới).
5. Quản lý nhập `ForceReason` (1 đến 500 ký tự) rồi bấm Xác nhận đóng cưỡng bức (chỉ mở sau khi đã Xem chênh lệch, khoá khi lý do trống hoặc đang xử lý). Lệnh mang `ShiftId`, `RequestId`, `CountedCash`, `ForceReason`, `ExpectedCashSeen` (bằng `ExpectedCash` của lần Xem cuối).
6. Máy chủ kiểm đầu vào của lệnh (từ chối cả lệnh khi sai), rồi mở TX-14: tra (`HotelId`, `RequestId`) ở `CommandRequest` TRƯỚC mọi so sánh (đã có kết quả đã lưu thì trả đúng kết quả đó và dừng); lấy khoá chia sẻ `TimeSystem`, rồi khoá độc quyền dòng `Shift` (chờ các giao dịch ghi tiền và huỷ đang giữ khoá chia sẻ `Shift` commit); kiểm `HotelId`, `Status` 0, chủ ca khác người thực hiện, không còn khoản Chi chờ xác nhận.
7. Tính lại số liệu theo LF-M10-01 dưới khoá; `ExpectedCash` khác `ExpectedCashSeen` thì `ERR-STATE`, không ghi gì.
8. Hợp lệ (LF-M10-02 với `CloseKind` 1), trong cùng giao dịch: ghi `Shift` (`Status` 1, `ClosedAt`, `CloseKind` 1, `ClosedByUserId` là quản lý, `ExpectedCash`, `CountedCash`, `Difference`, `DifferenceReason` bằng `ForceReason` khi `Difference` khác 0, `ForceReason`, `ThresholdAtClose` và `ThresholdAtCloseSet`, `FirstCountedCash` và `FirstCountedAt` khi còn trống, `UpdatedDate`, `UpdatedUser`); ghi EV-14 vào hàng đợi sự kiện; lõi ghi nhật ký (hành động `ForceCloseShift`, giá trị trước, sau và lý do); lưu kết quả Thành công theo `RequestId`; commit; nhả khoá.
9. Sau commit: hiện "Đã đóng cưỡng bức ca của [người dùng]." kèm gợi ý quay lại Đóng ngày để kiểm tra lại; làm mới bảng; chủ ca cũ mở được ca mới (BR-M10-004); MOD-14 nhận EV-14 không đồng bộ.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-10-04-1 | Chức năng chỉ xử lý khách sạn đang mở: mọi lệnh và truy vấn mang `HotelId`; máy chủ đối chiếu `HotelId` của ca, của khoản nộp két hoặc chi tiền mặt và của giao dịch được đọc với `HotelId` của lệnh và từ chối khi sai, kể cả gọi thẳng API. | BR-M10-001, A-10, D13 |
| R-10-04-2 | Chức năng thuộc key K31 `ForceCloseShift`, tác nhân `QUAN_LY`, trạng thái `CA.Mo` → `CA.Dong`; mỗi lần Đóng cưỡng bức thành công ghi nhật ký với đúng hành động `ForceCloseShift`; quyền `Shift/ForceClose`. Màn Ca chưa đóng chỉ xem, không phải key. | 16_NEW_BusinessFlow §3 K31, A-09 |
| R-10-04-3 | Đóng cưỡng bức chỉ cho ca `Open` (`Status` 0) của người dùng KHÁC cùng khách sạn (`UserId` khác người thực hiện); mục đích duy nhất là ca quên đóng. | BR-M10-039 |
| R-10-04-4 | Ca của chính người thực hiện bị chặn: nút khoá trên dòng và gọi thẳng API bị từ chối "Không đóng cưỡng bức ca của chính bạn, hãy dùng chức năng Đóng ca." (Đóng ca của chủ ca thuộc F-10-02). | BR-M10-039, AC-M10-026 |
| R-10-04-5 | Ca `PendingClose` bị chặn "Ca đang chờ duyệt đóng, hãy duyệt hoặc từ chối yêu cầu trước." vì SM-05 chỉ cho ca Chờ duyệt đóng đi tới Đã đóng bằng duyệt (F-10-03). Khi ca của người khác ở `PendingClose` mà chưa có người duyệt: người thứ hai khác chủ ca bấm Duyệt hoặc Từ chối ở F-10-03, hoặc chủ ca Rút yêu cầu đóng ca ở F-10-02 để ca về `Open`, rồi quản lý đóng cưỡng bức ca `Open`. Khi lõi bật phân quyền, vai trò đóng ngày NÊN được cấp `M10-F03-APPROVE`. | BR-M10-039, SM-05, GAP-28, AC-M10-028 |
| R-10-04-6 | `CountedCash` và `ForceReason` đều bắt buộc: quản lý PHẢI đếm tiền mặt và nhập số đếm; không có đường đóng cưỡng bức mà không đếm; mọi ca `Closed` đều có `CountedCash`. `CountedCash` là số nguyên đồng từ 0, tối đa 13 chữ số, ô nhập không nhận số âm hay phần thập phân; thiếu hoặc sai thì khoá nút Xem chênh lệch. | BR-M10-040, BR-M10-007, BR-M10-103, AC-M10-027 |
| R-10-04-7 | `ForceReason` từ 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối (chuỗi chỉ gồm khoảng trắng coi là trống); thiếu thì khoá nút Xác nhận đóng cưỡng bức và hiện "Vui lòng nhập lý do đóng cưỡng bức."; lý do 501 ký tự cũng khoá nút; máy chủ kiểm lại độc lập với giao diện. | BR-M10-040, BR-M10-103, AC-M10-027 |
| R-10-04-8 | `Difference` bằng `CountedCash` trừ `ExpectedCash`, có dấu, do MÁY CHỦ tính (không lấy từ form); khi `Difference` khác 0 thì `Shift.DifferenceReason` bằng `ForceReason`, khi bằng 0 để trống. | BR-M10-011, BR-M10-040, Shift.sql |
| R-10-04-9 | Đóng cưỡng bức KHÔNG áp ngưỡng CF-05 và không cần người duyệt thêm: ca đóng ngay dù `Difference` vượt ngưỡng, không tạo `ShiftCloseRequest`, `ApprovedByUserId` để trống; kiểm NA-13 (b) cũng không coi thiếu người duyệt là vướng với ca `CloseKind` 1. | BR-M10-041, AC-M10-029, AC-M10-094, BR-M10-087 |
| R-10-04-10 | Lúc đóng, lệnh ghi `ThresholdAtClose` bằng `DifferenceThreshold` đọc trong chính TX-14 (trống khi chưa có dòng `ShiftSetting` hoặc chưa đặt ngưỡng) và `ThresholdAtCloseSet` bằng 1; hai cột chỉ ghi một lần cùng lúc `Closed` và bất biến. | BR-M10-106, LF-M10-02 |
| R-10-04-11 | Đóng theo hai bước: quản lý nhập `CountedCash`, bấm Xem chênh lệch rồi mới thấy `TotalCashIn`, `TotalCashOut`, `TotalDrop`, `TotalPayout`, `ExpectedCash`, `Difference`; lệnh Đóng mang `ExpectedCashSeen`; trong TX-14 hệ thống tính lại `ExpectedCash`, khác `ExpectedCashSeen` (giao dịch tiền mặt xen vào) thì `ERR-STATE` và không ghi gì; quản lý tải lại và Xem chênh lệch lại. | BR-M10-042, BR-M10-028, AC-M10-030 |
| R-10-04-12 | Lệnh Xem chênh lệch của quản lý chạy trong TX-14, chỉ chạy khi ca `Open` và người thực hiện khác chủ ca (cùng quyền `M10-F04-FORCE_CLOSE`; sai người thì từ chối kể cả gọi thẳng API, không trả số nào); chỉ tính, hiện số và ghi nhật ký của lõi; KHÔNG ghi `FirstCountedCash`, `FirstCountedAt`, `LastViewedCountedCash`, `RecountCount` vào ca và KHÔNG áp CF-20, nên quản lý bấm Xem rồi Hủy không lấy mất lần đếm đầu của chủ ca và không đánh dấu khoản ghi sau đó. Lệnh Đóng cưỡng bức không so `LastViewedCountedCash`. | BR-M10-101, BR-M10-042, BR-M10-073, BR-M10-074, BR-M10-102, AC-M10-087, AC-M10-121 |
| R-10-04-13 | Khi ca chưa từng có `FirstCountedCash` (chủ ca chưa Xem chênh lệch), lệnh Đóng cưỡng bức ghi `FirstCountedCash` bằng `CountedCash` của chính lệnh và `FirstCountedAt` bằng giờ đóng; `RecountCount` không đổi; ca đã có `FirstCountedCash` thì giữ nguyên (ghi một lần, không sửa). Nhờ vậy kiểm NA-13 (c2) Đạt với ca đóng cưỡng bức mà chủ ca chưa từng Xem. | BR-M10-073, BR-M10-095, AC-M10-087 |
| R-10-04-14 | Lệnh Đóng cưỡng bức mang `RequestId` do giao diện sinh MỘT lần khi mở hộp thoại, giữ khi bấm lại, gửi lại hoặc tải lại, sinh mới sau `ERR-STATE`; lệnh Xem chênh lệch có `RequestId` riêng, sinh mới khi sửa số đếm hoặc bấm Đếm lại và giữ khi gửi lại sau mất kết nối (gửi lại cùng `RequestId` trả đúng kết quả đã lưu). | BR-M10-014, BR-M10-101, DC-08 |
| R-10-04-15 | Máy chủ tra (`HotelId`, `RequestId`) ở `CommandRequest` TRƯỚC khi so `ExpectedCashSeen` và trước khi lấy khoá độc quyền dòng `Shift`: gửi lại sau khi lần đầu đã commit trả kết quả lần đầu (`ERR-DUP`), không ghi lần hai, không `ERR-STATE` oan khi bấm đúp. Chỉ kết quả Thành công và `ERR-STATE` lưu theo `RequestId` (mã nguyên nhân `EXPECTED_CASH_DOI` khi `ExpectedCash` lệch); `ERR-BUSY`, mọi lần chặn (ca của chính mình, ca `PendingClose`, khoản Chi chờ xác nhận) và đầu vào sai KHÔNG lưu, nên gửi lại cùng `RequestId` sau khi sửa vẫn chạy. | BR-M10-014, BR-M10-102, DC-08, CommandRequest.sql |
| R-10-04-16 | Máy chủ kiểm đầu vào của mọi lệnh độc lập với giao diện, TRƯỚC khi lấy khoá TX-14: `CountedCash` là số nguyên từ 0, tối đa 13 chữ số (âm, thập phân, không phải số hoặc quá 13 chữ số bị từ chối kèm thông điệp của chính trường); `ForceReason` 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối; sai thì không ghi gì. | BR-M10-103 |
| R-10-04-17 | Lệnh Xem chênh lệch và lệnh Đóng cưỡng bức đều là một đơn vị nguyên tử trong TX-14: lấy khoá chia sẻ `TimeSystem` trước (để không xen vào Đóng ngày), rồi khoá độc quyền dòng `Shift`, nên chờ các giao dịch ghi tiền (TX-05) và huỷ (TX-07) đang giữ khoá chia sẻ `Shift`; hoặc mọi bước thành công hoặc không đổi gì; không giao dịch nào gắn vào ca đã `Closed`. Lệnh của ca không so ngày hệ thống nên không có `ERR-DAY`. | BR-M10-015, BR-M10-057, TX-14, OQ-M10-017 (đã đóng), INV-18 |
| R-10-04-18 | Chờ khoá chia sẻ `TimeSystem` mà Đóng ngày, Mở lại ngày hoặc Sửa ngày hệ thống giữ quá CF-31 giây cộng 5 giây thì `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút", không ghi gì, giữ hộp thoại và `RequestId`; CF-31 đọc qua VW-07 (`Hotel.GateRunTimeoutSeconds`, trống tính 60). | BR-M10-015, VW-07, CF-31 |
| R-10-04-19 | Lệnh Xem chênh lệch và lệnh Đóng cưỡng bức bị chặn khi ca còn khoản Chi tiền mặt chưa huỷ ở trạng thái Chờ xác nhận: "Còn [n] khoản chi tiền mặt chờ xác nhận, chưa đóng được ca. Hãy nhờ người thứ hai xác nhận hoặc huỷ khoản."; nút Xem chênh lệch khoá khi ca còn khoản chờ; điều kiện kiểm lại trong TX-14 sau khi lấy khoá `Shift`. Xác nhận hoặc từ chối khoản chi thuộc F-10-08 (K34, K35). | BR-M10-075, BR-M10-042, LF-M10-02 |
| R-10-04-20 | Số liệu do máy chủ tính: `ExpectedCash` bằng `OpeningCash` cộng `TotalCashIn` trừ `TotalCashOut` trừ `TotalDrop` trừ `TotalPayout`; `TotalCashIn`, `TotalCashOut` lấy từ nhóm giao dịch `IsCash` true và `HasRealCash` 1 của VW-05 dạng gom theo `ShiftId` (dòng sửa sổ `HasRealCash` 0 không vào); `TotalDrop`, `TotalPayout` là khoản Nộp két và Chi chưa huỷ (khoản Chi Bị từ chối không tính, khoản Chờ xác nhận vẫn tính vì tiền đã ra). | BR-M10-009, BR-M10-010, BR-M10-068, BR-M10-081, BR-M10-091, LF-M10-01 |
| R-10-04-21 | Đếm mù trong hộp thoại: sáu số `TotalCashIn`, `TotalCashOut`, `TotalDrop`, `TotalPayout`, `ExpectedCash`, `Difference` KHÔNG hiện cho tới khi quản lý nhập số đếm và bấm Xem chênh lệch; từ đó các số hiện và ô số đếm khoá; bấm Đếm lại thì các số ẩn lại và ô mở khoá; bảng Ca chưa đóng không có cột tiền kỳ vọng. Mức bảo vệ này chỉ trong hộp thoại: quản lý vẫn thấy `ExpectedCash` của ca chưa đóng ở Danh sách ca (F-10-05, luồng phẳng D12). | BR-M10-065, BR-M10-042, BR-M10-040, OQ-M10-036 (mở), AC-M10-025 |
| R-10-04-22 | Ghi khi đóng (LF-M10-02 bước 6, `CloseKind` 1): `ClosedByUserId` là quản lý (khác chủ ca), `ApprovedByUserId` trống, `ClosedAt` theo giờ máy chủ UTC+7, `UpdatedDate` và `UpdatedUser` là thời điểm và người đóng; `CreatedUser`, `CreatedDate`, `UserId` của ca không đổi; số tiền VND lưu `decimal(15,2)` làm tròn đồng nguyên. Ràng buộc `CK_Shift_CloseActors` và `CK_Shift_ForceReason` của CSDL là lưới an toàn. | BR-M10-043, BR-M10-006, BR-M10-007, Shift.sql |
| R-10-04-23 | Ca `Closed` bất biến: không sửa, xoá hay mở lại; `ExpectedCash`, `CountedCash`, `Difference` đã lưu không đổi; sau đóng ca không còn vướng GATE-05 (NA-08) và chủ ca cũ mở được ca mới (chỉ mục duy nhất `UX_Shift_HotelId_UserId_Open` lọc `Status` khác 1). Khoản huỷ giao dịch gốc thuộc ca này về sau nằm ở ca của người huỷ. | BR-M10-005, BR-M10-043, BR-M10-004, BR-M10-012, INV-18 |
| R-10-04-24 | EV-14 ghi vào hàng đợi sự kiện trong CÙNG giao dịch đóng ca, không đồng bộ, mã đối tượng của phong bì là `ShiftId`; payload mang `CloseKind` 1, `ClosedByUserId` là quản lý (cùng người với người thực hiện ở phong bì), `UserId` là chủ ca, `FirstCountedCash`, `RecountCount`; bên nhận MOD-14 báo quản lý khi `Difference` khác 0 (XF-17 bước 4); MOD-10 chỉ phát. Phát qua outbox của lõi [chờ A-55]. | BR-M10-043, BR-M10-063, EV-14, DC-10, A-55 |
| R-10-04-25 | Nhật ký thao tác của lõi ghi trong cùng giao dịch với dữ liệu nghiệp vụ: hành động `ForceCloseShift` kèm `HotelId`, người thực hiện, thời điểm, giá trị trước, giá trị sau và lý do; nhật ký đổi giá trị vào `adm.Log`, MỘT dòng mỗi trường đổi (`Action` = "trường: cũ → mới", ví dụ "Status: 0 → 1"), `ObjectType` / `ObjectId` = chức năng / `Shift.Id`, `DepartmentId` = khách sạn; không có bảng `AuditLog`. Mỗi lần bấm Xem chênh lệch cũng ghi nhật ký kèm số đã nhập, không đổi trường nào. | BR-M10-016, BR-M10-042, BR-M10-065, A-67, A-56 |
| R-10-04-26 | Đóng cưỡng bức là hành động nhạy cảm, mã truy vết `M10-F04-FORCE_CLOSE` (bắt buộc lý do và nhật ký trước, sau; khi lõi bật phân quyền cần cấp riêng); mã SRS chỉ là cột truy vết, tên quyền là `Controller/Action` ở SSO; vai trò nào dùng do lõi cấu hình sau, giai đoạn 1 luồng phẳng. | BR-M10-018, A-09, CR-04, D12 |
| R-10-04-27 | Nhật ký không chứa dữ liệu cá nhân của khách (Q-62 điểm 1 không áp): chủ ca và quản lý ghi bằng mã người dùng của lõi; `ForceReason` là văn bản tự do tối đa 500 ký tự ghi nguyên văn, giao diện nhắc không nhập thông tin cá nhân của khách vào lý do. | Q-62, A-67 [AI đề xuất] |
| R-10-04-28 | Bảng Ca chưa đóng chỉ gồm ca `Open` và `PendingClose` của khách sạn đang chọn, KHÔNG lọc theo ngày mở (ca quên đóng quá 7 ngày vẫn hiện), phân trang, lọc và đếm ở máy chủ theo DC-14 (mặc định 50 dòng, tối đa 100); thứ tự mặc định `OpenedAt` tăng dần (ca quên lâu nhất ở trên). `OpenDuration` (giờ và phút từ `OpenedAt` đến giờ hiện tại) là cột tính ra, không lưu. | BR-M10-044, BR-M10-064, BR-M10-072, DC-14 [AI đề xuất thứ tự] |
| R-10-04-29 | Ca chưa đóng có `OpenedAt` cách giờ hiện tại hơn `MaxShiftHours` giờ (CF-45, mặc định 24 khi chưa cấu hình) thì hiện "Ca đã mở quá [n] giờ, hãy đóng ca." ([n] là `MaxShiftHours`); cảnh báo KHÔNG chặn thao tác nào của chức năng. | BR-M10-064, BR-M10-097, CF-45 |
| R-10-04-30 | Đóng cưỡng bức là lối gỡ vướng Đóng ngày: ca `Open` của người khác là vướng `CA_CON_MO` của NA-08 (luôn mức Chặn từ decisions #47, không còn CF-24); vướng mang `FixLink` mở chức năng này kèm `ShiftId` (ca `PendingClose` thì mở F-10-03). Sau khi đóng, màn gợi ý quay lại Đóng ngày (F-11-02) để kiểm tra lại. | BR-M10-059, BR-M10-078, BR-M10-090, XF-13 bước 4, GAP-28 |
| R-10-04-31 | Mở từ `FixLink` kèm `ShiftId`: máy chủ đối chiếu `HotelId` và `Status`; ca còn `Open` của người khác thì mở thẳng hộp đóng cưỡng bức của ca đó; ca không còn `Open` (đã đóng, đã `PendingClose`) hoặc của chính người dùng thì chỉ làm mới bảng kèm thông báo tương ứng, không mở hộp. | BR-M10-090, BR-M10-039 [AI đề xuất cách mở] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Ca của chính người thực hiện | OWN_SHIFT_BLOCKED | "Không đóng cưỡng bức ca của chính bạn, hãy dùng chức năng Đóng ca."; không ghi; không lưu theo `RequestId` |
| Ca đang `PendingClose` | PENDING_CLOSE_BLOCKED | "Ca đang chờ duyệt đóng, hãy duyệt hoặc từ chối yêu cầu trước."; ca vẫn `PendingClose`; không ghi; không lưu theo `RequestId` |
| Ca đã `Closed` hoặc đã đổi trạng thái so với lúc mở màn hình | ERR-STATE | "Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại."; không ghi; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| `ExpectedCash` tính lại khác `ExpectedCashSeen` | ERR-STATE (mã nguyên nhân `EXPECTED_CASH_DOI`) | Cùng câu ở dòng trên; không ghi; quản lý tải lại rồi Xem chênh lệch lại để thấy số mới |
| Ca còn khoản Chi Chờ xác nhận | PAYOUT_PENDING | "Còn [n] khoản chi tiền mặt chờ xác nhận, chưa đóng được ca. Hãy nhờ người thứ hai xác nhận hoặc huỷ khoản."; không ghi; không lưu theo `RequestId` |
| `CountedCash` thiếu, âm, thập phân hoặc quá 13 chữ số | COUNTED_CASH_INVALID | "Vui lòng nhập tiền mặt đếm thực tế." dưới ô; khoá nút Xem chênh lệch; máy chủ từ chối, không ghi [AI đề xuất câu chữ, theo câu của Đóng ca] |
| `ForceReason` trống hoặc quá 500 ký tự | FORCE_REASON_INVALID | "Vui lòng nhập lý do đóng cưỡng bức." dưới ô; khoá nút Xác nhận; máy chủ từ chối, không ghi |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên."; không ghi lần hai |
| Chờ khoá `TimeSystem` quá CF-31 giây cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ hộp, số đếm, lý do và `RequestId`; không lưu theo `RequestId` |
| Ca hoặc khách sạn không khớp `HotelId` của lệnh | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi, không trả số liệu [AI đề xuất tên mã] |
| Ca không còn tồn tại | NOT_FOUND | "Dữ liệu không tồn tại"; làm mới bảng [AI đề xuất] |
| Người dùng không có quyền `Shift/ForceClose` | FORBIDDEN | Ẩn hoặc khoá nút; gọi thẳng API bị từ chối [AI đề xuất tên mã] |
| Lỗi ghi ở một bước của TX-14 | (lỗi hệ thống) | Rollback toàn bộ, không đổi gì, không phát EV-14; giữ hộp để thử lại |

## Phạm vi dữ liệu & quyền
- Quản lý thấy ca chưa đóng của MỌI người dùng thuộc khách sạn đang mở (A-10); không thấy hay đóng được ca của khách sạn khác (INV-05). Chỉ đóng được ca của người dùng khác (R-10-04-3, R-10-04-4).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K31 `Shift/ForceClose`; lệnh Xem chênh lệch của quản lý dùng cùng quyền này (cùng mã SRS `M10-F04-FORCE_CLOSE`, BR-M10-101). Màn Ca chưa đóng là thao tác chỉ xem, không phải key (tên `Shift/UnclosedIndex` [AI đề xuất]). Mã truy vết SRS (không dùng làm tên quyền): M10-F04-VIEW, M10-F04-FORCE_CLOSE.
- Giai đoạn 1 luồng phẳng: vai trò quản trị có mọi quyền (D12); `M10-F04-FORCE_CLOSE` thuộc năm hành động nhạy cảm, lõi cấu hình quyền về sau (BR-M10-018).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Shift` | SELECT | `Id`, `HotelId`, `UserId`, `Status`, `OpenedAt`, `OpeningCash`, `FirstCountedCash`, `RecountCount` (lọc `HotelId`, `Status` khác 1; khoá độc quyền hàng của ca trong TX-14); `OpenDuration` tính ra khi đọc, không lưu |
| `Shift` | UPDATE | `Status`, `ClosedAt`, `CloseKind`, `ClosedByUserId`, `ExpectedCash`, `CountedCash`, `Difference`, `DifferenceReason`, `ForceReason`, `ThresholdAtClose`, `ThresholdAtCloseSet`, `FirstCountedCash` và `FirstCountedAt` (chỉ khi còn trống), `UpdatedDate`, `UpdatedUser` — một lần khi đóng; `ApprovedByUserId`, `LastViewedCountedCash`, `RecountCount` không đổi; không INSERT, không DELETE |
| `ShiftCashMovement` | SELECT | `ShiftId`, `Type`, `Amount`, `IsVoided`, `ApprovalStatus` — `TotalDrop`, `TotalPayout`, số khoản Chi Chờ xác nhận; không ghi |
| `ShiftSetting` | SELECT | `DifferenceThreshold` (ghi `ThresholdAtClose`), `MaxShiftHours` (cảnh báo ca quá giờ); chưa có dòng thì dùng mặc định, không INSERT |
| `Transaction` | SELECT | `HotelId`, `ShiftId`, `IsCash`, `HasRealCash`, `Total` — đọc qua VW-05 dạng gom theo `ShiftId` (`TotalPositive`, `TotalNegative`); MOD-10 KHÔNG ghi `ShiftId` hay giao dịch nào |
| `TimeSystem` | SELECT | Khoá chia sẻ hàng của khách sạn trong TX-14 (để không xen vào Đóng ngày); không đọc ngày để so |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31, qua VW-07) — thời hạn chờ khoá |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode` (`EXPECTED_CASH_DOI`), `ResultJson`, `IsUsed`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE`; hai cột phụ `ShiftId`, `CountedCash` mà SRS nêu CHƯA có ở `CommandRequest.sql` (thêm bằng script migration ở GĐ 6, Q-66) |

Nhật ký thao tác và nhật ký đổi giá trị ghi vào `adm.Log` của lõi (A-67), không có bảng riêng. EV-14 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS. Không INSERT `ShiftCloseRequest`: đóng cưỡng bức không đi qua yêu cầu duyệt. Mọi bảng đã có tệp ở `sql-table/`; không có bảng nào còn thiếu tệp.

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog` dựng tay theo hộp xác nhận có ô nhập, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md` mục "Thứ tự thân hộp xác nhận TỰ DỰNG"); cột, ô, nút và thông điệp lấy từ bảng Hành động, Trường dữ liệu và Luồng của SRS (`04_F04`) cùng AC-M10-025…030, 087, 121. **SRS chỉ mô tả bằng chữ (bảng, hộp thoại, các nút), không có mockup** nên bố cục chi tiết là thiết kế mới của AI (D10). Hộp thoại có ô nhập tiền và hai bước nên KHÔNG dùng được `confirmWithNote` của lõi (một ô ghi chú, nhãn cứng "Ghi chú" và nút "Hủy"): dựng hộp riêng; **chưa kiểm template khung nào khớp hoàn toàn**. Không phải danh mục nên điểm chung C1–C5 (chip Sử dụng, Xuất Excel) không áp. Màn xem (D11): bảng Ca chưa đóng đã đủ cột SRS, hộp đóng đã hiện chủ ca, giờ mở, tiền đầu ca, nên không đề xuất màn xem riêng.

**Màn và luồng.** **Đổi 2026-12-13 (decisions Shift #54):** không có M1 riêng; đường vào là «Tra cứu ca» → nút «Báo cáo bàn giao» của ca → nút «Đóng cưỡng bức» ở chân hộp báo cáo (người có ForceClose mà không có Detail: nút ở dòng danh sách). M1 Ca chưa đóng (`list`, chỉ đọc) → bấm `Đóng cưỡng bức` trên dòng (hoặc mở từ vướng `CA_CON_MO` kèm `ShiftId`) → M2 Hộp đóng cưỡng bức (hộp dựng tay trên khung `form-dialog`, `dialog-lg`, hai bước trong CÙNG một hộp) → `Xác nhận đóng cưỡng bức` → đóng hộp, toast và dải gợi ý quay lại Đóng ngày. Không có hộp xác nhận thứ hai (nút Xác nhận chính là xác nhận; `confirm.md` cấm hai lớp chồng nhau), không thêm, sửa hay xoá ca.

**M1 — Ca chưa đóng.** Đầu trang: tiêu đề "Đóng ca cưỡng bức", nút `Làm mới`, trợ giúp; KHÔNG có `Thêm mới`, `Xuất Excel`, `Nhập Excel`, `Lịch sử` (UI-10-04-6). Dải `g-note` tông cảnh báo trên lưới khi có ca quá `MaxShiftHours` giờ: "Ca đã mở quá [n] giờ, hãy đóng ca." (kèm số ca). Lưới (7 cột hiện): STT · Mã ca (chọn và sao chép được) · Người dùng · Giờ mở (dd/MM/yyyy HH:mm) · Thời gian đã mở (giờ và phút; pill cam kèm tooltip cảnh báo khi quá giờ) · Tiền đầu ca · Trạng thái (pill: "Đang mở" xanh dương; "Chờ duyệt đóng" cam); KHÔNG có cột tiền kỳ vọng. Hàng tìm ở tiêu đề cột: **Người dùng** (chọn), **Trạng thái** (chọn). Sắp mặc định `OpenedAt` tăng dần; phân trang 50 dòng. Cột tác vụ: nút `Đóng cưỡng bức` (chính của dòng; khoá kèm tooltip "Không đóng cưỡng bức ca của chính bạn, hãy dùng chức năng Đóng ca." trên dòng của chính người dùng, và "Ca đang chờ duyệt đóng, hãy duyệt hoặc từ chối yêu cầu trước." trên dòng Chờ duyệt đóng). Rỗng chưa có dữ liệu: "Không có ca nào chưa đóng" [AI đề xuất]; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp đóng cưỡng bức (`dialog-lg`).** Đầu hộp: tiêu đề "Đóng cưỡng bức ca [mã] của [người dùng]". Thân theo thứ tự hậu quả → đối tượng → ô nhập (mẫu hộp xác nhận tự dựng):
- Dải `g-note` tông cảnh báo (hậu quả): "Ca sẽ được đóng ngay, không cần người duyệt và không mở lại được. Việc đóng được ghi nhật ký kèm lý do."
- Khối đối tượng `ct-info layout="table" bordered` (chỉ đọc): Chủ ca · Giờ mở · Đã mở (giờ phút) · Tiền đầu ca · Trạng thái.
- **Bước 1 — Đếm tiền:** ô *Tiền mặt đếm thực tế** (ô tiền, chỉ số nguyên không âm, tối đa 13 chữ số, dấu phân cách nghìn khi hiển thị; khoá sau khi Xem chênh lệch) kèm nút `Xem chênh lệch` (phụ; khoá khi số đếm thiếu hoặc sai, khi ca còn khoản Chi chờ xác nhận hoặc đang xử lý) và nút `Đếm lại` (chỉ hiện sau khi đã Xem).
- Khi ca còn khoản Chi chờ xác nhận: dải `g-note` tông lỗi nêu "Còn [n] khoản chi tiền mặt chờ xác nhận, chưa đóng được ca. Hãy nhờ người thứ hai xác nhận hoặc huỷ khoản." (số khoản là cột tính ra).
- **Bước 2 — Kết quả (chỉ hiện sau khi Xem):** `ct-info layout="table" bordered`: Tiền đầu ca · Tổng thu tiền mặt · Tổng chi tiền mặt · Nộp két · Chi tiền mặt · Tiền mặt kỳ vọng · Tiền đếm · Chênh lệch (có dấu; pill: "Khớp", "Thừa", "Thiếu"). Ô *Lý do đóng cưỡng bức** (nhiều dòng, tối đa 500, đếm ký tự, nội dung giữ nguyên khi Đếm lại) nằm dưới khối kết quả; gợi ý dưới ô: "Ghi rõ vì sao đóng thay chủ ca; không nhập thông tin cá nhân của khách."
- Lỗi chặn (`ERR-STATE`, `ERR-BUSY`, ca của chính mình, ca chờ duyệt) hiện dải `g-note` tông lỗi ở đầu thân, giữ mọi giá trị đã nhập; `ERR-STATE` kèm nút `Tải lại` (nạp lại ca, sinh `RequestId` mới, ô số đếm mở khoá để Xem lại).
- Chân hộp (`g-dialog-footer` tuỳ biến nút): `Hủy` (phụ; đóng hộp, không đổi gì; nhãn đúng SRS) và `Xác nhận đóng cưỡng bức` (chính; khoá cho tới khi đã Xem chênh lệch, lý do hợp lệ và không đang xử lý; quay khi gửi). Không có `Xoá`, không "Lưu và thêm mới".

**Thông báo.** Thành công: toast `success` "Đã đóng cưỡng bức ca của [người dùng]." và dải `g-note` tông info đầu M1 "Quay lại Đóng ngày để kiểm tra lại." kèm nút `Mở Đóng ngày` (sang F-11-02). Chế độ đọc (không có quyền): ẩn nút `Đóng cưỡng bức`, bảng vẫn xem được.

**Hình phác (M1 / M2).**
```
 M1  Đóng ca cưỡng bức                                         [Làm mới] [?]
 (!) Có 1 ca đã mở quá 24 giờ, hãy đóng ca.
 STT Mã ca Người dùng  Giờ mở          Đã mở     Tiền đầu ca Trạng thái
  1  S3    Bình        20/11 22:00     26 g 10 ph  2.000.000  Đang mở        [Đóng cưỡng bức]
  2  S5    An          21/11 14:00      9 g 40 ph  1.500.000  Chờ duyệt đóng [Đóng cưỡng bức - khoá]

 M2 (lg)  Đóng cưỡng bức ca S3 của Bình                                   ×
  (!) Ca sẽ được đóng ngay, không cần người duyệt và không mở lại được.
  Chủ ca Bình | Giờ mở 20/11 22:00 | Đã mở 26 g 10 ph | Tiền đầu ca 2.000.000
  Tiền mặt đếm thực tế *  [ 3.000.000 ]  [Xem chênh lệch]
  ── sau khi Xem ──
  Tổng thu 1.500.000 | Tổng chi 0 | Nộp két 0 | Chi 0 | Kỳ vọng 3.500.000
  Tiền đếm 3.000.000 | Chênh lệch -500.000 (Thiếu)            [Đếm lại]
  Lý do đóng cưỡng bức *  [ Bình nghỉ ca, quản lý đếm két         ]
                                             [Hủy] [Xác nhận đóng cưỡng bức]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-10-04-1 | M1 là màn `list` riêng chỉ đọc "Ca chưa đóng" với nút `Đóng cưỡng bức` ở dòng (đúng SRS: bảng Ca chưa đóng và nút trên dòng) | Gộp vào danh sách ca của F-10-05 (lọc Chưa đóng, thêm tác vụ dòng): bớt một màn nhưng trộn quyền xem tiền kỳ vọng của F-10-05 vào chức năng đóng, và lệch SRS (hai chức năng tách) |
| UI-10-04-2 | M2 là hộp dựng tay trên khung `form-dialog` `dialog-lg`, hai bước trong một hộp (đúng SRS: một hộp thoại có ô số đếm, nút Xem chênh lệch, nút Đếm lại, ô lý do, nút Xác nhận); chưa kiểm template khung | `confirmWithNote` của lõi: không chứa ô tiền và nút Xem chênh lệch nên không dùng được; hoặc `wizard` hai bước: mat-stepper chưa có wrapper, nặng hơn cho một thao tác |
| UI-10-04-3 | Ô *Lý do* và nút `Xác nhận` chỉ hiện sau khi đã Xem chênh lệch (lý do thường dựa vào chênh lệch), nội dung lý do giữ khi Đếm lại | Hiện ô Lý do ngay từ đầu (mở khoá nhưng nút Xác nhận vẫn chờ Xem): quản lý gõ lý do trước khi đếm, dễ viết lý do không khớp chênh lệch |
| UI-10-04-4 | Nút `Xác nhận đóng cưỡng bức` là nút chính (màu chính), có dải cảnh báo hậu quả ở đầu thân; không thêm hộp xác nhận thứ hai | Nút `danger` (đỏ): nhấn mạnh việc không hoàn tác nhưng đóng ca không phá huỷ dữ liệu, và `danger` cấm nhận focus mặc định; hoặc thêm hộp xác nhận "Bạn chắc chắn?": cấm hai lớp xác nhận chồng nhau |
| UI-10-04-5 | Số khoản Chi chờ xác nhận hiện sẵn trong hộp (dải lỗi, nút Xem chênh lệch khoá) theo SRS "nút khoá khi ca còn khoản Chi chờ xác nhận" | Chỉ báo lỗi sau khi bấm Xem chênh lệch: không cần cột tính ra số khoản chờ ở dữ liệu nạp hộp, nhưng người dùng chỉ biết sau khi đã đếm |
| UI-10-04-6 | M1 không có `Thêm mới`, `Xuất Excel`, `Nhập Excel`, `Lịch sử`, `Xoá hàng loạt` (SRS: MOD-10 không xuất file ở giai đoạn 1, BR-M10-050; không phải CRUD; điểm chung C3) | Thêm `Xuất Excel` theo chuẩn `list` (R83): thêm endpoint `Export` và mã hành động, ngoài SRS; thêm `Lịch sử` mở nhật ký lõi lọc theo ca |
| UI-10-04-7 | Thứ tự mặc định `OpenedAt` tăng dần (ca quên lâu nhất ở trên) [AI đề xuất, SRS không nêu] | `OpenedAt` giảm dần như danh sách ca F-10-05: nhất quán nhưng ca quên lâu bị đẩy xuống |
| UI-10-04-8 | Cảnh báo ca quá giờ gồm dải `g-note` trên lưới (nêu số ca) và pill cam ở ô Thời gian đã mở; chữ đúng SRS "Ca đã mở quá [n] giờ, hãy đóng ca." ở tooltip và dải | Chỉ pill cam ở dòng, không dải: gọn hơn nhưng dễ bỏ sót khi bảng dài |
| UI-10-04-9 | Sau khi đóng thành công: toast `success` và dải gợi ý có nút `Mở Đóng ngày` (đúng SRS "gợi ý quay lại Đóng ngày") | Tự chuyển sang Đóng ngày: nhanh nhưng mất ngữ cảnh khi còn ca khác cần đóng cưỡng bức |
| UI-10-04-10 | Mở từ vướng `CA_CON_MO` kèm `ShiftId` thì mở thẳng hộp M2 của ca đó (ít thao tác; ngoài chữ SRS, R-10-04-31) | Mở M1 và tô sáng dòng của ca, người dùng tự bấm `Đóng cưỡng bức` (đúng chữ SRS "mở chức năng") |

## Còn mở
- Giao diện: đề xuất ở mục Giao diện dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), gồm mười điểm UI-10-04-1…10; mặc định đang dùng là cột "Đề xuất mặc định".
- **OQ-M10-036** (SRS còn mở) — đếm mù của đóng cưỡng bức chỉ bảo vệ trong hộp thoại: quản lý thấy `ExpectedCash` của ca chưa đóng ở Danh sách ca (F-10-05, luồng phẳng D12) nên có thể nhập số đếm trùng rồi đóng với chênh lệch 0. Mặc định đang dùng (SRS giữ): không ẩn số kỳ vọng với quản lý; quản lý là người thứ hai đáng tin, đóng cưỡng bức có lý do bắt buộc và nhật ký ghi từng lần Xem kèm số đã nhập; kiểm soát phát hiện còn lại là NA-13 (c2) với số đếm đầu của chủ ca (R-10-04-21, R-10-04-13). Vì còn câu này nên `trang_thai: de-xuat`.
- Điểm SRS tự lệch nhẹ: luồng bước 7 nói ca đã `Closed` hoặc đã `PendingClose` thì `ERR-STATE`, còn BR-M10-039 và AC-M10-028 nói ca `PendingClose` bị CHẶN kèm thông điệp riêng. Đang dùng: ca `PendingClose` có sẵn lúc gọi bị chặn bằng thông điệp BR-M10-039 (không lưu theo `RequestId`); ca đổi trạng thái giữa lúc mở hộp và lúc lưu thì `ERR-STATE` (R-10-04-5, bảng lỗi). GĐ 6 chốt mã.
- `CommandRequest.sql` chưa có hai cột phụ `ShiftId` và `CountedCash` của lệnh Đóng ca mà SRS nêu (BR-M10-014, BR-M10-093); với đóng cưỡng bức chỉ cần `ReasonCode` nên chưa chặn việc sinh mã, nhưng cần script migration khi làm F-10-02.
- Điểm giao nhau cần các chức năng khác thống nhất: F-10-02 (Đóng ca của chủ ca, Xem chênh lệch của chủ ca ghi vào ca, CF-20), F-10-03 (ca `PendingClose` là lối ra khi chủ ca vắng, R-10-04-5), F-10-07 (vướng `CA_CON_MO` và `FixLink` mở chức năng này kèm `ShiftId`), F-10-08 (xác nhận hoặc từ chối khoản Chi chờ xác nhận mở đường cho đóng cưỡng bức), F-11-02 (Đóng ngày kiểm lại sau khi đóng).
- `OQ-M10-022` (SRS còn mở, thuộc F-10-08): mã `M10-F08-CONFIRM` và `M10-F08-REJECT` kế thừa quyền duyệt hay `default: deny`; không đổi hành vi của chức năng này, ghi để dev biết khi cấp quyền cho vai trò đóng ngày (R-10-04-5).
- Tên quyền `Shift/UnclosedIndex`, tên các mã lỗi kỹ thuật và câu chữ đánh dấu [AI đề xuất] chốt ở GĐ 6; cách nhật ký ghi lần Xem chênh lệch (không có giá trị riêng ở `EProcessLogAction` vì không phải key) là [AI đề xuất].
- Lệnh gửi sự kiện EV-14 chờ outbox của lõi (A-55); chưa có bảng `EventOutbox` ở PMS.
