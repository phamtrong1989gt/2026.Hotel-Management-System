# UI/UX — RoomPlan «Sơ đồ phòng» (thiết kế lại M1 Lịch phòng · M2 Bảng phòng)

> **Trạng thái:** bản 1 — điều phối, đóng vai NGƯỜI DÙNG CUỐI (lễ tân / GM / buồng phòng), 2026-12-06. Trả nợ UI/UX «DEV CHỐT 4» (`ui-debt.md`) theo yêu cầu dev 2026-12-06. Thiết kế TRONG luật lõi `ux-global` + `kinds/list.md` (hàng công cụ) + tài liệu `g-simple-table` / `g-status-chips`; lệch ⇒ mục 3. Dev chốt trên MÀN THẬT (mục 9).
> **Nhìn ảnh:** có — màn hiện tại `E:\CongViec\0.Core\.local\ui-snap\20261206-0817\` (Lịch + Bảng phòng, 1366 và 1920).
> **Phạm vi:** trang chính M1 / M2 (+ công tắc M4). KHÔNG đổi hộp M3 (chi tiết phòng) và M5 (tạo đơn) ở bản 1 — hộp con vẽ sau theo 0b #19: M5 = mục 10, M3 = mục 11, hộp «Cập nhật buồng phòng» (F-05-03 M1) = mục 12, hộp kết quả lô buồng phòng = mục 13. KHÔNG đổi API, quyền, route, nghiệp vụ, luật nạp (seq / staleRead / tự nạp 30 giây / 50 phòng mỗi nhóm).

## 0. Vì sao màn này đi qua thiết kế
| Màn | Loại | Tiêu chí | Số đo (ảnh 2026-12-06) |
|---|---|---|---|
| M1 Lịch phòng | nghiệp vụ — màn lễ tân mở suốt ca | dev yêu cầu; ≥ 4 khối; lưới ma trận | 1366×768: phòng đầu tiên ở y≈990 — phải cuộn ~1,5 màn mới thấy phòng |
| M2 Bảng phòng | nghiệp vụ — buồng phòng / lễ tân | dev yêu cầu; 12 ô đếm + 5 ô lọc | 1366: lưới bắt đầu ở y≈690; 5 ô lọc mỗi ô một hàng full-width |

## 0b. Yêu cầu UI của dev (tích luỹ) — BẮT BUỘC
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | Dễ sử dụng, hợp nghiệp vụ — thiết kế từ vai người dùng cuối, biết họ cần gì | dev 2026-12-06 (vòng 0) | đã chốt 2026-12-06 (dev chốt UI) |
| 2 | Ô tìm / lọc hợp lý, gọn gàng | dev 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI) |
| 3 | Căn chỉnh lề hài hoà, không vỡ (1366 và 1920) | dev 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI) |
| 4 | Khối đổi trạng thái không đổi kích thước / không nhảy bố cục — chỗ dành sẵn | quy tắc chung PMS dev chốt 2026-12-03 | đã chốt 2026-12-06 (dev chốt UI) |
| 5 | Nạp / nạp lại không nháy: giữ nội dung cũ (mờ nhẹ), khung xương đúng chỗ | quy tắc chung PMS dev chốt 2026-12-05 | đã chốt 2026-12-06 (dev chốt UI) |
| 6 | KHÔNG nhóm thu / mở theo khu ▸ tầng: MỘT lưới liền, mọi tầng cùng lưới, mỗi tầng chỉ MỘT dòng phân tầng («Thường là người ta ko nhóm theo tầng … các tầng cùng lưới chỉ 1 row phân tầng») | dev vòng 1 trên bản mẫu, 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI; áp vòng 2) — hiểu: Lịch = một bảng, bỏ dòng Khu + nút thu / mở; mỗi tầng một dòng mỏng «Khối A · Tầng 1 · 6 phòng» rồi tới phòng; mọi tầng hiện; Bảng phòng = một lưới thẻ liền, mỗi tầng bắt đầu bằng một dòng phân tầng mỏng. Kéo theo ĐỔI luật nạp R-05-01-38 («chỉ tầng đầu mở») ⇒ nạp mọi tầng (song song theo tầng, 50 phòng / tầng; tầng > 50 ⇒ dòng «Xem thêm») — ĐÃ cập nhật spec 2026-12-06: R-05-01-38, R-05-02-14 (+ R-05-01-17, R-05-02-13), decisions.md #18 |
| 7 | BẢN CHẤT màn = nhìn được TỔNG THỂ sơ đồ phòng, KHÔNG phải cuộn nhiều; nhìn MÀU khác nhau để kiểm tra trạng thái; thấy cả GHI CHÚ («Bản chất của màn hình này là phải nhìn dc tổng thể sơ đồ phòng ko phải scroll nhiều nhìn có màu khác khác là kiểm tra … có cả note») | dev vòng 1 trên bản mẫu, 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI; áp vòng 2, đo lại vòng 5; R-05-01-50, R-05-02-44) — hiểu: (a) Bảng phòng = room rack đặc: mỗi tầng MỘT hàng (nhãn tầng bên trái + ô phòng nhỏ), ô TÔ NỀN theo trạng thái, khách sạn ~30 phòng vừa một màn 1366×768 không cuộn; (b) Lịch: dòng đặc (~28–30px), dòng phân tầng mỏng, «Chưa gán phòng» gom một dòng ⇒ ≥ 12 dòng phòng ở 1366×768; (c) ghi chú hiện ngay trên ô (icon + một dòng chữ cắt «…», đủ nội dung khi rê chuột) · VÒNG 5 (chờ dev xem): Lịch 1366×768 = 13 dòng phòng đủ dòng (trước 10), 1280×720 = 12, 1920 = 24; Bảng phòng 6 ô/hàng ở 1366 và 1280, vừa một màn |
| 8 | Lịch phòng: kẻ VẠCH DỌC giữa các ô ngày («phải border cell cho dễ nhìn theo ngày») | dev vòng 2 trên bản mẫu, 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI; áp vòng 3; R-05-01-49) — mọi cột ngày (tiêu đề + thân) có vạch dọc cùng màu vạch ngang; thanh đơn trải ô chỉ có vạch ở mép đầu (đọc liền một khối) |
| 9 | Lịch phòng: CHỌN NGÀY TRỐNG của phòng rồi tạo đơn theo đúng những ngày đó — (a) GIỮ chuột KÉO qua các ngày của phòng rồi bấm «Tạo đơn», hoặc (b) TÍCH chọn / bỏ chọn từng ngày trống của phòng rồi «Tạo đơn» («giữ tay các ngày của phòng rồi click tạo đơn hoặc check vào các ngày trống của phòng rồi tạo đơn theo những ngày đó») | dev vòng 2 trên bản mẫu, 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI; R-05-01-48; còn mở decisions.md #22) — hiểu: lựa chọn theo TỪNG PHÒNG một tập ngày (mỗi ô = một đêm); bấm ô trống = tích / bỏ tích; kéo chuột = chọn cả đoạn; Shift+bấm = đoạn từ ô tích gần nhất; bấm ô phòng khác = thêm phòng (bỏ công tắc «Chọn nhiều phòng» + Ctrl vì thừa) `[AI-PROPOSED]`; kéo dừng tại thanh đơn / khoá; «Tạo đơn» chỉ bật khi ngày tích của MỖI phòng liền nhau (một lượt ở), ngày rời ⇒ câu lỗi trong dải chọn `[AI-PROPOSED — dev quyết: chặn hay tách nhiều đơn]`; Esc bỏ chọn; bàn phím: Enter / Space tích ô · VÒNG 5: ô trống là gridcell + MỘT bộ lắng nghe ở tbody, roving tabindex (Tab 869 → 182), mũi tên / Enter / Space / Shift+mũi tên / Esc; kéo chuột giữ nguyên |
| 10 | Ô lọc / tìm KHÔNG được bé quá — giá trị bên trong phải nhìn thấy được («các input search đừng bé quá sợ nội dung bên trong ko nhìn thấy dc») | dev vòng 2 trên bản mẫu, 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI; R-05-01-47, R-05-02-45) — hiểu: nới NGANG từng ô lọc (`--rp-w-*`: ngày ~10.5rem, loại phòng ~11rem, khu ~11rem, tầng ~10rem, mã đặt phòng ~12rem, tìm phòng ~11rem), giữ cao sm 32px; kiểm bằng ca mẫu «bộ lọc đang bật» (giá trị dài) ở cả Lịch và Bảng phòng; hàng công cụ xuống dòng được (U11) nhưng không cắt giá trị · VÒNG 5: ô Mã đặt phòng lọc sau 500 ms (Enter áp ngay), không khớp ⇒ «Không có đơn khớp»; số đếm chip KHÔNG đổi khi lọc mã |
| 11 | Lịch phòng: TUỲ CHỌN xem có cả GIỜ PHÚT để theo dõi đè giờ check-out / check-in của hai đơn nối tiếp («lịch phòng có option xem theo dạng có cả giờ phút để theo dõi khách có đè giờ check out check in của 2 đơn nối tiếp ko, cơ bản tương tự như hiện tại») | dev vòng 2 trên bản mẫu, 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI; R-05-01-29, R-05-01-49) — hiểu: nút phân đoạn «Thang: Ngày \| Giờ» (`?scale=hour`); chế độ Giờ = CHỈ XEM, thanh đặt theo giờ nhận / trả THẬT (DTO đã có checkInTime / checkOutTime), một dòng phòng chứa nhiều thanh trong cùng ngày, vạch ngày + vạch giờ (06 · 12 · 18), đoạn ĐÈ GIỜ (trả A > nhận B) tô cảnh báo + icon + tooltip, cờ đè giờ ở cột phòng (cả hai thang); trả A == nhận B là sát giờ, không đè `[AI-PROPOSED]`; không cần trường BE mới · VÒNG 5: thanh giờ ngắn rộng tối thiểu 24px (nhãn qua tooltip + aria-label) |
| 12 | Lịch phòng: LỌC 1 hoặc NHIỀU theo TRẠNG THÁI phòng (icon trạng thái ở cột Phòng), lọc TRONG DỮ LIỆU ĐÃ CÓ («Lọc 1 hoặc nhiều theo trạng thái này thì tốt lọc trong dữ liệu đã có»; ảnh dev khoanh tiêu đề cột Phòng + cột icon) | dev vòng 2 trên bản mẫu, 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI; R-05-01-45) — hiểu: ô chọn nhiều ở TIÊU ĐỀ cột Phòng (ưu tiên `column.find` của lõi; dự phòng: bên phải dải chọn nếu mất quá nhiều dòng), 9 trạng thái hiển thị + số phòng đã nạp; lọc phía màn, không gọi máy chủ, giữ khi làm mới; VÀ với chip lọc phía máy chủ; tầng hết phòng ẩn, «Tầng 1 · 2/6 phòng», «Xem thêm» giữ kèm lưu ý chỉ lọc phòng đã nạp `[AI-PROPOSED]` · VÒNG 5: số đếm trạng thái dùng MỘT hàm chung với chip (loại Hỏng + phòng ngoài tập) |
| 13 | Lịch phòng: NỀN thanh đơn ĐẬM chút để thẻ không khó nhìn («màu nền đậm chút để tránh những thẻ khó nhìn»; ảnh dev khoanh các thanh «Khách lẻ · 14:00 → …» nhạt chìm vào nền ngày quá khứ) | dev vòng 2 trên bản mẫu, 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI; áp vòng 3; R-05-01-49) — nền thanh = 30% sắc đậm của tông pha surface + viền mảnh cùng sắc (trước ~10%); chữ giữ on-surface, đo tương phản ≥ 4.5:1 mọi tông; Bảng phòng chưa đổi (chờ dev nói) · VÒNG 5: đã đo lại tương phản; màu 9 tông tách lại (Bẩn → vàng; xem R-01 ở ui-review.md) |
| 14 | Lịch phòng: LÀM LẠI UI/UX ô lọc trạng thái ở tiêu đề cột Phòng («ui ux lại phần này»; ảnh dev khoanh ô «Trạng thái phòng» dưới chữ «Phòng» + gạch dải trống thừa bên phải — bản `column.find` chiếm cả một hàng ~40px chỉ để chứa một ô) | dev vòng 3 trên bản mẫu, 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI; R-05-01-45) — thay #12 phần TRÌNH BÀY (hành vi lọc giữ): bỏ hàng lọc; nút chữ nhỏ «Trạng thái» (icon filter_list, đang lọc ⇒ «Đang ở, +1» + ✕ + «7/30») đặt ở NỬA TRÊN TRỐNG của ô góc «Phòng» bằng lớp phủ (chiều cao tiêu đề đo bằng ResizeObserver), bấm mở popover checkbox 9 trạng thái + số phòng, tích áp ngay; dự phòng: bên phải dải chọn. Không mất dòng phòng. Lõi không cho mẫu tuỳ biến ở ô tiêu đề ⇒ phiếu lõi |
| 15 | Phòng SỬA ĐƯỢC trạng thái buồng phòng ngay trên sơ đồ — bẩn / cần dọn / đang dọn… («GÓP Ý THÊM cho phòng có thể sửa trạng thái bẩn … cần dọn hay các trạng thái dọn phòng cho nghiệp vụ») | dev vòng 3 trên bản mẫu, 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI; Q1: phòng Hỏng KHÔNG nút / huy hiệu; R-05-02-43, R-05-03-40, R-05-03-41) — hiểu theo F-05-03 (đã chốt): năm trạng thái buồng phòng Bẩn (cần dọn) · Đang dọn · Sạch · Đã kiểm · Không làm phiền, chuyển TỰ DO mọi hướng (R-05-03-5), quyền `Housekeeping/Update`, ghi chú ≤ 500 ký tự. Vẽ vào bản mẫu BA đường vào, cùng một bộ năm trạng thái: (a) ĐỔI NHANH một phòng — nút buồng phòng ở ô phòng (Lịch: dòng phòng; Bảng phòng: góc ô) mở menu năm trạng thái, chọn là ghi ngay + thông báo «Phòng 101: Bẩn → Đang dọn» có «Hoàn tác», kể cả phòng Đang ở / Sắp trả / Đã đặt / Hỏng (R-05-03-6); (b) HỘP sửa trạng thái + ghi chú (nhấp đúp mã phòng / mục «Sửa ghi chú…»): chọn trạng thái, ghi chú, «Cập nhật lần cuối», nhãn ghi chú nâng cao chỉ đọc; (c) NHIỀU PHÒNG ở Bảng phòng — tích ô + «Chọn tất cả theo bộ lọc» + thanh «Đặt trạng thái buồng phòng (n phòng)» → xác nhận → bảng kết quả (đã xử lý / bỏ qua / lỗi + Thử lại). Chế độ gọn (M4) giữ năm nút đổi nhanh mỗi hàng. Không có quyền / phòng ngoài tập cho thuê / đã ngừng sử dụng ⇒ khoá kèm lý do; tooltip + aria; không chỉ màu. Gửi pt-dev SAU khi xong vòng 3 (tránh quá tải một lượt) `[AI-PROPOSED]` · VÒNG 5: phòng Hỏng KHÔNG hiện nút / huy hiệu buồng phòng (khoá, có tooltip lý do) — mặc định Q1 chờ dev; thanh chọn nhiều cố định cuối màn; thêm ca lỗi ERR-DAY («Chưa xử lý», «Tiếp tục (n)»); ô chọn và nút đổi nhanh lớn hơn khi cảm ứng; chế độ gọn mở sẵn ở màn nhỏ |
| 16 | NẠP (loading) hợp lý để MƯỢT, không nháy — mọi chỗ của sơ đồ phòng («Chú ý loading sao cho hợp lý để mượt mà»; liên quan quy tắc chung PMS 2026-12-05 «form gọi API không nháy») | dev vòng 3 trên bản mẫu, 2026-12-06 | đã chốt 2026-12-06 (dev chốt UI; R-05-01-51) — hiểu: (a) NẠP LẦN ĐẦU: khung xương ĐÚNG hình bố cục cuối (Lịch: dòng tiêu đề + dòng phòng + thanh giả; Bảng phòng: hàng tầng + ô phòng) — không đổi chiều cao khi dữ liệu về; hàng chip / ô lọc vẽ ngay; (b) NẠP LẠI (làm mới 30 giây, đổi ngày / khoảng xem / chip / «Xem thêm»): GIỮ nội dung cũ (mờ nhẹ) + dấu chờ nhỏ ở hàng công cụ, thay MỘT lần khi có kết quả, không xoá trắng; (c) nạp ngắn dưới ~250 ms KHÔNG hiện khung xương, đã hiện thì giữ tối thiểu ~400 ms (`stable-load.util`); (d) lọc phía màn (trạng thái, Ngày ↔ Giờ, Lịch ↔ Bảng phòng dùng dữ liệu đã nạp) KHÔNG nạp lại / không khung xương; (e) đổi trạng thái buồng phòng: cập nhật LẠC QUAN ở đúng ô phòng + dấu chờ nhỏ trong ô, lỗi thì hoàn về giá trị cũ kèm thông báo; không làm cả bảng mờ; (f) «Xem thêm n phòng»: chờ ngay trong dòng đó; (g) lỗi nạp: dòng thông báo + «Thử lại» đúng chỗ, giữ dữ liệu cũ nếu có. Áp cho CẢ các tính năng #8–#15 · VÒNG 5: đo lại CLS ≤ 0,0014 mọi luồng; «Xem thêm» giữ tiêu điểm + thông báo aria-live |
| 17 | Đầu trang: «Cập nhật lúc…» nằm TRÁI cụm nút; «Thêm mới · Làm mới · ?» sát mép phải (ảnh chú mũi tên trên màn thật) | dev 2026-12-08, màn thật | đã làm 2026-12-08 — chờ dev xem trên màn thật |
| 18 | Lịch phòng thang GIỜ kéo (quét) chọn được để đặt phòng («theo giờ chưa có quét đặt phòng»); dev duyệt mặc định: mỗi lần MỘT phòng, bám tròn giờ, cùng ngày điền «Theo giờ», sang ngày khác «Theo ngày» | dev 2026-12-08, màn thật | đã làm 2026-12-08 (rà độc lập + sửa) — chờ dev xem trên màn thật |
| 19 | Các form con của module chưa ổn («Chú ý các form con của module nhé tôi thấy chưa ổn đâu»). Làm rõ: hộp tạo đơn mở từ quét ngày làm gần giống màn Thêm mới — khác ở chỗ phòng đã chọn sẵn, thông tin đổi đôi chút, BỐ CỤC giống tạo mới («quét ngày cho phòng làm gần giống như tạo đơn khác chỗ này là chọn phòng luôn info thay đổi hôi chứ bố cục nên giống tạo mới») | dev 2026-12-08 | hộp M5 tạo đơn: **đã dựng màn thật 2026-12-08** (bản mẫu mục 10, dev «ok làm theo mặc định»), chờ dev xem trên màn thật; hộp M3 chi tiết phòng: **đã dựng màn thật 2026-12-09** (bản mẫu mục 11, dev «ok làm theo mặc định»), chờ dev xem trên màn thật; hộp kết quả lô buồng phòng: **đã dựng màn thật 2026-12-09** (#21, mục 13) |
| 20 | Vẽ tiếp hộp cập nhật buồng phòng («vẽ tiếp hộp cập nhật buồng phòng đi») | dev 2026-12-09 | đã vẽ bản mẫu 2026-12-09 (mục 12) — dev duyệt và đã chuyển sang màn thật 2026-12-09 |
| 21 | Vẽ hộp «kết quả đổi buồng phòng hàng loạt» — form con cuối chưa làm lại (#19; dev «ok vẽ đi») | dev 2026-12-09 | đã vẽ bản mẫu 2026-12-09 (mục 13) — dev duyệt «ok làm theo mặc định» và đã chuyển sang màn thật 2026-12-09 |
| 22 | Hộp «Chi tiết phòng» (M3): khối thông tin đặt trong thẻ nhóm không hợp lý — bảng có viền nằm trong thẻ có viền ⇒ khung lồng khung («info ko đc hợp lý với trường hợp đặt trong box group»; ảnh chụp màn thật phòng 203: thẻ đơn BK-2026-00004 + thẻ «Vị trí» là bảng viền, thẻ «Buồng phòng» kế bên là nhãn / giá trị dựng tay) | dev 2026-12-10, màn thật | xếp loại CHI TIẾT (không đổi khối / cột / thứ tự) ⇒ sửa thẳng theo luật lõi `kinds/detail-dialog.md` (thẻ thông tin ngắn trong thẻ nhóm ⇒ `ct-info layout="inline"`; bảng viền chỉ cho hộp chỉ-đọc nhiều nhóm đặt thẳng thân hộp); ĐÃ SỬA 2026-12-10 (11.4) — chờ dev xem trên màn thật (ui-snap chưa đăng nhập được) |
| 23 | Tab «Bảng phòng» PHẢI DÙNG SCROLL, cả HAI chế độ (thẻ ô phòng và «Chế độ gọn») — hàng tiêu đề / công cụ / chip lọc đứng yên, chỉ phần danh sách tầng cuộn trong khung («Tab bảng phòng phải dùng scroll, cả 2 chế độ»; ảnh màn thật Chế độ gọn, 4+ tầng: cả TRANG cuộn dài, hàng lọc trôi mất khi xuống tầng 4) | dev 2026-12-10, màn thật | xếp loại CHI TIẾT (không đổi khối / cột / thứ tự; Lịch đã có MỘT vùng cuộn — mục 3) ⇒ sửa thẳng: Bảng phòng dùng cùng chuỗi lấp khung nhìn `.fix-page--fill` của lõi, thân Bảng phòng là vùng cuộn (một vùng cho cả hai chế độ); ĐÃ SỬA 2026-12-10 — `fix-page--fill` cho cả hai chế độ xem, host `room-plan-board` là vùng cuộn dọc, khung có sàn 20rem + `.rp-page` cuộn dự phòng ở màn rất thấp, đệm đáy khi đang chọn phòng; dev duyệt giao diện 2026-12-10 («về mặt giao diện oke rồi») |
| 24 | Bảng phòng, Chế độ gọn: các cột KHÔNG đều nhau giữa các tầng — «các cột ko thấy đều, theo tôi cố định các cột dễ biết size» (ảnh màn thật sau khi có vùng cuộn: Tầng 1 có cột «Ghi chú» nên «Phòng / Loại phòng / Trạng thái / Buồng phòng» nằm lệch trái, Tầng 2–4 không có cột ấy nên các cột giãn rộng và nằm lệch phải so với Tầng 1; cột «Phòng» của Tầng 1 canh trái, Tầng 2–4 canh giữa) | dev 2026-12-10, màn thật | xếp loại CHI TIẾT (độ rộng cột / căn chỉnh) ⇒ sửa thẳng: MỌI tầng cùng MỘT bộ cột (luôn có «Ghi chú», đổi lệnh «ẩn cột khi tầng không có» của 2.3 / ui-review R-21) với độ rộng CỐ ĐỊNH khai sẵn, canh lề cùng một kiểu — các tầng thẳng cột với nhau; ĐÃ SỬA 2026-12-10 (mọi tầng cùng bộ cột; «Ghi chú» nhận phần còn lại: ước tính ≈ 98px ở 1366, ≈ 28px ở 1280, hẹp hơn thì bảng cuộn ngang trong từng tầng) — dev duyệt giao diện 2026-12-10 («về mặt giao diện oke rồi») |
| 25 | Hộp «Tạo đơn đặt phòng» ở CẢ HAI nơi (màn Đặt phòng và Sơ đồ phòng): ô quá hẹp nên tên đơn vị trong ô khó đọc — «input đặt bé quá dẫn đến tên đơn vị các input nó nhỏ quá khó nhìn», «ở form đặt phòng của 2 chỗ» (ảnh khoanh «Đối tác» và «Nguồn đặt phòng») | dev 2026-12-10, màn thật | xếp loại CHI TIẾT (bề rộng ô) ⇒ sửa thẳng: khối «Đối tác và nguồn đặt» từ BỐN ô một hàng sang HAI ô một hàng (Nhóm đối tác · Đối tác / Nguồn đặt phòng · Mã OTA), mỗi ô rộng khoảng gấp đôi; chiều cao tối thiểu hộp màn Đặt phòng 39,25 → 43rem; ĐÃ SỬA 2026-12-10 — dev duyệt giao diện 2026-12-10 |
| 26 | Chế độ gọn: chưa chọn tầng nào (ý «mọi tầng») mà màn đòi «Chọn khu hoặc tầng» — «chọn tất cả tầng mà sao báo phải chọn tầng làm gì» | dev 2026-12-10, màn thật | xếp loại CHI TIẾT (bỏ một bước chặn) ⇒ sửa thẳng: chế độ gọn hiện mọi phòng theo bộ lọc; bỏ luôn việc tự điền tầng lần trước khi bật chế độ gọn (thay mặc định Q5); ĐÃ SỬA 2026-12-10 — chờ dev xem trên màn thật |
| 27 | Chế độ gọn, cột «Đổi nhanh»: «đám button này cảm giác nó bootstrap ko giống material» (ảnh màn thật, khoanh năm nút Bẩn · Dọn · Sạch · Kiểm · KLP) | dev 2026-12-10, màn thật | xếp loại CHI TIẾT (kiểu nút) ⇒ sửa thẳng: nút viên Material 3 không viền, đang hiện = tô nền «tonal», lớp phủ khi rê, gợn sóng khi bấm; giữ năm nút một chạm, không gộp nhóm liền khối; ĐÃ SỬA 2026-12-10 — chờ dev xem trên màn thật |

| 28 | Rà soát UX độc lập (8 vai, 2026-12-24) — nhóm S (phạm luật đã chốt) sửa thẳng, nhóm D (đề xuất) dev «chốt theo mặc định đã viết» | dev 2026-12-24 | xem MỤC 14: S1b / S1e (hộp kết quả lô: bỏ «· ERR-…», «Chưa xử lý», «Lịch sử» vào i18n) · S2 (số «1.000») · S3 (tên trạng thái buồng phòng = họ `tile.*`) · S5 (Tìm phòng ≤ 50 bằng maxLength) · D6a (chữ trên thanh đơn) · D6b (nút «Khoá phòng…» / «Mở khoá…» ở đầu hộp Chi tiết) · D10 (công tắc «Thuê theo giờ») · D11 (GIỮ nhóm nút liền khối ở thanh công cụ); ĐÃ SỬA 2026-12-24 |

## 0c. Nguồn đã nhìn
- Ảnh màn thật: `…\20261206-0817\manage-quan-tri-2038-room-plan-{1366,1920}.jpg`, `…-view-board-{1366,1920}.jpg`.
- Lõi (đọc mã / tài liệu đầu tệp): `platform/ui/simple-table/g-simple-table.component.ts` (`cellSpan` · `stickyHeader` · `stickyStart` · `column.group` · `column.headerClass` · `column.headerTooltip` · `fixed` · `rowTone` · `thinScrollbar`); `platform/ui/status-chips/g-status-chips.component.ts` (chip bật / tắt có số, chọn nhiều); `[table-top]` + `.tParentLoading` (`theme/styles/_custom.scss` ~4632); `.g-cluster`, `.g-flex-1`.
- Ví dụ doc-v3: `table/simple-table-cell-span`, `table/simple-table-sticky`, `table/simple-table-matrix`, `grids/grids-ug-auto`, `cards/cards-a11y-clickable`, `toolbar/toolbar-basic`.
- Luật: `ux-global` U11 (hàng lọc flex-wrap, mỗi ô một bề rộng qua biến CSS ở scss màn), U12 (ô lọc sm 32px), `kinds/list.md` «Hàng công cụ trên lưới» (UL7 / UL8), L6 (dải số vẽ đủ ngay).

## 1. Người dùng và việc chính (vai người dùng cuối)
- **Lễ tân ở quầy** — laptop 1366×768, chuột + phím, màn mở cả ca (tự nạp 30 giây). Việc hằng phút:
  1. «Tối nay / từ ngày X đến Y còn phòng nào trống, loại gì?» ⇒ nhìn lưới NGAY khi mở, không cuộn trang.
  2. Khách gọi hỏi phòng 105 ⇒ gõ «105» + Enter ⇒ nhảy tới đúng phòng.
  3. Khách vãng lai ⇒ bấm ô trống đầu → ô cuối ⇒ «Tạo đơn».
  4. Bấm thanh đơn ⇒ mở đơn; bấm số phòng ⇒ chi tiết phòng; nhấp đúp ⇒ cập nhật buồng phòng.
- **GM / quản lý** — công suất % từng ngày, số đơn chưa gán phòng theo loại.
- **Buồng phòng** — Bảng phòng: phòng Bẩn / Cần dọn gấp theo tầng, bấm phòng xem chi tiết.

**Điểm đau trên màn hiện tại (từ ảnh):**
1. Hàng lọc vỡ: mỗi ô (Ngày đầu, Loại phòng, Tìm phòng, Khu vực, Tầng, Mã đặt phòng) kéo hết bề ngang, xếp chồng; nút ‹ › nằm riêng một dòng; «Khoảng xem», «Màu» thành khối có nhãn riêng ⇒ ~350px chỉ để lọc.
2. Lộ khoá dịch: `room-plan.filter.multiSelect-label`, `room-plan.filter.compact-label` (ct-field toggle tự thêm hậu tố `-label`).
3. Ba thứ «tìm» gây rối: ô «Tìm phòng» có kính lúp + nút «Tìm phòng» + nút «Tìm kiếm» (áp lọc).
4. Ô đếm thẻ to (90px, Bảng phòng 2 hàng = 180px) với ô tích bên trong — nặng, khó hiểu là bộ lọc.
5. Lịch: bảng Công suất và bảng phòng là HAI bảng ⇒ cột ngày lệch nhau, mỗi bảng (và mỗi tầng) một thanh cuộn ngang riêng — cuộn tầng 1 không kéo tầng 2.
6. Dòng phòng cao 67px (mã + nhãn trạng thái hai dòng); mã đơn gãy «BK-2026-/00001» lặp ở từng đêm; tiêu đề cột «T7 28/11 (cuối tuần)» dài.
7. Ô trống nào cũng vẽ ô vuông ☐ ⇒ lưới rối mắt, khó thấy chỗ trống.
8. Nút chuyển «Lịch phòng | Bảng phòng» lọt giữa ô đếm và ô lọc; chú giải dính sát hàng nút; nhóm Khu ▸ Tầng cách nhau khoảng trống lớn.
9. Bảng phòng: cột Đối tác / Người đặt cắt «Khác…», «Phạm V…» trong khi cột Ghi chú thừa chỗ; dạng bảng dòng khó «nhìn lướt cả tầng».

## 1b. Chuẩn ngành (tape chart / room rack của PMS) `[AI-PROPOSED]`
| Mẫu thường gặp | Vì sao dễ dùng | Áp dụng ở khung này? | Cách áp dụng |
|---|---|---|---|
| Lưới phòng × ngày, thanh đơn TRẢI LIỀN các đêm, có tên khách | nhìn ra ngay khoảng trống giữa hai đơn | có | `g-simple-table [cellSpan]` — ô đầu thanh trải số đêm còn trong khoảng xem |
| MỘT vùng cuộn: đầu ngày dính trên, cột phòng dính trái | cuộn đến đâu cũng biết ngày / phòng | có | MỘT bảng, `stickyHeader` + `stickyStart=1`, giới hạn chiều cao thẻ bảng ở scss màn |
| Cột «hôm nay» nổi bật, cuối tuần tô nhẹ, tháng ở dòng trên | định vị thời gian nhanh | có | `column.group` = tháng · `headerClass` tông primary cho ngày hệ thống · tông nhẹ cuối tuần |
| Thanh công cụ MỘT hàng: Hôm nay · ‹ ngày › · khoảng xem · lọc loại · tìm phòng | mọi điều khiển trong tầm mắt, không chiếm chỗ lưới | có | `[table-top]` + `ct-field size="sm"` + biến bề rộng ở scss (U11) |
| Bộ đếm trạng thái dạng chip bấm để lọc | vừa là số liệu vừa là bộ lọc, một hàng | có | `g-status-chips` (chọn nhiều) |
| Room rack = lưới THẺ phòng màu theo trạng thái, nhóm theo tầng | nhìn lướt cả tầng trong một màn | có (spec M2 gốc vốn là lưới ô phòng) | lưới auto-fill + thẻ `<button>` lớp lõi |

## 2. Thiết kế

### 2.1 Khung chung (cả hai chế độ)
```
┌ g-header ─ [grid_view] Sơ đồ phòng · Ngày hệ thống 01/12/2026 ─────────── [+ Thêm mới] [⟳ Làm mới] [?] ┐
├ .tParentLoading (một khung viền, như các màn danh sách khác) ────────────────────────────────────────────┤
│ [table-top] HÀNG A — điều khiển (một hàng ở 1366, flex-wrap khi hẹp)                                    │
│ [table-top] HÀNG B — chip trạng thái có số (bấm = bật / tắt lọc) · «Tổng n» · …… phụ trợ bên phải        │
│ (Lịch) DẢI CHỌN — chỗ dành sẵn cao cố định: gợi ý / vùng đang chọn + [Tạo đơn] [Bỏ chọn] · công tắc      │
│ THÂN — Lịch: MỘT bảng (cuộn 2 chiều trong khung) · Bảng phòng: lưới thẻ theo Khu ▸ Tầng                   │
└─────────────────────────────────────────────────────────────────────────────────────────────────────────┘
```
| Khối | Vị trí | Nội dung | Luôn thấy ở 1366×768? | Trạng thái | Dựng bằng |
|---|---|---|---|---|---|
| ① Đầu trang | hàng 1 | tiêu đề CỐ ĐỊNH «Sơ đồ phòng · Ngày hệ thống dd/MM/yyyy» (không đổi theo chế độ — chế độ đã hiện ở nút chuyển) · Thêm mới (chỉ Lịch) · Làm mới · Trợ giúp | có | chưa có ngày hệ thống ⇒ như cũ (chỉ thông báo) | `g-header` (giữ `pageActions`) |
| ② Hàng A | đầu khung | xem 2.2 / 2.3 | có | đang nạp: giữ ô, khoá nút ‹ › | `[table-top]`, `ct-field size="sm" class="mb-0"`, `g-button size="sm"` |
| ③ Hàng B | dưới ② | chip đếm (L6: vẽ đủ ngay, số «–» khi chưa về) | có | số không đổi khi bật / tắt chip (R-05-01-25) | `g-status-chips` |
| ④ Dải chọn (Lịch) | dưới ③ | xem 2.2 | có | KHÔNG đổi chiều cao giữa «gợi ý» và «đang chọn» (0b #4) | `g-note--info` một dòng, cao cố định |
| ⑤ Thân | phần còn lại | xem 2.2 / 2.3 | Lịch: ≥ 9 dòng phòng ở 1366×768 | lần đầu: khung xương đúng chỗ; nạp lại: giữ dữ liệu, mờ nhẹ (0b #5) | `g-simple-table` / lưới thẻ |

**Không có quyền / chưa có ngày hệ thống / lỗi ngữ cảnh:** giữ nguyên hành vi cũ (`g-empty-state`, `g-note--warn`, `g-error-state`).

### 2.2 M1 Lịch phòng

**Hàng A (trái → phải, cùng tâm dọc, cao 32px):**
`[Lịch phòng | Bảng phòng]` · vạch ngăn · `[today «Hôm nay»]` `[‹]` `[ô ngày 26/11/2026 📅]` `[›]` · `[7 ngày | 15 ngày | 31 ngày]` · `[Loại phòng ▾]` · ⟶ (giãn `g-flex-1`) ⟶ `[🔍 Tìm phòng (số phòng)…]` `[⨯ Xoá lọc]`
- «Lịch phòng | Bảng phòng»: `ct-field type="choice" size="sm" [stretch]="false" [hideLabel]="true"` (như cũ, chuyển lên đầu hàng).
- «Hôm nay»: `g-button type="outlined" size="sm" icon="today"` ⇒ đặt Ngày đầu = `defaultFromDate` của ngữ cảnh rồi nạp. (Thay việc phải mở lịch chọn lại.)
- Ô ngày: `ct-field type="date" size="sm"` KHÔNG nhãn nổi (ariaLabel «Ngày đầu»), bề rộng `--rp-w-date`; ‹ › hai bên ô (không dòng riêng).
- Khoảng xem: `ct-field type="choice" size="sm" [stretch]="false" [hideLabel]="true"` (bỏ nhãn «Khoảng xem» phía trên).
- Loại phòng: `ct-field type="multi-select" size="sm"`, bề rộng `--rp-w-roomtype`.
- Tìm phòng: `ct-field size="sm"`, bề rộng `--rp-w-search`, `suffixIcon="search"`, Enter / bấm kính lúp ⇒ tìm (xem 2.4). BỎ nút «Tìm phòng» riêng.
- Xoá lọc: `g-button type="text" iconOnly icon="filter_alt_off"` + tooltip (như cũ), ngay sau ô tìm.
- BỎ nút «Tìm kiếm»: đổi ô nào là áp ngay (xem 2.4).

**Hàng B:** chip `Trống 13` `Đang ở 0` `Đã đặt 7` `Hỏng 0` `Sắp trả 0` `Bẩn 19` (bật / tắt nhiều, mặc định như `defaultTiles()`), chữ `Tổng 20` (không bấm) cuối cụm · ⟶ · phải: `Màu thanh: [Theo đoàn | Theo trạng thái]` (`ct-field choice sm`, ariaLabel) · `[ⓘ Chú giải]` (`g-button text sm` mở popover lõi `gPopover` — chín nhãn `.g-status` icon + chữ như hàng chú giải cũ).

**Dải chọn ④ (chỉ khi có quyền tạo đơn; cao cố định một dòng):**
- Chưa chọn: icon `touch_app` + «Bấm ô trống đầu rồi ô cuối để tạo đơn nhanh · giữ Ctrl để thêm phòng» · phải: công tắc «Chọn nhiều phòng» (`ct-field type="toggle"`, khoá dịch ĐÚNG `room-plan.filter.multiSelect-label`).
- Đang chọn: «2 phòng · 03/12 → 05/12» · `[Tạo đơn]` (primary sm) · `[Bỏ chọn]` (text sm, tooltip «Esc») · câu lỗi chọn (selectionNote, chữ lỗi) cùng dòng · công tắc vẫn ở phải.
- Phím **Esc** ở trang ⇒ bỏ chọn (nợ UI-05-01-2).

**Thân ⑤ — MỘT `g-simple-table`** (thay bảng Công suất riêng + mỗi tầng một bảng):
- Thuộc tính: `fixed` · `stickyHeader` · `[stickyStart]="1"` · `dense` · `[cellSpan]` · `[rowTone]` · `thinScrollbar` chỉ khi màn tô màu thanh cuộn (đừng bật nếu không). Giới hạn chiều cao CHÍNH thẻ bảng ở scss màn để khung cuộn 2 chiều lấp phần còn lại của khung nhìn (tối thiểu ~360px) — đúng cách tài liệu `g-simple-table` hướng dẫn; trang không còn cuộn dài.
- **Cột:** `room` (dính trái, `--rp-w-room` ≈ 176px) + mỗi ngày một cột (tối thiểu `--rp-w-day` ≈ 56px; 7 ngày thì cột tự giãn lấp khung). Đầu bảng hai dòng: dòng trên `column.group` = «Tháng 11/2026» / «Tháng 12/2026»; dòng dưới «T5 26» (thứ viết tắt + ngày). `headerTooltip` = ngày đủ «Thứ năm, 26/11/2026». Ngày hệ thống: `headerClass: 'g-simple-table__tone--primary'` + tooltip «Ngày hệ thống». Cuối tuần: tông nhẹ ở đầu cột (lớp tông có sẵn của bảng) — chữ «T7» / «CN» vẫn nói lên cuối tuần (không chỉ màu). BỎ hậu tố «(cuối tuần)».
- **Dòng (theo thứ tự):**
  | Kiểu dòng | Cột Phòng | Cột ngày | Ghi chú |
  |---|---|---|---|
  | Công suất | «Công suất» (đậm) | «80%» + dòng nhỏ mờ «16/20»; ngày đã qua «–» | rowTone nhẹ để tách khỏi phòng |
  | Chưa gán phòng · {loại} | «Chưa gán · Standard đơn» | «5» / «2 + 1g» tông warn khi > 0 | CHỈ loại có ≥ 1 ô > 0 trong khoảng xem; không có ⇒ MỘT dòng «Chưa gán phòng» toàn «–» |
  | Khu | `▾ Khối khách sạn · 20 phòng` (nút thu / mở, `ariaExpanded`) | MỘT ô trải hết cột ngày, rỗng | rowTone muted; ẩn dòng khu khi khách sạn chỉ có MỘT khu `[AI-PROPOSED]` |
  | Tầng | `▾ Tầng 1 · 4 phòng` | MỘT ô trải hết, rỗng | rowTone muted nhạt hơn khu |
  | Phòng | MỘT dòng 36px: **101** (nút: bấm ⇒ M3; cập nhật buồng phòng kèm ghi chú qua menu «Sửa kèm ghi chú…» — decisions #25) · tên loại mờ cắt «…» (có `title`) · icon trạng thái tô tông (`matTooltip` + `aria-label` = tên trạng thái) · icon cờ nhỏ khi có: khoá quá hạn (`event_busy`, lỗi), còn ở đến dd/MM (`schedule`), ngoài tập cho thuê (`info`, warn) — mỗi icon có tooltip + aria | xem «Ô ngày» | không còn dòng thứ hai |
  | Trang tiếp của tầng | — | MỘT ô trải: «Phòng 1–50 / 63 · [‹] [›]» | chỉ khi `total > pageSize` |
  | Tầng đang nạp lần đầu | khung xương | khung xương | 3 dòng giữ chỗ, không thay cả bảng bằng «Đang tải» |
  | Tầng lỗi | «Không tải được» + [Thử lại] | trải rỗng | |
  | Nhóm «Phòng ngoài tập cho thuê còn đơn mở (n)» | như dòng tầng + câu gợi ý ở tooltip | | cuối bảng, như cũ (R-05-01-37) |
- **Ô ngày của dòng phòng:**
  - Thanh đơn: ô ĐẦU thanh (hoặc cột đầu nếu thanh bắt đầu trước khoảng xem) TRẢI số đêm còn trong khoảng xem (`cellSpan`); nội dung = nút chữ `label(bar)` (tên khách / đoàn theo chế độ màu) cắt «…», icon `warning` khi cần xếp lại; tông theo `cellTone` hiện có; tooltip tám mục như cũ; bấm ⇒ hộp đơn. Hết lặp «BK-…» ở từng đêm.
  - Khoá phòng: trải tương tự, tông lỗi, icon `block` + nhãn loại khoá, tooltip lý do.
  - Ngày đã qua: nền mờ, KHÔNG chữ «—».
  - Ô trống đặt được: nút phủ cả ô, KHÔNG vẽ ô vuông; rê chuột / focus hiện «+» mờ; đã chọn ⇒ ✓ + tông primary (cellTone sẵn có). `aria-label` giữ «Chọn {phòng} ngày {dd/MM/yyyy}».
- Tô dòng phòng vừa tìm thấy (2.4) bằng `rowTone` primary cho tới lần tìm / lọc kế tiếp.

### 2.3 M2 Bảng phòng (+ công tắc M4)

**Hàng A:** `[Lịch phòng | Bảng phòng]` · `[Khu vực ▾]` (`--rp-w-zone`) · `[Tầng ▾]` (`--rp-w-floor`) · `[Loại phòng ▾]` · `[Mã đặt phòng]` (`--rp-w-booking`; lỗi độ dài / không khớp hiện ở `note` dưới ô như cũ) · ⟶ · `[🔍 Tìm phòng]` `[⨯]`.
**Hàng B:** hai cụm chip có nhãn nhỏ đầu cụm — «Phòng:» Trống · Đang ở · Đã đặt · Hỏng · Sắp trả · `Tổng 20` | «Buồng phòng:» Bẩn · Đang dọn · Sạch · Đã kiểm · Không làm phiền · Cần dọn gấp (mặc định bật / tắt như cũ). Hẹp thì cụm thứ hai xuống dòng (mỗi cụm một dòng) — vẫn ~80px thay 180px. Phải: công tắc «Chế độ gọn» (khoá dịch ĐÚNG `room-plan.filter.compact-label`) · `[ⓘ Chú giải]`.
**Thân** (viết theo bản đã chốt, thay bản phác lượt đầu — R-05-02-44): MỘT lưới liền, KHÔNG nhóm thu / mở; mỗi tầng một dòng = ô nhãn tầng hẹp bên trái (tên, khu, số phòng, badge «n đơn khớp») + ô phòng xếp tràn dòng; tầng quá 50 phòng ⇒ «Xem thêm n phòng».
**Ô phòng** = `role="button"` `tabindex="0"` (Enter mở M3), tô nền theo trạng thái hiển thị, cao CỐ ĐỊNH (mọi ô bằng nhau); nút buồng phòng và ô chọn là hai lớp phủ anh em (phòng không đổi được: không vẽ ô chọn):
```
┌──────────────────────────┐
│ 101  →] ! ⚠ 🗒        [🧹]│  mã (đậm) · cờ: Đến hôm nay · Cần dọn gấp · Cần xếp lại · Khoá · Quá hạn · Có ghi chú (tooltip + aria) · nút buồng phòng
│ 📅 Đã đặt · Sạch          │  icon + chữ trạng thái hiển thị; phòng không trống, không Hỏng nối «· buồng phòng»
│ Phạm Văn Trọng · Khách lẻ │  MỘT dòng: người đặt · đối tác ▸ không có thì tên Ghi chú nâng cao (nghiêng) ▸ «Có ghi chú buồng phòng» ▸ trống; cắt «…», đủ ở tooltip
│ Standard đơn          [☐]│  loại phòng: CHỈ khi khung ≥ 80rem (màn ≈ ≥ 1600px), hẹp hơn thì ở tooltip · ô chọn nhiều phòng
└──────────────────────────┘
```
Không vẽ nhãn Ghi chú nâng cao riêng, không có «+n».
**Chế độ gọn:** mỗi tầng một bảng gọn — ô chọn · mã · loại phòng · trạng thái · buồng phòng · ghi chú (cột LUÔN có ở mọi tầng, kể cả tầng không có ghi chú — mọi tầng thẳng cột, dev 2026-12-10, 0b #24) · năm nút đổi nhanh; «Xem thêm n phòng» dưới bảng; khu / tầng để trống = hiện mọi tầng (R-05-02-31; dev 2026-12-10, 0b #26).

**Cuộn (dev 2026-12-10, 0b #23):** hàng đầu trang + hai hàng công cụ ĐỨNG YÊN; chỉ phần danh sách tầng cuộn dọc trong khung, cùng một vùng cho thẻ ô phòng và Chế độ gọn (`.fix-page--fill` của lõi như Lịch). Màn rất thấp / phóng to: khung giữ sàn 20rem, trang trong khung cuộn dự phòng.

### 2.4 Hành vi
- **Lọc tự áp** (bỏ nút «Tìm kiếm»): đổi chế độ / Hôm nay / ‹ › / ô ngày (chọn xong hoặc rời ô) / khoảng xem / chế độ màu (chỉ vẽ lại, không gọi API) / Loại phòng · Khu · Tầng (chọn xong, chờ 300 ms gom lượt) ⇒ `applyFilters()`. Mã đặt phòng: Enter hoặc rời ô. Luật seq / staleRead giữ nguyên nên lượt cũ tự bị bỏ.
- **Tìm phòng** (một ô, Enter): 1 kết quả ⇒ mở khu + tầng đúng trang, cuộn tới dòng / thẻ và tô sáng; nhiều kết quả ⇒ một dải nút kết quả «Khu – Tầng – Phòng» ngay dưới hàng B (như cũ), bấm ⇒ nhảy; 0 ⇒ `note` dưới ô tìm «Không có phòng khớp» (cảnh báo nhẹ, không hộp lỗi). Xoá chữ ⇒ bỏ dải + bỏ tô.
- **Esc** ⇒ đang kéo thì huỷ lượt kéo; không thì bỏ chọn (ô của Lịch / phòng của Bảng phòng).
- **Lựa chọn đi theo lưới đang hiển thị** (R-05-01-48, R-05-02-30): đổi ngày đầu / khoảng xem / bộ lọc / chip ⇒ bỏ chọn kèm một câu báo; làm mới ⇒ loại phần không còn hiện. Thao tác không đổi gì («Hôm nay» đang đúng ngày, «Xoá lọc» khi không có gì) giữ lựa chọn + số trang. Đổi nhanh LỖI mà phòng trở lại lưới ⇒ tích lại như cũ.
- **Làm mới ngầm (30 giây, sau khi ghi):** giữ bảng / thẻ, KHÔNG mờ, không vạch tiến trình, không khung xương; chỉ thay phần đổi.
- **«Làm mới» do người bấm / đổi lọc, chip, ngày:** giữ dữ liệu cũ, mờ nhẹ + `aria-busy` + vạch tiến trình mảnh ở đầu khung (qua cổng trễ — nạp nhanh thì không hiện); KHÔNG khung xương, KHÔNG đổi chiều cao.
- MỘT lưới liền, mọi tầng đều hiện (không thu / mở theo khu ▸ tầng — decisions #18, thay R-05-01-38 cũ «chỉ tầng đầu mở»); đổi lọc ⇒ mỗi tầng về 50 phòng đầu; tự nạp giữ số trang đã «Xem thêm».

## 3. Lệch luật lõi
Không còn dòng nào chờ dev duyệt. Trang M1 / M2: không lệch. Scss của màn chỉ: biến bề rộng ô lọc (U11 cho phép, `ct-field` nhận `class`), chiều cao thẻ `g-simple-table` (tài liệu bảng hướng dẫn), hai luật UL7 / UL8 của hàng công cụ, lưới thẻ + vạch màu thẻ, ô trống hiện «+» khi rê — CHỈ token lõi (`--g-space-*`, `--g-color-*`), không màu / cỡ cứng ngoài biến bề rộng, không `!important`.
Ghi chú: «DEV CHỐT 4 — KHÔNG CSS riêng» là quyết định HOÃN của module (không phải luật lõi); lượt này trả nợ theo yêu cầu dev 2026-12-06 ⇒ ghi `decisions.md`.

Hộp «Cập nhật buồng phòng» (mục 12) — hai dòng dev ĐÃ DUYỆT 2026-12-09 («ok làm theo mặc định»); màn thật dựng đúng cột «Lệch ở bản mẫu»:

| Mã | Luật | Lệch ở bản mẫu | Vì sao | Trạng thái | Chưa duyệt thì dựng |
|---|---|---|---|---|---|
| UI-05-03-13 | dùng control lõi sẵn có (`ct-choice-group`, 2–5 giá trị) | năm ô là `<button class="g-card g-card--pick">` + lớp tông của sơ đồ | `ct-choice-group` một hàng, chữ dài bị cắt, không tô màu theo từng giá trị, không xuống 3 + 2 khi hẹp | đã duyệt 2026-12-09 | `ct-choice-group` có biểu tượng (như hộp đang chạy) |
| UI-05-03-16 | `kinds/form-dialog.md` F1 / F4 (`g-dialog-footer`: «Lưu» + «Lưu & đóng») | chân hộp «Đóng» + «Lưu» (lưu xong đóng) | F-05-03 M1 chỉ khai «Lưu», «Đóng», lưu xong đóng; hộp đang chạy đã như vậy | đã duyệt 2026-12-09 | `g-dialog-footer` |

## 4. Ánh xạ spec
`screens.yaml` giữ `type: analytics-dashboard`, `nodes` không đổi trường; sửa chú thích đầu M1 / M2 (hàng công cụ một hàng, chip thay ô đếm, lọc tự áp, MỘT bảng lịch có thanh trải, lưới thẻ M2) + `uxBrief` nếu nhắc «ô đếm». Chạy `screens-check`.

## 5. Cần control mới
Không — mọi khối ghép được từ lõi hiện có.
### 5b. Đề xuất nâng lên lõi (không chặn)
| Tên | Người dùng được gì | Hôm nay dùng | Module dùng lại |
|---|---|---|---|
| `g-resource-timeline` (lưới tài nguyên × ngày có thanh kéo chọn) | kéo chọn ô, thanh đơn kéo đổi ngày | `g-simple-table` + `cellSpan`, bấm-bấm | RoomPlan, đặt phòng hội trường / bàn |
| Thẻ ô lưới chọn được (`g-tile-grid`, ô chọn + thanh thao tác) | tick nhiều phòng ⇒ «Đặt trạng thái buồng phòng» | thẻ `<button>` + scss màn | RoomPlan M2, Housekeeping |
| `ct-choice-group` dạng Ô (biểu tượng trên chữ, màu theo từng giá trị, tự xuống nhiều hàng khi hẹp) | đổi trạng thái bằng một chạm trên điện thoại, màu trùng bảng / sơ đồ | `.g-card--pick` + nút thật + scss màn (mục 12); không duyệt thì `ct-choice-group` | RoomPlan, Housekeeping, mọi enum 3–6 giá trị có màu |

## 6. Điểm cần dev quyết (ĐÃ ÁP mặc định — dev chốt trên màn thật 2026-12-06)
| Mã | Đề xuất mặc định (đã áp) | Phương án khác (hệ quả) |
|---|---|---|
| UI-05-01-10 | Bỏ nút «Tìm kiếm»: đổi ô lọc là áp ngay | Giữ nút (thêm một bấm mỗi lần lọc, người dùng hay quên bấm) |
| UI-05-01-11 | Ô đếm ⇒ hàng chip `g-status-chips` bật / tắt, «Tổng n» chữ cuối cụm | Giữ thẻ số to (tốn 90–180px chiều cao) |
| UI-05-01-12 | Chú giải chín trạng thái vào nút «Chú giải» (popover) | Hàng chú giải luôn hiện (+ ~28px) |
| UI-05-01-13 | Ô trống không vẽ ô vuông; rê chuột / focus hiện «+», đã chọn ✓ | Giữ ô vuông ở mọi ô (rối mắt) |
| UI-05-01-14 | «Chưa gán phòng»: chỉ loại phòng có số > 0 trong khoảng xem | Luôn đủ mọi loại (thêm dòng toàn «–») |
| UI-05-01-15 | Giữ khoảng xem mặc định 31 ngày (spec); 1366 thấy ~15 ngày, cuộn ngang trong khung | Mặc định 15 ngày (đổi `ROOM_PLAN_DEFAULT_DAYS` + spec R-…) |
| UI-05-01-16 | Ẩn dòng «Khu» khi khách sạn chỉ có một khu | Luôn hiện |
| UI-05-02-2 | Bảng phòng = lưới thẻ (đúng spec M2 gốc) thay bảng dòng | Giữ bảng dòng (nới cột Đối tác / Người đặt) |

## 7. Tự kiểm (bản thiết kế)
- 0b #1 (vai người dùng cuối, mục 1) · #2 (một hàng công cụ, một ô tìm, bỏ nút thừa) · #3 (bề rộng ô theo biến, cùng tâm 32px, khung viền chung) · #4 (dải chọn cao cố định, thẻ cao cố định, chip số «–» giữ chỗ) · #5 (nạp lại giữ dữ liệu, mờ nhẹ) — đạt trên giấy, chờ ảnh.
- 1366×768: đầu trang ~70 + hàng A ~56 + hàng B ~48 + dải chọn ~40 ⇒ thân bắt đầu ~y 340 (từ ~620–990) ⇒ ≥ 9 dòng phòng không cuộn trang.
- Luật đã đối chiếu: U11, U12, UL7, UL8, L6, «không chỉ màu» (icon + chữ / aria), tài liệu `g-simple-table` (cellSpan không trải cột dính; cột dính ngoài `group`).

### 7b. Chốt UI của dev trên bản mẫu (điều kiện chuyển `parts/` sang màn thật — prompt `ui-design`, mục «Bản mẫu sample»; lint UL35)
| Màn | Bản mẫu | Dev «chốt UI» | Đã chuyển sang màn thật |
|---|---|---|---|
| Sơ đồ phòng — Bảng phòng (mở sẵn) và Lịch phòng (một route `room-plan`) | `FE/src/app/features/sample/room-plan/` (`parts/` + util + test) | 2026-12-06 — #1–#16, Q1–Q6, giữ bảng màu (decisions.md #15–#24) | **2026-12-06** — Bước 2 (`/vibe`, pt-dev): `parts/` + util + test chuyển sang `FE/src/app/features/main/room-plan/` (sao chép rồi xoá bản mẫu — phiên này không dùng lệnh git ghi; dev đổi tên / theo dõi lịch sử khi commit); thư mục `features/sample/room-plan/` và dòng route bản mẫu đã xoá; `parts/room-plan-group.*` đã thay bằng Bảng phòng + Lịch; nối API thật (GetSummary / GetRooms / GetCalendar / SearchRooms / GetRoomDetail) + Housekeeping (QuickUpdate · Update · BatchUpdate · BatchRetry · BatchResume) |
| M5 Hộp tạo đơn từ quét ngày / giờ (route `sample/plan-create`, mục 10) | `FE/src/app/features/sample/plan-create/` (`parts/rp-create-box.*`) — đã xoá | 2026-12-08 — «ok làm theo mặc định» (10.3) | **2026-12-08** — Bước 2 (`/vibe`, pt-dev): bố cục chép vào `FE/src/app/features/main/room-plan/create/` (component + html + scss của module, KHÔNG `git mv` vì thay khuôn hộp cũ và phiên không dùng lệnh git ghi); thư mục mẫu và dòng route đã xoá; nối lệnh thật `CreateReservation` + endpoint đọc của Reservation |
| M3 Hộp «Chi tiết phòng» (route `sample/room-detail`, mục 11) | `FE/src/app/features/sample/room-detail/` (`parts/rd-body`, `rd-reservation-card`, `rd-head-chips`) — đã xoá | 2026-12-09 — «ok làm theo mặc định» (11.5) | **2026-12-09** — Bước 2 (`/vibe`, pt-dev): ba khối `parts/` chuyển (`mv`, tệp mẫu chưa được git theo dõi) vào `FE/src/app/features/main/room-plan/detail/`; thư mục mẫu và đúng một dòng route đã xoá; nối `GetRoomDetail` thật |
| Hộp «Cập nhật buồng phòng» (route `sample/room-hk`, mục 12) | `FE/src/app/features/sample/room-hk/` (`parts/rh-body`, `parts/rh-status-tiles`) — đã xoá | 2026-12-09 — «ok làm theo mặc định» (12.4) | **2026-12-09** — Bước 2 (`/vibe`, pt-dev): hai khối `parts/` chuyển (`mv`, tệp mẫu chưa được git theo dõi) vào `FE/src/app/features/main/room-plan/parts/`; template hộp thật viết theo bản mẫu; một chỗ mở chung `room-plan.hk-open.ts` cho sơ đồ và hộp Chi tiết phòng; thư mục mẫu và đúng một dòng route đã xoá |
| Hộp kết quả lô buồng phòng (route `sample/hk-batch-result`, mục 13) | `FE/src/app/features/sample/hk-batch-result/` (`parts/hkr-body`, `parts/hkr-view.util`) — đã xoá; ảnh: chưa chụp (route sau đăng nhập) | 2026-12-09 — «ok làm theo mặc định» (13.4) | **2026-12-09** — Bước 2 (`/vibe`, pt-dev): hai tệp `parts/` + scss chuyển (`mv`, tệp mẫu chưa được git theo dõi) vào `FE/src/app/features/main/room-plan/parts/`; mẫu hộp thật viết theo bản mẫu, phần ghi tách ra `room-plan.hk-result.ts`; thư mục mẫu và đúng một dòng route đã xoá |

## 8. VIỆC CHUYỂN SANG MÀN THẬT (FE; Bước 2, `/vibe`) — viết lại 2026-12-06 sau «chốt UI»
Cách làm: DI CHUYỂN (`git mv`) `parts/` + util + test từ bản mẫu sang màn thật, KHÔNG vẽ lại, KHÔNG «tách room-plan-group» (kế hoạch cũ của mục này đã bỏ). Nối dữ liệu / quyền / dịch vụ thật vào đúng input / output của parts.
| Tệp / việc | Thay đổi |
|---|---|
| `FE/src/app/features/sample/room-plan/parts/` — `room-plan-board`, `room-plan-calendar`, `room-plan-hk-button`, `room-plan-hk-dialog`, `room-plan-hk-quick`, `room-plan-hk-result` (ts / html / scss), `_room-plan-tones.scss`, `room-plan-tones.ts` | `git mv` → `FE/src/app/features/main/room-plan/parts/`; nối input / output với dữ liệu, quyền (`RoomPlan/Index`, `RoomPlan/CreateReservation`, `Housekeeping/Update`) và dịch vụ thật |
| `parts/*.util.ts` + `*.util.test.mjs` (`bar-tip`, `board`, `calendar`, `counts`, `grid-nav`, `hk`, `hours`, `load`, `selection`, `status-filter`) | `git mv` cùng chỗ (util đi kèm test); `counts.util` bỏ phần tự đếm số chip — dùng `GetSummary.Counts` + `DisplayTotals` (api.yaml); giữ phần đếm lạc quan sau đổi buồng phòng |
| `room-plan.sample.component.*`, `room-plan.sample-data.ts` | chuyển phần điều phối (seq / staleRead, nạp song song mọi tầng, «Xem thêm», chọn ô theo phòng, ERR-DAY `pendingRows`, Hoàn tác) vào `room-plan.component.ts` + `room-plan.service.ts`; XOÁ thư mục màn mẫu `features/sample/room-plan/` và dòng `room-plan` ở `features/sample/sample.routes.ts` (GIỮ module `sample` rỗng và route của nó); chạy `fe-layout-lint` — không tệp ngoài `features/sample` import từ sample |
| `room-plan.component.html` / `.ts` (thật), `room-plan.links.ts` | khung 2.1 (hàng A, hàng B, dải chọn, thân); mở sẵn Bảng phòng, `?view=calendar`, `?scale=hour`, `?days=`; Lịch ở D − 5; lọc tự áp; giữ `links.ts` (mở hộp đơn M2, hộp M5, hộp F-05-03) |
| `parts/room-plan-group.component.*` | XOÁ khi không còn tham chiếu (thay bằng board / calendar đã chuyển) |
| `room-plan.model.ts` | thêm `RoomPlanDisplayCountDTO` và `RoomPlanSummaryDTO.displayTotals` (api.yaml GetSummary) |
| `i18n/vi.json`, `en.json` | khoá mới của bản mẫu (Hôm nay, Chú giải, Thang, Hoàn tác, Xem thêm, …) |
| `FE/scripts/tests/room-plan-*.test.mjs` | cập nhật wiring + util theo vị trí mới; test util đi theo parts |
| `_contracts/modules/RoomPlan/ui-design.md` §7b | ghi NGÀY chuyển sang màn thật (bắt buộc) |
GIỮ NGUYÊN: API (chỉ thêm field `DisplayTotals` ở GetSummary), quyền, route `room-plan`, hộp M3 / M5, logic seq / staleRead / tự nạp 30 giây.
Điểm lệch bản mẫu ↔ BE xử lý ở bước này: decisions.md #24.

## 9. Vòng duyệt màn thật
| Vòng | Ngày | Ảnh `ui-snap` | Dev nhận xét → dòng 0b | Loại | Kết quả |
|---|---|---|---|---|---|
| 0 | 2026-12-06 | `E:\CongViec\0.Core\.local\ui-snap\20261206-0817\` (trước khi sửa) | #1 #2 #3 | bố cục ⇒ vẽ lại khối cả màn (bản này) | dev «oke làm» — vẽ BẢN MẪU trước ở `features/sample/room-plan` (dev chốt cách làm 2026-12-06) |
| 1 | 2026-12-06 | bản mẫu `/manage/<vai trò>/sample/room-plan` — `E:\CongViec\0.Core\.local\ui-snap\20261206-0933\` (mã 0) | #6 #7 | bố cục ⇒ vẽ lại Lịch + Bảng phòng (vòng 2) | Lệch thiết kế đã biết: dòng 39px (lõi không có nút < sm) ⇒ ở 1366×768 thấy ~6 dòng phòng (mục 7 ước ≥ 9 — CHƯA ĐẠT, phiếu lõi `luoi-ma-tran-tuong-tac-than-trang`); ô ngày giữ nhãn nổi như các ô lọc khác; màu thanh luôn theo trạng thái (chưa vẽ màu đoàn); thẻ phòng dùng `.g-card--pick` role=button; dòng tầng cùng tông dòng khu |
| 2 | 2026-12-06 | bản mẫu — `E:\CongViec\0.Core\.local\ui-snap\20261206-1011\` (mã 0 · Console 0 · cuộn ngang trang 0) | chờ dev xem | — | Mặc định bản mẫu = Bảng phòng (Lịch qua nút / `?view=calendar` — dev chốt mặc định). Bảng phòng: room rack mỗi tầng một hàng, ô 9rem × 4.5rem tô nền theo 9 trạng thái + cờ + người đặt / ghi chú ⇒ 30 phòng gọn 1366×768 không cuộn (#7a ĐẠT). Lịch: một bảng, mỗi tầng một dòng phân tầng, mọi tầng mở, «Xem thêm n phòng» khi tầng > 50, «Chưa gán phòng» một dòng, Công suất một dòng, dòng phòng 29px ⇒ 11 dòng phòng ở 1366×768 (mục tiêu ≥ 12 — THIẾU 1; đề xuất bỏ dòng tháng ở đầu bảng, chờ dev). Lệch: lọc chip Bảng phòng ẨN phòng không khớp (không làm mờ); màu đoàn băm mã colorVisitors sang 8 sắc lõi `[AI-PROPOSED]`; dòng cuối ô = người đặt · đối tác (DTO không có tên khách đang ở) `[AI-PROPOSED]`; ghi chú chỉ có cờ `hasHousekeepingNote` (DTO không có nội dung; thanh đơn không có trường ghi chú) ⇒ bổ sung DTO khi làm màn thật; nút chữ trần mã phòng + lớp tông 9 sắc tự viết (phiếu lõi `luoi-ma-tran-tuong-tac-than-trang`) |
| 3 | 2026-12-06 | bản mẫu — `E:\CongViec\0.Core\.local\ui-snap\rp3-*\` (Lịch Ngày / Giờ / lọc trạng thái / đo CLS) | #8 #9 #10 #11 #12 #13 #14 | bố cục + hành vi ⇒ vòng 3 | Vạch dọc ngày; chọn ngày trống bằng tích / kéo / Shift; thang Giờ có vạch giờ + đoạn đè giờ; ô lọc nới ngang; lọc trạng thái làm lại thành nút ở ô góc «Phòng» (không còn hàng lọc); nền thanh đậm 30%. Lệch: Lịch còn 10–11 dòng phòng ở 1366×768 (mục tiêu ≥ 12); phiếu lõi `g-simple-table-o-tieu-de-khong-nhan-mau-tuy-bien` (ô tiêu đề chỉ nhận chữ) |
| 4 | 2026-12-06 | bản mẫu — `E:\CongViec\0.Core\.local\ui-snap\rp4-*\` (all / batch / cal / compact / dialog) | #15 #16 | tính năng + nạp ⇒ vòng 4 | Sửa trạng thái buồng phòng ba đường vào (đổi nhanh có «Hoàn tác», hộp sửa kèm ghi chú, nhiều phòng ở Bảng phòng + bảng kết quả + «Thử lại»), khoá kèm lý do; nạp qua `stable-load.util` (CLS ≤ 0,004), giữ nội dung cũ mờ nhẹ, khung xương đúng hình. Test `.mjs` 48/48, ngc 0, i18n OK |
| R | 2026-12-06 | rà soát độc lập (pt-ui, 8 vai) — `_contracts/modules/RoomPlan/ui-review.md` + ảnh `E:\CongViec\0.Core\.local\ui-snap\rpv\` | — (25 phát hiện: 2 blocker · 8 major · 12 minor · 3 polish) | kiểm thu độc lập ⇒ làm lại một lượt | KẾT LUẬN: CHƯA chuyển `parts/` sang màn thật. Việc lớn: màu Bẩn ≈ Sắp trả (ΔE vạch 1,0); số đếm chip sai quy tắc (Bẩn 5 → 3, Tổng 30 → 28, huy hiệu ở ô Hỏng, lọc Mã đặt phòng làm số đếm về 0); mật độ Lịch 10 dòng ở 1366×768 và vỡ ở 1280; thanh hàng loạt không cố định; 788 điểm Tab ở Lịch; ô chọn 16px ẩn khi cảm ứng. Mặc định nghiệp vụ Q1–Q6 áp tạm, chờ dev duyệt (mục 5 của `ui-review.md`). Gửi pt-dev làm lại MỘT lượt (vòng 5) |
| 5 | 2026-12-06 | bản mẫu sau làm lại — `E:\CongViec\Hotel Management System\hms-pms\.local\ui-snap\rpv2\` (ui-snap mã 0 · 0 vấn đề) | chờ dev xem | làm lại theo rà soát R | 22/25 phát hiện xong hoặc xong phần chính; ngc 0 · test .mjs 72/72 · check:layout 0 lỗi · check:i18n OK. CÒN LẠI: (1) mù màu lục còn 10/36 cặp tông dưới ngưỡng ΔE (nền min 4,0; vạch min 23,1) — mọi trạng thái vẫn có icon + chữ, mặc định giữ, chờ dev; (2) R-06/R-09 một phần: tác vụ dài khi nạp tối đa ~460–509 ms (gồm khởi động app) và ~24k nút DOM ở 264 phòng, cần ảo hoá hàng (lỗ hổng lõi); content-visibility bỏ (chặn viền focus + bóng chọn); (3) R-24, R-25 là ghi chú. Mặc định Q1–Q6 áp tạm chờ dev duyệt. «Mang sang màn thật»: `room-plan-counts.util.ts` + API `GetSummary` trả sẵn tổng hiển thị; `room-plan-bar-tip.util.ts` thay `barTooltipItems`; `canEditHousekeeping` khoá phòng Hỏng; ERR-DAY pending / resume (`pendingRows`); `room-plan-grid-nav.util.ts` + bộ lắng nghe ở tbody; validator `bookingRef` qua đường lỗi lõi; khoá i18n mới (vi + en) |
| 6 | 2026-12-06 | bản mẫu vòng 5 (`rpv2`) + spec đồng bộ | dev «chốt UI»: duyệt #1–#16; mặc định Q1–Q6 chốt (Q1 phòng Hỏng KHÔNG nút / huy hiệu buồng phòng; Q2 Tổng KHÔNG gồm Hỏng; Q3 MỘT lưới liền mọi tầng, 50 phòng mỗi tầng + «Xem thêm»; Q4 Lịch bắt đầu D − 5; Q5 chế độ gọn chưa chọn ⇒ «Chọn khu hoặc tầng» + nhớ tầng cuối; Q6 Bảng phòng không hiện công suất, màn mở sẵn ở Bảng phòng); GIỮ bảng màu dù mù màu lục (icon + chữ đủ) | chốt UI ⇒ chuyển `parts/` sang màn thật (Bước 2) | Spec đã đồng bộ (F-05-01 R-05-01-45…52, F-05-02 R-05-02-42…45, F-05-03 R-05-03-40, 41, F-05-04 R-05-04-7; api.yaml `DisplayTotals`; decisions.md #15–#24; ui-debt.md đóng nợ). Audit BE: số đếm / độc lập Mã đặt phòng / nạp song song từng tầng ĐÚNG; THIẾU `DisplayTotals` — đã thêm (ADD-ONLY, test 68 xanh). Còn mở: decisions.md #22 (đoạn ngày khác nhau giữa các phòng — chặn hay tách đơn) và #24 |
| 7 | 2026-12-06 | màn THẬT `/manage/QUAN_TRI-2038/room-plan` — `E:\CongViec\0.Core\.local\ui-snap\rp-real\` + `rp-real-official` + `rp-r2-*` (ui-snap mã 0 · 0 vấn đề; thăm dò `--probe-form` hộp buồng phòng và hộp Tạo đơn XANH) | chờ dev xem trên API mới | chuyển bản mẫu → màn thật (VIBE) | Màn thật chạy trên API thật (dev DB 20 phòng / 5 tầng): Bảng phòng 1366 + 1920, Lịch, thang Giờ, hộp buồng phòng, chọn nhiều + thanh hàng loạt, chế độ gọn, lọc trạng thái, kéo chọn ngày, hộp Tạo đơn; #1–#16 đạt (#12 một phần: cột số «—» vì API đang chạy là DLL cũ chưa có `DisplayTotals`; #7 chưa kiểm nhiều tầng). pt-rev ĐẠT CÓ ĐIỀU KIỆN → đã sửa RP-01 (giữ phòng cũ khi nạp lỗi), RP-02 (rê chuột 38 vòng kiểm → 0, script 516 → 3,8 ms / 3 giây; kéo ô còn ~14 ms mỗi ô), RP-03 (hộp buồng phòng Validate chỉ lõi), RP-04, RP-06, RP-07, RP-09, RP-11. Còn: hộp M3 / M5 nhảy cỡ khi nạp xong khung xương (454 → 672 / 774 px) — dev chọn; nợ UI-05-01-D1, D2; dev khởi động lại API rồi chụp lại popover lọc trạng thái |
| 8 | 2026-12-08 | màn THẬT — ảnh của dev (Lịch thang Giờ, ngày hệ thống 01/12/2026) | #17 #18 | chi tiết (vị trí) + thêm thao tác ⇒ sửa thẳng màn thật | Đảo vị trí «Cập nhật lúc» bằng thứ tự flex trong màn (không sửa lõi); thang Giờ chọn đoạn giờ một phòng + Tạo đơn điền sẵn giờ đã quét. Chưa chụp màn tự động (đăng nhập thử hỏng 2 lần, không thử thêm) — chờ dev xem |
| 9 | 2026-12-10 | màn THẬT — ảnh chụp của dev (hộp «Chi tiết phòng» phòng 203, ảnh dán trong phiên; chưa có ảnh `ui-snap` — không đăng nhập được, «cần người» mã 3) | #22 | chi tiết (kiểu `ct-info` trong thẻ nhóm) ⇒ sửa thẳng màn thật | Ba thẻ (đơn · khoá phòng · vị trí) từ `ct-info table bordered` sang `inline` — hết bảng viền lồng thẻ viền (mục 11.4). Rà độc lập PASS-WITH-WARN; thẻ «Buồng phòng» GIỮ dựng tay (cần lõi, `backlog.md`). Chờ dev xem trên màn thật + tài khoản `ui-snap` mới để chụp. |
| 10 | 2026-12-10 | màn THẬT — ảnh chụp của dev (Bảng phòng, Chế độ gọn, cả trang cuộn; chưa có ảnh `ui-snap`) | #23 | chi tiết (hành vi cuộn; không đổi khối) ⇒ sửa thẳng màn thật | Vùng cuộn cho cả hai chế độ; sau đó dev thêm ảnh ⇒ #24 cột cố định cho mọi tầng. Rà độc lập PASS-WITH-WARN (1 lỗi lớn ở màn thấp + 5 lỗi nhẹ — đã sửa). Dev duyệt giao diện 2026-12-10; chưa có ảnh `ui-snap`. |
| 11 | 2026-12-10 | màn THẬT — ảnh chụp của dev (hộp «Tạo đơn đặt phòng», khoanh «Đối tác» và «Nguồn đặt phòng»; chưa có ảnh `ui-snap`) | #25 | chi tiết (bề rộng ô) ⇒ sửa thẳng màn thật | Hàng đối tác / nguồn đặt 2 ô một hàng ở cả hai hộp Tạo đơn. Dev duyệt giao diện 2026-12-10. |

## 10. M5 «Tạo đơn» từ quét ngày / giờ — bố cục theo «Thêm mới» (dev chốt và dựng màn thật 2026-12-08)

> Yêu cầu: §0b #19. Bản mẫu được dev duyệt «ok làm theo mặc định» ngày 2026-12-08, đã dựng vào `main/room-plan/create/` (BE, spec F-05-04 sửa cùng lượt). Bố cục chép từ bản mẫu hộp «Thêm mới» (Reservation `ui-design.md` v3; bản html lúc 22:53 ngày 2026-12-08), bản riêng của RoomPlan. Chưa chụp màn, chưa xem trên trình duyệt.

**Xem:** màn thật `room-plan` → Lịch phòng → quét ngày / giờ → `Tạo đơn` (route bản mẫu `sample/plan-create` đã xoá).

### 10.1 Sơ đồ khối (`dialog-2xl`; Tab = thứ tự đọc theo cột)
```
[add_business] Tạo đơn đặt phòng [Ngày HT]                                                   ✕
┌ Thời gian lưu trú [n đêm | Trả lúc]  [Theo ngày|Theo giờ] ┐ ┌ Người đặt   [Khách có hồ sơ (n)] ┐
│ Ngày nhận* · Giờ nhận* · Ngày trả* · Giờ trả* (giờ: Số giờ)│ │ Họ tên* / ĐT │ Email / Thanh toán* │
│ (ⓘ đã đổi 00:00 sang giờ chuẩn — chỉ ca chạm 00:00)       │ └───────────────────────────────────┘
├ Đối tác và nguồn đặt: Nhóm đối tác* · Đối tác* / Nguồn · Mã (2×2) ┤ ┌ Đặt cọc: Số tiền │ Phương thức      ┐
├ Chọn phòng                                        n phòng ┤ ┌ Tóm tắt: Lưu trú · Phòng · khách ·  ┐
│ (Có bữa sáng) (Khách đoàn) (Tạm giữ)                      │ │ TỔNG ƯỚC TÍNH · Đặt cọc · Còn lại   │
│ Mã phòng | Loại phòng | Giá/đêm ✎ | Người − n + | ✕       │ └───────────────────────────────────┘
│   └ (phòng không đặt được: dòng tô lỗi + câu máy chủ)     │
├ Ghi chú ──────────────────────────────────────────────────┘
                      (lỗi chặn)  [✕ Huỷ] [Đặt phòng & mở đơn] [✓ Đặt phòng]
```
Ví dụ doc-v3: `form/form-standard-validation` · `table/simple-table-row-detail` (`rowTone` + dòng mở rộng) · `ct-misc/ct-misc-stepper` · `cards/cards-note`.

### 10.2 SRS / spec ↔ bản mẫu ↔ hộp thật TRƯỚC 2026-12-08 (bảng đối chiếu lúc duyệt)
Kết luận: **THEO #19** = đổi để giống «Thêm mới» · **LỆCH SPEC** = trái quy tắc lúc vẽ mẫu (dev đã duyệt theo mẫu; F-05-04 đã sửa 2026-12-08) · **GIỮ** = như cũ.

| Phần tử | SRS M05-F04 / spec F-05-04 (trước) | Bản mẫu | Hộp thật (trước) | Kết luận |
|---|---|---|---|---|
| Cỡ, tiêu đề, bố cục | `dialog-xl`, bốn nhóm lưới 3 cột (UI-05-04-2) | `dialog-2xl`, hai cột như «Thêm mới», «Tạo đơn đặt phòng» + badge Ngày HT | xl, «Tạo đơn từ sơ đồ phòng» | THEO #19 |
| Phòng đã chọn | chip chỉ đọc, bỏ được khi ≥ 2 (R-05-04-8) | bảng Mã phòng · Loại phòng · Giá · Người · ✕ (✕ khi ≥ 2); không bảng tồn | chip | THEO #19 (giữ luật R-05-04-8) |
| Số khách | Người lớn / Trẻ em / Em bé nhập MỘT lần cho mọi phòng (R-05-04-16) | một bộ «Người» MỖI phòng, mặc định = sức chứa loại phòng; không Trẻ em, Em bé | ba ô chung | LỆCH SPEC (UI-05-04-12) |
| Giá, tổng ước tính | MOD-05 không đọc giá (tiền điều kiện) | giá từng phòng, «từ x», Tổng ước tính | câu «Giá theo bảng giá» | LỆCH SPEC (UI-05-04-13) |
| Giá tay | MỘT công tắc, một giá cho mọi phòng (R-05-04-19); quyền `Reservation/SetManualPrice` (R-05-04-20) | ✎ theo TỪNG phòng, hộp «Giá tay» như «Thêm mới»; ẩn khi Theo giờ, đổi sang giờ thì xoá | công tắc + 2 ô | LỆCH SPEC phần «một giá chung» (UI-05-04-12) |
| «Khách đoàn» + Tên đặt phòng | KHÔNG có công tắc, luôn gửi false (R-05-04-17); có ô Tên đoàn | công tắc, bật ra «Tên đặt phòng» | ô Tên đoàn, không công tắc | LỆCH SPEC (UI-05-04-11) |
| Màu trên lịch | tám màu (R-05-04-18) | bỏ | có | LỆCH SPEC — dev đã được báo là bỏ |
| «Tạm giữ», Đặt cọc | không có (lệnh theo phòng không gửi `IsHold`, `HoldUntil`) | như «Thêm mới» | không | LỆCH SPEC (UI-05-04-12) |
| Gợi ý khách có hồ sơ | không đọc cột `Customer`, không gửi `OrdererCustomerId` (R-05-04-31, 21) | như «Thêm mới» (hai hồ sơ giả) | không | LỆCH SPEC (UI-05-04-12) |
| Nhóm đối tác, Đối tác | chọn Đối tác, nhóm điền theo; hàng chỉ đọc nhóm · email · ĐT (R-05-04-9, 10, UI-05-04-4) | Nhóm → Đối tác như «Thêm mới» (select tĩnh; thật dùng ô tìm API); bỏ hàng chỉ đọc | một ô tìm + hàng chỉ đọc | THEO #19 |
| Giờ lưu trú | hai ô ngày giờ + «[N] đêm» (UI-05-04-6) | Ngày / Giờ tách; Theo giờ: Số giờ + «Trả lúc» | hai ô datetime | THEO #19 |
| Giờ điền sẵn | giờ chuẩn; quét giờ cùng ngày = Theo giờ, qua ngày = Theo ngày (R-05-04-5, decisions #27) | cùng hàm thật `storedStay` / `stayOf` | như spec | GIỮ |
| Câu «đã đổi 00:00» | decisions #27 | ghi chú trong khối Lưu trú; sửa giờ thì ẩn, giữ chỗ | ghi chú, sửa giờ thì mất | GIỮ |
| Phòng không còn đặt được | kiểm lại khi đổi giờ, khoá lưu (UI-05-04-8, R-05-04-23) | dòng tô lỗi + câu máy chủ ngay dưới dòng; chân hộp nói lý do, hai nút khoá | hộp lỗi dưới nhóm, nút khoá | GIỮ hành vi, đổi chỗ báo |
| Thanh toán, liên hệ | bắt buộc; ĐT hoặc email (R-05-04-11, 13) | điền sẵn «Tiền mặt», kiểm cả định dạng như «Thêm mới» | không điền sẵn | THEO #19 |
| Nút | Lưu · Lưu và mở đơn · Đóng (R-05-04-27) | Đặt phòng · Đặt phòng & mở đơn · Huỷ | như spec | THEO #19 (hành vi giữ) |

**Chưa vẽ** (giữ như «Thêm mới» / hộp thật khi dựng): đang tải (khung xương), lỗi tải + Thử lại, thiếu quyền, chưa có ngày hệ thống, chưa gán dịch vụ Tiền phòng, vượt trần phòng, lỗi máy chủ khi lưu ở chân hộp, thông báo «Đã tạo đơn», hỏi trước khi bỏ dữ liệu, tooltip giá từng đêm. Dòng lỗi phòng chèn thêm một hàng trong bảng (ô Ghi chú tụt một hàng khi lỗi xuất hiện).

### 10.3 Điểm quyết — dev chốt THEO MẶC ĐỊNH 2026-12-08
| Mã | Mặc định (đã dựng) | Phương án khác đã bỏ (hệ quả) |
|---|---|---|
| UI-05-04-11 | Có «Khách đoàn» — đổi R-05-04-17 | Bỏ công tắc (đúng spec, khác «Thêm mới») |
| UI-05-04-12 | Người, giá tay theo từng phòng; có Tạm giữ, Đặt cọc, gắn hồ sơ khách — phải mở rộng `CreateReservationByRoomCommand` (hiện: một `Adults`, một giá tay; không có `IsVisitors`, `IsHold`, `HoldUntil`, cọc, `OrdererCustomerId`, `PartnerGroupId`) và sửa F-05-04 | Chỉ đổi bố cục, giữ lệnh cũ: bỏ các phần trên |
| UI-05-04-13 | Hiện giá và tổng bằng đúng nguồn báo giá của «Thêm mới» | Không hiện giá (đúng spec; cột Giá chỉ còn «theo bảng giá») |
| UI-05-04-14 | Số người mặc định = sức chứa loại phòng (R-05-04-16) | Như «Thêm mới»: tối đa 2 người mỗi phòng |
| UI-05-04-15 | Tiêu đề và chữ nút theo «Thêm mới» | Giữ «Tạo đơn từ sơ đồ phòng», «Lưu» |

### 10.4 Đã áp dụng 2026-12-08 — còn lại
- Dùng hộp «Giá tay» thật (`reservation-manual-price-dialog`), hàm dựng lệnh và endpoint đọc của Reservation; chữ dùng khoá `reservation.create.*`.
- Hộp «Thêm mới» đang được thiết kế lại ở phiên khác (chốt UI riêng): chốt xong thì đồng bộ lại bố cục, và nên gộp khối chung (Người đặt, Đặt cọc, Tóm tắt, Đối tác) một chỗ thay vì hai bản.
- Chưa mang sang (bản mẫu không vẽ): cảnh báo mềm số điện thoại và hạn giữ sau giờ nhận; khoá «Theo giờ» khi chưa gán dịch vụ Tiền phòng theo giờ (máy chủ chặn khi lưu).
- Chưa kiểm bằng ảnh / thao tác thật trên trình duyệt.

## 11. M3 «Chi tiết phòng» — dev duyệt bản mẫu «ok làm theo mặc định» và đã dựng màn thật 2026-12-09

> Yêu cầu: §0b #19; dev «ok vẽ đi» 2026-12-09. Chỉ đổi TRÌNH BÀY: dữ liệu = `RoomPlanRoomDetailDTO` hiện có (không trường / API mới), hộp xem không validate. (Lúc duyệt bản mẫu 2026-12-09 hộp KHÔNG có nút Khoá / Mở khoá; dev 2026-12-24 chốt D6b thêm MỘT nút «Khoá phòng…» / «Mở khoá…» ở đầu hộp chỉ MỞ hộp RoomBlock có sẵn, gác theo quyền RoomBlock — xem R-05-02-28, mục 14 D6b; hình dưới là bản 2026-12-09, nút khoá nằm sau nút buồng phòng.)
> **Đã nhìn:** hộp thật `E:\CongViec\0.Core\.local\ui-snap\rp-r2-m3\`, nền `…\rp-real\board-1366.jpg`, doc-v3 `…\rp-m3-doc\`. **CHƯA chụp bản mẫu** (không đăng nhập bằng ui-snap vào màn app) ⇒ chiều cao dưới đây là tính, chưa đo.

Bản mẫu (`features/sample/room-detail`, route `sample/room-detail`) đã XOÁ sau khi chuyển; bảng dưới giữ làm hồ sơ lúc duyệt (cột «Hộp thật» = hộp TRƯỚC 2026-12-09).

### 11.1 Hộp thật hiện tại — vì sao đổi
Bốn bảng xếp dọc một cột: mã đặt phòng, khách, «Mở đơn» (việc lễ tân cần) nằm cuối, phải cuộn; pill trạng thái nằm trong thân; hộp nhảy cỡ 454 → 672px khi hết khung xương; không cùng kiểu thẻ với hộp Tạo đơn.

### 11.2 Sơ đồ khối (`dialog-xl`; thân cao CỐ ĐỊNH `max(14rem, min(29rem, 100vh − đỉnh − 14rem))`; mỗi cột tự cuộn)
```
[meeting_room] Phòng 201 · Deluxe đôi (Đang ở) (Đến hôm nay)        [Đổi trạng thái buồng phòng] [Khoá phòng… | Mở khoá…]  ✕
── vạch tiến trình (chỉ khi nạp lại; chỗ dành sẵn) ─────────────────────────────────────────────
(! ngoài tập cho thuê + lý do nút bị khoá — chỉ phòng ngoài tập)   ┌ (o) Vị trí ─────────────────┐
┌ (o) Khoá phòng hiệu lực                    [Quá hạn dự kiến] ┐   │ Khu vực    │ …              │
│ Loại khoá │ …            │ Lý do                  │ …        │   │ Tầng       │ …              │
│ Ngày bắt đầu │ …         │ Ngày dự kiến kết thúc  │ …        │   │ Loại phòng │ …              │
└──────────────────────────────────────────────────────────────┘   └─────────────────────────────┘
┌ (o) BK-2026-00118 [chép] [Đang ở] [Theo ngày] (Cần xếp lại)   [Mở đơn] ┐ ┌ (o) Buồng phòng ────┐
│ Nhận phòng │ 29/11/2026 14:00  │ Trả phòng │ 03/12/2026 12:00          │ │ [pill] cập nhật lúc │
│ Người đặt  │ …                 │ Đối tác   │ …                         │ │ Ghi chú buồng phòng │
│ Khách trong phòng (4): (NA) tên · (TB) tên · …                         │ │ Ghi chú nâng cao    │
└────────────────────────────────────────────────────────────────────────┘ └─────────────────────┘
(đơn thứ hai cùng khuôn; không đơn / không khoá ⇒ thẻ «Hôm nay không có đơn giữ phòng»)
(thanh chọn ca — chỉ bản mẫu)                                                              [Đóng]
```
Tab = nút đầu hộp → ✕ → chép / «Mở đơn» từng đơn → Đóng. Trạng thái: đang tải = khung xương hai cột trong cùng khung; lỗi = `g-error-state` + Thử lại; nạp lại = giữ nội dung mờ nhẹ + vạch tiến trình.
Ví dụ doc-v3: `layout/layout-split` · `form/form-group-card` · `form/form-group-action` · `ct-info/ct-info-layouts` · `dialog-parts/dialog-parts-title-suffix` · `cards/cards-note` · `states/states-lifecycle`. Lớp chung PMS: `pms-card-raised`, `pms-card-dot`, `pms-title-action`.
Luật: `kinds/detail-dialog.md` (xl có footer chỉ «Đóng»; hành động ở `g-dialog-header [actions]`; `ct-info` trong THẺ NHÓM = `layout="inline"` (2026-12-10, dev #22: bảng `table` + `bordered` chỉ cho hộp chỉ-đọc nhiều nhóm đặt thẳng thân hộp, trong thẻ có viền thành khung lồng khung); `g-note` là khối đầu thân; mã có nút chép). Lệch luật lõi: KHÔNG CÓ (không thêm dòng ở mục 3).

### 11.3 SRS / spec ↔ bản mẫu ↔ hộp thật
| Phần tử | SRS BR-M05-040, 041 / F-05-02 | Bản mẫu | Hộp thật | Kết luận |
|---|---|---|---|---|
| Cỡ, chân hộp | `dialog-xl`, chỉ «Đóng» | như spec | như spec | KHỚP |
| Tiêu đề | «Phòng [mã] · [loại]» | như spec; chưa có dữ liệu ⇒ «Phòng [mã]» | còn dấu «·» treo khi tải | KHỚP |
| Pill trạng thái hiển thị | ở đầu hộp | đầu hộp, cùng tông ô phòng | trong thân | KHỚP (hộp thật lệch) |
| «Đến hôm nay» | không nói | badge đầu hộp | badge trong thân | SRS-im-lặng |
| Bố cục các nhóm | bốn nhóm Vị trí → Buồng phòng → Phòng-đơn → Khoá | hai cột: trái Khoá + Phòng-đơn, phải Vị trí + Buồng phòng | một cột đúng thứ tự | dev duyệt 2026-12-09 (UI-05-02-20); F-05-02 đã sửa |
| Phòng-đơn (1–2), «Mở đơn» riêng | R-05-02-25, 27 | đủ trường; mỗi đơn một thẻ | đủ trường, bảng dòng | KHỚP |
| Mã đặt phòng | trường của đơn | tiêu đề thẻ + nút chép | dòng trong bảng, không nút chép | SRS-im-lặng (luật khung: mã có nút chép) |
| «Cần xếp lại» | R-05-02-24, ở dòng phòng-đơn | badge đầu thẻ | có | KHỚP |
| Khách đang ở / «Chưa có khách» / không số giấy tờ | R-05-02-26, BR-M05-015 | chip tên trong thẻ đơn | chuỗi nối «;» | KHỚP |
| Không có phòng-đơn | ẩn nhóm / «trống khi không có» | thẻ «Hôm nay không có đơn giữ phòng» (chỉ khi cột trái sẽ trống) | ẩn | dev duyệt 2026-12-09 (UI-05-02-21); F-05-02 đã sửa |
| Khoá phòng | loại, lý do, bắt đầu, dự kiến (chỉ OutOfOrder), «Quá hạn dự kiến»; chỉ xem | đủ; thẻ đỏ nhạt khi quá hạn | đủ | KHỚP |
| Buồng phòng | trạng thái, ghi chú, «Cập nhật lần cuối lúc» khi có | đủ + nhãn ghi chú nâng cao; ghi chú giữ xuống dòng | đủ | KHỚP |
| Nút buồng phòng | đầu hộp, «luôn hiện» | luôn hiện khi có quyền (phòng Hỏng vẫn bấm được, R-05-02-43); đang tải: khoá giữ chỗ | ẩn khi đang tải | KHỚP |
| — thiếu quyền | không nói cho hộp (sơ đồ: nút khoá + lý do, R-05-02-43) | ẩn | ẩn | SRS-im-lặng (UI-05-02-23) |
| — phòng ngoài tập | không cập nhật được (R-05-02-32, R-05-03-6) | khoá + lý do (tooltip + ghi chú đầu thân) | vẫn bấm được | KHỚP (hộp thật lệch) |
| Đang tải / lỗi | khung xương; lỗi + Thử lại | cao cố định, không nhảy | nhảy cỡ | KHỚP |
| Nạp lại, giá trị rỗng | rỗng «—» | giữ nội dung + vạch; «—» | giữ nội dung; «—» | KHỚP |

### 11.4 Đã áp dụng 2026-12-09
- `parts/*` chuyển vào `FE/src/app/features/main/room-plan/detail/` (`rd-body`, `rd-reservation-card`, `rd-head-chips`); vỏ hộp `room-plan-room-detail.component` giữ việc nối dữ liệu: `GetRoomDetail`, quyền qua `room-plan.links`, mở hộp đơn / buồng phòng có sẵn, báo màn cha nạp lại.
- Khác bản mẫu (chỉ trong mã, hình không đổi): chữ Việt cứng thành khoá `room-plan.detail.{noReservation, noReservationHint, copyReference}`; chép mã đi qua output rồi `copyWithToast` của lõi (toast «Đã sao chép» / «Không sao chép được…», trình đọc màn hình nghe được) — BỎ hiệu ứng icon đổi thành dấu tích của bản mẫu.
- Sau rà độc lập 2026-12-09: thân có sàn 14rem (màn rất thấp / phóng to thì hộp cuộn); nút bị khoá đọc được cả tên nút lẫn lý do; «Thử lại» và vạch tiến trình có chữ theo ngôn ngữ; nhãn ghi chú nâng cao dài xuống dòng; máy chủ từ chối đọc thì Bảng phòng nạp lại một lần. Màn rất hẹp (~375px) ở đầu hộp: xem backlog.
- Khoá bỏ: `room-plan.detail.{reservations, outOfSet, rrStatus, rentalType}`, `room-plan.yes`.
- **2026-12-10 (dev #22, ảnh màn thật phòng 203 «info ko đc hợp lý với trường hợp đặt trong box group»):** khối thông tin trong BA thẻ nhóm — thẻ đơn đặt phòng (Nhận / Trả · Người đặt / Đối tác), thẻ «Khoá phòng», thẻ «Vị trí» — đổi từ `ct-info layout="table" bordered` sang `layout="inline"` (đơn + khoá 2 cột, khoá `labelWidth="136px"` = nhãn dài nhất «Ngày dự kiến kết thúc:» đo Chrome 129,5px vi / 104,6px en + vài px; vị trí 1 cột) để không còn bảng viền nằm trong thẻ viền; thứ tự đọc, dữ liệu, khối, cột KHÔNG đổi (sơ đồ 11.2 giữ nguyên, chỉ bỏ ý «bảng viền»). Thẻ «Buồng phòng» GIỮ dựng tay: ct-info không giữ xuống dòng của ghi chú nhiều dòng (`.detail-value__text` không `pre-line`) và không vẽ nhãn ghi chú nâng cao thành huy hiệu xuống dòng (`cellTagChips` cắt «…») ⇒ nhãn nằm TRÊN giá trị ở thẻ này, ba thẻ kia nhãn cùng hàng — muốn đồng nhất cần lõi bổ sung (giữ xuống dòng ở giá trị + chip xuống dòng): ghi `backlog.md`. Test: RPD-34 + ca wiring («không còn `bordered` / `table` / `stacked` / `dense` trong hộp M3», sàn `labelWidth` khoá ≥ 132px — thử `40px` trên bản sao: cả hai ca đỏ). Rà độc lập (pt-rev) PASS-WITH-WARN, 0 blocker / 0 major. Chiều cao: hai phòng-đơn 418px vừa vùng cuộn ~444–452px ở 1366×768; thêm thẻ khoá ⇒ cột trái cuộn (~556px, bản cũ ~577px) — KHÔNG ghi «vừa cả khoá». CHƯA xem trên trình duyệt (ui-snap không đăng nhập được — «cần người»): số đo trên là tính / đo trang tĩnh, chưa đo trên màn thật.
- Hành vi nối dữ liệu: đọc lại giữ nội dung cũ; đọc lại bị lỗi thì bỏ số liệu cũ, hiện lỗi + «Thử lại»; chỉ đóng hộp khi khách sạn THẬT SỰ đổi (trước: mọi sự kiện ngữ cảnh đều đóng).
- Test hành vi chạy lớp thật: `FE/scripts/tests/room-plan-detail.test.mjs` (+ `_rp-detail-harness.mjs`). CHƯA xem trên trình duyệt thật (chiều cao 29rem là tính, chưa đo).

### 11.5 Điểm quyết — dev chốt THEO MẶC ĐỊNH 2026-12-09
| Mã | Mặc định (đã vẽ) | Phương án khác |
|---|---|---|
| UI-05-02-20 | Hai cột; Khoá phòng đứng TRÊN phòng-đơn | Giữ thứ tự spec (khoá cuối) — một cột, phải cuộn |
| UI-05-02-21 | Phòng không đơn: hiện câu «Hôm nay không có đơn giữ phòng» | Ẩn nhóm đúng spec (cột trái trống) |
| UI-05-02-22 | Không hiện số đêm, số điện thoại người đặt (DTO và SRS không có) | Thêm trường vào DTO + SRS |
| UI-05-02-23 | Thiếu quyền buồng phòng: ẩn nút | Nút khoá kèm lý do như trên sơ đồ |
| UI-05-02-24 | Giữ `dialog-xl` theo spec | `dialog-2xl` như hộp Tạo đơn |

## 12. Hộp «Cập nhật buồng phòng» (F-05-03 M1) — bản mẫu 2026-12-09, DEV DUYỆT và ĐÃ ÁP DỤNG 2026-12-09

> Yêu cầu: §0b #20, #19. Chỉ đổi TRÌNH BÀY: dữ liệu, API, quyền, luồng đọc / ghi giữ nguyên; không trường mới.
> **Đã nhìn:** ảnh doc-v3 trang cards (`E:\CongViec\0.Core\.local\ui-snap\20261209-0217\`, ảnh toàn trang thu nhỏ); các ví dụ khác đọc mã; hai hộp đang chạy chỉ ĐỌC MÃ (không ảnh). **CHƯA chụp bản mẫu** (không đăng nhập bằng ui-snap vào màn app) ⇒ kích thước dưới đây là tính, chưa đo.
> **Bản mẫu (ĐÃ XOÁ 2026-12-09 sau khi chuyển):** `FE/src/app/features/sample/room-hk/`, địa chỉ cũ `/manage/<vai trò>/sample/room-hk?state=<ca>`.
> Ca: `tu-so-do` · `tu-chi-tiet` · `dang-tai` · `loi-tai` · `ghi-chu-dai` · `chua-co-gi` · `doi-ghi-chu` · `doi-trang-thai` · `phong-ban` · `loi-may-chu` · `ngung-dung` · `khong-ton-tai` · `dang-luu` · `khong-quyen` · `ngoai-tap` · `hong-tu-so-do`.

### 12.1 Hai hộp cho cùng một việc (tình trạng TRƯỚC khi chuyển)
- (a) Sơ đồ phòng `room-plan/parts/room-plan-hk-dialog.*` (mở từ Bảng phòng / Lịch, «Sửa kèm ghi chú…»). Theo mã: một cột chữ nhỏ; trạng thái là một hàng nút phân đoạn không màu, không biểu tượng, không giống ô phòng.
- (b) Màn Buồng phòng `housekeeping/edit` (hộp Chi tiết phòng đang mở nó qua `room-plan.links.openHousekeeping`): ô chọn, `g-dialog-footer`.
- Mặc định (UI-05-03-12): MỘT thiết kế của Sơ đồ phòng cho cả hai lối vào; hộp của màn Buồng phòng giữ nguyên.

| (b) có, (a) đang thiếu | Bản mẫu |
|---|---|
| «Lịch sử» ở đầu hộp (UI-05-03-6) | có (mẫu chỉ báo một câu) |
| Tiêu đề «… · Phòng [Mã]» | có |
| Ghi chú dưới ô «Giữ nguyên qua Check-out» ((a) ghi câu khác) | có |
| `ERR-BUSY` đúng câu SRS «Hệ thống đang đóng ngày, thử lại sau ít phút» | có |
| Phòng ngừng sử dụng khi lưu: câu riêng, giữ hộp. **(a) đang LỖI:** báo «Không có thay đổi» rồi đóng | có |
| Phòng không còn: «Dữ liệu không tồn tại». **(a) đang LỖI:** khi lưu báo «Phòng … đang bận» | có |
| Hiện chữ máy chủ trả về | làm khi chuyển (chữ khoá chỉ là dự phòng) |
| Đóng hộp khi đổi tài khoản / khách sạn (lessons #25) | làm khi chuyển |
| Nút «Lưu» giữ hộp mở bên cạnh «Lưu & đóng» | KHÔNG (F-05-03 M1; §3 UI-05-03-16) |

**Phòng Hỏng:** sơ đồ không cho đổi (R-05-02-43) nhưng hộp Chi tiết phòng đổi được (R-05-03-6, R-05-02-43). (a) hiện khoá mọi phòng Hỏng (`canEditHousekeeping`) ⇒ khi gộp, lối Chi tiết phòng KHÔNG được áp khoá này, nếu không mất chức năng. Ca `tu-chi-tiet` (sửa được) và `hong-tu-so-do` (chỉ xem) thể hiện hai lối.

### 12.2 Sơ đồ khối (`dialog-md`, một khối — 2 ô nhập < 5)
```
[cleaning_services] Cập nhật buồng phòng · Phòng 201                 [Lịch sử]  ✕
 Deluxe giường đôi · Toà A · Tầng 2                    (Bẩn) (Đến hôm nay)      ← dải chỉ đọc (E4)
 (khoá) lý do chỉ xem — chỉ khi chỉ xem
 (! hộp báo — chỉ khi có: người khác đổi [Tải lại] · ghi chú của họ · đang đóng ngày · ngừng dùng · lỗi lưu)
 Trạng thái buồng phòng
 [  (icon)  ] [  (icon)  ] [ (icon) ✓ ] [  (icon)  ] [     (icon)      ]
 [   Bẩn    ] [ Đang dọn ] [   Sạch   ] [  Đã kiểm ] [ Không làm phiền ]
 [ đang hiện]
 Cập nhật lần cuối lúc 09/12/2026 07:50                    (chỗ dành sẵn)
 ┌ Ghi chú buồng phòng (3 dòng) ─────────────────────────────────────────┐
 └───────────────────────────────────────────────────────────────────────┘
 28/500 · Giữ nguyên qua Check-out
 Ghi chú nâng cao                                Gắn hoặc gỡ nhãn ở màn Phòng
 (Gần thang máy) (Giường phụ)                    (cao cố định 2 hàng, nhiều hơn thì cuộn)
                                                               [Đóng] [Lưu]
```
- Việc chính: chạm một ô rồi «Lưu» (hai chạm). Tab = «Lịch sử» → ✕ → năm ô → ghi chú → Đóng → Lưu.
- Hẹp (điện thoại, thân < 400px): năm ô xếp 3 + 2; đầu và chân hộp đứng yên, thân cuộn. 1366×768: cao tính ~500–570px, dưới trần hộp.
- Trạng thái: **đang tải** — dải đã đủ (dữ liệu của ô phòng), ô trạng thái bấm được và giữ lựa chọn khi nạp xong, ghi chú khoá + khung xương, «Lưu» khoá; **lỗi nạp lần đầu** — `g-error-state` phủ đúng vùng ghi chú + nhãn (không đổi cao, không để ô trống bị hiểu là «không có ghi chú»), «Lưu» khoá; **lỗi nạp lại** — hộp báo + «Thử lại», giữ nội dung; **đang lưu** — năm ô khoá, ghi chú chỉ đọc, «Lưu» quay, «Đóng» khoá; **chỉ xem** — ô khoá (ô đang chọn vẫn đậm), ghi chú khoá, không có «Lưu», lý do ở dải.
- Ánh xạ control: `g-dialog-header` (`[actions]`, khe `[summary-band]` + `.g-card.g-card--band`) · pill `app-rd-head-chips` (hộp Chi tiết phòng) · `.g-note--error` + `.g-scroll-frame` · `.g-card--pick` + `_room-plan-tones` (biểu tượng theo ô phòng / hộp Chi tiết) · `ct-field type="textarea"` + `g-skeleton` · `.g-badge--info` · `g-error-state compact` · `g-button`. Validate chỉ dùng lõi (lỗi > 500 hiện trên ô; «Lưu» không khoá vì form lỗi).
- Ví dụ doc-v3: `dialog-parts/dialog-parts-summary-band` · `cards/cards-pick-list` · `cards/cards-note` · `ct-field/ct-field-basic` · `ct-radio/ct-choice-icons` (control gần nhất) · `form/form-standard-validation` · `states/states-lifecycle`.

### 12.3 SRS / spec ↔ bản mẫu ↔ hộp đang chạy (a)
| Phần tử | SRS M05-F03 / F-05-03 M1 | Bản mẫu | Hộp (a) | Kết luận |
|---|---|---|---|---|
| Cỡ, tiêu đề | `dialog-md`; «Cập nhật buồng phòng · Phòng [Mã]» | như spec | mã phòng nằm ở thân | KHỚP ((a) lệch) |
| «Lịch sử» | đầu hộp (UI-05-03-6) | có | không | KHỚP ((a) lệch) |
| Vị trí | «Loại · Khu · Tầng» chỉ đọc đầu thân | dải ngay dưới đầu hộp | dòng đầu thân | KHỚP |
| Pill trạng thái, «Đến hôm nay» | không nói | có (như hộp Chi tiết) | không | SRS-im-lặng (UI-05-03-14) |
| Ô trạng thái | ô chọn, nhãn kèm tiếng Anh «Bẩn (Dirty)»… (UI-05-03-2) | năm ô bấm, chữ theo sơ đồ | `ct-choice-group` | LỆCH — dev duyệt 2026-12-09 (UI-05-03-13) |
| «đang hiện» ở giá trị đang lưu | không nói | có (chữ của menu sơ đồ) | không | SRS-im-lặng |
| Dấu bắt buộc | «Trạng thái buồng phòng*» | không vẽ (luôn có sẵn giá trị) | không | LỆCH nhỏ |
| Ghi chú | 3 dòng, «x/500», «Giữ nguyên qua Check-out» | như spec | câu phụ khác | KHỚP |
| Nhãn nâng cao | pill / «Chưa gắn nhãn» + câu hướng dẫn | như spec (tên nhóm theo module «Ghi chú nâng cao») | như mẫu | KHỚP |
| «Cập nhật lần cuối lúc» | khi có | dưới ô trạng thái | cuối hộp | KHỚP |
| Biểu tượng hợp lệ | «báo đủ hoặc thiếu» | không vẽ | không | LỆCH — UI-05-03-15 |
| Lỗi chặn | `g-note` lỗi đầu thân, giữ giá trị; `ERR-STATE` kèm «Tải lại» | như spec | thiếu «ngừng sử dụng», câu bận khác | KHỚP ((a) lệch) |
| «Lưu» khi ghi chú > 500 | khoá nút | không khoá, lõi báo ngay ở ô | như mẫu | LỆCH SRS theo luật lõi (rà RP-03) |
| Nút | «Lưu», «Đóng»; không «Lưu và thêm mới» | như spec | như spec | KHỚP (khác F4: §3) |
| Thiếu quyền | ô khoá, ẩn «Lưu» | như spec + lý do ở dải | như spec | KHỚP |
| Câu thành công | «Đã cập nhật buồng phòng [Mã]» `[AI đề xuất]` (UI-05-03-10) | «Phòng 201: Bẩn → Sạch» / «Đã lưu ghi chú…» như đổi nhanh | như mẫu | LỆCH nhỏ |
| Không đổi gì | «Không có thay đổi», đóng | như spec | như spec | KHỚP |
| Mở phòng không còn | «Dữ liệu không tồn tại», không mở hộp | hộp mở, báo câu đó rồi đóng | «Không nạp được…» + «Thử lại» | gần KHỚP |

### 12.4 Điểm quyết — DEV CHỐT 2026-12-09 «ok làm theo mặc định» (cột «Mặc định»)
| Mã | Mặc định | Phương án khác |
|---|---|---|
| UI-05-03-12 | Một hộp (thiết kế này) cho sơ đồ và Chi tiết phòng; màn Buồng phòng giữ hộp riêng | Chi tiết phòng tiếp tục mở hộp của màn Buồng phòng (hai hình khác nhau trong một module) |
| UI-05-03-13 | Năm ô bấm lớn có màu | `ct-choice-group` như (a), hoặc ô chọn đúng UI-05-03-2 (thêm một chạm) |
| UI-05-03-14 | Dải có pill trạng thái phòng + «Đến hôm nay» | Chỉ «Loại · Khu · Tầng» |
| UI-05-03-15 | Không vẽ biểu tượng hợp lệ | Thêm dấu hợp lệ cạnh «Lưu» (lõi chưa có ở chân hộp tự dựng) |
| UI-05-03-16 | «Đóng» + «Lưu», lưu xong đóng | `g-dialog-footer` «Lưu» + «Lưu & đóng» |

### 12.5 Việc chuyển (Bước 2, `/vibe`) — ĐÃ LÀM 2026-12-09
1. `parts/rh-body.*`, `parts/rh-status-tiles.*` ⇒ `room-plan/parts/`; hộp thật `room-plan-hk-dialog.component` giữ luồng `.ts`, thay template theo `room-hk-box.sample.component.html`. Hộp báo PHẢI ở lại template của hộp (test RP3-01g đọc `.rp-hkd__theirs` ở đó). Thêm: tiêu đề kèm mã, «Lịch sử» (cách mở như `BaseDialogModuleComponent`), `pickStatus`, mốc trạng thái đang lưu cho ô «đang hiện».
2. Sửa hai lỗi ở 12.1 (ngừng sử dụng, phòng không còn) trong hộp; `rowOfUpdate` còn dùng cho lô, không đổi nghĩa của lô.
3. Lối Chi tiết phòng: `room-plan.links.openHousekeeping` mở hộp này, khoá chỉ theo quyền + ngoài tập (không theo Hỏng); giữ báo màn cha nạp lại; đóng khi đổi khách sạn / tài khoản.
4. `app-rd-head-chips`: nới kiểu input về `Pick<…, 'displayStatus' | 'arrivalToday'>` để nhận được phòng của sơ đồ.
5. Khoá i18n (vi + en): đổi chữ `room-plan.hk.dialog.noteKeep` («Giữ nguyên qua Check-out») và `room-plan.hk.err.busy` (câu SRS); thêm `room-plan.hk.err.inactive`, `room-plan.hk.err.notFound`. Bản mẫu đang mượn `housekeeping.note.keep`, `housekeeping.quick.{busy,inactive,notFound}`; «Lịch sử» là chữ của lõi.
6. Xoá `features/sample/room-hk/` và đúng một dòng route `room-hk`.

**Màn thật khác bản mẫu (và vì sao):**
- Hộp báo hiện câu máy chủ trả về trước; chữ khoá i18n chỉ là dự phòng.
- Đóng hộp khi khách sạn / tài khoản đổi (lessons #25, A-145); làm mới cùng khách sạn giữ hộp.
- Pill trạng thái ở dải cập nhật theo bản đọc mới nhất, không đứng yên theo ô phòng lúc mở.
- «Lịch sử» mở nhật ký thật của lõi theo phòng (bản mẫu chỉ báo một câu).
- Chữ dùng khoá `room-plan.*`, không mượn `housekeeping.*`. Câu «đang đóng ngày» dùng chung ở hộp và bảng kết quả lô (`hk.err.busy`, `hk.result.err.ERR-BUSY`); đổi nhanh và «Hoàn tác» dùng `hk.err.busyRoom` có mã phòng.
- Sau rà độc lập 2026-12-09: đang lưu thì × và «Đóng» không đóng được; còn thay đổi chưa lưu thì hỏi «Bỏ thay đổi?»; khoá tính lại theo từng bản đọc (kể cả ngay trước khi ghi); ô đã chọn mà người khác đã đổi trạng thái thì báo «chọn lại»; ghi chú người khác ở lại hộp báo tới khi ghi xong.
- Phòng đã ngừng sử dụng và không còn đơn mở: lần đọc lại trước khi ghi đã nhận `NOT_FOUND` nên người dùng thấy «Dữ liệu không tồn tại», không phải câu «ngừng sử dụng»; không gửi lệnh ghi.
- Ghi từ lối Chi tiết phòng cũng báo cho lưới như ghi từ sơ đồ [AI-PROPOSED: tránh lô sau báo `ERR-STATE` nhầm].

### 12.6 Tự kiểm
§0b #1 (người dùng cuối: hai chạm), #4 (dòng giờ, dải nhãn, vùng lỗi nạp giữ chỗ), #5 (nạp lại giữ nội dung), #19, #20 — đạt theo mã; chưa xem trên trình duyệt.

## 13. Hộp «Kết quả đặt buồng phòng hàng loạt» (F-05-03 M3, trạng thái Kết quả) — bản mẫu 2026-12-09, DEV DUYỆT và ĐÃ ÁP DỤNG 2026-12-09

> Yêu cầu: §0b #21, #19. Chỉ đổi TRÌNH BÀY: dùng đúng dữ liệu `HkRowResult` đang có; không trường, API, quyền mới. Hộp xác nhận trước lô (của lõi) KHÔNG vẽ lại.
> **Bản mẫu (đã xoá sau khi chuyển):** `FE/src/app/features/sample/hk-batch-result/`, địa chỉ `/manage/<vai trò>/sample/hk-batch-result?state=<ca>` (`?bar=0` ẩn thanh chọn ca). Tên thư mục KHÔNG là `room-hk-result` vì test `room-plan-wiring.test.mjs` cấm route bản mẫu khớp `room-hk`.
> **Ca:** `doi-het` · `lan-lon` (mặc định) · `loi-het` · `bo-qua-het` · `nhieu-phong` (1000 = trần một lô, R-05-03-15) · `dang-thu-lai` · `dung-vi-ngay` · `dang-tiep-tuc`. Bấm «Thử lại» / «Tiếp tục» trong hộp chạy giả 1,8 giây rồi thay đúng dòng.
> **Đã nhìn:** ảnh doc-v3 `simple-table-custom` (`E:\CongViec\0.Core\.local\ui-snap\20261209-0533\doc-v3-data-1366-focus.png`); hộp đang chạy chỉ ĐỌC MÃ. **CHƯA chụp bản mẫu** (không đăng nhập bằng ui-snap) ⇒ kích thước dưới đây là tính, chưa đo.

### 13.1 Việc của người dùng
Lễ tân / buồng phòng vừa đặt nhiều phòng sang một trạng thái, cần thấy ngay: (1) xong hết chưa; (2) phòng nào CHƯA đổi, vì sao, đang là gì; (3) bấm gì.

### 13.2 Sơ đồ khối (`dialog-md`)
```
[fact_check] Kết quả đặt buồng phòng sang Sạch                                    ✕
 (thanh chờ — chỗ dành sẵn; chỉ chạy khi đang thử lại / tiếp tục)
 [!] Còn 6 phòng chưa đổi sang «Sạch»                          ← kết luận, giữ chỗ 3 dòng
     «Thử lại dòng lỗi (5)» đặt cả phòng người khác vừa đổi sang «Sạch» — xem trạng thái đang là trước khi bấm.
 (Đã xử lý 6) (Bỏ qua 3) (Lỗi 5) (Chưa xử lý n)  Tổng 14 phòng
 Phòng | Đang là          | Kết quả                           ← bảng tự cuộn, đầu cột dính
 103   | (Đã kiểm)        | Lỗi · Trạng thái vừa được người khác đổi · ERR-STATE
 105   | (Bẩn)            | Lỗi · Hệ thống đang đóng ngày… · ERR-BUSY
 203   | (Bẩn)            | Bỏ qua · Phòng đã ngừng sử dụng
 102   | (Sạch)           | Bỏ qua · Không có thay đổi
 101   | (Sạch)           | Đã xử lý · Trước đó: Bẩn
                        ‹ Trước   Trang 1/10   Sau ›          ← chỉ khi > 100 phòng
 [Sao chép danh sách lỗi]                       [Đóng] [Thử lại dòng lỗi (5)]
```
- **Thứ tự dòng:** Lỗi → Chưa xử lý → Bỏ qua vì ngừng sử dụng → Bỏ qua vì đã đúng → Đã xử lý; trong một nhóm giữ Lô, STT.
- **Cột «Đang là»:** cùng nhãn màu + biểu tượng của ô phòng và mục 12 (`rp-chip` + `_room-plan-tones`). Phòng không còn ⇒ «—».
- **Câu kết luận:** đổi hết (xanh) · không phòng nào cần đổi (xanh) · còn n phòng chưa đổi (đỏ) · dừng vì đổi ngày (vàng, kèm «n phòng lỗi thử lại được sau») · đang thử lại / chạy tiếp (xanh dương, «Đóng hộp được…»). «Chưa đổi» = Lỗi + Chưa xử lý + ngừng sử dụng.
- **Cỡ:** thân cao `max(16rem, min(29rem, 100vh − đỉnh − 14rem))`; lô ≤ 4 phòng trần 22rem. Số phòng không đổi giữa các bước nên hộp không đổi cỡ.
- **Hẹp (< 480px):** gộp «Đang là» vào ô «Kết quả» (hai cột), không cuộn ngang; nút chân tự xuống dòng.
- **Đang thử lại / tiếp tục:** giữ nguyên bảng, chỉ các dòng đang gửi ghi «Đang gửi lại…» / «Đang chạy…», nút chính quay.
- Ánh xạ control: `g-dialog-header` · `mat-progress-bar` · `.g-note--{tông}` · `.g-badge` · `g-simple-table` (`dense fixed stickyHeader`, `gSimpleCell`) · `.rp-chip` · `g-button`. Ví dụ doc-v3: `cards/cards-note` · `table/simple-table-custom` · `table/simple-table-sticky` · `progress/progress-bar-indeterminate` · `dialog-parts/dialog-parts-size`.

### 13.3 SRS / spec ↔ bản mẫu ↔ hộp TRƯỚC khi chuyển (bảng đối chiếu lúc duyệt)
| Phần tử | SRS M05-F03 / F-05-03 | Bản mẫu | Hộp trước khi chuyển | Kết luận |
|---|---|---|---|---|
| Hộp | M3 `dialog-xl`, Chọn → Kết quả | `dialog-md`, chỉ Kết quả | như mẫu | LỆCH đã chốt 2026-12-06 (chọn = thanh đáy + xác nhận lõi); cỡ: UI-05-03-22 |
| Tiêu đề | «Đặt trạng thái cho [N] phòng — Kết quả» | «Kết quả đặt buồng phòng sang X», N ở dòng Tổng | như mẫu | LỆCH nhỏ, giữ chữ đang chạy |
| Tiến độ | «[X]/[Y] phòng · lô [a]/[b]» | thanh chờ không số (một yêu cầu đồng bộ, không có X) | chỉ nút quay | LỆCH do cách chạy |
| Tổng theo kết quả | bốn số | bốn số + câu kết luận | bốn nhãn | KHỚP; câu kết luận: UI-05-03-19 |
| Thứ tự | Lô rồi STT (UI-05-03-8) | chưa đổi lên đầu | Lô, STT | UI-05-03-17 |
| Cột | STT · Lô · Phòng · Kết quả · Lý do hoặc mã · Trạng thái hiện tại | Phòng · Đang là · Kết quả + lý do + mã | Phòng · Kết quả · Chi tiết | UI-05-03-18 |
| Trạng thái hiện tại của dòng `ERR-STATE` | bắt buộc thấy trước khi Thử lại (UI-05-03-7, BR-M05-087) | có | KHÔNG | hộp cũ lệch — đã sửa |
| Phân trang | 100 dòng (UI-05-03-8) | có | không (1000 dòng một lần) | hộp cũ lệch — đã sửa |
| Lý do `ROOM_INACTIVE` | «Phòng đã ngừng sử dụng» | đúng | «Phòng ngoài tập cho thuê» | hộp cũ lệch — đã sửa |
| «Sao chép danh sách lỗi» | có | có | không | hộp cũ lệch — đã sửa |
| «Thử lại [n] dòng lỗi» | có, khoá khi đang chạy | có (nút chính) | có (nút phụ, «Đóng» là chính) | UI-05-03-20, UI-05-03-23 |
| «Tiếp tục» | khi lô dừng `ERR-DAY` | «Tiếp tục (n)», ẩn «Thử lại» | như mẫu | KHỚP (máy chủ từ chối Thử lại khi còn lô dừng) |
| Xác nhận tiếp tục (M4) | nêu ngày cũ → mới, số dòng, «dòng đã có kết quả không chạy lại» | không vẽ (hộp lõi) | chỉ số dòng, thiếu hai ngày và câu nhắc | hộp cũ lệch — đã sửa |
| Đóng khi đang chạy | đóng được, lô chạy tiếp, báo «Lô vẫn đang chạy, xem kết quả ở Lịch sử» (R-05-03-19, UI-05-03-9) | như SRS | «Đóng» khoá, × vẫn đóng được, không báo | UI-05-03-21 |

### 13.4 Điểm quyết — DEV CHỐT 2026-12-09 «ok làm theo mặc định» (cột «Mặc định»)
| Mã | Mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-05-03-17 | Phòng chưa đổi lên đầu bảng | Giữ Lô, STT đúng UI-05-03-8: phòng lỗi nằm lẫn giữa tối đa 1000 dòng |
| UI-05-03-18 | Ba cột; «Đang là» cho MỌI dòng; bỏ STT, Lô khỏi màn | Đủ sáu cột SRS: cần `dialog-xl`, không vừa điện thoại |
| UI-05-03-19 | Có câu kết luận «còn n phòng chưa đổi — bấm gì» | Chỉ bốn số đếm như hộp đang chạy |
| UI-05-03-20 | Còn việc thì «Thử lại» / «Tiếp tục» là nút chính, «Đóng» phụ | Như hộp đang chạy («Đóng» chính) |
| UI-05-03-21 | Đóng được khi đang chạy, kèm câu báo của SRS | Khoá cả × lẫn «Đóng» như hộp một phòng (decisions #31): trái chữ R-05-03-19 |
| UI-05-03-22 | `dialog-md` | `dialog-xl` theo SRS: rộng, nhiều khoảng trống với ba cột |
| UI-05-03-23 | Chữ nút «Thử lại dòng lỗi (n)» giữ như đang chạy | «Thử lại [n] dòng lỗi» đúng chữ SRS |

### 13.5 Việc chuyển (Bước 2, `/vibe`) — ĐÃ LÀM 2026-12-09
1. `parts/hkr-body.*`, `parts/hkr-view.util.ts` ở `main/room-plan/parts/`; mẫu `room-plan-hk-result.component.html` viết theo bản mẫu; bỏ bảng và scss cũ.
2. Phần mở hộp và gửi `BatchRetry` / `BatchResume` ở `room-plan.hk-result.ts`: lệnh ghi không sống theo hộp (đóng hộp thì sơ đồ vẫn nhận kết quả, `RequestId` vẫn khép, người dùng được báo); mỗi lô một bộ mã riêng.
3. Lỗi của hộp cũ đã sửa, mỗi lỗi một test đỏ trước khi sửa (`room-plan-hk-result.test.mjs`, HKR-B1 đến B11): không hiện «Đang là»; lý do `ROOM_INACTIVE` sai chữ; «Trước đó» sau Thử lại sai; đóng hộp làm chết lệnh ghi; câu lỗi của Tiếp tục sai; câu xác nhận Tiếp tục thiếu hai ngày; thanh đáy ghi «0/n»; hộp không đóng khi đổi khách sạn; phòng không còn bị ghi «Không có thay đổi».
4. Thêm so với bản mẫu `[AI-PROPOSED]`: thông báo nhanh kèm mã phòng chưa đổi khi lệnh xong sau lúc đóng hộp; khoá năm nút đổi hàng loạt khi còn một lệnh gửi lại; câu «Phòng không còn nên được bỏ qua.»; thanh đáy ghi «Đang đặt…».
5. Sau rà độc lập (2026-12-09), mỗi lỗi hành vi một test: mã yêu cầu gắn với nội dung gửi và khép khi đã nhận bảng (kể cả lô dừng vì đổi ngày); mất phản hồi không còn nói «chưa phòng nào đổi»; máy chủ từ chối vì trạng thái lô hoặc mất phản hồi thì hộp đọc lại bảng bằng `GetBatch`; lô dừng vì đổi ngày thì đọc lại ngữ cảnh; «Đang là» của dòng đã xử lý lấy giá trị máy chủ trả. Bảng của lần gửi trước có phòng nay lệch đích: dòng «Đã đổi sau đó» và câu «Đây là kết quả của lần gửi trước; n phòng đã đổi sau đó, tích lại nếu vẫn cần», không tự gửi lại (chữ dòng và chip đếm là `[AI-PROPOSED]`).

### 13.6 Tự kiểm
§0b #1 (kết luận + phòng chưa đổi đọc trước), #4 (thân cao cố định theo lô, thanh chờ và câu kết luận giữ chỗ), #5 / #16 (đang gửi vẫn giữ bảng), #19, #21 — đạt theo mã và test hành vi chạy mẫu HTML thật (node); CHƯA xem trên trình duyệt (cả #3 ở 1366 / 1920 / điện thoại), chưa chạy với máy chủ thật. Lệch luật lõi: không có. Lõi: `g-bulk-result-dialog` chỉ có thành công / lỗi (UI-05-03-4) nên giữ hộp riêng.

## 14. Rà soát UX độc lập 2026-12-24 — dev chốt THEO MẶC ĐỊNH đã viết (chỉ FE, không đổi nghiệp vụ)

> Nguồn: báo cáo rà UX độc lập 8 cụm (RoomPlan thuộc cụm B cùng RoomBlock, Customer). Nhóm S = phạm luật đã chốt ⇒ sửa; nhóm D = đề xuất, dev nhận mặc định. Test: `room-plan-ux-fix-20261224.test.mjs` (lớp thật + đột biến). CHƯA xem trên trình duyệt.

| Mã | Màn | Đã làm |
|---|---|---|
| S1b | Hộp «Kết quả đặt buồng phòng hàng loạt» (§13) | Bỏ «· ERR-…» cạnh lý do (mã lỗi ở `title`, vẫn nằm trong «Sao chép danh sách lỗi»); nhãn «Chưa xử lý (ERR-DAY)» → «Chưa xử lý» (kể cả câu «Tiếp tục») |
| S1e | Hộp «Cập nhật buồng phòng» | Nút «Lịch sử» + tooltip lấy chữ từ i18n (`room-plan.hk.dialog.history / historyTip`), hết chuỗi cứng |
| S2 | Bộ chọn phòng | Số trong câu báo viết «1.000» bằng bộ định dạng số của lõi (`sentenceNumber`) |
| S3 | M3 Chi tiết phòng | Tên trạng thái buồng phòng dùng lại họ `room-plan.tile.*` («Sạch», «Đã kiểm») — bỏ «Đã dọn / Đã kiểm tra» |
| S5 | M1 / M2 Tìm phòng | Giới hạn 50 ký tự bằng `maxLength` của ô; bỏ nhánh tự chặn + câu `err.keywordLong` |
| D6a | M1 thanh đơn | Chữ trên thanh (Theo đoàn): tên đặt phòng → tên người đặt → tên đối tác → mã đặt phòng; Theo trạng thái = mã đặt phòng; tooltip tám mục giữ nguyên (R-05-01-30) |
| D6b | M3 Chi tiết phòng | Thêm MỘT nút ở đầu hộp: «Khoá phòng…» (chưa khoá) / «Mở khoá…» (đang khoá) ⇒ mở hộp danh sách khoá CÓ SẴN của RoomBlock cho đúng phòng; quyền RoomBlock (Index + Create / Close; thiếu ⇒ ẩn); chi tiết chưa về ⇒ nút hiện nhưng KHOÁ, giữ chỗ đến khi có dữ liệu (thiếu cả Create lẫn Close ⇒ ẩn từ đầu; review 2026-12-24 R12-B); đóng ⇒ đọc lại chi tiết + sơ đồ nạp lại. Sửa R-05-02-28 (trước: «KHÔNG nút Khoá / Mở khoá») |
| D10 | M5 Tạo đơn | «Theo ngày / Theo giờ» (`ct-field choice`) → công tắc «Thuê theo giờ» (ô thật `rentalHour`, mặc định tắt) cùng cách và cùng chữ với hộp «Thêm mới» của Reservation; giá trị gửi vẫn `rentalType` 0 / 1 |
| D11 | M1 / M2 thanh công cụ | GIỮ các nhóm nút liền khối (Lịch phòng / Bảng phòng; 7 / 15 / 31; Ngày / Giờ; Theo đoàn / Theo trạng thái): luật «không dùng nhóm nút liền khối» chỉ áp TRONG FORM (decisions #40) |
| S11 | Thanh lọc | «Xoá lọc» (không «Xóa») |

Không làm (ghi `backlog.md`): gộp nút «Dọn / KLP» (giữ như dev chốt §0b #27); dựng lại nhãn `translate.instant` khi đổi ngôn ngữ (ứng dụng cố định tiếng Việt).
