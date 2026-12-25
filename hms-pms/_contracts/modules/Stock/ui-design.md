# UI/UX — Stock (tồn kho, sổ biến động, nhập kho, đối soát)

> Chưa có vòng thiết kế `pt-ui` (nợ ghi ở `ui-debt.md`). Tệp này giữ yêu cầu UI của dev để các lượt sau không làm mất; bố cục và quy tắc ở `screens.yaml` + `_architecture/features/F-12-01…05`.

## 0b. Yêu cầu UI của dev (tích luỹ)
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | Số không bù số 0: 96 hiện «96», 1.5 hiện «1,5» (tối đa 3 chữ số lẻ). | dev duyệt 2026-12-13 | đã sửa |
| 2 | Sổ biến động: thứ tự cột Ngày · Sản phẩm (ghim) · Kho · Nghiệp vụ · Chứng từ · Thay đổi tồn · Ghi lúc · Người ghi; bỏ Loại, Nguồn, Số lượng; Ghi chú ẩn. Dev duyệt sơ đồ cột, không cần bản mẫu `features/sample`. | dev duyệt 2026-12-13 | đã sửa |
| 3 | Nghiệp vụ từng dòng (Nhập hàng · Bán hàng · Trả hàng · Huỷ bán · Huỷ trả hàng · Chuyển đi · Chuyển đến · Kiểm kê); chip + ô lọc theo 4 nhóm đếm ở máy chủ. | dev duyệt 2026-12-13 | đã sửa |
| 4 | Chứng từ (Phiếu chuyển / Phiếu kiểm kê / Giao dịch) bấm mở được khi có quyền; nhập tay «—». | dev duyệt 2026-12-13 | đã sửa |
| 5 | Giờ ghi và người ghi thấy được mặc định, cột «Người ghi» MỘT dòng (tên + dd/MM/yyyy HH:mm nhạt cạnh bên — dev 2026-12-16 đổi từ hai dòng, decisions #36; màn 1366 cuộn ngang, cột Sản phẩm ghim); «Ghi lúc» ẩn mặc định, bật ở Cấu hình cột; cấu hình cột đã lưu không làm mất cột mới. (2026-12-13 dev duyệt «Ghi lúc» + «Người ghi» hiện; cách hiện hai dòng là mặc định đã báo dev 2026-12-14, CHỜ phản hồi.) | dev duyệt 2026-12-13; vòng sửa 2026-12-14 | đã sửa |
| 6 | Màn «Tồn kho» có nút trang «Nhập kho» (chính); tiêu đề cột «Tồn». | dev duyệt 2026-12-13 | đã sửa |
| 7 | Hộp Nhập kho có nút «Nhập và nhập tiếp»: giữ hộp và Kho, xoá Sản phẩm / Số lượng / Ghi chú. | chat dev 2026-12-13 «ok làm đi, thêm cả nút Nhập và nhập tiếp» | đã sửa; từ 2026-12-15 hộp nhập một sản phẩm bị thay bằng phiếu nhiều dòng (dòng 12), nút này không còn |
| 8 | Kiểm toàn vẹn kho: không hiện mã kỹ thuật; không có nút «Làm mới» trùng biểu tượng làm mới của lưới. | dev duyệt 2026-12-13 | đã sửa |
| 9 | Cột số canh phải ở các lưới kho và lưới Chuyển kho. | dev duyệt 2026-12-13 | đã sửa |
| 10 | Menu trang của Sổ biến động có «Phiếu kiểm kê». | dev duyệt 2026-12-13 | đã sửa |
| 11 | Tồn kho: không còn hàng ba ô phía trên bảng. Cột «Kho» luôn hiện, ô lọc ở đầu cột chọn MỘT trong: cộng tất cả kho (mặc định) · tách từng kho · một kho (bỏ công tắc «Xem theo từng kho», bỏ cộng riêng vài kho). Ngày tra thành ô lọc của cột «Tồn đến ngày». Dev chọn trên hai hình vẽ chữ, không dựng bản mẫu `features/sample`. | chat dev 2026-12-15 | đã sửa |
| 12 | Nhập kho là PHIẾU nhiều dòng có danh sách, không nhập từng sản phẩm một: gõ từng dòng (tìm sản phẩm → số lượng → Enter); bấm «Nhập kho» là vào kho ngay, sai thì «Huỷ phiếu» (ghi dòng đối ứng, không xoá); thêm ô «Nhà cung cấp» gõ tay, không giá / số hoá đơn. | chat dev 2026-12-15 | dev chốt trên bản mẫu 2026-12-15 («ok làm thật đi»); đã sửa lớp kiến trúc (F-12-03, A-197: đảo R-12-03-20, nới R-12-03-19); màn thật đã dựng 2026-12-15 ở `features/main/stock-receipt` (M9 danh sách · M10 hộp Nhập kho · M11 xem / huỷ; tab «Phiếu nhập»), bản mẫu `features/sample/stock-receipt` đã xoá, hộp nhập một sản phẩm `stock/receive` đã bỏ; sau khi huỷ hộp xem GIỮ MỞ và hiện «Đã huỷ» |

| 13 | KHÔNG dùng tab lồng. Bỏ hàng tab chung của module Kho («Tồn kho · Phiếu nhập · Sổ biến động · Chuyển kho · Đối soát kho») và hàng tab con («Dòng kho tự sinh / Kiểm toàn vẹn kho»); các màn Kho là BẢY mục PHẲNG ở menu trái, nhóm «Kho hàng», đúng thứ tự: Tồn kho · Phiếu nhập kho · Chuyển kho · Kiểm kê · Sổ biến động · Đối soát kho · Kiểm toàn vẹn kho. Mỗi trang tự có tiêu đề + biểu tượng đúng tên mục menu, hết khoảng trống của hàng tab (tiêu đề → nút trang → chip → bảng khít như Phiếu nhập kho / Chuyển kho). Đảm bảo thẩm mỹ (dev dặn riêng). | chat dev 2026-12-15 («tab lồng xấu»; «đảm bảo thẩm mỹ») | đã sửa (decisions #34, A-200); CHƯA xem trên màn thật |
| 14 | Review UX độc lập (dev chốt 2026-12-24, S1c): Đối soát kho ẩn mặc định cột «Mã giao dịch» (khoá cột V3); hộp chi tiết dòng kho đầu hộp «Dòng kho · [Sản phẩm] · [ngày]», bỏ «Mã giao dịch» / «Mã dòng chi tiết»; chi tiết vướng bỏ «Mã đối tượng» (Id nội bộ không lên chữ chính màn). | dev chốt review UX 2026-12-24 | đã sửa |
| 15 | Hộp Phiếu nhập kho giữ KHÔNG có «Lưu và thêm mới» (phiếu nhiều dòng) và ghi lý do bằng chú thích SAVENEW-NA ở chân hộp; chỉ hộp Chuyển kho bật nút này (D5a). | dev chốt review UX 2026-12-24 | đã sửa |

## Quy ước chung đã chốt (áp cho phần chạm tới)
- Ô lọc chọn ở cột / Bộ lọc nâng cao: danh sách nạp sẵn (không tìm qua API, mở ra phải có mục); do lõi vẽ; chữ lựa chọn = tên (trùng mới kèm mã).
- Cột lọc được thì có ô lọc; danh sách mỗi bản ghi một dòng, ghim cột sản phẩm, cuộn ngang trong khung; cột hành động không giãn.
- Giải pháp đơn giản, dùng cái sẵn có; không hiện mã kỹ thuật; kiểm ô nhập chỉ bằng lõi (không tự đặt focus).

## Chưa xem trên trình duyệt
Lượt 2026-12-13 đã chụp màn (điều phối) rồi sửa theo ảnh; lượt sửa 2026-12-14 chỉ kiểm bằng biên dịch và test, chờ chụp lại. Lượt 2026-12-15 (dòng 13: bỏ hàng tab, bảy mục menu phẳng, tách controller) mới kiểm bằng biên dịch và test node — cần chụp sáu màn Kho (ui-snap) sau khi chạy `sso-130`.
