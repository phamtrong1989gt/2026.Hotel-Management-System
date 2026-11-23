---
id: PLAN-ARCH
type: plan
title: Kiến trúc và quy ước kỹ thuật dùng chung của PT.Hotel
version: 0.1
status: draft
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---

# Kiến trúc và quy ước kỹ thuật dùng chung của PT.Hotel

- Trạng thái: bản nháp, lập ngày 2026-11-20, rút từ hợp đồng luồng xuyên module bản 0.4.47 (`03_luong-xuyen-module.md`). File này là đầu vào kiến trúc cho BMAD; 16 file `modules/MOD-xx_ke-hoach.md` dẫn về file này khi dùng một mẫu chung.
- Cột Loại trong các bảng có hai giá trị: `SRS` là điều ghi trong SRS (kèm mã nguồn ở cột Nguồn); `Đề xuất` là lựa chọn cài đặt của kế hoạch, SRS không quy định và kỹ sư có thể đổi nếu giữ nguyên hành vi mà SRS đòi.
- Mã BR, AC, OQ chỉ có nghĩa trong module chứa nó; mã DC, VW, CMD, EV, TX, GATE, NA, XF, SM, CF, INV, CR, EP, GAP, ERR dùng chung và tra ở hợp đồng.
- File dài (khoảng 90 KB): đọc mục 1 đến 4 một lần, rồi đọc theo việc đang làm theo bảng dưới.

| Việc đang làm | Đọc mục |
|---|---|
| Dựng khung dự án, thứ tự cài, thành phần nền tảng | 2, 17, 19 |
| Thiết kế bảng, quyền ghi, khung nhìn, lệnh, `HotelId` | 3, 4, 13 |
| Viết lệnh ghi (RequestId, so sánh rồi ghi, giao dịch, khoá, lỗi) | 5, 8, 9 |
| Sự kiện, lô, tác vụ nền | 6, 7, 16 |
| Tính tiền, thuế, ngày hệ thống, trạng thái | 10, 11 |
| Cổng chặn, Đóng ngày, Rà soát | 12 |
| Tích hợp core, nhật ký, quyền theo mã hành động | 15, 18 |
| Kiểm thử và rủi ro | 14, 20 |

## 1. Giả định và phạm vi

Công nghệ giả định (người dùng đồng ý, chi tiết ở mục 2 của `00_README-ke-hoach.md`): backend .NET 10 theo kiến trúc modular monolith; Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho một công ty có nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký `AuditLog` do core cung cấp qua một adapter. SRS trung lập công nghệ (D27); nơi file này nêu tên công nghệ cụ thể, nơi đó là đề xuất.

Hợp đồng đòi bốn điều của hạ tầng: cơ sở dữ liệu quan hệ có giao dịch và khoá hàng; giao ít nhất một lần cho sự kiện không đồng bộ (mục 6, CR-12); ràng buộc duy nhất có điều kiện làm chốt cuối (mục 2.3, INV-28, INV-15, INV-30); đọc đồng hồ máy chủ theo UTC+7 (DC-01). Phần còn lại là lựa chọn cài đặt.

## 2. Ranh giới module và tầng

Nguồn: mục 3.1 và CR-06 của hợp đồng; khoá `depends_on` ở `00_index.md` của từng module.

### 2.1 Bốn tầng

| Tầng | Module | Được đọc hoặc gọi | Loại |
|---|---|---|---|
| 1 Nền | MOD-01, MOD-02, MOD-03, MOD-04, MOD-11 | Chỉ tầng 1, theo chiều MOD-01, MOD-02, MOD-03, rồi MOD-04 và MOD-11 (cùng đọc MOD-02) | SRS |
| 2 Lõi | MOD-06, MOD-08 | Tầng 1 và nhau; hai module là một nút khi kiểm vòng phụ thuộc | SRS |
| 3 Vệ tinh | MOD-05, MOD-07, MOD-09, MOD-10, MOD-12, MOD-13, MOD-14, MOD-16 | Tầng 1 và tầng 2; không gọi nhau | SRS |
| 4 Tổng hợp | MOD-15 | Mọi tầng, chỉ đọc qua `VW`; không là bên nhận sự kiện nào | SRS |

### 2.2 Phụ thuộc tĩnh theo từng module

| Module | `depends_on` | Chiều ngược lên (chỉ bằng EV hoặc GATE) |
|---|---|---|
| MOD-01 | - | Không phụ thuộc module nào |
| MOD-02 | MOD-01 | MOD-02 hỏi MOD-06 qua GATE-08 |
| MOD-03 | MOD-01, MOD-02 | MOD-03 hỏi MOD-06 và MOD-07 qua GATE-11 |
| MOD-04 | MOD-02, MOD-03 | Phát EV-22 |
| MOD-05 | MOD-01, MOD-02, MOD-03, MOD-06, MOD-11 | Nhận EV-04, EV-08, EV-10, EV-27; gọi MOD-06 bằng CMD-01 |
| MOD-06 | MOD-01, MOD-02, MOD-03, MOD-04, MOD-11 | Đi sang MOD-08 qua GATE-02, GATE-03, GATE-04 và CMD-02; đọc VW-06 và VW-22 |
| MOD-07 | MOD-01, MOD-02, MOD-03, MOD-06, MOD-11 | Nhận EV-03, EV-04, EV-08, EV-19, EV-20, EV-24, EV-25, EV-27 đến EV-30 |
| MOD-08 | MOD-02, MOD-03, MOD-04, MOD-06, MOD-11 | Đọc VW-03 và VW-04 của MOD-06; đăng ký kiểm vào GATE-02 đến GATE-04 |
| MOD-09 | MOD-01, MOD-02, MOD-03, MOD-06, MOD-08, MOD-11 | Nhận EV-11, EV-24, EV-30; đăng ký kiểm vào GATE-06, GATE-07, GATE-09, GATE-11, GATE-12 |
| MOD-10 | MOD-02, MOD-08 | Nhận EV-10, EV-11; đăng ký kiểm vào GATE-05, GATE-07, GATE-09 |
| MOD-11 | MOD-02 | Hỏi MOD-05, MOD-06, MOD-07, MOD-08, MOD-09, MOD-10, MOD-12 qua GATE-05 và GATE-06 |
| MOD-12 | MOD-01, MOD-02, MOD-08, MOD-11 | Nhận EV-05 và EV-06 đồng bộ |
| MOD-13 | MOD-01, MOD-02, MOD-06, MOD-08, MOD-11 | Gọi CMD-02; nhận EV-24 |
| MOD-14 | MOD-02, MOD-03, MOD-06, MOD-11 | Nhận EV-01, EV-03, EV-09, EV-10, EV-12 đến EV-14, EV-17, EV-18, EV-20, EV-23, EV-24, EV-26, EV-30, EV-32 |
| MOD-15 | MOD-01, MOD-02, MOD-03, MOD-06, MOD-07, MOD-08, MOD-09, MOD-11, MOD-12 | Chỉ đọc qua `VW` |
| MOD-16 (giai đoạn 2) | MOD-01, MOD-02, MOD-03, MOD-04, MOD-06, MOD-11 | Nhận EV-01, EV-04, EV-08, EV-09, EV-20, EV-21, EV-22, EV-27, EV-28, EV-31; gọi CMD-08; không module nào biết MOD-16 |

### 2.3 Quy tắc cài đặt

| Quy tắc | Nội dung | Nguồn | Loại |
|---|---|---|---|
| Không vòng phụ thuộc | Phụ thuộc tĩnh chỉ trỏ xuống tầng thấp hơn; ba cơ chế tương tác giữa module là đọc qua `VW`, ghi qua `CMD`, và `EV` hoặc `GATE` cho chiều đi lên | CR-06 | SRS |
| Ngoại lệ có tên | MOD-06 và MOD-08 là một nút: MOD-08 đọc VW-03, VW-04; MOD-06 chỉ đi sang MOD-08 qua cổng MOD-08 đăng ký và CMD-02, và đọc VW-06, VW-22 | Mục 3.1 | SRS |
| Tách giao diện công bố | Mỗi module có một assembly `Contracts` chứa interface `VW` và `CMD`, bản ghi `EV`, interface `GATE` và DTO của cột công bố; module khác chỉ tham chiếu `Contracts` của module ở tầng thấp hơn | Mục 2.1, 3.2 | Đề xuất |
| Kiểm kiến trúc tự động | Một bộ kiểm thử kiến trúc đọc bảng 2.2 và làm hỏng bản dựng khi một module tham chiếu assembly ngoài `depends_on` hoặc tham chiếu phần nội bộ của module khác | CR-06 | Đề xuất |
| Một module chạy độc lập khi tắt | MOD-16 không làm gì khi CF-33 tắt: không ghi hàng đợi, không chạy job, không gọi bộ chuyển đổi, không có màn hình (INV-31) | INV-31 | SRS |

## 3. Quyền ghi dữ liệu, khung nhìn đọc và lệnh ghi

Nguồn: mục 2.1, 3.2, 3.3 của hợp đồng. Mỗi dữ liệu có đúng một module được ghi (chủ). Module khác chỉ đọc qua `VW` của chủ hoặc ghi bằng `CMD` của chủ. Cột công bố qua `VW` phải tương thích khi nâng cấp (CR-01, CR-03); cột ngoài danh sách công bố là nội bộ, đổi tự do. Một lệnh ghi của module (ví dụ Check-in, Check-out) không phải lúc nào cũng có mã `CMD`: `CMD` chỉ là lệnh công bố cho module khác gọi; lệnh nội bộ vẫn mang `RequestId`, `HotelId` và người thực hiện (mục 3.3).

### 3.1 Chủ dữ liệu

| Dữ liệu | Module ghi | Khung nhìn |
|---|---|---|
| Bảy danh mục dùng chung (`Nationality`, `GuestClass`, `Unit`, `BookingStatus`, `AdvancedNote`, `ComplaintCategory`, `Payment`) | MOD-01 | VW-10 |
| `Hotel`, `Zone`, `Floor`, `RoomType`, `Room` (trừ cột buồng phòng), `RoomBlock`, `RoomConnection`, `ServiceType`, `Service`, `Product`, `TaxAndServiceCharge`, `HotelServiceBinding`, `Warehouse` | MOD-02 | VW-07 |
| `Room.HousekeepingStatus`, `Room.HousekeepingUpdatedAt`, `Room.HousekeepingNote` | MOD-05 | VW-07 |
| `PartnerGroup`, `Partner`, `Customer`, `CustomerChannelConsent` | MOD-03 | VW-09, VW-18 |
| `TicketPrice*` (giá ngày, giờ, phụ phí đến sớm và về muộn), `TicketPriceHourSetting` | MOD-04 | VW-08 |
| `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `ReservationRoomPrice`, `RoomMoveHistory` | MOD-06 | VW-02, VW-03, VW-04, VW-19, VW-21 |
| `Transaction`, `TransactionItem`, `FolioPageInfo`, `FolioSetting` | MOD-08 | VW-05, VW-06, VW-22 |
| `PartnerReceipt`, `PartnerReceiptAllocation` | MOD-08 | VW-20 |
| `StockMovement`, `StockCount`, `StockCountLine`, `StockTransfer`, `StockSetting` | MOD-12 | VW-13 |
| `TimeSystem`, `NightAuditLog`, `NightAuditAvailability` | MOD-11 | VW-01, VW-14 |
| `EInvoice`, `EInvoiceItem`, `EInvoiceItemSource`, `EInvoiceReservation`, `EInvoiceProviderLog`, ánh xạ mức thuế, `EInvoiceSetting` | MOD-09 | VW-12 |
| `Shift`, `ShiftDefinition`, `ShiftOpeningEdit`, `ShiftSetting` | MOD-10 | VW-11 |
| `Complaint` | MOD-13 | VW-16 |
| Hồ sơ khai báo lưu trú, `StayDeclarationSetting` | MOD-07 | VW-15 |
| `Notification*`, `NotificationRule`, `NotificationHotelSetting` | MOD-14 | VW-17 |
| 14 bảng `Channel*` (giai đoạn 2) | MOD-16 | Không công bố |
| `CommandRequest`, `EventOutbox`, `EventInbox`, `BatchOperation`, `BatchOperationItem`, `ContractVersion` | Nền tảng ứng dụng | Không công bố |
| Nhật ký thao tác và `AuditLog` | Core | Không công bố |

Ngoại lệ ghi có tên: MOD-06 gọi CMD-05 để MOD-02 tạo `RoomBlock` khi Đổi phòng kèm khoá phòng cũ; MOD-06 và MOD-13 ghi tiền bằng CMD-02, việc ghi do MOD-08 thực hiện; MOD-05 tạo đơn kéo thả bằng CMD-01; MOD-16 tạo, sửa, huỷ đơn kênh bằng CMD-08; `Customer` tạo mới và bật đồng ý nhận thông báo do MOD-03 thực hiện khi MOD-06 gọi CMD-04 và CMD-09.

### 3.2 Khung nhìn đọc

| Mã | Khung nhìn | Chủ | Ghi chú cài đặt |
|---|---|---|---|
| VW-01 | Ngày hệ thống | MOD-11 | Mọi module đọc; một giá trị mỗi khách sạn |
| VW-02 | Khả dụng phòng | MOD-06 | Dạng theo danh sách tối đa 50 phòng là khung nhìn có giới hạn cứng (DC-14) |
| VW-03 | Phòng-đơn | MOD-06 | Có dạng đếm nhóm và dạng theo danh sách tối đa 50 phòng; nguồn của hàm đơn hoàn tất (DC-16) |
| VW-04 | Đơn đặt phòng | MOD-06 | Gồm `Orderer*`, `IsHold`, `AutoMoveToMain`, `OnlineCode` |
| VW-05 | Sổ giao dịch | MOD-08 | Mọi cột `Transaction` và `TransactionItem` công bố; có dạng tổng gom |
| VW-06 | Số dư và tiền phòng | MOD-08 | `Balance` theo Folio, bill, đơn; giờ ra đã dùng |
| VW-07 | Cấu hình và danh mục khách sạn | MOD-02 | Nơi các module đọc CF theo khách sạn (cột của `Hotel`) |
| VW-08 | Tra giá `GetPrice` | MOD-04 | Dạng khoảng ngày tối đa 720 ngày là khung nhìn có giới hạn cứng |
| VW-09 | Khách và đối tác | MOD-03 | Lọc theo `HotelId` của khách |
| VW-10 | Danh mục dùng chung | MOD-01 | Danh sách chọn chỉ trả bản ghi Sử dụng; tra theo `Id` trả cả bản ghi Ngừng sử dụng |
| VW-11 | Ca làm việc | MOD-10 | Ca Chờ duyệt đóng tính là ca đang mở |
| VW-12 | Hoá đơn điện tử | MOD-09 | Bill nằm trong hoá đơn còn hiệu lực (INV-13) |
| VW-13 | Tồn kho | MOD-12 | Có dạng tổng gom |
| VW-14 | Nhật ký đóng ngày | MOD-11 | Gồm `NightAuditAvailability` |
| VW-15 | Khai báo lưu trú | MOD-07 | Trạng thái SM-07 theo khách và ngày |
| VW-16 | Khiếu nại | MOD-13 | Khiếu nại và giao dịch đền bù liên kết |
| VW-17 | Nhật ký thông báo | MOD-14 | Chưa có người đọc ở giai đoạn 1 |
| VW-18 | Giấy tờ khách | MOD-03 | Số giấy tờ nguyên văn cùng loại giấy tờ, chỉ đọc (D90) |
| VW-19 | Gợi ý xếp phòng | MOD-06 | Chỉ đọc, thuật toán xác định |
| VW-20 | Thu công nợ đối tác | MOD-08 | Công nợ còn lại và tuổi nợ theo đối tác |
| VW-21 | Khách theo phòng-đơn | MOD-06 | Lọc thêm theo `CustomerId` |
| VW-22 | Bill của đơn | MOD-08 | Mỗi dòng một bill kèm thông tin khách nhập tay |

### 3.3 Lệnh công bố cho module khác

| Mã | Lệnh | Chủ | Người gọi hoặc ghi chú |
|---|---|---|---|
| CMD-01 | Tạo đơn | MOD-06 | MOD-05 gọi khi kéo thả (XF-03) |
| CMD-02 | Ghi giao dịch tiền | MOD-08 | MOD-06 ghi phí huỷ (XF-11); MOD-13 ghi đền bù (XF-16); có chế độ `Normal` và `Adjustment` |
| CMD-03 | Điều chỉnh sổ cái | MOD-08 | Huỷ, chuyển trang, chuyển Folio, điều chỉnh (XF-08, XF-22) |
| CMD-04 | Tạo hoặc tìm khách | MOD-03 | MOD-06 gọi (XF-23); kết quả có `Existing` |
| CMD-05 | Tạo khoá phòng | MOD-02 | MOD-06 gọi khi Đổi phòng (XF-09) |
| CMD-06 | Thu công nợ đối tác | MOD-08 | XF-30 |
| CMD-07 | Gộp khách | MOD-03 | XF-29 |
| CMD-08 | Áp đơn từ kênh bán | MOD-06 | MOD-16 gọi, `Operation` Create, Modify, Cancel (XF-35) |
| CMD-09 | Ghi đồng ý nhận thông báo | MOD-03 | MOD-06 gọi (XF-23 bước 1, XF-04 bước 5B) |

### 3.4 Cách cài `VW`, `CMD`, `EV`, `GATE` (đề xuất)

| Thành phần | Cách cài | Loại |
|---|---|---|
| `VW` | Interface truy vấn đặt trong `Contracts` của module chủ, trả DTO chỉ gồm cột công bố; cài bằng truy vấn đọc trên bảng của chính module chủ; module khác không join bảng của module chủ | Đề xuất |
| `CMD` | Interface lệnh trong `Contracts`, tham số gồm `RequestId`, `HotelId`, người thực hiện (DC-07) và các tham số `Expected*` của lệnh; module chủ chạy lệnh trong giao dịch TX tương ứng | Đề xuất |
| `EV` | Bản ghi sự kiện bất biến trong `Contracts` của module phát; payload chỉ thêm trường (CR-12) | Đề xuất |
| `GATE` | Interface `IGateCheck` do module chủ cổng công bố; module đăng ký bằng dependency injection; bộ chạy cổng của module chủ gọi từng kiểm với thời hạn CF-12 giây (mục 12) | Đề xuất |
| Đọc cấu trúc của nền tảng | Hàm đếm tham chiếu (DC-12) và đếm sự kiện chưa giao (DC-18) là đọc cấu trúc của nền tảng, không là phụ thuộc giữa module | SRS |

## 4. Phạm vi khách sạn và ranh giới công ty

Nguồn: DC-02, INV-05, INV-16, INV-37, D13, D74, D75, D79 và mục 5.2 của `00_danh-sach-module.md`.

| Quy tắc | Nội dung | Nguồn | Loại |
|---|---|---|---|
| Ranh giới công ty | Một bản phần mềm và một cơ sở dữ liệu phục vụ các khách sạn của một công ty, phân biệt bằng `HotelId`; khách sạn thuộc chủ khác chạy bản phần mềm và cơ sở dữ liệu khác; không có cột công ty | D74 | SRS |
| `HotelId` bất biến | Mọi bản ghi riêng theo khách sạn mang `HotelId`, không đổi sau khi tạo; bảng con chép `HotelId` từ đơn hoặc phòng lúc ghi (`Transaction`, `TransactionItem`, `ReservationRoomPrice`, `RoomMoveHistory`, `RoomBlock`, `ReservationRoomCustomer`) | DC-02, INV-05, mục 2.3 | SRS |
| Lệnh và truy vấn mang `HotelId` | Máy chủ đối chiếu `HotelId` của bản ghi với `HotelId` của lệnh, sai thì từ chối; mọi truy vấn đọc (khung nhìn, báo cáo, danh sách, tra theo khoá chính hoặc mã tham chiếu) mang điều kiện `HotelId` đặt ở lớp truy cập dữ liệu dùng chung, không để từng màn tự thêm; tra theo `Id` cũng kèm `HotelId`, bản ghi của khách sạn khác coi như không tìm thấy | INV-05, D79 | SRS |
| Cách cài bộ lọc | Một lớp cơ sở cho thực thể có `HotelId` và bộ lọc truy vấn toàn cục gắn `HotelId` của ngữ cảnh; ngữ cảnh lấy từ tham số đường dẫn của API, không từ thân yêu cầu | INV-05 | Đề xuất |
| Tham chiếu cùng khách sạn | Giao dịch với dịch vụ, giao dịch với đơn, hoá đơn với đơn, kho với sản phẩm, khiếu nại với đơn, hồ sơ khách và đối tác với đơn đều phải cùng `HotelId`; máy chủ từ chối khi sai | INV-16, INV-37 | SRS |
| Bảng không có `HotelId` | Bảy danh mục của MOD-01 (dùng chung, không lọc); bảng `Hotel`; mẫu và quy tắc của MOD-14 có `HotelId` cho phép trống (trống là mẫu chung) | Mục 5.2 của `00_danh-sach-module.md`, D74 | SRS |
| Hồ sơ khách tách theo khách sạn | `PartnerGroup`, `Partner`, `Customer`, `CustomerChannelConsent` có `HotelId` bất biến; ẩn danh hoá, gộp khách và đồng ý nhận thông báo chỉ trong một khách sạn | D75 | SRS |
| Chọn khách sạn | Chức năng riêng theo khách sạn chọn khách sạn khi mở, chọn rồi không đổi trong chức năng; báo cáo (MOD-15) và màn danh sách của MOD-03 đổi được khách sạn trong bộ lọc, chỉ đọc, mỗi lần một khách sạn; không có báo cáo tổng hợp nhiều khách sạn | D13, D21, D76 | SRS |
| Ngoại lệ có tên | Sao chép danh mục sang khách sạn đích (M02-F15) và sao chép hồ sơ khách (M03-F08) đọc khách sạn nguồn và chỉ ghi vào khách sạn đích đang chọn; truy vấn theo mã khách của GATE-11 và bộ xử lý EV-24, EV-29, EV-30 kèm `HotelId` của khách; danh sách đầy đủ ở INV-05 | INV-05 | SRS |
| Khách sạn được chọn | Thuộc tập người dùng được gán khi core cấu hình phân quyền, kể cả báo cáo; giai đoạn 1 luồng phẳng nên chưa lọc theo gán | INV-05, D12 | SRS |

## 5. Idempotency của lệnh

Nguồn: DC-08, INV-19, DC-19, mục 7 của hợp đồng.

| Quy tắc | Nội dung | Loại |
|---|---|---|
| Khoá chống lặp | Mọi lệnh ghi (kể cả Đóng ngày và Mở lại ngày) mang `RequestId`; bảng `CommandRequest` duy nhất theo (`HotelId`, `RequestId`) lưu kết quả; gửi lại cùng `RequestId` trả kết quả cũ, không ghi lần hai | SRS |
| Nơi sinh | Giao diện sinh `RequestId` một lần cho mỗi ý định thao tác (khi mở hộp thoại hoặc form), giữ nguyên khi bấm lại, gửi lại hoặc tải lại màn hình để làm tiếp cùng ý định; chỉ sinh mới sau kết quả Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác | SRS |
| Thứ tự kiểm | Tra `RequestId` đã lưu TRƯỚC khi so `ExpectedDate`, `ExpectedStatus`, `ExpectedLogId` hay lấy khoá độc quyền, để gửi lại sau khi lần đầu đã commit trả đúng kết quả cũ | SRS |
| Kết quả được lưu | Chỉ lưu Thành công và `ERR-STATE`; `ERR-BUSY`, `ERR-DAY` và mọi từ chối khác không lưu | SRS |
| Cột phụ | Module chủ lệnh khai thêm cột phụ tuỳ chọn ở `CommandRequest` (mã nguyên nhân của `ERR-STATE`, tham chiếu của lệnh, cờ đã dùng); cột nội bộ, không công bố qua `VW` | SRS |
| Lệnh lô | `RequestId` của cả lô; mỗi dòng có khoá con (`BatchId`, số thứ tự dòng của lô), không dùng mã phòng-đơn, mã phòng hay mã khách làm khoá con; lô tự chia: lô thứ k mang `RequestId` sinh xác định từ (`RequestId` của lần xác nhận, k) | SRS |
| Lệnh do hệ thống sinh | `RequestId` của CMD-08 sinh xác định từ (`HotelId`, `ChannelOrderCode`, `OrderVersion`, số lần thử) | SRS |
| So sánh rồi ghi | Chuyển trạng thái viết dạng so sánh-rồi-ghi: lệnh mang trạng thái mong đợi (`ExpectedStatus`, `ExpectedDate`, `ExpectedRoomId`, `ExpectedUpdatedDate`, `ExpectedLogId`, `ExpectedStock`, `ExpectedBillBalances`), lệch thì từ chối với `ERR-STATE`, `ERR-DAY` hoặc `ERR-ROOM`; thiếu `ExpectedDate` ở lệnh bắt buộc thì `ERR-INPUT` | SRS |
| Cách cài | Một bộ trang trí lệnh (hoặc middleware) bọc mọi lệnh: tra `CommandRequest`, chạy lệnh, ghi kết quả trong cùng giao dịch của lệnh; giao diện Angular có một dịch vụ giữ `RequestId` theo hộp thoại | Đề xuất |

## 6. Sự kiện: EventOutbox và EventInbox

Nguồn: mục 6, DC-10, DC-18, CR-05, CR-12, EP-04 của hợp đồng.

### 6.1 Quy tắc

| Quy tắc | Nội dung | Loại |
|---|---|---|
| Ghi trong giao dịch của bên phát | Việc ghi `EventOutbox` luôn nằm trong CÙNG giao dịch của bên phát, kể cả với bên nhận không đồng bộ; chỉ phần xử lý của bên nhận chạy sau commit. Không viết "sau commit, ghi `EventOutbox`" vì dễ mất sự kiện khi sập giữa hai bước | SRS |
| Giao ít nhất một lần | Bộ giao sự kiện đọc `EventOutbox` và gọi bên nhận không đồng bộ; bên nhận chạy lặp lại được và khoá theo `EventId` (`EventInbox`) | SRS |
| Bên nhận đồng bộ | Cột Đồng bộ ghi `có` thì bên nhận hoàn tất trong cùng giao dịch cơ sở dữ liệu với bên phát; bên nhận lỗi thì bên phát cũng không thành công. Ba nơi có bên nhận đồng bộ: EV-05 và EV-06 sang MOD-12; EV-04, EV-08 và EV-27 sang MOD-05; EV-18 sang MOD-11 | SRS |
| Bên nhận mới | Bên nhận thêm sau mặc định không đồng bộ (CR-05); thêm bên nhận đồng bộ đổi điều kiện thành công của bên phát nên là thay đổi phá vỡ | SRS |
| Sự kiện chưa có bên nhận | Ô bên nhận ghi `-`: sự kiện được ghi vào `EventOutbox` đã đánh dấu đã giao ngay khi ghi, không tính vào DC-18 và NA-33 | SRS |
| Payload | Chỉ thêm trường, không đổi nghĩa hay bỏ trường; bên nhận bỏ qua trường lạ (CR-12) | SRS |
| Đếm sự kiện chưa giao | Nền tảng cung cấp hàm theo `HotelId` và ngưỡng tuổi tính bằng phút: tổng số, thời điểm phát của sự kiện cũ nhất, số lượng theo `EV-nn`; chỉ đọc; dùng cho NA-33 (cảnh báo khi còn sự kiện chưa giao quá 15 phút) | SRS |
| Cách cài | Bộ giao sự kiện chạy nền, lấy lô nhỏ theo thứ tự thời điểm phát, đánh dấu đã giao sau khi `EventInbox` ghi nhận; sự kiện lỗi thử lại theo giãn cách tăng dần và vào danh sách cần xem sau số lần thử tối đa (số lần là tham số của nền tảng) | Đề xuất |

### 6.2 Phong bì sự kiện (DC-10)

| Trường | Nội dung | Khi thiếu |
|---|---|---|
| `EventId` | Duy nhất | Không áp dụng |
| `EventCode` | `EV-nn` | Không áp dụng |
| Phiên bản payload | Số phiên bản | Không áp dụng |
| `HotelId` | Luôn có; sự kiện về khách (EV-24, EV-29, EV-30) mang `HotelId` của hồ sơ khách | Bên nhận lấy `HotelId` từ phong bì |
| Thời điểm phát, người thực hiện | Giờ UTC+7; mã người dùng của core | Thiếu thời điểm: không xử lý; thiếu người thực hiện: xử lý với giá trị trống |
| Mã đối tượng | Mã đơn, phòng-đơn, khách | Thiếu: không xử lý, ghi một dòng lỗi vào nhật ký vận hành của nền tảng kèm `EventId`, báo đã xử lý xong để không giao lại |
| `BatchId` | Tuỳ chọn; sự kiện phát từ một dòng của lô mang `BatchId` | Trống nếu thao tác đơn lẻ |
| Payload | Dữ liệu riêng của sự kiện | Theo cột Dữ liệu mang theo ở mục 6 của hợp đồng |

### 6.3 Danh mục sự kiện

| Mã | Sự kiện | Phát | Nhận | Đồng bộ |
|---|---|---|---|---|
| EV-01 | Đơn được tạo | MOD-06 | MOD-14 | Không |
| EV-02 | Phòng được gán cho phòng-đơn | MOD-06 | - | Không |
| EV-03 | Phòng Check-in | MOD-06 | MOD-07, MOD-14 | Không |
| EV-04 | Phòng được đổi | MOD-06 | MOD-05, MOD-07 | MOD-05 có; MOD-07 không |
| EV-05 | Giao dịch được ghi (không phát cho giao dịch đảo dấu của XF-08 bước 1) | MOD-08 | MOD-12 | Có |
| EV-06 | Giao dịch được huỷ | MOD-08 | MOD-12 | Có |
| EV-07 | Giao dịch chuyển trang hoặc Folio | MOD-08 | - | Không |
| EV-08 | Phòng Check-out | MOD-06 | MOD-05, MOD-07 | MOD-05 có; MOD-07 không |
| EV-09 | Phòng-đơn bị huỷ hoặc NoShow | MOD-06 | MOD-14 | Không |
| EV-10 | Ngày được đóng | MOD-11 | MOD-05, MOD-10, MOD-14 | Không |
| EV-11 | Ngày được mở lại | MOD-11 | MOD-10, MOD-09 | Không |
| EV-12 | Hoá đơn được phát hành | MOD-09 | MOD-14 | Không |
| EV-13 | Tồn kho nhỏ hơn 0 sau một dòng ghi | MOD-12 | MOD-14 | Không |
| EV-14 | Ca được đóng | MOD-10 | MOD-14 | Không |
| EV-15 | Khiếu nại được ghi nhận | MOD-13 | - | Không |
| EV-16 | Trạng thái buồng phòng đổi | MOD-05 | - | Không |
| EV-17 | Tới mốc hẹn giờ | MOD-14 | MOD-14 | Không |
| EV-18 | Khách sạn được tạo | MOD-02 | MOD-11, MOD-14 | MOD-11 có; MOD-14 không |
| EV-19 | Khách được gán hoặc gỡ khỏi phòng-đơn, hoặc đổi cờ Không có giấy tờ | MOD-06 | MOD-07 | Không |
| EV-20 | Đơn được sửa | MOD-06 | MOD-07, MOD-14 | Không |
| EV-21 | Khoá phòng được đặt hoặc đóng | MOD-02 | - | Không |
| EV-22 | Bảng giá đổi | MOD-04 | - | Không |
| EV-23 | Đóng ngày lỗi | MOD-11 | MOD-14 | Không |
| EV-24 | Khách được ẩn danh hoá | MOD-03 | MOD-06, MOD-07, MOD-09, MOD-13, MOD-14 | Không |
| EV-25 | Check-in được hoàn tác | MOD-06 | MOD-07 | Không |
| EV-26 | Lô thao tác kết thúc | MOD-06 và module chủ lô khác | MOD-14 | Không |
| EV-27 | Check-out được hoàn tác | MOD-06 | MOD-05, MOD-07 | MOD-05 có; MOD-07 không |
| EV-28 | Huỷ hoặc NoShow được hoàn tác | MOD-06 | MOD-07 | Không |
| EV-29 | Giấy tờ khách được sửa | MOD-03 | MOD-07 | Không |
| EV-30 | Khách được gộp | MOD-03 | MOD-06, MOD-07, MOD-09, MOD-14 | Không |
| EV-31 | Phòng hoặc loại phòng đổi làm đổi số phòng cho thuê | MOD-02 | MOD-16 | Không |
| EV-32 | Đơn kênh vào danh sách Cần xử lý | MOD-16 | MOD-14 | Không |
| EV-33 | Đồng bộ lên kênh lỗi kéo dài | MOD-16 | - | Không |

Bên nhận đăng ký thêm theo EP-04 (giai đoạn 2): MOD-16 nhận EV-01, EV-04, EV-08, EV-09, EV-20, EV-21, EV-22 (chỉ khi `PriceSet` là Day), EV-27, EV-28 khi CF-33 bật, không đồng bộ, khoá chống lặp theo `EventId`; module phát không biết bên nhận này (CR-05).

## 7. Thao tác lô

Nguồn: DC-13, DC-14, XF-26, SM-09, EP-16, CF-10, CF-11.

| Quy tắc | Nội dung | Nguồn | Loại |
|---|---|---|---|
| Khái niệm | Lô là một lần thao tác trên tập dòng: phòng-đơn của một đơn; phòng-đơn của nhiều đơn (tính tiền phòng, ghi dịch vụ theo số phòng); phòng (thao tác hàng loạt trên phòng, cập nhật buồng phòng); khách (ẩn danh hoá theo lô, nhập danh sách khách) | DC-13 | SRS |
| Chủ khung lô | Nền tảng ứng dụng; module chủ thao tác đăng ký loại thao tác (tên loại, giao dịch của một dòng, điều kiện xem trước) mà không sửa khung | DC-13, EP-16 | SRS |
| Kích cỡ | Tối đa CF-10 dòng mỗi lô (mặc định 100); chạy theo lô con CF-11 (mặc định 50); lô thuộc một đơn vượt CF-10 bị chặn `ERR-LIMIT`; mọi lô khác tự chia thành nhiều lô tối đa CF-10 dòng | DC-13, DC-14 | SRS |
| Thứ tự và giao dịch | Thứ tự theo mã dòng tăng dần; mỗi dòng một giao dịch riêng (TX-16) nên một dòng lỗi không hoàn lại dòng khác; TX-16 gọi đúng giao dịch của thao tác trên dòng (TX-01 đến TX-06, TX-09 đến TX-12) | TX-16 | SRS |
| Kết quả mỗi dòng | Đã xử lý; Bỏ qua kèm lý do; Lỗi kèm mã; Chưa xử lý kèm mã (ví dụ `ERR-DAY`); lưu ở `BatchOperationItem` | SM-09 | SRS |
| `ERR-BUSY` và `ERR-DAY` | `ERR-BUSY` của một dòng chỉ ghi dòng đó Lỗi, thử lại được, không dừng lô; chỉ `ERR-DAY` dừng lô: mỗi dòng đọc lại ngày hệ thống, lệch `ExpectedDate` thì dừng và dòng chưa chạy ghi "Chưa xử lý (ERR-DAY)"; lô khách không có `ExpectedDate` | DC-13 | SRS |
| Thử lại và gửi lại | Thử lại (nút của người dùng, lệnh mới mang `RequestId` mới) chỉ chạy các dòng Lỗi, cập nhật chính `BatchOperation` đó và phát EV-26 mới mỗi lần sang trạng thái cuối; gửi lại cùng `RequestId` sau khi bị ngắt chỉ xử lý dòng chưa có kết quả | DC-13, DC-08 | SRS |
| Trạng thái | Chờ xác nhận, Đang chạy, Hoàn tất, Hoàn tất có lỗi, Dừng do `ERR-DAY`; bảng chuyển ở SM-09; nút Tiếp tục sau `ERR-DAY` có mã hành động riêng do module chủ thao tác khai | SM-09 | SRS |
| Chạy khi đóng hộp thoại | Đóng hộp thoại thì lô vẫn chạy và xem lại ở tab nhật ký thao tác hàng loạt; có thanh tiến trình | XF-26 bước 4 | SRS |
| Mục tiêu hiệu năng | 100 phòng-đơn Check-in hoặc Check-out tối đa 60 giây | XF-26 | SRS |
| Cách cài | Bộ chạy lô là tác vụ nền của nền tảng: nhận `BatchOperation` ở trạng thái Đang chạy, xử lý lần lượt theo lô con, ghi kết quả từng dòng; giao diện hỏi trạng thái định kỳ; hai lô chồng nhau trên cùng phòng-đơn không bị chặn trước: dòng sau thấy trạng thái đã đổi dưới khoá và ghi Lỗi `ERR-STATE` | - | Đề xuất |

## 8. Giao dịch, khoá và thứ tự khoá

Nguồn: mục 7 của hợp đồng (TX-01 đến TX-28), CF-31.

### 8.1 Quy tắc chung

| Quy tắc | Nội dung | Loại |
|---|---|---|
| Nguyên tử | Mỗi luồng ghi là một đơn vị nguyên tử: hoặc mọi bước ghi thành công, hoặc không đổi gì | SRS |
| Thứ tự lấy khoá | `TimeSystem` (chia sẻ), `Room`, `Reservation`, `ReservationRoom`, `Shift`, `Partner` (chỉ TX-19), `Transaction`, `EInvoice`, `StockCount`, `Product`, `Customer`, `Complaint`; lấy sai thứ tự là lỗi thiết kế vì gây khoá chéo | SRS |
| Cùng loại hàng | Giao dịch khoá nhiều hàng cùng loại (`Room`, `Reservation`, `ReservationRoom`, `Transaction`, `Product`, `Customer`) thì khoá theo mã tăng dần | SRS |
| Khoá chia sẻ `TimeSystem` | Mọi giao dịch từ TX-01 đến TX-07, TX-13, TX-14, TX-15, TX-19, TX-21 và TX-28 lấy khoá chia sẻ `TimeSystem` của khách sạn trước tiên (TX-16 giữ cùng khoá cho từng dòng), nên ngày hệ thống đọc được không đổi tới lúc commit | SRS |
| Khoá độc quyền `TimeSystem` | TX-08 (Đóng ngày, Mở lại ngày) và TX-18 (Sửa ngày hệ thống) chờ các giao dịch đang chạy xong; giao dịch đến sau chờ ngày mới hoặc nhận `ERR-DAY` | SRS |
| Thời hạn chờ | Giao dịch ghi đến sau chỉ chờ khoá tối đa CF-31 giây cộng 5 giây (CF-31 mặc định 60, tối đa 295), hết hạn thì `ERR-BUSY`; TX-08 và TX-18 chờ khoá độc quyền tối đa CF-31 giây, hết hạn thì `ERR-BUSY` và rút khỏi hàng đợi khoá | SRS |
| Chốt cuối ở cơ sở dữ liệu | Ba ràng buộc duy nhất có điều kiện: (1) `Transaction` duy nhất theo (`UseReservationRoomId`, `DateSystem`, `BindingCode`) cho giao dịch tiền phòng `ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT` chưa ở trang 100, `PostMode` `Normal` hoặc trống, `ReferentType` không phải Edit (INV-28, trả `ERR-DUP`); (2) `ReservationRoom` duy nhất theo `RoomId` cho dòng Checkin (INV-15, trả `ERR-ROOM`); (3) `Reservation` duy nhất theo (`HotelId`, `OnlineCode`) khi `OnlineCode` khác trống (INV-30). Lớp trước là khoá và kiểm trong giao dịch | SRS |
| Không giữ khoá khi gọi ngoài | MOD-16 không giữ giao dịch hay khoá cơ sở dữ liệu khi gọi hệ thống ngoài; khoá của MOD-16 chỉ là thuê hạn theo thời gian (`LeaseUntil`), nên giao dịch của module khác không chờ MOD-16 | SRS |
| Cách cài | Một dịch vụ khoá nhận danh sách khoá cần lấy, sắp theo thứ tự trên rồi theo mã tăng dần và lấy lần lượt; không cho lấy khoá ngoài thứ tự (kiểm bằng kiểm thử); dùng khoá mức dòng của cơ sở dữ liệu (chọn để cập nhật hoặc tương đương), không dùng khoá ứng dụng | Đề xuất |

### 8.2 Khoá chính của từng giao dịch

Cột Khoá ghi các khoá đã kiểm với mục 7; chi tiết đầy đủ và mã lỗi ở bảng TX của hợp đồng.

| Mã | Luồng | Khoá chính | Mã lỗi |
|---|---|---|---|
| TX-01 | Tạo đơn, sửa đơn, thêm phòng (XF-02, XF-03, XF-21) | `Room` theo mã tăng dần và khoảng ngày khi đặt đích danh phòng; `Reservation` độc quyền khi sửa; kiểm INV-26 | `ERR-ROOM`, `ERR-STATE`, `ERR-LIMIT`, `ERR-DAY` |
| TX-02 | Gán phòng và đổi phòng (XF-02 bước 6, XF-09) | `Room` cũ và mới theo mã tăng dần, `ReservationRoom`; lệnh mang `ExpectedRoomId` | `ERR-ROOM`, `ERR-STATE` |
| TX-03 | Check-in và hoàn tác Check-in (XF-04, XF-25) | `Room` chia sẻ, `Reservation` độc quyền, `ReservationRoom` | `ERR-STATE`, `ERR-DAY`, `ERR-ROOM` |
| TX-04 | Check-out và hoàn tác Check-out (XF-10, XF-27) | `Room` độc quyền, rồi `Reservation` độc quyền, rồi `ReservationRoom` độc quyền; đọc lại mọi bill của đơn dưới khoá (DC-16) | `ERR-STATE`, `ERR-DAY` |
| TX-05 | Ghi tiền (XF-05, XF-06, XF-07, XF-11 bước 3, XF-22) | `TimeSystem` chia sẻ; `Reservation` chia sẻ (độc quyền cho Refund, `COMPENSATION`, Receivable, giảm giá toàn đơn kiểu phần trăm, thanh toán nhiều bill, thanh toán thay khách bỏ đi); `Shift` chia sẻ; `Product` độc quyền cho sản phẩm bật kho; `Transaction` gốc độc quyền khi có `ReferentId` | `ERR-DAY`, `ERR-DUP`, `ERR-STATE` |
| TX-06 | Huỷ, NoShow, hoàn tác Huỷ hoặc NoShow (XF-11, XF-28) | Như TX-04 | `ERR-STATE`, `ERR-DAY` |
| TX-07 | Điều chỉnh sổ cái (XF-08) | `TimeSystem` chia sẻ; `Reservation` chia sẻ hoặc độc quyền; `Shift` chia sẻ; `Transaction` độc quyền theo `Id` tăng dần; `Product` độc quyền | `ERR-STATE`, `ERR-DAY`, `ERR-BUSY` |
| TX-08 | Đóng và mở lại ngày (XF-13) | `TimeSystem` độc quyền; khi Close thêm `Room` chia sẻ; chạy kiểm GATE-05 hoặc GATE-06 trong giao dịch | `ERR-DAY`, `ERR-STATE`, `ERR-BUSY` |
| TX-09 | Ẩn danh hoá khách (XF-24) | `Customer` độc quyền; không lấy khoá `TimeSystem` | `ERR-STATE` |
| TX-10 | Khách trong phòng (XF-23) | `ReservationRoom` độc quyền; `Customer` chia sẻ | `ERR-STATE` |
| TX-11 | Khoá phòng, ngừng sử dụng phòng, đổi `RoomTypeId`, gán ghi chú phòng | `Room` độc quyền theo mã tăng dần; không lấy khoá `TimeSystem` | `ERR-STATE`, `ERR-ROOM`, `ERR-BUSY` |
| TX-12 | Cập nhật buồng phòng (XF-19 bước 2) | `Room` độc quyền; không lấy khoá `TimeSystem` | `ERR-STATE`, `ERR-BUSY` |
| TX-13 | Ghi kho thủ công và kiểm kê (XF-18) | `TimeSystem` chia sẻ; `StockCount` độc quyền rồi `Product` độc quyền; lệnh mang `ExpectedDate`, `ExpectedStock`, `ExpectedStatus`, `ExpectedUpdatedDate` | `ERR-DAY`, `ERR-DUP`, `ERR-STATE` |
| TX-14 | Lệnh của ca (XF-12) | `TimeSystem` chia sẻ; `Shift` độc quyền | `ERR-STATE` |
| TX-15 | Lệnh hoá đơn (XF-14) | `TimeSystem` chia sẻ; `Reservation` độc quyền của mọi đơn theo mã tăng dần; `Transaction` chia sẻ; `EInvoice` độc quyền; `Customer` chia sẻ khi người mua là khách | `ERR-STATE`, `ERR-DUP` |
| TX-16 | Một dòng của lô (XF-26, DC-13) | Gọi giao dịch của thao tác trên một dòng, giữ cùng khoá của giao dịch đó | `ERR-STATE`, `ERR-DAY` (dừng lô), `ERR-ROOM`, `ERR-LIMIT`, `ERR-DUP`, `ERR-BUSY` (chỉ dòng đó Lỗi, không dừng lô) |
| TX-17 | Làm mới hồ sơ khai báo lưu trú (XF-15 bước 2) | `Customer` chia sẻ | `ERR-STATE` |
| TX-18 | Sửa ngày hệ thống (XF-31) | `TimeSystem` độc quyền; lệnh mang `ExpectedDate` và `ExpectedLogId` | `ERR-DAY`, `ERR-STATE`, `ERR-BUSY` |
| TX-19 | Thu công nợ đối tác (XF-30) | `TimeSystem` chia sẻ; `Partner` độc quyền | `ERR-DAY`, `ERR-DUP`, `ERR-STATE`, `ERR-BUSY` |
| TX-20 | Gộp khách (XF-29) | `Customer` độc quyền cho cả hai hồ sơ theo mã tăng dần | `ERR-STATE` |
| TX-21 | Huỷ và ghi lại giao dịch (XF-32) | Gộp khoá TX-07 và TX-05 theo thứ tự mục 7 | `ERR-STATE`, `ERR-DAY`, `ERR-DUP`, `ERR-BUSY` |
| TX-22 | Ghi thay đổi đi từ sự kiện (XF-34 bước 1) | Chỉ khoá hàng của MOD-16 theo khoá duy nhất | `ERR-DUP` (sự kiện đã xử lý thì bỏ qua) |
| TX-23 | Một lượt job của MOD-16 (XF-34, XF-35) | Thuê hạn `ChannelJobLease`; mỗi bước một giao dịch ngắn; không giữ giao dịch khi gọi bộ chuyển đổi | `ERR-STATE` (người dùng đổi trạng thái dòng giữa chừng thì bỏ lượt dòng đó) |
| TX-24 | Áp một đơn kênh (XF-35 bước 3 đến 6) | Thuê hạn hàng hộp thư đến; khoá nghiệp vụ do CMD-08 lấy (TX-01 hoặc TX-06) | `ERR-STATE`, `ERR-DAY`, `ERR-ROOM`, `ERR-LIMIT`, `ERR-DUP`, `ERR-BUSY` (thử lại sau `RetryBackoffMinutes` phút, không tính lượt) |
| TX-25 | Ghi đồng ý nhận thông báo (CMD-09) | `Customer` độc quyền; không lấy khoá `TimeSystem` | `ERR-STATE` |
| TX-26 | Lưu thông tin khách của bill (`FolioPageInfo`) | `Reservation` chia sẻ; lệnh mang `ExpectedUpdatedDate` | `ERR-STATE` |
| TX-27 | Xoá thông tin khách của bill theo đơn (XF-24) | `Reservation` độc quyền | `ERR-STATE` |
| TX-28 | Chuyển kho (XF-18 bước 5) | `TimeSystem` chia sẻ; `Product` độc quyền; lệnh mang `ExpectedDate`, `ExpectedStock` | `ERR-DAY`, `ERR-DUP`, `ERR-STATE`, `ERR-BUSY` |

## 9. Mã lỗi chung và phân trang

### 9.1 Mã lỗi chung

Nguồn: mục 7 của hợp đồng (mã xung đột chung). Thông điệp nguyên văn thuộc module viết. Cột HTTP là đề xuất.

| Mã | Nghĩa | Người dùng làm gì | HTTP (đề xuất) |
|---|---|---|---|
| `ERR-STATE` | Trạng thái đối tượng đã đổi so với lúc người dùng mở | Tải lại rồi làm lại | 409 |
| `ERR-DAY` | Ngày hệ thống đã đổi giữa lúc mở và lúc lưu | Tải lại; lệnh ghi sang ngày mới chỉ sau khi người dùng xác nhận; trong lô: lô dừng và tiếp tục sau khi xác nhận ngày mới | 409 |
| `ERR-ROOM` | Phòng vừa bị giữ bởi phòng-đơn khác, kể cả hai Check-in cùng một phòng | Chọn phòng khác | 409 |
| `ERR-DUP` | Lệnh trùng `RequestId`: trả kết quả của lần đầu (không phải lỗi); hoặc tiền phòng của ngày đã ghi (INV-28): từ chối | Trùng `RequestId`: không cần làm gì; tiền phòng đã ghi: tải lại danh sách giao dịch | 200 kèm kết quả cũ cho trùng `RequestId`; 409 cho tiền phòng đã ghi |
| `ERR-LIMIT` | Vượt giới hạn cấu hình: số phòng-đơn của đơn vượt CF-10; số dòng của một lô thuộc một đơn vượt CF-10; số dòng một lần Điều chỉnh sau Check-out vượt CF-10; đặt quá số phòng vượt CF-16 | Giảm số phòng hoặc số dòng, hoặc liên hệ quản lý | 422 |
| `ERR-BUSY` | Giao dịch ghi chờ khoá chia sẻ `TimeSystem` hoặc `Room` mà Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ quá CF-31 giây cộng 5 giây; hoặc chính ba lệnh đó chờ khoá độc quyền quá CF-31 giây; không ghi gì | Thử lại sau ít phút | 503 kèm `Retry-After` |
| `ERR-INPUT` | Đầu vào thiếu hoặc không hợp lệ so với quy tắc của hợp đồng, ví dụ thiếu hoặc sai `ExpectedDate` ở lệnh bắt buộc tham số này | Sửa đầu vào | 400 hoặc 422 |

Mã lỗi nghiệp vụ riêng của từng module và mã kết quả mỗi dòng của lô (ví dụ `SO_DU_BILL`, `THIEU_GIA`, `THIEU_MOC_GIO`) do module định nghĩa ở file chức năng; mã vướng của cổng (`NA-nn` và mã vướng như `PHONG_DEN_HAN_TRA`) là mã chuỗi cố định, không đổi nghĩa (CR-03).

Mô hình lỗi API (đề xuất): thân phản hồi lỗi theo dạng problem details có trường `code` (mã `ERR-*` hoặc mã nghiệp vụ), `message` (thông điệp tiếng Việt của module), `hotelId`, và `details` (danh sách vướng khi là lỗi cổng: mã, thông điệp, mức).

### 9.2 Phân trang, lọc, đếm

Nguồn: DC-14.

| Quy tắc | Nội dung | Loại |
|---|---|---|
| Mặc định | Mọi danh sách và khung nhìn có thể trả nhiều dòng phân trang, lọc, sắp xếp và đếm ở máy chủ; không có truy vấn trả toàn bộ; trang mặc định 50 dòng, tối đa 100 dòng mỗi trang; kèm tổng số dòng khớp bộ lọc | SRS |
| Ngoại lệ có tên | Khung nhìn có giới hạn cứng, tập kết quả có cận trên xác định bằng tham số của lời gọi nên trả trọn trong một lần: (a) VW-08 dạng khoảng ngày, tối đa 720 ngày một lần gọi; (b) VW-03 và VW-02 dạng theo danh sách tối đa 50 phòng; (c) dạng đếm nhóm và dạng tổng gom của VW-03, VW-05, VW-13 (máy chủ đọc mọi trang nội bộ theo thứ tự cố định rồi cộng dồn) | SRS |
| Chọn tất cả theo bộ lọc | Đưa vào lô thuộc một đơn vẫn bị chặn ở CF-10 dòng; mọi lô khác tự chia nhiều lô | SRS |
| Tham số API | `page` (từ 1), `pageSize` (mặc định 50, tối đa 100), `sort`, các tham số lọc theo từng danh sách; phản hồi gồm `items`, `total`, `page`, `pageSize` | Đề xuất |
| Chỉ mục | Mỗi danh sách có chỉ mục theo (`HotelId`, cột lọc và sắp xếp chính); khung nhìn gom và báo cáo của MOD-15 cần chỉ mục theo (`HotelId`, `DateSystem`) cho `Transaction` | Đề xuất |

## 10. Tiền, làm tròn, thuế và phí

Nguồn: DC-04, DC-05, DC-09, DC-11, mục 2.3, GAP-17, D63, D66.

| Quy tắc | Nội dung | Nguồn | Loại |
|---|---|---|---|
| Một đơn vị tiền | VND; mọi số tiền lưu `decimal(15,2)` và làm tròn về đồng nguyên; mã tiền tệ và tỷ giá thêm sau, trống nghĩa là VND | DC-11, EP-07 | SRS |
| Một hàm tính | Một hàm duy nhất tính `TotalFirstTax`, `TotalService`, `TotalTax`, `Total` cho mọi luồng ghi tiền; mỗi thành phần làm tròn nửa lên về đồng nguyên ngay sau khi tính và thành phần sau dùng giá trị đã làm tròn | DC-04 | SRS |
| Công thức nối tiếp | `TotalFirstTax = Giá × Số lượng − Chiết khấu`; `TotalService = TotalFirstTax × ServiceRate`; `TotalTax = (TotalFirstTax + TotalService) × TaxRate`; `Total = TotalFirstTax + TotalService + TotalTax` | DC-04 | SRS |
| `IsNET` true | `Total` bằng đúng giá nhập (làm tròn nửa lên khi tích có phần thập phân); `Fraw = Total ÷ ((1 + ServiceRate) × (1 + TaxRate))`; `TotalService` bằng làm tròn của `Fraw × ServiceRate`; `TotalTax` bằng làm tròn của `Fraw × (1 + ServiceRate) × TaxRate`; `TotalFirstTax = Total − TotalService − TotalTax` (phần dư làm tròn dồn vào doanh thu thuần) | DC-04 | SRS |
| Điều chỉnh một phần | Làm hết số lượng còn lại của giao dịch gốc thì lấy phần còn lại của từng thành phần, không tính lại | DC-04 | SRS |
| Hoá đơn chia ngược | MOD-09 chia ngược từ `Total` chỉ theo thuế: `AmountBeforeTax` bằng `Total` chia (1 cộng `TaxRate`) làm tròn nửa lên theo giá trị tuyệt đối rồi giữ dấu; `TaxAmount` bằng `Total` trừ `AmountBeforeTax`; phí dịch vụ nằm trong tiền chưa thuế | DC-04, D63 | SRS |
| Dấu số tiền | Người dùng luôn nhập số dương; hệ thống gán dấu theo `Nature` và `PaymentKind` (bảng 10.2); số âm do người dùng nhập chỉ có ở điều chỉnh sổ cái, đền bù (một ô Số tiền dương, hệ thống gán số lượng −1) và giảm giá toàn đơn | DC-09 | SRS |
| Snapshot | Giá, thuế, phí, chiết khấu, `Nature`, `BillType`, `IsNET`, `PaymentKind`, `IsCash`, `IsDiscountTrans`, tên dịch vụ, tên sản phẩm, `BindingCode`, `RoomId`, `HotelId` chép vào giao dịch lúc phát sinh và không đổi khi dữ liệu gốc sửa; báo cáo cộng các cột đã lưu, không tính lại | DC-05, INV-07, INV-08 | SRS |
| Chờ kế toán thuế | Đơn vị thuế suất, kiểu làm tròn và tách ngược (KT-1, GAP-17); cột `Transaction.TaxFormulaVersion` (trống được) đã dành sẵn để đổi công thức theo luật | KT-1, mục 2.3 | SRS |
| Giá và `IsNET` | Lược đồ giá luôn NET: ô giá ngày, mốc giờ, mốc phụ phí ghi `IsNET` true (D66); `ReservationRoomPrice.IsNET` sao từ ô giá lúc chốt giá, trống nghĩa là theo `IsNET` của dịch vụ `ROOM_DAY` | D66, mục 2.3 | SRS |
| Giới hạn nhập | Thuế suất của dịch vụ và của khách sạn chỉ nhận 0, 5, 8, 10; phí dịch vụ 0 đến 100; số lượng một dòng tối đa CF-43 (mặc định 100) | D92, CF-43 | SRS |
| Kiểu dữ liệu | Số tiền dùng kiểu thập phân của nền tảng, không dùng số thực dấu phẩy động; mọi phép tính tiền đi qua một lớp giá trị tiền (đề xuất) | Đề xuất | Đề xuất |

### 10.1 Ví dụ số làm ca kiểm thử

Ví dụ ở DC-04 phải thành ca kiểm thử đơn vị của hàm tính (các số là VND):

| Ví dụ | Đầu vào | `TotalFirstTax` | `TotalService` | `TotalTax` | `Total` |
|---|---|---|---|---|---|
| (a) | Giá 1,000,000; số lượng 1; phí 5%; thuế 10%; `IsNET` false | 1,000,000 | 50,000 | 105,000 | 1,155,000 |
| (b) | Giá 1,155,000; cùng phí và thuế; `IsNET` true | 1,000,000 | 50,000 | 105,000 | 1,155,000 |
| (c) | Giá 100,000; số lượng 3; chiết khấu 5%; phí 5%; thuế 8%; `IsNET` false | 285,000 | 14,250 | 23,940 | 323,190 |
| (d) | Giá 99,999; số lượng 1; phí 5%; thuế 8%; `IsNET` false | 99,999 | 5,000 | 8,400 | 113,399 |
| (e) | Giá 100,000; số lượng 1; phí 5%; thuế 8%; `IsNET` true | 88,184 | 4,409 | 7,407 | 100,000 |
| (f) | Giá 600,000; số lượng 1; phí 5%; thuế 10%; `IsNET` true | 519,481 | 25,974 | 54,545 | 600,000 |
| (g) | Giá 35,000; số lượng 3; phí 0%; thuế 8%; `IsNET` true | 97,222 | 0 | 7,778 | 105,000 |

Hoá đơn chia ngược (D63): ví dụ (a) cho `AmountBeforeTax` 1,050,000 và `TaxAmount` 105,000; ví dụ (e) cho 92,593 và 7,407.

### 10.2 Bảng dấu (DC-09)

| Loại dịch vụ | `PaymentKind` | `Total` lưu | Ảnh hưởng `Balance` |
|---|---|---|---|
| Revenue (tiêu dùng, tiền phòng, phí, phí huỷ) | Không áp dụng | Dương | Tăng |
| Payment | Payment (thanh toán) | Âm | Giảm |
| Payment | Deposit (đặt cọc) | Âm | Giảm |
| Payment | Refund (hoàn tiền) | Dương | Tăng; không vượt số khách đang thừa của bill chịu ghi (GATE-09) |
| Payment | Receivable (ghi công nợ đối tác) | Âm | Giảm; không vượt số khách còn nợ của bill chịu ghi |
| Đền bù `COMPENSATION` | Không áp dụng | Âm | Giảm; chỉ tới số khách còn nợ của bill chịu ghi |
| Giao dịch đảo dấu do huỷ | Kế thừa giao dịch gốc | Âm của giao dịch gốc | Triệt tiêu giao dịch gốc |
| Điều chỉnh một phần, trả hàng | Kế thừa dịch vụ | Âm (số lượng âm, bắt buộc `ReferentId` và lý do) | Giảm |

## 11. Ngày hệ thống và máy trạng thái

Nguồn: DC-01, INV-04, VW-01, mục 5 của hợp đồng, CR-02, CR-11.

### 11.1 Ngày hệ thống và giờ

| Quy tắc | Nội dung | Nguồn | Loại |
|---|---|---|---|
| Hai loại thời gian | Ngày của nghiệp vụ (Check-in, Check-out, ngày giao dịch, đóng ngày, báo cáo theo ngày) dùng ngày hệ thống `TimeSystem.Date` qua VW-01; giờ trong ngày (giá giờ, phụ phí, giờ nhắc) dùng đồng hồ UTC+7; một múi giờ cho mọi khách sạn | DC-01, D25, D28 | SRS |
| Ngày ghi giao dịch | `Transaction.DateSystem` là ngày hệ thống đọc lúc commit, dưới khoá chia sẻ `TimeSystem` | DC-01, INV-04, TX-05 | SRS |
| Ngày hệ thống trễ | Trễ từ 2 ngày đồng hồ trở lên chỉ là cảnh báo, không chặn: Check-in và Folio hiện dải cảnh báo bằng cách so VW-01 với ngày đồng hồ; Đóng ngày thêm kiểm NA-37; ngày sau khi đóng không được lớn hơn ngày đồng hồ cộng 1 (NA-01) | DC-01, D92 | SRS |
| Đồng hồ | Mọi truy cập thời gian qua một interface `IClock` (UTC+7) của nền tảng; kiểm thử dùng đồng hồ giả; không gọi đồng hồ hệ thống rải rác trong module | Đề xuất | Đề xuất |

### 11.2 Máy trạng thái

| Mã | Đối tượng | Trạng thái | Ghi chú cài đặt |
|---|---|---|---|
| SM-01 | Phòng-đơn và đơn | Booked (1), Checkin (3), Checkout (4), Cancel (2), NoShow (0); nhóm Giữ chỗ, Đang ở, Cuối | Trạng thái đơn là hàm của tập phòng-đơn, tính lại trong cùng giao dịch với mỗi lần đổi trạng thái phòng-đơn (INV-11); sáu điều kiện áp theo thứ tự ở SM-01; trạng thái Cuối chỉ hoàn tác cùng ngày hệ thống (GATE-12) |
| SM-02 | Hoá đơn điện tử | Draft, Signed, Issued, Adjusted, Replaced, Cancelled | Khoá bill từ Signed trở đi (INV-13) |
| SM-03 | Ngày kinh doanh `TimeSystem` | Ngày D đang mở, chuyển sang D cộng 1 (Đóng ngày), lùi D (Mở lại ngày), sang ngày N (Sửa ngày hệ thống) | Chuyển qua GATE-05 và GATE-06 |
| SM-04 | Buồng phòng | Năm giá trị, gồm Dirty và `DoNotDisturb` (4) | Check-out đặt Dirty đồng bộ (EV-08); hoàn tác Check-out trả về giá trị trước (EV-27) |
| SM-05 | Ca làm việc | Đang mở, Chờ duyệt đóng, Đã đóng | Ca Chờ duyệt đóng tính là ca đang mở (VW-11) |
| SM-06 | Giao dịch | Đã ghi, Đã huỷ (cặp gốc và đảo dấu ở trang 100) | Không sửa cột tiền, không xoá (INV-01) |
| SM-07 | Khai báo lưu trú | Chưa đủ, Sẵn sàng, Đã xuất, Đã khai báo, Lỗi | Khách ẩn danh hoá và gộp bị chặn khi hồ sơ Sẵn sàng, Đã xuất hoặc Lỗi (GATE-11) |
| SM-08 | Khiếu nại | Open, InProgress, Resolved | Mở lại cần lý do |
| SM-09 | Lô thao tác | Chờ xác nhận, Đang chạy, Hoàn tất, Hoàn tất có lỗi, Dừng do `ERR-DAY` | Mục 7 của file này |
| SM-10 | Phiếu kiểm kê | Nháp, Chờ duyệt, Đã ghi, Từ chối | Người duyệt khác người lập và người gửi |
| SM-11 | Dòng thay đổi đi (MOD-16) | Pending, InProgress, Done, Failed, Skipped | Thuê hạn `LeaseUntil` |
| SM-12 | Đơn kênh trong hộp thư đến (MOD-16) | New, Applying, Applied, NeedAction, Handled, Ignored, Superseded, TestOnly, Rejected | Chờ duyệt và Cần xử lý gộp một danh sách (XF-36) |

| Quy tắc cho máy trạng thái | Nội dung | Nguồn | Loại |
|---|---|---|---|
| Giá trị enum | Chỉ thêm ở cuối, không đổi số, không dùng lại số của giá trị đã bỏ; lưu bằng số đúng giá trị SRS | CR-02 | SRS |
| Giá trị mới | Phải khai nhóm; mọi cổng viết theo nhóm hoặc danh sách cho phép, không viết danh sách cấm; gặp giá trị chưa khai nhóm thì từ chối an toàn | CR-11 | SRS |
| Chuyển trạng thái | Dạng so sánh-rồi-ghi với `ExpectedStatus` (mục 5); trạng thái Cuối không có chuyển tiếp nào khác ngoài các hoàn tác cùng ngày hệ thống | SM-01 | SRS |
| Cách cài | Mỗi máy trạng thái là một lớp với bảng chuyển (từ, đến, điều kiện chặn, sự kiện) kiểm thử từng ô của bảng; hàm trạng thái đơn là hàm thuần có bảng kiểm thử sáu thứ tự | Đề xuất | Đề xuất |

## 12. Cổng chặn và kiểm Đóng ngày

Nguồn: mục 3.4 và 3.5, EP-12, CF-12, CF-31.

### 12.1 Cổng

| Mã | Cổng | Chủ | Bên đăng ký kiểm (rút gọn) |
|---|---|---|---|
| GATE-01 | Tạo, gán, đổi, sửa ngày phòng-đơn | MOD-06 | MOD-04 (giá và số đêm tối thiểu, về sau, EP-05) |
| GATE-02 | Check-in | MOD-06 | MOD-08 (đã gán `ROOM_DAY` hoặc `ROOM_HOUR`) |
| GATE-03 | Check-out | MOD-06 | MOD-08 (đã ghi đủ tiền phòng, bill bằng 0 theo DC-16, `THIEU_MOC_GIO`) |
| GATE-04 | Huỷ hoặc NoShow phòng-đơn | MOD-06 | MOD-08 (mọi bill của Folio phòng-đơn bằng 0) |
| GATE-05 | Đóng ngày và Rà soát dữ liệu (`Scan`) | MOD-11 | MOD-05, MOD-06, MOD-07, MOD-08, MOD-09, MOD-10, MOD-12, MOD-16 (37 mã kiểm NA) |
| GATE-06 | Mở lại ngày và sửa ngày hệ thống | MOD-11 | MOD-06, MOD-07, MOD-08, MOD-09, MOD-10, MOD-12 |
| GATE-07 | Huỷ hoặc chuyển giao dịch | MOD-08 | MOD-09 (bill trong hoá đơn còn hiệu lực), MOD-10 (ca mở cho giao dịch tiền mặt) |
| GATE-08 | Khoá phòng, đổi `RoomTypeId`, ngừng sử dụng phòng | MOD-02 | MOD-06 |
| GATE-09 | Ghi giao dịch tiền | MOD-08 | MOD-09 (bill trong hoá đơn còn hiệu lực), MOD-10 (ca mở cho giao dịch tiền mặt) |
| GATE-10 | Lập hoá đơn | MOD-09 | MOD-06 (mọi phòng-đơn nhóm Cuối), MOD-08 (đơn và bill bằng 0), MOD-03 (người mua chưa ẩn danh) |
| GATE-11 | Ẩn danh hoá và gộp khách | MOD-03 | MOD-06, MOD-07, MOD-09, MOD-13 |
| GATE-12 | Hoàn tác trạng thái cuối | MOD-06 | MOD-09 (bill trong hoá đơn còn hiệu lực), MOD-08 (phí huỷ còn hiệu lực) |

### 12.2 Cách chạy cổng

| Quy tắc | Nội dung | Nguồn | Loại |
|---|---|---|---|
| Chủ cổng công bố, bên đăng ký thêm | Bên đăng ký thêm kiểm mà không sửa luồng của chủ cổng; thêm kiểm là thêm điều kiện cho luồng đang chạy | EP-12 | SRS |
| Kết quả | Mỗi kiểm trả danh sách vướng: mã, thông điệp, mức; cổng khác GATE-05 dùng hai mức Chặn và Cảnh báo (cảnh báo mềm gộp một hộp xác nhận) | Mục 3.4 | SRS |
| Bốn mức của GATE-05 | Chặn (không có đường bỏ qua); Cảnh báo cần lý do (người đóng ngày nhập lý do 10 đến 500 ký tự cho từng mã kiểm có vướng mức này); Cảnh báo (hiện ở hộp xác nhận); Cảnh báo cao (như Cảnh báo kèm báo quản lý qua MOD-14, đếm vào `HighWarningCount` của EV-10) | Mục 3.4, D92 | SRS |
| Thời hạn | Mỗi kiểm tối đa CF-12 giây (mặc định 15); cả lần chạy tối đa CF-31 giây (mặc định 60, tối đa 295); kiểm chưa trả lời khi hết thời hạn ghi vướng Chặn `QUA_THOI_GIAN` | CF-12, CF-31 | SRS |
| Dạng tập | Kiểm của GATE-05 và GATE-06 viết dạng tập: một truy vấn theo khách sạn, không lặp theo từng phòng; mọi kiểm chỉ đọc nên chạy song song | Mục 3.4 | SRS |
| Trong TX-08 | Xem trước chạy không khoá và chỉ để tham khảo; chỉ kết quả trong TX-08 dưới khoá độc quyền `TimeSystem` mới có hiệu lực; dừng ở vướng Chặn đầu tiên, rollback rồi chạy lại xem trước không khoá để trả đủ danh sách | Mục 3.4, TX-08 | SRS |
| Dòng kết quả mỗi kiểm | Mỗi kiểm luôn trả một dòng kết quả kể cả khi đạt (mã kiểm, module trả, trạng thái); MOD-11 giữ danh sách cặp (mã kiểm, module) bắt buộc, thiếu dòng của một cặp là vướng Chặn `KIEM_TRA_KHONG_DANG_KY` (NA-32) | Mục 3.4 | SRS |
| Phạm vi ngày | Mọi kiểm giới hạn ở ngày vừa đóng D và đối tượng đang mở; không quét toàn lịch sử để dữ liệu cũ vi phạm sẵn không chặn mãi | CR-09, CR-14 | SRS |
| Rà soát | Chế độ `Scan` cùng GATE-05 nhưng chỉ đọc, không lấy khoá `TimeSystem`, không ghi `NightAuditLog` (XF-33) | Mục 3.4 | SRS |
| Niêm phong | Dòng Close ghi `CheckCount`, `WarningCount`, `CheckSummary` và bốn số niêm phong (`SealTransactionCount`, `SealRevenue`, `SealPayment`, `SealCash`) trong cùng TX-08; INV-29 và NA-34 đối chiếu lại | Mục 2.3, INV-29 | SRS |
| Mỗi vướng | Mang `ActorUser` và `ActedAt` (người thực hiện và thời điểm ghi của bản ghi vi phạm) | Mục 3.4 | SRS |

### 12.3 Mã kiểm NA theo module đăng ký

| Module | Mã kiểm | Số mã |
|---|---|---|
| MOD-11 (chủ cổng) | NA-01, NA-09, NA-10, NA-32, NA-33, NA-37 | 6 |
| MOD-06 | NA-02, NA-03, NA-04, NA-25, NA-26 | 5 |
| MOD-07 | NA-05, NA-31 | 2 |
| MOD-08 | NA-06, NA-07, NA-15 đến NA-24, NA-34 | 13 |
| MOD-10 | NA-08, NA-11, NA-12, NA-13, NA-14 | 5 |
| MOD-12 | NA-21 (cùng MOD-08), NA-27, NA-28, NA-29 | 3 (không tính NA-21) |
| MOD-09 | NA-30 | 1 |
| MOD-05 | NA-35 | 1 |
| MOD-16 (giai đoạn 2) | NA-36 | 1 |

Tổng 37 mã kiểm (NA-01 đến NA-37); số mới đánh tiếp từ NA-38 (EP-12). NA-09 và NA-10 không có dòng kết quả riêng.

## 13. Bất biến dữ liệu, cấu hình và tương thích khi nâng cấp

### 13.1 Bất biến

Mục 8 của hợp đồng đánh số INV-01 đến INV-37, trong đó INV-33 và INV-36 đã bỏ và không dùng lại (35 bất biến còn hiệu lực). Bảng dưới là các bất biến quyết định cách thiết kế bảng, ràng buộc và kiểm thử; mỗi module chịu trách nhiệm nhắc `INV` liên quan trong file của mình.

| Mã | Điều luôn đúng (rút gọn) | Cách bảo đảm (đề xuất) |
|---|---|---|
| INV-01 | Sổ cái chỉ ghi thêm: `Transaction`, `TransactionItem`, `StockMovement`, `RoomMoveHistory`, `PartnerReceipt`, `NightAuditLog` và các bảng nêu ở mục 8; ngoại lệ có tên chỉ là cột `Page`, `FolioReservationRoomId` và cột liên kết huỷ của `Transaction` (kèm `AuditLog`, INV-21) | Không có lệnh cập nhật cột tiền; kiểm thử quét mã tìm câu lệnh cập nhật |
| INV-02 | `Balance` bằng tổng `Total`, tính ra, không lưu | Truy vấn tổng; không cột số dư |
| INV-05, INV-16, INV-37 | `HotelId` bất biến; tham chiếu cùng khách sạn | Mục 4 |
| INV-10 | `Code` và `Name` của danh mục duy nhất vĩnh viễn trong phạm vi (theo `HotelId` hoặc toàn hệ thống), so không phân biệt hoa thường | Chỉ mục duy nhất theo (`HotelId`, `Code`) |
| INV-11, INV-17 | Trạng thái đơn bằng hàm trên tập phòng-đơn; trạng thái Cuối chỉ khi thoả DC-16 | Mục 11 |
| INV-15 | Khoảng chiếm của phòng-đơn [`CheckInTime`, `CheckOutTime`) tính theo phút kèm khoảng đệm CF-17; một phòng một Checkin | Chỉ mục duy nhất có điều kiện (mục 8) và kiểm trùng lịch trong TX-01 |
| INV-19 | Mọi lệnh ghi duy nhất theo (`HotelId`, `RequestId`) | Mục 5 |
| INV-24 | Mỗi khách sạn đúng một dòng `TimeSystem` | Chỉ mục duy nhất theo `HotelId`; tạo đồng bộ khi nhận EV-18 |
| INV-25 | Mỗi giao dịch gốc tối đa một giao dịch đảo dấu; tổng cặp bằng 0 | Khoá `Transaction` độc quyền (TX-07) |
| INV-26 | Số phòng-đơn của một đơn (mọi trạng thái) không vượt CF-10 | Kiểm trong TX-01, trả `ERR-LIMIT` |
| INV-27 | Một giao dịch đổi trạng thái tối đa một phòng-đơn | Lô chạy từng dòng một giao dịch (TX-16) |
| INV-28 | Tối đa một giao dịch tiền phòng hiệu lực theo (`UseReservationRoomId`, `DateSystem`, `BindingCode`) | Chỉ mục duy nhất có điều kiện, `ERR-DUP` |
| INV-29 | Số niêm phong của dòng Close luôn bằng số tính lại từ sổ cái | NA-34 |
| INV-30, INV-31, INV-32, INV-34, INV-35 | Quy tắc áp đơn kênh, tắt MOD-16, giá trị đã đẩy, Duyệt tay, kiểm còn phòng (giai đoạn 2) | Mục 8 và file kế hoạch MOD-16 |
| INV-21 | Mỗi lần đổi các cột nêu ở mục 8 (`Page`, `Service.Price`, `TaxRate`, `ServiceCharge`, `Product.Price`, bảng giá, giờ thực, ngày trả, `Reservation.PartnerId`...) ghi `AuditLog` kèm giá trị cũ và mới, `HotelId` | Giao diện core (mục 15) |

### 13.2 Cấu hình theo khách sạn

Nguồn: mục 11 và 2.3. Cấu hình lưu ở cột của `Hotel` hoặc ở bảng cấu hình; mỗi khách sạn tối đa một dòng cho mỗi bảng; chưa có dòng thì dùng mặc định, thiếu cấu hình không được làm hỏng dữ liệu đã ghi (CR-07).

| Nơi lưu | Cấu hình | Chủ |
|---|---|---|
| Cột của `Hotel` | `MaxRoomsPerReservation` (CF-10), `BatchChunkSize` (CF-11), `GateCheckTimeoutSeconds` (CF-12), `GuestImportFileRetentionHours` (CF-15), `OverbookingLimit` (CF-16), `CleaningBufferMinutes` (CF-17), `ResetHousekeepingOnDayClose` (CF-27), `ReservationRetentionYears` (CF-28), `CompensationRequiresComplaint` (CF-29), `ReopenDayWithinHours` (CF-30), `GateRunTimeoutSeconds` (CF-31), `DataScanMaxDays` (CF-32), `ChannelSyncEnabled` (CF-33), `DefaultTaxRate` và `DefaultServiceCharge` (CF-42), `CheckInUndoWithinMinutes` (CF-48), `BookingTerms` (CF-49), giờ chuẩn nhận và trả (CF-07) | MOD-02 |
| `HotelServiceBinding` | Mã gán dịch vụ `ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE`, `COMPENSATION` (CF-01) | MOD-02 |
| `TicketPriceHourSetting` | `HourTierMode`, `HourToDayAfterHours` (CF-18) | MOD-04 |
| `FolioSetting` | `MaxPage` (CF-08), `MaxQuantity` (CF-43), `AllowManualHourPrice` (CF-46) | MOD-08 |
| `StayDeclarationSetting` | Hạn khai báo, giữ file xuất, thời hạn lưu hồ sơ, `NoIdAgeThreshold` (CF-04, CF-25, CF-47) | MOD-07 |
| `EInvoiceSetting` | `MaxLinesPerInvoice`, `MaxOrdersPerInvoice` (CF-14), `LateInvoiceWarnDays` (CF-23), `RetentionYears` (CF-09), `MaxIssueAttempts` | MOD-09 |
| `ShiftSetting` | `DifferenceThreshold` (CF-05), `PayoutApprovalLimit` (CF-19), `MaxRecountCount` (CF-20), `AllowOtherShiftCarryOver` (CF-24), `SharedCashDrawer` (CF-44), `MaxShiftHours` (CF-45) | MOD-10 |
| `StockSetting` | `CountApprovalThreshold` (CF-21) | MOD-12 |
| `NotificationHotelSetting`, `NotificationRule` | CF-13, CF-22, CF-26, CF-03 | MOD-14 |
| `ChannelConnection` | CF-34 đến CF-41 (giai đoạn 2) | MOD-16 |

Cách cài (đề xuất): một interface đọc cấu hình theo khách sạn trả giá trị mặc định ở mục 11 khi chưa có dòng; không tự tạo dòng ngầm; module khác đọc cấu hình của MOD-02 qua VW-07, của module chủ qua `VW` của module đó. CF-07 (giờ chuẩn nhận và trả phòng) không có mặc định, bắt buộc nhập khi tạo khách sạn. CF-06 đã bỏ, số không dùng lại.

### 13.3 Quy tắc tương thích khi nâng cấp

Nguồn: mục 9.1 (CR-01 đến CR-14).

| Mã | Quy tắc áp vào cài đặt |
|---|---|
| CR-01, CR-14 | Cột mới phải trống được hoặc có mặc định; cột công bố qua `VW` không đổi nghĩa; giá trị trống của cột mới nghĩa là hành vi cũ |
| CR-02, CR-11 | Enum chỉ thêm ở cuối; giá trị mới khai nhóm |
| CR-03 | Mã định danh, tên bảng, cột, giá trị enum không đổi nghĩa; mục bỏ ghi trạng thái bỏ, không đánh lại số |
| CR-04, CR-13 | Thêm nút là thêm mã hành động; mã mới khai `inherit_from` hoặc `default: deny`; mã bị thay khai `replaced_by` |
| CR-05, CR-12 | Bên nhận sự kiện mới không đồng bộ; payload chỉ thêm trường |
| CR-07 | Mọi cấu hình có mặc định an toàn khi thiếu |
| CR-08 | Phiên bản dạng `x.y.z`; số đầu bằng 0 thì mọi đổi số thứ hai là phá vỡ; module khai `contract` ở YAML |
| CR-09 | Điều kiện siết chặt (cột bắt buộc, ràng buộc duy nhất mới, điều kiện chặn mới) chỉ áp cho bản ghi và thao tác mới; có truy vấn rà soát cho dữ liệu cũ |
| CR-10 | Bỏ hoặc đổi tên cột theo hai bước (thêm cột mới, chạy song song một phiên bản, rồi bỏ cột cũ); script chuyển dữ liệu chạy lặp lại được; dữ liệu khởi tạo tìm theo `Code` trước khi tạo |

Bảng `ContractVersion` ghi phiên bản hợp đồng của dữ liệu đang chạy (mục 2.3, CR-14).

## 14. Chiến lược kiểm thử

Nguồn: `07_nghiem-thu*.md` của từng module, mục 7 của hợp đồng, mục 5.2 của `00_danh-sach-module.md`. Giai đoạn 1 có 3.097 điều kiện nghiệm thu `AC` và MOD-16 có 167 `AC`.

| Lớp kiểm thử | Phạm vi | Nguồn | Loại |
|---|---|---|---|
| Kiểm thử từ `AC` | Mỗi `AC` (Cho trước, Khi, Thì, kèm quy tắc `BR` liên quan) là một ca kiểm thử ở lớp lệnh hoặc API; tên ca chứa mã `AC`; story trỏ dải mã `AC` của chức năng | `07_nghiem-thu*.md` | Đề xuất |
| Ví dụ số | Hàm tính tiền theo bảy ví dụ (a) đến (g) và hai ví dụ chia ngược của hoá đơn ở mục 10.1, cùng các `AC` có số cụ thể; hàm đơn hoàn tất DC-16; hàm trạng thái đơn SM-01; bảng chuyển của từng máy trạng thái | DC-04, DC-16, SM-01 | SRS và đề xuất |
| Đồng thời, trên cơ sở dữ liệu thật | Hai phiên song song cho mỗi cặp ở khối dưới; kết quả phải đúng một lần hợp lệ và không để dữ liệu lệch; dùng cùng loại cơ sở dữ liệu với môi trường chạy thật, không dùng cơ sở dữ liệu trong bộ nhớ vì khoá và ràng buộc duy nhất có điều kiện là điều cần kiểm | Mục 7 của hợp đồng | SRS và đề xuất |
| Khoá và thứ tự khoá | Kiểm thử thứ tự lấy khoá; kiểm thử `ERR-BUSY` khi Đóng ngày đang giữ khoá; kiểm thử không có khoá chéo | Mục 7 | Đề xuất |
| Truy cập chéo khách sạn | Yêu cầu mang mã bản ghi thuộc khách sạn khác phải bị từ chối ở backend, không chỉ ẩn nút (mục 5.2 của `00_danh-sach-module.md`); áp cho mọi `VW`, danh sách, tra theo `Id` | INV-05 | SRS |
| Sự kiện | Giao lại cùng `EventId` không đổi kết quả; sập giữa hai bước không mất sự kiện (ghi `EventOutbox` cùng giao dịch); bên nhận đồng bộ lỗi thì bên phát rollback; phong bì thiếu trường | Mục 6, DC-10 | SRS và đề xuất |
| Lệnh lặp | Gửi lại cùng `RequestId` (kể cả sau commit, sau khi mất kết nối) trả kết quả cũ; `ERR-BUSY` và `ERR-DAY` không lưu | DC-08 | SRS |
| Tương thích hợp đồng | Kiểm thử hợp đồng cho `VW`, `CMD`, `EV`: cột công bố không đổi nghĩa, payload chỉ thêm trường; kiểm thử kiến trúc đọc `depends_on` | CR-01, CR-12, CR-06 | Đề xuất |
| Quy mô | Đơn 100 phòng-đơn; lô 100 phòng-đơn Check-in hoặc Check-out tối đa 60 giây; khách sạn vài trăm phòng; danh sách phân trang 50 dòng | XF-26, D31 | SRS |
| Giao diện đầu cuối | Luồng lễ tân chính: tạo đơn, Check-in, ghi dịch vụ, thanh toán, Check-out, Đóng ngày (XF-02, XF-04, XF-05, XF-07, XF-10, XF-13) | Mục 4 của hợp đồng | Đề xuất |
| Ngoại lệ cấu hình | Mỗi khoá giá trị mặc định của CF thiếu dòng cấu hình vẫn chạy (CR-07); thiếu `ROOM_DAY` chặn đúng Check-in (GATE-02) | CR-07, CF-01 | SRS |

Hai phiên song song bắt buộc (mục 7 của hợp đồng): gán cùng một phòng cho hai đơn; Check-in cùng một phòng-đơn; Check-out với ghi tiền xen vào; Đóng ngày với ghi tiền xen vào; Commit tính tiền phòng bấm hai lần; huỷ cùng một giao dịch hai lần; Check-out hai phòng cuối của một đơn; Huỷ hai phòng Booked cuối của một đơn; Check-out phòng cuối với ghi tiền hoặc hoàn tiền vào sổ quỹ chung; Check-out phòng cuối với huỷ giao dịch ở sổ quỹ chung; hai lô chồng nhau trên cùng phòng-đơn; Đóng ngày giữa lúc một lô đang chạy; hoàn tác Check-out với ghi tiền vào Folio; ký hoá đơn với ghi vào bill của hoá đơn; sửa ngày hệ thống với ghi giao dịch; hai phiên ghi tiền phòng cùng phòng-đơn, cùng ngày, cùng loại gán (INV-28); hai phiên Check-in hai phòng-đơn khác nhau vào cùng một phòng (INV-15); Đóng ngày với khoá phòng xen vào (TX-11); hai lần áp cùng một đơn kênh cùng phiên bản (INV-30, khi bật MOD-16); hai phiên hoàn tiền hoặc đền bù vào cùng một bill; hai phiên điều chỉnh cùng một giao dịch gốc; điều chỉnh xen với huỷ giao dịch gốc; Huỷ và ghi lại xen Đóng ngày (XF-32); hai phiên Ghi phiếu hoặc Duyệt trên cùng một phiếu kiểm kê. Đề xuất chạy tập này và kiểm thử truy cập chéo khách sạn trong mỗi lần phát hành.

## 15. Giao diện core cần có

Nguồn: mục 12 và 14 của hợp đồng, `00_danh-sach-module.md` mục 5.1, D7, D12, D14, D32. SRS không viết cơ chế đăng nhập và phân quyền; core của người dùng đảm nhiệm. Chưa xác minh core có sẵn các điểm dưới đây (CO-1 đến CO-7 chờ xác nhận), nên mọi nhu cầu đi qua một adapter.

| Nhu cầu | Nội dung | Mã nguồn | Giao diện adapter (đề xuất) |
|---|---|---|---|
| Danh tính | Mã người dùng ghi vào `CreatedUser` và `UpdatedUser` của mọi bảng; đăng nhập, token, khoá tạm do core | DC-07, `00_danh-sach-module.md` mục 5.1 | `ICurrentUser` (mã người dùng, khách sạn đang chọn) |
| Phân quyền theo mã hành động | Mã `Mxx-Fnn-ĐỘNG_TỪ` ở phụ lục `04_phu-luc-ma-hanh-dong.md` (485 mã); giai đoạn 1 luồng phẳng, mọi người dùng có mọi quyền; mã mới khai `inherit_from` hoặc `default: deny`; mã bị thay khai `replaced_by` | CR-04, CR-13, D12 | `IAuthorization` có hàm kiểm một mã hành động; API gắn mã hành động lên điểm vào; Angular ẩn hoặc khoá nút theo mã |
| Hành động nhạy cảm | Mục 12 liệt kê hành động cần mã riêng, lý do bắt buộc và nhật ký trước và sau (đóng ngày, mở lại ngày, huỷ giao dịch, điều chỉnh sau Check-out, sửa giá, hoàn tác, ẩn danh hoá, gộp khách, đền bù, thanh toán thay khách bỏ đi, kết nối kênh bán...) | Mục 12 | Bộ kiểm lý do bắt buộc dùng chung (lý do 10 đến 500 ký tự sau khi bỏ khoảng trắng đầu cuối cho Cảnh báo cần lý do của Đóng ngày) |
| Nhật ký thao tác và trước sau | `AuditLog` mang người, thời điểm, giá trị cũ và mới, `HotelId`; đối tượng cần nhật ký trước và sau nêu ở INV-21; nhật ký không xoá và không che (D32, INV-14) | CO-1, CO-2, INV-21 | `IAuditLog` ghi một dòng; truy vấn nhật ký theo khách sạn, mã hành động, bản ghi, người, khoảng ngày là việc của core |
| Nhật ký không ghi giá trị cũ | Hành động `M03-F05-ANONYMIZE` và `M03-F07-MERGE` không chép giá trị cũ của cột cá nhân; số giấy tờ nguyên văn của các lần thêm và sửa trước nằm trong nhật ký core là ngoại lệ pháp lý đã biết | CO-3, D90 | `IAuditLog` cho phép ghi hành động không kèm giá trị cũ |
| Ghi nhật ký cùng giao dịch | Nhật ký cho Đóng ngày (lý do từng mã kiểm) và Sửa ngày hệ thống ghi trong cùng TX-08 và TX-18; core từ chối ghi thì giao dịch rollback (Đóng ngày không thành, EV-23 mã `GHI_LOI`) | CO-7 | `IAuditLog` có chế độ ghi trong giao dịch của ứng dụng; nếu core không hỗ trợ thì là điểm mở |
| Danh sách người dùng | Chọn người phụ trách khiếu nại (MOD-13), người xác nhận, ô Người ghi của báo cáo dịch vụ sử dụng và báo cáo thanh toán (MOD-15); kể cả người đã khoá kèm nhãn "đã khoá" | CO-4 | `IUserDirectory` |
| Người dùng hệ thống | Core cấp một người dùng hệ thống (mã cố định, không đăng nhập được) cho tập lệnh nạp dữ liệu khởi tạo; chưa có thì `CreatedUser` của bản ghi nạp để trống | CO-6, DC-07 | `ICurrentUser` có giá trị hệ thống cho tập lệnh nạp |
| Khách sạn được chọn | Gán người dùng vào khách sạn; giai đoạn 1 luồng phẳng, chưa lọc | D12, INV-05 | `ICurrentUser` trả tập khách sạn được gán khi bật phân quyền |

Trong phát triển và kiểm thử, dùng một bản giả của adapter: cho mọi quyền, ghi nhật ký vào bộ nhớ, cung cấp người dùng thử (đề xuất). Kế hoạch từng module nêu mã hành động của module ở mục 5 (giao diện) và mục 3 (lệnh).

## 16. Tác vụ nền, dữ liệu khởi tạo và migrate

### 16.1 Tác vụ nền cần có

| Tác vụ | Chủ | Chu kỳ hoặc kích hoạt | Nguồn |
|---|---|---|---|
| Bộ giao sự kiện từ `EventOutbox` | Nền tảng | Liên tục; cảnh báo khi còn sự kiện chưa giao quá 15 phút (NA-33) | DC-10, DC-18 |
| Bộ chạy lô | Nền tảng | Khi lô sang Đang chạy; tiếp tục dòng chưa xử lý khi gửi lại `RequestId` | DC-13, SM-09 |
| Quét hẹn giờ phát EV-17 (nhắc trước ngày Check-in, nhắc trước giờ Check-out, sinh nhật, hạn tạm giữ `HOLD_UNTIL`) | MOD-14 | Theo `ScanIntervalMinutes` của từng khách sạn (CF-22, mặc định 15 phút) và nút Chạy ngay; chống gửi trùng bằng `DedupKey` | M14-F05, XF-17 bước 3 |
| Gửi thông báo và thử lại | MOD-14 | Số lần thử lại 3, giãn cách 15 phút, chờ nhà cung cấp 30 giây, tuổi tối đa chuỗi thử lại 24 giờ (CF-22) | M14-F04, XF-17 |
| Dọn dữ liệu hết hạn | MOD-14, MOD-02, MOD-07, MOD-16 | Ghi đè địa chỉ nhận và `ErrorMessage` của nhật ký thông báo khi hết CF-26; xoá file nhập danh sách khách sau CF-15 (24 giờ); xoá file xuất khai báo sau thời gian giữ (CF-04); dọn hồ sơ khai báo sau CF-25; dọn hộp thư đến và nhật ký đồng bộ kênh theo CF-37 | CF-04, CF-15, CF-25, CF-26, CF-37 |
| Ẩn danh hoá theo lô khi hết thời hạn lưu | MOD-03 | Người dùng bấm `M03-F05-ANONYMIZE_BATCH`, chạy như lô khách (DC-13); không tự động | M03-F05, XF-24 |
| Job kênh bán: đẩy, kéo, áp, đối soát, dọn (giai đoạn 2) | MOD-16 | `PushIntervalMinutes`, `PullIntervalMinutes` (CF-39 Tự động hoặc Chỉ thủ công), áp hộp thư đến, `ReconcileIntervalHours`; thuê hạn `ChannelJobLease`; lỗi kéo dài phát EV-33 | XF-34, XF-35, CF-34 |

Việc không phải tác vụ nền: nhắc khai báo quá hạn (M07-F04) là hiển thị trong ứng dụng; thử lại phát hành hoá đơn (`M09-F02-RETRY`) là nút bấm; Đóng ngày, Mở lại ngày và Rà soát chạy theo người dùng bấm; tự ghi tiền phòng khi Đóng ngày chưa làm (EP-15).

### 16.2 Dữ liệu khởi tạo (seed) và migrate

| Hạng mục | Nội dung | Nguồn | Loại |
|---|---|---|---|
| Cơ sở dữ liệu trắng | Hệ thống mới bắt đầu bằng cơ sở dữ liệu trắng, không chuyển dữ liệu cũ sang; chưa có bản ghi cũ trùng khi bật ràng buộc duy nhất có điều kiện | `01_tong-quan-va-quy-uoc.md` mục 1, mục 2.3 | SRS |
| Seed toàn hệ thống | Danh mục dùng chung của MOD-01 nạp một lần cho mọi khách sạn: quốc tịch (kèm cờ `IsDomestic`, `PrefixPhone`, tiền tệ `VND` và tỷ giá 1 của `VN`), đơn vị tính, nguồn đặt phòng, hạng khách, hình thức thanh toán; loại khiếu nại và ghi chú nâng cao không có dữ liệu khởi tạo; nội dung từng dòng ở mục 6 của `05_du-lieu.md` của MOD-01 (OQ-M01-007, OQ-M01-008) | XF-01 bước 1 | SRS |
| Nạp lặp lại được | Script nạp và script chuyển dữ liệu chạy lặp lại được; dữ liệu khởi tạo bổ sung tìm theo `Code` trước khi tạo | CR-10 | SRS |
| Seed khi tạo khách sạn | Trong cùng giao dịch tạo khách sạn (MOD-02): tạo kho "Kho chính" (`Warehouse.Code` là `KHO_CHINH`); sao chép các mức thuế và phí mặc định (`DefaultTaxRate` 10, `DefaultServiceCharge` 5, CF-42); phát EV-18, MOD-11 tạo đúng một dòng `TimeSystem` đồng bộ cùng giao dịch (INV-24); MOD-14 tạo bộ mẫu và quy tắc chung còn thiếu khi nhận EV-18 (tìm theo mã trước khi tạo) | XF-01 bước 2, 3, 9 | SRS |
| Cấu hình thủ công theo thứ tự | Sau khi tạo khách sạn: khu vực loại Hotel, tầng, loại phòng, phòng; loại dịch vụ và dịch vụ (Revenue có `RequireRoom`; Payment, Deposit, Refund và tuỳ chọn Receivable); gán `HotelServiceBinding`; ở MOD-03 tạo nhóm nguồn khách và đối tác mặc định "Khách lẻ" (không tự tạo); bảng giá; nhà cung cấp hoá đơn và thông báo; M02-F14 kiểm tra sẵn sàng khách sạn | XF-01 bước 4 đến 12 | SRS |
| Người dùng hệ thống | `CreatedUser` của bản ghi nạp là người dùng hệ thống do core cấp, hoặc trống nếu chưa cấp | DC-07, CO-6 | SRS |
| Công cụ migrate | Migration có phiên bản, chạy theo thứ tự phụ thuộc module (đợt 1 đến 5); migration của mỗi module chỉ tạo bảng của module đó; bảng nền tảng migrate trước; ghi phiên bản hợp đồng vào `ContractVersion` | CR-10, CR-14 | Đề xuất |
| Môi trường | Môi trường Staging riêng; sao lưu hằng ngày và nhật ký giao dịch 15 phút một lần (RPO tối đa 15 phút); quy mô và RTO chưa chốt | `00_danh-sach-module.md` chương 4 mục 6 | SRS |

## 17. Thành phần nền tảng cần làm trước (epic nền tảng, đề xuất)

SRS giao các cơ chế dưới đây cho "nền tảng ứng dụng", không thuộc module nghiệp vụ nào. Đề xuất gom thành một epic nền tảng làm trước đợt 1 và cho mỗi thành phần một nhóm story. Mã `PLT-nn` chỉ dùng trong bộ kế hoạch này.

| Mã | Thành phần | Nội dung | Nguồn |
|---|---|---|---|
| PLT-01 | Ngữ cảnh khách sạn và lớp truy cập dữ liệu dùng chung | Bộ lọc `HotelId`, kiểm `HotelId` của lệnh, thực thể cơ sở có `HotelId` bất biến | DC-02, INV-05, D79 |
| PLT-02 | Khung lệnh và `CommandRequest` | `RequestId`, các tham số `Expected*`, cột phụ, trang trí lệnh | DC-08, INV-19 |
| PLT-03 | `EventOutbox`, `EventInbox` và bộ giao sự kiện | Ghi cùng giao dịch, giao ít nhất một lần, bên nhận đồng bộ, đếm sự kiện chưa giao | DC-10, DC-18, mục 6 |
| PLT-04 | Khung lô | `BatchOperation`, `BatchOperationItem`, SM-09, đăng ký loại thao tác, tự chia lô, bộ chạy lô | DC-13, EP-16 |
| PLT-05 | Dịch vụ khoá và xử lý `ERR-BUSY` | Lấy khoá theo thứ tự, chờ CF-31 cộng 5 giây | Mục 7 |
| PLT-06 | Mã lỗi chung và mô hình lỗi API | `ERR-*`, problem details | Mục 7 |
| PLT-07 | Phân trang, lọc, sắp xếp, đếm ở máy chủ | Tham số chung, ngoại lệ có tên của DC-14 | DC-14 |
| PLT-08 | Hàm đếm tham chiếu | Đếm bản ghi tham chiếu qua mọi khoá ngoại, đếm theo lô tối đa 100 mã | DC-12 |
| PLT-09 | Adapter core | Danh tính, quyền, nhật ký, danh sách người dùng và bản giả cho phát triển | Mục 12, 14 |
| PLT-10 | Đồng hồ UTC+7 | `IClock` | D25, DC-01 |
| PLT-11 | Bộ lập lịch tác vụ nền | Chạy tác vụ theo chu kỳ từng khách sạn, thuê hạn | M14-F05, TX-23 |
| PLT-12 | Khung cổng chặn | Đăng ký kiểm, mức vướng, thời hạn CF-12 và CF-31, chạy song song | Mục 3.4, EP-12 |
| PLT-13 | `ContractVersion`, migration và seed lặp lại được | Tìm theo `Code` trước khi tạo | CR-10, CR-14 |
| PLT-14 | Khung bộ chuyển đổi nhà cung cấp | Bảng khả năng, ba loại kết quả chuẩn hoá, bộ nhớ đệm token có hạn | DC-21, EP-02, EP-21 |
| PLT-15 | Khung giao diện Angular dùng chung | Ngữ cảnh khách sạn, dịch vụ giữ `RequestId`, xử lý `ERR-*`, lưới phân trang máy chủ, kiểm quyền theo mã hành động, định dạng tiền VND | Mục 5, 9, 15 của file này |
| PLT-16 | `ITaxCalculator` và bộ ví dụ số | Giao diện hàm tính thuế phí theo DC-04, snapshot DC-05, bảng dấu DC-09, cột `TaxFormulaVersion`; bảy ví dụ số và hai ví dụ chia ngược làm ca kiểm thử; công thức chờ kế toán thuế (OQ-M08-001) nên đổi được sau giao diện | DC-04, DC-05, DC-09, BR-M08-010; chi tiết ở `02_lo-trinh-theo-dot.md` mục 2 |
| PLT-17 | Kết nối đọc riêng cho kiểm Đóng ngày | Nhà máy kết nối chỉ đọc, đọc dữ liệu đã commit, mỗi kiểm một kết nối, chỗ lưu tạm dùng chung cho kết quả kiểm | TX-08, mục 3.5; chi tiết ở `02_lo-trinh-theo-dot.md` mục 2 |

## 18. Quan sát và nhật ký

Nguồn: mục 2.3, DC-10, EP-06 và các file module; chương 4 mục 6 của `00_danh-sach-module.md`.

| Nhật ký | Chủ | Ghi gì | Ghi chú |
|---|---|---|---|
| `AuditLog` | Core | Thao tác và giá trị trước, sau của đối tượng ở INV-21 | Không xoá, không che (D32) |
| `NightAuditLog` | MOD-11 | Dòng Close, Reopen, `SetDate` kèm kết quả kiểm và số niêm phong | Chỉ ghi thêm (INV-01) |
| `NotificationLog` | MOD-14 | Từng lần gửi thông báo, kết quả, `DedupKey` | Hết hạn theo CF-26 |
| `EInvoiceProviderLog` | MOD-09 | Yêu cầu và phản hồi của nhà cung cấp hoá đơn | Chỉ ghi thêm; ghi nguyên văn theo D90 |
| `ChannelSyncLog` | MOD-16 | Lần đẩy và kéo với kênh | Giữ theo CF-37 (180 ngày mặc định) |
| `BatchOperation`, `BatchOperationItem` | Nền tảng | Kết quả từng dòng của lô | Xem lại ở tab nhật ký thao tác hàng loạt |
| Nhật ký vận hành của nền tảng | Nền tảng | Lỗi phong bì sự kiện kèm `EventId` và lỗi khác của hạ tầng | DC-10 |

Đề xuất quan sát kỹ thuật (SRS không quy định): nhật ký có cấu trúc kèm các trường liên hệ `HotelId`, `RequestId`, `EventId`, `BatchId` và mã người dùng; số đo gồm tuổi sự kiện cũ nhất trong `EventOutbox`, số `ERR-BUSY`, thời gian chạy từng kiểm cổng so với CF-12 và CF-31, tuổi dòng thay đổi đi cũ nhất của MOD-16, tiến trình và thời gian lô; kiểm tra sức khoẻ cho cơ sở dữ liệu và bộ lập lịch. Cảnh báo cho quản lý khách sạn (đóng ngày lỗi, tồn kho âm, ca đóng có chênh lệch, đơn kênh hết phòng) là chức năng M14-F06 của MOD-14, không thay giám sát hạ tầng.

Quyết định D90 của người dùng: không che số giấy tờ, không mã hoá bất kỳ trường nào, kể cả khoá và mật khẩu nhà cung cấp ngoài; kế hoạch không đề xuất che hay mã hoá trường. Hệ quả cần biết: nhật ký của core ghi số giấy tờ nguyên văn như mọi cột (OQ-M03-049), nên quyền đọc nhật ký ở core là điểm kiểm soát duy nhất (CO-2).

## 19. Quy ước đặt tên (đề xuất)

Toàn bộ mục này là đề xuất. Tên bảng, cột, giá trị enum, mã lệnh, mã sự kiện và mã hành động lấy nguyên văn từ SRS (CR-03); phần dưới chỉ quy ước những gì SRS không đặt tên.

### 19.1 Cơ sở dữ liệu

| Hạng mục | Quy ước |
|---|---|
| Bảng và cột | Đúng tên SRS (PascalCase, số ít, ví dụ `Reservation`, `ReservationRoom`, `Transaction`); đặt trong dấu ngoặc định danh của hệ quản trị khi trùng từ khoá |
| Schema | Mỗi module một schema `mod01` đến `mod16`; nền tảng ở schema `platform`; khoá ngoài chéo module chỉ trỏ tới bảng của module tầng thấp hơn và chỉ khi SRS cho phép (INV-16) |
| Khoá chính | `PK_<Bảng>`; cột `Id` |
| Khoá ngoài | `FK_<Bảng>_<BảngThamChiếu>_<Cột>` |
| Chỉ mục | `IX_<Bảng>_<Cột>`; duy nhất `UX_<Bảng>_<Cột>`; duy nhất có điều kiện `UXF_<Bảng>_<Cột>` (ba chốt ở mục 8.1) |
| Enum | Lưu số nguyên nhỏ đúng giá trị SRS; tên enum trong mã đúng tên trạng thái (ví dụ `Booked`, `Checkin`) |
| Cột audit | `CreatedUser`, `CreatedDate`, `UpdatedUser`, `UpdatedDate` đúng tên ở từ điển dữ liệu của module |

### 19.2 API

| Hạng mục | Quy ước |
|---|---|
| Gốc | `/api/v1` |
| Dữ liệu theo khách sạn | `/api/v1/hotels/{hotelId}/<tài-nguyên>`; `hotelId` ở đường dẫn là nguồn của ngữ cảnh khách sạn |
| Danh mục dùng chung (MOD-01) | `/api/v1/catalogs/<danh-mục>` (không có `hotelId`) |
| Tài nguyên | Danh từ số nhiều, chữ thường, nối bằng gạch ngang: `reservations`, `reservation-rooms`, `folios`, `bills`, `transactions`, `shifts`, `einvoices`, `stock-counts` |
| Lệnh | `POST` trên tài nguyên kèm động từ theo tên lệnh của SRS: `POST /api/v1/hotels/{hotelId}/reservation-rooms/{id}/check-in`; tạo bằng `POST` vào tập, sửa bằng `PUT` hoặc `PATCH`, đọc bằng `GET` |
| Thân lệnh | Trường `requestId` và các trường `expected*` (`expectedDate`, `expectedStatus`...) nằm trong thân JSON; tên trường camelCase của tên SRS |
| Đọc danh sách | `GET` kèm `page`, `pageSize`, `sort` và tham số lọc; phản hồi `items`, `total`, `page`, `pageSize` |
| Khung nhìn công bố | `VW` gọi nội bộ qua interface giữa module, không qua HTTP |
| Mã hành động | Chuỗi `Mxx-Fnn-ĐỘNG_TỪ` nguyên văn của phụ lục là khoá quyền của điểm vào |

### 19.3 Thư mục dự án .NET

| Thư mục | Nội dung |
|---|---|
| `src/Host/PT.Hotel.Api` | Điểm vào ASP.NET, đăng ký module, middleware, cấu hình |
| `src/Platform/PT.Hotel.Platform` | Thành phần PLT-01 đến PLT-14 |
| `src/Adapters/PT.Hotel.Adapters.Core` | Adapter core (PLT-09) và bản giả cho phát triển |
| `src/Adapters/PT.Hotel.Adapters.Invoice.<NhàCungCấp>` | Bộ chuyển đổi hoá đơn: `MInvoice`, `Fast`, `Viettel` |
| `src/Adapters/PT.Hotel.Adapters.Notification.<NhàCungCấp>` | Bộ chuyển đổi gửi email và SMS |
| `src/Adapters/PT.Hotel.Adapters.StayDeclaration.<Cổng>` | Bộ chuyển đổi file khai báo lưu trú (chờ OQ-M07-001) |
| `src/Adapters/PT.Hotel.Adapters.Channel.HotelLink` | Bộ chuyển đổi kênh bán (giai đoạn 2) |
| `src/Modules/M06.Reservations/` | Bốn dự án: `PT.Hotel.M06.Reservations.Contracts`, `.Application`, `.Domain`, `.Infrastructure` |
| `tests/` | `PT.Hotel.<Module>.Tests` cho từng module; `PT.Hotel.Architecture.Tests`; `PT.Hotel.Concurrency.Tests` cho hai phiên song song; `PT.Hotel.Contract.Tests` |

Tên thư mục module: `M01.Catalogs`, `M02.HotelConfig`, `M03.Customers`, `M04.Pricing`, `M05.RoomMap`, `M06.Reservations`, `M07.StayDeclaration`, `M08.Folio`, `M09.EInvoice`, `M10.Shifts`, `M11.NightAudit`, `M12.Inventory`, `M13.Complaints`, `M14.Notifications`, `M15.Reports`, `M16.ChannelSync`.

### 19.4 Angular

| Hạng mục | Quy ước |
|---|---|
| Không gian làm việc | Một ứng dụng `pt-hotel-web`; thành phần độc lập (standalone), tải chậm theo module |
| Thư mục gốc | `src/app/core` (ngữ cảnh khách sạn, dịch vụ `RequestId`, xử lý `ERR-*`, kiểm quyền theo mã hành động), `src/app/shared` (lưới phân trang máy chủ, hộp thoại, định dạng tiền VND), `src/app/modules/m06-reservations` |
| Theo chức năng | Thư mục con theo chức năng: `f05-check-in`; file `m06-f05-check-in-dialog.component.ts`, `m06-f05-check-in.service.ts` |
| Đường dẫn trình duyệt | `/hotels/:hotelId/m06/...` cho chức năng theo khách sạn; `/catalogs/...` cho MOD-01 |
| Mã hành động | Hằng số sinh từ phụ lục `04_phu-luc-ma-hanh-dong.md`, không gõ tay chuỗi mã |
| Giao diện tiếng Việt | Văn bản hiện cho người dùng theo thông điệp trong file chức năng của module |

## 20. Rủi ro kỹ thuật xuyên module

| Mã | Rủi ro | Nguồn | Biện pháp (đề xuất) | Mức |
|---|---|---|---|---|
| RK-01 | Lấy khoá sai thứ tự gây khoá chéo; lấy thiếu khoá cho phép Check-out xen với ghi tiền | Mục 7 | Dịch vụ khoá dùng chung (PLT-05); bộ kiểm thử hai phiên song song cho mọi cặp ở mục 14; khoá `Reservation` độc quyền ngay từ đầu với lệnh Refund, `COMPENSATION`, Receivable, giảm giá phần trăm | Cao |
| RK-02 | Bên nhận đồng bộ (EV-05, EV-06 sang MOD-12; EV-04, EV-08, EV-27 sang MOD-05; EV-18 sang MOD-11) làm giao dịch bên phát chậm hoặc lỗi theo | Mục 6 | Giữ bên nhận đồng bộ ở mức tối thiểu như SRS; đo thời gian giao dịch Check-out, ghi tiền; không thêm bên nhận đồng bộ mới (CR-05) | Vừa |
| RK-03 | Ràng buộc duy nhất có điều kiện phụ thuộc hệ quản trị cơ sở dữ liệu | Mục 2.3, INV-28, INV-15, INV-30 | Chọn hệ quản trị hỗ trợ chỉ mục duy nhất có điều kiện, hoặc dùng cột tính ra làm khoá duy nhất; chốt trước khi cài MOD-06 và MOD-08 | Cao |
| RK-04 | Làm tròn tiền, thuế, phí sai lệch giữa các luồng; công thức đổi theo luật (KT-1) | DC-04, GAP-17 | Một hàm tính duy nhất; bảy ví dụ ở mục 10.1 làm ca kiểm thử; `TaxFormulaVersion` | Cao |
| RK-05 | Ngày hệ thống và đồng hồ UTC+7 lẫn lộn; ghi giao dịch sang ngày mới khi Đóng ngày xen vào | DC-01, INV-04 | `IClock`; đọc `DateSystem` lúc commit dưới khoá chia sẻ `TimeSystem`; kiểm thử với đồng hồ giả | Cao |
| RK-06 | Lô lớn (100 phòng-đơn, mỗi dòng một giao dịch) chạy lâu, trùng Đóng ngày | DC-13, XF-26 | Bộ chạy lô nền, lô con CF-11, `ERR-BUSY` chỉ làm dòng Lỗi, `ERR-DAY` dừng lô; đo mục tiêu 60 giây | Vừa |
| RK-07 | Đóng ngày giữ khoá độc quyền trong lúc chạy 37 kiểm; kiểm chậm làm mọi ghi chờ | TX-08, CF-12, CF-31 | Kiểm dạng tập có chỉ mục theo (`HotelId`, `DateSystem`); xem trước chạy không khoá; thời hạn CF-12 và CF-31; đo trước khi bật CF-30 | Cao |
| RK-08 | Báo cáo MOD-15 đọc qua `VW` không có bảng đệm, chậm khi dữ liệu lớn | EP-06, DC-14 | Chỉ mục phù hợp; bảng đệm dựng lại được từ sổ cái nếu cần (EP-06 cho phép, không là nguồn sự thật) | Vừa |
| RK-09 | Bộ giao sự kiện chậm hoặc dừng: sự kiện chưa giao làm trễ thông báo, kho, buồng phòng | DC-18, NA-33 | Số đo tuổi sự kiện cũ nhất; cảnh báo ở 15 phút; bên nhận idempotent theo `EventId` | Vừa |
| RK-10 | Core chưa xác minh: nhật ký trong cùng giao dịch (CO-7), hành động không ghi giá trị cũ (CO-3), `AuditLog` mang `HotelId` (CO-1) | Mục 14 của hợp đồng | Mọi nhu cầu qua một adapter; bản giả cho phát triển; ghi rõ điểm mở khi tích hợp core thật | Cao |
| RK-11 | Dữ liệu cá nhân nguyên văn (số giấy tờ, khoá nhà cung cấp) nằm trong bảng nghiệp vụ và nhật ký core; ẩn danh hoá chỉ ghi đè bảng nghiệp vụ | D32, D90, INV-14 | Quyền đọc nhật ký ở core là điểm kiểm soát; thực hiện đúng XF-24; chờ PC-4, PC-6, PC-7 | Vừa |
| RK-12 | Tích hợp ngoài chưa có tài liệu: Hotel Link (HL-1 đến HL-8), M-Invoice, FAST, Viettel (HD-1 đến HD-4), cổng khai báo lưu trú (OQ-M07-001) | Mục 14 | Bộ chuyển đổi tách (DC-21); khả năng chưa xác nhận khai là không có; chế độ Thử; không giữ giao dịch khi gọi ngoài (TX-23); kết quả chuẩn hoá ba loại | Cao |
| RK-13 | Hợp đồng ở bản nháp (số đầu bằng 0): mọi đổi số thứ hai là thay đổi phá vỡ; kế hoạch lệch khi hợp đồng đổi | CR-08 | Kế hoạch khai `contract: SRS-FLOWS@0.4.47`; khi hợp đồng đổi bản thì rà lại mục 3 và 4 của từng kế hoạch module | Vừa |
| RK-14 | Quyền theo nút: 485 mã hành động, mã mới mặc định từ chối; giai đoạn 1 luồng phẳng nên lỗi quyền chỉ lộ khi bật phân quyền | CR-13, D12 | Sinh hằng số từ phụ lục; kiểm thử mỗi điểm vào có mã hành động; kiểm thử với bộ quyền hẹp trước khi bật phân quyền | Vừa |
| RK-15 | Điểm mở chờ người dùng và chuyên gia làm đổi thiết kế sau khi cài | Mục 7 của `00_README-ke-hoach.md` | Giữ thiết kế đổi được theo cấu hình hoặc bộ chuyển đổi; bám mặc định đang áp | Vừa |

## Cần bạn kiểm tra

- Mục 2.2: cột "Chiều ngược lên" tổng hợp từ cột Module nhận của mục 6 và cột Bên đăng ký của mục 3.4; tôi không liệt kê hết từng EV của từng module, chỉ các sự kiện nhận đã đọc ở bảng mục 6.
- Mục 3.4, 5 (dòng Cách cài), 6.1 (dòng Cách cài), 7 (dòng Cách cài), 8.1 (dòng Cách cài), 14, 16.2 (Công cụ migrate), 17, 18 (đề xuất quan sát), 19: lựa chọn cài đặt do kế hoạch đề xuất, SRS không quy định; cột Loại ghi `Đề xuất`.
- Mục 8.2: bảng khoá TX rút gọn từ mục 7 của hợp đồng; cột Mã lỗi chép nguyên từ cột Xung đột sinh mã của hợp đồng; cột Khoá chính chỉ ghi khoá chính của từng giao dịch, nên kỹ sư đọc lại hàng TX tương ứng ở hợp đồng (câu dài nhiều điều kiện) trước khi cài.
- Mục 9.1: cột HTTP là đề xuất; hợp đồng không đặt mã trạng thái HTTP.
- Mục 12.1: cột Bên đăng ký rút gọn từ mục 3.4; các điều kiện chi tiết và mức vướng nằm ở mục 3.4 và 3.5 của hợp đồng.
- Mục 12.3: số mã NA của MOD-12 ghi 3 vì NA-21 đã tính ở MOD-08; tổng 37 khớp với mục 3.5.
- Mục 13.1: hợp đồng đánh số tới INV-37 và ghi INV-33, INV-36 đã bỏ; con số 35 bất biến còn hiệu lực là phép trừ của kế hoạch này, chưa đếm lại từng dòng.
- Mục 16.1: hàng "Ẩn danh hoá theo lô" ghi là người dùng bấm, theo mô tả nút `M03-F05-ANONYMIZE_BATCH`; không tìm thấy tác vụ tự động ẩn danh hoá khi hết hạn lưu.
- Mục 18: nhật ký `ChannelSyncLog` giữ 180 ngày theo CF-37 (`SyncLogDays`); mục `NotificationLog` ghi theo CF-26.
- Mục 20: mức Cao, Vừa là đánh giá của kế hoạch, không có trong SRS.
