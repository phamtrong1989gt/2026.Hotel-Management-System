---
id: MOD-01
type: module-spec
title: Danh mục dùng chung
version: 0.13.0
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: shared
depends_on: []
used_by: [MOD-02, MOD-03, MOD-05, MOD-06, MOD-07, MOD-09, MOD-12, MOD-13, MOD-15, MOD-16]
actors: [Quản trị viên]
functions: [M01-F01, M01-F02, M01-F03, M01-F04, M01-F05, M01-F06, M01-F07]
sources:
  - _session/sources/docs/01_DanhMucDungChung/00_TongQuan.md.md
  - _session/sources/docs/01_DanhMucDungChung/01_Nationality.md.md
  - _session/sources/docs/01_DanhMucDungChung/02_GuestClass.md.md
  - _session/sources/docs/01_DanhMucDungChung/03_Unit.md.md
  - _session/sources/docs/01_DanhMucDungChung/04_BookingStatus.md.md
  - _session/sources/docs/01_DanhMucDungChung/05_AdvancedNote.md.md
  - _session/sources/docs/01_DanhMucDungChung/06_ComplaintCategory.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__2.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/M9_QuyTacValidate.md.md
  - _session/sources/docs/M16_OnboardingHotelMoi.md.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
updated: 2026-11-20
---

# MOD-01 Danh mục dùng chung

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Quản lý bảy danh mục tra cứu mà mọi khách sạn dùng chung một bản. Mỗi danh mục là một chức năng riêng, cùng một khuôn thao tác: xem, thêm, sửa, xoá, ngừng sử dụng. |
| Phạm vi dữ liệu | Dùng chung toàn hệ thống. Bảng không có `HotelId`. Chức năng không yêu cầu chọn khách sạn (D13). |
| Tác nhân | Quản trị viên. Quyền gán theo nút trong core, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | Không phụ thuộc module nào. |
| Được dùng bởi | MOD-02 (đơn vị tính, ghi chú nâng cao), MOD-03 (quốc tịch, hạng khách), MOD-05 (hình thức thanh toán, nguồn đặt phòng, ghi chú nâng cao), MOD-06 (hạng khách kèm cờ nổi bật, nguồn đặt phòng, hình thức thanh toán), MOD-07 (quốc tịch kèm cờ trong nước), MOD-09 (đơn vị tính của dòng hoá đơn), MOD-12 (đơn vị tính của sản phẩm), MOD-13 (loại khiếu nại), MOD-15 (đơn vị tính của sản phẩm trong báo cáo), MOD-16 (giai đoạn 2: tiền tệ và tỷ giá của quốc tịch). Cả mười module đọc qua khung nhìn VW-10. |
| Không làm | Không có quy trình nghiệp vụ riêng (không có mã `BP`). Không có xuất file hay in. Không có đa tiền tệ cho số tiền của SRS (mọi số tiền là VND, DC-11): `Nationality` chỉ lưu mã tiền tệ và tỷ giá quy đổi sang VND. Không quản lý việc gắn nhãn ghi chú nâng cao cho phòng (thuộc MOD-02). Không thay phương thức thanh toán khi ghi tiền (thuộc MOD-02 và MOD-08). Không tính hạn khai báo lưu trú theo cờ `IsDomestic` (thuộc MOD-07) và không hiển thị banner hạng khách nổi bật (thuộc MOD-06): MOD-01 chỉ lưu và công bố hai cờ. Không có màn hình nhập dữ liệu khởi tạo hàng loạt: dữ liệu khởi tạo nạp bằng tập lệnh (LF-M01-05). Không có nhập tệp danh sách quốc tịch ISO 3166-1 đầy đủ ở giai đoạn 1 (OQ-M01-016). |
| Dữ liệu khởi tạo (D88, D89) | Nạp bằng tập lệnh, chạy lặp lại được theo `Code` và mỗi dòng nạp một lần nhờ bảng nội bộ `SeedLedger` nên dòng đã xoá không hồi sinh (CR-10, LF-M01-05, BR-M01-049). 47 dòng và `Code` ở mục 6: bốn danh mục 16 dòng theo D88 (Đơn vị tính 6 dòng: Cái, Chai, Lon, Đêm, Giờ, Phần; Hình thức thanh toán 3 dòng: Tiền mặt, Chuyển khoản, Thẻ; Nguồn đặt phòng 4 dòng: Trực tiếp, Điện thoại, Website, OTA; Hạng khách 3 dòng: Thường, VIP, VVIP, VIP và VVIP nổi bật) cộng Quốc tịch 31 dòng (`VN` cộng 30 quốc tịch khách thường gặp, theo đề xuất mặc định chờ người dùng xem và bổ sung, OQ-M01-007). Loại khiếu nại và Ghi chú nâng cao không có dữ liệu khởi tạo. |
| Hợp đồng 0.4.41 (R7b) | `Nationality.PrefixPhone` là cột công bố qua VW-10 (BR-M01-054); `CreatedUser` của bản ghi nạp theo ngoại lệ DC-07 và yêu cầu CO-6 với core (BR-M01-036); thứ tự và phân trang của VW-10 đã ở hợp đồng (BR-M01-040, BR-M01-050); mã quốc tịch khởi tạo chỉ có `VN` (BR-M01-055). |
| Hợp đồng 0.4.43 (D91, R10; module version 0.12.0) | Hợp đồng 0.4.43 (R33) chỉ còn mã `VN` ở dữ liệu khởi tạo quốc tịch, CF-04 và mục 2.3 (BR-M01-037, BR-M01-055); `Exchange` có cận dưới 0.0001 và tham số xác nhận `ConfirmLargeRateChange` (BR-M01-043, BR-M01-053); bản ghi quốc tịch Ngừng sử dụng xoá trống được `Currency` và `Exchange` (BR-M01-052); đổi `Name` của đơn vị tính còn tham chiếu phải qua cảnh báo xác nhận `ConfirmUnitRename` (BR-M01-056, OQ-M01-017 đã đóng); không nạp thêm quốc tịch ngoài 31 dòng và không có nhập tệp (OQ-M01-016 mở). |
| Hợp đồng 0.4.44 (R10b; module version 0.13.0) | Hợp đồng 0.4.44 không đổi mã nào thuộc MOD-01 và đợt R10b không giao việc chéo cho module. Đã đọc lại toàn module và sửa ba chỗ chữ: ngoại lệ hai ô Tiền tệ và Tỷ giá của quốc tịch `VND` trong quy tắc không trường nào bị khoá (BR-M01-008); số 249 mã ISO 3166-1 là tổng, còn 218 mã chưa nạp (BR-M01-051); câu lỗi gõ ở OQ-M01-009. |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M01-F01 | Quốc tịch | Quản trị viên | `Nationality` | M01-F01-VIEW; M01-F01-ADD; M01-F01-EDIT; M01-F01-DELETE |
| M01-F02 | Hạng khách | Quản trị viên | `GuestClass` | M01-F02-VIEW; M01-F02-ADD; M01-F02-EDIT; M01-F02-DELETE |
| M01-F03 | Đơn vị tính | Quản trị viên | `Unit` | M01-F03-VIEW; M01-F03-ADD; M01-F03-EDIT; M01-F03-DELETE |
| M01-F04 | Nguồn đặt phòng | Quản trị viên | `BookingStatus` | M01-F04-VIEW; M01-F04-ADD; M01-F04-EDIT; M01-F04-DELETE |
| M01-F05 | Ghi chú nâng cao | Quản trị viên | `AdvancedNote` | M01-F05-VIEW; M01-F05-ADD; M01-F05-EDIT; M01-F05-DELETE; M01-F05-SAVE_AND_NEW |
| M01-F06 | Loại khiếu nại | Quản trị viên | `ComplaintCategory` | M01-F06-VIEW; M01-F06-ADD; M01-F06-EDIT; M01-F06-DELETE |
| M01-F07 | Hình thức thanh toán | Quản trị viên | `Payment` | M01-F07-VIEW; M01-F07-ADD; M01-F07-EDIT; M01-F07-DELETE |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_quoc-tich.md` | M01-F01 Quốc tịch: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_hang-khach.md` | M01-F02 Hạng khách: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_don-vi-tinh.md` | M01-F03 Đơn vị tính: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_nguon-dat-phong.md` | M01-F04 Nguồn đặt phòng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_ghi-chu-nang-cao.md` | M01-F05 Ghi chú nâng cao: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F06_loai-khieu-nai.md` | M01-F06 Loại khiếu nại: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F07_hinh-thuc-thanh-toan.md` | M01-F07 Hình thức thanh toán: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M01-F01 (21 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M01-F02 (5 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M01-F03 (2 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M01-F04 (2 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M01-F05 (2 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F06.md` | Điều kiện nghiệm thu của M01-F06 (2 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F07.md` | Điều kiện nghiệm thu của M01-F07 (3 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
