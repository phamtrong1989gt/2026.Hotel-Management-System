---
module: GuestReport
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-12-01
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — GuestReport

> DEV CHỐT 8 (prep-prompt, A-133): sáu báo cáo HOÃN UI/UX — sinh bản CƠ BẢN theo `ux/kinds/analytics-dashboard` («xuất sổ / thống kê») + control có sẵn của lõi (`g-simple-table`, `g-stat-tiles`, `g-note`,
> `ct-date-range`, `ct-select-for-storage`, `ct-select-for-api-multi`), KHÔNG CSS riêng, KHÔNG thư viện biểu đồ. Một route `guest-report` + thanh chọn 6 báo cáo (khuôn #46 / #47).

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| M1 — Khách theo quốc tịch và hạng | «thống kê» + khối tổng hợp 5 ô | 2 ô lọc · 4 cột · hàng Tổng | ô «Phòng-đơn chưa gán khách» chưa có tông cảnh báo; chưa biểu đồ tròn cơ cấu | `…/guests/` |
| M2 — Tỷ lệ huỷ và NoShow | «thống kê» | 4 ô lọc · 8 cột · hàng Tổng | ghi chú «Tính theo» + cảnh báo phí huỷ đang là `g-note` chung dưới bảng (chưa dải cảnh báo riêng trên cột Phí huỷ) | `…/cancel/` |
| M3 — Số đêm trung bình | «thống kê» | 2 ô lọc · 6 cột | dòng «thuê giờ không tính» là `g-note` thường | `…/stay/` |
| M4 — Dịch vụ sử dụng | «xuất sổ» | 6 ô lọc · 17 cột · dòng con sản phẩm | NÚT MỞ RỘNG dòng sản phẩm chưa có ở `g-simple-table` ⇒ dòng con hiện thẳng dưới tên dịch vụ; ô Người ghi là ô CHỮ nhập mã (OQ-M15-046 — lõi chưa có danh sách người dùng theo khách sạn ⇒ đổi sang ô chọn người dùng khi lõi có); cấu hình cột ẩn chưa có ⇒ hiện đủ 17 cột | `…/service-usage/` |
| M5 — Thanh toán của khách | ba card bảng | 7 ô lọc · 7 + 4 + 12 cột | ô Ca là ô chữ nhập mã (D89 phương án A); tiêu đề cột ghi quy ước dấu (OQ-M15-052) qua nhãn + chú thích | `…/payments/` |
| M6 — Báo cáo theo đơn | «xuất sổ» | 5 ô lọc · 17 cột · 2 nút tác vụ | tiêu đề cột tiền «Luỹ kế đến [Số liệu lúc]» đang là chú thích dưới bảng; cột nhiều ⇒ cuộn ngang | `…/orders/` |
| M7 — Chi tiết đơn | `detail-dialog` fullscreen | 12 cột · dải tổng nhóm | dải tổng theo nhóm là hàng chữ (chưa `g-stat-tiles`) | `…/order-detail/` |
| Khung in (M1–M6) | khung in trong trang | — | ĐÃ THAY 2026-12-20 bằng PDF dựng ở dịch vụ báo cáo (A4, tiêu đề cột lặp mỗi trang); khối in HTML cũ còn trong mã nhưng không dùng — chờ dọn | `…/parts/guest-report-print.*` |

## Đã làm ở đợt UI/UX 6 (2026-12-09, dev duyệt phác «ok, 1 đổi ô chọn, 2 giữ»)
- Hàng lọc dựng lại theo khuôn «xuất sổ»: MỘT hàng ô lọc xuống dòng được (rộng theo nội dung, không chia lưới đều), hàng nút riêng (Xem · Đặt lại · Xuất Excel · In), dòng «Ngày hệ thống …» dưới cùng; nhãn ô đầu không còn bị cắt. CSS dùng chung ở `FE/src/app/features/main/report-filter/report-filter.scss` (chỉ token `--g-*`, biến độ rộng `--rpt-w-*`, theo tiền lệ `room-plan.component.scss`) — LÕI chưa có lớp «hàng lọc xuất sổ» dùng chung; khi có thì bỏ tệp này.
- Nhóm nút liền khối (`ct-choice-group`) trong hàng lọc đổi thành ô chọn một giá trị có nhãn (`ct-select-for-storage`): Huỷ và NoShow (2 nhóm), Khách theo quốc tịch và hạng, Báo cáo theo đơn (2 nhóm) — tổng 5 nhóm → ô chọn.
- «Sổ» (Guest Ledger | Tiền cọc | City Ledger; Khách đến | Khách đi) GIỮ `g-tabs variant="segmented"` — chuẩn lõi, dev chốt giữ.
- Nút «Xem» vẫn khoá khi bộ lọc sai và nêu lý do ở tooltip (khoá trạng thái có chủ ý).
- Ô chọn nhiều + nút «Chọn tất cả» (Huỷ và NoShow, Số đêm trung bình) gói một khối `.rpt-pair`; ô «Loại» (Thanh toán của khách) rộng riêng `--rpt-w-wide` 27rem vì mặc định chọn sẵn bốn loại (lõi cắt chữ «…» không có tooltip — nợ lõi).

## Đã làm ở đợt review UX 2026-12-24 (dev chốt)
- «Tiền DV» một cột (màn + tệp Xuất); khoá Xuất / In khi ô lọc đã đổi; cột «Hành động»; ghim 2 cột đầu + đầu bảng ở «Theo đơn» và «Dịch vụ sử dụng»; hộp chi tiết đơn bỏ chân «Đóng» và đóng bằng Esc; bảng dense + trackBy. Chưa làm: S7 (ô chọn người ghi / ca).
