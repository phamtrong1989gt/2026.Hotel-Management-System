---
id: F-08-05
name: Chuyển trang và chuyển Folio
module: FolioLedger
module_no: 8
actor: THU_NGAN — Thu ngân
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §2.2 §3 K17, doc/modules/MOD-08_giao-dich-folio/04_F05_chuyen-trang-va-chuyen-folio.md, doc/modules/MOD-08_giao-dich-folio/01_quy-tac-chung.md, doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md, doc/modules/MOD-08_giao-dich-folio/06_tich-hop.md, doc/modules/MOD-08_giao-dich-folio/07_nghiem-thu_F05.md, A-09, A-10, A-18, A-22, A-23, A-24, A-55, A-59, A-60, A-62, A-67, A-70, Q-63, Q-64, DC-08, DC-13, GATE-07, TX-07, EV-07, CMD-03, INV-03, INV-13, INV-16, INV-21, XF-08, BR-M08-067, BR-M08-068, BR-M08-069, BR-M08-070, BR-M08-071, BR-M08-072, BR-M08-073, BR-M08-074, BR-M08-197, BR-M08-198, BR-M08-213]
tables:
  - sql-table/Transaction.sql | doc-ghi
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/FolioSetting.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EProcessLogAction, EReferentType, EPostMode, EReservationRoomStatus, EServiceNature, EPaymentKind, EBindingCode]
open: []
---

# F-08-05 — Chuyển trang và chuyển Folio

## Mục tiêu
Cho Thu ngân chuyển một hoặc nhiều giao dịch hiệu lực giữa các trang của cùng một Folio (cách chia bill trong một Folio) hoặc sang Folio khác của cùng đơn, kể cả sổ quỹ chung (cách dồn bill), mà **không đổi số tiền và không sinh giao dịch mới**: chỉ đổi cột `Page` hoặc `FolioReservationRoomId` của giao dịch đã ghi (tiền đã thu còn đổi phòng được tính tiền khi chuyển Folio, R-08-05-37). Số dư các bill liên quan đổi; tổng `Balance` của đơn không đổi.

Ngoài chuyển nguyên phiếu, chức năng còn có **Chia cho các phòng** (dev 2026-12-11, R-08-05-27…36): tách MỘT phiếu thu hoặc đặt cọc thành nhiều phần gán cho các phòng, để phí và tiền của từng phòng cân nhau. Riêng lệnh này CÓ sinh giao dịch mới (một dòng đảo và các phần).

Chức năng này là chức năng của một key ở luồng 2 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.2 và §3), tác nhân Thu ngân (`THU_NGAN`, A-22):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K17** | Chuyển trang hoặc chuyển Folio | `MoveTransaction` | `GD.DaGhi` → giữ (giao dịch vẫn hiệu lực, không đổi trạng thái) | `Folio/MoveTransaction` |

K17 gom hai thao tác con là chuyển trang và chuyển Folio (A-23): cùng một key, cùng một tên quyền. Hai mã hành động nhạy cảm của SRS (`M08-F05-MOVE_PAGE`, `M08-F05-MOVE_FOLIO`) chỉ là cột truy vết (A-09). Giao dịch ở `GD.DaHuy` (trang 100) không chuyển được.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Thu ngân (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12, nên vai trò quản trị có mọi quyền). SRS ghi tác nhân "Lễ tân, Kế toán"; tệp luồng gán Thu ngân (A-22).
- Người dùng đã mở màn Folio của một đơn thuộc khách sạn đang mở (F-08-01, A-10) và chọn một hoặc nhiều giao dịch hiệu lực, không ở trang 100, của MỘT Folio và MỘT trang; Folio nguồn chưa đóng sổ.
- Ngày hệ thống của khách sạn đọc được từ MOD-11 (VW-01) để lệnh mang `ExpectedDate`.
- Kiểm tra bill trong hoá đơn điện tử (MOD-09, GATE-07): MOD-09 đăng ký kiểm này ở F-09-06 (R-09-06-44), bảng hoá đơn đã có ở `sql-table/` (A-74); khi chưa có bên đăng ký, GATE-07 chỉ chạy các kiểm sẵn của MOD-08.

## Luồng chính
**Chuyển trang hoặc chuyển Folio — key K17 `MoveTransaction` (`GD.DaGhi` → giữ)** (M08-F05-MOVE_PAGE, M08-F05-MOVE_FOLIO)
1. Người dùng chọn các dòng ở lưới giao dịch của màn Folio, mở menu Hành động rồi bấm "Chuyển trang" hoặc "Chuyển FOLIO". Chọn giao dịch gốc thì các dòng điều chỉnh một phần còn hiệu lực của nó tự được chọn kèm và hiện nhãn "kèm [k] dòng điều chỉnh"; chọn dòng điều chỉnh mà không chọn gốc thì chặn "Dòng điều chỉnh phải chuyển cùng giao dịch gốc [mã]". Không chọn giao dịch nào: "Bạn chưa chọn giao dịch nào".
2. Hộp thoại mở, hiện số giao dịch chọn, Folio, phòng và trang nguồn; giao diện đọc ngày hệ thống làm `ExpectedDate` và sinh MỘT `RequestId` cho ý định này, giữ khi bấm lại hoặc tải lại.
3. Người dùng chọn trang đích (chuyển trang) hoặc Folio đích kèm trang đích (chuyển Folio), nhập ghi chú tuỳ chọn, bấm "Xác nhận thực hiện".
4. Máy chủ tra `RequestId` (đã Thành công hoặc `ERR-STATE` thì trả kết quả cũ, không ghi lần hai), kiểm `ExpectedDate` (thiếu hoặc sai: `ERR-INPUT`; khác ngày lúc commit: `ERR-DAY`), rồi mở một giao dịch TX-07: lấy khoá chia sẻ `TimeSystem`, khoá `Reservation` của đơn ĐỘC QUYỀN, khoá độc quyền từng giao dịch theo `Id` tăng dần. Chờ khoá của Đóng ngày quá hạn thì `ERR-BUSY`: giữ hộp thoại và `RequestId`, không ghi.
5. Máy chủ chạy GATE-07 với `Operation` là chuyển trang hoặc chuyển Folio (Folio nguồn và đích chưa đóng sổ; bill nguồn và bill đích chưa nằm trong hoá đơn còn hiệu lực), kiểm trang đích hoặc Folio đích, kiểm đủ dòng điều chỉnh đi kèm, kiểm điều kiện dấu của mọi bill bị chạm. Có vướng: từ chối cả lệnh, không ghi gì, liệt kê giao dịch vướng.
6. Không vướng: đổi `Page` hoặc `FolioReservationRoomId` (kèm `Page` đích) của từng giao dịch (giao dịch thanh toán chuyển Folio thì đổi cả phòng được tính tiền, R-08-05-37), ghi nhật ký cùng giao dịch, ghi sự kiện EV-07 cho từng giao dịch vào hàng đợi sự kiện.
7. Máy chủ kiểm tổng `Balance` của đơn trước và sau bằng nhau; lệch thì huỷ toàn bộ. Hợp lệ thì commit và lưu kết quả theo `RequestId`.
8. Giao diện thông báo thành công, đóng hộp thoại và nạp lại màn Folio: `Balance` từng Folio và từng bill đổi đúng.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-08-05-1 | Mọi thao tác chỉ xử lý khách sạn đang mở; `HotelId` của giao dịch, đơn và Folio đích phải trùng khách sạn của lệnh, máy chủ đối chiếu và từ chối khi khác (kể cả gọi thẳng API), không ghi gì. | BR-M08-001, A-10 |
| R-08-05-2 | Sổ cái chỉ ghi thêm: chuyển chỉ đổi hai cột `Page` và `FolioReservationRoomId` của giao dịch đã ghi (ngoại lệ có tên của sổ cái), mọi cột tiền, dịch vụ, ngày, snapshot, `DateSystem`, `ShiftId` không đổi; `UseReservationRoomId`, `RoomId` chỉ đổi với giao dịch thanh toán khi chuyển Folio (R-08-05-37); không sinh giao dịch mới; không có nút Sửa hay Xoá giao dịch. | BR-M08-002, BR-M08-003, BR-M08-067, BR-M08-069, INV-01 |
| R-08-05-3 | Người dùng chọn một hoặc nhiều giao dịch HIỆU LỰC của cùng một Folio và một trang; giao dịch ở trang 100 (đã huỷ, cả giao dịch gốc lẫn giao dịch đảo dấu) không chọn được; không chọn giao dịch nào thì chặn "Bạn chưa chọn giao dịch nào". | BR-M08-067, INV-25 |
| R-08-05-4 | Một lệnh chuyển là một đơn vị nguyên tử: một giao dịch vướng thì từ chối CẢ lệnh, không ghi gì và liệt kê giao dịch vướng; không có trạng thái ghi một phần. | BR-M08-067, BR-M08-015 |
| R-08-05-5 | Một lệnh chuyển tối đa 200 giao dịch, tính cả các dòng điều chỉnh chọn kèm (cùng giới hạn với lệnh huỷ). Chọn quá 200 thì nút "Xác nhận thực hiện" khoá và lệnh gửi thẳng bị chặn "Một lệnh chuyển tối đa 200 giao dịch, bạn đã chọn [N]", không ghi gì; muốn chuyển nhiều hơn thì chia thành nhiều lệnh, mỗi lệnh là một đơn vị nguyên tử riêng. | BR-M08-213, BR-M08-059 |
| R-08-05-6 | Chuyển trang đổi `Page` sang trang đích trong cùng Folio: trang đích từ 1 đến số trang Folio tối đa của khách sạn (CF-08, `FolioSetting.MaxPage`, mặc định 6 khi chưa có dòng, cận trên 99) và khác trang nguồn; trang đích trùng trang nguồn, ngoài khoảng hoặc bằng 100 bị chặn "Trang đích không hợp lệ". Đây là cách chia bill trong một Folio. | BR-M08-068, BR-M08-022, CF-08, D36 |
| R-08-05-7 | Chuyển Folio đổi `FolioReservationRoomId` sang một phòng-đơn khác của CÙNG đơn hoặc sang sổ quỹ chung (và ngược lại); Folio đích khác Folio nguồn, cùng đơn (INV-16) và chưa đóng sổ; Folio đích trùng Folio nguồn hoặc thuộc đơn khác bị chặn "Folio đích không hợp lệ". `Page` đích mặc định giữ trang hiện tại, đổi được trong cùng lệnh, cùng điều kiện khoảng với R-08-05-6. Đây là cách dồn bill (ví dụ công ty trả phòng thì dồn vào sổ quỹ chung). | BR-M08-069, INV-16, D36 |
| R-08-05-8 | Folio nguồn hoặc đích đã đóng sổ (phòng-đơn thuộc nhóm Cuối: Checkout, Cancel, NoShow; hoặc sổ quỹ chung của đơn đã hoàn tất theo DC-16) thì chặn: Folio phòng "Cập nhật thất bại, trạng thái phòng CHECKOUT không thể cập nhật" (hoặc CANCEL, NO SHOW); sổ quỹ chung "Cập nhật thất bại, đơn đã Checked out, Cancelled hoặc No-show". Muốn sửa Folio đã đóng sổ thì dùng F-08-08. | BR-M08-072, BR-M08-006, GAP-16 |
| R-08-05-9 | Bill nguồn và bill đích PHẢI chưa nằm trong hoá đơn điện tử còn hiệu lực (MOD-09 đăng ký kiểm vào GATE-07 với `Operation` chuyển trang và chuyển Folio), ngược lại chặn mã `BILL_TRONG_HOA_DON` và hiện "thông điệp của bên đăng ký (MOD-09)" thay cho câu SRS. Đây là kiểm phòng thủ (bill chỉ vào hoá đơn khi đơn hoàn tất và Folio đã đóng sổ, mà Folio đã đóng sổ bị R-08-05-8 chặn trước) nhưng vẫn chạy để chặn dữ liệu lệch. Bên đăng ký là MOD-09 (F-09-06, R-09-06-44). | BR-M08-068, BR-M08-069, GATE-07, GAP-04, INV-13 [AI đề xuất: mã và thông điệp theo C3, Q-73] |
| R-08-05-10 | Chuyển trang và chuyển Folio KHÔNG đòi giao dịch cùng ngày hệ thống (khác Huỷ), vì không đổi tổng của đơn: GATE-07 nhận tham số `Operation` và chỉ kiểm ngày hệ thống (INV-12) và kiểm "chưa có dòng điều chỉnh một phần còn hiệu lực" khi `Operation` là huỷ. GATE-07 không chạy cho dòng điều chỉnh của F-08-08. | BR-M08-071, OQ-M08-005 (đã đóng), GATE-07 |
| R-08-05-11 | Tổng `Balance` của đơn trước và sau lệnh bằng nhau tuyệt đối; máy chủ kiểm trong cùng giao dịch, lệch thì huỷ toàn bộ. Số dư của bill nguồn giảm và bill đích tăng đúng tổng `Total` đã chuyển; chuyển trang giữ nguyên `Balance` của Folio, chuyển Folio đổi `Balance` của hai Folio. Chuyển nhiều lần qua các Folio A, B, C rồi về A thì `Balance` từng Folio trở về giá trị ban đầu. Số dư không lưu cột nào, luôn tính ra. | BR-M08-070, BR-M08-004, INV-03 |
| R-08-05-12 | Điều kiện dấu của bill sau chuyển (D89): máy chủ kiểm lại mọi bill bị chạm (nguồn và đích) trong cùng giao dịch, theo thứ tự `Id` tăng dần của giao dịch hiệu lực còn lại: (a) với mỗi dòng Refund, tổng `Total` của các giao dịch hiệu lực cùng bill có `Id` không lớn hơn `Id` của dòng đó phải không dương; (b) với mỗi dòng `COMPENSATION`, tổng như vậy phải không âm. Vi phạm thì từ chối cả lệnh, không ghi gì, "Chuyển làm bill ([Folio phòng … / sổ quỹ chung], trang [n]) vi phạm điều kiện hoàn tiền hoặc đền bù của giao dịch [mã]". **Từ 2026-12-26 (A-235 — chặn lách trần hoàn A-232 qua Chuyển / Chia):** (c) với mỗi bill bị chạm, TIỀN THẬT ĐÃ THU RÒNG sau lệnh (Thanh toán + Đặt cọc − Hoàn tiền, KHÔNG tính Công nợ đối tác — cùng hàm dùng chung `FolioRules.MoneyOf` của F-08-03 R-08-03-13) không được ÂM và thấp hơn trước lệnh; vi phạm thì từ chối cả lệnh (Chuyển trang, Chuyển Folio và «Chia cho các phòng»), không ghi gì, mã `SIGN_RULE`, câu "Chuyển làm tiền thật đã thu của bill ([Folio phòng … / sổ quỹ chung], trang [n]) âm [M] vì bill đã hoàn tiền: hãy chuyển cả dòng hoàn tiền đi cùng, hoặc chia phiếu để phần đã hoàn ở lại" (Chia: "Chia làm tiền thật …" cùng phần sau). **[Sửa câu cùng ngày sau review]** Khi bill vi phạm là bill ĐÍCH của lệnh Chuyển (nhận dòng hoàn tiền mà chưa thu đủ) thì câu là "Chuyển làm tiền thật đã thu của bill ([Folio phòng … / sổ quỹ chung], trang [n]) âm [M] vì bill này chưa thu đủ cho dòng hoàn tiền chuyển đến: hãy chuyển cả dòng thu tiền đi cùng" (Chia chỉ chuyển phiếu thu nên không có trường hợp này). Bill vốn đã âm từ trước mà lệnh không làm thấp hơn thì không chặn. Lý do: bill có tiền DV ròng âm (giảm giá lớn hơn tiền DV) thì điều kiện dấu (a) không bắt được việc chuyển dòng Thanh toán đi sau khi đã hoàn, để rồi hoàn thêm ở bill đích — tổng hoàn vượt tổng tiền thật đã thu của đơn. | BR-M08-197, BR-M08-117, BR-M08-142, D89; A-235 |
| R-08-05-13 | Giao dịch gốc và mọi dòng điều chỉnh một phần còn hiệu lực trỏ về nó (`ReferentType` Edit, `PostMode` 0 hoặc trống, chưa huỷ) PHẢI đi cùng nhau trong một lệnh, vì dòng điều chỉnh phải cùng Folio và cùng bill với gốc. Giao diện tự chọn kèm dòng điều chỉnh khi chọn gốc (nhãn "kèm [k] dòng điều chỉnh"); chọn dòng điều chỉnh mà không chọn gốc bị chặn "Dòng điều chỉnh phải chuyển cùng giao dịch gốc [mã]"; máy chủ kiểm lại, lệnh gửi thẳng thiếu gốc hoặc thiếu một dòng điều chỉnh bị từ chối cả lệnh. | BR-M08-198, BR-M08-048, BR-M08-116 |
| R-08-05-14 | Giao dịch gốc đã được điều chỉnh bằng F-08-08 (dòng `PostMode` 1 nằm ở bill điều chỉnh của sổ quỹ chung, không cùng bill với gốc nên không đi cùng được) KHÔNG chuyển trang hoặc chuyển Folio được: chặn "Giao dịch đã được điều chỉnh sau Check-out hoặc sau đóng ngày, không chuyển trang hoặc chuyển Folio được". | BR-M08-198, D91 |
| R-08-05-15 | Thông tin khách nhập tay của bill (`FolioPageInfo`) đi theo bill, KHÔNG đi theo giao dịch: chuyển trang và chuyển Folio không chuyển, không sửa và không xoá dòng `FolioPageInfo` nào; người dùng nhập lại ở bill đích nếu cần. | BR-M08-114, BR-M08-068, BR-M08-069 |
| R-08-05-16 | Ghi chú của hộp thoại là tuỳ chọn, tối đa 500 ký tự, ghi vào nhật ký trước và sau; không bắt buộc lý do. Quá 500 ký tự thì chặn ở giao diện lẫn máy chủ. | BR-M08-073, BR-M08-194 |
| R-08-05-17 | Lệnh chuyển mang `ExpectedDate` BẮT BUỘC, là ngày hệ thống người dùng thấy lúc mở hộp thoại (VW-01). Thiếu hoặc không hợp lệ: `ERR-INPUT`, hiện "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại" (máy chủ từ chối trước khi lấy khoá); khác ngày lúc commit: `ERR-DAY`, hiện "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình"; hai kết quả này KHÔNG lưu theo `RequestId`. Chuyển không ghi `DateSystem` nào, nhưng vẫn kiểm ngày vì thao tác thuộc một ngày kinh doanh. | BR-M08-007, BR-M08-013, BR-M08-213, DC-01 |
| R-08-05-18 | `RequestId` do giao diện sinh MỘT lần khi mở hộp thoại, giữ khi bấm lại, gửi lại hoặc tải lại, chỉ sinh mới sau một lần thành công hoặc sau `ERR-STATE`; giữ nguyên sau `ERR-BUSY`, `ERR-DAY`, `ERR-INPUT` và mọi từ chối khác. Máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` theo (`HotelId`, `RequestId`) ở `CommandRequest`, tra TRƯỚC khi so `ExpectedDate` và TRƯỚC khi lấy khoá; gửi lại cùng `RequestId` trả kết quả cũ (`ERR-DUP`), không ghi lần hai. | BR-M08-013, DC-08, CommandRequest.sql |
| R-08-05-19 | Giao dịch đã đổi trạng thái giữa lúc người dùng mở hộp và lúc xác nhận (đã huỷ, đã chuyển đi nơi khác) thì `ERR-STATE`: "Trạng thái đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại.", không ghi gì, lưu theo `RequestId`, giao diện sinh `RequestId` mới. | BR-M08-014, LF-M08-02 |
| R-08-05-20 | Thứ tự khoá TX-07: khoá chia sẻ `TimeSystem`, khoá `Reservation` của đơn chứa giao dịch ĐỘC QUYỀN ngay từ đầu (mọi lệnh ghi tiền, Folio #100), rồi khoá độc quyền từng giao dịch theo `Id` tăng dần. Chờ khoá `TimeSystem` mà Đóng ngày giữ quá thời hạn (CF-31 cộng 5 giây, `Hotel.GateRunTimeoutSeconds`, trống tính 60) thì `ERR-BUSY`, không ghi gì, hiện "Hệ thống đang đóng ngày, thử lại sau ít phút", không lưu theo `RequestId`. | BR-M08-014, BR-M08-015, TX-07, CF-31 |
| R-08-05-21 | Mỗi giao dịch được chuyển phát MỘT sự kiện EV-07 mang mã giao dịch, Folio và trang cũ, mới; không đồng bộ, ghi vào hàng đợi trong cùng giao dịch; chưa có bên nhận (điểm gắn EP-04). Chuyển KHÔNG phát EV-05 hay EV-06 (không đổi kho). Phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS. | BR-M08-074, BR-M08-019, EV-07, A-55 |
| R-08-05-22 | Nhật ký ghi vào `adm.Log` của lõi cùng giao dịch với dữ liệu nghiệp vụ (A-67): một dòng thao tác với hành động `MoveTransaction` cho mỗi lệnh; và MỘT dòng mỗi trường đổi của mỗi giao dịch, `Action` = "trường: cũ → mới" (`Page: 1 → 2`; khi chuyển Folio thêm `FolioReservationRoomId: [mã cũ] → [mã mới]`), `ObjectType` / `ObjectId` = chức năng / giao dịch, `DepartmentId` = khách sạn; ghi chú (nếu có) đi kèm. Lõi từ chối ghi thì cả lệnh rollback. | BR-M08-020, BR-M08-073, A-67, A-56 |
| R-08-05-23 | Nhật ký của chức năng không chứa dữ liệu cá nhân của khách: các cột ghi nhật ký chỉ là số hiệu trang, mã Folio và mã phòng; `FolioPageInfo` (bản sao dữ liệu cá nhân) không đi theo giao dịch nên không bao giờ xuất hiện trong nhật ký của lệnh chuyển. | BR-M08-114, Q-62, A-67 [AI đề xuất] |
| R-08-05-24 | Chuyển trang và chuyển Folio là hành động nhạy cảm có mã truy vết riêng (`M08-F05-MOVE_PAGE`, `M08-F05-MOVE_FOLIO`); ở PMS cả hai dùng MỘT tên quyền của K17 (`Folio/MoveTransaction`), mã SRS chỉ là cột truy vết. Giai đoạn 1 luồng phẳng, chưa chặn ai. | BR-M08-073, BR-M08-021, A-09, A-23, D12 |
| R-08-05-25 | Mọi số tiền là VND nguyên đồng; chức năng KHÔNG tính lại thuế, phí hay tổng của giao dịch (không đi qua CMD-02): lệnh đi qua CMD-03 và chỉ đổi vị trí giao dịch. | BR-M08-008, BR-M08-016, CMD-03 |
| R-08-05-26 | Chức năng thuộc MỘT key: K17 `MoveTransaction`; key không đổi trạng thái giao dịch (`GD.DaGhi` → giữ), ghi nhật ký với đúng hành động đó. Chuyển trang và chuyển Folio là hai thao tác con của K17 (A-23), không là hai key. | 16_NEW_BusinessFlow §3, A-18, A-23 |
| R-08-05-27 | Chia cho các phòng (lệnh `SplitPayment`): tách MỘT phiếu Thanh toán hoặc Đặt cọc còn hiệu lực (không ở trang 100, tiền thu, chưa có dòng điều chỉnh) thành 1..50 phần ở bill khác của CÙNG đơn; mỗi bill nhận tối đa một phần; phần không chia ở lại bill cũ; tổng các phần cộng phần ở lại bằng đúng phiếu gốc. Số tiền mỗi phần là số dương, tròn đồng. **[SỬA 2026-12-11, dev duyệt sửa lỗi]** Một bill có thể nhận nhiều phần khi khác phòng được tính (`UseRoomKey`), kể cả bill đang giữ phiếu (R-08-05-38). | dev 2026-12-11; Folio decisions #78 |
| R-08-05-28 | Sổ chỉ ghi thêm: phiếu gốc đổi `Page` = 100, `ReferentType` = Split, `ReferentId` = dòng đảo; thêm MỘT dòng đảo (trang 100, `ReferentType` Split, `PostMode` Split) và các phần (kể cả phần ở lại: `ReferentType` Replace, `ReferentId` = gốc, `PostMode` Split). Không sửa số tiền của dòng nào. | INV-01, dev 2026-12-11 |
| R-08-05-29 | Mỗi phần giữ ngày hệ thống, ca, dịch vụ, hình thức thanh toán, mã tham chiếu và ghi chú của phiếu gốc; chỉ số tiền, Folio, trang và phòng sử dụng là mới. Giờ ghi và người ghi là lúc chia, người chia. Không đòi ca mở, không đòi phiếu cùng ngày hệ thống (không có tiền vào hay ra). | dev 2026-12-11: «Ngày dịch vụ và ngày thanh toán ko thể sửa» |
| R-08-05-30 | Phần sang Folio phòng khác mang phòng sử dụng (`UseReservationRoomId`, `RoomId`) của phòng đích nên được tính vào tiền đã trả của phòng đó; phần về sổ quỹ chung để trống phòng; phần ở cùng Folio (khác trang) giữ phòng của gốc. | dev 2026-12-11: «Thanh toán cho phòng nào thì có thể thay đổi» |
| R-08-05-31 | Folio nguồn và mọi Folio đích chưa đóng sổ (như R-08-05-8); trang đích 1..CF-08, không phải 100 và không phải bill đang giữ phiếu; bill nguồn và đích chưa nằm trong hoá đơn còn hiệu lực (như R-08-05-9). Một vướng thì từ chối cả lệnh. **[SỬA 2026-12-11, dev duyệt sửa lỗi]** Trang đích trùng bill đang giữ phiếu CHỈ được khi phần đó nêu phòng được tính (R-08-05-38). | như R-08-05-4, -8, -9; Folio decisions #78 |
| R-08-05-32 | Điều kiện dấu (R-08-05-12) tính theo đúng thứ tự `Id` sau khi ghi (dòng mới đứng sau mọi dòng cũ). Hệ quả: bill đã hoàn tiền hoặc đền bù dựa trên phiếu thì không chia được phiếu đó. Từ 2026-12-26 (A-235) Chia còn chịu điều kiện (c) của R-08-05-12: tiền thật đã thu ròng của bill cũ và các bill đích sau khi chia không được âm và thấp hơn trước lệnh. | BR-M08-197, D89; A-235 |
| R-08-05-33 | Tổng `Balance` của đơn trước và sau bằng nhau tuyệt đối, kiểm trong cùng giao dịch. | như R-08-05-11 |
| R-08-05-34 | Cặp phiếu gốc và dòng đảo (`ReferentType` Split) KHÔNG tính vào tổng thu, chi, ca ở báo cáo; niêm phong ngày của kiểm toán đêm không đếm dòng `PostMode` Split, nên chia phiếu của ngày đã đóng không làm lệch niêm phong. Màn Folio: phiếu gốc ở trang Đã huỷ ghi «Đã tách». | INV-01, dev 2026-12-11 |
| R-08-05-35 | Lệnh mang `ExpectedDate`, `RequestId` (như R-08-05-17…19) và Folio, trang của phiếu lúc mở hộp; lệch thì `ERR-STATE`. Khoá: `TimeSystem` chia sẻ → `Reservation` độc quyền → phiếu gốc độc quyền. | như R-08-05-20 |
| R-08-05-36 | Dùng quyền của K17 (`Folio/MoveTransaction`), không thêm quyền ở SSO. Nhật ký một dòng `SplitPayment` trên phiếu gốc: trang cũ → mới và từng phần (mã, Folio, trang, số tiền), không có dữ liệu cá nhân của khách. | A-09, R-08-05-22, -23 |
| R-08-05-37 | Chuyển Folio thì giao dịch THANH TOÁN (`Nature` 1: thanh toán, đặt cọc, hoàn tiền, công nợ đối tác) được tính cho phòng của Folio đích: `UseReservationRoomId` = phòng-đơn đích, `RoomId` = phòng của nó; về sổ quỹ chung thì để trống cả hai. Giao dịch dịch vụ giữ phòng đã dùng, chỉ đổi Folio chịu ghi. Chuyển trang không đổi phòng. Nhật ký ghi cả hai trường đổi. Dữ liệu đã chuyển trước ngày 2026-12-11 không tự sửa. | dev 2026-12-11: «Thanh toán cho phòng nào thì có thể thay đổi», «Làm đi» |
| R-08-05-38 | **[THÊM 2026-12-11 theo dev]** «Chia cho các phòng» gắn phòng được cho khoản ĐÃ thu không đính phòng mà không làm bill nào dư / thiếu: phần của phòng có tiền dịch vụ nằm ở chính bill đang giữ phiếu thì Ở LẠI bill đó, chỉ đính phòng (`parts[].useRoomKey` > 0, `folioKey` / `page` = bill nguồn). Hộp thêm dòng «[bill] · tính cho phòng» cho phòng còn thiếu mà tiền dịch vụ không nằm ở bill Folio riêng của phòng (ở sổ quỹ chung: mọi phòng; ở Folio phòng: chỉ phòng đó), điền sẵn số còn thiếu; phòng phiếu đang tính cho không có dòng này. `useRoomKey` 0 = bỏ đính phòng; trống = theo bill đích như R-08-05-30. Máy chủ kiểm phòng thuộc đơn. | dev 2026-12-11; Folio decisions #78 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Không chọn giao dịch nào | NO_SELECTION | "Bạn chưa chọn giao dịch nào", không gửi lệnh |
| Chọn quá 200 giao dịch (kể cả dòng điều chỉnh đi kèm) | ERR-LIMIT [AI đề xuất tên mã] | "Một lệnh chuyển tối đa 200 giao dịch, bạn đã chọn [N]"; nút khoá; lệnh gửi thẳng bị chặn, không ghi |
| Giao dịch không hiệu lực (đã huỷ, trang 100) hoặc không thuộc Folio và trang nguồn | NOT_EFFECTIVE | Từ chối cả lệnh, liệt kê giao dịch vướng [AI đề xuất tên mã và câu chữ] |
| Trang đích trùng nguồn, ngoài 1..CF-08 hoặc bằng 100 | PAGE_INVALID | "Trang đích không hợp lệ", không ghi |
| Folio đích trùng nguồn, thuộc đơn khác hoặc không tồn tại | FOLIO_INVALID | "Folio đích không hợp lệ", không ghi |
| Folio nguồn hoặc đích đã đóng sổ | FOLIO_CLOSED | Folio phòng "Cập nhật thất bại, trạng thái phòng CHECKOUT không thể cập nhật" (hoặc CANCEL, NO SHOW); sổ quỹ chung "Cập nhật thất bại, đơn đã Checked out, Cancelled hoặc No-show" |
| Bill nguồn hoặc đích nằm trong hoá đơn điện tử còn hiệu lực | BILL_TRONG_HOA_DON | GATE-07 chặn, không ghi; hiện "thông điệp của bên đăng ký (MOD-09)", F-09-06 R-09-06-44 [AI đề xuất, C3, Q-73] |
| Bill sau chuyển vi phạm điều kiện Refund hoặc `COMPENSATION` | SIGN_RULE | "Chuyển làm bill ([Folio phòng … / sổ quỹ chung], trang [n]) vi phạm điều kiện hoàn tiền hoặc đền bù của giao dịch [mã]"; không ghi |
| Bill sau chuyển / chia có tiền thật đã thu ròng âm và thấp hơn trước lệnh (A-235, R-08-05-12 (c)) | SIGN_RULE | "Chuyển làm tiền thật đã thu của bill ([Folio phòng … / sổ quỹ chung], trang [n]) âm [M] vì bill đã hoàn tiền: hãy chuyển cả dòng hoàn tiền đi cùng, hoặc chia phiếu để phần đã hoàn ở lại" (Chia: "Chia làm …"); không ghi |
| Chọn dòng điều chỉnh mà không chọn gốc, hoặc lệnh thiếu một dòng điều chỉnh của gốc | ADJUSTMENT_PAIR | "Dòng điều chỉnh phải chuyển cùng giao dịch gốc [mã]"; lệnh gửi thẳng bị từ chối cả lệnh |
| Gốc đã được điều chỉnh bằng F-08-08 | ADJUSTED_AFTER_CLOSE | "Giao dịch đã được điều chỉnh sau Check-out hoặc sau đóng ngày, không chuyển trang hoặc chuyển Folio được"; không ghi |
| Tổng `Balance` của đơn lệch sau khi đổi (lưới an toàn) | BALANCE_MISMATCH | Huỷ toàn bộ, không ghi gì [AI đề xuất tên mã và câu chữ] |
| Ghi chú quá 500 ký tự | LENGTH | Chặn dưới ô ghi chú, không gửi lệnh |
| Giao dịch, đơn hoặc Folio thuộc khách sạn khác | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| `ExpectedDate` thiếu hoặc không hợp lệ | ERR-INPUT | "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại"; không lưu theo `RequestId` |
| Ngày hệ thống đã đổi giữa lúc mở hộp và lúc xác nhận | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình"; không lưu theo `RequestId` |
| Giao dịch đổi trạng thái so với lúc mở hộp | ERR-STATE | "Trạng thái đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại."; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên."; không ghi lần hai |
| Chờ khoá `TimeSystem` quá (CF-31 cộng 5 giây) | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ hộp và `RequestId`; không lưu theo `RequestId` |
| Giao dịch hoặc đơn không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

**Chia cho các phòng** (R-08-05-27…36):

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Không phải phiếu Thanh toán / Đặt cọc, đã huỷ hoặc đã chia | NOT_EFFECTIVE | Từ chối, không ghi |
| Phiếu đã có dòng điều chỉnh | ADJUSTED_AFTER_CLOSE | "Phiếu đã có dòng điều chỉnh, không chia được" |
| Chưa nhập phần nào, quá 50 phần, số âm hoặc lẻ đồng, trùng bill, tổng vượt phiếu | ERR-INPUT | Báo dưới bảng ở hộp; lệnh gửi thẳng bị chặn |
| Folio nguồn hoặc đích đã đóng sổ · trang · Folio đích · hoá đơn · điều kiện dấu | FOLIO_CLOSED · PAGE_INVALID · FOLIO_INVALID · BILL_TRONG_HOA_DON · SIGN_RULE | Như bảng trên; riêng SIGN_RULE: "Bill đã có hoàn tiền hoặc đền bù dựa trên phiếu này, không chia được" (điều kiện dấu (a) / (b)), hoặc "Chia làm tiền thật đã thu của bill ([Folio phòng … / sổ quỹ chung], trang [n]) âm [M] vì bill đã hoàn tiền: …" (điều kiện (c), A-235) |

## Phạm vi dữ liệu & quyền
- Thu ngân chỉ thấy và chuyển giao dịch của đơn thuộc khách sạn đang mở; chỉ chuyển giữa các Folio của CÙNG một đơn (A-10, INV-16). Đơn của khách sạn khác bị từ chối ở máy chủ.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K17 `Folio/MoveTransaction` (một quyền cho cả chuyển trang lẫn chuyển Folio). Màn Folio và lưới giao dịch là chức năng chỉ xem F-08-01, không thuộc quyền này. Mã truy vết SRS (không dùng làm tên quyền): M08-F05-MOVE_PAGE, M08-F05-MOVE_FOLIO.
- Giai đoạn 1 luồng phẳng (D12): chưa chặn Lễ tân hay Kế toán dù SRS liệt kê họ; khi bật phân quyền thì gán theo tên quyền.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Transaction` | SELECT | `Id`, `HotelId`, `ReservationId`, `FolioReservationRoomId`, `Page`, `Nature`, `PaymentKind`, `BindingCode`, `Total`, `Quantity`, `ReferentId`, `ReferentType`, `PostMode`, `DateSystem` — chọn giao dịch hiệu lực, dòng điều chỉnh đi kèm, số dư bill nguồn và đích, kiểm dấu Refund và `COMPENSATION`, kiểm `Balance` đơn |
| `Transaction` | UPDATE | `Page` (chuyển trang); `FolioReservationRoomId` và `Page` (chuyển Folio), thêm `UseReservationRoomId`, `RoomId` của giao dịch thanh toán (R-08-05-37) — không cột nào khác, không INSERT, không DELETE |
| `Reservation` | SELECT | `Id`, `HotelId`, `Status` — đơn cùng khách sạn, giữ khoá chia sẻ trong TX-07 |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomId`, `Status` — Folio phòng và trạng thái đóng sổ (phòng-đơn nhóm Cuối) của Folio nguồn và đích |
| `Room` | SELECT | `Id`, `Code` — nhãn "FOLIO [mã] - [mã phòng hoặc MAIN]" |
| `FolioSetting` | SELECT | `MaxPage` — cận trên trang đích (CF-08); thiếu dòng dùng 6 |
| `TimeSystem` | SELECT | `Date` — so `ExpectedDate` lúc commit; giữ khoá chia sẻ |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) — thời hạn chờ khoá của `ERR-BUSY` |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT do lõi | một dòng thao tác `MoveTransaction` mỗi lệnh và một dòng mỗi trường đổi của mỗi giao dịch (R-08-05-22), cùng giao dịch; lỗi ghi thì rollback |

Chia cho các phòng thêm: `Transaction` INSERT (một dòng đảo và các phần) và UPDATE `Page`, `ReferentId`, `ReferentType` của phiếu gốc; `adm.Log` một dòng `SplitPayment`.

Bảng hoá đơn điện tử (MOD-09) đã có ở `sql-table/` (A-74) nhưng không khai ở `tables:` vì chức năng không đọc trực tiếp: GATE-07 chạy kiểm của MOD-09 cho bill nguồn và đích (F-09-06). Sự kiện EV-07 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS. Chức năng KHÔNG đọc ca (MOD-10), kho (MOD-12) và `FolioPageInfo`.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`form-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`, `list.md`, `confirm.md`); nhãn nút, ô và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F05_chuyen-trang-va-chuyen-folio`). **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Hai điểm chưa kiểm template: ô chọn Folio có tô màu theo trạng thái phòng-đơn và khoá từng mục không chọn được; chọn dòng vượt một trang của lưới (xem UI-08-05-3).

**Màn và luồng.** Hộp chuyển KHÔNG có màn danh sách riêng: mở từ lưới giao dịch của màn Folio (F-08-01, `list` có cột chọn): chọn dòng → thanh "Hành động (N)" → "Chuyển trang" mở M1 hoặc "Chuyển FOLIO" mở M2. M1 và M2 là MỘT `form-dialog` `dialog-md` ở hai chế độ (UI-08-05-1). Thành công → toast, đóng hộp, màn Folio nạp lại. Vướng → `g-note` tông lỗi ở đầu thân hộp liệt kê, giữ mọi giá trị đã nhập. Không có hộp xác nhận thứ hai (UI-08-05-5). Không có màn xem riêng (không phải danh sách, D11).

**M1 — Hộp Chuyển trang (`dialog-md`).** Đầu hộp: "Chuyển trang". Khối "Nguồn" (`ct-info` bảng có viền, chỉ đọc): *Số giao dịch chọn* (vd "3, kèm 1 dòng điều chỉnh"), *Từ Folio, phòng, trang* (vd "FOLIO 101 - P101, trang 1"), *Tổng tiền chuyển* (Σ `Total`, có dấu). Khối "Đích": ô *Chuyển đến trang** (ô chọn số từ 1 đến CF-08; trang trùng trang nguồn hiện nhưng `disabled`, không có trang 100; chưa chọn thì nút khoá), ô *Ghi chú* (nhiều dòng, ≤ 500, đếm ký tự, không bắt buộc). Chế độ Folio, dòng nhắc thêm câu "Tiền đã thu chuyển sang Folio phòng nào thì tính cho phòng đó; về sổ quỹ chung thì chưa tính cho phòng nào." Dòng nhắc `g-note` tông info: "Số tiền các giao dịch không đổi; số dư bill nguồn giảm và bill đích tăng đúng tổng đã chuyển; thông tin khách của bill không đi theo giao dịch." Nút: `Xác nhận thực hiện` (chính; khoá khi chưa chọn trang đích, khi chọn quá 200 giao dịch hoặc khi đang xử lý), `Đóng`, biểu tượng hợp lệ.

**M2 — Hộp Chuyển FOLIO (`dialog-md`).** Như M1 nhưng khối "Đích" thêm ô *Chuyển đến Folio** ở trên ô trang: ô chọn liệt kê "FOLIO [mã] - [mã phòng hoặc MAIN]" của cùng đơn (tìm theo số Folio hoặc mã phòng), tô màu theo trạng thái phòng-đơn; Folio trùng nguồn và Folio đã đóng sổ hiện nhưng `disabled`; sổ quỹ chung hiện là "MAIN". Ô *Chuyển đến trang* điền sẵn trang nguồn, đổi được. Đầu hộp: "Chuyển FOLIO". Nút như M1, khoá thêm khi chưa chọn Folio đích.

**M3 — Hộp Chia cho các phòng (`dialog-lg`, dev 2026-12-11).** Mở từ thanh chọn của lưới khi chọn ĐÚNG một phiếu chia được. Dòng đầu: phiếu đang chia (dịch vụ, ngày, bill đang giữ, số tiền). Bảng nơi nhận: *Phòng / Folio* · *Còn nợ* · ô *Chia vào*; gồm mọi bill còn nợ của Folio đang mở (đứng trước, điền sẵn dần số tiền phiếu) và các Folio đang mở chưa nợ (để trống, vẫn gán trước được). Chân bảng: «Ở lại [bill cũ]» = số chưa chia; vượt số tiền phiếu thì đỏ kèm báo lỗi. Nút `Chia tiền` hỏi lại một lần, kê từng nơi nhận.

**Lưới giao dịch ở màn Folio (thuộc F-08-01, nêu để khớp luồng).** Dòng ở trang 100 hiện ô chọn khoá. Chọn giao dịch gốc thì các dòng điều chỉnh của nó tự được chọn kèm, hiện nhãn "kèm [k] dòng điều chỉnh" và ô chọn của chúng khoá; chọn dòng điều chỉnh khi gốc chưa được chọn thì chặn bằng toast "Dòng điều chỉnh phải chuyển cùng giao dịch gốc [mã]". Thanh "Hành động (N)" đếm cả dòng chọn kèm; từ N lớn hơn 200 mục chuyển bị khoá kèm tooltip.

**Hình phác (M2).**
```
 Chuyển FOLIO
 Số giao dịch chọn   3 (kèm 1 dòng điều chỉnh)
 Từ                  FOLIO 101 - P101, trang 1       Tổng tiền chuyển  900,000
 Chuyển đến Folio*   [ FOLIO 102 - P102            v ]   (FOLIO 101 khoá; Folio đã đóng sổ khoá)
 Chuyển đến trang*   [ 1 v ]
 Ghi chú             [                                   ]   0/500
 (i) Số tiền không đổi; số dư bill nguồn giảm, bill đích tăng 900,000; thông tin khách không đi theo.
                                                [Đóng] [Xác nhận thực hiện]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-08-05-1 | Chuyển trang và chuyển Folio là MỘT `form-dialog` `dialog-md` hai chế độ (chế độ Folio thêm ô Folio đích); hai mục menu mở cùng hộp | Hai hộp riêng đúng chữ SRS "hộp thoại Chuyển trang" và "hộp thoại Chuyển FOLIO": hai component, trùng phần lớn mã |
| UI-08-05-2 | Điểm vào là menu "Hành động (N)" của lưới giao dịch ở màn Folio (đúng SRS: "mục Chuyển trang hoặc Chuyển FOLIO của menu Hành động"); lưới thuộc F-08-01 | Thêm nút chuyển ở cột tác vụ của từng dòng (chỉ chuyển một giao dịch một lần, mất khả năng chọn nhiều) |
| UI-08-05-3 | Giới hạn 200 giao dịch mỗi lệnh (SRS) đòi lưới cho chọn nhiều hơn một trang; khung `list` chỉ cho chọn trong TRANG hiện tại và tự mất khi đổi trang (`list.md`). Đề xuất: lưới Folio hiện toàn bộ giao dịch của MỘT bill (Folio và trang) không phân trang cứng và có "Chọn tất cả giao dịch của bill này"; hộp đếm cả dòng chọn kèm và khoá nút khi lớn hơn 200. Chưa có tiền lệ, ghi "chưa kiểm" | Chỉ cho chọn trong một trang lưới (tối đa 100 dòng, tức giới hạn 200 chỉ còn tác dụng với lệnh gửi thẳng); muốn chuyển nhiều hơn thì chuyển nhiều lần |
| UI-08-05-4 | Chọn gốc thì tự chọn kèm dòng điều chỉnh và khoá ô chọn của chúng (nhãn "kèm k dòng điều chỉnh"); chọn dòng điều chỉnh khi chưa chọn gốc thì chặn bằng toast | Không tự chọn kèm: người dùng phải chọn đủ, thiếu thì chỉ máy chủ từ chối cả lệnh (dễ lỗi) |
| UI-08-05-5 | Nút "Xác nhận thực hiện" của chính hộp là bước xác nhận duy nhất (đúng BR-M08-025: "nút Xác nhận thực hiện cho huỷ và chuyển"); không thêm `confirm` thứ hai, vì `confirm.md` cấm hai lớp xác nhận chồng nhau | Thêm hộp `confirm` khi lệnh chuyển nhiều giao dịch (vd từ 20 giao dịch) hoặc chuyển Folio sang sổ quỹ chung: an toàn hơn nhưng thêm một cú bấm |
| UI-08-05-6 | Không xem trước số dư bill sau chuyển: điều kiện dấu (R-08-05-12) và hoá đơn chỉ biết khi máy chủ chạy lệnh nên hiện sau khi bấm, một lệnh nguyên tử | Thêm endpoint xem trước (tính số dư bill nguồn và đích sau chuyển, báo vướng sớm): ngoài SRS, thêm một lệnh chỉ đọc |
| UI-08-05-7 | Ô trang đích là ô chọn liệt kê số 1 đến CF-08, mục trùng nguồn `disabled`, không có 100 | Ô nhập số có kiểm miền: gọn hơn nhưng người dùng phải nhớ CF-08 |
| UI-08-05-8 | Thành công chỉ hiện toast "Đã chuyển [N] giao dịch sang [Folio], trang [n]" rồi đóng hộp (lệnh nguyên tử, không có kết quả từng dòng) | Hộp kết quả liệt kê từng giao dịch cùng Folio, trang cũ và mới: thừa vì không có kết quả một phần |
| UI-08-05-9 | Không có Xuất / Nhập Excel ở hộp chuyển (không phải danh mục, SRS không đòi) | Thêm xuất danh sách giao dịch đã chuyển: ngoài SRS |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); chín điểm ở bảng "Điểm cần dev quyết" áp mặc định cho tới khi duyệt.
- Chức năng không còn điểm mở nào của SRS ở chính nó (`trang_thai: chot`): mọi OQ liên quan BR-M08-067…074, 197, 198, 213 đã đóng (OQ-M08-005 đã đóng bằng hợp đồng 0.3.9).
- SRS nhắc "AuditLog" và "EventOutbox": theo A-67 nhật ký đổi giá trị ghi vào `adm.Log` của lõi, theo A-55 EV-07 phát qua outbox của lõi (chưa có thiết kế, chưa có bảng ở PMS) — đã ghi ở R-08-05-21, R-08-05-22.
- Tác nhân: SRS ghi Lễ tân và Kế toán, tệp luồng gán Thu ngân (A-22); theo tệp luồng.
- Kiểm bill trong hoá đơn (GATE-07, MOD-09) và kiểm ca (MOD-10) chỉ có khi các module đó đăng ký kiểm (MOD-09 ở F-09-06, MOD-10 ở F-10-07); bảng của hai module đã có ở `sql-table/` (A-74, A-72).
- Đã sửa theo soát chéo: dẫn kiểm GATE-07 của MOD-09 tới F-09-06 R-09-06-44 (không phải R-09-06-54); mã vướng `INVOICE_LOCKED` thành `BILL_TRONG_HOA_DON` và câu báo lỗi là "thông điệp của bên đăng ký (MOD-09)" (C3) [AI đề xuất].
