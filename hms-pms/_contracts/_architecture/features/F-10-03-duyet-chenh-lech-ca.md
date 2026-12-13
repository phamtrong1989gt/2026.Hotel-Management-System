---
id: F-10-03
name: Duyệt chênh lệch ca
module: ShiftCash
module_no: 10
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.3 §3 K29 K30, doc/modules/MOD-10_ca-lam-viec/04_F03_duyet-chenh-lech-ca.md, doc/modules/MOD-10_ca-lam-viec/01_quy-tac-chung.md, doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md, doc/modules/MOD-10_ca-lam-viec/06_tich-hop.md, doc/modules/MOD-10_ca-lam-viec/07_nghiem-thu_F03.md, A-09, A-10, A-28, A-29, A-30, A-55, A-59, A-60, A-67, A-72, Q-62, Q-67, DC-08, TX-14, INV-18, XF-12, SM-05, CF-05, CF-31, EV-14, GATE-05, OQ-M10-035]
tables:
  - sql-table/ShiftCloseRequest.sql | doc-ghi
  - sql-table/Shift.sql | doc-ghi
  - sql-table/ShiftCashMovement.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EShiftStatus, EShiftCloseKind, EShiftCloseRequestStatus, EShiftCashMovementType, EShiftCashApprovalStatus, EProcessLogAction]
open: []
---

# F-10-03 — Duyệt chênh lệch ca

## Mục tiêu
Cho người thứ hai (quản lý) quyết định yêu cầu đóng ca có chênh lệch tiền mặt vượt ngưỡng CF-05: Duyệt thì ca đóng theo số chủ ca đã đếm; Từ chối thì ca về trạng thái Đang mở để chủ ca đếm lại. Người duyệt hoặc từ chối PHẢI khác chủ ca và PHẢI ghi ghi chú hoặc lý do.

Chức năng này là chức năng của hai key ở luồng 3 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.3 và §3), tác nhân Quản lý (`QUAN_LY`, người thứ hai, A-28):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K29** | Duyệt chênh lệch ca | `ApproveShift` | `CA.ChoDuyet` → `CA.Dong` | `Shift/Approve` |
| **K30** | Từ chối duyệt chênh lệch ca | `RejectShift` | `CA.ChoDuyet` → `CA.Mo` | `Shift/Reject` |

Yêu cầu chờ duyệt do chủ ca tạo ở K27 (F-10-02); chủ ca cũng có thể tự rút yêu cầu bằng K28 (F-10-02). Xem danh sách yêu cầu và xem một yêu cầu là thao tác chỉ xem, không phải key. Ca quên đóng của người khác đóng bằng F-10-04 (chỉ ca `CA.Mo`, KHÔNG đóng thẳng ca `CA.ChoDuyet`); ngưỡng CF-05 đặt ở F-10-06.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; quyền theo `Controller/Action` ở SSO (A-09; luồng phẳng D12); khách sạn đang mở đã chọn (A-10).
- Khách sạn có ít nhất một yêu cầu đóng ca ở `Status` 0 (Pending), ứng với ca ở `Status` 2 (`CA.ChoDuyet`).
- Người thực hiện KHÁC chủ ca của yêu cầu (`ShiftCloseRequest.CreatedUser`).
- Duyệt và Từ chối không cần ngày hệ thống của khách sạn (ca độc lập với ngày kinh doanh).
- Tên người dùng để hiển thị (chủ ca, người quyết định) lấy từ lõi theo mã người dùng.

## Luồng chính
**Xem danh sách yêu cầu** (M10-F03-VIEW)
1. Người dùng mở màn Duyệt chênh lệch ca: hệ thống đọc yêu cầu đóng ca của khách sạn đang mở, mặc định lọc trạng thái Chờ duyệt, cũ nhất trước (thao tác chỉ xem, phân trang ở máy chủ).
2. Bộ lọc trạng thái: Tất cả, Chờ duyệt, Đã duyệt, Từ chối, Đã rút. Mỗi dòng nêu chủ ca, giờ gửi, tiền đầu ca, tiền kỳ vọng, tiền đếm, chênh lệch, ngưỡng lúc gửi, lý do chênh lệch, trạng thái, người quyết định và ghi chú quyết định.
3. Mở từ liên kết của Đóng ngày (vướng NA-08 của ca Chờ duyệt đóng): màn nhận `ShiftId` và đưa người dùng tới yêu cầu của ca đó.

**Duyệt — key K29 `ApproveShift` (`CA.ChoDuyet` → `CA.Dong`)** (M10-F03-APPROVE)
1. Người dùng chọn một dòng Chờ duyệt, bấm Duyệt: hộp thoại hiện chủ ca, tiền kỳ vọng, tiền đếm, chênh lệch, ngưỡng lúc gửi, lý do chênh lệch và ô Ghi chú duyệt; nút khoá nếu dòng là của chính người dùng. Giao diện sinh MỘT `RequestId` cho ý định này và giữ nó khi bấm lại hoặc tải lại.
2. Nhập ghi chú (bắt buộc) rồi bấm Xác nhận duyệt.
3. Máy chủ tra `RequestId` (đã Thành công thì trả kết quả cũ), mở TX-14 (khoá chia sẻ `TimeSystem` rồi khoá độc quyền dòng `Shift`), kiểm người duyệt khác chủ ca, kiểm ca còn `Status` 2 và yêu cầu còn Pending (không thì `ERR-STATE`).
4. Tính lại `ExpectedCash` của ca theo cách tính của F-10-02 và so với `ExpectedCash` của yêu cầu: khác nhau thì `ERR-STATE`, yêu cầu giữ Pending, không ghi gì và chủ ca phải rút yêu cầu rồi đếm lại.
5. Hợp lệ: đóng ca theo số đã đếm của yêu cầu (R-10-03-9); chuyển yêu cầu sang Approved (1) và ghi `DecisionNote`, `UpdatedDate`, `UpdatedUser`; ghi EV-14 vào hàng đợi sự kiện trong cùng giao dịch; lõi ghi nhật ký `ApproveShift` kèm giá trị trước, sau và ghi chú; commit; lưu kết quả theo `RequestId`. Dòng chuyển sang Đã duyệt.

**Từ chối — key K30 `RejectShift` (`CA.ChoDuyet` → `CA.Mo`)** (M10-F03-REJECT)
1. Người dùng chọn một dòng Chờ duyệt, bấm Từ chối: hộp thoại có ô Lý do từ chối; nút khoá nếu dòng là của chính người dùng; giao diện sinh `RequestId` mới cho ý định này.
2. Nhập lý do (bắt buộc) rồi bấm Xác nhận từ chối.
3. Máy chủ tra `RequestId`, mở TX-14, lấy khoá độc quyền dòng `Shift`, kiểm người từ chối khác chủ ca, kiểm ca còn `Status` 2 và yêu cầu còn Pending (không thì `ERR-STATE`).
4. Hợp lệ: yêu cầu chuyển Rejected (2), ghi `DecisionNote`, `UpdatedDate`, `UpdatedUser`; ca về `Status` 0 và nhận giao dịch tiền mặt trở lại; lõi ghi nhật ký `RejectShift`; KHÔNG phát EV-14; commit. Dòng chuyển sang Từ chối; chủ ca đếm lại và được gửi yêu cầu mới.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-10-03-1 | Chức năng thuộc hai key: K29 `ApproveShift` (`CA.ChoDuyet` → `CA.Dong`, quyền `Shift/Approve`) và K30 `RejectShift` (`CA.ChoDuyet` → `CA.Mo`, quyền `Shift/Reject`), tác nhân `QUAN_LY` (người thứ hai); mỗi lệnh thành công ghi nhật ký với đúng hành động của key. Trạng thái ứng với `Shift.Status`: `CA.Mo` 0, `CA.Dong` 1, `CA.ChoDuyet` 2; ứng với `ShiftCloseRequest.Status`: Pending 0, Approved 1, Rejected 2, Withdrawn 3. | 16_NEW_BusinessFlow §3 K29 K30, A-28, A-29, BR-M10-003, BR-M10-035, BR-M10-036 |
| R-10-03-2 | Xem danh sách yêu cầu và xem một yêu cầu KHÔNG là key (thao tác chỉ xem); tên quyền `Shift/CloseRequests` và `Shift/CloseRequestDetail` [AI đề xuất]. | A-30, 16_NEW_BusinessFlow §2.15 [AI đề xuất tên quyền] |
| R-10-03-3 | Mọi lệnh và truy vấn chỉ xử lý khách sạn đang mở; máy chủ đối chiếu `HotelId` của yêu cầu và của ca với `HotelId` của lệnh, từ chối khi sai kể cả gọi thẳng API; không khoá ngoại vật lý nên ràng buộc chéo bảng do máy chủ kiểm. | BR-M10-001, A-10, A-60 |
| R-10-03-4 | Người duyệt hoặc từ chối PHẢI khác chủ ca của yêu cầu (người thứ hai): trùng thì chặn "Người duyệt phải khác người đóng ca."; nút Duyệt và Từ chối khoá trên dòng của chính người dùng; máy chủ kiểm kể cả gọi thẳng API. CHECK `CK_ShiftCloseRequest_Actors` (người quyết định khác người gửi khi Approved hoặc Rejected) và `CK_Shift_CloseActors` (đóng qua duyệt: `ApprovedByUserId` bằng `ClosedByUserId` và khác `UserId`) là lưới an toàn ở CSDL. | BR-M10-033, XF-12 bước 3, AC-M10-020, ShiftCloseRequest.sql, Shift.sql |
| R-10-03-5 | Duyệt và Từ chối đều bắt buộc `DecisionNote` từ 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu cuối (chuỗi chỉ gồm khoảng trắng coi là trống); thiếu thì khoá nút xác nhận và hiện "Vui lòng nhập ghi chú duyệt." khi Duyệt, "Vui lòng nhập lý do từ chối." khi Từ chối; máy chủ kiểm lại độc lập với giao diện, trước khi lấy khoá. | BR-M10-034, BR-M10-103, AC-M10-020 |
| R-10-03-6 | Duyệt và Từ chối là hành động nhạy cảm có mã hành động riêng để core cấu hình quyền về sau (`M10-F03-APPROVE`, `M10-F03-REJECT`), bắt buộc lý do và có nhật ký trước và sau; mã `M10-F08-CONFIRM` và `M10-F08-REJECT` của F-10-08 khai kế thừa từ hai mã này (CR-13). Giai đoạn 1 luồng phẳng: chưa chặn vai nào. | BR-M10-018, BR-M10-016, CR-13, D12 |
| R-10-03-7 | Duyệt và Từ chối chạy trong TX-14: lấy khoá chia sẻ `TimeSystem` trước (không xen vào Đóng ngày), rồi khoá độc quyền dòng `Shift`; ca không còn ở `Status` 2 hoặc yêu cầu không còn Pending (đã duyệt, từ chối, rút) thì `ERR-STATE` "Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại."; hoặc mọi bước thành công hoặc không đổi gì. Lệnh không so ngày hệ thống nên không có `ERR-DAY`. | BR-M10-015, BR-M10-035, TX-14, AC-M10-024 |
| R-10-03-8 | Duyệt tính lại `ExpectedCash` của ca theo cách tính của F-10-02 (`OpeningCash` cộng `TotalCashIn` trừ `TotalCashOut` trừ `TotalDrop` trừ `TotalPayout`, đọc sổ giao dịch qua VW-05) và so với `ExpectedCash` của yêu cầu: khác nhau thì `ERR-STATE`, không ghi gì, yêu cầu giữ Pending và chủ ca phải rút yêu cầu rồi đếm lại. Từ chối không so. | BR-M10-035, BR-M10-010, BR-M10-009, AC-M10-024 |
| R-10-03-9 | Duyệt hợp lệ đóng ca theo lưu đồ LF-M10-02 với `CloseKind` 0 (`Normal`), `CountedCash`, `Difference`, `DifferenceReason` và `CloseNote` lấy từ yêu cầu, `ExpectedCash` là số vừa tính lại (bằng số của yêu cầu), `ClosedAt` là giờ máy chủ UTC+7 lúc duyệt; `ClosedByUserId` và `ApprovedByUserId` đều là NGƯỜI DUYỆT (người bấm lệnh làm ca sang Closed), `Shift.UserId` vẫn là chủ ca; ca đi từ `Status` 2 sang 1. | BR-M10-035, BR-M10-032, OQ-M10-035 (đã đóng), AC-M10-019, Shift.sql |
| R-10-03-10 | Duyệt hợp lệ chuyển yêu cầu sang Approved (1), ghi `DecisionNote`, `UpdatedDate`, `UpdatedUser` (người duyệt); yêu cầu chỉ đổi MỘT lần từ Pending sang trạng thái khác và không bao giờ bị xoá. | BR-M10-035, 05_du-lieu (`ShiftCloseRequest`) |
| R-10-03-11 | Ngưỡng đã áp lúc đóng qua duyệt: `ThresholdAtClose` bằng `ThresholdAtRequest` của yêu cầu được duyệt (ngưỡng đã áp cho quyết định cần duyệt), `ThresholdAtCloseSet` bằng 1; KHÔNG đọc lại CF-05 hiện hành. Đổi CF-05 sau lúc gửi KHÔNG làm đổi, huỷ hay duyệt tự động yêu cầu đang chờ: việc cần duyệt hay không dựa vào ngưỡng tại lúc gửi. | BR-M10-106, BR-M10-037, BR-M10-053, AC-M10-022, AC-M10-150 |
| R-10-03-12 | Lệnh Duyệt KHÔNG so `Shift.LastViewedCountedCash`, không tăng `RecountCount` và không chịu giới hạn CF-20 (chỉ lệnh Đóng ca của chủ ca chịu); `FirstCountedCash` và `FirstCountedAt` chỉ ghi khi còn trống, bằng `CountedCash` của yêu cầu và giờ duyệt [AI đề xuất theo LF-M10-02 bước 6, xem Còn mở của F-10-02]. | BR-M10-102, BR-M10-073, LF-M10-02 bước 6 [AI đề xuất] |
| R-10-03-13 | EV-14 (ca được đóng) ghi vào hàng đợi sự kiện trong CÙNG giao dịch Duyệt, không đồng bộ; mã đối tượng là `ShiftId`; payload mang `UserId` là chủ ca, `ClosedByUserId` và `ApprovedByUserId` là người duyệt, người thực hiện ở phong bì sự kiện là người duyệt, cùng `ExpectedCash`, `CountedCash`, `Difference`, `DifferenceReason`, `FirstCountedCash`, `RecountCount`; MOD-10 chỉ phát, không gọi MOD-14. Từ chối KHÔNG phát EV-14 vì ca chưa đóng. Phát qua outbox của lõi [chờ A-55]. | BR-M10-063, BR-M10-036, EV-14, A-55, AC-M10-019, AC-M10-021 |
| R-10-03-14 | Từ chối chuyển yêu cầu sang Rejected (2), ghi `DecisionNote` (lý do từ chối), `UpdatedDate`, `UpdatedUser`; ca về `Status` 0 và nhận giao dịch tiền mặt trở lại (trong lúc Chờ duyệt đóng ca không nhận giao dịch tiền mặt; giao dịch không tiền mặt vẫn gắn `ShiftId`). | BR-M10-036, BR-M10-031, BR-M10-055, BR-M10-056 |
| R-10-03-15 | Sau Từ chối, chủ ca đếm lại và được gửi yêu cầu mới (tối đa MỘT yêu cầu Pending mỗi ca); lần Xem chênh lệch sau Từ chối tính là đếm lại và chịu giới hạn CF-20 (F-10-02), nên khi chủ ca đã hết lượt thì ca chỉ còn đóng bằng đóng cưỡng bức của quản lý (F-10-04). | BR-M10-036, BR-M10-074, BR-M10-031, BR-M10-039 |
| R-10-03-16 | Ca Closed bất biến sau Duyệt: không sửa, không xoá, không mở lại; các số `ExpectedCash`, `CountedCash`, `Difference` không đổi; yêu cầu đã Approved, Rejected hoặc Withdrawn không duyệt lại. | BR-M10-005, INV-01, INV-18, SM-05 |
| R-10-03-17 | Danh sách yêu cầu mặc định lọc trạng thái Chờ duyệt và sắp theo `CreatedDate` tăng dần (yêu cầu cũ nhất trước); bộ lọc trạng thái gồm Tất cả, Chờ duyệt, Đã duyệt, Từ chối, Đã rút. | BR-M10-038, AC-M10-023, OQ-M10-011 (đã đóng) |
| R-10-03-18 | Danh sách yêu cầu phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14, mặc định 50 dòng, tối đa 100, kèm tổng số dòng khớp bộ lọc); không có truy vấn trả toàn bộ. | BR-M10-072, DC-14 |
| R-10-03-19 | Người dùng khác chủ ca thấy mọi cột của yêu cầu ở màn này (chủ ca, giờ gửi, tiền đầu ca, tiền kỳ vọng, tiền đếm, chênh lệch, ngưỡng lúc gửi, lý do chênh lệch, người quyết định, ghi chú quyết định). Với dòng mà người xem chính là chủ ca, máy chủ KHÔNG trả `ExpectedCash` và `Difference` (hiện "—"), vì đếm mù ẩn các số này ở mọi màn ngoài màn Đóng ca của chủ ca; `CountedCash` vẫn hiện vì do chính chủ ca nhập. | BR-M10-065 [AI đề xuất áp cho M10-F03], BR-M10-033 |
| R-10-03-20 | Khi Đóng ngày gặp ca PendingClose của người khác (kiểm NA-08, vướng `CA_CON_MO`), thông điệp nhắc "Hãy duyệt hoặc từ chối yêu cầu trước khi đóng ngày" và liên kết mở chỗ sửa trỏ về màn này kèm `ShiftId`; màn nhận tham số `ShiftId` để lọc đúng yêu cầu của ca đó. | BR-M10-059, BR-M10-039, GATE-05, NA-08 |
| R-10-03-21 | Duyệt và Từ chối mang `RequestId` do giao diện sinh MỘT lần khi mở hộp thoại và giữ khi bấm lại, gửi lại hoặc tải lại; máy chủ tra (`HotelId`, `RequestId`) ở `CommandRequest` TRƯỚC khi so trạng thái và trước khi lấy khoá độc quyền: gửi lại sau khi lần đầu đã commit trả kết quả lần đầu (`ERR-DUP`), không ghi lần hai và không nhận `ERR-STATE` oan khi bấm đúp. Chỉ kết quả Thành công và `ERR-STATE` được lưu; mọi từ chối khác (cùng người, thiếu ghi chú) và `ERR-BUSY` không lưu; sau `ERR-STATE` giao diện sinh `RequestId` mới. | BR-M10-014, DC-08, INV-19 |
| R-10-03-22 | Lệnh chờ khoá chia sẻ `TimeSystem` mà Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ quá thời hạn (CF-31 giây cộng 5 giây; MOD-10 đọc `Hotel.GateRunTimeoutSeconds`, trống đọc 60) nhận `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút", không ghi gì, giữ hộp và `RequestId`. | BR-M10-015, BR-M10-014, CF-31 |
| R-10-03-23 | Nhật ký: Duyệt và Từ chối sinh nhật ký thao tác do lõi ghi cùng giao dịch, kèm `HotelId`, người thực hiện, thời điểm, giá trị trước, giá trị sau và ghi chú. Nhật ký đổi giá trị ghi vào `adm.Log` của lõi, MỘT dòng mỗi trường đổi (ví dụ `Shift.Status`: 2 → 1, `ShiftCloseRequest.Status`: 0 → 1), `ObjectType` / `ObjectId` là chức năng / bản ghi, `DepartmentId` là khách sạn; không có bảng `AuditLog`; lõi từ chối ghi thì giao dịch hoàn tác. Chức năng không chứa cột cá nhân của `Customer` nên ghi đầy đủ "cũ → mới" (Q-62 điểm 1 không áp dụng). | BR-M10-016, BR-M10-018, A-67, Q-62 |
| R-10-03-24 | MOD-10 KHÔNG ghi `Transaction`, không tạo giao dịch tiền, không chuyển tiền giữa các ca và không đóng ca tự động; Duyệt chỉ đổi dữ liệu của ca và của yêu cầu. | BR-M10-017, BR-M10-008 |
| R-10-03-25 | Hai cột người của yêu cầu: `CreatedUser` là chủ ca gửi yêu cầu; `UpdatedDate` và `UpdatedUser` là thời điểm và người duyệt, từ chối (hoặc chủ ca khi rút), trống khi Pending; sau khi Duyệt, `Shift.UpdatedDate` và `Shift.UpdatedUser` là lần đóng đầu tiên. | A-59, 05_du-lieu, ShiftCloseRequest.sql |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Người thực hiện là chủ ca của yêu cầu | SAME_USER [AI đề xuất tên mã] | "Người duyệt phải khác người đóng ca.", nút khoá, không ghi; không lưu theo `RequestId` |
| Duyệt thiếu ghi chú | NOTE_REQUIRED [AI đề xuất tên mã] | "Vui lòng nhập ghi chú duyệt.", khoá nút, không ghi |
| Từ chối thiếu lý do | REASON_REQUIRED [AI đề xuất tên mã] | "Vui lòng nhập lý do từ chối.", khoá nút, không ghi |
| `DecisionNote` quá 500 ký tự | LENGTH | Câu độ dài dưới ô, không ghi |
| Ca không còn `CA.ChoDuyet` hoặc yêu cầu không còn Pending (đã rút, đã duyệt, đã từ chối) | ERR-STATE | "Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại."; không ghi; lưu theo `RequestId`; tải lại danh sách |
| Duyệt: `ExpectedCash` tính lại khác `ExpectedCash` của yêu cầu | ERR-STATE | Không ghi; yêu cầu giữ Pending; nhắc "Số liệu của ca đã thay đổi so với yêu cầu; chủ ca cần rút yêu cầu và đếm lại." [AI đề xuất câu chữ]; lưu theo `RequestId` |
| Chờ khoá `TimeSystem` quá (CF-31 cộng 5 giây) | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ hộp và `RequestId`; không lưu theo `RequestId` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên.", không ghi lần hai |
| Yêu cầu hoặc ca thuộc khách sạn khác, hoặc `HotelId` lệch | HOTEL_MISMATCH [AI đề xuất tên mã] | Từ chối ở máy chủ, không ghi |
| Yêu cầu hoặc ca không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Người dùng không có quyền `Shift/Approve` hoặc `Shift/Reject` | FORBIDDEN [AI đề xuất] | Không dùng được nút; gọi thẳng API bị từ chối |
| Lõi từ chối ghi nhật ký | LOG_FAILED [AI đề xuất tên mã] | Hoàn tác giao dịch; "Duyệt không thành công, chưa đổi gì. Thử lại hoặc báo quản lý." [AI đề xuất câu chữ] |

## Phạm vi dữ liệu & quyền
- Quản lý thấy mọi yêu cầu đóng ca của khách sạn đang mở; không thấy yêu cầu của khách sạn khác (A-10). Trên dòng của chính mình (là chủ ca), các số kỳ vọng và chênh lệch bị ẩn và nút Duyệt, Từ chối khoá (R-10-03-4, R-10-03-19).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K29 `Shift/Approve`, K30 `Shift/Reject`; xem danh sách và xem một yêu cầu là thao tác chỉ xem, không phải key (tên `Shift/CloseRequests`, `Shift/CloseRequestDetail` [AI đề xuất]). Mã truy vết SRS (không dùng làm tên quyền): M10-F03-VIEW, M10-F03-APPROVE, M10-F03-REJECT.
- Giai đoạn 1 luồng phẳng (D12): chưa chặn vai nào. Khi core bật phân quyền, vai trò đóng ngày nên được cấp `M10-F03-APPROVE` để duyệt ngay thay vì chờ chủ ca rút yêu cầu (BR-M10-039).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ShiftCloseRequest` | SELECT | `Id`, `HotelId`, `ShiftId`, `Status`, `CountedCash`, `ExpectedCash`, `Difference`, `DifferenceReason`, `CloseNote`, `ThresholdAtRequest`, `DecisionNote`, `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` — lọc `HotelId`, `Status`, `ShiftId`; sắp `CreatedDate` (chỉ mục `IX_ShiftCloseRequest_HotelId_Status`) |
| `ShiftCloseRequest` | UPDATE | `Status` (0 → 1 khi Duyệt, 0 → 2 khi Từ chối), `DecisionNote`, `UpdatedDate`, `UpdatedUser` — chỉ một lần mỗi yêu cầu; không INSERT, không DELETE |
| `Shift` | SELECT | `Id`, `HotelId`, `UserId`, `Status`, `OpenedAt`, `OpeningCash`, `FirstCountedCash`, `FirstCountedAt` — chủ ca, tiền đầu ca cho danh sách; khoá độc quyền dòng trong TX-14 |
| `Shift` | UPDATE | Duyệt: `Status` (2 → 1), `ClosedAt`, `CloseKind` (0), `ClosedByUserId`, `ApprovedByUserId`, `ExpectedCash`, `CountedCash`, `Difference`, `DifferenceReason`, `CloseNote`, `ThresholdAtClose`, `ThresholdAtCloseSet`, `FirstCountedCash` và `FirstCountedAt` (khi còn trống), `UpdatedDate`, `UpdatedUser`. Từ chối: `Status` (2 → 0) |
| `ShiftCashMovement` | SELECT | `Type`, `Amount`, `IsVoided`, `ApprovalStatus` — tính lại `TotalDrop`, `TotalPayout` cho `ExpectedCash`; không ghi |
| `Transaction` | SELECT | Đọc qua VW-05 theo `ShiftId`: `ServiceId`, `Nature`, `PaymentKind`, `IsCash`, `Total`, `ShiftId`, `HasRealCash` — tính lại `TotalCashIn`, `TotalCashOut`; không ghi, không sửa |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) — thời hạn chờ khoá `TimeSystem` |
| `TimeSystem` | SELECT (khoá chia sẻ) | Chỉ lấy khoá chia sẻ dòng của khách sạn trong TX-14, không đọc cột để trả ra, không so ngày hệ thống |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT | Nhật ký thao tác và nhật ký đổi giá trị từng trường (A-67), cùng TX-14; lỗi ghi thì hoàn tác |

Chức năng KHÔNG đọc `ShiftSetting`: việc cần duyệt dựa vào `ThresholdAtRequest` đã lưu trên yêu cầu (R-10-03-11). Sự kiện EV-14 (khi Duyệt) phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS nên không khai ở `tables:`. Người nhận EV-14 là thông báo (MOD-14, F-14-06; bảng đã có ở `sql-table/`, A-74); MOD-10 không đọc dữ liệu của MOD-14.

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `confirm` qua `confirmWithNote`, `detail-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `confirm.md`, `detail-dialog.md`); cột, nút và thông điệp lấy từ bảng Hành động và nút, Trường dữ liệu và Luồng của SRS (`04_F03_duyet-chenh-lech-ca`). **SRS chỉ mô tả bằng chữ, không có mockup** (giao diện cũ không có màn ca; SRS ghi màn hình, trạng thái yêu cầu và thông điệp là thiết kế mới của người viết), nên bố cục chi tiết là thiết kế mới của AI (D10). Hộp lõi `confirmWithNote` chưa kiểm khả năng đổi nhãn ô ghi chú (D4); khai chip trạng thái mặc định "Chờ duyệt" thay vì "Tất cả" chưa kiểm với `statusChips`.

**Màn xem thông tin (D11).** Danh sách yêu cầu không phải danh mục; bản ghi có 13 trường (nhiều hơn lưới hiện mặc định), người dùng chủ yếu đọc để quyết định, quyền xem khác quyền duyệt, có hành động gắn bản ghi (Duyệt, Từ chối) và có thể mở từ Đóng ngày: đạt các tiêu chí (a), (b), (d), (e), (f) của `detail-dialog.md`, nên đề xuất M4 Xem yêu cầu (dev bác thì bỏ M4 và ghi `Màn xem: không có — dev bỏ YYYY-MM-DD`).

**Màn và luồng.** M1 Danh sách yêu cầu đóng ca (`list`, trang) → bấm đúp dòng hoặc nút `Xem` → M4 Xem yêu cầu (`detail-dialog`, `dialog-lg`); bấm `Duyệt` (trên dòng hoặc ở đầu M4) → M2 Hộp duyệt (`confirmWithNote`, `dialog-md`); bấm `Từ chối` → M3 Hộp từ chối (`confirmWithNote`, `dialog-md`). Xác nhận thành công: đóng hộp, toast, M1 tải lại.

**M1 — Danh sách yêu cầu đóng ca.** Đầu trang: tiêu đề "Duyệt chênh lệch ca" kèm tên khách sạn; nút `Làm mới`. Hàng chip trạng thái yêu cầu kèm số đếm: *Chờ duyệt · Đã duyệt · Từ chối · Đã rút · Tất cả*, mặc định chọn "Chờ duyệt" (chọn một, theo `Status`). Lưới (≤ 8 cột hiện mặc định): STT · Chủ ca · Giờ gửi · Tiền kỳ vọng · Tiền đếm · Chênh lệch (số có dấu; âm tô đỏ nhạt) · Lý do chênh lệch (xuống dòng, có `title`) · Trạng thái (pill: "Chờ duyệt" vàng, "Đã duyệt" xanh, "Từ chối" đỏ nhạt, "Đã rút" xám) và cột tác vụ: nút icon `Xem`, `Duyệt`, `Từ chối` (hai nút sau chỉ trên dòng Chờ duyệt; khoá kèm chú thích "Người duyệt phải khác người đóng ca." khi dòng là của chính người dùng, dòng đó hiện "—" ở Tiền kỳ vọng và Chênh lệch). Cột ẩn mặc định (bật bằng chọn cột): Mã yêu cầu · Tiền đầu ca · Ngưỡng lúc gửi · Người quyết định · Ghi chú quyết định. Tìm ở TIÊU ĐỀ CỘT (luật L4): Chủ ca (ô chọn người dùng tìm qua API), Giờ gửi (khoảng ngày), Chênh lệch, Lý do (chữ). Sắp mặc định `CreatedDate` tăng dần (cũ nhất trước) ở chip Chờ duyệt; phân trang 50 dòng. Rỗng ở chip Chờ duyệt: "Không có yêu cầu đóng ca nào chờ duyệt"; rỗng do lọc: câu riêng kèm "Xóa bộ lọc"; lỗi tải: "Thử lại". Mở từ Đóng ngày kèm `ShiftId`: lọc theo ca đó, chip Chờ duyệt.

**M2 — Hộp duyệt (`confirmWithNote`, `dialog-md`).** Tiêu đề "Duyệt chênh lệch ca?". Thứ tự thân theo `confirm.md` (hậu quả, đối tượng, ô nhập, footer): `g-note` tông thông tin "Ca của [chủ ca] sẽ đóng theo số đã đếm [số]; chênh lệch [số] được ghi nhận và ca không sửa lại được."; khung đối tượng `ct-info layout="table" [bordered] labelWidth="96px"`: Chủ ca · Giờ gửi · Tiền kỳ vọng · Tiền đếm · Chênh lệch · Ngưỡng lúc gửi · Lý do chênh lệch; ô Ghi chú duyệt* (bắt buộc, nhiều dòng, ≤ 500, đếm ký tự). Nút `Xác nhận duyệt` (chính, không phải nút nguy hiểm), `Hủy`; API chạy ngay trong hộp: nút quay vòng, `Hủy` khoá; thất bại thì giữ hộp và ghi chú đã gõ.

**M3 — Hộp từ chối (`confirmWithNote`, `dialog-md`).** Tiêu đề "Từ chối yêu cầu đóng ca?". `g-note` tông cảnh báo "Ca của [chủ ca] về trạng thái Đang mở để đếm lại; yêu cầu đóng ca bị từ chối."; cùng khung đối tượng như M2; ô Lý do từ chối* (bắt buộc, ≤ 500). Nút `Xác nhận từ chối` (chính), `Hủy`.

**M4 — Xem yêu cầu (`detail-dialog`, `dialog-lg`, chỉ đọc).** Đầu hộp: tên chủ ca kèm pill trạng thái; hành động ở đầu hộp: `Duyệt`, `Từ chối` (chỉ khi Chờ duyệt, khoá như M1). Thân: `ct-info layout="table" [bordered] columns="2"` hai nhóm có hàng tiêu đề: nhóm **Yêu cầu** (Chủ ca · Giờ gửi · Tiền đầu ca · Tiền kỳ vọng · Tiền đếm · Chênh lệch · Ngưỡng lúc gửi · Lý do chênh lệch · Ghi chú đóng ca) và nhóm **Quyết định** (Trạng thái · Người quyết định · Giờ quyết định · Ghi chú quyết định; ô trống hiện "—"). Chân hộp: chỉ nút `Đóng` (hộp `lg` chỉ đọc có footer Đóng).

**Thông báo.** Toast thành công: "Đã duyệt chênh lệch ca, ca đã đóng." và "Đã từ chối yêu cầu, ca về trạng thái Đang mở." `ERR-STATE`: giữ hộp, `g-note` lỗi "Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại.", nút `Đóng` đưa về M1 tải lại. `ERR-BUSY`: giữ hộp, "Hệ thống đang đóng ngày, thử lại sau ít phút". Cùng người: toast lỗi "Người duyệt phải khác người đóng ca."

**Hình phác (M1 / M2).**
```
 M1  Duyệt chênh lệch ca · KS Demo                                           [Làm mới]
 [Chờ duyệt 2] [Đã duyệt] [Từ chối] [Đã rút] [Tất cả]
 STT Chủ ca  Giờ gửi          Tiền kỳ vọng  Tiền đếm   Chênh lệch  Lý do chênh lệch  Trạng thái
  1  An      08:00 21/11/2026  4,000,000    3,850,000  -150,000    Trả nhầm tiền thừa [Chờ duyệt]  [Xem][Duyệt][Từ chối]
  2  Bình    09:00 21/11/2026       —       2,100,000       —      Đếm lại mới đúng   [Chờ duyệt]  [Xem][Duyệt][Từ chối]  (dòng của chính người xem: nút khoá)
 M2 (md)  Duyệt chênh lệch ca?
  (i) Ca của An sẽ đóng theo số đã đếm 3,850,000; chênh lệch -150,000 được ghi nhận, ca không sửa lại được.
  Chủ ca An | Giờ gửi 08:00 | Kỳ vọng 4,000,000 | Đếm 3,850,000 | Chênh lệch -150,000 | Ngưỡng 100,000
  Lý do chênh lệch: Trả nhầm tiền thừa
  Ghi chú duyệt*  [ Đã kiểm camera ......................... ]  0/500
                                                    [Hủy] [Xác nhận duyệt]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-10-03-1 | M1 là `list` trang có hàng chip trạng thái yêu cầu (Chờ duyệt, Đã duyệt, Từ chối, Đã rút, Tất cả), mặc định chip "Chờ duyệt", ≤ 8 cột hiện mặc định, KHÔNG có Thêm, Sửa, Xoá; chưa kiểm khai chip mặc định khác "Tất cả" **Đổi 2026-12-11 (dev chốt, decisions Shift #32):** M1 là tab «Chờ duyệt (n)» của trang Ca làm việc (route cũ `shift/close-requests` chuyển hướng); mặc định lọc Chờ duyệt bằng ô chọn ở cột Trạng thái; số trên tab lấy từ tổng của `SearchCloseRequests`; «Từ chối» · «Duyệt» là nút chữ trong ô Trạng thái, không hiện ở yêu cầu của chính mình. **Đổi 2026-12-13 (dev chốt, Shift decisions #53):** M1 mở dạng HỘP `dialog-2xl` từ nút «Chờ duyệt (n)» ở đầu trang «Ca làm việc»; lọc trạng thái là ô chọn ở tiêu đề cột. | Ô lọc Trạng thái một ô chọn ở đầu trang (đúng chữ "Bộ lọc Trạng thái yêu cầu" của SRS): ít bước nhưng không có số đếm từng trạng thái |
| UI-10-03-2 | M2 và M3 dùng `confirmWithNote` của lõi kèm khung đối tượng; nhãn ô của hộp lõi là "Ghi chú (bắt buộc)", lệch chữ "Ghi chú duyệt" / "Lý do từ chối" của SRS (chưa kiểm tham số hoá nhãn); nút phụ "Hủy" viết cứng khớp chữ SRS | Hộp tự dựng theo `fe-patterns` §B18: đúng nhãn SRS và đặt được nhiều dòng thông tin hơn, nhưng tốn công hơn và mất hành vi sẵn có (quay vòng, giữ ghi chú khi lỗi) |
| UI-10-03-3 | Có màn xem M4 (`detail-dialog` `dialog-lg`) cho mọi dòng, mở bằng bấm đúp hoặc nút `Xem`, để đọc đủ 13 trường, nhất là dòng đã quyết định (người quyết định, ghi chú quyết định) | Không có màn xem (dev bác, ghi `Màn xem: không có — dev bỏ YYYY-MM-DD`): xem đủ bằng chọn cột trên lưới, hộp M2 và M3 đã hiện đủ thông tin quyết định cho dòng Chờ duyệt |
| UI-10-03-4 | Dòng của chính người dùng: nút Duyệt, Từ chối khoá kèm chú thích, và Tiền kỳ vọng, Chênh lệch hiện "—" (áp đếm mù BR-M10-065 cho màn này; Tiền đếm vẫn hiện) | Hiện đủ mọi cột cho dòng của chính mình (chủ ca đã thấy số lúc Xem chênh lệch): đơn giản hơn nhưng lệch phạm vi ẩn của BR-M10-065; hoặc ẩn cả dòng của chính mình khỏi danh sách: chủ ca không thấy yêu cầu mình đã gửi ở màn này (đã có ở màn Đóng ca) |
| UI-10-03-5 | Chip "Chờ duyệt" sắp cũ nhất trước (đúng SRS); các chip khác và "Tất cả" sắp mới nhất trước [AI đề xuất] | Mọi chip cùng cũ nhất trước (một quy tắc duy nhất): đơn giản nhưng lịch sử phải kéo xuống cuối mới thấy yêu cầu mới |
| UI-10-03-6 | Mười hai cột của SRS vượt ngưỡng 8: hiện mặc định cột STT cộng 7 cột (Chủ ca, Giờ gửi, Tiền kỳ vọng, Tiền đếm, Chênh lệch, Lý do chênh lệch, Trạng thái), năm cột (Mã yêu cầu, Tiền đầu ca, Ngưỡng lúc gửi, Người quyết định, Ghi chú quyết định) ẩn và bật bằng chọn cột; Mã yêu cầu ẩn vì chỉ là số tự tăng, không phải mã người dùng đọc | Hiện đủ 12 cột (cuộn ngang, khó đọc); hoặc đưa Người quyết định, Ghi chú quyết định vào M4 và bỏ khỏi lưới |
| UI-10-03-7 | Sau Duyệt hoặc Từ chối thành công: toast và tải lại danh sách, dòng rời chip "Chờ duyệt" | Giữ dòng với trạng thái mới tới lần làm mới kế tiếp: người duyệt thấy kết quả ngay nhưng danh sách Chờ duyệt lẫn dòng đã xử lý |
| UI-10-03-8 | Liên kết từ Đóng ngày (vướng ca Chờ duyệt đóng) mở M1 kèm `ShiftId`: lọc đúng yêu cầu của ca đó, KHÔNG tự mở hộp | Tự mở M4 (hoặc M2) của yêu cầu ngay khi vào: nhanh hơn một bước nhưng người dùng chưa kịp xem danh sách và dễ bấm nhầm |
| UI-10-03-9 | Nhãn nút phụ "Hủy" theo chữ SRS MOD-10 và hộp lõi viết cứng "Hủy"; các tệp khác của dự án có chỗ ghi "Huỷ" | Thống nhất "Huỷ" toàn dự án: đổi chữ ở SRS khi sinh mã; hộp lõi không tham số hoá nhãn nên không đổi được ở hộp lõi |
| UI-10-03-10 | Không có Xuất / Nhập Excel (điểm chung C3) và không có nút Lịch sử trên dòng (nhật ký của ca xem ở danh sách ca F-10-05 và nhật ký lõi) | Thêm `Xuất Excel` danh sách yêu cầu hoặc nút `Lịch sử` mở nhật ký lõi của ca: ngoài SRS, thêm endpoint `Export` và quyền xem nhật ký |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- SRS lệch nhỏ giữa các chỗ của chính nó: AC-M10-020 ghi thông điệp thiếu ghi chú là "Vui lòng nhập ghi chú." còn BR-M10-034 và bảng Hành động ghi "Vui lòng nhập ghi chú duyệt."; đang theo BR-M10-034 (R-10-03-5).
- Ngoài `open:` nhưng ghi để theo dõi: OQ-M10-022 (SRS, mở) — mã `M10-F08-CONFIRM` và `M10-F08-REJECT` khai `inherit_from` từ `M10-F03-APPROVE` và `M10-F03-REJECT` (R-10-03-6): mặc định `inherit_from`, dev chốt hay đổi `default: deny` khi core bật phân quyền; giai đoạn 1 luồng phẳng nên chưa ảnh hưởng. OQ-M10-021 (khoản chi Bị từ chối có còn trừ tiền kỳ vọng) quyết cách tính `ExpectedCash` mà Duyệt tính lại, thuộc F-10-02 và F-10-08; Duyệt chỉ so số tính lại với số của yêu cầu nên không đổi hành vi dù OQ chốt theo hướng nào.
- R-10-03-19 (ẩn `ExpectedCash` và `Difference` ở dòng của chính chủ ca) và R-10-03-12 (`FirstCountedCash` ghi lúc Duyệt khi còn trống) là điều AI suy ra [AI đề xuất]: SRS BR-M10-065 chỉ liệt kê "các màn khác" của chủ ca nói chung và không nhắc riêng màn Duyệt; BR-M10-073 chỉ nhắc lệnh Đóng ca và Đóng cưỡng bức. Dev xác nhận hoặc bỏ.
- Khi ca PendingClose mà chủ ca là người duy nhất có quyền duyệt (ca đêm, quản lý vắng) thì chỉ còn đường chủ ca rút yêu cầu rồi quản lý đóng cưỡng bức (BR-M10-039, F-10-04); khi core bật phân quyền nên cấp `M10-F03-APPROVE` cho vai trò đóng ngày (ghi nhận ở SRS, chưa áp dụng ở giai đoạn 1).
- SRS ghi tác nhân Quản lý, khớp tệp luồng (A-28); A-81 điểm 1 (dữ liệu cá nhân trong nhật ký) không áp dụng: chức năng không ghi cột cá nhân của khách.
