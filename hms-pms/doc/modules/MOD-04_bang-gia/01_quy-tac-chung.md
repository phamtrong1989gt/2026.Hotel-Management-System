---
part_of: MOD-04
file: 01_quy-tac-chung.md
kind: rules
read_first: 00_index.md
---
## 3. Quy tắc nghiệp vụ chung

Các quy tắc dưới đây áp dụng cho cả ba chức năng. Nội dung đầy đủ chỉ nằm ở bảng này; mỗi khối chức năng liệt kê mã quy tắc áp dụng. Quy tắc riêng của từng chức năng nằm ở khối `Quy tắc áp dụng` của chức năng đó. Khung nhìn tra giá VW-08 mô tả ở BR-M04-011, BR-M04-012, BR-M04-013, BR-M04-014 và luồng LF-M04-01; dạng khoảng ngày của VW-08 (từ bản 0.6) mô tả ở BR-M04-073, BR-M04-074, BR-M04-075, BR-M04-076 (trong chức năng M04-F01) và luồng LF-M04-12.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M04-001 | PHẢI | Mọi bản ghi giá có cột `HotelId` (ô giá ngày, tiêu đề giá giờ, tiêu đề phụ phí, dòng tham số giá giờ) mang `HotelId` của khách sạn mà người dùng đã chọn khi vào chức năng; hai bảng mốc giờ không có `HotelId`, khách sạn của mốc là khách sạn của tiêu đề cha (BR-M04-038, BR-M04-053); `HotelId` KHÔNG đổi sau khi tạo và người dùng không đổi khách sạn trong chức năng. Máy chủ đối chiếu `HotelId` của lệnh với `HotelId` của bản ghi (với mốc giờ thì đối chiếu qua tiêu đề cha); sai thì từ chối, không ghi. | D13; INV-05; DC-02; M15 test 4 |
| BR-M04-002 | PHẢI | `RoomTypeId` và `PartnerGroupId` là hai trường bắt buộc của mọi ô giá ngày và mọi tiêu đề giá giờ, phụ phí. `RoomTypeId` PHẢI thuộc cùng `HotelId` với bản ghi (INV-16); máy chủ từ chối khi khác. `PartnerGroupId` PHẢI là nhóm nguồn khách của MOD-03 có cùng `HotelId` với bản ghi (BR-M04-077, INV-37). Danh sách chọn loại phòng và nhóm nguồn khách khi tạo mới chỉ hiện bản ghi của khách sạn đang chọn và đang Sử dụng; giá đã lưu của loại phòng hoặc nhóm đã Ngừng sử dụng giữ nguyên và vẫn tra được qua VW-08. | `04_BangGia/00_TongQuan.md` mục 1; DB Phần B.3; DB Phần C Nguyên tắc 1; INV-16; INV-37; D75 |
| BR-M04-003 | PHẢI | Giá theo ngày, giá theo giờ, phụ phí đến sớm và về muộn là ba bộ giá độc lập, mỗi bộ có bảng riêng. Ghi bộ này KHÔNG làm đổi bộ kia. Cả ba cùng áp theo cặp (`RoomTypeId`, `PartnerGroupId`). | `04_BangGia/00_TongQuan.md` mục 1 |
| BR-M04-004 | KHÔNG ĐƯỢC | Khi thiếu giá, hệ thống KHÔNG ĐƯỢC thay bằng giá của nhóm nguồn khách khác, loại phòng khác, ngày khác hoặc bộ giá khác; chỉ trả lý do thiếu giá. Ngoại lệ duy nhất do tham số khách sạn đặt: giá thuê giờ chuyển sang giá ngày của đúng loại phòng, nhóm nguồn khách và ngày đang tra khi số giờ tính vượt mốc cao nhất đủ số giờ của CF-18 (BR-M04-069); khi đó thiếu ô giá ngày thì vẫn trả `THIEU_GIA`. Sao chép giá (M04-F01-COPY_PRICE) tạo ô giá thật của nhóm đích trước khi tra; VW-08 KHÔNG đọc ô của nhóm nguồn khi tra cho nhóm đích. | GAP-02; `01_GiaTheoNgay.md` BP-06; CF-18; D34; 0.4.0 |
| BR-M04-005 | PHẢI | Mọi trường giá (`Price`, `PriceMonday`, `PriceTuesday`, `PriceWednesday`, `PriceThursday`, `PriceFriday`, `PriceSaturday`, `PriceSunday`) PHẢI là số nguyên đồng VND (DC-11) từ 0 đến 9999999999999. Giá âm, có phần thập phân, không phải số hoặc lớn hơn 9999999999999 bị từ chối với lỗi dưới trường giá, chữ thông điệp theo BR-M04-090. Giá 0 lưu được và hiện cảnh báo mềm "Giá bằng 0"; giá bất thường hơn (quá lớn, lệch nhiều so với giá hiện có) hiện cảnh báo mềm theo BR-M04-091. [CẦN XÁC NHẬN: OQ-M04-001] | `01_GiaTheoNgay.md` mục 5; `02_GiaTheoGio.md` mục 5; DC-11 |
| BR-M04-006 | KHÔNG ĐƯỢC | Sửa hoặc xoá giá KHÔNG ĐƯỢC làm đổi `ReservationRoomPrice` đã chốt và giao dịch đã ghi (DC-05, INV-01, INV-08). Giá mới chỉ ảnh hưởng đơn tạo, đêm được tính lại và lần ghi tiền sau thời điểm lưu. MOD-04 KHÔNG ghi dữ liệu của module khác. | DB Phần C Nguyên tắc 6; `01_GiaTheoNgay.md` mục 6; M9 mục 4 dòng 3 |
| BR-M04-007 | PHẢI | Giá không có hiệu lực theo khoảng thời gian: ô giá ngày đã gắn một ngày cụ thể; tiêu đề và mốc giờ không có ngày bắt đầu hay kết thúc; sửa giá là ghi đè lên giá hiện hành, giá cũ chỉ còn trong `AuditLog` (BR-M04-057); giá giờ và phụ phí được tra theo bảng hiện hành tại lúc ghi tiền. [CẦN XÁC NHẬN: OQ-M04-005] | `04_BangGia/00_TongQuan.md` mục 4; `02_GiaTheoGio.md` BP-07; INV-21; 0.4.0 |
| BR-M04-008 | PHẢI | Mỗi lần ghi thành công làm đổi dữ liệu giá (Áp dụng, Sao chép giá, Xoá giá, thêm, sửa, xoá tiêu đề, thêm, sửa, xoá mốc giờ, sửa tham số giá giờ) PHẢI phát sự kiện EV-22, ghi vào `EventOutbox` trong cùng giao dịch ghi (không đồng bộ, giao ít nhất một lần). Dữ liệu mang theo: phong bì DC-10; bộ giá đổi `PriceSet` (Day, Hour hoặc EAL); phạm vi giá đổi gồm loại phòng, nhóm nguồn khách, khoảng ngày (ngày nhỏ nhất và lớn nhất của các ô đổi, để trống với giá giờ và phụ phí). Sao chép giá phát một EV-22 mang loại phòng đã chọn, nhóm đích và khoảng ngày đích của các ô đã ghi. Sửa tham số giá giờ phát EV-22 với `PriceSet` Hour, loại phòng và nhóm nguồn khách để trống (mọi cặp của khách sạn), khoảng ngày để trống. Giai đoạn 1 chưa có bên nhận, sự kiện giữ làm điểm gắn (EP-04); từ giai đoạn 2 MOD-16 tự đăng ký nhận không đồng bộ, chỉ với `PriceSet` Day, MOD-04 không đổi hành vi và không biết bên nhận (CR-05). | EV-22; DC-10; CR-12; CR-05; OQ-M04-008 (đã đóng, hợp đồng 0.3.3) |
| BR-M04-009 | PHẢI | Mỗi thao tác thêm, sửa, xoá, Áp dụng, Sao chép giá, Xoá giá và sửa tham số giá giờ sinh nhật ký thao tác do core ghi; ngoài ra mỗi thay đổi dữ liệu giá ghi `AuditLog` theo BR-M04-057. | D14; INV-14; INV-21; 0.4.0 |
| BR-M04-010 | PHẢI | Khách sạn mới PHẢI có bảng giá trước khi chạy thật (XF-01 bước 8): ô giá ngày cho mọi cặp loại phòng và nhóm nguồn khách sẽ bán; với khách sạn bán theo giờ hoặc tính phụ phí thì có tiêu đề đang bật kèm mốc giờ cho từng cặp. MOD-04 không chặn việc thiếu bảng giá; việc chặn xảy ra tại nơi dùng giá theo GAP-02. Để nhập nhanh và để người dùng thấy chỗ còn thiếu, chức năng Giá theo ngày có Sao chép giá (BR-M04-059) và cảnh báo "nhóm nguồn khách chưa có giá" (BR-M04-065); hai tiện ích này KHÔNG thay việc kiểm đủ giá của nơi dùng giá. | `M16_OnboardingHotelMoi.md` bảng 15 bước dòng 11; XF-01; GAP-02; D34; 0.4.0 |
| BR-M04-011 | PHẢI | VW-08 (`GetPrice`) là cách duy nhất module khác đọc bảng giá và là khung nhìn chỉ đọc: một lần tra KHÔNG tạo, sửa hay xoá bản ghi nào. | VW-08; BP-06; BP-07; BP-08 |
| BR-M04-012 | PHẢI | Đầu vào của VW-08: `HotelId`, `RoomTypeId`, `PartnerGroupId`, ngày, `RentalType` (Day 0 hoặc Hour 1; bắt buộc khi `EalType` trống, và bị bỏ qua khi `EalType` có giá trị vì tra phụ phí không phân biệt cách thuê), `RatePlanId` (trống được; giai đoạn 1 từ chối giá trị khác trống). Ngày là ngày của đêm khi tra giá theo ngày; là ngày hệ thống lúc ghi tiền khi tra giá giờ hoặc phụ phí (DC-01). Với giá giờ hoặc phụ phí thêm `Minutes` (số phút thực tế, số nguyên không âm; bên gọi đổi số giây thực tế sang phút bằng cách cắt giây, tức làm tròn xuống, nên 70 phút 59 giây là `Minutes` 70, vì làm tròn lên theo giờ nằm ở bước tính số giờ của MOD-04; hợp đồng VW-08, D91; MOD-04 không nhận giây) và `EalType` (0 đến sớm, 1 về muộn); `EalType` trống nghĩa là tra giá phòng theo `RentalType`. Thiếu hoặc sai đầu vào thì từ chối lời gọi. Từ bản 0.6 VW-08 có thêm dạng khoảng ngày cho `RentalType` Day (BR-M04-073, BR-M04-074, BR-M04-075, BR-M04-076); dạng một ngày mô tả ở đây giữ nguyên. | VW-08; VW-08 (0.4.15); VW-08 (0.4.43, D91); VW-08 (0.4.44); DC-01; BP-07; BP-08; OQ-M04-008 (đã đóng, hợp đồng 0.3.3) |
| BR-M04-013 | PHẢI | Máy chủ đối chiếu `HotelId` của lời gọi với `HotelId` của loại phòng (DC-02, INV-16) và với `HotelId` của nhóm nguồn khách (BR-M04-077, INV-37); sai một trong hai thì từ chối lời gọi, không trả giá. Ở giai đoạn 1 `RatePlanId` PHẢI để trống (EP-05); giá trị khác trống bị từ chối. | DC-02; EP-05; VW-08; INV-37 |
| BR-M04-014 | PHẢI | Đầu ra của VW-08 là một trong hai: (a) `Price` (số tiền VND), kèm `IsNET` (cờ giá đã gồm thuế phí của dòng giá đã dùng: ô giá ngày, mốc giờ hoặc mốc phụ phí, đều do hệ thống ghi true theo BR-M04-066, BR-M04-078, BR-M04-079; trống nghĩa là theo `IsNET` của dịch vụ tương ứng, `ROOM_DAY` cho giá ngày, `ROOM_HOUR` cho giá giờ, `EAL_IN` hoặc `EAL_OUT` cho phụ phí; khi giá giờ đã chuyển sang giá ngày thì `PriceBasis` là `Day` và `IsNET` là của ô giá ngày đã dùng; ô giá ngày trống `IsNET` thì bên gọi phân giải theo `IsNET` của dịch vụ `ROOM_DAY` nếu khách sạn đã gán, không thì theo dịch vụ `ROOM_HOUR`, MOD-04 không đọc `HotelServiceBinding`), `PriceBasis` (bộ giá đã dùng: `Day`, `Hour` hoặc `EAL`), `AppliedHour` (mốc giờ đã áp dụng) và `ChargedHours` (số giờ tính) khi tra giá giờ hoặc phụ phí, và `Notice` (trống, hoặc `VUOT_MOC_CAO_NHAT` khi số giờ tính vượt mốc cao nhất mà chưa chuyển sang giá ngày, theo BR-M04-054 và BR-M04-069; MOD-08 hiện `Notice` ở dòng xem trước của ghi tiền phòng, XF-06 bước 2); (b) lý do thiếu giá `Reason` kèm `Message` nêu loại phòng, nhóm nguồn khách và ngày hoặc số giờ thiếu. Có hai lý do: `THIEU_GIA` (không có ô giá ngày cho ngày đó) và `THIEU_MOC_GIO` (không có tiêu đề đang bật, hoặc không có mốc giờ khớp). Giá 0 là giá hợp lệ, KHÔNG phải lý do thiếu giá. Bên gọi (MOD-06, MOD-08) quyết định chặn theo GAP-02. | GAP-02; XF-02 bước 3; XF-06 bước 2 và bước 4; VW-08 (0.4.1); CF-18; OQ-M04-012 (đã đóng, hợp đồng 0.4.1); VW-08 và CF-18 (0.4.5); hợp đồng 0.4.40 (T34) |
| BR-M04-015 | KHÔNG ĐƯỢC | MOD-04 KHÔNG ĐƯỢC chọn dịch vụ ghi tiền, tính thuế, phí hay chiết khấu, và KHÔNG ĐƯỢC tách thuế phí ra khỏi giá. MOD-08 chọn dịch vụ theo mã gán của CF-01 (`ROOM_DAY` cho giá theo ngày, `ROOM_HOUR` cho giá theo giờ, `EAL_IN` cho phụ phí đến sớm, `EAL_OUT` cho phụ phí về muộn) và tính thuế, phí theo DC-04, kể cả tách ngược khi `IsNET` true. MOD-04 chỉ trả số tiền kèm cờ `IsNET` của dòng giá (ô giá ngày theo BR-M04-066, mốc giờ theo BR-M04-078, mốc phụ phí theo BR-M04-079); cờ trống nghĩa là MOD-08 dùng `IsNET` của dịch vụ tương ứng. Lược đồ giá (giá ngày, giá giờ, phụ phí) luôn là giá NET, tức đã gồm thuế phí (D66): ô giá ngày, mốc giờ và mốc phụ phí đều ghi `IsNET` true nên tiền giờ và phụ phí không phụ thuộc cờ `IsNET` của dịch vụ `ROOM_HOUR`, `EAL_IN`, `EAL_OUT` (D67 cho cờ dịch vụ nhận giá trị nào cũng được; dòng giá có `IsNET` true thắng cờ dịch vụ theo chuỗi tra); việc tính thuế phí vẫn tra `IsNET` theo chuỗi sẵn có (BR-M04-014), không có nhánh cố định theo loại giá. | CF-01; DC-04; `03_PhuPhiEAL.md` mục điểm cần xác nhận; D66; D67; D89 |
| BR-M04-016 | KHÔNG ĐƯỢC | Giai đoạn 1 MOD-04 KHÔNG có `RatePlanId`, số đêm tối thiểu, ngừng bán hay mã tiền tệ, và KHÔNG đăng ký kiểm tra vào GATE-01. Khi cần thêm ràng buộc đặt phòng thì thêm bằng EP-05 và EP-12, không sửa phần đang chạy. | EP-05; EP-12; GATE-01; `04_BangGia/00_TongQuan.md` mục 4 |
| BR-M04-057 | PHẢI | Mỗi lần ghi thành công làm đổi dữ liệu giá PHẢI ghi `AuditLog` trong cùng giao dịch ghi (LF-M04-02): một dòng cho mỗi trường nghiệp vụ đổi của mỗi bản ghi, gồm tên bảng, mã bản ghi, tên trường, giá trị cũ, giá trị mới, thời điểm, người thực hiện và `HotelId`. Trường nghiệp vụ gồm: ô giá ngày (`Price`, `IsNET`); tiêu đề (`RoomTypeId`, `PartnerGroupId`, `Name`, `IsActive`); mốc (`Type` của phụ phí, `Hour`, bảy giá, `IsNET`); tham số giá giờ (`HourTierMode`, `HourToDayAfterHours`). Thêm bản ghi: giá trị cũ trống. Xoá bản ghi (Xoá giá, xoá tiêu đề, xoá mốc): giá trị mới trống. Tiêu đề bị tự tắt khi bật tiêu đề khác (BR-M04-031, BR-M04-045) ghi một dòng `IsActive` từ true sang false. Mốc không có `HotelId` riêng: dòng `AuditLog` lấy `HotelId` của tiêu đề cha. Không đổi giá trị thì không ghi dòng nào; ghi lỗi thì không có dòng `AuditLog` nào. Nhật ký do core giữ, KHÔNG xoá, KHÔNG che (D32). | INV-21; D32; 0.4.0 |
| BR-M04-058 | PHẢI | Hành động nhạy cảm của MOD-04 (mục 12 hợp đồng): mọi hành động ghi bảng giá có mã hành động riêng để core cấu hình quyền về sau: `M04-F01-APPLY`, `M04-F01-COPY_PRICE`, `M04-F01-DELETE` (Xoá giá), `M04-F02-ADD`, `M04-F02-EDIT`, `M04-F02-DELETE`, `M04-F02-ITEM_ADD`, `M04-F02-ITEM_EDIT`, `M04-F02-ITEM_DELETE`, `M04-F02-SETTING_EDIT`, `M04-F03-ADD`, `M04-F03-EDIT`, `M04-F03-DELETE`, `M04-F03-ITEM_ADD`, `M04-F03-ITEM_EDIT`, `M04-F03-ITEM_DELETE`. Mỗi hành động này ghi `AuditLog` theo BR-M04-057 và KHÔNG đòi lý do (mục 12: lý do không bắt buộc). `M04-F01-STAGE` chỉ tính trên màn hình, không phải hành động nhạy cảm. Mã mới `M04-F01-COPY_PRICE` khai `inherit_from` `M04-F01-APPLY` và `M04-F02-SETTING_EDIT` khai `inherit_from` `M04-F02-EDIT` (CR-13). Giai đoạn 1 luồng phẳng (D12): mã có sẵn, chưa phân quyền. | mục 12 và INV-21 (0.4.1); CR-04; CR-13; D12; OQ-M04-016 (đã đóng, hợp đồng 0.4.1) |
| BR-M04-072 | PHẢI | Trước mỗi lần xoá thật (Xoá giá ở M04-F01, xoá tiêu đề và xoá mốc ở M04-F02 và M04-F03), máy chủ gọi hàm đếm tham chiếu của nền tảng (DC-12) cho từng bản ghi sắp xoá: ô giá ngày, tiêu đề, mốc. Đếm bằng 0 thì xoá; đếm lớn hơn 0 thì chặn, báo "Không thể xoá vì còn N bản ghi tham chiếu" kèm danh sách (bảng, số lượng) và không xoá. Lệnh Xoá giá nhiều ô là một giao dịch: một ô đếm lớn hơn 0 thì từ chối cả lệnh, không xoá ô nào, nêu số ô bị tham chiếu. Kiểm số mốc con của tiêu đề (BR-M04-036, BR-M04-051, thông điệp "Không thể xoá vì còn N mốc giờ") chạy trước và là quy tắc riêng chặt hơn DC-12; phần đếm DC-12 tính các khoá ngoại còn lại của mọi module. Lệnh Xoá giá nhiều ô gọi hàm đếm theo lô của DC-12 (từ hợp đồng 0.4.44: một lần gọi nhận tối đa 100 mã ô cùng bảng và trả số đếm của từng mã) trong cùng giao dịch ở máy chủ: số ô cần xoá tối đa bằng số loại phòng đã chọn nhân 92, chia thành các lô 100 mã (lô cuối có thể ít hơn) nên số lần gọi tối đa bằng số ô chia 100 làm tròn lên; kết quả đếm giống gọi từng ô (OQ-M04-022 đã đóng). Ở giai đoạn 1 không bản ghi nào của module khác khai khoá ngoại tới năm bảng giá nên đếm luôn bằng 0; quy tắc giữ cho đúng khi module khác thêm khoá ngoại về sau (INV-10). Hàm đếm chỉ đọc cấu trúc tham chiếu, không làm MOD-04 phụ thuộc module khác. Bảng `TicketPriceHourSetting` không có nút xoá nên không đếm. | DC-12; DC-12 (0.4.44); INV-10; 0.4.1 |
| BR-M04-077 | PHẢI | `PartnerGroupId` của mọi ô giá ngày, tiêu đề giá giờ và tiêu đề phụ phí PHẢI trỏ tới nhóm nguồn khách (`PartnerGroup` của MOD-03) có cùng `HotelId` với bản ghi giá (INV-37, D75); nhóm của hai khách sạn là hai bản ghi riêng nên bảng giá của khách sạn này không dùng được cho nhóm của khách sạn kia. Máy chủ kiểm lúc ghi (Áp dụng, Sao chép giá cho cả nhóm nguồn và nhóm đích, thêm tiêu đề) và lúc tra giá (VW-08 dạng một ngày và dạng khoảng ngày): nhóm không tồn tại hoặc khác `HotelId` thì từ chối cả lệnh hoặc cả lời gọi, không ghi và không trả giá. Mọi ô chọn và ô lọc nhóm nguồn khách (lưới giá ngày, hộp thoại Sao chép giá, danh sách và hộp thoại tiêu đề của giá giờ và phụ phí) lấy nhóm từ VW-09 kèm `HotelId` của khách sạn đang chọn nên chỉ hiện nhóm của khách sạn đó; khi tạo mới chỉ hiện nhóm đang Sử dụng (BR-M04-002). Nhóm của khách sạn khác không hiện trong danh sách, kể cả khi trùng tên với nhóm của khách sạn đang chọn. | INV-37; D75; INV-05; VW-09 |
| BR-M04-083 | PHẢI | MOD-04 chỉ đọc nhóm (a) của VW-09 (hợp đồng 0.4.41, U19): cột của `PartnerGroup` (`Id`, `Name`, trạng thái, `HotelId`). Truy vấn VW-09 của MOD-04 PHẢI mang `HotelId` của khách sạn đang chọn (BR-M04-077) và KHÔNG xin cột nào của `Customer` (nhóm (b) họ tên, quốc tịch, hạng khách, nhận diện giấy tờ, nhãn chăm sóc; nhóm (c) điện thoại, email, địa chỉ, ngày sinh, giới tính, số giấy tờ nguyên văn, đồng ý nhận thông báo). Mọi ô chọn và ô lọc nhóm nguồn khách của ba chức năng chỉ dùng nhóm (a). | VW-09 hợp đồng 0.4.41 (U19); BR-M04-077; D75; D79; D90 (hợp đồng 0.4.42: nhóm (c) trả số giấy tờ nguyên văn) |
| BR-M04-090 | PHẢI | Thông điệp lỗi dưới ô nhập (giao diện chặn trước khi gọi máy chủ; máy chủ trả cùng chữ khi nhận lệnh sai và không ghi) dùng đúng chữ sau ở cả ba chức năng. (a) Mọi ô giá (`Price`, bảy giá của mốc, `NewPrice`, giá riêng của loại phòng) nhập số âm, có phần thập phân, không phải số hoặc lớn hơn 9999999999999: "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999". (b) `Hour` của mốc ngoài 0 đến 24 hoặc không nguyên: "Số giờ phải là số nguyên từ 0 đến 24". (c) `HourToDayAfterHours` có giá trị ngoài 1 đến 24 hoặc không nguyên: "Số giờ chuyển giá ngày phải là số nguyên từ 1 đến 24". (d) `HourTierMode` ngoài 0 và 1: "Cách chọn mốc không hợp lệ". (e) Phần trăm điều chỉnh của Sao chép giá ngoài 0 đến 1000 hoặc quá hai chữ số thập phân: "Phần trăm điều chỉnh từ 0 đến 1000, tối đa hai chữ số thập phân"; số tiền điều chỉnh âm, có phần thập phân hoặc lớn hơn 9999999999999: "Số tiền điều chỉnh phải là số nguyên đồng từ 0 đến 9,999,999,999,999". (f) Từ ngày hoặc Đến ngày của lưới giá ngày bị xoá trống: "Bạn chưa chọn khoảng ngày". (g) `Name` của tiêu đề được cắt khoảng trắng đầu và cuối trước khi kiểm và lưu; trống sau khi cắt (kể cả chuỗi chỉ gồm khoảng trắng): "Bạn chưa nhập tên"; quá 200 ký tự: "Tên tối đa 200 ký tự". Các thông điệp đã nêu ở quy tắc khác ("Tên đã tồn tại", "Mốc giờ đã tồn tại", "Khoảng ngày tối đa 92 ngày", "Bạn chưa chọn loại phòng nào", cùng các câu của BR-M04-018 và BR-M04-060) giữ nguyên chữ. | R9-04-11; BR-M04-005; BR-M04-033; BR-M04-048; BR-M04-062; BR-M04-068; D85; D91 |
| BR-M04-091 | PHẢI | Giá bất thường là cảnh báo mềm ở giao diện, KHÔNG chặn ở máy chủ và không đổi kết quả ghi (OQ-M04-020 đã đóng theo D91). Ba trường hợp: (a) giá nhập ở Lưu tạm của lưới giá ngày, ở ô giá của mốc giờ và của mốc phụ phí lớn hơn 50,000,000 (hằng cố định của đợt 1, đúng 50,000,000 không cảnh báo) [CẦN XÁC NHẬN: OQ-M04-021]; (b) giá mới của một ô giá ngày đã có bản ghi, với giá hiện có lớn hơn 0, mà lớn hơn 3 lần giá hiện có hoặc 3 lần giá mới nhỏ hơn giá hiện có (đúng 3 lần hoặc đúng một phần ba không cảnh báo); (c) ở mốc giờ và mốc phụ phí, giá của một thứ trong mốc có `Hour` lớn hơn thấp hơn giá cùng thứ của mốc có `Hour` nhỏ hơn trong cùng tiêu đề (với phụ phí chỉ so các mốc cùng `Type`). Lưu tạm tô màu cảnh báo các ô thuộc (a) hoặc (b) và báo số ô; hộp xác nhận của Áp dụng (BR-M04-023) nhắc lại số ô và nêu ba ô đầu (loại phòng, ngày, giá hiện có, giá mới); với mốc, bấm Lưu của dòng hiện hộp xác nhận nêu từng thứ lệch (mốc nào, thứ nào, hai giá nào) với hai nút Vẫn lưu và Sửa lại. Chọn Vẫn lưu thì ghi bình thường; chọn Sửa lại hoặc từ chối xác nhận thì không ghi. Giá bằng 0 giữ cảnh báo riêng của BR-M04-005. Không cảnh báo mốc giờ cao hơn giá ngày vì giá ngày đổi theo từng ngày; Sao chép giá không có cảnh báo này. | R9-04-12; BR-M04-005; BR-M04-023; D85; D91 |

Các luồng chuẩn của module (mỗi luồng là một bảng):

Luồng LF-M04-01: Tra giá qua VW-08.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Bên gọi (MOD-06 hoặc MOD-08) | Gửi lời gọi VW-08 với đầu vào của BR-M04-012 | MOD-04 nhận lời gọi |
| 2 | MOD-04 | Đối chiếu `HotelId` của lời gọi với `HotelId` của loại phòng; kiểm `PartnerGroupId` tồn tại và cùng `HotelId` (BR-M04-013, BR-M04-077) | Sai: từ chối lời gọi, không trả giá |
| 3 | MOD-04 | Kiểm `RatePlanId` trống (BR-M04-013) | Không trống: từ chối lời gọi |
| 4 | MOD-04 | Chọn bộ giá: `EalType` có giá trị thì bộ phụ phí; ngược lại `RentalType` Day thì bộ giá ngày, Hour thì bộ giá giờ | Bộ giá được chọn |
| 5 | MOD-04 | Bộ giá ngày: tìm ô theo (`HotelId`, `PartnerGroupId`, `RoomTypeId`, `Date`) theo BR-M04-026 | Có ô: trả `Price` và `IsNET` của ô, `PriceBasis` `Day`. Không có ô: trả `THIEU_GIA` kèm ngày thiếu (BR-M04-014) |
| 6 | MOD-04 | Bộ giá giờ: tìm tiêu đề đang bật của (`HotelId`, `RoomTypeId`, `PartnerGroupId`); tính số giờ tính từ `Minutes`; đọc `HourTierMode` và `HourToDayAfterHours` của khách sạn (CF-18); chọn mốc hoặc xử lý số giờ vượt mốc cao nhất; lấy cột giá theo thứ của ngày (BR-M04-039, BR-M04-040, BR-M04-069) | Có mốc: trả `Price`, `AppliedHour`, `ChargedHours`, `PriceBasis` `Hour`, kèm `Notice` khi vượt mốc cao nhất. Vượt đủ số giờ chuyển giá ngày: trả `Price` và `IsNET` của ô giá ngày, `PriceBasis` `Day`; thiếu ô giá ngày: trả `THIEU_GIA` kèm số giờ tính (BR-M04-069). Không có tiêu đề đang bật hoặc không có mốc khớp: trả `THIEU_MOC_GIO` |
| 7 | MOD-04 | Bộ phụ phí: tìm tiêu đề phụ phí đang bật của cặp; chỉ xét mốc có `Type` bằng `EalType`; tính số giờ tính và chọn mốc theo `HourTierMode`; lấy cột giá theo thứ của ngày (BR-M04-054, BR-M04-055) | Có mốc: trả `Price`, `AppliedHour`, `ChargedHours`, `PriceBasis` `EAL`, kèm `Notice` khi vượt mốc cao nhất. Không có tiêu đề đang bật hoặc không có mốc khớp: trả `THIEU_MOC_GIO`. Số phút tính nhỏ hơn hoặc bằng 0 (số giờ tính 0): từ chối lời gọi (BR-M04-054) |
| 8 | MOD-04 | Trả kết quả cho bên gọi; không ghi gì (BR-M04-011) | Bên gọi chặn, cho nhập giá thủ công hoặc dùng giá theo GAP-02 |

Luồng LF-M04-02: Ghi thay đổi giá và phát EV-22.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm nút ghi của chức năng (Áp dụng, Áp dụng sao chép, Xoá giá, Lưu tiêu đề, Lưu mốc, Xoá tiêu đề, Xoá mốc, Lưu tham số giá giờ) | Giao diện gửi lệnh mang `HotelId` của khách sạn đã chọn |
| 2 | MOD-04 | Kiểm `HotelId`, loại phòng và nhóm nguồn khách cùng khách sạn, giá hợp lệ và ràng buộc duy nhất của chức năng (BR-M04-001, BR-M04-002, BR-M04-005, BR-M04-077) | Sai: từ chối, hiện lỗi, không ghi |
| 3 | MOD-04 | Mở một giao dịch cơ sở dữ liệu; ghi dữ liệu giá, điền `CreatedDate` và `CreatedUser` khi tạo, điền `UpdatedDate` và `UpdatedUser` khi sửa (nơi bảng có cột audit); ghi `AuditLog` (BR-M04-057) và EV-22 vào `EventOutbox` trong cùng giao dịch (BR-M04-008) | Lỗi một bước: không ghi gì, không có sự kiện, không có dòng `AuditLog` |
| 4 | MOD-04 | Đóng giao dịch | Giá mới có hiệu lực cho lần tra giá kế tiếp (BR-M04-006) |
| 5 | Core | Ghi nhật ký thao tác (BR-M04-009) | Có dòng nhật ký |

Luồng LF-M04-03: Tra cứu lưới giá theo ngày.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng, chọn khách sạn | Hệ thống hiện ô Từ ngày và Đến ngày mặc định bằng ngày hiện tại theo giờ Việt Nam (UTC+7); chưa có lưới; ô chọn Nhóm nguồn khách ghi nhãn "(chưa có giá)" sau tên nhóm chưa có bản ghi giá ngày nào (BR-M04-065) |
| 2 | Người dùng | Chọn khoảng ngày, một hoặc nhiều loại phòng (có Chọn tất cả và Bỏ tất cả), một nhóm nguồn khách của khách sạn đã chọn (BR-M04-077) | Các ô chọn giữ giá trị |
| 3 | Người dùng | Bấm Tìm kiếm | Hệ thống kiểm điều kiện (BR-M04-018, BR-M04-025) |
| 4 | Hệ thống | Thiếu điều kiện | Hiện thông báo, không gọi máy chủ |
| 5 | Hệ thống | Đủ điều kiện | Máy chủ trả lưới: hàng là loại phòng đang Sử dụng đã chọn của khách sạn, cột là từng ngày kèm thứ trong tuần, ô là giá hiện có hoặc trống nếu chưa có bản ghi; không tạo bản ghi nào (BR-M04-019). Thứ bảy và Chủ nhật tô nền khác. Trạng thái Lưu tạm bị xoá. Không có ô nào của lưới có bản ghi thì hiện cảnh báo của BR-M04-065, không chặn. Lưới đã tải (kể cả khi mọi ô còn trống) là điều kiện mở khoá của Lưu tạm và Xoá giá (BR-M04-093) |
| 6 | Người dùng | Đổi Từ ngày, Đến ngày, danh sách Loại phòng hoặc Nhóm nguồn khách sau khi đã Tìm kiếm | Lưới và trạng thái Lưu tạm bị xoá; ba nút Lưu tạm, Áp dụng, Xoá giá khoá cho tới khi Tìm kiếm lại thành công (BR-M04-093) |

Luồng LF-M04-04: Lưu tạm và Áp dụng giá theo ngày.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Tick các thứ trong tuần cần áp giá (mặc định tick cả bảy thứ) và nhập giá: ô Giá áp dụng chung cho mọi loại phòng đang hiển thị, hoặc ô Giá riêng ở từng hàng loại phòng của bảng Giá theo loại phòng (giá riêng thắng giá chung, ô giá riêng trống thì lấy giá chung, cả hai trống thì loại phòng đó không đổi; không có ô chọn cờ gồm thuế phí, BR-M04-021, BR-M04-067) | Giá trị được giữ trên màn hình |
| 2 | Người dùng | Bấm Lưu tạm | Hệ thống kiểm điều kiện (BR-M04-020) |
| 3 | Hệ thống | Thiếu điều kiện | Hiện thông báo tương ứng, không đổi lưới |
| 4 | Hệ thống | Đủ điều kiện | Chỉ tính trên màn hình, KHÔNG gọi máy chủ, tính lại từ giá lúc Tìm kiếm của mọi ô (không cộng dồn với lần Lưu tạm trước, đánh dấu cũ bị bỏ): ô đang hiển thị có thứ khớp thứ đã tick và giá khác giá mới được gán giá mới, đánh dấu đổi và tô màu xem trước (BR-M04-021); nút Áp dụng mở khoá (BR-M04-022) |
| 5 | Người dùng | Xem lưới, bấm Áp dụng | Không có ô nào đánh dấu đổi: báo "Không có dữ liệu thay đổi, không cần cập nhật" ngay, không hiện hộp thoại và không gọi máy chủ (BR-M04-023). Có ô đánh dấu: hộp thoại xác nhận nêu giá mới chỉ áp cho đơn tạo sau lúc này, đơn đã đặt giữ giá đã chốt, kèm số ô giá bất thường nếu có (BR-M04-023, BR-M04-091) |
| 6 | Người dùng | Từ chối xác nhận | Không ghi; giữ nguyên bản Lưu tạm |
| 7 | Người dùng | Xác nhận | Máy chủ, trong cùng một giao dịch với việc ghi, so giá hiện tại của từng ô đã đánh dấu với giá lúc Tìm kiếm bằng cập nhật có điều kiện (BR-M04-082): có ô lệch, hoặc ô chưa có bản ghi mà người khác đã tạo trước (lỗi trùng khoá), thì huỷ cả giao dịch, báo thông điệp của BR-M04-082, không ghi, giữ bản Lưu tạm; không lệch thì ghi mọi ô đã đánh dấu đổi theo LF-M04-02, kiểu ghi hoặc cập nhật (BR-M04-017) |
| 8 | Hệ thống | Ghi thành công | Tải lại lưới từ máy chủ, xoá đánh dấu, khoá Áp dụng, báo thành công |
| 9 | Hệ thống | Ghi lỗi | Không ô nào đổi; giữ bản Lưu tạm; báo lỗi |

Luồng LF-M04-05: Xoá giá của ô.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Sau khi Tìm kiếm, tick các thứ cần xoá giá rồi bấm Xoá giá [CẦN XÁC NHẬN: OQ-M04-006]; lệnh mang ngữ cảnh của lần Tìm kiếm gần nhất (BR-M04-093) | Hệ thống kiểm điều kiện (BR-M04-024) |
| 2 | Hệ thống | Chưa tick thứ nào | Thông báo "Bạn chưa chọn thứ trong tuần", không xoá |
| 3 | Hệ thống | Không có ô nào đang có giá khớp thứ đã tick | Thông báo "Không có ô giá nào để xoá", không xoá |
| 4 | Hệ thống | Có ô cần xoá | Hộp thoại xác nhận nêu số ô sẽ xoá, đơn đã đặt giữ nguyên giá, ngày bị xoá sẽ báo thiếu giá khi đặt phòng mới |
| 5 | Người dùng | Từ chối | Không xoá |
| 6 | Người dùng | Xác nhận | Máy chủ gọi đếm tham chiếu DC-12 theo lô, tối đa 100 ô mỗi lần gọi (BR-M04-072); có ô còn bị tham chiếu thì từ chối cả lệnh, không xoá ô nào, nêu bảng và số lượng. Đếm bằng 0 ở mọi ô thì xoá thật các bản ghi trong một giao dịch theo LF-M04-02; tải lại lưới; các ô đó hiện trống |

Luồng LF-M04-06: Xem danh sách tiêu đề (giá theo giờ, phụ phí).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng, chọn khách sạn | Hệ thống hiện trang đầu của danh sách tiêu đề của khách sạn, sắp theo `Id` giảm dần, 50 dòng mỗi trang theo DC-14 |
| 2 | Người dùng | Chọn bộ lọc Loại phòng, Nhóm nguồn khách, Hoạt động (Tất cả, Hoạt động, Không hoạt động) | Danh sách lọc theo điều kiện; Tất cả là không lọc |
| 3 | Người dùng | Nhập chuỗi vào ô tìm rồi bấm Tìm kiếm hoặc Enter | Danh sách chỉ còn tiêu đề có `Name` chứa chuỗi nhập: chuỗi được cắt khoảng trắng đầu và cuối, so sánh không phân biệt hoa thường và không phân biệt dấu tiếng Việt, ký tự đặc biệt là ký tự thường (không có ký tự đại diện); chuỗi trống sau khi cắt nghĩa là không lọc |
| 4 | Người dùng | Đổi trang, đổi số dòng (20, 30, 40, 50, 60, 70, 80, 90, 100) hoặc bấm tiêu đề cột | Danh sách tải lại theo trang và thứ tự mới |

Luồng LF-M04-07: Thêm hoặc sửa tiêu đề (giá theo giờ, phụ phí).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Thêm mới | Hệ thống mở hộp thoại trống: công tắc Hoạt động tắt và khoá (BR-M04-085, BR-M04-088); Loại phòng và Nhóm nguồn khách chọn được (chỉ nhóm của khách sạn đã chọn, BR-M04-077); chưa hiện phần mốc giờ |
| 2 | Người dùng | Nhập `Name`, chọn Loại phòng, chọn Nhóm nguồn khách, bật hoặc tắt Hoạt động | Biểu tượng hợp lệ báo đủ hoặc thiếu thông tin; nút Lưu khoá khi form chưa hợp lệ |
| 3 | Người dùng | Bấm Lưu | Hệ thống cắt khoảng trắng đầu và cuối của `Name`, kiểm `Name` không trống và không quá 200 ký tự (BR-M04-090), kiểm `Name` không trùng trong cùng khách sạn (quy tắc riêng của chức năng), kiểm loại phòng và nhóm nguồn khách thuộc khách sạn đã chọn (BR-M04-002, BR-M04-077) |
| 4 | Hệ thống | Có lỗi | Hiện lỗi dưới trường lỗi, giữ hộp thoại, không ghi |
| 5 | Hệ thống | Hợp lệ khi thêm | Ghi theo LF-M04-02 với `IsActive` false: không tắt tiêu đề nào, tiêu đề đang bật của cùng bộ ba khách sạn, loại phòng, nhóm nguồn khách (nếu có) vẫn dùng được; hộp thoại giữ mở, chuyển sang chế độ sửa tại chỗ, khoá Loại phòng và Nhóm nguồn khách ngay lúc này, hiện phần mốc giờ; công tắc Hoạt động vẫn khoá cho tới khi tiêu đề có ít nhất một mốc (BR-M04-085, BR-M04-088) |
| 6 | Người dùng | Bấm Sửa trên một dòng của danh sách | Hệ thống nạp lại bản ghi mới nhất theo `Id` rồi mở hộp thoại, Loại phòng và Nhóm nguồn khách bị khoá, phần mốc giờ hiện; nếu bản ghi không còn thì báo "Dữ liệu không tồn tại" |
| 7 | Người dùng | Đổi `Name` hoặc công tắc Hoạt động rồi bấm Lưu | Hệ thống cắt khoảng trắng và kiểm `Name` như bước 3, loại trừ chính tiêu đề này; nếu Hoạt động chuyển từ tắt sang bật thì kiểm tiêu đề có ít nhất một mốc (không có thì từ chối theo BR-M04-085 hoặc BR-M04-088) và hiện hộp xác nhận nêu tên tiêu đề đang bật khác của cùng bộ ba sẽ bị tắt (nếu có), từ chối xác nhận thì không ghi; ghi theo LF-M04-02, tắt tiêu đề đang bật khác trong cùng giao dịch; gặp xung đột đồng thời thì theo BR-M04-086 hoặc BR-M04-089; đóng hộp thoại, nạp lại danh sách |

Luồng LF-M04-08: Xoá tiêu đề (giá theo giờ, phụ phí).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Xoá trong hộp thoại sửa | Hệ thống đếm số mốc giờ của tiêu đề |
| 2 | Hệ thống | Còn mốc giờ | Chặn, hiện "Không thể xoá vì còn N mốc giờ" (N là số đếm được), giữ nguyên tiêu đề; người dùng xoá hết mốc giờ rồi xoá lại, hoặc tắt công tắc Hoạt động ở LF-M04-07 [LỆCH: OQ-M04-007] |
| 3 | Hệ thống | Không còn mốc giờ | Hiện hộp thoại xác nhận xoá |
| 4 | Người dùng | Xác nhận | Máy chủ gọi đếm tham chiếu DC-12 cho tiêu đề (BR-M04-072); đếm lớn hơn 0 thì chặn, nêu bảng và số lượng, giữ nguyên hộp thoại sửa. Đếm bằng 0 thì xoá thật theo LF-M04-02, đóng hộp thoại, nạp lại danh sách; `Name` được dùng lại |
| 5 | Người dùng | Từ chối | Không xoá, giữ nguyên hộp thoại sửa |

Luồng LF-M04-09: Thao tác mốc giờ ngay trong hộp thoại tiêu đề.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm nút + (Thêm mốc) của bảng mốc | Một dòng mới chèn lên đầu bảng, ở chế độ nhập, không mở hộp thoại riêng; với phụ phí, `Type` tự gán theo bảng đang thao tác và không hiện cho người dùng chọn |
| 2 | Người dùng | Nhập `Hour` và đủ bảy giá | Nút Lưu của dòng khoá khi dòng chưa hợp lệ |
| 3 | Người dùng | Bấm Lưu của dòng | Hệ thống kiểm `Hour` hợp lệ và không trùng, bảy giá hợp lệ (quy tắc riêng của chức năng, thông điệp ở BR-M04-090); giá bất thường hiện hộp xác nhận Vẫn lưu hoặc Sửa lại (BR-M04-091) |
| 4 | Hệ thống | Có lỗi | Hiện lỗi, dòng giữ chế độ nhập, không ghi |
| 5 | Hệ thống | Hợp lệ | Ghi theo LF-M04-02, mốc mang `IsNET` true (BR-M04-078, BR-M04-079); dòng về chế độ xem; bảng sắp theo `Hour` tăng dần; tính lại cảnh báo thiếu mốc của tiêu đề (BR-M04-080) |
| 6 | Người dùng | Bấm Sửa của dòng đã có | Dòng chuyển chế độ nhập với giá trị hiện có; các bước 2 đến 5 lặp lại với dòng này, kiểm trùng loại trừ chính dòng |
| 7 | Người dùng | Bấm Huỷ của dòng đang nhập | Dòng mới: bỏ khỏi bảng. Dòng đã có: nạp lại giá trị từ máy chủ rồi về chế độ xem |
| 8 | Người dùng | Bấm Xoá của dòng đã có | Hộp thoại xác nhận; xác nhận thì máy chủ gọi đếm tham chiếu DC-12 cho mốc (BR-M04-072): đếm lớn hơn 0 thì chặn, nêu bảng và số lượng, dòng còn nguyên; đếm bằng 0 thì xoá thật theo LF-M04-02, dòng biến khỏi bảng; từ chối thì không xoá |
| 9 | Người dùng | Bấm nút Tải lại của bảng mốc | Bảng nạp lại danh sách mốc từ máy chủ |

Luồng LF-M04-10: Sao chép giá (M04-F01-COPY_PRICE).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Sao chép giá | Hộp thoại trống mở với các ô: Chép từ nhóm, Từ ngày nguồn, Đến ngày nguồn, Chép đến nhóm, Từ ngày đích, Loại phòng (nhiều lựa chọn, có Chọn tất cả và Bỏ tất cả), Điều chỉnh (Không điều chỉnh, Theo phần trăm, Theo số tiền), Hướng (Cộng, Trừ), Giá trị, Ô đích đã có giá (Bỏ qua, Ghi đè); nút Áp dụng sao chép khoá |
| 2 | Người dùng | Chọn tham số rồi bấm Xem trước | Hệ thống kiểm điều kiện (BR-M04-060) |
| 3 | Hệ thống | Thiếu điều kiện | Hiện thông báo tương ứng, không gọi máy chủ |
| 4 | Hệ thống | Đủ điều kiện | Máy chủ đọc giá nguồn và giá đích hiện có, tính giá mới và trạng thái từng ô (BR-M04-061, BR-M04-062, BR-M04-063), KHÔNG ghi; hiện bảng xem trước phân trang kèm tổng số ô theo từng trạng thái; trạng thái từng ô xét theo thứ tự ưu tiên của BR-M04-092; máy chủ tính `PreviewDigest` trên toàn bảng (BR-M04-064) |
| 5 | Hệ thống | Có ô lỗi, hoặc không có ô cần ghi | Áp dụng sao chép khoá; có ô lỗi thì nêu số ô lỗi và yêu cầu sửa giá trị điều chỉnh; không có ô cần ghi thì nêu "Không có dữ liệu thay đổi, không cần cập nhật" |
| 6 | Người dùng | Đổi một tham số sau khi xem trước | Bảng xem trước bị xoá, Áp dụng sao chép khoá lại |
| 7 | Người dùng | Bấm Áp dụng sao chép | Hộp thoại xác nhận nêu số ô tạo mới, số ô cập nhật và câu giá mới chỉ áp cho đơn tạo sau lúc này, đơn đã đặt giữ giá đã chốt (BR-M04-064) |
| 8 | Người dùng | Từ chối xác nhận | Không ghi; giữ hộp thoại và bảng xem trước |
| 9 | Người dùng | Xác nhận | Máy chủ tính lại từ tham số và so `PreviewDigest` mới với `PreviewDigest` lúc xem trước; khác nhau (một ô đổi trạng thái, giá nguồn, giá đích hiện có hoặc giá mới, kể cả khi số ô theo từng trạng thái không đổi) thì từ chối với "Dữ liệu giá đã thay đổi sau lúc xem trước, hãy xem trước lại", không ghi |
| 10 | Hệ thống | `PreviewDigest` khớp lúc xem trước | Ghi mọi ô `TAO_MOI` và `CAP_NHAT` trong một giao dịch theo LF-M04-02 (BR-M04-057, BR-M04-064) |
| 11 | Hệ thống | Ghi thành công | Báo kết quả (số ô tạo mới, cập nhật, bỏ qua), đóng hộp thoại, tải lại lưới nếu lưới đang hiện nhóm đích, cập nhật nhãn "(chưa có giá)" |
| 12 | Hệ thống | Ghi lỗi | Không ô nào đổi; giữ hộp thoại; báo lỗi |

Luồng LF-M04-11: Sửa tham số giá giờ (M04-F02-SETTING_EDIT).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Giá theo giờ, chọn khách sạn | Khối "Tham số giá giờ" hiện giá trị hiện hành của `HourTierMode` và `HourToDayAfterHours`; chưa có dòng tham số thì hiện mặc định 0 và trống |
| 2 | Người dùng | Đổi `HourTierMode` hoặc nhập `HourToDayAfterHours` | Nút Lưu tham số mở khi có đổi và giá trị hợp lệ |
| 3 | Người dùng | Bấm Lưu tham số | Hệ thống kiểm giá trị (BR-M04-068) |
| 4 | Hệ thống | Giá trị sai | Hiện lỗi dưới trường, không ghi |
| 5 | Hệ thống | Giá trị đúng | Tạo dòng tham số nếu khách sạn chưa có, cập nhật nếu đã có, theo LF-M04-02 (`AuditLog` và EV-22 `PriceSet` Hour) |
| 6 | Hệ thống | Ghi thành công | Khối hiện giá trị mới, báo thành công kèm cảnh báo mềm của BR-M04-080 (c), BR-M04-087 và BR-M04-094 nếu có; tham số mới áp cho cả giá giờ và phụ phí từ lần tra giá sau (`HourToDayAfterHours` chỉ cho giá giờ), giao dịch đã ghi giữ nguyên |
| 7 | Hệ thống | Ghi lỗi | Không đổi gì, giữ giá trị cũ, báo lỗi |

Luồng LF-M04-12: Tra giá theo khoảng ngày qua VW-08.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Bên gọi (MOD-16) | Gửi lời gọi VW-08 dạng khoảng ngày với đầu vào của BR-M04-073 | MOD-04 nhận lời gọi |
| 2 | MOD-04 | Kiểm đầu vào theo BR-M04-074: đủ tham số, `FromDate` không lớn hơn `ToDate`, tối đa 720 ngày tính cả hai đầu, mọi `RoomTypeId` thuộc `HotelId` (INV-16), nhóm nguồn khách tồn tại và cùng `HotelId` (BR-M04-077), `RatePlanId` trống, không có `Minutes` hay `EalType` | Sai một điều kiện: từ chối cả lời gọi, không trả dòng nào, không cắt bớt |
| 3 | MOD-04 | Gộp mã loại phòng trùng; đọc các ô giá ngày theo (`HotelId`, `PartnerGroupId`, `RoomTypeId` trong danh sách, `Date` trong khoảng) bằng một truy vấn | Tập ô có giá |
| 4 | MOD-04 | Với mỗi cặp (loại phòng, ngày) tạo đúng một dòng: có ô thì `Price` và `IsNET` của ô, kể cả giá 0; không có ô thì `Reason` `THIEU_GIA` (BR-M04-075, BR-M04-076) | Danh sách dòng đủ mọi cặp |
| 5 | MOD-04 | Sắp theo `RoomTypeId` rồi ngày tăng dần và trả cho bên gọi; không ghi gì (BR-M04-011) | Bên gọi tự quyết định xử lý dòng thiếu giá |

