---
id: F-04-03
name: Phụ phí đến sớm và về muộn
module: RatePlan
module_no: 4
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-04_bang-gia/04_F03_phu-phi-den-som-va-ve-muon.md, doc/modules/MOD-04_bang-gia/01_quy-tac-chung.md, doc/modules/MOD-04_bang-gia/05_du-lieu.md, doc/modules/MOD-04_bang-gia/08_diem-mo.md, A-09, A-10, A-55, A-59, A-60, A-67, A-68, Q-60, DC-12, DC-14, EV-22, VW-08, CF-18]
tables:
  - sql-table/TicketPriceEALCheckIn.sql | doc-ghi
  - sql-table/TicketPriceEALCheckInItem.sql | doc-ghi
  - sql-table/TicketPriceHourSetting.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [ETicketPriceEALCheckInItemType, EHourTierMode]
open: []
---

# F-04-03 — Phụ phí đến sớm và về muộn

> **Thuật ngữ:** «nhóm nguồn khách» (`PartnerGroup`) giữ trong đặc tả — **hiển thị: Nhóm đối tác** (dev chốt 2026-12-03, Q1 — `modules/Reservation/_session/decisions.md` #93; câu báo lỗi / nhật ký / tiêu đề cột xuất của BE đã đổi chữ, tên mã / mã lỗi / tên cột giữ nguyên).
>
> **Sửa 2026-12-14 (dev chốt):** danh sách tiêu đề, hộp tiêu đề và hộp mốc gộp thành MỘT màn làm việc (cùng kiểu «Giá theo giờ»); một bảng chia hai phần «Đến sớm» / «Về muộn», sửa thẳng trên lưới và **lưu cả bảng một lần**. Trên màn gọi tiêu đề là «bảng phụ phí». Bản thiết kế đã duyệt: `modules/TicketPriceEarlyLate/ui-design.md`.

## Mục tiêu
Cho Quản lý khách sạn khai báo phụ phí khi khách nhận phòng sớm hơn giờ chuẩn hoặc trả phòng muộn hơn giờ chuẩn: mỗi **tiêu đề** gắn với MỘT loại phòng và MỘT nhóm nguồn khách, chứa các **mốc giờ lệch** chia hai nhóm (đến sớm, về muộn), mỗi mốc có bảy giá theo thứ trong tuần. Phụ phí không chốt sẵn: MOD-08 tra giá qua VW-08 đúng lúc tính tiền và tự xác định khách đến sớm hay về muộn; MOD-04 chỉ trả số tiền theo loại mốc.

Là cấu hình giá, nằm ở bảng "chức năng không đổi trạng thái" (§4 tệp luồng, luồng 12), KHÔNG thuộc key nào.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý khách sạn hoặc Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở đã có `Id` (A-10), có ít nhất một loại phòng đang Sử dụng (F-02-04) và một nhóm nguồn khách đang Sử dụng của chính khách sạn đó (F-03-01).
- Bật «Đang áp dụng» cần bảng có ít nhất một mốc ở một trong hai phần.
- Cách chọn mốc (`HourTierMode`) do chức năng Giá theo giờ (F-04-02) sửa; chức năng này chỉ đọc (chưa có dòng tham số thì dùng mặc định 0).

## Luồng chính
**Xem** (M04-F03-VIEW, -ITEM_VIEW; LF-M04-06)
1. Mở chức năng: hệ thống trả MỘT lần mọi bảng phụ phí kèm mốc của một nhóm đối tác trong khách sạn đang mở, loại phòng, cách chọn mốc, phút ân hạn và giờ chuẩn nhận / trả phòng. Chưa chọn nhóm thì lấy nhóm đầu đang có phụ phí áp dụng.
2. Chọn nhóm đối tác (ô chọn) và loại phòng (cột trái); thẻ bên phải hiện bảng của cặp đó, hai phần «Đến sớm» và «Về muộn».

**Tạo bảng phụ phí** (M04-F03-ADD, -ITEM_ADD; LF-M04-07)
1. Cặp (loại phòng, nhóm) chưa có bảng: thẻ hiện lưới trống và nút «Thêm mốc đến sớm», «Thêm mốc về muộn». Cặp đã có bảng: ⋮ → «Thêm bảng phụ phí khác».
2. Thêm mốc, gõ giá: rời một ô vừa gõ thì các ô còn trống cùng mốc tự điền (R-04-03-17).
3. Bấm Lưu: máy chủ kiểm toàn bộ mốc, tên (để trống thì tự đặt), loại phòng và nhóm cùng khách sạn; ghi bảng và mọi mốc trong một giao dịch, bật thì tắt bảng đang áp dụng khác của cặp; nhật ký, EV-22.

**Sửa bảng phụ phí** (M04-F03-EDIT, -ITEM_ADD, -ITEM_EDIT, -ITEM_DELETE; LF-M04-07, LF-M04-09)
1. Sửa thẳng trên lưới: đổi giá, đổi giờ, thêm mốc, bỏ mốc, bật / tắt «Đang áp dụng», đổi tên; chưa bấm Lưu thì «Hoàn tác» được.
2. Lưu: giá bất thường (R-04-03-19) hoặc bật khi cặp đang có bảng áp dụng khác (R-04-03-11) thì hỏi xác nhận trước. Sắp bật bảng thì màn đọc lại dữ liệu ngay trước khi hỏi, để không tắt bảng người khác vừa bật mà không báo.
3. Máy chủ: mốc khoá lạc quan của bảng (R-04-03-48), loại phòng / nhóm không đổi, tên, mốc bị bỏ (quyền Xoá, DC-12), rồi ghi, nhật ký từng trường, EV-22. Người khác vừa sửa thì báo lỗi và màn nạp lại.

**Xoá bảng phụ phí** (M04-F03-DELETE, -ITEM_DELETE; LF-M04-08)
1. ⋮ → «Xoá bảng phụ phí»: một hộp xác nhận nêu tên bảng và số mốc.
2. Xác nhận: xoá bảng cùng mọi mốc của hai phần trong một giao dịch (R-04-03-22, R-04-03-23); tên dùng lại được.


**Tra phụ phí qua VW-08** (không có màn hình; LF-M04-01)
1. MOD-08 gọi khung nhìn kèm `EalType` (0 đến sớm, 1 về muộn) và `Minutes` (số phút lệch so với giờ chuẩn, do MOD-08 tính); MOD-04 trừ phút ân hạn, tính số giờ, chọn mốc đúng loại theo cách chọn mốc của khách sạn, trả giá hoặc lý do thiếu, không ghi gì.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-04-03-1 | Mọi thao tác chỉ xử lý khách sạn đang mở: máy chủ đối chiếu `HotelId` của lệnh với `HotelId` của bản ghi (với mốc thì qua tiêu đề cha) và từ chối khi sai, kể cả gọi thẳng API; `HotelId` không đổi sau khi tạo. | BR-M04-001, A-10, INV-05 |
| R-04-03-2 | `RoomTypeId` và `PartnerGroupId` của tiêu đề cùng `HotelId` với tiêu đề; nhóm không tồn tại hoặc khác khách sạn thì từ chối lệnh hoặc lời gọi, không ghi và không trả giá. Ô chọn khi tạo chỉ hiện bản ghi của khách sạn đang mở và đang Sử dụng; giá đã lưu của loại phòng hoặc nhóm đã Ngừng sử dụng giữ nguyên và vẫn tra được. | BR-M04-002, BR-M04-077, INV-16, INV-37 |
| R-04-03-3 | MOD-04 chỉ đọc cột của `PartnerGroup` (`Id`, `Name`, trạng thái, `HotelId`) và KHÔNG xin cột nào của `Customer`. | BR-M04-083, D75 |
| R-04-03-4 | Giá theo ngày, giá theo giờ và phụ phí là ba bộ giá độc lập, mỗi bộ một bảng: ghi phụ phí KHÔNG làm đổi bộ kia. Khi thiếu giá KHÔNG được thay bằng giá của nhóm khác, loại phòng khác hay bộ giá khác; phụ phí KHÔNG chuyển sang giá ngày. | BR-M04-003, BR-M04-004, BR-M04-054 |
| R-04-03-5 | `Name` của tiêu đề bắt buộc, tối đa 200 ký tự sau khi cắt khoảng trắng đầu và cuối ("Bạn chưa nhập tên" khi trống kể cả toàn khoảng trắng; "Tên tối đa 200 ký tự"); tiêu đề không có `Code`. | BR-M04-041, BR-M04-090 |
| R-04-03-6 | `Name` duy nhất trong cùng `HotelId` và cùng bảng phụ phí, không phân biệt hoa thường sau khi bỏ khoảng trắng đầu cuối, tính cả bảng đã tắt (chỉ mục duy nhất thường); trùng thì từ chối "Tên đã tồn tại". Tạo mới để trống tên thì máy chủ đặt «{loại phòng} · {nhóm}», trùng thì thêm « (2)», « (3)»…; khi sửa tên bắt buộc và loại trừ chính bảng; tên của bảng đã xoá được dùng lại. | BR-M04-042, INV-10, A-60, OQ-M04-022 (đã đóng); tên mặc định: dev chốt 2026-12-14 |
| R-04-03-7 | `RoomTypeId` và `PartnerGroupId` bắt buộc chọn khi tạo tiêu đề (bản cũ lưu nhóm bằng 0, bản mới bắt buộc vì VW-08 tra theo nhóm). | BR-M04-043, OQ-M04-002 |
| R-04-03-8 | `RoomTypeId` và `PartnerGroupId` KHÔNG được sửa sau lần lưu đầu tiên của bảng: màn lấy hai giá trị này từ loại phòng và nhóm đang chọn, không có ô sửa; máy chủ từ chối lệnh lưu gửi giá trị khác. | BR-M04-044, OQ-M04-002 |
| R-04-03-9 | Bảng phụ phí tạo mới nhận cờ «Đang áp dụng» của lệnh: màn bật sẵn khi cặp (loại phòng, nhóm) chưa có bảng đang áp dụng, tắt sẵn khi đã có. Tạo mà bật thì tắt bảng đang áp dụng khác của cặp trong cùng giao dịch (R-04-03-11); tạo mà tắt thì không đụng bảng nào. | dev chốt 2026-12-14 (thay phần «luôn tắt khi thêm» của BR-M04-088, OQ-M04-023) |
| R-04-03-10 | «Đang áp dụng» (`IsActive`) chỉ được bật khi bảng có ít nhất một mốc ở một trong hai phần: màn khoá công tắc khi lưới trống; máy chủ từ chối lệnh lưu bật mà không có mốc nào với "Bảng phụ phí chưa có mốc giờ — thêm ít nhất một mốc rồi mới áp dụng được". Tắt không cần điều kiện. | BR-M04-088 |
| R-04-03-11 | Tại một thời điểm mỗi bộ ba (`HotelId`, `RoomTypeId`, `PartnerGroupId`) có tối đa MỘT bảng phụ phí `IsActive` true, bảo đảm bằng chỉ mục duy nhất LỌC `IsActive` = 1 ở CSDL (ngoại lệ có chủ đích của quy ước "không lọc", A-60). Bật một bảng (kể cả bảng tạo mới) thì trong cùng giao dịch tắt bảng đang áp dụng khác của bộ ba (điền `UpdatedDate`, `UpdatedUser` của bảng bị tắt); màn hỏi xác nhận nêu tên bảng sẽ bị tắt trước khi ghi; máy chủ tự đối chiếu khi ghi, không dựa vào hộp xác nhận. | BR-M04-045, BR-M04-088, BR-M04-089, A-60 |
| R-04-03-12 | Hai người bật hai bảng của cùng bộ ba cùng lúc: một giao dịch ghi thành công, giao dịch kia huỷ toàn bộ (không bật, không tắt bảng nào, không nhật ký đổi trường, không EV-22) với "Bảng phụ phí đang áp dụng của loại phòng và nhóm đối tác này vừa đổi, hãy tải lại và thử lại". Bị bế tắc 1205 thì máy chủ tự chạy lại cả giao dịch, tối đa 3 lượt (A-213): bảng đang áp dụng của bộ ba đã khác lúc bắt đầu lưu, hoặc hết lượt ⇒ câu này; không khác ⇒ bế tắc do lượt không liên quan, ghi bình thường. | BR-M04-089 |
| R-04-03-13 | Tiêu đề `IsActive` false KHÔNG tham gia tra giá của VW-08 và các mốc của nó được giữ nguyên; tắt `IsActive` là cách ngừng dùng một tiêu đề khi chưa xoá được. | BR-M04-046 |
| R-04-03-14 | Mỗi mốc thuộc đúng một loại `Type`: 0 `CheckInSom` (khách đến sớm hơn giờ chuẩn nhận phòng), 1 `CheckOutMuon` (khách trả phòng muộn hơn giờ chuẩn trả phòng). Loại do hệ thống tự gán theo bảng mốc đang thao tác; người dùng KHÔNG chọn và KHÔNG sửa được loại của mốc đã lưu. Hai bảng "CheckIn sớm" và "CheckOut muộn" là hai cách hiện của MỘT bảng dữ liệu; giá trị loại mới chỉ thêm ở cuối. | BR-M04-047, CR-02 |
| R-04-03-15 | `Hour` của mốc bắt buộc, số nguyên từ 0 đến 24 (CHECK ở CSDL) là số giờ lệch so với giờ chuẩn; `Hour` 0 hợp lệ. Sai thì lỗi "Số giờ phải là số nguyên từ 0 đến 24". | BR-M04-048, BR-M04-090, OQ-M04-014 (đã đóng) |
| R-04-03-16 | `Hour` KHÔNG được trùng trong cùng một bảng và cùng `Type` (chỉ mục duy nhất theo bảng, loại và `Hour`); `Hour` trùng giữa hai loại khác nhau là hợp lệ. Trùng thì màn báo dưới ô giờ và máy chủ từ chối "Mốc giờ đã tồn tại". Mỗi loại tối đa 25 mốc (giờ 0..24). | BR-M04-049 |
| R-04-03-17 | Mỗi mốc PHẢI có đủ bảy giá `PriceMonday` … `PriceSunday`, máy chủ đòi từng giá. Để đỡ gõ lặp, màn TỰ ĐIỀN: rời một ô giá vừa gõ thì các ô CÒN TRỐNG cùng mốc nhận giá đó; ô đã có giá không bị đè. | BR-M04-050; tự điền: dev chốt 2026-12-14 |
| R-04-03-18 | Mọi giá là số nguyên đồng VND từ 0 đến 9999999999999, kiểu `decimal(15,2)` kèm CHECK nguyên đồng ở CSDL; giá âm, thập phân, không phải số hoặc quá trần bị từ chối ở giao diện lẫn máy chủ, lỗi dưới ô "Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999". Giá 0 lưu được kèm cảnh báo mềm "Giá bằng 0". | BR-M04-005, BR-M04-090, DC-11, A-68, Q-60, OQ-M04-001 |
| R-04-03-19 | Cảnh báo giá bất thường là cảnh báo mềm, KHÔNG chặn ở máy chủ: (a) một giá lớn hơn 50,000,000 (đúng 50,000,000 không cảnh báo; hằng cố định của đợt 1); (c) giá của một thứ ở mốc `Hour` lớn hơn thấp hơn giá cùng thứ của mốc `Hour` nhỏ hơn trong cùng bảng, chỉ so các mốc CÙNG `Type`. Màn tô ô và ghi chú ở chân bảng ngay khi gõ; bấm Lưu thì hộp xác nhận liệt kê tối đa 15 dòng (mỗi dòng nêu phần, mốc, thứ), còn nữa thì thêm dòng nêu số chỗ chưa liệt kê; nút "Vẫn lưu" và "Sửa lại". | BR-M04-091, OQ-M04-021; số dòng tối đa: dev chốt 2026-11-28 |
| R-04-03-20 | Mọi lần hệ thống ghi một mốc phụ phí (cả hai loại; thêm mốc, sửa `Hour` hay bất kỳ giá nào) đặt `IsNET` true (giá luôn NET, đã gồm thuế phí); không có ô nhập hay nhãn cờ. Mốc nạp từ nguồn ngoài mà cột trống giữ nguyên, thành true khi mốc được ghi lại; VW-08 trả `IsNET` của mốc đã chọn (kể cả mốc `Hour` lớn nhất khi vượt mốc cao nhất). | BR-M04-079, D66, D67 |
| R-04-03-21 | Bảng mốc không có `HotelId`, không có bốn cột kiểm toán và không có `Status`: khách sạn của mốc là khách sạn của tiêu đề cha; mọi lệnh và truy vấn đọc, ghi mốc (kể cả đọc theo mã tiêu đề hay theo mã mốc) PHẢI nối qua tiêu đề cha và kiểm tiêu đề cha thuộc khách sạn đang mở; mã tiêu đề cha của khách sạn khác, hoặc mã mốc không thuộc tiêu đề cha đã nêu, coi như không tìm thấy. Dấu vết sửa mốc nằm ở nhật ký của lõi. | BR-M04-053, INV-05, OQ-M04-009 |
| R-04-03-22 | Xoá bảng phụ phí xoá luôn mọi mốc của cả hai phần trong một giao dịch, sau MỘT hộp xác nhận nêu số mốc; đòi quyền Xoá. Bỏ một mốc khỏi lưới rồi Lưu cũng đòi quyền Xoá (chỉ có quyền Sửa thì "Bạn không có quyền xoá mốc giờ", không ghi). | dev chốt 2026-12-14 (thay BR-M04-051, OQ-M04-007) |
| R-04-03-23 | Trước mỗi lần xoá thật (mốc bị bỏ khi lưu; bảng và từng mốc khi xoá bảng) máy chủ gọi hàm đếm tham chiếu DC-12; đếm lớn hơn 0 thì chặn, báo "Không thể xoá vì còn N bản ghi tham chiếu" kèm tên bảng dữ liệu và số lượng (gộp theo tên), không ghi gì. Ở giai đoạn 1 chưa bảng nào khai khoá ngoại tới hai bảng này nên đếm luôn bằng 0. | BR-M04-072, DC-12, INV-10 |
| R-04-03-24 | Bỏ mốc không bị chặn bởi giá; chỉ có hiệu lực khi bấm Lưu (trước đó «Hoàn tác» được). Phụ phí không có bản chốt sẵn nên bỏ mốc chỉ làm lần tra giá sau có thể trả `THIEU_MOC_GIO`, giao dịch đã ghi không đổi. | BR-M04-052; dev chốt 2026-12-14 |
| R-04-03-25 | Màn không phân trang: một lệnh đọc trả mọi bảng phụ phí kèm mốc của MỘT nhóm đối tác trong khách sạn đang mở (mỗi bảng tối đa 50 mốc), kèm danh sách nhóm (đang Sử dụng, cộng nhóm đã ngừng còn bảng), loại phòng (đang Sử dụng, cộng loại đã ngừng còn bảng của nhóm đang xem), cách chọn mốc, phút ân hạn và giờ chuẩn nhận / trả phòng. | dev chốt 2026-12-14 (thay danh sách phân trang của BR-M04-071) |
| R-04-03-26 | BỎ (2026-12-14): màn không còn ô tìm theo `Name`; tìm bảng bằng cách chọn nhóm đối tác và loại phòng. | dev chốt 2026-12-14 |
| R-04-03-27 | Một bảng hai phần «Đến sớm» (`Type` 0) và «Về muộn» (`Type` 1), không phân trang; mỗi phần sắp theo `Hour` tăng dần; cột Giờ, Thứ hai, Thứ ba, Thứ tư, Thứ năm, Thứ sáu, Thứ bảy, Chủ nhật; chân thẻ có ghi chú "Giá mới chỉ áp dụng cho lần ghi tiền sau lúc lưu; giao dịch đã ghi giữ nguyên". | BR-M04-071, BR-M04-006; thứ tự cột: dev chốt 2026-12-14 |
| R-04-03-28 | Phụ phí không có hiệu lực theo khoảng thời gian: tiêu đề và mốc không có ngày bắt đầu hay kết thúc; sửa giá là ghi đè lên giá hiện hành, giá cũ chỉ còn trong nhật ký; giá được tra theo bảng hiện hành tại lúc ghi tiền. Sửa hoặc xoá giá KHÔNG đổi giao dịch đã ghi. | BR-M04-007, BR-M04-006, OQ-M04-005 |
| R-04-03-29 | Tiêu đề chỉ có mốc của MỘT loại là hợp lệ (khách sạn không thu loại phụ phí còn lại); loại thiếu mốc thì VW-08 trả `THIEU_MOC_GIO` và MOD-08 chỉ báo cảnh báo ở Check-in hoặc Check-out, KHÔNG chặn (GATE-02, GATE-03). | BR-M04-088, BR-M04-081 |
| R-04-03-30 | Trong ô chọn Nhóm đối tác, mỗi nhóm đang Sử dụng chưa có bảng phụ phí đang áp dụng nào (mọi loại phòng) hiện nhãn "(chưa có phụ phí)" sau tên; tính lại sau mỗi lần lưu hoặc xoá bảng; cảnh báo mềm, KHÔNG chặn. | BR-M04-081, XF-01 |
| R-04-03-31 | Cảnh báo thiếu mốc là cảnh báo mềm, KHÔNG chặn lưu: khi cách chọn mốc của khách sạn là «mốc thấp hơn» (1) và mốc `Hour` nhỏ nhất của một phần lớn hơn 1, đầu phần đó và cột loại phòng ghi «Thiếu giá giờ đầu»; cách chọn 0 không cảnh báo; phần không có mốc nào không cảnh báo; bảng tắt không cảnh báo. | BR-M04-094 |
| R-04-03-32 | Cách chọn mốc `HourTierMode` (0 hoặc 1) lưu ở `TicketPriceHourSetting` của khách sạn do F-04-02 sửa; chức năng này chỉ đọc; chưa có dòng thì dùng mặc định 0 và KHÔNG chặn việc tra giá. `HourToDayAfterHours` KHÔNG áp cho phụ phí. | BR-M04-068, BR-M04-054, CR-07 |
| R-04-03-33 | Số giờ tính của VW-08 với phụ phí: `Minutes` là số phút lệch so với giờ chuẩn do MOD-08 tính (đến sớm: giờ chuẩn nhận phòng trừ giờ nhận thực; về muộn: giờ trả thực trừ giờ chuẩn trả phòng), số phút nguyên bên gọi đã cắt giây; MOD-04 KHÔNG đọc giờ thực hay giờ chuẩn của phòng-đơn. Số phút tính bằng `Minutes` trừ `Hotel.MinutesBlock` (phút ân hạn, đọc ở mỗi lần tra); `ChargedHours` bằng số phút tính chia 60 làm tròn lên, từ 1 trở lên. MOD-08 chỉ gọi phụ phí khi `Minutes` lớn hơn `MinutesBlock`; lời gọi có số phút tính nhỏ hơn hoặc bằng 0 bị từ chối như đầu vào sai, KHÔNG trả giá mốc nhỏ nhất và KHÔNG trả `THIEU_MOC_GIO`. | BR-M04-054, BR-M04-012, BR-M04-084, GAP-36, OQ-M04-024 (đã đóng) |
| R-04-03-34 | Trong tiêu đề phụ phí đang bật của (`HotelId`, `RoomTypeId`, `PartnerGroupId`) chỉ xét mốc có `Type` bằng `EalType` của lời gọi. Khi `ChargedHours` không lớn hơn `Hour` lớn nhất của các mốc đó: chế độ 0 chọn mốc có `Hour` nhỏ nhất không nhỏ hơn `ChargedHours`; chế độ 1 chọn mốc có `Hour` lớn nhất không vượt quá `ChargedHours`. Quy tắc "số giờ tính 0 chọn mốc nhỏ nhất" chỉ áp cho giá giờ, không áp cho phụ phí. | BR-M04-054, OQ-M04-011 (đã đóng) |
| R-04-03-35 | `ChargedHours` lớn hơn `Hour` lớn nhất của các mốc cùng loại thì VW-08 trả giá của mốc có `Hour` lớn nhất kèm `Notice` `VUOT_MOC_CAO_NHAT`, `PriceBasis` `EAL` và `IsNET` của mốc đó (trống thì MOD-08 dùng `IsNET` của dịch vụ `EAL_IN` hoặc `EAL_OUT`); phụ phí KHÔNG chuyển sang giá ngày. | BR-M04-054, BR-M04-079 |
| R-04-03-36 | Không có tiêu đề đang bật, hoặc mọi mốc của loại đó không khớp theo R-04-03-34, thì VW-08 trả `THIEU_MOC_GIO` kèm số giờ thiếu và loại mốc; bên gọi quyết định xử lý. MOD-04 KHÔNG xác định khách có đến sớm hay về muộn hay không (việc của MOD-08). | BR-M04-054, GAP-02 |
| R-04-03-37 | Giá của mốc được chọn lấy theo thứ trong tuần của ngày truyền vào VW-08 (Thứ hai lấy `PriceMonday` … Chủ nhật lấy `PriceSunday`); ngày đó là ngày hệ thống lúc ghi tiền do bên gọi truyền, MOD-04 không đọc ngày hệ thống. | BR-M04-055, DC-01, OQ-M04-004 |
| R-04-03-38 | VW-08 là khung nhìn chỉ đọc (một lần tra không tạo, sửa, xoá gì); khi `EalType` có giá trị thì tra phụ phí và bỏ qua `RentalType`; `EalType` chỉ nhận 0 hoặc 1; máy chủ đối chiếu `HotelId` với loại phòng và nhóm; `RatePlanId` PHẢI trống ở giai đoạn 1; thiếu hoặc sai đầu vào thì từ chối lời gọi. Giá 0 là giá hợp lệ. | BR-M04-011, BR-M04-012, BR-M04-013, BR-M04-014, EP-05 |
| R-04-03-39 | Dịch vụ ghi phụ phí do MOD-08 chọn theo mã gán của CF-01: `EAL_IN` cho mốc `Type` 0, `EAL_OUT` cho mốc `Type` 1; thiếu mã gán thì MOD-08 chặn biến thể tương ứng; MOD-04 chỉ trả số tiền theo loại, KHÔNG chọn dịch vụ, không tính hay tách thuế phí, chiết khấu. | BR-M04-056, BR-M04-015, CF-01 |
| R-04-03-40 | Mỗi lần ghi thành công làm đổi dữ liệu giá (thêm, sửa, xoá tiêu đề; thêm, sửa, xoá mốc) phát sự kiện EV-22 vào hàng đợi trong CÙNG giao dịch (không đồng bộ), mang `PriceSet` EAL cùng loại phòng và nhóm nguồn khách của tiêu đề; khoảng ngày để trống. Ghi lỗi thì không phát. Phát qua outbox của lõi [chờ A-55]. | BR-M04-008, EV-22, A-55 |
| R-04-03-41 | Mỗi lần ghi làm đổi dữ liệu giá ghi nhật ký đổi giá trị vào `adm.Log` của lõi, MỘT dòng cho mỗi trường nghiệp vụ đổi: tiêu đề (`RoomTypeId`, `PartnerGroupId`, `Name`, `IsActive`), mốc (`Type`, `Hour`, bảy giá, `IsNET`); `Action` mang "trường: cũ → mới", `DepartmentId` là khách sạn (mốc lấy khách sạn của tiêu đề cha). Thêm: giá trị cũ trống; xoá: giá trị mới trống; tiêu đề bị tự tắt khi bật tiêu đề khác ghi `IsActive` từ true sang false; không đổi giá trị hoặc ghi lỗi thì không có dòng nào. | BR-M04-057, INV-21, A-67 |
| R-04-03-42 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi. Mọi hành động ghi có mã nhạy cảm riêng (`M04-F03-ADD`, `-EDIT`, `-DELETE`, `-ITEM_ADD`, `-ITEM_EDIT`, `-ITEM_DELETE`), không đòi lý do. | BR-M04-009, BR-M04-058 |
| R-04-03-43 | Bốn cột kiểm toán của tiêu đề: `CreatedDate`, `CreatedUser` tự điền khi tạo; `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu rồi tự điền ở mỗi lần sửa; dữ liệu nạp ghi `CreatedUser` = 0. Bảng mốc không có bốn cột này. | 05_du-lieu (AUD4), A-59, OQ-M04-009 |
| R-04-03-44 | Giai đoạn 1 KHÔNG có `RatePlanId`, số đêm tối thiểu, ngừng bán hay mã tiền tệ và KHÔNG đăng ký kiểm tra vào GATE-01. MOD-04 không chặn việc khách sạn thiếu phụ phí: việc cảnh báo thuộc MOD-08. Không có dữ liệu khởi tạo cho hai bảng phụ phí. | BR-M04-016, BR-M04-010, A-68 |
| R-04-03-45 | BỎ (dev chốt 2026-12-14): không còn danh sách nên không có «Ngừng hoạt động» hàng loạt; tắt tại chỗ bằng công tắc «Đang áp dụng». | dev chốt 2026-12-14 |
| R-04-03-46 | BỎ (dev chốt 2026-12-14): không có «Xoá» hàng loạt; xoá từng bảng tại chỗ (R-04-03-22). | dev chốt 2026-12-14 |
| R-04-03-47 | BỎ (2026-12-14): đổi tên nằm trong cùng bảng và cùng lần lưu; bản cũ bị người khác đổi thì lệnh lưu bị từ chối (R-04-03-48) nên không còn chuyện ghi đè tên. | dev chốt 2026-12-14 |
| R-04-03-48 | Cả bảng dùng MỘT mốc khoá lạc quan (`UpdatedDate`, chưa sửa thì `CreatedDate`), đổi ở mọi lần lưu kể cả chỉ đổi giá một mốc: lệnh lưu hoặc xoá gửi mốc cũ bị từ chối ERR-STATE, không ghi, và màn nạp lại. | A-141, A-142; dev chốt 2026-12-14 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Name` rỗng khi sửa (kể cả toàn khoảng trắng) hoặc quá 200 ký tự | REQUIRED / LENGTH | "Bạn chưa nhập tên" / "Tên tối đa 200 ký tự", không ghi |
| Trùng `Name` trong khách sạn | DUPLICATE | "Tên đã tồn tại", không ghi |
| Thiếu loại phòng hoặc nhóm khi thêm | REQUIRED | Báo thiếu dưới ô [AI đề xuất câu chữ] |
| Loại phòng hoặc nhóm không tồn tại hoặc khác khách sạn | REF_INVALID | Từ chối cả lệnh hoặc cả lời gọi, không ghi, không trả giá [AI đề xuất tên mã] |
| `HotelId` của lệnh khác khách sạn của bản ghi (kể cả mốc qua tiêu đề cha) | HOTEL_MISMATCH | Từ chối ở máy chủ; mốc không thuộc tiêu đề cha coi như không tìm thấy [AI đề xuất tên mã] |
| Sửa `RoomTypeId` hoặc `PartnerGroupId` sau lần lưu đầu | IMMUTABLE_FIELD | Máy chủ từ chối [AI đề xuất tên mã]; giao diện đã khoá hai ô |
| Bật «Đang áp dụng» khi chưa có mốc nào | NO_ITEMS | "Bảng phụ phí chưa có mốc giờ — thêm ít nhất một mốc rồi mới áp dụng được" |
| Xung đột bật bảng của cùng bộ ba | ACTIVE_CONFLICT | "Bảng phụ phí đang áp dụng của loại phòng và nhóm đối tác này vừa đổi, hãy tải lại và thử lại"; huỷ cả giao dịch |
| Bảng đã bị người khác sửa / xoá, hoặc mốc gửi lên không còn thuộc bảng | ERR-STATE | "Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại"; màn nạp lại |
| Bỏ mốc mà không có quyền Xoá | FORBIDDEN | "Bạn không có quyền xoá mốc giờ", không ghi |
| `Hour` ngoài 0 đến 24 hoặc không nguyên | HOUR_INVALID | "Số giờ phải là số nguyên từ 0 đến 24" |
| `Hour` trùng trong cùng bảng và cùng loại mốc | DUPLICATE_ITEM | "Mốc giờ đã tồn tại" |
| Giá âm, thập phân, không phải số hoặc quá trần; thiếu một trong bảy giá | PRICE_INVALID | "Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999" dưới ô giá; thiếu giá báo thiếu dưới ô [AI đề xuất câu chữ] |
| Sửa `Type` của mốc đã lưu hoặc gửi `Type` ngoài 0 và 1 | TYPE_INVALID | Máy chủ từ chối [AI đề xuất tên mã]; giao diện không có ô chọn loại |
| Xoá tiêu đề hoặc mốc còn bị tham chiếu | IN_USE | "Không thể xoá vì còn N bản ghi tham chiếu" kèm bảng và số lượng |
| Ghi lỗi giữa chừng | WRITE_FAILED | Huỷ cả giao dịch, không nhật ký đổi trường, không EV-22; giữ dữ liệu đang gõ, báo lỗi |
| VW-08: không có tiêu đề đang bật hoặc không có mốc khớp loại | THIEU_MOC_GIO | Trả `Reason` kèm `Message` nêu số giờ thiếu và loại mốc; bên gọi quyết định (MOD-08 chỉ cảnh báo) |
| VW-08: số giờ tính vượt mốc cao nhất | (kết quả có `Notice`) | Trả giá mốc cao nhất kèm `Notice` `VUOT_MOC_CAO_NHAT`, `PriceBasis` `EAL` |
| VW-08: số phút tính nhỏ hơn hoặc bằng 0, `EalType` ngoài 0 và 1, thiếu `Minutes`, `RatePlanId` khác trống, khác khách sạn | INPUT_INVALID | Từ chối lời gọi, không trả giá [AI đề xuất tên mã] |

## Phạm vi dữ liệu & quyền
- Quản lý khách sạn (và Quản trị viên, luồng phẳng D12) thấy và sửa mọi tiêu đề phụ phí và mốc của khách sạn đang mở; không thấy dữ liệu của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09): xem = Index; lưu bảng = Edit (lưu mà bỏ mốc đòi thêm Delete); xoá bảng = Delete. Mã truy vết SRS (không dùng làm tên quyền): M04-F03-VIEW, -ADD, -EDIT, -DELETE, -ITEM_VIEW, -ITEM_ADD, -ITEM_EDIT, -ITEM_DELETE.
- VW-08 là khung nhìn nội bộ cho MOD-08, không đi qua quyền của người dùng chức năng này.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `TicketPriceEALCheckIn` | SELECT | `Id`, `RoomTypeId`, `PartnerGroupId`, `Name`, `IsActive`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`, nhóm) |
| `TicketPriceEALCheckIn` | INSERT | `HotelId`, `PartnerGroupId`, `RoomTypeId`, `Name`, `IsActive`, `CreatedDate`, `CreatedUser` |
| `TicketPriceEALCheckIn` | UPDATE | `Name`, `IsActive`, `UpdatedDate`, `UpdatedUser` (kể cả bảng đang áp dụng khác bị tắt cùng giao dịch); không đổi `HotelId`, `RoomTypeId`, `PartnerGroupId` |
| `TicketPriceEALCheckIn` | DELETE | một dòng theo `Id` cùng mọi mốc của nó, sau khi DC-12 đếm bằng 0 |
| `TicketPriceEALCheckInItem` | SELECT | `Id`, `TicketPriceEALCheckInId`, `Type`, `Hour`, `PriceMonday` … `PriceSunday`, `IsNET` (nối qua tiêu đề cha để lọc khách sạn; một truy vấn theo danh sách Id bảng đang xem) |
| `TicketPriceEALCheckInItem` | INSERT | `TicketPriceEALCheckInId`, `Type` (tự gán theo bảng), `Hour`, `PriceMonday` … `PriceSunday`, `IsNET` (true) |
| `TicketPriceEALCheckInItem` | UPDATE | `Hour`, `PriceMonday` … `PriceSunday`, `IsNET` (true); không đổi `TicketPriceEALCheckInId` và `Type`; bảng không có cột kiểm toán |
| `TicketPriceEALCheckInItem` | DELETE | mốc bị bỏ khi lưu và mọi mốc khi xoá bảng, sau DC-12 |
| `TicketPriceHourSetting` | SELECT | `HotelId`, `HourTierMode` — cách chọn mốc của khách sạn (VW-08, cảnh báo thiếu mốc); `HourToDayAfterHours` không dùng |
| `RoomType` | SELECT | `Id`, `Code`, `Name`, `Status` (lọc `HotelId`) — ô chọn, cột loại phòng |
| `PartnerGroup` | SELECT | `Id`, `Name`, `Status` (lọc `HotelId`) — ô chọn, cột nhóm, nhãn "(chưa có phụ phí)" |
| `Hotel` | SELECT | `MinutesBlock` (phút ân hạn), `SettingCheckInTime`, `SettingCheckOutTime` (giờ chuẩn, hiện ở đầu mỗi phần) |
| `adm.Log` (lõi; không khai ở front matter, A-67) | INSERT | một dòng cho mỗi trường đổi và một dòng nhật ký thao tác cho mỗi lần ghi; `Action` mang "trường: cũ → mới", `DepartmentId` là khách sạn |

SRS không dùng lô DC-13 hay `CommandRequest` (DC-08) cho chức năng này nên không khai ba bảng đó. Giao dịch ghi phụ phí (MOD-08) là bên gọi VW-08, bảng của module đó đã có ở `sql-table/` (A-70); hàm đếm DC-12 tính khoá ngoại của module khác tới hai bảng phụ phí (theo DDL hiện tại không bảng nào của module khác có khoá ngoại tới hai bảng này). Sự kiện EV-22 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS.

## Giao diện
[dev chốt UI bản mẫu 2026-12-14] — thay bản danh sách + hộp đã duyệt 2026-11-21 (A-81). Chi tiết từng control: `modules/TicketPriceEarlyLate/ui-design.md`.

**Một trang** «Phụ phí đến sớm và về muộn»: nút «Lịch sử» ở đầu trang; cột trái có ô «Nhóm đối tác» và danh sách loại phòng kèm trạng thái (x mốc sớm · y mốc muộn / đang tắt / chưa có giá / thiếu giá giờ đầu); cột phải là thẻ bảng phụ phí: đầu thẻ (loại phòng · nhóm, chọn bảng khi có từ hai, công tắc «Đang áp dụng», menu ⋮ «Đổi tên» · «Thêm bảng phụ phí khác» · «Xoá bảng phụ phí» · «Lịch sử»), thân là MỘT lưới hai phần «Đến sớm (trước giờ nhận chuẩn)» và «Về muộn (sau giờ trả chuẩn)» với nút thêm mốc ở cuối mỗi phần, chân đứng yên (số ô đã đổi · giá bất thường / lỗi · «Hoàn tác» · «Lưu»). Người chỉ xem thấy giá bằng chữ, không có nút ghi.

**Hộp đi kèm:** đặt tên bảng; xác nhận giá bất thường, bật bảng, xoá bảng, bỏ thay đổi chưa lưu.

**Hình phác.**
```
 Phụ phí đến sớm và về muộn                                                   [Lịch sử]
 [Nhóm đối tác ▾]   | Standard · Khách lẻ                     Đang áp dụng (●)   [⋮]
 STD  3 sớm · 2 muộn| Đến sớm — trước 14:00
 DLX  Chưa có giá   |  Đến sớm (giờ)   T2      T3      T4      T5      T6      T7      CN   [x]
                    |  [2]          100,000 100,000 100,000 100,000 120,000 150,000 150,000
                    |  [+ Thêm mốc đến sớm]
                    | Về muộn — sau 12:00
                    |  …
                    | Giá mới chỉ áp dụng cho lần ghi tiền sau lúc lưu      [Hoàn tác] [Lưu]
```


## Còn mở
- Giao diện: dev chốt UI bản mẫu ngày 2026-12-14 (UI-E-1…5 của `ui-design.md`), thay bản duyệt 2026-11-21 (A-81).
- OQ-M04-001 (SRS, khoảng giá hợp lệ): đang dùng số nguyên đồng 0 đến 9999999999999, giá 0 hợp lệ kèm cảnh báo mềm, CHECK ở `TicketPriceEALCheckInItem`; còn mở nên F-04-03 là `de-xuat`.
- OQ-M04-002 (SRS, tiêu đề gắn với nhóm nguồn khách thế nào): đang dùng nhóm bắt buộc khi tạo, khoá cùng loại phòng sau lần lưu đầu, tối đa một tiêu đề đang bật mỗi bộ ba (chỉ mục duy nhất lọc `IsActive` = 1), bật thì tự tắt tiêu đề đang bật khác sau hộp xác nhận.
- OQ-M04-004 (SRS, thứ trong tuần của phụ phí): đang dùng ngày hệ thống lúc ghi tiền do MOD-08 truyền vào.
- OQ-M04-005 (SRS, hiệu lực theo khoảng thời gian): đang dùng "không có hiệu lực theo thời gian", sửa là ghi đè.
- OQ-M04-007 (SRS, xoá tiêu đề còn mốc): đóng 2026-12-14 — xoá bảng xoá luôn mốc sau một xác nhận (R-04-03-22).
- OQ-M04-009 (SRS, bảng mốc có audit và `HotelId` không): đang dùng theo từ điển dữ liệu, không có cả hai; khách sạn lấy qua tiêu đề cha, dấu vết sửa ở nhật ký của lõi (khớp `TicketPriceEALCheckInItem.sql`).
- OQ-M04-021 (SRS, ngưỡng cảnh báo giá bất thường): đang dùng hằng 50,000,000 cố định ở đợt 1.
- OQ-M04-019 (SRS, số giờ tính 0 trong thời gian ân hạn) liên quan nhưng KHÔNG đổi chức năng này: quy tắc chỉ áp cho giá giờ, phụ phí từ chối lời gọi có số giờ tính 0 (R-04-03-33); không đưa vào `open:`.
- Nhật ký đổi giá trị: SRS ghi `AuditLog` nhưng PMS không có bảng đó; theo A-67 mỗi trường đổi là một dòng `adm.Log` (mốc lấy `DepartmentId` của tiêu đề cha).
- Tìm `Name` không phân biệt dấu (BR-M04-071) trong khi CSDL dùng collation không phân biệt hoa thường nhưng phân biệt dấu (A-60): máy chủ phải ép so sánh không dấu khi tìm [AI đề xuất]; chỉ mục duy nhất của `Name` vẫn theo collation CSDL.
- Chữ các câu thiếu giá khi thêm tiêu đề, nhãn ô Giờ lệch và thứ tự cột hộp M3 không có ở SRS là [AI đề xuất].
- Chốt 2026-11-27 (A-98): EV-22 phát qua cổng sự kiện trong tiến trình của PMS (H3) tới khi lõi có outbox (A-55); chưa có bên nhận.
- Chốt 2026-11-27 (A-98): VW-08 phần phụ phí là dịch vụ tra giá NỘI BỘ của module, không API, không màn; gộp một cửa khi làm module đặt phòng (#28) và folio (#31).
