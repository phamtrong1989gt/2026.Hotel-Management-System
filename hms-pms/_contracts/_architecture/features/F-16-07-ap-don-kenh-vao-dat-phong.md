---
id: F-16-07
name: Áp đơn kênh vào đặt phòng và danh sách đơn
module: Channel
module_no: 16
actor: Hệ thống (áp tự động); Lễ tân (xem, thử lại, xử lý tay, bỏ qua); Quản lý khách sạn (áp dù hết phòng)
trang_thai: chot
ma: da-sinh
sources: [doc/modules/MOD-16_ket-noi-kenh-ban/04_F07_ap-don-kenh-vao-dat-phong-va-danh-sach.md, F-06-02 R-06-02-35, F-06-04 R-06-04-32, F-06-08 R-06-08-30, A-08, A-204, A-205, A-255]
tables:
  - sql-table/ChannelOrder.sql | doc-ghi
  - sql-table/ChannelOrderEvent.sql | doc-ghi
  - sql-table/ChannelConnection.sql | chi-doc
  - sql-table/ChannelRoomMap.sql | chi-doc
  - sql-table/Reservation.sql | doc-ghi
  - sql-table/ReservationRoom.sql | doc-ghi
  - sql-table/ReservationRoomPrice.sql | doc-ghi
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/RoomType.sql | chi-doc
  - sql-table/BookingStatus.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/Payment.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
enums: [EChannelOrderStatus, EChannelNotificationType, EChannelReceivedVia, EChannelAckState]
open: []
---

# F-16-07 — Áp đơn kênh vào đặt phòng và danh sách đơn

## Mục tiêu
Đơn từ trang bán phòng tự thành đặt phòng, tự sửa, tự huỷ. Người chỉ phải nhìn các đơn vướng, biết vì sao vướng và xử lý ngay ở một màn.

## Tiền điều kiện
- Đơn đã nằm trong hộp thư (F-16-06), khách sạn đang Chạy thật.
- Đã chọn đủ ba mặc định của đơn kênh (F-16-02).

## Luồng chính
**Áp tự động** (ngay sau mỗi lượt kéo, theo thứ tự nhận):
1. Chọn việc theo loại thông báo VÀ đặt phòng đang có mã kênh đó (`Reservation.OnlineCode`): chưa có đặt phòng thì Tạo; có thì Sửa; thông báo huỷ thì Huỷ.
2. Đổi mã loại phòng của kênh sang loại phòng PMS; đổi tiền về đồng; dựng lệnh.
3. Gọi cổng `IChannelReservationGateway` của module Đặt phòng (CMD-08). Mỗi đơn một giao dịch riêng, một đơn hỏng không ảnh hưởng đơn khác.
4. Ghi kết quả vào hộp thư và lịch sử xử lý.

**Người dùng**: mở danh sách, đơn vướng nằm trên cùng; xem chi tiết; Thử lại · Áp dù hết phòng · Đã xử lý tay · Bỏ qua.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-16-07-1 | Cổng `IChannelReservationGateway` (Create · Modify · Cancel · FindByOnlineCode · Link) do module Đặt phòng công bố và cài trong tệp riêng; module kênh bán KHÔNG ghi thẳng ba bảng đặt phòng. Mọi kiểm tra, sự kiện, nhật ký, khoá chống đặt trùng dùng lại đúng đường tạo / sửa / huỷ sẵn có. | A-08, A-238 |
| R-16-07-2 | **Tạo:** một đặt phòng, thuê theo ngày; `Quantity` n thành n phòng-đơn; theo loại phòng, KHÔNG xếp phòng cụ thể; không tạm giữ; `OnlineCode` = mã đơn kênh; người đặt = tên khách (trống thì «Khách từ kênh»), điện thoại, email (kênh thường giấu liên hệ: thiếu cả hai vẫn tạo, chỉ đường kênh được bỏ qua R-06-02-18); nguồn đặt, đối tác, thanh toán = mặc định. Giờ nhận, giờ trả = giờ chuẩn của khách sạn. | R-06-02-35, BR-M16-108 |
| R-16-07-3 | **Giá:** giá từng đêm của phòng-đơn = giá một phòng của đêm đó do kênh gửi, là giá thủ công, ĐÃ gồm thuế phí, lý do ghi «Giá từ kênh». Thiếu giá một đêm bất kỳ, giá bằng 0 hoặc âm: vướng `THIEU_GIA`. Không tự lấy giá trong bảng giá để bù. | R-06-02-35, A-255 |
| R-16-07-4 | Tiền khác VND: đổi bằng tỷ giá `Exchange` của quốc tịch có mã tiền trùng, làm tròn tới đồng; bản sửa tính lại theo tỷ giá lúc áp. Không có tỷ giá hoặc tỷ giá không dương: vướng `CHUA_CO_TY_GIA`. | BR-M16-100 |
| R-16-07-5 | Một dòng phòng bất kỳ chưa ghép loại phòng thì CẢ đơn vướng `CHUA_ANH_XA_LOAI_PHONG`; không tạo một phần. | BR-M16-097 |
| R-16-07-6 | Hết phòng ở bất kỳ đêm nào: cả đơn vướng `HET_PHONG`, nêu loại phòng, đêm, số thiếu. Số trống tính bằng `IReservationAvailability`, cùng khoá với đường đặt trực tiếp. | BR-M16-104 |
| R-16-07-7 | **Sửa:** đưa đặt phòng về đúng nội dung bản mới theo R-06-04-32: ghép dòng theo loại phòng rồi theo ngày; dòng thừa thêm phòng-đơn; phòng-đơn thừa còn Booked thì huỷ không phí, lý do ghi «Huỷ theo đơn của kênh bán». Đổi được người đặt, ngày, giá, số khách. KHÔNG đổi đối tác, nhóm nguồn, thanh toán, nguồn đặt, mã kênh, ghi chú nội bộ của lễ tân. Phòng đã xếp mà ngày mới trùng lịch thì bỏ xếp phòng. Bản sửa của kênh ghi đè phần lễ tân đã sửa tay; mọi phòng bị huỷ, thêm hoặc mất xếp phòng đều có dòng ở lịch sử xử lý. Ngày nhận đã qua mà không đổi thì vẫn sửa được. | R-06-04-32 |
| R-16-07-8 | Đặt phòng đã có phòng Check-in hoặc Check-out: không tự sửa, không tự huỷ, vướng `DON_DA_CHECKIN`. | R-06-04-32, R-06-08-30 |
| R-16-07-9 | **Huỷ:** huỷ từng phòng-đơn còn Booked, không phí, lý do ghi «Huỷ theo đơn của kênh bán». Phòng có bill khác 0 thì giữ lại, vướng `SO_DU_BILL` (không huỷ được phòng nào) hoặc `MOT_PHAN` (huỷ được một phần). Bị chặn vì lý do khác thì giữ câu của lệnh huỷ. Đơn chưa từng vào đặt phòng thì coi là xong, ghi «Không có đặt phòng để huỷ». Đơn ĐÃ từng vào đặt phòng mà nay không đặt phòng nào còn mang mã (lễ tân đổi hoặc xoá mã): Huỷ hay Sửa đều vướng `KHONG_THAY_DAT_PHONG`, không tạo đặt phòng thứ hai. Đặt phòng đã huỷ hết từ trước cũng là xong. | R-06-08-30 |
| R-16-07-10 | Bản mới của đơn đã huỷ trong PMS (nhân viên tự huỷ) mà kênh gửi Sửa: vướng `DON_DA_HUY`, không tự dựng lại. | [dev chốt qua A-255: chỉ đơn vướng mới cần người] |
| R-16-07-11 | Ghi chú đặt phòng khi TẠO có dòng đầu: «Kênh: {trang bán}; mã đơn: {mã}; mã trên trang bán: {mã OTA}; tổng tiền kênh: {tiền} {tiền tệ}», tiếp theo là ghi chú của khách. Cọc, thuế phí, giảm giá, dịch vụ thêm KHÔNG ghi vào bill, chỉ hiện ở hộp chi tiết, khối «Tiền từ kênh (chỉ để tham khảo)»; ô không có giá trị thì ẩn. | BR-M16-155, A-255 |
| R-16-07-12 | Áp trùng: cùng mã kênh và cùng phiên bản thì trả kết quả cũ (`CommandRequest`, `RequestId` suy từ mã đơn + phiên bản + việc). Chốt cuối là chỉ mục duy nhất (khách sạn, `OnlineCode`). | R-06-02-35, INV-30 |
| R-16-07-13 | Lỗi tạm (khoá bận, hết giờ CSDL): giữ Chờ áp, thử lại sau 1, 2, 5, 10, 30 phút; quá 5 lần thì «Lỗi» lý do `LOI_HE_THONG`. Khoá bận không tính vào số lần. Hai phiên bản của một đơn áp chồng nhau thì bản hiện hành được áp lại sau cùng. | BR-M16-101 |
| R-16-07-14 | **Thử lại** cho đơn Cần xử lý, Lỗi: đặt số lần về 0, áp ngay trong lệnh và trả kết quả. Hotel Link của khách sạn đang tắt thì từ chối, câu «Hotel Link đang tắt, bật lại rồi thử»; Áp dù hết phòng cũng vậy. Chỉ phiên bản mới nhất của đơn được thử lại. | BR-M16-103 |
| R-16-07-15 | **Áp dù hết phòng:** chỉ đơn vướng `HET_PHONG` và chưa có đặt phòng nào (Mới, hoặc Sửa của đơn chưa từng vào được); gặp lỗi tạm thì đơn về lại Cần xử lý để bấm lại, không tự thử; lý do bắt buộc (1–200 ký tự); quyền riêng. Đường tạo đơn hiện chặn cứng khi hết phòng (R-06-02-8, dev 2026-12-04) và KHÔNG có cờ vượt, nên thêm MỘT tham số nội bộ bỏ qua riêng bước kiểm số trống, chỉ `IChannelReservationGateway` truyền được; API và màn Đặt phòng không có tham số này, vẫn chặn như cũ. Nhật ký đặt phòng ghi «Áp dù hết phòng» kèm lý do. | BR-M16-105 |
| R-16-07-16 | **Đã xử lý tay:** lý do bắt buộc. Đơn mới / sửa phải chọn đặt phòng tương ứng (nhập mã đặt phòng); đặt phòng đó chưa có mã kênh thì ghi luôn mã kênh vào để lần sửa / huỷ sau tự tìm được, đã mang mã kênh KHÁC thì từ chối. Đơn huỷ thì không cần chọn. | BR-M16-106, A-255 |
| R-16-07-17 | **Bỏ qua:** lý do bắt buộc; không tạo hay sửa đặt phòng; đơn trên trang bán không bị huỷ. Kênh gửi bản sửa của đơn đã bỏ qua thì vào Cần xử lý, lý do `DA_BO_QUA`, kể cả khi bản sửa về lúc Chạy thử rồi mới chuyển Chạy thật. | BR-M16-107 |
| R-16-07-18 | Ba việc trên và Thử lại chỉ làm được khi đơn đang Cần xử lý hoặc Lỗi; hai người bấm cùng lúc thì người sau nhận «Đơn đã được xử lý, tải lại». | BR-M16-102 |
| R-16-07-19 | Đơn chưa áp xong (Chờ áp, Cần xử lý, Lỗi; loại Mới hoặc Sửa) VẪN giữ chỗ khi tính số phòng đẩy lên kênh (F-16-04), để phòng đã bán trên một trang không bị mở lại cho trang khác. Phần giữ = số phòng đơn đòi trừ số phòng mà đặt phòng cùng mã đang giữ (Booked / In-house), tính theo loại phòng và từng đêm, không âm: đơn gia hạn đang vướng thì các đêm thêm vẫn được giữ. Đơn vào hoặc ra khỏi tình trạng giữ chỗ thì xếp hàng đợi đẩy cho các đêm của đơn. | [AI đề xuất] A-255 |
| R-16-07-20 | Danh sách: Cần xử lý và Lỗi lên trước, trong nhóm theo `ReceivedAt` giảm dần; lọc, sắp, phân trang ở máy chủ. Không hiện dòng `Superseded` trừ khi chọn «Đã có bản mới hơn» ở ô lọc cột Trạng thái (ô lọc này có đủ mọi trạng thái, kể cả «Chờ áp»; chip thì không). | BR-M16-094, UI bản mẫu |
| R-16-07-21 | Đặt phòng từ kênh không gửi thông báo tự động cho khách khi cấu hình `SendChannelOrderNotices` tắt (đã có ở MOD-14): module thông báo nhận ra đơn từ kênh bằng `OnlineCode` (R-14-02-47). Hiện MOD-14 chưa có trình gửi cho EV-01, EV-09, EV-20 nên chưa có gì phải chặn. | BR-M14-105 |

## Ngoại lệ & mã lỗi
| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn đủ mặc định, hoặc mặc định đã ngừng dùng | THIEU_CAU_HINH | «Chưa chọn nguồn đặt, đối tác, thanh toán cho đơn từ kênh» |
| Loại phòng chưa ghép | CHUA_ANH_XA_LOAI_PHONG | «Loại phòng {tên trên kênh} chưa ghép» |
| Hết phòng | HET_PHONG | «Hết {loại phòng} đêm {ngày}, thiếu {n} phòng» |
| Quá số phòng / số đêm cho phép của một đơn | VUOT_GIOI_HAN | Câu của đường tạo đơn |
| Thiếu giá | THIEU_GIA | «Kênh không gửi giá đêm {ngày}» |
| Chưa có tỷ giá | CHUA_CO_TY_GIA | «Chưa có tỷ giá {tiền tệ}, nhập ở danh mục quốc tịch của hệ thống» |
| Đã nhận phòng | DON_DA_CHECKIN | «Khách đã nhận phòng, tự sửa ở đặt phòng {mã}» |
| Đặt phòng đã huỷ trong PMS | DON_DA_HUY | «Đặt phòng {mã} đã huỷ, kênh gửi bản sửa» |
| Kênh gửi lại đơn đã huỷ | DON_DA_HUY | «Đơn đã huỷ, kênh gửi lại. Kiểm tra với kênh, chưa có đặt phòng thì tự tạo» |
| Đặt phòng không còn mang mã đơn | KHONG_THAY_DAT_PHONG | «Đặt phòng {mã} không còn mang mã đơn này, tự kiểm tra rồi bấm Đã xử lý tay» |
| Còn tiền trên bill khi huỷ | SO_DU_BILL / MOT_PHAN | «Phòng còn giao dịch trên bill, xử lý ở Folio rồi huỷ» |
| Nhiều đặt phòng cùng mã kênh | TRUNG_MA_DON_KENH | «Có hơn một đặt phòng mang mã này» |
| Ngày nhận phòng đã qua (đơn mới, hoặc bản sửa lùi ngày nhận) | NGAY_NHAN_DA_QUA | «Ngày nhận phòng đã qua, tự tạo hoặc sửa đặt phòng rồi bấm Đã xử lý tay» |
| Kênh gửi bản sửa của đơn đã bỏ qua | DA_BO_QUA | «Đơn này đã được bỏ qua trước đó, kênh vừa gửi bản sửa» |
| Dữ liệu kênh sai | DU_LIEU_KHONG_HOP_LE | Nêu trường sai |

Mã lý do lưu ở `ReasonCode`; màn chỉ hiện câu chữ, không hiện mã.

## Phạm vi dữ liệu & quyền
- `ChannelOrder/Index` (danh sách), `Detail` (chi tiết, có thông tin khách), `Pull` (Kéo ngay), `Handle` (Thử lại, Đã xử lý tay, Bỏ qua), `Overbook` (Áp dù hết phòng).
- Lệnh áp do hệ thống chạy, không đòi quyền tạo / sửa / huỷ đặt phòng của người dùng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ChannelOrder` | SELECT / UPDATE | `Status`, `ReasonCode`, `ReasonMessage`, `Attempts`, `NextAttemptAt`, `ReservationId`, `AppliedAt`, `UpdatedDate`, `UpdatedUser` |
| `ChannelOrderEvent` | SELECT / INSERT | mỗi việc một dòng |
| `Reservation`, `ReservationRoom`, `ReservationRoomPrice` | SELECT / INSERT / UPDATE | qua cổng của module Đặt phòng |
| `CommandRequest` | SELECT / INSERT | chống áp trùng |
| `ChannelConnection`, `ChannelRoomMap`, `RoomType`, `BookingStatus`, `Partner`, `Payment`, `TimeSystem` | SELECT | mặc định, ghép phòng, ngày hệ thống |

## Giao diện
[dev duyệt 2026-12-30] Bản mẫu `/sample/channel-order`; chi tiết ở `modules/ChannelConfig/ui-design.md` mục 2.2.

**M1 — Đơn từ Hotel Link** (`list`): chip trạng thái, dòng «Nhận gần nhất», ô lọc ở đầu cột, bảng 12 cột, đơn vướng lên đầu.
**M2 — Chi tiết đơn** (`dialog-2xl`): Đơn → Khách → Phòng và giá từng đêm → Lịch sử xử lý; cùng bộ nút với dòng.
**M3 — Hộp nhập lý do** (Áp dù hết phòng · Đã xử lý tay · Bỏ qua): `dialog-md`; «Đã xử lý tay» của đơn mới / sửa thêm ô «Mã đặt phòng» (bản mẫu chưa vẽ, đã báo trước ở `ui-design.md` 2.2).

Bấm mã đặt phòng mở hộp chi tiết đơn sẵn có của module Đặt phòng.

## Còn mở
- Đơn «No show» của kênh: chỉ ghi nhật ký, chưa tự đánh dấu.
- Mỗi trang bán một đối tác riêng: để sau (A-255).
