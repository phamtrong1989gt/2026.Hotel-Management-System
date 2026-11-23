---
id: PLAN-OVERVIEW
type: plan
title: Tổng quan kế hoạch code PT.Hotel cho BMAD
version: 0.1
status: draft
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---

# Kế hoạch code PT.Hotel: tổng quan và hướng dẫn dùng cho BMAD

- Trạng thái: bản nháp, lập ngày 2026-11-20 theo hợp đồng luồng xuyên module bản 0.4.47 (`03_luong-xuyen-module.md`).
- Người đọc: tác tử BMAD và kỹ sư cài đặt. Họ chỉ có thư mục `SRS/docs/`; mọi mã trong thư mục này (BR, AC, OQ, VW, CMD, EV, TX, GATE, NA, XF, CF, INV, DC) trỏ tới file nằm trong `SRS/docs/`.
- Nguyên tắc: kế hoạch không thay SRS. Kế hoạch lệch với hợp đồng hoặc file module thì hợp đồng và file module thắng. Điều không có trong SRS được ghi là "đề xuất". Thấy lỗi hoặc mâu thuẫn trong SRS thì ghi vào mục 8 của kế hoạch module, không tự sửa SRS.

## 1. Mục đích

Thư mục `06_ke-hoach-code/` đổi SRS (đặc tả nghiệp vụ, viết trung lập công nghệ) thành kế hoạch cài đặt: kiến trúc dùng chung, mô hình dữ liệu cần tạo, lệnh và khung nhìn cần công bố, màn hình, danh sách story theo chức năng, nhóm kiểm thử khó và thứ tự cài. Mỗi file kế hoạch module là đầu vào trực tiếp của epic và story trong BMAD.

## 2. Công nghệ giả định

Các giả định dưới đây do người dùng đồng ý cho bộ kế hoạch này. SRS tự nó trung lập công nghệ (D27) và chỉ đòi cơ sở dữ liệu quan hệ có giao dịch, khoá hàng và giao ít nhất một lần cho sự kiện không đồng bộ (mục 3 của `01_tong-quan-va-quy-uoc.md`, mục 7 của hợp đồng). Điều chưa chắc được ghi thành câu hỏi mở, không tự bổ sung.

| Hạng mục | Giả định | Nguồn trong SRS |
|---|---|---|
| Backend | .NET 10, kiến trúc modular monolith: mỗi `MOD-xx` là một module có ranh giới dữ liệu; giao diện công bố qua khung nhìn `VW`, lệnh `CMD`, sự kiện `EV`, cổng `GATE` | Mục 2.1, 3.1 đến 3.4 của hợp đồng; phiên bản do người dùng chọn 2026-11-20 |
| Frontend | Angular 21 trở lên | Phiên bản do người dùng chọn 2026-11-20; `01_tong-quan-va-quy-uoc.md` mục 3 chỉ ghi phiên bản của hệ thống cũ |
| Cơ sở dữ liệu | Quan hệ, có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho một công ty có nhiều khách sạn; mọi truy vấn kèm `HotelId` | D74, DC-02, INV-05, mục 7 của hợp đồng |
| Core | Đăng nhập, phân quyền theo mã hành động `Mxx-Fnn-ĐỘNG_TỪ` và nhật ký `AuditLog` do core của người dùng cung cấp qua một giao diện (adapter); chưa gắn cách core thực hiện; giai đoạn 1 luồng phẳng, mọi người dùng có mọi quyền (D12) | `00_danh-sach-module.md` mục 5.1, mục 12 và 14 của hợp đồng (CO-1 đến CO-7) |
| Múi giờ và tiền | Một múi giờ UTC+7 cho mọi khách sạn; một đơn vị tiền VND, lưu `decimal(15,2)`, làm tròn về đồng nguyên | D25, D28, DC-11 |

## 3. Cách sao chép và thứ tự đọc

Sao chép cả thư mục `SRS/docs/` (gồm `06_ke-hoach-code/`) vào BMAD, giữ nguyên cấu trúc thư mục để đường dẫn tương đối giữa các file còn đúng. Không cần thư mục nào ngoài `SRS/docs/`; công cụ kiểm tra file SRS nằm ngoài thư mục này và không cần cho việc cài đặt.

| Thứ tự | File | Đọc để | Cách đọc |
|---|---|---|---|
| 1 | `06_ke-hoach-code/00_README-ke-hoach.md` | Biết bộ kế hoạch, giả định, điểm chờ quyết | Đọc trọn |
| 2 | `README.md` | Số liệu tổng, thứ tự đọc của SRS | Đọc trọn |
| 3 | `00_danh-sach-module.md` | 16 module, tầng, đợt xây dựng, phụ thuộc, giao diện với core, ngữ cảnh khách sạn | Đọc mục 1 đến 5 |
| 4 | `01_tong-quan-va-quy-uoc.md` | Phạm vi, giả định, nguyên tắc thiết kế, thuật ngữ | Đọc mục 1 đến 6 |
| 5 | `06_ke-hoach-code/01_kien-truc-va-quy-uoc-ky-thuat.md` | Mẫu kỹ thuật dùng chung cho mọi module | Đọc trọn trước khi cài module đầu tiên |
| 5b | `06_ke-hoach-code/02_lo-trinh-theo-dot.md` | Lộ trình năm đợt cộng đợt 0 nền tảng: số story và điểm từng đợt, đường găng, điểm nghẽn, cổng chất lượng, cách nạp vào BMAD từng đợt | Đọc sau mục 5; dùng để chia epic và sắp thứ tự cài |
| 6 | `03_luong-xuyen-module.md` | Hợp đồng: dữ liệu và quyền ghi, khung nhìn, lệnh, cổng, luồng, máy trạng thái, sự kiện, khoá, bất biến, cấu hình | Rất dài (khoảng 1.650 dòng); đọc mục 1, 2, 3.1 đến 3.4, 7, 8, còn lại tìm theo mã (XF, SM, EV, TX, INV, CF, GAP) |
| 7 | `06_ke-hoach-code/modules/MOD-xx_ke-hoach.md` | Kế hoạch của module đang cài: bảng dữ liệu, lệnh, khung nhìn, màn hình, story, kiểm thử khó, điểm mở | Đọc trọn file của module đang làm |
| 8 | `modules/MOD-xx_*/00_index.md` rồi `01_quy-tac-chung.md`, `05_du-lieu.md`, `06_tich-hop.md` | Phạm vi, quy tắc chung, cấu trúc dữ liệu, tích hợp của module | Đọc trước khi mở file chức năng |
| 9 | `modules/MOD-xx_*/04_Fnn_*.md` và `07_nghiem-thu_Fnn.md` | Màn hình, nút, trường, luồng, quy tắc `BR` và điều kiện nghiệm thu `AC` của chức năng đang làm | Chỉ đọc chức năng của story đang làm |
| 10 | `04_phu-luc-ma-hanh-dong.md` | 485 mã hành động để core cấu hình quyền theo nút | Tra khi làm nút và kiểm quyền |
| 11 | `02_chuan-md.md` mục 7 và 11 | Quy ước mã và bố cục thư mục module | Tra khi cần |
| 12 | `05_de-xuat-giai-doan-2.md` | Đề xuất giai đoạn 2, chưa phải đặc tả | Chỉ để biết, không cài |

## 4. Bản đồ file

| Đường dẫn trong `SRS/docs/` | Nội dung | Vai trò khi cài |
|---|---|---|
| `README.md` | Số liệu tổng, mục lục module, cách một tác tử lập trình dùng SRS | Điểm vào của SRS |
| `00_danh-sach-module.md` | Danh sách module, chức năng, tầng, đợt, số liệu, quyết định đã chốt | Đầu vào PRD và thứ tự epic |
| `01_tong-quan-va-quy-uoc.md` | Phạm vi, nguyên tắc, thuật ngữ | Đầu vào PRD |
| `02_chuan-md.md` | Chuẩn viết file SRS, quy ước mã, bố cục thư mục module | Tra quy ước |
| `03_luong-xuyen-module.md` | Hợp đồng luồng xuyên module (bản 0.4.47) | Nguồn của mọi mẫu kỹ thuật dùng chung |
| `04_phu-luc-ma-hanh-dong.md` | 485 mã hành động của 16 module | Nguồn của quyền theo nút ở giao diện và API |
| `05_de-xuat-giai-doan-2.md` | Đề xuất giai đoạn 2 | Chỉ để biết |
| `06_ke-hoach-code/00_README-ke-hoach.md` | File này | Hướng dẫn dùng bộ kế hoạch |
| `06_ke-hoach-code/01_kien-truc-va-quy-uoc-ky-thuat.md` | Mẫu kỹ thuật dùng chung, quy ước đặt tên, rủi ro xuyên module | Đầu vào kiến trúc |
| `06_ke-hoach-code/02_lo-trinh-theo-dot.md` | Lộ trình theo đợt 0 đến 5, đường găng, rủi ro theo đợt | Đầu vào kế hoạch phát hành và thứ tự epic |
| `06_ke-hoach-code/modules/MOD-xx_ke-hoach.md` | 16 file kế hoạch, mỗi module một file, khuôn 9 mục (tóm tắt, dữ liệu, lệnh, khung nhìn và sự kiện, màn hình, story, kiểm thử khó, điểm mở, thứ tự cài) | Đầu vào epic và story |
| `modules/MOD-xx_<ten>/` | Đặc tả từng module, nhiều file nhỏ | Nguồn nghiệp vụ chi tiết |

Bố cục một thư mục module (mục 11 của `02_chuan-md.md`):

| File | Chứa |
|---|---|
| `00_index.md` | Khối YAML (`version`, `contract`, `depends_on`, `used_by`), tóm tắt, danh sách chức năng, bản đồ file; luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Quy tắc nghiệp vụ chung của module |
| `04_Fnn_<ten>.md` | Một chức năng một file: màn hình, nút, trường, luồng, quy tắc `BR`, bảng Hành động |
| `05_du-lieu.md` | Cấu trúc dữ liệu của module, cột công bố qua `VW` |
| `06_tich-hop.md` | Quan hệ với module khác và với core, tham gia luồng nào |
| `07_nghiem-thu.md` và `07_nghiem-thu_Fnn.md` | Điều kiện nghiệm thu `AC` dạng Cho trước, Khi, Thì |
| `08_diem-mo.md` | Điểm mở `OQ`, trạng thái mở hoặc đã đóng |
| `09_truy-vet.md`, `10_kiem-tra.md` | Truy vết và kiểm tra, dùng khi duyệt |

## 5. Ánh xạ sang sản phẩm BMAD

| Sản phẩm BMAD | Lấy từ | Cách dùng |
|---|---|---|
| Project brief và PRD | `README.md`, `00_danh-sach-module.md`, `01_tong-quan-va-quy-uoc.md` | Mục tiêu, phạm vi không làm, giai đoạn 1 và 2 và danh sách chức năng `Mxx-Fnn`; yêu cầu phi chức năng ở chương 4 của `00_danh-sach-module.md` và các bất biến `INV` của hợp đồng |
| Kiến trúc | `06_ke-hoach-code/01_kien-truc-va-quy-uoc-ky-thuat.md` cùng mục 2, 3, 5, 7, 8, 9 của hợp đồng | Ranh giới module, quyền ghi, khoá giao dịch, sự kiện, cấu hình, quy ước đặt tên |
| Epic | Mỗi `MOD-xx` là một epic: 15 epic giai đoạn 1 và epic MOD-16 giai đoạn 2; thêm một epic nền tảng (đề xuất, mục 17 của file kiến trúc) | Thứ tự epic theo đợt ở bảng bên dưới |
| Story | Mục 6 của mỗi `modules/MOD-xx_ke-hoach.md`, mã `ST-Mxx-Fnn-kk` | Story bám chức năng, tách theo lớp (dữ liệu, lệnh, khung nhìn, sự kiện, giao diện, kiểm thử); kích cỡ S, M, L, XL; XL phải tách thêm |
| Tiêu chí chấp nhận của story | `modules/MOD-xx_*/07_nghiem-thu*.md` | Mỗi `AC` là một ca kiểm thử Cho trước, Khi, Thì; story trỏ dải mã `BR` và `AC` |
| Kế hoạch kiểm thử | Mục 7 của mỗi kế hoạch module và mục 14 của file kiến trúc | Nhóm kiểm thử khó: đồng thời, tiền, khoá, ví dụ số |
| Rủi ro và câu hỏi mở | Mục 8 của mỗi kế hoạch module, `08_diem-mo.md` của module, mục 14 của hợp đồng, mục 7 của file này | Điểm chặn việc cài kèm mặc định đề xuất |

Thứ tự epic theo đợt xây dựng (mục 2 của `00_danh-sach-module.md`; đợt theo phụ thuộc, không theo thời gian):

| Đợt | Module | Ghi chú |
|---|---|---|
| Nền tảng | Epic nền tảng (đề xuất) | Làm trước đợt 1: `CommandRequest`, `EventOutbox`, `EventInbox`, lô, ngữ cảnh khách sạn, giao diện core |
| 1 | MOD-01, rồi MOD-02 | MOD-01 không phụ thuộc module nào; MOD-02 chỉ phụ thuộc MOD-01 |
| 2 | MOD-03, MOD-04, MOD-11 | MOD-03 trước MOD-04; MOD-11 làm trước phần ngày hệ thống (M11-F01) và nhận EV-18, phần Đóng ngày, Mở lại ngày, Sửa ngày hoàn thiện ở đợt 4 |
| 3 | MOD-06 cùng MOD-08, sau đó MOD-05 và MOD-07 | MOD-06 và MOD-08 làm cùng nhau vì số dư bill của MOD-08 quyết định Check-out, Huỷ, NoShow của MOD-06 (DC-15, DC-16) |
| 4 | MOD-10, MOD-12, MOD-13, hoàn thiện MOD-11 | MOD-11 đợi MOD-06, MOD-07, MOD-08, MOD-10, MOD-12 đăng ký kiểm vào GATE-05 và GATE-06 |
| 5 | MOD-09, MOD-14, rồi MOD-15 | MOD-15 đọc VW-15 của MOD-07 và VW-12 của MOD-09 nên làm sau hai module đó |
| Giai đoạn 2 | MOD-16 | Chờ HL-1 đến HL-8; không module nào phụ thuộc MOD-16 |

## 6. Phiên bản

Số chức năng, BR, AC, OQ lấy từ `SRS/docs/README.md` và `00_danh-sach-module.md` (mục 2), đối chiếu lại bằng công cụ đếm ngày 2026-11-20; số mã hành động lấy từ `04_phu-luc-ma-hanh-dong.md`. Cột OQ ghi tổng số điểm mở và số còn mở trong ngoặc.

| Mã | Module | Tầng | Đợt | Phiên bản file | Chức năng | BR | AC | OQ (còn mở) | Mã hành động |
|---|---|---|---|---|---|---|---|---|---|
| MOD-01 | Danh mục dùng chung | 1 Nền | 1 | 0.13.0 | 7 | 56 | 74 | 17 (7) | 29 |
| MOD-02 | Cấu hình khách sạn và danh mục bán | 1 Nền | 1 | 0.26 | 16 | 174 | 255 | 56 (20) | 64 |
| MOD-03 | Khách hàng và đối tác | 1 Nền | 2 | 0.19 | 7 | 171 | 190 | 55 (26) | 20 |
| MOD-04 | Bảng giá | 1 Nền | 2 | 0.14 | 3 | 94 | 117 | 24 (11) | 22 |
| MOD-05 | Sơ đồ phòng và buồng phòng | 3 Vệ tinh | 3 | 0.17 | 4 | 111 | 160 | 41 (18) | 16 |
| MOD-06 | Đặt phòng và lưu trú | 2 Lõi | 3 | 0.26 | 15 | 235 | 445 | 81 (28) | 53 |
| MOD-07 | Khai báo lưu trú | 3 Vệ tinh | 3 | 0.18 | 7 | 100 | 141 | 38 (19) | 17 |
| MOD-08 | Giao dịch, Folio và thanh toán | 2 Lõi | 3 | 0.24 | 11 | 227 | 396 | 78 (25) | 35 |
| MOD-09 | Hoá đơn điện tử | 3 Vệ tinh | 5 | 0.23 | 6 | 155 | 256 | 70 (47) | 35 |
| MOD-10 | Ca làm việc | 3 Vệ tinh | 4 | 0.12 | 9 | 115 | 161 | 46 (8) | 27 |
| MOD-11 | Đóng ngày (Night Audit) | 1 Nền | 2 và 4 | 0.15 | 6 | 107 | 206 | 32 (11) | 11 |
| MOD-12 | Kho tối thiểu | 3 Vệ tinh | 4 | 0.11 | 7 | 89 | 168 | 31 (9) | 15 |
| MOD-13 | Khiếu nại và đền bù | 3 Vệ tinh | 4 | 0.14 | 4 | 68 | 92 | 29 (4) | 14 |
| MOD-14 | Thông báo tự động | 3 Vệ tinh | 5 | 0.16 | 6 | 115 | 182 | 53 (33) | 25 |
| MOD-15 | Báo cáo và Dashboard | 4 Tổng hợp | 5 | 0.21 | 19 | 160 | 254 | 59 (17) | 58 |
| Tổng giai đoạn 1 | 15 module | - | - | - | 127 | 1977 | 3097 | 710 (283) | 441 |
| MOD-16 | Kết nối kênh bán (Hotel Link), giai đoạn 2 | 3 Vệ tinh | - | 0.16 | 8 | 160 | 167 | 59 (44) | 44 |

Phiên bản các tài liệu dùng chung:

| Tài liệu | Phiên bản | Ghi chú |
|---|---|---|
| Hợp đồng `03_luong-xuyen-module.md` | 0.4.47 (2026-11-20), `status: draft` | Số đầu bằng 0: mọi thay đổi số thứ hai là thay đổi phá vỡ (CR-08) |
| Khoá `contract` ở 16 file module | `SRS-FLOWS@0.4.0` | Module chỉ phải đổi khi số thứ hai của hợp đồng đổi (CR-08); nội dung module đã sửa theo mọi bản 0.4.x đến 0.4.47 |
| Khoá `contract` ở 16 file kế hoạch module | `SRS-FLOWS@0.4.47` | Kế hoạch bám đúng bản hợp đồng này; hợp đồng lên bản mới thì rà lại kế hoạch |
| `00_danh-sach-module.md` | 0.4 | Số liệu mục 2 đối chiếu với `README.md` |
| `01_tong-quan-va-quy-uoc.md` | 0.4 | Thuật ngữ ở mục 6 |
| `02_chuan-md.md` | 0.3 | Quy ước mã mục 7, bố cục thư mục mục 11 |
| `04_phu-luc-ma-hanh-dong.md` | 0.1 | Sinh từ bảng Hành động của file module; không sửa tay |
| Kế hoạch code (`PLAN-OVERVIEW`, `PLAN-ARCH`, `PLAN-MOD-xx`) | 0.1 | Bản nháp đầu |

## 7. Điểm cần người dùng quyết còn mở trước khi cài

Mọi điểm dưới đây đã có mặc định đang áp trong module hoặc hợp đồng; kế hoạch module bám mặc định đó. Người dùng trả lời "đồng ý" thì điểm được đóng; đổi mặc định thì story của chức năng liên quan đổi theo. Theo nguyên tắc D85, chỉ các câu về dữ liệu đầu vào hoặc làm kẹt luồng được hỏi người dùng.

### 7.1 Điểm chặn nặng nhất

| Mã | Nội dung | Phần cài bị ảnh hưởng | Mặc định đang áp |
|---|---|---|---|
| ND-1 | `PaymentRef` có bắt buộc khi ghi công nợ đối tác (dịch vụ Receivable không tiền mặt) không, vì công nợ không có mã giao dịch ngân hàng | Cờ `Service.RequirePaymentRef` (MOD-02), CMD-02, GATE-09, CMD-06 (MOD-08) | Hợp đồng giữ bật theo D88, quản trị viên tắt được từng dịch vụ; MOD-08 đề nghị mặc định tắt cho Receivable (OQ-M08-055), chưa áp |
| ND-3 | Ô `HasRealCash` có áp cho huỷ giao dịch tiền mặt thuộc ca đang mở của người khác và cho Huỷ và ghi lại giao dịch tiền mặt của ca đã đóng không | CMD-02, CMD-03, XF-08, XF-22, XF-32, NA-13 (MOD-08, MOD-10) | Không có ô ở cả hai; dòng đảo dấu vào tiền kỳ vọng của ca người huỷ như tiền thật, `HasRealCash` bằng 1 (OQ-M08-056, OQ-M08-059, OQ-M10-034) |
| ND-4 | Phiếu kiểm kê Chờ duyệt mà khách sạn chỉ có một người có mã Duyệt: có cho người lập hoặc người gửi tự Từ chối không | SM-10, CF-21, XF-18 (MOD-12) | Chưa: Duyệt và Từ chối đều cần người thứ hai; khách sạn một người để CF-21 trống (OQ-M12-018) |
| ND-5 | Khoá `ApiUsername` của bộ chuyển đổi hoá đơn FAST có bắt buộc không | DC-21, EP-02 (MOD-09) | `MINVOICE`, `VIETTEL` và `FAST` đều bắt buộc cả `ApiUsername` và `ApiSecret` (OQ-M09-069); xác nhận từng bộ trước khi cài bộ chuyển đổi thật |
| OQ-M07-001 | Lược đồ XML của cổng khai báo lưu trú: tên và thứ tự phần tử, bảng mã quốc tịch và ngày, mã hoá ký tự, giới hạn số khách mỗi file, có cần số phòng và ngày đi không; trường bắt buộc theo loại khách và thị thực (PC-1) | M07-F02 xuất file khai báo; EV-29 `ChangedFields` | Bộ chuyển đổi mặc định chỉ để chạy thử: XML UTF-8, năm phần tử mỗi khách (họ tên, quốc tịch, số giấy tờ, loại giấy tờ, ngày đến), tên phần tử là tên tạm, tối đa 500 hồ sơ mỗi lô; thay bằng bộ chuyển đổi đúng mẫu khi có lược đồ hoặc file mẫu |
| OQ-M02-054 (cùng OQ-M04-021) | Ngưỡng cảnh báo giá bất thường của bảng giá có thành tham số theo khách sạn không | MOD-04 (cảnh báo giá), MOD-02 (tham số vận hành, VW-07), cần mã CF mới ở hợp đồng | Không thêm ở giai đoạn 1: giữ hằng 50,000,000 ở MOD-04; thêm sau bằng cột mới trống được (CR-01) |
| OQ-M09-003 | Công thức thuế phí cần kế toán thuế xác nhận (GAP-17) và mức thuế 0 của hoá đơn: ánh xạ duy nhất theo (`HotelId`, `TaxRate`) nên mức 0 chỉ gán được một trong ba loại `Percent0`, `KCT_KhongChiuThue`, `KKKNT_KhongKeKhai` | M09-F05 ánh xạ mức thuế; `EInvoiceTaxRateMap`; hàm DC-04 | Phần trăm, so `TaxRate` đến 3 chữ số thập phân; mức 0 là `Percent0`; thuế suất dịch vụ chỉ nhận 0, 5, 8, 10 (D92); nếu cần hai loại ở mức 0 thì thêm cột `ServiceId` tuỳ chọn vào bảng ánh xạ, chưa làm |
| HL-1 | Tài liệu API Hotel Link: định dạng truyền tin, xác thực, tên thao tác, môi trường thử | MOD-16, bộ chuyển đổi kênh (EP-21, DC-21) | Đặc tả không viết định dạng truyền tin; lớp giao tiếp tách thành bộ chuyển đổi; theo mã người dùng đã chạy: API v2 dạng JSON qua HTTPS (D82) |
| HL-2 | Đơn về: xác nhận đã nhận, đơn sửa hoặc huỷ gửi toàn bộ hay phần chênh, phiên bản so sánh được không, kéo theo mốc không | XF-35, DC-19, SM-12, INV-30 | Phần mềm tự kéo khi chạy nền hoặc nhân viên bấm Kéo ngay (D53); kênh không cấp phiên bản thì dựng `OrderVersion` từ loại thông báo và băm nội dung chuẩn hoá (D82) |
| HL-3 | Giới hạn tần suất, kích thước một lần đẩy, đẩy toàn bộ hay phần thay đổi, xử lý dữ liệu trùng | XF-34, DC-20, CF-34 | Đẩy giá trị tuyệt đối theo ô lệch, chia lô theo giới hạn bộ chuyển đổi khai, chu kỳ mặc định 5 phút |
| HL-4 | Quy trình chứng nhận PMS, môi trường thử, thủ tục kích hoạt qua đối tác địa phương | XF-37, CF-36 | Chế độ Thử (CF-36) trước khi chạy thật; điều kiện chạy thật ở XF-37 bước 5 |
| HL-5 | "Mã dịch vụ" của Hotel Link là gì | M16-F02 ánh xạ | Không ánh xạ dịch vụ ở bản đầu; thêm bảng ánh xạ khi Hotel Link xác nhận |
| HL-6 | Đối tác địa phương của Hotel Link tại Việt Nam | XF-37 | Người dùng liên hệ; không ghi tên vào tài liệu |
| HL-7 | Danh sách nguồn (OTA) kênh ghi trong đơn và cách lấy qua API | XF-35, CF-38 | Ánh xạ nguồn là tuỳ chọn; thiếu thì dùng nguồn đặt phòng mặc định của kết nối (CF-38) |
| HL-8 | Cách kênh trả giá từng đêm, thuế và tiền kênh thu hộ trong đơn | XF-35, D57, D58, GAP-50 | Giá từng đêm của kênh là giá phòng-đơn (D57); ngoại tệ quy đổi sang VND theo tỷ giá của danh mục quốc tịch (D58); đơn kênh không ghi thanh toán và không lập hoá đơn tự động (GAP-50) |

### 7.2 Mặc định đã áp, người dùng xem

| Mã | Nội dung | Mặc định đang áp |
|---|---|---|
| OQ-M01-007, OQ-M01-008 | Dữ liệu khởi tạo của MOD-01: danh sách quốc tịch, đơn vị tính, hình thức thanh toán, nguồn đặt phòng, hạng khách | Quốc tịch 31 dòng (`VN` cộng 30 quốc tịch thường gặp, mã hai chữ cái, chỉ `VN` có `IsDomestic` true và tiền tệ `VND` tỷ giá 1); đơn vị tính Cái, Chai, Lon, Đêm, Giờ, Phần; hình thức thanh toán Tiền mặt, Chuyển khoản, Thẻ; nguồn đặt phòng Trực tiếp, Điện thoại, Website, OTA; hạng khách Thường, VIP, VVIP; loại khiếu nại và ghi chú nâng cao không có dữ liệu khởi tạo |
| OQ-M11-031 | CF-30 thời hạn Mở lại ngày mặc định 0 giờ | Mở lại ngày tắt cho tới khi quản trị viên nhập số giờ lớn hơn 0 (D93) |
| OQ-M11-032 | NA-03 khách chưa đến nâng thành mức Chặn khi Đóng ngày | Giữ Chặn, không có nút bỏ qua; lễ tân NoShow hàng loạt (XF-26), sửa ngày hoặc Huỷ (D92) |
| OQ-M05-041 | Mở lại ngày có trả phòng đã đặt Dirty ở EV-10 về trạng thái trước không | Không hoàn tác; nhân viên buồng phòng cập nhật tay |
| OQ-M06-064 | Khi tính tiền giờ trả `THIEU_GIA` và CF-46 bật, có cho nhập tay tiền giờ không | Không: Check-out bị chặn kèm thông điệp của VW-08; khớp XF-10 bước 3 |
| OQ-M06-076 đến OQ-M06-081 | Đối tác cá nhân cho khách bỏ đi còn nợ; màn in xác nhận đặt phòng (CF-49); bật tạm giữ ở đơn đã tạo; `StatusChangedAt` sau hoàn tác; ngưỡng điện thoại người đặt; giới hạn Xác nhận đặt phòng | MOD-06 chỉ nhắc thứ tự đổi đối tác; không thêm màn in (MOD-14 in qua mẫu); không bật tạm giữ sau tạo; ghi giờ hoàn tác; cảnh báo mềm cho điện thoại; không giới hạn Xác nhận đặt phòng |
| OQ-M10-044, OQ-M10-045 | Lịch phân ca; sửa ca định nghĩa đã chọn nhầm và hiện ca định nghĩa ở danh sách ca | Không làm ở giai đoạn 1 (D93) |
| OQ-M12-029 | Phiếu chuyển kho nhiều sản phẩm | Giai đoạn 1 mỗi phiếu một sản phẩm; phiếu nhiều dòng cần hợp đồng đổi `StockTransfer` thành đầu phiếu và dòng phiếu |
| OQ-M14-053 | Đơn tạm giữ vẫn có thể nhận thư huỷ (EV-09) và thư đơn đã thay đổi (EV-20) | Chỉ EV-01 bỏ qua đơn tạm giữ; muốn bỏ qua cả hai thì hợp đồng đưa `IsHold` vào payload EV-09 và EV-20 |
| OQ-M15-059 | Báo cáo chưa tách đơn tạm giữ | Đếm như Booked; tách khi cần bằng nhãn đọc `IsHold` của VW-04 |
| OQ-M08-070 | Sai sót của Điều chỉnh sau Check-out và của giảm giá hoặc đền bù ở đơn đã hoàn tất (đảo nhầm thanh toán, ghi thiếu giảm giá hoặc đền bù) | Chưa làm, xử lý ngoài phần mềm (D85) |
| OQ-M03-054 | Form thêm khách có được tạo hồ sơ thứ hai trùng số giấy tờ và quốc tịch không | Không: ba đường tạo khách (form, CMD-04, sao chép hồ sơ) cùng một quy tắc |
| OQ-M07-038 | Hồ sơ Đã khai báo có `ErasureRequestedAt` vẫn tính vào vướng `KHAI_BAO_CO_DU_LIEU` của GATE-06 | Chấp nhận có điều kiện: XF-31 chỉ dùng khi chưa có dữ liệu nghiệp vụ |
| OQ-M02-046 | Xoá phòng và bật lại phòng hàng loạt | Không làm ở giai đoạn 1; bước Xem trước, trần 1000 phòng mỗi lần và chặn mọi dòng sai ngăn việc tạo nhầm |
| OQ-M03-048 đến 050, OQ-M05-032, OQ-M06-057, OQ-M07-033 đến 035, OQ-M08-062, OQ-M13-025 | Số giấy tờ sau D90: lưu và hiện nguyên văn, không che, không mã hoá; phạm vi các màn, file xuất, phiếu in và nhật ký của core | Giữ phạm vi hiện có của từng màn (sơ đồ phòng, file xuất đơn, Phiếu thanh toán Folio không hiện số giấy tờ); nhật ký core ghi nguyên văn như mọi cột (D32, D90); VW-09 và VW-18 giữ cả hai nguồn đọc |
| OQ-M09-068, OQ-M16-056 đến 058 | Khoá, mật khẩu, token nhà cung cấp ngoài: lưu nguyên văn, ghi nhật ký nguyên văn; ô khoá để trống; dữ liệu người đặt trong nhật ký đồng bộ | Ghi nguyên văn theo D90; ô khoá để trống không xoá ngầm, xoá khoá chỉ bằng `M16-F01-CLEAR_CREDENTIAL`; nhật ký đồng bộ giữ gọn (mã đơn kênh và mã đặt phòng) |
| ND-2 | Thuê giờ vài phút trong thời gian ân hạn (số giờ tính 0) có phải trả giá mốc giờ nhỏ nhất không | Có, ở cả hai chế độ CF-18; khách sạn muốn miễn thì thêm mốc 0 giờ giá 0 (OQ-M04-019) |

### 7.3 Chờ chuyên gia ngoài (đã áp mặc định; ảnh hưởng nhiều nhất tới code)

Danh sách đầy đủ ở mục 14 của hợp đồng: 14 điểm kế toán thuế (KT-1 đến KT-14), 17 điểm pháp chế (PC-1 đến PC-17, PC-8 và PC-16 đã đóng), 7 điểm core (CO-1 đến CO-7, CO-5 đã đóng), 4 điểm nhà cung cấp hoá đơn (HD-1 đến HD-4).

| Mã | Điểm | Cách cài để đổi sau được (đề xuất) |
|---|---|---|
| KT-1 (GAP-17) | Đơn vị thuế suất, kiểu làm tròn, tách ngược khi `IsNET` true | Một hàm DC-04 duy nhất cho mọi luồng ghi tiền; cột `Transaction.TaxFormulaVersion` đã dành sẵn |
| KT-2 (GAP-25) | Ngày lập hoá đơn là ngày ký nội bộ hay ngày nhà cung cấp ký | Cột `EInvoice.LegalInvoiceDate`; mã từ chối chuẩn `NGAY_PHAT_HANH` (DC-21) |
| KT-9 | Thuế suất đổi giữa kỳ lưu trú | Snapshot thuế suất lúc ghi giao dịch (DC-05); chưa có ngày hiệu lực của thuế |
| PC-1 | Định dạng cổng khai báo lưu trú | Bộ chuyển đổi xuất file thay được (xem OQ-M07-001) |
| PC-4, PC-6, PC-7 | Ẩn danh hoá, thời hạn lưu hồ sơ, địa chỉ nhận thông báo, đơn đặt phòng | Thời hạn là cấu hình theo khách sạn (CF-09, CF-25, CF-26, CF-28), không là hằng trong mã |
| PC-5 | Đồng ý nhận thông báo, giờ gửi, tần suất | Bảng `CustomerChannelConsent` với `ConsentSource`; kiểm đồng ý ở MOD-14 |
| CO-1, CO-3, CO-7 | `AuditLog` mang `HotelId`; hành động không ghi giá trị cũ; ghi nhật ký trong cùng giao dịch với bên ghi | Một giao diện core duy nhất (mục 15 của file kiến trúc); chưa xác minh core có sẵn |
| CO-6 | Người dùng hệ thống cho tập lệnh nạp dữ liệu khởi tạo | `CreatedUser` của bản ghi nạp có thể trống nếu core chưa cấp (DC-07) |
| HD-1 đến HD-3 | Tài liệu API huỷ, điều chỉnh, thay thế, tra cứu của M-Invoice, FAST, Viettel | Bảng khả năng của bộ chuyển đổi (DC-21): khả năng chưa xác nhận khai là không có, giao diện hiện lý do |

## 8. Thuật ngữ chính

Bảng đầy đủ ở mục 6 của `01_tong-quan-va-quy-uoc.md`. Các thuật ngữ dưới đây xuất hiện ở hầu hết file kế hoạch.

| Thuật ngữ | Nghĩa ngắn | Định nghĩa đầy đủ |
|---|---|---|
| Phòng-đơn | Một dòng `ReservationRoom`: một phòng trong một đơn `Reservation`; một đơn có từ 1 đến CF-10 phòng-đơn (mặc định 100) | `01_tong-quan-va-quy-uoc.md` mục 6 |
| Folio | Tập giao dịch cùng `FolioReservationRoomId`; mỗi phòng-đơn một Folio, cộng sổ quỹ chung (Folio có `FolioReservationRoomId` trống); không phải bảng riêng | mục 6; DC-15 |
| Bill | Một trang `Page` của một Folio của một đơn; khoá (`ReservationId`, `FolioReservationRoomId`, `Page`); trang 100 dành cho giao dịch đã huỷ | DC-15 |
| `Balance` | Số dư tính ra từ tổng `Transaction.Total`, không lưu (INV-02); dương là khách còn nợ | DC-03 |
| Đơn hoàn tất | Mọi phòng-đơn ở nhóm Cuối (Checkout, Cancel, NoShow), tổng đơn bằng 0 và mọi bill bằng 0 | DC-16 |
| Ngày hệ thống | Ngày làm việc của một khách sạn (`TimeSystem.Date`), có thể trễ hơn ngày thực nếu chưa Đóng ngày | DC-01, VW-01 |
| Lô | Một lần thao tác trên tập dòng, tối đa CF-10 dòng, chạy theo lô con CF-11, mỗi dòng một giao dịch | DC-13, XF-26, SM-09 |
| Snapshot | Giá trị chốt lúc phát sinh, không đổi khi dữ liệu gốc sửa | DC-05 |
| `IsNET` | Giá nhập đã gồm thuế và phí | DC-04 |
| Ngữ cảnh khách sạn | Khách sạn đang chọn trong một chức năng; chọn rồi không đổi | D13, DC-02, INV-05 |
| Bộ chuyển đổi (adapter) | Lớp giao tiếp riêng với nhà cung cấp ngoài (hoá đơn, thông báo, kênh bán, cổng khai báo) | DC-21, EP-02, EP-21 |

## 9. Quy ước mã

| Mã | Nghĩa | Nơi định nghĩa | Ví dụ |
|---|---|---|---|
| `MOD-xx` | Module (01 đến 15 giai đoạn 1, 16 giai đoạn 2) | `00_danh-sach-module.md` | `MOD-06` |
| `Mxx-Fnn` | Chức năng của module | Mục 2 của `00_index.md` module | `M06-F05` |
| `Mxx-Fnn-ĐỘNG_TỪ` | Mã hành động theo nút, core cấu hình quyền | `04_phu-luc-ma-hanh-dong.md` | `M08-F04-CANCEL` |
| `BR-Mxx-nnn` | Quy tắc nghiệp vụ, chỉ có nghĩa trong module chứa nó | `01_quy-tac-chung.md` và `04_Fnn_*.md` | `BR-M08-010` |
| `AC-Mxx-nnn` | Điều kiện nghiệm thu Cho trước, Khi, Thì | `07_nghiem-thu*.md` | `AC-M08-012` |
| `OQ-Mxx-nnn` | Điểm mở, trạng thái mở hoặc đã đóng | `08_diem-mo.md` | `OQ-M07-001` |
| `LF-Mxx-nn` | Luồng chuẩn của module | `04_Fnn_*.md` | `LF-M14-08` |
| `VW-nn` | Khung nhìn đọc do module chủ công bố | Mục 3.2 hợp đồng | `VW-06` |
| `CMD-nn` | Lệnh ghi do module chủ công bố | Mục 3.3 hợp đồng | `CMD-02` |
| `EV-nn` | Sự kiện nghiệp vụ | Mục 6 hợp đồng | `EV-05` |
| `TX-nn` | Ranh giới giao dịch và khoá của một luồng ghi | Mục 7 hợp đồng | `TX-05` |
| `GATE-nn` | Cổng chặn tại điểm quyết định của luồng | Mục 3.4 hợp đồng | `GATE-03` |
| `NA-nn` | Mã kiểm của cổng Đóng ngày (GATE-05) và Rà soát dữ liệu | Mục 3.5 hợp đồng | `NA-15` |
| `XF-nn` | Luồng nghiệp vụ xuyên module | Mục 4 hợp đồng | `XF-10` |
| `SM-nn` | Máy trạng thái | Mục 5 hợp đồng | `SM-01` |
| `INV-nn` | Điều luôn đúng (bất biến) | Mục 8 hợp đồng | `INV-28` |
| `CR-nn`, `EP-nn` | Quy tắc tương thích; điểm mở rộng | Mục 9 hợp đồng | `CR-01`, `EP-04` |
| `GAP-nn` | Chỗ hở đã chốt | Mục 10 hợp đồng | `GAP-17` |
| `CF-nn` | Cấu hình có mặc định khi thiếu | Mục 11 hợp đồng | `CF-10` |
| `DC-nn` | Dữ liệu chung bắt buộc thống nhất | Mục 2.2 hợp đồng | `DC-08` |
| `ERR-xxx` | Mã lỗi chung: `ERR-STATE`, `ERR-DAY`, `ERR-ROOM`, `ERR-DUP`, `ERR-LIMIT`, `ERR-BUSY`, `ERR-INPUT` | Mục 7 hợp đồng | `ERR-STATE` |
| `KT-nn`, `PC-nn`, `CO-nn`, `HL-n`, `HD-n`, `ND-n` | Việc chờ kế toán thuế, pháp chế, core, Hotel Link, nhà cung cấp hoá đơn, người dùng | Mục 14 hợp đồng | `HL-1` |
| `D<n>` | Quyết định đã chốt của dự án | Nhắc trong hợp đồng và module | `D90` |
| `ST-Mxx-Fnn-kk` | Story của kế hoạch code: module, chức năng, số thứ tự trong chức năng; story chung của cả module (không thuộc một chức năng) đặt dạng `ST-Mxx-F00-kk` và giải thích ở mục 6 của file đó | Mục 6 của `modules/MOD-xx_ke-hoach.md` | `ST-M08-F04-03` |
| `PLAN-OVERVIEW`, `PLAN-ARCH`, `PLAN-MOD-xx` | Mã tài liệu của kế hoạch code | Khối YAML đầu mỗi file | `PLAN-MOD-06` |

## Cần bạn kiểm tra

- Mục 2: bốn giả định đầu (backend, frontend, cơ sở dữ liệu, core) lấy từ lời giao việc, không từ SRS; hàng múi giờ và đồng tiền lấy từ D25, D28, DC-11.
- Mục 5: cách ghép mỗi MOD thành một epic và thêm một epic nền tảng là đề xuất; SRS không nói về cấu trúc epic.
- Mục 6: số chức năng, BR, AC, OQ lấy nguyên từ `README.md` và `00_danh-sach-module.md`; công cụ đếm ngày 2026-11-20 cho cùng số. Số mã hành động theo module lấy từ tiêu đề từng mục của `04_phu-luc-ma-hanh-dong.md` (tổng 485 khớp với phụ lục).
- Mục 7.1: tôi chọn tám câu chặn nặng nhất theo mức ảnh hưởng tới thiết kế dữ liệu và bộ chuyển đổi; các điểm HL-1 đến HL-8 chặn riêng MOD-16 (giai đoạn 2), không chặn 15 module giai đoạn 1.
- Mục 7.2 gộp theo chủ đề và rút gọn câu hỏi và mặc định từ `08_diem-mo.md`; trạng thái "mở" tại ngày 2026-11-20 của từng mã nên đối chiếu lại trước khi hỏi người dùng.
- Mục 7.3: cột "Cách cài để đổi sau được" là đề xuất của kế hoạch.
- Quy ước `ST-Mxx-Fnn-kk` và `PLAN-xx` do kế hoạch này đặt; `02_chuan-md.md` chưa có mã story. Story chung của cả module (nền tảng, kiểm thử chung) đặt dạng `ST-Mxx-F00-kk` ở mọi file kế hoạch module (đã thống nhất 2026-11-20; trước đó ba file MOD-12, MOD-13, MOD-14 dùng dạng `CM`).
