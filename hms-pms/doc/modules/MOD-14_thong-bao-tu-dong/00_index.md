---
id: MOD-14
type: module-spec
title: Thông báo tự động
version: 0.16
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: mixed
depends_on: [MOD-02, MOD-03, MOD-06, MOD-11]
used_by: []
actors: [Quản trị viên, Quản lý khách sạn, Lễ tân, Hệ thống]
functions: [M14-F01, M14-F02, M14-F03, M14-F04, M14-F05, M14-F06]
sources:
  - _session/sources/docs/M19_ThongBaoTuDong.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__1.md
  - _session/sources/docs/DB_CoSoDuLieu.md__3.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/M12_PhapLyTuanThu.md.md
  - _session/sources/docs/M16_OnboardingHotelMoi.md.md
  - _session/sources/docs/03_KhachHangDoiTac/03_Customer.md.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
updated: 2026-11-20
---

# MOD-14 Thông báo tự động

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Gửi email và SMS tự động cho khách ở các thời điểm của vòng đời đặt phòng (đặt phòng thành công, đơn đã thay đổi, nhắc trước ngày Check-in, chào mừng khi Check-in, nhắc trước giờ Check-out, hoá đơn điện tử đã phát hành, huỷ hoặc không đến, sinh nhật) và đưa sáu cảnh báo vận hành (tồn kho âm, đóng ngày lỗi, đóng ngày có cảnh báo, ca đóng có chênh lệch, đơn kênh bán không đủ phòng, sắp hết hạn giữ phòng) tới quản lý trong ứng dụng. Thông báo chia ba nhóm: giao dịch (xác nhận đặt phòng, đơn đã thay đổi, huỷ, hoá đơn; không kiểm đồng ý), nhắc và tiếp thị (chào mừng, nhắc, sinh nhật; kiểm đồng ý, mặc định chưa đồng ý) và vận hành (kênh nội bộ); thao tác theo lô gộp thành một thông báo cho mỗi đơn; thông báo `Failed` tự thử lại trong tuổi tối đa của chuỗi và gửi lại được bằng tay. Module không gắn nhà cung cấp cụ thể: thêm kênh hoặc nhà cung cấp là thêm một giá trị `Channel` và một bộ chuyển đổi (EP-03); mỗi lần xử lý, kể cả lần bị bỏ qua, ghi một dòng nhật ký không sửa hay xoá (INV-01), trừ ba ngoại lệ của INV-01 ở BR-M14-053. |
| Phạm vi dữ liệu | `mixed`. `NotificationTemplate` và `NotificationRule` có `HotelId` trống được (trống là bản dùng chung cho mọi khách sạn). `NotificationProviderConfig`, `NotificationHotelSetting`, `NotificationLog`, `NotificationBatchItem`, `NotificationScheduleState`, `NotificationAlertSeen` có `HotelId` bắt buộc. Mã bản ghi của khách sạn khác với khách sạn đang chọn coi như không tìm thấy (INV-05, D89). Chức năng riêng khách sạn chỉ xử lý một khách sạn đã chọn, chọn rồi không đổi (D13). Hồ sơ khách và đồng ý nhận thông báo của MOD-03 thuộc đúng một khách sạn (D75): thông báo chỉ gửi theo hồ sơ khách cùng `HotelId` với sự kiện và dòng nhật ký (INV-37, BR-M14-097); khách ở hai khách sạn là hai hồ sơ độc lập. |
| Tác nhân | Quản trị viên (mẫu, quy tắc, cấu hình nhà cung cấp); Quản lý khách sạn (tác vụ theo lịch, cảnh báo vận hành, nhật ký); Lễ tân (xem nhật ký để biết đã gửi cho khách chưa); Hệ thống (nhận sự kiện, quét theo lịch, gửi, ghi nhật ký). Tác nhân là đề xuất của người viết; quyền gán theo nút trong core, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | `depends_on`: MOD-02 (đọc VW-07: thông tin khách sạn, phòng, loại phòng, sản phẩm, giờ chuẩn nhận và trả phòng), MOD-03 (đọc VW-09 kèm `HotelId` của khách sạn đang xử lý: thông tin khách và đồng ý nhận thông báo kèm `ConsentSource`, cả ba nhóm cột (a), (b), (c) theo hợp đồng 0.4.41; nhóm (c) từ hợp đồng 0.4.42 trả cả số giấy tờ nguyên văn (D90) nhưng từ hợp đồng 0.4.44 VW-09 chỉ trả đúng các cột mà bên đọc nêu ở mỗi lời gọi nên MOD-14 không xin, không lấy và không lưu cột số giấy tờ, BR-M14-006), MOD-06 (đọc VW-03, VW-04 và VW-21: phòng-đơn, đơn và khách theo phòng-đơn), MOD-11 (đọc VW-01: ngày hệ thống). Sự kiện từ MOD-06 (EV-01, EV-03, EV-09, EV-20, EV-26), MOD-09 (EV-12), MOD-10 (EV-14), MOD-12 (EV-13), MOD-11 (EV-10, EV-23), MOD-16 (EV-32, giai đoạn 2), MOD-02 (EV-18), MOD-03 (EV-24, EV-30, phong bì mang `HotelId` của khách) đi bằng bên nhận sự kiện, không khai phụ thuộc (CR-06). |
| Được dùng bởi | Chưa có module đọc ở giai đoạn 1: VW-17 công bố nhật ký gửi cho báo cáo thêm sau qua EP-06. Module khác nhận EV-17 do bộ hẹn giờ của MOD-14 phát (EP-13). |
| Cách đọc số `KHONG_DONG_Y` | Dòng Skipped `KHONG_DONG_Y` chỉ có ở nhóm nhắc và tiếp thị (`EV-03`, `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`), nơi khách mới mặc định chưa đồng ý (GAP-12). Số dòng này nhiều không có nghĩa tính năng hỏng: đồng ý chỉ có khi khách được tick ô "Khách đồng ý nhận thông báo qua Email, SMS" ở form khách (MOD-03) hoặc hộp thoại Check-in (MOD-06, mặc định không tick), hoặc nhân viên bật ở hộp thoại đồng ý của MOD-03; nguồn đồng ý ghi ở `ConsentSource` (D89). Riêng EV-03 đơn lẻ, khách vừa được tick đồng ý ở hộp thoại Check-in được coi là đồng ý cho chính tin chào mừng đó nhờ cờ `ConsentGivenAtCheckIn` của sự kiện ở lần xử lý đầu của EV-03 (BR-M14-113; lần thử lại và Gửi lại đọc lại đồng ý), vì dòng đồng ý chỉ có sau khi CMD-09 chạy xong. Nhóm giao dịch không bao giờ ghi `KHONG_DONG_Y`: đơn chỉ có điện thoại ghi `KHONG_CO_DIA_CHI` ở quy tắc Email và chỉ nhận SMS khi khách sạn bật quy tắc SMS (BR-M14-032). Đơn chưa gắn khách không có hồ sơ đồng ý nên nhóm nhắc ghi `KHONG_DONG_Y` cho cả hai kênh. |
| Không làm | Không gửi thông báo đẩy trên ứng dụng di động, không chatbot, không Zalo OA (nguồn: không làm ở đợt đầu). Không quản lý đồng ý nhận thông báo của khách (thuộc MOD-03; ô tick đồng ý ở form khách và Check-in do MOD-03 và MOD-06 làm, D89). Không lập hay phát hành hoá đơn (thuộc MOD-09); MOD-14 chỉ gửi email thông báo khi nhận EV-12. Không có nút gửi thử (nút Kiểm tra kết nối của nhà cung cấp chỉ xác thực kết nối, không gửi thông báo nào, BR-M14-107). Không gửi email hay SMS cho quản lý, chỉ hiển thị cảnh báo vận hành trong ứng dụng (OQ-M14-009 đã đóng); dòng cảnh báo không có trạng thái đã xem, chỉ có huy hiệu "cảnh báo mới" theo từng người dùng (BR-M14-104, OQ-M14-034). Không có thông báo cho EV-15 (khiếu nại được ghi nhận): sự kiện giữ làm điểm gắn, thêm loại mới là thêm một dòng cuối danh mục loại thông báo (EP-04). Không đa ngôn ngữ [CẦN XÁC NHẬN: OQ-M14-012]. Không xuất file, không in. Không phân quyền (core làm). Không có trạng thái Pending ở nhật ký. Không rút lại thông báo huỷ đã gửi khi lễ tân hoàn tác Huỷ hoặc NoShow (XF-17 bước 1, XF-28): EV-28 không có bên nhận MOD-14 và khách nhận thêm thông báo mới nếu phòng-đơn bị huỷ lại. |
| Bản gần nhất | Bản 0.16 (R13b, hợp đồng 0.4.47, báo cáo kiểm lại V5 và V6, mã K5-01, K6-01, K6-02, K6-08): cảnh báo tồn kho âm `EV-13` theo (kho, sản phẩm, ngày hệ thống), có biến `{{WarehouseName}}` và `{{CurrentStock}}` là tồn của kho đó (BR-M14-072, BR-M14-049); `EV-01` mang `IsHold`: đơn tạm giữ vẫn phát EV-01 lúc tạo nhưng MOD-14 chỉ ghi dòng bỏ qua `DON_TAM_GIU` và không gửi thư, thư đặt phòng thành công gửi khi Xác nhận đặt phòng phát lại EV-01 với `IsHold` false (BR-M14-035, BR-M14-055); nhắc `HOLD_UNTIL` đọc VW-04 có lọc `IsHold`, `Status` Booked và `HoldUntil` (BR-M14-091); OQ-M14-052 đóng theo hợp đồng; chữ cũ ở OQ-M14-001 và truy vết đổi theo mặc định kênh 0.4.46; mã mới AC-M14-181, AC-M14-182, OQ-M14-053. Bản 0.15 (R13, hợp đồng 0.4.46, D93, báo cáo kiểm dòng dữ liệu L1 và L2, điểm 19, 13, 15 và 16): kênh Email mặc định bật và SMS mặc định tắt, nhà cung cấp SMS không bắt buộc, ngưỡng 9 đến 15 chữ số của số điện thoại chỉ kiểm khi quy tắc SMS hoạt động (BR-M14-004, BR-M14-019, BR-M14-100); dữ liệu khởi tạo có mười bảy mẫu và mười bảy quy tắc: thêm mẫu Email chào mừng `TPL_WELCOME_CHECKIN_EMAIL` và tắt quy tắc SMS chào mừng; biến mẫu mới `{{BookingTerms}}` in điều khoản chung và chính sách huỷ (CF-49) trên thư xác nhận đặt phòng `EV-01` kênh Email (BR-M14-116); nhắc `HOLD_UNTIL` chỉ cho đơn tạm giữ `IsHold` true (BR-M14-067, BR-M14-091); mã mới BR-M14-116, AC-M14-177, AC-M14-178, AC-M14-179, AC-M14-180, OQ-M14-050, OQ-M14-051, OQ-M14-052. Bản 0.14 (R11, hợp đồng 0.4.45, báo cáo kiểm lại K4-05 và K4-10): số phòng-đơn n của tin gộp `EV-03` tính trên các dòng đệm chưa đánh dấu của EV-26 đang xử lý, nên sau Thử lại tin gộp chỉ liệt kê phòng-đơn mới (BR-M14-081 (b), BR-M14-082, AC-M14-176); bỏ `ApprovedByUserId` khỏi BR-M14-092 và AC-M14-169 vì payload EV-14 không có trường này, người duyệt là `ClosedByUserId`; VW-09 đã nêu đúng danh sách cột của MOD-14 nên OQ-M14-049 đóng (BR-M14-006). Bản 0.13 (R10b, hợp đồng 0.4.44): CF-22 chỉ xác nhận không chặn, EV-23 ba mã nguyên nhân, phong bì thiếu trường, `ConsumedByEventId` ở vùng đệm của lô (BR-M14-103, BR-M14-073, BR-M14-115, BR-M14-082). |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M14-F01 | Mẫu thông báo | Quản trị viên; Hệ thống | `NotificationTemplate` | M14-F01-VIEW; M14-F01-ADD; M14-F01-EDIT; M14-F01-DELETE; M14-F01-PREVIEW; M14-F01-COPY_SHARED |
| M14-F02 | Quy tắc thông báo | Quản trị viên; Hệ thống | `NotificationRule`; `NotificationBatchItem` | M14-F02-VIEW; M14-F02-ADD; M14-F02-EDIT; M14-F02-DELETE; M14-F02-COPY_SHARED; M14-F02-VIEW_EFFECTIVE |
| M14-F03 | Cấu hình nhà cung cấp | Quản trị viên | `NotificationProviderConfig`; `NotificationHotelSetting` | M14-F03-VIEW; M14-F03-ADD; M14-F03-EDIT; M14-F03-DELETE; M14-F03-SETTING_EDIT; M14-F03-VERIFY |
| M14-F04 | Gửi thông báo và nhật ký gửi | Hệ thống; Lễ tân; Quản lý khách sạn | `NotificationLog` | M14-F04-VIEW; M14-F04-RESEND; M14-F04-RESEND_OTHER |
| M14-F05 | Tác vụ theo lịch và nhắc | Quản lý khách sạn; Hệ thống | `NotificationScheduleState` | M14-F05-VIEW; M14-F05-RUN_NOW |
| M14-F06 | Cảnh báo vận hành nội bộ | Quản lý khách sạn; Hệ thống | `NotificationLog`; `NotificationAlertSeen`; `NotificationScheduleState` | M14-F06-VIEW; M14-F06-MARK_SEEN |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_mau-thong-bao.md` | M14-F01 Mẫu thông báo: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_quy-tac-thong-bao.md` | M14-F02 Quy tắc thông báo: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_cau-hinh-nha-cung-cap.md` | M14-F03 Cấu hình nhà cung cấp: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_gui-thong-bao-va-nhat-ky-gui.md` | M14-F04 Gửi thông báo và nhật ký gửi: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_tac-vu-theo-lich-va-nhac.md` | M14-F05 Tác vụ theo lịch và nhắc: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F06_canh-bao-van-hanh-noi-bo.md` | M14-F06 Cảnh báo vận hành nội bộ: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M14-F01 (27 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M14-F02 (45 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M14-F03 (16 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M14-F04 (42 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M14-F05 (20 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F06.md` | Điều kiện nghiệm thu của M14-F06 (26 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
