---
id: F-16-06
name: Nhận đơn từ Hotel Link
module: Channel
module_no: 16
actor: Hệ thống (job, webhook); Lễ tân, Quản lý khách sạn (Kéo ngay, xem)
trang_thai: chot
ma: da-sinh
sources: [doc/modules/MOD-16_ket-noi-kenh-ban/04_F06_nhan-don-tu-kenh.md, doc/modules/MOD-16_ket-noi-kenh-ban/06_tich-hop.md, A-207, A-212, A-255]
tables:
  - sql-table/ChannelOrder.sql | doc-ghi
  - sql-table/ChannelOrderEvent.sql | doc-ghi
  - sql-table/ChannelConnection.sql | chi-doc
  - sql-table/ChannelConnectionState.sql | doc-ghi
  - sql-table/ChannelRoomMap.sql | chi-doc
  - sql-table/ChannelSyncLog.sql | ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
enums: [EChannelOrderStatus, EChannelNotificationType, EChannelReceivedVia, EChannelAckState, EChannelMode, EChannelSyncOp, EChannelSyncResult]
open: []
---

# F-16-06 — Nhận đơn từ Hotel Link

## Mục tiêu
Mỗi phút kéo đơn mới, sửa, huỷ từ Hotel Link về hộp thư, không sót và không trùng; webhook chỉ làm việc kéo xảy ra sớm hơn. Ghi chắc chắn vào CSDL rồi mới báo «đã nhận» cho Hotel Link.

## Tiền điều kiện
- Khách sạn đang Sử dụng, bật «Sử dụng Hotel Link», đã lưu mã và khoá, `LastAuthOk` khác false.
- Tài khoản chạy job đã cấu hình (`Pms:NotificationScheduler:RunAsUserId / RunAsRoleCode`, dùng chung với các job sẵn có).

## Luồng chính
1. Nhịp mỗi phút (`pms.channel.pull`): khách sạn tới hạn chu kỳ kéo, hoặc có `PullRequestedAt`, thì chạy một lượt kéo. Người dùng bấm «Kéo ngay» chạy cùng lượt kéo đó.
2. Gọi `pms/getBookings` theo ngày sửa gần nhất, từ mốc xa hơn giữa «hôm nay lùi `PullLookbackDays` ngày» và lần kéo Chạy thật thành công gần nhất (trần 60 ngày), tới ngày mai: máy chủ tắt nhiều ngày thì đơn cũ vẫn về đủ. Lượt đầu sau khi chuyển Chạy thật gọi thêm theo ngày trả phòng, từ ngày hệ thống tới hết `PushDays`.
3. Mỗi đơn: chuẩn hoá, tính `VersionHash`; đã có đúng phiên bản đó thì bỏ qua, chưa có thì thêm dòng hộp thư và một dòng lịch sử `RECEIVED`.
4. Áp các đơn đang chờ (F-16-07).
5. Báo «đã nhận» (`pms/readNotification`) cho các đơn được phép báo.
6. Ghi tình trạng: lượt đạt thì ghi giờ kéo và số đơn mới; lượt lỗi thì giữ nguyên giờ nhận được gần nhất, chỉ ghi trạng thái lỗi và câu lỗi; có đơn mới hoặc có lỗi thì ghi nhật ký Hotel Link.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-16-06-1 | Mỗi khách sạn mỗi lúc chỉ một lượt kéo: giữ `PullLeaseUntil` (5 phút, tự nhả). Bấm «Kéo ngay» khi đang có lượt chạy thì trả «Đang kéo đơn, chờ ít giây rồi xem lại», không báo lỗi. | BR-M16-086 |
| R-16-06-2 | Webhook `POST api/main/ChannelWebhook/{key}`: không cần đăng nhập, giới hạn tần suất theo chính sách webhook của lõi, thân tối đa 1 MB và KHÔNG đọc. Mã đúng và khách sạn đang bật thì đặt `PullRequestedAt`. Mã đúng, mã sai, khách sạn tắt đều trả CÙNG một 200 rỗng, để người ngoài không dò được mã. | A-207, A-255 |
| R-16-06-3 | Mã trong địa chỉ webhook không được ghi vào nhật ký dạng rõ, kể cả khi bị chặn vì quá tần suất: mã được tách khỏi đường dẫn trước mọi bước xử lý của máy chủ. | A-209 |
| R-16-06-4 | Khoá chống trùng (khách sạn, mã đơn, `VersionHash`). `VersionHash` tính trên nội dung đã chuẩn hoá (thứ tự trường cố định, dòng phòng xếp theo mã phòng rồi ngày), nên Hotel Link đổi thứ tự trường không sinh phiên bản giả. Nội dung chỉ coi là TRÙNG khi giống bản hiện hành của đơn (dòng mới nhất không phải `Superseded`): khách sửa A → B → A thì lần về A là một phiên bản mới (`VersionHash` trộn thêm `Id` của dòng trước) và được áp lại. Trong một lượt, chỉ bản cuối của mỗi đơn được coi là hiện hành; cùng mã và cùng nội dung lặp lại trong lượt thì chỉ giữ một. | BR-M16-085, 087, review 2026-12-30 |
| R-16-06-5 | Loại thông báo khác New / Modified / Cancelled: đơn CHƯA có trong hộp thư thì ghi vào «Cần xử lý» (`DU_LIEU_KHONG_HOP_LE`, câu nêu loại lạ) và giữ chỗ như đơn vướng khác; đơn đã có thì chỉ ghi một dòng nhật ký nêu số đơn và tối đa 5 mã. | BR-M16-152 |
| R-16-06-6 | Đơn thiếu mã, thiếu ngày hoặc ngày trả không sau ngày nhận: vẫn ghi hộp thư khi có mã đơn, trạng thái «Cần xử lý» lý do `DU_LIEU_KHONG_HOP_LE`; không có mã đơn thì chỉ ghi nhật ký. Một đơn hỏng không làm hỏng cả lượt; lượt đầu Chạy thật còn đơn ghi hỏng thì lượt sau kéo đủ khoảng lại. Đơn có mã mà không đọc được nội dung thì ghi một bản tối giản vào «Cần xử lý», câu «Đơn kênh gửi sang không đọc được, xem trên Hotel Link rồi xử lý tay»: một đơn hỏng không được chặn việc nhận đơn và mở bán của cả khách sạn. Chỉ khi hộp thư không ghi nổi (lỗi CSDL) thì tình trạng kéo mới là lỗi, câu «Có {n} đơn chưa đọc được, xem Nhật ký Hotel Link», lượt đẩy không tăng số phòng và lượt sau kéo lại. | BR-M16-088 |
| R-16-06-7 | Chế độ Chạy thử: đơn vào hộp thư với «Chạy thử», không áp, không báo đã nhận (`AckState` 2). Khi chuyển Chạy thật, đơn «Chạy thử» gặp lại trong lượt kéo (cùng phiên bản) thì về Chờ áp với `AckState` 0. Bản nhận lúc Chạy thử không thay đơn Chạy thật còn đang vướng. | BR-M16-034, 035, A-255 |
| R-16-06-8 | Chỉ báo «đã nhận» SAU KHI hộp thư đã ghi xong. Đơn «Cần xử lý» vì `CHUA_ANH_XA_LOAI_PHONG` hoặc `DU_LIEU_KHONG_HOP_LE` thì CHƯA báo tới khi được áp, xử lý tay hoặc bỏ qua. Đơn vướng vì lý do khác thì báo ngay. Mọi đơn còn Chờ áp đều chưa báo. Mã đơn có bản ghi hỏng trong lượt này thì lượt này không báo mã đó. | BR-M16-090 |
| R-16-06-9 | Báo hỏng thì giữ «Chờ báo lại» và thử lại ở lượt kéo sau, không giới hạn số lần; hỏng thì không ảnh hưởng đặt phòng đã tạo. Mỗi lần gọi một mã đơn. | BR-M16-090, HOTELLINK_ma-nguon |
| R-16-06-10 | Cùng một đơn có nhiều phiên bản chưa áp: chỉ phiên bản nhận sau cùng được áp, các phiên bản cũ thành «Đã có bản mới hơn» (`Superseded`). Phiên bản cũ về muộn (đã có bản mới hơn đã áp) cũng thành `Superseded`. Hai phiên bản trong cùng một lượt xếp theo thứ tự Hotel Link trả; Cancelled luôn đứng cuối. Đơn đang ở bản Huỷ mà lượt kéo sau có loại New (trang bán mở lại): ghi một phiên bản mới vào Cần xử lý, lý do `DON_DA_HUY`, không tự tạo đặt phòng. | BR-M16-089 |
| R-16-06-11 | Hộp thư lưu ĐÚNG các trường đã chuẩn hoá: mã, mã trang bán, tên trang bán, khách (tên, điện thoại, email, quốc gia), ngày, dòng phòng (mã, tên, số phòng, người lớn, trẻ em, giá từng đêm), tổng tiền, tiền tệ, cọc, thuế phí, giảm giá, trả tại khách sạn, dịch vụ thêm, ghi chú. Trường khác của Hotel Link bỏ. Không lưu số thẻ. | BR-M16-085 |
| R-16-06-12 | Sau 30 ngày kể từ ngày trả phòng, làm trống tên, điện thoại, email, ghi chú của khách trong hộp thư và đặt `PersonalDataClearedAt`; chạy một lần mỗi ngày trong job kéo. | BR-M16-021 |
| R-16-06-13 | Lượt kéo lỗi: không đổi hộp thư, ghi tình trạng lỗi và nhật ký; lượt sau tự kéo lại. Lỗi `XAC_THUC` đặt `LastAuthOk` = false và dừng tới khi kiểm tra lại (R-16-01-11). | BR-M16-029 |
| R-16-06-14 | Không ghi tên, điện thoại, email của khách vào nhật ký máy chủ, `ChannelSyncLog` và `ChannelOrderEvent`. Dữ liệu gửi nhận trong `ChannelSyncLog` che các trường của khách. | BR-M16-021 |

## Ngoại lệ & mã lỗi
| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Đang có lượt kéo khác | BUSY | Câu R-16-06-1 |
| Hotel Link đang tắt / chưa cấu hình | NOT_READY | «Hotel Link đang tắt» hoặc «Chưa cấu hình kết nối» |
| Hotel Link lỗi tạm | TAM_THOI | «Hotel Link chưa trả lời, hệ thống sẽ tự thử lại» |

## Phạm vi dữ liệu & quyền
- Hộp thư lọc theo khách sạn đang mở. Quyền `ChannelOrder/Pull` cho «Kéo ngay». Webhook không cần quyền, không trả dữ liệu nào.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ChannelOrder` | SELECT / INSERT / UPDATE | thêm phiên bản mới; cập nhật `Status`, `AckState`, `AckedAt`, cột dữ liệu cá nhân khi dọn |
| `ChannelOrderEvent` | INSERT | mỗi việc một dòng: nhận, đã có bản mới hơn, đã báo nhận |
| `ChannelConnection` | SELECT | mã, khoá, chế độ, lịch, `WebhookKey` |
| `ChannelConnectionState` | SELECT / UPDATE | `LastPull*`, `LastOrderAt`, `PullRequestedAt`, `PullLeaseUntil`, `FirstLivePullDone`, `LastAuthOk` |
| `ChannelRoomMap` | SELECT | kiểm mã phòng đã ghép |
| `ChannelSyncLog` | INSERT | việc Nhận đơn, Báo đã nhận |
| `Hotel`, `TimeSystem` | SELECT | khách sạn đang bật; ngày hệ thống |

## Giao diện
[dev duyệt 2026-12-30] Không có màn riêng: nút «Kéo ngay» và dòng «Nhận gần nhất» ở đầu danh sách đơn (F-16-07), bản mẫu `/sample/channel-order`.

## Còn mở
- Hotel Link có trả lại đơn đã báo «đã nhận» hay không: chưa rõ, không ảnh hưởng vì có khoá chống trùng.
- Hoãn chặn Đóng ngày khi còn đơn kênh cần xử lý (CF-41): chưa làm ở bản đầu.
