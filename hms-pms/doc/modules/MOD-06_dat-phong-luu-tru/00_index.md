---
id: MOD-06
type: module-spec
title: Đặt phòng và lưu trú
version: 0.26
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: per_hotel
depends_on: [MOD-01, MOD-02, MOD-03, MOD-04, MOD-11]
used_by: [MOD-05, MOD-07, MOD-08, MOD-09, MOD-13, MOD-14, MOD-15, MOD-16]
actors: [Lễ tân, Nhân viên đặt phòng, Quản lý, Hệ thống]
functions: [M06-F01, M06-F02, M06-F03, M06-F04, M06-F05, M06-F06, M06-F07, M06-F08, M06-F09, M06-F10, M06-F11, M06-F12, M06-F13, M06-F14, M06-F15]
sources:
  - _session/sources/docs/05_DatPhongLuuTru/00_TongQuan.md.md
  - _session/sources/docs/05_DatPhongLuuTru/01_Reservation.md.md
  - _session/sources/docs/05_DatPhongLuuTru/02_RoomPlan.md.md
  - _session/sources/docs/05_DatPhongLuuTru/03_DoiPhong.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__1.md
  - _session/sources/docs/DB_CoSoDuLieu.md__2.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/M9_QuyTacValidate.md.md
  - _session/sources/docs/M15_QA_KeHoachKiemThu.md.md
  - _session/sources/docs/UX_PhanTichManHinh.md__2.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
updated: 2026-11-20
---

# MOD-06 Đặt phòng và lưu trú

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Quản lý vòng đời một đơn đặt phòng của một khách sạn từ lúc đặt đến lúc trả phòng, kể cả đơn nhiều phòng-đơn đến CF-10 phòng-đơn (D31). Đơn gồm hai cấp: đơn cha `Reservation` và từng phòng trong đơn `ReservationRoom` (phòng-đơn), dùng chung một máy trạng thái NoShow, Booked, Cancel, Checkin, Checkout (SM-01). Module cho lễ tân tạo đơn, xếp phòng (tay và tự động), sửa đơn, Check-in, đổi phòng, Check-out, huỷ hoặc đánh dấu NoShow kèm ghi phí huỷ, quản lý khách trong phòng và nhập danh sách khách từ file, chạy thao tác hàng loạt theo lô trên phòng-đơn của một đơn, và hoàn tác Check-in, Check-out, Huỷ hoặc NoShow trong cùng ngày hệ thống. |
| Phạm vi dữ liệu | Theo khách sạn (`per_hotel`). Năm bảng: `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `ReservationRoomPrice`, `RoomMoveHistory`; cả năm có `HotelId` bất biến; `ReservationRoomCustomer` có thêm cột `NoIdDocument` (bit, mặc định false) theo D88 (BR-M06-182, BR-M06-183). Bảng lô `BatchOperation` và `BatchOperationItem` thuộc nền tảng ứng dụng (DC-13): MOD-06 là bên dùng, không làm chủ. Mỗi chức năng chỉ xử lý một khách sạn đã chọn, chọn rồi không đổi (D13). Đối tác, nhóm nguồn khách và khách do MOD-03 làm chủ thuộc từng khách sạn (có `HotelId`, D75): `PartnerId`, `PartnerGroupId`, `OrdererCustomerId` của `Reservation` và `CustomerId` của `ReservationRoomCustomer` PHẢI trỏ tới bản ghi cùng `HotelId` với đơn, máy chủ kiểm lúc ghi và từ chối khi khác khách sạn (INV-37, BR-M06-172, BR-M06-173). Hình thức thanh toán, nguồn đặt phòng, hạng khách là danh mục dùng chung của MOD-01 (không có `HotelId`). Trên `ReservationRoom` có ràng buộc duy nhất có điều kiện theo `RoomId` cho dòng ở trạng thái Checkin: một phòng tối đa một phòng-đơn Checkin ở tầng cơ sở dữ liệu (INV-15, mục 5, BR-M06-163). Trên `Reservation` có ràng buộc duy nhất có điều kiện theo (`HotelId`, `OnlineCode`) khi `OnlineCode` khác trống, để mỗi mã đơn kênh bán ứng với tối đa một đơn (INV-30, mục 5, BR-M06-170). |
| Tác nhân | Lễ tân và nhân viên đặt phòng thao tác hằng ngày; quản lý dùng các hành động nhạy cảm (đổi nhóm nguồn khách giữa chừng, đổi đối tác của đơn, đổi loại phòng, sửa giờ thực, hoàn tác Check-in, Check-out, Huỷ hoặc NoShow); hệ thống chạy các kiểm tra đăng ký vào cổng của module khác, chạy lô và xử lý sự kiện nhận về. Mã hành động gán theo nút, core cấu hình quyền sau; giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | `depends_on` gồm MOD-01 (hình thức thanh toán, nguồn đặt phòng, hạng khách qua VW-10), MOD-02 (khách sạn, loại phòng, phòng, khoá phòng và ba cột hiệu lực, phòng thông nhau, mã gán `CANCEL_FEE`, giờ chuẩn và tham số vận hành CF-10, CF-11, CF-12, CF-15, CF-16, CF-17, CF-28 qua VW-07; lệnh CMD-05 (`Type` `OutOfOrder`) tạo khoá phòng cũ khi Đổi phòng), MOD-03 (đối tác, nhóm nguồn khách, khách của khách sạn của đơn qua VW-09 kèm `HotelId`; lệnh CMD-04 kèm `HotelId` của đơn), MOD-04 (tra giá qua VW-08), MOD-11 (ngày hệ thống qua VW-01; MOD-06 đăng ký năm kiểm NA-02, NA-03, NA-04, NA-25, NA-26 vào GATE-05 và tham gia XF-33 Rà soát dữ liệu do MOD-11 làm chủ). MOD-08 KHÔNG nằm trong `depends_on`: MOD-08 đăng ký kiểm tra vào GATE-02 (kiểm mức Chặn thiếu gán dịch vụ `ROOM_DAY` hoặc `ROOM_HOUR` khi Check-in, mã vướng `THIEU_GAN_TIEN_PHONG`, BR-M06-231, và cảnh báo đến sớm), GATE-03, GATE-04 và GATE-12 do MOD-06 làm chủ; MOD-06 chỉ gọi MOD-08 bằng lệnh CMD-02 (ghi phí huỷ, dịch vụ thường) và đọc số dư, bill qua VW-06 và VW-22 (mục 3.1 và 3.4 của hợp đồng luồng). |
| Được dùng bởi | MOD-05 (gọi CMD-01 tạo đơn từ sơ đồ phòng; đọc VW-02, VW-03, VW-21; nhận EV-04, EV-08, EV-27), MOD-07 (đọc VW-03, VW-04, VW-21; nhận EV-03, EV-04, EV-08, EV-19, EV-20, EV-25, EV-27, EV-28; đăng ký GATE-11), MOD-08 (đọc VW-03, VW-04; đăng ký kiểm GATE-02, GATE-03, GATE-04, GATE-12), MOD-09 (đọc VW-04, VW-21; gọi kiểm tra của MOD-06 ở GATE-10; đăng ký GATE-12, GATE-11), MOD-13 (đọc VW-03, VW-04, VW-21, lọc theo mã khách), MOD-15 (đọc VW-02, VW-03, VW-04, VW-21), MOD-14 (nhận EV-01, EV-03, EV-09, EV-20, EV-26; đọc VW-03, VW-04, VW-21), MOD-02 (gọi kiểm tra của MOD-06 ở GATE-08), MOD-03 (gọi kiểm tra của MOD-06 ở GATE-11 kèm `HotelId` của khách và hiển thị danh sách mã đặt phòng các đơn của khách trong khách sạn đó; phát EV-24 và EV-30 mang `HotelId` của khách cho MOD-06 nhận), MOD-11 (gọi kiểm tra của MOD-06 ở GATE-05 và GATE-06, kể cả chế độ `Scan` của XF-33), MOD-16 (giai đoạn 2: gọi CMD-08 áp đơn từ kênh bán, đọc VW-02, VW-03, VW-04 lọc theo `OnlineCode`, nhận EV-01, EV-04, EV-08, EV-09, EV-20, EV-27, EV-28; MOD-06 không biết MOD-16 và không gọi ngược). |
| Không làm | Không ghi hồ sơ khách (MOD-03 làm chủ `Customer`); không ghi giao dịch tiền ngoài một lệnh CMD-02 mỗi lần bấm Ghi phí huỷ (MOD-08 làm chủ sổ cái); không đặt trạng thái buồng phòng (MOD-05 làm khi nhận EV-08, EV-04, EV-27); không có sơ đồ phòng và thao tác kéo thả (MOD-05); không tính giá (MOD-04); không đóng ngày (MOD-11); không khai báo lưu trú (MOD-07). Không làm nhóm giữ phòng có hạn nhả tự động (EP-11); đơn nhiều phòng được hỗ trợ đến CF-10 phòng-đơn. Không Rate Plan và giới hạn đặt phòng ngoài CF-16 (EP-05), không danh sách chờ, không bảo đảm đặt chỗ bằng thẻ, không tự tính phí huỷ theo chính sách và không tự tách giữ cọc: phí huỷ là dịch vụ thường do người dùng nhập. Không NoShow tự động và không tự nhả phòng khi quá `HoldUntil` (EP-13). Không xoá đơn hay phòng-đơn. Không tách phòng-đơn sang đơn khác (EP-19). Không hoàn tác sau khi ngày hệ thống đã đổi (Check-out dùng XF-22 của MOD-08; Huỷ hoặc NoShow thì tạo đơn mới). Không in. Xuất danh sách phòng-đơn có nhật ký và không chứa số giấy tờ. Không đa tiền tệ. Không phân quyền (core làm). |
| Bản gần nhất | Bản 0.26 (R13b, hợp đồng 0.4.47, kiểm lại V6): đơn tạm giữ vẫn phát EV-01 lúc tạo với `IsHold` true và Xác nhận đặt phòng phát lại EV-01 với `IsHold` false thay cho câu không phát sự kiện (BR-M06-029, BR-M06-227, BR-M06-228, AC-M06-435); VW-04 lọc `IsHold` và `HoldUntil`, dải quá hạn chỉ đếm đơn còn phòng-đơn Booked (BR-M06-229, BR-M06-177, AC-M06-436); thứ tự kiểm Check-in khớp XF-04 (BR-M06-061, BR-M06-230); `StatusChangedAt` trống coi là quá hạn (BR-M06-234, AC-M06-445); AC-M06-270 theo CF-48 15 phút; AC-M06-440 thêm lô huỷ; FixLink của NA-04 thêm Xác nhận đặt phòng; AC-M06-444 khách đến sau NoShow; AC-M06-013 đặt CF-30; OQ-M06-081 (Xác nhận đặt phòng không giới hạn). Bản 0.25 (R13, việc chéo của nhóm G5 và G2): ngưỡng 9 đến 15 chữ số điện thoại người đặt hạ thành cảnh báo mềm không chặn lưu vì ngưỡng chỉ áp khi SMS bật và MOD-06 không đọc được cờ SMS (BR-M06-185, BR-M06-222, AC-M06-314, AC-M06-325, AC-M06-422, AC-M06-316, AC-M06-393, OQ-M06-080); dòng Phụ thuộc nêu kiểm Chặn `ROOM_DAY` hoặc `ROOM_HOUR` của MOD-08 ở GATE-02. Bản 0.24 (R13, hợp đồng 0.4.46, D92 và D93): tạm giữ phòng `IsHold` và `HoldUntil`, Xác nhận đặt phòng, dải cảnh báo quá hạn, huỷ đơn tạm giữ không phí chỉ người tạo hoặc quản trị viên (BR-M06-227, BR-M06-228, BR-M06-229, BR-M06-233); Check-in chặn đơn tạm giữ và chưa gán `ROOM_DAY` hoặc `ROOM_HOUR`, cảnh báo mềm số khách đã gán và dải ngày hệ thống trễ (BR-M06-230, BR-M06-231, BR-M06-232); hoàn tác Check-in theo CF-48 và cột `StatusChangedAt` (BR-M06-234, BR-M06-012); khoá đổi nhóm nguồn khách khi đã có phòng-đơn Checkout (BR-M06-053); luồng khách bỏ đi sang đối tác cá nhân (BR-M06-235); NA-03 là Chặn, NA-04 chỉ đơn tạm giữ (BR-M06-084); VW-03 công bố `Adults`, `Childrens`, `Babies`, VW-04 công bố `IsHold`; AC dùng Mở lại ngày đặt CF-30 lớn hơn 0; CF-47 mặc định 12 không viết số ở chữ nhắc; CF-49 MOD-06 không có màn in (OQ-M06-077). Bản 0.23 (R11, việc chéo của nhóm G2): dùng tên cột `EverHadReceivable` của VW-06 ở BR-M06-118, AC-M06-332 và `06_tich-hop.md`; chép đúng chữ thông điệp `CON_PHI_HUY` mới của MOD-08 ở BR-M06-153, AC-M06-231 và hàng GATE-12. Bản 0.22 (R11, hợp đồng 0.4.45, kiểm lại V1): đổi đối tác bị chặn khi đơn từng có bất kỳ giao dịch Receivable nào, kể cả đã đảo dấu hoặc huỷ (BR-M06-118, AC-M06-332, K2-05); thứ tự làm được khi hoàn tác Huỷ hoặc NoShow còn phí huỷ: huỷ phí huỷ, hoàn tác, huỷ khoản cân bill, chép nguyên văn thông điệp `CON_PHI_HUY` của MOD-08 (BR-M06-153, AC-M06-231, K1-02); CMD-09 vào danh sách lệnh ghi của BR-M06-011 (K1-01); `RequestId` sinh một lần cho mỗi ý định thao tác (BR-M06-007 cùng luồng của các chức năng, K4-01); lô nhập danh sách khách theo DC-13 (BR-M06-146, đóng OQ-M06-026); lối đi khi trùng cả giấy tờ và quốc tịch khớp MOD-03 (không có nút Vẫn tạo mới ở cả hai đường tạo khách, BR-M06-099, K1-06); VW-02 năm bộ đếm thay cho chữ bốn bộ đếm ở BR-M06-038 và `06_tich-hop.md` (K1-05); lý do trong AC-M06-107 (K1-07); gỡ thẻ OQ-M06-053 đã đóng. Bản 0.21 (R10b, việc chéo của nhóm G2): dùng tên cột `RoomHourTotal` của VW-06 ở hộp xác nhận đổi `RentalType` (BR-M06-120, AC-M06-165, OQ-M06-063 đóng); đối chiếu MOD-08 0.20: `HasDeposit` của VW-22 và `ERR-INPUT` khớp chữ MOD-06. Bản 0.20 (R10b, hợp đồng 0.4.44, việc chéo của nhóm G2, G3 và việc theo hợp đồng): VW-02 năm bộ đếm chỉ đếm phòng thuộc tập cho thuê, `HeldRooms` gồm phòng-đơn của phòng ngoài tập và `FreeRooms` khác ô Trống của sơ đồ phòng (AC-M06-431, sửa AC-M06-375); bill của cọc là bill có cờ `HasDeposit` của VW-22 (AC-M06-433); đổi đối tác kiểm tổng `Total` có dấu của Receivable, hộp xác nhận đổi `RentalType` nêu tổng tiền `ROOM_HOUR`; Thử lại cập nhật chính `BatchOperation` và phát EV-26 mới, hai lô chồng nhau thì dòng sau `ERR-STATE`, `ERR-BUSY` không dừng lô, nút Tiếp tục có mã `M06-F11-RESUME`; NA-02 áp cả thuê giờ (AC-M06-432); thông điệp `CON_PHI_HUY`; `ExpectedDate` của CMD-02 thiếu thì `ERR-INPUT`; hoàn tác Check-in, `ExpectedDate` và OQ đóng theo hợp đồng; chữ nhắc ngày sinh vẫn không nêu số tuổi vì hợp đồng 0.4.44 không công bố CF-47 cho MOD-06 (việc chéo g3 dòng 1 không áp). Bản 0.19 (D91, R10, hợp đồng 0.4.43, duyệt lại R9 và đề nghị chéo của nhóm G3 và G5): nhánh `Existing` của CMD-04 chỉ cho dùng hồ sơ có sẵn, nút Vẫn tạo hồ sơ mới chỉ ở `Duplicate`; phí huỷ của dòng lô có `RequestId` xác định theo (`BatchId`, mã phòng-đơn, `FEE`), cột Phí huỷ đã ghi, bill đích và nút Ghi phí huỷ; Check-in kiểm lại còn khách dưới khoá; cận rút ngắn ngày trả bằng ngày hệ thống cộng 1 ở cả Sửa đơn và Check-out; đổi `RentalType` chỉ khi ngày trả hiện tại sau ngày hệ thống; giá nhập tay và tiền giờ nhập tay đã gồm thuế phí, ghi `IsNET` true; CF-46 đọc qua VW-06 và CF-31 đọc qua VW-07; khoá con của lô (`BatchId`, số thứ tự dòng) và `ERR-BUSY` ở dòng lô; `ExpectedRoomId`, `ExpectedUpdatedDate`, `ExpectedDate`; `CheckoutDate` và `SameDayCheckout` truyền cho GATE-03; Đổi phòng bỏ khỏi GATE-06; VW-02 (`DueOutRooms` ưu tiên, cột `FreeRooms`), VW-03 (lọc 50 `RoomId`, đếm theo ngày nhận và ngày trả cho một ngày), VW-21 (lọc theo danh sách `ReservationRoomId`); cận giờ vào và giờ rời, tệp tạm của file nhập; ngưỡng điện thoại người đặt 9 đến 15 chữ số sau chuẩn hoá cùng MOD-14 và cảnh báo mềm khi chỉ có điện thoại; cờ `ConsentGivenAtCheckIn` của EV-03; nhắc ngày sinh khi tick Không có giấy tờ; EV-30 không phát EV-19; chia lô VW-09 theo 100 mã khách. Số liệu: 15 chức năng, 235 quy tắc BR, 445 điều kiện AC, 81 điểm mở OQ |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M06-F01 | Xem và tìm đơn | Lễ tân; Nhân viên đặt phòng; Quản lý; Hệ thống | `Reservation`; `ReservationRoom`; `ReservationRoomPrice`; `ReservationRoomCustomer` | M06-F01-VIEW; M06-F01-VIEW_DETAIL; M06-F01-EXPORT |
| M06-F02 | Tạo đơn | Lễ tân; Nhân viên đặt phòng; Hệ thống | `Reservation`; `ReservationRoom`; `ReservationRoomPrice` | M06-F02-ADD; M06-F02-ADD_AND_OPEN; M06-F02-OVERRIDE_PRICE_GROUP; M06-F02-SET_MANUAL_PRICE; M06-F02-CREATE_BY_ROOM; M06-F02-ADD_ORDERER |
| M06-F03 | Xếp phòng và gán phòng | Lễ tân; Hệ thống | `ReservationRoom`; `ReservationRoomPrice` | M06-F03-VIEW; M06-F03-ASSIGN |
| M06-F04 | Sửa đơn | Lễ tân; Quản lý | `Reservation`; `ReservationRoom`; `ReservationRoomPrice` | M06-F04-EDIT; M06-F04-ADD_ROOM; M06-F04-EDIT_ROOM; M06-F04-CHANGE_PRICE_GROUP; M06-F04-EDIT_ROOM_PRICE; M06-F04-CHANGE_PARTNER; M06-F04-CHANGE_ROOM_TYPE; M06-F04-CHANGE_RENTAL_TYPE; M06-F04-EDIT_ACTUAL_CHECKIN; M06-F04-SHORTEN_STAY; M06-F04-CONFIRM_HOLD |
| M06-F05 | Check-in | Lễ tân | `ReservationRoom`; `Reservation`; `ReservationRoomPrice` | M06-F05-CHECKIN |
| M06-F06 | Đổi phòng | Lễ tân | `ReservationRoom`; `RoomMoveHistory`; `ReservationRoomPrice` | M06-F06-VIEW; M06-F06-MOVE_ROOM |
| M06-F07 | Check-out | Lễ tân; Hệ thống | `ReservationRoom`; `Reservation`; `ReservationRoomPrice` | M06-F07-CHECKOUT; M06-F07-EDIT_ACTUAL_CHECKOUT; M06-F07-SHORTEN_STAY; M06-F07-MANUAL_HOUR_PRICE |
| M06-F08 | Huỷ và NoShow | Lễ tân; Quản lý | `ReservationRoom`; `Reservation`; `ReservationRoomPrice` | M06-F08-CANCEL; M06-F08-NOSHOW; M06-F08-CHARGE_CANCEL_FEE; M06-F08-CANCEL_HOLD_ANY |
| M06-F09 | Khách trong phòng | Lễ tân; Hệ thống | `ReservationRoomCustomer`; `Reservation` | M06-F09-VIEW; M06-F09-ADD; M06-F09-ADD_NEW; M06-F09-EDIT; M06-F09-REMOVE; M06-F09-TOGGLE_NO_ID |
| M06-F10 | Hoàn tác Check-in | Quản lý; Lễ tân | `ReservationRoom`; `Reservation`; `ReservationRoomPrice` | M06-F10-UNDO_CHECKIN |
| M06-F11 | Thao tác hàng loạt trên phòng-đơn | Lễ tân; Nhân viên đặt phòng; Quản lý; Hệ thống | `ReservationRoom`; `Reservation`; `ReservationRoomPrice`; `ReservationRoomCustomer` | M06-F11-OPEN; M06-F11-PREVIEW; M06-F11-RUN; M06-F11-RETRY; M06-F11-RESUME; M06-F11-VIEW_LOG |
| M06-F12 | Xếp phòng tự động | Lễ tân; Hệ thống | `ReservationRoom`; `ReservationRoomPrice` | M06-F12-SUGGEST; M06-F12-APPLY |
| M06-F13 | Nhập danh sách khách từ file | Lễ tân; Hệ thống | `ReservationRoomCustomer`; `ReservationRoom` | M06-F13-UPLOAD; M06-F13-PREVIEW; M06-F13-APPLY |
| M06-F14 | Hoàn tác Check-out | Quản lý; Lễ tân | `ReservationRoom`; `Reservation`; `ReservationRoomPrice` | M06-F14-UNDO_CHECKOUT |
| M06-F15 | Hoàn tác Huỷ hoặc NoShow | Quản lý; Lễ tân | `ReservationRoom`; `Reservation`; `ReservationRoomPrice` | M06-F15-UNDO_CANCEL |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_xem-va-tim-don.md` | M06-F01 Xem và tìm đơn: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_tao-don.md` | M06-F02 Tạo đơn: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_xep-phong-va-gan-phong.md` | M06-F03 Xếp phòng và gán phòng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_sua-don.md` | M06-F04 Sửa đơn: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_check-in.md` | M06-F05 Check-in: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F06_doi-phong.md` | M06-F06 Đổi phòng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F07_check-out.md` | M06-F07 Check-out: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F08_huy-va-noshow.md` | M06-F08 Huỷ và NoShow: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F09_khach-trong-phong.md` | M06-F09 Khách trong phòng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F10_hoan-tac-check-in.md` | M06-F10 Hoàn tác Check-in: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F11_thao-tac-hang-loat-tren-phong-don.md` | M06-F11 Thao tác hàng loạt trên phòng-đơn: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F12_xep-phong-tu-dong.md` | M06-F12 Xếp phòng tự động: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F13_nhap-danh-sach-khach-tu-file.md` | M06-F13 Nhập danh sách khách từ file: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F14_hoan-tac-check-out.md` | M06-F14 Hoàn tác Check-out: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F15_hoan-tac-huy-hoac-noshow.md` | M06-F15 Hoàn tác Huỷ hoặc NoShow: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M06-F01 (37 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M06-F02 (47 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M06-F03 (27 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M06-F04 (55 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M06-F05 (34 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F06.md` | Điều kiện nghiệm thu của M06-F06 (17 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F07.md` | Điều kiện nghiệm thu của M06-F07 (48 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F08.md` | Điều kiện nghiệm thu của M06-F08 (30 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F09.md` | Điều kiện nghiệm thu của M06-F09 (44 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F10.md` | Điều kiện nghiệm thu của M06-F10 (17 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F11.md` | Điều kiện nghiệm thu của M06-F11 (27 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F12.md` | Điều kiện nghiệm thu của M06-F12 (8 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F13.md` | Điều kiện nghiệm thu của M06-F13 (16 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F14.md` | Điều kiện nghiệm thu của M06-F14 (12 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F15.md` | Điều kiện nghiệm thu của M06-F15 (10 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
