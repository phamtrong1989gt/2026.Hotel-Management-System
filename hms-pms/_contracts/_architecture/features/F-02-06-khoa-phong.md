---
id: F-02-06
name: Khoá phòng
module: HotelConfig
module_no: 2
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §2.12 §3, doc/modules/MOD-02_cau-hinh-khach-san/04_F06_khoa-phong.md, doc/modules/MOD-02_cau-hinh-khach-san/01_quy-tac-chung.md, A-09, A-10, A-18, A-55, A-59, A-63, A-65, DC-08, CMD-05, GATE-08, TX-11, EV-21]
tables:
  - sql-table/RoomBlock.sql | doc-ghi
  - sql-table/Room.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [ERoomBlockType, EProcessLogAction]
open: []
---

# F-02-06 — Khoá phòng

## Mục tiêu
Khoá một phòng khỏi việc nhận khách khi phòng hỏng hoặc cần bảo trì (`OutOfOrder`: hỏng tạm thời, bắt buộc có ngày cuối dự kiến; `OutOfService`: ngừng phục vụ dài hạn, không có ngày cuối). Khoá tách biệt với trạng thái buồng phòng; **khoá chỉ thêm và đóng, không sửa, không xoá** để giữ lịch sử.

Chức năng này là chức năng của ba key ở luồng 12 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.12 và §3), tác nhân Quản lý khách sạn (`QUAN_LY`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K78** | Khoá phòng | `CreateRoomBlock` | — → `KP.HieuLuc` | `RoomBlock/Create` |
| **K79** | Gia hạn khoá | `ExtendRoomBlock` | `KP.HieuLuc` → `KP.Dong` (khoá cũ đóng; khoá mới là hồ sơ khác, mở ở `KP.HieuLuc`) | `RoomBlock/Extend` |
| **K80** | Đóng khoá | `CloseRoomBlock` | `KP.HieuLuc` → `KP.Dong` | `RoomBlock/Close` |

K78 gồm hai cách vào: từng phòng ở chức năng này, hoặc nhiều phòng một lần ở F-02-05 (khoá hàng loạt là thao tác con của K78, không thuộc key riêng; F-02-05 không thuộc key nào). Lệnh Tạo khoá phòng (CMD-05) còn được MOD-06 gọi khi Đổi phòng kèm khoá phòng cũ.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý khách sạn (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Phòng cần khoá thuộc khách sạn đang mở (A-10). Với K79: khoá `OutOfOrder` chưa đóng. Với K80: khoá chưa đóng.
- Cần đọc được ngày hệ thống của khách sạn (MOD-11, VW-01, DC-01; bảng `TimeSystem` đã có ở `sql-table/`, A-68).
- Kiểm tra GATE-08 do bên đăng ký (MOD-06, F-06-03, R-06-03-18; bảng của MOD-06 đã có ở `sql-table/`, A-70) cung cấp; khi chưa có bên đăng ký, GATE-08 không có kiểm sẵn (hợp đồng, bảng GATE).

## Luồng chính
**Xem danh sách khoá của một phòng** (M02-F06-VIEW)
1. Người dùng bấm lối Khoá phòng trên dòng phòng (F-02-05): hệ thống mở danh sách khoá của phòng đó, lọc Đang hiệu lực / Đã đóng / Tất cả, mới nhất trước.
2. Mỗi dòng hiện loại, lý do, ngày bắt đầu, ngày cuối khoá dự kiến, ngày đóng thực tế, trạng thái (Đang hiệu lực khi `ActualEndDate` trống; nhãn "Quá hạn dự kiến" khi `IsOverdue`), người tạo, ngày tạo.

**Khoá phòng — key K78 `CreateRoomBlock` (— → `KP.HieuLuc`)** (M02-F06-ADD)
1. Người dùng bấm Khoá phòng: hộp thoại mở với `StartDate` là ngày hệ thống; mỗi nội dung gửi mang một `RequestId`, bấm lại đúng nội dung thì giữ mã, đổi nội dung thì mã khác (R-02-06-10).
2. Nhập loại (`OutOfOrder` hoặc `OutOfService`), lý do, ngày bắt đầu, ngày cuối khoá dự kiến (bắt buộc với `OutOfOrder`, khoá và trống với `OutOfService`); biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ tra `RequestId` (đã Thành công thì trả kết quả cũ, không ghi lần hai), mở một giao dịch TX-11, lấy khoá độc quyền hàng `Room`, kiểm khoá cùng loại đang hiệu lực, rồi chạy GATE-08. Chờ khoá `Room` quá hạn thì `ERR-BUSY`: giữ hộp thoại, không ghi.
4. GATE-08 có vướng mức chặn: không ghi, hiện thông điệp của bên đăng ký nguyên văn.
5. Không có vướng mức chặn: ghi `RoomBlock` kèm `HotelId` sao từ `Room`, `CreatedDate`, `CreatedUser`; lõi ghi nhật ký; ghi EV-21 loại đặt vào hàng đợi sự kiện trong cùng giao dịch; đóng hộp thoại và nạp lại danh sách.
6. Có vướng mức cảnh báo (đơn Booked tương lai trùng khoảng ngày khoá, hoặc khoá bắt đầu từ ngày trả của phòng-đơn Checkin trở đi): sau khi ghi, hiện hộp thoại liệt kê từng đơn (mã đặt phòng, khoảng ngày trùng) kèm lời nhắc xếp lại phòng ở module đặt phòng; khoá vẫn hiệu lực; người dùng bấm Đóng.

**Gia hạn khoá — key K79 `ExtendRoomBlock` (`KP.HieuLuc` → `KP.Dong`, mở khoá mới `KP.HieuLuc`)** (M02-F06-EXTEND)
1. Người dùng bấm Gia hạn trên dòng khoá `OutOfOrder` đang hiệu lực: hộp thoại mở với lý do kế thừa của khoá cũ (sửa được) và ô Ngày cuối khoá dự kiến mới; `RequestId` theo nội dung gửi như khi khoá phòng (R-02-06-10).
2. Nhập ngày mới (lớn hơn ngày cuối dự kiến hiện tại và không nhỏ hơn ngày hệ thống) rồi bấm Lưu.
3. Hệ thống mở một giao dịch TX-11, lấy khoá độc quyền hàng `Room`, so sánh `ActualEndDate` còn trống (đã đóng thì "Khoá này đã được đóng", `ERR-STATE`, không ghi), chạy GATE-08 cho khoá mới (chặn thì không ghi gì).
4. Hợp lệ: đóng khoá cũ (`ActualEndDate`, `UpdatedDate`, `UpdatedUser`), rồi ghi khoá mới cùng loại và lý do (`StartDate` bằng ngày hệ thống; khoá cũ chưa bắt đầu thì khoá mới giữ `StartDate` của khoá cũ) kèm `CreatedDate`, `CreatedUser` của người gia hạn; lõi ghi nhật ký; phát đúng MỘT EV-21 loại gia hạn; không có khoảng hở nhận khách.
5. Có vướng mức cảnh báo: hiện danh sách như K78 bước 6.

**Đóng khoá — key K80 `CloseRoomBlock` (`KP.HieuLuc` → `KP.Dong`)** (M02-F06-CLOSE)
1. Người dùng bấm Mở khoá trên dòng khoá đang hiệu lực: hộp thoại xác nhận. Từ chối thì không đóng.
2. Xác nhận: máy chủ so sánh `ActualEndDate` còn trống (đã đóng thì "Khoá này đã được đóng", `ERR-STATE`, không ghi), đặt `ActualEndDate` bằng ngày lớn hơn trong hai ngày: ngày hệ thống lúc đóng và ngày của `StartDate`; điền `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký; ghi EV-21 loại đóng vào hàng đợi.
3. Phòng không còn khoá hiệu lực nào khác thì khả dụng trở lại; MOD-05 thấy qua đọc VW-07.

## Quy tắc nghiệp vụ
> **Giai đoạn bộ sinh #12 (dev chốt 2026-11-23 — `_session/decisions.md` A-91):** KHOÁ HÀNG LOẠT (R-02-05-40) làm ở module này bằng `RoomBlock/BatchCreate` (hàng loạt chuẩn lõi); chống gửi trùng bằng `RequestId` + `CommandRequest` (R-02-06-10 / 11); GATE-08 qua `IRoomChangeGate.CheckBlockAsync` (dev 2026-12-09: bản kiểm tra THẬT của MOD-06 đã đăng ký — bản «cho qua» chỉ còn dùng ở test; R-02-06-14 làm đúng chữ: không kiểm tra được ⇒ Chặn); KHÔNG làm TX-11 / `ERR-BUSY` / `ERR-DAY` (R-02-06-12 phần giữ khoá hàng, R-02-06-26) — thay bằng chỉ mục duy nhất + giao dịch thường (từ 2026-12-26, dev «ok làm theo mặc định», review kiến trúc K2-3: phần giữ khoá của KHOÁ PHÒNG, GIA HẠN và KHOÁ HÀNG LOẠT đã làm — giao dịch ghi lấy khoá tồn phòng của khách sạn rồi khoá độc quyền hàng `Room` trước khi chạy GATE-08 (R-02-06-12, R-02-06-13), chờ quá hạn ⇒ `ERR-BUSY` không lưu theo `RequestId` (R-02-06-26); ĐÓNG khoá và `ERR-DAY` vẫn chưa làm); CÓ Xuất Excel, KHÔNG Nhập Excel. Quy tắc dưới đây GIỮ NGUYÊN làm nguồn chân lý cho giai đoạn đầy đủ.

| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-06-1 | Mọi thao tác chỉ xử lý khách sạn đang mở; `HotelId` của `RoomBlock` được sao từ `Room` lúc ghi và không đổi; phòng của khoá phải cùng khách sạn, máy chủ từ chối khi sai (kể cả gọi thẳng API). | BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-047, A-10 |
| R-02-06-2 | `Type` bắt buộc, chỉ nhận 0 (`OutOfOrder`: khoá tạm thời) hoặc 1 (`OutOfService`: khoá dài hạn); nhãn hiển thị giữ tên enum kèm mô tả của loại. Khác biệt duy nhất giữa hai loại trong module này là `PlannedEndDate`. | BR-M02-039, BR-M02-040, OQ-M02-024 (đã đóng) |
| R-02-06-3 | `Reason` bắt buộc, tối đa 500 ký tự, bỏ khoảng trắng đầu và cuối; để trống thì "Lý do không được để trống". | BR-M02-039, BR-M02-151 |
| R-02-06-4 | `StartDate` bắt buộc, mặc định ngày hệ thống (DC-01) và KHÔNG được nhỏ hơn ngày hệ thống: nhỏ hơn thì từ chối "Ngày bắt đầu không được trước ngày hệ thống" ở cả giao diện lẫn máy chủ và không ghi; lớn hơn ngày hệ thống thì nhập được (khoá chưa bắt đầu). Nghiệp vụ so sánh theo ngày. | BR-M02-039, OQ-M02-048 (đã đóng) |
| R-02-06-5 | `PlannedEndDate` (nhãn "Ngày cuối khoá dự kiến": ngày cuối cùng phòng còn bị khoá theo kế hoạch, tính cả ngày đó) BẮT BUỘC khi `Type` là 0: để trống thì từ chối "Khoá tạm thời phải có ngày cuối khoá dự kiến; khoá dài hạn không biết ngày cuối thì chọn OutOfService" ở cả giao diện lẫn máy chủ; giá trị không nhỏ hơn ngày của `StartDate` (nhỏ hơn thì "Ngày cuối khoá dự kiến không được trước ngày bắt đầu"); khi `Type` là 1 ô này khoá và để trống (có giá trị thì máy chủ từ chối). Ràng buộc `CK_RoomBlock_PlannedEnd` của CSDL là lưới an toàn. | BR-M02-039, D92 |
| R-02-06-6 | Khoá CHỈ thêm và đóng: KHÔNG có thao tác sửa và KHÔNG có thao tác xoá. Muốn đổi `Type`, `Reason` hoặc ngày dự kiến thì đóng khoá cũ và thêm khoá mới. Màn hình KHÔNG có nút Sửa và Xoá khoá. | BR-M02-042 |
| R-02-06-7 | Hai loại khoá có hiệu lực chặn như nhau: phòng có khoá hiệu lực KHÔNG nhận khách, biến khỏi danh sách phòng trống, không tính vào mẫu số công suất phòng; khoá lấn lên trên trạng thái phòng-đơn và trạng thái buồng phòng (do MOD-05, MOD-06 thực thi khi đọc VW-07). | BR-M02-040, INV-15, SM-04 |
| R-02-06-8 | Khoá phòng KHÔNG đổi `Room.HousekeepingStatus`: khoá do MOD-02 ghi, trạng thái buồng phòng do MOD-05 ghi; hai khái niệm tách biệt. | BR-M02-048 |
| R-02-06-9 | Một phòng KHÔNG có hai khoá cùng `Type` đang hiệu lực (`ActualEndDate` trống): thêm khoá thứ hai cùng loại bị từ chối "Phòng đã có khoá loại này đang hiệu lực" (`ERR-STATE`); hai khoá khác `Type` cùng tồn tại được. Chỉ mục duy nhất `UX_RoomBlock_RoomId_Type_Open` (lọc theo `ActualEndDate` trống) là chốt cuối ở CSDL. | BR-M02-107, A-62, RoomBlock.sql |
| R-02-06-10 | Lệnh khoá phòng và lệnh gia hạn mang `RequestId` (DC-08): trong một lần mở hộp thoại, mỗi NỘI DUNG gửi là một ý định thao tác và có một `RequestId` riêng. Bấm lại đúng nội dung thì giữ mã, nên bấm đúp Lưu hoặc gửi lại sau khi mất phản hồi không ghi hai khoá; đổi loại, lý do hoặc ngày rồi bấm lại là LỆNH MỚI mang mã khác, không nhận kết quả của lần trước. Lần trước đã ghi thì lệnh mới bị `ERR-STATE` theo R-02-06-9 (gia hạn: «Khoá này đã được đóng»): hộp thêm câu «Lần bấm trước có thể đã được ghi. Đóng hộp để xem lại danh sách khoá.» và danh sách phía sau tự nạp lại. Đóng hộp khi lệnh còn đang gửi thì danh sách nạp lại lúc có kết quả (bị từ chối thì câu lỗi hiện ở thông báo góc màn hình); đóng hộp sau khi mất phản hồi thì danh sách nạp lại ngay. Nếu người dùng đổi sang LOẠI khác thì khoá mới vẫn được ghi, phòng có hai khoá khác loại như R-02-06-9 cho phép. Sau kết quả Thành công hoặc `ERR-STATE` giao diện sinh `RequestId` mới cho nội dung đó. | BR-M02-107, DC-08; dev chốt 2026-12-31 (trước đó: một mã cho cả lần mở hộp) |
| R-02-06-11 | Máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` theo (`HotelId`, `RequestId`) ở `CommandRequest`; gửi lại cùng `RequestId` sau khi lần đầu đã ghi thì trả kết quả cũ (`ERR-DUP`), không ghi lần hai. Hai lần gửi cùng `RequestId` chạy song song (lần sau tới khi lần đầu chưa ghi xong) cũng vậy: lần sau nhận kết quả của lần đầu, không bị `ERR-STATE` vì khoá do chính lần đầu ghi. `ERR-BUSY`, `ERR-DAY` và mọi từ chối khác KHÔNG lưu nên bấm lại vẫn chạy được. Tra `RequestId` TRƯỚC khi lấy khoá độc quyền hàng `Room`. | BR-M02-107, DC-08, CommandRequest.sql |
| R-02-06-12 | Khoá phòng, gia hạn, đóng khoá, đổi `RoomTypeId` và ngừng sử dụng phòng mỗi lần là MỘT giao dịch TX-11: kiểm GATE-08 rồi ghi, giữ khoá độc quyền hàng `Room`; mã xung đột `ERR-STATE`, `ERR-ROOM`, `ERR-BUSY`. Check-in (TX-03) giữ khoá chia sẻ `Room` nên Check-in và khoá phòng không cùng thành công trên một phòng. | BR-M02-045, TX-11, TX-03 |
| R-02-06-13 | Khi lưu khoá, MOD-02 chạy GATE-08: chạy mọi kiểm tra đã đăng ký rồi gộp kết quả. Vướng mức chặn (phòng đang Checkin mà khoá bắt đầu trước ngày trả của phòng-đơn đó) thì KHÔNG ghi khoá và hiện nguyên văn thông điệp của bên đăng ký. Chỉ có vướng mức cảnh báo (đơn Booked tương lai trùng khoảng ngày khoá, hoặc khoá bắt đầu từ ngày trả của phòng-đơn Checkin trở đi, khi đó cảnh báo nêu ngày khách trả) thì VẪN ghi khoá, rồi hiện danh sách cảnh báo nêu mã đặt phòng và khoảng ngày trùng của từng đơn kèm lời nhắc xếp lại phòng ở module đặt phòng (từ 2026-12-31 lời nhắc này chỉ hiện khi có đơn Booked trùng; khách đang ở sắp trả phòng thì chỉ nêu ngày trả — xem M5). Bên đăng ký là MOD-06 (F-06-03, R-06-03-18). Từ 2026-12-26 (dev «ok làm theo mặc định»; review 2026-12-25 A2-5, review kiến trúc K2-3): GATE-08 chạy TRONG giao dịch ghi khoá, sau khi lấy khoá tồn phòng của khách sạn (cùng khoá với lệnh tạo đơn) và khoá độc quyền hàng `Room` (lệnh xếp phòng chen vào phải chờ); ngày hệ thống được đọc lại DƯỚI khoá — đã khác ngày lúc kiểm lệnh (Đóng ngày vừa xong trong lúc chờ khoá) ⇒ `ERR-BUSY`, không ghi gì, không lưu theo `RequestId`, người dùng bấm lại để chạy với ngày mới; bên đăng ký kiểm thêm tồn theo loại phòng (R-06-03-18 mục d): khoá làm loại phòng thiếu chỗ cho đơn đã đặt là vướng mức CẢNH BÁO — VẪN ghi khoá (phòng hỏng thật vẫn phải khoá được) và thêm một dòng "Sau khi khoá, loại phòng [tên loại] thiếu [n] phòng từ ngày [dd/MM/yyyy] cho các đơn đã đặt" vào danh sách cảnh báo. Áp cho khoá lẻ, gia hạn và khoá hàng loạt (từng phòng, trong giao dịch của phòng đó). | BR-M02-041, GATE-08, XF-02 bước 6, dev 2026-12-26; câu cảnh báo tồn [AI đề xuất] |
| R-02-06-14 | Kiểm tra đã đăng ký mà không trả được kết quả (lỗi, quá thời gian) tính là một vướng mức chặn: KHÔNG ghi khoá và hiện "Không kiểm tra được phòng này; hãy thử lại". | BR-M02-041 |
| R-02-06-15 | Đóng khoá đặt `ActualEndDate` bằng ngày lớn hơn trong hai ngày: ngày hệ thống của khách sạn lúc đóng (DC-01, không dùng ngày đồng hồ) và ngày của `StartDate`. Khoá chưa bắt đầu (`StartDate` lớn hơn ngày hệ thống) đóng thì `ActualEndDate` bằng ngày của `StartDate`, hiệu lực rỗng; `ActualEndDate` không bao giờ nhỏ hơn `StartDate`. | BR-M02-043, DC-01, RoomBlock.sql |
| R-02-06-16 | Khoá đã có `ActualEndDate` KHÔNG đóng lại được: báo "Khoá này đã được đóng" (`ERR-STATE`) và không ghi. Đóng khoá chỉ điền `ActualEndDate`, `UpdatedDate`, `UpdatedUser`; `CreatedUser`, `CreatedDate` không đổi. | BR-M02-043, BR-M02-131 |
| R-02-06-17 | Gia hạn chỉ cho khoá `Type` 0 (`OutOfOrder`) có `ActualEndDate` trống; khoá `OutOfService` và khoá đã đóng KHÔNG gia hạn được (nút ẩn; gọi thẳng API bị từ chối). | BR-M02-109 |
| R-02-06-18 | Ngày cuối khoá dự kiến mới của gia hạn PHẢI lớn hơn `PlannedEndDate` hiện tại (khi có) và không nhỏ hơn ngày hệ thống; `Reason` kế thừa của khoá cũ, sửa được và bắt buộc. Ngày mới không đạt thì Lưu khoá. | BR-M02-109 |
| R-02-06-19 | Gia hạn là MỘT giao dịch TX-11: đóng khoá cũ (`ActualEndDate` theo R-02-06-15) rồi ghi khoá mới có `StartDate` bằng ngày hệ thống, cùng `Type` và `Reason` (khoá cũ chưa bắt đầu thì khoá mới giữ `StartDate` của khoá cũ, nên phòng không bị khoá sớm), nên `EffectiveTo` của khoá cũ bằng `EffectiveFrom` của khoá mới và phòng không có khoảng hở. Hệ thống chạy GATE-08 cho khoá mới. | BR-M02-109, TX-11 |
| R-02-06-20 | Trong giao dịch gia hạn, khoá cũ phải được đóng TRƯỚC khi khoá mới được ghi, vì chỉ mục duy nhất (`RoomId`, `Type`) lọc theo `ActualEndDate` trống sẽ từ chối hai khoá cùng loại chưa đóng. | RoomBlock.sql, BR-M02-107 [AI đề xuất] |
| R-02-06-21 | Khoá mới do gia hạn mang người gia hạn và thời điểm gia hạn (`CreatedUser`, `CreatedDate`); khoá cũ giữ người tạo ban đầu. VW-07 công bố cho mọi dòng `RoomBlock` hai cột `CreatedUser` và `CreatedDate` (từ hai cột kiểm toán sẵn có) để MOD-05 quy trách nhiệm ở kiểm NA-35. | BR-M02-131, NA-35 |
| R-02-06-22 | Ba cột công bố qua VW-07 được TÍNH RA, không lưu: `EffectiveFrom` là ngày của `StartDate`; `EffectiveTo` là đầu mút nửa mở (ngày đầu tiên khoá không còn hiệu lực), trống nghĩa là hiệu lực tới khi đóng. Khoá đã đóng: `EffectiveTo` là ngày của `ActualEndDate`. Khoá chưa đóng có `PlannedEndDate` chưa qua: `EffectiveTo` là ngày liền sau `PlannedEndDate`. Khoá chưa đóng có `PlannedEndDate` trống hoặc đã qua: `EffectiveTo` trống. MOD-02 là chủ duy nhất của định nghĩa này; MOD-05 và MOD-06 chỉ đọc. | BR-M02-044, GAP-34, OQ-M02-033 (đã đóng) |
| R-02-06-23 | `IsOverdue` (tính ra, không lưu) là true khi khoá chưa đóng và `PlannedEndDate` có giá trị nhỏ hơn ngày hệ thống; khoá vẫn hiệu lực tới khi đóng. Danh sách khoá hiện cột "Ngày cuối khoá dự kiến" và nhãn "Quá hạn dự kiến" ở dòng `IsOverdue` true để người dùng đóng hoặc gia hạn. Khoá hiệu lực khi khoảng [`EffectiveFrom`, `EffectiveTo`) chứa ngày hệ thống (Check-in) hoặc giao với khoảng ngày lưu trú (đặt phòng). | BR-M02-044, BR-M02-110, OQ-M02-012 (đã đóng) |
| R-02-06-24 | Sau khi ghi khoá, sau khi đóng khoá và sau khi gia hạn, MOD-02 phát EV-21 trong CÙNG giao dịch (không đồng bộ, ghi vào hàng đợi sự kiện): `RoomId`, khoảng ngày (`StartDate`, `PlannedEndDate`, `ActualEndDate`), `Reason`, loại sự kiện (đặt, đóng hoặc gia hạn; gia hạn phát đúng MỘT EV-21 thay cho hai). EV-21 chưa có bên nhận (điểm gắn EP-04). Phát qua outbox của lõi [chờ A-55]. | BR-M02-046, EV-21, A-55 |
| R-02-06-25 | Lệnh Tạo khoá phòng (CMD-05) do MOD-02 làm chủ: đầu vào `RoomId`, `Type`, `StartDate`, `PlannedEndDate`, `Reason`; kiểm GATE-08, ghi `RoomBlock` với `HotelId` sao từ `Room`, phát EV-21 loại đặt. Người gọi là chức năng này và MOD-06 khi Đổi phòng kèm khoá phòng cũ (MOD-06 chỉ tạo khoá `OutOfOrder` nên PHẢI nhập ngày cuối khoá dự kiến, thiếu thì lệnh bị từ chối theo R-02-06-5); MOD-06 KHÔNG được ghi `RoomBlock` trực tiếp. | BR-M02-108, CMD-05, XF-09 bước 3 |
| R-02-06-26 | TX-11 chờ khoá `Room` mà Đóng ngày đang giữ quá thời hạn (CF-31 cộng 5 giây; CF-31 trống tính 60, nên mặc định 65 giây; MOD-02 đọc CF-31 qua VW-07 và KHÔNG tự đặt thời hạn riêng) thì trả `ERR-BUSY` và không ghi gì: hộp thoại giữ nguyên mọi giá trị đã nhập, hiện "Hệ thống đang đóng ngày, thử lại sau ít phút", mở lại nút Lưu; không có `RoomBlock` mới, không có EV-21; `ERR-BUSY` không lưu theo `RequestId` nên bấm lại vẫn chạy. | BR-M02-161, BR-M02-158, BR-M02-107 |
| R-02-06-27 | Bốn cột kiểm toán của `RoomBlock`: `CreatedDate`, `CreatedUser` tự điền khi tạo khoá (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống cho tới khi đóng khoá rồi tự điền; dữ liệu nạp ghi `CreatedUser` = 0. Mỗi thao tác thêm, gia hạn, đóng khoá sinh nhật ký thao tác do lõi ghi cùng giao dịch. | BR-M02-013, BR-M02-004, A-59, OQ-M02-011 (đã đóng) |
| R-02-06-28 | Danh sách khoá của MỘT phòng phân trang, lọc và đếm ở máy chủ (DC-14, mặc định 50 dòng, tối đa 100); bộ lọc Đang hiệu lực / Đã đóng / Tất cả; thứ tự mặc định `StartDate` giảm dần rồi `Id` giảm dần (mới nhất trước). | LF-M02-01, DC-14 [AI đề xuất thứ tự] |
| R-02-06-29 | Chức năng thuộc ba key: K78 `CreateRoomBlock`, K79 `ExtendRoomBlock`, K80 `CloseRoomBlock`; mỗi key đổi trạng thái hồ sơ khoá theo bảng ở Mục tiêu (`KP.HieuLuc`, `KP.Dong`, trạng thái cuối `KP.Dong`) và ghi nhật ký với đúng hành động đó. Khoá nhiều phòng một lần là thao tác con của K78 ở F-02-05, không là key riêng (A-18). | 16_NEW_BusinessFlow §3, A-18 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Type` ngoài 0, 1; `Reason` rỗng hoặc vượt 500 ký tự | REQUIRED / LENGTH / TYPE_INVALID | "[Tên trường] không được để trống" hoặc câu độ dài dưới ô, không ghi |
| `StartDate` nhỏ hơn ngày hệ thống | START_BEFORE_SYSTEM_DATE | "Ngày bắt đầu không được trước ngày hệ thống", không ghi (giao diện và máy chủ) |
| `OutOfOrder` thiếu `PlannedEndDate` | PLANNED_END_REQUIRED | "Khoá tạm thời phải có ngày cuối khoá dự kiến; khoá dài hạn không biết ngày cuối thì chọn OutOfService", không ghi |
| `PlannedEndDate` nhỏ hơn ngày của `StartDate` | PLANNED_END_BEFORE_START | "Ngày cuối khoá dự kiến không được trước ngày bắt đầu", không ghi |
| `OutOfService` mà gửi thẳng API có `PlannedEndDate` | PLANNED_END_NOT_ALLOWED | Từ chối, không ghi [AI đề xuất tên mã và câu chữ] |
| Phòng thuộc khách sạn khác hoặc `HotelId` lệch | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Phòng đã có khoá cùng `Type` đang hiệu lực | ERR-STATE | "Phòng đã có khoá loại này đang hiệu lực"; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| GATE-08 chặn (phòng đang Checkin, khoá bắt đầu trước ngày trả) | GATE_BLOCKED | Không ghi; hiện nguyên văn thông điệp của bên đăng ký (MOD-06) |
| GATE-08 không trả được kết quả | GATE_UNAVAILABLE | Tính là vướng mức chặn; "Không kiểm tra được phòng này; hãy thử lại"; không ghi |
| GATE-08 cảnh báo (đơn Booked trùng, hoặc khoá bắt đầu từ ngày trả) | (cảnh báo) | Vẫn ghi khoá; hộp liệt kê từng đơn (mã đặt phòng, khoảng ngày) kèm lời nhắc xếp lại phòng |
| Đóng hoặc gia hạn khoá đã đóng | ERR-STATE | "Khoá này đã được đóng", không ghi; tải lại danh sách |
| Gia hạn khoá `OutOfService` (nút đã ẩn; gọi thẳng API bị từ chối) | ERR-STATE | Từ chối, không ghi [AI đề xuất câu chữ; dùng chung một mã `ERR-STATE` với dòng trên, không đặt mã riêng, soát chéo Q-73] |
| Ngày cuối mới không lớn hơn ngày cuối hiện tại hoặc nhỏ hơn ngày hệ thống | NEW_END_INVALID | Lưu khoá ở giao diện; máy chủ từ chối, không ghi [AI đề xuất câu chữ] |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả cũ, không ghi lần hai |
| Chờ khoá `Room` quá (CF-31 cộng 5 giây) | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ giá trị đã nhập; không lưu theo `RequestId` |
| Ngày hệ thống đổi giữa lúc mở hộp và lúc lưu | ERR-DAY | Tải lại rồi làm lại; không lưu theo `RequestId` [theo BR-M02-107; CMD-05 chưa nêu `ExpectedDate`, xem Còn mở] |
| Sửa hoặc xoá khoá | NOT_SUPPORTED | Không có thao tác sửa và xoá; từ chối nếu gọi thẳng API |
| Khoá hoặc phòng không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Quản lý khách sạn thấy mọi khoá của các phòng thuộc khách sạn đang mở; không thấy khoá của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K78 `RoomBlock/Create`, K79 `RoomBlock/Extend`, K80 `RoomBlock/Close`; màn xem danh sách là thao tác chỉ xem, không phải key (tên `RoomBlock/Index` [AI đề xuất]). Mã truy vết SRS (không dùng làm tên quyền): M02-F06-VIEW, -ADD, -EXTEND, -CLOSE.
- Khoá hàng loạt (`M02-F05-BULK_BLOCK`) thuộc chức năng F-02-05 của Quản trị viên, không thuộc phạm vi quyền ở đây.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `RoomBlock` | SELECT | `Id`, `RoomId`, `Type`, `Reason`, `StartDate`, `PlannedEndDate`, `ActualEndDate`, `CreatedDate`, `CreatedUser` (lọc `HotelId`, `RoomId`); ba cột `EffectiveFrom`, `EffectiveTo`, `IsOverdue` tính ra khi đọc, không lưu |
| `RoomBlock` | INSERT | `HotelId` (sao từ `Room`), `RoomId`, `Type`, `Reason`, `StartDate`, `PlannedEndDate`, `CreatedDate`, `CreatedUser` — khoá mới (K78) và khoá mới của gia hạn (K79) |
| `RoomBlock` | UPDATE | `ActualEndDate`, `UpdatedDate`, `UpdatedUser` — chỉ khi đóng khoá (K80) và phần đóng khoá cũ của gia hạn (K79); không có thao tác sửa nào khác, không DELETE |
| `Room` | SELECT | `Id`, `HotelId`, `Code`, `ZoneId`, `FloorId`, `RoomTypeId` — kiểm phòng cùng khách sạn, sao `HotelId`, giữ khoá độc quyền hàng `Room` trong TX-11; KHÔNG ghi `HousekeepingStatus` |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) — thời hạn chờ khoá `Room` |
| `TimeSystem` (MOD-11) | SELECT | `Date` — ngày hệ thống (VW-01, DC-01) cho `StartDate` mặc định, kiểm ngày và `ActualEndDate` khi đóng khoá (R-02-06-4, R-02-06-15, R-02-06-18) |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |

Bảng của module khác đã có ở `sql-table/`: ngày hệ thống (MOD-11, VW-01, `TimeSystem`; A-68) được khai ở `tables:` là chỉ đọc; phòng-đơn (MOD-06, do GATE-08 của bên đăng ký đọc, MOD-02 không đọc trực tiếp; A-70) không khai ở `tables:`. Sự kiện EV-21 (đặt, đóng, gia hạn) phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS.

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột, ô, nút lấy từ bảng Trường dữ liệu và Hành động của SRS (`04_F06_khoa-phong`), thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Lưới trong hộp chưa kiểm template nào của khung khớp hoàn toàn (`child-grid` có `roomId` hay `list-in-dialog`): ghi "chưa kiểm".

**Màn và luồng.** M1 Danh sách khoá của một phòng (`list` hiển thị trong hộp `dialog-xl`, mở từ menu ⋮ "Khoá phòng" của dòng phòng ở F-02-05 M1) → bấm **Khoá phòng** → M2 Hộp khoá phòng (`form-dialog`, `dialog-md`); bấm `Gia hạn` trên dòng khoá `OutOfOrder` đang hiệu lực → M3 Hộp gia hạn (`form-dialog`, `dialog-md`); bấm `Mở khoá` trên dòng khoá đang hiệu lực → M4 Xác nhận mở khoá (`confirm`, `dialog-md`). Lưu khoá hoặc gia hạn thành công mà có cảnh báo → M5 Hộp cảnh báo đơn trùng (`confirm` thông báo, `dialog-md`, chỉ nút Đóng). Không có nút Sửa và Xoá khoá. Không có màn xem riêng: danh sách đã hiện đủ cột (D11).

**M1 — Danh sách khoá của một phòng.** Đầu hộp: "Khoá phòng [Mã] · [Loại phòng] · [Tầng] · [Khu vực]", nút `Khoá phòng` (chính), `Đóng`. Hàng chip: *Tất cả · Đang hiệu lực · Đã đóng* (kèm số đếm; mặc định "Tất cả" [AI đề xuất]). Lưới (≤ 8 cột hiện mặc định): STT · Loại (pill xám có icon: OutOfOrder "hỏng tạm thời" / OutOfService "ngừng phục vụ dài hạn") · Lý do (xuống dòng, có `title`) · Ngày bắt đầu · Ngày cuối khoá dự kiến · Ngày đóng · Trạng thái (pill có viền: "Đang hiệu lực" xanh; "Quá hạn dự kiến" cam khi `IsOverdue`; "Đã đóng" xám; khoá chưa bắt đầu hiện "Đang hiệu lực" kèm chữ phụ "bắt đầu dd/MM/yyyy") · Người tạo; Ngày tạo ẩn mặc định. Sắp mặc định `StartDate` giảm dần; phân trang 50 dòng. Cột tác vụ: `Gia hạn` (chỉ khoá `OutOfOrder` chưa đóng), `Mở khoá` (chỉ khoá chưa đóng). Lưới con ít dòng nên không có hàng tìm ở cột. Rỗng chưa có dữ liệu: "Phòng này chưa từng bị khoá" + nút "Khoá phòng"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp khoá phòng (`dialog-md`).** Đầu thân: dải chỉ đọc "Phòng [Mã] · [Loại phòng] · Ngày hệ thống [dd/MM/yyyy]". Ô: Loại* (ô chọn: "Hỏng tạm thời (OutOfOrder)" · "Ngừng phục vụ dài hạn (OutOfService)"), Lý do* (nhiều dòng, ≤ 500, đếm ký tự), và MỘT hàng hai ô ngày: Ngày bắt đầu* (ô ngày, điền sẵn ngày hệ thống, không chọn được ngày trước đó) · Ngày cuối khoá dự kiến (ô ngày; bắt buộc và có dấu * khi Loại là OutOfOrder; khoá `disabled` thật và trống khi OutOfService, kèm ghi chú "Khoá dài hạn không có ngày cuối"; ghi chú dưới ô: "Ngày cuối cùng phòng còn bị khoá theo kế hoạch, tính cả ngày đó"). Lỗi chặn (GATE-08, `ERR-STATE`, `ERR-BUSY`, `ERR-DAY`, "Không kiểm tra được phòng này; hãy thử lại") hiện `g-note` tông lỗi ở đầu thân hộp, giữ mọi giá trị đã nhập, mở lại nút. Nút: `Khoá phòng` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng`, biểu tượng hợp lệ; KHÔNG có `Xoá` và "Lưu và thêm mới".

**M3 — Hộp gia hạn (`dialog-md`).** Đầu thân (`ct-info` chỉ đọc): Phòng, Loại (OutOfOrder), Ngày bắt đầu, Ngày cuối khoá dự kiến hiện tại (kèm pill "Quá hạn dự kiến" nếu có). Ô: Ngày cuối khoá dự kiến mới* (ô ngày; lớn hơn ngày hiện tại, không trước ngày hệ thống), Lý do* (kế thừa, sửa được). Dòng gợi ý: "Khoá hiện tại sẽ được đóng và một khoá mới cùng loại bắt đầu từ [ngày]; phòng không có khoảng hở nhận khách". Nút: `Gia hạn` (chính), `Đóng`.

**M4 / M5.** M4 (chốt lại theo mã, dev 2026-12-24): tiêu đề "Mở khoá phòng [Mã]?" và MỘT câu "Phòng nhận khách lại từ [dd/MM/yyyy]." (ngày = ngày đóng khoá do màn đọc ngày hệ thống rồi áp R-02-06-15: khoá chưa bắt đầu thì lấy ngày bắt đầu; không đọc được ngày hệ thống thì câu "Phòng nhận khách lại từ ngày hệ thống."). Không nêu loại / lý do / ngày bắt đầu, không câu kỹ thuật "máy chủ", không dòng nhắc lịch sử, không vế "nếu không còn khoá hiệu lực nào khác" (dev chốt: không thêm), nút `Mở khoá` (chính, không phải nút nguy hiểm) / `Huỷ`; không đóng khi từ chối. M5 (câu chữ chốt lại 2026-12-31): mỗi cảnh báo một dòng, in nguyên câu của bên đăng ký (R-06-03-18; câu đã nêu mã đơn và ngày nên không ghép thêm). Có đơn đặt trước trùng thời gian khoá: tiêu đề "Khoá đã ghi, nhưng có N đơn đặt phòng trùng" (N chỉ đếm đơn trùng), câu cuối "Hãy xếp lại phòng cho đơn trùng ở màn Sơ đồ phòng hoặc Đặt phòng. Khoá vẫn có hiệu lực." (không dùng chữ "module"). Chỉ có khách đang ở sắp trả phòng hoặc ghi chú thiếu phòng: tiêu đề "Khoá đã ghi, có điều cần lưu ý", câu cuối "Khoá vẫn có hiệu lực.", không nhắc xếp lại phòng. Nút `Đóng`.

**Hình phác (M1 / M2).**
```
 M1 (xl) Khoá phòng 201 · Deluxe · Tầng 2 · Toà A            [Khoá phòng] [Đóng]
 Tất cả | Đang hiệu lực | Đã đóng
 STT Loại          Lý do          Bắt đầu    Cuối dự kiến Ngày đóng Trạng thái       Người tạo
  1  Hỏng tạm thời Hỏng điều hoà  20/11/2026 25/11/2026   —         Đang hiệu lực    ql01   [Gia hạn][Mở khoá]
  2  Hỏng tạm thời Sơn lại tường  01/10/2026 05/10/2026   06/10/2026 Đã đóng          ql01
 M2 (md)  Khoá phòng 201 · Deluxe        Ngày hệ thống 21/11/2026
  Loại*       [ Hỏng tạm thời (OutOfOrder)   v ]
  Lý do*      [ Hỏng điều hoà                  ]
  Ngày bắt đầu* [ 21/11/2026 ]   Ngày cuối khoá dự kiến* [ 25/11/2026 ]
                                              [Đóng] [Khoá phòng]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-06-1 | Danh sách khoá là hộp `dialog-xl` của MỘT phòng, mở từ menu ⋮ của dòng phòng ở F-02-05 (đúng chữ SRS "danh sách khoá của một phòng"); ngoài ra các lối nhỏ trong hộp phòng. Lưới chưa kiểm template khung (`child-grid` hay `list-in-dialog`) | Thêm tab hoặc màn "Khoá phòng" toàn khách sạn để thấy mọi khoá quá hạn một chỗ: ngoài SRS, cần thêm endpoint danh sách theo khách sạn và chức năng mới |
| UI-02-06-2 | Nhãn nút trên dòng là **"Mở khoá"** (đúng SRS) dù key K80 ở tệp luồng tên "Đóng khoá" (đặt `ActualEndDate`) | Đổi nhãn nút thành "Đóng khoá" cho khớp tên key: người dùng dễ hiểu lầm là khoá thêm |
| UI-02-06-3 | Cảnh báo GATE-08 mức cảnh báo hiện SAU khi đã ghi khoá (M5), đúng BR-M02-041 và luồng bước 6 | Hiện trước khi ghi và xác nhận mới ghi (như sửa phòng và hàng loạt ở F-02-05): lệch chữ "VẪN ghi khoá, rồi hiện danh sách" của SRS |
| UI-02-06-4 | Ô ngày chỉ chọn NGÀY (không giờ), ghi lúc 00:00; SRS lưu `datetime2` nhưng nghiệp vụ so sánh theo ngày (BR-M02-039) | Ô ngày giờ: ngoài SRS, người dùng nhập giờ không có tác dụng |
| UI-02-06-5 | Chip lọc mặc định "Tất cả" (SRS chỉ nêu ba giá trị, không nêu mặc định); thứ tự mặc định `StartDate` giảm dần | Mặc định "Đang hiệu lực" để chọn nhanh khoá cần đóng hoặc gia hạn |
| UI-02-06-6 | Không có Xuất / Nhập Excel (điểm chung C3); lưới con trong hộp không có hàng tìm ở cột (ít dòng; luật L4 miễn lưới con) | Thêm `Xuất Excel` theo chuẩn list: thêm endpoint `Export` |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67).
- `CMD-05` (đầu vào) không có `ExpectedDate`, trong khi BR-M02-107 nêu `ERR-DAY` cho lệnh khoá và gia hạn, và `StartDate` phải không nhỏ hơn ngày hệ thống: SRS chưa nói lệnh so ngày hệ thống lúc mở hộp với lúc lưu bằng `ExpectedDate` hay chỉ kiểm `StartDate` ở máy chủ. Đang theo cách thứ hai (R-02-06-4) và liệt kê `ERR-DAY` ở bảng lỗi theo SRS; GĐ 6 chốt.
- BR-M02-039 nói khoá `OutOfOrder` có trước hợp đồng 0.4.46 mà `PlannedEndDate` trống thì giữ nguyên; `CK_RoomBlock_PlannedEnd` của `sql-table/RoomBlock.sql` không cho `Type` 0 trống `PlannedEndDate`. Không xung đột ở CSDL mới trắng (không có dữ liệu cũ); chỉ cần lưu ý nếu sau này nạp dữ liệu cũ.
- Mã hành động của hai nút Thử lại / Tiếp tục thuộc F-02-05 (không thuộc chức năng này).
- Khi MOD-06 gọi CMD-05 lồng trong luồng của mình (Đổi phòng kèm khoá phòng cũ, R-02-06-25), lệnh chạy trong TX-02 của bên gọi hay mở TX-11 riêng, và có dùng `RequestId` hay không: SRS chưa nói, chốt ở GĐ 6 (không tự đoán).
- Đã sửa theo soát chéo 2026-11-21 (mặc định ◐ của AI, dev đã duyệt gộp theo mặc định ngày 2026-11-21 (A-81)): bảng lỗi bỏ mã `EXTEND_NOT_ALLOWED`, mọi trường hợp gia hạn khoá không đạt dùng `ERR-STATE`; định nghĩa `PlannedEndDate` "ngày cuối khoá, tính cả ngày đó" (R-02-06-5, R-02-06-22) giữ nguyên làm chuẩn cho F-06-06.
