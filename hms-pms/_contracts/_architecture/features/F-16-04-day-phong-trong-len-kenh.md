---
id: F-16-04
name: Đẩy số phòng trống lên Hotel Link theo lịch
module: Channel
module_no: 16
actor: Hệ thống
trang_thai: chot
ma: da-sinh
sources: [doc/modules/MOD-16_ket-noi-kenh-ban/04_F04_hang-doi-thay-doi-di-va-job-day-len-kenh.md, doc/modules/MOD-16_ket-noi-kenh-ban/06_tich-hop.md, A-210, A-211, A-212, A-255]
tables:
  - sql-table/ChannelChange.sql | doc-ghi
  - sql-table/ChannelConnection.sql | chi-doc
  - sql-table/ChannelConnectionState.sql | doc-ghi
  - sql-table/ChannelRoomMap.sql | chi-doc
  - sql-table/ChannelOrder.sql | chi-doc
  - sql-table/ChannelSyncLog.sql | ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
enums: [EChannelChangeStatus, EChannelMode, EChannelSyncOp, EChannelSyncResult, EChannelOrderStatus]
open: []
---

# F-16-04 — Đẩy số phòng trống lên Hotel Link theo lịch

## Mục tiêu
Số phòng trên các trang bán luôn bằng số phòng PMS còn bán được, để không bán trùng. Chỉ gửi những ngày khác với số Hotel Link đang giữ.

## Tiền điều kiện
- Khách sạn đang bật Hotel Link, Chạy thật, tự đẩy bật, `LastAuthOk` khác false, có loại phòng đã ghép.
- Hàng đợi `ChannelChange` đã được ghi bởi sự kiện của PMS (A-211) và job đối soát ba mức (A-212).

## Luồng chính
1. Nhịp mỗi phút (`pms.channel.push`): khách sạn tới hạn `PushIntervalMinutes` thì giữ lượt đẩy.
2. Có việc phải đẩy thì kéo đơn một lượt ngay trước khi gửi (F-16-06), kể cả khi «Tự kéo đơn» đang tắt: công tắc đó chỉ là lịch kéo định kỳ.
3. Lấy các dòng `ChannelChange` đang chờ, cắt theo khoảng [ngày muộn hơn giữa ngày hệ thống và ngày đồng hồ, đủ `PushDays`], gộp theo loại phòng.
4. Chia đoạn tối đa 10 ngày. Mỗi đoạn: đọc số Hotel Link đang giữ (`pms/getInventory`), tính số cần đẩy, chỉ gửi ô khác (`pms/saveInventory`), gộp các ngày liền nhau cùng số.
5. Dòng nào đủ mọi đoạn thì Xong; ghi tình trạng, nhật ký khi có ô được đẩy hoặc có lỗi.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-16-04-1 | Số đẩy cho (loại phòng, đêm) = tối đa của 0 và (quỹ phòng − đang giữ chỗ − đơn kênh chưa vào đặt phòng (R-16-07-19) − số giữ lại). Quỹ phòng và đang giữ chỗ lấy từ `IReservationAvailability`, tính TẠI LÚC đẩy. | BR-M16-016, A-210 |
| R-16-04-2 | Loại phòng đã ghép mà ngừng dùng thì đẩy 0. Loại phòng chưa ghép thì dòng hàng đợi thành Bỏ qua, mã `CHUA_GHEP`. | BR-M16-063 |
| R-16-04-3 | Mỗi khách sạn mỗi lúc một lượt đẩy (tự động hoặc bấm tay): giữ `PushLeaseUntil` 10 phút, gia hạn sau mỗi đoạn, tự nhả khi hết. | BR-M16-065 |
| R-16-04-4 | Không kéo được đơn trước khi đẩy thì HOÃN lượt đẩy, ghi tình trạng «Chưa đẩy vì chưa nhận được đơn»: đẩy khi chưa biết đơn mới sẽ mở lại phòng vừa bán. Quá 30 phút vẫn không kéo được thì vẫn chỉ đẩy các ô GIẢM số phòng. Cũng coi là chưa nhận được đơn khi: lượt kéo Chạy thật đầu tiên chưa xong (`FirstLivePullDone` = false), hoặc lượt kéo còn đơn chưa đọc được. Lượt đẩy dài quá 2 phút từ lần kéo gần nhất thì kéo lại trước đoạn kế. | [AI đề xuất] A-255 |
| R-16-04-5 | Ngày không có trong số Hotel Link trả về nghĩa là CHƯA BIẾT, không phải 0: coi là khác và gửi. | HOTELLINK_ma-nguon |
| R-16-04-6 | `ReleasePeriod` "0", `Action` "Set", số tuyệt đối. Kết quả theo từng loại phòng: loại nào bị từ chối thì dòng hàng đợi của loại đó Lỗi kèm câu của Hotel Link; loại khác vẫn Xong. Mọi loại trong lượt đều bị từ chối cùng một câu thì coi là lỗi chung của tài khoản: dừng lượt, xử lý như lỗi tạm. | BR-M16-068 |
| R-16-04-7 | Lỗi tạm: dòng về Chờ, lần thử kế sau 1, 2, 5, 10, 30 phút rồi cứ 30 phút một lần, không bao giờ tự thành Lỗi. Còn dòng Lỗi hoặc dòng đang chờ thử lại thì tình trạng đẩy vẫn đỏ kèm câu của lỗi gần nhất; lượt không có việc không được làm xanh lại. Dòng Lỗi được đưa về Chờ để đẩy lại ở mỗi lượt đối soát, sau khi đẩy tay loại đó thành công, và khi lưu ghép loại phòng; loại không còn ghép hoặc đêm ngoài khoảng đẩy thì bỏ qua, nên thẻ chỉ đỏ khi kênh còn sai thật. | BR-M16-012, A-212 |
| R-16-04-8 | Một lượt tối đa 8 phút; phần còn lại để nhịp sau. Đoạn gần ngày hệ thống đẩy trước. | HOTELLINK_ma-nguon |
| R-16-04-9 | Chế độ Chạy thử: không đẩy; dòng hàng đợi thành Bỏ qua, mã `CHAY_THU`. Chuyển Chạy thật thì đã xếp lại toàn khoảng (R-16-01-8). | A-255 |
| R-16-04-10 | Đối soát ba mức dùng `PushDays` của khách sạn thay hằng 365; khách sạn chưa Chạy thật thì không xếp. | A-212, A-255 |
| R-16-04-11 | Công tắc hoặc chế độ đổi giữa lượt thì dừng ở đoạn kế, không gửi thêm. | A-251 |
| R-16-04-12 | Dọn hàng đợi: dòng Xong / Bỏ qua cũ hơn 30 ngày xoá mỗi ngày một lần. | A-255 |

## Ngoại lệ & mã lỗi
| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Hotel Link từ chối khoá | XAC_THUC | Dừng, `LastAuthOk` = false, dải trạng thái đỏ ở màn Cấu hình |
| Hotel Link quá tải / lỗi mạng | TAM_THOI | Tự thử lại (R-16-04-7) |
| Hotel Link từ chối một loại phòng | VINH_VIEN | Dòng Lỗi, thẻ số ở màn Đồng bộ đổi đỏ |

## Phạm vi dữ liệu & quyền
- Chạy trong ngữ cảnh từng khách sạn bằng tài khoản chạy job dùng chung; không có quyền riêng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ChannelChange` | SELECT / UPDATE / DELETE | `Status`, `Attempts`, `NextAttemptAt`, `LeaseUntil`, `LastErrorCode`, `LastErrorMessage`, `ProcessedDate`; dọn dòng cũ |
| `ChannelConnectionState` | SELECT / UPDATE | `LastPush*`, `PushLeaseUntil`, `LastAuthOk` |
| `ChannelSyncLog` | INSERT | việc Đẩy phòng trống |
| `ChannelConnection`, `ChannelRoomMap`, `ChannelOrder`, `Hotel`, `RoomType`, `Room`, `RoomBlock`, `ReservationRoom`, `TimeSystem` | SELECT | cấu hình và số phòng |

## Giao diện
[dev duyệt 2026-12-30] Không có màn riêng: thẻ số «Đẩy tự động» ở màn Đồng bộ (F-16-05) và dòng «Chạy gần nhất» ở màn Cấu hình (F-16-01).

## Còn mở
- F-16-03 Đóng bán hoãn tới khi Hotel Link xác nhận nhận lệnh đóng bán (A-251). Đẩy giá cũng vậy (A-255).
- Đoạn 10 ngày và nghỉ 3 giây lấy từ phần mềm cũ; Hotel Link chưa công bố giới hạn chính thức.
