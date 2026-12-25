# Cấu trúc menu PMS (A-105, 2026-11-29)

Menu lấy từ SSO: **vùng** (nhóm gốc `ParentId = 0`, chữ tiêu đề không bấm được) → **nhóm** gập mở → **mục** (controller). Nhóm chỉ có một mục thì hiện thẳng mục; nhóm rỗng không lên menu. Sắp xếp bằng script `scripts/sql/2026-11-29_sso-096_sap-xep-menu-pms.sql` (chạy lặp an toàn, không đổi quyền đã cấp).

## Quy tắc đặt mục mới
- Việc làm hằng ngày của nhân viên → vùng **Nghiệp vụ**. Danh mục, cấu hình, tham số → vùng **Thiết lập**.
- Script SSO của module mới tạo-nếu-thiếu đúng vùng và nhóm theo bảng dưới (theo tên, `ParentKey`); KHÔNG tạo vùng gốc mới.
- Nhóm quá 8 mục thì tách; nhóm không bao giờ có hơn một cấp con.

## Vùng «Nghiệp vụ» (thứ tự 1)
| # | Nhóm | Biểu tượng | Mục hiện có | Mục sắp có (module) |
|---|---|---|---|---|
| 0 | Dashboard | `dashboard` | Dashboard (#47 `OperationsReport`, route `operations-report`) — nhóm MỘT mục nên hiện thẳng, là mục đầu tiên sau «Bàn làm việc» (sso-140, A-228, 25/12/2026) | |
| 1 | Lễ tân | `concierge` | Khách hàng | Đặt phòng #28 (thứ tự 1), Sơ đồ phòng #29 (2), Buồng phòng #30 (3), Khiếu nại #41 (5) |
| 2 | Thu ngân | `point_of_sale` | — | Ca làm việc #26 (1), Thu chi tiền mặt #27 (2), Folio #31 (3), Thu tiền đối tác #32 (4) |
| 3 | Kho hàng | `inventory` | Chuyển kho | Tồn kho #38 (1), Kiểm kê #39 (2) |
| 4 | Khai báo lưu trú | `badge` | — | Khai báo #37 |
| 5 | Đóng ngày | `event_available` | Ngày hệ thống | |
| 6 | Báo cáo | `assessment` | — | Báo cáo (trung tâm, thứ tự 0), Quản lý báo cáo (9); #46 Doanh thu, #48 Khách ẨN khỏi menu từ 22/12/2026 (`IsShow = 0`, sso-136, A-219); #47 Vận hành chuyển lên nhóm «Dashboard» từ 25/12/2026 (sso-140, A-228) |

## Vùng «Thiết lập» (thứ tự 2)
| # | Nhóm | Biểu tượng | Mục |
|---|---|---|---|
| 1 | Khách sạn và phòng | `apartment` | Khách sạn, Khu vực, Tầng, Loại phòng, Phòng (+ ba mục ẩn: Phòng thông nhau, Ghi chú gắn phòng, Khoá phòng) |
| 2 | Dịch vụ và sản phẩm | `room_service` | Loại dịch vụ, Dịch vụ, Gán dịch vụ, Sản phẩm, Đơn vị tính, Kho, Mức thuế phí |
| 3 | Bảng giá | `payments` | Giá theo ngày, Giá theo giờ, Phụ phí đến sớm và về muộn |
| 4 | Đối tác và hạng khách | `groups` | Hạng khách, Nhóm đối tác, Đối tác |
| 5 | Danh mục chung | `category` | Nguồn đặt phòng, Hình thức thanh toán, Ghi chú nâng cao, Loại khiếu nại |
| 6 | Quy định vận hành | `tune` | Danh mục ca, Hạn khai báo và thời hạn lưu |
| 7 | Thông báo | `notifications` | Mẫu, Quy tắc, Tham số gửi (+ Nhật ký gửi #45 khi có) |
| 8 | Hoá đơn điện tử | `receipt_long` | Cấu hình hoá đơn điện tử, Ánh xạ mức thuế (tạm dừng, A-103) |

## Vùng «Hệ thống» (thứ tự 90, cuối menu) — A-105, sso-097
Dành cho quản trị hệ thống, KHÔNG phải quản trị khách sạn. Cấp bằng vai trò `HMS_SYSTEM` (đủ) và `HMS_LOG` (chỉ xem nhật ký); vai trò `QUAN_TRI` không có các mục này.

| Nhóm | Mục |
|---|---|
| Cấu hình hệ thống | Cấu hình hệ thống, Chế độ bảo trì, Thông tin phần mềm |
| Giám sát & An toàn | Giám sát hệ thống, Lịch sử thay đổi cấu hình, Bảng điều khiển sử dụng, Đồng bộ từ SSO |
| Xem nhật ký | Nhật ký hành động, Sự kiện bảo mật, Nhật ký kỹ thuật, Nhật ký hệ thống, Tệp nhật ký |

Chưa đưa vào menu (có route và quyền ở lõi, chưa đăng ký cho hms): Cảnh báo chủ động (`alerts`), Đơn vị và địa giới (`department`, `city`, `ward`, `nationality`), nhật ký gửi tin (`message-deliveries`).
