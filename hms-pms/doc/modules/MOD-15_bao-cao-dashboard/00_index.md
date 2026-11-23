---
id: MOD-15
type: module-spec
title: Báo cáo và Dashboard
version: 0.21
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: per_hotel
depends_on: [MOD-01, MOD-02, MOD-03, MOD-06, MOD-07, MOD-08, MOD-09, MOD-11, MOD-12]
used_by: []
actors: [Lễ tân, Thu ngân, Quản lý khách sạn, Chủ sở hữu, Kế toán, Quản lý kho]
functions: [M15-F01, M15-F02, M15-F03, M15-F04, M15-F05, M15-F06, M15-F07, M15-F08, M15-F09, M15-F10, M15-F11, M15-F12, M15-F13, M15-F14, M15-F15, M15-F16, M15-F17, M15-F18, M15-F19]
sources:
  - _session/sources/docs/M18_BaoCaoDashboard.md.md
  - _session/sources/docs/M14_VanHanhThucChien.md.md
  - _session/sources/docs/M10_KeToanTaiChinh.md.md
  - _session/sources/docs/M15_QA_KeHoachKiemThu.md.md
  - _session/sources/docs/M7_PhuLuc.md.md
  - _session/sources/docs/UX_PhanTichManHinh.md__4.md
  - _session/sources/docs/DB_CoSoDuLieu.md__2.md
  - _session/sources/docs/DB_CoSoDuLieu.md__3.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
updated: 2026-11-20
---

# MOD-15 Báo cáo và Dashboard

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Cho lễ tân, quản lý khách sạn (GM), chủ sở hữu (Owner), kế toán và quản lý kho xem mười tám báo cáo và một Dashboard của khách sạn đã chọn: công suất, ADR, RevPAR, doanh thu theo nhóm dịch vụ, sổ công nợ (Guest Ledger, tiền cọc nhận trước, City Ledger), khách đến và đi, báo cáo nhanh cuối ngày, Night Audit, tồn kho, đối chiếu doanh thu và hoá đơn, báo cáo kiểm soát nội bộ, và bốn báo cáo thống kê thêm theo D78: doanh thu và số đêm theo nhóm nguồn khách và đối tác, khách theo quốc tịch và hạng khách, tỷ lệ huỷ và NoShow, số đêm lưu trú trung bình và số khách, và ba báo cáo chi tiết thêm theo D84: danh sách dịch vụ sử dụng, thanh toán của khách, báo cáo theo đơn. Mọi báo cáo là truy vấn chỉ đọc qua các khung nhìn do module chủ dữ liệu công bố, không thêm bảng lưu số liệu và không gọi lệnh ghi (XF-20). Dashboard cho GM thấy mỗi ngày bốn số: tỷ lệ lấp đầy, ADR, RevPAR và số phòng trống ngày mai, kèm thẻ khai báo lưu trú quá hạn. |
| Phạm vi dữ liệu | Theo khách sạn (`per_hotel`). Báo cáo chỉ đọc nên người dùng chọn và đổi khách sạn ngay trong bộ lọc, mỗi lần xem đúng một khách sạn; không có báo cáo tổng hợp nhiều khách sạn (D21). Hồ sơ khách và đối tác thuộc một khách sạn (D75): báo cáo chỉ hiện khách và đối tác của khách sạn đang xem. Module không có bảng riêng và không ghi dữ liệu nào. |
| Tác nhân | Lễ tân (công suất, sổ công nợ, khách đến và đi); GM (công suất, ADR, RevPAR, doanh thu, báo cáo nhanh cuối ngày, Night Audit, Dashboard, báo cáo kiểm soát nội bộ); Owner (báo cáo nhanh cuối ngày, Dashboard, báo cáo kiểm soát nội bộ, bốn báo cáo thống kê); kế toán (ADR, doanh thu, sổ công nợ, Night Audit, đối chiếu doanh thu và hoá đơn, doanh thu theo nhóm nguồn khách và đối tác); GM còn xem bốn báo cáo thống kê; quản lý kho (tồn kho). Cột người xem chính là đề xuất của người lập, suy từ cột "Ai xem" của SRS cũ và từ phiếu 0.4.0; vai trò nào dùng mã hành động nào do core cấu hình sau, giai đoạn này luồng phẳng (D12). Ba báo cáo chi tiết của D84: danh sách dịch vụ sử dụng (kế toán, quản lý khách sạn, lễ tân), thanh toán của khách (kế toán, thu ngân, quản lý khách sạn), báo cáo theo đơn (kế toán, quản lý khách sạn, lễ tân). |
| Phụ thuộc | `depends_on`: MOD-01 (tên đơn vị tính của sản phẩm, quốc tịch kèm cờ khách trong nước `IsDomestic` và hạng khách qua VW-10), MOD-02 (khách sạn, phòng, loại phòng, khoá phòng, dịch vụ, loại dịch vụ, sản phẩm và giá bán, mã gán dịch vụ chỉ để cảnh báo thiếu cấu hình, qua VW-07), MOD-03 (đối tác và khách qua VW-09, truy vấn kèm `HotelId` của báo cáo, D75), MOD-06 (khả dụng phòng, phòng-đơn, đơn, khách theo phòng-đơn qua VW-02, VW-03, VW-04, VW-21), MOD-07 (hạn và trạng thái khai báo lưu trú qua VW-15, thêm từ bản 0.4.0), MOD-08 (sổ giao dịch, số dư, bill của đơn và thu công nợ đối tác qua VW-05, VW-06, VW-22, VW-20), MOD-09 (hoá đơn điện tử qua VW-12, thêm từ bản 0.4.0), MOD-11 (ngày hệ thống, nhật ký đóng ngày và số phòng khả dụng chốt lúc đóng ngày qua VW-01, VW-14), MOD-12 (tồn kho và phiếu kiểm kê qua VW-13). MOD-15 thuộc tầng 4 Tổng hợp (mục 3.1 hợp đồng luồng): chỉ đọc, không nhận sự kiện, không đăng ký cổng chặn, không gọi lệnh ghi. |
| Được dùng bởi | Không module nào (`used_by` rỗng). |
| Không làm | Không dự báo công suất, không so sánh cùng kỳ năm trước, không báo cáo theo kênh bán (SRS cũ đã chốt không làm đợt đầu). Không có báo cáo tổng hợp nhiều khách sạn (D21; báo cáo số 11 của SRS cũ bỏ). Bốn báo cáo thống kê của D78 nhóm theo nhóm nguồn khách và đối tác của đơn, không theo kênh bán; báo cáo theo kênh bán (OTA) để giai đoạn 2 cùng MOD-16. Không có Bảng buồng phòng (báo cáo số 6 của SRS cũ, thuộc MOD-05). Không in báo cáo bàn giao ca (thuộc MOD-10). Không ghi thu tiền công nợ đối tác (thuộc MOD-08): City Ledger chỉ đọc phiếu thu qua VW-20. Không lập, sửa hay thay thế hoá đơn và không xử lý bill chưa có hoá đơn (thuộc MOD-09): báo cáo đối chiếu chỉ liệt kê. Không giá vốn, không kho nhiều kho (EP-07). Không mang bộ báo cáo cũ (`BE.Report`, `PT.Report.Data`, `5.ReportView`) sang. Không phân quyền xem theo báo cáo ngoài mã hành động của từng nút (core làm, D12). Không đọc VW-11, VW-16, VW-17 ở giai đoạn 1 vì hợp đồng luồng ghi các khung nhìn này chưa có người đọc ở giai đoạn 1 và không báo cáo nào trong phạm vi cần (OQ-M15-012 đã đóng). Không hiển thị thông tin khách nhập tay theo bill (D37). |
| Thứ tự triển khai | Theo D87 (hoá đơn điện tử làm sau), M15-F11 làm hai đợt: đợt 1 chỉ có bảng Bill chưa có hoá đơn và phía sổ cái của bảng đối chiếu (phía hoá đơn và ba cột Chênh lệch hiện "-" kèm "Hoá đơn chưa phát hành được ở bản này"); đợt nâng cấp thêm phía hoá đơn khi MOD-09 có ký và phát hành (BR-M15-154). Mười tám chức năng còn lại làm ở đợt 1. |
| Bản gần nhất | Bản 0.21 (R13b, hợp đồng 0.4.47, báo cáo kiểm lại V5 và V6, mã K5-03, K5-04, K5-11, K5-14, K6-13 và đề nghị G5 mục 1, 2): cột Cảnh báo của F09 tính trên tồn của tập kho mà dòng đang hiện, ngưỡng là của sản phẩm, kèm chú thích (BR-M15-076, OQ-M15-057 đóng); ở chế độ theo từng kho chỉ liệt kê cặp (kho, sản phẩm) có dòng biến động (BR-M15-074, BR-M15-075); VW-20 lọc phiếu thu theo `DateSystem` cho dòng Thu công nợ đối tác của Night Audit (BR-M15-070, OQ-M15-058 đóng); AC-M15-109 xếp hoá đơn `KCT_KhongChiuThue` vào nhóm "0%"; AC-M15-249 dùng `Code` `KHO_CHINH` cho Kho chính, thêm cột Cảnh báo và kho chưa có biến động; AC-M15-118 thêm `UnitPrice` của phiếu P2; đơn tạm giữ đếm như Booked, chưa tách (OQ-M15-059); mã mới OQ-M15-059, không có BR hay AC mới. Bản 0.20 (R13, hợp đồng 0.4.46, D92, D93, báo cáo L1 và L2): Phòng đi và Khách đi tính theo `StatusDateSystem` cho phòng-đơn Checkout và theo ngày trả dự kiến cho Checkin, dòng Booked chưa gán khách hiện "dự kiến N" (F06, F07, F08); F09 thêm bộ lọc Kho (VW-13) và cột Kho; F11 gộp ba loại thuế 0% vào nhóm "0%"; F15 ghi NA-03 là Chặn nên NoShow đã đủ ở ngày đã đóng; F14 và F16 ghi số khách là số đã gán; F12 giá trị điều chỉnh kiểm kê theo `UnitPrice` của dòng phiếu; F17 tên sản phẩm dòng con là `ProductName` đã chép; F18 ghi `IsCash` luôn có giá trị; AC-M15-180 sửa theo quy tắc kế thừa dịch vụ của MOD-08; cảnh báo `ROOM_DAY` thêm ở F07, F08, F10; nhãn Phòng chưa bán ở F01, "Chưa có số chốt" ở F07 và F10, Top 5 loại `CANCEL_FEE`, dòng Thu công nợ đối tác ở F08, AC dùng Mở lại ngày đặt CF-30 lớn hơn 0. Bản 0.19 (R11, hợp đồng 0.4.45, báo cáo kiểm lại K3-01, K3-02, K1-05 và phần V3 chưa đọc): M15-F18 bỏ phép kiểm đối chiếu hai bảng khi ô Ca có giá trị và hộp Gồm giao dịch đã huỷ tắt, vì cặp huỷ chéo ca không cùng nằm trong ô Ca (BR-M15-136, BR-M15-138, AC-M15-245); bảng tiền mặt theo ca đọc VW-05 dạng gom theo `ShiftId` với khoảng 366 ngày, cùng bộ lọc của dạng danh sách và `ReadMark` theo hợp đồng 0.4.45 (BR-M15-138, AC-M15-231); "bốn bộ đếm" của VW-02 sửa thành năm kèm `BookedExclDueOutRooms` (BR-M15-019, BR-M15-083, mục 6); sửa chỗ rõ ràng ở F01, F06, F11, F13, F14, F15, F17, F19 và nhãn nút Xem. Bản 0.18 (R10b, hợp đồng 0.4.44): kỳ chứa ngày hệ thống đọc tách khoảng và đọc lặp (BR-M15-010). |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M15-F01 | Công suất phòng (Occupancy) | Lễ tân; Quản lý khách sạn | Chỉ đọc: `Room`; `RoomBlock`; `RoomType`; `ReservationRoom`; `NightAuditAvailability` | M15-F01-VIEW; M15-F01-VIEW_DETAIL; M15-F01-EXPORT; M15-F01-PRINT |
| M15-F02 | ADR (giá phòng bình quân thực thu) | Quản lý khách sạn; Kế toán | Chỉ đọc: `Transaction`; `ReservationRoom`; `HotelServiceBinding` | M15-F02-VIEW; M15-F02-EXPORT; M15-F02-PRINT |
| M15-F03 | RevPAR (doanh thu trên phòng khả dụng) | Quản lý khách sạn | Chỉ đọc: `Transaction`; `Room`; `RoomBlock`; `HotelServiceBinding`; `ReservationRoom`; `NightAuditAvailability` | M15-F03-VIEW; M15-F03-EXPORT; M15-F03-PRINT |
| M15-F04 | Doanh thu theo nhóm dịch vụ | Kế toán; Quản lý khách sạn | Chỉ đọc: `Transaction`; `Service`; `ServiceType` | M15-F04-VIEW; M15-F04-VIEW_DETAIL; M15-F04-EXPORT; M15-F04-PRINT |
| M15-F05 | Sổ công nợ đang mở (Guest Ledger, tiền cọc nhận trước và City Ledger) | Lễ tân; Kế toán | Chỉ đọc: `Transaction`; `Reservation`; `ReservationRoom`; `Partner`; `Customer`; `PartnerReceipt`; `PartnerReceiptAllocation` | M15-F05-VIEW; M15-F05-VIEW_DETAIL; M15-F05-EXPORT; M15-F05-PRINT |
| M15-F06 | Danh sách khách đến và đi (Arrival và Departure) | Lễ tân | Chỉ đọc: `ReservationRoom`; `Reservation`; `ReservationRoomCustomer`; `Customer`; `Room` | M15-F06-VIEW; M15-F06-EXPORT; M15-F06-PRINT |
| M15-F07 | Báo cáo nhanh cuối ngày của quản lý (Daily Flash) | Quản lý khách sạn; Chủ sở hữu | Chỉ đọc: `Transaction`; `ReservationRoom`; `Room`; `RoomBlock`; `NightAuditLog`; `NightAuditAvailability` | M15-F07-VIEW; M15-F07-EXPORT; M15-F07-PRINT |
| M15-F08 | Báo cáo Night Audit | Kế toán; Quản lý khách sạn | Chỉ đọc: `NightAuditLog`; `NightAuditAvailability`; `Transaction`; `ReservationRoom` | M15-F08-VIEW; M15-F08-EXPORT; M15-F08-PRINT |
| M15-F09 | Tồn kho | Quản lý kho | Chỉ đọc: `StockMovement`; `Product` | M15-F09-VIEW; M15-F09-VIEW_DETAIL; M15-F09-EXPORT; M15-F09-PRINT |
| M15-F10 | Dashboard của quản lý khách sạn | Quản lý khách sạn; Chủ sở hữu | Chỉ đọc: `Room`; `RoomBlock`; `RoomType`; `ReservationRoom`; `Transaction`; `HotelServiceBinding`; `NightAuditAvailability`; `StayDeclaration` | M15-F10-VIEW |
| M15-F11 | Đối chiếu doanh thu và hoá đơn | Kế toán; Quản lý khách sạn | Chỉ đọc: `Transaction`; `EInvoice`; `EInvoiceReservation`; `EInvoiceTaxSummary`; `Reservation`; `ReservationRoom` | M15-F11-VIEW; M15-F11-EXPORT |
| M15-F12 | Báo cáo kiểm soát nội bộ | Quản lý khách sạn; Chủ sở hữu | Chỉ đọc: `Transaction`; `StockMovement`; `StockCount`; `StockCountLine`; `Product` | M15-F12-VIEW; M15-F12-EXPORT |
| M15-F13 | Doanh thu và số đêm theo nhóm nguồn khách và đối tác | Quản lý khách sạn; Chủ sở hữu; Kế toán | Chỉ đọc: `Transaction`; `Reservation`; `ReservationRoom`; `Partner`; `PartnerGroup` | M15-F13-VIEW; M15-F13-EXPORT; M15-F13-PRINT |
| M15-F14 | Khách theo quốc tịch và hạng khách | Quản lý khách sạn; Chủ sở hữu | Chỉ đọc: `ReservationRoom`; `ReservationRoomCustomer`; `Customer`; `Nationality`; `GuestClass` | M15-F14-VIEW; M15-F14-EXPORT; M15-F14-PRINT |
| M15-F15 | Tỷ lệ huỷ và NoShow | Quản lý khách sạn; Chủ sở hữu | Chỉ đọc: `ReservationRoom`; `Reservation`; `RoomType`; `PartnerGroup`; `Transaction`; `HotelServiceBinding` | M15-F15-VIEW; M15-F15-EXPORT; M15-F15-PRINT |
| M15-F16 | Số đêm lưu trú trung bình và số khách | Quản lý khách sạn; Chủ sở hữu | Chỉ đọc: `ReservationRoom`; `RoomType` | M15-F16-VIEW; M15-F16-EXPORT; M15-F16-PRINT |
| M15-F17 | Danh sách dịch vụ sử dụng | Kế toán; Quản lý khách sạn; Lễ tân | Chỉ đọc: `Transaction`; `Service`; `ServiceType`; `Reservation`; `ReservationRoom`; `Room` | M15-F17-VIEW; M15-F17-EXPORT; M15-F17-PRINT |
| M15-F18 | Báo cáo thanh toán của khách | Kế toán; Thu ngân; Quản lý khách sạn | Chỉ đọc: `Transaction`; `Service`; `Reservation`; `ReservationRoom`; `Room` | M15-F18-VIEW; M15-F18-EXPORT; M15-F18-PRINT |
| M15-F19 | Báo cáo theo đơn | Kế toán; Quản lý khách sạn; Lễ tân | Chỉ đọc: `Transaction`; `Reservation`; `ReservationRoom`; `Room`; `Partner` | M15-F19-VIEW; M15-F19-VIEW_DETAIL; M15-F19-EXPORT; M15-F19-PRINT |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_cong-suat-phong-occupancy.md` | M15-F01 Công suất phòng (Occupancy): màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_adr-gia-phong-binh-quan-thuc-thu.md` | M15-F02 ADR (giá phòng bình quân thực thu): màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_revpar-doanh-thu-tren-phong-kha-dung.md` | M15-F03 RevPAR (doanh thu trên phòng khả dụng): màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_doanh-thu-theo-nhom-dich-vu.md` | M15-F04 Doanh thu theo nhóm dịch vụ: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_so-cong-no-dang-mo-guest-ledger-tien-coc.md` | M15-F05 Sổ công nợ đang mở (Guest Ledger, tiền cọc nhận trước và City Ledger): màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F06_danh-sach-khach-den-va-di-arrival-va.md` | M15-F06 Danh sách khách đến và đi (Arrival và Departure): màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F07_bao-cao-nhanh-cuoi-ngay-cua-quan-ly.md` | M15-F07 Báo cáo nhanh cuối ngày của quản lý (Daily Flash): màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F08_bao-cao-night-audit.md` | M15-F08 Báo cáo Night Audit: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F09_ton-kho.md` | M15-F09 Tồn kho: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F10_dashboard-cua-quan-ly-khach-san.md` | M15-F10 Dashboard của quản lý khách sạn: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F11_doi-chieu-doanh-thu-va-hoa-don.md` | M15-F11 Đối chiếu doanh thu và hoá đơn: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F12_bao-cao-kiem-soat-noi-bo.md` | M15-F12 Báo cáo kiểm soát nội bộ: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F13_doanh-thu-va-so-dem-theo-nhom-nguon-khach-va-doi-tac.md` | M15-F13 Doanh thu và số đêm theo nhóm nguồn khách và đối tác: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F14_khach-theo-quoc-tich-va-hang-khach.md` | M15-F14 Khách theo quốc tịch và hạng khách: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F15_ty-le-huy-va-noshow.md` | M15-F15 Tỷ lệ huỷ và NoShow: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F16_so-dem-luu-tru-trung-binh-va-so-khach.md` | M15-F16 Số đêm lưu trú trung bình và số khách: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F17_danh-sach-dich-vu-su-dung.md` | M15-F17 Danh sách dịch vụ sử dụng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F18_bao-cao-thanh-toan-cua-khach.md` | M15-F18 Báo cáo thanh toán của khách: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F19_bao-cao-theo-don.md` | M15-F19 Báo cáo theo đơn: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M15-F01 (13 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M15-F02 (9 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M15-F03 (5 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M15-F04 (11 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M15-F05 (19 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F06.md` | Điều kiện nghiệm thu của M15-F06 (13 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F07.md` | Điều kiện nghiệm thu của M15-F07 (13 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F08.md` | Điều kiện nghiệm thu của M15-F08 (21 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F09.md` | Điều kiện nghiệm thu của M15-F09 (11 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F10.md` | Điều kiện nghiệm thu của M15-F10 (9 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F11.md` | Điều kiện nghiệm thu của M15-F11 (9 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F12.md` | Điều kiện nghiệm thu của M15-F12 (10 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F13.md` | Điều kiện nghiệm thu của M15-F13 (10 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F14.md` | Điều kiện nghiệm thu của M15-F14 (8 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F15.md` | Điều kiện nghiệm thu của M15-F15 (13 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F16.md` | Điều kiện nghiệm thu của M15-F16 (7 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F17.md` | Điều kiện nghiệm thu của M15-F17 (12 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F18.md` | Điều kiện nghiệm thu của M15-F18 (15 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F19.md` | Điều kiện nghiệm thu của M15-F19 (13 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
