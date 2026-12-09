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
Cho Quản lý khách sạn khai báo giá thuê phòng theo giờ: mỗi **tiêu đề** gắn với MỘT loại phòng và MỘT nhóm nguồn khách, chứa các **mốc giờ**, mỗi mốc có bảy giá theo thứ trong tuần. Khối **tham số giá giờ** của khách sạn (CF-18) quy định cách chọn mốc và việc chuyển sang giá ngày khi số giờ tính vượt mốc cao nhất. Giá giờ không chốt sẵn: MOD-08 tra giá qua VW-08 đúng lúc tính tiền phòng; MOD-06 tra thử VW-08 để kiểm có bảng giá giờ khi tạo đơn và Check-in.

Là cấu hình giá, nằm ở bảng "chức năng không đổi trạng thái" (§4 tệp luồng, luồng 12), KHÔNG thuộc key nào.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý khách sạn hoặc Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở đã có `Id` (A-10), có ít nhất một loại phòng đang Sử dụng (F-02-04) và một nhóm nguồn khách đang Sử dụng của chính khách sạn đó (F-03-01); thiếu thì hộp thêm tiêu đề không chọn được loại phòng hoặc nhóm.
- Thêm mốc giờ cần tiêu đề đã được lưu (có `Id`); bật `Hoạt động` cần tiêu đề có ít nhất một mốc.

## Luồng chính
**Xem danh sách tiêu đề** (M04-F02-VIEW; LF-M04-06)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) tiêu đề giá giờ của khách sạn đang mở, sắp theo `Id` giảm dần, kèm giá trị hiện hành của tham số giá giờ.
2. Người dùng lọc theo Loại phòng, Nhóm nguồn khách, Hoạt động (Tất cả, Hoạt động, Không hoạt động), tìm theo `Name`, đổi trang / số dòng (20, 30, … 100) hoặc bấm tiêu đề cột: máy chủ lọc, sắp, đếm và trả trang mới kèm tổng số dòng khớp.

**Thêm tiêu đề** (M04-F02-ADD; LF-M04-07)
1. Bấm Thêm mới: hộp trống; công tắc Hoạt động tắt và khoá; phần mốc giờ chưa hiện (hoặc khoá).
2. Nhập `Name`, chọn Loại phòng và Nhóm nguồn khách (nhóm chưa có tiêu đề giá giờ đang bật ghi nhãn "(chưa có giá giờ)"); biểu tượng hợp lệ báo đủ hay thiếu; Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ cắt khoảng trắng đầu cuối `Name`, kiểm bắt buộc, độ dài, trùng `Name` trong khách sạn, loại phòng và nhóm cùng khách sạn; có lỗi thì hiện dưới đúng ô, giữ hộp, không ghi.
4. Hợp lệ: ghi tiêu đề với `IsActive` false (tiêu đề đang bật khác của cùng loại phòng và nhóm, nếu có, KHÔNG bị tắt), ghi nhật ký, đưa EV-22 vào hàng đợi; hộp giữ mở và chuyển sang chế độ sửa tại chỗ: Loại phòng và Nhóm khoá ngay, phần mốc giờ hiện; công tắc Hoạt động vẫn khoá cho tới khi có ít nhất một mốc.

**Sửa tiêu đề** (M04-F02-EDIT; LF-M04-07)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp; Loại phòng và Nhóm khoá; phần mốc giờ hiện.
2. Đổi `Name` và/hoặc công tắc Hoạt động rồi Lưu: kiểm như khi thêm, loại trừ chính tiêu đề.
3. Tắt Hoạt động: không điều kiện. Bật Hoạt động: chỉ khi tiêu đề có ít nhất một mốc; nếu cùng bộ ba (khách sạn, loại phòng, nhóm) còn tiêu đề đang bật khác thì hộp xác nhận nêu tên tiêu đề sẽ bị tắt, từ chối thì không ghi.
4. Ghi trong MỘT giao dịch: tắt tiêu đề đang bật khác (điền `UpdatedDate`, `UpdatedUser` của nó), cập nhật tiêu đề này, ghi nhật ký, EV-22; gặp xung đột đồng thời thì huỷ giao dịch và báo tải lại. Đóng hộp, nạp lại danh sách.

**Xoá tiêu đề** (M04-F02-DELETE; LF-M04-08)
1. Bấm Xoá trong hộp sửa: hệ thống đếm số mốc của tiêu đề; còn mốc thì chặn "Không thể xoá vì còn N mốc giờ", giữ nguyên.
2. Không còn mốc: hộp xác nhận; xác nhận thì máy chủ gọi hàm đếm DC-12; đếm lớn hơn 0 thì chặn, nêu bảng và số lượng; bằng 0 thì xoá thật, ghi nhật ký, EV-22, đóng hộp, nạp lại danh sách (tên dùng lại được). Từ chối thì không xoá.

**Mốc giờ** (M04-F02-ITEM_VIEW, -ITEM_ADD, -ITEM_EDIT, -ITEM_DELETE; LF-M04-09)
1. Trong hộp tiêu đề đã có `Id`, bảng mốc liệt kê các mốc sắp theo `Hour` tăng dần (cột `Hour`, giá Chủ nhật, Thứ hai … Thứ bảy), không phân trang; nút Tải lại nạp lại từ máy chủ. Dưới bảng luôn có ghi chú "Giá mới chỉ áp dụng cho lần ghi tiền sau lúc lưu; giao dịch đã ghi giữ nguyên"; tiêu đề đang bật thiếu mốc thì hiện dòng cảnh báo.
2. Thêm hoặc sửa mốc: nhập `Hour` và đủ bảy giá; Lưu khoá khi chưa hợp lệ. Máy chủ kiểm `Hour` hợp lệ và không trùng trong tiêu đề, bảy giá hợp lệ; giá bất thường thì hiện hộp "Vẫn lưu" / "Sửa lại". Hợp lệ thì ghi (mốc mang `IsNET` true), nhật ký, EV-22, bảng sắp lại theo `Hour`, tính lại cảnh báo thiếu mốc. Lỗi thì giữ chế độ nhập, không ghi. Huỷ: bỏ dòng mới hoặc nạp lại giá trị đã lưu.
3. Xoá mốc: hộp xác nhận; xác nhận thì máy chủ gọi DC-12 cho mốc rồi xoá thật, ghi nhật ký, EV-22; không bị chặn bởi giá (lần tra giá sau có thể trả `THIEU_MOC_GIO`).

**Tham số giá giờ** (M04-F02-SETTING_EDIT; LF-M04-11)
1. Khối tham số hiện giá trị hiện hành của Cách chọn mốc và Chuyển giá ngày sau N giờ (chưa có dòng tham số thì hiện mặc định: cách chọn 0, N trống).
2. Đổi giá trị rồi Lưu tham số: máy chủ kiểm giá trị; sai thì báo dưới ô, không ghi. Đúng thì tạo dòng nếu khách sạn chưa có, cập nhật nếu đã có, ghi nhật ký, EV-22; hiện giá trị mới và các cảnh báo mềm (không chặn): thiếu ô giá ngày khi N có giá trị, thiếu mốc nhỏ nhất khi cách chọn là 1.

**Tra giá giờ qua VW-08** (không có màn hình; LF-M04-01)
1. MOD-08 (tính tiền) và MOD-06 (tra thử có bảng giá giờ) gọi khung nhìn kèm số phút `Minutes`; MOD-04 trừ phút ân hạn, tính số giờ, chọn mốc theo tham số khách sạn, trả giá hoặc lý do thiếu, không ghi gì.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-04-02-1 | Mọi thao tác chỉ xử lý khách sạn đang mở: máy chủ đối chiếu `HotelId` của lệnh với `HotelId` của bản ghi (với mốc thì qua tiêu đề cha) và từ chối khi sai, kể cả gọi thẳng API; `HotelId` không đổi sau khi tạo. | BR-M04-001, A-10, INV-05 |
| R-04-02-2 | `RoomTypeId` và `PartnerGroupId` của tiêu đề cùng `HotelId` với tiêu đề; nhóm không tồn tại hoặc khác khách sạn thì từ chối lệnh hoặc lời gọi, không ghi và không trả giá. Ô chọn khi tạo chỉ hiện bản ghi của khách sạn đang mở và đang Sử dụng; giá đã lưu của loại phòng hoặc nhóm đã Ngừng sử dụng giữ nguyên và vẫn tra được. | BR-M04-002, BR-M04-077, INV-16, INV-37 |
| R-04-02-3 | MOD-04 chỉ đọc cột của `PartnerGroup` (`Id`, `Name`, trạng thái, `HotelId`) và KHÔNG xin cột nào của `Customer`. | BR-M04-083, D75 |
| R-04-02-4 | Giá theo ngày, giá theo giờ và phụ phí là ba bộ giá độc lập, mỗi bộ một bảng: ghi giá giờ KHÔNG làm đổi bộ kia. Khi thiếu giá KHÔNG được thay bằng giá của nhóm khác, loại phòng khác hay bộ giá khác (trừ ngoại lệ chuyển giá ngày của CF-18, R-04-02-37). | BR-M04-003, BR-M04-004 |
| R-04-02-5 | `Name` của tiêu đề bắt buộc, tối đa 200 ký tự sau khi cắt khoảng trắng đầu và cuối ("Bạn chưa nhập tên" khi trống kể cả toàn khoảng trắng; "Tên tối đa 200 ký tự"); tiêu đề không có `Code`. | BR-M04-027, BR-M04-090 |
| R-04-02-6 | `Name` duy nhất trong cùng `HotelId` và cùng bảng giá giờ, không phân biệt hoa thường sau khi bỏ khoảng trắng đầu cuối, tính cả tiêu đề đã tắt (chỉ mục duy nhất thường); trùng thì từ chối "Tên đã tồn tại" dưới ô `Name`; khi sửa loại trừ chính tiêu đề; tên của tiêu đề đã xoá thật được dùng lại. Chặt hơn mức hợp đồng (duy nhất theo bộ ba) nên được phép. | BR-M04-028, INV-10, A-60, OQ-M04-022 (đã đóng) |
| R-04-02-7 | `RoomTypeId` và `PartnerGroupId` bắt buộc chọn khi tạo tiêu đề (bản cũ lưu nhóm bằng 0, bản mới bắt buộc vì VW-08 tra theo nhóm). | BR-M04-029, OQ-M04-002 |
| R-04-02-8 | `RoomTypeId` và `PartnerGroupId` KHÔNG được sửa sau lần lưu đầu tiên của tiêu đề, kể cả ngay sau khi tạo mới trong cùng hộp: hộp chuyển sang chế độ sửa tại chỗ thì khoá hai ô ngay lúc đó; máy chủ từ chối lệnh sửa hai trường này. | BR-M04-030, OQ-M04-002 |
| R-04-02-9 | `IsActive` luôn false khi thêm: hộp Thêm mới hiện công tắc tắt và khoá; lệnh thêm mang `IsActive` true vẫn ghi false. Thêm tiêu đề cho cặp (loại phòng, nhóm) đang có tiêu đề bật KHÔNG làm cặp mất giá giờ: tiêu đề cũ giữ bật cho tới khi tiêu đề mới có mốc và được bật. | BR-M04-085, OQ-M04-023 (đã đóng) |
| R-04-02-10 | Chuyển `IsActive` từ false sang true chỉ được khi tiêu đề có ít nhất một mốc: giao diện khoá công tắc; máy chủ từ chối lệnh gửi thẳng với "Tiêu đề chưa có mốc giờ, hãy thêm ít nhất một mốc trước khi bật Hoạt động". Tắt `IsActive` không cần điều kiện. | BR-M04-085 |
| R-04-02-11 | Tại một thời điểm mỗi bộ ba (`HotelId`, `RoomTypeId`, `PartnerGroupId`) có tối đa MỘT tiêu đề giá giờ `IsActive` true, bảo đảm bằng chỉ mục duy nhất LỌC `IsActive` = 1 ở CSDL (ngoại lệ có chủ đích của quy ước "không lọc", A-60). Bật một tiêu đề thì trong cùng giao dịch tắt tiêu đề đang bật khác của bộ ba (điền `UpdatedDate`, `UpdatedUser` của tiêu đề bị tắt); giao diện hiện hộp xác nhận nêu tên tiêu đề sẽ bị tắt trước khi ghi, từ chối thì không ghi; máy chủ tự đối chiếu tiêu đề đang bật khi ghi, không dựa vào hộp xác nhận. | BR-M04-031, BR-M04-085, BR-M04-086, A-60 |
| R-04-02-12 | Hai người bật hai tiêu đề của cùng bộ ba cùng lúc: một giao dịch ghi thành công, giao dịch kia huỷ toàn bộ (không bật, không tắt tiêu đề nào, không nhật ký đổi trường, không EV-22) với "Tiêu đề đang bật của cặp loại phòng và nhóm nguồn khách này vừa đổi, hãy tải lại danh sách và thử lại". | BR-M04-086 |
| R-04-02-13 | Tiêu đề `IsActive` false KHÔNG tham gia tra giá của VW-08 và các mốc của nó được giữ nguyên; tắt `IsActive` là cách ngừng dùng một tiêu đề khi chưa xoá được. | BR-M04-032 |
| R-04-02-14 | `Hour` của mốc bắt buộc, số nguyên từ 0 đến 24 (CHECK ở CSDL); `Hour` 0 hợp lệ (mốc phí tối thiểu, hoặc giá 0 trong thời gian ân hạn). Sai thì lỗi "Số giờ phải là số nguyên từ 0 đến 24". | BR-M04-033, BR-M04-090, OQ-M04-014 (đã đóng) |
| R-04-02-15 | `Hour` KHÔNG được trùng trong cùng một tiêu đề (chỉ mục duy nhất theo tiêu đề và `Hour`); trùng thì từ chối "Mốc giờ đã tồn tại" ở dòng đang lưu; khi sửa loại trừ chính mốc; mốc đã xoá được dùng lại. | BR-M04-034 |
| R-04-02-16 | Mỗi mốc PHẢI có đủ bảy giá `PriceMonday` … `PriceSunday`, mỗi giá bắt buộc riêng; không có ô nhập một giá áp cho cả bảy thứ. | BR-M04-035 |
| R-04-02-17 | Mọi giá là số nguyên đồng VND từ 0 đến 9999999999999, kiểu `decimal(15,2)` kèm CHECK nguyên đồng ở CSDL; giá âm, thập phân, không phải số hoặc quá trần bị từ chối ở giao diện lẫn máy chủ, lỗi dưới ô "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999". Giá 0 lưu được kèm cảnh báo mềm "Giá bằng 0". | BR-M04-005, BR-M04-090, DC-11, A-68, Q-60, OQ-M04-001 |
| R-04-02-18 | Cảnh báo giá bất thường của mốc là cảnh báo mềm, KHÔNG chặn ở máy chủ: (a) một giá lớn hơn 50,000,000 (đúng 50,000,000 không cảnh báo; hằng cố định của đợt 1); (c) giá của một thứ trong mốc có `Hour` lớn hơn thấp hơn giá cùng thứ của mốc có `Hour` nhỏ hơn trong cùng tiêu đề. Bấm Lưu thì hộp xác nhận nêu từng thứ lệch, (mốc nào, thứ nào, hai giá nào), liệt kê tối đa 15 dòng, còn nữa thì thêm một dòng cuối nêu số chỗ lệch chưa liệt kê; kèm hai nút "Vẫn lưu" và "Sửa lại"; "Vẫn lưu" thì ghi, "Sửa lại" thì không ghi. Không cảnh báo mốc giờ cao hơn giá ngày. | BR-M04-091, OQ-M04-021; số dòng tối đa: dev chốt 2026-11-28 |
| R-04-02-19 | Mọi lần hệ thống ghi một mốc (thêm mốc, sửa `Hour` hay bất kỳ giá nào) đặt `IsNET` true (giá luôn NET, đã gồm thuế phí); không có ô nhập hay nhãn cờ. Mốc nạp từ nguồn ngoài mà cột trống giữ nguyên, thành true khi mốc được ghi lại; VW-08 trả `IsNET` của mốc đã chọn. | BR-M04-078, D66, D67 |
| R-04-02-20 | Bảng mốc không có `HotelId`, không có bốn cột kiểm toán và không có `Status`: khách sạn của mốc là khách sạn của tiêu đề cha; mọi lệnh và truy vấn đọc, ghi mốc (kể cả đọc theo mã tiêu đề hay theo mã mốc) PHẢI nối qua tiêu đề cha và kiểm tiêu đề cha thuộc khách sạn đang mở; mã tiêu đề cha của khách sạn khác, hoặc mã mốc không thuộc tiêu đề cha đã nêu, coi như không tìm thấy. Dấu vết sửa mốc nằm ở nhật ký của lõi. | BR-M04-038, INV-05, OQ-M04-009 |
| R-04-02-21 | Xoá tiêu đề chỉ được khi không còn mốc giờ; còn mốc thì chặn "Không thể xoá vì còn N mốc giờ" (N là số đếm được), giữ nguyên tiêu đề; xoá thì PHẢI có hộp xác nhận. Muốn bỏ tiêu đề còn mốc thì xoá hết mốc rồi xoá lại, hoặc tắt `Hoạt động`. | BR-M04-036, OQ-M04-007 |
| R-04-02-22 | Trước mỗi lần xoá thật (tiêu đề, mốc) máy chủ gọi hàm đếm tham chiếu DC-12 cho bản ghi sắp xoá; đếm lớn hơn 0 thì chặn, báo "Không thể xoá vì còn N bản ghi tham chiếu" kèm bảng và số lượng, không xoá. Kiểm số mốc con (R-04-02-21) chạy trước và chặt hơn. Ở giai đoạn 1 chưa bảng nào khai khoá ngoại tới hai bảng này nên đếm luôn bằng 0. | BR-M04-072, DC-12, INV-10 |
| R-04-02-23 | Xoá mốc giờ không bị chặn bởi giá và PHẢI có hộp xác nhận; giá giờ không có bản chốt sẵn nên xoá mốc chỉ làm lần tra giá sau có thể trả `THIEU_MOC_GIO`, giao dịch đã ghi không đổi. | BR-M04-037 |
| R-04-02-24 | Danh sách tiêu đề phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14): mặc định 50 dòng, chọn 20, 30, 40, 50, 60, 70, 80, 90 hoặc 100 (tối đa 100), kèm tổng số tiêu đề khớp bộ lọc, KHÔNG có truy vấn trả toàn bộ; thứ tự mặc định `Id` giảm dần; bộ lọc gồm Loại phòng, Nhóm nguồn khách, Hoạt động (Tất cả, Hoạt động, Không hoạt động) và tìm theo `Name`. | BR-M04-070, LF-M04-06, DC-14 |
| R-04-02-25 | Tìm theo `Name`: chuỗi được cắt khoảng trắng đầu cuối, so không phân biệt hoa thường và không phân biệt dấu tiếng Việt, ký tự đặc biệt là ký tự thường (không có ký tự đại diện); chuỗi trống sau khi cắt là không lọc. | BR-M04-070, LF-M04-06 |
| R-04-02-26 | Bảng mốc của một tiêu đề không phân trang vì tối đa 25 mốc (`Hour` 0 đến 24, không trùng), sắp theo `Hour` tăng dần; cột `Hour`, giá Chủ nhật, Thứ hai, Thứ ba, Thứ tư, Thứ năm, Thứ sáu, Thứ bảy; dưới bảng luôn có ghi chú "Giá mới chỉ áp dụng cho lần ghi tiền sau lúc lưu; giao dịch đã ghi giữ nguyên". | BR-M04-070, BR-M04-006 |
| R-04-02-27 | Giá giờ không có hiệu lực theo khoảng thời gian: tiêu đề và mốc không có ngày bắt đầu hay kết thúc; sửa giá là ghi đè lên giá hiện hành, giá cũ chỉ còn trong nhật ký; giá được tra theo bảng hiện hành tại lúc ghi tiền. Sửa hoặc xoá giá KHÔNG đổi giao dịch đã ghi. | BR-M04-007, BR-M04-006, OQ-M04-005 |
| R-04-02-28 | Cảnh báo thiếu mốc là cảnh báo mềm, KHÔNG chặn lưu: (a) bảng mốc của tiêu đề đang bật hiện cảnh báo khi chưa có mốc nào ("Tiêu đề này chưa có mốc giờ: thuê giờ của [loại phòng], [nhóm nguồn khách] sẽ bị chặn cho tới khi thêm mốc") hoặc khi cách chọn là 1 và mốc `Hour` nhỏ nhất lớn hơn 1 ("Chưa có giá cho số giờ tính từ 1 đến [mốc nhỏ nhất trừ 1]: thuê giờ ở khoảng này sẽ bị chặn"); cách chọn 0 không có khoảng trống; tiêu đề tắt không hiện cảnh báo; tính lại lúc mở hộp và sau mỗi lần thêm, sửa, xoá mốc, bật hoặc tắt tiêu đề. | BR-M04-080 |
| R-04-02-29 | Trong ô chọn Nhóm nguồn khách của bộ lọc và của hộp thêm tiêu đề, mỗi nhóm đang Sử dụng chưa có tiêu đề giá giờ đang bật nào (mọi loại phòng) hiện nhãn "(chưa có giá giờ)" sau tên nhóm; tính lại lúc mở chức năng và sau mỗi lần ghi tiêu đề; không chặn. | BR-M04-080, XF-01 |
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
| R-04-02-41 | Mỗi lần ghi thành công làm đổi dữ liệu giá (thêm, sửa, xoá tiêu đề; thêm, sửa, xoá mốc; sửa tham số giá giờ) phát sự kiện EV-22 vào hàng đợi trong CÙNG giao dịch (không đồng bộ), mang `PriceSet` Hour cùng loại phòng và nhóm nguồn khách của tiêu đề (sửa tham số: loại phòng và nhóm để trống, nghĩa là mọi cặp của khách sạn); khoảng ngày để trống. Ghi lỗi thì không phát. Phát qua outbox của lõi [chờ A-55]. | BR-M04-008, EV-22, A-55 |
| R-04-02-42 | Mỗi lần ghi làm đổi dữ liệu giá ghi nhật ký đổi giá trị vào `adm.Log` của lõi, MỘT dòng cho mỗi trường nghiệp vụ đổi: tiêu đề (`RoomTypeId`, `PartnerGroupId`, `Name`, `IsActive`), mốc (`Hour`, bảy giá, `IsNET`), tham số (`HourTierMode`, `HourToDayAfterHours`); `Action` mang "trường: cũ → mới", `DepartmentId` là khách sạn (mốc lấy khách sạn của tiêu đề cha). Thêm: giá trị cũ trống; xoá: giá trị mới trống; tiêu đề bị tự tắt khi bật tiêu đề khác ghi `IsActive` từ true sang false; không đổi giá trị hoặc ghi lỗi thì không có dòng nào. | BR-M04-057, INV-21, A-67 |
| R-04-02-43 | Mỗi thao tác thêm, sửa, xoá, sửa tham số sinh nhật ký thao tác do lõi ghi. Mọi hành động ghi có mã nhạy cảm riêng (`M04-F02-ADD`, `-EDIT`, `-DELETE`, `-ITEM_ADD`, `-ITEM_EDIT`, `-ITEM_DELETE`, `-SETTING_EDIT` kế thừa quyền của EDIT), không đòi lý do. | BR-M04-009, BR-M04-058, CR-13 |
| R-04-02-44 | Bốn cột kiểm toán của tiêu đề và của tham số: `CreatedDate`, `CreatedUser` tự điền khi tạo; `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu rồi tự điền ở mỗi lần sửa; dữ liệu nạp ghi `CreatedUser` = 0. Bảng mốc không có bốn cột này. | 05_du-lieu (AUD4), A-59, OQ-M04-009 |
| R-04-02-45 | Giai đoạn 1 KHÔNG có `RatePlanId`, số đêm tối thiểu, ngừng bán hay mã tiền tệ và KHÔNG đăng ký kiểm tra vào GATE-01. MOD-04 không chặn việc khách sạn thiếu bảng giá giờ: việc chặn thuộc nơi dùng giá (GAP-02). Không có dữ liệu khởi tạo cho ba bảng giá giờ. | BR-M04-016, BR-M04-010, A-68 |
| R-04-02-46 | Đặt **Ngừng hoạt động** hàng loạt: chọn nhiều tiêu đề trên danh sách; mỗi dòng áp đúng quy tắc tắt của thao tác đơn (R-04-02-10: không điều kiện), dòng đã tắt tính là không đổi; dòng đổi ghi nhật ký đổi giá trị (R-04-02-42) và phát EV-22 (R-04-02-41); dòng lỗi không làm hỏng dòng khác, kết quả báo từng dòng. KHÔNG có "bật" hàng loạt vì mỗi lần bật phải xác nhận tiêu đề sẽ bị tắt (R-04-02-11). Quyền như sửa. | dev chốt 2026-11-27 (A-98) |
| R-04-02-47 | **Xoá** hàng loạt: PHẢI có hộp xác nhận; mỗi dòng áp R-04-02-21 (còn mốc thì từ chối "Không thể xoá vì còn N mốc giờ") và R-04-02-22 (DC-12), đếm và xoá trong CÙNG giao dịch của dòng đó; dòng xoá được ghi nhật ký và phát EV-22; kết quả báo từng dòng. Quyền như xoá. | dev chốt 2026-11-27 (A-98) |
| R-04-02-48 | Khi sửa tiêu đề, ô `Name` mà người dùng CHƯA sửa trong hộp luôn lấy giá trị đang lưu mới nhất: giao diện dùng bản vừa đọc lại trước khi ghi (cùng lần đọc để đối chiếu `IsActive` của R-04-02-11) và bản nạp lại sau mỗi lần thêm, sửa, xoá mốc; ô chưa sửa thì hiện và gửi tên vừa đọc (không ghi đè tên người khác vừa đổi bằng tên lúc mở hộp). Ô người dùng đã sửa giữ chữ của người dùng. Đọc lại không được thì không ghi. Quy tắc ở giao diện, giống cách xử lý công tắc Hoạt động; máy chủ không so phiên bản bản ghi. | dev chốt 2026-11-28 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Name` rỗng (kể cả toàn khoảng trắng) hoặc quá 200 ký tự | REQUIRED / LENGTH | "Bạn chưa nhập tên" / "Tên tối đa 200 ký tự" dưới ô, không ghi |
| Trùng `Name` trong khách sạn | DUPLICATE | "Tên đã tồn tại" dưới ô `Name`, không ghi |
| Thiếu loại phòng hoặc nhóm khi thêm | REQUIRED | Báo thiếu dưới ô [AI đề xuất câu chữ] |
| Loại phòng hoặc nhóm không tồn tại hoặc khác khách sạn | REF_INVALID | Từ chối cả lệnh hoặc cả lời gọi, không ghi, không trả giá [AI đề xuất tên mã] |
| `HotelId` của lệnh khác khách sạn của bản ghi (kể cả mốc qua tiêu đề cha) | HOTEL_MISMATCH | Từ chối ở máy chủ; mốc không thuộc tiêu đề cha coi như không tìm thấy [AI đề xuất tên mã] |
| Sửa `RoomTypeId` hoặc `PartnerGroupId` sau lần lưu đầu | IMMUTABLE_FIELD | Máy chủ từ chối [AI đề xuất tên mã]; giao diện đã khoá hai ô |
| Bật `Hoạt động` khi chưa có mốc | NO_ITEMS | "Tiêu đề chưa có mốc giờ, hãy thêm ít nhất một mốc trước khi bật Hoạt động" |
| Xung đột bật tiêu đề của cùng bộ ba | ACTIVE_CONFLICT | "Tiêu đề đang bật của cặp loại phòng và nhóm nguồn khách này vừa đổi, hãy tải lại danh sách và thử lại"; huỷ cả giao dịch |
| `Hour` ngoài 0 đến 24 hoặc không nguyên | HOUR_INVALID | "Số giờ phải là số nguyên từ 0 đến 24" |
| `Hour` trùng trong tiêu đề | DUPLICATE_ITEM | "Mốc giờ đã tồn tại" ở dòng đang lưu |
| Giá âm, thập phân, không phải số hoặc quá trần; thiếu một trong bảy giá | PRICE_INVALID | "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999" dưới ô giá; thiếu giá báo thiếu dưới ô [AI đề xuất câu chữ] |
| `HourTierMode` ngoài 0 và 1 | TIER_MODE_INVALID | "Cách chọn mốc không hợp lệ" |
| `HourToDayAfterHours` ngoài 1 đến 24 hoặc không nguyên | TO_DAY_HOURS_INVALID | "Số giờ chuyển giá ngày phải là số nguyên từ 1 đến 24" |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Xoá tiêu đề còn mốc | HAS_ITEMS | "Không thể xoá vì còn N mốc giờ" |
| Xoá tiêu đề hoặc mốc còn bị tham chiếu | IN_USE | "Không thể xoá vì còn N bản ghi tham chiếu" kèm bảng và số lượng |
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
| `TicketPriceForHour` | INSERT | `HotelId`, `PartnerGroupId`, `RoomTypeId`, `Name`, `IsActive` (luôn false), `CreatedDate`, `CreatedUser` |
| `TicketPriceForHour` | UPDATE | `Name`, `IsActive`, `UpdatedDate`, `UpdatedUser` (kể cả tiêu đề đang bật khác bị tắt cùng giao dịch); không đổi `HotelId`, `RoomTypeId`, `PartnerGroupId` |
| `TicketPriceForHour` | DELETE | một dòng theo `Id`, chỉ khi không còn mốc và DC-12 đếm bằng 0 |
| `TicketPriceForHourItem` | SELECT | `Id`, `TicketPriceForHourId`, `Hour`, `PriceMonday` … `PriceSunday`, `IsNET` (nối qua tiêu đề cha để lọc khách sạn) |
| `TicketPriceForHourItem` | SELECT COUNT | `TicketPriceForHourId` — số mốc của tiêu đề (chặn xoá tiêu đề, điều kiện bật `Hoạt động`) |
| `TicketPriceForHourItem` | INSERT | `TicketPriceForHourId`, `Hour`, `PriceMonday` … `PriceSunday`, `IsNET` (true) |
| `TicketPriceForHourItem` | UPDATE | `Hour`, `PriceMonday` … `PriceSunday`, `IsNET` (true); không đổi `TicketPriceForHourId`; bảng không có cột kiểm toán |
| `TicketPriceForHourItem` | DELETE | một dòng theo `Id` sau DC-12 |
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
[dev duyệt 2026-11-21] (sửa 2026-11-27: M1 thêm ô chọn dòng và hai hành động hàng loạt theo R-04-02-46, R-04-02-47; không Xuất / Nhập Excel — A-98) (sửa 2026-11-28, dev chốt «theo đề xuất»: M1 không có `Xoá` ở menu dòng; hộp xác nhận xoá dùng của khung lõi; M5 tối đa 15 dòng; ô số giờ của M8 là ô chữ có kiểm; ô Tên chưa sửa theo giá trị mới nhất) (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: (a) nhãn, ô, nút và thông điệp lấy từ bảng Trường dữ liệu, Hành động và quy tắc của SRS (`04_F02_gia-theo-gio`, `01_quy-tac-chung`); (b) loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `master-detail-dialog`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `master-detail-dialog.md`, `form-dialog.md`, `confirm.md`); (c) luồng và quy tắc lấy từ chính chức năng. **SRS chỉ mô tả bằng chữ (nút, cột, ô, thông điệp), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Ba điểm khung FE chưa có tiền lệ được nêu ở bảng điểm cần quyết: sửa tại chỗ trên dòng mốc (UI-04-02-4), bảng con không phân trang (UI-04-02-5), khối tham số luôn hiện cạnh danh sách (UI-04-02-6); `master-detail-dialog` chưa có mẫu biên dịch sống (UI-04-02-3); mọi điểm "chưa kiểm" là chưa thử qua gate.

**Màn và luồng.** M1 Danh sách tiêu đề giá giờ (`list`). Từ M1: **Thêm mới**, hoặc bấm đúp / `Sửa` trên dòng → M2 Hộp tiêu đề giá giờ (`master-detail-dialog`, `dialog-xl`, dùng chung thêm và sửa; sau Lưu lần đầu hộp giữ mở ở chế độ sửa). Từ M2: **Thêm mốc** hoặc `Sửa` trên dòng mốc → M3 Hộp mốc giờ (`form-dialog`, `dialog-lg`); giá bất thường → M5 Xác nhận giá bất thường (`confirm`); bật tiêu đề khi có tiêu đề bật khác → M4 Xác nhận bật tiêu đề (`confirm`); `Xoá` mốc → M6 (`confirm`, sm); `Xoá` tiêu đề → M7 (`confirm`, sm). Từ M1: **Tham số giá giờ** → M8 Hộp tham số giá giờ (`form-dialog`, `dialog-md`) → sau Lưu có cảnh báo mềm → M9 Cảnh báo (`confirm` thông báo). Nút **Lịch sử** mở nhật ký thao tác của lõi. Không có màn xem riêng (D11): bản ghi 4 trường, sửa là thao tác chính nên hộp M2 gộp xem và sửa.

**M1 — Danh sách tiêu đề giá giờ.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Tham số giá giờ`, `Lịch sử`, trợ giúp; dưới tiêu đề một dải chỉ đọc "Cách chọn mốc: [mốc nhỏ nhất không nhỏ hơn số giờ tính | mốc lớn nhất không vượt quá số giờ tính] · Chuyển giá ngày: [sau N giờ vượt mốc cao nhất | không chuyển]". Hàng chip: *Tất cả · Sử dụng · Không sử dụng* theo cột Hoạt động (kèm số đếm; nhãn chip theo khung, xem UI-04-02-2). Lưới (≤ 8 cột hiện mặc định): STT · Hoạt động (cột bool, nhãn "Hoạt động" / "Ngừng") · Tên · Loại phòng · Nhóm nguồn khách · Ngày tạo · Ngày sửa; `Id`, người tạo, người sửa ẩn mặc định (bật ở Cấu hình cột). Hàng tìm ở tiêu đề cột: Tên (chữ), Loại phòng (chọn), Nhóm nguồn khách (chọn), Hoạt động; sắp mặc định `Id` giảm dần; phân trang 50 dòng (chọn 20 … 100). Cột tác vụ: `Sửa`; menu ⋮: `Lịch sử`. Menu dòng KHÔNG có `Xoá` (đã có `Xoá` hàng loạt); xoá một tiêu đề bằng nút `Xoá` ở chân hộp M2. Rỗng chưa có dữ liệu: "Chưa có bảng giá giờ" + nút "Thêm tiêu đề"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại". Ô chọn dòng + menu hành động hàng loạt: `Ngừng hoạt động` và `Xoá` (cuối, đỏ, hộp xác nhận); kết quả từng dòng; không có `Bật` hàng loạt (R-04-02-46, R-04-02-47).

**M2 — Hộp tiêu đề giá giờ (`master-detail-dialog`, `dialog-xl`).** Đầu hộp: tiêu đề "Thêm tiêu đề giá giờ" / "Sửa tiêu đề giá giờ", nút `Lịch sử` khi sửa. *Phần cha* (2 cột): Tên* (chữ, ≤ 200), Loại phòng* (ô chọn, khoá khi đã lưu), Nhóm nguồn khách* (ô chọn, khoá khi đã lưu; nhóm chưa có tiêu đề bật ghi "(chưa có giá giờ)"), Hoạt động (công tắc; tắt và khoá khi thêm và khi chưa có mốc, ghi chú "Chỉ bật được khi có ít nhất một mốc giờ"). *Khối "Mốc giờ"* (lưới con, `child-grid`): khi chưa lưu tiêu đề thì khoá thật kèm câu "Lưu tiêu đề trước để thêm mốc giờ"; khi đã lưu: nút `Thêm mốc` (cỡ nhỏ), `Tải lại` (biểu tượng); cột Giờ · Chủ nhật · Thứ hai · Thứ ba · Thứ tư · Thứ năm · Thứ sáu · Thứ bảy + cột tác vụ (`Sửa`, `Xoá`); sắp `Hour` tăng dần; giá có phân tách nghìn; dưới bảng ghi chú "Giá mới chỉ áp dụng cho lần ghi tiền sau lúc lưu; giao dịch đã ghi giữ nguyên" và, khi tiêu đề đang bật thiếu mốc, dải cảnh báo của R-04-02-28. Mỗi thao tác mốc lưu ngay (thông báo riêng), không cần bấm Lưu của hộp. Nút chân hộp: `Lưu` (chính; chỉ lưu phần cha; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng`, `Xoá` (chỉ khi sửa; đỏ), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô. Ô Tên chưa sửa theo giá trị mới nhất sau mỗi thao tác mốc và khi Lưu; ô đã sửa giữ chữ người dùng (R-04-02-48).

**M3 — Hộp mốc giờ (`dialog-lg`).** Tiêu đề "Thêm mốc giờ" / "Sửa mốc giờ". Nhóm "Mốc": Giờ* (số nguyên 0 đến 24). Nhóm "Giá theo thứ trong tuần" (bảy ô số, theo thứ tự cột của bảng): Chủ nhật*, Thứ hai*, Thứ ba*, Thứ tư*, Thứ năm*, Thứ sáu*, Thứ bảy* (số nguyên đồng 0 đến 9,999,999,999,999). Nút `Lưu` (chính; khoá khi chưa hợp lệ), `Đóng`. "Mốc giờ đã tồn tại" hiện dưới ô Giờ. Giá bất thường: mở M5 trước khi ghi.

**M4 – M9 (hộp xác nhận và cảnh báo).** M4 (`confirm`, md): "Bật tiêu đề [Tên]?", câu "Tiêu đề đang bật [Tên khác] của cùng loại phòng và nhóm nguồn khách sẽ bị tắt", nút `Bật` / `Huỷ`. M5 (`confirm`, md): "Giá của mốc có vẻ bất thường", danh sách từng thứ lệch (mốc nào, thứ nào, hai giá nào) hoặc "Giá lớn hơn 50,000,000", liệt kê tối đa 15 dòng rồi một dòng "… còn [n] chỗ lệch khác", nút `Vẫn lưu` / `Sửa lại`. M6 (`confirm`, sm): "Xoá mốc [Giờ] giờ?", câu "Lần tra giá giờ sau có thể báo thiếu mốc; giao dịch đã ghi không đổi", nút `Xoá` / `Huỷ`. M7 (`confirm`, sm) dùng hộp xác nhận chuẩn ở chân hộp của khung lõi: không có tiêu đề riêng, một câu "Xoá tiêu đề '[Tên]'? Tiêu đề không còn mốc nào; tên dùng lại được.", nút `Đồng ý` / `Không`; còn mốc thì không mở hộp mà báo "Không thể xoá vì còn N mốc giờ". M8 (`dialog-md`, `form-dialog`): ô Cách chọn mốc* (hai lựa chọn có mô tả: "Mốc nhỏ nhất không nhỏ hơn số giờ tính (mặc định)" · "Mốc lớn nhất không vượt quá số giờ tính"), ô Chuyển giá ngày sau N giờ vượt mốc cao nhất (ô chữ có kiểm: chỉ nhận số nguyên 1 đến 24, giá trị khác bị từ chối dưới ô theo R-04-02-31 và khoá nút Lưu; trống thì không chuyển; ghi chú "Áp cho giá giờ, không áp cho phụ phí"), nút `Lưu tham số` (chính; khoá khi chưa đổi, chưa hợp lệ hoặc đang xử lý), `Đóng`; có hiệu lực từ lần tra giá sau. M9 (`confirm` thông báo, md, chỉ nút `Đóng`): "Đã lưu tham số. Lưu ý:" kèm các cảnh báo mềm của R-04-02-33.

**Hình phác (M1 / M2).**
```
 M1  Giá theo giờ                          [Thêm mới] [Tham số giá giờ] [Lịch sử]
 Cách chọn mốc: nhỏ nhất không nhỏ hơn số giờ tính · Chuyển giá ngày: sau 3 giờ vượt mốc cao nhất
 Tất cả | Sử dụng | Không sử dụng
 STT Hoạt động Tên                    Loại phòng Nhóm nguồn khách Ngày tạo   Ngày sửa
  1  Hoạt động Giờ Deluxe Khách lẻ     Deluxe     Khách lẻ        20/11/2026 —

 M2 (xl)  Sửa tiêu đề giá giờ                                      [Lịch sử]
 Tên*  [ Giờ Deluxe Khách lẻ ]  Hoạt động (●)
 Loại phòng* [ Deluxe (khoá) ]  Nhóm nguồn khách* [ Khách lẻ (khoá) ]
 -- Mốc giờ --                                      [+ Thêm mốc] [Tải lại]
 Giờ  CN      T2      T3      T4      T5      T6      T7
  1   120,000 100,000 100,000 100,000 100,000 120,000 150,000   [Sửa][Xoá]
  2   180,000 150,000 150,000 150,000 150,000 180,000 220,000   [Sửa][Xoá]
 Giá mới chỉ áp dụng cho lần ghi tiền sau lúc lưu; giao dịch đã ghi giữ nguyên
                                                [Xoá] [Đóng] [Lưu]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-04-02-1 | Tìm ở **tiêu đề cột** (Tên, Loại phòng, Nhóm nguồn khách, Hoạt động), thay hàng lọc riêng + nút `Tìm kiếm` của SRS (điểm chung C1, luật L4); mọi lọc chạy ở máy chủ | Thêm hàng lọc và ô "Tìm kiếm" chung: trái luật L4, cần ngoại lệ có tên |
| UI-04-02-2 | Hoạt động hiện bằng cột bool (nhãn "Hoạt động" / "Ngừng") và hàng chip theo khung (nhãn chung "Sử dụng" / "Không sử dụng"), thay "Tất cả, Hoạt động, Không hoạt động" của SRS | Đặt nhãn chip đúng chữ SRS: cần khoá nhãn riêng ngoài khoá chung của khung (chưa kiểm) |
| UI-04-02-3 | M2 là `master-detail-dialog` `dialog-xl` làm theo hai bước (lưu cha rồi thêm con bằng API con, con `disabled` khi chưa có `Id`), khớp luồng SRS "lưu rồi hộp giữ mở chuyển sang chế độ sửa". Khung này chưa có mẫu biên dịch sống (chưa kiểm) | Tách mốc thành hộp riêng mở từ menu ⋮ của dòng: M2 chỉ còn `form-dialog` `dialog-md`, nhưng lệch SRS "mốc ngay trong hộp tiêu đề" |
| UI-04-02-4 | Thêm và sửa mốc bằng hộp con `form-dialog` `dialog-lg` (M3), thay "dòng mới chèn lên đầu bảng ở chế độ nhập, không mở hộp riêng" của SRS: khung FE không có kiểu sửa tại chỗ trên dòng (bảng con chỉ có thêm, sửa, xoá qua hộp) | Dựng điều khiển sửa tại chỗ cho dòng bảng con: cần ngoại lệ có tên, chưa kiểm khả thi |
| UI-04-02-5 | Bảng mốc dùng `child-grid` chuẩn của khung (luôn lấy qua tìm kiếm phân trang ở máy chủ, R88 v2), cỡ trang 50 lớn hơn tối đa 25 mốc nên chỉ một trang và không vẽ bộ phân trang khi một trang (chưa kiểm); SRS nói bảng mốc không phân trang | Bảng chỉ đọc `g-simple-table` không phân trang: khung đã thu hẹp, không cho bảng con 1-N CRUD |
| UI-04-02-6 | Tham số giá giờ mở bằng nút `Tham số giá giờ` ở đầu M1 thành hộp `form-dialog` `dialog-md`, kèm dải tóm tắt chỉ đọc dưới tiêu đề; thay "khối luôn hiện cùng danh sách" của SRS vì khung `list` không có khối form cùng trang | Khối form luôn hiện phía trên lưới (thẻ có tiêu đề, nút `Lưu tham số` riêng): chưa có tiền lệ trộn `list` với khối form, cần ngoại lệ |
| UI-04-02-7 | Công tắc Hoạt động khoá (tắt) khi thêm và khi tiêu đề chưa có mốc, kèm ghi chú; bật mà có tiêu đề bật khác thì hiện M4 trước khi ghi | Không khoá, để máy chủ từ chối ("Tiêu đề chưa có mốc giờ…"): người dùng thấy lỗi sau khi bấm |
| UI-04-02-8 | Cảnh báo thiếu mốc là dải cảnh báo (`g-note` cảnh báo) trên bảng mốc, tính lại sau mỗi thao tác mốc; nhãn "(chưa có giá giờ)" nằm trong ô chọn nhóm (nhãn động trong danh sách chọn, chưa kiểm) | Chỉ dải cảnh báo, bỏ nhãn trong ô chọn: mất gợi ý trước khi tạo tiêu đề |
| UI-04-02-9 | Cột giá của bảng mốc theo thứ tự SRS: Chủ nhật, Thứ hai … Thứ bảy; ô nhập ở M3 cùng thứ tự | Đổi sang Thứ hai … Chủ nhật (tuần bắt đầu Thứ hai ở Việt Nam): lệch SRS, đổi thứ tự cột và ô |
| UI-04-02-10 | Không có Xuất / Nhập Excel (SRS không đòi; điểm chung C3), có nút `Lịch sử` | Thêm `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export` |
| UI-04-02-11 | M1 là một mục menu riêng "Giá theo giờ" trong nhóm "Bảng giá" của khách sạn đang mở (khách sạn lấy từ ngữ cảnh A-10, thay "chọn khách sạn khi vào chức năng" của SRS D13) | Gom ba chức năng bảng giá thành một trang ba tab; vị trí menu do dev chốt |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), gồm mười một điểm ở bảng trên.
- Đã chốt 2026-11-28 (dev «theo đề xuất»), không còn mở: (a) GIỮ máy chủ không chặn thêm tiêu đề cho loại phòng hoặc nhóm đã Ngừng sử dụng, chỉ ô chọn ẩn chúng (R-04-02-2); (b) chấp nhận các điểm khác bản giao diện duyệt 2026-11-21: M1 không có `Xoá` ở menu dòng, hộp xác nhận xoá (đơn và hàng loạt, kèm bảng kết quả) dùng của khung lõi, M5 liệt kê tối đa 15 dòng, ô số giờ chuyển giá ngày là ô chữ có kiểm.
- OQ-M04-001 (SRS, khoảng giá hợp lệ): đang dùng số nguyên đồng 0 đến 9999999999999, giá 0 hợp lệ kèm cảnh báo mềm, CHECK ở `TicketPriceForHourItem`; còn mở nên F-04-02 là `de-xuat`.
- OQ-M04-002 (SRS, tiêu đề gắn với nhóm nguồn khách thế nào): đang dùng nhóm bắt buộc khi tạo, khoá cùng loại phòng sau lần lưu đầu, tối đa một tiêu đề đang bật mỗi bộ ba (chỉ mục duy nhất lọc `IsActive` = 1), bật thì tự tắt tiêu đề đang bật khác sau hộp xác nhận.
- OQ-M04-004 (SRS, thứ trong tuần khi thuê giờ vắt qua nửa đêm): đang dùng ngày hệ thống lúc ghi tiền do MOD-08 truyền vào.
- OQ-M04-005 (SRS, hiệu lực theo khoảng thời gian): đang dùng "không có hiệu lực theo thời gian", sửa là ghi đè.
- OQ-M04-007 (SRS, xoá tiêu đề còn mốc): đang dùng chặn "Không thể xoá vì còn N mốc giờ".
- OQ-M04-009 (SRS, bảng mốc có audit và `HotelId` không): đang dùng theo từ điển dữ liệu, không có cả hai; khách sạn lấy qua tiêu đề cha, dấu vết sửa ở nhật ký của lõi (khớp `TicketPriceForHourItem.sql`).
- OQ-M04-019 (SRS, số giờ tính 0 trong thời gian ân hạn): đang dùng chọn mốc `Hour` nhỏ nhất; muốn miễn phí thì thêm mốc `Hour` 0 giá 0; chờ người dùng (ND-2).
- OQ-M04-021 (SRS, ngưỡng cảnh báo giá bất thường): đang dùng hằng 50,000,000 cố định ở đợt 1.
- Nhật ký đổi giá trị: SRS ghi `AuditLog` nhưng PMS không có bảng đó; theo A-67 mỗi trường đổi là một dòng `adm.Log` (mốc lấy `DepartmentId` của tiêu đề cha).
- Tìm `Name` không phân biệt dấu (BR-M04-070) trong khi CSDL dùng collation không phân biệt hoa thường nhưng phân biệt dấu (A-60): máy chủ phải ép so sánh không dấu khi tìm [AI đề xuất]; chỉ mục duy nhất của `Name` vẫn theo collation CSDL.
- Chữ các câu thiếu giá khi thêm tiêu đề và thứ tự cột hộp M3 không có ở SRS là [AI đề xuất].
- Chốt 2026-11-27 (A-98): EV-22 phát qua cổng sự kiện trong tiến trình của PMS (H3) tới khi lõi có outbox (A-55); chưa có bên nhận.
- Chốt 2026-11-27 (A-98): VW-08 phần giá giờ là dịch vụ tra giá NỘI BỘ của module, không API, không màn; gộp một cửa khi làm module đặt phòng (#28) và folio (#31).
