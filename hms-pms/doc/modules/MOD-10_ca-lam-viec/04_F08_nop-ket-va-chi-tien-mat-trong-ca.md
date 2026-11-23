---
part_of: MOD-10
file: 04_F08_nop-ket-va-chi-tien-mat-trong-ca.md
kind: function
function: M10-F08
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F08.md]
---
### M10-F08 Nộp két và chi tiền mặt trong ca

#### Mục đích
Cho chủ ca ghi khoản tiền mặt đưa ra khỏi két trong ca (nộp về két sắt, hoặc chi tiền mặt) để tiền mặt kỳ vọng khi đóng ca khớp với tiền thực có trong két. Khoản chi chỉ phục vụ đối soát tiền mặt của ca, không phải sổ chi phí. Khoản chi vượt hạn mức CF-19 của khách sạn chờ người thứ hai xác nhận hoặc từ chối trước khi ca đóng được.

#### Tác nhân và tiền điều kiện
Lễ tân; Thu ngân (chủ ca) ghi và huỷ khoản; Quản lý (người thứ hai khác người chi) xác nhận hoặc từ chối khoản Chi chờ xác nhận. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (D13). Tiền điều kiện: đã đăng nhập qua core; ghi và huỷ khoản: người dùng có ca Open (`Status` 0) ở khách sạn đang chọn; xác nhận hoặc từ chối: khách sạn có khoản Chi chờ xác nhận của người khác. Vai trò nào được dùng mã hành động `M10-F08-CONFIRM` và `M10-F08-REJECT` do core cấu hình sau (D12).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M10-F08-VIEW | Bảng Khoản nộp két và chi tiền mặt của ca; bảng Khoản chi chờ xác nhận của khách sạn; nút Làm mới | Xem các khoản của ca chưa đóng của người dùng; cột: Mã khoản, Giờ ghi, Loại, Số tiền, Lý do, Trạng thái (Hiệu lực, Đã huỷ), Trạng thái xác nhận (trống, Chờ xác nhận, Đã xác nhận, Bị từ chối), Lý do huỷ; xem các khoản Chi Chờ xác nhận của mọi ca chưa đóng trong khách sạn (BR-M10-082) | Luôn hiện, chỉ đọc; chưa có ca thì bảng thứ nhất hiện "Bạn chưa mở ca" |
| M10-F08-ADD | Nút Nộp két; nút Chi tiền mặt; hộp thoại gồm ô Số tiền, ô Lý do, ô Người nhận (chỉ ở Nộp két, tuỳ chọn), nút Xác nhận ghi | Ghi một khoản Nộp két hoặc Chi tiền mặt vào ca đang mở; khoản Chi vượt hạn mức CF-19 vẫn ghi được ở trạng thái Chờ xác nhận (BR-M10-079) | Hai nút khoá khi người dùng không có ca Open hoặc ca ở PendingClose; nút Xác nhận ghi khoá khi form chưa hợp lệ hoặc đang xử lý |
| M10-F08-VOID | Nút Huỷ khoản trên dòng Hiệu lực; hộp thoại gồm ô Lý do huỷ, nút Xác nhận huỷ | Huỷ khoản ghi nhầm của ca đang mở | Chỉ hiện trên dòng Hiệu lực không Bị từ chối của ca Open của chính người dùng; khoá khi ca ở PendingClose; nút Xác nhận huỷ khoá khi lý do huỷ trống hoặc đang xử lý |
| M10-F08-CONFIRM | Nút Xác nhận trên dòng Chờ xác nhận; hộp thoại gồm ô Ghi chú xác nhận, nút Xác nhận chi | Xác nhận khoản Chi vượt hạn mức của người khác | Chỉ hiện trên dòng Chờ xác nhận chưa huỷ; khoá khi người dùng là người chi của dòng đó; nút Xác nhận chi khoá khi ghi chú trống hoặc đang xử lý |
| M10-F08-REJECT | Nút Từ chối trên dòng Chờ xác nhận; hộp thoại gồm ô Lý do từ chối, nút Xác nhận từ chối | Từ chối khoản Chi vượt hạn mức của người khác; khoản không còn tính vào tiền kỳ vọng (BR-M10-081) | Chỉ hiện trên dòng Chờ xác nhận chưa huỷ; khoá khi người dùng là người chi của dòng đó; nút Xác nhận từ chối khoá khi lý do trống hoặc đang xử lý |
| - | Nút Hủy | Đóng hộp thoại, không đổi gì | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `ShiftCashMovement.Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `ShiftCashMovement.HotelId` | int | có | tham chiếu `Hotel.Id`; bất biến | khách sạn của ca | BR-M10-001 |
| `ShiftCashMovement.ShiftId` | int | có | tham chiếu `Shift.Id`; ca Open của người dùng | ca đang mở của người dùng | BR-M10-066 |
| `ShiftCashMovement.Type` | tinyint | có | 0 NopKet (Nộp két), 1 ChiTienMat (Chi tiền mặt) | theo nút đã bấm | BR-M10-066 |
| `ShiftCashMovement.Amount` | decimal(15,2) | có | số nguyên từ 1, tối đa 13 chữ số | trống | BR-M10-007, BR-M10-067 |
| `ShiftCashMovement.Reason` | nvarchar(500) | có | từ 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối | trống | BR-M10-067, BR-M10-103 |
| `ShiftCashMovement.Recipient` | nvarchar(200) | không | chỉ khoản Nộp két; bỏ khoảng trắng đầu và cuối rồi đếm, tối đa 200 ký tự, quá thì chặn "Người nhận tối đa 200 ký tự."; khoản Chi không có ô này | trống | BR-M10-066, BR-M10-103 |
| `ShiftCashMovement.IsVoided` | bit | có | false hoặc true | false | BR-M10-069 |
| `ShiftCashMovement.VoidReason` | nvarchar(500) | có khi huỷ khoản | từ 1 đến 500 ký tự, thiếu thì khoá nút và hiện "Vui lòng nhập lý do huỷ." | trống | BR-M10-069 |
| `ShiftCashMovement.ApprovalStatus` | tinyint | không | trống là không cần xác nhận (Nộp két, Chi không vượt hạn mức); 0 Pending (Chờ xác nhận), 1 Confirmed (Đã xác nhận), 2 Rejected (Bị từ chối); chỉ khoản Chi có giá trị | theo BR-M10-079 | BR-M10-079, BR-M10-080 |
| `ShiftCashMovement.DecidedByUserId` | int, mã người dùng của core | có khi xác nhận hoặc từ chối | người thứ hai, khác `CreatedUser` | người thực hiện lệnh | BR-M10-080 |
| `ShiftCashMovement.DecidedAt` | datetime2 | có khi xác nhận hoặc từ chối | giờ Việt Nam UTC+7 | giờ máy chủ lúc quyết định | BR-M10-006, BR-M10-080 |
| `ShiftCashMovement.DecisionNote` | nvarchar(500) | có khi xác nhận hoặc từ chối | từ 1 đến 500 ký tự | trống | BR-M10-080 |
| `ShiftCashMovement.CreatedDate` | datetime2 | có | giờ Việt Nam UTC+7 | giờ máy chủ lúc ghi | BR-M10-006 |
| `ShiftCashMovement.CreatedUser` | int, mã người dùng của core | có | chủ ca | người đang đăng nhập | BR-M10-066 |
| `ShiftCashMovement.UpdatedDate` | datetime2 | không | thời điểm huỷ khoản | trống cho tới khi huỷ | BR-M10-069 |
| `ShiftCashMovement.UpdatedUser` | int, mã người dùng của core | không | người huỷ khoản | trống cho tới khi huỷ | BR-M10-069 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh khi mở hộp thoại, giữ nguyên khi bấm lại hoặc gửi lại | BR-M10-014 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M10-001, BR-M10-002, BR-M10-003, BR-M10-004, BR-M10-005, BR-M10-006, BR-M10-007, BR-M10-008, BR-M10-009, BR-M10-010, BR-M10-011, BR-M10-012, BR-M10-013, BR-M10-014, BR-M10-015, BR-M10-016, BR-M10-017, BR-M10-018, BR-M10-064, BR-M10-065, BR-M10-072, BR-M10-091, BR-M10-103.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M10-066 | PHẢI | Chỉ chủ ca ghi khoản, vào ca Open của mình. Hai loại khoản: Nộp két (0, tiền mặt đưa từ két sang két sắt hoặc về kế toán) và Chi tiền mặt (1, tiền mặt chi ra kèm lý do). Mỗi lần ghi tạo một dòng `ShiftCashMovement` mang `HotelId` và `ShiftId` của ca, `CreatedDate`, `CreatedUser`, `IsVoided` false, `ApprovalStatus` theo BR-M10-079. Người dùng chưa có ca chưa đóng thì chặn "Bạn chưa mở ca"; ca ở PendingClose thì chặn "Ca đang chờ duyệt đóng, chưa ghi được khoản này." Khoản Nộp két có ô Người nhận tuỳ chọn (`ShiftCashMovement.Recipient`, tối đa 200 ký tự, trống được) để phía két sắt hoặc kế toán đối chiếu; hiện ở khối 5a của báo cáo bàn giao ca; không bắt buộc, bỏ khoảng trắng đầu và cuối rồi đếm, quá 200 ký tự thì chặn "Người nhận tối đa 200 ký tự." và không đổi cách tính `TotalDrop` (D89); khoản Chi không có ô Người nhận và máy chủ từ chối `Recipient` gửi kèm khoản Chi (BR-M10-103). Khoản ghi sau `Shift.FirstCountedAt` được đánh dấu theo BR-M10-094. | điều phối viên chốt 2026-11-14 (OQ-M10-010 đã đóng); QĐ #2 (đối soát tiền mặt); SM-05 |
| BR-M10-067 | PHẢI | `Amount` bắt buộc, số nguyên đồng từ 1 trở lên, tối đa 13 chữ số; sai thì khoá nút Xác nhận ghi và hiện "Số tiền phải là số nguyên lớn hơn 0." `Reason` bắt buộc, bỏ khoảng trắng đầu và cuối rồi đếm, từ 1 đến 500 ký tự; thiếu thì khoá nút và hiện "Vui lòng nhập lý do." (máy chủ kiểm lại, BR-M10-103). | điều phối viên chốt 2026-11-14; DC-11 |
| BR-M10-068 | PHẢI | Khoản chưa huỷ tính vào `ExpectedCash`: `TotalDrop` là tổng `Amount` loại Nộp két, `TotalPayout` là tổng `Amount` loại Chi tiền mặt trừ khoản Bị từ chối (BR-M10-081), cả hai trừ vào tiền kỳ vọng (BR-M10-010). Chi tiền mặt chỉ để đối soát tiền mặt: KHÔNG tạo `Transaction`, không có thuế, không có hoá đơn và không vào báo cáo doanh thu hay chi phí; hộp thoại Chi tiền mặt ghi "Khoản chi chỉ để đối soát tiền mặt của ca, không thay chứng từ chi." Hệ thống KHÔNG so `Amount` với tiền kỳ vọng vì chủ ca không thấy số này (BR-M10-065). Hạn mức và người xác nhận do khách sạn đặt theo CF-19: khoản Chi vượt hạn mức chờ người thứ hai theo BR-M10-079 và BR-M10-080; Nộp két không áp hạn mức (OQ-M10-018 đã đóng theo hợp đồng 0.4.0). | điều phối viên chốt 2026-11-14; BR-M10-017; QĐ #2; CF-19; XF-12 bước 6; M2-09 |
| BR-M10-069 | PHẢI | Huỷ khoản chỉ cho chủ ca, khi ca Open và khoản chưa huỷ. `VoidReason` bắt buộc từ 1 đến 500 ký tự. Hệ thống đặt `IsVoided` true, ghi `VoidReason`, `UpdatedDate`, `UpdatedUser`; KHÔNG xoá dòng. Khoản đã huỷ không tính vào `TotalDrop` hay `TotalPayout` nhưng vẫn hiện trong danh sách và báo cáo kèm nhãn "Đã huỷ". Huỷ lần hai một khoản hoặc huỷ khoản Bị từ chối: `ERR-STATE`. Huỷ khoản đang Chờ xác nhận được phép: khoản đã huỷ không còn là khoản chờ nên không chặn Đóng ca (BR-M10-075). Core ghi nhật ký trước, sau và lý do. Lý do huỷ trống thì khoá nút và hiện "Vui lòng nhập lý do huỷ."; huỷ khoản ghi sau lần đếm đầu cũng tính vào dấu vết (BR-M10-094). | điều phối viên chốt 2026-11-14; BR-M10-016; BR-M10-005 |
| BR-M10-094 | PHẢI | Dấu vết sau lần đếm đầu (D89, hợp đồng 0.4.40, OQ-M10-031 đã đóng; làm rõ theo hợp đồng 0.4.43, D91; hợp đồng 0.4.44 ghi cùng cách đếm khoản huỷ sau mốc ở NA-13 (c1)). Sau lần Xem chênh lệch đầu của chủ ca (`Shift.FirstCountedAt`, BR-M10-073) chủ ca vẫn ghi khoản Nộp két, Chi tiền mặt, huỷ khoản và Sửa tiền đầu ca được (không chặn việc quên ghi khoản hợp lệ), nhưng mọi thao tác sau mốc đó được đánh dấu ở danh sách khoản, ở khối 5a, 5b, 5c của báo cáo bàn giao ca và đếm vào NA-13 phần (c1) (BR-M10-095), tính theo từng thao tác: dòng ghi có `CreatedDate` sau `FirstCountedAt` mang nhãn "Ghi sau lần đếm đầu"; khoản đã huỷ có `UpdatedDate` sau `FirstCountedAt` mang nhãn "Huỷ sau lần đếm đầu" (khoản ghi trước mốc rồi huỷ sau mốc chỉ mang nhãn huỷ, dòng ghi của nó không mang nhãn "Ghi sau lần đếm đầu"; khoản vừa ghi vừa huỷ sau mốc mang cả hai nhãn). Dấu được tính ra khi hiển thị từ các mốc thời gian, không lưu thêm cột. Ca chưa có `FirstCountedAt` (chưa Xem chênh lệch, ca cũ, hoặc ca đóng cưỡng bức mà chủ ca chưa từng Xem chênh lệch) không có dấu. | XF-12 bước 3; NA-13; D89 |
| BR-M10-070 | PHẢI | Ghi khoản, Huỷ khoản, Xác nhận khoản chi và Từ chối khoản chi chạy trong TX-14: lấy khoá chia sẻ `TimeSystem`, rồi khoá độc quyền dòng `Shift`; Đóng ca đang chạy thì lệnh chờ rồi nhận `ERR-STATE` nếu ca đã Closed hoặc PendingClose. Nhờ vậy mọi khoản đã ghi trước khi Đóng ca lấy khoá đều nằm trong số liệu đóng ca, và không có khoản nào ghi vào ca đã đóng. | TX-14; mục 7 hợp đồng; INV-18 |
| BR-M10-071 | PHẢI | Danh sách khoản của chủ ca chỉ hiện khoản của ca chưa đóng của chính người dùng; sau khi ca Closed khoản chỉ đọc và hiện ở báo cáo bàn giao ca (BR-M10-045). Mọi người dùng xem được khoản của mọi ca qua báo cáo (luồng phẳng, D12). Danh sách khoản Chi chờ xác nhận của cả khách sạn theo BR-M10-082. | BR-M10-005; D12 |
| BR-M10-079 | PHẢI | Khi khách sạn đã đặt hạn mức CF-19 (`PayoutApprovalLimit` không trống) và `Amount` của khoản Chi tiền mặt lớn hơn hạn mức (bằng hạn mức thì không vượt), lệnh Ghi khoản KHÔNG chặn: dòng `ShiftCashMovement` ghi với `ApprovalStatus` 0 (Chờ xác nhận) và hộp thoại hiện "Khoản chi vượt hạn mức [hạn mức], chờ người thứ hai xác nhận." Khoản Chi không vượt hạn mức, mọi khoản khi CF-19 trống và mọi khoản Nộp két ghi thẳng với `ApprovalStatus` trống (không cần xác nhận). Khoản Chờ xác nhận vẫn tính vào `TotalPayout` và `ExpectedCash` vì tiền đã ra khỏi két (BR-M10-010). Hạn mức xét theo từng khoản có số tiền vượt hạn mức (XF-12 bước 6), không cộng dồn trong ca (OQ-M10-020 đã đóng theo hợp đồng 0.4.1). `ApprovalStatus` của khoản Chi (Chờ xác nhận, Đã xác nhận, Bị từ chối) là khái niệm khác `Shift.Status` (Chờ duyệt đóng). | XF-12 bước 6; CF-19; SM-05; TX-14; M2-09; D34 |
| BR-M10-080 | PHẢI | Xác nhận hoặc Từ chối khoản Chi Chờ xác nhận do người thứ hai: người thực hiện PHẢI khác người chi (`ShiftCashMovement.CreatedUser`); trùng thì chặn "Người xác nhận phải khác người chi." và nút khoá trên dòng của chính người dùng. Cả hai bắt buộc ghi chú `DecisionNote` từ 1 đến 500 ký tự, thiếu thì khoá nút và hiện "Vui lòng nhập ghi chú." Lệnh chạy trong TX-14: lấy khoá độc quyền dòng `Shift` của khoản; khoản không còn Chờ xác nhận hoặc đã huỷ thì `ERR-STATE`. Xác nhận đặt `ApprovalStatus` 1, Từ chối đặt 2; hệ thống ghi `DecidedByUserId`, `DecidedAt`, `DecisionNote`; core ghi nhật ký trước (Chờ xác nhận), sau và ghi chú. Cả hai là hành động nhạy cảm có mã riêng (BR-M10-018). | XF-12 bước 6; mục 12 hợp đồng; SM-05; TX-14 |
| BR-M10-081 | PHẢI | Khoản Chi Bị từ chối KHÔNG tính vào `TotalPayout` và `ExpectedCash`: tiền đã ra khỏi két mà quản lý không công nhận khoản chi nên hiện thành chênh lệch thiếu khi đóng ca, chủ ca giải trình bằng `DifferenceReason` và chênh lệch vượt CF-05 vẫn cần người thứ hai duyệt. Khoản Bị từ chối vẫn hiện trong danh sách và báo cáo bàn giao ca kèm nhãn "Bị từ chối" và ghi chú, không huỷ được và không đổi trạng thái nữa. Khoản Đã xác nhận tính vào `ExpectedCash` như khoản ghi thẳng [CẦN XÁC NHẬN: OQ-M10-021]. | XF-12 bước 6; SM-05; M2-09 |
| BR-M10-082 | PHẢI | Bảng Khoản chi chờ xác nhận của khách sạn đang chọn hiện mọi khoản Chi chưa huỷ ở trạng thái Chờ xác nhận của mọi ca chưa đóng, sắp theo `CreatedDate` tăng dần (khoản cũ nhất trước), phân trang theo DC-14; cột: Mã khoản, Chủ ca, Giờ ghi, Số tiền, Lý do. Mọi người dùng vào được chức năng đều xem được (luồng phẳng, D12); nút Xác nhận và Từ chối khoá trên dòng của chính người dùng (BR-M10-080). | XF-12 bước 6; DC-14; D12 |

#### Luồng
Áp dụng LF-M10-01 ở bước 4 của luồng ghi khoản cho việc tính lại `TotalDrop` và `TotalPayout`. Luồng ghi khoản:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Nộp két và chi tiền mặt với khách sạn đã chọn | Hiện bảng khoản của ca của người dùng; chưa có ca: "Bạn chưa mở ca" (BR-M10-066, BR-M10-071) |
| 2 | Người dùng | Bấm Nộp két hoặc Chi tiền mặt, nhập `Amount`, `Reason` và (chỉ Nộp két, tuỳ chọn) `Recipient`, bấm Xác nhận ghi | Lệnh mang `RequestId` đã sinh lúc mở hộp thoại; số tiền, lý do hoặc người nhận sai: khoá nút (BR-M10-066, BR-M10-067, BR-M10-014) |
| 3 | Hệ thống | Mở TX-14; lấy khoá chia sẻ `TimeSystem`, rồi khoá độc quyền dòng `Shift`; kiểm ca Open của chính người dùng | Ca đã Closed hoặc PendingClose: `ERR-STATE`; không có ca: "Bạn chưa mở ca" (BR-M10-066, BR-M10-070) |
| 4 | Hệ thống | Ghi dòng `ShiftCashMovement`; khoản Chi lớn hơn hạn mức CF-19 (khi đã đặt) ghi với `ApprovalStatus` 0 (BR-M10-079); `TotalDrop` hoặc `TotalPayout` của ca tăng khi tính lại theo LF-M10-01 | Lỗi ghi: không ghi gì (BR-M10-015, BR-M10-068) |
| 5 | Hệ thống | Commit; core ghi nhật ký | Bảng khoản hiện dòng mới (khoản vượt hạn mức hiện "Khoản chi vượt hạn mức [hạn mức], chờ người thứ hai xác nhận."); không có `Transaction` nào được tạo (BR-M10-017) |

Luồng huỷ khoản:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Huỷ khoản trên một dòng Hiệu lực | Hộp thoại hiện ô Lý do huỷ |
| 2 | Người dùng | Nhập lý do huỷ, bấm Xác nhận huỷ | Lý do trống: khoá nút (BR-M10-069); giao diện sinh `RequestId` |
| 3 | Hệ thống | Mở TX-14, lấy khoá độc quyền dòng `Shift`; kiểm ca Open và khoản chưa huỷ | Ca đã đổi hoặc khoản đã huỷ: `ERR-STATE` |
| 4 | Hệ thống | Đặt `IsVoided` true, ghi `VoidReason`, `UpdatedDate`, `UpdatedUser` | Khoản không còn tính vào `ExpectedCash` (BR-M10-069) |
| 5 | Hệ thống | Commit; core ghi nhật ký trước, sau và lý do | Dòng hiện nhãn "Đã huỷ" |

Luồng xác nhận hoặc từ chối khoản Chi (người thứ hai):

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Nộp két và chi tiền mặt, xem bảng Khoản chi chờ xác nhận của khách sạn (BR-M10-082) | Dòng của chính người dùng thì nút Xác nhận và Từ chối khoá (BR-M10-080) |
| 2 | Người dùng | Chọn một dòng, bấm Xác nhận hoặc Từ chối, nhập ghi chú, bấm xác nhận | Lệnh mang `RequestId` đã sinh lúc mở hộp thoại; ghi chú trống: khoá nút (BR-M10-080, BR-M10-014) |
| 3 | Hệ thống | Mở TX-14; lấy khoá chia sẻ `TimeSystem`, rồi khoá độc quyền dòng `Shift` của khoản; kiểm khoản còn Chờ xác nhận, chưa huỷ và người thực hiện khác `CreatedUser` | Khoản đã quyết định, đã huỷ hoặc ca đã đổi: `ERR-STATE`; trùng người chi: chặn "Người xác nhận phải khác người chi." (BR-M10-080) |
| 4 | Hệ thống | Xác nhận: đặt `ApprovalStatus` 1; Từ chối: đặt `ApprovalStatus` 2; ghi `DecidedByUserId`, `DecidedAt`, `DecisionNote` | Lỗi ghi: không đổi gì (BR-M10-015) |
| 5 | Hệ thống | Commit; core ghi nhật ký trước, sau và ghi chú | Dòng rời bảng chờ; ca hết một khoản chờ (BR-M10-075); khoản Bị từ chối không còn tính vào `ExpectedCash` (BR-M10-081) |

#### Hậu điều kiện
Sau Ghi khoản thành công: có thêm một dòng `ShiftCashMovement` hiệu lực, `ExpectedCash` của ca giảm đúng `Amount`; không có `Transaction` mới; core có nhật ký. Sau Huỷ khoản thành công: dòng đó `IsVoided` true còn nguyên, `ExpectedCash` tăng lại đúng `Amount`; core có nhật ký trước, sau và lý do. Sau Xác nhận khoản chi: `ApprovalStatus` 1 cùng `DecidedByUserId`, `DecidedAt`, `DecisionNote`, khoản vẫn tính vào `ExpectedCash`, ca hết một khoản chờ. Sau Từ chối khoản chi: `ApprovalStatus` 2, khoản bị loại khỏi `TotalPayout` và `ExpectedCash`; cả hai có nhật ký trước (Chờ xác nhận), sau và ghi chú. Sau khi bị chặn hoặc `ERR-STATE`: không dữ liệu nào đổi.

#### Nghiệm thu
AC-M10-057, AC-M10-058, AC-M10-059, AC-M10-060, AC-M10-061, AC-M10-062, AC-M10-063, AC-M10-071, AC-M10-072, AC-M10-073, AC-M10-074, AC-M10-075, AC-M10-109, AC-M10-114, AC-M10-134, AC-M10-126, AC-M10-139.

#### Nguồn
Điều phối viên chốt ngày 2026-11-14 (OQ-M10-010 đã đóng): chức năng Nộp két và Chi tiền mặt trong ca, bảng `ShiftCashMovement`, tính vào tiền kỳ vọng, không phải sổ chi phí, dùng TX-14. `QUYET_DINH_CAN_CHOT.md` QĐ #2 và `M14_VanHanhThucChien.md` mục 1 điểm 1 (đối soát tiền mặt cuối ca). Hợp đồng luồng TX-14, INV-18. Nguồn cũ không có chức năng này; nút, trường và thông điệp là thiết kế mới của người viết. Bản 0.4.0: hợp đồng XF-12 bước 6, SM-05 (`ApprovalStatus` của khoản Chi), TX-14, CF-19, mục 12 (xác nhận khoản Chi vượt hạn mức); phát hiện review M2-09; quyết định D34. Bản 0.8 (hợp đồng 0.4.43, D91, đợt sửa R10): ô Người nhận ở Nộp két (BR-M10-066), nhãn "Huỷ sau lần đếm đầu" (BR-M10-094), máy chủ kiểm đầu vào (BR-M10-103).

