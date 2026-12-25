---
part_of: MOD-08
file: 04_F05_chuyen-trang-va-chuyen-folio.md
kind: function
function: M08-F05
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F05.md]
---
### M08-F05 Chuyển trang và chuyển Folio

#### Mục đích
Cho chuyển giao dịch giữa các trang của cùng một Folio (cách chia bill trong một Folio, D36) hoặc giữa các Folio của cùng một đơn, kể cả sổ quỹ chung (cách dồn bill, D36), mà không đổi số tiền và không sinh giao dịch mới. Số dư các bill liên quan đổi, tổng `Balance` của đơn không đổi.

#### Tác nhân và tiền điều kiện
Lễ tân, kế toán. Phạm vi `per_hotel`. Tiền điều kiện: người dùng đã mở màn Folio (M08-F01), chọn một hoặc nhiều dòng giao dịch hiệu lực (không ở trang 100) của một Folio chưa đóng sổ và mở mục Chuyển trang hoặc Chuyển FOLIO của menu Hành động.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M08-F05-MOVE_PAGE | Nút XÁC NHẬN THỰC HIỆN của hộp thoại Chuyển trang; ô Chuyển đến trang; ô Ghi chú | Đổi `Page` của các giao dịch đã chọn sang trang đích bằng CMD-03 (LF-M08-02) | Khoá khi chưa chọn trang đích hoặc đang xử lý; trang trùng trang nguồn bị khoá trong danh sách chọn |
| M08-F05-MOVE_FOLIO | Nút XÁC NHẬN THỰC HIỆN của hộp thoại Chuyển FOLIO; ô Chuyển đến Folio; ô Chuyển đến trang; ô Ghi chú | Đổi `FolioReservationRoomId` của các giao dịch đã chọn sang Folio đích bằng CMD-03 | Khoá khi chưa chọn Folio đích hoặc đang xử lý; Folio trùng Folio nguồn và Folio đã đóng sổ bị khoá trong danh sách chọn |
| - | Nút ĐÓNG (dấu ×) | Đóng hộp thoại không chuyển | Luôn hiện |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Số giao dịch chọn | int | có | lớn hơn 0 và tối đa 200 (kể cả dòng điều chỉnh đi kèm, BR-M08-213); chỉ hiển thị | số dòng đã chọn | BR-M08-067 |
| Từ Folio, phòng, trang | nvarchar | có | mã Folio, mã phòng hoặc MAIN, số trang nguồn; chỉ hiển thị | Folio và trang đang chọn | BR-M08-067 |
| Chuyển đến Folio (`FolioReservationRoomId` mới) | int | không | bắt buộc ở chuyển Folio; phòng-đơn của cùng đơn chưa đóng sổ, hoặc sổ quỹ chung; khác Folio nguồn | - | BR-M08-069 |
| Chuyển đến trang (`Page` mới) | int | có | từ 1 đến CF-08; khác trang nguồn khi chuyển trang; 100 không chọn được | trang nguồn khi chuyển Folio | BR-M08-068, BR-M08-069 |
| Ghi chú | nvarchar | không | tối đa 500 ký tự; ghi vào nhật ký trước và sau | trống | BR-M08-073 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M08-001, BR-M08-002, BR-M08-003, BR-M08-004, BR-M08-005, BR-M08-006, BR-M08-007, BR-M08-008, BR-M08-009, BR-M08-010, BR-M08-011, BR-M08-012, BR-M08-013, BR-M08-014, BR-M08-015, BR-M08-016, BR-M08-017, BR-M08-018, BR-M08-019, BR-M08-020, BR-M08-021, BR-M08-022, BR-M08-023, BR-M08-024, BR-M08-025, BR-M08-026, BR-M08-027, BR-M08-137, BR-M08-193, BR-M08-194, BR-M08-195, BR-M08-196, BR-M08-215.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M08-067 | PHẢI | Người dùng chọn một hoặc nhiều giao dịch hiệu lực của cùng một Folio và một trang; giao dịch ở trang 100 không chọn được. Một lệnh chuyển là một đơn vị nguyên tử: một giao dịch vướng thì từ chối cả lệnh và liệt kê giao dịch vướng. Không chọn giao dịch nào thì chặn "Bạn chưa chọn giao dịch nào". | BP-17; INV-25; `ReservationController` (`TransactionMovePage`, `TransactionMoveFolio`) |
| BR-M08-068 | PHẢI | Chuyển trang đổi `Page` của giao dịch sang trang đích từ 1 đến CF-08, khác trang nguồn, trong cùng Folio (trang đích trùng trang nguồn hoặc ngoài khoảng, kể cả 100, bị chặn "Trang đích không hợp lệ"); đây là cách chia bill trong một Folio (D36). Folio PHẢI chưa đóng sổ. `Balance` của Folio và tổng `Balance` đơn không đổi, nhưng số dư của bill nguồn và bill đích đổi. Bill nguồn và bill đích đều PHẢI chưa nằm trong hoá đơn điện tử còn hiệu lực (MOD-09 đăng ký kiểm vào GATE-07 với `Operation` chuyển trang), ngược lại chặn "Chuyển thất bại, bill nguồn hoặc bill đích đã nằm trong hoá đơn điện tử còn hiệu lực": lý lẽ "không đổi số tiền" của bản 0.3.x không còn đúng vì hoá đơn khoá theo bill. Kiểm này là kiểm phòng thủ: bill chỉ vào hoá đơn khi đơn đã hoàn tất và Folio đã đóng sổ, mà Folio đã đóng sổ bị BR-M08-072 chặn trước, nên với dữ liệu hợp lệ thông điệp này không xuất hiện; kiểm vẫn chạy để chặn dữ liệu lệch (hoá đơn gắn vào bill của Folio chưa đóng sổ do lỗi nơi khác). Không đổi cột nào khác; ghi AuditLog (`Page` cũ và mới). Thông tin khách của bill (`FolioPageInfo`) không đi theo giao dịch (BR-M08-114). | XF-08 bước 2; GAP-04; INV-13; INV-21; D35; D36 |
| BR-M08-069 | PHẢI | Chuyển Folio đổi `FolioReservationRoomId` sang một phòng-đơn khác của cùng đơn hoặc sang sổ quỹ chung, và ngược lại; đây là cách dồn bill (ví dụ công ty trả phòng thì dồn vào sổ quỹ chung, D36). Folio nguồn và Folio đích PHẢI chưa đóng sổ, khác nhau, cùng đơn (INV-16); Folio đích trùng Folio nguồn hoặc thuộc đơn khác bị chặn "Folio đích không hợp lệ", trang đích ngoài khoảng từ 1 đến CF-08 (kể cả 100) bị chặn "Trang đích không hợp lệ". Bill nguồn và bill đích KHÔNG được nằm trong hoá đơn điện tử còn hiệu lực, ngược lại chặn "Chuyển thất bại, bill nguồn hoặc bill đích đã nằm trong hoá đơn điện tử còn hiệu lực"; kiểm này là kiểm phòng thủ như BR-M08-068. `Page` đích mặc định giữ trang hiện tại, đổi được trong cùng lệnh. Không đổi `UseReservationRoomId`, `RoomId`, `DateSystem`, các cột tiền, `ShiftId`. Ghi AuditLog (`FolioReservationRoomId` và `Page` cũ, mới). Thông tin khách của bill (`FolioPageInfo`) không đi theo giao dịch (BR-M08-114). | XF-08 bước 3; GAP-04; INV-03; INV-13; INV-16; INV-21; D36 |
| BR-M08-070 | PHẢI | Tổng `Balance` của đơn trước và sau lệnh bằng nhau tuyệt đối; tổng từng bill của đơn trước và sau lệnh có thể đổi (INV-03). Hệ thống kiểm tổng `Balance` đơn trong cùng giao dịch, lệch thì huỷ toàn bộ. Chuyển nhiều lần qua các Folio A, B, C rồi về A thì `Balance` từng Folio trở về đúng giá trị ban đầu và tổng đơn không đổi ở mọi bước. | INV-03; M15 test 5 |
| BR-M08-071 | PHẢI | Chuyển trang và chuyển Folio KHÔNG yêu cầu giao dịch cùng ngày hệ thống (khác Huỷ), vì không đổi tổng của đơn; điều kiện ngày của INV-12 chỉ áp cho Huỷ: GATE-07 nhận tham số `Operation` (huỷ, chuyển trang, chuyển Folio) và chỉ kiểm ngày khi `Operation` là huỷ. Kiểm tra hoá đơn của MOD-09 chặn cả ba thao tác: huỷ khi giao dịch nằm trong bill thuộc hoá đơn còn hiệu lực; chuyển trang và chuyển Folio khi bill nguồn hoặc bill đích nằm trong hoá đơn còn hiệu lực (BR-M08-068, BR-M08-069). GATE-07 không chạy cho dòng điều chỉnh của M08-F08 (dòng đó là giao dịch mới, kiểm bằng GATE-09). | XF-08 bước 2 và 3; SM-06; GATE-07; GAP-04; OQ-M08-005 đã đóng |
| BR-M08-072 | PHẢI | Folio nguồn hoặc đích đã đóng sổ thì chặn: với Folio phòng "Cập nhật thất bại, trạng thái phòng CHECKOUT không thể cập nhật" (hoặc CANCEL, NO SHOW); với sổ quỹ chung "Cập nhật thất bại, đơn đã ở trạng thái cuối". | XF-08 bước 2 và 3; GAP-16; `ReservationController` (thông điệp bản cũ) |
| BR-M08-073 | PHẢI | Ghi chú của hộp thoại là tuỳ chọn, tối đa 500 ký tự, ghi vào nhật ký trước và sau (không bắt buộc lý do). Chuyển trang và chuyển Folio là hành động nhạy cảm có mã riêng `M08-F05-MOVE_PAGE`, `M08-F05-MOVE_FOLIO`. | Mục 12 hợp đồng; BR-M08-021 |
| BR-M08-197 | PHẢI | Dấu của bill sau khi chuyển (D89). Ngoài kiểm tổng `Balance` đơn không đổi (BR-M08-070), máy chủ kiểm lại điều kiện dấu của mọi bill bị chạm (bill nguồn và bill đích) trong cùng giao dịch, theo thứ tự `Id` tăng dần của giao dịch hiệu lực còn lại trong bill sau khi chuyển: (a) với mỗi dòng Refund hiệu lực, tổng `Total` của các giao dịch hiệu lực cùng bill có `Id` không lớn hơn `Id` của dòng Refund đó phải không dương (đúng điều kiện BR-M08-117 lúc ghi); (b) với mỗi dòng `COMPENSATION` hiệu lực, tổng như vậy phải không âm (đúng điều kiện BR-M08-142 lúc ghi). Vi phạm thì từ chối cả lệnh, không ghi gì, thông điệp "Chuyển làm bill (Folio [tên], trang [n]) vi phạm điều kiện hoàn tiền hoặc đền bù của giao dịch [mã]". Ví dụ: chuyển khoản cọc −500,000 ra khỏi bill còn lại dòng Refund +500,000 làm bill nguồn dương chỉ vì Refund, bị chặn; chuyển khoản Revenue ra khỏi bill còn lại dòng `COMPENSATION` làm bill âm thì bị chặn. | BR-M08-117; BR-M08-142; XF-08 bước 2 và 3; D89 |
| BR-M08-198 | PHẢI | Chuyển giao dịch gốc và dòng điều chỉnh của nó đi cùng nhau (D89). Chuyển trang hoặc chuyển Folio PHẢI mang giao dịch gốc cùng mọi dòng điều chỉnh một phần (chức năng sinh ra dòng điều chỉnh này đã bỏ từ 2026-12-23, Folio #55 / #68; dòng cũ vẫn tồn tại) còn hiệu lực trỏ về nó (`ReferentType` Edit, `PostMode` 0 hoặc trống, chưa huỷ) trong cùng một lệnh, vì dòng điều chỉnh của M08-F02 phải cùng Folio và cùng bill với gốc (BR-M08-048, BR-M08-116). Dòng điều chỉnh của M08-F08 (`PostMode` 1) nằm ở bill điều chỉnh của sổ quỹ chung (BR-M08-095), không cùng bill với gốc nên không đi cùng được: giao dịch gốc đã được điều chỉnh bằng M08-F08 không chuyển trang hoặc chuyển Folio được, bị chặn "Giao dịch đã được điều chỉnh sau Check-out hoặc sau đóng ngày, không chuyển trang hoặc chuyển Folio được" (D91). Giao diện: chọn giao dịch gốc thì các dòng điều chỉnh của nó tự được chọn kèm và hiện nhãn "kèm [k] dòng điều chỉnh"; chọn dòng điều chỉnh mà không chọn gốc thì chặn "Dòng điều chỉnh phải chuyển cùng giao dịch gốc [mã]". Máy chủ kiểm lại: lệnh gửi thẳng thiếu gốc hoặc thiếu một dòng điều chỉnh bị từ chối cả lệnh, không ghi gì. Số lượng chọn tối đa vẫn là giới hạn của lệnh (BR-M08-059), dòng chọn kèm tính vào giới hạn đó. | BR-M08-048; BR-M08-116; XF-08 bước 2 và 3; D89 |
| BR-M08-213 | PHẢI | Một lệnh chuyển trang hoặc chuyển Folio tối đa 200 giao dịch, cùng giới hạn với lệnh huỷ (BR-M08-059; D91). Các dòng điều chỉnh một phần (chức năng sinh ra dòng điều chỉnh này đã bỏ từ 2026-12-23, Folio #55 / #68; dòng cũ vẫn tồn tại) được chọn kèm giao dịch gốc (BR-M08-198) tính vào 200. Chọn quá 200 thì nút XÁC NHẬN THỰC HIỆN khoá và lệnh gửi thẳng bị chặn "Một lệnh chuyển tối đa 200 giao dịch, bạn đã chọn [N]", không ghi gì; muốn chuyển nhiều hơn thì chia thành nhiều lệnh, mỗi lệnh là một đơn vị nguyên tử riêng. Lệnh chuyển mang `ExpectedDate` bắt buộc (BR-M08-007) và `RequestId` của hộp thoại (BR-M08-013), và nhận `ERR-BUSY` khi chờ khoá của Đóng ngày quá hạn (BR-M08-014, AC-M08-343). | BR-M08-059; BR-M08-198; BR-M08-013; BR-M08-014; DC-13; D91 |
| BR-M08-074 | PHẢI | Mỗi lệnh chuyển phát EV-07 cho từng giao dịch, mang mã giao dịch, Folio và trang cũ, mới; không đồng bộ; ghi vào `EventOutbox` trong cùng giao dịch; chưa có bên nhận (điểm gắn EP-04). Chuyển KHÔNG phát EV-05 hay EV-06. | EV-07; EP-04; CR-05 |

#### Luồng
Áp dụng LF-M08-02 với thao tác Chuyển trang hoặc Chuyển Folio. Khác biệt ở các bước sau:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Chọn dòng giao dịch rồi bấm mục Chuyển trang hoặc Chuyển FOLIO | Hộp thoại hiện số giao dịch, Folio, trang nguồn (BR-M08-067) |
| 2 | Người dùng | Chọn trang đích (chuyển trang) hoặc Folio đích và trang đích (chuyển Folio), nhập ghi chú, bấm XÁC NHẬN THỰC HIỆN | Hệ thống gửi CMD-03 với `RequestId` của hộp thoại |
| 3 | Hệ thống | Kiểm Folio chưa đóng sổ, giao dịch hiệu lực, hoá đơn (chuyển Folio) theo BR-M08-068 hoặc BR-M08-069 | Có vướng: từ chối cả lệnh, hiện thông điệp (BR-M08-072) |
| 4 | Hệ thống | Đổi `Page` hoặc `FolioReservationRoomId`, ghi AuditLog, phát EV-07 | Lỗi ghi: không ghi gì |
| 5 | Hệ thống | Kiểm tổng `Balance` đơn không đổi rồi commit | Lệch: huỷ toàn bộ (BR-M08-070) |
| 6 | Người dùng | Nhận thông báo thành công | Màn Folio nạp lại; `Balance` từng Folio và từng trang đổi đúng |

#### Hậu điều kiện
Sau chuyển trang thành công: các giao dịch ở trang đích của cùng Folio, số dư bill nguồn giảm và số dư bill đích tăng đúng tổng `Total` đã chuyển, `Balance` Folio không đổi. Sau chuyển Folio thành công: `Balance` Folio nguồn giảm, `Balance` Folio đích tăng đúng tổng `Total` đã chuyển, tổng `Balance` của đơn không đổi. Có AuditLog trước và sau, EV-07 trong `EventOutbox`, nhật ký thao tác của core. Không có giao dịch mới nào được tạo; thông tin khách của bill (`FolioPageInfo`) không đổi.

#### Nghiệm thu
AC-M08-347, AC-M08-343, AC-M08-351, AC-M08-001, AC-M08-002, AC-M08-003, AC-M08-004, AC-M08-005, AC-M08-007, AC-M08-018, AC-M08-019, AC-M08-020, AC-M08-021, AC-M08-026, AC-M08-027, AC-M08-028, AC-M08-029, AC-M08-030, AC-M08-033, AC-M08-076, AC-M08-077, AC-M08-078, AC-M08-079, AC-M08-080, AC-M08-081, AC-M08-082, AC-M08-083, AC-M08-126, AC-M08-148, AC-M08-149, AC-M08-283, AC-M08-284, AC-M08-372, AC-M08-330

#### Nguồn
`06_GiaoDichHoaDon/01_Transaction.md` mục 4.2 (BP-17); `UX_PhanTichManHinh.md__3.md` mục 9; `DB_CoSoDuLieu.md__4.md` mục B.11; M9 mục 6 dòng 4; M15 test 5; hợp đồng XF-08, GAP-04, GAP-16. Mã bản cũ đã đối chiếu: `transaction-to-page.component.html`, `transaction-to-folio.component.html`, `ReservationController` (`TransactionMovePage`, `TransactionMoveFolio`). Khác bản cũ: kiểm hoá đơn điện tử khi chuyển Folio, ghi AuditLog, kiểm tổng `Balance` đơn trong giao dịch, sổ quỹ chung là Folio có `FolioReservationRoomId` trống thay cho phòng ảo; điều kiện "Folio đã đóng sổ" của sổ quỹ chung nay đã định nghĩa (GAP-16). Bổ sung bản 0.4.0: hợp đồng luồng 0.4.0 (XF-08 bước 2 và 3, GATE-07, GAP-04, INV-03, INV-13, D35, D36): chuyển trang và chuyển Folio bị chặn khi bill nguồn hoặc bill đích nằm trong hoá đơn còn hiệu lực; chuyển trang là cách chia bill, chuyển Folio là cách dồn bill.

