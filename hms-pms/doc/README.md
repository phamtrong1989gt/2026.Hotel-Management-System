# docs/: bộ SRS PT.Hotel

Bộ SRS mới cho phần mềm quản lý khách sạn PT.Hotel, viết bằng markdown theo chuẩn chung để AI và core đọc không sót ý. Thư mục này tự chứa: không cần đọc `Source/` để hiểu nội dung.

Phiên bản: hợp đồng luồng xuyên module ở bản 0.4.47 (`03_luong-xuyen-module.md`, chốt đợt sửa ngày 2026-11-17); 15 file module khai `contract: SRS-FLOWS@0.4.0`. Cập nhật 2026-11-17. Trạng thái: bản nháp; 15 module đã đặc tả và qua kiểm tra tự động; chưa người dùng duyệt từng module.

## Số liệu tổng

Đếm lại bằng script từ chính 15 file module ngày 2026-11-17, sau khi hợp đồng lên 0.4.16 (chức năng theo tiêu đề `###` ở mục 4 của file; BR, AC, OQ theo mã khác nhau ở cột Mã của các bảng định nghĩa; LF theo dòng `Luồng LF-Mxx-nn:`). Kết quả khớp với số `lint-srs.js` in cho từng file.

| Hạng mục | Số lượng |
|---|---|
| Module | 15 |
| Chức năng (`Mxx-Fnn`) | 127 |
| Quy tắc nghiệp vụ (`BR`) | 1977 |
| Điều kiện nghiệm thu (`AC`) | 3097 |
| Điểm mở (`OQ`) | 710 (còn mở 283, đã đóng 421, đã trả lời 6) |
| Luồng chuẩn của module (`LF`) | 101 |
| Tổng số dòng của 15 file module (số ký tự xuống dòng, như `wc -l`) | 21030 |
| Mã hành động trong phụ lục `04_phu-luc-ma-hanh-dong.md` | 485 |

## Thứ tự đọc

| Thứ tự | File | Nội dung |
|---|---|---|
| 1 | `00_danh-sach-module.md` | Danh sách 15 module và chức năng của từng module, tầng, phụ thuộc, đợt xây dựng, số liệu từng module, giao diện với core, ngữ cảnh khách sạn, các quyết định đã chốt; con trỏ tới từng file module |
| 2 | `01_tong-quan-va-quy-uoc.md` | Phạm vi, giả định, nguyên tắc thiết kế, bảng thuật ngữ (đọc mục 6 trước khi đọc hợp đồng: bill, đơn hoàn tất, lô, giờ thực, người thứ hai duyệt và các thuật ngữ khác dùng khắp 15 module) |
| 3 | `02_chuan-md.md` | Chuẩn viết module: khung, bảng, quy ước mã, danh sách kiểm tra, bố cục thư mục nhiều file (mục 11) |
| 4 | `03_luong-xuyen-module.md` | Hợp đồng luồng xuyên module: dữ liệu và quyền ghi, dữ liệu chung (kể cả bill, đơn hoàn tất, nơi ghi tiền mặc định), tầng, khung nhìn, lệnh, cổng chặn, luồng, máy trạng thái, sự kiện, giao dịch và khoá, bất biến, quy tắc nâng cấp mềm, chỗ hở đã chốt, cấu hình, hành động nhạy cảm, nhật ký thay đổi, việc còn chờ bên ngoài |
| 5 | `modules/MOD-01_*/` đến `modules/MOD-15_*/` | Đặc tả từng module, mỗi module là một thư mục nhiều file nhỏ (chuẩn md mục 11): đọc `00_index.md` của module trước, rồi chỉ đọc file chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`; mục lục ở bảng dưới |
| 6 | `04_phu-luc-ma-hanh-dong.md` | Phụ lục mã hành động: 485 mã `Mxx-Fnn-ĐỘNG_TỪ` của 15 module, do công cụ `SRS/_session/tools/gen-action-appendix.js` sinh từ các bảng Hành động của file module (không sửa tay, chạy lại sau mỗi lần sửa module); core dùng để cấu hình quyền theo nút |
| 7 | `05_de-xuat-giai-doan-2.md` | Đề xuất nâng cao chức năng cho giai đoạn 2, người dùng đã đồng ý ghi lại; chưa phải đặc tả và không đổi hành vi đã đặc tả ở giai đoạn 1 |
| 8 | `06_ke-hoach-code/` | Kế hoạch code cho BMAD: `00_README-ke-hoach.md` (đọc trước), `01_kien-truc-va-quy-uoc-ky-thuat.md`, `02_lo-trinh-theo-dot.md`, `modules/MOD-xx_ke-hoach.md` (mô hình dữ liệu, lệnh và API đề xuất, màn hình, danh sách story, kiểm thử khó, điểm mở chặn, thứ tự cài); 989 story, giả định .NET 10 và Angular 21 trở lên (D95) | Khi nạp SRS vào BMAD để sinh kiến trúc, epic và story |

## Mục lục module

Tầng theo mục 3.1 của hợp đồng; đợt xây dựng theo mục 2 của `00_danh-sach-module.md` (theo phụ thuộc, không theo thời gian).

| Mã | File | Module | Tầng | Đợt | Chức năng | BR | AC | OQ |
|---|---|---|---|---|---|---|---|---|
| MOD-01 | `modules/MOD-01_danh-muc-dung-chung/` | Danh mục dùng chung | 1 | 1 | 7 (M01-F01 đến M01-F07) | 56 | 74 | 17 (7 mở) |
| MOD-02 | `modules/MOD-02_cau-hinh-khach-san/` | Cấu hình khách sạn và danh mục bán | 1 | 1 | 16 (M02-F01 đến M02-F16) | 174 | 255 | 56 (20 mở) |
| MOD-03 | `modules/MOD-03_khach-hang-doi-tac/` | Khách hàng và đối tác | 1 | 2 | 7 (M03-F01 đến M03-F05, M03-F07, M03-F08; mã M03-F06 đã bỏ, D90) | 171 | 190 | 55 (26 mở) |
| MOD-04 | `modules/MOD-04_bang-gia/` | Bảng giá | 1 | 2 | 3 (M04-F01 đến M04-F03) | 94 | 117 | 24 (11 mở) |
| MOD-05 | `modules/MOD-05_so-do-phong/` | Sơ đồ phòng và buồng phòng | 3 | 3 | 4 (M05-F01 đến M05-F04) | 111 | 160 | 41 (18 mở) |
| MOD-06 | `modules/MOD-06_dat-phong-luu-tru/` | Đặt phòng và lưu trú | 2 | 3 | 15 (M06-F01 đến M06-F15) | 235 | 445 | 81 (28 mở) |
| MOD-07 | `modules/MOD-07_khai-bao-luu-tru/` | Khai báo lưu trú | 3 | 3 | 7 (M07-F01 đến M07-F07) | 100 | 141 | 38 (19 mở) |
| MOD-08 | `modules/MOD-08_giao-dich-folio/` | Giao dịch, Folio và thanh toán | 2 | 3 | 11 (M08-F01 đến M08-F11) | 227 | 396 | 78 (25 mở) |
| MOD-09 | `modules/MOD-09_hoa-don-dien-tu/` | Hoá đơn điện tử | 3 | 5 | 6 (M09-F01 đến M09-F06) | 155 | 256 | 70 (47 mở) |
| MOD-10 | `modules/MOD-10_ca-lam-viec/` | Ca làm việc | 3 | 4 | 9 (M10-F01 đến M10-F09) | 115 | 161 | 46 (8 mở) |
| MOD-11 | `modules/MOD-11_dong-ngay/` | Đóng ngày (Night Audit) | 1 | 2 | 6 (M11-F01 đến M11-F06) | 107 | 206 | 32 (11 mở) |
| MOD-12 | `modules/MOD-12_kho-toi-thieu/` | Kho tối thiểu | 3 | 4 | 7 (M12-F01 đến M12-F07) | 89 | 168 | 31 (9 mở) |
| MOD-13 | `modules/MOD-13_khieu-nai-den-bu/` | Khiếu nại và đền bù | 3 | 4 | 4 (M13-F01 đến M13-F04) | 68 | 92 | 29 (4 mở) |
| MOD-14 | `modules/MOD-14_thong-bao-tu-dong/` | Thông báo tự động | 3 | 5 | 6 (M14-F01 đến M14-F06) | 115 | 182 | 53 (33 mở) |
| MOD-15 | `modules/MOD-15_bao-cao-dashboard/` | Báo cáo và Dashboard | 4 | 5 | 19 (M15-F01 đến M15-F19) | 160 | 254 | 59 (17 mở) |
| Tổng | - | - | - | - | 127 | 1977 | 3097 | 710 (283 mở) |
| MOD-16 (giai đoạn 2, không cộng vào tổng) | `modules/MOD-16_ket-noi-kenh-ban/` | Kết nối kênh bán (Hotel Link) | 3 | - | 8 (M16-F01 đến M16-F08) | 160 | 167 | 59 (44 mở) |

## Cách một tác tử lập trình nên dùng

1. Đọc hợp đồng luồng một lần để nắm tầng, khung nhìn, lệnh, cổng chặn và các bất biến.
2. Với mỗi module cần làm: đọc đúng một file `modules/MOD-xx_*.md`. Mỗi chức năng trong đó đọc riêng được; kèm mục 3 (quy tắc chung) và mục 7 (điều kiện nghiệm thu) của chính file đó.
3. Mã `XF`, `SM`, `EV`, `TX`, `INV`, `GATE`, `VW`, `CMD`, `CF`, `DC`, `GAP`, `CR`, `EP` trong file module trỏ về hợp đồng luồng; mã `BR`, `AC`, `OQ`, `LF`, `Mxx-Fnn` chỉ có nghĩa trong file module chứa nó. Nhắc module khác chỉ bằng mã `MOD-xx`.
4. Điểm còn chưa chắc nằm ở mục 8 của file module (mã `OQ`, trạng thái `mở` hoặc `đã đóng`), ở mục 10 của hợp đồng (`GAP`, trạng thái `đã chốt, chờ chuyên gia`) và ở mục 14 của hợp đồng (việc chờ kế toán thuế, pháp chế và core).
5. Số dư, Check-out, Huỷ, NoShow, trạng thái cuối của đơn và lập hoá đơn đều tính theo bill (một trang của một Folio) và theo đơn hoàn tất, không theo tổng Folio; định nghĩa ở mục 2.2 của hợp đồng (DC-15, DC-16) và bảng thuật ngữ mục 6 của `01_tong-quan-va-quy-uoc.md`.
6. Thứ tự xây dựng theo đợt ở mục 2 của `00_danh-sach-module.md`: làm module ở đợt trước trước; MOD-06 và MOD-08 cùng một đợt vì số dư bill quyết định trả phòng.

## Kiểm tra tự động

Chạy ở thư mục gốc dự án (cần Node.js):

- `node SRS/_session/tools/lint-srs.js SRS/docs/modules/<file module>`: kiểm một file module theo chuẩn và theo hợp đồng.
- `node SRS/_session/tools/check-deps.js`: kiểm vòng phụ thuộc và `used_by` của cả 15 module.
- `node SRS/_session/tools/gen-action-appendix.js`: sinh lại `04_phu-luc-ma-hanh-dong.md` từ các bảng Hành động của file module.

Kết quả tại thời điểm cập nhật (2026-11-20, hợp đồng 0.4.47): cả 15 file module giai đoạn 1 và file MOD-16 qua `lint-srs.js` với 0 lỗi và 0 cảnh báo; `check-deps.js` 0 lỗi; phụ lục mã hành động có 485 mã, khớp số tổng ghi trong chính phụ lục.
