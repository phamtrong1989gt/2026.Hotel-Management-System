---
id: SRS-INDEX
type: index
title: Danh sách module của SRS PT.Hotel
version: 0.4
status: reviewed
updated: 2026-11-17
modules: [MOD-01, MOD-02, MOD-03, MOD-04, MOD-05, MOD-06, MOD-07, MOD-08, MOD-09, MOD-10, MOD-11, MOD-12, MOD-13, MOD-14, MOD-15]
---

# Danh sách module của SRS PT.Hotel (đã chốt, bản 4)

- Trạng thái: ĐÃ CHỐT danh sách 15 module (D6, D10, D17). Cả 15 file module đã viết đủ trong `modules/`, mỗi file khai `contract: SRS-FLOWS@0.4.0` (hợp đồng luồng `03_luong-xuyen-module.md` ở bản 0.4.37; module chỉ so hai số đầu của khoá `contract`, theo CR-08). File này giữ danh sách chức năng và con trỏ tới từng file module, phụ thuộc, thứ tự xây dựng và số liệu tổng. Điểm còn chờ bên ngoài ở mục 14 của hợp đồng.
- Ngày lập: 2026-11-14; cập nhật bản 4: 2026-11-17 (theo hợp đồng bản 0.4.16 và 15 module đã chỉnh theo bản đó)
- Vai trò người lập: BA (chức năng, quy tắc), kiến trúc sư giải pháp (ranh giới module, phụ thuộc, giai đoạn, giao diện với core), chuyên gia UX (sơ đồ phòng), QA (nghiệm thu), pháp chế (tuân thủ)
- Nguồn: bản tóm lược 47 file md của SRS cũ trong `SRS/_session/sources/` (gồm `LO_TRINH_TRIEN_KHAI.md`), mã của `PaymentController` và màn hình sơ đồ phòng trong `Source/2.FE_19`, tên 25 controller của `Source/1.BE/Areas`, file định tuyến `app.routing.ts`. `QĐ #n` là số quyết định trong `QUYET_DINH_CAN_CHOT.md` của SRS cũ. `BP-xx` là mã quy trình nghiệp vụ của SRS cũ.
- Chưa đọc: các file md ở gốc `Source/_session/` ngoài `11_THIET_KE_LAI_PHAN_LOAI_DICH_VU.md` (chỉ đọc đoạn về thanh toán), thư mục `fe_review/`, nội dung từng controller ngoài `PaymentController` và `RoomPlanController`, mã `IRoomPlanService`.

## 1. Kết luận

SRS mới có 15 module chức năng (MOD-01 đến MOD-15), tất cả thuộc Giai đoạn 1 (D17). So với bản 1 có hai thay đổi theo yêu cầu của người dùng. Một, tài khoản và phân quyền không còn là module, vì người dùng đã có sẵn core cung cấp phần này; SRS chỉ ghi những gì hệ thống khách sạn cần từ core (mục 5). Hai, thêm module Sơ đồ phòng và buồng phòng (MOD-05) để xem trực quan phòng trong khách sạn. Mã module vì thế đổi như sau: Danh mục dùng chung từ MOD-02 thành MOD-01, Cấu hình khách sạn từ MOD-03 thành MOD-02, Khách hàng và đối tác từ MOD-04 thành MOD-03, Bảng giá từ MOD-05 thành MOD-04; từ MOD-06 trở đi giữ nguyên mã.

Trong 15 module, 7 module có code ở bản cũ (MOD-01 đến MOD-04, MOD-05 một phần, MOD-06, MOD-08), MOD-15 có khung Dashboard trống, và 7 module chưa có code nào (MOD-07, 09, 10, 11, 12, 13, 14). Với các module chưa có code, SRS phải viết từ yêu cầu và quyết định đã chốt.

Từ hợp đồng bản 0.4.0, 15 file module có thêm chức năng so với bản 3 của file này (đối chiếu số chức năng ghi ở bản 3 với số tiêu đề `###` hiện có): MOD-02 thêm 2 (M02-F14 Kiểm tra sẵn sàng khách sạn; M02-F15 Sao chép danh mục từ khách sạn khác); MOD-03 thêm 1 (M03-F07 Gộp khách); MOD-06 thêm 5 (M06-F11 Thao tác hàng loạt trên phòng-đơn; M06-F12 Xếp phòng tự động; M06-F13 Nhập danh sách khách từ file; M06-F14 Hoàn tác Check-out; M06-F15 Hoàn tác Huỷ hoặc NoShow); MOD-08 thêm 1 (M08-F11 Thu công nợ đối tác); MOD-11 thêm 1 (M11-F05 Sửa ngày hệ thống); MOD-12 thêm 1 (M12-F06 Duyệt phiếu kiểm kê); MOD-15 thêm 2 (M15-F11 Đối chiếu doanh thu và hoá đơn; M15-F12 Báo cáo kiểm soát nội bộ). Tổng nay là 115 chức năng. Một số chức năng đổi tên hoặc mở rộng phạm vi (M07-F03, M07-F05, M07-F06, M10-F06, M12-F04, M15-F05); mục 3 lấy tên đúng từ bảng chức năng (mục 2) của từng file module.

Số liệu của từng module và số liệu tổng ở mục 2 do script đếm lại từ chính 15 file module ngày 2026-11-20 sau khi hợp đồng lên 0.4.47, không chép tay: 15 module giai đoạn 1, 127 chức năng, 1977 quy tắc nghiệp vụ (BR), 3097 điều kiện nghiệm thu (AC), 710 điểm mở (OQ, trong đó 283 còn mở, 421 đã đóng và 6 đã trả lời), 103 luồng chuẩn (LF), 21030 dòng (không tính MOD-16 giai đoạn 2). Số trong bản 3 của file này đã cũ và đã bỏ.

## 2. Bảng tổng hợp

| Mã | Module | Tác nhân chính (đề xuất) | Code bản cũ | Mức đặc tả ở SRS cũ | Giai đoạn |
|---|---|---|---|---|---|
| MOD-01 | Danh mục dùng chung | Quản trị viên | Có (5 trên 6 danh mục) | Đầy đủ | 1 |
| MOD-02 | Cấu hình khách sạn và danh mục bán | Quản trị viên | Có | Đầy đủ | 1 |
| MOD-03 | Khách hàng và đối tác | Lễ tân, quản trị viên | Có | Đầy đủ | 1 |
| MOD-04 | Bảng giá | GM, quản trị viên | Có | Đầy đủ | 1 |
| MOD-05 | Sơ đồ phòng và buồng phòng | Lễ tân, buồng phòng, GM | Có phần lịch phòng; phần bảng phòng và cập nhật buồng phòng chưa chạy | Lịch phòng và tạo đơn kéo thả có đặc tả; buồng phòng chỉ có trường dữ liệu và báo cáo | 1 |
| MOD-06 | Đặt phòng và lưu trú | Lễ tân | Có, riêng Đổi phòng là mới | Đầy đủ | 1 |
| MOD-07 | Khai báo lưu trú | Lễ tân | Không | Chỉ có quyết định (QĐ #3) | 1 |
| MOD-08 | Giao dịch, Folio và thanh toán | Lễ tân, thu ngân, kế toán | Có (trong `ReservationController`) | Đầy đủ | 1 |
| MOD-09 | Hoá đơn điện tử | Kế toán | Không | Chỉ có từ điển dữ liệu (B.7) | 1 |
| MOD-10 | Ca làm việc | Lễ tân, thu ngân, GM | Không | Chỉ có quyết định (QĐ #2) và đề xuất cột | 1 |
| MOD-11 | Đóng ngày (Night Audit) | Kế toán, GM | Không | Đầy đủ (BP-20, BP-21) | 1 |
| MOD-12 | Kho tối thiểu | Quản lý kho | Không | Đầy đủ (BP-22 đến BP-25) | 1 |
| MOD-13 | Khiếu nại và đền bù | Lễ tân, GM | Không | Chỉ có từ điển dữ liệu (B.10) | 1 |
| MOD-14 | Thông báo tự động | Hệ thống, quản trị viên | Không | Danh sách sự kiện và từ điển dữ liệu (B.8) | 1 |
| MOD-15 | Báo cáo và Dashboard | GM, Owner, kế toán, lễ tân | Một phần (khung Dashboard trống) | Danh sách 11 báo cáo và công thức | 1 |

Người dùng chốt cả 15 module thuộc Giai đoạn 1 (D17), không chia tiếp Giai đoạn 2 và 3. Lộ trình của SRS cũ (`LO_TRINH_TRIEN_KHAI.md`) chia ba giai đoạn theo thứ tự phụ thuộc, không theo thời gian; nay chỉ dùng để suy ra thứ tự xây dựng. Vì mọi module nằm cùng một giai đoạn, ba chỗ lệch giữa lộ trình cũ và các quyết định cuối (Ca làm việc, Night Audit, hoá đơn điện tử) không còn ảnh hưởng.

Thứ tự xây dựng đề xuất trong Giai đoạn 1, theo phụ thuộc giữa các module (không phải theo thời gian). Mỗi module trong một đợt chỉ phụ thuộc module ở đợt trước hoặc module đứng trước nó cùng đợt (script kiểm theo `depends_on` của 15 file module):
- Đợt 1: MOD-01, rồi MOD-02 (tầng Nền; MOD-01 không phụ thuộc module nào, MOD-02 chỉ phụ thuộc MOD-01).
- Đợt 2: MOD-03, MOD-04 và MOD-11 (tầng Nền; MOD-03 trước MOD-04 vì MOD-04 phụ thuộc MOD-03; MOD-11 làm trước phần ngày hệ thống (M11-F01) và nhận EV-18 vì mọi luồng đọc ngày hệ thống qua VW-01; phần Đóng ngày, Mở lại ngày và Sửa ngày hệ thống hoàn thiện ở đợt 4, khi MOD-06, MOD-07, MOD-08, MOD-10 và MOD-12 đã đăng ký kiểm tra vào cổng GATE-05 và GATE-06).
- Đợt 3: MOD-06 và MOD-08 (tầng Lõi, cùng phát triển vì số dư từng bill của MOD-08 quyết định Check-out, Huỷ, NoShow và đơn hoàn tất của MOD-06, DC-15 và DC-16), sau đó MOD-05 và MOD-07.
- Đợt 4: MOD-10, MOD-12 và MOD-13, và hoàn thiện Đóng ngày, Mở lại ngày và Sửa ngày hệ thống của MOD-11.
- Đợt 5: MOD-09 và MOD-14, rồi MOD-15 (từ bản 0.4.0 MOD-15 đọc thêm VW-15 của MOD-07 và VW-12 của MOD-09 nên làm sau hai module này). MOD-09 làm ở đợt 5 nên kiểm tra của MOD-09 vào GATE-06, GATE-07, GATE-09, GATE-11 và GATE-12 thêm vào lúc đó; thêm kiểm tra vào cổng là thêm điều kiện cho luồng đang chạy, không sửa luồng của chủ cổng (mục 3.4 của hợp đồng).

Tầng và chiều phụ thuộc của từng module nằm ở mục 3.1 của `03_luong-xuyen-module.md`; thứ tự đợt trên đã khớp với tầng đó và với khoá `depends_on` của từng file module.

Số liệu từng module, đếm bằng script từ chính file module ngày 2026-11-17: chức năng đếm theo tiêu đề `###` ở mục 4 của file; BR, AC, OQ đếm mã khác nhau ở cột Mã của các bảng định nghĩa; LF đếm theo dòng `Luồng LF-Mxx-nn:`; OQ mở là hàng có Trạng thái `mở`; số dòng là số ký tự xuống dòng của file (như `wc -l`). Tầng lấy từ mục 3.1 của hợp đồng, đợt lấy từ danh sách ở trên.

| Mã | Tầng | Đợt | Chức năng | BR | AC | OQ | OQ mở | LF | Số dòng | Phiên bản file |
|---|---|---|---|---|---|---|---|---|---|---|
| MOD-01 | 1 Nền | 1 | 7 | 56 | 74 | 17 | 7 | 5 | 835 | 0.13.0 |
| MOD-02 | 1 Nền | 1 | 16 | 174 | 255 | 56 | 20 | 7 | 1946 | 0.26 |
| MOD-03 | 1 Nền | 2 | 7 | 171 | 190 | 55 | 26 | 4 | 1285 | 0.19 |
| MOD-04 | 1 Nền | 2 | 3 | 94 | 117 | 24 | 11 | 12 | 839 | 0.14 |
| MOD-05 | 3 Vệ tinh | 3 | 4 | 111 | 160 | 41 | 18 | 11 | 1021 | 0.17 |
| MOD-06 | 2 Lõi | 3 | 15 | 235 | 445 | 81 | 28 | 3 | 2391 | 0.26 |
| MOD-07 | 3 Vệ tinh | 3 | 7 | 100 | 141 | 38 | 19 | 3 | 1247 | 0.18 |
| MOD-08 | 2 Lõi | 3 | 11 | 227 | 396 | 78 | 25 | 5 | 2001 | 0.24 |
| MOD-09 | 3 Vệ tinh | 5 | 6 | 155 | 256 | 70 | 47 | 6 | 1488 | 0.23 |
| MOD-10 | 3 Vệ tinh | 4 | 9 | 115 | 161 | 46 | 8 | 2 | 1315 | 0.12 |
| MOD-11 | 1 Nền | 2 | 6 | 107 | 206 | 32 | 11 | 1 | 1123 | 0.15 |
| MOD-12 | 3 Vệ tinh | 4 | 7 | 89 | 168 | 31 | 9 | 13 | 1253 | 0.11 |
| MOD-13 | 3 Vệ tinh | 4 | 4 | 68 | 92 | 29 | 4 | 8 | 762 | 0.14 |
| MOD-14 | 3 Vệ tinh | 5 | 6 | 115 | 182 | 53 | 33 | 20 | 1481 | 0.16 |
| MOD-15 | 4 Tổng hợp | 5 | 19 | 160 | 254 | 59 | 17 | 3 | 2043 | 0.21 |
| Tổng | - | - | 127 | 1977 | 3097 | 710 | 283 | 103 | 21030 | - |
| MOD-16 (giai đoạn 2, không cộng vào tổng) | 3 Vệ tinh | - | 8 | 160 | 167 | 59 | 44 | 8 | 1255 | 0.16 |

## 3. Mô tả từng module

### MOD-01 Danh mục dùng chung

Đặc tả chi tiết ở `modules/MOD-01_danh-muc-dung-chung/` (bản 0.13.0 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 1 (Nền, mục 3.1 của hợp đồng); phạm vi dữ liệu dùng chung, không chọn khách sạn; không phụ thuộc module nào; đợt xây dựng 1. Là bản mẫu theo chuẩn. Gồm 7 chức năng, 56 quy tắc nghiệp vụ, 74 điều kiện nghiệm thu, 17 điểm mở (7 còn mở), 5 luồng chuẩn:

- M01-F01 Quốc tịch
- M01-F02 Hạng khách
- M01-F03 Đơn vị tính
- M01-F04 Nguồn đặt phòng
- M01-F05 Ghi chú nâng cao
- M01-F06 Loại khiếu nại
- M01-F07 Hình thức thanh toán

### MOD-02 Cấu hình khách sạn và danh mục bán

Đặc tả chi tiết ở `modules/MOD-02_cau-hinh-khach-san/` (bản 0.26 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 1 (Nền, mục 3.1 của hợp đồng); phạm vi dữ liệu có phần chung, có phần theo khách sạn; phụ thuộc [MOD-01]; đợt xây dựng 1. Gồm 16 chức năng, 174 quy tắc nghiệp vụ, 255 điều kiện nghiệm thu, 56 điểm mở (20 còn mở), 7 luồng chuẩn:

- M02-F01 Khách sạn
- M02-F02 Khu vực
- M02-F03 Tầng
- M02-F04 Loại phòng
- M02-F05 Phòng
- M02-F06 Khoá phòng
- M02-F07 Phòng thông nhau
- M02-F08 Ghi chú nâng cao gắn phòng
- M02-F09 Loại dịch vụ
- M02-F10 Dịch vụ
- M02-F11 Sản phẩm và liên kết với dịch vụ
- M02-F12 Gán dịch vụ cấu hình
- M02-F13 Thuế và phí
- M02-F14 Kiểm tra sẵn sàng khách sạn
- M02-F15 Sao chép danh mục từ khách sạn khác
- M02-F16 Danh mục kho

### MOD-03 Khách hàng và đối tác

Đặc tả chi tiết ở `modules/MOD-03_khach-hang-doi-tac/` (bản 0.19 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 1 (Nền, mục 3.1 của hợp đồng); phạm vi dữ liệu riêng theo khách sạn (D75), mọi chức năng chọn khách sạn khi mở; phụ thuộc [MOD-01, MOD-02]; đợt xây dựng 2. Gồm 7 chức năng, 171 quy tắc nghiệp vụ, 190 điều kiện nghiệm thu, 55 điểm mở (26 còn mở), 4 luồng chuẩn:

- M03-F01 Nhóm nguồn khách
- M03-F02 Đối tác
- M03-F03 Khách hàng
- M03-F04 Đồng ý nhận thông báo
- M03-F05 Ẩn danh hoá khách
- M03-F07 Gộp khách
- M03-F08 Sao chép hồ sơ khách từ khách sạn khác

### MOD-04 Bảng giá

Đặc tả chi tiết ở `modules/MOD-04_bang-gia/` (bản 0.14 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 1 (Nền, mục 3.1 của hợp đồng); phạm vi dữ liệu theo khách sạn đã chọn; phụ thuộc [MOD-02, MOD-03]; đợt xây dựng 2. Gồm 3 chức năng, 94 quy tắc nghiệp vụ, 117 điều kiện nghiệm thu, 24 điểm mở (11 còn mở), 11 luồng chuẩn:

- M04-F01 Giá theo ngày
- M04-F02 Giá theo giờ
- M04-F03 Phụ phí đến sớm và về muộn

### MOD-05 Sơ đồ phòng và buồng phòng (module mới theo yêu cầu người dùng)

Đặc tả chi tiết ở `modules/MOD-05_so-do-phong/` (bản 0.17 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 3 (Vệ tinh, mục 3.1 của hợp đồng); phạm vi dữ liệu theo khách sạn đã chọn; phụ thuộc [MOD-01, MOD-02, MOD-03, MOD-06, MOD-11]; đợt xây dựng 3. Gồm 4 chức năng, 111 quy tắc nghiệp vụ, 160 điều kiện nghiệm thu, 41 điểm mở (18 còn mở), 10 luồng chuẩn:

- M05-F01 Lịch phòng (kiểu A)
- M05-F02 Bảng phòng theo tầng (kiểu B)
- M05-F03 Cập nhật trạng thái buồng phòng
- M05-F04 Tạo đơn kéo thả cho khách vãng lai

### MOD-06 Đặt phòng và lưu trú

Đặc tả chi tiết ở `modules/MOD-06_dat-phong-luu-tru/` (bản 0.26 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 2 (Lõi, mục 3.1 của hợp đồng); phạm vi dữ liệu theo khách sạn đã chọn; phụ thuộc [MOD-01, MOD-02, MOD-03, MOD-04, MOD-11]; đợt xây dựng 3. Gồm 15 chức năng, 235 quy tắc nghiệp vụ, 445 điều kiện nghiệm thu, 81 điểm mở (28 còn mở), 3 luồng chuẩn:

- M06-F01 Xem và tìm đơn
- M06-F02 Tạo đơn
- M06-F03 Xếp phòng và gán phòng
- M06-F04 Sửa đơn
- M06-F05 Check-in
- M06-F06 Đổi phòng
- M06-F07 Check-out
- M06-F08 Huỷ và NoShow
- M06-F09 Khách trong phòng
- M06-F10 Hoàn tác Check-in
- M06-F11 Thao tác hàng loạt trên phòng-đơn
- M06-F12 Xếp phòng tự động
- M06-F13 Nhập danh sách khách từ file
- M06-F14 Hoàn tác Check-out
- M06-F15 Hoàn tác Huỷ hoặc NoShow

### MOD-07 Khai báo lưu trú

Đặc tả chi tiết ở `modules/MOD-07_khai-bao-luu-tru/` (bản 0.18 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 3 (Vệ tinh, mục 3.1 của hợp đồng); phạm vi dữ liệu theo khách sạn đã chọn; phụ thuộc [MOD-01, MOD-02, MOD-03, MOD-06, MOD-11]; đợt xây dựng 3. Gồm 7 chức năng, 100 quy tắc nghiệp vụ, 141 điều kiện nghiệm thu, 38 điểm mở (19 còn mở), 3 luồng chuẩn:

- M07-F01 Danh sách khách cần khai báo
- M07-F02 Xuất file khai báo
- M07-F03 Xác nhận đã khai báo, xử lý lỗi và khai báo lại
- M07-F04 Nhắc khai báo quá hạn
- M07-F05 Hạn khai báo và thời hạn lưu
- M07-F06 Dữ liệu cá nhân khi ẩn danh hoá và gộp khách
- M07-F07 Danh sách khách lưu trú giao cơ quan công an

### MOD-08 Giao dịch, Folio và thanh toán

Đặc tả chi tiết ở `modules/MOD-08_giao-dich-folio/` (bản 0.24 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 2 (Lõi, mục 3.1 của hợp đồng); phạm vi dữ liệu theo khách sạn đã chọn; phụ thuộc [MOD-02, MOD-03, MOD-04, MOD-06, MOD-11]; đợt xây dựng 3. Gồm 11 chức năng, 227 quy tắc nghiệp vụ, 396 điều kiện nghiệm thu, 78 điểm mở (25 còn mở), 5 luồng chuẩn:

- M08-F01 Folio và sổ giao dịch của đơn
- M08-F02 Ghi dịch vụ và bán hàng sản phẩm
- M08-F03 Thanh toán, đặt cọc, hoàn tiền và ghi công nợ đối tác
- M08-F04 Huỷ giao dịch
- M08-F05 Chuyển trang và chuyển Folio
- M08-F06 Tính tiền phòng hàng loạt
- M08-F07 Phiếu thanh toán Folio
- M08-F08 Điều chỉnh sau Check-out hoặc sau đóng ngày
- M08-F09 Số dư và kiểm tra điều kiện của Folio
- M08-F10 Số trang Folio tối đa
- M08-F11 Thu công nợ đối tác

### MOD-09 Hoá đơn điện tử

Đặc tả chi tiết ở `modules/MOD-09_hoa-don-dien-tu/` (bản 0.23 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 3 (Vệ tinh, mục 3.1 của hợp đồng); phạm vi dữ liệu theo khách sạn đã chọn; phụ thuộc [MOD-01, MOD-02, MOD-03, MOD-06, MOD-08, MOD-11]; đợt xây dựng 5. Gồm 6 chức năng, 155 quy tắc nghiệp vụ, 256 điều kiện nghiệm thu, 70 điểm mở (47 còn mở), 6 luồng chuẩn:

- M09-F01 Lập hoá đơn nháp
- M09-F02 Ký và phát hành
- M09-F03 Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành
- M09-F04 Cấu hình nhà cung cấp và thiết lập
- M09-F05 Ánh xạ mức thuế
- M09-F06 Tra cứu hoá đơn và nhật ký nhà cung cấp

### MOD-10 Ca làm việc

Đặc tả chi tiết ở `modules/MOD-10_ca-lam-viec/` (bản 0.12 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 3 (Vệ tinh, mục 3.1 của hợp đồng); phạm vi dữ liệu theo khách sạn đã chọn; phụ thuộc [MOD-02, MOD-08]; đợt xây dựng 4. Gồm 9 chức năng, 115 quy tắc nghiệp vụ, 161 điều kiện nghiệm thu, 46 điểm mở (8 còn mở), 2 luồng chuẩn:

- M10-F01 Mở ca
- M10-F02 Đóng ca
- M10-F03 Duyệt chênh lệch ca
- M10-F04 Đóng ca cưỡng bức
- M10-F05 Danh sách ca và báo cáo bàn giao ca
- M10-F06 Ngưỡng chênh lệch và tham số kiểm soát ca
- M10-F07 Kiểm tra ca cho cổng chặn, mốc đóng ngày và khung nhìn ca
- M10-F08 Nộp két và chi tiền mặt trong ca
- M10-F09 Danh mục ca

### MOD-11 Đóng ngày (Night Audit)

Đặc tả chi tiết ở `modules/MOD-11_dong-ngay/` (bản 0.15 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 1 (Nền, mục 3.1 của hợp đồng); phạm vi dữ liệu theo khách sạn đã chọn; phụ thuộc [MOD-02]; đợt xây dựng 2. Đợt 2 làm phần ngày hệ thống; Đóng ngày, Mở lại ngày và Sửa ngày hệ thống hoàn thiện ở đợt 4. Gồm 6 chức năng, 107 quy tắc nghiệp vụ, 206 điều kiện nghiệm thu, 32 điểm mở (11 còn mở), 1 luồng chuẩn:

- M11-F01 Ngày hệ thống
- M11-F02 Đóng ngày
- M11-F03 Mở lại ngày
- M11-F04 Nhật ký đóng ngày
- M11-F05 Sửa ngày hệ thống

### MOD-12 Kho tối thiểu

Đặc tả chi tiết ở `modules/MOD-12_kho-toi-thieu/` (bản 0.11 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 3 (Vệ tinh, mục 3.1 của hợp đồng); phạm vi dữ liệu theo khách sạn đã chọn; phụ thuộc [MOD-01, MOD-02, MOD-08, MOD-11]; đợt xây dựng 4. Gồm 7 chức năng, 89 quy tắc nghiệp vụ, 168 điều kiện nghiệm thu, 31 điểm mở (9 còn mở), 10 luồng chuẩn:

- M12-F01 Tồn kho theo sản phẩm
- M12-F02 Sổ biến động kho
- M12-F03 Nhập kho
- M12-F04 Điều chỉnh kiểm kê (phiếu kiểm kê)
- M12-F05 Ghi kho tự động và đối soát giao dịch
- M12-F06 Duyệt phiếu kiểm kê
- M12-F07 Chuyển kho

### MOD-13 Khiếu nại và đền bù

Đặc tả chi tiết ở `modules/MOD-13_khieu-nai-den-bu/` (bản 0.14 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 3 (Vệ tinh, mục 3.1 của hợp đồng); phạm vi dữ liệu theo khách sạn đã chọn; phụ thuộc [MOD-01, MOD-02, MOD-06, MOD-08, MOD-11]; đợt xây dựng 4. Gồm 4 chức năng, 68 quy tắc nghiệp vụ, 92 điều kiện nghiệm thu, 29 điểm mở (4 còn mở), 6 luồng chuẩn:

- M13-F01 Ghi khiếu nại
- M13-F02 Đền bù bằng tiền
- M13-F03 Theo dõi xử lý
- M13-F04 Danh sách và tìm kiếm khiếu nại

### MOD-14 Thông báo tự động

Đặc tả chi tiết ở `modules/MOD-14_thong-bao-tu-dong/` (bản 0.16 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 3 (Vệ tinh, mục 3.1 của hợp đồng); phạm vi dữ liệu có phần chung, có phần theo khách sạn; phụ thuộc [MOD-02, MOD-03, MOD-06, MOD-11]; đợt xây dựng 5. Gồm 6 chức năng, 115 quy tắc nghiệp vụ, 182 điều kiện nghiệm thu, 53 điểm mở (33 còn mở), 18 luồng chuẩn:

- M14-F01 Mẫu thông báo
- M14-F02 Quy tắc thông báo
- M14-F03 Cấu hình nhà cung cấp
- M14-F04 Gửi thông báo và nhật ký gửi
- M14-F05 Tác vụ theo lịch và nhắc
- M14-F06 Cảnh báo vận hành nội bộ

### MOD-15 Báo cáo và Dashboard

Đặc tả chi tiết ở `modules/MOD-15_bao-cao-dashboard/` (bản 0.21 của file), theo chuẩn `02_chuan-md.md` và hợp đồng `03_luong-xuyen-module.md`. Tầng 4 (Tổng hợp, mục 3.1 của hợp đồng); phạm vi dữ liệu theo khách sạn đã chọn; phụ thuộc [MOD-01, MOD-02, MOD-03, MOD-06, MOD-07, MOD-08, MOD-09, MOD-11, MOD-12]; đợt xây dựng 5. Gồm 19 chức năng, 160 quy tắc nghiệp vụ, 254 điều kiện nghiệm thu, 59 điểm mở (17 còn mở), 3 luồng chuẩn:

- M15-F01 Công suất phòng (Occupancy)
- M15-F02 ADR (giá phòng bình quân thực thu)
- M15-F03 RevPAR (doanh thu trên phòng khả dụng)
- M15-F04 Doanh thu theo nhóm dịch vụ
- M15-F05 Sổ công nợ đang mở (Guest Ledger, tiền cọc nhận trước và City Ledger)
- M15-F06 Danh sách khách đến và đi (Arrival và Departure)
- M15-F07 Báo cáo nhanh cuối ngày của quản lý (Daily Flash)
- M15-F08 Báo cáo Night Audit
- M15-F09 Tồn kho
- M15-F10 Dashboard của quản lý khách sạn
- M15-F11 Đối chiếu doanh thu và hoá đơn
- M15-F12 Báo cáo kiểm soát nội bộ
- M15-F13 Doanh thu và số đêm theo nhóm nguồn khách và đối tác
- M15-F14 Khách theo quốc tịch và hạng khách
- M15-F15 Tỷ lệ huỷ và NoShow
- M15-F16 Số đêm lưu trú trung bình và số khách
- M15-F17 Danh sách dịch vụ sử dụng
- M15-F18 Báo cáo thanh toán của khách
- M15-F19 Báo cáo theo đơn

### MOD-16 Kết nối kênh bán (Hotel Link), giai đoạn 2

Đặc tả nháp ở `modules/MOD-16_ket-noi-kenh-ban/` (bản 0.16), người dùng đã đồng ý thêm vào giai đoạn 2 (D50, D51, D52). Tầng 3 (Vệ tinh). Bật hoặc tắt theo từng khách sạn bằng cấu hình ở MOD-02; tắt thì không chạy gì và ẩn mọi màn hình. Các module khác không biết MOD-16 tồn tại: MOD-16 chỉ lắng nghe sự kiện đã có, ghi vào bảng thay đổi riêng rồi một job đẩy phòng trống, giá và Stop Sell lên Hotel Link; job kéo đơn mới, sửa, huỷ về và áp vào đơn đặt phòng bằng lệnh CMD-08 của MOD-06. Mọi điều chưa biết về giao diện lập trình của Hotel Link ghi ở điểm mở và mục 14 của hợp đồng (HL-1 đến HL-8). Phạm vi bản đầu, điều hoãn và việc module khác phải sửa nằm trong `00_index.md` và `09_truy-vet.md` của module.

- M16-F01 Cấu hình kết nối kênh
- M16-F02 Ánh xạ loại phòng, gói giá và nguồn đặt phòng
- M16-F03 Đóng bán (Stop Sell)
- M16-F04 Hàng đợi thay đổi đi và job đẩy lên kênh
- M16-F05 Đồng bộ thủ công lên kênh
- M16-F06 Nhận đơn từ kênh
- M16-F07 Áp đơn kênh vào đặt phòng và danh sách Cần xử lý
- M16-F08 Theo dõi, nhật ký và đối soát

## 4. Chương yêu cầu xuyên suốt (không phải module)

Mười nhóm yêu cầu áp dụng cho mọi module, nên viết thành chương riêng của SRS:

1. Giao diện với core (mục 5.1): phần xác thực, phân quyền theo chức năng và nhật ký do core của người dùng đảm nhiệm.
2. Nguyên tắc thiết kế (`M0_TongQuan.md` mục 2): sổ cái chỉ ghi thêm; chốt giá tại thời điểm phát sinh; không tạo dữ liệu giả để né quan hệ đúng; phân loại bằng dữ liệu cấu hình thay vì hằng số trong code; tính ra thay vì lưu khi có thể; giữ tối giản; không xoá cứng dữ liệu đã có lịch sử.
3. Bảo mật (`M11_BaoMat.md`): chặn truy cập chéo khách sạn ở tầng dữ liệu bằng quy tắc ngữ cảnh khách sạn (QĐ #15, mục 5.2), mã hoá số giấy tờ (QĐ #14), nhật ký trước và sau khi sửa cho `Transaction`, `Service`, `ReservationRoomPrice` (QĐ #17). Nhật ký của core không xoá và không che được (D32); ẩn danh hoá chỉ che dữ liệu trong bảng nghiệp vụ, ngoại lệ pháp lý chờ pháp chế (GAP-23). Các quy định đăng nhập (QĐ #13, #18, #19, #21) phụ thuộc core. M11 ghi review ở mức thiết kế, chưa phải kiểm tra mã.
4. Pháp lý và tuân thủ (`M12_PhapLyTuanThu.md`): hoá đơn điện tử, khai báo lưu trú, bảo vệ dữ liệu cá nhân (Nghị định 13/2023/NĐ-CP), thuế GTGT, lưu trữ chứng từ. Số hiệu văn bản pháp luật do SRS cũ tự ghi và cần luật sư hoặc kế toán thuế xác nhận.
5. Kế toán (`M10_KeToanTaiChinh.md`): ghi nhận doanh thu theo đêm phát sinh, cắt kỳ theo ngày kinh doanh, công thức thuế và phí, làm tròn.
6. Hạ tầng và vận hành (`M13_HaTangDevOps.md`; QĐ #20, #22): sao lưu hằng ngày và nhật ký giao dịch 15 phút một lần (RPO tối đa 15 phút), môi trường Staging riêng, kiến trúc một khối với một cơ sở dữ liệu SQL Server là đủ. Chưa chốt: quy mô (số khách sạn, số phòng, số người dùng đồng thời), RTO, cách chuyển đổi một lần hay chạy song song, cảnh báo khi Night Audit lỗi hoặc tồn kho âm bất thường.
7. Kiểm thử và nghiệm thu (`M15_QA_KeHoachKiemThu.md`): 10 test case, trong đó số 1 và số 4 bắt buộc chạy trước mỗi lần phát hành; quy tắc kiểm tra dữ liệu (`M9_QuyTacValidate.md`): 58 quy tắc phân loại chặn cứng, cảnh báo mềm, xác nhận trước.
8. Khởi tạo khách sạn mới (`M16_OnboardingHotelMoi.md`): dữ liệu khởi tạo dùng chung và 15 bước cấu hình theo thứ tự bắt buộc.
9. Đối chiếu chuẩn quốc tế (`M8_ChuanQuocTe_SoSanh.md`): 14 mục so với các hệ PMS lớn, làm cơ sở giải thích điểm khác biệt có chủ đích.
10. Ngữ cảnh khách sạn (mục 5.2): mỗi chức năng làm việc trên một khách sạn đã chọn, trừ danh mục dùng chung; báo cáo chọn từng khách sạn một lần để xem (D21).

Dữ liệu cũ không chuyển sang: đã chốt tạo hệ thống với cơ sở dữ liệu trắng (QĐ #35), nên `M17_MappingDuLieuCuMoi.md` chỉ giữ để tham khảo, không đưa vào yêu cầu.

## 5. Giao diện với core và ngữ cảnh khách sạn

### 5.1 Giao diện với core

Người dùng đã xác nhận (2026-11-14) rằng core theo chuẩn mô hình identity kết hợp với phân quyền theo chức năng, và việc cho một vai trò dùng được nút nào là cấu hình dễ trong core. Vì vậy SRS tập trung vào chức năng và nút của từng module, không viết cơ chế phân quyền (D12). Mỗi chức năng liệt kê các hành động theo nút kèm mã hành động để core cấu hình quyền sau (quy ước mã ở `02_chuan-md.md` mục 7).

| # | Hệ thống khách sạn cần từ core | Trạng thái | Nguồn trong SRS cũ |
|---|---|---|---|
| 1 | Đăng nhập; token ngắn hạn kèm refresh token; khoá tạm 15 phút sau 5 lần sai; băm mật khẩu; chỉ quản trị viên đặt lại mật khẩu | Core đảm nhiệm; thông số là cấu hình của core | QĐ #13, #18, #19, #21 |
| 2 | Kiểm tra quyền theo chức năng và nút | Core đảm nhiệm; gán quyền cấu hình sau | `AuthorizePermission` trong mã cũ |
| 3 | Gán vai trò theo từng khách sạn; quyền riêng theo khách sạn | Bỏ qua: luồng phẳng, mọi người dùng có mọi quyền ở giai đoạn này, phân quyền làm sau (D12) | QĐ #16 |
| 4 | Lọc dữ liệu theo khách sạn | SRS tự định nghĩa bằng quy tắc ngữ cảnh khách sạn ở mục 5.2 (D13) | QĐ #15 |
| 5 | Mã người dùng để ghi người tạo và người sửa trên mọi bảng | Core đảm nhiệm | `CreatedUser`, `UpdatedUser` |
| 6 | Nhật ký thao tác và nhật ký trước/sau khi sửa | Core đảm nhiệm (D14), nhật ký không xoá và không che được (D32); SRS chỉ chỉ định đối tượng cần nhật ký trước/sau: `Transaction`, `Service` (giá, thuế, phí dịch vụ), `ReservationRoomPrice` | QĐ #17 |

Lộ trình cũ ghi phân quyền phải có từ Giai đoạn 1, vì thiếu thì không ai đăng nhập được (`LO_TRINH_TRIEN_KHAI.md`). Điều đó nay là điều kiện: core phải sẵn sàng trước khi chạy các module của SRS này.

### 5.2 Quy tắc ngữ cảnh khách sạn (D13)

Hệ thống phục vụ một công ty có nhiều khách sạn trên cùng một cơ sở dữ liệu (QĐ #1), nhưng người dùng thiết kế mỗi chức năng chỉ xử lý một khách sạn tại một thời điểm. Khi vào một chức năng riêng theo khách sạn, người dùng chọn khách sạn; đã chọn thì không sửa lại trong chức năng đó, muốn đổi phải thoát ra và vào lại. Mọi bản ghi tạo ra mang mã khách sạn (`HotelId`) của khách sạn đã chọn, và mã này không đổi sau khi tạo; chọn sai khách sạn thì không sửa được `HotelId` của bản ghi (người dùng xác nhận 2026-11-14). Danh sách khách sạn để chọn lấy từ MOD-02. Mọi truy vấn và API của chức năng riêng theo khách sạn phải lọc theo khách sạn đã chọn; yêu cầu mang mã bản ghi thuộc khách sạn khác phải bị từ chối ở backend, không chỉ ẩn nút (test M15 số 4).

Phạm vi dữ liệu của từng module:

| Phạm vi | Module |
|---|---|
| Dùng chung, không chọn khách sạn | MOD-01 Danh mục dùng chung (bảy danh mục dùng chung, D75, D79) |
| Theo khách sạn đã chọn | MOD-02 (trừ chính danh sách khách sạn), MOD-03 (hồ sơ khách, đối tác, nhóm nguồn khách và đồng ý nhận thông báo tách theo khách sạn, D75; tìm và sao chép khách sang khách sạn khác theo D76, D77), MOD-04, MOD-05, MOD-06, MOD-07, MOD-08, MOD-09, MOD-10, MOD-11, MOD-12, MOD-13, MOD-15 (báo cáo chọn từng khách sạn một lần để xem, đổi được khách sạn trong bộ lọc, D21) |
| Chung hoặc riêng | MOD-14: mẫu thông báo có `HotelId` cho phép trống; trống là mẫu chung, có giá trị là mẫu riêng của khách sạn |

Ngoại lệ: báo cáo chỉ đọc dữ liệu và không ghi `HotelId`, nên người dùng được chọn và đổi khách sạn trong bộ lọc báo cáo, nhưng mỗi lần xem chỉ một khách sạn; không có báo cáo tổng hợp nhiều khách sạn (D21).

## 6. Danh mục Hình thức thanh toán (kết quả review và quyết định)

Người dùng đồng ý bỏ danh mục thanh toán riêng nhưng yêu cầu kiểm cách làm; sau khi xem kết quả review, người dùng chọn giữ một bảng danh mục cho trường "Hình thức thanh toán dự kiến" của đơn (D15). Kết quả review nêu lại để SRS giữ đúng nghĩa của hai khái niệm.

Danh mục `Payment` cũ chỉ là danh sách mã và tên (`Code` tối đa 50 ký tự trong bảng dữ liệu, `Name` tối đa 200, `Status`, bốn cột người tạo và người sửa). Nó không tham gia ghi tiền: tiền thanh toán luôn được ghi bằng `Transaction` với `Service` thuộc nhóm thanh toán (BP-18). Chỗ duy nhất dùng `Payment` là trường `Reservation.PaymentId`; form tạo đơn cũ bắt buộc chọn trường này. Trong lớp dữ liệu và lớp dịch vụ của bản cũ, trường này chỉ được gán khi tạo và sửa đơn, không thấy nơi nào dùng nó để quyết định logic (mình chưa tìm trong code báo cáo `5.ReportView`). Thiết kế cũ cũng chốt đây là trường tham khảo (`11_THIET_KE_LAI_PHAN_LOAI_DICH_VU.md` điểm 4), nhưng bảng `Reservation` trong từ điển dữ liệu cuối đã bỏ nó; quyết định D15 khôi phục trường này.

Quyết định áp dụng (D15): SRS có hai khái niệm tách biệt, đặt tên khác nhau để tránh nhầm. "Hình thức thanh toán" là nhãn tham khảo trên đơn, lấy từ danh mục dùng chung ở MOD-01 (chức năng F07), không điều khiển logic. Khi tạo đơn, người dùng bắt buộc chọn một hình thức thanh toán từ danh mục này (người dùng xác nhận 2026-11-14). "Phương thức thanh toán" là `Service` thuộc `ServiceType` loại Payment dùng khi ghi tiền (MOD-02, MOD-08). Hai danh sách do quản trị viên duy trì riêng nên có thể lệch nhau; SRS chấp nhận vì người dùng chọn cách này. Bản cũ còn bảng `ReservationPayment` (thêm cột `Note`) không có màn hình hay controller; SRS bỏ bảng này.

Bản cũ có hai sai khác với chuẩn của các danh mục khác: thêm và sửa `Payment` không kiểm tra trùng mã hay tên, và xoá là xoá cứng, không kiểm tra có đơn nào đang tham chiếu (`IPaymentService`); giao diện cho nhập mã tới 100 ký tự trong khi bảng chỉ cho 50. SRS mới áp khuôn chuẩn của MOD-01 (trùng bị chặn, có tham chiếu thì chỉ được ngừng sử dụng, mã tối đa 50).

## 7. Đã chốt và còn mở

Đã chốt (chi tiết trong `SRS/_session/DECISIONS.md`):

| Mã | Nội dung |
|---|---|
| D6 | 15 module MOD-01 đến MOD-15 |
| D7 | Tài khoản và phân quyền do core của người dùng đảm nhiệm, không thuộc SRS |
| D9 | Mức đặc tả: đầy đủ cho MOD-07 và MOD-10, mức cao cho MOD-09 và MOD-13, đầy đủ cho phần còn lại |
| D10, D16 | Thêm MOD-05 Sơ đồ phòng và buồng phòng, làm cả hai kiểu xem: Lịch phòng (A) và Bảng phòng theo tầng (B) |
| D12 | SRS đi sâu vào chức năng và nút; phân quyền cấu hình sau trong core, giai đoạn này luồng phẳng, không có vai trò theo khách sạn |
| D13 | Mỗi chức năng một khách sạn tại một thời điểm, chọn rồi không đổi, trừ danh mục dùng chung; chọn sai khách sạn thì không sửa được `HotelId` của bản ghi |
| D14 | Core có nhật ký thao tác và nhật ký trước/sau khi sửa |
| D15 | Giữ danh mục Hình thức thanh toán (dùng chung, ở MOD-01); khi tạo đơn bắt buộc chọn theo danh mục này |
| D17 | Cả 15 module thuộc Giai đoạn 1 |
| D18 | Đầu vào của BMAD-lite là chính thư mục SRS này, nên tài liệu phải tự chứa; viết theo chuẩn md chung để AI hiểu và core phân giải (D20) |
| D19 | Quy ước mặc định: mã theo module, tên file tiếng Việt không dấu, ghi tiếng Việt giữ thuật ngữ tiếng Anh (cần xác nhận); đã chỉnh theo D20 |
| D20 | Chuẩn md chung cho AI và core phân giải: `02_chuan-md.md`; kiểm tra tự động bằng `_session/tools/lint-srs.js` |
| D21 | Báo cáo xem từng khách sạn một lần (chọn và đổi được khách sạn trong bộ lọc); bỏ báo cáo tổng hợp nhiều khách sạn |
| D22 | Khuôn module giữ đầy đủ: mỗi chức năng tự chứa, không gom thành khuôn chung |
| D23 | Hợp đồng luồng xuyên module viết trước các module, review bằng năm vai trò; module bám hợp đồng và ghi `contract` ở YAML |
| D26 | Chỗ hở của hợp đồng luồng do AI chốt theo ủy quyền của người dùng (vai trò BA kiêm chuyên gia phần mềm khách sạn); năm chỗ về thuế và pháp lý chờ chuyên gia |
| D27, D28 | SRS trung lập công nghệ; một múi giờ cố định UTC+7, không có cột múi giờ của khách sạn |
| D29 | 15 module viết xong bản đầu; `used_by` bằng đảo ngược của `depends_on` ở mọi module |
| D30 | Giờ chuẩn nhận và trả phòng (CF-07) và ngưỡng chênh lệch ca (CF-05) cấu hình theo từng khách sạn, không có giá trị mặc định |
| D31 | Quy mô: một khách sạn vài trăm phòng, một đơn đến 100 phòng-đơn; mọi danh sách phân trang ở máy chủ; thao tác theo lô; không có form riêng cho đơn đoàn |
| D32 | Nhật ký của core bất biến (không xoá, không che); đền bù chỉ ghi tới số khách còn nợ của bill chịu ghi, phần vượt xử lý ngoài hệ thống (cách hiểu theo hợp đồng bản 0.4.0, người dùng đang xác nhận lại) |
| D33 | Check-out, Huỷ, NoShow và trạng thái cuối của đơn đòi mọi bill (một trang của một Folio) bằng 0; đơn hoàn tất theo DC-16; phí huỷ là dịch vụ thường do người dùng nhập số tiền |
| D34 | Các quyết định vận hành sau review chéo do AI chốt theo ủy quyền D26, áp cùng D31 đến D33 trong một đợt hợp đồng bản 0.4.0 |
| D35 | Hoá đơn điện tử lập bằng cách chọn bill của đơn hoàn tất, không chọn giao dịch lẻ, không lập sớm |
| D36 | Trang (bill) do người ghi chọn trong giới hạn CF-08; không sinh theo số khách và không gắn với khách |
| D37 | Mỗi bill có thông tin khách nhập tay để in Phiếu thanh toán Folio (`FolioPageInfo`), điền sẵn ô người mua khi lập hoá đơn |

Đã chốt 2026-11-14 theo ủy quyền của người dùng (D26, D27): SRS không ghi phiên bản framework; ghi dữ kiện `package.json` của `2.FE_19` là Angular 19.0.0 (không có bản 16 trong `Source/`); SRS trung lập công nghệ, chỉ đòi cơ sở dữ liệu quan hệ có giao dịch và khoá hàng cho các luồng ở `03_luong-xuyen-module.md` mục 7; quy ước D19 (đã chỉnh theo D20) giữ nguyên. Các chỗ hở của hợp đồng luồng đã chốt ở D26; năm chỗ về thuế và pháp lý chờ chuyên gia xác nhận trước khi chạy thật.

Đã chốt 2026-11-17 (D30 đến D37, hợp đồng và 15 module bản 0.4.0): giờ chuẩn nhận và trả theo khách sạn; quy mô vài trăm phòng và đơn đến 100 phòng-đơn; nhật ký core bất biến; bill và đơn hoàn tất; phí huỷ là dịch vụ thường; hoá đơn lập theo bill; thông tin khách nhập tay của bill. Phần đền bù của D32 đã áp theo cách hiểu của hợp đồng bản 0.4.0 và đang chờ người dùng xác nhận lại; D34 và các điểm vận hành do AI chốt theo ủy quyền, người dùng xem và bổ sung.

Đã đóng 2026-11-14: báo cáo xem từng khách sạn một lần (D21); hình thức thanh toán bắt buộc chọn khi tạo đơn (D15); core không quy định định dạng riêng (D20); khuôn module giữ đầy đủ từng chức năng (D22).

## 8. Cần bạn kiểm tra

- Cột "Tác nhân chính" ở mục 2 là đề xuất của người lập, suy từ cột "Ai xem" của `M18` và `M14`; nguồn không có bảng tác nhân theo module.
- Thứ tự xây dựng ở mục 2 suy từ phụ thuộc giữa các module, không phải ước lượng thời gian.
- Mục 3 chỉ là mô tả cấp danh sách: tên chức năng lấy từ bảng chức năng của từng file module, số liệu do script đếm; nội dung chi tiết nằm ở 15 file trong `modules/` (đã viết đủ, qua `lint-srs.js` và `check-deps.js`; chưa người dùng duyệt từng module).
- "Có code bản cũ" dựa trên tên controller và route frontend; mình chỉ mở mã của `PaymentController`, `RoomPlanController` và màn hình sơ đồ phòng.
- Mô tả màn Sơ đồ phòng bản cũ ở MOD-05 đọc từ mã giao diện (`room-plan.component.html`) và `RoomPlanDTO`; mình chưa chạy ứng dụng nên chưa xem được màn hình thực tế. Kiểu B (Bảng phòng) là thiết kế mới của người lập, không có trong SRS cũ.
- Chức năng của MOD-07, MOD-10 và MOD-13 là đề xuất của người lập; chỉ phần quyết định và cột dữ liệu lấy từ nguồn.
- Bảng phạm vi dữ liệu ở mục 5.2 suy từ từ điển dữ liệu cũ (bảng có hoặc không có `HotelId`) và quyết định D13. MOD-09, MOD-10, MOD-11, MOD-12 xếp "theo khách sạn" dựa trên tài liệu cũ, mình chưa đối chiếu từng bảng.
- Mình chưa tổng hợp toàn bộ điểm `[LỆCH]` và `[CẦN XÁC NHẬN]` của SRS cũ; mục "Điểm cần chốt" chỉ nêu điểm ảnh hưởng trực tiếp tới việc chia module. Danh sách đầy đủ nằm cuối từng bản tóm lược trong `SRS/_session/sources/`.
- Mình chưa đọc file thiết kế `11_THIET_KE_LAI_PHAN_LOAI_DICH_VU.md` ngoài đoạn về thanh toán, và chưa đọc các file md khác ở gốc `Source/_session/` cùng `fe_review/`.
