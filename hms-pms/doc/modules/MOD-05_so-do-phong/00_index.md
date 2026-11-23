---
id: MOD-05
type: module-spec
title: Sơ đồ phòng và buồng phòng
version: 0.17
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: per_hotel
depends_on: [MOD-01, MOD-02, MOD-03, MOD-06, MOD-11]
used_by: []
actors: [Lễ tân, Nhân viên buồng phòng, GM, Hệ thống]
functions: [M05-F01, M05-F02, M05-F03, M05-F04]
sources:
  - _session/sources/docs/05_DatPhongLuuTru/02_RoomPlan.md.md
  - _session/sources/docs/05_DatPhongLuuTru/00_TongQuan.md.md
  - _session/sources/docs/05_DatPhongLuuTru/01_Reservation.md.md
  - _session/sources/docs/02_DanhMuc/01_Hotel.md.md
  - _session/sources/docs/M18_BaoCaoDashboard.md.md
  - _session/sources/docs/UX_PhanTichManHinh.md__2.md
  - _session/sources/docs/UX_PhanTichManHinh.md__4.md
  - _session/sources/docs/M15_QA_KeHoachKiemThu.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__2.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/M9_QuyTacValidate.md.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
updated: 2026-11-20
---

# MOD-05 Sơ đồ phòng và buồng phòng

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Cho lễ tân, nhân viên buồng phòng và GM nhìn toàn bộ phòng của khách sạn đã chọn theo hai kiểu: Lịch phòng (phòng theo ngày, kiểu A) và Bảng phòng theo khu và tầng (kiểu B, chính là báo cáo Bảng buồng phòng); cả hai nhóm phòng theo khu rồi tầng, thu gọn được và chỉ tải nhóm đang mở để chạy được với khách sạn vài trăm phòng (D31, DC-14). Từ đó mở đơn, tạo đơn kéo thả cho khách vãng lai (một hoặc nhiều phòng) và cập nhật trạng thái buồng phòng (Dirty, Cleaning, Clean, Inspected, DoNotDisturb) cho một hoặc nhiều phòng, kể cả trên màn hình nhỏ. Module là chủ duy nhất của ba cột `Room.HousekeepingStatus`, `Room.HousekeepingNote` và `Room.HousekeepingUpdatedAt` (SM-04, GAP-15). |
| Phạm vi dữ liệu | Riêng theo khách sạn đã chọn, chọn rồi không đổi (D13). Module ghi đúng ba cột của `Room`: `HousekeepingStatus`, `HousekeepingNote` và `HousekeepingUpdatedAt`. Phòng-đơn, đơn, khoá phòng, đối tác (chỉ đối tác của khách sạn đang chọn, D75), ngày hệ thống chỉ đọc qua khung nhìn của module chủ; tạo đơn chỉ qua CMD-01. Mọi danh sách phòng và phòng-đơn phân trang ở máy chủ (DC-14). |
| Tác nhân | Lễ tân (xem sơ đồ, mở đơn, tạo đơn kéo thả một hoặc nhiều phòng); nhân viên buồng phòng (xem Bảng phòng, cập nhật trạng thái buồng phòng của một hoặc nhiều phòng); GM (xem); Hệ thống (nhận EV-08, EV-04 và EV-27 đồng bộ để đặt Dirty hoặc trả trạng thái; nhận EV-10 không đồng bộ khi CF-27 bật; trả kết quả kiểm NA-35 khoá phòng quá hạn khi MOD-11 đóng ngày, BR-M05-097). Vai trò nào dùng nút nào do core cấu hình sau, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | MOD-01 (hình thức thanh toán, nguồn đặt phòng, nhãn ghi chú nâng cao qua VW-10); MOD-02 (VW-07: khu vực, tầng, loại phòng, phòng, khoá phòng kèm ba cột hiệu lực `EffectiveFrom`, `EffectiveTo`, `IsOverdue` và hai cột người ghi `CreatedUser`, `CreatedDate`, giờ chuẩn nhận và trả phòng, tham số vận hành CF-10, CF-11, CF-12, CF-27 và CF-31); MOD-03 (VW-09 kèm `HotelId` của khách sạn đang chọn: tìm đối tác, nhóm nguồn khách, email, điện thoại của đối tác; chỉ trả bản ghi của khách sạn đó, D75; chỉ nhóm (a) của VW-09, không đọc cột của `Customer`, BR-M05-104); MOD-06 (VW-02 dạng theo khách sạn và khoảng ngày kèm bộ đếm (gồm `BookedExclDueOutRooms`) và dạng theo danh sách phòng, VW-03 phân trang có lọc theo danh sách phòng, khoảng ngày giao và dạng đếm theo ngày nhận, VW-04 lọc `BookingReference` theo chuỗi chứa, VW-21 họ tên khách đang ở lọc theo danh sách `ReservationRoomId`, CMD-01 cùng các sự kiện EV-04, EV-08 và EV-27); MOD-11 (VW-01: ngày hệ thống; sự kiện EV-10; cổng GATE-05, nơi MOD-05 đăng ký kiểm NA-35). MOD-05 không đọc giá: giá do MOD-06 chốt khi nhận CMD-01. |
| Được dùng bởi | Không module nào khai `depends_on` tới MOD-05 (`used_by` rỗng); các điểm nối chỉ theo cột công bố, sự kiện và cổng: MOD-06 đọc `HousekeepingStatus` qua VW-07 để cảnh báo mềm khi Check-in (XF-04 bước 5, GAP-22) và đọc `HousekeepingStatus`, `HousekeepingUpdatedAt` để hiện dòng "Buồng phòng đã đánh dấu" ở hộp thoại Check-out và để mang `PrevHousekeepingStatus` trong EV-08 và EV-27 (XF-10 bước 1); MOD-05 tự đăng ký thao tác cập nhật buồng phòng nhiều phòng vào khung lô (EP-16) và MOD-06 chỉ hiện thao tác này ở hộp thoại đơn; MOD-15 đọc cùng các cột cho báo cáo; EV-16 chưa có bên nhận, giữ làm điểm gắn (EP-04). MOD-11 chạy kiểm NA-35 của MOD-05 trong GATE-05 khi đóng ngày (BR-M05-097). |
| Không làm | Không gắn hoặc gỡ nhãn ghi chú nâng cao cho phòng, không khoá, gia hạn hoặc mở khoá phòng (thuộc MOD-02, GATE-08). Không sửa, dời, huỷ, Check-in, Check-out đơn (thuộc MOD-06). Không tạo đơn theo hạng phòng (thuộc MOD-06, XF-02). Không tự suy hiệu lực khoá phòng (MOD-02 làm chủ, đọc qua VW-07). Không nhận EV-02, EV-03, EV-09, EV-11, EV-20, EV-21, EV-25 và EV-28: sơ đồ làm mới bằng đọc VW-02, VW-03 và VW-07. Không xuất file, không in. Không có báo cáo tổng hợp nhiều khách sạn (D21). Không hiển thị số giấy tờ của khách (BR-M05-015, phạm vi của màn hình). Báo cáo Bảng buồng phòng không lặp ở MOD-15. Không làm đồ thất lạc và kiểm minibar trước Check-out (EP-17, EP-20: giai đoạn 1 chưa làm). Không chặn đóng ngày vì khoá phòng quá hạn (kiểm NA-35 chỉ cảnh báo) và không đóng hay gia hạn khoá (BR-M05-099). |
| Bản gần nhất | Bản 0.17 (R13b, hợp đồng 0.4.47, K6-07): AC-M05-158 đặt CF-30 của khách sạn là 24 giờ ở phần Cho vì dùng Mở lại ngày (mặc định 0 chặn mọi lần Mở lại ngày). Bản 0.16 (R13, hợp đồng 0.4.46, D93): CF-27 mặc định Bật nên đóng ngày mặc định đặt Dirty phòng đang ở (BR-M05-091, AC-M05-159); đơn tạm giữ vẫn là phòng-đơn Booked, phòng hiện Đã đặt (BR-M05-008, AC-M05-160); các AC đang dùng CF-27 đã nêu rõ giá trị cấu hình. Bản 0.15 (R11, hợp đồng 0.4.45, kiểm lại V1): AC-M05-147 tách số EV-16 trước và sau Thử lại (296 rồi 300, K1-03); AC-M05-131 dựng lại phòng thuê giờ ở phòng Sắp trả để không vi phạm INV-15 (K1-04); `RequestId` sinh một lần cho mỗi ý định thao tác và mã lô con theo lần xác nhận (BR-M05-070, BR-M05-107, DC-08 và DC-13 bản 0.4.45). Bản 0.14 (R10b, hợp đồng 0.4.44): ô Trống là phần dư và khác `FreeRooms`, năm bộ đếm số phòng của VW-02 chỉ đếm phòng thuộc tập cho thuê còn `HeldRooms` gồm phòng-đơn của phòng ngoài tập nên không dùng cho ô đếm (đóng OQ-M05-035); Thử lại cập nhật chính `BatchOperation` và phát EV-26 mới, `ERR-BUSY` của dòng không dừng lô, mã chống lặp lô con và nút Tiếp tục khớp hợp đồng (đóng OQ-M05-036, OQ-M05-037); Mở lại ngày không hoàn tác Dirty của EV-10 (AC-M05-158, OQ-M05-041). Bản 0.13 (D91, R10, hợp đồng 0.4.43, duyệt lại R9): `InHouseRooms` loại phòng của `DueOutRooms`, cách đếm thuê giờ và ô Trống là phần dư không lấy từ `FreeRooms`; phòng Hỏng chỉ trừ ở bộ đếm đã đếm; lọc VW-03 theo 50 `RoomId` là ngoại lệ có tên của DC-14; họ tên khách đọc VW-21; thuê giờ thiếu bảng giá giờ hiện nguyên văn thông điệp của MOD-06, giá thủ công khoá khi thuê giờ và đã gồm thuế phí; danh sách tham số CMD-01 đủ; `ERR-BUSY` cho lệnh buồng phòng và tạo đơn; mã chống lặp mỗi lô con, bảng kết quả gộp và nút Tiếp tục lô Dừng do `ERR-DAY`; phòng ngoài tập cho thuê còn đơn mở (câu hỏi 1 của R9 chọn A); giờ mặc định thuê giờ, thanh thuê giờ cùng ngày, bảng màu, cận ngày đầu, ghi chú buồng phòng cắt đầu cuối, EV-10 loại phòng vừa Check-in. Số liệu: 4 chức năng, 111 quy tắc BR, 160 điều kiện AC, 41 điểm mở OQ |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M05-F01 | Lịch phòng (kiểu A) | Lễ tân; GM; Nhân viên buồng phòng | `Room`; `RoomType`; `Zone`; `RoomBlock`; `ReservationRoom`; `Reservation` (đọc) | M05-F01-VIEW; M05-F01-OPEN_RESERVATION; M05-F01-OPEN_CREATE_FORM |
| M05-F02 | Bảng phòng theo tầng (kiểu B) | Nhân viên buồng phòng; Lễ tân; GM | `Room`; `Zone`; `Floor`; `RoomType`; `RoomBlock`; `RoomAdvancedNote`; `ReservationRoom`; `Reservation` (đọc) | M05-F02-VIEW; M05-F02-VIEW_ROOM; M05-F02-OPEN_RESERVATION |
| M05-F03 | Cập nhật trạng thái buồng phòng | Nhân viên buồng phòng; Lễ tân; GM; Hệ thống | `Room` (ghi `HousekeepingStatus`, `HousekeepingNote`, `HousekeepingUpdatedAt`) | M05-F03-VIEW; M05-F03-EDIT; M05-F03-EDIT_BULK; M05-F03-RETRY_BULK; M05-F03-RESUME_BULK; M05-F03-EDIT_QUICK |
| M05-F04 | Tạo đơn kéo thả cho khách vãng lai | Lễ tân | `Reservation`; `ReservationRoom` (tạo qua CMD-01 của MOD-06) | M05-F04-SELECT_RANGE; M05-F04-ADD; M05-F04-ADD_AND_OPEN; M05-F04-SET_MANUAL_PRICE |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_lich-phong-kieu-a.md` | M05-F01 Lịch phòng (kiểu A): màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_bang-phong-theo-tang-kieu-b.md` | M05-F02 Bảng phòng theo tầng (kiểu B): màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_cap-nhat-trang-thai-buong-phong.md` | M05-F03 Cập nhật trạng thái buồng phòng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_tao-don-keo-tha-cho-khach-vang-lai.md` | M05-F04 Tạo đơn kéo thả cho khách vãng lai: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M05-F01 (39 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M05-F02 (26 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M05-F03 (41 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M05-F04 (34 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
