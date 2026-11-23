---
id: SRS-PHASE2
type: proposal
title: Đề xuất nâng cao chức năng cho giai đoạn 2 của SRS PT.Hotel
version: 0.1
status: draft
updated: 2026-11-17
---

# Đề xuất nâng cao chức năng cho giai đoạn 2 của SRS PT.Hotel

- Trạng thái: đề xuất đã được người dùng đồng ý ghi lại (2026-11-17). Chưa phải đặc tả: chưa có chức năng, quy tắc BR hay điều kiện nghiệm thu AC nào cho các mục dưới đây. Mỗi mục chỉ bắt đầu viết đặc tả khi người dùng duyệt riêng.
- Phạm vi giai đoạn 1 giữ nguyên: 15 module, hợp đồng luồng `03_luong-xuyen-module.md` bản 0.4.37. Không mục nào dưới đây đổi hành vi đã đặc tả ở giai đoạn 1.
- Cơ sở xếp mức ưu tiên: kinh nghiệm vận hành khách sạn 200 đến 300 phòng và các lỗ hổng tìm được ở review ngày 2026-11-17 (`SRS/_session/reviews/`); không dựa trên số liệu của khách sạn cụ thể. Người dùng điều chỉnh thứ tự khi biết kênh bán và quy mô thực.

## 1. Cách đọc
- Mức: Cao (nên vào giai đoạn 2 trước), Trung (làm khi có nhu cầu rõ), Thấp (chỉ làm khi khách sạn yêu cầu).
- Chỗ gắn: điểm mở rộng của hợp đồng (mục 9, mã `EP-nn`) mà mục đó dùng; "chưa có" nghĩa là phải thêm điểm mở rộng mới khi viết đặc tả, theo CR-01 và CR-05 của hợp đồng (thêm, không sửa chỗ đã có).
- Cột Cần bên ngoài: nhà cung cấp, cơ quan hoặc chuyên gia phải chọn hoặc xác nhận trước khi viết đặc tả.

## 2. Đề xuất theo module

| Module | Nâng cao đề xuất | Mức | Chỗ gắn | Cần bên ngoài |
|---|---|---|---|---|
| MOD-01 Danh mục dùng chung | Bộ danh mục chuẩn cài sẵn (quốc tịch, đơn vị tính, nguồn đặt phòng gồm các OTA); nhập và xuất danh mục bằng file | Trung | Dữ liệu khởi tạo (CR-10) | Danh sách quốc tịch chuẩn (OQ-M01-007) |
| MOD-02 Cấu hình khách sạn | Trình hướng dẫn dựng khách sạn mới từng bước; sao chép cả bảng giá và gán dịch vụ từ khách sạn mẫu; phiếu sửa chữa gắn khoá phòng; lịch bảo trì định kỳ | Cao (trình hướng dẫn), Trung (còn lại) | EP-18 | Không |
| MOD-03 Khách hàng và đối tác | Hồ sơ khách quen (lịch sử lưu trú, sở thích) và danh sách cảnh báo; giá riêng theo hợp đồng và hạn mức công nợ của công ty; gợi ý hồ sơ trùng; hạng thành viên và tích điểm | Trung (hạn mức công nợ), Thấp (tích điểm) | Hạng khách của MOD-01 | Pháp chế về dữ liệu cá nhân (PC) |
| MOD-04 Bảng giá | Gói giá (gồm ăn sáng, không hoàn huỷ); phụ thu người thêm và trẻ em; giá theo mùa và công suất; mã khuyến mãi | Cao | EP-05 | Không |
| MOD-05 Sơ đồ phòng | Phân công buồng phòng và danh sách việc dọn trên điện thoại; đồ thất lạc; gợi ý xếp phòng (cùng tầng, khách quen ưu tiên) | Cao (phân công), Trung (còn lại) | EP-17 | Không |
| MOD-06 Đặt phòng và lưu trú | Chính sách huỷ theo mốc (huỷ trước bao nhiêu ngày thì phí bao nhiêu); danh sách chờ khi hết phòng; giữ phòng cho đại lý tự nhả; tách phòng-đơn sang đơn khác; check-in trước kèm quét giấy tờ; đề xuất nâng hạng | Cao (chính sách huỷ, danh sách chờ), Trung (còn lại) | EP-11, EP-19 | Không |
| MOD-07 Khai báo lưu trú | Quét CCCD và hộ chiếu tự điền; gửi thẳng qua cổng khi cổng có giao diện lập trình; nhắc quá hạn theo ca | Cao (quét giấy tờ) | OQ-M07-001 (định dạng cổng) | Pháp chế; nhà cung cấp quét giấy tờ |
| MOD-08 Giao dịch, Folio | Thanh toán QR, thẻ và đối soát sao kê; chia bill theo tỷ lệ; tự ghi tiền phòng khi đóng ngày; ghi phí từ POS nhà hàng và spa vào phòng; đa tiền tệ | Cao (QR, đối soát, tự ghi tiền phòng), Trung (còn lại) | EP-15, EP-07; `PaymentRef` | Ngân hàng hoặc cổng thanh toán; phần mềm POS của khách sạn |
| MOD-09 Hoá đơn điện tử | Thêm nhà cung cấp hoá đơn; hoá đơn gộp hàng tháng cho công ty kèm bảng kê; gửi hoá đơn qua Zalo và email kèm mã tra cứu; theo dõi trạng thái với cơ quan thuế | Trung | EP-02 | Kế toán thuế (KT); nhà cung cấp hoá đơn |
| MOD-10 Ca làm việc | Bàn giao ca điện tử có ghi chú; đối chiếu két với POS tự động; cảnh báo bất thường khi chi tiền mặt hoặc đếm lại nhiều | Trung | CF-19, CF-20 | Không |
| MOD-11 Đóng ngày | Danh sách kiểm Night Audit tự chạy theo lịch; báo cáo đóng ngày gửi quản lý; tự ghi tiền phòng | Cao (cùng mục tự ghi tiền phòng của MOD-08) | EP-15 | Không |
| MOD-12 Kho tối thiểu | Nhập hàng theo nhà cung cấp; cảnh báo tồn tối thiểu kèm gợi ý đặt hàng; kiểm kê quét mã vạch; theo dõi thất thoát minibar | Trung | EP-07, EP-20 | Không |
| MOD-13 Khiếu nại và đền bù | Hạn xử lý và nhắc quá hạn; thống kê nguyên nhân theo bộ phận; khảo sát hài lòng sau lưu trú; nhận phản hồi từ OTA | Trung | Chưa có | Nhà cung cấp kênh OTA (cho mục phản hồi) |
| MOD-14 Thông báo tự động | Zalo OA và SMS brand name; mẫu theo ngôn ngữ khách; lịch gửi tránh giờ đêm; thư trước khi đến (đưa đón, nâng hạng) | Trung | EP-03 | Nhà cung cấp Zalo và SMS; pháp chế về đồng ý nhận |
| MOD-15 Báo cáo và Dashboard | Dự báo công suất 30, 60, 90 ngày; báo cáo đã đặt so cùng kỳ (pickup); theo kênh bán và đối tác; báo cáo tự gửi email mỗi ngày | Cao (dự báo), Trung (còn lại) | EP-06 | Không |

## 3. Việc xuyên module

| Việc | Mô tả | Mức | Chỗ gắn | Cần bên ngoài |
|---|---|---|---|---|
| Kết nối kênh bán OTA | Đồng bộ phòng trống và giá hai chiều, nhận đơn tự động từ Booking.com, Agoda, Traveloka hoặc qua nhà cung cấp trung gian; đi cùng gói giá (MOD-04) | Cao, sau khi có gói giá | EP-04, EP-05, VW-02 | Hotel Link, nhà cung cấp trung gian do người dùng nêu 2026-11-18 (D50), cần tài liệu API đối tác; kế toán thuế về hoá đơn OTA thu hộ (S1-25) |
| Tự ghi tiền phòng khi đóng ngày | Bỏ bước chạy tay mỗi đêm; dùng đúng luồng XF-06 và TX-05, chạy theo chiều đi lên bằng sự kiện hoặc cổng (CR-06) | Cao | EP-15 | Không |
| Quét giấy tờ và check-in trước | Khách điền trước, lễ tân quét CCCD hoặc hộ chiếu; điền khách và khai báo lưu trú | Cao | MOD-06 (nhập danh sách khách), MOD-07 | Nhà cung cấp quét giấy tờ |
| Thanh toán QR và đối soát | Mã QR theo bill, đối soát sao kê, cảnh báo giao dịch khống | Cao | `PaymentRef` (MOD-08, MOD-10) | Ngân hàng hoặc cổng thanh toán |
| POS nhà hàng và spa ghi vào phòng | Nhận phí từ phần mềm bán hàng của khách sạn ghi vào bill đúng phòng | Trung | CMD-02 (ghi tiền) | Phần mềm POS cụ thể |
| Khoá thẻ phòng và Zalo | Tích hợp thiết bị và kênh | Thấp | EP-03 cho Zalo | Thiết bị, nhà cung cấp |

## 4. Thứ tự đề xuất
1. Làm trước, không phụ thuộc bên ngoài: tự ghi tiền phòng khi đóng ngày (MOD-08, MOD-11), phân công buồng phòng (MOD-05), chính sách huỷ theo mốc (MOD-06), gói giá (MOD-04), trình hướng dẫn dựng khách sạn mới (MOD-02), dự báo công suất (MOD-15).
2. Làm tiếp: thanh toán QR và đối soát (MOD-08), quét giấy tờ và check-in trước (MOD-06, MOD-07).
3. Cần chọn nhà cung cấp trước khi viết đặc tả: kết nối kênh bán OTA, Zalo OA, thanh toán QR, quét giấy tờ, POS.

## 5. Điều kiện bắt đầu viết đặc tả một mục
- Người dùng duyệt mục đó và nêu nhà cung cấp hoặc chuyên gia bên ngoài nếu cột Cần bên ngoài có giá trị.
- Hợp đồng luồng đã qua review lần hai (`SRS/_session/reviews/R2_dong-lai-CAO.md` không còn mục chưa đóng) và các điểm chờ ngoài của giai đoạn 1 (mục 14 của hợp đồng) đã được xác nhận.
- Mục mới đi qua cùng quy trình: sửa hợp đồng trước (thêm mã mới, không đổi nghĩa mã đã có), rồi sửa module, chạy `lint-srs.js` và `check-deps.js`, sao lưu `SRS/docs` vào `SRS/_session/backup/`.

## 6. Hướng thiết kế đã chốt cho kết nối kênh bán (D50)
- Một module riêng dự kiến MOD-16, bật hoặc tắt theo từng khách sạn bằng cấu hình; tắt thì không ghi hàng đợi, không chạy job, ẩn mọi màn hình và nút của nó.
- Chiều đi (phòng trống, giá): module lắng nghe sự kiện đã có của đặt phòng, đổi phòng, huỷ, khoá phòng và ghi vào bảng thay đổi riêng của nó; một job riêng gộp các thay đổi, tính lại bằng khung nhìn đọc và đẩy lên Hotel Link, thử lại khi lỗi. Luồng chính không gọi Hotel Link.
- Chiều về (đơn mới, đơn sửa, đơn huỷ): job kéo định kỳ và nút kéo ngay, ghi vào hộp thư đến riêng chống trùng theo mã kênh và phiên bản, rồi áp vào đơn đặt phòng bằng lệnh của MOD-06; đơn không áp được (không ánh xạ được, hết phòng, đơn đã Check-in bị sửa hoặc huỷ) vào danh sách Cần xử lý cho nhân viên.
- Thủ công: nút đồng bộ lên theo khoảng ngày và loại phòng có xem trước chênh lệch; nút kéo đơn ngay.
- Cần ánh xạ: loại phòng, gói giá, nguồn đặt phòng, cách thanh toán của kênh với danh mục của SRS.
- Điều kiện viết đặc tả: người dùng xác nhận thêm MOD-16 (D6, D17), có tài liệu API đối tác Hotel Link, chốt phạm vi bản đầu.
- Tra tài liệu công khai (2026-11-18, D51): Hotel Link làm việc theo cặp loại phòng và gói giá; PMS lấy qua API danh sách mã loại phòng và mã gói giá để ánh xạ; PMS đẩy lên phòng trống, giá, tồn và các hạn chế (Stop Sell, số đêm tối thiểu và tối đa, CTA, CTD, release period), tối đa khoảng 720 ngày; Hotel Link trả về đơn mới, sửa, huỷ; kích hoạt qua đối tác địa phương và Global Support, khoá gồm Property ID và Authentication Key; có giai đoạn chạy giao dịch thử. Bản đầu của MOD-16 vì vậy cần ánh xạ gói giá tối thiểu. Tóm lược nguồn: `SRS/_session/sources/HOTELLINK_tai-lieu-cong-khai.md`.
- Trạng thái 2026-11-18 (D52): đã viết đặc tả nháp thành MOD-16 tại `SRS/docs/modules/MOD-16_ket-noi-kenh-ban/` (8 chức năng, 117 BR, 106 AC, 31 OQ); hợp đồng bản 0.4.15 có XF-34 đến XF-37, CMD-08, EV-31 đến EV-33, INV-30 đến INV-33, CF-33 đến CF-38. Mọi chi tiết phụ thuộc giao diện lập trình của Hotel Link chờ tài liệu đối tác (HL-1 đến HL-8 ở mục 14 của hợp đồng).
