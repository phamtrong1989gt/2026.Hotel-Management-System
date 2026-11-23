---
id: MOD-13
type: module-spec
title: Khiếu nại và đền bù
version: 0.14
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: per_hotel
depends_on: [MOD-01, MOD-02, MOD-06, MOD-08, MOD-11]
used_by: []
actors: [Lễ tân, Quản lý, Hệ thống]
functions: [M13-F01, M13-F02, M13-F03, M13-F04]
sources:
  - _session/sources/docs/DB_CoSoDuLieu.md__4.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/DB_CoSoDuLieu.md__3.md
  - _session/sources/docs/DB_SoDoQuanHe.md.md
  - _session/sources/docs/M14_VanHanhThucChien.md.md
  - _session/sources/docs/01_DanhMucDungChung/06_ComplaintCategory.md.md
  - _session/sources/docs/06_GiaoDichHoaDon/01_Transaction.md.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
updated: 2026-11-20
---

# MOD-13 Khiếu nại và đền bù

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Ghi nhận khiếu nại của khách gắn với một đơn đặt phòng, phân theo loại khiếu nại và mức độ, và theo dõi xử lý (phân công người phụ trách, đang xử lý, đã xử lý xong, mở lại khi cần). Khiếu nại không còn là điều kiện của đền bù (D43): đền bù cho khách mặc định ghi thẳng ở Folio do MOD-08 làm, khiếu nại chỉ để ghi nhớ sự việc. MOD-13 có hai đường với đền bù. Đường thứ nhất là ghi đền bù từ khiếu nại như một dịch vụ thường qua lệnh ghi tiền của MOD-08, chỉ khi đơn còn phòng-đơn giữ chỗ hoặc đang ở và tối đa bằng số khách còn nợ của bill chịu ghi, rồi gắn mã giao dịch vào khiếu nại; đường này luôn dùng được và là đường duy nhất khi khách sạn bật cấu hình CF-29 "Đền bù phải có khiếu nại". Đường thứ hai là gắn vào khiếu nại một giao dịch đền bù đã ghi thẳng ở Folio, chỉ liên kết và không ghi tiền. Hoàn tiền sau Check-out do MOD-08 ghi bằng điều chỉnh, MOD-13 chỉ gắn mã giao dịch hoàn tiền vào khiếu nại. Gắn nhầm đền bù hoặc hoàn tiền thì gỡ gắn được khi khiếu nại chưa xử lý xong (chỉ gỡ liên kết, không đụng tiền). Module cũng cảnh báo khi ẩn danh hoá hoặc gộp khách mà khách còn khiếu nại chưa đóng, và ghi đè mô tả khiếu nại (kể cả chưa đóng) cùng ghi chú xử lý của khiếu nại đã đóng khi khách bị ẩn danh hoá; cả hai chỉ tính khiếu nại của khách sạn của khách (hồ sơ khách tách theo khách sạn, D75). |
| Phạm vi dữ liệu | Theo khách sạn (`per_hotel`). Một bảng do MOD-13 làm chủ: `Complaint`, có `HotelId` bắt buộc và bất biến (INV-05, INV-16). Loại khiếu nại là danh mục dùng chung của MOD-01, đơn, phòng-đơn và khách theo phòng-đơn của MOD-06, giao dịch và bill của MOD-08, dịch vụ của MOD-02: MOD-13 chỉ đọc qua khung nhìn. Mỗi chức năng chỉ xử lý một khách sạn đã chọn, chọn rồi không đổi (D13). Khách của khiếu nại (qua đơn được gắn) cùng khách sạn với khiếu nại (INV-37, D75). |
| Tác nhân | Lễ tân, Quản lý: hai vai trò dùng chung mọi mã hành động của module (ghi khiếu nại, xem, phân công, đánh dấu đã xử lý xong, ghi đền bù, gắn và gỡ gắn đền bù đã ghi, gắn và gỡ gắn hoàn tiền); mã nào của vai trò nào do core cấu hình sau, giai đoạn này luồng phẳng (D12), không có mã nào chỉ dành riêng cho một vai trò (nút Giao cho tôi và việc chọn người khác cùng dùng mã `M13-F03-ASSIGN`). Hệ thống (phát EV-15, công bố VW-16, trả lời kiểm tra của cổng GATE-11, nhận EV-24). |
| Phụ thuộc | `depends_on`: MOD-01 (loại khiếu nại qua VW-10), MOD-02 (dịch vụ gán `COMPENSATION` và số phòng qua VW-07), MOD-06 (đơn qua VW-04, phòng-đơn qua VW-03, khách theo phòng-đơn qua VW-21; VW-04 lọc được theo mã người đặt và VW-21 lọc được theo mã khách, mỗi lần lọc kèm `HotelId` của khách; từ bản 0.4.40 VW-04 lọc thêm theo chuỗi và danh sách mã đơn, VW-03 lọc thêm theo từ khoá số phòng và danh sách mã), MOD-08 (giao dịch qua VW-05, bill qua VW-22; gọi CMD-02), MOD-11 (ngày hệ thống qua VW-01, dùng cho lệnh ghi tiền và cho cột `Complaint.DateSystem`). Đăng ký kiểm tra vào GATE-11 và nhận EV-24 của MOD-03 là đăng ký cổng và sự kiện (EP-04, mục 3.1 hợp đồng), nên không thêm MOD-03 vào `depends_on`. So với dòng MOD-13 ở `00_danh-sach-module.md` (MOD-01, MOD-06, MOD-08), MOD-13 khai thêm MOD-02 và MOD-11 vì đọc VW-07 và VW-01. |
| Được dùng bởi | Không module nào khai `depends_on` tới MOD-13. Hợp đồng 0.4.0 ghi VW-16 chưa có người đọc ở giai đoạn 1: MOD-15 thêm báo cáo đọc VW-16 qua EP-06 khi cần. Chưa có module nhận EV-15 (EP-04). |
| Không làm | Không có nút Xoá khiếu nại (giữ làm lịch sử chất lượng dịch vụ). Không ghi khiếu nại không gắn đơn. Không có cấu trúc riêng cho đền bù không bằng tiền (tặng quà, nâng hạng phòng, giảm giá lần sau): ghi vào cột cách xử lý `ResolvedNote`. Không đền bù nhiều lần cho một khiếu nại (một giao dịch đền bù hiệu lực). Không ghi đền bù thẳng ở Folio (việc của MOD-08 khi CF-29 Tắt, D43): MOD-13 chỉ gắn giao dịch đó vào khiếu nại, không đọc CF-29 và không đổi hành vi theo CF-29. Không gắn đền bù do khách làm hỏng đồ (dịch vụ Revenue thường, số dương, không phải đền bù của luồng này). Gỡ gắn đền bù hoặc hoàn tiền đã gắn nhầm chỉ gỡ liên kết khi khiếu nại chưa xử lý xong và không huỷ giao dịch (BR-M13-036, BR-M13-063, BR-M13-064). Không ghi đền bù vượt số khách còn nợ của bill chịu ghi: phần vượt nhân viên tự đền ngoài hệ thống và hệ thống không ghi; không hạn mức cấu hình, không người duyệt thứ hai, không mã quyền riêng cho phần vượt (D32). Không ghi đền bù khi mọi phòng-đơn của đơn thuộc nhóm Cuối, và không ghi dòng hoàn tiền: hoàn tiền sau Check-out do MOD-08 ghi bằng điều chỉnh có giao dịch gốc, MOD-13 chỉ gắn mã giao dịch hoàn tiền vào khiếu nại. Không huỷ, sửa, chuyển giao dịch đền bù hoặc giao dịch hoàn tiền: thuộc MOD-08. Không gửi thông báo, nhắc hạn, đo thời hạn xử lý (không có trong nguồn). Không xuất file, không in, không báo cáo (MOD-15 thêm báo cáo đọc VW-16 qua EP-06 khi cần). Không quản lý danh mục loại khiếu nại (MOD-01). Không đọc hồ sơ khách (VW-09): chỉ hiển thị người đặt và tên đặt phòng do VW-04 trả. Không nhận EV-30 vì `Complaint` không lưu mã khách. Không báo cáo gộp nhiều khách sạn (D21). Không phân quyền (core làm). |
| Hợp đồng 0.4.41 (R7b) | Hợp đồng đã ghi hai cột `Complaint.RoomId` (nội bộ, tính vào hàm đếm tham chiếu phòng) và `Complaint.DateSystem` (công bố VW-16), bước 2C gỡ gắn ở XF-16 và hai mã gỡ gắn là hành động nhạy cảm ở mục 12 (BR-M13-063, BR-M13-064), VW-04 có hai tham số chuỗi riêng và hằng "ĐÃ ẨN DANH" ổn định (BR-M13-017, BR-M13-045, BR-M13-065), cờ cắt của GATE-11 là ngoại lệ có tên (BR-M13-053). |
| Hợp đồng 0.4.43 (R10, D91) | Module version 0.11. Lệnh ghi đền bù nhận `ERR-BUSY` khi Đóng ngày đang giữ khoá (BR-M13-066); `Complaint` là khoá cuối của thứ tự khoá mục 7 (BR-M13-034); `RequestId` chỉ lưu Thành công và `ERR-STATE` (BR-M13-002); bộ xử lý EV-24 ghi đè mô tả khiếu nại chưa đóng và khi đóng khiếu nại của khách đã ẩn danh hoá thì che cả `ResolvedNote` (BR-M13-052, BR-M13-065); quy tắc không nhập số giấy tờ chỉ là dòng nhắc (BR-M13-014); bộ lọc Có đền bù có trần 1.000 khiếu nại (BR-M13-067); MOD-13 không đăng ký GATE-06 (BR-M13-068). |
| Hợp đồng 0.4.44 (R10b) | Module version 0.12. Lệnh ghi đền bù dùng `RequestId` sinh lúc mở hộp thoại và giữ khi bấm lại hoặc gửi lại (BR-M13-002); lệnh thiếu hoặc sai ngày mong đợi nhận `ERR-INPUT`, không lưu theo `RequestId` (BR-M13-033, AC-M13-090); bộ xử lý EV-24 khớp bước 4 của XF-24 về `UpdatedDate` và hai dấu nhận biết (BR-M13-052, BR-M13-065; OQ-M13-028 đóng) và xử lý phong bì EV-24 thiếu trường theo DC-10 (BR-M13-052, AC-M13-091); việc không đăng ký GATE-06 đã ghi ở mục 6 và OQ-M13-026. |
| Hợp đồng 0.4.45 (R11) | Module version 0.13. `RequestId` sinh một lần cho mỗi ý định thao tác (mở hộp thoại), giữ khi bấm lại, gửi lại hoặc tải lại, áp cho mọi lệnh có hộp thoại chứ không chỉ lệnh ghi đền bù; nút Vẫn ghi của cảnh báo trùng dùng cùng `RequestId` (BR-M13-002, BR-M13-062, AC-M13-092); OQ-M13-029 đóng theo DC-08 mới. |
| Hợp đồng 0.4.46 (R13) | Module version 0.14. CF-30 mặc định nay là 0 giờ nên Mở lại ngày không dùng được cho tới khi khách sạn nhập số giờ lớn hơn 0; AC-M13-089 đặt CF-30 bằng 24 ở phần Cho trước. MOD-13 không có việc riêng theo hợp đồng 0.4.46; `contract` giữ `SRS-FLOWS@0.4.0` (CR-08). |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M13-F01 | Ghi khiếu nại | Lễ tân; Quản lý; Hệ thống | `Complaint` | M13-F01-ADD; M13-F01-EDIT |
| M13-F02 | Đền bù bằng tiền | Lễ tân; Quản lý | `Complaint` | M13-F02-VIEW; M13-F02-COMPENSATE; M13-F02-LINK_COMPENSATION; M13-F02-UNLINK_COMPENSATION |
| M13-F03 | Theo dõi xử lý | Lễ tân; Quản lý | `Complaint` | M13-F03-VIEW; M13-F03-ASSIGN; M13-F03-START; M13-F03-RESOLVE; M13-F03-REOPEN; M13-F03-LINK_REFUND; M13-F03-UNLINK_REFUND |
| M13-F04 | Danh sách và tìm kiếm khiếu nại | Lễ tân; Quản lý | `Complaint` | M13-F04-VIEW |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_ghi-khieu-nai.md` | M13-F01 Ghi khiếu nại: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_den-bu-bang-tien.md` | M13-F02 Đền bù bằng tiền: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_theo-doi-xu-ly.md` | M13-F03 Theo dõi xử lý: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_danh-sach-va-tim-kiem-khieu-nai.md` | M13-F04 Danh sách và tìm kiếm khiếu nại: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M13-F01 (22 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M13-F02 (34 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M13-F03 (14 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M13-F04 (9 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
