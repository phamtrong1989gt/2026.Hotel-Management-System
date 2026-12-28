---
id: F-03-01
name: Nhóm nguồn khách
module: CustomerPartner
module_no: 3
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §4 §2.12, doc/modules/MOD-03_khach-hang-doi-tac/04_F01_nhom-nguon-khach.md, doc/modules/MOD-03_khach-hang-doi-tac/01_quy-tac-chung.md, A-10, A-56, A-59, A-60, A-65, A-67, A-68, Q-60, DC-12, VW-09, XF-01, INV-10, INV-37, D75, D76, D93, OQ-M03-001, OQ-M03-002, OQ-M03-010, OQ-M03-035, OQ-M03-036]
tables:
  - sql-table/PartnerGroup.sql | doc-ghi
  - sql-table/Partner.sql | chi-doc
  - sql-table/TicketPriceForDay.sql | chi-doc
  - sql-table/TicketPriceForHour.sql | chi-doc
  - sql-table/TicketPriceEALCheckIn.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: []
open: []
---

# F-03-01 — Nhóm nguồn khách

> **Thuật ngữ:** «nhóm nguồn khách» (`PartnerGroup`) giữ trong đặc tả — **hiển thị: Nhóm đối tác** (dev chốt 2026-12-03, Q1 — `modules/Reservation/_session/decisions.md` #93; câu báo lỗi / nhật ký / tiêu đề cột xuất của BE đã đổi chữ, tên mã / mã lỗi / tên cột giữ nguyên).

## Mục tiêu
Quản lý danh mục nhóm nguồn khách (kênh bán) của MỘT khách sạn: Khách lẻ, Đại lý, OTA, Khách quen hoặc Công ty… Nhóm nguồn khách là khoá tra bảng giá mặc định khi đặt phòng (MOD-04) và là nhóm mà mỗi đối tác (F-03-02) thuộc về; nhóm có cờ `IsOta` để MOD-09 đặt người mua mặc định của hoá đơn đơn OTA. Là danh mục cấu hình (không đổi trạng thái hồ sơ, không thuộc key nào ở tệp luồng; luồng 12, §4), riêng theo khách sạn: nhóm của hai khách sạn là hai bản ghi độc lập (D75).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Đã có khách sạn đang mở (A-10; khách sạn tương ứng một đơn vị của lõi, A-56). "Khách sạn chọn lúc mở" của SRS = khách sạn đang mở ở phía khách: là khách sạn GHI của chức năng và không đổi trong chức năng.
- Khách sạn mới KHÔNG có sẵn nhóm nào: quản trị viên tạo tay ở từng khách sạn (R-03-01-21).

## Luồng chính
**Xem danh sách** (M03-F01-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) nhóm của khách sạn đang mở, sắp theo `Id` giảm dần [theo mặc định OQ-M03-010].
2. Người dùng tìm theo `Code` hoặc `Name`, lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng), đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.
3. Người dùng đổi ô Khách sạn ở bộ lọc để xem nhóm của khách sạn khác (mỗi lần MỘT khách sạn, danh sách chọn chỉ có khách sạn Sử dụng): khác khách sạn đang mở thì màn CHỈ ĐỌC, hiện nhãn "Đang xem khách sạn <tên> (chỉ đọc)" và khoá mọi nút ghi; đổi lại về khách sạn đang mở thì nút ghi bật lại (BR-M03-138).

**Thêm** (M03-F01-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống, công tắc Trạng thái bật, ô tick Nhóm OTA không tick.
2. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm khách sạn của lệnh, bắt buộc, độ dài, rồi trùng `Code` và `Name` trong khách sạn; có lỗi thì hiện dưới đúng trường, không ghi. Không có cảnh báo trùng mềm.
4. Hợp lệ: ghi bản ghi kèm `HotelId`, `CreatedDate`, `CreatedUser`; lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách [theo mặc định OQ-M03-010].

**Sửa** (M03-F01-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại.
2. Đổi trường (kể cả `Code`, cờ Nhóm OTA, công tắc Trạng thái), bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi.
3. Ghi: điền `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký (mỗi trường đổi một dòng); đóng hộp thoại, nạp lại danh sách. Tắt công tắc Trạng thái không bị chặn và không có hộp cảnh báo (R-03-01-12).

**Xoá** (M03-F01-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống đếm bản ghi tham chiếu nhóm bằng hàm đếm của nền tảng (DC-12): `Partner`, `Reservation` (MOD-06) và ô giá của MOD-04 (giá theo ngày, giá theo giờ, phụ phí đến sớm và về muộn).
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng chuyển sang Ngừng sử dụng.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

## Quy tắc nghiệp vụ
> **Giai đoạn bộ sinh #18 (dev chốt 2026-11-23 — `_session/decisions.md` A-93):** ô Khách sạn ở bộ lọc = đọc chéo tường minh CHỈ-ĐỌC (ghi chỉ ở khách sạn của vai trò, 403 nếu khác); danh sách chuẩn đầy đủ; Ngừng sử dụng không cảnh báo đếm. Quy tắc dưới đây GIỮ NGUYÊN làm nguồn chân lý.

| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-03-01-1 | Mọi thao tác ghi chỉ xử lý khách sạn đang mở: máy chủ đối chiếu `HotelId` của lệnh với `HotelId` của bản ghi và từ chối khi sai (kể cả gọi thẳng API); `HotelId` bất biến sau khi tạo. | BR-M03-001, BR-M03-136, A-10 |
| R-03-01-2 | Ô Khách sạn ở bộ lọc cho xem nhóm của khách sạn khác, mỗi lần MỘT khách sạn, danh sách chọn chỉ có khách sạn Sử dụng (VW-07); khi khác khách sạn đang mở thì màn chỉ đọc: khoá Thêm mới, Sửa, Xoá, Lưu và hiện "Đang xem khách sạn <tên> (chỉ đọc)". Đổi ô này không đổi `HotelId` của bản ghi nào và không đổi khách sạn ghi; máy chủ vẫn từ chối lệnh ghi mang `HotelId` khác khách sạn đang mở. **ĐỔI 2026-12-28 theo dev (A-243):** máy chủ chỉ cho xem khách sạn đang Sử dụng mà người dùng CÓ VAI TRÒ (danh sách chọn cũng vậy); khách sạn khác thì từ chối «Khách sạn không hợp lệ», cùng một câu với khách sạn không tồn tại hay đã Ngừng. | BR-M03-138, D76, OQ-M03-036 (đã đóng), A-10, A-243 |
| R-03-01-3 | `Code` bắt buộc, tối đa 50 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu (CHECK ở DB là lưới an toàn: không rỗng, đã bỏ khoảng trắng đầu cuối). SRS không đặt tập ký tự cho `Code` của MOD-03. | BR-M03-004, A-60, [AI đề xuất] (bỏ khoảng trắng ở máy chủ) |
| R-03-01-4 | `Name` bắt buộc, tối đa 200 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu. | BR-M03-006, A-60, [AI đề xuất] (bỏ khoảng trắng ở máy chủ) |
| R-03-01-5 | `Code` duy nhất vĩnh viễn trong MỘT khách sạn (cùng `HotelId`), kể cả nhóm đã Ngừng sử dụng; so không phân biệt hoa thường sau khi bỏ khoảng trắng đầu và cuối ("ota " trùng "OTA"); ràng buộc duy nhất thường, KHÔNG lọc theo `Status`. | BR-M03-005, INV-10, A-60 |
| R-03-01-6 | `Name` duy nhất vĩnh viễn trong MỘT khách sạn, chặn cứng, cùng cách so sánh và phạm vi với `Code`, kể cả nhóm đã Ngừng sử dụng (chốt 2026-09-08). | BR-M03-007, INV-10, A-60 |
| R-03-01-7 | Mã hoặc tên của nhóm đã xoá thật được dùng lại; của nhóm chỉ Ngừng sử dụng thì KHÔNG được dùng lại. | BR-M03-008 |
| R-03-01-8 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi dữ liệu; khi sửa, kiểm trùng loại trừ chính nhóm đang sửa. Hai nhóm ở hai khách sạn khác nhau được trùng mã. | BR-M03-009, BR-M03-136 |
| R-03-01-9 | Khi sửa, Mã (`Code`) KHÔNG đổi được sau khi tạo (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã (biểu tượng khoá). Tạo nhầm mã thì Ngừng sử dụng, hoặc Xoá khi chưa có tham chiếu, rồi tạo bản ghi mới. Các trường còn lại sửa được; đối tác, đơn và bảng giá đã gắn nhóm vẫn trỏ đúng nhóm theo `Id`. | BR-M03-010, dev 2026-12-09 |
| R-03-01-10 | `Status` mặc định true (Sử dụng) khi thêm. | BR-M03-011, OQ-M03-002 [CẦN XÁC NHẬN] |
| R-03-01-11 | Nhóm Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo mới ở module khác (chọn nhóm cho đối tác, chọn nhóm khi tạo đơn, chọn nhóm khi lập bảng giá) nhưng vẫn hiện đúng ở dữ liệu lịch sử và báo cáo đã gắn nó. | BR-M03-012 |
| R-03-01-12 | Tắt `Status` (Sử dụng → Ngừng sử dụng) KHÔNG bị chặn: SRS MOD-03 chỉ ẩn nhóm khỏi danh sách chọn mới; còn đơn đang mở thì hỏi trước (R-03-01-24, dev 2026-12-28, thay phần «không có cảnh báo»); NGOẠI LỆ duy nhất: nhóm đang chứa đối tác mặc định (R-03-01-23, dev 2026-12-09). | BR-M03-012, [AI đề xuất] (SRS không nêu cảnh báo) |
| R-03-01-13 | Xoá: đếm tham chiếu bằng DC-12 ở `Partner.PartnerGroupId`, `Reservation.PartnerGroupId` (MOD-06) và `PartnerGroupId` của ô giá MOD-04 (`TicketPriceForDay`, `TicketPriceForHour`, `TicketPriceEALCheckIn`); đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" (N là tổng đếm được) và chỉ cho Ngừng sử dụng. | BR-M03-013, DC-12 |
| R-03-01-14 | Đếm bằng 0 thì luôn hiện hộp thoại xác nhận rồi xoá thật; từ chối thì không xoá, giữ hộp sửa. | BR-M03-014 |
| R-03-01-15 | KHÔNG có lớp giá hay cột giá riêng theo đối tác: muốn ưu đãi riêng cho một đối tác thì tạo một nhóm mới chỉ chứa đối tác đó. Màn không có ô giá. | BR-M03-016 |
| R-03-01-16 | Cờ `IsOta` ("Nhóm OTA"): ô tick ở hộp thêm và sửa, mặc định false; nhiều nhóm tick được; sửa được ở mọi lúc kể cả nhóm đã có đơn. Đổi cờ chỉ ảnh hưởng hoá đơn lập SAU ĐÓ ở MOD-09, không đổi đơn, không đổi giá, không hồi tố hoá đơn đã lập. Nhóm có từ trước nhận false (CR-01). MOD-03 KHÔNG tự đoán nhóm OTA theo `Code` hay `Name`. | BR-M03-184, D93, KT-8 |
| R-03-01-17 | Khung nhìn VW-09 công bố nhóm (kèm `HotelId`, thiếu thì từ chối) với các cột `Id`, `HotelId`, `Code`, `Name`, `Status`, `IsOta`, kể cả nhóm Ngừng sử dụng để đơn cũ nhận đúng cờ; MOD-09 đọc `IsOta` để đặt người mua mặc định là đối tác của đơn khi nhóm của đơn là nhóm OTA (XF-14 bước 2). | BR-M03-184, BR-M03-071, VW-09 |
| R-03-01-18 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. | BR-M03-015, A-59 |
| R-03-01-19 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi vào `adm.Log` cùng giao dịch với bản ghi; nhật ký đổi giá trị: MỘT dòng mỗi trường đổi (`Action` = "trường: cũ → mới", kể cả `IsOta`), `ObjectType` / `ObjectId` = chức năng / bản ghi, `DepartmentId` = khách sạn. | BR-M03-002, A-67, A-56 |
| R-03-01-20 | Danh sách phân trang, tìm `Code` hoặc `Name` (chứa chuỗi, không phân biệt hoa thường), lọc `Status`, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100; thứ tự mặc định `Id` giảm dần. | LF-M03-01, DC-14, OQ-M03-010 [CẦN XÁC NHẬN], OQ-M03-002 |
| R-03-01-21 | KHÔNG có dữ liệu khởi tạo và hệ thống KHÔNG tự tạo nhóm khi khách sạn mới được tạo: quản trị viên tạo tay ở từng khách sạn (bộ đề xuất `KHACH_LE`, `DAI_LY`, `OTA`, `KHACH_QUEN` chỉ là gợi ý nhập tay); nhóm "Khách lẻ" phải có trước khi tạo đối tác mặc định (F-03-02). | XF-01 bước 7, D75, OQ-M03-035, A-68 |
| R-03-01-22 | Không có cột `Note` cho nhóm dù giao diện cũ có ô ghi chú 1000 ký tự. | OQ-M03-001 [CẦN XÁC NHẬN], A-68 |
| R-03-01-23 | Nhóm đang chứa đối tác mặc định «Khách lẻ» (`Partner.IsDefault` true) KHÔNG Ngừng sử dụng được (dev 2026-12-09, toàn vẹn danh mục: đơn tạo nhanh và hoá đơn dựa vào đối tác mặc định nằm ở nhóm đang Sử dụng): máy chủ TỪ CHỐI tắt `Status` ở Sửa, và loại dòng đó khỏi «Ngừng sử dụng hàng loạt» (báo lỗi từng dòng, các dòng khác vẫn xử lý), bằng "Nhóm đang chứa đối tác mặc định «<tên>» nên không ngừng sử dụng được; hãy chuyển đối tác này sang nhóm khác trước" [AI đề xuất câu chữ], lỗi theo ô `Status`; đọc lại đối tác mặc định TRONG giao dịch ghi (SERIALIZABLE). Chiều ngược lại: đối tác mặc định không chuyển được sang nhóm đang Ngừng sử dụng (R-03-02-3). | dev 2026-12-09, R-03-02-22, R-03-01-12 |
| R-03-01-24 | Ngừng sử dụng khi nhóm còn đơn đặt phòng đang mở (Booked hoặc In-house, trong khách sạn đang mở) VẪN được, nhưng giao diện hỏi trước: hộp Sửa tắt `Status` rồi Lưu ⇒ hộp nêu số đơn đang mở, đồng ý mới ghi, huỷ hoặc không đếm được thì không ghi; không còn đơn đang mở thì ghi thẳng. Ngừng hàng loạt: MỘT hộp xác nhận, còn đơn đang mở thì thêm tổng số và số của từng nhóm. Đơn đang mở giữ nguyên nhóm. Máy chủ không ép cờ xác nhận (như R-01-04-8). | dev 2026-12-28 «ok … làm mục 23 theo đề xuất» (A-241) |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code` hoặc `Name` rỗng (kể cả toàn khoảng trắng) | REQUIRED | "Bắt buộc nhập" dưới trường, không ghi |
| Vượt độ dài | LENGTH | "Tối đa 50 ký tự" (`Code`) / "Tối đa 200 ký tự" (`Name`) dưới trường, không ghi |
| Trùng `Code` hoặc `Name` trong khách sạn | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng trường, không ghi |
| `HotelId` của lệnh khác khách sạn của bản ghi, hoặc lệnh ghi khi đang xem khách sạn khác | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; thay luật «Code sửa được»] |
| Ngừng sử dụng nhóm đang chứa đối tác mặc định | DEFAULT_PARTNER_IN_GROUP | "Nhóm đang chứa đối tác mặc định «<tên>» nên không ngừng sử dụng được; hãy chuyển đối tác này sang nhóm khác trước" dưới ô `Status` [dev 2026-12-09, AI đề xuất câu chữ] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi nhóm của khách sạn đang mở; xem được nhóm của khách sạn khác mà mình có vai trò, ở chế độ chỉ đọc (R-03-01-2, A-243).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M03-F01-VIEW, -ADD, -EDIT, -DELETE. SRS ghi tác nhân là Quản trị viên.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `PartnerGroup` | SELECT | `Id`, `Code`, `Name`, `IsOta`, `Status`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`) |
| `PartnerGroup` | INSERT | `HotelId`, `Code`, `Name`, `Status`, `IsOta`, `CreatedDate`, `CreatedUser` |
| `PartnerGroup` | UPDATE | `Code`, `Name`, `Status`, `IsOta`, `UpdatedDate`, `UpdatedUser` (không đổi `HotelId`) |
| `PartnerGroup` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu |
| `Partner` | SELECT COUNT | `PartnerGroupId` — đếm tham chiếu khi xoá (DC-12) |
| `TicketPriceForDay`, `TicketPriceForHour`, `TicketPriceEALCheckIn` | SELECT COUNT | `PartnerGroupId` — như trên |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status` — danh sách chọn ở ô Khách sạn (VW-07) |
| `Reservation` (MOD-06) | SELECT COUNT | `PartnerGroupId` — đếm tham chiếu; bảng đã có ở `sql-table/` (A-70) |
| `adm.Log` (lõi) | INSERT | một dòng mỗi trường đổi, cùng giao dịch (A-67) |

Chức năng KHÔNG phát sự kiện. Đọc VW-09 của module khác không đổi dữ liệu.

## Giao diện
[dev duyệt 2026-11-21] (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F01_nhom-nguon-khach`). Điểm chung C1–C5 của màn danh mục (đã duyệt đợt 1, Q-56) áp dụng. **SRS chỉ mô tả bằng chữ (nút, cột, ô, thông điệp), không có mockup**, nên bố cục là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Danh sách nhóm nguồn khách (`list`) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-md`, dùng chung cho thêm và sửa) → bấm **Xoá** trong hộp sửa → M3 Xác nhận xoá (`confirm`, `dialog-sm`). Nút **Lịch sử** ở đầu trang mở nhật ký thao tác của lõi. Đổi bộ lọc cột Khách sạn sang khách sạn khác → M1 sang chế độ chỉ đọc. Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách nhóm nguồn khách.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Sử dụng · Không sử dụng* (kèm số đếm). Lưới (8 cột hiện mặc định): STT · Khách sạn · Mã · Tên · OTA · Trạng thái · Ngày tạo · Ngày sửa. Hàng tìm ở tiêu đề cột: Khách sạn (chọn MỘT, mặc định khách sạn đang mở), Mã, Tên (chữ), OTA (có / không), Trạng thái; sắp xếp mặc định `Id` giảm dần; phân trang 50 dòng (tối đa 100). Cột OTA hiện nhãn "OTA" (pill xám) khi true, trống khi false; Trạng thái là pill có viền ("Sử dụng" / "Ngừng sử dụng"). Cột tác vụ: `Sửa`; menu ⋮: `Lịch sử`. Chế độ chỉ đọc (khách sạn xem khác khách sạn đang mở): dải `g-note` thông tin trên lưới "Đang xem khách sạn <tên> (chỉ đọc)", nút `Thêm mới` và `Sửa` khoá. Rỗng chưa có dữ liệu: "Chưa có nhóm nguồn khách" + nút "Thêm nhóm nguồn khách" (ẩn khi chỉ đọc); rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa (`dialog-md`).** 4 ô, một lưới, không chia nhóm (< 5 ô). Ô: Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200), Nhóm OTA (ô tick, không tick sẵn; chú thích dưới ô "Chỉ ảnh hưởng hoá đơn lập sau, không đổi đơn và giá đã có"), Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ, `Lịch sử` ở đầu hộp khi sửa. Lỗi hiện dưới đúng ô ("Bắt buộc nhập", "Tối đa 50 ký tự", "Mã đã tồn tại", "Tên đã tồn tại"). Không có nút Lưu và thêm mới (UI-03-01-4).

**M3 — Xác nhận xoá (`dialog-sm`).** "Xoá nhóm nguồn khách [Tên]?", câu hậu quả "Nhóm chưa có đối tác, đơn hay bảng giá nào tham chiếu; xoá xong mã và tên dùng lại được", nút `Xoá` (đỏ) / `Huỷ`. Khi đếm lớn hơn 0 thì M3 không mở; M2 hiện "Không thể xoá vì đã có N bản ghi khác sử dụng" và gợi ý tắt công tắc Trạng thái.

**Hình phác (M1 / M2).**
```
 M1                                                          M2 (md)
 [Thêm mới] [Lịch sử]   Tất cả | Sử dụng | Ngừng             Nhóm nguồn khách
 STT Khách sạn  Mã      Tên          OTA  Trạng thái          Mã*   [ OTA          ]
  1  Khách sạn A OTA    OTA          OTA  Sử dụng             Tên*  [ OTA          ]
  2  Khách sạn A KHACH_LE Khách lẻ        Sử dụng             [x] Nhóm OTA
  ...                                                          Trạng thái (●)
 (xem khách sạn B: dải "Đang xem khách sạn B (chỉ đọc)")       [Xoá]       [Đóng] [Lưu]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-03-01-1 | Ô Khách sạn của SRS (BR-M03-138) là **cột "Khách sạn" có ô lọc chọn MỘT ở tiêu đề cột**, mặc định khách sạn đang mở; chọn khách sạn khác thì màn chỉ đọc kèm dải nhãn. Lý do: luật L4 của khung FE (ô tìm / phạm vi dựng riêng ngoài lưới bị cấm); phạm vi "đơn vị" của khung đã là một cột có ô lọc | Ô chọn khách sạn đặt ở đầu trang ngoài lưới: đúng chữ SRS nhưng trái L4, cần ngoại lệ có tên. Dùng bộ chọn khách sạn toàn cục của ứng dụng (A-10) và bỏ ô lọc: mất việc xem hồ sơ khách sạn khác (D76) |
| UI-03-01-2 | Tìm ở **tiêu đề cột** (Mã, Tên) thay "ô tìm nhanh" chung của SRS (điểm chung C1); tìm theo `Code` hoặc `Name` vẫn làm được ở hai ô cột | Thêm ô "Tìm nhanh" chung: trái L4, cần ngoại lệ có tên |
| UI-03-01-3 | Không có Xuất / Nhập Excel (điểm chung C3; SRS MOD-03 ghi "không có xuất file, in, báo cáo") | Thêm `Xuất Excel` theo chuẩn list của khung FE (R83): thêm endpoint `Export` |
| UI-03-01-4 | Lưu xong đóng hộp thoại và nạp lại danh sách (SRS OQ-M03-010 đang mở); hộp không có nút "Lưu và thêm mới" | Giữ hộp mở để nhập tiếp: thêm nút "Lưu và thêm mới" của `g-dialog-footer` (hữu ích khi dựng bốn nhóm đề xuất của khách sạn mới) |
| UI-03-01-5 | Cột OTA hiện nhãn "OTA" khi true và có ô lọc có / không; ô tick Nhóm OTA ở hộp có chú thích hậu quả, KHÔNG có hộp xác nhận khi đổi cờ (SRS: sửa được ở mọi lúc) | Bỏ cột OTA, chỉ thấy cờ trong hộp sửa (lưới gọn hơn); hoặc hộp xác nhận khi đổi cờ của nhóm đã có đơn (cần thêm quy tắc và một lần đếm DC-12) |
| UI-03-01-6 | Tắt công tắc Trạng thái rồi Lưu: ghi ngay, không hộp cảnh báo (R-03-01-12) | Thêm hộp cảnh báo nêu số đối tác và ô giá còn dùng nhóm, như MOD-01 BR-M01-039 (cần thêm quy tắc, SRS MOD-03 không có) |
| UI-03-01-7 | Chế độ chỉ đọc: nút Thêm mới và Sửa khoá (hiện nhưng không bấm được) kèm dải nhãn `g-note` | Ẩn hẳn nút ghi khi chỉ đọc: lưới sạch hơn nhưng người dùng khó hiểu vì sao mất nút |
| UI-03-01-8 | Sắp xếp mặc định `Id` giảm dần như SRS OQ-M03-010 | Sắp theo `Code` tăng dần: dễ dò nhóm khi khách sạn có nhiều nhóm |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); chưa duyệt thì không tự chốt các điểm UI-03-01-1…8.
- OQ-M03-001 (SRS): bỏ chủ đích hay sót ô `Note` của nhóm; mặc định theo từ điển dữ liệu: không thêm cột (R-03-01-22).
- OQ-M03-002 (SRS): `Status` mặc định true và có bộ lọc Trạng thái theo khuôn danh mục; đang dùng mặc định này (R-03-01-10, R-03-01-20).
- OQ-M03-010 (SRS, dùng chung ba chức năng danh mục): thứ tự sắp xếp mặc định `Id` giảm dần, khớp chứa không phân biệt hoa thường, sau khi lưu đóng hộp và nạp lại danh sách; đang dùng mặc định này.
- SRS không đòi cảnh báo khi Ngừng sử dụng nhóm còn đối tác hoặc ô giá tham chiếu (khác MOD-01); đang theo SRS [AI đề xuất] (R-03-01-12), trừ nhóm đang chứa đối tác mặc định (R-03-01-23, dev 2026-12-09).
- Đếm tham chiếu DC-12 qua `Reservation` (MOD-06): bảng đã có ở `sql-table/` (A-70) và khai ở `tables:` là chỉ đọc.
