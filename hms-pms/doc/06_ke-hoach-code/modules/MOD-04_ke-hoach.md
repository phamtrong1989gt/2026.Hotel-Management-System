---
id: PLAN-MOD-04
type: plan
module: MOD-04
title: Kế hoạch code MOD-04 Bảng giá
version: 0.1
status: draft
srs_version: 0.14
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---

# Kế hoạch code MOD-04 Bảng giá

> Giả định công nghệ (người dùng đồng ý, không phải yêu cầu của SRS): backend .NET 10 theo kiến trúc modular monolith, mỗi MOD là một module có ranh giới dữ liệu và giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE; giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho công ty với nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký (`AuditLog`) do core của người dùng cung cấp qua một giao diện adapter, chưa gắn cách core thực hiện. Mọi tên điểm vào API, tên tham số và tên bảng nền tảng không có trong SRS là đề xuất của bản kế hoạch này và được ghi "đề xuất".

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt | Tầng 1 (Nền); đợt xây dựng 2, làm sau MOD-03 (MOD-04 đọc nhóm nguồn khách) và trước MOD-06, MOD-08 (hai module này tra giá qua VW-08). |
| Phụ thuộc xuống | MOD-02: loại phòng, danh sách khách sạn và `Hotel.MinutesBlock` qua VW-07. MOD-03: nhóm nguồn khách của khách sạn đang chọn qua VW-09 nhóm (a), kèm `HotelId`. Không đọc ngày hệ thống của MOD-11: ngày tra giá do bên gọi truyền vào. Cần nền tảng ứng dụng: DC-12 (đếm theo lô tối đa 100 mã), DC-14, `EventOutbox`, adapter core (`AuditLog`). |
| Module phụ thuộc vào module này | MOD-06 (chốt giá từng đêm, kiểm có bảng giá giờ) và MOD-08 (tiền giờ, phụ phí đến sớm, về muộn) qua VW-08; MOD-16 (giai đoạn 2) qua VW-08 dạng khoảng ngày. |
| Số chức năng | 3 (M04-F01 Giá theo ngày, M04-F02 Giá theo giờ, M04-F03 Phụ phí đến sớm và về muộn), 22 mã hành động (trong đó `M04-F01-STAGE` chỉ tính trên màn hình). |
| Số BR, AC, OQ | 94 BR, 117 AC (nhóm khó ở mục 7), 24 OQ trong đó 11 còn mở (OQ-M04-001, 002, 004, 005, 006, 007, 009, 015, 018, 019, 021). |
| Mức rủi ro | Vừa. Giao diện và bảng đơn giản nhưng ba thứ dễ sai và đắt khi sai: (1) thuật toán VW-08 chọn mốc giờ (làm tròn lên theo giờ sau khi trừ phút ân hạn, hai chế độ chọn mốc, vượt mốc cao nhất, chuyển sang giá ngày) mà MOD-06 và MOD-08 dùng cho tiền thật; (2) lệnh Áp dụng phải so giá lúc Tìm kiếm và ghi trong cùng giao dịch (BR-M04-082); (3) quy tắc tối đa một tiêu đề bật cho mỗi bộ ba phải do cơ sở dữ liệu bảo đảm (BR-M04-086). |

## 2. Mô hình dữ liệu cần cài

AUD4 là bốn cột `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser`. Mọi số tiền là VND, `decimal(15,2)`, số nguyên đồng, từ 0 đến 9,999,999,999,999 (BR-M04-005, DC-11); giá 0 là giá hợp lệ và khác với "chưa có giá" (GAP-02). Hợp đồng 0.4.47 không thêm cột cho MOD-04; cột và bảng thêm từ bản trước (CR-01): cột `IsNET` ở ba bảng giá, bảng `TicketPriceHourSetting`, quy tắc duy nhất có điều kiện của tiêu đề bật. Mọi khoá ngoại tới `RoomType` (MOD-02) và `PartnerGroup` (MOD-03) phải cùng `HotelId` (BR-M04-077, INV-16, INV-37).

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `TicketPriceForDay` | `Id`; `HotelId`; `PartnerGroupId`; `RoomTypeId`; `Date` (chỉ phần ngày); `Price` decimal(15,2); `IsNET` bit trống được (hệ thống luôn ghi true); AUD4 | (`HotelId`, `PartnerGroupId`, `RoomTypeId`, `Date`) | BR-M04-005, BR-M04-017, BR-M04-066 | Một ô là giá của một đêm; không có bản ghi là thiếu giá, không tự tạo ô giá 0 khi Tìm kiếm (BR-M04-019). Xoá thật, không bản ghi nào tham chiếu vì đơn chép giá theo giá trị (INV-01). |
| `TicketPriceForHour` | `Id`; `HotelId`; `PartnerGroupId`; `RoomTypeId`; `Name` nvarchar(200); `IsActive` bit (luôn ghi false khi thêm); AUD4 | `Name` duy nhất trong `HotelId` (không phân biệt hoa thường, bỏ khoảng trắng đầu cuối, kể cả tiêu đề đã tắt); duy nhất có điều kiện (`HotelId`, `RoomTypeId`, `PartnerGroupId`) khi `IsActive` true | BR-M04-027 đến BR-M04-032, BR-M04-085, BR-M04-086 | `RoomTypeId` và `PartnerGroupId` khoá sau lần lưu đầu (BR-M04-030). Bật tiêu đề phải tắt tiêu đề đang bật khác của cùng bộ ba trong cùng giao dịch; chỉ bật được khi đã có ít nhất một mốc. Xoá chỉ khi không còn mốc. |
| `TicketPriceForHourItem` | `Id`; `TicketPriceForHourId`; `Hour` int 0 đến 24; bảy giá `PriceMonday` đến `PriceSunday` bắt buộc; `IsNET` bit trống được (luôn ghi true) | (`TicketPriceForHourId`, `Hour`) | BR-M04-033 đến BR-M04-038, BR-M04-078 | Không có `HotelId` riêng và không có AUD4: khách sạn lấy qua tiêu đề cha, mọi truy vấn nối qua tiêu đề (BR-M04-038, OQ-M04-009 mở); dấu vết sửa nằm ở `AuditLog`. Mốc `Hour` 0 hợp lệ. Xoá mốc có xác nhận. |
| `TicketPriceEALCheckIn` | Như `TicketPriceForHour` (tên bảng giữ theo bản cũ, chứa cả phụ phí đến sớm và về muộn) | `Name` duy nhất trong `HotelId`; duy nhất có điều kiện (`HotelId`, `RoomTypeId`, `PartnerGroupId`) khi `IsActive` true | BR-M04-041 đến BR-M04-046, BR-M04-088, BR-M04-089 | Xoá chỉ khi không còn mốc ở cả hai `Type`. |
| `TicketPriceEALCheckInItem` | `Id`; `TicketPriceEALCheckInId`; `Type` tinyint (0 CheckInSom, 1 CheckOutMuon; chỉ thêm giá trị ở cuối, CR-02); `Hour` int 0 đến 24; bảy giá; `IsNET` | (`TicketPriceEALCheckInId`, `Type`, `Hour`) | BR-M04-047 đến BR-M04-053, BR-M04-079 | Như bảng mốc giờ: không `HotelId`, không AUD4. |
| `TicketPriceHourSetting` | `Id`; `HotelId`; `HourTierMode` tinyint (0 hoặc 1, mặc định 0); `HourToDayAfterHours` int 1 đến 24 trống được; AUD4 | `HotelId` (mỗi khách sạn tối đa một dòng) | BR-M04-068, BR-M04-069; CF-18 | Không có dòng nghĩa là dùng mặc định 0 và trống, không chặn tra giá (CR-07). Chỉ tạo hoặc sửa, không có nút xoá. `HourTierMode` áp cho cả giá giờ và phụ phí; `HourToDayAfterHours` chỉ cho giá giờ. |

Dữ liệu khởi tạo (seed): SRS không có seed cho MOD-04. Khách sạn mới phải có bảng giá trước khi chạy thật (XF-01 bước 8, BR-M04-010): giá theo ngày cho mọi cặp loại phòng và nhóm nguồn khách sẽ bán, và tiêu đề giá giờ hoặc phụ phí nếu khách sạn cho thuê giờ; việc này do GM nhập bằng màn hình, hỗ trợ bởi Sao chép giá và nhãn "(chưa có giá)" (BR-M04-065).

## 3. Lệnh ghi và giao diện lập trình (đề xuất)

Mọi điểm vào dưới `/api/hotels/{hotelId}` mang `HotelId`; máy chủ đối chiếu với loại phòng và nhóm nguồn khách, sai thì từ chối (BR-M04-013, BR-M04-077). Hợp đồng mục 7 không có mã TX riêng cho MOD-04: mỗi lệnh ghi là một giao dịch của chính module (LF-M04-02) gồm ghi dữ liệu, `AuditLog` (một dòng cho mỗi trường nghiệp vụ đổi: người, thời điểm, giá trị cũ và mới, `HotelId`) và EV-22 vào `EventOutbox`, không lấy khoá nghiệp vụ của module khác. Không hành động nào đòi lý do (mục 12 hợp đồng, BR-M04-058). Hành động Lưu tạm (`M04-F01-STAGE`) chỉ tính trên màn hình và không có điểm vào.

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| GET `/api/hotels/{hotelId}/prices/day-grid` | `M04-F01-VIEW`; LF-M04-03 | `FromDate`, `ToDate` (tối đa 92 ngày tính cả hai đầu), `RoomTypeIds` (một hoặc nhiều, đang Sử dụng), `PartnerGroupId` (đúng một) | Khoảng ngày tối đa 92 ngày; thiếu điều kiện | Không có TX (đọc) | Trả lưới: hàng là loại phòng, cột là ngày kèm thứ; ô chưa có bản ghi trả trống; không tạo và không sửa bản ghi (BR-M04-019); không phân trang (cận trên cứng, ngoại lệ (a) của DC-14). |
| POST `/api/hotels/{hotelId}/prices/day-grid/apply` | `M04-F01-APPLY`; LF-M04-04 | `SearchContext` (khoảng ngày, danh sách loại phòng, nhóm nguồn khách của lần Tìm kiếm gần nhất thành công); các ô đã đánh dấu đổi: loại phòng, ngày, giá mới, `SearchedPrice` (trống nếu ô chưa có bản ghi) | Không có dữ liệu thay đổi, không cần cập nhật; Giá của một số ô đã đổi sau lúc tìm kiếm, hãy tìm kiếm lại; Khoảng ngày tối đa 92 ngày; ô hoặc ngày hoặc loại phòng ngoài ngữ cảnh | Một giao dịch: so giá hiện tại với `SearchedPrice` và ghi (cập nhật có điều kiện, tạo mới có chốt duy nhất), hoặc không ghi gì | Tất cả hoặc không ghi ô nào; có ô lệch thì từ chối cả lệnh, không `AuditLog`, không EV-22 (BR-M04-082, BR-M04-093). Hộp thoại xác nhận "giá mới chỉ áp cho đơn tạo sau" là của giao diện (BR-M04-023). |
| POST `/api/hotels/{hotelId}/prices/day-grid/delete` | `M04-F01-DELETE` (Xoá giá) | `SearchContext`, các thứ đã tick | Bạn chưa chọn thứ trong tuần; Không có ô giá nào để xoá; Không thể xoá vì còn N bản ghi tham chiếu | Một giao dịch; DC-12 đếm theo lô tối đa 100 mã mỗi lần gọi; một ô còn tham chiếu thì từ chối cả lệnh | Chỉ xoá ô đang có giá, khớp thứ đã tick, trong ngữ cảnh lần Tìm kiếm gần nhất (BR-M04-024, BR-M04-072, BR-M04-093). OQ-M04-006 mở về nút này. |
| POST `/api/hotels/{hotelId}/prices/day/copy-preview`, POST `/api/hotels/{hotelId}/prices/day/copy` | `M04-F01-COPY_PRICE`; LF-M04-10 | Nhóm nguồn, nhóm đích, khoảng ngày nguồn (tối đa 92 ngày), ngày đầu của khoảng đích, loại phòng, `AdjustMode` (0 giữ, 1 phần trăm, 2 số tiền), `AdjustDirection` (0 cộng, 1 trừ), giá trị điều chỉnh, `OverwriteMode` (0 mặc định chỉ ô đích chưa có, 1 ghi đè), `PreviewDigest` (chỉ ở lệnh sao chép) | Nhóm nguồn và đích giống nhau mà ngày đầu đích bằng ngày đầu nguồn bị chặn; có ô lỗi `LOI_GIA_AM` hoặc `LOI_VUOT_TRAN` thì khoá Áp dụng; `PreviewDigest` khác lúc xem trước thì từ chối | Một giao dịch: tính lại từ tham số, so `PreviewDigest` mới với lúc xem trước, rồi ghi mọi ô `TAO_MOI` và `CAP_NHAT` | Xem trước không ghi, phân trang 50 dòng (tối đa 100) kèm tổng theo từng `PreviewStatus` (`TAO_MOI`, `CAP_NHAT`, `BO_QUA_NGUON_TRONG`, `BO_QUA_DICH_CO_GIA`, `BO_QUA_KHONG_DOI`, `LOI_GIA_AM`, `LOI_VUOT_TRAN`); làm tròn nửa lên về đồng nguyên; ô đích ghi `IsNET` true (BR-M04-059 đến BR-M04-064, BR-M04-092). Phát một EV-22. |
| GET, POST, PUT, DELETE `/api/hotels/{hotelId}/hour-price-headers[/{id}]` | `M04-F02-VIEW`, `ADD`, `EDIT`, `DELETE`; LF-M04-06 đến LF-M04-08 | `Name` (1 đến 200 ký tự sau cắt), `RoomTypeId` và `PartnerGroupId` (chỉ khi thêm), `IsActive` (chỉ khi sửa); danh sách có `RoomTypeId`, `PartnerGroupId`, `IsActive`, `q` (cắt khoảng trắng), `page` | Tên đã tồn tại; Tiêu đề chưa có mốc giờ, hãy thêm ít nhất một mốc (khi bật); Tiêu đề đang bật của cặp loại phòng và nhóm nguồn khách đã bị người khác bật (thông điệp chính xác ở BR-M04-085, BR-M04-086); Không thể xoá vì còn N mốc giờ | Một giao dịch: bật tiêu đề thì tắt tiêu đề đang bật khác của cùng bộ ba trong cùng giao dịch, ghi `AuditLog` cho cả hai | Thêm luôn ghi `IsActive` false dù lệnh mang true (BR-M04-085). Hai giao dịch cùng bật hai tiêu đề của một bộ ba: một thành công, một bị huỷ toàn bộ nhờ ràng buộc duy nhất có điều kiện (BR-M04-086). Sửa chỉ `Name` và `IsActive`. |
| GET, POST, PUT, DELETE `/api/hotels/{hotelId}/hour-price-headers/{id}/items[/{itemId}]` | `M04-F02-ITEM_VIEW`, `ITEM_ADD`, `ITEM_EDIT`, `ITEM_DELETE`; LF-M04-09 | `Hour` (0 đến 24), bảy giá | `Hour` đã tồn tại trong tiêu đề; thiếu giá của một thứ; ngoài miền giá | Một giao dịch một mốc, nối qua tiêu đề cha để kiểm `HotelId` | Mốc ghi `IsNET` true; bảng mốc sắp theo `Hour` tăng dần; xoá mốc gọi DC-12 (BR-M04-072); cảnh báo mềm thiếu mốc và giá bất thường là của giao diện. |
| GET, PUT `/api/hotels/{hotelId}/hour-price-setting` | `M04-F02-SETTING_EDIT` (đọc dùng `M04-F02-VIEW`); LF-M04-11 | `HourTierMode` (0 hoặc 1), `HourToDayAfterHours` (1 đến 24 hoặc trống) | Giá trị ngoài khoảng, thông điệp ở BR-M04-090 | Một giao dịch: tạo dòng nếu chưa có, cập nhật nếu đã có; `AuditLog`; phát EV-22 `PriceSet` Hour | Chưa có dòng thì trả mặc định, không lỗi. Sau khi lưu trả cảnh báo mềm thiếu ô giá ngày theo BR-M04-087. |
| GET, POST, PUT, DELETE `/api/hotels/{hotelId}/eal-price-headers[/{id}]` | `M04-F03-VIEW`, `ADD`, `EDIT`, `DELETE` | Như tiêu đề giá giờ | Như tiêu đề giá giờ; Không thể xoá vì còn mốc ở cả hai loại | Như tiêu đề giá giờ (BR-M04-089) | Tiêu đề phụ phí mới luôn tắt (BR-M04-088). |
| GET, POST, PUT, DELETE `/api/hotels/{hotelId}/eal-price-headers/{id}/items[/{itemId}]` | `M04-F03-ITEM_VIEW`, `ITEM_ADD`, `ITEM_EDIT`, `ITEM_DELETE` | `Type` (0 đến sớm, 1 về muộn), `Hour`, bảy giá | `Hour` đã tồn tại trong cùng tiêu đề và cùng `Type` | Một giao dịch một mốc | `Type` không đổi sau khi tạo mốc (đề xuất theo khoá duy nhất); `IsNET` true. |
| Giao diện đọc trong tiến trình `GetPrice` (VW-08), không phải điểm vào HTTP | VW-08 Tra giá; người gọi MOD-06, MOD-08, MOD-16 | Một ngày: `HotelId`, `RoomTypeId`, `PartnerGroupId`, ngày, `RentalType` (Day 0, Hour 1), `RatePlanId` (phải trống), `Minutes`, `EalType` (0 đến sớm, 1 về muộn). Khoảng ngày: `HotelId`, `RoomTypeIds`, `PartnerGroupId`, `FromDate`, `ToDate`, `RentalType` Day | Từ chối cả lời gọi khi sai `HotelId`, `RatePlanId` khác trống, vượt 720 ngày ("Khoảng ngày tối đa 720 ngày"); lý do thiếu giá `THIEU_GIA`, `THIEU_MOC_GIO` trả trong kết quả | Không có TX (đọc, không tạo sửa xoá, BR-M04-011) | Xem mục 4. |

## 4. Khung nhìn, sự kiện, cổng, kiểm Đóng ngày

MOD-04 không nhận sự kiện EV nào, không làm chủ và không đăng ký vào cổng nào (GATE-01 chưa đăng ký ở giai đoạn 1, BR-M04-016), không tham gia kiểm Đóng ngày NA.

| Loại và mã | Hướng | Nội dung hoặc payload chính | Bên liên quan | Ghi chú cài đặt |
|---|---|---|---|---|
| VW-08 Tra giá `GetPrice`, dạng một ngày | Công bố | Đầu ra một trong hai: (a) `Price`, `IsNET`, `PriceBasis` (`Day`, `Hour`, `EAL`), `AppliedHour`, `ChargedHours` (giá giờ và phụ phí), `Notice` (trống hoặc `VUOT_MOC_CAO_NHAT`); (b) lý do thiếu giá `THIEU_GIA` hoặc `THIEU_MOC_GIO` kèm `Message` | MOD-06, MOD-08 | Chọn bộ giá: `EalType` có giá trị thì phụ phí, ngược lại theo `RentalType`. `Minutes` là số phút nguyên do bên gọi cắt giây; MOD-04 không nhận giây. Thứ trong tuần lấy theo ngày bên gọi truyền (ngày hệ thống lúc ghi tiền, BR-M04-040, BR-M04-055). Chỉ đọc, không ghi (BR-M04-011). |
| VW-08, dạng khoảng ngày | Công bố | Mỗi cặp (loại phòng, ngày) đúng một dòng: `Price` kèm `IsNET`, hoặc `Reason` `THIEU_GIA`; sắp theo `RoomTypeId` rồi ngày tăng dần | MOD-16 (giai đoạn 2) | Xây và nghiệm thu ở giai đoạn 1 (AC-M04-082 đến AC-M04-086, BR-M04-073); tối đa 720 ngày tính cả hai đầu và đúng 720 là hợp lệ; mã loại phòng trùng được gộp; không phân trang (ngoại lệ (a) của DC-14); chỉ cho giá theo ngày, lời gọi có `Minutes` hoặc `EalType` bị từ chối. |
| EV-22 Bảng giá đổi | Phát | `PriceSet` (Day, Hour hoặc EAL), loại phòng, nhóm nguồn khách, khoảng ngày nhỏ nhất và lớn nhất của các ô đổi (trống với giá giờ và phụ phí) | Chưa có bên nhận ở giai đoạn 1; MOD-16 đăng ký thêm (chỉ khi `PriceSet` là Day) | Ghi `EventOutbox` cùng giao dịch ghi; Sao chép giá phát một EV-22; đổi `TicketPriceHourSetting` phát EV-22 `PriceSet` Hour (BR-M04-008). |
| VW-07 Cấu hình khách sạn | Tiêu thụ | Loại phòng đang Sử dụng; danh sách khách sạn; `Hotel.MinutesBlock` (phút ân hạn, 0 đến 60, mặc định 10) | MOD-02 | Không lưu bản sao `MinutesBlock` (BR-M04-084). |
| VW-09 Khách và đối tác, nhóm (a) | Tiêu thụ | `PartnerGroup`: `Id`, `Name`, trạng thái, `HotelId` | MOD-03 | Truy vấn kèm `HotelId` của khách sạn đang chọn; không xin cột của `Customer` (BR-M04-083). |
| CF-18 Tham số giá giờ | Làm chủ | `HourTierMode`, `HourToDayAfterHours` ở `TicketPriceHourSetting` | MOD-04 (đọc khi tra giá) | Sửa bằng `M04-F02-SETTING_EDIT`. |
| INV-21, INV-37, INV-05, INV-10, INV-16, DC-01, DC-11, DC-12, DC-14, EP-05, CR-13, CR-14 | Bảo đảm hoặc áp dụng | `AuditLog` mọi lần đổi giá; nhóm nguồn khách cùng khách sạn; `Name` tiêu đề duy nhất; ngày do bên gọi truyền; VND nguyên đồng; đếm tham chiếu trước khi xoá; `RatePlanId` trống được; `M04-F01-COPY_PRICE` và `M04-F02-SETTING_EDIT` khai `inherit_from`; `IsNET` trống nghĩa là theo dịch vụ | Nền tảng, core, MOD-06, MOD-08 | `RatePlanId` khác trống bị từ chối ở giai đoạn 1 (BR-M04-013). Hợp đồng mục 8, mục 9. |

## 5. Màn hình và thành phần giao diện

Mọi chức năng yêu cầu chọn một khách sạn khi vào và không đổi trong chức năng (D13).

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M04-F01 Giá theo ngày | Lưới giá theo ngày | Ô Từ ngày, Đến ngày (mặc định ngày hiện tại UTC+7), ô chọn nhiều Loại phòng (Chọn tất cả, Bỏ tất cả), ô chọn Nhóm nguồn khách (nhãn "(chưa có giá)"), nút Tìm kiếm; bảy ô tick thứ (mặc định tick cả bảy); ô Giá áp dụng chung và Giá riêng từng loại phòng; nút Lưu tạm, Áp dụng, Xoá giá, Sao chép giá | Tìm kiếm cần Từ ngày, Đến ngày, ít nhất một loại phòng, đúng một nhóm; Áp dụng chỉ bấm được sau Lưu tạm thành công; đổi ô chọn sau Tìm kiếm thì xoá lưới và khoá Lưu tạm, Áp dụng, Xoá giá tới lần Tìm kiếm kế (BR-M04-093) | Lưu tạm chỉ tính trên màn hình, tính lại từ giá lúc Tìm kiếm, không cộng dồn; ô đổi được đánh dấu; cảnh báo mềm giá bất thường và nhóm chưa có giá (BR-M04-065, BR-M04-091). Hộp thoại xác nhận trước Áp dụng và Xoá giá. |
| M04-F01 Sao chép giá | Hộp thoại Sao chép giá | Chép từ nhóm, Từ ngày nguồn, Đến ngày nguồn, Chép đến nhóm, Từ ngày đích, loại phòng, kiểu và hướng điều chỉnh, giá trị, chế độ ghi đè, nút Xem trước, nút Áp dụng sao chép, bảng xem trước phân trang | Áp dụng sao chép chỉ bấm được sau Xem trước không còn ô lỗi và còn ô cần ghi; đổi một tham số thì xoá bảng và khoá lại | Hộp thoại xác nhận nêu số ô tạo mới, cập nhật và giá mới chỉ áp cho đơn tạo sau. |
| M04-F02 Giá theo giờ | Danh sách tiêu đề, hộp thoại tiêu đề kèm bảng mốc, khối Tham số giá giờ | Bộ lọc Loại phòng, Nhóm nguồn khách, Hoạt động; ô tìm; công tắc Hoạt động; bảng mốc có nút + Thêm mốc, Sửa, Huỷ, Xoá, Tải lại; khối `HourTierMode` và `HourToDayAfterHours`, nút Lưu tham số | Thêm mới: công tắc Hoạt động tắt và khoá; công tắc khoá khi tiêu đề chưa có mốc; Loại phòng và Nhóm nguồn khách khoá khi sửa; nút Xoá khoá khi còn mốc | Dòng mốc chèn lên đầu bảng, nhập tại chỗ, không mở hộp thoại riêng; bảng sắp theo `Hour` tăng dần sau khi lưu; số dòng mỗi trang 20 đến 100; cảnh báo mềm thiếu mốc (BR-M04-080) và thiếu ô giá ngày (BR-M04-087). |
| M04-F03 Phụ phí đến sớm và về muộn | Như giá theo giờ | Bảng mốc có cột `Type` (đến sớm, về muộn) | Như giá theo giờ | Cảnh báo mềm thiếu mốc theo `HourTierMode` (BR-M04-094). |

## 6. Danh sách story

Mã `ST-M04-F00-kk` là story phần chung của module (`01_quy-tac-chung.md`, `05_du-lieu.md`). Không có story cỡ XL; thuật toán VW-08 giá giờ đã được tách thành hai story vì dự kiến vượt vài ngày.

| Mã story | Tiêu đề | Loại | Phụ thuộc | Kích cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M04-F00-01 | Kiểm `HotelId`, loại phòng và nhóm nguồn khách cùng khách sạn ở mọi lệnh và VW-08 | lệnh | MOD-02 (VW-07); MOD-03 (VW-09 nhóm a) | M | BR-M04-001, BR-M04-002, BR-M04-013, BR-M04-077, BR-M04-083; AC-M04-001, AC-M04-013, AC-M04-089, AC-M04-090, AC-M04-097, AC-M04-112, AC-M04-113 | Chỉ đọc nhóm (a) của VW-09; sai khách sạn là từ chối, không ghi. |
| ST-M04-F00-02 | Kiểm giá hợp lệ và bảng thông điệp lỗi theo trường | lệnh | ST-M04-F00-01 | S | BR-M04-005, BR-M04-090; AC-M04-005, AC-M04-110, AC-M04-111 | Giá nguyên đồng, từ 0 đến 9,999,999,999,999; giao diện và máy chủ trả cùng chữ. |
| ST-M04-F00-03 | `AuditLog` và EV-22 trong cùng giao dịch ghi | sự kiện | ST-M04-F00-01; adapter core | M | BR-M04-008, BR-M04-009, BR-M04-057; AC-M04-008, AC-M04-059 đến AC-M04-062, AC-M04-068, AC-M04-114, AC-M04-115 | Một dòng `AuditLog` cho mỗi trường nghiệp vụ đổi; lệnh bị từ chối thì không có `AuditLog` và không có EV-22. |
| ST-M04-F00-04 | Đăng ký 22 mã hành động; `inherit_from` của `COPY_PRICE` và `SETTING_EDIT` | lệnh | Adapter core | S | BR-M04-058; CR-13 | `M04-F01-STAGE` không phải hành động ghi, không kiểm quyền ở máy chủ. |
| ST-M04-F00-05 | Đếm tham chiếu DC-12 trước mỗi lần xoá thật (ô giá, tiêu đề, mốc), theo lô tối đa 100 mã | lệnh | DC-12 | S | BR-M04-072; AC-M04-079, AC-M04-080, AC-M04-081, AC-M04-117 | Một ô còn tham chiếu thì từ chối cả lệnh xoá nhiều ô. |
| ST-M04-F00-06 | Bộ cảnh báo mềm giá bất thường (ngưỡng 50,000,000, lớn hơn 3 lần, đảo thứ tự mốc) | giao diện | ST-M04-F00-02 | S | BR-M04-091; AC-M04-111 | Cảnh báo ở giao diện, không chặn ở máy chủ; ngưỡng cố định (OQ-M04-021 mở). |
| ST-M04-F01-01 | Bảng `TicketPriceForDay` và ràng buộc duy nhất của một ô | dữ liệu | ST-M04-F00-01 | S | BR-M04-017, BR-M04-066; AC-M04-017, AC-M04-071, AC-M04-072, AC-M04-087, AC-M04-088, AC-M04-107 | Ghi `IsNET` true; dữ liệu cũ trống hoặc false giữ nguyên. |
| ST-M04-F01-02 | Truy vấn lưới giá: Tìm kiếm tối đa 92 ngày, chỉ đọc | khung nhìn | ST-M04-F01-01 | M | BR-M04-018, BR-M04-019, BR-M04-025, BR-M04-065; AC-M04-018, AC-M04-019, AC-M04-027, AC-M04-070, AC-M04-083, AC-M04-106 | Ô trống không tạo bản ghi; nhãn "(chưa có giá)" tính lại sau mỗi lần ghi. |
| ST-M04-F01-03 | Logic Lưu tạm trên màn hình: giá chung, giá riêng, thứ trong tuần, đánh dấu ô đổi | giao diện | ST-M04-F01-02 | M | BR-M04-020 đến BR-M04-022; AC-M04-020, AC-M04-021, AC-M04-022, AC-M04-087, AC-M04-095, AC-M04-106 | Tính lại từ giá lúc Tìm kiếm, không cộng dồn với lần Lưu tạm trước. |
| ST-M04-F01-04 | Lệnh Áp dụng: so `SearchedPrice` và ghi trong cùng giao dịch, tất cả hoặc không | lệnh | ST-M04-F01-02, ST-M04-F00-03 | L | BR-M04-023, BR-M04-082, BR-M04-093; AC-M04-023 đến AC-M04-025, AC-M04-096, AC-M04-106, AC-M04-107, AC-M04-111 | Cập nhật có điều kiện theo giá lúc Tìm kiếm; ô chưa có bản ghi tạo mới với chốt duy nhất; hai GM Áp dụng đồng thời. |
| ST-M04-F01-05 | Lệnh Xoá giá nhiều ô theo ngữ cảnh lần Tìm kiếm | lệnh | ST-M04-F01-02, ST-M04-F00-05 | M | BR-M04-024, BR-M04-072, BR-M04-093; AC-M04-026, AC-M04-060, AC-M04-079, AC-M04-106, AC-M04-117 | Chỉ ô đang có giá khớp thứ đã tick; OQ-M04-006. |
| ST-M04-F01-06 | Sao chép giá: Xem trước, `PreviewStatus`, `PreviewDigest`, phân trang | lệnh | ST-M04-F01-02 | L | BR-M04-059 đến BR-M04-064, BR-M04-092; AC-M04-064 đến AC-M04-069, AC-M04-088, AC-M04-108, AC-M04-109 | Thứ tự xét trạng thái: nguồn trống, đích đã có giá, giá âm hoặc vượt trần, không đổi, tạo mới hoặc cập nhật. |
| ST-M04-F01-07 | Sao chép giá: Áp dụng, tính lại, so `PreviewDigest`, ghi một giao dịch, một EV-22 | lệnh | ST-M04-F01-06, ST-M04-F00-03 | L | BR-M04-059, BR-M04-064; AC-M04-064, AC-M04-068, AC-M04-108 | Một ô đổi trạng thái giữa Xem trước và Áp dụng thì từ chối, không ghi. |
| ST-M04-F01-08 | VW-08 giá theo ngày (một ngày): kiểm `HotelId`, `RatePlanId` trống, trả `Price`, `IsNET`, `THIEU_GIA` | khung nhìn | ST-M04-F01-01 | M | BR-M04-011 đến BR-M04-014, BR-M04-026; AC-M04-004, AC-M04-011, AC-M04-012, AC-M04-014, AC-M04-028, AC-M04-071 | Không bao giờ thay bằng giá của nhóm, loại phòng hay ngày khác (BR-M04-004). Giá 0 là giá thật, khác thiếu giá. |
| ST-M04-F01-09 | VW-08 dạng khoảng ngày cho MOD-16 | khung nhìn | ST-M04-F01-08 | M | BR-M04-073 đến BR-M04-076; AC-M04-082 đến AC-M04-086 | Tối đa 720 ngày, từ chối cả lời gọi chứ không cắt; mỗi cặp một dòng kể cả thiếu giá. |
| ST-M04-F01-10 | Màn lưới giá theo ngày | giao diện | ST-M04-F01-03 đến ST-M04-F01-05 | L | `04_F01_gia-theo-ngay.md`; BR-M04-093 | Khoá ba nút khi ô chọn đổi sau Tìm kiếm. |
| ST-M04-F01-11 | Hộp thoại Sao chép giá và bảng xem trước | giao diện | ST-M04-F01-06, ST-M04-F01-07 | M | BR-M04-060, BR-M04-064; LF-M04-10 | Đổi tham số thì xoá bảng và khoá Áp dụng. |
| ST-M04-F01-12 | Kiểm thử Giá theo ngày | kiểm thử | ST-M04-F01-02 đến ST-M04-F01-09 | L | AC-M04-017 đến AC-M04-028, AC-M04-060, AC-M04-064 đến AC-M04-072, AC-M04-079, AC-M04-082 đến AC-M04-088, AC-M04-095, AC-M04-096, AC-M04-106 đến AC-M04-109, AC-M04-117 | 37 AC. |
| ST-M04-F02-01 | Bảng `TicketPriceForHour`, `TicketPriceForHourItem`, `TicketPriceHourSetting` và ràng buộc | dữ liệu | ST-M04-F00-01 | M | BR-M04-027, BR-M04-028, BR-M04-031, BR-M04-038, BR-M04-068, BR-M04-086; AC-M04-029, AC-M04-030, AC-M04-031, AC-M04-040, AC-M04-073, AC-M04-101 | Chỉ mục duy nhất có điều kiện cho tiêu đề bật; mốc không `HotelId`, không AUD4. |
| ST-M04-F02-02 | Lệnh tiêu đề giá giờ: `Name` duy nhất, khoá cặp, `IsActive` luôn false khi thêm, bật tự tắt tiêu đề cũ trong cùng giao dịch | lệnh | ST-M04-F02-01, ST-M04-F00-03 | L | BR-M04-027 đến BR-M04-032, BR-M04-036, BR-M04-085, BR-M04-086; AC-M04-029 đến AC-M04-034, AC-M04-038, AC-M04-093, AC-M04-099, AC-M04-101 | Hai GM bật hai tiêu đề của một bộ ba cùng lúc: một thành công, một bị huỷ toàn bộ (AC-M04-101). |
| ST-M04-F02-03 | Lệnh mốc giờ: `Hour` 0 đến 24 duy nhất, đủ bảy giá, `IsNET` true, xoá mốc | lệnh | ST-M04-F02-02, ST-M04-F00-05 | M | BR-M04-033 đến BR-M04-038, BR-M04-078; AC-M04-035 đến AC-M04-040, AC-M04-041, AC-M04-080, AC-M04-091 | Tiêu đề đang bật mà xoá hết mốc: theo cảnh báo mềm, không tự tắt (đề xuất kiểm lại với BR-M04-080). |
| ST-M04-F02-04 | Lệnh tham số giá giờ (`HourTierMode`, `HourToDayAfterHours`), `AuditLog`, EV-22 `PriceSet` Hour | lệnh | ST-M04-F02-01, ST-M04-F00-03 | S | BR-M04-068, BR-M04-087; AC-M04-073, AC-M04-074, AC-M04-105, AC-M04-110 | Không có nút xoá; chưa có dòng thì mặc định. |
| ST-M04-F02-05 | VW-08 giá giờ: số giờ tính từ `Minutes` trừ `MinutesBlock`, chọn mốc theo hai chế độ | khung nhìn | ST-M04-F02-03, ST-M04-F02-04; MOD-02 (`MinutesBlock`) | L | BR-M04-039, BR-M04-040, BR-M04-084; AC-M04-041, AC-M04-042, AC-M04-043, AC-M04-074, AC-M04-098, AC-M04-103 | Số phút tính nhỏ hơn 0 lấy 0; `ChargedHours` bằng phút tính chia 60 làm tròn lên; 0 phút tính thì chọn mốc `Hour` nhỏ nhất ở cả hai chế độ. |
| ST-M04-F02-06 | VW-08 giá giờ: vượt mốc cao nhất, `Notice`, chuyển sang giá ngày, `THIEU_MOC_GIO` | khung nhìn | ST-M04-F02-05, ST-M04-F01-08 | M | BR-M04-039, BR-M04-069; AC-M04-014, AC-M04-041, AC-M04-056, AC-M04-074, AC-M04-075, AC-M04-077, AC-M04-092, AC-M04-104, AC-M04-105, AC-M04-110 | Khi chuyển sang giá ngày thì `PriceBasis` là `Day` và `IsNET` là của ô giá ngày đã dùng. |
| ST-M04-F02-07 | Cảnh báo mềm thiếu mốc và thiếu ô giá ngày (giao diện) | giao diện | ST-M04-F02-02, ST-M04-F02-04 | S | BR-M04-080, BR-M04-087; AC-M04-093, AC-M04-105 | Không chặn lưu; lần tra thử kiểm có bảng giá giờ truyền `Minutes` bằng `MinutesBlock` cộng 1. |
| ST-M04-F02-08 | Màn giá theo giờ: danh sách, hộp thoại tiêu đề, bảng mốc nhập tại chỗ, khối tham số | giao diện | ST-M04-F02-02 đến ST-M04-F02-04 | L | LF-M04-06 đến LF-M04-09, LF-M04-11; BR-M04-070 | Dùng chung thành phần với giá phụ phí. |
| ST-M04-F02-09 | Kiểm thử Giá theo giờ | kiểm thử | ST-M04-F02-02 đến ST-M04-F02-07 | L | AC-M04-029 đến AC-M04-043, AC-M04-061, AC-M04-063, AC-M04-073 đến AC-M04-076, AC-M04-080, AC-M04-091, AC-M04-093, AC-M04-098, AC-M04-099, AC-M04-101, AC-M04-103, AC-M04-105, AC-M04-112, AC-M04-114 | 31 AC. |
| ST-M04-F03-01 | Bảng `TicketPriceEALCheckIn`, `TicketPriceEALCheckInItem` và ràng buộc | dữ liệu | ST-M04-F00-01 | S | BR-M04-041, BR-M04-042, BR-M04-045, BR-M04-053, BR-M04-089; AC-M04-044, AC-M04-045, AC-M04-048, AC-M04-100, AC-M04-102 | Khoá duy nhất mốc gồm `Type`. |
| ST-M04-F03-02 | Lệnh tiêu đề và mốc phụ phí (Type 0 và 1, `Hour` 0 đến 24, bảy giá, `IsNET` true) | lệnh | ST-M04-F03-01, ST-M04-F00-03 | L | BR-M04-041 đến BR-M04-052, BR-M04-079, BR-M04-088; AC-M04-044 đến AC-M04-053, AC-M04-062, AC-M04-081, AC-M04-100, AC-M04-102 | Xoá tiêu đề chỉ khi không còn mốc ở cả hai `Type`. |
| ST-M04-F03-03 | VW-08 phụ phí: `Minutes` lệch, trừ `MinutesBlock`, mốc theo `HourTierMode`, từ chối số giờ tính 0, không chuyển giá ngày | khung nhìn | ST-M04-F03-02, ST-M04-F02-04 | L | BR-M04-054 đến BR-M04-056, BR-M04-084; AC-M04-056, AC-M04-057, AC-M04-058, AC-M04-077, AC-M04-092, AC-M04-104 | MOD-08 chỉ gọi khi `Minutes` lớn hơn `MinutesBlock`; số giờ tính 0 là đầu vào sai và bị từ chối, khác giá giờ. |
| ST-M04-F03-04 | Cảnh báo mềm thiếu mốc theo `HourTierMode` | giao diện | ST-M04-F03-02 | S | BR-M04-094; AC-M04-116 | Không chặn lưu. |
| ST-M04-F03-05 | Màn phụ phí đến sớm và về muộn | giao diện | ST-M04-F03-02, ST-M04-F03-04 | M | BR-M04-071, BR-M04-081; `04_F03_phu-phi-den-som-va-ve-muon.md` | Tái dùng thành phần của màn giá theo giờ. |
| ST-M04-F03-06 | Kiểm thử Phụ phí | kiểm thử | ST-M04-F03-02, ST-M04-F03-03 | M | AC-M04-044 đến AC-M04-058, AC-M04-062, AC-M04-077, AC-M04-078, AC-M04-081, AC-M04-092, AC-M04-094, AC-M04-100, AC-M04-102, AC-M04-104, AC-M04-113, AC-M04-115, AC-M04-116 | 27 AC. |

## 7. Nhóm kiểm thử khó phải có

| Nhóm | Tình huống và ví dụ số | Dải AC | Lý do khó |
|---|---|---|---|
| Áp dụng giá đồng thời | Hai GM cùng mở lưới nhóm "Khách lẻ", loại phòng "Deluxe": ô 2026-11-16 đang 500,000, ô 2026-11-17 chưa có bản ghi; cả hai cùng Lưu tạm 600,000 cho hai ngày và xác nhận Áp dụng: một lệnh thành công, lệnh còn lại bị từ chối "Giá của một số ô đã đổi sau lúc tìm kiếm", không ghi ô nào, không `AuditLog`, không EV-22 | AC-M04-096, AC-M04-107 | Cần cập nhật có điều kiện và chốt duy nhất cho ô chưa có bản ghi; so và ghi trong cùng giao dịch. |
| Bật hai tiêu đề cùng bộ ba | Khách sạn A có T1 đang bật cho ("Deluxe", "Khách lẻ"), T2 và T3 đang tắt, mỗi cái một mốc; hai GM bật T2 và T3 cùng lúc: một giao dịch thành công (T1 tắt, một tiêu đề bật), giao dịch kia bị huỷ toàn bộ; sau đó vẫn đúng một tiêu đề bật. Tương tự cho phụ phí | AC-M04-093, AC-M04-099, AC-M04-100, AC-M04-101, AC-M04-102 | Ràng buộc duy nhất có điều kiện là chốt cuối; kiểm thử giả lập hai giao dịch xen nhau. |
| Chọn mốc giờ | Phút ân hạn 10: `Minutes` 70 (từ 70 phút 59 giây) thì phút tính 60, `ChargedHours` 1; `Minutes` 10 thì `ChargedHours` 0 và lấy mốc `Hour` nhỏ nhất; lần tra thử có bảng giá giờ truyền `Minutes` bằng `MinutesBlock` cộng 1. Chế độ 0 chọn mốc `Hour` nhỏ nhất không nhỏ hơn số giờ tính; chế độ 1 chọn mốc lớn nhất không vượt quá; thứ trong tuần lấy theo ngày bên gọi truyền | AC-M04-041, AC-M04-042, AC-M04-043, AC-M04-098, AC-M04-103 | Hai chế độ, làm tròn lên, trừ ân hạn, giá riêng bảy thứ; sai một giờ là sai tiền khách. |
| Vượt mốc cao nhất và chuyển sang giá ngày | Mốc cao nhất 12 giờ: số giờ tính 14 mà `HourToDayAfterHours` trống thì trả giá mốc 12 kèm `Notice` `VUOT_MOC_CAO_NHAT`; `HourToDayAfterHours` bằng 5 và số giờ tính 17 (hiệu 5 không nhỏ hơn 5) thì trả giá ô giá ngày với `PriceBasis` `Day`, `IsNET` của ô giá ngày; hiệu nhỏ hơn 5 thì như trống; tiêu đề bật không có mốc thì `THIEU_MOC_GIO`; ô giá ngày thiếu thì `THIEU_GIA` | AC-M04-014, AC-M04-041, AC-M04-056, AC-M04-074, AC-M04-075, AC-M04-077, AC-M04-092, AC-M04-104, AC-M04-105, AC-M04-110 | Nhánh quyết định nhiều tầng; ví dụ số suy ra từ BR-M04-069, kiểm lại với bộ AC khi viết test. |
| Phụ phí đến sớm và về muộn | `Minutes` lệch bằng phút thực trừ giờ chuẩn; trừ `MinutesBlock`; số giờ tính 0 bị từ chối (không trả mốc nhỏ nhất); không chuyển sang giá ngày; chỉ xét mốc cùng `Type` | AC-M04-056, AC-M04-057, AC-M04-058, AC-M04-062, AC-M04-077, AC-M04-078, AC-M04-081, AC-M04-092 | Khác giá giờ ở số giờ tính 0 và không có giá ngày thay thế. |
| Sao chép giá | Giá nguồn 1,000,000 cộng 10 phần trăm thành 1,100,000; trừ 1,200,000 đồng thành âm 200,000 là `LOI_GIA_AM` và khoá Áp dụng; ô nguồn trống `BO_QUA_NGUON_TRONG` (không phải ô lỗi); ghi đè một ô đã có giá bằng đúng giá mới là `BO_QUA_KHONG_DOI`; một ô đổi trạng thái giữa Xem trước và Áp dụng thì `PreviewDigest` lệch và lệnh bị từ chối. Làm tròn nửa lên | AC-M04-064 đến AC-M04-069, AC-M04-088, AC-M04-108, AC-M04-109 | Thứ tự xét `PreviewStatus` cố định; mã băm trên toàn bảng mọi trang; ví dụ số suy ra từ BR-M04-062, BR-M04-063. |
| VW-08 khoảng ngày | 720 ngày tính cả hai đầu là hợp lệ, 721 bị từ chối cả lời gọi; hai loại phòng nhân 3 ngày ra đúng 6 dòng kể cả ngày thiếu giá (`THIEU_GIA`); mã loại phòng trùng gộp; `RoomTypeId` của khách sạn khác bị từ chối; giá 0 vẫn là `Price` | AC-M04-082 đến AC-M04-086 | Kết quả từng dòng phải bằng lời gọi một ngày tương ứng. |
| Cảnh báo mềm và `AuditLog` | Giá nhập đúng 50,000,000 không cảnh báo, lớn hơn thì cảnh báo; giá mới lớn hơn 3 lần giá cũ cảnh báo, đúng 3 lần không; mọi lần ghi có `AuditLog` mỗi trường đổi và lệnh bị từ chối không có | AC-M04-008, AC-M04-059 đến AC-M04-062, AC-M04-068, AC-M04-111, AC-M04-114, AC-M04-115 | Cảnh báo chỉ ở giao diện, không đổi kết quả ghi (BR-M04-091). |
| Xoá có kiểm tham chiếu | Xoá giá nhiều ô: một ô còn tham chiếu thì cả lệnh bị từ chối, không xoá ô nào; xoá tiêu đề còn 2 mốc bị chặn "Không thể xoá vì còn 2 mốc giờ"; DC-12 gọi theo lô 100 mã | AC-M04-038, AC-M04-079, AC-M04-080, AC-M04-081, AC-M04-117 | Kiểm theo lô và tất cả hoặc không. |

## 8. Điểm mở chặn việc cài và giả định tạm

OQ còn mở ảnh hưởng thiết kế (mặc định là đề xuất của chính SRS, đã áp dụng ở bản kế hoạch này):

| Mã | Điều chưa chốt | Mặc định đề xuất dùng khi cài | Ảnh hưởng |
|---|---|---|---|
| OQ-M04-001 | Khoảng giá hợp lệ | Chặn giá âm; số nguyên đồng; trần 9,999,999,999,999; giá 0 hợp lệ kèm cảnh báo mềm và không bị coi là thiếu giá | ST-M04-F00-02 và mọi bảng giá. |
| OQ-M04-002 | Tiêu đề gắn nhóm nguồn khách thế nào | Nhóm bắt buộc khi tạo; khoá cùng loại phòng sau lần lưu đầu; tối đa một tiêu đề bật cho mỗi bộ ba; tiêu đề mới luôn tắt | Lược đồ và ST-M04-F02-02, ST-M04-F03-02. |
| OQ-M04-004 | Thứ trong tuần khi thuê giờ vắt qua nửa đêm | Dùng ngày hệ thống lúc ghi tiền do MOD-08 truyền vào (DC-01) | Chỉ ở bên gọi; MOD-04 không đọc VW-01. |
| OQ-M04-005 | Giá có hiệu lực theo khoảng thời gian | Không ở giai đoạn 1 | Không có story. |
| OQ-M04-006 | Xoá giá ô giá ngày | Tìm kiếm chỉ đọc; thêm nút Xoá giá đưa ô về chưa có giá; giá 0 là giá thật | ST-M04-F01-05. |
| OQ-M04-007 | Xoá tiêu đề còn mốc | Chặn, người dùng xoá hết mốc trước | ST-M04-F02-02. |
| OQ-M04-009 | Bảng mốc có cột audit và `HotelId` không | Không (theo từ điển dữ liệu); `AuditLog` ghi dấu vết; khách sạn lấy qua tiêu đề cha | Lược đồ hai bảng mốc. |
| OQ-M04-015 | Chi tiết Sao chép giá | Bỏ qua ô đích đã có giá, có lựa chọn ghi đè; khoảng nguồn tối đa 92 ngày; phân trang bảng xem trước; làm tròn nửa lên; ô nguồn trống bỏ qua; ô đích ghi `IsNET` true; tính lại ở máy chủ khi xác nhận | ST-M04-F01-06, ST-M04-F01-07. |
| OQ-M04-018 | VW-08 khoảng ngày | Tính cả hai đầu; đúng 720 ngày hợp lệ; ngày thiếu giá vẫn có dòng `THIEU_GIA`; vượt 720 từ chối cả lời gọi | ST-M04-F01-09. |
| OQ-M04-019 | Số giờ tính 0 của giá giờ chọn mốc nhỏ nhất | Giữ: GM muốn miễn phí thời gian ân hạn thì thêm mốc `Hour` 0 giá 0; phụ phí không áp quy tắc này | ST-M04-F02-05, ST-M04-F03-03. |
| OQ-M04-021 | Ngưỡng cảnh báo giá bất thường theo khách sạn | Giữ hằng 50,000,000; MOD-02 chưa có tham số (OQ-M02-054 mở) | ST-M04-F00-06. |

Giả định tạm của kế hoạch (SRS chưa nói rõ):

| Giả định | Nội dung | Cách xử lý |
|---|---|---|
| Không có `RequestId` cho lệnh giá | Hợp đồng DC-08 nói mọi lệnh CMD mang `RequestId`, nhưng các lệnh ghi giá của MOD-04 không phải CMD của hợp đồng và SRS không nêu `RequestId` | Chống ghi lặp bằng kiểm `SearchedPrice` (Áp dụng), ràng buộc duy nhất và `PreviewDigest` (Sao chép giá); hỏi người duyệt nếu muốn thêm. |
| Đổi `Type` của mốc phụ phí | SRS không nêu có cho đổi `Type` khi sửa mốc | Không cho đổi `Type` sau khi tạo; muốn đổi thì xoá và thêm mốc mới (đề xuất). |
| Tiêu đề đang bật bị xoá hết mốc | BR-M04-085 chỉ cho bật khi có mốc; SRS không nói xoá mốc cuối của tiêu đề đang bật | Cho xoá (BR-M04-037 không chặn) và hiện cảnh báo thiếu mốc ở lần tra giá `THIEU_MOC_GIO`; hỏi người duyệt. |
| Phụ thuộc khung nhìn VW-08 khi MOD-06 chưa có | MOD-06 và MOD-08 làm sau MOD-04 | Kiểm thử VW-08 bằng bên gọi giả; không đợi module sau. |

Điểm SRS cần người duyệt xem (kế hoạch không sửa SRS):

- `00_danh-sach-module.md` mục 3 ghi MOD-04 có "11 luồng chuẩn" trong khi `01_quy-tac-chung.md` của module định nghĩa LF-M04-01 đến LF-M04-12 (12 luồng).
- Tên bảng `TicketPriceEALCheckIn` chứa cả phụ phí về muộn (`Type` 1), dễ gây hiểu nhầm; không đổi để giữ tương thích với tên cũ.
- BR-M04-073 ghi dạng khoảng ngày "xây và nghiệm thu ở giai đoạn 1" dù người dùng là MOD-16 của giai đoạn 2; kế hoạch xếp story này vào đợt 2 cùng module.

Phần chưa đọc: toàn văn từng điều khoản dài của BR-M04-012 đến BR-M04-014, BR-M04-039, BR-M04-054, BR-M04-059, BR-M04-080, BR-M04-087, BR-M04-091 (đọc phần đầu); các AC chỉ đọc theo mã và theo cột quy tắc liên quan, không đọc từng ví dụ số (ví dụ số ở mục 7 phần suy ra từ BR đã ghi rõ); `09_truy-vet.md`, `10_kiem-tra.md`; hợp đồng đọc mục 2, 3.1 và các mã VW-08, EV-22 tra bằng Grep.

## 9. Thứ tự cài đề xuất trong module

| Bước | Story hoặc nhóm story | Ghi chú |
|---|---|---|
| 1 | ST-M04-F00-01, ST-M04-F00-02, ST-M04-F00-04, ST-M04-F01-01 | Kiểm khách sạn, miền giá, mã hành động, bảng giá theo ngày. |
| 2 | ST-M04-F00-03, ST-M04-F00-05 | `AuditLog`, EV-22 và đếm tham chiếu dùng cho mọi lệnh ghi. |
| 3 | ST-M04-F01-08 | VW-08 giá theo ngày: MOD-06 cần ngay khi vào đợt 3. |
| 4 | ST-M04-F01-02 đến ST-M04-F01-05 | Lưới giá: Tìm kiếm, Lưu tạm, Áp dụng, Xoá giá. |
| 5 | ST-M04-F01-06, ST-M04-F01-07, ST-M04-F01-09 | Sao chép giá và VW-08 khoảng ngày. |
| 6 | ST-M04-F02-01 đến ST-M04-F02-04 | Bảng, tiêu đề, mốc và tham số giá giờ. |
| 7 | ST-M04-F02-05, ST-M04-F02-06 | VW-08 giá giờ: MOD-08 cần khi tính tiền giờ. |
| 8 | ST-M04-F03-01 đến ST-M04-F03-03 | Phụ phí và VW-08 phụ phí. |
| 9 | ST-M04-F00-06 và mọi story giao diện | Cảnh báo mềm và ba màn hình. |
| 10 | Mọi story kiểm thử | Chạy nhóm khó ở mục 7; đo lại VW-08 với MOD-06 và MOD-08 khi hai module này có mặt ở đợt 3. |
