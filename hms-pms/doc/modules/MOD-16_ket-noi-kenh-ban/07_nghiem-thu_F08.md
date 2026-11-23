---
part_of: MOD-16
file: 07_nghiem-thu_F08.md
kind: acceptance
function: M16-F08
read_first: 00_index.md
also_read: [04_F08_theo-doi-nhat-ky-va-doi-soat.md]
---
# MOD-16 Nghiệm thu M16-F08 Theo dõi, nhật ký và đối soát

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M16-007 | Quản trị viên nhập Authentication Key mới kèm lý do | Xem dòng nhật ký của core và màn hình cấu hình | Nhật ký core ghi mã hành động, người, thời điểm, lý do, giá trị trước và giá trị sau của khoá; màn hình hiện khoá đầy đủ cùng `KeyVersion` | BR-M16-007, BR-M16-008 |
| AC-M16-011 | Ba tình huống: chưa có ánh xạ loại phòng nào; `IsPaused` true; thiếu đối tác mặc định | Job đẩy và job kéo tới chu kỳ | Job bỏ lượt; M16-F08 hiện lý do cụ thể ("Chưa có ánh xạ loại phòng", "Kết nối đang tạm dừng", "Thiếu đối tác mặc định"); nhật ký ghi tối đa một dòng bỏ lượt cho mỗi lý do mỗi giờ | BR-M16-013, BR-M16-022 |
| AC-M16-020 | `ChannelSyncLog` có 100 dòng, trong đó 10 dòng quá `SyncLogDays` | Người dùng tìm cách sửa hoặc xoá một dòng bằng giao diện hoặc API; tác vụ dọn dẹp chạy | Không có nút hay lệnh sửa, xoá; chỉ tác vụ dọn dẹp xoá 10 dòng quá hạn | BR-M16-022, BR-M16-117 |
| AC-M16-097 | Có 5 dòng Pending, 2 Failed, 3 đơn NeedAction (1 quá hạn), kết nối đang tạm dừng | Mở Tổng quan | Hiện chế độ, tạm dừng, kết quả xác thực, các mốc thời gian, số dòng và tuổi dòng cũ nhất, số đơn NeedAction và quá hạn, số ô lệch lần đối soát gần nhất, và lý do job đang bỏ lượt ("Kết nối đang tạm dừng"); chỉ đọc | BR-M16-110 |
| AC-M16-098 | 5,000 dòng nhật ký, một phần là lỗi `XAC_THUC` | Lọc hướng Đi, kết quả Lỗi, lớp lỗi `XAC_THUC`, khoảng 7 ngày | Danh sách đúng các dòng khớp, mới nhất trước, phân trang 50; chi tiết hiện thông điệp đầy đủ đã lược dữ liệu cá nhân; mặc định khoảng thời gian là 7 ngày gần nhất | BR-M16-111 |
| AC-M16-099 | Deluxe 2026-12-01 đến 2026-12-05: ô 1 chưa từng đẩy, ô 2 có dòng Pending phủ, ô 3 có dòng Failed phủ, ô 4 thuộc loại phòng mất ánh xạ, ô 5 lệch mà không có dòng nào | Mở Đối soát | Mặc định chỉ hiện ô lệch; mỗi ô đúng một nguyên nhân lần lượt "Chưa đẩy", "Có dòng đang chờ", "Dòng lỗi", "Chưa ánh xạ hoặc mã không còn", "Lệch chưa rõ nguyên nhân"; không gọi kênh; nút Mở Đồng bộ thủ công mang phạm vi đã chọn | BR-M16-112, BR-M16-113 |
| AC-M16-100 | Bảng đối soát có 60,000 dòng sau lọc; bảng nhật ký có 800 dòng | Xuất file từng bảng | Bảng 60,000 dòng bị từ chối với "Hãy thu hẹp bộ lọc"; bảng 800 dòng xuất đúng bộ lọc đang hiển thị; tệp không có khoá hay dữ liệu cá nhân; có nhật ký người xuất, bảng và bộ lọc | BR-M16-114 |
| AC-M16-101 | Có 4 đơn Cần xử lý (2 quá hạn), 1 dòng Failed, chưa có `BaselineAt`; sau đó CF-33 tắt | Xem menu và đầu màn hình | Hiện "Cần xử lý 4 (2 quá hạn)", "Failed 1", "Cần đồng bộ đầy đủ"; khi CF-33 tắt menu và cảnh báo biến mất | BR-M16-115 |
| AC-M16-102 | 30 loại phòng đã ánh xạ, cửa sổ 720 ngày | Mở Tổng quan và Đối soát toàn phạm vi | Mỗi màn trả trong 10 giây; dữ liệu lấy bằng một truy vấn khung nhìn theo khoảng ngày cho mọi loại phòng | BR-M16-116 |
| AC-M16-120 | Có 5 đơn Cần xử lý (3 `DUYET_TAY`, 2 `HET_PHONG`), 2 đơn quá hạn; CF-33 bật | Mở màn hình MOD-16 và xem điểm vào menu của module; xử lý một đơn rồi tải lại; sau đó tắt CF-33 | Huy hiệu "5" kèm 2 quá hạn hiện ở điểm vào menu và đầu mọi màn hình; sau khi một đơn được xử lý huy hiệu giảm ở lần tải lại kế; khi CF-33 tắt mục menu và huy hiệu biến mất | BR-M16-115 |
| AC-M16-121 | Đóng ngày; MOD-16 bật CF-33; `ManualHandlingWarnHours` là 12; hai đơn NeedAction: một đơn `DUYET_TAY` vào 14 giờ trước, một đơn `HET_PHONG` vào 5 giờ trước; một khách sạn khác tắt CF-33 | Chạy kiểm Đóng ngày (GATE-05) và Rà soát dữ liệu (XF-33) ở dạng Hiện tại; sau đó đổi `ManualHandlingWarnHours` thành 4 | NA-36 báo đúng 1 vướng mức Cảnh báo mã `DON_KENH_CHO_XU_LY` cho đơn 14 giờ, nêu mã đơn kênh, mã lý do, ngày nhận; `ActorUser` là người xử lý lần cuối hoặc "Không xác định"; `FixLink` mở danh sách Cần xử lý; không chặn Đóng ngày; khách sạn tắt CF-33 trả Đạt; NA-36 không thuộc danh sách bắt buộc nên thiếu dòng kết quả không là `KIEM_TRA_KHONG_DANG_KY`; với 4 giờ cả hai đơn đều báo | BR-M16-127 |
