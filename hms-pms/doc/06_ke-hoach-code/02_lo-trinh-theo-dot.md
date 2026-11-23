---
id: PLAN-ROADMAP
type: plan
title: Lộ trình cài đặt PT.Hotel theo đợt cho BMAD
version: 0.1
status: draft
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---

# Lộ trình cài đặt PT.Hotel theo đợt

- Trạng thái: bản nháp, lập ngày 2026-11-20 theo hợp đồng luồng xuyên module bản 0.4.47 (`03_luong-xuyen-module.md`).
- Người đọc: tác tử BMAD và kỹ sư cài đặt. Họ chỉ có thư mục `SRS/docs/`; mọi mã (BR, AC, OQ, VW, CMD, EV, TX, GATE, NA, XF, CF, INV, DC, PLT, RK, ST) trỏ tới file nằm trong thư mục này.
- Nguồn: bảng story (mục 6), điểm mở (mục 8) và thứ tự cài (mục 9) của 16 file `modules/MOD-xx_ke-hoach.md`; mục 17 và 20 của `01_kien-truc-va-quy-uoc-ky-thuat.md` (PLT-01 đến PLT-15, RK-01 đến RK-15); mục 7 của `00_README-ke-hoach.md`; thứ tự đợt ở mục 2 của `00_danh-sach-module.md`; hợp đồng tra bằng mã (mục 3.1 tầng, mục 3.4 cổng, mục 3.5 danh mục NA, NA-30, NA-32).
- Nguyên tắc: lộ trình không thay SRS và không thay kế hoạch module. Lệch nhau thì hợp đồng, file module, rồi kế hoạch module thắng. Điều không có trong các file đó ghi là "đề xuất".
- Số liệu: mọi số story, kích cỡ, điểm, độ dài chuỗi, số nhóm kiểm thử và số mã điểm mở dưới đây do script đếm từ các file kế hoạch ngày 2026-11-20 (989 dòng bảng story có mã dạng `ST-Mxx-Fnn-kk`), không ước chừng.
- Điểm tương đối: S bằng 1, M bằng 2, L bằng 4, XL bằng 8. Đây là điểm so sánh khối lượng giữa các phần việc, không phải ngày công. Lý do: thang ngày ghi trong từng file kế hoạch khác nhau (MOD-05, MOD-06, MOD-07: S nửa đến một ngày, M khoảng hai ngày, L ba đến bốn ngày; MOD-08, MOD-10, MOD-11: S khoảng một ngày, M hai đến ba ngày, L bốn đến sáu ngày; MOD-09, MOD-12, MOD-13, MOD-14: S dưới một ngày, M một đến hai ngày, L ba đến năm ngày), nên điểm của hai module khác nhau chỉ gần đúng so được với nhau.
- Hai cách gọi "đợt" khác nghĩa, không nhầm: "đợt 1 đến đợt 5" là thứ tự xây dựng theo phụ thuộc của `00_danh-sach-module.md` (không theo thời gian); "đợt 1 theo D87" của MOD-09 và MOD-15 là bản đầu của hoá đơn điện tử (khung dữ liệu và nháp), nằm trong đợt 5. File này gọi bản đầu là "bản đầu D87" và phần còn lại là "đợt nâng cấp D87".

| Việc đang làm | Đọc mục |
|---|---|
| Biết khối lượng từng đợt | 1 |
| Dựng nền tảng trước đợt 1 | 2 |
| Mở một đợt: module, điều kiện bắt đầu, demo, bộ giả | 3 |
| Nghiệm thu cuối đợt | 4 |
| Sắp xếp việc, tránh nghẽn | 5, 6 |
| Hỏi người dùng hoặc chuyên gia ngoài | 7 |
| Gặp mâu thuẫn trong SRS | 8 |
| Nạp tài liệu cho BMAD | 9 |

## 1. Tóm tắt

Giai đoạn 1 gồm 934 story, 2153 điểm, chia vào một đợt nền tảng (đợt 0, chưa có story nào trong 16 file kế hoạch) và năm đợt xây dựng. Thêm 19 story (59 điểm) của đợt nâng cấp D87 làm sau đợt 5, và 36 story (109 điểm) của giai đoạn 2 (MOD-16 và điểm gắn CMD-08 của MOD-06). Tổng cộng 989 story, 2321 điểm. Không có story cỡ XL.

Đợt 3 nặng nhất (841 điểm, 39 phần trăm giai đoạn 1), trong đó MOD-06 cùng MOD-08 là 589 điểm. Chuỗi phụ thuộc dài nhất tính theo từng đợt chỉ vài chục điểm (mục 5.1), nhỏ hơn nhiều so với khối lượng, nên tiến độ do số luồng làm việc song song và do các điều kiện giữa module quyết định (bộ giả, điểm mở chặn), không do chuỗi story.

### 1.1 Story và điểm theo đợt

| Đợt | Module | Story | S | M | L | XL | Điểm | Phần trăm giai đoạn 1 |
|---|---|---|---|---|---|---|---|---|
| 0 Nền tảng | PLT-01 đến PLT-17 (mục 2); chưa có story, có 21 story của module cùng phạm vi (60 điểm) ở mục 2.2 | 0 | - | - | - | - | - | - |
| 1 | MOD-01, MOD-02 | 123 | 46 | 53 | 24 | 0 | 248 | 12 |
| 2 | MOD-03, MOD-04, MOD-11 (M11-F01) | 86 | 23 | 34 | 29 | 0 | 207 | 10 |
| 3a | MOD-06, MOD-08 | 225 | 29 | 112 | 84 | 0 | 589 | 27 |
| 3b | MOD-05, MOD-07 | 113 | 26 | 61 | 26 | 0 | 252 | 12 |
| 3 (cộng 3a và 3b) | MOD-05, MOD-06, MOD-07, MOD-08 | 338 | 55 | 173 | 110 | 0 | 841 | 39 |
| 4 | MOD-10, MOD-12, MOD-13, MOD-11 (phần còn lại) | 144 | 32 | 78 | 34 | 0 | 324 | 15 |
| 5 | MOD-09 (bản đầu D87), MOD-14, MOD-15 | 243 | 53 | 140 | 50 | 0 | 533 | 25 |
| Tổng đợt 1 đến 5 (giai đoạn 1) | 15 module | 934 | 209 | 478 | 247 | 0 | 2153 | 100 |
| Sau đợt 5 | MOD-09 đợt nâng cấp D87, MOD-15 phía hoá đơn (ST-M15-F11-02) | 19 | 1 | 7 | 11 | 0 | 59 | - |
| Giai đoạn 2 | MOD-16, ST-M06-F02-10 | 36 | 1 | 16 | 19 | 0 | 109 | - |
| Tổng cộng | 16 file kế hoạch module | 989 | 211 | 501 | 277 | 0 | 2321 | - |

Ghi chú: đợt 2 gồm 6 story đầu của MOD-11 (M11-F01 ngày hệ thống, nhận EV-18) và 28 story còn lại của MOD-11 nằm ở đợt 4. MOD-09 có 36 story bản đầu D87 ở đợt 5 và 18 story đợt nâng cấp D87 (ghi là "Đợt sau" ở cột ghi chú rủi ro của kế hoạch MOD-09). Story `ST-M15-F11-02` (phía hoá đơn của báo cáo đối chiếu) chờ MOD-09 ký và phát hành nên cũng nằm ở đợt nâng cấp D87. Story `ST-M06-F02-10` (điểm gắn CMD-08) kế hoạch MOD-06 đã đánh dấu hoãn tới giai đoạn 2.

### 1.2 Story và điểm theo module

| Mã | Module | Đợt | Story | S | M | L | Điểm | AC của module | Chuỗi story dài nhất trong module (điểm) |
|---|---|---|---|---|---|---|---|---|---|
| MOD-01 | Danh mục dùng chung | 1 | 38 | 21 | 14 | 3 | 61 | 74 | 12 |
| MOD-02 | Cấu hình khách sạn và danh mục bán | 1 | 85 | 25 | 39 | 21 | 187 | 255 | 28 |
| MOD-03 | Khách hàng và đối tác | 2 | 47 | 10 | 19 | 18 | 120 | 190 | 22 |
| MOD-04 | Bảng giá | 2 | 33 | 9 | 13 | 11 | 79 | 117 | 20 |
| MOD-05 | Sơ đồ phòng và buồng phòng | 3b | 55 | 14 | 28 | 13 | 122 | 160 | 25 |
| MOD-06 | Đặt phòng và lưu trú | 3a (kèm 1 story giai đoạn 2) | 139 | 19 | 69 | 51 | 361 | 445 | 32 |
| MOD-07 | Khai báo lưu trú | 3b | 58 | 12 | 33 | 13 | 130 | 141 | 36 |
| MOD-08 | Giao dịch, Folio và thanh toán | 3a | 87 | 10 | 43 | 34 | 232 | 396 | 34 |
| MOD-09 | Hoá đơn điện tử | 5 (bản đầu 36); sau 5 (18) | 54 | 11 | 22 | 21 | 139 | 256 | 40 |
| MOD-10 | Ca làm việc | 4 | 45 | 9 | 23 | 13 | 107 | 161 | 20 |
| MOD-11 | Đóng ngày (Night Audit) | 2 (6); 4 (28) | 34 | 7 | 18 | 9 | 79 | 206 | 24 |
| MOD-12 | Kho tối thiểu | 4 | 44 | 12 | 23 | 9 | 94 | 168 | 21 |
| MOD-13 | Khiếu nại và đền bù | 4 | 27 | 8 | 16 | 3 | 52 | 92 | 13 |
| MOD-14 | Thông báo tự động | 5 | 47 | 6 | 26 | 15 | 118 | 182 | 22 |
| MOD-15 | Báo cáo và Dashboard | 5 (kèm 1 story sau 5) | 161 | 37 | 99 | 25 | 335 | 254 | 30 |
| MOD-16 | Kết nối kênh bán (Hotel Link), giai đoạn 2 | Giai đoạn 2 | 35 | 1 | 16 | 18 | 105 | 167 | 36 |
| Tổng | 16 module | - | 989 | 211 | 501 | 277 | 2321 | 3097 giai đoạn 1; 167 MOD-16 | - |

## 2. Đợt 0 Nền tảng

SRS giao các cơ chế dưới đây cho "nền tảng ứng dụng", không thuộc module nghiệp vụ nào. Các kế hoạch module đều ghi điều kiện "nền tảng phải có trước" (MOD-02, MOD-03, MOD-08, MOD-10, MOD-11 ở mục 8 của từng file) nhưng không file nào có story cho phần này; mục 17 của `01_kien-truc-va-quy-uoc-ky-thuat.md` mới đề xuất epic nền tảng và mã PLT-01 đến PLT-15, chưa tách story. Có 41 story của MOD-01 đến MOD-11 ghi thẳng nền tảng, adapter core, `CommandRequest`, `EventOutbox`, `EventInbox`, DC-12 hoặc DC-13 ở cột Phụ thuộc; story của MOD-12 đến MOD-16 dựa vào các thành phần này một cách ngầm. Vì vậy đợt 0 là điều kiện của đợt 1 và chưa có chủ trong kế hoạch.

Cột "Đợt cần đầu tiên" lấy từ module dùng sớm nhất theo kế hoạch module; hai dòng PLT-16 và PLT-17 là đề xuất mới của lộ trình, chưa có trong mục 17 của file kiến trúc.

### 2.1 Thành phần cần dựng trước đợt 1

| Mã | Thành phần | Nội dung cần dựng | Module dùng (theo kế hoạch module) | Đợt cần đầu tiên |
|---|---|---|---|---|
| PLT-01 | Ngữ cảnh khách sạn và lớp truy cập dữ liệu dùng chung | Bộ lọc `HotelId` đặt ở lớp truy cập dữ liệu, kiểm `HotelId` của lệnh, thực thể cơ sở có `HotelId` bất biến và bốn cột audit | MOD-02 đến MOD-16 (mọi module có `HotelId`); MOD-01 chỉ dùng thực thể cơ sở và bốn cột audit | 1 |
| PLT-02 | Khung lệnh và `CommandRequest` | `RequestId`, tham số `Expected*`, cột phụ, bộ trang trí lệnh, tra `RequestId` trước khi so sánh hay lấy khoá, chỉ lưu Thành công và `ERR-STATE` | MOD-02 (khoá phòng, gia hạn), MOD-03, MOD-05, MOD-06, MOD-07, MOD-08, MOD-09, MOD-10, MOD-11, MOD-12, MOD-13, MOD-14 | 1 |
| PLT-03 | `EventOutbox`, `EventInbox`, bộ giao sự kiện, hàm đếm DC-18 | Ghi sự kiện cùng giao dịch của bên phát, bên nhận đồng bộ, giao ít nhất một lần, khoá theo `EventId`, đếm sự kiện chưa giao theo `HotelId` và tuổi, sự kiện không có bên nhận đánh dấu đã giao | Phát: MOD-02, 03, 04, 05, 06, 08, 09, 10, 11, 12, 13, 14. Nhận: MOD-05, 07, 10, 14 qua `EventInbox`. Đồng bộ: EV-18 (MOD-02 sang MOD-11), EV-04, EV-08, EV-27 (MOD-06 sang MOD-05), EV-05, EV-06 (MOD-08 sang MOD-12). DC-18 cho NA-33 của MOD-11 | 1 (ghi cùng giao dịch, bên nhận đồng bộ EV-18); 3 (bộ giao không đồng bộ) |
| PLT-04 | Khung lô (DC-13) | `BatchOperation`, `BatchOperationItem` (kèm cột đối tượng dòng, M05-D1), SM-09, đăng ký loại thao tác (EP-16), tự chia lô, bộ chạy lô, khoá con (`BatchId`, số thứ tự dòng) | MOD-02 (bốn loại lô trên phòng), MOD-03 (ẩn danh hoá), MOD-05 (cập nhật buồng phòng), MOD-06 (M06-F11), MOD-08 (ghi dịch vụ theo số phòng, tính tiền phòng) | 1 |
| PLT-05 | Dịch vụ khoá và xử lý `ERR-BUSY` | `ILockManager`: khoá chia sẻ, khoá độc quyền, lấy khoá theo thứ tự mục 7 hợp đồng rồi theo mã tăng dần, chờ CF-31 cộng 5 giây | MOD-02 (TX-11), MOD-03 (TX-09, TX-20), MOD-06, MOD-08, MOD-09, MOD-10, MOD-11, MOD-12, MOD-13 | 1 |
| PLT-06 | Mã lỗi chung và mô hình lỗi API | `ERR-STATE`, `ERR-DAY`, `ERR-ROOM`, `ERR-DUP`, `ERR-LIMIT`, `ERR-BUSY`, `ERR-INPUT`; thân lỗi có `code`, `message`, `hotelId`, `details` | Mọi module | 1 |
| PLT-07 | Phân trang, lọc, sắp xếp, đếm ở máy chủ (DC-14) | Trang mặc định 50 dòng, tối đa 100; ba ngoại lệ có tên (VW-08 khoảng ngày, VW-02 và VW-03 theo danh sách, dạng gom) | Mọi module có danh sách | 1 |
| PLT-08 | Hàm đếm tham chiếu (DC-12) | Đếm bản ghi tham chiếu qua mọi khoá ngoại đã khai báo, đếm theo lô tối đa 100 mã, danh bạ khoá ngoại để module đăng ký | MOD-01, MOD-02, MOD-04, MOD-12, MOD-13 (xoá, Ngừng sử dụng, đổi thuộc tính khoá) | 1 |
| PLT-09 | Adapter core | `ICurrentUser`, `IAuthorization`, `IAuditLog` (ghi trong giao dịch, ghi không kèm giá trị cũ), `IUserDirectory`, người dùng hệ thống cho tập lệnh nạp, bản giả cho phát triển | Mọi module | 1 |
| PLT-10 | Đồng hồ UTC+7 (`IClock`) | Mọi truy cập thời gian qua một giao diện; đồng hồ giả cho kiểm thử | MOD-02 (kiểm ngày của form khách sạn), MOD-06, MOD-07, MOD-11, MOD-14 | 1 |
| PLT-11 | Bộ lập lịch tác vụ nền | Chạy theo chu kỳ từng khách sạn, thuê hạn, giãn cách thử lại | MOD-07 (dọn hồ sơ và file hết hạn), MOD-14 (quét hẹn giờ, thử lại), MOD-16 | 3 (bước 3b) |
| PLT-12 | Khung cổng chặn | `IGateCheck`, `IGateRegistry`, bốn mức vướng của GATE-05, thời hạn CF-12 và CF-31, kiểm quá hạn ghi `QUA_THOI_GIAN`, kiểm chạy song song, mỗi kiểm luôn trả một dòng kết quả | Chủ cổng: MOD-02 (GATE-08), MOD-03 (GATE-11), MOD-06 (GATE-01 đến 04, 12), MOD-08 (GATE-07, 09), MOD-09 (GATE-10), MOD-11 (GATE-05, 06). Bên đăng ký: MOD-05, 06, 07, 08, 09, 10, 12 | 1 |
| PLT-13 | `ContractVersion`, migration và seed lặp lại được | Migration có phiên bản chạy theo thứ tự đợt; ghi phiên bản hợp đồng; seed tìm theo `Code` trước khi tạo | MOD-01 (`SeedLedger`, 47 dòng), mọi module (migration) | 1 |
| PLT-14 | Khung bộ chuyển đổi nhà cung cấp | Bảng khả năng (DC-21), ba loại kết quả chuẩn hoá, bộ nhớ đệm token có hạn, chế độ Thử | MOD-07 (định dạng file khai báo), MOD-09 (ba nhà cung cấp hoá đơn), MOD-14 (email, SMS), MOD-16 | 3 (nhẹ, MOD-07); 5 (MOD-09, MOD-14) |
| PLT-15 | Khung giao diện Angular dùng chung | Ngữ cảnh khách sạn, dịch vụ giữ `RequestId` theo hộp thoại, xử lý `ERR-*`, lưới phân trang máy chủ, kiểm quyền theo mã hành động, định dạng tiền VND | Mọi module | 1 |
| PLT-16 (đề xuất mới) | `ITaxCalculator` và bộ ví dụ số | Giao diện hàm tính DC-04, snapshot DC-05, bảng dấu DC-09, cột `TaxFormulaVersion`; bảy ví dụ (a) đến (g) và hai ví dụ chia ngược làm ca kiểm thử. Story đã có ở ST-M08-F00-03 (M); lộ trình đề nghị dựng giao diện và bộ ví dụ ở đợt 0 vì đợt 3a nặng nhất và công thức chờ KT-1 | MOD-08 (mọi luồng ghi tiền qua CMD-02), MOD-09 (chia ngược), MOD-15 (đối chiếu tổng, không tính lại) | 3a (dựng giao diện ở đợt 0) |
| PLT-17 (đề xuất mới) | Kết nối đọc riêng cho kiểm Đóng ngày | Nhà máy kết nối chỉ đọc, đọc dữ liệu đã commit, mỗi kiểm một kết nối (kế hoạch MOD-11, N-2); chỗ lưu tạm dùng chung cho kết quả xem trước và Rà soát (OQ-M11-022) | MOD-11 (bộ chạy GATE-05, GATE-06, XF-33); mọi module đăng ký kiểm viết dạng tập | 4 (quyết định thiết kế trước đợt 3 vì ảnh hưởng cách viết kiểm) |

### 2.2 Story của module cùng phạm vi với thành phần nền tảng

Các kế hoạch module tự dựng lại một phần nền tảng, nên cùng một cơ chế có thể bị làm hai lần với hai cách khác nhau. Bảng dưới liệt kê 21 story (60 điểm; S 0, M 12, L 9) có tiêu đề hoặc cột Phụ thuộc cho thấy trùng phạm vi với một thành phần PLT. Danh sách do lộ trình đối chiếu tiêu đề, không phải danh sách đã được chủ module xác nhận.

| Thành phần | Story của module (kích cỡ) | Điểm | Đề xuất chốt chủ |
|---|---|---|---|
| PLT-01 | M02-F00-01 (M), M05-F00-02 (M) | 4 | Giữ phần kiểm tham chiếu cùng khách sạn riêng của module; bộ lọc `HotelId` và thực thể cơ sở thuộc PLT-01 |
| PLT-02 | M06-F00-05 (M), M06-F00-07 (M), M07-F00-02 (M), M08-F00-04 (L), M10-F00-02 (L), M11-F00-02 (L) | 18 | PLT-02 cung cấp bộ trang trí lệnh, bảng `CommandRequest` và thứ tự kiểm; module chỉ khai cột phụ, mã lỗi riêng và khoá của lệnh mình |
| PLT-03 | M06-F00-11 (M), M07-F00-03 (M), M08-F00-08 (M) | 6 | PLT-03 cung cấp ghi `EventOutbox`, `EventInbox`, khung bộ nhận và bộ giao; module chỉ viết sự kiện phát và bộ xử lý riêng |
| PLT-04 | M06-F11-01 (L) | 4 | ST-M06-F11-01 thành story dùng PLT-04 (chỉ còn đăng ký loại thao tác phòng-đơn); ST-M05-F03-09 đổi phụ thuộc sang PLT-04 (R-2, mục 8.2) |
| PLT-05 | M06-F00-06 (L), M08-F00-05 (M) | 6 | PLT-05 dựng `ILockManager`; hai story còn lại dùng nó và giữ phần thứ tự khoá riêng của TX của module |
| PLT-12 | M02-F00-09 (M), M03-F05-01 (L), M06-F00-09 (L), M11-F00-03 (M), M11-F00-04 (L), M11-F00-05 (M) | 18 | PLT-12 dựng `IGateCheck`, `IGateRegistry` và bộ chạy; ST-M11-F00-03 đến ST-M11-F00-05 giữ phần riêng của GATE-05 và GATE-06 (ngữ cảnh `LastCloseAt`, `DayStartAt`, `DayEndAt`, danh mục NA, gộp theo module); ST-M02-F00-09, ST-M03-F05-01, ST-M06-F00-09 chỉ khai kiểm riêng của cổng mình |
| PLT-13 | M01-F00-07 (L) | 4 | Tập lệnh nạp chạy lặp lại là phần chung của PLT-13; MOD-01 giữ `SeedLedger` và nội dung 47 dòng |

Đề xuất chung: dựng thành phần PLT trước (đợt 0) rồi giữ nguyên các story của module nhưng rút phần trùng, chỉ để phần riêng của module (cột phụ của `CommandRequest`, mã lỗi riêng, loại thao tác lô riêng, mã kiểm riêng). Điểm của các story này chưa trừ phần trùng; BMAD cần đánh giá lại cỡ khi tạo story.

### 2.3 Điều kiện ra khỏi đợt 0 (đề xuất)

Đợt 0 không có AC riêng của SRS. Điều kiện lấy từ mục 5, 6, 7, 8, 12, 14 và 16 của file kiến trúc:

- PLT-02: gửi lại cùng `RequestId` sau khi lần đầu đã commit trả đúng kết quả cũ; chỉ lưu Thành công và `ERR-STATE`; `ERR-BUSY` và `ERR-DAY` không lưu.
- PLT-03: sập giữa hai bước không mất sự kiện (ghi `EventOutbox` cùng giao dịch); bên nhận đồng bộ lỗi thì bên phát rollback; giao lại cùng `EventId` không đổi kết quả; hàm DC-18 trả tổng, sự kiện cũ nhất và số lượng theo mã sự kiện; sự kiện có bên nhận ghi `-` được đánh dấu đã giao ngay.
- PLT-04: lô tối đa CF-10 dòng, lô con CF-11, bốn kết quả mỗi dòng, `ERR-DAY` dừng lô, `ERR-BUSY` chỉ làm dòng Lỗi, gửi lại cùng `RequestId` chỉ xử lý dòng chưa có kết quả.
- PLT-05: kiểm thử thứ tự lấy khoá bằng hai phiên song song trên đúng loại cơ sở dữ liệu sản xuất; chờ khoá CF-31 cộng 5 giây rồi `ERR-BUSY`.
- PLT-08: đếm tham chiếu theo lô tối đa 100 mã bằng bảng giả đăng ký khoá ngoại.
- PLT-09: bản giả của adapter core cho mọi quyền, ghi nhật ký vào bộ nhớ, cung cấp người dùng thử và người dùng hệ thống.
- PLT-12: đăng ký kiểm, bốn mức vướng, thời hạn CF-12 và CF-31, kiểm quá hạn ghi `QUA_THOI_GIAN`, mỗi kiểm luôn trả một dòng kết quả.
- PLT-13: migration có phiên bản, ghi `ContractVersion`, nạp seed chạy lặp lại không tạo trùng.
- PLT-16: bảy ví dụ số (a) đến (g) và hai ví dụ chia ngược của mục 10.1 file kiến trúc chạy xanh trên hàm tính (phần giao diện và bộ ví dụ; công thức chờ KT-1).
- PLT-17: một kiểm chỉ đọc chạy trên kết nối riêng, đọc dữ liệu đã commit, trong lúc một giao dịch khác giữ khoá độc quyền `TimeSystem`.
- Chốt hệ quản trị cơ sở dữ liệu hỗ trợ chỉ mục duy nhất có điều kiện (RK-03) và ghi vào tài liệu kiến trúc trước khi cài MOD-06 và MOD-08.

## 3. Từng đợt

Mỗi bảng có bảy cột theo thứ tự: Module; Story trong đợt (số story, S, M, L); Điểm; Điều kiện bắt đầu; Kết quả có thể chạy được cuối đợt (demo); Phần phải dùng bộ giả (stub) vì module khác chưa có; Điểm mở chặn (số mã OQ mà mục 8 của kế hoạch module nêu, rồi các điểm nặng nhất; mặc định và người quyết ở mục 7). Điều kiện bắt đầu chỉ liệt kê điều đã cần thật theo cột Phụ thuộc và mục 9 của kế hoạch module; "đợt 0 xong" nghĩa là các thành phần PLT ở mục 2.1 đã sẵn sàng.

Đợt là thứ tự cho phép theo phụ thuộc, không phải hàng rào: module của đợt sau có thể bắt đầu phần không phụ thuộc đợt trước (ví dụ khung dữ liệu, mã hành động, bộ kiểm thử) nếu có người làm; nhưng không nghiệm thu đợt sau trước khi cổng chất lượng của đợt trước xanh (mục 4).

### 3.1 Đợt 1 Danh mục và cấu hình khách sạn (MOD-01, rồi MOD-02)

Cả đợt: 123 (S 46, M 53, L 24), 248 điểm. MOD-02 là phạm vi lớn nhất của đợt (16 chức năng, 64 mã hành động); MOD-01 không phụ thuộc module nào.

| Module | Story trong đợt | Điểm | Điều kiện bắt đầu | Kết quả có thể chạy được cuối đợt (demo) | Phần phải dùng bộ giả (stub) | Điểm mở chặn |
|---|---|---|---|---|---|---|
| MOD-01 Danh mục dùng chung | 38 (S 21, M 14, L 3) | 61 | Đợt 0 xong ở PLT-01, 06, 07, 08, 09, 13, 15. Không cần module nào | Bảy màn danh mục (Quốc tịch, Hạng khách, Đơn vị tính, Nguồn đặt phòng, Ghi chú nâng cao, Loại khiếu nại, Hình thức thanh toán): thêm, sửa, Ngừng sử dụng, xoá có đếm tham chiếu. Tập lệnh nạp 47 dòng (6 đơn vị tính, 3 hạng khách, 4 nguồn đặt phòng, 3 hình thức thanh toán, 31 quốc tịch) chạy lặp lại không tạo trùng. VW-10 trả danh sách chọn có phân trang | Bảng giả đăng ký vào danh bạ khoá ngoại của hàm đếm DC-12, vì bảng của module sau chưa có (ST-M01-F00-04, ST-M01-F00-11). Người dùng hệ thống của core có thể chưa có: `CreatedUser` của bản ghi nạp để trống | 7 mã. OQ-M01-009 (`CreatedUser` của bản nạp, CO-6); OQ-M01-012 (`Currency` duy nhất); OQ-M01-014; OQ-M01-007, OQ-M01-016 (danh sách quốc tịch) |
| MOD-02 Cấu hình khách sạn và danh mục bán | 85 (S 25, M 39, L 21) | 187 | MOD-01 đã công bố VW-10 và nạp seed. PLT-01 đến PLT-05, 08, 12 (đặc biệt khung lô cho thao tác hàng loạt trên phòng và cơ chế cổng cho GATE-08) | Thêm khách sạn trong một giao dịch (tạo Kho chính, mức thuế phí mặc định, phát EV-18); khu vực, tầng, loại phòng; tạo phòng theo dải có xem trước (tối đa 1000 phòng mỗi lần); khoá phòng và CMD-05; phòng thông nhau; loại dịch vụ, dịch vụ, gán sáu mã dịch vụ (`ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE`, `COMPENSATION`); sản phẩm; mức thuế phí; kho; kiểm tra sẵn sàng khách sạn (M02-F14); sao chép danh mục (M02-F15); VW-07 công bố cho mười bốn module đọc | Bộ nhận EV-18 giả (hoặc M11-F01 ngay sau MOD-02, phương án E1 ở mục 3.2); VW-01 giả cho khoá phòng; bên đăng ký giả cho GATE-08; bảng giả cho đếm tham chiếu (ST-M02-F00-03); giả lập TX-03 của MOD-06 cho AC-M02-055 | 20 mã. ND-1 (OQ-M02-044, OQ-M02-045: `RequirePaymentRef` của Receivable); OQ-M02-005 (độ chính xác thập phân của thuế phí, chờ kế toán thuế); OQ-M02-054 (ngưỡng giá bất thường, không thêm); OQ-M02-009 (tải `Logo` cần dịch vụ lưu tệp) |

Điều kiện đóng đợt 1: nhóm kiểm thử khó của MOD-01 và MOD-02 xanh (mục 4.2), và MOD-02 thêm được một khách sạn đầu cuối với bộ nhận EV-18 (giả; thật nếu theo E1).

### 3.2 Đợt 2 Khách hàng, bảng giá và ngày hệ thống (MOD-03, MOD-04, M11-F01)

Cả đợt: 86 (S 23, M 34, L 29), 207 điểm. MOD-03 trước MOD-04 vì MOD-04 đọc nhóm nguồn khách của MOD-03; M11-F01 chỉ cần MOD-02.

M11-F01 và bộ nhận EV-18: thêm khách sạn ở MOD-02 chạy trọn chỉ khi MOD-11 nhận EV-18 đồng bộ để tạo `TimeSystem` (INV-24). Hai phương án xếp, chọn một:

- Phương án E1 (khuyến nghị, khớp ghi chú ở kế hoạch MOD-02): dùng bộ nhận EV-18 giả trong kiểm thử đợt 1, rồi làm 6 story của M11-F01 (8 điểm) ngay sau MOD-02 và trước MOD-03. Bỏ được hai bộ giả (S-02, S-03) từ sớm, nhưng kéo 8 điểm sang cuối đợt 1.
- Phương án E2: giữ bộ nhận giả suốt đợt 1 và làm M11-F01 đầu đợt 2, song song với MOD-03. Đúng chữ của `00_danh-sach-module.md` nhưng MOD-03 và MOD-04 kiểm thử với VW-01 giả lâu hơn.

Trong mọi bảng và tổng ở mục 1, điểm của M11-F01 tính vào đợt 2 bất kể chọn E1 hay E2.

| Module | Story trong đợt | Điểm | Điều kiện bắt đầu | Kết quả có thể chạy được cuối đợt (demo) | Phần phải dùng bộ giả (stub) | Điểm mở chặn |
|---|---|---|---|---|---|---|
| MOD-03 Khách hàng và đối tác | 47 (S 10, M 19, L 18) | 120 | MOD-02 đã công bố VW-07 (danh sách khách sạn, CF-10, CF-11); MOD-01 VW-10. PLT-02, 03, 04, 05, 12 | Nhóm nguồn khách; đối tác (tra cứu mã số thuế có thể hoãn); khách (thêm, sửa, cảnh báo trùng, CMD-04 tạo hoặc tìm, CMD-09 ghi đồng ý nhận thông báo); ẩn danh hoá một khách và theo lô; gộp khách; sao chép hồ sơ khách sang khách sạn khác (M03-F08); màn chọn khách sạn và chế độ chỉ đọc khi xem khách sạn khác; VW-09 và VW-18 công bố | Bên đăng ký giả cho GATE-11 (MOD-06, MOD-07, MOD-09, MOD-13); bên nhận giả cho EV-24, EV-29, EV-30; điểm đăng ký GATE-10 (ST-M03-F05-06) chỉ ghi vào sổ cổng vì chủ cổng MOD-09 làm ở đợt 5 | 26 mã. OQ-M03-006 (dịch vụ tra cứu mã số thuế ngoài, chưa có tài liệu); OQ-M03-023, 024, 037, 038, 045, 046 (pháp chế hoặc core); OQ-M03-040; OQ-M03-032; OQ-M03-054 |
| MOD-04 Bảng giá | 33 (S 9, M 13, L 11) | 79 | MOD-03 đã công bố VW-09 nhóm (a) (nhóm nguồn khách: ST-M03-F01-02); MOD-02 VW-07 | Lưới giá theo ngày (Tìm kiếm, Lưu tạm, Áp dụng, Xoá giá, Sao chép giá); giá theo giờ (tiêu đề, mốc, tham số); phụ phí đến sớm và về muộn; VW-08 tra giá ba dạng và dạng khoảng ngày tối đa 720 ngày; EV-22; cảnh báo giá bất thường (hằng 50,000,000) | Bên gọi VW-08 giả thay MOD-06 và MOD-08 (hai module này làm ở đợt 3); không có bên nhận EV-22 | 12 mã. OQ-M04-001 (miền giá hợp lệ); ND-2 (OQ-M04-019, giờ ân hạn); OQ-M04-021 cùng OQ-M02-054 (ngưỡng giá bất thường); OQ-M04-002; OQ-M04-004 |
| MOD-11 Đóng ngày, phần M11-F01 | 6 (S 4, M 2, L 0) | 8 | MOD-02 thêm khách sạn phát EV-18 (ST-M02-F01-08); PLT-02, 03 (bên nhận đồng bộ) | Thêm khách sạn ở MOD-02 chạy trọn: EV-18 đồng bộ tạo đúng một dòng `TimeSystem`, ngày không hợp lệ (trước 2000-01-01 hoặc quá hôm nay cộng một) làm khách sạn không tạo được; màn Ngày hệ thống; VW-01 trả ngày hệ thống cho mọi module (MOD-02 thay VW-01 giả) | Không cần bộ giả | Không chặn. Giữ VW-01 ổn định ngay từ đợt này vì phần còn lại của MOD-11 (đợt 4) thêm vào mà không đổi VW-01 (kế hoạch MOD-11, N-5) |

Điều kiện đóng đợt 2: nhóm kiểm thử khó của MOD-03, MOD-04 và nhóm T-9 của MOD-11 xanh; MOD-02 đã thay VW-01 giả và bộ nhận EV-18 giả bằng bản thật.

### 3.3 Đợt 3 Đặt phòng, Folio, sơ đồ phòng và khai báo lưu trú

Cả đợt: 338 (S 55, M 173, L 110), 841 điểm. Hai bước: 3a làm MOD-06 cùng MOD-08 (một nút phụ thuộc: số dư từng bill của MOD-08 quyết định Check-out, Huỷ, NoShow và đơn hoàn tất của MOD-06, DC-15, DC-16); 3b làm MOD-05 và MOD-07 sau khi MOD-06 đã công bố khung nhìn.

#### 3.3.1 Bước 3a: MOD-06 cùng MOD-08

Cả bước: 225 (S 29, M 112, L 84), 589 điểm. MOD-06 còn 1 story hoãn tới giai đoạn 2 (`ST-M06-F02-10`, 4 điểm) không tính ở đây.

| Module | Story trong đợt | Điểm | Điều kiện bắt đầu | Kết quả có thể chạy được cuối đợt (demo) | Phần phải dùng bộ giả (stub) | Điểm mở chặn |
|---|---|---|---|---|---|---|
| MOD-06 Đặt phòng và lưu trú | 138 (S 19, M 69, L 50) | 357 | MOD-04 VW-08; MOD-03 CMD-04, CMD-09, VW-09; MOD-02 VW-07, CMD-05, GATE-08; MOD-11 VW-01. PLT-02, 03, 05, 12 và hệ quản trị cơ sở dữ liệu đã chốt (RK-03) trước ST-M06-F00-03. Làm cùng MOD-08; công bố sớm VW-02, VW-03, VW-04 (ST-M06-F01-01 đến ST-M06-F01-03, ST-M06-F03-01) để MOD-08 và MOD-05 bắt đầu | Tạo đơn (form, tạm giữ), xếp và gán phòng không trùng lịch (INV-15), Check-in (chặn khi thiếu giấy tờ khách theo D88), Đổi phòng, Check-out (rời sớm, ra trong ngày nhận), Huỷ và NoShow kèm phí huỷ, ba lệnh hoàn tác (Check-in, Check-out, Huỷ hoặc NoShow), thao tác hàng loạt trên phòng-đơn (100 phòng-đơn tối đa 60 giây), xếp phòng tự động, nhập danh sách khách từ file; VW-02, VW-03, VW-04, VW-19, VW-21; GATE-01 đến GATE-04 và GATE-12 chạy với MOD-08 thật | Bộ xử lý đồng bộ của MOD-05 cho EV-04, EV-08, EV-27 (làm ở bước 3b); bộ chạy GATE-05 và GATE-06 của MOD-11 cho ST-M06-F07-09 (đợt 4); chủ GATE-10 của MOD-09 cho ST-M06-F07-10 (đợt 5); bên nhận của MOD-07, MOD-14; VW-06, VW-22, CMD-02 giả cho tới khi MOD-08 công bố trong cùng bước | 26 mã. OQ-M06-014 (che `Orderer*` khi ẩn danh hoá, pháp chế); OQ-M06-047 (ngưỡng tuổi của ô Không có giấy tờ, PC-1); OQ-M06-054 cùng OQ-M07-031; OQ-M06-064; hoãn lệnh CMD-08 nhưng giữ chỉ mục duy nhất `OnlineCode` (M06-D3) |
| MOD-08 Giao dịch, Folio và thanh toán | 87 (S 10, M 43, L 34) | 232 | PLT-02, 03, 05 và `ITaxCalculator` (PLT-16); MOD-02 VW-07; MOD-03 VW-09; MOD-04 VW-08; MOD-06 VW-03, VW-04 (bản giả đến khi MOD-06 công bố sớm); MOD-11 VW-01. Hệ quản trị cơ sở dữ liệu đã chốt trước ST-M08-F00-01 | Folio và sổ giao dịch (VW-05 các dạng, VW-06, VW-22); ghi dịch vụ và bán sản phẩm; thanh toán, đặt cọc, hoàn tiền, ghi công nợ đối tác; huỷ, huỷ và ghi lại; chuyển trang và Folio; tính tiền phòng hàng loạt; phiếu thanh toán; điều chỉnh sau Check-out; thu công nợ đối tác; bảy ví dụ số tiền (a) đến (g) xanh; GATE-02, GATE-03, GATE-04, GATE-12 thật cho MOD-06 | Bộ xử lý đồng bộ của MOD-12 cho EV-05 và EV-06 (làm ở đợt 4); `IShiftGateCheck` giả trả `ShiftId` cố định cho GATE-07 và GATE-09 (MOD-10 làm ở đợt 4, kế hoạch MOD-10 N-2); bộ chạy GATE-05 cho ST-M08-F09-05 đến ST-M08-F09-09 (đợt 4); chủ GATE-10 (đợt 5); bên đăng ký GATE-07, 09, 12 của MOD-09 chưa có | 21 mã. OQ-M08-001 (công thức thuế phí, chờ kế toán thuế); ND-1 (OQ-M08-053, 054, 055); ND-3 (OQ-M08-056, OQ-M08-059); OQ-M08-031, OQ-M08-034; OQ-M08-062; OQ-M08-075; N-1, N-2, N-3 (nền tảng, cơ sở dữ liệu, core) |

Điều kiện đóng bước 3a: nhóm T-1 đến T-15 của MOD-08 và 16 nhóm của MOD-06 xanh với bản giả đã nêu; bộ ví dụ (a) đến (g) xanh; Check-out hai phòng cuối của một đơn xen ghi tiền không để lại bill khác 0 (mục 4.2).

#### 3.3.2 Bước 3b: MOD-05 và MOD-07

Cả bước: 113 (S 26, M 61, L 26), 252 điểm. MOD-05 và MOD-07 không phụ thuộc nhau, làm song song sau khi MOD-06 đã công bố khung nhìn và phát sự kiện thật.

| Module | Story trong đợt | Điểm | Điều kiện bắt đầu | Kết quả có thể chạy được cuối đợt (demo) | Phần phải dùng bộ giả (stub) | Điểm mở chặn |
|---|---|---|---|---|---|---|
| MOD-05 Sơ đồ phòng và buồng phòng | 55 (S 14, M 28, L 13) | 122 | MOD-06 đã công bố VW-02, VW-03, VW-04, VW-21 và CMD-01 chế độ theo phòng; Check-out, Đổi phòng, hoàn tác Check-out có chỗ gắn bộ xử lý đồng bộ (ST-M06-F07-05, ST-M06-F06-01, ST-M06-F14-02); MOD-11 VW-01; khung lô cho ST-M05-F03-09 | Lịch phòng; bảng phòng theo tầng với chín trạng thái hiển thị và ô đếm (300 phòng, 3 giây); cập nhật buồng phòng một phòng và nhiều phòng qua lô; tạo đơn kéo thả (CMD-01); Check-out đặt Dirty đồng bộ, Đổi phòng và hoàn tác Check-out cập nhật buồng phòng cùng giao dịch của MOD-06 | Bộ phát EV-10 giả vì MOD-11 Đóng ngày làm ở đợt 4 (ST-M05-F03-08); bộ chạy GATE-05 giả cho NA-35 (ST-M05-F02-08) | 14 mã. OQ-M05-029 (đường dẫn `FixLink` sang MOD-02); OQ-M05-041 (Mở lại ngày có hoàn tác Dirty không); OQ-M05-001; M05-D1 (cột đối tượng của `BatchOperationItem`); M05-D2 (MOD-05 ghi ba cột `Room` trong giao dịch MOD-06) |
| MOD-07 Khai báo lưu trú | 58 (S 12, M 33, L 13) | 130 | MOD-06 VW-03, VW-04, VW-21 và EV-03, EV-04, EV-08, EV-19, EV-20, EV-25, EV-27, EV-28; MOD-03 VW-09, VW-18, EV-29 và GATE-11 (đăng ký thật); PLT-11 (tác vụ nền), PLT-14 (bộ chuyển đổi định dạng file) | Danh sách khách cần khai báo (làm mới từ sự kiện giao lặp và đảo thứ tự); xuất file khai báo bằng bộ chuyển đổi chạy thử; xác nhận đã khai báo, lỗi và khai báo lại; nhắc quá hạn; hạn khai báo và thời hạn lưu; dọn dữ liệu khi ẩn danh hoá hoặc gộp khách; danh sách khách giao cơ quan công an (M07-F07, tối đa 5.000 dòng mỗi lần xuất) | Bộ chạy GATE-05 và GATE-06 giả cho ST-M07-F04-04 và ST-M07-F01-10 (đợt 4); bộ chuyển đổi định dạng file chỉ là bản chạy thử (không dùng khai báo thật) | 16 mã. OQ-M07-001 (lược đồ XML của cổng khai báo, PC-1); OQ-M07-002 (hạn khai báo, pháp chế); OQ-M07-009 và OQ-M07-033 đến 036 (dọn dữ liệu cá nhân); M07-D3 (nhật ký core chép `IdentificationCard`, CO-3) |

Điều kiện đóng đợt 3: bước 3a và 3b xanh; chạy lại các kiểm thử hoãn từ đợt 1 và 2 đã đến lúc có module thật (mục 4.3).

### 3.4 Đợt 4 Ca, kho, khiếu nại và hoàn thiện Đóng ngày

Cả đợt: 144 (S 32, M 78, L 34), 324 điểm. Thứ tự trong đợt: MOD-10, MOD-12, MOD-13 làm song song; MOD-11 dựng khung đăng ký kiểm và bộ chạy sớm (ST-M11-F00-02 đến ST-M11-F00-08) để các module khác đăng ký kiểm; Đóng ngày đầu cuối làm cuối cùng khi mọi bên đăng ký đã có.

| Module | Story trong đợt | Điểm | Điều kiện bắt đầu | Kết quả có thể chạy được cuối đợt (demo) | Phần phải dùng bộ giả (stub) | Điểm mở chặn |
|---|---|---|---|---|---|---|
| MOD-10 Ca làm việc | 45 (S 9, M 23, L 13) | 107 | MOD-08 VW-05 (dạng gom và dạng danh sách) và GATE-07, GATE-09 (để thay `IShiftGateCheck` giả); MOD-02 VW-07; PLT-02, 05 và khoá chia sẻ `Shift` cùng `ILockManager` với MOD-08 | Mở ca, sửa tiền đầu ca, nộp két và chi tiền mặt, xem chênh lệch, đóng ca (đếm mù, yêu cầu duyệt, rút), duyệt, từ chối, đóng cưỡng bức, danh sách ca và báo cáo bàn giao, ngưỡng, danh mục ca; MOD-08 ghi và huỷ tiền mặt gắn `ShiftId` thật; phát EV-14; VW-11 | EV-10 và EV-11 từ MOD-11 (làm trong cùng đợt: cần ST-M11-F02-05 và ST-M11-F03-01 trước ST-M10-F07-02); bên nhận EV-14 của MOD-14 chưa có (đợt 5) | 8 mã. ND-3 (OQ-M10-034); OQ-M10-030 (số người dùng của khách sạn, core); OQ-M10-036 (đếm mù khi bật phân quyền); OQ-M10-044, OQ-M10-045 (không làm) |
| MOD-12 Kho tối thiểu | 44 (S 12, M 23, L 9) | 94 | MOD-08 phát EV-05 và EV-06 trong TX-05, TX-07, TX-21; MOD-02 `Product` và `Warehouse` (`KHO_CHINH`); MOD-11 VW-01 | Tồn kho theo sản phẩm; sổ biến động; nhập kho; chuyển kho (mỗi phiếu một sản phẩm); phiếu kiểm kê (lập, lấy lại tồn, gửi duyệt, duyệt, từ chối theo CF-21); bộ xử lý đồng bộ EV-05 và EV-06 thật trong giao dịch ghi tiền của MOD-08; EV-13 khi tồn nhỏ hơn 0; kiểm NA của kho | Bên nhận EV-13 của MOD-14 chưa có (đợt 5) | 9 mã. ND-4 (OQ-M12-018, OQ-M12-019); OQ-M12-029 (phiếu chuyển kho nhiều sản phẩm); OQ-M12-014 (bảng đệm tồn, đo trước); OQ-M12-023 |
| MOD-13 Khiếu nại và đền bù | 27 (S 8, M 16, L 3) | 52 | MOD-08 CMD-02 chế độ `Normal`, GATE-09, VW-22, VW-05; MOD-06 VW-04, VW-03, VW-21; MOD-01 `ComplaintCategory` (cần ít nhất một loại Sử dụng); MOD-03 EV-24 và GATE-11 | Ghi khiếu nại; đền bù bằng tiền qua CMD-02 trong TX-05 với trần theo bill; gắn và gỡ gắn đền bù và hoàn tiền; theo dõi xử lý (phân công, bắt đầu, xong, mở lại); danh sách và tìm kiếm; che mô tả khi khách ẩn danh hoá (EV-24) | Danh sách người dùng của core (CO-4) bằng bản giả; không có bên nhận EV-15 | 4 mã. OQ-M13-011 (thuế suất và tính chất kế toán của đền bù, kế toán thuế cùng GAP-17); OQ-M13-021; OQ-M13-025 |
| MOD-11 Đóng ngày, phần hoàn thiện (M11-F02 đến M11-F06 và khung chung) | 28 (S 3, M 16, L 9) | 71 | MOD-05 (NA-35), MOD-06 (5 mã NA), MOD-07 (NA-05, NA-31), MOD-08 (13 mã NA), MOD-10 (5 mã NA), MOD-12 (4 cặp NA) đã đăng ký kiểm; kết nối đọc riêng cho kiểm (PLT-17); core ghi nhật ký cùng giao dịch TX-08 và TX-18 | Đóng ngày: xem trước không khoá, 37 mã kiểm NA (31 cặp bắt buộc theo NA-32), lý do cho mã Cảnh báo cần lý do, niêm phong bốn số, phát EV-10; Mở lại ngày (đặt CF-30 tường minh khi kiểm thử vì mặc định 0); Sửa ngày hệ thống; nhật ký đóng ngày (VW-14); Rà soát dữ liệu; Đóng ngày xen ghi tiền, khoá phòng, lô, Huỷ và ghi lại | Cặp (NA-30, MOD-09) chưa có tới đợt 5: chọn phương án N1 hoặc N2 ở mục 5.3 (B7); bên nhận EV-10 và EV-23 của MOD-14 chưa có | 11 mã. OQ-M11-027 (nhật ký core cùng giao dịch, CO-7); OQ-M11-031, OQ-M11-032; OQ-M11-022 (chỗ lưu tạm kết quả xem trước); N-2 (kết nối đọc riêng), N-3 (31 cặp) |

Điều kiện đóng đợt 4: nhóm kiểm thử khó của bốn module xanh; 6 cặp đồng thời của mục 4.2 xanh; Đóng ngày đầu cuối thành công trên môi trường có đủ module (30 cặp thật cộng cặp NA-30 theo phương án N1 hoặc N2); các kiểm thử hoãn từ đợt 3 (bộ chạy cổng thật, `IShiftGateCheck` thật, bộ xử lý EV-05 và EV-06 thật) đã chạy lại.

### 3.5 Đợt 5 Hoá đơn (bản đầu D87), thông báo và báo cáo

Cả đợt: 243 (S 53, M 140, L 50), 533 điểm. Thứ tự: MOD-09 (bản đầu) và MOD-14 song song, rồi MOD-15.

| Module | Story trong đợt | Điểm | Điều kiện bắt đầu | Kết quả có thể chạy được cuối đợt (demo) | Phần phải dùng bộ giả (stub) | Điểm mở chặn |
|---|---|---|---|---|---|---|
| MOD-09 Hoá đơn điện tử, bản đầu D87 | 36 (S 10, M 16, L 10) | 82 | MOD-08 VW-05, VW-22; MOD-06 VW-03, VW-04, VW-21; MOD-03 VW-09, VW-18; MOD-11 VW-01 và EV-11; PLT-14 (bảng khả năng DC-21); MOD-03, MOD-06, MOD-08 đã đăng ký kiểm GATE-10 | Lập hoá đơn nháp từ bill của đơn hoàn tất (chọn bill, người mua điền sẵn, gộp dòng có trần, chia ngược chỉ theo thuế); sửa, xoá, Kiểm tra nháp; ánh xạ mức thuế; cấu hình nhà cung cấp (ba bộ chuyển đổi chỉ khai báo); danh sách, VW-12, nhật ký nhà cung cấp, bill đã khoá; GATE-10 chạy với ba bên đăng ký thật; NA-30 trả một dòng Đạt; kiểm vào GATE-06, GATE-07, GATE-09, GATE-11, GATE-12 | Không gọi mạng nhà cung cấp: bộ chuyển đổi `MINVOICE`, `FAST`, `VIETTEL` chỉ khai báo bảng khả năng. Kiểm thử cần dựng sẵn hoá đơn Signed và Issued bằng ghi thẳng cơ sở dữ liệu (ST-M09-F01-18, bảng 51 dòng cắt vế ký trong kế hoạch MOD-09) | 23 mã. OQ-M09-003 (mức thuế 0, kế toán thuế); OQ-M09-002 (ngày lập pháp lý, KT-2); OQ-M09-022 (gộp dòng đơn đoàn); OQ-M09-065; OQ-M09-068 (ghi khoá nhà cung cấp nguyên văn theo D90); HD-1 đến HD-3 và ND-5 chặn đợt nâng cấp D87 chứ không chặn bản đầu |
| MOD-14 Thông báo tự động | 47 (S 6, M 26, L 15) | 118 | MOD-03 VW-09 (đồng ý nhận thông báo); MOD-06 VW-03, VW-04, VW-21; MOD-02 VW-07; MOD-11 VW-01; PLT-03 (bên nhận không đồng bộ), PLT-11 (bộ lập lịch), PLT-14 | Mẫu và quy tắc thông báo; cấu hình nhà cung cấp; nhận 15 loại sự kiện (EV-01, 03, 09, 10, 12, 13, 14, 17, 18, 20, 23, 24, 26, 30, 32); gửi, tự thử lại, gửi lại; chống gửi trùng theo `DedupKey`; bộ lập lịch quét nhắc Check-in, Check-out, sinh nhật, hạn giữ phòng; cảnh báo vận hành nội bộ; khởi tạo bộ mẫu khi nhận EV-18 | Bộ chuyển đổi email và SMS giả (chưa chọn nhà cung cấp); EV-12 chỉ mô phỏng vì MOD-09 phát EV-12 sau khi có ký và phát hành (ST-M09-F02-06, đợt nâng cấp D87); không có EV-32 (MOD-16); khách sạn tạo từ đợt 1 chưa có bộ mẫu (xem mục 8.2, R-4) | 19 mã. OQ-M14-015, OQ-M14-045 (chọn nhà cung cấp email và SMS); OQ-M14-010, OQ-M14-041; OQ-M14-020, OQ-M14-053; OQ-M14-030, OQ-M14-031 (giờ yên tĩnh và bằng chứng đồng ý, PC-5); OQ-M14-012 |
| MOD-15 Báo cáo và Dashboard | 160 (S 37, M 98, L 25) | 333 | VW của MOD-01, 02, 03, 06, 07, 08, 11, 12 đã công bố đúng dạng (VW-05 đủ bốn dạng cùng `ReadMark`; VW-03 đếm nhóm); VW-12 của MOD-09 và VW-15 của MOD-07 cho F11 và F10. Nhóm báo cáo không đọc VW-12 có thể bắt đầu sớm hơn (mục 6.3) | 19 chức năng: công suất, ADR, RevPAR, doanh thu theo nhóm dịch vụ, sổ công nợ, khách đến và đi, Daily Flash, Night Audit, tồn kho, Dashboard, đối chiếu doanh thu và hoá đơn (phía bill chưa có hoá đơn), kiểm soát nội bộ, bốn thống kê, ba báo cáo chi tiết; Xem, Xuất, In; phép đo 366 ngày với 120,000 giao dịch | Bộ giả lập các VW cho kiểm thử hợp đồng (ST-M15-F00-24); phía hoá đơn của F11 (ST-M15-F11-02) chờ MOD-09 ký và phát hành | 17 mã. OQ-M15-017 (ánh xạ `TaxRateType`, kế toán thuế); OQ-M15-043 (cột Ghi chú của khách ẩn danh hoá, pháp chế); OQ-M15-046 (danh sách người dùng của core); OQ-M15-045, OQ-M15-051, OQ-M15-056 (đề nghị đổi hợp đồng); OQ-M15-021 (bốn hằng số) |

Điều kiện đóng đợt 5: nhóm kiểm thử khó của ba module xanh; phép đo AC-M15-182 và AC-M15-230 đến AC-M15-232 đạt trên dữ liệu quy mô; NA-30 trả Đạt trong Đóng ngày đầu cuối; mọi bộ giả còn lại trong sổ ở mục 3.7 đã được ghi nhận là chờ nhà cung cấp.

### 3.6 Sau đợt 5 và giai đoạn 2

| Phần | Story | Điểm | Nội dung | Chờ gì |
|---|---|---|---|---|
| Đợt nâng cấp D87 (hoá đơn điện tử) | 19 (S 1, M 7, L 11) | 59 | MOD-09: ký, phát hành, ký và phát hành một thao tác, thử lại và đối soát, điều chỉnh, thay thế, huỷ hoá đơn, kiểm tra kết nối, xem trước nháp, xem hoá đơn đã phát hành, NA-30 phần (a), (b), (c) thật, phát EV-12 (18 story). MOD-15: phía hoá đơn của báo cáo đối chiếu (`ST-M15-F11-02`) | Tài liệu API của M-Invoice, FAST, Viettel (HD-1 đến HD-3), ND-5, kế toán thuế (KT-1, KT-2, OQ-M09-003). Không đổi cấu trúc dữ liệu (CR-01) |
| Giai đoạn 2: MOD-16 Kết nối kênh bán (Hotel Link) | 36 (S 1, M 16, L 19) | 109 | MOD-16 (35 story) cùng điểm gắn CMD-08 của MOD-06 (`ST-M06-F02-10`). Không module nào phụ thuộc MOD-16 | HL-1 đến HL-8, KT-14, PC-12; chỉ bắt đầu khi MOD-01, 02, 03, 04, 06, 11 giai đoạn 1 đã xong |

### 3.7 Sổ bộ giả: tạo ở đợt nào, thay ở đợt nào

Mỗi bộ giả phải có bài kiểm thử "hợp đồng" chạy được cả với bản giả lẫn bản thật, để khi thay không phải viết lại kiểm thử. Khi một module thật xong, BMAD cập nhật cột "Điều kiện bắt đầu" của đợt sau và gạch bộ giả tương ứng.

| Mã | Bộ giả | Dùng ở | Thay bằng | Đợt thay |
|---|---|---|---|---|
| S-01 | Bảng giả đăng ký vào danh bạ khoá ngoại cho DC-12 | MOD-01, MOD-02 (đợt 1) | Khoá ngoại thật khi từng module tạo bảng; chạy lại ST-M01-F00-11 sau mỗi đợt | 2 đến 5 |
| S-02 | Bộ nhận EV-18 đồng bộ giả | MOD-02 (đợt 1) | M11-F01 (ST-M11-F01-01) | Cuối đợt 1 (E1) hoặc đầu đợt 2 (E2) |
| S-03 | VW-01 giả | MOD-02 khoá phòng (đợt 1) | VW-01 thật (ST-M11-F01-02) | 2 |
| S-04 | Bên đăng ký giả cho GATE-08 | MOD-02 (đợt 1) | ST-M06-F03-04 của MOD-06 | 3a |
| S-05 | Bên đăng ký giả cho GATE-11; bên nhận giả cho EV-24, EV-29, EV-30 | MOD-03 (đợt 2) | MOD-06 (ST-M06-F09-08, ST-M06-F09-09), MOD-07 (ST-M07-F06-01), MOD-13, MOD-09 (ST-M09-F01-13, ST-M09-F01-14), MOD-14 | 3a, 3b, 4, 5 |
| S-06 | Chạy thử GATE-10 giả với bên đăng ký của MOD-03, MOD-06, MOD-08 | Đợt 2 đến 4 | Chủ cổng MOD-09 (ST-M09-F01-06) | 5 |
| S-07 | Bên gọi VW-08 giả | MOD-04 (đợt 2) | MOD-06 (ST-M06-F00-10) và MOD-08 | 3a |
| S-08 | Bộ xử lý đồng bộ giả của MOD-05 cho EV-04, EV-08, EV-27 | MOD-06 (3a) | ST-M05-F03-05, ST-M05-F03-06, ST-M05-F03-07 | 3b |
| S-09 | Bộ xử lý đồng bộ giả của MOD-12 cho EV-05, EV-06 | MOD-08 (3a) | ST-M12-F05-01 đến ST-M12-F05-03 | 4 |
| S-10 | `IShiftGateCheck` giả trả `ShiftId` cố định | MOD-08 (3a) | ST-M10-F07-01 | 4 |
| S-11 | Bộ chạy GATE-05 và GATE-06 giả | MOD-05, MOD-06, MOD-07, MOD-08 (3a, 3b) | ST-M11-F00-03, ST-M11-F00-04 | 4 |
| S-12 | Bộ phát EV-10 và EV-11 giả | MOD-05 (3b) | ST-M11-F02-05, ST-M11-F03-01 | 4 |
| S-13 | Đăng ký NA-30 luôn Đạt (N1) hoặc danh sách bắt buộc rút gọn theo môi trường (N2) | MOD-11 (4) | ST-M09-F06-05 (kéo sớm, N1) hoặc bản thật ở đợt 5 | 4 hoặc 5 |
| S-14 | Bên nhận giả thay MOD-14 cho EV-01, 03, 09, 10, 12, 13, 14, 18, 20, 23, 24, 26, 30 | Đợt 1 đến 4 | MOD-14 (ST-M14-F02-05 đến ST-M14-F02-07, ST-M14-F06-02) | 5 |
| S-15 | Bộ chuyển đổi hoá đơn chỉ khai báo, nhà cung cấp giả lập | MOD-09 (5) | Bộ chuyển đổi gọi mạng khi có tài liệu | Sau 5 |
| S-16 | Bộ chuyển đổi email và SMS giả | MOD-14 (5) | Nhà cung cấp thật khi người dùng chọn | Sau 5 |
| S-17 | Bộ chuyển đổi định dạng file khai báo bản chạy thử | MOD-07 (3b) | Bộ đúng lược đồ khi OQ-M07-001 có lời đáp | Sau 3b, khi có lược đồ |
| S-18 | Adapter core giả (mọi quyền, nhật ký bộ nhớ, người dùng thử) | Đợt 0 trở đi | Core thật qua cùng giao diện (CO-1 đến CO-7) | Khi core sẵn sàng |
| S-19 | Bộ giả lập VW cho kiểm thử hợp đồng | MOD-15 (5) | VW thật của các module | 5 |

## 4. Cổng chất lượng cuối mỗi đợt

Nguồn: mục 7 của từng kế hoạch module (nhóm kiểm thử khó), mục 14 của file kiến trúc (chiến lược kiểm thử, hai phiên song song bắt buộc). Một đợt chỉ được coi là xong khi mọi mục ở 4.1 đạt và mọi dòng của đợt đó ở 4.2 xanh. Gặp lỗi do SRS (mâu thuẫn, thiếu) thì ghi vào mục 8 của kế hoạch module, không sửa SRS (`00_README-ke-hoach.md`).

### 4.1 Danh sách kiểm chung cuối mỗi đợt

- SRS không đổi: hợp đồng vẫn là bản 0.4.47 và các file `modules/MOD-xx_*/` của đợt không bị sửa trong đợt. Nếu chủ SRS sửa SRS giữa đợt thì chạy lại công cụ kiểm tra SRS của chủ SRS (nằm ngoài thư mục `SRS/docs/`), kết quả phải giữ 0 lỗi và 0 cảnh báo như trước; bản hợp đồng đổi số thứ hai thì rà lại mục 3 và 4 của kế hoạch module (RK-13, CR-08).
- Nhóm kiểm thử khó của mọi module trong đợt (mục 7 của kế hoạch module) xanh, kể cả các AC dải tương ứng (tên ca kiểm thử chứa mã `AC`).
- Kiểm thử đồng thời: mọi cặp hai phiên song song của đợt (4.2) chạy trên cùng loại cơ sở dữ liệu với môi trường chạy thật, không dùng cơ sở dữ liệu trong bộ nhớ; kết quả đúng một lần hợp lệ, không để dữ liệu lệch.
- Cách ly khách sạn: lệnh và truy vấn mang mã bản ghi của khách sạn khác bị từ chối ở backend (không chỉ ẩn nút), áp cho mọi `VW`, danh sách và tra theo `Id` mà module đợt đó công bố (INV-05, INV-16, INV-37).
- Ví dụ số tiền và số liệu: mọi AC có số cụ thể của module trong đợt xanh; từ đợt 3 chạy lại bảy ví dụ (a) đến (g) của hàm tính thuế phí và hai ví dụ chia ngược của hoá đơn khi có MOD-09.
- Lệnh lặp: gửi lại cùng `RequestId` sau commit trả kết quả cũ; `ERR-BUSY` và `ERR-DAY` không lưu.
- Sự kiện: giao lại cùng `EventId` không đổi kết quả; phong bì thiếu trường không làm hỏng bên nhận.
- Mã hành động: mọi điểm vào của module có mã hành động đúng phụ lục `04_phu-luc-ma-hanh-dong.md`; hằng số sinh từ phụ lục (RK-14).
- Tương thích hợp đồng: kiểm thử hợp đồng cho `VW`, `CMD`, `EV` mà module đợt đó công bố (cột công bố không đổi nghĩa, payload chỉ thêm trường); kiểm thử kiến trúc đọc `depends_on` không báo module tham chiếu ngoài khai báo.
- Bộ giả: cột "Phần phải dùng bộ giả" của đợt ở mục 3 và sổ ở mục 3.7 được cập nhật: bộ giả nào đã thay bằng bản thật, bộ giả nào còn.
- Kiểm thử hoãn từ đợt trước (4.3) đã chạy lại khi module thật có mặt.

### 4.2 Theo đợt: nhóm kiểm thử khó, cặp đồng thời, ví dụ số

Số AC lấy từ bảng ở mục 6 của `00_README-ke-hoach.md`; số nhóm kiểm thử khó đếm từ mục 7 của từng kế hoạch module. Tên nhóm ghi ở file module tương ứng.

| Đợt | AC của module trong đợt | Nhóm kiểm thử khó (số nhóm ở mục 7 kế hoạch module) | Cặp hai phiên song song phải xanh | Ví dụ số tiền hoặc số liệu |
|---|---|---|---|---|
| 1 | 329 (MOD-01 74, MOD-02 255) | MOD-01: 6 nhóm; MOD-02: 9 nhóm | Hai quản trị viên thêm cùng `Code` (đúng một bản ghi); thêm khách sạn một giao dịch kèm EV-18; khoá phòng và gia hạn bằng `RequestId`. Phần "khoá phòng song song với Check-in" chờ MOD-06 (4.3) | Tỷ giá: 25,000 sang 30,000 không cảnh báo, 160 sang 193 cảnh báo; thuế phí và quy ước nhập (MOD-02); nạp 47 dòng seed |
| 2 | 307 (MOD-03 190, MOD-04 117) cùng nhóm T-9 của MOD-11 | MOD-03: 8 nhóm; MOD-04: 9 nhóm; MOD-11: nhóm T-9 (ngày hệ thống và EV-18) | Hai phiên cùng sửa một khách (so sánh `UpdatedDate`); hai phiên Áp dụng giá; bật hai tiêu đề giá giờ cùng bộ ba | Chọn mốc giờ và vượt mốc cao nhất chuyển sang giá ngày; sao chép giá; VW-08 khoảng ngày đúng 720 ngày |
| 3 | 1142 (MOD-06 445, MOD-08 396, MOD-05 160, MOD-07 141) | MOD-06: 16 nhóm; MOD-08: 15 nhóm (T-1 đến T-15); MOD-05: 13 nhóm; MOD-07: 12 nhóm | 16 cặp: gán cùng một phòng cho hai đơn; Check-in cùng một phòng-đơn; Check-in hai phòng-đơn vào cùng một phòng (INV-15); Check-out với ghi tiền xen vào; Commit tính tiền phòng bấm hai lần; huỷ cùng một giao dịch hai lần; Check-out hai phòng cuối của một đơn; Huỷ hai phòng Booked cuối của một đơn; Check-out phòng cuối với ghi tiền hoặc hoàn tiền vào sổ quỹ chung; Check-out phòng cuối với huỷ giao dịch ở sổ quỹ chung; hai lô chồng nhau trên cùng phòng-đơn; hoàn tác Check-out với ghi tiền vào Folio; hai phiên ghi tiền phòng cùng phòng-đơn cùng ngày cùng loại gán (INV-28); hai phiên hoàn tiền vào cùng một bill; hai phiên điều chỉnh cùng một giao dịch gốc; điều chỉnh xen với huỷ giao dịch gốc | Bảy ví dụ (a) đến (g): giá 1,000,000, phí 5, thuế 10 cho 1,155,000; giá 100,000 `IsNET` true phí 5 thuế 8 cho 88,184, 4,409, 7,407; hàm đơn hoàn tất DC-16; hàm trạng thái đơn SM-01 sáu thứ tự; 100 phòng-đơn Check-in hoặc Check-out tối đa 60 giây; ô đếm 300 phòng trong 3 giây |
| 4 | 627 (MOD-10 161, MOD-12 168, MOD-13 92, MOD-11 206 cho cả module, nhóm T-9 đã chạy ở đợt 2) | MOD-10: 14 nhóm; MOD-12: 9 nhóm; MOD-13: 8 nhóm; MOD-11: 12 nhóm (T-1 đến T-12) | 6 cặp: Đóng ngày với ghi tiền xen vào; Đóng ngày giữa lúc một lô đang chạy; sửa ngày hệ thống với ghi giao dịch; Đóng ngày với khoá phòng xen vào (TX-11); Huỷ và ghi lại xen Đóng ngày (XF-32); hai phiên Ghi phiếu hoặc Duyệt trên cùng một phiếu kiểm kê. Thêm: mở ca đồng thời (T-1 của MOD-10), đóng ca xen ghi tiền, đền bù đồng thời vào cùng một bill | Tiền mặt kỳ vọng của ca (T-6 MOD-10); biên số lượng và ngưỡng CF-21 (MOD-12); trần đền bù (MOD-13); niêm phong bốn số NA-34 khớp sổ cái; Đóng ngày, Mở lại, Đóng không sinh lỗi trạng thái |
| 5 | 692 (MOD-09 256 cả module, MOD-14 182, MOD-15 254) | MOD-09: 9 nhóm; MOD-14: 9 nhóm; MOD-15: 22 nhóm | MOD-09 bản đầu: ẩn danh hoá và gộp khách đồng thời với lập nháp; hai người cùng sửa một nháp. Cặp "ký hoá đơn với ghi vào bill của hoá đơn" chờ đợt nâng cấp D87 (4.3) | Chia ngược: 1,155,000 thuế 10 cho 1,050,000 và 105,000; 100,000 phí 5 thuế 8 `IsNET` true cho 92,593 và 7,407; tổng báo cáo bằng đúng tổng `Total`, không tính lại; AC-M15-182 (366 ngày, 120,000 giao dịch) |
| Tổng giai đoạn 1 | 3097 | 171 nhóm | 22 trên 24 cặp của mục 14 file kiến trúc (16 ở đợt 3, 6 ở đợt 4); cặp đền bù vào cùng một bill của MOD-13 chạy thêm ở đợt 4; hai cặp còn lại chờ giai đoạn 2 (áp đơn kênh) và đợt nâng cấp D87 (ký hoá đơn với ghi vào bill) | Toàn bộ ví dụ số ở trên |

Ghi chú: MOD-09 có 256 AC cho cả bản đầu và đợt nâng cấp; AC của bản đầu phải "cắt vế ký" theo bảng ở `00_index.md` của MOD-09. Số AC ở cột 2 của đợt 5 vì vậy là cận trên của phần bản đầu.

### 4.3 Kiểm thử hoãn: viết sớm, chạy đầy đủ khi module thật có mặt

| Kiểm thử | Viết ở đợt | Chạy đầy đủ ở đợt | Lý do hoãn |
|---|---|---|---|
| MOD-02: khoá phòng song song với Check-in (AC-M02-055, ST-M02-F06-07) và GATE-08 với bên đăng ký thật | 1 | 3a | Cần MOD-06 (TX-03, ST-M06-F03-04) |
| MOD-01 và MOD-02: đếm tham chiếu, xoá và Ngừng sử dụng với khoá ngoại thật (ST-M01-F00-11) | 1 (bảng giả) | Chạy lại cuối mỗi đợt 2 đến 5 | Bảng của module sau mới có |
| MOD-03: nhóm đồng thời trên cùng khách; GATE-11 và EV-24, EV-29, EV-30 với bên đăng ký và bên nhận thật | 2 | 3a (MOD-06), 3b (MOD-07), 4 (MOD-13), 5 (MOD-09, MOD-14) | Bên đăng ký thuộc module đợt sau |
| MOD-04: đo VW-08 với MOD-06 và MOD-08 | 2 | 3a | Bên gọi VW-08 là MOD-06 và MOD-08 |
| MOD-06 và MOD-08: kiểm NA vào GATE-05, GATE-06 (ST-M06-F07-09, ST-M08-F09-05 đến ST-M08-F09-09, nhóm T-12 MOD-08) | 3a | 4 | Bộ chạy cổng thuộc MOD-11 hoàn thiện ở đợt 4 |
| MOD-05, MOD-07: NA-35, NA-05, NA-31, GATE-06 (ST-M05-F02-08, ST-M07-F04-04, ST-M07-F01-10) và EV-10 (ST-M05-F03-08) | 3b | 4 | Bộ chạy cổng và EV-10 thuộc MOD-11 đợt 4 |
| MOD-08: ghi và huỷ tiền mặt gắn `ShiftId` thật (T-3, T-8 phần ca) | 3a (với `IShiftGateCheck` giả) | 4 | Cổng ca thuộc MOD-10 |
| MOD-08 và MOD-12: bộ xử lý đồng bộ EV-05, EV-06 trong giao dịch ghi tiền; kiểm thử chung hai module | 3a (bộ nhận giả) | 4 | MOD-12 làm ở đợt 4 |
| MOD-11: Đóng ngày đầu cuối với đủ 31 cặp theo NA-32 (nhóm T-7) | 4 | 4 nếu kéo ST-M09-F06-05 (N1), 5 nếu cấu hình rút gọn (N2) | Cặp (NA-30, MOD-09) |
| MOD-03, MOD-06, MOD-08: GATE-10 chạy với bên đăng ký thật (ST-M03-F05-06, ST-M06-F07-10, ST-M08-F09-04) | 2, 3a | 5 | Chủ cổng GATE-10 là MOD-09 |
| MOD-14: nhận EV-12 thật; MOD-15: phía hoá đơn của F11 | 5 | Sau 5 (đợt nâng cấp D87) | MOD-09 chỉ phát EV-12 và có hoá đơn Issued sau khi có ký và phát hành |

## 5. Đường găng

### 5.1 Chuỗi phụ thuộc và khối lượng theo đợt

Ba số mỗi đợt, tính bằng script trên cột Phụ thuộc của bảng story (chỉ phụ thuộc trong cùng module; phụ thuộc giữa module do các điều kiện ở mục 3 và 5.3 thể hiện):

- Cận dưới: chuỗi story dài nhất (tổng điểm) của một module trong đợt, tức mức tối thiểu nếu làm song song hết mức.
- Cận trên: tổng các chuỗi dài nhất của các module nối tiếp nhau trong đợt, nếu mỗi module chờ module trước xong hẳn (MOD-05 và MOD-07 không phụ thuộc nhau nên đợt 3b không cộng).
- Mỗi luồng: điểm chia cho số luồng làm việc song song, làm tròn lên.

| Đợt | Điểm của đợt | Cận dưới: chuỗi dài nhất của một module | Cận trên: các chuỗi nối tiếp | Mỗi luồng khi 3 luồng | Mỗi luồng khi 4 luồng | Mỗi luồng khi 5 luồng |
|---|---|---|---|---|---|---|
| 1 | 248 | 28 | 40 | 83 | 62 | 50 |
| 2 | 207 | 22 | 42 | 69 | 52 | 42 |
| 3a | 589 | 36 | 66 | 197 | 148 | 118 |
| 3b | 252 | 36 | 36 | 84 | 63 | 51 |
| 4 | 324 | 22 | 43 | 108 | 81 | 65 |
| 5 | 533 | 30 | 54 | 178 | 134 | 107 |
| Cộng đợt 1 đến 5 | 2153 | 174 | 281 | 719 | 540 | 433 |

Kết luận: chuỗi story chỉ chiếm 8 đến 13 phần trăm khối lượng giai đoạn 1 (174 đến 281 trên 2153 điểm). Khối lượng lớn hơn chuỗi gấp nhiều lần, nên thời gian thực tế do số luồng song song và do các điểm nghẽn giữa module ở 5.3 quyết định; thêm người cho phần song song được (mục 6) nhưng không rút ngắn được các điểm nghẽn.

### 5.2 Chuỗi story dài nhất

Chuỗi dài nhất của mỗi module theo cột Phụ thuộc, kèm kích cỡ (cột Điểm là tổng điểm của chuỗi). Dòng "Check-out đầu cuối (3a)" nối hai module bằng ba cạnh ngoài module suy từ cột Phụ thuộc: ST-M06-F07-02 chờ cổng GATE-03 do ST-M08-F09-03 đăng ký; ST-M06-F07-01 chờ ST-M08-F09-01 và ST-M08-F09-02 (VW-06, VW-22).

| Chuỗi | Điểm | Số story | Story theo thứ tự phụ thuộc (kích cỡ) |
|---|---|---|---|
| MOD-01 (đợt 1) | 12 | 5 | M01-F00-01 (M) > M01-F00-02 (M) > M01-F01-02 (L) > M01-F01-03 (M) > M01-F01-07 (M) |
| MOD-02 (đợt 1) | 28 | 10 | M02-F00-01 (M) > M02-F00-03 (L) > M02-F02-01 (M) > M02-F03-01 (M) > M02-F05-01 (M) > M02-F05-02 (L) > M02-F05-03 (M) > M02-F05-08 (L) > M02-F05-09 (M) > M02-F05-14 (L) |
| MOD-03 (đợt 2) | 22 | 7 | M03-F00-01 (M) > M03-F03-01 (L) > M03-F03-02 (L) > M03-F03-03 (M) > M03-F03-04 (L) > M03-F03-07 (M) > M03-F03-11 (L) |
| MOD-04 (đợt 2) | 20 | 7 | M04-F00-01 (M) > M04-F02-01 (M) > M04-F02-02 (L) > M04-F02-03 (M) > M04-F02-05 (L) > M04-F02-06 (M) > M04-F02-09 (L) |
| MOD-11 phần M11-F01 (đợt 2) | 5 | 3 | M11-F00-01 (M) > M11-F01-01 (M) > M11-F01-04 (S) |
| MOD-06 (3a) | 32 | 9 | M06-F00-05 (M) > M06-F00-06 (L) > M06-F00-09 (L) > M06-F07-02 (L) > M06-F07-03 (L) > M06-F07-05 (L) > M06-F11-06 (M) > M06-F11-09 (L) > M06-F11-10 (L) |
| MOD-08 (3a) | 34 | 10 | M08-F00-07 (M) > M08-F00-04 (L) > M08-F00-05 (M) > M08-F00-06 (L) > M08-F02-01 (L) > M08-F02-03 (L) > M08-F08-02 (L) > M08-F08-04 (L) > M08-F08-06 (L) > M08-F08-07 (M) |
| Check-out đầu cuối nối MOD-08 và MOD-06 (3a), tới ST-M06-F07-13 | 34 | 9 | M08-F00-01 (L) > M08-F01-01 (M) > M08-F09-01 (L) > M08-F09-03 (L) > M06-F07-02 (L) > M06-F07-03 (L) > M06-F07-05 (L) > M06-F07-12 (L) > M06-F07-13 (L) |
| Chuỗi dài nhất của 3a khi nối hai module (kể cả thao tác hàng loạt) | 36 | 10 | M08-F00-01 (L) > M08-F01-01 (M) > M08-F09-01 (L) > M08-F09-03 (L) > M06-F07-02 (L) > M06-F07-03 (L) > M06-F07-05 (L) > M06-F11-06 (M) > M06-F11-09 (L) > M06-F11-10 (L) |
| MOD-05 (3b) | 25 | 9 | M05-F00-02 (M) > M05-F00-03 (M) > M05-F00-04 (L) > M05-F02-01 (L) > M05-F02-03 (M) > M05-F02-05 (L) > M05-F02-07 (M) > M05-F03-17 (S) > M05-F03-18 (L) |
| MOD-07 (3b) | 36 | 12 | M07-F00-01 (L) > M07-F01-01 (L) > M07-F01-02 (L) > M07-F02-01 (M) > M07-F02-02 (L) > M07-F02-03 (M) > M07-F02-05 (M) > M07-F02-04 (L) > M07-F02-06 (M) > M07-F06-01 (L) > M07-F06-05 (M) > M07-F06-06 (M) |
| MOD-10 (đợt 4) | 20 | 6 | M10-F00-03 (L) > M10-F02-01 (L) > M10-F02-02 (L) > M10-F02-03 (M) > M10-F02-05 (L) > M10-F02-06 (M) |
| MOD-12 (đợt 4) | 21 | 9 | M12-F02-01 (M) > M12-F04-01 (M) > M12-F04-02 (S) > M12-F04-03 (M) > M12-F04-05 (L) > M12-F04-06 (M) > M12-F06-02 (L) > M12-F06-05 (M) > M12-F06-06 (M) |
| MOD-13 (đợt 4) | 13 | 6 | M13-F01-01 (M) > M13-F01-03 (L) > M13-F03-01 (S) > M13-F03-02 (M) > M13-F03-05 (M) > M13-F03-06 (M) |
| MOD-11 phần hoàn thiện (đợt 4) | 22 | 8 | M11-F00-03 (M) > M11-F00-04 (L) > M11-F00-05 (M) > M11-F06-01 (L) > M11-F06-02 (M) > M11-F06-03 (M) > M11-F06-04 (L) > M11-F06-05 (M) |
| MOD-09 bản đầu D87 (đợt 5) | 24 | 7 | M09-F01-01 (L) > M09-F01-02 (M) > M09-F01-03 (L) > M09-F01-07 (L) > M09-F01-10 (M) > M09-F01-16 (L) > M09-F01-18 (L) |
| MOD-14 (đợt 5) | 22 | 8 | M14-F02-01 (M) > M14-F02-02 (M) > M14-F02-03 (M) > M14-F04-02 (L) > M14-F04-03 (L) > M14-F04-05 (M) > M14-F04-10 (M) > M14-F04-11 (L) |
| MOD-15 (đợt 5) | 30 | 9 | M15-F00-01 (M) > M15-F00-03 (L) > M15-F00-04 (M) > M15-F00-05 (L) > M15-F00-16 (L) > M15-F00-17 (M) > M15-F00-22 (L) > M15-F08-08 (L) > M15-F08-10 (L) |

### 5.3 Điểm nghẽn

| Mã | Điểm nghẽn | Chặn ai | Story và số liệu | Cách gỡ đề xuất |
|---|---|---|---|---|
| B1 | Đợt 0 chưa có story và chủ | Mọi module | 41 story ghi phụ thuộc nền tảng ở cột Phụ thuộc; 21 story cùng phạm vi PLT (60 điểm) | Lập epic nền tảng, tách story theo mục 2 và làm trước đợt 1; chốt chủ của các story trùng (mục 2.2) |
| B2 | EV-18 đồng bộ giữa MOD-02 và MOD-11 | Thêm khách sạn đầu tiên; mọi thứ cần một khách sạn thật | ST-M02-F01-08 và ST-M11-F01-01 (4 điểm); cả M11-F01 là 6 story, 8 điểm | Bộ nhận giả trong đợt 1; M11-F01 ngay sau MOD-02 (mục 3.2, phương án E1) |
| B3 | Chọn hệ quản trị cơ sở dữ liệu (RK-03) | MOD-06, MOD-08 (chỉ mục duy nhất có điều kiện INV-15, INV-28, INV-30; khoá chia sẻ giữ tới hết giao dịch) | ST-M06-F00-03, ST-M08-F00-01, ST-M08-F00-05 | Chốt ở đợt 0; thử trên đúng loại sản xuất (mục 2.3) |
| B4 | `ITaxCalculator` và hàm DC-04 | Mọi luồng ghi tiền: MOD-08 (CMD-02), MOD-06 (phí huỷ), MOD-13 (đền bù), MOD-09 (chia ngược) | ST-M08-F00-03 (2 điểm) rồi ST-M08-F00-06 (đường ghi chung CMD-02); chuỗi 12 điểm tới ST-M08-F00-06; công thức chờ KT-1 | Dựng giao diện và bộ ví dụ (a) đến (g) ở đợt 0; công thức đổi được sau giao diện (cột `TaxFormulaVersion`) |
| B5 | Cặp MOD-06 và MOD-08: Check-out cần cổng và số dư bill của MOD-08 | Check-out, Huỷ, NoShow, đơn hoàn tất, ba lệnh hoàn tác | Chuỗi 34 điểm: M08-F00-01 (L) > M08-F01-01 (M) > M08-F09-01 (L) > M08-F09-03 (L) > M06-F07-02 (L) > M06-F07-03 (L) > M06-F07-05 (L) > M06-F07-12 (L) > M06-F07-13 (L) | Làm trong một nhóm; công bố sớm VW-02, VW-03, VW-04 (MOD-06) và VW-06, VW-22, GATE-03, GATE-04 (ST-M08-F09-01 đến ST-M08-F09-03) trước phần còn lại |
| B6 | GATE-10: chủ cổng MOD-09 làm ở đợt 5, ba bên đăng ký làm ở đợt 2 và 3 | ST-M03-F05-06, ST-M06-F07-10, ST-M08-F09-04 không chạy trọn tới đợt 5 | 3 story đăng ký (4 điểm) và ST-M09-F01-06 (chủ cổng) | Sổ đăng ký cổng của PLT-12 có từ đợt 0; chạy thử bằng chủ cổng giả (S-06) tới đợt 5 |
| B7 | NA-32 buộc đủ 31 cặp (mã kiểm, module) mà cặp (NA-30, MOD-09) chỉ có ở đợt 5 | Đóng ngày đầu cuối ở đợt 4 trả vướng Chặn `KIEM_TRA_KHONG_DANG_KY` | 31 cặp: MOD-05 1, MOD-06 5, MOD-07 2, MOD-08 13, MOD-10 5, MOD-12 4, MOD-09 1; ST-M09-F01-01 và ST-M09-F06-05 (6 điểm); ST-M11-F00-06 | Phương án N1 (khuyến nghị): kéo hai story MOD-09 vào đợt 4, NA-30 đăng ký và luôn trả một dòng Đạt (BR-M11-083, D87). Phương án N2: danh sách bắt buộc là cấu hình theo môi trường, phát triển dùng bản rút gọn, môi trường thử và sản xuất bắt buộc đủ 31 cặp (kế hoạch MOD-11, N-3) |
| B8 | Bộ chạy GATE-05 và GATE-06 của MOD-11 làm ở đợt 4, trong khi các module đợt 3 đăng ký kiểm trước | MOD-05, MOD-06, MOD-07, MOD-08 | 9 story (27 điểm): ST-M05-F02-08, ST-M06-F07-09, ST-M07-F04-04, ST-M07-F01-10, ST-M08-F09-05 đến ST-M08-F09-09 | PLT-12 dựng khung ở đợt 0; kiểm thử bằng bộ chạy giả (S-11) rồi chạy lại ở đợt 4 |
| B9 | Kết nối đọc riêng cho kiểm trong TX-08 (kế hoạch MOD-11, N-2) | Mọi kiểm viết dạng tập; thời hạn CF-12 và CF-31 | ST-M11-F00-04 (bộ chạy song song), PLT-17 | Quyết định thiết kế ở đợt 0; kiểm thử với giao dịch đang giữ khoá độc quyền `TimeSystem` |
| B10 | Core chưa xác minh: ghi nhật ký cùng giao dịch (CO-7), `AuditLog` mang `HotelId` (CO-1), không chép giá trị cũ (CO-3) | TX-08, TX-18, EV-23 mã `GHI_LOI`, BR-M08-020, hành động ẩn danh hoá và gộp khách | ST-M11-F00-07, ST-M11-F02-02, ST-M08-F00-09, ST-M03-F00-04 | Một adapter với bản giả; ghi điểm mở khi tích hợp core thật (RK-10) |
| B11 | EV-10 và EV-11 do Đóng ngày phát (đợt 4) mà MOD-05 và MOD-10 nhận | ST-M05-F03-08 (bộ giả tới đợt 4), ST-M10-F07-02 | ST-M11-F02-05 (phát EV-10), ST-M11-F03-01 (phát EV-11) | Trong đợt 4 làm hai story này trước ST-M10-F07-02 (R-6) |
| B12 | Vòng phụ thuộc giữa ST-M08-F00-06 và ST-M08-F00-08 | Đường ghi chung CMD-02 và phát sự kiện của MOD-08 | 1 vòng trong toàn bộ bảng story | Làm hai story liền nhau hoặc tách phần phát sự kiện (R-1) |

## 6. Có thể làm song song

### 6.1 Độ rộng phụ thuộc của từng module

Tính từ cột Phụ thuộc (chỉ trong cùng module): "Tầng" là số tầng phụ thuộc (độ dài chuỗi tính theo số story); "Tầng rộng nhất" là số story nhiều nhất cùng tầng, có thể làm cùng lúc; "Bắt đầu ngay" là số story không phụ thuộc story nào khác của module.

| Module | Story | Số tầng phụ thuộc | Tầng rộng nhất (story cùng tầng) | Bắt đầu ngay (không phụ thuộc story khác) |
|---|---|---|---|---|
| MOD-01 | 38 | 5 | 14 | 3 |
| MOD-02 | 85 | 10 | 18 | 4 |
| MOD-03 | 47 | 7 | 10 | 3 |
| MOD-04 | 33 | 7 | 9 | 3 |
| MOD-05 | 55 | 9 | 15 | 5 |
| MOD-06 | 139 | 10 | 31 | 7 |
| MOD-07 | 58 | 12 | 12 | 5 |
| MOD-08 | 87 | 10 | 19 | 5 |
| MOD-09 | 54 | 12 | 13 | 5 |
| MOD-10 | 45 | 7 | 12 | 4 |
| MOD-11 | 34 | 9 | 6 | 3 |
| MOD-12 | 44 | 9 | 11 | 3 |
| MOD-13 | 27 | 6 | 8 | 4 |
| MOD-14 | 47 | 8 | 14 | 6 |
| MOD-15 | 161 | 10 | 31 | 5 |
| MOD-16 | 35 | 10 | 6 | 1 |

### 6.2 Phân luồng gợi ý theo đợt

Đề xuất ba đến năm luồng mỗi đợt, chia theo nhóm chức năng độc lập (không chia theo người). Điều kiện nối giữa các luồng lấy từ mục 9 của kế hoạch module. Điểm mỗi luồng do script cộng từ các story thuộc luồng; mọi story của đợt thuộc đúng một luồng.

| Đợt | Luồng | Nội dung | Story | Điểm | Bắt đầu khi |
|---|---|---|---|---|---|
| 1 | L1 | MOD-01 toàn bộ | 38 | 61 | Đợt 0 xong ở các PLT của mục 3.1 |
| 1 | L2 | MOD-02 khung bảng theo khách sạn, khách sạn, khu vực, tầng, loại phòng, mức thuế phí, kho (F00, F01, F02, F03, F04, F13, F16) | 34 | 66 | VW-10 của MOD-01 (ST-M01-F00-08); thêm khách sạn cần ST-M02-F13-01 và ST-M02-F16-01 (mục 9 kế hoạch MOD-02) |
| 1 | L3 | MOD-02 loại dịch vụ, dịch vụ, sản phẩm, gán dịch vụ (F09, F10, F11, F12) | 19 | 41 | Sau F13 và F16 của L2 (dịch vụ trước sản phẩm và gán dịch vụ) |
| 1 | L4 | MOD-02 phòng, khoá phòng, phòng thông nhau, ghi chú gắn phòng (F05, F06, F07, F08), gồm thao tác hàng loạt trên phòng | 26 | 65 | Sau khu vực, tầng, loại phòng của L2; khung lô PLT-04 và cổng PLT-12 |
| 1 | L5 | MOD-02 kiểm tra sẵn sàng khách sạn và sao chép danh mục (F14, F15) | 6 | 15 | Khi L2, L3, L4 đã có đủ nhóm bảng |
| 2 | L1 | MOD-03 khung, nhóm nguồn khách, đối tác (F00, F01, F02) | 15 | 29 | VW-07 của MOD-02; làm F01-02 (VW-09 nhóm a) sớm cho MOD-04 |
| 2 | L2 | MOD-03 khách và đồng ý nhận thông báo (F03, F04) | 16 | 44 | Sau F00 của L1 |
| 2 | L3 | MOD-03 ẩn danh hoá, gộp khách, sao chép hồ sơ (F05, F07, F08) | 16 | 47 | Sau F03 của L2 (khách); cổng GATE-11 dùng bên đăng ký giả |
| 2 | L4 | MOD-04 toàn bộ (giá ngày, giá giờ, phụ phí, VW-08) | 33 | 79 | Sau ST-M03-F01-02 của L1 |
| 2 | L5 | MOD-11 phần M11-F01 | 6 | 8 | Sau MOD-02 (E1: cuối đợt 1; E2: đầu đợt 2) |
| 3a | L1 | MOD-06 khung, xem đơn, tạo đơn, xếp phòng, sửa đơn, khách trong phòng (F00, F01, F02, F03, F04, F09) | 71 | 176 | MOD-04 VW-08, MOD-03 CMD-04 và CMD-09; công bố sớm khung nhìn (bước 3 mục 9 kế hoạch MOD-06) |
| 3a | L2 | MOD-06 Check-in, Đổi phòng, Check-out, Huỷ và NoShow, ba lệnh hoàn tác (F05, F06, F07, F08, F10, F14, F15) | 47 | 129 | Sau tạo đơn và khách trong phòng của L1; Check-out cần L4 (VW-06, VW-22, GATE-03, GATE-04) |
| 3a | L3 | MOD-06 thao tác hàng loạt, xếp phòng tự động, nhập danh sách khách (F11, F12, F13) | 20 | 52 | Sau Check-in, Check-out, Huỷ và NoShow của L2 (bước 13 và 14 mục 9 kế hoạch MOD-06) |
| 3a | L4 | MOD-08 khung, sổ cái, Folio, số dư và cổng, thanh toán, huỷ, chuyển trang, cấu hình (F00, F01, F09, F10, F03, F04, F05) | 52 | 133 | PLT-02, 03, 05, 16; VW-03 và VW-04 giả cho tới khi L1 công bố |
| 3a | L5 | MOD-08 ghi dịch vụ và bán hàng, tính tiền phòng hàng loạt, phiếu thanh toán, điều chỉnh sau Check-out, công nợ đối tác (F02, F06, F07, F08, F11) | 35 | 99 | Sau đường ghi chung CMD-02 (ST-M08-F00-06) của L4 |
| 3b | L1 | MOD-05 khung, bảng phòng theo tầng, cập nhật buồng phòng (F00, F02, F03) | 36 | 82 | MOD-06 đã công bố VW-02, VW-03; bộ xử lý đồng bộ gắn vào Check-out, Đổi phòng, hoàn tác |
| 3b | L2 | MOD-05 Lịch phòng và tạo đơn kéo thả (F01, F04) | 19 | 40 | Sau trạng thái hiển thị và ô đếm của L1; CMD-01 của MOD-06 |
| 3b | L3 | MOD-07 khung, danh sách, xuất file, xác nhận, cấu hình (F00, F01, F02, F03, F05) | 37 | 79 | MOD-06 VW-03, VW-21 và sự kiện; MOD-03 VW-18 |
| 3b | L4 | MOD-07 nhắc quá hạn, dữ liệu cá nhân, danh sách giao cơ quan công an (F04, F06, F07) | 21 | 51 | Sau làm mới hồ sơ của L3; bộ chạy cổng giả |
| 4 | L1 | MOD-10 toàn bộ | 45 | 107 | MOD-08 VW-05; thay `IShiftGateCheck` giả khi xong ST-M10-F07-01 |
| 4 | L2 | MOD-12 toàn bộ | 44 | 94 | MOD-08 phát EV-05, EV-06; thay bộ xử lý giả |
| 4 | L3 | MOD-13 toàn bộ cùng nhật ký đóng ngày (M11-F04) | 30 | 56 | MOD-08 CMD-02, VW-22; MOD-06 VW-04 |
| 4 | L4 | MOD-11 khung đăng ký kiểm, bộ chạy, Đóng ngày, Mở lại ngày, Sửa ngày hệ thống, Rà soát (F00, F02, F03, F05, F06) | 25 | 67 | Khung làm đầu đợt cho mọi module đăng ký; đầu cuối làm cuối đợt |
| 5 | L1 | MOD-09 bản đầu D87 | 36 | 82 | MOD-08 VW-05, VW-22; MOD-06; MOD-03; PLT-14 |
| 5 | L2 | MOD-14 toàn bộ | 47 | 118 | MOD-03 VW-09; bộ lập lịch PLT-11; có thể làm phần bảng và lệnh từ đợt 3 (mục 6.3) |
| 5 | L3 | MOD-15 khối nền F00 và báo cáo phòng-đêm, doanh thu, khách đến và đi, Night Audit, Dashboard (F00, F01, F02, F03, F04, F07, F08, F10) | 78 | 153 | VW-05 đủ bốn dạng, VW-03 đếm nhóm, VW-14; có thể sớm hơn (mục 6.3) |
| 5 | L4 | MOD-15 công nợ, tồn kho, đối chiếu hoá đơn, kiểm soát nội bộ, thống kê, danh sách chi tiết (F05, F06, F09, F11 đến F19) | 82 | 180 | VW-06, VW-20, VW-13, VW-12; phần phía hoá đơn của F11 chờ MOD-09 ký |

Phân bổ theo loại story (cột Loại của bảng story): luồng giao diện Angular và luồng kiểm thử có thể tách riêng khỏi luồng backend nếu BMAD chia đội theo tầng.

| Đợt | Giao diện (Angular) | Kiểm thử | Dữ liệu, lệnh, khung nhìn, sự kiện |
|---|---|---|---|
| 1 | 26 story, 49 điểm | 15 story, 33 điểm | 82 story, 166 điểm |
| 2 | 17 story, 36 điểm | 11 story, 28 điểm | 58 story, 143 điểm |
| 3a | 45 story, 105 điểm | 29 story, 74 điểm | 151 story, 410 điểm |
| 3b | 23 story, 46 điểm | 11 story, 25 điểm | 79 story, 181 điểm |
| 4 | 27 story, 58 điểm | 28 story, 57 điểm | 89 story, 209 điểm |
| 5 | 34 story, 83 điểm | 33 story, 73 điểm | 176 story, 377 điểm |
| Cộng đợt 1 đến 5 | 172 story, 377 điểm | 127 story, 290 điểm | 635 story, 1486 điểm |

### 6.3 Việc có thể bắt đầu sớm hơn đợt chính thức

Phần này là đề xuất của lộ trình; thứ tự đợt chính thức vẫn giữ.

- MOD-09 bản đầu D87, ngoài VW-10 và VW-07 đã có từ đợt 1, chỉ đọc VW-05, VW-22, VW-03, VW-04, VW-21, VW-09, VW-18 và VW-01, nên bắt đầu được ngay khi MOD-06 và MOD-08 đã công bố các khung nhìn này (cuối đợt 3a), song song với đợt 4. Lợi ích chính: kéo ST-M09-F01-01 và ST-M09-F06-05 (6 điểm) lên đợt 4 để Đóng ngày đủ 31 cặp (5.3, B7, phương án N1), và để ba bên đăng ký GATE-10 có chủ cổng thật sớm.
- MOD-15: khối nền F00 và các nhóm G1 đến G5 (phòng-đêm, doanh thu tổng gom, danh sách giao dịch, công nợ và bill, đặt phòng và khách; mục 9 kế hoạch MOD-15) đọc khung nhìn của MOD-01, 02, 03, 06, 08 và VW-01 của MOD-11; riêng F08 đọc thêm VW-14 (xong ở đợt 4). Có thể bắt đầu khi MOD-06 và MOD-08 đã công bố VW-03, VW-05, VW-06, VW-22 (cuối bước 3a), sớm hơn đợt 5 hai đợt. G6 (tồn kho, F09 và F12) chờ MOD-12 ở đợt 4; G7 (F10-04 chờ MOD-07; F11-02 chờ MOD-09 ký và phát hành) làm sau cùng.
- MOD-14 có thể làm bảng, lệnh quản trị mẫu và quy tắc, bộ dựng nội dung, hàng đợi gửi và bộ chuyển đổi giả (bước 1 đến 4 của mục 9 kế hoạch MOD-14) ngay từ đợt 3, vì các bước này chỉ cần MOD-02 và MOD-03 (đã xong ở đợt 2); các bộ nhận sự kiện, bộ lập lịch và cảnh báo vận hành (bước 5 đến 8) cần module phát sự kiện nên làm ở đợt 5.

## 7. Rủi ro và điểm mở chặn theo đợt

Gộp từ mục 8 của 16 kế hoạch module, mục 7 của `00_README-ke-hoach.md` và mục 20 của file kiến trúc. Chỉ liệt kê điểm chặn một phần việc hoặc cần người ngoài quyết; các điểm còn lại (mặc định đã áp, người dùng chỉ xem) nằm ở mục 8 của từng kế hoạch module, số mã ghi ở cột cuối của bảng mục 3. Mọi điểm đều có mặc định đang áp; người quyết đổi mặc định thì story ở cột "Chặn gì" đổi theo.

Cột "Ai quyết": người dùng; kế toán thuế (KT); pháp chế (PC); core (CO); nhà cung cấp (hoá đơn HD, kênh bán HL, email và SMS); kiến trúc (quyết định kỹ thuật của BMAD, do người dùng duyệt).

### 7.1 Rủi ro kỹ thuật theo đợt

Mã RK ở mục 20 của file kiến trúc (mức Cao hoặc Vừa là đánh giá của kế hoạch, không có trong SRS).

| Đợt | Rủi ro | Việc cần làm trong đợt |
|---|---|---|
| 0 | RK-03 (chỉ mục duy nhất có điều kiện), RK-09 (bộ giao sự kiện), RK-10 (core chưa xác minh), RK-13 (hợp đồng bản nháp) | Chốt hệ quản trị cơ sở dữ liệu; dựng PLT-03 kèm số đo tuổi sự kiện cũ nhất; mọi nhu cầu core qua adapter; ghi `contract: SRS-FLOWS@0.4.47` |
| 1 | RK-02 (bên nhận đồng bộ EV-18), RK-05 (đồng hồ UTC+7), RK-14 (485 mã hành động) | Bộ nhận giả có kiểm thử lỗi rollback; `IClock` dùng ngay cho kiểm ngày của form khách sạn; sinh hằng số mã hành động từ phụ lục |
| 2 | RK-11 (dữ liệu cá nhân nguyên văn, D90), RK-05 | Nhật ký core ghi số giấy tờ nguyên văn (OQ-M03-049): quyền đọc nhật ký ở core là điểm kiểm soát; VW-09 ép `HotelId` |
| 3 | RK-01 (thứ tự khoá), RK-02 (EV-04, EV-08, EV-27 đồng bộ vào MOD-05; EV-05, EV-06 vào MOD-12), RK-03, RK-04 (làm tròn tiền), RK-05, RK-06 (lô lớn), RK-12 (cổng khai báo chưa có lược đồ) | Dịch vụ khoá dùng chung; hai phiên song song cho cả 16 cặp; một hàm tính tiền; đo 100 phòng-đơn trong 60 giây; đo giao dịch Check-out khi có bộ xử lý đồng bộ |
| 4 | RK-07 (Đóng ngày giữ khoá độc quyền), RK-01, RK-02 (EV-05, EV-06 sang MOD-12), RK-09, RK-10 (nhật ký cùng giao dịch) | Đo thời gian 37 kiểm trên dữ liệu thật trước khi bật CF-30; kết nối đọc riêng; cảnh báo ở 15 phút (NA-33) |
| 5 | RK-08 (báo cáo chậm khi không có bảng đệm), RK-12 (hoá đơn, email, SMS chưa có tài liệu), RK-04, RK-15 | Phép đo 366 ngày; bộ chuyển đổi giả; chỉ mở bảng đệm EP-06 khi vượt 10 giây ba lần |
| Giai đoạn 2 | RK-12 (Hotel Link), RK-13 | Bộ chuyển đổi giả có cùng bảng khả năng; không giữ giao dịch khi gọi ngoài |

### 7.2 Điểm mở chặn

| Đợt | Mã | Nội dung | Mặc định đang áp | Ai quyết | Chặn gì |
|---|---|---|---|---|---|
| Mọi đợt | KT-1 (GAP-17), OQ-M08-001, OQ-M08-002, OQ-M02-005, OQ-M13-011 | Công thức thuế phí, kiểu làm tròn, tách ngược khi `IsNET` true, độ chính xác thập phân của `TaxRate` và `ServiceRate`, tính chất kế toán của đền bù | Công thức nối tiếp của DC-04, làm tròn nửa lên, `TaxRate` và `ServiceRate` kiểu `decimal(5,3)`, dịch vụ chỉ nhận thuế 0, 5, 8, 10; `ITaxCalculator` kèm cột `TaxFormulaVersion` | KT | Kiểu cột ở đợt 1; hàm tính ở đợt 3a; không chặn cài |
| Mọi đợt | CO-1, CO-3, CO-7 (RK-10) | `AuditLog` mang `HotelId`; hành động ẩn danh hoá và gộp không chép giá trị cũ; ghi nhật ký trong cùng giao dịch với bên ghi | Một adapter duy nhất; bản giả; nếu core không ghi cùng giao dịch thì ghi sau commit và ghi điểm mở | CO | TX-08 và TX-18 của MOD-11 (EV-23 mã `GHI_LOI`), BR-M08-020 (đợt 3a, 4) |
| Mọi đợt | CO-4, CO-6, OQ-M01-009 | Danh sách người dùng (người phụ trách khiếu nại, ô Người ghi); người dùng hệ thống cho tập lệnh nạp | Bản giả; `CreatedUser` của bản nạp trống được; ẩn ô Người ghi khi core chưa có (OQ-M15-046) | CO | MOD-13 (đợt 4), MOD-10 (OQ-M10-030), MOD-15 (đợt 5); seed của MOD-01 |
| 1 | ND-1 (OQ-M02-044, OQ-M02-045, OQ-M08-053 đến OQ-M08-055) | `PaymentRef` có bắt buộc khi ghi công nợ đối tác (Receivable) không | Hợp đồng giữ bật theo D88; MOD-08 đề nghị mặc định tắt cho Receivable, chưa áp | Người dùng | Cờ `Service.RequirePaymentRef` (đợt 1), CMD-02, GATE-09, CMD-06 (đợt 3a) |
| 1 | OQ-M01-007, OQ-M01-008, OQ-M01-016 | Danh sách 31 quốc tịch và dữ liệu khởi tạo; không nạp 249 mã ISO | 31 dòng đã chốt; thêm từng quốc tịch bằng tay | Người dùng | Nội dung seed (ST-M01-F01-06); không chặn cài |
| 1 | OQ-M01-012, OQ-M01-014 | `Currency` duy nhất; dòng nạp trùng tên có ghi `SeedLedger` không | Một bản ghi đại diện giữ mã tiền tệ; không ghi `SeedLedger`, lần chạy sau thử lại | Người dùng | Chỉ mục duy nhất của `Currency`; thuật toán nạp |
| 1 | OQ-M02-054 (cùng OQ-M04-021) | Ngưỡng cảnh báo giá bất thường thành tham số theo khách sạn | Không thêm; giữ hằng 50,000,000 ở MOD-04 | Người dùng | Không chặn (cần mã CF mới nếu đổi) |
| 1 | OQ-M02-009 | Cách tải `Logo` | Chọn tệp PNG hoặc JPG, lưu đường dẫn | Người dùng và kiến trúc | Cần dịch vụ lưu tệp của hạ tầng |
| 1 | OQ-M02-035, PC-6 | Ô nhập `ReservationRetentionYears` | Cột có sẵn và nhận qua API; chưa có ô nhập | PC | Không chặn |
| 2 | OQ-M03-006 | Dịch vụ tra cứu mã số thuế (tài liệu giao diện ngoài chưa có) | Ghi đè thẳng `Name` và `Address`, lỗi không chặn | Nhà cung cấp dịch vụ tra cứu, người dùng chọn có làm | ST-M03-F02-03, hoãn được |
| 2 | OQ-M03-023, 024, 037, 038, 045, 046; OQ-M03-040 | Nhật ký giữ giá trị cũ; đồng ý và miễn thông báo giao dịch; cơ sở pháp lý sao chép; thị thực; mẫu số giấy tờ; sức chứng minh của `ConsentSource`; ẩn danh hoá có xoá `IdentificationType` | Mặc định ghi ở `08_diem-mo.md` của MOD-03: mặc định chưa đồng ý; mẫu số chỉ cảnh báo mềm; giữ loại giấy tờ | PC và CO | Chữ cảnh báo, cấu hình; không chặn cài |
| 2 | ND-2 (OQ-M04-019), OQ-M04-001 | Thuê giờ vài phút trong ân hạn có trả giá mốc nhỏ nhất không; miền giá hợp lệ | Có trả, khách sạn muốn miễn thêm mốc 0 giờ giá 0; giá 0 hợp lệ kèm cảnh báo mềm | Người dùng | ST-M04-F02-05, ST-M04-F00-02 |
| 3 | ND-3 (OQ-M08-056, OQ-M08-059, OQ-M10-034) | Ô `HasRealCash` có áp cho huỷ giao dịch tiền mặt của ca người khác và cho Huỷ và ghi lại giao dịch tiền mặt của ca đã đóng không | Không có ô; dòng đảo dấu `HasRealCash` bằng 1 | Người dùng | CMD-02, CMD-03, XF-08, XF-22, XF-32, NA-13 (đợt 3a và 4) |
| 3 | OQ-M08-031, 034, 070, 062, 075 | Thu công nợ vượt công nợ còn lại; trả thay khách bỏ đi; sửa đảo dấu nhầm; số giấy tờ trên Phiếu thanh toán; mã lỗi thiếu `ExpectedBillBalances` | Chặn; ghi thanh toán thật kèm lý do; chưa làm (xử lý ngoài phần mềm); không thêm cột; `ERR-INPUT` không lưu `RequestId` | Người dùng | ST-M08-F11, F03, F08, F07 |
| 3 | OQ-M08-015, OQ-M08-025 | Mẫu in; phiếu thu và phiếu chi theo chế độ kế toán | In bằng hộp thoại in trình duyệt; chưa làm phiếu thu chi | KT và người dùng | Không chặn |
| 3 | OQ-M06-014 | Cách che `Reservation.Orderer*` khi nhận EV-24 | Ghi đè `OrdererFullName` bằng "ĐÃ ẨN DANH", xoá điện thoại và email, giữ `OrdererCustomerId` | PC | ST-M06-F09-08 (chặn một phần) |
| 3 | OQ-M06-047, PC-1, PC-2 | Ô Không có giấy tờ có giới hạn tuổi không | Áp mọi khách, ghi `AuditLog` mỗi lần; MOD-07 quyết định khai báo | PC | ST-M06-F09-06 (chặn một phần); `NoIdAgeThreshold` của MOD-07 |
| 3 | OQ-M06-054, OQ-M07-031 | Có cho gỡ khách cuối khỏi phòng-đơn Checkin | MOD-06 cấm; MOD-07 vẫn giữ dòng thiếu khách làm lưới an toàn | Người dùng | ST-M06-F09-04, ST-M07-F01-01 |
| 3 | OQ-M07-001 (PC-1) | Lược đồ XML của cổng khai báo lưu trú: tên và thứ tự phần tử, bảng mã quốc tịch và ngày, mã hoá ký tự, giới hạn số khách mỗi file, số phòng và ngày đi, trường bắt buộc theo loại khách và thị thực | Bộ chuyển đổi chạy thử: XML UTF-8, năm phần tử mỗi khách, tên phần tử tạm, tối đa 500 hồ sơ mỗi lô; thay khi có lược đồ hoặc file mẫu | PC cùng đơn vị quản lý cổng | ST-M07-F02-04, ST-M07-F02-05: không dùng khai báo thật (chặn một phần) |
| 3 | OQ-M07-002 (GAP-31), OQ-M07-009, OQ-M07-033 đến 036 | Hạn khai báo (23:00, 08:00 hôm sau, 12 giờ), thời hạn lưu số giấy tờ nguyên văn, dọn hồ sơ Đã khai báo, nhạy cảm của xuất và tải file | CF-04, CF-25 (10 năm), CF-47 (12 tuổi) theo hợp đồng; giữ tới hết CF-25 rồi tác vụ nền dọn | PC | Cấu hình, không chặn cài |
| 3 | OQ-M05-029, OQ-M05-041, OQ-M05-001 | Đường dẫn `FixLink` của NA-35 sang MOD-02; Mở lại ngày có hoàn tác Dirty không; làm mới định kỳ hay đẩy tức thời | Mở danh sách khoá của phòng; không hoàn tác; nạp lại 30 giây | Người dùng (đường dẫn do MOD-02 chốt) | ST-M05-F02-08 (chặn một phần) |
| 4 | ND-4 (OQ-M12-018, OQ-M12-019) | Phiếu kiểm kê Chờ duyệt mà khách sạn chỉ có một người có mã Duyệt: người lập hoặc người gửi tự Từ chối được không | Chưa: Duyệt và Từ chối đều cần người thứ hai; khách sạn một người để CF-21 trống | Người dùng | ST-M12-F06-02, ST-M12-F04-06 |
| 4 | OQ-M12-029, OQ-M12-014 | Phiếu chuyển kho nhiều sản phẩm; ngưỡng thêm bảng đệm tồn | Mỗi phiếu một sản phẩm; tính trực tiếp từ sổ, đo rồi mới thêm | Người dùng | ST-M12-F07-02, ST-M12-F07-04 |
| 4 | OQ-M11-027 (CO-7), OQ-M11-031, OQ-M11-032, OQ-M11-022 | Nhật ký core cùng giao dịch TX-08; CF-30 mặc định 0; NA-03 khách chưa đến là Chặn; chỗ lưu tạm kết quả xem trước | Cùng giao dịch và rollback nếu core từ chối; mặc định 0 (tắt Mở lại ngày tới khi nhập giờ); giữ Chặn; 60 phút, chỗ lưu dùng chung | CO, người dùng, kiến trúc | ST-M11-F02-02, ST-M11-F03-01, ST-M11-F06-01 |
| 4 | OQ-M10-036, OQ-M10-044, OQ-M10-045 | Đếm mù chỉ bảo vệ trong hộp thoại khi luồng phẳng; lịch phân ca; sửa ca định nghĩa đã chọn nhầm | Giữ như SRS; không làm lịch phân ca; không làm sửa ca định nghĩa | Người dùng | Không chặn |
| 5 | HD-1 đến HD-3 (OQ-M09-001, OQ-M09-041 đến 043), ND-5 (OQ-M09-069, OQ-M09-040, OQ-M09-047) | Tài liệu API huỷ, điều chỉnh, thay thế, tra cứu, mã lỗi của M-Invoice, FAST, Viettel; khoá `ApiUsername` của FAST có bắt buộc không; FAST chỉ một thuế suất mỗi hoá đơn | Khả năng chưa xác nhận khai là không có (DC-21); `MINVOICE`, `VIETTEL`, `FAST` đều bắt buộc `ApiUsername` và `ApiSecret`; bộ kiểm trước ký chặn khi nháp có nhiều thuế suất | Nhà cung cấp (HD) và người dùng (ND-5) | Đợt nâng cấp D87 (ST-M09-F02-01 đến F02-09, F03-01 đến F03-06, F01-19, F04-06, F06-07); bản đầu không gọi mạng |
| 5 | OQ-M09-003, OQ-M09-002 (KT-2), OQ-M09-022, OQ-M09-065, OQ-M09-011 | Mức thuế 0 ánh xạ một trong ba loại; thời điểm và ngày lập pháp lý; gộp dòng đơn đoàn; cận dưới `RetentionYears` | Phần trăm, mức 0 là `Percent0`, thuế chỉ 0, 5, 8, 10; `LegalInvoiceDate` ghi ở bước ký; gộp dòng tắt; nhận 1 đến 50 | KT | ST-M09-F01-04, ST-M09-F05-01 (cấu trúc đã dành chỗ nên đổi sau được) |
| 5 | OQ-M09-068 | Khoá, mật khẩu, token nhà cung cấp ghi nguyên văn trong nhật ký | Ghi nguyên văn theo D90; truy cập chỉ qua mã `M09-F06-VIEW_PAYLOAD` | Người dùng | Không chặn |
| 5 | OQ-M14-015, OQ-M14-045 | Nhà cung cấp email và SMS chưa chọn; giới hạn tốc độ; dạng địa chỉ kết nối | Giao diện bộ chuyển đổi một cột `ApiEndpoint` cộng `ExtraSettings`; bộ chuyển đổi giả | Người dùng chọn nhà cung cấp | ST-M14-F03-03, ST-M14-F04-03 (nhà cung cấp thật) |
| 5 | OQ-M14-010, 041, 020, 053, 012, 030, 031 | Bộ mẫu mặc định và tạo lại bản đã xoá; phạm vi EV-20 và đơn tạm giữ; HTML và nhiều ngôn ngữ; giờ yên tĩnh và bằng chứng đồng ý (PC-5) | Tạo theo mã khi nhận EV-18; EV-20 tắt; chỉ EV-01 bỏ qua đơn tạm giữ; văn bản thuần một ngôn ngữ | Người dùng; PC cho PC-5 | Cấu hình, không chặn cài |
| 5 | OQ-M15-017, OQ-M15-043, OQ-M15-046, OQ-M15-045, OQ-M15-051, OQ-M15-056, OQ-M15-021 | Ánh xạ `TaxRateType` theo kế toán thuế; cột Ghi chú của khách ẩn danh hoá; danh sách người dùng; công suất theo loại khi đổi phòng; `ReadMark` của VW-06, VW-20 và đọc lặp ngày D; bốn hằng số hiệu năng | Giữ định nghĩa hiện có; đặt cột Ghi chú sau một cờ; ẩn ô Người ghi nếu core chưa có; chấp nhận hạn chế kèm chú thích; đọc lại tối đa 5 lượt; gom hằng số vào một lớp | KT, PC, CO, người dùng (đề nghị đổi hợp đồng) | F11, F08, F17 đến F19, F01, F00-05, F00-26 |
| Giai đoạn 2 | HL-1 đến HL-8, KT-14, PC-12, OQ-M16-044 | Tài liệu API Hotel Link (định dạng, xác thực, thao tác, môi trường thử, đơn về, tần suất, chứng nhận PMS, mã dịch vụ, đối tác địa phương, nguồn OTA, giá từng đêm); hạch toán đơn kênh; bản sao dữ liệu cá nhân; tải tài liệu công khai về dạng tệp | Bộ chuyển đổi giả có cùng bảng khả năng như Hotel Link đã chạy thật (D82); chế độ Thử là chạy khô; đơn kênh không ghi thanh toán và không lập hoá đơn tự động (GAP-50) | Nhà cung cấp (Hotel Link và đối tác địa phương, HL-6 do người dùng liên hệ), KT, PC | Toàn bộ MOD-16; không chặn 15 module giai đoạn 1 |

### 7.3 Giai đoạn 2: điểm chờ nhà cung cấp kênh bán (HL-1 đến HL-8)

Chặn riêng MOD-16 (giai đoạn 2), không chặn 15 module giai đoạn 1. Bằng chứng hiện có lấy từ mã tích hợp Hotel Link do người dùng tự làm và đã chạy thật ở sáu thao tác (lấy token, lấy danh sách loại phòng, kéo đơn, xác nhận đã nhận, đẩy số phòng trống, lấy số phòng trống hiện có); chưa có tài liệu chính thức.

| Mã | Điều chưa biết | Mặc định tạm khi cài | Ai quyết | Story MOD-16 chịu ảnh hưởng |
|---|---|---|---|---|
| HL-1 | Định dạng truyền tin, cách xác thực chi tiết, tên thao tác, bảng mã lỗi, môi trường thử | Viết theo bộ chuyển đổi giả; bảng khả năng khai "Không" cho điều chưa xác nhận (BR-M16-138); API v2 dạng JSON qua HTTPS theo mã đã chạy | Nhà cung cấp (Hotel Link) | ST-M16-F00-03 đến F00-06, F01-02, F02-01, F00-11 |
| HL-2 | Đơn về: xác nhận đã nhận, đơn sửa và huỷ gửi toàn bộ hay phần chênh, phiên bản so sánh được không, kéo theo mốc không | `OrderVersion` dựng từ loại thông báo và băm nội dung chuẩn hoá (BR-M16-153); cửa sổ lùi 3 ngày | Nhà cung cấp (Hotel Link) | ST-M16-F00-06, F06-01, F06-02 |
| HL-3 | Giới hạn tần suất, kích thước một lần đẩy, đẩy toàn bộ hay phần thay đổi, xử lý dữ liệu trùng | `MaxDaysPerCall` 10 (khoảng 1 đến 31), nhịp 3 giây, chu kỳ đẩy mặc định 5 phút | Nhà cung cấp (Hotel Link) | ST-M16-F00-05, F04-02, F04-03 |
| HL-4 | Quy trình chứng nhận PMS, môi trường thử, thủ tục kích hoạt qua đối tác địa phương | Chế độ Thử là chạy khô; điều kiện chạy thật theo BR-M16-033 và XF-37 bước 5 | Nhà cung cấp và đối tác địa phương | ST-M16-F01-02, F00-11 |
| HL-5 | "Mã dịch vụ" của Hotel Link là gì | Không ánh xạ dịch vụ; lưu tham khảo ở `ChannelInboxExtra` (BR-M16-155, EP-22) | Nhà cung cấp (Hotel Link) | ST-M16-F00-06, F02-01 |
| HL-6 | Đối tác địa phương của Hotel Link tại Việt Nam | Không ảnh hưởng thiết kế; ảnh hưởng ngày chạy thật; không ghi tên vào tài liệu | Người dùng liên hệ | ST-M16-F00-11 |
| HL-7 | Danh sách nguồn (OTA) kênh ghi trong đơn và cách lấy | Ánh xạ nguồn tuỳ chọn; thiếu thì dùng nguồn đặt phòng mặc định của kết nối (CF-38) | Nhà cung cấp (Hotel Link) | ST-M16-F02-01, F06-02 |
| HL-8 | Cách kênh trả giá từng đêm, thuế và tiền kênh thu hộ trong đơn | Chỉ lưu tham khảo (GAP-50); giá từng đêm là giá phòng-đơn (D57); giá đẩy gồm thuế phí theo D61 chỉ khi khả năng đẩy giá là Có | Nhà cung cấp (Hotel Link) và KT (KT-14) | ST-M16-F06-02, F07-01 |

## 8. Mâu thuẫn và chỗ lạ của SRS

Không sửa SRS. Mỗi dòng là điều các kế hoạch module đã ghi ở mục 8 (nơi nêu là mã story hoặc mục của kế hoạch); cột cuối là đề xuất xử lý khi cài, để chủ SRS xem và quyết.

### 8.1 Do các kế hoạch module ghi

| Nơi | Nội dung | Đề xuất xử lý khi cài |
|---|---|---|
| `README.md`, `00_danh-sach-module.md` (MOD-01, MOD-02, MOD-03, MOD-12, MOD-04, MOD-14) | Số chức năng và luồng chuẩn lệch số thực: MOD-02 ghi 15 (thực 16, có M02-F16), MOD-03 ghi 8 (thực 7, M03-F06 đã bỏ theo D90), MOD-12 ghi 6 (thực 7, có M12-F07), MOD-04 ghi 11 luồng (thực 12), MOD-14 ghi 18 hoặc 20 luồng; MOD-03 mục 5.2 còn ghi "không có `HotelId`" trong khi D75 đã thêm | Lấy `00_index.md` của từng module làm nguồn; đếm lại bằng công cụ trước khi lập kế hoạch kiểm thử theo luồng |
| DC-12 và BR-M01-027 (MOD-01, MOD-02) | Hợp đồng loại bảng nối thuần (`RoomAdvancedNote`, `RoomConnection`, `ProductsService`) khỏi số đếm của bản ghi chủ, nhưng BR-M01-027 chặn xoá `AdvancedNote` khi còn dòng nối | Hàm đếm tính dòng nối khi đếm cho `AdvancedNote`; người duyệt xác nhận |
| BR-M01-033 (MOD-01) | Nêu bảng `StayDeclaration` trong kết quả đếm khi hợp đồng chưa chốt tên bảng hồ sơ khai báo | Tên bảng có hiệu lực khi MOD-07 đăng ký khoá ngoại vào danh bạ của hàm đếm |
| BR-M02-094 và EV-18 (MOD-02, MOD-11) | Cận ngày 2000-01-01 đặt ở hai nơi (form khách sạn và bộ nhận EV-18) | Dùng một hằng dùng chung |
| OQ-M02-005, OQ-M08-002 (MOD-02, MOD-08) | `Service.TaxRate` và `ServiceCharge` là `decimal(5,2)`, `TaxAndServiceCharge.Percentage` là `decimal(5,3)`, `Transaction.ServiceRate` có 3 chữ số: kiểu chưa thống nhất | Chốt một kiểu trước khi tạo bảng đợt 1; mặc định `decimal(5,3)` cho cột lưu, nhập tối đa 2 chữ số thập phân |
| `Partner.TaxCode` và `Hotel.TaxCode` (MOD-03, MOD-02) | Mã số thuế tối đa 20 ký tự ở người mua, 50 ký tự ở người bán | Nếu MOD-09 lấy mã số thuế bên bán từ `Hotel` thì kiểm giới hạn riêng từng bên |
| BR-M03-138 (MOD-03) | Chặn ghi khi xem khách sạn khác chỉ nêu ở giao diện, chưa nêu máy chủ | Máy chủ cũng từ chối (INV-05) |
| BR-M04-073, `TicketPriceEALCheckIn` (MOD-04) | Dạng khoảng ngày của VW-08 "xây và nghiệm thu ở giai đoạn 1" dù người dùng là MOD-16 giai đoạn 2; tên bảng chứa cả phụ phí về muộn | Xếp story vào đợt 2 cùng module; giữ tên bảng |
| M05-D1 (MOD-05) | `BatchOperationItem` do nền tảng làm chủ nhưng MOD-05 cần dòng là phòng và từ hộp thoại đơn là phòng-đơn ánh xạ sang phòng; SRS chưa nêu cột đối tượng dòng | Chốt cột kiểu đối tượng và mã đối tượng trong PLT-04 trước ST-M05-F03-09 |
| M05-D2 (MOD-05) | MOD-05 làm chủ ba cột của `Room` (thuộc MOD-02); ba bộ xử lý đồng bộ ghi cột này bên trong giao dịch của MOD-06 trong khi D23 nói ghi chéo qua `CMD` và MOD-05 không công bố `CMD` | Bộ xử lý sự kiện chạy cùng kết nối và cùng giao dịch với bên phát; nếu mỗi module một ngữ cảnh dữ liệu riêng thì cần giao diện ghi ba cột do MOD-05 công bố |
| M06-D1 (MOD-06) | Hàng GAP-22 của hợp đồng 0.4.39 còn ghi "chưa có khách" cho cảnh báo mềm Check-in, trong khi D88 chuyển thành điều kiện chặn giấy tờ khách | Cài theo BR-M06-181 và GATE-02 |
| M06-D2 (MOD-06, MOD-08) | `depends_on` của MOD-06 không có MOD-08 nhưng MOD-06 đọc VW-06, VW-22, gọi CMD-02, và MOD-08 đăng ký kiểm vào bốn cổng của MOD-06 | Đặt hai module trong một nút phụ thuộc; công bố giao diện nhỏ cho VW-06, VW-22, CMD-02; kiểm thử kiến trúc nhận ngoại lệ có tên (mục 3.1 hợp đồng) |
| M06-D3 (MOD-06) | CMD-08 và BR-M06-166 đến 170 nằm trong MOD-06 giai đoạn 1 nhưng MOD-16 là giai đoạn 2; ô `OnlineCode` nhập tay dùng chỉ mục duy nhất INV-30 từ giai đoạn 1 | Cài chỉ mục và ô nhập tay ở giai đoạn 1; hoãn ST-M06-F02-10 |
| OQ-M06-054 và OQ-M07-031 (M06-D4, M07-D5) | Hai điểm mở cùng câu hỏi, mặc định khác nhau: MOD-06 cấm gỡ khách cuối, MOD-07 giữ dòng thiếu khách | Cài MOD-06 theo cấm, MOD-07 vẫn giữ dòng thiếu khách cho dữ liệu cũ |
| M06-D5 (MOD-06) | `ReservationRoomPrice` là bảng chỉ ghi thêm với hai cột audit nhưng vẫn cho đổi `Price` từ ngày hệ thống và đặt `IsEffective`, không có cột người sửa | Bắt buộc ghi `AuditLog` mỗi lần đổi giá; có thể cần thêm cột người sửa |
| M06-D6 (MOD-06) | Mã lỗi đặt quá giới hạn CF-16: biểu mẫu dùng `ERR-LIMIT`, CMD-08 dùng `VUOT_GIOI_HAN` | Một ánh xạ nội bộ giữa hai tên; không đổi hành vi |
| M07-D1, M07-D2 (MOD-07) | `05_du-lieu.md` thiếu tên cột và kiểu của bốn bảng (nằm rải ở file chức năng); hai thang ngày (ngày đến theo đồng hồ UTC+7 so với ngày hệ thống của GATE-06 và bộ lọc) | Đối chiếu một lần khi tạo lược đồ; cần ví dụ số xác nhận (ngày hệ thống 18, ngày đồng hồ 19) trước ST-M07-F01-10 và ST-M07-F07-01 |
| M07-D3 (MOD-07, core) | BR-M07-002 và BR-M07-004 cấm số giấy tờ có trong nhật ký thao tác, nhưng nhật ký trước và sau tự động của core có thể chép cột `IdentificationCard` | Hỏi core (CO-3): loại cột khỏi nhật ký của bảng `StayDeclaration`, hoặc ghi rõ là chấp nhận |
| M07-D4 (MOD-07) | Hồ sơ có `ErasureRequestedAt` không hiện ở ba màn nhưng vẫn chặn sửa ngày hệ thống (GATE-06) | Đã chấp nhận có điều kiện (0.4.45); kèm hướng dẫn vận hành |
| S-1 (MOD-08) | `05_du-lieu.md` và AC-M08-002 nói sổ cái có "ba cột" đổi được, BR-M08-002 và INV-01 nói "bốn cột" | Cài bốn cột; cặp liên kết huỷ tính hai cột |
| S-2 (MOD-08) | BR-M08-170 nói ràng buộc tiền phòng trùng chỉ áp cho giao dịch sau thời điểm nâng cấp (CR-09) trong khi hệ thống mới bắt đầu bằng cơ sở dữ liệu trắng | Áp cho mọi dòng, không cần mốc thời điểm nâng cấp |
| S-3 (MOD-08) | `Transaction.DateSystem` khai `datetime2` lưu 00:00:00 trong khi mọi so sánh theo phần ngày | Cài đúng SRS và luôn so theo phần ngày qua một hàm dùng chung; kiến trúc xét kiểu ngày nếu hợp đồng cho đổi |
| OQ-M08-055 so với OQ-M02-044 (MOD-08, MOD-02) | MOD-08 đề nghị mặc định tắt `RequirePaymentRef` cho Receivable; hợp đồng và MOD-02 giữ bật | Giữ bật cho tới khi ND-1 có lời đáp |
| Thứ tự đợt của chủ GATE-10 (MOD-09) | MOD-09 là chủ GATE-10 và làm ở đợt 5 trong khi MOD-03, MOD-06, MOD-08 (đợt 2 và 3) phải đăng ký kiểm | Sổ đăng ký cổng của PLT-12 có từ đầu để module làm trước khai báo kiểm; chủ cổng chạy ở đợt 5 (EP-12) |
| Bảng "AC đợt 1 cần cắt vế ký" (MOD-09) | 51 dòng, nhiều AC dựng sẵn dữ liệu bằng ghi thẳng cơ sở dữ liệu; cột `Action` của `EInvoiceProviderLog` có giá trị 7 và 8 nhưng `05_du-lieu.md` không liệt kê đủ 1 đến 6 | Tính bộ công cụ dựng dữ liệu kiểm thử vào ST-M09-F01-18; lấy bảng giá trị ở `04_F02`, `04_F06`, `06_tich-hop.md` |
| OQ-M10-021, OQ-M10-043, mã NA-14 (MOD-10) | OQ-M10-021 vẫn mở dù BR-M10-081 đã nêu; OQ-M10-043 lo trường hợp Close có từ trước `ShiftDayCut` trong khi hệ thống bắt đầu từ cơ sở dữ liệu trắng; mã vướng `CA_NGUOI_DONG_QUA_24H` còn chữ 24 dù ngưỡng do CF-45 cấu hình | Cài theo BR-M10-081; không cài đường nâng cấp; giữ tên mã, thông điệp hiện số giờ cấu hình |
| S-1 đến S-5 (MOD-11) | MOD-09 ở đợt 5 sau khi MOD-11 hoàn thiện ở đợt 4 trong khi NA-30 của MOD-09 nằm trong danh sách bắt buộc NA-32; `HighWarningCount` không có cột; `NightAuditLog` dùng `UserId` thay `CreatedUser`; CF-30 mặc định 0 từ 0.4.46 nhưng AC Mở lại ngày vẫn dùng "24 giờ"; `used_by` thiếu MOD-10 | Xem 5.3 B7; tính từ `CheckSummary`; giữ `UserId`; mọi kiểm thử Mở lại ngày đặt CF-30 bằng 24 tường minh; coi MOD-10 là bên dùng |
| MOD-12 | Số chức năng và AC lệch giữa tài liệu; `Service.WarehouseId` trống nghĩa là Kho chính nhưng MOD-12 cần Kho chính tồn tại trước khi nhận EV-05; kho đích có thể ngừng sử dụng giữa lúc kiểm và lúc ghi (TX-28 chỉ nêu khoá `Product`) | Kiểm tồn tại Kho chính ở bước 1; đọc lại trạng thái kho đích trong cùng giao dịch trước khi ghi; xác nhận với chủ SRS |
| MOD-13 | `AssignedUserId` cần danh sách người dùng của core nhưng chưa có tên giao diện chuẩn | Đặt tên `IUserDirectory` ở đợt 0 (PLT-09) |
| MOD-14 | `NotificationLog` chỉ có `CreatedDate`, lệch quy ước audit; `depends_on` chỉ có bốn module dù nhận sự kiện từ MOD-09, 10, 12, 16 | Dựa vào `AuditLog` của core để truy người bấm Gửi lại; không khai thêm phụ thuộc (CR-06) |
| BR-M15-006, BR-M15-154, AC-M15-254, làm tròn số âm, `ReadMark`, 60 giây (MOD-15) | F12 ghi là chức năng một ngày nhưng dùng khoảng ngày; "đợt 1" D87 trùng chữ với đợt xây dựng; AC-M15-254 nằm ở file F07 nhưng kiểm cả F08, F10; "nửa lên" không nói số âm; `ReadMark` không lưu ở máy chủ nhưng AC lật trang cần cùng mốc; 1,200 trang tuần tự trong 60 giây chưa có số đo | F12 theo khoảng ngày mặc định ba tháng; gọi là "bản đầu D87"; story F07 và F10 cùng trỏ AC-M15-254; làm tròn xa số 0 (cần xác nhận); lần Xem trả `readMark` và giao diện giữ, gửi lại khi lật trang; đo sớm bằng ST-M15-F00-26 |
| MOD-16 | Hotel Link chỉ cho đẩy số phòng trống nhưng hợp đồng vẫn bắt chọn nhóm nguồn khách tra giá (OQ-M16-053) và có hành động Đóng bán; tên thao tác suy từ mã người dùng tự làm | Cài đầy đủ nhưng khoá theo khả năng; kiểm lại khi có tài liệu |

### 8.2 Phát hiện thêm khi ghép lộ trình

Các điều dưới đây không có trong mục 8 của kế hoạch module; lộ trình phát hiện khi đối chiếu bảng story và cột Phụ thuộc giữa các file. Cần chủ kế hoạch module xác nhận.

| Mã | Nơi | Nội dung | Đề xuất xử lý khi cài |
|---|---|---|---|
| R-1 | ST-M08-F00-06, ST-M08-F00-08 | Cột Phụ thuộc của hai story chỉ vào nhau: F00-06 (đường ghi chung CMD-02) liệt kê F00-08, còn F00-08 (phát EV-05, EV-06, EV-07, EV-26) liệt kê F00-06 | Làm hai story trong một lát; hoặc tách phần phát sự kiện khỏi đường ghi chung; hoặc coi là một story liền |
| R-2 | ST-M05-F03-09, ST-M06-F11-01 | MOD-05 phụ thuộc khung lô nằm trong MOD-06 (F11-01) trong khi MOD-02 (đợt 1) và MOD-03 (đợt 2) đã dùng khung lô DC-13 trước MOD-06 | Khung lô là của nền tảng nên dựng ở đợt 0 (PLT-04); đổi phụ thuộc của ST-M05-F03-09 và ST-M06-F11-01 sang PLT-04 |
| R-3 | Mục 2.2 (story của MOD-01, 02, 03, 05, 06, 07, 08, 10, 11) | 21 story làm lại phạm vi PLT-01, 02, 03, 04, 05, 12, 13 theo kiểu riêng của từng module (khung `RequestId`, khoá, cổng, lô, bộ phát sự kiện) | Chốt chủ ở đợt 0; module chỉ giữ phần riêng |
| R-4 | ST-M14-F01-05 (MOD-14) | MOD-14 tạo bộ mẫu và quy tắc khi nhận EV-18 nhưng làm ở đợt 5, nên khách sạn tạo ở đợt 1 đến 4 không có mẫu và quy tắc thông báo | Khi cài MOD-14 chạy hàm khởi tạo theo mã (tìm theo mã trước khi tạo) cho mọi khách sạn đã có; hoặc làm lại dữ liệu thử |
| R-5 | Mục 6.1 file kiến trúc, NA-33, DC-18 | Sự kiện có bên nhận ở module chưa cài (EV-18 và EV-24 sang MOD-14, EV-10 sang MOD-05, MOD-10 và MOD-14) nằm "chưa giao" trong `EventOutbox`, làm NA-33 và hàm DC-18 báo cảnh báo ở Đóng ngày đợt 4 | Quy ước môi trường phát triển (đề xuất, không có trong SRS): bộ giao sự kiện chỉ tính bên nhận đã đăng ký trong bản dựng, sự kiện cho bên nhận chưa cài đánh dấu đã giao ngay như bên nhận `-`; chạy thật chỉ khi mọi module giai đoạn 1 có mặt |
| R-6 | ST-M10-F07-02, ST-M11-F02-05, ST-M11-F03-01 | Vòng điều kiện trong đợt 4: MOD-10 nhận EV-10 và EV-11 do MOD-11 phát, còn MOD-11 cần MOD-10 đăng ký kiểm | Thứ tự: MOD-11 khung và hai story phát sự kiện trước, MOD-10 F07-02 sau, MOD-11 Đóng ngày đầu cuối cuối cùng |
| R-7 | Kế hoạch MOD-09, MOD-15 | Dùng "đợt 1" và "đợt sau" (MOD-09), "đợt 1 theo D87" và "đợt nâng cấp D87" (MOD-15) cho bản đầu và nâng cấp hoá đơn, trùng chữ với đợt xây dựng 1 đến 5 | File này gọi là "bản đầu D87" và "đợt nâng cấp D87" |
| R-8 | Mục đầu file này | Thang kích cỡ story khác nhau giữa các kế hoạch module | Tính lại kích cỡ khi BMAD tạo story; dùng điểm ở đây để so khối lượng sơ bộ |

## 9. Cách nạp vào BMAD theo từng đợt

Nguyên tắc (đề xuất): nạp theo đợt, mỗi đợt chỉ nạp các module của đợt đó cùng kiến trúc; phần của các đợt trước không nạp lại mà chỉ giữ "danh sách công bố thực tế" (khung nhìn, lệnh, sự kiện, cổng đã cài và bộ giả còn lại). Sau mỗi đợt cập nhật phần phụ thuộc rồi mới nạp đợt kế.

Phần nạp chung cho mọi đợt (nạp một lần ở đợt 0): `06_ke-hoach-code/00_README-ke-hoach.md`, `06_ke-hoach-code/01_kien-truc-va-quy-uoc-ky-thuat.md`, `06_ke-hoach-code/02_lo-trinh-theo-dot.md` (file này), `README.md`, `00_danh-sach-module.md` mục 1 đến 5, `01_tong-quan-va-quy-uoc.md` mục 1 đến 6. Hợp đồng `03_luong-xuyen-module.md` và phụ lục `04_phu-luc-ma-hanh-dong.md` không nạp trọn: tra theo mã khi cần.

| Đợt | Nạp thêm | Epic | Làm sau khi xong đợt (cập nhật phụ thuộc) |
|---|---|---|---|
| 0 | Mục 2 file này; mục 3 đến 8, 12 đến 17 của file kiến trúc | Epic nền tảng gồm PLT-01 đến PLT-17; chia story theo từng PLT kèm kiểm thử ở mục 2.3 | Ghi giao diện công bố của nền tảng (interface `ICurrentUser`, `IAuthorization`, `IAuditLog`, `IUserDirectory`, `IClock`, `ILockManager`, `IGateCheck`, `IGateRegistry`, `ITaxCalculator`, đăng ký loại thao tác lô, bộ giao sự kiện) để mọi kế hoạch module dùng; đánh dấu 21 story ở mục 2.2 là "dùng PLT" |
| 1 | `modules/MOD-01_ke-hoach.md`, `modules/MOD-02_ke-hoach.md` và thư mục `modules/MOD-01_*`, `modules/MOD-02_*` (đọc `00_index.md`, `01_quy-tac-chung.md`, `05_du-lieu.md`, `06_tich-hop.md`, rồi chỉ file chức năng của story đang làm) | MOD-01, MOD-02 | Ghi VW-10 và VW-07 đã công bố (cột thật); ghi bộ nhận EV-18 giả; cập nhật điều kiện bắt đầu của đợt 2; chạy lại ST-M01-F00-11 |
| 2 | Kế hoạch và thư mục của MOD-03, MOD-04; phần M11-F01 của `MOD-11_ke-hoach.md` (6 story ở mục 3.2) | MOD-03, MOD-04, MOD-11 (phần F01) | Ghi VW-09, VW-18, VW-08, VW-01, CMD-04, CMD-09, CMD-07 đã công bố; thay VW-01 giả và bộ nhận EV-18 giả; ghi bộ giả GATE-11 và EV-24, EV-29, EV-30 |
| 3 | Kế hoạch và thư mục của MOD-06, MOD-08 (bước 3a), sau đó MOD-05, MOD-07 (bước 3b). File chức năng M06-F02, M06-F04, M06-F07 mỗi file trên 60 KB: giao từng story kèm đúng dải BR và AC, không đưa cả file | MOD-06 và MOD-08 là hai epic làm cùng nhau; MOD-05, MOD-07 hai epic | Ghi VW-02 đến VW-06, VW-15, VW-19 đến VW-22, CMD-01, CMD-02, CMD-03, CMD-06, GATE-01 đến GATE-04, GATE-12 thật; ghi các bộ giả còn lại (S-08 đến S-12, S-17); cập nhật điều kiện đợt 4 |
| 4 | Kế hoạch và thư mục của MOD-10, MOD-12, MOD-13; phần còn lại của MOD-11 (28 story) | MOD-10, MOD-12, MOD-13, MOD-11 (phần hoàn thiện) | Thay bộ giả S-08 đến S-13; ghi VW-11, VW-13, VW-14, VW-16, EV-10, EV-11, EV-13, EV-14, GATE-05, GATE-06 thật; cập nhật điều kiện đợt 5; chọn phương án N1 hoặc N2 cho NA-30 |
| 5 | Kế hoạch và thư mục của MOD-09, MOD-14, MOD-15 | MOD-09 (bản đầu D87), MOD-14, MOD-15 | Ghi VW-12, VW-17, GATE-10 thật; liệt kê story đợt nâng cấp D87 và điều kiện (HD-1 đến HD-3); mở MOD-16 khi người dùng duyệt giai đoạn 2 |
| Giai đoạn 2 | `MOD-16_ke-hoach.md` và `modules/MOD-16_*`; `05_de-xuat-giai-doan-2.md` chỉ để biết | MOD-16 | Chỉ khi HL-1 đến HL-8 có lời đáp |

Quy ước story (đề xuất): mỗi story BMAD giữ mã `ST-Mxx-Fnn-kk`, kích cỡ S, M, L, trỏ dải `BR` và `AC` ở cột 6 của bảng story trong kế hoạch module; story cỡ XL phải tách thêm (hiện không có).

## 10. Cần bạn kiểm tra

- Mục 1 và 3.6: phân đợt từng story là suy ra của lộ trình. MOD-11 tách 6 story đợt 2 và 28 story đợt 4 theo mục 9 của kế hoạch MOD-11; MOD-09 tách 36 story bản đầu và 18 story đợt nâng cấp D87 theo chữ "Đợt 1" và "Đợt sau" ở cột ghi chú rủi ro; `ST-M15-F11-02` xếp đợt nâng cấp D87 theo ghi chú "Đợt nâng cấp" của chính story; `ST-M06-F02-10` xếp giai đoạn 2 theo kế hoạch MOD-06. Chưa kiểm từng story còn lại có ghi chú nào làm đổi đợt.
- Điểm S bằng 1, M bằng 2, L bằng 4, XL bằng 8 do yêu cầu giao việc đặt ra; thang ngày của từng file kế hoạch khác nhau (mục đầu file), nên điểm giữa hai module chỉ so gần đúng.
- Mục 2: PLT-16 (`ITaxCalculator`) và PLT-17 (kết nối đọc riêng) là đề xuất mới của lộ trình; cột "Module dùng" và "Đợt cần đầu tiên" của PLT-01 đến PLT-15 do tôi đọc từ kế hoạch module, chưa được chủ module xác nhận. Danh sách 21 story cùng phạm vi PLT ở mục 2.2 do tôi đối chiếu tiêu đề; có thể thiếu hoặc thừa.
- Mục 3.2: khuyến nghị phương án E1 (M11-F01 ngay sau MOD-02) theo ghi chú ở kế hoạch MOD-02; E2 là phương án thay thế. Điểm của M11-F01 vẫn tính vào đợt 2.
- Mục 3 và 3.7: danh sách bộ giả và điều kiện bắt đầu tổng hợp từ cột Phụ thuộc và mục 8, 9 của kế hoạch module; tôi không đọc mục 2 đến 5 của các kế hoạch module, nên có thể sót bộ giả mà phần đó nêu.
- Mục 4.2: số cặp hai phiên song song theo đợt (16, 6, 1 và 1) do tôi xếp 24 cặp ở mục 14 file kiến trúc vào đợt có đủ module; hai cặp (ký hoá đơn với ghi vào bill; áp đơn kênh) chờ đợt nâng cấp D87 và giai đoạn 2. Cột AC của đợt 5 tính cả 256 AC của MOD-09.
- Mục 5.1: chuỗi story chỉ tính phụ thuộc trong cùng module bằng cách đọc cột Phụ thuộc bằng script; bảy tham chiếu dạng viết tắt sang module khác (ví dụ "F07-05" trong kế hoạch MOD-05) không dựng thành cạnh, ba cạnh ngoài module ở dòng "Check-out đầu cuối" do tôi thêm tay. Vòng ST-M08-F00-06 và ST-M08-F00-08 bị bỏ một cạnh khi tính.
- Mục 5.3, B7: khuyến nghị (phương án N1) kéo ST-M09-F01-01 và ST-M09-F06-05 (6 điểm) lên đợt 4 là đề xuất của lộ trình; cần chủ MOD-09 xác nhận hai story này làm được trước các story khác của MOD-09 (cột Phụ thuộc cho thấy ST-M09-F06-05 chỉ phụ thuộc ST-M09-F01-01).
- Mục 6.2: phân luồng là gợi ý chia theo nhóm chức năng, dựa trên mục 9 của kế hoạch module; mục 6.3 (bắt đầu sớm MOD-09 bản đầu, MOD-15 và MOD-14) vượt thứ tự đợt chính thức, chỉ nên áp khi người dùng đồng ý.
- Mục 7.2: cột "Ai quyết" do tôi gán theo bản chất điểm mở (thuế, pháp lý, core, nhà cung cấp); `OQ-M07-001` ghi PC cùng đơn vị quản lý cổng vì mục 14 của hợp đồng ghi PC-1. Chưa đối chiếu lại trạng thái "mở" của từng mã tại ngày 2026-11-20 với `08_diem-mo.md`.
- Mục 8.2: R-1 đến R-8 là phát hiện của lộ trình khi đối chiếu file kế hoạch, chưa kiểm với file module trong `modules/MOD-xx_*/`. R-5 (sự kiện chưa có bên nhận ở môi trường phát triển) là quy ước đề xuất, không có trong SRS.
- Mục 9: cách nạp theo đợt và danh sách "nạp thêm" là đề xuất; BMAD có thể nạp nhiều đợt cùng lúc nếu đủ ngữ cảnh.
- Phạm vi đọc: đã đọc trọn `00_README-ke-hoach.md` và `01_kien-truc-va-quy-uoc-ky-thuat.md`; với 16 kế hoạch module đã đọc mục 1, 6 (qua script), 8, 9, tên các nhóm ở mục 7, và các hàng đã tra; không đọc mục 2 đến 5. Hợp đồng chỉ tra NA-30, NA-32, GATE-10, DC-04, DC-12, DC-13, DC-18; `00_danh-sach-module.md` đọc mục 2 (thứ tự đợt).
