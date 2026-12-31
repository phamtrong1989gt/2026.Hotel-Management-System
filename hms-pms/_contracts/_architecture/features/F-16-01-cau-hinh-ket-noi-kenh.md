---
id: F-16-01
name: Cấu hình kết nối Hotel Link
module: Channel
module_no: 16
actor: QUAN_TRI — Quản trị viên (Quản lý khách sạn chỉ xem)
trang_thai: chot
ma: da-sinh
sources: [doc/modules/MOD-16_ket-noi-kenh-ban/04_F01_cau-hinh-ket-noi-kenh.md, doc/modules/MOD-16_ket-noi-kenh-ban/06_tich-hop.md, A-201, A-202, A-207, A-209, A-251, A-255, A-59, A-60, A-67, A-83]
tables:
  - sql-table/ChannelConnection.sql | doc-ghi
  - sql-table/ChannelConnectionState.sql | doc-ghi
  - sql-table/ChannelChange.sql | ghi
  - sql-table/ChannelSyncLog.sql | ghi
  - sql-table/ChannelRoomMap.sql | chi-doc
  - sql-table/Hotel.sql | doc-ghi
  - sql-table/TimeSystem.sql | chi-doc
enums: [EChannelMode, EChannelSyncOp, EChannelSyncResult, EChannelChangeStatus]
open: []
---

# F-16-01 — Cấu hình kết nối Hotel Link

## Mục tiêu
Một trang cho mỗi khách sạn: bật / tắt Hotel Link, nhập mã khách sạn và khoá, kiểm tra kết nối, chọn Chạy thử hoặc Chạy thật, đặt lịch đẩy phòng trống và nhận đơn, lấy địa chỉ webhook. Bộ gọi Hotel Link (đăng nhập, gọi lệnh, phân loại lỗi) cũng thuộc chức năng này vì hai module sau dùng chung.

## Tiền điều kiện
- Người dùng đăng nhập qua SSO, đang mở một khách sạn (A-83).
- Máy chủ có tài khoản API Hotel Link ở `.env` (`Pms__HotelLink__UserName`, `Pms__HotelLink__Password`); thiếu thì màn vẫn mở được nhưng không bật được công tắc.

## Luồng chính
1. Mở màn: đọc cấu hình đã lưu, tình trạng chạy, danh sách ghép phòng (F-16-02). Khách sạn chưa có dòng cấu hình thì trả giá trị mặc định, chưa ghi gì.
2. Bật «Sử dụng Hotel Link»: đổi `Hotel.ChannelSyncEnabled` bằng đúng lệnh sẵn có của module Khách sạn (kèm nhật ký); tạo dòng cấu hình và tình trạng nếu chưa có. Tắt phải xác nhận.
3. Lưu kết nối: mã khách sạn, chế độ, khoá (để trống = giữ khoá cũ). Đổi chế độ thì hỏi xác nhận.
4. Kiểm tra kết nối: gọi lệnh chỉ đọc lấy danh sách loại phòng bằng cấu hình ĐÃ LƯU; ghi kết quả vào tình trạng và nhật ký.
5. Lưu lịch chạy: tự đẩy (chu kỳ, số ngày), kéo đơn (chu kỳ, số ngày lấy lùi). Áp dụng ở nhịp chạy kế tiếp.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-16-01-1 | Mỗi khách sạn tối đa MỘT `ChannelConnection` và MỘT `ChannelConnectionState`, tạo cùng giao dịch ở lần ghi đầu tiên. Khách sạn suy từ vai trò, client không gửi (A-83). | BR-M16-025, A-255 |
| R-16-01-2 | Công tắc «Sử dụng Hotel Link» CHÍNH LÀ `Hotel.ChannelSyncEnabled`, không có cột thứ hai. Ghi qua cổng của module Khách sạn (R-02-01-40), lý do nhật ký «Bật / Tắt ở màn Cấu hình Hotel Link». | A-251, A-255 |
| R-16-01-3 | `ChannelConnectionOptions.Available` đọc là true khi máy chủ có đủ địa chỉ, tên đăng nhập, mật khẩu Hotel Link. Thiếu thì từ chối chiều BẬT với câu «Máy chủ chưa có tài khoản Hotel Link nên chưa bật được. Liên hệ người quản trị máy chủ.»; chiều TẮT vẫn được. | A-251, A-255 |
| R-16-01-4 | Khoá xác thực lưu mã hoá bằng cột mã hoá của lõi; API chỉ trả `hasAuthKey`. Không ghi khoá, mã thông báo, mật khẩu vào nhật ký hay dữ liệu gửi nhận. Nhật ký chỉ ghi «Khoá xác thực: đã đổi». | BR-M16-021, A-255 |
| R-16-01-5 | Lưu kết nối: mã khách sạn 1–100 ký tự, bắt buộc; khoá 1–200 ký tự, bắt buộc khi chưa có khoá đã lưu. Đổi mã hoặc khoá thì `LastAuthOk` về trống («Chưa kiểm tra»). | BR-M16-026, A-255 |
| R-16-01-6 | Đổi MÃ KHÁCH SẠN khi đang có ghép loại phòng: từ chối, câu «Bỏ ghép hết loại phòng trước khi đổi mã khách sạn trên Hotel Link» (mã phòng của khách sạn cũ không dùng cho khách sạn mới). | BR-M16-026 |
| R-16-01-7 | Chuyển sang Chạy thật đòi: đã lưu mã và khoá, `LastAuthOk` = true, có ít nhất một loại phòng đã ghép, đã chọn đủ nguồn đặt, đối tác, hình thức thanh toán mặc định. Thiếu thì từ chối và nêu MỘT câu liệt kê các điều còn thiếu. | BR-M16-033 |
| R-16-01-8 | Chuyển sang Chạy thật, trong một giao dịch: đặt chế độ; `FirstLivePullDone` về false; xếp `ChannelChange` toàn khoảng (từ đêm của ngày hệ thống, đủ `PushDays`) cho mọi loại phòng đã ghép, nguồn `FULL`. Bật lại công tắc khách sạn khi đang Chạy thật cũng đặt `FirstLivePullDone` về false để kéo bù đủ khoảng. | BR-M16-034, A-212 |
| R-16-01-9 | Chuyển về Chạy thử: ngừng đẩy, ngừng áp đơn mới. Số đã đẩy và đặt phòng đã tạo giữ nguyên; hộp xác nhận nói rõ. | BR-M16-035 |
| R-16-01-10 | Kiểm tra kết nối dùng cấu hình đã lưu, tối đa một lần mỗi 5 giây cho mỗi khách sạn. Hotel Link từ chối khoá thì `LastAuthOk` = false; lỗi mạng / quá tải thì chỉ báo câu lỗi, giữ kết quả cũ. «Lấy loại phòng» ghi `LastAuthOk` theo cùng cách. Mã khách sạn hoặc khoá đổi trong lúc đang gọi thì bỏ kết quả, câu «Cấu hình vừa đổi trong lúc kiểm tra, bấm lại». | BR-M16-027 |
| R-16-01-11 | `LastAuthOk` = false thì mọi lượt đẩy, kéo, lấy loại phòng tự động dừng tới khi kiểm tra lại đạt hoặc lưu khoá mới. | BR-M16-029 |
| R-16-01-12 | Lịch đẩy: chu kỳ 1–1440 phút (mặc định 5), số ngày 1–720 (mặc định 365). Lịch kéo: chu kỳ 1–1440 phút (mặc định 1), lấy lùi 1–30 ngày (mặc định 3). Tắt «Tự kéo đơn» chỉ dừng lịch kéo định kỳ, mỗi lượt đẩy vẫn kéo đơn trước. Đang Chạy thật mà giảm số ngày đẩy, hoặc đổi loại phòng sang mã khác của Hotel Link, thì hỏi xác nhận: số trên kênh của phần bỏ ra giữ như lần đẩy cuối, nhớ đóng bán trên Hotel Link. | CF-34, CF-35, A-255 |
| R-16-01-13 | Địa chỉ webhook = `<địa chỉ công khai của API>/api/main/ChannelWebhook/<WebhookKey>`, địa chỉ công khai lấy từ `Pms__HotelLink__PublicBaseUrl` (trống thì dùng địa chỉ của chính yêu cầu). `WebhookKey` sinh bằng bộ sinh ngẫu nhiên mật mã, 43 ký tự trở lên. Chỉ trả cho người có quyền Sửa; người chỉ xem nhận cờ «bị ẩn». | A-207, A-209, A-255 |
| R-16-01-14 | Mỗi thẻ một nút Lưu, một lệnh, chỉ ghi các cột của thẻ đó; nhật ký lõi một dòng mỗi trường đổi (A-67). Bốn thẻ dùng chung một mốc sửa cuối: màn gửi lại mốc đã đọc, lệch thì từ chối «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại». | A-67, A-142, UI bản mẫu |
| R-16-01-15 | **Bộ gọi Hotel Link** (`IHotelLinkClient`): mọi lệnh là POST JSON tới địa chỉ gốc ở `Pms__HotelLink__BaseUrl` (mặc định `https://api.hotellinksolutions.com/v2/external/`), quá 30 giây thì hết giờ. Chỉ nhận HTTPS; HTTP chỉ được khi chạy Development VÀ địa chỉ là máy nội bộ (bản giả lập). Không theo chuyển hướng. | 06_tich-hop.md, security-standard §SSRF |
| R-16-01-16 | Đăng nhập: `oAuth/token` với `Authorization: Basic`, thân `{}`; mã thông báo giữ trong bộ nhớ tiến trình, dùng chung mọi khách sạn, xin lại trước khi hết hạn 60 giây; chỉ một luồng xin cùng lúc. Lệnh khác nhận 401 thì xin lại MỘT lần rồi gọi lại một lần. | HOTELLINK_ma-nguon |
| R-16-01-17 | Thân mọi lệnh khác có `Credential { HotelId, HotelAuthenticationChannelKey }` và `Lang: "vi"`; tên trường giữ ĐÚNG chữ hoa của Hotel Link khi gửi, đọc về không phân biệt hoa thường. | HOTELLINK_ma-nguon |
| R-16-01-18 | Phân loại lỗi: `XAC_THUC` (401 sau khi đã xin lại, 403, hoặc Hotel Link báo sai khoá) · `TAM_THOI` (lỗi mạng, hết giờ, 429, 5xx) · `VINH_VIEN` (`result` = false có câu lỗi) · `KHONG_RO` (thân không đọc được, hoặc `result` = false không có câu). 429 chờ 15 giây, lỗi tạm khác chờ 3 giây, thử lại tối đa 2 lần trong một lượt. | BR-M16-011, 012 |
| R-16-01-19 | Hai lần gọi liên tiếp của MỘT khách sạn cách nhau ít nhất 3 giây (`Pms__HotelLink__CallGapSeconds`, mặc định 3), áp cho cả đọc lẫn ghi trừ xin mã thông báo. Lượt người dùng bấm được chờ, không bị từ chối. | HOTELLINK_ma-nguon |
| R-16-01-20 | Nhật ký một dòng mỗi LƯỢT việc (F-16-08), không mỗi lần gọi. Ghi nhật ký hỏng không được làm hỏng việc chính. | BR-M16-022, A-255 |

## Ngoại lệ & mã lỗi
| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Bật công tắc khi máy chủ chưa có tài khoản API | CHANNEL_UNAVAILABLE | Từ chối, công tắc trở về Tắt, câu R-16-01-3 |
| Thiếu mã khách sạn, hoặc thiếu khoá khi chưa lưu khoá nào | REQUIRED | Lỗi dưới ô |
| Giá trị lịch chạy ngoài khoảng | OUT_OF_RANGE | Lỗi dưới ô, nêu khoảng hợp lệ |
| Đổi mã khách sạn khi còn ghép phòng | HAS_ROOM_MAP | Câu R-16-01-6 |
| Chuyển Chạy thật khi thiếu điều kiện | NOT_READY | Câu liệt kê điều còn thiếu |
| Hotel Link từ chối khoá | XAC_THUC | Dải trạng thái «Hotel Link từ chối khoá» |
| Hotel Link không trả lời | TAM_THOI | «Hotel Link chưa trả lời, thử lại sau ít phút» |
| Khoá mã hoá đọc không được (đổi khoá chủ của máy chủ) | SECRET_UNREADABLE | «Khoá xác thực đã lưu không đọc được, nhập lại khoá» |

## Phạm vi dữ liệu & quyền
- Chỉ dữ liệu của khách sạn đang mở; mọi truy vấn lọc `HotelId`.
- Quyền: `ChannelConfig/Index` (xem), `ChannelConfig/Edit` (công tắc, bốn nút Lưu, kiểm tra kết nối, lấy loại phòng, xem địa chỉ webhook). Người bật / tắt công tắc ở màn này KHÔNG cần thêm quyền của màn Khách sạn.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ChannelConnection` | SELECT / INSERT / UPDATE | mọi cột trừ ba cột mặc định của đơn (F-16-02) |
| `ChannelConnectionState` | SELECT / INSERT / UPDATE | `LastAuthAt`, `LastAuthOk`, `FirstLivePullDone` |
| `ChannelChange` | INSERT | toàn khoảng khi chuyển Chạy thật, nguồn `FULL` |
| `ChannelSyncLog` | INSERT | lượt Kiểm tra kết nối |
| `ChannelRoomMap` | SELECT | đếm loại phòng đã ghép |
| `Hotel` | SELECT / UPDATE | `ChannelSyncEnabled` qua cổng của module Khách sạn |
| `TimeSystem` | SELECT | ngày hệ thống |

## Giao diện
[dev duyệt 2026-12-30] Bản mẫu đã chốt: `/sample/channel-config`; bố cục, câu chữ và các ca ở `modules/ChannelConfig/ui-design.md` mục 2.1.

**M1 — Cấu hình Hotel Link** (`settings-page`): dải trạng thái kèm công tắc; bật mới hiện bốn thẻ trên lưới 2×2: Kết nối · Ghép loại phòng · Mặc định cho đơn từ kênh · Đồng bộ tự động. Mỗi thẻ một nút Lưu. Ô «Chu kỳ (phút)» của nhóm Nhận đơn mặc định 1.

Màn thật khác bản mẫu ở đúng ba điểm: nhãn công tắc nhóm Nhận đơn là «Tự kéo đơn» (kéo mỗi phút là đường chính, A-255) thay «Kéo bù đơn sót»; máy chủ chưa có tài khoản API thì công tắc khoá kèm câu lý do; không có thanh dev ở chân trang.

## Còn mở
- Địa chỉ webhook cần đăng ký với Hotel Link; cách đăng ký và dạng tin họ gửi chờ tài liệu của họ. Không chặn: kéo mỗi phút vẫn đủ.
- Đổi mã webhook khi lộ: chưa có nút, làm khi cần.
