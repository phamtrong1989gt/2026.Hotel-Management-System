---
id: F-04-02
name: Giá theo giờ
module: RatePlan
module_no: 4
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-04_bang-gia/04_F02_gia-theo-gio.md, doc/modules/MOD-04_bang-gia/01_quy-tac-chung.md, doc/modules/MOD-04_bang-gia/05_du-lieu.md, doc/modules/MOD-04_bang-gia/08_diem-mo.md, A-09, A-10, A-55, A-59, A-60, A-67, A-68, Q-60, DC-12, DC-14, EV-22, VW-08, CF-18]
tables:
  - sql-table/TicketPriceForHour.sql | doc-ghi
  - sql-table/TicketPriceForHourItem.sql | doc-ghi
  - sql-table/TicketPriceHourSetting.sql | doc-ghi
  - sql-table/TicketPriceForDay.sql | chi-doc
  - sql-table/TicketPriceEALCheckIn.sql | chi-doc
  - sql-table/TicketPriceEALCheckInItem.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [EHourTierMode]
open: []
---

# F-04-02 — Giá theo giờ

> **Thuật ngữ:** «nhóm nguồn khách» (`PartnerGroup`) giữ trong đặc tả — **hiển thị: Nhóm đối tác** (dev chốt 2026-12-03, Q1 — `modules/Reservation/_session/decisions.md` #93; câu báo lỗi / nhật ký / tiêu đề cột xuất của BE đã đổi chữ, tên mã / mã lỗi / tên cột giữ nguyên).

## Mục tiêu
Cho Quản lý khách sạn khai báo giá thuê phòng theo giờ: mỗi **tiêu đề** (trên màn gọi là **bảng giá**, từ 2026-12-13) gắn với MỘT loại phòng và MỘT nhóm nguồn khách, chứa các **mốc giờ**, mỗi mốc có bảy giá theo thứ trong tuần. Khối **tham số giá giờ** của khách sạn (CF-18) quy định cách chọn mốc và việc chuyển sang giá ngày khi số giờ tính vượt mốc cao nhất. Giá giờ không chốt sẵn: MOD-08 tra giá qua VW-08 đúng lúc tính tiền phòng; MOD-06 tra thử VW-08 để kiểm có bảng giá giờ khi tạo đơn và Check-in.

Là cấu hình giá, nằm ở bảng "chức năng không đổi trạng thái" (§4 tệp luồng, luồng 12), KHÔNG thuộc key nào.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý khách sạn hoặc Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở đã có `Id` (A-10), có ít nhất một loại phòng đang Sử dụng (F-02-04) và một nhóm nguồn khách đang Sử dụng của chính khách sạn đó (F-03-01); thiếu thì màn hiện trạng thái trống, không tạo được bảng giá.
- Mốc giờ được lưu cùng bảng giá trong một lần; «Đang áp dụng» (`IsActive`) cần bảng có ít nhất một mốc.

## Luồng chính
> **Sửa 2026-12-13 (dev chốt):** danh sách tiêu đề, hộp tiêu đề và hộp mốc gộp thành MỘT màn làm việc; sửa thẳng trên lưới mốc giờ × bảy thứ và **lưu cả bảng một lần**. Bản thiết kế đã duyệt: `modules/TicketPriceForHour/ui-design.md`.

**Xem** (M04-F02-VIEW, -ITEM_VIEW; LF-M04-06)
1. Mở màn: chọn sẵn nhóm nguồn khách đầu tiên đang có bảng giá áp dụng (không có thì nhóm đầu danh sách); cột trái liệt kê loại phòng kèm trạng thái giá của nhóm đó (số mốc · đang tắt · chưa có giá · thiếu giá giờ đầu) và số «đã có giá n/N»; cột phải là lưới mốc của bảng đang xem.
2. Đổi nhóm hoặc loại phòng thì hiện bảng tương ứng; cặp có nhiều bảng thì chọn bảng ở đầu thẻ (mặc định bảng đang áp dụng). Đang sửa dở thì hỏi «Bỏ thay đổi?» trước khi rời.

**Tạo bảng giá** (M04-F02-ADD, -ITEM_ADD; LF-M04-07)
1. Cặp chưa có bảng: bấm «Tạo bảng giá» (cặp đã có bảng: ⋮ «Thêm bảng giá khác»). Lưới mở sẵn mốc 1 giờ và 2 giờ, giá trống; tên tự đặt «{loại phòng} · {nhóm}» (đổi ở ⋮); «Đang áp dụng» bật sẵn khi cặp chưa có bảng đang áp dụng.
2. Gõ giá: rời một ô vừa gõ thì các ô còn trống cùng mốc tự điền (R-04-02-16).
3. «Lưu bảng giá»: máy chủ ghi bảng và mọi mốc trong MỘT giao dịch; lỗi bất kỳ thì không ghi dòng nào.

**Sửa bảng giá** (M04-F02-EDIT, -ITEM_ADD, -ITEM_EDIT, -ITEM_DELETE; LF-M04-07, LF-M04-09)
1. Sửa thẳng trên lưới: đổi giá, đổi giờ, thêm mốc, bỏ mốc, đổi tên, bật / tắt «Đang áp dụng». Chưa Lưu thì chưa ghi gì; «Hoàn tác» trả về bản đã lưu.
2. «Lưu bảng giá»: ô thiếu hoặc sai thì báo đỏ, đưa con trỏ tới ô đầu; giá bất thường thì hỏi «Vẫn lưu» / «Sửa lại» (R-04-02-18); bật bảng khi cặp đang có bảng áp dụng khác thì xác nhận nêu tên bảng sẽ bị tắt. Sắp bật bảng thì màn đọc lại dữ liệu ngay trước khi hỏi, để không tắt bảng người khác vừa bật mà không báo.
3. Máy chủ: mốc khoá lạc quan của bảng (R-04-02-48), loại phòng / nhóm không đổi, tên, mốc bị bỏ (quyền Xoá, DC-12), rồi ghi, nhật ký từng trường, EV-22. Người khác vừa sửa thì báo lỗi và màn nạp lại.

**Xoá bảng giá** (M04-F02-DELETE, -ITEM_DELETE; LF-M04-08)
1. ⋮ «Xoá bảng giá»: MỘT hộp xác nhận nêu tên bảng và số mốc.
2. Đồng ý: máy chủ gọi hàm đếm DC-12 cho bảng và từng mốc; lớn hơn 0 thì chặn, nêu bảng và số lượng; bằng 0 thì xoá bảng cùng mọi mốc trong một giao dịch, ghi nhật ký, EV-22 (tên dùng lại được).

**Tham số giá giờ** (M04-F02-SETTING_EDIT; LF-M04-11) — trên màn gọi «Cách tính giờ»
1. Hộp hiện giá trị hiện hành của Cách chọn mốc và Chuyển giá ngày sau N giờ (chưa có dòng tham số thì hiện mặc định: cách chọn 0, N trống).
2. Đổi giá trị rồi Lưu: máy chủ kiểm giá trị; sai thì báo dưới ô, không ghi. Đúng thì tạo dòng nếu khách sạn chưa có, cập nhật nếu đã có, ghi nhật ký, EV-22; hiện các cảnh báo mềm (không chặn): thiếu ô giá ngày khi N có giá trị, thiếu mốc nhỏ nhất khi cách chọn là 1.

**Tra giá giờ qua VW-08** (không có màn hình; LF-M04-01)
1. MOD-08 (tính tiền) và MOD-06 (tra thử có bảng giá giờ) gọi khung nhìn kèm số phút `Minutes`; MOD-04 trừ phút ân hạn, tính số giờ, chọn mốc theo tham số khách sạn, trả giá hoặc lý do thiếu, không ghi gì.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-04-02-1 | Mọi thao tác chỉ xử lý khách sạn đang mở: máy chủ đối chiếu `HotelId` của lệnh với `HotelId` của bản ghi (với mốc thì qua tiêu đề cha) và từ chối khi sai, kể cả gọi thẳng API; `HotelId` không đổi sau khi tạo. | BR-M04-001, A-10, INV-05 |
| R-04-02-2 | `RoomTypeId` và `PartnerGroupId` của tiêu đề cùng `HotelId` với tiêu đề; nhóm không tồn tại hoặc khác khách sạn thì từ chối lệnh hoặc lời gọi, không ghi và không trả giá. Ô chọn khi tạo chỉ hiện bản ghi của khách sạn đang mở và đang Sử dụng; giá đã lưu của loại phòng hoặc nhóm đã Ngừng sử dụng giữ nguyên và vẫn tra được. | BR-M04-002, BR-M04-077, INV-16, INV-37 |
| R-04-02-3 | MOD-04 chỉ đọc cột của `PartnerGroup` (`Id`, `Name`, trạng thái, `HotelId`) và KHÔNG xin cột nào của `Customer`. | BR-M04-083, D75 |
| R-04-02-4 | Giá theo ngày, giá theo giờ và phụ phí là ba bộ giá độc lập, mỗi bộ một bảng: ghi giá giờ KHÔNG làm đổi bộ kia. Khi thiếu giá KHÔNG được thay bằng giá của nhóm khác, loại phòng khác hay bộ giá khác (trừ ngoại lệ chuyển giá ngày của CF-18, R-04-02-37). | BR-M04-003, BR-M04-004 |
| R-04-02-5 | `Name` của tiêu đề bắt buộc, tối đa 200 ký tự sau khi cắt khoảng trắng đầu và cuối ("Bạn chưa nhập tên" khi trống kể cả toàn khoảng trắng; "Tên tối đa 200 ký tự"); khi TẠO bảng mà để trống thì máy chủ đặt tên mặc định «loại phòng · nhóm đối tác» (trùng thì đánh số), chỉ khi SỬA mới từ chối tên trống; tiêu đề không có `Code`. | BR-M04-027, BR-M04-090 |
| R-04-02-6 | `Name` duy nhất trong cùng `HotelId` và cùng bảng giá giờ, không phân biệt hoa thường sau khi bỏ khoảng trắng đầu cuối, tính cả tiêu đề đã tắt (chỉ mục duy nhất thường); trùng thì từ chối "Tên đã tồn tại" dưới ô `Name`; khi sửa loại trừ chính tiêu đề; tên của tiêu đề đã xoá thật được dùng lại. Chặt hơn mức hợp đồng (duy nhất theo bộ ba) nên được phép. | BR-M04-028, INV-10, A-60, OQ-M04-022 (đã đóng) |
| R-04-02-7 | `RoomTypeId` và `PartnerGroupId` bắt buộc chọn khi tạo tiêu đề (bản cũ lưu nhóm bằng 0, bản mới bắt buộc vì VW-08 tra theo nhóm). | BR-M04-029, OQ-M04-002 |
| R-04-02-8 | `RoomTypeId` và `PartnerGroupId` KHÔNG được sửa sau lần lưu đầu tiên của bảng giá: màn không có ô đổi hai trường này ở bảng đã lưu; máy chủ từ chối lệnh gửi giá trị khác. | BR-M04-030, OQ-M04-002 |
| R-04-02-9 | Bảng giá tạo mới nhận cờ «Đang áp dụng» của lệnh: màn bật sẵn khi cặp (loại phòng, nhóm) chưa có bảng đang áp dụng, tắt sẵn khi đã có. Tạo mà bật thì tắt bảng đang áp dụng khác của cặp trong cùng giao dịch (R-04-02-11); tạo mà tắt thì không đụng bảng nào. | dev chốt 2026-12-13 (thay phần «luôn tắt khi thêm» của BR-M04-085, OQ-M04-023) |
| R-04-02-10 | «Đang áp dụng» (`IsActive`) chỉ được bật khi bảng có ít nhất một mốc: màn khoá công tắc khi lưới trống; máy chủ từ chối lệnh lưu bật mà không có mốc nào với "Bảng giá chưa có mốc giờ — thêm ít nhất một mốc rồi mới áp dụng được". Tắt không cần điều kiện. | BR-M04-085 |
| R-04-02-11 | Tại một thời điểm mỗi bộ ba (`HotelId`, `RoomTypeId`, `PartnerGroupId`) có tối đa MỘT bảng giá `IsActive` true, bảo đảm bằng chỉ mục duy nhất LỌC `IsActive` = 1 ở CSDL (ngoại lệ có chủ đích của quy ước "không lọc", A-60). Bật một bảng (kể cả bảng tạo mới) thì trong cùng giao dịch tắt bảng đang áp dụng khác của bộ ba (điền `UpdatedDate`, `UpdatedUser` của bảng bị tắt); màn hỏi xác nhận nêu tên bảng sẽ bị tắt trước khi ghi; máy chủ tự đối chiếu khi ghi, không dựa vào hộp xác nhận. | BR-M04-031, BR-M04-085, BR-M04-086, A-60 |
| R-04-02-12 | Hai người bật hai bảng của cùng bộ ba cùng lúc: một giao dịch ghi thành công, giao dịch kia huỷ toàn bộ (không bật, không tắt, không ghi mốc, không nhật ký, không EV-22) với "Bảng giá đang áp dụng của loại phòng và nhóm đối tác này vừa đổi, hãy tải lại và thử lại". | BR-M04-086 |
| R-04-02-13 | Tiêu đề `IsActive` false KHÔNG tham gia tra giá của VW-08 và các mốc của nó được giữ nguyên; tắt `IsActive` là cách ngừng dùng một tiêu đề khi chưa xoá được. | BR-M04-032 |
| R-04-02-14 | `Hour` của mốc bắt buộc, số nguyên từ 0 đến 24 (CHECK ở CSDL); `Hour` 0 hợp lệ (mốc phí tối thiểu, hoặc giá 0 trong thời gian ân hạn). Sai thì lỗi "Số giờ phải là số nguyên từ 0 đến 24". | BR-M04-033, BR-M04-090, OQ-M04-014 (đã đóng) |
| R-04-02-15 | `Hour` KHÔNG được trùng trong cùng một bảng (chỉ mục duy nhất theo bảng và `Hour`); trùng thì từ chối "Mốc giờ đã tồn tại", không ghi cả bảng; mốc đã bỏ được dùng lại. Hai mốc đổi giờ cho nhau trong một lần lưu là hợp lệ. Một bảng tối đa 25 mốc. | BR-M04-034 |
| R-04-02-16 | Mỗi mốc PHẢI có đủ bảy giá `PriceMonday` … `PriceSunday`, máy chủ đòi từng giá. Để đỡ gõ lặp, màn TỰ ĐIỀN: rời một ô giá vừa gõ thì các ô CÒN TRỐNG cùng mốc nhận giá đó; ô đã có giá không bị đè. | BR-M04-035; tự điền: dev chốt 2026-12-13 |
| R-04-02-17 | Mọi giá là số nguyên đồng VND từ 0 đến 9999999999999, kiểu `decimal(15,2)` kèm CHECK nguyên đồng ở CSDL; giá âm, thập phân, không phải số hoặc quá trần bị từ chối ở giao diện lẫn máy chủ, lỗi dưới ô "Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999". Giá 0 lưu được kèm cảnh báo mềm "Giá bằng 0". | BR-M04-005, BR-M04-090, DC-11, A-68, Q-60, OQ-M04-001 |
| R-04-02-18 | Cảnh báo giá bất thường của mốc là cảnh báo mềm, KHÔNG chặn ở máy chủ: (a) một giá lớn hơn 50,000,000 (đúng 50,000,000 không cảnh báo; hằng cố định của đợt 1); (c) giá của một thứ trong mốc có `Hour` lớn hơn thấp hơn giá cùng thứ của mốc có `Hour` nhỏ hơn trong cùng tiêu đề. Bấm Lưu thì hộp xác nhận nêu từng thứ lệch, (mốc nào, thứ nào, hai giá nào), liệt kê tối đa 15 dòng, còn nữa thì thêm một dòng cuối nêu số chỗ lệch chưa liệt kê; kèm hai nút "Vẫn lưu" và "Sửa lại"; "Vẫn lưu" thì ghi, "Sửa lại" thì không ghi. Không cảnh báo mốc giờ cao hơn giá ngày. | BR-M04-091, OQ-M04-021; số dòng tối đa: dev chốt 2026-11-28 |
| R-04-02-19 | Mọi lần hệ thống ghi một mốc (thêm mốc, sửa `Hour` hay bất kỳ giá nào) đặt `IsNET` true (giá luôn NET, đã gồm thuế phí); không có ô nhập hay nhãn cờ. Mốc nạp từ nguồn ngoài mà cột trống giữ nguyên, thành true khi mốc được ghi lại; VW-08 trả `IsNET` của mốc đã chọn. | BR-M04-078, D66, D67 |
| R-04-02-20 | Bảng mốc không có `HotelId`, không có bốn cột kiểm toán và không có `Status`: khách sạn của mốc là khách sạn của tiêu đề cha; mọi lệnh và truy vấn đọc, ghi mốc (kể cả đọc theo mã tiêu đề hay theo mã mốc) PHẢI nối qua tiêu đề cha và kiểm tiêu đề cha thuộc khách sạn đang mở; mã tiêu đề cha của khách sạn khác, hoặc mã mốc không thuộc tiêu đề cha đã nêu, coi như không tìm thấy. Dấu vết sửa mốc nằm ở nhật ký của lõi. | BR-M04-038, INV-05, OQ-M04-009 |
| R-04-02-21 | Xoá bảng giá xoá luôn mọi mốc của bảng trong một giao dịch, sau MỘT hộp xác nhận nêu số mốc; đòi quyền Xoá. Bỏ một mốc khỏi lưới rồi Lưu cũng đòi quyền Xoá (chỉ có quyền Sửa thì "Bạn không có quyền xoá mốc giờ", không ghi). | dev chốt 2026-12-13 (thay BR-M04-036, OQ-M04-007) |
| R-04-02-22 | Trước mỗi lần xoá thật (mốc bị bỏ khi lưu; bảng và từng mốc khi xoá bảng) máy chủ gọi hàm đếm tham chiếu DC-12; đếm lớn hơn 0 thì chặn, báo "Không thể xoá vì còn N bản ghi tham chiếu" kèm tên bảng dữ liệu và số lượng (gộp theo tên), không ghi gì. Ở giai đoạn 1 chưa bảng nào khai khoá ngoại tới hai bảng này nên đếm luôn bằng 0. | BR-M04-072, DC-12, INV-10 |
| R-04-02-23 | Bỏ mốc không bị chặn bởi giá; chỉ có hiệu lực khi bấm Lưu (trước đó «Hoàn tác» được). Giá giờ không có bản chốt sẵn nên bỏ mốc chỉ làm lần tra giá sau có thể trả `THIEU_MOC_GIO`, giao dịch đã ghi không đổi. | BR-M04-037; dev chốt 2026-12-13 |
| R-04-02-24 | Màn không phân trang: một lệnh đọc trả mọi bảng giá kèm mốc của MỘT nhóm nguồn khách trong khách sạn đang mở (số bảng theo số loại phòng, mỗi bảng tối đa 25 mốc), kèm danh sách nhóm (đang Sử dụng, cộng nhóm đã ngừng còn bảng), loại phòng (đang Sử dụng, cộng loại đã ngừng còn bảng của nhóm đang xem), tham số giá giờ và phút ân hạn. | dev chốt 2026-12-13 (thay danh sách phân trang của BR-M04-070) |
| R-04-02-25 | BỎ (2026-12-13): màn không còn ô tìm theo `Name`; tìm bảng bằng cách chọn nhóm nguồn khách và loại phòng. | dev chốt 2026-12-13 |
| R-04-02-26 | Lưới mốc của một bảng không phân trang (tối đa 25 mốc), sắp theo `Hour` tăng dần; cột Giờ, Thứ hai, Thứ ba, Thứ tư, Thứ năm, Thứ sáu, Thứ bảy, Chủ nhật; chân thẻ luôn có ghi chú "Giá mới chỉ áp dụng cho lần ghi tiền sau lúc lưu; giao dịch đã ghi giữ nguyên". | BR-M04-070, BR-M04-006; thứ tự cột: dev chốt 2026-12-13 |
| R-04-02-27 | Giá giờ không có hiệu lực theo khoảng thời gian: tiêu đề và mốc không có ngày bắt đầu hay kết thúc; sửa giá là ghi đè lên giá hiện hành, giá cũ chỉ còn trong nhật ký; giá được tra theo bảng hiện hành tại lúc ghi tiền. Sửa hoặc xoá giá KHÔNG đổi giao dịch đã ghi. | BR-M04-007, BR-M04-006, OQ-M04-005 |
| R-04-02-28 | Cảnh báo thiếu mốc là cảnh báo mềm, KHÔNG chặn lưu: khi cách chọn là 1 và mốc `Hour` nhỏ nhất lớn hơn 1 thì loại phòng có bảng đang áp dụng được đánh dấu «thiếu giá giờ đầu» ở cột trái và lưới hiện dải "Chưa có giá cho số giờ tính từ 1 đến [mốc nhỏ nhất trừ 1]: thuê giờ ở khoảng này sẽ bị chặn" (tính theo số giờ đang gõ); cách chọn 0 không có khoảng trống. Nút ⓘ trên tiêu đề cột giờ diễn giải mỗi mốc áp cho khách ở bao lâu. | BR-M04-080 |
| R-04-02-29 | Trong ô chọn Nhóm nguồn khách, nhóm chưa có bảng giá giờ đang áp dụng nào (mọi loại phòng) hiện "(chưa có giá giờ)" sau tên; tính lại sau mỗi lần lưu hoặc xoá bảng; không chặn. | BR-M04-080, XF-01 |
| R-04-02-30 | Tham số giá giờ của khách sạn (CF-18) nằm ở `TicketPriceHourSetting`, tối đa một dòng cho mỗi `HotelId`: `HourTierMode` (0 hoặc 1, mặc định 0) và `HourToDayAfterHours` (số nguyên 1 đến 24, trống được, mặc định trống). Chưa có dòng thì dùng mặc định và KHÔNG chặn việc tra giá; lưu tham số tạo dòng nếu chưa có (điền `CreatedDate`, `CreatedUser`), cập nhật nếu đã có (điền `UpdatedDate`, `UpdatedUser`); không có nút xoá. | BR-M04-068, CR-07 |
| R-04-02-31 | Lệnh có `HourTierMode` khác 0 và 1 hoặc `HourToDayAfterHours` không phải số nguyên từ 1 đến 24 bị từ chối, lỗi dưới ô "Cách chọn mốc không hợp lệ" / "Số giờ chuyển giá ngày phải là số nguyên từ 1 đến 24", không ghi. Nút Lưu tham số khoá khi chưa đổi giá trị, giá trị chưa hợp lệ hoặc đang xử lý. | BR-M04-068, BR-M04-090 |
| R-04-02-32 | `HourTierMode` áp cho giá giờ và phụ phí; `HourToDayAfterHours` chỉ áp cho giá giờ. Tham số mới chỉ ảnh hưởng lần tra giá sau lúc lưu, giao dịch đã ghi giữ nguyên. | BR-M04-068, BR-M04-069 |
| R-04-02-33 | Lưu tham số báo cảnh báo mềm (không chặn): (a) `HourToDayAfterHours` có giá trị thì nêu số cặp (loại phòng, nhóm) có tiêu đề giá giờ đang bật mà chưa có bản ghi `TicketPriceForDay` nào, kèm loại phòng và nhóm của tối đa 10 cặp đầu, với câu "Có [n] cặp đang bật giá giờ nhưng chưa có giá ngày: khách ở lâu đến mức vượt mốc cao nhất của cặp đủ [N] giờ sẽ bị báo thiếu giá ngày"; (b) `HourTierMode` 1 thì nêu số và tên các tiêu đề giá giờ đang bật có mốc nhỏ nhất lớn hơn 1, và số cùng tên các tiêu đề phụ phí đang bật có một loại mốc có mốc nhỏ nhất lớn hơn 1. | BR-M04-087, BR-M04-080, BR-M04-094 |
| R-04-02-34 | Số giờ tính của VW-08: số phút tính bằng `Minutes` (số phút nguyên, bên gọi đã cắt giây, làm tròn xuống) trừ `Hotel.MinutesBlock` (phút ân hạn 0 đến 60, đọc ở mỗi lần tra, không giữ bản sao; nhỏ hơn 0 thì lấy 0); `ChargedHours` bằng số phút tính chia 60 làm tròn lên (số phút tính 0 thì `ChargedHours` 0). Bên gọi KHÔNG tự làm tròn giờ. | BR-M04-039, BR-M04-084, BR-M04-012 |
| R-04-02-35 | Khi `ChargedHours` không lớn hơn `Hour` lớn nhất của tiêu đề đang bật của (`HotelId`, `RoomTypeId`, `PartnerGroupId`): chế độ 0 chọn mốc có `Hour` nhỏ nhất không nhỏ hơn `ChargedHours`; chế độ 1 chọn mốc có `Hour` lớn nhất không vượt quá `ChargedHours`; `ChargedHours` 0 chọn mốc có `Hour` nhỏ nhất ở cả hai chế độ (muốn miễn phí trong thời gian ân hạn thì thêm mốc `Hour` 0 giá 0). Quy tắc số giờ tính 0 chỉ áp cho giá giờ, không áp cho phụ phí. | BR-M04-039, OQ-M04-019, OQ-M04-011 (đã đóng) |
| R-04-02-36 | Giá của mốc được chọn lấy theo thứ trong tuần của ngày truyền vào VW-08 (Thứ hai lấy `PriceMonday` … Chủ nhật lấy `PriceSunday`); ngày đó là ngày hệ thống lúc ghi tiền do bên gọi truyền, không phải ngày đặt phòng, kể cả khi thuê giờ vắt qua nửa đêm; MOD-04 không đọc ngày hệ thống. | BR-M04-040, DC-01, OQ-M04-004 |
| R-04-02-37 | `ChargedHours` lớn hơn `Hour` lớn nhất (`MaxHour`): (a) `HourToDayAfterHours` trống thì trả giá mốc `MaxHour` (`AppliedHour` = `MaxHour`, `PriceBasis` `Hour`) kèm `Notice` `VUOT_MOC_CAO_NHAT`; (b) bằng N mà `ChargedHours` trừ `MaxHour` nhỏ hơn N thì trả như (a); (c) bằng N mà hiệu lớn hơn hoặc bằng N thì chuyển sang giá ngày: trả `Price` và `IsNET` của ô giá ngày của đúng (`HotelId`, nhóm, loại phòng, ngày truyền vào), `PriceBasis` `Day`, `AppliedHour` trống; thiếu ô giá ngày thì trả `THIEU_GIA` kèm `Message` nêu số giờ tính và ô thiếu, KHÔNG dùng giá mốc. Tiêu đề đang bật chưa có mốc thì không có `MaxHour`: trả `THIEU_MOC_GIO`. | BR-M04-069, BR-M04-004 |
| R-04-02-38 | Không có tiêu đề đang bật, hoặc không có mốc khớp theo R-04-02-35, thì VW-08 trả `THIEU_MOC_GIO` kèm số giờ thiếu. MOD-06 tra thử với `Minutes` bằng `MinutesBlock` cộng 1 (số giờ tính luôn 1) để kiểm có bảng giá giờ khi tạo đơn và Check-in; `THIEU_MOC_GIO` thì MOD-06 chặn (GATE-01, GATE-02). | BR-M04-039, BR-M04-084, BR-M04-080 |
| R-04-02-39 | VW-08 là khung nhìn chỉ đọc (một lần tra không tạo, sửa, xoá gì); đầu ra là `Price` kèm `IsNET`, `PriceBasis`, `AppliedHour`, `ChargedHours`, `Notice` hoặc lý do thiếu (`THIEU_GIA`, `THIEU_MOC_GIO`) kèm `Message`; giá 0 là giá hợp lệ. Máy chủ đối chiếu `HotelId` với loại phòng và nhóm; `RatePlanId` PHẢI trống ở giai đoạn 1; thiếu hoặc sai đầu vào (`Minutes` thiếu hoặc âm, `EalType` ngoài 0 và 1) thì từ chối lời gọi. | BR-M04-011, BR-M04-012, BR-M04-013, BR-M04-014, EP-05 |
| R-04-02-40 | MOD-04 KHÔNG chọn dịch vụ ghi tiền (MOD-08 chọn theo mã gán `ROOM_HOUR`), không tính hay tách thuế phí, chiết khấu; chỉ trả số tiền kèm cờ `IsNET` (mốc luôn ghi true). | BR-M04-015, CF-01 |
| R-04-02-41 | Mỗi lần ghi thành công làm đổi dữ liệu giá (lưu bảng có thay đổi, xoá bảng, sửa tham số giá giờ) phát MỘT sự kiện EV-22 vào hàng đợi trong CÙNG giao dịch (không đồng bộ), mang `PriceSet` Hour cùng loại phòng và nhóm nguồn khách của bảng (sửa tham số: loại phòng và nhóm để trống, nghĩa là mọi cặp của khách sạn); khoảng ngày để trống. Ghi lỗi hoặc lưu không đổi gì thì không phát. Phát qua outbox của lõi [chờ A-55]. | BR-M04-008, EV-22, A-55 |
| R-04-02-42 | Mỗi lần ghi làm đổi dữ liệu giá ghi nhật ký đổi giá trị vào `adm.Log` của lõi, MỘT dòng cho mỗi trường nghiệp vụ đổi: tiêu đề (`RoomTypeId`, `PartnerGroupId`, `Name`, `IsActive`), mốc (`Hour`, bảy giá, `IsNET`), tham số (`HourTierMode`, `HourToDayAfterHours`); `Action` mang "trường: cũ → mới", `DepartmentId` là khách sạn (mốc lấy khách sạn của tiêu đề cha). Thêm: giá trị cũ trống; xoá: giá trị mới trống; tiêu đề bị tự tắt khi bật tiêu đề khác ghi `IsActive` từ true sang false; không đổi giá trị hoặc ghi lỗi thì không có dòng nào. | BR-M04-057, INV-21, A-67 |
| R-04-02-43 | Mỗi thao tác lưu, xoá, sửa tham số sinh nhật ký thao tác do lõi ghi. Quyền theo ba hành động: đọc = Index; lưu bảng (gồm `M04-F02-ADD`, `-EDIT`, `-ITEM_ADD`, `-ITEM_EDIT`) và lưu tham số (`-SETTING_EDIT`) = Edit; xoá bảng (`-DELETE`) và bỏ mốc (`-ITEM_DELETE`) = Delete. Không đòi lý do. | BR-M04-009, BR-M04-058, CR-13 |
| R-04-02-44 | Bốn cột kiểm toán của tiêu đề và của tham số: `CreatedDate`, `CreatedUser` tự điền khi tạo; `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu rồi tự điền ở mỗi lần sửa; dữ liệu nạp ghi `CreatedUser` = 0. Bảng mốc không có bốn cột này. | 05_du-lieu (AUD4), A-59, OQ-M04-009 |
| R-04-02-45 | Giai đoạn 1 KHÔNG có `RatePlanId`, số đêm tối thiểu, ngừng bán hay mã tiền tệ và KHÔNG đăng ký kiểm tra vào GATE-01. MOD-04 không chặn việc khách sạn thiếu bảng giá giờ: việc chặn thuộc nơi dùng giá (GAP-02). Không có dữ liệu khởi tạo cho ba bảng giá giờ. | BR-M04-016, BR-M04-010, A-68 |
| R-04-02-46 | BỎ (dev chốt 2026-12-13): không còn danh sách nên không có «Ngừng hoạt động» hàng loạt; mỗi loại phòng một bảng, tắt tại chỗ bằng công tắc «Đang áp dụng». | dev chốt 2026-12-13 |
| R-04-02-47 | BỎ (dev chốt 2026-12-13): không có «Xoá» hàng loạt; xoá từng bảng tại chỗ (R-04-02-21). | dev chốt 2026-12-13 |
| R-04-02-48 | Cả bảng dùng MỘT mốc khoá lạc quan (`UpdatedDate`, chưa sửa thì `CreatedDate`), đổi ở mọi lần lưu kể cả chỉ đổi giá một mốc: lệnh lưu hoặc xoá gửi mốc cũ bị từ chối ERR-STATE, không ghi, và màn nạp lại. | A-141, A-142; dev chốt 2026-12-13 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Name` rỗng khi SỬA (kể cả toàn khoảng trắng) hoặc quá 200 ký tự | REQUIRED / LENGTH | "Bạn chưa nhập tên" / "Tên tối đa 200 ký tự" dưới ô, không ghi |
| Trùng `Name` trong khách sạn | DUPLICATE | "Tên đã tồn tại" dưới ô `Name`, không ghi |
| Thiếu loại phòng hoặc nhóm khi thêm | REQUIRED | Báo thiếu dưới ô [AI đề xuất câu chữ] |
| Loại phòng hoặc nhóm không tồn tại hoặc khác khách sạn | REF_INVALID | Từ chối cả lệnh hoặc cả lời gọi, không ghi, không trả giá [AI đề xuất tên mã] |
| `HotelId` của lệnh khác khách sạn của bản ghi (kể cả mốc qua tiêu đề cha) | HOTEL_MISMATCH | Từ chối ở máy chủ; mốc không thuộc tiêu đề cha coi như không tìm thấy [AI đề xuất tên mã] |
| Sửa `RoomTypeId` hoặc `PartnerGroupId` sau lần lưu đầu | IMMUTABLE_FIELD | Máy chủ từ chối [AI đề xuất tên mã]; giao diện đã khoá hai ô |
| Áp dụng bảng chưa có mốc | NO_ITEMS | "Bảng giá chưa có mốc giờ — thêm ít nhất một mốc rồi mới áp dụng được" |
| Xung đột bật bảng của cùng bộ ba | ACTIVE_CONFLICT | "Bảng giá đang áp dụng của loại phòng và nhóm đối tác này vừa đổi, hãy tải lại và thử lại"; huỷ cả giao dịch |
| `Hour` ngoài 0 đến 24 hoặc không nguyên | HOUR_INVALID | "Số giờ phải là số nguyên từ 0 đến 24" |
| `Hour` trùng trong bảng; quá 25 mốc | DUPLICATE_ITEM | "Mốc giờ đã tồn tại" / "Một bảng giá có tối đa 25 mốc giờ"; không ghi cả bảng |
| Giá âm, thập phân, không phải số hoặc quá trần; thiếu một trong bảy giá | PRICE_INVALID | "Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999" dưới ô giá; thiếu giá báo thiếu dưới ô [AI đề xuất câu chữ] |
| `HourTierMode` ngoài 0 và 1 | TIER_MODE_INVALID | "Cách chọn mốc không hợp lệ" |
| `HourToDayAfterHours` ngoài 1 đến 24 hoặc không nguyên | TO_DAY_HOURS_INVALID | "Số giờ chuyển giá ngày phải là số nguyên từ 1 đến 24" |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Bỏ mốc khi không có quyền Xoá | FORBIDDEN | "Bạn không có quyền xoá mốc giờ", không ghi |
| Người khác vừa sửa / xoá bảng | ERR-STATE | Câu báo chung của khoá lạc quan, không ghi; màn nạp lại |
| Xoá bảng hoặc bỏ mốc còn bị tham chiếu | IN_USE | "Không thể xoá vì còn N bản ghi tham chiếu" kèm bảng và số lượng |
| Ghi lỗi giữa chừng | WRITE_FAILED | Huỷ cả giao dịch, không nhật ký đổi trường, không EV-22; giữ hộp, báo lỗi |
| VW-08: không có tiêu đề đang bật hoặc không có mốc khớp | THIEU_MOC_GIO | Trả `Reason` kèm `Message` nêu số giờ thiếu; bên gọi quyết định chặn |
| VW-08: giá giờ đã chuyển giá ngày mà thiếu ô giá ngày | THIEU_GIA | Trả `Reason` kèm `Message` "Thuê giờ từ [MaxHour cộng N] giờ tính giá ngày nhưng chưa có giá ngày [ngày] của [loại phòng], [nhóm nguồn khách] (số giờ tính [ChargedHours])" |
| VW-08: số giờ tính vượt mốc cao nhất chưa chuyển giá ngày | (kết quả có `Notice`) | Trả giá mốc cao nhất kèm `Notice` `VUOT_MOC_CAO_NHAT` |
| VW-08: thiếu hoặc sai đầu vào, `RatePlanId` khác trống, khác khách sạn | INPUT_INVALID | Từ chối lời gọi, không trả giá [AI đề xuất tên mã] |

## Phạm vi dữ liệu & quyền
- Quản lý khách sạn (và Quản trị viên, luồng phẳng D12) thấy và sửa mọi tiêu đề, mốc, tham số giá giờ của khách sạn đang mở; không thấy dữ liệu của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M04-F02-VIEW, -ADD, -EDIT, -DELETE, -ITEM_VIEW, -ITEM_ADD, -ITEM_EDIT, -ITEM_DELETE, -SETTING_EDIT (kế thừa quyền của EDIT, CR-13).
- VW-08 là khung nhìn nội bộ cho MOD-06 và MOD-08, không đi qua quyền của người dùng chức năng này.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `TicketPriceForHour` | SELECT | `Id`, `RoomTypeId`, `PartnerGroupId`, `Name`, `IsActive`, `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` (lọc `HotelId`, loại phòng, nhóm, `IsActive`, `Name`) |
| `TicketPriceForHour` | INSERT | `HotelId`, `PartnerGroupId`, `RoomTypeId`, `Name`, `IsActive` (theo lệnh), `CreatedDate`, `CreatedUser` |
| `TicketPriceForHour` | UPDATE | `Name`, `IsActive`, `UpdatedDate`, `UpdatedUser` (kể cả tiêu đề đang bật khác bị tắt cùng giao dịch); không đổi `HotelId`, `RoomTypeId`, `PartnerGroupId` |
| `TicketPriceForHour` | DELETE | một dòng theo `Id` cùng mọi mốc, sau khi DC-12 đếm bằng 0 |
| `TicketPriceForHourItem` | SELECT | `Id`, `TicketPriceForHourId`, `Hour`, `PriceMonday` … `PriceSunday`, `IsNET` (nối qua tiêu đề cha để lọc khách sạn) |
| `TicketPriceForHourItem` | INSERT | `TicketPriceForHourId`, `Hour`, `PriceMonday` … `PriceSunday`, `IsNET` (true) |
| `TicketPriceForHourItem` | UPDATE | `Hour`, `PriceMonday` … `PriceSunday`, `IsNET` (true); không đổi `TicketPriceForHourId`; bảng không có cột kiểm toán |
| `TicketPriceForHourItem` | DELETE | mốc bị bỏ khi lưu bảng, hoặc mọi mốc khi xoá bảng, sau DC-12 (mốc đổi giờ cho nhau được xoá rồi chèn lại) |
| `TicketPriceHourSetting` | SELECT / INSERT / UPDATE | `HotelId`, `HourTierMode`, `HourToDayAfterHours`, `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` — mỗi khách sạn tối đa một dòng; không xoá |
| `TicketPriceForDay` | SELECT | `Price`, `IsNET` theo (`HotelId`, nhóm, loại phòng, ngày) — VW-08 khi giá giờ chuyển giá ngày; SELECT COUNT theo (nhóm, loại phòng) để đếm cặp chưa có giá ngày (cảnh báo khi lưu tham số) |
| `TicketPriceEALCheckIn` | SELECT | `Id`, `Name`, `IsActive` (lọc `HotelId`) — cảnh báo khi lưu `HourTierMode` 1 |
| `TicketPriceEALCheckInItem` | SELECT | `TicketPriceEALCheckInId`, `Type`, `Hour` (nhỏ nhất theo từng `Type`) — cảnh báo khi lưu `HourTierMode` 1 |
| `RoomType` | SELECT | `Id`, `Code`, `Name`, `Status` (lọc `HotelId`) — ô chọn, cột loại phòng |
| `PartnerGroup` | SELECT | `Id`, `Name`, `Status` (lọc `HotelId`) — ô chọn, cột nhóm, nhãn "(chưa có giá giờ)" |
| `Hotel` | SELECT | `MinutesBlock` (phút ân hạn, VW-08, không giữ bản sao) |
| `adm.Log` (lõi; không khai ở front matter, A-67) | INSERT | một dòng cho mỗi trường đổi và một dòng nhật ký thao tác cho mỗi lần ghi; `Action` mang "trường: cũ → mới", `DepartmentId` là khách sạn |

SRS không dùng lô DC-13 hay `CommandRequest` (DC-08) cho chức năng này nên không khai ba bảng đó. Giao dịch tiền phòng giờ (MOD-08) và tra thử của MOD-06 là bên gọi VW-08, bảng của hai module đã có ở `sql-table/` (A-70); hàm đếm DC-12 tính khoá ngoại của module khác tới các bảng giá giờ (theo DDL hiện tại không bảng nào của module khác có khoá ngoại tới các bảng này). Sự kiện EV-22 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS.

## Giao diện
[dev duyệt 2026-12-13] Chi tiết khối, ô, nút và câu chữ: `modules/TicketPriceForHour/ui-design.md` và `screens.yaml`. Bản duyệt 2026-11-21 (M1 danh sách, M2 hộp tiêu đề, M3 hộp mốc, M4–M9, UI-04-02-1…11) hết hiệu lực.

**Một trang** «Giá theo giờ»: nút «Cách tính giờ», «Lịch sử» ở đầu trang; ô «Nhóm đối tác»; cột trái danh sách loại phòng kèm trạng thái; cột phải thẻ bảng giá: đầu thẻ (loại phòng · nhóm, chọn bảng khi có từ hai, công tắc «Đang áp dụng», menu ⋮ «Đổi tên» · «Thêm bảng giá khác» · «Xoá bảng giá» · «Lịch sử»), thân là lưới mốc giờ × T2 … CN và «Thêm mốc giờ», chân đứng yên (số ô đã đổi · «Hoàn tác» · «Lưu bảng giá»). Ô đã đổi và ô giá bất thường được tô kèm chữ ở chân thẻ. Người chỉ xem thấy giá bằng chữ, không có nút ghi.

**Hộp đi kèm:** «Cách tính giờ» (tham số, R-04-02-30…33; hai lựa chọn «Mốc cao hơn» / «Mốc thấp hơn» kèm ví dụ) và cảnh báo sau khi lưu tham số; các xác nhận giá bất thường, bật bảng, xoá bảng, bỏ thay đổi.

**Hình phác.**
```
 Giá theo giờ                                              [Cách tính giờ] [Lịch sử]
 Nhóm đối tác [Khách lẻ v]
 +-- Loại phòng  3/5 --+  +-- Deluxe · Khách lẻ ------------------- (o) Đang áp dụng  ⋮ --+
 | > Deluxe   3 mốc    |  | Thuê (giờ) (i)      T2      T3    …   T7      CN             |
 |   Standard 2 mốc    |  | [1]              100.000 100.000 … 150.000 120.000      x    |
 |   VIP  Chưa có giá  |  | [2]              150.000 …                              x    |
 |   Family  Đang tắt  |  | + Thêm mốc giờ                                               |
 |                     |  |                        1 ô đã đổi  [Hoàn tác] [Lưu bảng giá] |
 +---------------------+  +--------------------------------------------------------------+
```

## Còn mở
- Giao diện: dev chốt UI bản mẫu ngày 2026-12-13 (UI-H-1…7 của `ui-design.md`), thay bản duyệt 2026-11-21 (A-81).
- Đã chốt 2026-11-28 (dev «theo đề xuất»), không còn mở: máy chủ không chặn thêm bảng giá cho loại phòng hoặc nhóm đã Ngừng sử dụng, chỉ màn ẩn chúng khi chưa có bảng (R-04-02-2). Các điểm giao diện khác của bản 2026-11-21 đã được thay ngày 2026-12-13.
- OQ-M04-001 (SRS, khoảng giá hợp lệ): đang dùng số nguyên đồng 0 đến 9999999999999, giá 0 hợp lệ kèm cảnh báo mềm, CHECK ở `TicketPriceForHourItem`; còn mở nên F-04-02 là `de-xuat`.
- OQ-M04-002 (SRS, tiêu đề gắn với nhóm nguồn khách thế nào): đang dùng nhóm bắt buộc khi tạo, khoá cùng loại phòng sau lần lưu đầu, tối đa một bảng đang áp dụng mỗi bộ ba (chỉ mục duy nhất lọc `IsActive` = 1), bật thì tự tắt bảng đang áp dụng khác sau hộp xác nhận.
- OQ-M04-004 (SRS, thứ trong tuần khi thuê giờ vắt qua nửa đêm): đang dùng ngày hệ thống lúc ghi tiền do MOD-08 truyền vào.
- OQ-M04-005 (SRS, hiệu lực theo khoảng thời gian): đang dùng "không có hiệu lực theo thời gian", sửa là ghi đè.
- OQ-M04-007 (SRS, xoá tiêu đề còn mốc): đóng 2026-12-13 — xoá bảng xoá luôn mốc sau một xác nhận (R-04-02-21).
- OQ-M04-009 (SRS, bảng mốc có audit và `HotelId` không): đang dùng theo từ điển dữ liệu, không có cả hai; khách sạn lấy qua tiêu đề cha, dấu vết sửa ở nhật ký của lõi (khớp `TicketPriceForHourItem.sql`).
- OQ-M04-019 (SRS, số giờ tính 0 trong thời gian ân hạn): đang dùng chọn mốc `Hour` nhỏ nhất; muốn miễn phí thì thêm mốc `Hour` 0 giá 0; chờ người dùng (ND-2).
- OQ-M04-021 (SRS, ngưỡng cảnh báo giá bất thường): đang dùng hằng 50,000,000 cố định ở đợt 1.
- Nhật ký đổi giá trị: SRS ghi `AuditLog` nhưng PMS không có bảng đó; theo A-67 mỗi trường đổi là một dòng `adm.Log` (mốc lấy `DepartmentId` của tiêu đề cha).
- Tìm `Name` không phân biệt dấu (BR-M04-070) trong khi CSDL dùng collation không phân biệt hoa thường nhưng phân biệt dấu (A-60): máy chủ phải ép so sánh không dấu khi tìm [AI đề xuất]; chỉ mục duy nhất của `Name` vẫn theo collation CSDL.
- Chốt 2026-11-27 (A-98): EV-22 phát qua cổng sự kiện trong tiến trình của PMS (H3) tới khi lõi có outbox (A-55); chưa có bên nhận.
- Chốt 2026-11-27 (A-98): VW-08 phần giá giờ là dịch vụ tra giá NỘI BỘ của module, không API, không màn; gộp một cửa khi làm module đặt phòng (#28) và folio (#31).
