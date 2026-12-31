# Cấu trúc menu PMS

Tệp này nói menu ĐANG CHẠY có gì, dựng lại ngày 27/12/2026 (A-238) bằng cách đọc lần lượt các script `scripts/sql/*sso-058…sso-148*` theo số. Hai vùng nghiệp vụ có 63 mục: 55 mục hiện, 8 mục ẩn (cập nhật 30/12/2026, thêm ba mục Hotel Link). Chưa đối chiếu với CSDL của máy chủ SSO (đợt này không chạy SQL).

Menu lấy từ SSO: **vùng** (nhóm gốc `ParentId = 0`, chữ tiêu đề không bấm được) → **nhóm** gập mở → **mục** (controller). Nhóm chỉ có một mục hiện thì menu hiện thẳng mục đó; nhóm rỗng không lên menu. Người dùng chỉ thấy mục mà vai trò của họ có quyền xem; sáu vai trò mẫu ở `vai-tro-mau.md` (sso-143).

## Script nào quyết định cây này
| Script | Làm gì |
|---|---|
| sso-058 … sso-095 | Đăng ký các mục đầu tiên, nhóm gốc kiểu cũ |
| **sso-096** (A-105) | Xếp lại thành hai vùng «Nghiệp vụ», «Thiết lập» và các nhóm; đây là nguồn sắp xếp gốc |
| sso-097 | Vùng «Hệ thống», chép từ phần mềm nguồn |
| sso-098 … sso-120 | Thêm Folio, công nợ đối tác, khiếu nại, buồng phòng, kho, sơ đồ phòng, khai báo, báo cáo, hoá đơn, nhật ký gửi |
| sso-123 | Ẩn «Nộp quỹ và chi tiền mặt» |
| sso-128, sso-130 (A-200) | Thêm «Phiếu nhập kho»; tách ba mục khỏi «Tồn kho»; đặt lại thứ tự nhóm «Kho hàng» |
| sso-133 | Thêm trung tâm «Báo cáo» và «Quản lý báo cáo» (sso-134, sso-135 thêm hai mục ẩn, sso-138 đã gỡ) |
| sso-136 (A-219) | Ẩn ba mục báo cáo cũ |
| sso-140 (A-228) | Đưa «Dashboard» lên đầu vùng «Nghiệp vụ» |
| sso-143 | Tạo sáu vai trò mẫu; không đổi menu |
| sso-148 (A-246) | Đưa «Quản lý báo cáo» sang vùng «Thiết lập»; «Báo cáo» bấm là vào thẳng |
| sso-149 (A-255) | Thêm ba mục Hotel Link: «Đơn từ Hotel Link», «Đồng bộ phòng trống» (Lễ tân), «Cấu hình Hotel Link» (Khách sạn và phòng) |

Các script sso khác chỉ thêm hoặc gỡ quyền, không đổi cây.

## Quy tắc đặt mục mới
- Việc làm hằng ngày của nhân viên → vùng **Nghiệp vụ**. Danh mục, cấu hình, tham số → vùng **Thiết lập**.
- Script SSO của module mới tạo-nếu-thiếu đúng vùng và nhóm theo bảng dưới (theo tên, `ParentKey`); KHÔNG tạo vùng gốc mới.
- Nhóm quá 8 mục thì tách; nhóm không bao giờ có hơn một cấp con.
- Script nào thêm, ẩn, đổi tên hay đổi chỗ một mục thì cùng lượt sửa bảng dưới.

## Vùng «Nghiệp vụ» (thứ tự 1)
| # | Nhóm | Biểu tượng | Mục hiện trên menu (thứ tự) | Mục ẩn khỏi menu |
|---|---|---|---|---|
| 0 | Dashboard | `dashboard` | (1) Dashboard `operations-report` — Dashboard một trang; A-228 đưa lại lên menu | — |
| 1 | Lễ tân | `concierge` | (1) Đặt phòng `reservation`<br/>(2) Sơ đồ phòng `room-plan`<br/>(3) Buồng phòng `housekeeping`<br/>(4) Khách hàng `customer`<br/>(5) Khiếu nại `complaint`<br/>(6) Đơn từ Hotel Link `channel-order` — 30/12/2026 (A-255)<br/>(7) Đồng bộ phòng trống `channel-sync` — như trên | — |
| 2 | Thu ngân | `point_of_sale` | (1) Ca làm việc `shift`<br/>(2) Folio `folio`<br/>(4) Công nợ đối tác `partner-receipt`<br/>(5) Hoá đơn điện tử `e-invoice` — mở lại 03/12/2026 (A-144)<br/>(6) Tra cứu hoá đơn điện tử `e-invoice-log` | Nộp quỹ và chi tiền mặt `shift-cash-movement` — ẩn từ 13/12/2026: làm ngay ở trang «Ca làm việc» |
| 3 | Kho hàng | `inventory` | (1) Tồn kho `stock`<br/>(2) Phiếu nhập kho `stock-receipt`<br/>(3) Chuyển kho `stock-transfer`<br/>(4) Kiểm kê `stock-count`<br/>(5) Sổ biến động `stock-movement` — tách khỏi «Tồn kho» 15/12/2026 (A-200)<br/>(6) Đối soát kho `stock-reconciliation` — như trên<br/>(7) Kiểm toàn vẹn kho `stock-integrity` — như trên | Ngưỡng duyệt kiểm kê `StockSetting` — ngưỡng duyệt nằm trong màn «Kiểm kê» |
| 4 | Khai báo lưu trú | `badge` | (1) Khai báo lưu trú `declaration` | — |
| 5 | Đóng ngày | `event_available` | (1) Ngày hệ thống `night-audit` | — |
| 6 | Báo cáo | `assessment` | (0) Báo cáo `report-center` — mục hiện duy nhất nên bấm là vào thẳng | Doanh thu `revenue-report` — ẩn từ 22/12/2026 (A-219): vào từ trung tâm «Báo cáo»<br/>Khách `guest-report` — như trên |

## Vùng «Thiết lập» (thứ tự 2)
| # | Nhóm | Biểu tượng | Mục hiện trên menu (thứ tự) | Mục ẩn khỏi menu |
|---|---|---|---|---|
| 1 | Khách sạn và phòng | `apartment` | (1) Khách sạn `hotel`<br/>(2) Khu vực `zone`<br/>(3) Tầng `floor`<br/>(4) Loại phòng `room-type`<br/>(5) Phòng `room`<br/>(9) Cấu hình Hotel Link `channel-config` — 30/12/2026 (A-255) | Phòng thông nhau `RoomConnection` — mở từ dòng của màn «Phòng»<br/>Ghi chú nâng cao gắn phòng `RoomAdvancedNote` — như trên<br/>Khoá phòng `RoomBlock` — như trên |
| 2 | Dịch vụ và sản phẩm | `room_service` | (1) Loại dịch vụ `service-type`<br/>(2) Dịch vụ `service`<br/>(3) Gán dịch vụ cấu hình `hotel-service-binding`<br/>(4) Sản phẩm `product`<br/>(5) Đơn vị tính `measure-unit`<br/>(6) Kho `warehouse`<br/>(7) Mức thuế phí `tax-and-service-charge` | — |
| 3 | Bảng giá | `payments` | (1) Giá theo ngày `ticket-price-for-day`<br/>(2) Giá theo giờ `ticket-price-for-hour`<br/>(3) Phụ phí đến sớm và về muộn `ticket-price-early-late` | — |
| 4 | Đối tác và hạng khách | `groups` | (1) Hạng khách `guest-class`<br/>(2) Nhóm đối tác `partner-group`<br/>(3) Đối tác `partner` | — |
| 5 | Danh mục chung | `category` | (1) Nguồn đặt phòng `booking-status`<br/>(2) Hình thức thanh toán `payment-method`<br/>(3) Ghi chú nâng cao `advanced-note`<br/>(4) Loại khiếu nại `complaint-category` | — |
| 6 | Quy định vận hành | `tune` | (1) Danh mục ca `shift-definition`<br/>(2) Hạn khai báo và thời hạn lưu `declaration-setting` | — |
| 7 | Thông báo | `notifications` | (1) Mẫu thông báo `notification-template`<br/>(2) Quy tắc thông báo `notification-rule`<br/>(3) Tham số gửi thông báo `notification-setting`<br/>(4) Nhật ký gửi thông báo `notification-log` | — |
| 8 | Hoá đơn điện tử | `receipt_long` | (1) Cấu hình hoá đơn điện tử `einvoice-provider`<br/>(2) Ánh xạ mức thuế `einvoice-tax-rate-map` | Nguồn tra cứu mã số thuế `EInvoiceTaxLookup` — khối trong màn «Cấu hình hoá đơn điện tử» |
| 9 | Quản lý báo cáo | `settings` | (1) Quản lý báo cáo `report-setup` — chuyển từ nhóm «Báo cáo» 28/12/2026 (A-246), hiện thẳng | — |

## Quyền của ba mục Hotel Link (A-255)
`sso-150` chỉ cấp cho Quản trị viên. Khách sạn dùng kênh bán thì cấp thêm ở màn Vai trò; gợi ý, dev chưa duyệt:

| Vai trò | Đơn từ Hotel Link | Đồng bộ phòng trống | Cấu hình Hotel Link |
|---|---|---|---|
| Lễ tân | Xem, chi tiết, Kéo ngay, xử lý đơn vướng | Xem | — |
| Quản lý | đủ, gồm Áp dù hết phòng | đủ, gồm Đẩy | Xem |

## Vùng «Hệ thống» (thứ tự 90, cuối menu) — A-105, sso-097
Dành cho quản trị hệ thống, KHÔNG phải quản trị khách sạn. Cấp bằng vai trò `HMS_SYSTEM` (đủ) và `HMS_LOG` (chỉ xem nhật ký); vai trò `QUAN_TRI` chỉ có mục «Nhật ký hành động», xem trong đơn vị của mình (dev 2026-12-28, `sso-144`), không có các mục khác.

| Nhóm | Mục |
|---|---|
| Cấu hình hệ thống | Cấu hình hệ thống, Chế độ bảo trì, Thông tin phần mềm |
| Giám sát & An toàn | Giám sát hệ thống, Lịch sử thay đổi cấu hình, Bảng điều khiển sử dụng, Đồng bộ từ SSO |
| Xem nhật ký | Nhật ký hành động, Sự kiện bảo mật, Nhật ký kỹ thuật, Nhật ký hệ thống, Tệp nhật ký |

Chưa đưa vào menu (có route và quyền ở lõi, chưa đăng ký cho hms): Cảnh báo chủ động (`alerts`), Đơn vị và địa giới (`department`, `city`, `ward`, `nationality`), nhật ký gửi tin (`message-deliveries`).
