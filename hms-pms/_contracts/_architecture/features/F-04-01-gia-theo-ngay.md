---
id: F-04-01
name: Giá theo ngày
module: RatePlan
module_no: 4
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-04_bang-gia/04_F01_gia-theo-ngay.md, doc/modules/MOD-04_bang-gia/01_quy-tac-chung.md, doc/modules/MOD-04_bang-gia/05_du-lieu.md, doc/modules/MOD-04_bang-gia/08_diem-mo.md, A-09, A-10, A-55, A-59, A-60, A-67, A-68, Q-60, DC-12, DC-14, EV-22, VW-08]
tables:
  - sql-table/TicketPriceForDay.sql | doc-ghi
  - sql-table/RoomType.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
enums: []
open: []
---

# F-04-01 — Giá theo ngày

## Mục tiêu
Cho Quản lý khách sạn xem và sửa hàng loạt giá phòng từng đêm của từng loại phòng, cho MỘT nhóm nguồn khách, trên lưới loại phòng và ngày (Tìm kiếm, rồi Lưu tạm, rồi Áp dụng); dựng nhanh bảng giá bằng **Sao chép giá** từ nhóm nguồn khách hoặc khoảng ngày khác (có cộng trừ phần trăm hoặc số tiền, qua bước Xem trước); **Xoá giá** đưa ô về "chưa có giá". MOD-06 tra giá từng đêm qua khung nhìn VW-08 và chép thành giá từng đêm của đơn lúc đặt phòng, nên sửa bảng giá sau đó không đổi đơn cũ; từ giai đoạn 2 MOD-16 tra giá cả cửa sổ đồng bộ qua VW-08 dạng khoảng ngày.

Là cấu hình giá, nằm ở bảng "chức năng không đổi trạng thái" (§4 tệp luồng, luồng 12), KHÔNG thuộc key nào.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý khách sạn hoặc Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở đã có `Id` (A-10), có ít nhất một loại phòng đang Sử dụng (F-02-04) và ít nhất một nhóm nguồn khách đang Sử dụng của chính khách sạn đó (F-03-01); thiếu thì ô chọn tương ứng trống và Tìm kiếm báo thiếu điều kiện.

## Luồng chính
**Tra cứu lưới** (M04-F01-VIEW; luồng LF-M04-03)
1. Người dùng mở chức năng: hệ thống hiện hàng lọc với Từ ngày và Đến ngày mặc định bằng ngày hiện tại giờ Việt Nam (UTC+7), chưa có lưới; ô chọn Nhóm nguồn khách ghi nhãn "(chưa có giá)" sau tên nhóm đang Sử dụng chưa có bản ghi giá ngày nào (mọi loại phòng, mọi ngày).
2. Người dùng chọn khoảng ngày, một hoặc nhiều loại phòng (có Chọn tất cả và Bỏ tất cả), đúng một nhóm nguồn khách rồi bấm Tìm kiếm: giao diện kiểm điều kiện, thiếu thì báo và KHÔNG gọi máy chủ.
3. Đủ điều kiện: máy chủ kiểm lại rồi trả lưới trọn một lần, không phân trang: hàng là loại phòng đang Sử dụng đã chọn, cột là từng ngày kèm thứ trong tuần, ô là giá hiện có hoặc trống khi chưa có bản ghi; không tạo bản ghi nào. Thứ bảy và Chủ nhật tô nền khác. Trạng thái Lưu tạm bị xoá; lần Tìm kiếm này thành "ngữ cảnh gần nhất" của ba nút Lưu tạm, Áp dụng, Xoá giá.
4. Không ô nào của lưới có bản ghi: hiện cảnh báo mềm "Nhóm nguồn khách này chưa có giá trong khoảng ngày đã chọn; đặt phòng cho nhóm này ở ngày chưa có giá sẽ bị chặn nếu không nhập giá thủ công"; không chặn gì.
5. Đổi Từ ngày, Đến ngày, danh sách Loại phòng hoặc Nhóm nguồn khách sau khi đã Tìm kiếm: lưới và trạng thái Lưu tạm bị xoá, ba nút khoá cho tới khi Tìm kiếm lại thành công.

**Lưu tạm** (M04-F01-STAGE; LF-M04-04)
1. Người dùng tick các thứ cần áp giá (mặc định cả bảy thứ), nhập Giá áp dụng chung và/hoặc Giá riêng ở từng hàng loại phòng của bảng Giá theo loại phòng, rồi bấm Lưu tạm.
2. Giao diện kiểm bốn điều kiện (có ít nhất một giá, đã chọn nhóm, có ít nhất một thứ, lưới đã tải); thiếu thì báo, không đổi lưới.
3. Đủ điều kiện: chỉ tính trên màn hình, KHÔNG gọi máy chủ, tính lại từ giá lúc Tìm kiếm (không cộng dồn với lần Lưu tạm trước): ô thuộc loại phòng có giá mới, có thứ khớp thứ đã tick và giá khác giá mới thì gán giá mới, đánh dấu đổi và tô màu xem trước; ô giá bất thường tô cảnh báo; hệ thống báo số ô đổi và số ô cảnh báo; nút Áp dụng mở khoá.

**Áp dụng** (M04-F01-APPLY; LF-M04-04, LF-M04-02)
1. Người dùng bấm Áp dụng. Không ô nào đánh dấu đổi: báo "Không có dữ liệu thay đổi, không cần cập nhật" ngay, không hiện hộp, không gọi máy chủ. Có ô đánh dấu: hộp xác nhận nêu giá mới chỉ áp cho đơn tạo sau lúc này, đơn đã đặt giữ giá đã chốt, kèm số ô giá bất thường và ba ô đầu (loại phòng, ngày, giá hiện có, giá mới) nếu có.
2. Từ chối: không ghi, giữ nguyên bản Lưu tạm.
3. Xác nhận: lệnh mang ngữ cảnh lần Tìm kiếm gần nhất và giá lúc Tìm kiếm của từng ô đã đánh dấu. Trong MỘT giao dịch, máy chủ kiểm khách sạn, loại phòng, nhóm nguồn khách và ngữ cảnh, so giá hiện tại của từng ô với giá lúc Tìm kiếm, rồi ghi mọi ô đã đánh dấu (cập nhật ô đã có, tạo ô chưa có, `IsNET` true), ghi nhật ký đổi giá trị từng trường và đưa sự kiện EV-22 vào hàng đợi; lõi ghi nhật ký thao tác.
4. Có ô lệch (người khác đã ghi, xoá hoặc tạo ô từ lúc Tìm kiếm) hoặc ghi lỗi: huỷ cả giao dịch, báo lỗi, giữ bản Lưu tạm. Thành công: tải lại lưới từ máy chủ, xoá đánh dấu, khoá Áp dụng, báo thành công, tính lại nhãn "(chưa có giá)".

**Sao chép giá** (M04-F01-COPY_PRICE; LF-M04-10)
1. Người dùng bấm Sao chép giá: hộp trống với các ô Chép từ nhóm, Từ ngày nguồn, Đến ngày nguồn, Chép đến nhóm, Từ ngày đích, Loại phòng (nhiều lựa chọn), Điều chỉnh, Hướng, Giá trị, Ô đích đã có giá; nút Áp dụng sao chép khoá.
2. Chọn tham số rồi bấm Xem trước: giao diện kiểm điều kiện (thiếu thì báo, không gọi máy chủ); đủ thì máy chủ đọc giá nguồn và giá đích hiện có, tính giá mới và trạng thái từng ô, KHÔNG ghi, trả bảng xem trước phân trang kèm tổng số ô theo từng trạng thái và mã băm toàn bảng (`PreviewDigest`).
3. Có ô lỗi hoặc không có ô cần ghi: Áp dụng sao chép khoá (nêu số ô lỗi để sửa giá trị điều chỉnh, hoặc "Không có dữ liệu thay đổi, không cần cập nhật"). Đổi một tham số sau Xem trước: bảng xem trước bị xoá, Áp dụng sao chép khoá lại.
4. Bấm Áp dụng sao chép: hộp xác nhận nêu số ô tạo mới, số ô cập nhật và câu giá mới chỉ áp cho đơn tạo sau lúc này. Từ chối: không ghi, giữ hộp và bảng xem trước.
5. Xác nhận: máy chủ tính lại từ tham số rồi so `PreviewDigest` mới với `PreviewDigest` lúc xem trước; khác thì từ chối "Dữ liệu giá đã thay đổi sau lúc xem trước, hãy xem trước lại", không ghi; khớp thì ghi mọi ô `TAO_MOI` và `CAP_NHAT` trong một giao dịch, ghi nhật ký, đưa một EV-22 vào hàng đợi. Thành công: báo số ô tạo mới, cập nhật, bỏ qua, đóng hộp, tải lại lưới nếu lưới đang hiện nhóm đích, tính lại nhãn "(chưa có giá)". Ghi lỗi: không ô nào đổi, giữ hộp, báo lỗi.

**Xoá giá** (M04-F01-DELETE; LF-M04-05)
1. Sau khi Tìm kiếm, người dùng tick các thứ cần xoá giá rồi bấm Xoá giá. Chưa tick thứ nào: "Bạn chưa chọn thứ trong tuần". Không có ô nào đang có giá khớp thứ đã tick: "Không có ô giá nào để xoá".
2. Có ô cần xoá: hộp xác nhận nêu số ô sẽ xoá, đơn đã đặt giữ nguyên giá, ngày bị xoá sẽ báo thiếu giá khi đặt phòng mới. Từ chối: không xoá.
3. Xác nhận: máy chủ gọi hàm đếm tham chiếu DC-12 theo lô tối đa 100 mã ô; có ô còn bị tham chiếu thì từ chối cả lệnh, không xoá ô nào, nêu bảng và số lượng. Đếm bằng 0 ở mọi ô thì xoá thật các bản ghi trong một giao dịch, ghi nhật ký giá cũ từng ô, đưa EV-22 vào hàng đợi; tải lại lưới, các ô hiện trống.

**Tra giá qua VW-08** (không có màn hình; LF-M04-01, LF-M04-12)
1. MOD-06, MOD-08 gọi khung nhìn dạng một ngày; MOD-16 (giai đoạn 2) gọi dạng khoảng ngày; MOD-04 kiểm đầu vào, đọc ô giá, trả giá hoặc lý do thiếu giá, không ghi gì. Bên gọi tự quyết định chặn hay cho nhập giá thủ công (GAP-02).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-04-01-1 | Mọi thao tác chỉ xử lý khách sạn đang mở: máy chủ đối chiếu `HotelId` của lệnh với `HotelId` của bản ghi và từ chối khi sai, kể cả gọi thẳng API; `HotelId` không đổi sau khi tạo. | BR-M04-001, A-10, INV-05 |
| R-04-01-2 | `RoomTypeId` và `PartnerGroupId` của ô giá cùng `HotelId` với ô; nhóm không tồn tại hoặc khác khách sạn thì từ chối cả lệnh hoặc cả lời gọi, không ghi và không trả giá (máy chủ kiểm lúc Áp dụng, Sao chép giá cho cả nhóm nguồn và nhóm đích, và lúc tra VW-08). | BR-M04-002, BR-M04-077, INV-16, INV-37 |
| R-04-01-3 | Mọi ô chọn và ô lọc loại phòng, nhóm nguồn khách chỉ hiện bản ghi của khách sạn đang mở và đang Sử dụng; giá đã lưu của loại phòng hoặc nhóm đã Ngừng sử dụng giữ nguyên và vẫn tra được qua VW-08. | BR-M04-002, BR-M04-077 |
| R-04-01-4 | MOD-04 chỉ đọc cột của `PartnerGroup` (`Id`, `Name`, trạng thái, `HotelId`) và KHÔNG xin cột nào của `Customer`. | BR-M04-083, D75 |
| R-04-01-5 | Giá theo ngày, giá theo giờ và phụ phí là ba bộ giá độc lập, mỗi bộ một bảng: ghi bộ giá ngày KHÔNG làm đổi bộ kia. | BR-M04-003 |
| R-04-01-6 | Khi thiếu giá KHÔNG được thay bằng giá của nhóm nguồn khách khác, loại phòng khác, ngày khác hay bộ giá khác; chỉ trả lý do thiếu giá. Sao chép giá tạo ô thật của nhóm đích trước khi tra; VW-08 không đọc ô của nhóm nguồn khi tra cho nhóm đích. | BR-M04-004, BR-M04-059 |
| R-04-01-7 | Mỗi (`HotelId`, `PartnerGroupId`, `RoomTypeId`, `Date`) có tối đa MỘT ô giá (chỉ mục duy nhất thường); `Date` chỉ dùng phần ngày (CHECK ở CSDL); mỗi ô là giá một đêm có ngày là `Date`. Áp dụng ghi cập nhật nếu ô đã có, tạo mới nếu chưa. | BR-M04-017, A-60 |
| R-04-01-8 | `Price` là số nguyên đồng VND từ 0 đến 9999999999999, kiểu `decimal(15,2)` kèm CHECK nguyên đồng ở CSDL; giá âm, có phần thập phân, không phải số hoặc lớn hơn trần bị từ chối ở giao diện lẫn máy chủ, lỗi dưới ô giá "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999". | BR-M04-005, BR-M04-090, DC-11, A-68, Q-60, OQ-M04-001 |
| R-04-01-9 | Giá 0 là giá hợp lệ: lưu được, hiện cảnh báo mềm "Giá bằng 0", và KHÔNG bị coi là thiếu giá (VW-08 trả `Price` 0 không kèm lý do); muốn đưa ô về chưa có giá thì dùng Xoá giá. | BR-M04-005, BR-M04-014, OQ-M04-001, OQ-M04-006 |
| R-04-01-10 | Cảnh báo giá bất thường là cảnh báo mềm ở giao diện, KHÔNG chặn ở máy chủ: (a) giá nhập ở Lưu tạm lớn hơn 50,000,000 (đúng 50,000,000 không cảnh báo; hằng cố định của đợt 1); (b) giá mới của ô đã có bản ghi, với giá hiện có lớn hơn 0, mà lớn hơn 3 lần giá hiện có hoặc 3 lần giá mới nhỏ hơn giá hiện có (đúng 3 lần hoặc đúng một phần ba không cảnh báo). Sao chép giá không có cảnh báo này. | BR-M04-091, OQ-M04-021 |
| R-04-01-11 | Lưu tạm tô màu cảnh báo các ô thuộc (a) hoặc (b) của R-04-01-10 và báo số ô; hộp xác nhận của Áp dụng nhắc lại số ô và nêu ba ô đầu (loại phòng, ngày, giá hiện có, giá mới); xác nhận thì ghi bình thường, từ chối thì không ghi. | BR-M04-091 |
| R-04-01-12 | Giá không có hiệu lực theo khoảng thời gian: ô đã gắn một ngày cụ thể, sửa giá là ghi đè lên giá hiện hành và giá cũ chỉ còn trong nhật ký đổi giá trị. | BR-M04-007, OQ-M04-005 |
| R-04-01-13 | Sửa hoặc xoá giá KHÔNG làm đổi `ReservationRoomPrice` đã chốt và giao dịch đã ghi; giá mới chỉ ảnh hưởng đơn tạo sau thời điểm lưu. MOD-04 KHÔNG ghi dữ liệu của module khác. | BR-M04-006, INV-01 |
| R-04-01-14 | Tìm kiếm PHẢI có Từ ngày, Đến ngày, ít nhất một loại phòng và đúng một nhóm nguồn khách (không có lựa chọn Tất cả cho nhóm). Thiếu thì giao diện báo và KHÔNG gọi máy chủ: "Bạn chưa chọn loại phòng nào", "Bạn chưa chọn nhóm nguồn khách", "Bạn chưa chọn khoảng ngày" (Từ ngày hoặc Đến ngày bị xoá trống), "Ngày bắt đầu không thể lớn hơn ngày kết thúc". | BR-M04-018, BR-M04-090 |
| R-04-01-15 | Một lần Tìm kiếm, Lưu tạm, Áp dụng, Xoá giá và khoảng nguồn của Sao chép giá có tối đa 92 ngày tính cả hai đầu; vượt thì báo "Khoảng ngày tối đa 92 ngày" và không gọi máy chủ; máy chủ cũng từ chối lệnh vượt 92 ngày với cùng thông điệp. | BR-M04-025 |
| R-04-01-16 | Tìm kiếm chỉ đọc, KHÔNG tạo hay sửa bản ghi giá; ô chưa có bản ghi hiển thị trống, khác ô có giá 0; Từ ngày và Đến ngày mặc định bằng ngày hiện tại giờ Việt Nam (UTC+7). | BR-M04-019, OQ-M04-006 |
| R-04-01-17 | Máy chủ trả lưới trọn một lần, không phân trang, vì tập kết quả có cận trên cứng là số loại phòng đã chọn nhân 92 ngày; lưới là màn hình của chính module và thuộc ngoại lệ (a) "khung nhìn có giới hạn cứng" của DC-14. | BR-M04-025, DC-14 |
| R-04-01-18 | "Lưới đã tải" nghĩa là lần Tìm kiếm gần nhất thành công và lưới còn ít nhất một hàng loại phòng, kể cả khi mọi ô còn trống; đó là điều kiện mở khoá Lưu tạm và Xoá giá, nên khách sạn mới nhập giá lần đầu được. | BR-M04-093, BR-M04-020 |
| R-04-01-19 | Ba nút Lưu tạm, Áp dụng, Xoá giá luôn dùng ngữ cảnh (khoảng ngày, danh sách loại phòng, một nhóm nguồn khách) của lần Tìm kiếm gần nhất thành công, không dùng giá trị hiện tại của các ô chọn; lệnh mang ngữ cảnh đó và máy chủ từ chối lệnh có ô, ngày hoặc loại phòng ngoài ngữ cảnh. Đổi một ô chọn sau Tìm kiếm thì xoá lưới và trạng thái Lưu tạm, khoá ba nút tới khi Tìm kiếm lại thành công. | BR-M04-093 |
| R-04-01-20 | Lưu tạm PHẢI có đủ: ít nhất một giá (Giá áp dụng chung hoặc Giá riêng của một loại phòng đang hiển thị), đã chọn nhóm nguồn khách, ít nhất một thứ, lưới đã tải. Thiếu thì chặn và báo "Bạn chưa nhập giá", "Bạn chưa chọn nhóm nguồn khách", "Bạn chưa chọn thứ trong tuần", "Không tồn tại dữ liệu nào" (chưa Tìm kiếm hoặc ô chọn đã đổi sau Tìm kiếm). | BR-M04-020 |
| R-04-01-21 | Lưu tạm chỉ tính trên màn hình: giá mới của mỗi loại phòng đang hiển thị lấy theo thứ tự Giá riêng của hàng đó, nếu trống thì Giá áp dụng chung, nếu cả hai trống thì loại phòng đó không đổi; ô có thứ khớp thứ đã tick và giá khác giá mới (ô trống coi là khác) thì gán giá mới, đánh dấu đổi, tô màu xem trước; ô đã bằng giá mới thì không đánh dấu. Lần Lưu tạm sau tính lại mọi ô từ giá lúc Tìm kiếm, không cộng dồn. | BR-M04-021, OQ-M04-010 (đã đóng) |
| R-04-01-22 | Nút Áp dụng chỉ bấm được sau khi Lưu tạm thành công; Tìm kiếm lại, Áp dụng thành công hoặc đổi một ô chọn sau Tìm kiếm thì xoá trạng thái Lưu tạm và khoá lại Áp dụng. | BR-M04-022 |
| R-04-01-23 | Áp dụng khi không ô nào đánh dấu đổi báo "Không có dữ liệu thay đổi, không cần cập nhật" ngay, không hiện hộp xác nhận, không gọi máy chủ; lệnh gửi thẳng không có ô nào bị máy chủ từ chối với cùng thông điệp, không ghi, không phát EV-22. Có ô thì PHẢI hiện hộp xác nhận nêu giá mới chỉ áp cho đơn tạo sau lúc này, đơn đã đặt giữ giá đã chốt. | BR-M04-023 |
| R-04-01-24 | Áp dụng ghi mọi ô đã đánh dấu trong MỘT giao dịch, một lệnh: hoặc ghi hết hoặc không ô nào đổi; lỗi ở một ô thì không ô nào đổi, không có dòng nhật ký đổi trường, không có EV-22 và giữ bản Lưu tạm. | BR-M04-023, LF-M04-04 |
| R-04-01-25 | Áp dụng kiểm giá chưa đổi từ lúc Tìm kiếm: lệnh mang giá lúc Tìm kiếm của từng ô (trống nếu ô chưa có bản ghi); trong cùng giao dịch ghi, ô đã có cập nhật có điều kiện theo giá đó, ô chưa có tạo mới theo chỉ mục duy nhất; có ô lệch (số dòng cập nhật được khác số ô cần cập nhật, hoặc lỗi trùng khoá vì người khác đã tạo trước) thì huỷ cả lệnh với "Giá của một số ô đã đổi sau lúc tìm kiếm, hãy tìm kiếm lại" và không để lộ lỗi trùng khoá ra màn hình. | BR-M04-082, BR-M04-017 |
| R-04-01-26 | Giá luôn là giá NET (đã gồm thuế phí): mọi lần hệ thống ghi ô (Áp dụng, Sao chép giá) đặt `IsNET` true; không có ô chọn cờ hay nhãn cờ ở giao diện. Dữ liệu cũ có `IsNET` trống hoặc false giữ nguyên, thành true khi ô được ghi lại (ô có giá bằng giá mới không đánh dấu nên không đổi). | BR-M04-066, BR-M04-067, D66 |
| R-04-01-27 | Xoá giá xoá thật các ô đang có giá, có thứ khớp thứ đã tick, nằm trong ngữ cảnh lần Tìm kiếm gần nhất; PHẢI có hộp xác nhận nêu số ô sẽ xoá; không thể xoá khi chưa tick thứ nào ("Bạn chưa chọn thứ trong tuần") hoặc không có ô nào đang có giá khớp ("Không có ô giá nào để xoá"). Ô bị xoá thành chưa có giá và đơn đã chốt giữ nguyên giá. | BR-M04-024, BR-M04-006, OQ-M04-006 |
| R-04-01-28 | Trước khi xoá thật, máy chủ gọi hàm đếm tham chiếu DC-12 theo lô tối đa 100 mã ô cùng bảng, trong cùng giao dịch (số ô tối đa là số loại phòng đã chọn nhân 92). Một ô đếm lớn hơn 0 thì từ chối cả lệnh, không xoá ô nào, báo "Không thể xoá vì còn N bản ghi tham chiếu" kèm bảng và số lượng; ở giai đoạn 1 chưa bảng nào khai khoá ngoại tới `TicketPriceForDay` nên đếm luôn bằng 0. | BR-M04-072, DC-12, INV-10 |
| R-04-01-29 | Sao chép giá chép giá ngày đã có từ một nhóm nguồn khách và một khoảng ngày nguồn sang một nhóm đích và một khoảng ngày đích của cùng khách sạn, cho các loại phòng đã chọn, qua bước Xem trước; ô đích là bản ghi thật độc lập với ô nguồn (sửa nhóm nguồn về sau không làm đổi nhóm đích, không có giá nền); chỉ áp cho bộ giá ngày. | BR-M04-059, OQ-M04-015 |
| R-04-01-30 | Xem trước PHẢI có nhóm nguồn và nhóm đích (cùng đang Sử dụng, cùng khách sạn), ngày đầu và ngày cuối khoảng nguồn (không quá 92 ngày), ngày đầu khoảng đích, ít nhất một loại phòng và giá trị điều chỉnh khi chọn điều chỉnh; khoảng đích dài đúng bằng khoảng nguồn. Cùng nhóm mà ngày đầu đích bằng ngày đầu nguồn thì chặn "Nguồn và đích trùng nhau". Thiếu điều kiện thì giao diện báo và không gọi máy chủ (câu chữ ở mục Ngoại lệ). | BR-M04-060 |
| R-04-01-31 | Ô đích của (loại phòng, ngày nguồn d) là ô của (`HotelId`, nhóm đích, cùng loại phòng, ngày đầu đích cộng số ngày từ ngày đầu nguồn tới d). Chỉ ô nguồn có bản ghi (kể cả giá 0) được chép; ô nguồn chưa có bản ghi bị bỏ qua (`BO_QUA_NGUON_TRONG`), KHÔNG ghi giá 0 và KHÔNG xoá ô đích. Hai khoảng được giao nhau khi cùng một nhóm; máy chủ đọc toàn bộ giá nguồn trước khi ghi nên kết quả không phụ thuộc thứ tự ô. | BR-M04-061 |
| R-04-01-32 | Điều chỉnh: `AdjustMode` 0 giữ giá nguồn (mặc định), 1 theo phần trăm (0 đến 1000, tối đa hai chữ số thập phân), 2 theo số tiền (số nguyên đồng 0 đến 9999999999999); `AdjustDirection` 0 cộng, 1 trừ. Giá mới làm tròn nửa lên về đồng nguyên (DC-04); nhỏ hơn 0 là `LOI_GIA_AM`, lớn hơn 9999999999999 là `LOI_VUOT_TRAN`; còn ô lỗi thì Áp dụng sao chép khoá. Giá mới bằng 0 hợp lệ kèm cảnh báo mềm "Giá bằng 0". | BR-M04-062, BR-M04-005, DC-04 |
| R-04-01-33 | `OverwriteMode` 0 (mặc định) chỉ ghi ô đích chưa có bản ghi (ô đã có là `BO_QUA_DICH_CO_GIA`); 1 ghi đè cả ô đích đã có (cập nhật `Price` và đặt `IsNET` true), trừ ô đã có giá bằng giá sẽ ghi và `IsNET` đã true (`BO_QUA_KHONG_DOI`). Ô sẽ ghi là `TAO_MOI` (chưa có bản ghi) hoặc `CAP_NHAT` (đã có). | BR-M04-063, OQ-M04-015 |
| R-04-01-34 | Trạng thái từng ô xem trước xét theo thứ tự và dừng ở trạng thái đầu tiên khớp: (1) nguồn chưa có bản ghi `BO_QUA_NGUON_TRONG`; (2) `OverwriteMode` 0 và đích đã có `BO_QUA_DICH_CO_GIA` (chưa tính giá mới nên không thể lỗi); (3) tính giá mới, `LOI_GIA_AM` hoặc `LOI_VUOT_TRAN`; (4) `OverwriteMode` 1, giá mới bằng giá hiện có và `IsNET` đã true `BO_QUA_KHONG_DOI`; (5) còn lại `TAO_MOI` hoặc `CAP_NHAT`. Ô bỏ qua ở (1) hoặc (2) không khoá Áp dụng sao chép. | BR-M04-092 |
| R-04-01-35 | Xem trước KHÔNG ghi gì. Bảng xem trước hiện từng ô (loại phòng, ngày nguồn, ngày đích, giá nguồn, giá đích hiện có, giá mới, trạng thái), tổng số ô theo từng trạng thái và `PreviewDigest` (mã băm máy chủ tính trên toàn bảng, mọi trang, xếp theo loại phòng rồi ngày đích tăng dần); phân trang ở máy chủ theo DC-14, 50 dòng mỗi trang, tối đa 100. | BR-M04-064, DC-14 |
| R-04-01-36 | Đổi một tham số sau Xem trước thì xoá bảng xem trước và khoá lại Áp dụng sao chép; Áp dụng sao chép chỉ bấm được khi bảng có ít nhất một ô `TAO_MOI` hoặc `CAP_NHAT` và không có ô lỗi; không có ô cần ghi thì nêu "Không có dữ liệu thay đổi, không cần cập nhật". | BR-M04-064 |
| R-04-01-37 | Áp dụng sao chép PHẢI hiện hộp xác nhận nêu số ô tạo mới, số ô cập nhật và câu giá mới chỉ áp cho đơn tạo sau lúc này. Sau xác nhận máy chủ tính lại từ tham số (không tin bảng xem trước của giao diện); `PreviewDigest` khác lúc xem trước (một ô đổi trạng thái, giá nguồn, giá đích hiện có hoặc giá mới, kể cả khi số ô theo từng trạng thái không đổi) thì từ chối "Dữ liệu giá đã thay đổi sau lúc xem trước, hãy xem trước lại" và không ghi; khớp thì ghi mọi ô `TAO_MOI`, `CAP_NHAT` trong MỘT giao dịch, một lệnh. | BR-M04-064, BR-M04-023 |
| R-04-01-38 | Sao chép giá không có ô chọn cờ gồm thuế phí: ô đích ghi `IsNET` true, không chép cờ của ô nguồn. | BR-M04-061, BR-M04-066 |
| R-04-01-39 | Cảnh báo nhóm chưa có giá là cảnh báo mềm, KHÔNG chặn Tìm kiếm, Lưu tạm, Áp dụng hay Sao chép giá: (a) nhãn "(chưa có giá)" sau tên nhóm đang Sử dụng chưa có bản ghi `TicketPriceForDay` nào; (b) sau Tìm kiếm không ô nào của lưới có bản ghi thì hiện câu cảnh báo của luồng bước 4. Nhãn (a) tính lại lúc mở chức năng và sau mỗi lần Áp dụng, Sao chép giá, Xoá giá thành công. | BR-M04-065, BR-M04-010 |
| R-04-01-40 | VW-08 (`GetPrice`) là cách duy nhất module khác đọc bảng giá và là khung nhìn chỉ đọc: một lần tra không tạo, sửa hay xoá bản ghi nào. Máy chủ đối chiếu `HotelId` của lời gọi với loại phòng và nhóm nguồn khách; `RatePlanId` PHẢI trống ở giai đoạn 1 (khác trống bị từ chối); thiếu hoặc sai đầu vào thì từ chối lời gọi. | BR-M04-011, BR-M04-012, BR-M04-013, EP-05 |
| R-04-01-41 | VW-08 dạng một ngày (`RentalType` Day): tìm ô theo (`HotelId`, `PartnerGroupId`, `RoomTypeId`, ngày truyền vào); có ô thì trả `Price` (kể cả 0), `IsNET` của ô (trống được: bên gọi phân giải theo dịch vụ `ROOM_DAY`) và `PriceBasis` `Day`; không có ô thì trả `THIEU_GIA` kèm `Message` nêu ngày, loại phòng, nhóm nguồn khách. MOD-06 chép `Price` thành giá từng đêm; MOD-04 KHÔNG ghi `ReservationRoomPrice`. | BR-M04-026, BR-M04-014, GAP-02 |
| R-04-01-42 | VW-08 dạng khoảng ngày (cho MOD-16, giai đoạn 2): đầu vào `HotelId`, một hoặc nhiều `RoomTypeId` (mã trùng gộp), đúng một nhóm, `FromDate`, `ToDate` tính cả hai đầu, `RentalType` Day, `RatePlanId` trống; lời gọi có `RentalType` Hour, `Minutes` hoặc `EalType` bị từ chối. Sai một điều kiện (thiếu tham số, danh sách rỗng, `FromDate` lớn hơn `ToDate`, loại phòng hoặc nhóm khác khách sạn) thì từ chối cả lời gọi, không trả dòng nào, không cắt bớt. | BR-M04-073, BR-M04-074, OQ-M04-018 |
| R-04-01-43 | Dạng khoảng ngày tối đa 720 ngày tính cả hai đầu (đúng 720 là hợp lệ); vượt thì từ chối cả lời gọi với "Khoảng ngày tối đa 720 ngày". Giới hạn cứng nên trả trọn một lần, không phân trang, tối đa số loại phòng nhân 720 dòng (ngoại lệ (a) của DC-14); loại phòng đã Ngừng sử dụng vẫn tra được. Giới hạn này khác giới hạn 92 ngày của lưới ở R-04-01-15. | BR-M04-074, DC-14, OQ-M04-018 |
| R-04-01-44 | Đầu ra dạng khoảng ngày có đúng một dòng cho mỗi cặp (loại phòng, ngày), kể cả ngày thiếu giá, sắp theo `RoomTypeId` tăng dần rồi ngày tăng dần; dòng có `Price` kèm `IsNET` (kể cả giá 0) hoặc `Reason` `THIEU_GIA`, không có `Message`; kết quả mỗi dòng bằng đúng kết quả lời gọi một ngày. KHÔNG nhân hệ số cuối tuần hay ngày lễ và KHÔNG đọc lịch ngày lễ: giá cuối tuần, ngày lễ là giá GM đã đặt cho ô của ngày đó. | BR-M04-075, BR-M04-076, OQ-M04-018 |
| R-04-01-45 | Mỗi lần ghi thành công làm đổi dữ liệu giá (Áp dụng, Sao chép giá, Xoá giá) phát sự kiện EV-22 vào hàng đợi trong CÙNG giao dịch (không đồng bộ), mang `PriceSet` Day, loại phòng, nhóm nguồn khách và khoảng ngày nhỏ nhất đến lớn nhất của các ô đổi; Sao chép giá phát MỘT EV-22 cho cả lệnh (loại phòng đã chọn, nhóm đích, khoảng ngày đích). Không đổi gì hoặc ghi lỗi thì không phát. Phát qua outbox của lõi [chờ A-55]. | BR-M04-008, EV-22, A-55 |
| R-04-01-46 | Mỗi lần ghi làm đổi giá ghi nhật ký đổi giá trị vào `adm.Log` của lõi, MỘT dòng cho mỗi trường nghiệp vụ đổi của mỗi ô (`Price`, `IsNET`), `Action` mang "trường: cũ → mới", `ObjectType` / `ObjectId` là chức năng / ô giá, `DepartmentId` là khách sạn, cùng giao dịch với dữ liệu. Thêm ô: giá trị cũ trống; Xoá giá: giá trị mới trống; không đổi giá trị hoặc ghi lỗi thì không có dòng nào. | BR-M04-057, INV-21, A-67 |
| R-04-01-47 | Mỗi thao tác Áp dụng, Sao chép giá và Xoá giá sinh nhật ký thao tác do lõi ghi. Ba hành động ghi bảng giá là hành động nhạy cảm có mã riêng (`M04-F01-APPLY`, `M04-F01-COPY_PRICE` kế thừa quyền của APPLY, `M04-F01-DELETE`), không đòi lý do; `M04-F01-STAGE` chỉ tính trên màn hình nên không phải hành động nhạy cảm. | BR-M04-009, BR-M04-058, CR-13 |
| R-04-01-48 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo ô; `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; dữ liệu nạp ghi `CreatedUser` = 0. | 05_du-lieu (AUD4), A-59 |
| R-04-01-49 | Giai đoạn 1 KHÔNG có `RatePlanId`, số đêm tối thiểu, ngừng bán hay mã tiền tệ và KHÔNG đăng ký kiểm tra vào GATE-01; MOD-04 không chọn dịch vụ ghi tiền, không tính hay tách thuế phí, chiết khấu (thuộc MOD-08). | BR-M04-015, BR-M04-016 |
| R-04-01-50 | MOD-04 không chặn việc khách sạn thiếu bảng giá: việc chặn xảy ra ở nơi dùng giá (GAP-02); Sao chép giá và cảnh báo "(chưa có giá)" chỉ giúp nhập nhanh và thấy chỗ thiếu. Không có dữ liệu khởi tạo cho `TicketPriceForDay`: quản trị tự lập giá của từng khách sạn. | BR-M04-010, A-68 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Tìm kiếm thiếu loại phòng, nhóm nguồn khách hoặc khoảng ngày | SEARCH_INCOMPLETE | "Bạn chưa chọn loại phòng nào" / "Bạn chưa chọn nhóm nguồn khách" / "Bạn chưa chọn khoảng ngày"; không gọi máy chủ |
| Từ ngày lớn hơn Đến ngày | DATE_RANGE_INVALID | "Ngày bắt đầu không thể lớn hơn ngày kết thúc"; không gọi máy chủ |
| Khoảng ngày lớn hơn 92 ngày (lưới, Sao chép giá nguồn; máy chủ cũng kiểm) | RANGE_TOO_LARGE | "Khoảng ngày tối đa 92 ngày" |
| Lưu tạm thiếu giá, nhóm, thứ hoặc lưới chưa tải | STAGE_INCOMPLETE | "Bạn chưa nhập giá" / "Bạn chưa chọn nhóm nguồn khách" / "Bạn chưa chọn thứ trong tuần" / "Không tồn tại dữ liệu nào"; không đổi lưới |
| Giá âm, thập phân, không phải số hoặc lớn hơn trần | PRICE_INVALID | "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999" dưới ô giá, không ghi |
| Áp dụng không có ô nào đổi | NO_CHANGE | "Không có dữ liệu thay đổi, không cần cập nhật"; không hộp, không gọi máy chủ (lệnh gửi thẳng: máy chủ từ chối cùng câu) |
| Ô đã đổi sau lúc Tìm kiếm | PRICE_CHANGED | "Giá của một số ô đã đổi sau lúc tìm kiếm, hãy tìm kiếm lại"; huỷ cả lệnh, giữ bản Lưu tạm |
| Lệnh có ô, ngày hoặc loại phòng ngoài ngữ cảnh lần Tìm kiếm | CONTEXT_MISMATCH | Máy chủ từ chối cả lệnh, không ghi [AI đề xuất tên mã] |
| `HotelId` của lệnh khác khách sạn của bản ghi | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Loại phòng hoặc nhóm không tồn tại hoặc khác khách sạn | REF_INVALID | Từ chối cả lệnh hoặc cả lời gọi, không ghi, không trả giá [AI đề xuất tên mã] |
| Xoá giá chưa tick thứ | NO_WEEKDAY | "Bạn chưa chọn thứ trong tuần" |
| Xoá giá không có ô nào đang có giá khớp | NOTHING_TO_DELETE | "Không có ô giá nào để xoá" |
| Xoá giá còn ô bị tham chiếu | IN_USE | "Không thể xoá vì còn N bản ghi tham chiếu" kèm bảng và số lượng; không xoá ô nào |
| Sao chép giá thiếu điều kiện | COPY_INCOMPLETE | "Bạn chưa chọn nhóm nguồn khách để chép từ" / "Bạn chưa chọn nhóm nguồn khách để chép đến" / "Bạn chưa chọn khoảng ngày nguồn" / "Bạn chưa chọn ngày bắt đầu khoảng đích" / "Bạn chưa chọn loại phòng nào" / "Bạn chưa nhập giá trị điều chỉnh"; không gọi máy chủ |
| Nguồn và đích trùng nhau | COPY_SAME_TARGET | "Nguồn và đích trùng nhau" |
| Phần trăm điều chỉnh ngoài 0 đến 1000 hoặc quá hai chữ số thập phân; số tiền điều chỉnh âm, thập phân hoặc quá trần | ADJUST_INVALID | "Phần trăm điều chỉnh từ 0 đến 1000, tối đa hai chữ số thập phân" / "Số tiền điều chỉnh phải là số nguyên đồng từ 0 đến 9,999,999,999,999" |
| Giá mới của ô xem trước nhỏ hơn 0 hoặc lớn hơn trần | LOI_GIA_AM / LOI_VUOT_TRAN | Ô có trạng thái lỗi; khoá Áp dụng sao chép, nêu số ô lỗi |
| Xem trước lệch lúc xác nhận | PREVIEW_STALE | "Dữ liệu giá đã thay đổi sau lúc xem trước, hãy xem trước lại"; không ghi |
| Ghi lỗi giữa chừng (Áp dụng, Sao chép giá, Xoá giá) | WRITE_FAILED | Huỷ cả giao dịch, không ô nào đổi, không EV-22, giữ hộp hoặc bản Lưu tạm, báo lỗi |
| VW-08: không có ô giá | THIEU_GIA | Trả `Reason` kèm `Message`; bên gọi quyết định chặn (GAP-02) |
| VW-08: thiếu hoặc sai đầu vào, `RatePlanId` khác trống, khác khách sạn | INPUT_INVALID | Từ chối lời gọi, không trả giá [AI đề xuất tên mã] |
| VW-08 khoảng ngày vượt 720 ngày | RANGE_TOO_LARGE_720 | "Khoảng ngày tối đa 720 ngày"; không trả dòng nào, không cắt [AI đề xuất tên mã] |

## Phạm vi dữ liệu & quyền
- Quản lý khách sạn (và Quản trị viên, luồng phẳng D12) thấy và sửa mọi ô giá của khách sạn đang mở; không thấy giá của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M04-F01-VIEW, -STAGE (chỉ tính trên màn hình), -APPLY, -COPY_PRICE (kế thừa quyền của APPLY, CR-13), -DELETE.
- VW-08 là khung nhìn nội bộ cho MOD-06, MOD-08, MOD-16, không đi qua quyền của người dùng chức năng này.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `TicketPriceForDay` | SELECT | `Id`, `PartnerGroupId`, `RoomTypeId`, `Date`, `Price`, `IsNET` (lọc `HotelId`, một nhóm, danh sách loại phòng, khoảng ngày) — lưới, kiểm lệch giá, Xem trước, VW-08 |
| `TicketPriceForDay` | SELECT COUNT | `PartnerGroupId` — nhóm đang Sử dụng chưa có bản ghi nào ("(chưa có giá)") |
| `TicketPriceForDay` | INSERT | `HotelId`, `PartnerGroupId`, `RoomTypeId`, `Date`, `Price`, `IsNET` (true), `CreatedDate`, `CreatedUser` — ô chưa có (Áp dụng, `TAO_MOI` của Sao chép giá) |
| `TicketPriceForDay` | UPDATE | `Price`, `IsNET` (true), `UpdatedDate`, `UpdatedUser`; ở Áp dụng có điều kiện `Price` còn bằng giá lúc Tìm kiếm; không đổi `HotelId`, `PartnerGroupId`, `RoomTypeId`, `Date` |
| `TicketPriceForDay` | DELETE | các dòng đang có giá khớp thứ đã tick trong ngữ cảnh, sau hàm đếm DC-12 |
| `RoomType` | SELECT | `Id`, `Code`, `Name`, `Order`, `Status` (lọc `HotelId`) — ô chọn loại phòng, hàng của lưới |
| `PartnerGroup` | SELECT | `Id`, `Name`, `Status` (lọc `HotelId`) — ô chọn nhóm, nhóm nguồn và nhóm đích của Sao chép giá |
| `adm.Log` (lõi; không khai ở front matter, A-67) | INSERT | một dòng cho mỗi trường đổi (`Price`, `IsNET`) của mỗi ô và một dòng nhật ký thao tác cho mỗi lần Áp dụng, Sao chép giá, Xoá giá; `Action` mang "trường: cũ → mới", `DepartmentId` là khách sạn |

SRS không dùng lô DC-13 (`BatchOperation`, `BatchOperationItem`) cho Áp dụng và Sao chép giá: mỗi lệnh là MỘT giao dịch, tối đa số loại phòng nhân 92 ô; cũng không dùng `CommandRequest` (DC-08): Áp dụng chống gửi lặp bằng kiểm lệch giá (R-04-01-25), Sao chép giá bằng `PreviewDigest` (R-04-01-37), nên không khai ba bảng này. Hàm đếm DC-12 tính các khoá ngoại của module khác tới `TicketPriceForDay` (theo DDL hiện tại không bảng nào của module khác có khoá ngoại tới bảng này). Giá từng đêm của đơn (`ReservationRoomPrice`, MOD-06) và giao dịch tiền phòng (MOD-08) là bảng của module khác, đã có ở `sql-table/` (A-70), MOD-04 không ghi. Sự kiện EV-22 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS.

## Giao diện
[dev duyệt 2026-11-21] (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: (a) nhãn, nhóm ô, nút và thông điệp lấy từ bảng Trường dữ liệu, Hành động và quy tắc của SRS (`04_F01_gia-theo-ngay`, `01_quy-tac-chung`); (b) loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`confirm`, `form-dialog`, `analytics-dashboard`, `list` trong `fe-ui-catalog.yaml`; `ux/kinds/confirm.md`, `form-dialog.md`, `analytics-dashboard.md`, `settings-page.md`, `list.md`; mã `platform/ui/simple-table`); (c) luồng và quy tắc lấy từ chính chức năng. **SRS chỉ mô tả bằng chữ (ô, nút, thông điệp, "lưới loại phòng và ngày"), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). **Khung FE KHÔNG có kiểu lưới ma trận loại phòng × ngày**: `list` khai cột cố định lúc thiết kế và có phân trang; `readonly-table` / `g-simple-table` là bảng chỉ đọc nhận `columns` mới khi dữ liệu đổi nhưng "không dùng cho lưới chính có lọc / chọn dòng / sửa tại chỗ"; số cột ngày (1 đến 92) và số ô nhập Giá riêng (theo số loại phòng đã chọn) chỉ biết lúc chạy, trong khi tệp khai báo màn khai trường và cột cố định. Cách thay thế ở UI-04-01-1 và UI-04-01-2; mọi điểm "chưa kiểm" là chưa thử qua gate.

**Màn và luồng.** M1 Giá theo ngày (trang riêng: hàng lọc, khối nhập giá, lưới; loại gần nhất trong khung là `analytics-dashboard` tĩnh). Từ M1: **Sao chép giá** → M2 Hộp sao chép giá (`form-dialog`, `dialog-xl`) → **Áp dụng sao chép** → M5 Xác nhận sao chép (`confirm`, `dialog-md`); **Áp dụng** → M3 Xác nhận áp dụng (`confirm`, `dialog-md`); **Xoá giá** → M4 Xác nhận xoá giá (`confirm`, `dialog-md`, nguy hiểm). Nút **Lịch sử** mở nhật ký thao tác của lõi. Không có màn xem riêng (D11): lưới đã là màn đọc, không có bản ghi nhiều trường hay dữ liệu con 1-N để xem riêng.

**M1 — Giá theo ngày.** Đầu trang: tiêu đề, nút `Sao chép giá`, `Lịch sử`, trợ giúp; không có Xuất / Nhập Excel (SRS "không có xuất file hay in"). Hàng lọc (một hàng, ô cỡ nhỏ, rộng theo nội dung): Từ ngày* · Đến ngày* (điền sẵn hôm nay, UTC+7) · Loại phòng* (chọn nhiều, kèm liên kết "Chọn tất cả" / "Bỏ tất cả") · Nhóm nguồn khách* (chọn một; nhóm chưa có giá ghi "(chưa có giá)") · `Tìm kiếm` (chính; khoá khi đang tải) · `Xóa lọc` (nút biểu tượng). *Khối "Giá mới"* (chỉ hiện sau khi Tìm kiếm thành công): dải "Áp cho thứ" gồm bảy ô tick Thứ hai … Chủ nhật (bật sẵn cả bảy); ô số "Giá áp dụng chung"; bảng "Giá theo loại phòng" mỗi loại phòng đang hiển thị một ô số "Giá riêng" (trống nghĩa là lấy giá chung); nút `Lưu tạm` (phụ), `Áp dụng` (chính; khoá tới khi Lưu tạm thành công và khoá khi đổi ô chọn), `Xoá giá` (nguy hiểm, ở cuối; khoá khi lưới chưa tải); ghi chú "Lưu tạm chỉ tính trên màn hình, chưa ghi vào hệ thống". *Lưới*: hàng là loại phòng (cột đầu cố định, sắp theo `Order` rồi `Code` [AI đề xuất]), cột là từng ngày (tiêu đề hai dòng: thứ và dd/MM), ô là giá có phân tách nghìn, chữ thường không đỏ; ô chưa có bản ghi hiện "—" (khác ô giá 0); Thứ bảy và Chủ nhật nền khác; cuộn ngang khi hẹp, cột loại phòng dính trái. Sau Lưu tạm, ô đổi hiện giá mới kèm viền và biểu tượng (không chỉ dựa vào màu), tooltip "Giá hiện có → giá mới"; ô giá bất thường thêm biểu tượng cảnh báo; chú giải dưới lưới. Trạng thái: chưa Tìm kiếm: "Chọn khoảng ngày, loại phòng, nhóm nguồn khách rồi bấm Tìm kiếm"; đang tải: lớp phủ tải trên lưới; lỗi tải: "Thử lại"; cảnh báo nhóm chưa có giá hiện dải cảnh báo trên lưới (không chặn); khách sạn chưa có loại phòng hoặc nhóm đang Sử dụng: ô chọn trống kèm câu dẫn tới danh mục tương ứng [AI đề xuất].

**M2 — Hộp sao chép giá (`dialog-xl`).** Một `form-dialog` có hai vùng. *Vùng tham số* (2 cột, hai nhóm có tiêu đề): "Nguồn": Chép từ nhóm*, Từ ngày nguồn*, Đến ngày nguồn* (tối đa 92 ngày); "Đích": Chép đến nhóm*, Từ ngày đích* (kèm dòng chỉ đọc "Đến ngày đích: dd/MM/yyyy" tự tính), Loại phòng* (chọn nhiều, Chọn tất cả / Bỏ tất cả); "Điều chỉnh": Điều chỉnh (nhóm nút: Không điều chỉnh · Theo phần trăm · Theo số tiền, mặc định không), Hướng (Cộng · Trừ; chỉ hiện khi có điều chỉnh), Giá trị (số; bắt buộc khi có điều chỉnh), Ô đích đã có giá (nhóm nút: Bỏ qua · Ghi đè, mặc định Bỏ qua). *Vùng xem trước* (hiện sau Xem trước): dải tóm tắt "Tạo mới N · Cập nhật N · Bỏ qua N · Lỗi N", bảng 8 cột (STT · Loại phòng · Ngày nguồn · Ngày đích · Giá nguồn · Giá đích hiện có · Giá mới · Trạng thái (pill: `TAO_MOI` "Tạo mới", `CAP_NHAT` "Cập nhật", ba loại bỏ qua xám kèm lý do, hai loại lỗi đỏ)), phân trang 50 dòng (tối đa 100). Nút: `Xem trước` (chính khi chưa có xem trước; khoá khi đang tải), `Áp dụng sao chép` (chính khi đã xem trước; khoá khi chưa xem trước, còn ô lỗi, không có ô cần ghi hoặc đang xử lý), `Đóng` (dấu × và nút; bỏ bảng xem trước, không ghi). Đổi một tham số: bảng xem trước biến mất, `Áp dụng sao chép` khoá lại. Lỗi nhập hiện dưới đúng ô; thông điệp của R-04-01-30 hiện dưới ô tương ứng.

**M3 / M4 / M5 (hộp xác nhận).** M3 (`confirm`, md, thuận): "Áp dụng giá mới cho N ô?", câu "Giá mới chỉ áp cho đơn tạo sau lúc này; đơn đã đặt giữ giá đã chốt", khi có ô bất thường thêm "Có K ô giá bất thường" và bảng ba ô đầu (loại phòng · ngày · giá hiện có · giá mới); nút `Áp dụng` / `Huỷ`. M4 (`confirm`, md, nguy hiểm): "Xoá giá N ô?", câu "Các ô trở thành chưa có giá; đơn đã đặt giữ nguyên giá; ngày bị xoá sẽ báo thiếu giá khi đặt phòng mới", nút `Xoá giá` (nguy hiểm, không nhận tiêu điểm mặc định) / `Huỷ`. M5 (`confirm`, md, thuận): "Áp dụng sao chép giá?", "Tạo mới N ô, cập nhật M ô; giá mới chỉ áp cho đơn tạo sau lúc này, đơn đã đặt giữ giá đã chốt", nút `Áp dụng sao chép` / `Huỷ`. Thành công của Áp dụng, Sao chép giá, Xoá giá: thông báo nhanh; từ chối xác nhận: không thông báo.

**Hình phác (M1 / M2).**
```
 M1  Giá theo ngày                                        [Sao chép giá] [Lịch sử]
 Từ ngày [16/11/2026] Đến ngày [22/11/2026] Loại phòng [Deluxe, Suite v] Nhóm [Khách lẻ v] [Tìm kiếm]
 Áp cho thứ: [x]T2 [x]T3 [x]T4 [x]T5 [x]T6 [x]T7 [x]CN      Giá áp dụng chung [ 700,000 ]
 Giá riêng:  Deluxe [        ]   Suite [ 1,000,000 ]           [Lưu tạm] [Áp dụng] [Xoá giá]
 Loại phòng |  T2    |  T3    |  T4    |  T5    |  T6    |  T7*   |  CN*
            | 16/11  | 17/11  | 18/11  | 19/11  | 20/11  | 21/11  | 22/11
 Deluxe     | 700,000▲| 500,000|  —     | 500,000| 500,000| 700,000▲| 500,000
 Suite      |1,000,000▲| 800,000| 800,000| 800,000| 800,000|1,000,000▲| 800,000
 ▲ đổi chờ Áp dụng · — chưa có giá · * T7, CN nền khác

 M2 (xl)  Sao chép giá
 Chép từ nhóm* [Khách lẻ v]  Từ* [01/11] Đến* [30/11]   Chép đến nhóm* [Công ty v]  Từ ngày đích* [01/12] (đến 30/12)
 Loại phòng* [Deluxe, Suite v]  Điều chỉnh (Không | Phần trăm | Số tiền)  Hướng (Cộng|Trừ)  Giá trị [ 5 ]  Ô đích đã có giá (Bỏ qua | Ghi đè)
 Tạo mới 55 · Cập nhật 0 · Bỏ qua 5 · Lỗi 0
 STT Loại phòng Ngày nguồn Ngày đích Giá nguồn Giá đích Giá mới Trạng thái
  1  Deluxe     01/11      01/12     500,000   —        525,000 Tạo mới
                                                [Đóng] [Xem trước] [Áp dụng sao chép]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-04-01-1 | M1 là trang riêng theo khuôn `analytics-dashboard` tĩnh (hàng lọc → khối nhập → khối bảng chỉ đọc, hành động ở đầu khối); lưới ma trận vẽ bằng bảng chỉ đọc `g-simple-table` với `columns` sinh lúc chạy từ khoảng ngày (cột loại phòng cố định + mỗi ngày một cột, ô tuỳ biến cho tô màu xem trước). Khung chưa có kiểu ma trận: tệp khai báo màn khai cột cố định nên cần ngoại lệ có tên cho "cột sinh lúc chạy" (chưa kiểm khả thi và gate) | (A) Bảng dài dạng `list`: mỗi dòng là một cặp (loại phòng, ngày) với cột cố định Ngày, Thứ, Loại phòng, Giá hiện có, Giá sau Lưu tạm, Trạng thái; đúng khung, tìm lọc ở tiêu đề cột, nhưng mất hình ma trận SRS (tối đa số loại phòng × 92 dòng, phân trang máy khách trái SRS "trả trọn một lần"). (B) Mở ma trận trong hộp `fullscreen` từ một danh sách tóm tắt: thêm một màn |
| UI-04-01-2 | Bảng "Giá theo loại phòng" là khối nhập riêng phía trên lưới, mỗi loại phòng đang hiển thị một ô số "Giá riêng" (số ô theo lựa chọn Loại phòng, sinh lúc chạy — chưa kiểm) | Cột "Giá riêng" nằm ngay trong lưới (ô nhập trong bảng): khung bảng chỉ đọc không cho sửa tại chỗ, phải dựng điều khiển mới. Hoặc bỏ Giá riêng, chỉ còn Giá áp dụng chung và làm từng loại phòng một lượt (trái D89 của SRS) |
| UI-04-01-3 | Điều kiện Tìm kiếm là hàng lọc có nút `Tìm kiếm` (không phải ô lọc ở tiêu đề cột của luật L4), vì mỗi lần Tìm kiếm là một truy vấn lưới có điều kiện bắt buộc và tạo ngữ cảnh khoá ba nút (BR-M04-018, BR-M04-093); màn này không phải `list` | Tự chạy lại khi đổi ô lọc, bỏ nút Tìm kiếm: trái chữ SRS và làm ngữ cảnh khoá nút mất ý nghĩa |
| UI-04-01-4 | Ô chọn nhóm có nhãn "(chưa có giá)" sau tên nhóm (BR-M04-065 a): nhãn động theo dữ liệu trong danh sách chọn, chưa kiểm ô chọn có hỗ trợ | Không nhãn trong ô chọn, chỉ giữ cảnh báo sau Tìm kiếm (BR-M04-065 b): mất gợi ý trước khi chọn |
| UI-04-01-5 | Hộp Sao chép giá là MỘT `form-dialog` `dialog-xl` chứa cả vùng tham số và vùng xem trước (không dùng `wizard`: 0 module nghiệp vụ dùng, chưa có wrapper); bảng xem trước phân trang ở máy chủ (chưa kiểm một `form-dialog` chứa lưới phân trang) | Hai hộp nối nhau (nhập › xem trước); hoặc `wizard` hai bước: cần xác nhận có consumer và dựng wrapper |
| UI-04-01-6 | Giữ đúng nhãn SRS `Lưu tạm` và `Áp dụng`, kèm ghi chú "Lưu tạm chỉ tính trên màn hình, chưa ghi vào hệ thống" (tên dễ gợi ý là đã lưu) | Đổi `Lưu tạm` thành "Tính trước" hoặc "Xem trước giá": rõ nghĩa hơn nhưng lệch SRS và mọi chỗ dẫn mã `M04-F01-STAGE` |
| UI-04-01-7 | Có nút `Xoá giá` theo SRS; SRS còn mở OQ-M04-006 (bản cũ không có nút, ghi 0 để xoá) | Bỏ nút `Xoá giá`: ô chỉ ghi đè, không đưa về chưa có giá; phải sửa BR-M04-019, BR-M04-024 và bỏ mã `M04-F01-DELETE` |
| UI-04-01-8 | Không có Xuất / Nhập Excel (SRS không có xuất file hay in; điểm chung C3), có nút `Lịch sử` | Thêm `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export`; ngoài SRS |
| UI-04-01-9 | Ô giá và ô tô màu xem trước phân biệt bằng viền và biểu tượng chứ không chỉ màu; chữ giá thường (không đỏ như `cellMoney`) | Dùng màu nền thuần: dễ nhìn nhưng người mù màu không phân biệt |
| UI-04-01-10 | M1 là một mục menu riêng "Giá theo ngày" trong nhóm "Bảng giá" của khách sạn đang mở (khách sạn lấy từ ngữ cảnh A-10, thay "chọn khách sạn khi vào chức năng" của SRS D13) | Gom ba chức năng bảng giá thành một trang ba tab: chưa kiểm `g-tabs` chứa lưới ma trận; vị trí menu do dev chốt |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), gồm mười điểm ở bảng trên, đặc biệt UI-04-01-1 và UI-04-01-2 (khung FE chưa có lưới ma trận).
- OQ-M04-001 (SRS, khoảng giá hợp lệ): đang dùng số nguyên đồng 0 đến 9999999999999, giá 0 hợp lệ kèm cảnh báo mềm, CHECK ở `TicketPriceForDay`; còn mở nên F-04-01 là `de-xuat`.
- OQ-M04-005 (SRS, hiệu lực theo khoảng thời gian): đang dùng "không có hiệu lực theo thời gian" (giá gắn ngày cụ thể, sửa là ghi đè).
- OQ-M04-006 (SRS, hiển thị và xoá ô chưa có giá): đang dùng Tìm kiếm chỉ đọc, ô trống khác giá 0, thêm nút Xoá giá (`M04-F01-DELETE`).
- OQ-M04-015 (SRS, mặc định của Sao chép giá): đang dùng bỏ qua ô đích đã có giá (có lựa chọn Ghi đè), tối đa 92 ngày nguồn, làm tròn nửa lên, chỉ cho bộ giá ngày, máy chủ tính lại bằng mã băm.
- OQ-M04-018 (SRS, VW-08 dạng khoảng ngày): đang dùng tính cả hai đầu, tối đa 720 ngày, ngày thiếu giá vẫn có dòng `THIEU_GIA`, vượt thì từ chối không cắt.
- OQ-M04-021 (SRS, ngưỡng cảnh báo giá bất thường): đang dùng hằng 50,000,000 cố định ở đợt 1; cần ngưỡng theo khách sạn thì MOD-02 thêm cấu hình.
- Nhật ký đổi giá trị: SRS ghi `AuditLog` (INV-21, BR-M04-057) nhưng PMS không có bảng đó; theo A-67 mỗi trường đổi là một dòng `adm.Log` (chưa thêm bảng, chưa sửa lõi). Dấu vết "một dòng mỗi trường" cho 368 ô (4 loại phòng × 92 ngày) là tới khoảng 736 dòng một lệnh: nếu chậm thì xét ghi gộp [AI đề xuất].
- SRS không dùng DC-13 và DC-08 cho các lệnh ghi giá (xem Tác động bảng): nếu dev muốn Sao chép giá chạy qua `BatchOperation` thì phải sửa SRS và tệp này.
- Thứ tự hàng của lưới (`RoomType.Order` rồi `Code`) và chữ các câu cảnh báo không có ở SRS là [AI đề xuất].
