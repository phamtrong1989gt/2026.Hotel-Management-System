---
id: F-16-05
name: Đồng bộ phòng trống thủ công
module: Channel
module_no: 16
actor: QUAN_LY — Quản lý khách sạn (Lễ tân chỉ xem)
trang_thai: chot
ma: da-sinh
sources: [doc/modules/MOD-16_ket-noi-kenh-ban/04_F05_dong-bo-thu-cong-len-kenh.md, A-202, A-206, A-210, A-255]
tables:
  - sql-table/ChannelConnection.sql | chi-doc
  - sql-table/ChannelConnectionState.sql | doc-ghi
  - sql-table/ChannelRoomMap.sql | chi-doc
  - sql-table/ChannelOrder.sql | chi-doc
  - sql-table/ChannelSyncLog.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
enums: [EChannelMode, EChannelSyncOp, EChannelSyncResult]
open: []
---

# F-16-05 — Đồng bộ phòng trống thủ công

## Mục tiêu
Quản lý nhìn một bảng lịch: số Hotel Link đang giữ và số PMS sẽ đẩy của từng loại phòng từng đêm, thấy ngay ô kênh mở dư (dễ bán trùng), sửa tay khi cần và đẩy ngay các ô khác.

## Tiền điều kiện
- Đang bật Hotel Link, có loại phòng đã ghép. Đẩy thật đòi Chạy thật.

## Luồng chính
1. Mở màn: nạp số của PMS cho 31 ngày từ ngày hệ thống (chưa gọi Hotel Link).
2. Bấm «Đọc từ Hotel Link»: đọc số kênh đang giữ của khoảng đang xem, tô ô lệch.
3. Sửa số ở ô (tuỳ ý) rồi bấm «Đẩy n ô thay đổi»; xác nhận; hệ thống gửi đúng các ô khác, trả kết quả từng ô.
4. Giữ chuột ba giây trên ô: xem các phòng đang giữ chỗ đêm đó.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-16-05-1 | Khoảng xem: từ ngày muộn hơn giữa ngày hệ thống và ngày đồng hồ trở đi, 7 / 14 / 31 ngày, tối đa 31 ngày một lần. Chỉ loại phòng đã ghép vào bảng; loại chưa ghép nêu số lượng và tên. | UI bản mẫu, UI-CH-4 |
| R-16-05-2 | Số mặc định của ô = đúng công thức R-16-04-1 (dùng chung một hàm với job). | A-210 |
| R-16-05-3 | Số nhập là số nguyên từ 0 đến quỹ phòng của loại. | UI bản mẫu |
| R-16-05-4 | Lệnh đẩy nhận danh sách ô (loại phòng, ngày, số). Máy chủ ĐỌC LẠI số Hotel Link rồi chỉ gửi ô còn khác; ô không khác trả «đã khớp». Không có chức năng đẩy cả khoảng. | A-206, A-210 |
| R-16-05-5 | Số sửa tay chỉ tạm thời, không lưu; lượt đẩy tự động sau ghi đè (lệnh đẩy tay xếp sẵn một dòng để đưa về số PMS, kể cả ô không rõ kết quả). Đẩy xong, ô trên màn trở về số PMS mới nhất. Đẩy tự động đang tắt thì hộp xác nhận nói rõ số này giữ nguyên trên kênh. Ô đẩy cao hơn số PMS được nêu số lượng trong hộp xác nhận. Chỉ đẩy được trong «Số ngày đẩy trước». Hộp xác nhận nêu số ô sửa tay và chu kỳ đẩy tự động. | A-210, BR-M16-150 |
| R-16-05-6 | Chế độ Chạy thử: đọc và so như thật nhưng không gửi; kết quả và nhật ký ghi «Chạy thử». | A-255 |
| R-16-05-7 | Lượt đẩy tay và lượt tự động dùng chung khoá R-16-04-3; đang có lượt khác thì chờ tối đa 20 giây rồi trả «Đang có lượt đẩy khác, thử lại sau ít phút». | BR-M16-057 |
| R-16-05-8 | Trước khi đẩy tay không bắt kéo đơn; nhưng nếu lần kéo gần nhất lỗi hoặc cũ hơn 10 phút thì hộp xác nhận thêm câu «Chưa nhận được đơn mới từ {giờ}, số phòng có thể chưa đúng». Lượt kéo Chạy thật đầu tiên chưa xong thì không nhận ô TĂNG số phòng. Màn đọc lại số PMS trước khi hỏi và sau khi người dùng đồng ý; số đã đổi thì không gửi, báo «Số phòng vừa thay đổi, xem lại rồi đẩy». | R-16-04-4 |
| R-16-05-9 | Đọc 31 ngày mất vài lần gọi (đoạn 10 ngày, nghỉ 3 giây): màn giữ số cũ và hiện đang đọc, không khoá việc xem. | HOTELLINK_ma-nguon |
| R-16-05-10 | Danh sách phòng đang giữ chỗ của một ô gồm phòng-đơn Booked / In-house, khoá phòng và đơn kênh chưa vào đặt phòng; tổng số dòng = quỹ phòng − còn trống. Tên khách chỉ hiện cho người có quyền xem đặt phòng. | A-209 |
| R-16-05-11 | Bốn thẻ số: ô kênh mở dư / mở thiếu, ô số 0, lần đẩy tự động gần nhất (quá 3 chu kỳ thì «quá hạn») kèm lần nhận đơn (lượt nhận gần nhất lỗi thì nói «Nhận đơn bị lỗi» và giờ nhận được gần nhất), lần đẩy tay gần nhất, trạng thái nối. Lấy từ `ChannelConnectionState` và dòng nhật ký đẩy tay gần nhất. | UI bản mẫu |

## Ngoại lệ & mã lỗi
| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Đang tắt Hotel Link / chưa ghép phòng nào | NOT_READY | Màn trống kèm nút mở Cấu hình |
| Một số ô bị Hotel Link từ chối | PARTIAL | Ô đỏ kèm câu của Hotel Link |
| Đang có lượt đẩy khác | BUSY | Câu R-16-05-7 |
| Hotel Link không trả lời | TAM_THOI | «Hotel Link chưa trả lời, thử lại sau ít phút», giữ số đang có |

## Phạm vi dữ liệu & quyền
- `ChannelSync/Index` (xem, đọc từ Hotel Link, xem nhật ký), `ChannelSync/Push` (đẩy). Người chỉ có Index thấy số, không có ô nhập và nút đẩy.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ChannelConnectionState` | SELECT / UPDATE | thẻ số; `PushLeaseUntil` |
| `ChannelSyncLog` | SELECT / INSERT | lần đẩy tay gần nhất; dòng Đẩy phòng trống có người chạy |
| `ChannelConnection`, `ChannelRoomMap`, `ChannelOrder`, `Hotel`, `RoomType`, `Room`, `RoomBlock`, `ReservationRoom`, `Reservation`, `TimeSystem` | SELECT | số phòng và phòng đang giữ chỗ |

## Giao diện
[dev duyệt 2026-12-30] Bản mẫu `/sample/channel-sync`; khối `ChannelSyncBoardComponent` và `ChannelSyncHoldsComponent` đã ở `features/main/channel-sync/parts/`; chi tiết ở `modules/ChannelConfig/ui-design.md` mục 2.3.

**M1 — Đồng bộ phòng trống**: dải số → thanh ngày → bảng lịch → thanh đẩy ở đáy. Nút «Nhật ký Hotel Link» mở hộp F-16-08.

Màn thật khác bản mẫu ở một điểm: khung «vì sao còn N phòng» có thêm dòng «Đơn kênh chờ xử lý» khi số đó lớn hơn 0 (R-16-05-10).

## Còn mở
- Đọc 31 ngày một lần từng bị Hotel Link từ chối nên phải chia đoạn; nếu họ cho phép dài hơn thì tăng để nhanh hơn.
