---
id: F-16-02
name: Ghép loại phòng và mặc định cho đơn kênh
module: Channel
module_no: 16
actor: QUAN_TRI — Quản trị viên (Quản lý khách sạn chỉ xem)
trang_thai: chot
ma: da-sinh
sources: [doc/modules/MOD-16_ket-noi-kenh-ban/04_F02_anh-xa-loai-phong-goi-gia-va-nguon-dat.md, A-202, A-210, A-255, A-67]
tables:
  - sql-table/ChannelRoomMap.sql | doc-ghi
  - sql-table/ChannelConnection.sql | doc-ghi
  - sql-table/ChannelConnectionState.sql | doc-ghi
  - sql-table/ChannelChange.sql | ghi
  - sql-table/ChannelSyncLog.sql | ghi
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/BookingStatus.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/Payment.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
enums: [EChannelSyncOp, EChannelSyncResult, EChannelChangeStatus]
open: []
---

# F-16-02 — Ghép loại phòng và mặc định cho đơn kênh

## Mục tiêu
Nối từng loại phòng của khách sạn với loại phòng trên Hotel Link, đặt số phòng giữ lại không bán trên kênh, và chọn nguồn đặt, đối tác, hình thức thanh toán gắn cho mọi đơn kênh. Nằm ở hai thẻ của màn Cấu hình (F-16-01), không có màn riêng.

## Tiền điều kiện
- Đã lưu mã khách sạn và khoá (F-16-01) thì mới lấy được danh sách loại phòng từ Hotel Link.

## Luồng chính
1. Bấm «Lấy loại phòng từ Hotel Link»: gọi `pms/getRatePlans`, lưu danh sách (mã, tên) vào tình trạng kết nối, trả về cho ô chọn.
2. Mỗi dòng của bảng là một loại phòng đang Sử dụng có phòng cho thuê: chọn loại trên Hotel Link hoặc «Không đồng bộ», nhập số giữ lại.
3. Lưu ghép phòng: lưu cả bảng trong một giao dịch; loại phòng mới ghép, đổi ghép hoặc đổi số giữ lại thì xếp đẩy toàn khoảng.
4. Lưu mặc định: nguồn đặt, đối tác, hình thức thanh toán.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-16-02-1 | Ghép một-một: một loại phòng tối đa một mã Hotel Link và một mã Hotel Link tối đa một loại phòng trong khách sạn. Trùng thì từ chối, câu «Loại này đã ghép ở dòng khác» ở cả hai dòng. | BR-M16-039 |
| R-16-02-2 | Mã Hotel Link gửi lên phải có trong danh sách đã lấy gần nhất, trừ dòng giữ nguyên mã cũ. Dòng có mã không còn trong danh sách mới vẫn hiện tên đã lưu. | BR-M16-037, 043 |
| R-16-02-3 | Chỉ loại phòng đang Sử dụng và có ít nhất một phòng cho thuê mới có trong bảng; loại đã ghép mà nay ngừng dùng vẫn hiện để bỏ ghép. «Quỹ phòng» = số phòng cho thuê đang Sử dụng của loại đó, tính như quỹ phòng của `IReservationAvailability`. | BR-M16-044 |
| R-16-02-4 | Số giữ lại là số nguyên từ 0 đến quỹ phòng. Chỉ có nghĩa với loại đã ghép; loại «Không đồng bộ» thì bỏ qua số này. | A-210 |
| R-16-02-5 | Chọn «Không đồng bộ» cho loại đang ghép là XOÁ dòng ghép. Số trên kênh giữ như lần đẩy cuối, nên khi Chạy thật phải xác nhận với câu «Loại phòng Hotel Link đang ghép với {tên} sẽ không được đẩy số nữa, số trên kênh giữ như lần đẩy cuối. Nhớ đóng bán trên Hotel Link.» Đổi sang mã khác mà mã cũ không còn loại nào ghép cũng hỏi như vậy; hai loại đổi mã cho nhau thì không | BR-M16-042 |
| R-16-02-6 | Lưu ghép ở chế độ Chạy thật: loại phòng mới ghép, đổi mã hoặc đổi số giữ lại thì xếp một dòng `ChannelChange` toàn khoảng (`PushDays`), nguồn `MAP`, cùng giao dịch. | BR-M16-041 |
| R-16-02-7 | Lưu ghép xong, đơn kênh đang «Cần xử lý» vì `CHUA_ANH_XA_LOAI_PHONG` mà nay đã ghép đủ thì tự về chờ áp; lưu mặc định xong thì đơn vướng `THIEU_CAU_HINH` cũng vậy. Module #50 cài phần này qua giao diện `IChannelOrderRequeue` (module #49 khai giao diện và bản rỗng). | BR-M16-046, A-255 |
| R-16-02-8 | Ba ô mặc định chỉ nhận bản ghi đang Sử dụng của khách sạn (nguồn đặt, thanh toán, đối tác). Bắt buộc đủ cả ba khi Lưu mặc định. | BR-M16-030 |
| R-16-02-9 | Nguồn đặt, đối tác, hình thức thanh toán, loại phòng đang được kênh bán dùng thì không xoá được; ngừng dùng thì cảnh báo theo cách sẵn có của từng danh mục. Thêm bốn cột tham chiếu này vào danh sách tham chiếu logic của từng danh mục. | DC-12, QP-5 |
| R-16-02-10 | Lấy loại phòng: tối đa một lần mỗi 5 giây; ghi một dòng nhật ký «Lấy loại phòng» với số loại phòng nhận được; Hotel Link lỗi thì giữ danh sách cũ. | BR-M16-038 |
| R-16-02-11 | Nhật ký lõi mỗi loại phòng đổi một dòng «{tên loại phòng}: {ghép cũ} → {ghép mới}, giữ lại {cũ} → {mới}». | A-67 |

## Ngoại lệ & mã lỗi
| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Hai loại phòng cùng một mã Hotel Link | DUPLICATE_CHANNEL_ROOM | Lỗi ở cả hai dòng, không ghi |
| Mã không có trong danh sách đã lấy | UNKNOWN_CHANNEL_ROOM | «Lấy lại loại phòng từ Hotel Link rồi chọn lại» |
| Số giữ lại ngoài khoảng | OUT_OF_RANGE | Lỗi dưới ô |
| Bản ghi mặc định đã ngừng dùng hoặc của khách sạn khác | NOT_FOUND | Lỗi dưới ô |
| Chưa lưu mã / khoá mà bấm Lấy loại phòng | NOT_READY | «Lưu mã khách sạn và khoá trước» |

## Phạm vi dữ liệu & quyền
- Như F-16-01: `ChannelConfig/Index` xem, `ChannelConfig/Edit` ghi và lấy loại phòng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ChannelRoomMap` | SELECT / INSERT / UPDATE / DELETE | mọi cột |
| `ChannelConnection` | SELECT / UPDATE | `BookingStatusId`, `PartnerId`, `PaymentId` |
| `ChannelConnectionState` | SELECT / UPDATE | `RoomCatalogJson`, `RoomCatalogAt` |
| `ChannelChange` | INSERT | toàn khoảng của loại phòng đổi, nguồn `MAP` |
| `ChannelSyncLog` | INSERT | lượt Lấy loại phòng |
| `RoomType`, `Room` | SELECT | loại phòng đang dùng, quỹ phòng |
| `BookingStatus`, `Partner`, `Payment` | SELECT | danh sách chọn và kiểm khi lưu |
| `TimeSystem` | SELECT | ngày hệ thống |

## Giao diện
[dev duyệt 2026-12-30] Hai thẻ «Ghép loại phòng» và «Mặc định cho đơn từ kênh» của bản mẫu `/sample/channel-config`; khối bảng `ChannelRoomMapTableComponent` chuyển từ thư mục mẫu sang `features/main/channel-config/parts/`.

## Còn mở
- Ghép nguồn riêng cho từng trang bán: không làm ở bản đầu (A-255); tên trang bán ghi trong đơn.
