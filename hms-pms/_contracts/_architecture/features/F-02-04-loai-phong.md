---
id: F-02-04
name: Loại phòng
module: HotelConfig
module_no: 2
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F04_loai-phong.md, doc/modules/MOD-02_cau-hinh-khach-san/01_quy-tac-chung.md, A-10, A-59, A-60, A-65, D54]
tables:
  - sql-table/RoomType.sql | doc-ghi
  - sql-table/Room.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/RoomMoveHistory.sql | chi-doc
  - sql-table/TicketPriceForDay.sql | chi-doc
  - sql-table/TicketPriceForHour.sql | chi-doc
  - sql-table/TicketPriceEALCheckIn.sql | chi-doc
  - sql-table/NightAuditAvailability.sql | chi-doc
enums: []
open: []
---

# F-02-04 — Loại phòng

## Mục tiêu
Quản lý các hạng phòng của một khách sạn (ví dụ Standard, Deluxe). Loại phòng là đơn vị cấu hình giá ở MOD-04 và là thứ khách chọn khi đặt phòng theo hạng ở MOD-06; độc lập với khu vực và tầng. Là danh mục cấu hình (không đổi trạng thái hồ sơ, không thuộc key nào ở tệp luồng).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở đã có `Id` (A-10).

## Luồng chính
**Xem danh sách** (M02-F04-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) loại phòng của khách sạn đang mở, sắp theo `Order` tăng dần rồi `Code` [theo mặc định OQ-M02-022, SRS còn mở nhưng không làm đổi `trang_thai`].
2. Người dùng tìm theo `Code` hoặc `Name`, lọc Trạng thái (Tất cả, Sử dụng, Ngừng sử dụng), đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.

**Thêm** (M02-F04-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống; `GuestNumber` điền sẵn 2; `Order` điền sẵn bằng `Order` lớn nhất của các loại phòng cùng khách sạn cộng 1 (1 khi chưa có loại phòng); công tắc Trạng thái bật.
2. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ. Xoá trắng ô `Order` thì Lưu khoá và hệ thống không điền lại.
3. Bấm Lưu: máy chủ kiểm bắt buộc, độ dài, miền `GuestNumber` và `Order`, rồi trùng `Code` và `Name` trong khách sạn; có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi bản ghi kèm `HotelId`, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách (OQ-M02-021 đã đóng theo D89).

**Sửa** (M02-F04-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi.
3. Nếu công tắc Trạng thái đổi từ bật sang tắt: còn phòng đang Sử dụng thuộc loại thì chặn; không còn thì đếm tham chiếu, lớn hơn 0 thì hiện cảnh báo nêu số theo từng bảng, người dùng xác nhận mới ghi.
4. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách.

**Xoá** (M02-F04-DELETE)
1. Bấm Xoá: hệ thống đếm bản ghi đang tham chiếu (phòng, phòng-đơn kể cả lịch sử, lịch sử đổi phòng, dòng bảng giá, dòng số phòng trống đã chốt khi đóng ngày) bằng hàm đếm của nền tảng (DC-12).
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng chuyển sang Ngừng sử dụng.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, nạp lại danh sách; từ chối thì không xoá.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-04-1 | Mọi thao tác chỉ xử lý khách sạn đang mở: máy chủ đối chiếu `HotelId` của lệnh với bản ghi và từ chối khi sai (kể cả gọi thẳng API); `HotelId` không đổi sau khi tạo. | BR-M02-001, BR-M02-002, A-10 |
| R-02-04-2 | `Code` bắt buộc, tối đa 50 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu. | BR-M02-005, BR-M02-151 |
| R-02-04-3 | `Name` bắt buộc, tối đa 200 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu. | BR-M02-006, BR-M02-151 |
| R-02-04-4 | `Code` và `Name` mỗi cái duy nhất theo `HotelId`, không phân biệt hoa thường sau khi bỏ khoảng trắng đầu và cuối, tính cả loại phòng đã Ngừng sử dụng (chỉ mục duy nhất thường, không lọc theo `Status`). | BR-M02-005, BR-M02-006, A-60 |
| R-02-04-5 | Mã hoặc tên của loại phòng đã xoá thật được dùng lại; của loại phòng chỉ Ngừng sử dụng thì KHÔNG được dùng lại. | BR-M02-007 |
| R-02-04-6 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi dữ liệu; khi sửa, kiểm trùng loại trừ chính bản ghi đang sửa. | BR-M02-008 |
| R-02-04-7 | `GuestNumber` (sức chứa mặc định) bắt buộc, mặc định 2, số nguyên từ 1 đến 20; ngoài khoảng bị từ chối "Sức chứa phải là số nguyên từ 1 đến 20" ở giao diện lẫn máy chủ. | BR-M02-030, BR-M02-151 |
| R-02-04-8 | `Order` bắt buộc, quyết định thứ tự hiển thị, số nguyên từ 0 đến 9999, không bắt buộc duy nhất; ngoài khoảng bị từ chối "Thứ tự phải là số nguyên từ 0 đến 9999" ở giao diện lẫn máy chủ. | BR-M02-031, BR-M02-151 |
| R-02-04-9 | Khi mở dòng thêm, `Order` điền sẵn bằng `Order` lớn nhất của các loại phòng cùng khách sạn cộng 1 (1 khi chưa có loại phòng) và người dùng sửa được; hệ thống KHÔNG tự tăng khi lưu và KHÔNG điền lại khi người dùng xoá trắng ô. | BR-M02-031, OQ-M02-050 (đã đóng, D91) |
| R-02-04-10 | `RoomType` KHÔNG có cột mã loại phòng của kênh bán: ánh xạ nằm ở bảng riêng của module kết nối kênh bán. | D54, OQ-M02-039 (đã đóng) |
| R-02-04-11 | Chặn Ngừng sử dụng (tắt `Status`) khi loại phòng còn phòng đang Sử dụng; người dùng ngừng sử dụng lần lượt từng phòng rồi mới tới loại phòng. Từ 2026-12-26 (dev «ok làm theo mặc định»; review 2026-12-25 D-2): CHẶN thêm khi loại phòng còn phòng-đơn Booked hoặc Checkin: "Không ngừng sử dụng được: loại phòng đang có [n] phòng đã đặt hoặc đang ở" dưới ô Trạng thái, không ghi gì; áp cho cả Sửa và Ngừng sử dụng hàng loạt (dòng Lỗi của lô), máy chủ kiểm trong giao dịch ghi sau khi lấy khoá tồn phòng của khách sạn (cùng khoá với lệnh tạo đơn, review kiến trúc K2-3). | BR-M02-012, BR-M02-032, dev 2026-12-26; câu thông báo [AI đề xuất] |
| R-02-04-12 | Ngừng sử dụng khi hàm đếm tham chiếu (DC-12) lớn hơn 0 (còn phòng đã Ngừng sử dụng, phòng-đơn lịch sử, lịch sử đổi phòng, dòng bảng giá hoặc dòng số phòng trống đã chốt khi đóng ngày): hiện cảnh báo nêu số theo từng bảng, chỉ ghi khi người dùng xác nhận, từ chối thì không ghi. | BR-M02-010, DC-12; thêm lịch sử đổi phòng và dòng số phòng trống đã chốt [AI đề xuất: theo `sql-table/`, soát chéo Q-73] |
| R-02-04-13 | Loại phòng chỉ xoá thật khi DC-12 đếm không còn phòng, phòng-đơn (kể cả lịch sử), lịch sử đổi phòng, dòng bảng giá hay dòng số phòng trống đã chốt khi đóng ngày nào tham chiếu; ngược lại chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng; đếm bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật. | BR-M02-032, BR-M02-010, BR-M02-011; thêm lịch sử đổi phòng và dòng số phòng trống đã chốt [AI đề xuất: theo `sql-table/`, soát chéo Q-73] |
| R-02-04-20 | Danh sách tham chiếu logic (bảng, cột) tới `RoomType` mà DC-12 đếm theo DDL hiện tại gồm: `Room.RoomTypeId`, `ReservationRoom.RoomTypeId`, `RoomMoveHistory.FromRoomTypeId` và `ToRoomTypeId`, `TicketPriceForDay.RoomTypeId`, `TicketPriceForHour.RoomTypeId`, `TicketPriceEALCheckIn.RoomTypeId`, `NightAuditAvailability.RoomTypeId`; nền tảng đăng ký đủ các cột này (A-60: không có khoá ngoại vật lý). Thêm `ChannelRoomMap.RoomTypeId`: loại phòng đang ghép với Hotel Link thì không xoá được (R-16-02-9). | DC-12, A-60 [AI đề xuất: lập danh sách từ `sql-table/`, soát chéo Q-73], A-255 |
| R-02-04-14 | `Status` mặc định true khi thêm. Loại phòng Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo phòng, đặt phòng và lập bảng giá nhưng vẫn hiện đúng ở dữ liệu lịch sử đã gắn nó. | BR-M02-009 |
| R-02-04-15 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo; `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; dữ liệu nạp ghi `CreatedUser` = 0. | BR-M02-013, A-59 |
| R-02-04-16 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M02-004 |
| R-02-04-17 | Danh sách phân trang, tìm `Code` hoặc `Name`, lọc `Status`, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100; thứ tự mặc định `Order` tăng dần rồi `Code` (SRS OQ-M02-022 còn mở). | LF-M02-01, DC-14, OQ-M02-022 |
| R-02-04-18 | Chức năng KHÔNG phát sự kiện: Ngừng sử dụng chỉ được khi không còn phòng đang Sử dụng nên không đổi số phòng cho thuê (EV-31 chỉ phát từ chức năng Phòng). | BR-M02-134, BR-M02-012 [AI đề xuất] |
| R-02-04-19 | Không có dữ liệu khởi tạo cho `RoomType`: quản trị viên tự tạo loại phòng của từng khách sạn (hoặc sao chép từ khách sạn khác ở F-02-15). | A-58 |
| R-02-04-21 | Mã (`Code`) KHÔNG đổi được sau khi tạo (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã (biểu tượng khoá). Tạo nhầm mã thì Ngừng sử dụng, hoặc Xoá khi chưa có tham chiếu, rồi tạo bản ghi mới. | dev 2026-12-09, A-60 |
| R-02-04-22 | Loại phòng có cờ **Không lưu trú** (mặc định Tắt), dùng cho phòng cho thuê không ở qua đêm như hội trường. Bật thì Check-in không bắt khách kèm giấy tờ (R-06-05-32) và không lập hồ sơ khai báo lưu trú (R-07-01-52). Phòng vẫn thuộc khu loại Khách sạn, vẫn hiện trên sơ đồ phòng, đặt phòng và ghi dịch vụ như phòng thường. | A-186 |
| R-02-04-23 | CHẶN đổi cờ **Không lưu trú** (bật lẫn tắt) khi loại phòng còn phòng-đơn Booked hoặc Checkin: "Không đổi được ô Không lưu trú: loại phòng đang có [n] phòng-đơn đã đặt hoặc đang ở", không ghi gì; máy chủ kiểm, kể cả khi gọi thẳng API. Thêm mới loại phòng thì đặt cờ tuỳ ý. | A-188 (dev 2026-12-14); câu thông báo [AI đề xuất] |
| R-02-04-24 | Loại phòng **Không lưu trú** đứng NGOÀI công suất của báo cáo (Báo cáo doanh thu, Báo cáo vận hành, Tổng quan, Đóng ngày, hàng công suất của Sơ đồ phòng; ô lọc «Loại phòng» của báo cáo công suất không liệt kê loại này): không tính vào phòng khả dụng, phòng-đêm bán, doanh thu phòng, công suất, ADR, RevPAR. Tiền phòng của loại này hiện ở dòng / cột riêng «Doanh thu không lưu trú»; tổng doanh thu không đổi. Báo cáo đọc cờ HIỆN HÀNH của loại phòng (đổi cờ thì kỳ cũ tính theo cờ mới); số chốt đóng ngày đã ghi không bị sửa (A-238). | A-238 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code` hoặc `Name` rỗng (kể cả toàn khoảng trắng) | REQUIRED | "Mã không được để trống" / "Tên không được để trống" dưới trường, không ghi |
| Vượt độ dài | LENGTH | "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" dưới trường, không ghi [AI đề xuất câu chữ] |
| `GuestNumber` ngoài 1..20 hoặc không nguyên | GUEST_NUMBER_INVALID | "Sức chứa phải là số nguyên từ 1 đến 20" dưới ô, không ghi |
| `Order` trống, ngoài 0..9999 hoặc không nguyên | ORDER_INVALID | "Thứ tự phải là số nguyên từ 0 đến 9999" dưới ô, không ghi |
| Trùng `Code` hoặc `Name` trong khách sạn | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng trường, không ghi |
| `HotelId` của lệnh khác khách sạn của bản ghi | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Ngừng sử dụng khi còn phòng đang Sử dụng | CHILD_ACTIVE | Chặn, nêu số phòng đang Sử dụng [AI đề xuất câu chữ] |
| Ngừng sử dụng khi còn phòng-đơn Booked hoặc Checkin của loại phòng | STAY_ACTIVE | Chặn dưới ô Trạng thái: "Không ngừng sử dụng được: loại phòng đang có [n] phòng đã đặt hoặc đang ở", không ghi (R-02-04-11) [AI đề xuất tên mã và câu chữ; dev 2026-12-26] |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; luật mới] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi loại phòng của khách sạn đang mở; không thấy loại phòng của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F04-VIEW, -ADD, -EDIT, -DELETE.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `RoomType` | SELECT | `Id`, `Code`, `Name`, `GuestNumber`, `Order`, `Status`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`) |
| `RoomType` | INSERT | `HotelId`, `Code`, `Name`, `GuestNumber`, `Order`, `Status`, `CreatedDate`, `CreatedUser` |
| `RoomType` | UPDATE | `Code`, `Name`, `GuestNumber`, `Order`, `Status`, `UpdatedDate`, `UpdatedUser` (không đổi `HotelId`) |
| `RoomType` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu |
| `Room` | SELECT COUNT | `RoomTypeId` — đếm phòng đang Sử dụng (chặn Ngừng sử dụng) và đếm tham chiếu (DC-12) |
| `ReservationRoom` (MOD-06) | SELECT COUNT (qua DC-12) | `RoomTypeId` — đếm phòng-đơn kể cả lịch sử |
| `RoomMoveHistory` (MOD-06) | SELECT COUNT (qua DC-12) | `FromRoomTypeId`, `ToRoomTypeId` — đếm lịch sử đổi phòng |
| `TicketPriceForDay`, `TicketPriceForHour`, `TicketPriceEALCheckIn` (MOD-04) | SELECT COUNT (qua DC-12) | `RoomTypeId` — đếm dòng bảng giá |
| `NightAuditAvailability` (MOD-11) | SELECT COUNT (qua DC-12) | `RoomTypeId` — đếm dòng số phòng trống đã chốt khi đóng ngày |

Các bảng của module khác tham chiếu tới `RoomType` đã có ở `sql-table/` (MOD-06 A-70, MOD-04 A-68, MOD-11 A-68) nên hàm đếm DC-12 của nền tảng tính chúng, đếm qua danh sách tham chiếu logic (bảng, cột) do nền tảng đăng ký (A-60: không có khoá ngoại vật lý); MOD-02 chỉ nhận kết quả đếm, các bảng đó được khai ở `tables:` là chỉ đọc. Không phát sự kiện.

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F04_loai-phong`); vị trí tab lấy từ bố cục 7 tab ở `00_index` của SRS. **SRS chỉ mô tả bằng chữ (tab, nút, cột), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Danh sách loại phòng (`list`, nội dung của tab 5 "Loại phòng" trong hộp cấu hình khách sạn của F-02-01) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-md`, dùng chung) → **Xoá** (hộp sửa hoặc menu dòng) → M3 Xác nhận xoá (`confirm`, `dialog-sm`); đổi công tắc Trạng thái từ bật sang tắt khi chỉ còn tham chiếu đã ngừng → M4 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`). Tắt công tắc khi còn phòng đang Sử dụng: hộp M2 giữ mở và hiện lỗi chặn. Nút **Lịch sử** mở nhật ký thao tác của lõi. Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách loại phòng.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Sử dụng · Ngừng sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Thứ tự · Mã · Tên · Sức chứa · Trạng thái (pill có viền) · Ngày tạo · Ngày sửa. Hàng tìm ở tiêu đề cột (Mã, Tên, Sức chứa, Trạng thái); sắp xếp mặc định `Order` tăng dần rồi `Code`; phân trang 50 dòng (tối đa 100). Cột tác vụ: `Sửa`; menu ⋮: `Lịch sử`, `Xoá` (cuối, đỏ). Rỗng chưa có dữ liệu: "Chưa có loại phòng" + nút "Thêm loại phòng"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa (`dialog-md`).** Form 5 ô chia 2 nhóm có tiêu đề. Nhóm "Thông tin chính": Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200). Nhóm "Thiết lập": Sức chứa* (số nguyên 1–20, điền sẵn 2), Thứ tự* (số nguyên 0–9999, điền sẵn lớn nhất cộng 1; xoá trắng thì Lưu khoá), Trạng thái (công tắc, bật sẵn). Khi công tắc bị chặn vì còn phòng đang Sử dụng: `g-note` nêu số phòng đang Sử dụng. Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng`, `Xoá` (chỉ khi sửa), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô.

**M3 / M4.** M3: "Xoá loại phòng [Tên]?", câu hậu quả "Loại phòng chưa có phòng, đơn hay bảng giá nào tham chiếu; xoá xong mã và tên dùng lại được", nút `Xoá` / `Huỷ`. M4: "Ngừng sử dụng loại phòng [Tên]?", nêu số bản ghi còn tham chiếu theo từng bảng, nút `Ngừng sử dụng` / `Huỷ`.

**Hình phác (M1 / M2).**
```
 M1                                                         M2 (md)
 [Thêm mới] [Lịch sử]    Tất cả | Sử dụng | Ngừng           Loại phòng
 STT Thứ tự Mã    Tên       Sức chứa Trạng thái               -- Thông tin chính --
  1  1      STD   Standard  2        Sử dụng                  Mã*   [ DLX         ]
  2  5      DLX   Deluxe    3        Sử dụng                  Tên*  [ Deluxe      ]
  ...                                                          -- Thiết lập --
                                                              Sức chứa* [ 3 ]
                                                              Thứ tự*   [ 6 ]
                                                              Trạng thái (●)
                                                              [Xoá]          [Đóng] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-04-1 | Thêm / sửa bằng hộp thoại `form-dialog` `dialog-md` (điểm chung C4), thay "dòng sửa tại chỗ" của SRS; khung FE không có kiểu sửa tại chỗ trên dòng (đã tìm, không thấy) | Giữ sửa tại chỗ: dựng điều khiển mới, cần ngoại lệ có tên (chưa kiểm khả thi) |
| UI-02-04-2 | Tìm ở **tiêu đề cột** (Mã, Tên, Sức chứa) — thay "ô tìm nhanh" của SRS (điểm chung C1) | Thêm ô "Tìm nhanh" chung: trái luật L4, cần ngoại lệ có tên |
| UI-02-04-3 | Không có Xuất / Nhập Excel (điểm chung C3) | Thêm `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export` |
| UI-02-04-4 | Sức chứa là ô số nguyên 1–20 có nút tăng giảm, điền sẵn 2 | Ô chọn 1..20: gọn nhưng không nhập tay được |
| UI-02-04-5 | Thứ tự điền sẵn lúc mở hộp thêm = lớn nhất cộng 1; xoá trắng thì Lưu khoá, không điền lại (BR-M02-031) | Tự điền lại khi để trống: trái chữ SRS |
| UI-02-04-6 | M1 là nội dung của tab 5 trong hộp cấu hình khách sạn; vị trí cuối do F-02-01 quyết | Màn riêng trong menu: F-02-01 phải bỏ tab này |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- OQ-M02-022 (SRS, thứ tự sắp xếp mặc định) còn mở nhưng không làm đổi `trang_thai` theo A-65; đang dùng `Order` tăng dần rồi `Code`.
- Đã sửa theo soát chéo 2026-11-21 (mặc định ◐ của AI, dev đã duyệt gộp theo mặc định ngày 2026-11-21 (A-81)): DC-12 đếm thêm `NightAuditAvailability.RoomTypeId`, `RoomMoveHistory.FromRoomTypeId` và `ToRoomTypeId` (R-02-04-12, R-02-04-13, R-02-04-20); khai các bảng đó ở `tables:`; nhãn bộ lọc "Ngừng sử dụng".
