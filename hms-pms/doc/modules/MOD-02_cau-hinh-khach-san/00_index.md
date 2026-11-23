---
id: MOD-02
type: module-spec
title: Cấu hình khách sạn và danh mục bán
version: 0.26
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: mixed
depends_on: [MOD-01]
used_by: [MOD-03, MOD-04, MOD-05, MOD-06, MOD-07, MOD-08, MOD-09, MOD-10, MOD-11, MOD-12, MOD-13, MOD-14, MOD-15, MOD-16]
actors: [Quản trị viên, Quản lý khách sạn, Quản lý kho]
functions: [M02-F01, M02-F02, M02-F03, M02-F04, M02-F05, M02-F06, M02-F07, M02-F08, M02-F09, M02-F10, M02-F11, M02-F12, M02-F13, M02-F14, M02-F15, M02-F16]
sources:
  - _session/sources/docs/02_DanhMuc/00_TongQuan.md.md
  - _session/sources/docs/02_DanhMuc/01_Hotel.md.md
  - _session/sources/docs/02_DanhMuc/02_TaxAndServiceCharge.md.md
  - _session/sources/docs/01_DanhMucDungChung/05_AdvancedNote.md.md
  - _session/sources/docs/M16_OnboardingHotelMoi.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__1.md
  - _session/sources/docs/DB_CoSoDuLieu.md__2.md
  - _session/sources/docs/DB_CoSoDuLieu.md__3.md
  - _session/sources/docs/DB_CoSoDuLieu.md__4.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/UX_PhanTichManHinh.md__3.md
  - _session/sources/docs/M9_QuyTacValidate.md.md
  - _session/sources/docs/M15_QA_KeHoachKiemThu.md.md
  - _session/sources/docs/M12_PhapLyTuanThu.md.md
  - _session/sources/docs/M14_VanHanhThucChien.md.md
  - _session/sources/docs/M17_MappingDuLieuCuMoi.md.md
  - _session/sources/docs/M18_BaoCaoDashboard.md.md
  - _session/sources/docs/06_GiaoDichHoaDon/01_Transaction.md.md
  - _session/sources/docs/07_VanHanhHeThong/02_Kho.md.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
updated: 2026-11-20
---

# MOD-02 Cấu hình khách sạn và danh mục bán

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Cấu hình cấu trúc vật lý của khách sạn (khu vực, tầng, loại phòng, phòng, khoá phòng, phòng thông nhau, ghi chú gắn phòng) và những thứ khách sạn bán ra (loại dịch vụ, dịch vụ, sản phẩm, thuế và phí, gán dịch vụ cấu hình). Mọi module khác đọc dữ liệu này nên phải cấu hình xong trước khi vận hành. Dữ liệu được công bố cho module khác qua khung nhìn VW-07. Từ hợp đồng 0.4.0 module có thêm: tham số vận hành của khách sạn (số phòng-đơn tối đa mỗi đơn, kích thước lô con, thời hạn kiểm tra cổng, thời hạn lưu file nhập danh sách khách, giới hạn đặt quá số phòng, khoảng đệm dọn phòng, đặt lại buồng phòng khi đóng ngày, đền bù phải có khiếu nại, thời hạn Mở lại ngày, thời hạn cả lần chạy kiểm tra Đóng ngày, số ngày tối đa mỗi lần Rà soát dữ liệu), tạo phòng theo dải, nhập phòng từ file và thao tác hàng loạt trên phòng, gia hạn khoá phòng, lệnh Tạo khoá phòng cho module khác, kiểm tra sẵn sàng khách sạn (chỉ đọc), sao chép danh mục từ khách sạn khác, công tắc bật kết nối kênh bán (CF-33, hành động nhạy cảm) và sự kiện EV-31 khi số phòng cho thuê đổi. Từ hợp đồng 0.4.39 dịch vụ thanh toán không tiền mặt có cờ Bắt buộc mã tham chiếu thanh toán (`Service.RequirePaymentRef`, D88). Từ hợp đồng 0.4.40 (D89): một dịch vụ chỉ gán cho một mã cấu hình; sao chép danh mục có bước Xem trước và so thuộc tính của loại dịch vụ đích; dịch vụ thanh toán không có giá và đơn vị tính; cột thời hạn lưu đơn `Hotel.ReservationRetentionYears`; ngày hệ thống bắt đầu điền sẵn hôm nay và chặn quá hôm nay cộng một ngày; khoá phòng không bắt đầu trước ngày hệ thống; nhập phòng từ file CSV UTF-8; kiểm tra sẵn sàng chỉ bắt buộc mã gán `ROOM_DAY`. Từ hợp đồng 0.4.41 (đợt R7b): CF-31 là thời hạn chờ của giao dịch ghi cộng 5 giây (`ERR-BUSY`) và không nhỏ hơn CF-12 (BR-M02-158); hàm đếm tham chiếu phòng tính `Complaint.RoomId` (BR-M02-159); sao chép danh mục chấp nhận sao lại bản ghi đã xoá thật (BR-M02-160); trần CF-16, CF-30, quy ước trống của dịch vụ thanh toán, `BatchId` của EV-31 và nghĩa của `MinutesBlock` trỏ về hợp đồng. Từ hợp đồng 0.4.43 (D91): CF-31 có cận trên 300 giây; TX-11 của module nhận `ERR-BUSY` khi Đóng ngày giữ khoá `Room` quá CF-31 cộng 5 giây, dòng của lô ghi Lỗi `ERR-BUSY` và Thử lại được (BR-M02-161); khoá con của lô là (`BatchId`, số thứ tự dòng); thời hạn lưu đơn `ReservationRetentionYears` nhận qua `M02-F01-EDIT` ở API; hàm đếm tham chiếu sản phẩm tính cả `StockCountLine`; tầng và loại phòng điền sẵn `Order`; dải tạo phòng chặn `Order` vượt 9999. Từ hợp đồng 0.4.44 (R10b): form thêm khách sạn chặn ngày hệ thống bắt đầu trước 2000-01-01, cùng cận dưới của MOD-11 (BR-M02-094); nhật ký ghi giá trị trước và sau khi đổi CF-30 và hệ quả tăng CF-30 sau quá hạn (BR-M02-127); `ERR-BUSY` của một dòng lô không dừng lô nên OQ-M02-052 đóng; Thử lại của lô chạy trong cùng `BatchOperation` và phát EV-26 mới (BR-M02-103); bảng Trường của phòng liệt kê đủ năm giá trị buồng phòng; thêm OQ-M02-054 (ngưỡng cảnh báo giá bất thường, chờ người dùng). Từ hợp đồng 0.4.45 (R11): CF-31 từ 5 đến 295 giây (BR-M02-091, BR-M02-128, AC-M02-112, AC-M02-166); cận dưới 2000-01-01 của ngày hệ thống bắt đầu nay ở hợp đồng, bỏ chữ mặc định theo D91 (BR-M02-094, AC-M02-238, OQ-M02-055 đóng); `RequestId` của lệnh khoá phòng và gia hạn sinh một lần khi mở hộp thoại (BR-M02-107). Từ hợp đồng 0.4.46 (D92, D93, đợt R13): `Service.IsCash` bắt buộc chọn Có hoặc Không khi tạo và hỏi xác nhận khi Đặt cọc hoặc Hoàn tiền chọn Không (BR-M02-162); thuế suất `Service.TaxRate`, mức Tax và `Hotel.DefaultTaxRate` chỉ nhận 0, 5, 8, 10 (BR-M02-163); `Product.UseWarehouse` bắt buộc chọn, OQ-M02-015 đóng (BR-M02-164); mã giảm giá có `ValidFrom` và `ValidTo` (BR-M02-165); dịch vụ gắn sản phẩm có kho xuất `WarehouseId` (BR-M02-166); hai tham số vận hành mới CF-48 thời hạn hoàn tác Check-in và CF-49 điều khoản chung và chính sách huỷ, nên nhóm Tham số vận hành có mười ba tham số (BR-M02-167, BR-M02-168); CF-27 mặc định Bật và CF-30 mặc định 0 (BR-M02-092, BR-M02-126); `PlannedEndDate` bắt buộc với khoá OutOfOrder (BR-M02-039, BR-M02-108); chức năng mới M02-F16 Danh mục kho với bảng `Warehouse`, Kho chính tạo cùng khách sạn (BR-M02-169, BR-M02-170, BR-M02-171, BR-M02-172, BR-M02-173); kiểm sẵn sàng thêm dòng nhắc thông tin công ty và nêu hậu quả chặn Check-in của `ROOM_DAY` và `ROOM_HOUR` (BR-M02-115, BR-M02-116); sao chép danh mục xử lý các cột mới (BR-M02-174). Từ hợp đồng 0.4.47 (R13b): mã hành động của M02-F16 khai theo CR-13 (BR-M02-175); không bật lại dịch vụ khi kho xuất của nó đã ngừng (BR-M02-152, BR-M02-166); kho đã Ngừng sử dụng vẫn là nguồn của Chuyển kho nên OQ-M02-057 đóng (BR-M02-171); mã `KHO_CHINH` khớp mục 2.3 nên OQ-M02-056 đóng. |
| Phạm vi dữ liệu | `mixed`. Danh sách khách sạn (`Hotel`) là dữ liệu chung, không có `HotelId`. Mọi bảng còn lại mang `HotelId` và chỉ xử lý khách sạn đang mở trong hộp thoại cấu hình khách sạn (D13). |
| Tác nhân | Quản trị viên (khách sạn, khu vực, tầng, loại phòng, phòng, loại dịch vụ, dịch vụ, gán dịch vụ cấu hình, thuế và phí); Quản lý khách sạn (khoá phòng, phòng thông nhau, ghi chú nâng cao gắn phòng); Quản lý kho (sản phẩm). Tác nhân là đề xuất của người viết; quyền gán theo nút trong core, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | MOD-01 (đơn vị tính cho dịch vụ và sản phẩm; ghi chú nâng cao để gắn cho phòng; chỉ bản ghi đang Sử dụng, qua VW-10). |
| Được dùng bởi | MOD-03 (danh sách khách sạn `Hotel` qua VW-07: `HotelId` của bốn bảng nhóm nguồn khách, đối tác, khách hàng và đồng ý nhận thông báo trỏ tới `Hotel.Id`, D75; đọc CF-10 và CF-11 cho lô khách, DC-13), MOD-04 (loại phòng, giờ chuẩn, `MinutesBlock`), MOD-05 (khu vực, tầng, phòng, khoá phòng, phòng thông nhau, ghi chú gắn phòng; đọc CF-12, CF-27 và CF-31 qua VW-07), MOD-06 (phòng, loại phòng, khoá phòng, phòng thông nhau, giờ chuẩn, gán `CANCEL_FEE`, đăng ký kiểm tra vào GATE-08, gọi lệnh Tạo khoá phòng khi Đổi phòng kèm khoá phòng cũ, đọc CF-10, CF-11, CF-12, CF-15, CF-16, CF-17, CF-48 và CF-49 qua VW-07), MOD-07 (thông tin khách sạn; đọc CF-10, CF-12 và CF-31 qua VW-07), MOD-08 (loại dịch vụ, dịch vụ, thuế và phí, gán dịch vụ, liên kết sản phẩm; đọc CF-29 qua VW-07 để hiện hoặc ẩn nút Ghi đền bù ở Folio; đọc `Service.RequirePaymentRef` qua VW-07 để bắt buộc mã tham chiếu thanh toán, D88; đọc `Service.WarehouseId` và `Warehouse` để chép kho của dòng bán, `Service.ValidFrom` và `Service.ValidTo` để chặn mã giảm giá hết hiệu lực, D93), MOD-09 (thông tin pháp lý của khách sạn, mức thuế), MOD-10 (cờ `IsCash`), MOD-11 (nhận EV-18 đồng bộ; danh sách khách sạn; đọc CF-12, CF-30, CF-31 và CF-32 qua VW-07), MOD-12 (sản phẩm, cờ dùng kho, danh mục kho `Warehouse` và `Service.WarehouseId` qua VW-07, D93), MOD-13 (gán `COMPENSATION`), MOD-14 (nhận EV-18; đọc qua VW-07 thông tin khách sạn, phòng, loại phòng, sản phẩm, giờ chuẩn và CF-49 làm biến mẫu thông báo xác nhận), MOD-15 (đọc qua VW-07), MOD-16 (nhận EV-31; đọc CF-33, loại phòng, phòng và khoá phòng qua VW-07). |
| Không làm | Không quản lý tài khoản hay quyền (core). Không ghi `Room.HousekeepingStatus` và `Room.HousekeepingNote` sau khi tạo phòng (MOD-05). Không ghi giao dịch tiền, không tính thuế phí khi ghi tiền (MOD-08, dùng công thức DC-04). Không lập bảng giá (MOD-04). Không tạo dòng `TimeSystem` (MOD-11 tạo khi nhận EV-18). Không có bảng `ServiceGroup`, không có `Floor.Type`, không có bốn cột `*ServiceId` của `Hotel` (thay bằng `HotelServiceBinding`), không có cột múi giờ (UTC+7 cố định, D28). Không có xuất file hay in. Không có màn hình quản lý bộ mức thuế phí mặc định của hệ thống: bộ mặc định là dữ liệu khởi tạo (GAP-10, OQ-M02-003 đã đóng). Khách sạn không có chức năng xoá, chỉ Ngừng sử dụng (GAP-35). Chức năng kiểm tra sẵn sàng (M02-F14) không đọc dữ liệu của module khác: điều kiện của MOD-01, MOD-03 và MOD-04 chỉ là dòng nhắc (CR-06). Thao tác hàng loạt chỉ có ở phòng (M02-F05); khu vực, tầng, loại phòng, dịch vụ và sản phẩm không có thao tác hàng loạt. Sao chép danh mục từ khách sạn khác (M02-F15) không sao chép nhóm nguồn khách, đối tác và khách hàng của MOD-03 (D75). Không có xoá hàng loạt và bật lại hàng loạt phòng ở giai đoạn 1 [CẦN XÁC NHẬN: OQ-M02-046]: dải hoặc file tạo nhầm được ngăn bằng bước Xem trước, trần 1000 phòng mỗi lần và Chặn mọi dòng sai; phòng tạo nhầm gỡ bằng xoá từng phòng chưa tham chiếu (BR-M02-038); khoá hàng loạt mở bằng Mở khoá từng khoá. Không lưu, không nhập và không công bố CF-43, CF-44, CF-45, CF-46, CF-47: các cấu hình này do MOD-08, MOD-10 và MOD-07 giữ ở bảng cài đặt riêng của từng module. Không quản lý tồn kho, biến động, kiểm kê và chuyển kho: MOD-02 chỉ giữ danh mục kho (M02-F16), phần còn lại thuộc MOD-12 (D93). |

Bố cục màn hình: danh sách khách sạn (M02-F01) mở một hộp thoại toàn màn hình gồm 7 tab, mỗi tab là một chức năng của khách sạn đang mở.

| Tab | Tên tab | Chức năng chứa trong tab |
|---|---|---|
| 1 | Thông tin chung | M02-F01 (thông tin, giờ chuẩn, tham số vận hành, thuế và phí dịch vụ mặc định); M02-F12 (gán dịch vụ cấu hình); M02-F14 (nút Kiểm tra sẵn sàng); M02-F15 (nút Sao chép danh mục từ khách sạn khác) |
| 2 | Mã giao dịch - Dịch vụ | M02-F09 (loại dịch vụ) và M02-F10 (dịch vụ) theo bố cục hai khung; M02-F13 (thuế và phí) mở bằng hộp thoại từ khung dịch vụ |
| 3 | Khu vực | M02-F02 |
| 4 | Tầng | M02-F03 |
| 5 | Loại phòng | M02-F04 |
| 6 | Phòng | M02-F05; M02-F06, M02-F07, M02-F08 là thao tác trên từng phòng; tạo theo dải, nhập từ file và thao tác hàng loạt là thao tác trên các phòng đã chọn |
| 7 | Mặt hàng | M02-F11; M02-F16 (danh mục kho, hộp thoại nhỏ mở bằng nút Danh mục kho ở thanh công cụ của tab) |

Các tab 2 đến 7 bị khoá cho tới khi khách sạn đã có `Id` (đã lưu ở tab 1 lần đầu). Nút Lưu của khách sạn chỉ có ở tab 1 (khách sạn không có nút Xoá, GAP-35); mỗi tab còn lại lưu độc lập theo từng dòng.

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M02-F01 | Khách sạn | Quản trị viên | `Hotel` | M02-F01-VIEW; M02-F01-ADD; M02-F01-EDIT; M02-F01-SETTING_EDIT |
| M02-F02 | Khu vực | Quản trị viên | `Zone` | M02-F02-VIEW; M02-F02-ADD; M02-F02-EDIT; M02-F02-DELETE |
| M02-F03 | Tầng | Quản trị viên | `Floor` | M02-F03-VIEW; M02-F03-ADD; M02-F03-EDIT; M02-F03-DELETE |
| M02-F04 | Loại phòng | Quản trị viên | `RoomType` | M02-F04-VIEW; M02-F04-ADD; M02-F04-EDIT; M02-F04-DELETE |
| M02-F05 | Phòng | Quản trị viên | `Room`, `RoomBlock`, `RoomAdvancedNote` | M02-F05-VIEW; M02-F05-ADD; M02-F05-ADD_RANGE; M02-F05-IMPORT; M02-F05-EDIT; M02-F05-BULK_CHANGE_TYPE; M02-F05-BULK_NOTE; M02-F05-BULK_BLOCK; M02-F05-BULK_DISABLE; M02-F05-DELETE |
| M02-F06 | Khoá phòng | Quản lý khách sạn | `RoomBlock` | M02-F06-VIEW; M02-F06-ADD; M02-F06-EXTEND; M02-F06-CLOSE |
| M02-F07 | Phòng thông nhau | Quản lý khách sạn | `RoomConnection` | M02-F07-VIEW; M02-F07-ADD; M02-F07-DELETE |
| M02-F08 | Ghi chú nâng cao gắn phòng | Quản lý khách sạn | `RoomAdvancedNote` | M02-F08-VIEW; M02-F08-ADD; M02-F08-DELETE |
| M02-F09 | Loại dịch vụ | Quản trị viên | `ServiceType` | M02-F09-VIEW; M02-F09-ADD; M02-F09-EDIT; M02-F09-DELETE |
| M02-F10 | Dịch vụ | Quản trị viên | `Service` | M02-F10-VIEW; M02-F10-ADD; M02-F10-EDIT; M02-F10-EDIT_PRICING; M02-F10-DELETE |
| M02-F11 | Sản phẩm và liên kết với dịch vụ | Quản lý kho | `Product`, `ProductsService` | M02-F11-VIEW; M02-F11-ADD; M02-F11-EDIT; M02-F11-EDIT_PRICING; M02-F11-DELETE |
| M02-F12 | Gán dịch vụ cấu hình | Quản trị viên | `HotelServiceBinding` | M02-F12-VIEW; M02-F12-ADD; M02-F12-EDIT; M02-F12-DELETE |
| M02-F13 | Thuế và phí | Quản trị viên | `TaxAndServiceCharge` | M02-F13-VIEW; M02-F13-ADD; M02-F13-EDIT; M02-F13-DELETE |
| M02-F14 | Kiểm tra sẵn sàng khách sạn | Quản trị viên | `Hotel`, `Zone`, `RoomType`, `Room`, `ServiceType`, `Service`, `HotelServiceBinding` (chỉ đọc) | M02-F14-VIEW |
| M02-F15 | Sao chép danh mục từ khách sạn khác | Quản trị viên | `ServiceType`, `Service`, `TaxAndServiceCharge`, `RoomType`, `Product`, `ProductsService`, `HotelServiceBinding` | M02-F15-COPY |
| M02-F16 | Danh mục kho | Quản lý kho | `Warehouse` | M02-F16-VIEW; M02-F16-ADD; M02-F16-EDIT; M02-F16-DELETE |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_khach-san.md` | M02-F01 Khách sạn: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_khu-vuc.md` | M02-F02 Khu vực: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_tang.md` | M02-F03 Tầng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_loai-phong.md` | M02-F04 Loại phòng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_phong.md` | M02-F05 Phòng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F06_khoa-phong.md` | M02-F06 Khoá phòng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F07_phong-thong-nhau.md` | M02-F07 Phòng thông nhau: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F08_ghi-chu-nang-cao-gan-phong.md` | M02-F08 Ghi chú nâng cao gắn phòng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F09_loai-dich-vu.md` | M02-F09 Loại dịch vụ: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F10_dich-vu.md` | M02-F10 Dịch vụ: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F11_san-pham-va-lien-ket-voi-dich-vu.md` | M02-F11 Sản phẩm và liên kết với dịch vụ: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F12_gan-dich-vu-cau-hinh.md` | M02-F12 Gán dịch vụ cấu hình: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F13_thue-va-phi.md` | M02-F13 Thuế và phí: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F14_kiem-tra-san-sang-khach-san.md` | M02-F14 Kiểm tra sẵn sàng khách sạn: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F15_sao-chep-danh-muc-tu-khach-san-khac.md` | M02-F15 Sao chép danh mục từ khách sạn khác: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F16_danh-muc-kho.md` | M02-F16 Danh mục kho: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M02-F01 (41 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M02-F02 (6 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M02-F03 (6 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M02-F04 (4 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M02-F05 (36 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F06.md` | Điều kiện nghiệm thu của M02-F06 (28 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F07.md` | Điều kiện nghiệm thu của M02-F07 (5 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F08.md` | Điều kiện nghiệm thu của M02-F08 (5 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F09.md` | Điều kiện nghiệm thu của M02-F09 (7 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F10.md` | Điều kiện nghiệm thu của M02-F10 (36 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F11.md` | Điều kiện nghiệm thu của M02-F11 (12 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F12.md` | Điều kiện nghiệm thu của M02-F12 (16 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F13.md` | Điều kiện nghiệm thu của M02-F13 (6 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F14.md` | Điều kiện nghiệm thu của M02-F14 (6 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F15.md` | Điều kiện nghiệm thu của M02-F15 (17 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F16.md` | Điều kiện nghiệm thu của M02-F16 (5 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
