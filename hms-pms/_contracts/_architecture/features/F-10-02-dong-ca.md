---
id: F-10-02
name: Đóng ca
module: ShiftCash
module_no: 10
actor: THU_NGAN — Thu ngân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.3 §3 K27 K28, doc/modules/MOD-10_ca-lam-viec/04_F02_dong-ca.md, doc/modules/MOD-10_ca-lam-viec/01_quy-tac-chung.md, doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md, doc/modules/MOD-10_ca-lam-viec/06_tich-hop.md, doc/modules/MOD-10_ca-lam-viec/07_nghiem-thu_F02.md, A-09, A-10, A-28, A-29, A-30, A-55, A-59, A-60, A-63, A-67, A-72, Q-62, Q-66, Q-67, DC-08, TX-14, TX-05, TX-07, INV-18, XF-12, SM-05, CF-05, CF-20, CF-31, CR-07, EV-14, GATE-09, OQ-M10-021]
tables:
  - sql-table/Shift.sql | doc-ghi
  - sql-table/ShiftCloseRequest.sql | doc-ghi
  - sql-table/ShiftCashMovement.sql | chi-doc
  - sql-table/ShiftSetting.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EShiftStatus, EShiftCloseKind, EShiftCloseRequestStatus, EShiftCashMovementType, EShiftCashApprovalStatus, EProcessLogAction]
open: []
---

# F-10-02 — Đóng ca

## Mục tiêu
Cho chủ ca nhập tiền mặt cuối ca đếm thực tế (đếm mù: chưa thấy số kỳ vọng khi đếm), rồi xem chênh lệch so với tiền mặt kỳ vọng tính từ giao dịch của ca và đóng ca. Khi chênh lệch vượt ngưỡng CF-05 của khách sạn thì ca không đóng ngay mà chuyển sang Chờ duyệt đóng, chờ người thứ hai duyệt (F-10-03); chủ ca có thể rút yêu cầu để ca về Đang mở và đếm lại. Số đếm của lần Xem chênh lệch đầu và số lần đếm lại được lưu để kiểm soát (CF-20); ca còn khoản chi chờ xác nhận thì chưa đóng được.

Chức năng này là chức năng của hai key ở luồng 3 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.3 và §3), tác nhân Thu ngân (`THU_NGAN`, chủ ca, A-28):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K27** | Đóng ca (nhập tiền đếm thực tế) | `CloseShift` | `CA.Mo` → `CA.Dong` (không vượt ngưỡng CF-05, hoặc khách sạn chưa đặt ngưỡng) · `CA.Mo` → `CA.ChoDuyet` (vượt ngưỡng) | `Shift/Close` |
| **K28** | Rút yêu cầu đóng ca | `WithdrawClose` | `CA.ChoDuyet` → `CA.Mo` | `Shift/WithdrawClose` |

K27 là MỘT key có hai kết cục do HỆ THỐNG quyết theo ngưỡng CF-05, không phải hai key (A-29); cả hai kết cục ghi nhật ký với hành động `CloseShift`. Hai việc phụ KHÔNG là key: xem ca của tôi (`M10-F02-VIEW`, chỉ xem) và lệnh Xem chênh lệch (bước con của K27: tính và hiện số, ghi dấu đếm vào ca). Ca của người khác quên đóng đóng bằng F-10-04; duyệt và từ chối yêu cầu thuộc F-10-03; ghi và huỷ khoản nộp két / chi thuộc F-10-08.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; quyền theo `Controller/Action` ở SSO (A-09; luồng phẳng D12); khách sạn đang mở đã chọn (A-10).
- Đóng ca và Xem chênh lệch: người dùng là chủ ca của ca `Status` 0 (`CA.Mo`) ở khách sạn này. Rút yêu cầu: ca của người dùng ở `Status` 2 (`CA.ChoDuyet`) và có đúng một yêu cầu Pending.
- Đóng ca không cần ngày hệ thống của khách sạn (ca độc lập với ngày kinh doanh).
- Ca không còn khoản Chi tiền mặt ở trạng thái Chờ xác nhận (R-10-02-15).
- Đọc số liệu giao dịch của ca qua khung nhìn sổ giao dịch của MOD-08 (VW-05, theo `ShiftId`).

## Luồng chính
**Xem ca của tôi** (M10-F02-VIEW)
1. Người dùng mở màn Đóng ca: hệ thống đọc ca chưa đóng của người dùng và danh sách khoản nộp két / chi tiền mặt của ca (phân trang). Màn hiện giờ mở, tiền đầu ca, cảnh báo ca mở quá `MaxShiftHours` giờ, bảng khoản, ô nhập số đếm; KHÔNG hiện tiền mặt kỳ vọng. Giao diện sinh MỘT `RequestId` cho lệnh Đóng ca của ý định này và giữ nó khi bấm lại hoặc tải lại.
2. Chưa có ca chưa đóng: hiện "Bạn chưa mở ca", nút Đóng ca khoá. Ca PendingClose: hiện "Ca đang chờ duyệt đóng" kèm nội dung yêu cầu của chính chủ ca và nút Rút yêu cầu đóng ca; nút Đóng ca khoá.

**Xem chênh lệch — bước con của K27, không là key** (M10-F02-CLOSE, bước một)
1. Chủ ca nhập `CountedCash` rồi bấm Xem chênh lệch; giao diện sinh `RequestId` riêng cho lệnh Xem (sinh mới mỗi khi sửa số đếm hoặc bấm Đếm lại, giữ khi bấm lại hoặc gửi lại).
2. Máy chủ tra `RequestId`, mở TX-14 (khoá chia sẻ `TimeSystem`, rồi khoá độc quyền dòng `Shift`), kiểm ca `Status` 0 và người gọi là chủ ca, kiểm không còn khoản Chi Chờ xác nhận, kiểm giới hạn đếm lại CF-20.
3. Hợp lệ: ghi `Shift.FirstCountedCash` và `FirstCountedAt` (lần đầu) hoặc tăng `RecountCount` (các lần sau), ghi `LastViewedCountedCash`; tính `TotalCashIn`, `TotalCashOut`, `TotalDrop`, `TotalPayout`, `ExpectedCash`, `Difference` và bảng tổng hợp theo phương thức; trả cho form; lõi ghi nhật ký lần xem kèm số đã nhập. Lệnh KHÔNG ghi `CountedCash` vào `Shift`.
4. Form hiện các số lần đầu và khoá ô số đếm. Muốn đổi số đếm: bấm Đếm lại, các số ẩn lại, ô số đếm mở khoá, lần Xem kế tiếp tính là đếm lại.

**Đóng ca — key K27 `CloseShift` (`CA.Mo` → `CA.Dong` hoặc `CA.ChoDuyet`)** (M10-F02-CLOSE, bước hai)
1. Sau khi đã Xem chênh lệch, chủ ca nhập Lý do chênh lệch (bắt buộc khi chênh lệch khác 0) và Ghi chú tuỳ chọn, bấm Đóng ca: hộp xác nhận "Đóng ca với tiền mặt đếm [số], chênh lệch [số]?".
2. Bấm Xác nhận đóng ca: giao diện gửi lệnh mang `RequestId` của ý định, `CountedCash` và `ExpectedCashSeen` (là `ExpectedCash` đã trả ở lần Xem cuối).
3. Máy chủ tra `RequestId` (đã Thành công thì trả kết quả cũ), mở TX-14, kiểm `HotelId`, ca `Status` 0, người gọi là chủ ca, không còn khoản Chi Chờ xác nhận; tính lại số liệu; so `ExpectedCashSeen` với `ExpectedCash` vừa tính và so `CountedCash` với `LastViewedCountedCash` (khác thì `ERR-STATE`, không ghi gì); tính `Difference` và so với ngưỡng CF-05.
4. Không cần duyệt (|chênh lệch| không lớn hơn ngưỡng, hoặc chưa đặt ngưỡng): đổi `Shift.Status` sang 1 (`CA.Dong`) cùng các cột đóng ca (R-10-02-24); ghi EV-14 vào hàng đợi sự kiện trong cùng giao dịch; lõi ghi nhật ký `CloseShift`; commit; lưu kết quả theo `RequestId`. Màn hiện báo cáo tóm tắt và nút Xem báo cáo bàn giao ca (F-10-05).
5. Cần duyệt (|chênh lệch| lớn hơn ngưỡng): ghi một `ShiftCloseRequest` Pending và đổi `Shift.Status` từ 0 sang 2 (`CA.ChoDuyet`); KHÔNG phát EV-14; lõi ghi nhật ký `CloseShift`; commit. Màn hiện "Chênh lệch [số] vượt ngưỡng [ngưỡng], cần người thứ hai duyệt. Ca chưa đóng." và nút Rút yêu cầu đóng ca.

**Rút yêu cầu đóng ca — key K28 `WithdrawClose` (`CA.ChoDuyet` → `CA.Mo`)** (M10-F02-WITHDRAW)
1. Chủ ca có ca PendingClose bấm Rút yêu cầu đóng ca: hộp thoại có ô Lý do rút; giao diện sinh `RequestId` mới cho ý định này.
2. Nhập lý do rồi bấm Xác nhận rút. Máy chủ tra `RequestId`, mở TX-14, lấy khoá độc quyền dòng `Shift`, kiểm ca còn `Status` 2 và yêu cầu còn Pending (đã được duyệt hoặc từ chối thì `ERR-STATE`).
3. Hợp lệ: yêu cầu chuyển Withdrawn, ghi `DecisionNote` bằng lý do rút, `UpdatedDate`, `UpdatedUser`; ca về `Status` 0 và nhận giao dịch tiền mặt trở lại; lõi ghi nhật ký `WithdrawClose` kèm lý do; commit. Lần Xem chênh lệch sau đó tính là đếm lại.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-10-02-1 | Chức năng thuộc hai key: K27 `CloseShift` (`CA.Mo` → `CA.Dong` hoặc `CA.Mo` → `CA.ChoDuyet`, quyền `Shift/Close`) và K28 `WithdrawClose` (`CA.ChoDuyet` → `CA.Mo`, quyền `Shift/WithdrawClose`), tác nhân `THU_NGAN` (chủ ca); mỗi lệnh thành công ghi nhật ký với đúng hành động của key, cả hai kết cục của K27 ghi `CloseShift`. Ba trạng thái ứng với `Shift.Status`: `CA.Mo` 0, `CA.Dong` 1, `CA.ChoDuyet` 2. | 16_NEW_BusinessFlow §3 K27 K28, A-28, A-29, BR-M10-003 |
| R-10-02-2 | Hai kết cục của K27 do hệ thống quyết theo CF-05 (`ShiftSetting.DifferenceThreshold`): giá trị tuyệt đối của `Difference` LỚN HƠN ngưỡng thì sang `CA.ChoDuyet`; bằng ngưỡng hoặc nhỏ hơn thì đóng ngay; ngưỡng trống hoặc khách sạn chưa có dòng `ShiftSetting` thì không bao giờ cần duyệt. Người dùng không chọn kết cục. | BR-M10-030, A-29, CR-07, AC-M10-013 |
| R-10-02-3 | Xem chênh lệch và xem ca của tôi KHÔNG là key: Xem chênh lệch là bước con của K27 (ghi nhật ký thao tác của lõi kèm số đã nhập, không có giá trị riêng ở `EProcessLogAction`); tên quyền `Shift/ViewDifference` và `Shift/Current` [AI đề xuất]. | A-30, 16_NEW_BusinessFlow §2.15, BR-M10-065 |
| R-10-02-4 | Mọi lệnh và truy vấn chỉ xử lý khách sạn đang mở; máy chủ đối chiếu `HotelId` của ca, của yêu cầu đóng ca, của khoản nộp két / chi và của giao dịch được đọc với `HotelId` của lệnh, từ chối khi sai kể cả gọi thẳng API. | BR-M10-001, A-10 |
| R-10-02-5 | Đóng ca và Xem chênh lệch bằng chức năng này chỉ cho chủ ca (`UserId` bằng người thực hiện) khi `Status` 0. Người chưa có ca chưa đóng: nút khoá, hiện "Bạn chưa mở ca"; ca PendingClose: nút Đóng ca và Xem chênh lệch khoá, chỉ còn Rút yêu cầu; ca của người khác chỉ đóng bằng đóng cưỡng bức (F-10-04); gọi thẳng API sai người bị từ chối, không trả số nào và không ghi gì. | BR-M10-026, BR-M10-101, AC-M10-015, AC-M10-123 |
| R-10-02-6 | `CountedCash` là tiền mặt đang có trong két lúc bàn giao, sau khi đã ghi mọi khoản nộp két và chi tiền mặt của ca; bắt buộc, số nguyên đồng từ 0, tối đa 13 chữ số, lưu `decimal(15,2)`. Thiếu hoặc sai thì khoá nút Xem chênh lệch và hiện "Vui lòng nhập tiền mặt cuối ca đếm thực tế."; máy chủ kiểm lại độc lập với giao diện. | BR-M10-027, BR-M10-007, BR-M10-103, AC-M10-009 |
| R-10-02-7 | Đóng ca theo hai bước (đếm mù): bước một Xem chênh lệch (nhập `CountedCash`, hiện lần đầu các số), bước hai lệnh Đóng ca mang `CountedCash` và `ExpectedCashSeen`; nút Đóng ca chỉ mở sau khi đã Xem chênh lệch. `Difference` ghi vào ca luôn do máy chủ tính (`CountedCash` trừ `ExpectedCash`), không lấy từ form. | BR-M10-028, BR-M10-011, OQ-M10-009 (đã đóng) |
| R-10-02-8 | Phạm vi đếm mù: với ca chưa đóng, sáu số `TotalCashIn`, `TotalCashOut`, `TotalDrop`, `TotalPayout`, `ExpectedCash`, `Difference` chỉ hiện cho chủ ca trong kết quả của chính lệnh Xem chênh lệch ở màn Đóng ca (ẩn lại khi Đếm lại); mọi màn khác của chủ ca (Mở ca, danh sách ca, bảng giao dịch của ca) ẩn các số này cho tới khi ca Closed và máy chủ KHÔNG trả chúng trong phản hồi của các màn đó. Ca PendingClose: chủ ca thấy ở màn Đóng ca nội dung yêu cầu của chính mình (`CountedCash`, `ExpectedCash`, `Difference` đã gửi). | BR-M10-065, OQ-M10-016 (đã đóng) |
| R-10-02-9 | Lệnh Xem chênh lệch chạy trong TX-14 và chỉ chạy khi ca `Status` 0 (PendingClose hoặc Closed thì `ERR-STATE`, không ghi gì); người thực hiện PHẢI là chủ ca; không ghi `CountedCash` vào `Shift`; chỉ lệnh của chủ ca ghi dấu đếm vào ca (R-10-02-10); lệnh của quản lý ở F-10-04 chỉ tính, trả số và ghi nhật ký. | BR-M10-101, BR-M10-028, AC-M10-123 |
| R-10-02-10 | Mỗi lệnh Xem chênh lệch thành công của chủ ca: lần đầu ghi `Shift.FirstCountedCash` bằng số đếm và `FirstCountedAt` bằng giờ máy chủ (một lần, KHÔNG sửa sau); các lần sau tăng `RecountCount` thêm 1; luôn ghi `LastViewedCountedCash` bằng số vừa xem (cột nội bộ). Tất cả trong TX-14. | BR-M10-073, BR-M10-102, BR-M10-028, AC-M10-067 |
| R-10-02-11 | Mỗi lần bấm Xem chênh lệch ghi nhật ký thao tác của lõi kèm số đã nhập (người dùng, `HotelId`, thời điểm). | BR-M10-065, BR-M10-016 |
| R-10-02-12 | `RequestId` của lệnh Xem chênh lệch sinh mới khi người dùng sửa số đếm hoặc bấm Đếm lại và giữ khi bấm lại hoặc gửi lại sau khi mất kết nối; máy chủ lưu kết quả Thành công của lệnh Xem theo (`HotelId`, `RequestId`) nên gửi lại cùng `RequestId` trả đúng kết quả đã lưu, KHÔNG tăng `RecountCount` và không bị CF-20 chặn; lệnh bị chặn ở bước kiểm (CF-20, khoản chờ xác nhận, sai người) không lưu kết quả. | BR-M10-101, BR-M10-014, AC-M10-122 |
| R-10-02-13 | CF-20 (`ShiftSetting.MaxRecountCount`): khi khách sạn đã đặt N, `FirstCountedCash` của ca không trống và `RecountCount` không nhỏ hơn N thì lệnh Xem chênh lệch của chủ ca bị chặn "Bạn đã đếm lại [N] lần, bằng số lần tối đa. Hãy liên hệ quản lý để đóng cưỡng bức ca." và không ghi gì; lần Xem đầu của ca không tính là đếm lại; lần Xem sau khi yêu cầu đóng bị từ chối hoặc được rút tính là đếm lại; CF-20 trống thì không giới hạn; chủ ca đang xem kết quả của lần Xem cuối vẫn bấm Đóng ca được và nút Đếm lại khoá. CF-20 chỉ áp cho chủ ca, không áp cho quản lý đóng cưỡng bức; hạ N giữa chừng áp cho lần Xem kế tiếp. | BR-M10-074, BR-M10-053, CR-07, AC-M10-068, AC-M10-104 |
| R-10-02-14 | Xem chênh lệch ngay sau `ERR-STATE` do `ExpectedCash` đổi không làm chủ ca mất một lượt đếm: lệnh Xem mang thêm `RejectedCloseRequestId` (là `RequestId` của lệnh Đóng ca bị từ chối), và máy chủ chỉ miễn đếm lại khi cả bốn điều đúng: lệnh Đóng ca bị từ chối cùng `ShiftId` và khách sạn; kết quả đã lưu của nó là `ERR-STATE` với mã nguyên nhân `EXPECTED_CASH_DOI`; `CountedCash` của lệnh Xem bằng `CountedCash` của lệnh Đóng ca đó; `RejectedCloseRequestId` chưa được dùng (cờ đã dùng). `ERR-STATE` do số đếm khác lần Xem cuối (`SO_DEM_KHAC_LAN_XEM`) KHÔNG được miễn. | BR-M10-093, BR-M10-102, AC-M10-103, AC-M10-148 |
| R-10-02-15 | Lệnh Xem chênh lệch và lệnh Đóng ca (cả đóng không cần duyệt lẫn gửi yêu cầu duyệt) bị chặn khi ca còn khoản Chi tiền mặt chưa huỷ ở trạng thái Chờ xác nhận: "Còn [n] khoản chi tiền mặt chờ xác nhận, chưa đóng được ca. Hãy nhờ người thứ hai xác nhận hoặc huỷ khoản."; lệnh Xem bị chặn không tính vào `RecountCount`; điều kiện kiểm lại trong TX-14 sau khi lấy khoá `Shift`; khoản đã huỷ không còn là khoản chờ. | BR-M10-075, BR-M10-069, AC-M10-070 |
| R-10-02-16 | `ExpectedCash` bằng `OpeningCash` cộng `TotalCashIn` trừ `TotalCashOut` trừ `TotalDrop` trừ `TotalPayout`. Ca chưa đóng: tính ra mỗi lần xem, không lưu; ca Closed: giá trị tính tại lúc đóng được lưu vào `Shift.ExpectedCash` và không đổi. Số kỳ vọng có thể âm. | BR-M10-010, Shift.sql |
| R-10-02-17 | `TotalCashIn` và `TotalCashOut` chỉ tính từ giao dịch có `ShiftId` bằng mã ca, `IsCash` true và `HasRealCash` bằng 1: `TotalCashIn` là giá trị tuyệt đối của tổng `Total` âm (thanh toán, đặt cọc và đảo dấu của hoàn tiền), `TotalCashOut` là tổng `Total` dương (hoàn tiền và đảo dấu của thanh toán, đặt cọc); mỗi giao dịch tính theo dấu của chính nó nên thu rồi huỷ trong cùng ca cho cả hai tổng cùng một số và `ExpectedCash` vẫn đúng. Giao dịch không tiền mặt và phiếu thu công nợ đối tác (MOD-08) KHÔNG vào hai tổng; MOD-10 đọc sổ giao dịch dạng gom theo `ShiftId`, KHÔNG lọc trang, qua VW-05. | BR-M10-009, BR-M10-072, EP-14, AC-M10-143 |
| R-10-02-18 | `TotalDrop` là tổng `Amount` khoản Nộp két chưa huỷ; `TotalPayout` là tổng `Amount` khoản Chi tiền mặt chưa huỷ và KHÔNG Bị từ chối, kể cả khoản đang Chờ xác nhận (tiền đã ra khỏi két); khoản Bị từ chối bị loại khỏi `TotalPayout`, chênh lệch thiếu hiện ra khi đóng ca và chủ ca giải trình (mặc định đang dùng). | BR-M10-010, BR-M10-068, BR-M10-081, OQ-M10-021 |
| R-10-02-19 | Giao dịch đảo dấu của giao dịch tiền mặt bị huỷ thuộc ca đang mở của người huỷ; giao dịch gốc giữ `ShiftId` cũ, nên số liệu của ca đã đóng không đổi. Dòng sửa sổ (`HasRealCash` bằng 0, đảo dấu hoặc đối ứng của khoản tiền mặt thuộc ca đã chốt số đếm mà người huỷ xác nhận không có tiền thật) KHÔNG vào `TotalCashIn`, `TotalCashOut`, `ExpectedCash` và hiện thành một dòng riêng "Sửa sổ" ngoài hàng tổng ở bảng tổng hợp. | BR-M10-012, BR-M10-091, OQ-M10-033 (đã đóng) |
| R-10-02-20 | Bảng tổng hợp theo phương thức (hiện trong kết quả Xem chênh lệch) có một dòng cho mỗi dịch vụ thanh toán có giao dịch trong ca (tên là `ServiceName` đã chép vào giao dịch), cột Tiền mặt "có" khi `IsCash` true, số giao dịch thu và chi riêng, Thu, Chi, Thu trừ chi; dòng không tiền mặt hiện nhưng không vào `ExpectedCash`; hàng tổng các dòng tiền mặt khớp `TotalCashIn` và `TotalCashOut`; số liệu do MOD-10 cộng dồn từ dạng danh sách của VW-05, từng trang tối đa 100 dòng, cùng mốc đọc với lần đọc dạng gom. | BR-M10-046, BR-M10-072, BR-M10-091, OQ-M10-006 (đã đóng) |
| R-10-02-21 | `Difference` khác 0 (dương: đếm thừa, âm: đếm thiếu) thì `DifferenceReason` bắt buộc 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu cuối; thiếu thì khoá nút Đóng ca và hiện "Chênh lệch [số] khác 0, vui lòng nhập lý do."; `Difference` bằng 0 thì lý do không bắt buộc. Lý do đi vào `Shift.DifferenceReason` và vào EV-14. | BR-M10-029, BR-M10-011, BR-M10-103, AC-M10-010 |
| R-10-02-22 | Trong TX-14, sau khi lấy khoá độc quyền, máy chủ tính lại `ExpectedCash` và so với `ExpectedCashSeen`: khác nhau thì `ERR-STATE` ("Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại."), không ghi gì, kết quả lưu theo `RequestId` với mã nguyên nhân `EXPECTED_CASH_DOI` (giao dịch tiền mặt xen vào giữa lúc Xem và lúc Đóng). | BR-M10-028, BR-M10-014, AC-M10-016 |
| R-10-02-23 | Lệnh Đóng ca của chủ ca khi `Shift.LastViewedCountedCash` không trống PHẢI mang `CountedCash` bằng đúng số đó; khác thì `ERR-STATE` "Số đếm khác số bạn đã xem chênh lệch, vui lòng bấm Xem chênh lệch lại.", không ghi gì, mã nguyên nhân `SO_DEM_KHAC_LAN_XEM`; phép so này đứng sau phép so `ExpectedCashSeen`. `LastViewedCountedCash` trống (gọi thẳng API không qua Xem chênh lệch) thì vẫn đóng được và `FirstCountedCash` ghi bằng số đếm của chính lệnh đóng. | BR-M10-102, BR-M10-073, AC-M10-124, AC-M10-148 |
| R-10-02-24 | Đóng không cần duyệt (lưu đồ LF-M10-02): ghi `Shift.Status` 1, `ClosedAt` (giờ máy chủ UTC+7), `CloseKind` 0 (`Normal`), `ClosedByUserId` là chủ ca, `ApprovedByUserId` trống, `ExpectedCash`, `CountedCash`, `Difference`, `DifferenceReason`, `CloseNote`, `ThresholdAtClose` và `ThresholdAtCloseSet` (R-10-02-26), `FirstCountedCash` và `FirstCountedAt` (chỉ khi còn trống, bằng số đếm và giờ của chính lệnh đóng), `UpdatedDate`, `UpdatedUser`; hoặc mọi bước thành công hoặc không đổi gì. | BR-M10-032, BR-M10-011, BR-M10-073, Shift.sql |
| R-10-02-25 | Ca Closed bất biến: KHÔNG sửa, xoá hay mở lại; không có nút Xoá ca; sai thì sửa bằng giao dịch mới ở ca đang mở. Ca không có giao dịch nào vẫn đóng được (mọi tổng bằng 0, `ExpectedCash` bằng tiền đầu ca). | BR-M10-005, BR-M10-032, AC-M10-017 |
| R-10-02-26 | Ngưỡng đã áp lúc đóng: cùng lúc đổi `Shift.Status` sang 1, ghi `ThresholdAtClose` (trống được) bằng `ShiftSetting.DifferenceThreshold` đọc trong chính TX-14 của lệnh đóng và `ThresholdAtCloseSet` bằng 1 (kể cả khi chưa đặt ngưỡng); hai cột ghi một lần cùng lúc Closed, bất biến, nội bộ, chỉ kiểm NA-13 (b) của Đóng ngày đọc. | BR-M10-106, BR-M10-087, AC-M10-150 |
| R-10-02-27 | Vượt ngưỡng: lệnh Đóng ca KHÔNG đóng ca; trong cùng TX-14 ghi một `ShiftCloseRequest` ở `Status` 0 (Pending) với `HotelId`, `ShiftId`, `CountedCash`, `ExpectedCash`, `Difference`, `DifferenceReason`, `CloseNote`, `ThresholdAtRequest` (ngưỡng CF-05 tại lúc gửi) và `CreatedUser` là chủ ca, rồi đổi `Shift.Status` từ 0 sang 2; hiện "Chênh lệch [số] vượt ngưỡng [ngưỡng], cần người thứ hai duyệt. Ca chưa đóng."; KHÔNG phát EV-14 và không đóng ca. Đổi CF-05 sau lúc gửi không đổi yêu cầu đang chờ. | BR-M10-030, BR-M10-037, BR-M10-036, AC-M10-013 |
| R-10-02-28 | Tối đa MỘT yêu cầu Pending cho mỗi ca (chỉ mục duy nhất lọc `UX_ShiftCloseRequest_ShiftId_Pending` là chốt cuối). Khi ca ở PendingClose: chủ ca không gửi thêm yêu cầu, không Sửa tiền đầu ca, không ghi hay huỷ khoản nộp két / chi; giao dịch tiền mặt bị chặn (`CA_CHO_DUYET` ở F-10-07) còn giao dịch không tiền mặt vẫn gắn `ShiftId` của ca; chủ ca chỉ còn Rút yêu cầu đóng ca. | BR-M10-031, BR-M10-055, BR-M10-056, ShiftCloseRequest.sql |
| R-10-02-29 | Rút yêu cầu đóng ca (K28) chỉ cho chủ ca của ca PendingClose: `WithdrawReason` bắt buộc 1 đến 500 ký tự, thiếu thì khoá nút và hiện "Vui lòng nhập lý do rút yêu cầu."; yêu cầu chuyển Withdrawn (3), ghi `DecisionNote` bằng lý do rút, `UpdatedDate`, `UpdatedUser` (là chủ ca); ca về `Status` 0 và nhận giao dịch tiền mặt trở lại; yêu cầu đã được duyệt hoặc từ chối trước đó thì `ERR-STATE`. | BR-M10-031, BR-M10-103, AC-M10-125 |
| R-10-02-30 | Sau khi yêu cầu bị từ chối hoặc được rút, lần Xem chênh lệch kế tiếp của chủ ca tính là đếm lại (tăng `RecountCount`) và chịu giới hạn CF-20: khi `RecountCount` đã bằng N chủ ca không còn đóng được bằng chức năng này và ca chỉ còn đóng bằng đóng cưỡng bức của quản lý (F-10-04). | BR-M10-074, BR-M10-031, BR-M10-036, AC-M10-069 |
| R-10-02-31 | EV-14 (ca được đóng) ghi vào hàng đợi sự kiện trong CÙNG giao dịch đóng ca khi ca sang Closed (đóng không cần duyệt), không đồng bộ; mã đối tượng là `ShiftId`; payload gồm người dùng chủ ca, `ClosedByUserId` (là chủ ca), các tổng, `ExpectedCash`, `CountedCash`, `Difference`, `DifferenceReason`, `FirstCountedCash`, `RecountCount`; MOD-10 chỉ phát, không gọi MOD-14. Gửi yêu cầu duyệt và Rút yêu cầu KHÔNG phát EV-14. Phát qua outbox của lõi [chờ A-55]. | BR-M10-063, EV-14, A-55 |
| R-10-02-32 | Mọi lệnh ghi (Xem chênh lệch, Đóng ca, Rút yêu cầu) là một đơn vị nguyên tử trong TX-14: lấy khoá chia sẻ `TimeSystem` trước (để không xen vào Đóng ngày), rồi khoá độc quyền dòng `Shift`; nên Đóng ca chờ các giao dịch ghi tiền và huỷ giao dịch đang giữ khoá chia sẻ `Shift` (TX-05, TX-07); không giao dịch nào gắn vào ca đã Closed. Lệnh của ca không so ngày hệ thống nên không có `ERR-DAY`. | BR-M10-015, BR-M10-057, TX-14, AC-M10-046 |
| R-10-02-33 | Lệnh chờ khoá chia sẻ `TimeSystem` mà Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ quá thời hạn (CF-31 giây cộng 5 giây; MOD-10 đọc `Hotel.GateRunTimeoutSeconds`, trống đọc 60) nhận `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút", không ghi gì, giữ form và `RequestId`; `ERR-BUSY` không lưu theo `RequestId`. | BR-M10-015, BR-M10-014, CF-31 |
| R-10-02-34 | Lệnh Đóng ca và Rút yêu cầu mang `RequestId` sinh MỘT lần khi mở màn hoặc hộp thoại và giữ khi bấm lại, gửi lại hoặc tải lại; máy chủ tra (`HotelId`, `RequestId`) TRƯỚC khi so `ExpectedCashSeen`, trạng thái ca hay lấy khoá độc quyền: gửi lại sau khi lần đầu đã commit trả kết quả lần đầu (`ERR-DUP`), không ghi lần hai và không nhận `ERR-STATE` oan. Chỉ kết quả Thành công và `ERR-STATE` được lưu; `ERR-BUSY` và mọi từ chối khác (chưa mở ca, CF-20, khoản chờ xác nhận, đầu vào sai) không lưu; sau `ERR-STATE` giao diện sinh `RequestId` mới. | BR-M10-014, DC-08, INV-19, AC-M10-125 |
| R-10-02-35 | Lệnh Đóng ca và Đóng cưỡng bức bị `ERR-STATE` còn giữ các cột phụ của `CommandRequest` do MOD-10 khai: mã nguyên nhân (`EXPECTED_CASH_DOI` hoặc `SO_DEM_KHAC_LAN_XEM`), `ShiftId`, `CountedCash` của lệnh và cờ đã dùng của `RejectedCloseRequestId`. Bảng nền tảng chưa có hai cột `ShiftId` và `CountedCash`: thêm bằng script migration khi sinh mã (CR-01, A-63, Q-66). | BR-M10-093, BR-M10-102, CR-01, Q-66 |
| R-10-02-36 | Máy chủ kiểm đầu vào độc lập với giao diện, trước khi lấy khoá: `CountedCash` là số nguyên đồng từ 0, tối đa 13 chữ số; `DifferenceReason`, `WithdrawReason` bỏ khoảng trắng đầu cuối rồi đếm, 1 đến 500 ký tự; `CloseNote` tối đa 500 ký tự, quá thì "Ghi chú tối đa 500 ký tự."; sai thì từ chối kèm thông điệp của chính trường và không ghi gì. | BR-M10-103, DC-11 |
| R-10-02-37 | Nhật ký: Đóng ca (cả hai kết cục), Xem chênh lệch và Rút yêu cầu sinh nhật ký thao tác do lõi ghi cùng giao dịch, kèm `HotelId`, người thực hiện, thời điểm; Đóng ca kèm giá trị trước và sau; Rút yêu cầu kèm lý do. Nhật ký đổi giá trị ghi vào `adm.Log` của lõi, MỘT dòng mỗi trường đổi (ví dụ `Shift.Status`: 0 → 1), `ObjectType` / `ObjectId` là chức năng / bản ghi, `DepartmentId` là khách sạn; không có bảng `AuditLog`. Chức năng không chứa cột cá nhân của `Customer` nên ghi đầy đủ "cũ → mới" (Q-62 điểm 1 không áp dụng). | BR-M10-016, BR-M10-065, A-67, Q-62 |
| R-10-02-38 | Ca chưa đóng có `OpenedAt` cách giờ hiện tại hơn `ShiftSetting.MaxShiftHours` giờ (CF-45; trống hoặc chưa có dòng đọc 24) thì màn hiện cảnh báo "Ca đã mở quá [n] giờ, hãy đóng ca."; cảnh báo KHÔNG chặn Đóng ca hay thao tác nào. | BR-M10-064, BR-M10-097 |
| R-10-02-39 | Bảng khoản nộp két và chi tiền mặt của ca (đọc chung với F-10-08) phân trang, lọc, sắp và đếm ở máy chủ (DC-14, mặc định 50 dòng, tối đa 100); khoản ghi sau `Shift.FirstCountedAt` mang nhãn "Ghi sau lần đếm đầu", khoản huỷ sau mốc đó mang nhãn "Huỷ sau lần đếm đầu"; dấu tính ra khi hiển thị, không lưu cột; ca chưa có `FirstCountedAt` không có dấu. | BR-M10-072, BR-M10-094, DC-14 |
| R-10-02-40 | MOD-10 KHÔNG ghi `Transaction`, không tạo giao dịch tiền, không chuyển tiền giữa các ca, không đóng ca tự động theo giờ hay khi Đóng ngày; Đóng ca chỉ đổi dữ liệu của ca; `Transaction.ShiftId` do MOD-08 ghi. | BR-M10-017, BR-M10-008, INV-18 |
| R-10-02-41 | Sau Đóng ca thành công (Closed), màn hiện báo cáo tóm tắt của ca (chủ ca thấy đủ số vì ca Closed) và nút Xem báo cáo bàn giao ca điều hướng sang F-10-05; chủ ca có thể Mở ca mới (F-10-01). | BR-M10-032, BR-M10-065 |
| R-10-02-42 | Khi gọi thẳng API không qua Xem chênh lệch mà kết cục là Chờ duyệt đóng, SRS chưa nói `FirstCountedCash` ghi lúc gửi yêu cầu hay lúc Duyệt; đang theo LF-M10-02 bước 6: ghi lúc ca sang Closed (Duyệt, F-10-03) bằng `CountedCash` của yêu cầu, và chỉ khi còn trống. | BR-M10-073, LF-M10-02 [AI đề xuất] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `CountedCash` thiếu, âm, có phần thập phân, quá 13 chữ số | COUNTED_CASH_INVALID | "Vui lòng nhập tiền mặt cuối ca đếm thực tế.", khoá nút Xem chênh lệch, không ghi |
| Người dùng chưa có ca chưa đóng | CA_CHUA_MO [AI đề xuất; đổi từ NO_OPEN_SHIFT theo C2, Q-73] | "Bạn chưa mở ca", khoá nút, không ghi |
| Không phải chủ ca (gọi thẳng API) | NOT_OWNER [AI đề xuất tên mã] | Từ chối, không trả số nào, không ghi |
| Ca không còn `Status` 0 (PendingClose hoặc Closed) khi Xem hoặc Đóng | ERR-STATE | "Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại."; lưu theo `RequestId`; tải lại màn |
| Còn khoản Chi tiền mặt chờ xác nhận | PENDING_PAYOUT [AI đề xuất tên mã] | "Còn [n] khoản chi tiền mặt chờ xác nhận, chưa đóng được ca. Hãy nhờ người thứ hai xác nhận hoặc huỷ khoản."; không ghi, không tính đếm lại, không lưu theo `RequestId` |
| Hết số lần đếm lại theo CF-20 | RECOUNT_LIMIT [AI đề xuất tên mã] | "Bạn đã đếm lại [N] lần, bằng số lần tối đa. Hãy liên hệ quản lý để đóng cưỡng bức ca."; không ghi; không lưu theo `RequestId` |
| `ExpectedCash` tính lại khác `ExpectedCashSeen` | ERR-STATE (mã nguyên nhân `EXPECTED_CASH_DOI`) | Không ghi; lưu theo `RequestId`; giao diện giữ số đã nhập, sinh `RequestId` mới, cho Xem lại kèm `RejectedCloseRequestId` không tính đếm lại |
| `CountedCash` của lệnh Đóng ca khác `LastViewedCountedCash` | ERR-STATE (mã nguyên nhân `SO_DEM_KHAC_LAN_XEM`) | "Số đếm khác số bạn đã xem chênh lệch, vui lòng bấm Xem chênh lệch lại."; không ghi; lần Xem sau vẫn tính đếm lại |
| `Difference` khác 0 mà thiếu `DifferenceReason` | DIFFERENCE_REASON_REQUIRED | "Chênh lệch [số] khác 0, vui lòng nhập lý do.", khoá nút Đóng ca, không ghi |
| `CloseNote` quá 500 ký tự; lý do quá 500 ký tự | LENGTH | "Ghi chú tối đa 500 ký tự." hoặc câu độ dài dưới ô, không ghi |
| Chênh lệch vượt ngưỡng CF-05 | (không là lỗi) | Gửi yêu cầu duyệt: "Chênh lệch [số] vượt ngưỡng [ngưỡng], cần người thứ hai duyệt. Ca chưa đóng."; ca sang `CA.ChoDuyet` |
| Rút yêu cầu: thiếu lý do | WITHDRAW_REASON_REQUIRED | "Vui lòng nhập lý do rút yêu cầu.", khoá nút, không ghi |
| Rút yêu cầu: ca đã Closed hoặc về Open, yêu cầu đã được duyệt hoặc từ chối | ERR-STATE | Không ghi; lưu theo `RequestId`; tải lại màn |
| Chờ khoá `TimeSystem` quá (CF-31 cộng 5 giây) | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ form và `RequestId`; không lưu theo `RequestId` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên.", không ghi lần hai |
| Ca hoặc yêu cầu thuộc khách sạn khác, hoặc `HotelId` lệch | HOTEL_MISMATCH [AI đề xuất tên mã] | Từ chối ở máy chủ, không ghi |
| Người dùng không có quyền `Shift/Close`, `Shift/ViewDifference` hoặc `Shift/WithdrawClose` | FORBIDDEN [AI đề xuất] | Không dùng được nút; gọi thẳng API bị từ chối |
| Lõi từ chối ghi nhật ký | LOG_FAILED [AI đề xuất tên mã] | Hoàn tác giao dịch; "Đóng ca không thành công, chưa đổi gì. Thử lại hoặc báo quản lý." [AI đề xuất câu chữ] |

## Phạm vi dữ liệu & quyền
- Chủ ca thấy và thao tác ca CỦA CHÍNH MÌNH ở khách sạn đang mở; không thấy ca của người khác ở màn này; không thấy dữ liệu của khách sạn khác (A-10).
- Đếm mù (R-10-02-8): sáu số tiền mặt kỳ vọng chỉ hiện cho chủ ca trong kết quả lệnh Xem chênh lệch; người dùng khác chủ ca (quản lý, kế toán) thấy ở các màn danh sách ca và báo cáo bàn giao (F-10-05), không thuộc phạm vi tệp này.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K27 `Shift/Close`, K28 `Shift/WithdrawClose`; xem ca của tôi `Shift/Current` và lệnh Xem chênh lệch `Shift/ViewDifference` là thao tác không phải key [AI đề xuất tên]. Mã truy vết SRS (không dùng làm tên quyền): M10-F02-VIEW, M10-F02-CLOSE, M10-F02-WITHDRAW.
- Luồng phẳng (D12): chưa chặn vai nào; SRS ghi tác nhân Lễ tân và Thu ngân, tệp luồng chốt Thu ngân (A-28).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Shift` | SELECT | `Id`, `HotelId`, `UserId`, `Status`, `OpenedAt`, `OpeningCash`, `ShiftDefinitionId`, `FirstCountedCash`, `FirstCountedAt`, `RecountCount`, `LastViewedCountedCash` — ca chưa đóng của chủ ca; khoá độc quyền dòng trong TX-14 |
| `Shift` | UPDATE | Xem chênh lệch: `FirstCountedCash`, `FirstCountedAt` (lần đầu), `RecountCount`, `LastViewedCountedCash`. Đóng không cần duyệt: `Status` (0 → 1), `ClosedAt`, `CloseKind` (0), `ClosedByUserId`, `ExpectedCash`, `CountedCash`, `Difference`, `DifferenceReason`, `CloseNote`, `ThresholdAtClose`, `ThresholdAtCloseSet`, `FirstCountedCash`, `FirstCountedAt` (khi còn trống), `UpdatedDate`, `UpdatedUser`. Gửi yêu cầu: `Status` (0 → 2). Rút: `Status` (2 → 0). `ApprovedByUserId` để trống |
| `ShiftCloseRequest` | INSERT | `HotelId`, `ShiftId`, `Status` (0), `CountedCash`, `ExpectedCash`, `Difference`, `DifferenceReason`, `CloseNote`, `ThresholdAtRequest`, `CreatedDate`, `CreatedUser` — khi vượt ngưỡng |
| `ShiftCloseRequest` | SELECT / UPDATE | SELECT: yêu cầu Pending của ca (hiện nội dung yêu cầu cho chủ ca, kiểm khi Rút). UPDATE khi Rút: `Status` (0 → 3), `DecisionNote`, `UpdatedDate`, `UpdatedUser` |
| `ShiftCashMovement` | SELECT | `Id`, `HotelId`, `ShiftId`, `Type`, `Amount`, `Reason`, `Recipient`, `IsVoided`, `VoidReason`, `ApprovalStatus`, `CreatedDate`, `CreatedUser`, `UpdatedDate` — bảng khoản của ca, tính `TotalDrop`, `TotalPayout`, đếm khoản Chờ xác nhận; không ghi (ghi và huỷ khoản thuộc F-10-08) |
| `ShiftSetting` | SELECT | `DifferenceThreshold` (CF-05), `MaxRecountCount` (CF-20), `MaxShiftHours` (CF-45); chưa có dòng đọc là không ngưỡng, không giới hạn đếm lại, 24 (CR-07) |
| `Transaction` | SELECT | Đọc qua VW-05 theo `ShiftId`: `Id`, `ServiceId`, `ServiceName`, `Nature`, `PaymentKind`, `IsCash`, `Total`, `ShiftId`, `ReferentType`, `DateSystem`, `HasRealCash` — không ghi, không sửa |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) — thời hạn chờ khoá `TimeSystem` |
| `TimeSystem` | SELECT (khoá chia sẻ) | Chỉ lấy khoá chia sẻ dòng của khách sạn trong TX-14, không đọc cột để trả ra, không so ngày hệ thống |
| `CommandRequest` | SELECT / INSERT / UPDATE | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode` (`EXPECTED_CASH_DOI`, `SO_DEM_KHAC_LAN_XEM`), `ResultJson` (kể cả kết quả lệnh Xem), `IsUsed` (cờ của `RejectedCloseRequestId`), `CreatedDate`. CẦN THÊM bằng script migration (CR-01, Q-66): `ShiftId` và `CountedCash` của lệnh Đóng ca và Đóng cưỡng bức |
| `adm.Log` (lõi) | INSERT | Nhật ký thao tác (kể cả mỗi lần Xem chênh lệch) và nhật ký đổi giá trị từng trường (A-67), cùng TX-14; lỗi ghi thì hoàn tác |

Sự kiện EV-14 (ca được đóng) phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS nên không khai ở `tables:`. Người nhận EV-14 là thông báo (MOD-14, F-14-06; bảng đã có ở `sql-table/`, A-74), MOD-10 không đọc dữ liệu của MOD-14. Báo cáo bàn giao ca (in) thuộc F-10-05; báo cáo ca của MOD-15 chỉ đọc khung nhìn VW-11 (MOD-15 đã có tệp F-15-*; F-15-08 và F-15-18 ghi không đọc VW-11: chưa đối chiếu).

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`detail-dialog` họ TRANG, `child-grid`, `readonly-table`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/detail-dialog.md`, `confirm.md`, `form-dialog.md`); ô, nút, cột và thông điệp lấy từ bảng Hành động và nút, Trường dữ liệu và Luồng của SRS (`04_F02_dong-ca`). **SRS chỉ mô tả bằng chữ, không có mockup** (giao diện cũ không có màn ca; SRS ghi màn hình, nút và thông điệp là thiết kế mới của người viết), nên bố cục chi tiết là thiết kế mới của AI (D10). Khung FE chưa có kiểu "trang nhập số đếm, xem kết quả đối soát rồi đóng": M1 mượn khuôn họ TRANG của `detail-dialog` kèm khối `child-grid` chỉ xem và `readonly-table`, chưa kiểm template khớp hoàn toàn (D4); nhãn nút và nhãn ô của hộp lõi `confirmWithNote` chưa kiểm khả năng đổi.

**Màn và luồng.** M1 Màn Đóng ca (trang, ba thẻ xếp dọc) có bốn trạng thái: Đang mở (đếm và đối soát) · Chờ duyệt đóng · Vừa đóng (báo cáo tóm tắt) · Chưa mở ca. Từ M1: bấm **Đóng ca** → M2 Hộp xác nhận đóng ca (`confirm`, `dialog-md`); bấm **Rút yêu cầu đóng ca** (chỉ ở trạng thái Chờ duyệt đóng) → M3 Hộp rút yêu cầu (`confirmWithNote`, `dialog-md`). Lối phụ: liên kết sang ghi khoản nộp két / chi (F-10-08), sang Mở ca (F-10-01) khi chưa có ca, sang báo cáo bàn giao ca (F-10-05) sau khi đóng. Không có màn xem riêng: M1 đã là màn xem (D11).

**M1 — Màn Đóng ca, trạng thái Đang mở.** Đầu trang: tiêu đề "Đóng ca" kèm tên khách sạn; nút `Làm mới` (viền). Ba thẻ `g-card--titled` xếp dọc, trang cuộn tự nhiên:
- Thẻ **Ca của tôi** (`ct-info layout="inline"`): Giờ mở · Thời gian đã mở · Tiền mặt đầu ca · Ca (tên ca định nghĩa, trống "Không chọn ca"); `g-note` cảnh báo "Ca đã mở quá [n] giờ, hãy đóng ca." khi quá `MaxShiftHours`. KHÔNG có ô tiền mặt kỳ vọng.
- Thẻ **Nộp két và chi tiền mặt của ca** (`child-grid` chỉ xem, phân trang 50 dòng): STT · Loại (pill xám: "Nộp két" / "Chi tiền mặt") · Số tiền · Lý do · Người nhận · Trạng thái (pill: "Hiệu lực" xanh, "Chờ xác nhận" vàng, "Đã xác nhận" xanh, "Bị từ chối" đỏ nhạt, "Đã huỷ" xám) · Giờ ghi (chữ phụ "Ghi sau lần đếm đầu" hoặc "Huỷ sau lần đếm đầu" khi có). Không có nút Thêm, Huỷ khoản ở đây (thuộc F-10-08); đầu thẻ có liên kết văn bản "Ghi khoản nộp két / chi tiền mặt". Rỗng: "Ca này chưa có khoản nộp két hay chi tiền mặt".
- Thẻ **Đếm tiền và đối soát**: `g-note` tông lỗi ở đầu thẻ khi còn khoản chờ ("Còn [n] khoản chi tiền mặt chờ xác nhận, chưa đóng được ca. Hãy nhờ người thứ hai xác nhận hoặc huỷ khoản.") và khoá cả hai nút; ô **Tiền mặt cuối ca đếm thực tế*** (ô số nguyên không âm, ≤ 13 chữ số, có dấu phân cách hàng nghìn; khoá sau khi Xem); nút `Xem chênh lệch` (chính; khoá khi số đếm chưa hợp lệ, khi còn khoản chờ, khi hết số lần đếm lại, khi đang xử lý) và nút `Đếm lại` (viền; chỉ hiện sau khi đã Xem; khoá khi `RecountCount` không nhỏ hơn CF-20, kèm chú thích "Bạn đã đếm lại [N] lần, bằng số lần tối đa. Hãy liên hệ quản lý để đóng cưỡng bức ca."). Sau Xem chênh lệch hiện **khối kết quả** (ẩn lại khi Đếm lại): `ct-info layout="table" [bordered] columns="2"` gồm Tiền đầu ca · Tổng thu tiền mặt · Tổng chi tiền mặt · Nộp két · Chi tiền mặt · Tiền mặt kỳ vọng · Tiền đếm · Chênh lệch (pill: "Khớp" xanh khi 0, "Thừa" vàng khi dương, "Thiếu" đỏ nhạt khi âm; chỉ pill này có màu) · Ngưỡng cần duyệt (khi có CF-05); dưới là bảng **Tổng hợp theo phương thức** (`readonly-table`): Phương thức · Tiền mặt (Có / Không) · Số giao dịch thu · Số giao dịch chi · Thu · Chi · Thu trừ chi, hàng "Tổng tiền mặt" và dòng riêng "Sửa sổ (không có tiền mặt thật)" nằm ngoài hàng tổng. Rồi ô **Lý do chênh lệch*** (nhiều dòng, ≤ 500, đếm ký tự; chỉ hiện khi chênh lệch khác 0, bắt buộc), ô **Ghi chú** (nhiều dòng, ≤ 500, đếm ký tự) và nút `Đóng ca` (chính; chỉ mở sau khi đã Xem; khoá khi lý do chưa hợp lệ, khi Ghi chú quá 500 hoặc đang xử lý).

**M1 — các trạng thái khác.** Chờ duyệt đóng: thẻ 3 thay bằng thẻ **Yêu cầu đóng ca đang chờ duyệt** (`ct-info layout="table"`: Giờ gửi · Tiền đếm · Tiền kỳ vọng · Chênh lệch · Ngưỡng lúc gửi · Lý do chênh lệch · Ghi chú) kèm `g-note` tông thông tin "Ca đang chờ duyệt đóng" và nút `Rút yêu cầu đóng ca` (viền); nút Đóng ca và Xem chênh lệch không hiện. Vừa đóng: thẻ 3 thay bằng thẻ **Báo cáo tóm tắt** (cùng các hàng của khối kết quả, kèm Giờ đóng) và nút `Xem báo cáo bàn giao ca`; làm mới thì M1 về trạng thái Chưa mở ca. Chưa mở ca: `g-empty-state` "Bạn chưa mở ca" kèm nút `Mở ca` (sang F-10-01). Nạp: `g-skeleton`; lỗi tải: `g-error-state` kèm `Thử lại`.

**M2 — Hộp xác nhận đóng ca (`confirm`, `dialog-md`).** Thứ tự thân theo `confirm.md` (hậu quả, đối tượng, footer): `g-note` thông tin "Đóng ca với tiền mặt đếm [số], chênh lệch [số]?" (có dòng thêm "Ca đã đóng không sửa được." và, khi |chênh lệch| lớn hơn ngưỡng, "Chênh lệch vượt ngưỡng [ngưỡng]: ca chuyển sang Chờ duyệt đóng, cần người thứ hai duyệt." [AI đề xuất]); khung `ct-info layout="table" [bordered] labelWidth="96px"`: Tiền đếm · Chênh lệch · Lý do. Nút `Xác nhận đóng ca` (chính, không phải nút nguy hiểm), `Hủy`; khi đang gửi nút quay vòng, `Hủy` khoá; lỗi giữ hộp.

**M3 — Hộp rút yêu cầu (`confirmWithNote`, `dialog-md`).** Hậu quả `g-note`: "Ca về trạng thái Đang mở để bạn đếm lại; yêu cầu đóng ca bị rút." Ô ghi chú bắt buộc (≤ 500, đếm ký tự) cho Lý do rút. Nút `Xác nhận rút` (chính), `Hủy`.

**Thông báo.** Sau gửi yêu cầu: `g-note` tông cảnh báo đầu M1 "Chênh lệch [số] vượt ngưỡng [ngưỡng], cần người thứ hai duyệt. Ca chưa đóng." và toast cảnh báo; sau đóng ngay: toast "Đã đóng ca."; sau rút: toast "Đã rút yêu cầu đóng ca, ca về trạng thái Đang mở." `ERR-STATE` ở M2: đóng hộp, `g-note` lỗi đầu M1 "Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại." (với mã `EXPECTED_CASH_DOI`: giữ số đã nhập, nút Xem chênh lệch nhắc "Xem lại số kỳ vọng mới"), giữ số đã nhập; `ERR-BUSY`: giữ hộp, "Hệ thống đang đóng ngày, thử lại sau ít phút".

**Hình phác (M1 đang mở / M2).**
```
 M1  Đóng ca · KS Demo                                                          [Làm mới]
 Ca của tôi     Giờ mở 07:00 21/11/2026 · Đã mở 9 giờ 30 phút · Tiền đầu ca 2,000,000
 Nộp két và chi tiền mặt của ca                          [Ghi khoản nộp két / chi tiền mặt]
  STT Loại          Số tiền   Lý do           Người nhận  Trạng thái      Giờ ghi
   1  Nộp két      1,000,000  Nộp két sáng    Kế toán     [Hiệu lực]      10:05
   2  Chi tiền mặt   200,000  Mua nước        —           [Hiệu lực]      11:20
 Đếm tiền và đối soát
  Tiền mặt cuối ca đếm thực tế*  [ 3,850,000 ]   [Xem chênh lệch]  [Đếm lại]
  Tiền đầu ca 2,000,000 | Tổng thu 2,500,000 | Tổng chi 300,000 | Nộp két 1,000,000 | Chi 200,000
  Tiền mặt kỳ vọng 3,000,000 | Tiền đếm 3,850,000 | Chênh lệch [Thừa] +850,000 | Ngưỡng 100,000
  Phương thức      Tiền mặt  SL thu SL chi      Thu       Chi   Thu trừ chi
  Tiền mặt         Có          3     1      2,500,000  300,000  2,200,000
  Lý do chênh lệch*  [ Khách trả thừa chưa hoàn lại ... ]  0/500
  Ghi chú            [ ................................. ]  0/500
                                                                          [Đóng ca]
 M2 (md)  Đóng ca?   Đóng ca với tiền mặt đếm 3,850,000, chênh lệch +850,000?
                     (!) Vượt ngưỡng 100,000: ca chuyển sang Chờ duyệt đóng.
                                                          [Hủy] [Xác nhận đóng ca]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-10-02-1 | M1 là MỘT trang cuộn gồm ba thẻ xếp dọc (xem ca, khoản, đếm và đối soát), đúng thứ tự luồng SRS; mượn khuôn họ TRANG của `detail-dialog`, chưa kiểm template khung khớp hoàn toàn | Hộp `dialog-xl` mở từ nút Đóng ca ở màn Mở ca: một chỗ cho cả Mở ca và Đóng ca nhưng lệch SRS (hai chức năng, hai màn) và hộp xl chật cho bảng khoản cùng bảng tổng hợp |
| UI-10-02-2 | Kết quả đối soát hiện NGAY TRONG thẻ "Đếm tiền và đối soát" (không hộp riêng); ô số đếm khoá sau Xem chênh lệch và các số ẩn lại khi Đếm lại; SRS gọi chỗ này là "hộp thoại" nhưng cũng đặt ô số đếm và các số cùng một nơi | Hộp riêng `dialog-lg` "Kết quả đối soát" mở sau Xem chênh lệch, chứa ô lý do và nút Đóng ca: tách việc nhập và việc xem số, thêm một hộp chồng lên trang |
| UI-10-02-3 | Bảng khoản dùng `child-grid` chỉ xem (lấy qua `SearchPaged`, phân trang 50) vì khoản là con 1-N của ca; chưa kiểm template khớp khi M1 không phải hộp master-detail | `readonly-table` không phân trang: khung đã thu hẹp, không cho con 1-N; bỏ bảng khoản khỏi M1 và chỉ có liên kết sang F-10-08: lệch SRS (M10-F02-VIEW đòi bảng này) |
| UI-10-02-4 | Hộp xác nhận đóng ca (M2) là `confirm` kèm khung đối tượng và dòng cảnh báo vượt ngưỡng (nêu ngưỡng sớm hơn chữ SRS) | Chỉ một câu đúng chữ SRS "Đóng ca với tiền mặt đếm [số], chênh lệch [số]?" và nêu kết cục Chờ duyệt đóng sau khi bấm: đúng chữ SRS nhưng chủ ca chỉ biết ca chưa đóng sau khi đã xác nhận |
| UI-10-02-5 | Hiện ô "Ngưỡng cần duyệt" trong khối kết quả sau Xem chênh lệch (SRS có trường `DifferenceThreshold` chỉ hiển thị) | Chỉ nêu ngưỡng trong thông điệp sau khi gửi yêu cầu: chủ ca không biết trước kết cục; hoặc không hiện ngưỡng ở M1 để chủ ca không "đếm cho vừa ngưỡng" |
| UI-10-02-6 | Rút yêu cầu dùng `confirmWithNote` của lõi (ghi chú bắt buộc ≤ 500, nút phụ "Hủy" viết cứng khớp chữ SRS); nhãn ô ghi chú của hộp lõi là "Ghi chú (bắt buộc)", lệch chữ "Lý do rút" của SRS (chưa kiểm tham số hoá nhãn) | Hộp tự dựng theo `fe-patterns` §B18: đúng nhãn "Lý do rút" nhưng tốn công hơn, mất hành vi sẵn có |
| UI-10-02-7 | Chênh lệch hiện bằng pill "Khớp / Thừa / Thiếu" (màu duy nhất của khối kết quả), kèm số có dấu | Chỉ số có dấu, không pill: gọn hơn nhưng người đếm khó nhận ra thiếu hay thừa nhanh |
| UI-10-02-8 | Trạng thái "Vừa đóng" giữ thẻ Báo cáo tóm tắt và nút Xem báo cáo bàn giao ca cho tới khi người dùng làm mới hoặc rời màn, rồi M1 về "Bạn chưa mở ca" | Tự chuyển ngay sang báo cáo bàn giao ca (F-10-05) sau khi đóng: bớt một bước nhưng mất thẻ tóm tắt của SRS (BR-M10-032) |
| UI-10-02-9 | Nhãn "Hủy" theo chữ SRS MOD-10 và hộp lõi viết cứng "Hủy"; các tệp khác của dự án có chỗ ghi "Huỷ" | Thống nhất "Huỷ" toàn dự án: đổi chữ ở SRS khi sinh mã; hộp lõi không tham số hoá nhãn nên không đổi được ở hộp lõi |
| UI-10-02-10 | Không có Xuất / Nhập Excel và không in ở M1 (in báo cáo bàn giao ở F-10-05); không có nút Lịch sử ở M1 (nhật ký xem ở nhật ký lõi và danh sách ca) | Thêm `Xuất Excel` bảng khoản hoặc nút in tóm tắt: ngoài SRS, cần endpoint `Export` / mẫu in mới |

## Còn mở
- Đã sửa theo soát chéo: mã lỗi "chưa mở ca" là `CA_CHUA_MO` (C2; trước là `NO_OPEN_SHIFT`), khớp F-10-07 R-10-07-18 và F-10-08.
- Chưa đối chiếu giữa F-10-02 / F-10-07 và F-15: tệp này (mục Tác động bảng) nêu báo cáo ca của MOD-15 chỉ đọc khung nhìn VW-11, còn F-15-08 và F-15-18 ghi MOD-15 KHÔNG đọc VW-11. Chưa sửa nghĩa; cần đối chiếu và quyết một phía.
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- OQ-M10-021 (SRS) — khoản Chi Bị từ chối có còn trừ vào tiền kỳ vọng không: đang dùng mặc định "không trừ" (loại khỏi `TotalPayout`, R-10-02-18); chênh lệch thiếu hiện ra khi đóng ca và chủ ca giải trình. Chốt thì đổi R-10-02-18 và F-10-08 cùng lúc.
- A-81 (bảng đợt 4): `CommandRequest` (bảng nền tảng) CHƯA có hai cột phụ `ShiftId` và `CountedCash` của lệnh Đóng ca (SRS nêu để miễn đếm lại ở BR-M10-093); đã có `ReasonCode` và `IsUsed`. Thêm bằng script migration ở GĐ 6 (CR-01, A-63), không sửa `CommandRequest.sql` ở GĐ này. `Shift` và `ShiftCloseRequest` mang các CHECK liên cột chặt (`CK_Shift_ClosedState`, `CK_Shift_CloseActors`, `CK_ShiftCloseRequest_*`) do AI đặt (mặc định của A-81: chấp nhận như đã viết; dev chưa duyệt).
- Ngoài `open:` nhưng ghi để theo dõi: OQ-M10-034 (huỷ chéo ca, giao dịch tiền mặt thuộc ca đang mở của người khác: dòng đảo dấu vào ca người huỷ như tiền thật, không có ô `HasRealCash`; ảnh hưởng tiền kỳ vọng nhưng thuộc MOD-08, hành vi hiện giữ nguyên, R-10-02-19); OQ-M10-036 (đếm mù của đóng cưỡng bức, thuộc F-10-04); OQ-M10-022 (kế thừa quyền của mã xác nhận khoản chi, thuộc F-10-08).
- R-10-02-42 là điều AI suy ra [AI đề xuất]: SRS chưa nói khi gọi thẳng API không qua Xem chênh lệch mà rơi vào Chờ duyệt đóng thì `FirstCountedCash` ghi lúc nào; đang theo LF-M10-02 bước 6 (ghi lúc ca sang Closed). Dev xác nhận hoặc đổi sang ghi ngay lúc gửi yêu cầu.
- SRS ghi tác nhân Lễ tân và Thu ngân, tệp luồng chốt Thu ngân (A-28); `actor` theo tệp luồng.
- A-81 điểm 1 (dữ liệu cá nhân trong nhật ký) không áp dụng: chức năng không ghi cột cá nhân của khách.
- **A-108 (2026-11-30): R-10-02-14 chặt hơn — chỉ miễn đếm lại khi số đếm mới bằng số đã đếm ở lần bị từ chối vì kỳ vọng đổi; số đếm khác tính một lần đếm lại.**
