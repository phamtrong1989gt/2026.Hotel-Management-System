---
id: F-03-02
name: Đối tác
module: CustomerPartner
module_no: 3
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §4 §2.12, doc/modules/MOD-03_khach-hang-doi-tac/04_F02_doi-tac.md, doc/modules/MOD-03_khach-hang-doi-tac/01_quy-tac-chung.md, A-10, A-56, A-59, A-60, A-65, A-67, A-68, Q-60, DC-12, DC-14, VW-09, XF-01, XF-14, GATE-09, INV-10, INV-37, D75, D76, D88, D89, D93, OQ-M03-001, OQ-M03-002, OQ-M03-005, OQ-M03-006, OQ-M03-007, OQ-M03-010, OQ-M03-011, OQ-M03-035, OQ-M03-047]
tables:
  - sql-table/Partner.sql | doc-ghi
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/PartnerReceipt.sql | chi-doc
  - sql-table/EInvoice.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: []
open: []
---

# F-03-02 — Đối tác

> **Thuật ngữ:** «nhóm nguồn khách» (`PartnerGroup`) giữ trong đặc tả — **hiển thị: Nhóm đối tác** (dev chốt 2026-12-03, Q1 — `modules/Reservation/_session/decisions.md` #93; câu báo lỗi / nhật ký / tiêu đề cột xuất của BE đã đổi chữ, tên mã / mã lỗi / tên cột giữ nguyên).

## Mục tiêu
Quản lý đối tác của MỘT khách sạn: bên đặt hoặc bên chịu trách nhiệm giá (doanh nghiệp, đại lý, OTA, hoặc một cá nhân khách quen), kèm đối tác mặc định "Khách lẻ" của khách sạn đó. Mỗi đối tác thuộc đúng một nhóm nguồn khách (F-03-01), nhóm này là chính sách giá mặc định của đơn; đối tác KHÔNG phải người ở phòng (đó là khách hàng, F-03-03). Có tra cứu doanh nghiệp theo mã số thuế để điền sẵn tên và địa chỉ. Là danh mục cấu hình (không đổi trạng thái hồ sơ, không thuộc key nào ở tệp luồng; luồng 12, §4); đối tác của hai khách sạn là hai bản ghi độc lập (D75).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên theo tệp luồng (SRS còn ghi Lễ tân và Kế toán; luồng phẳng D12 nên chưa chặn ai; quyền theo `Controller/Action` ở SSO, A-09).
- Đã có khách sạn đang mở (A-10). "Khách sạn chọn lúc mở" của SRS = khách sạn đang mở: là khách sạn GHI của chức năng và không đổi trong chức năng.
- Khách sạn đang mở có ít nhất một nhóm nguồn khách đang Sử dụng (F-03-01) để chọn khi thêm đối tác.
- Dịch vụ tra cứu doanh nghiệp theo mã số thuế là dịch vụ ngoài hệ thống (R-03-02-15).

## Luồng chính
**Xem danh sách** (M03-F02-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) đối tác của khách sạn đang mở, sắp theo `Id` giảm dần [theo mặc định OQ-M03-010]; khách sạn chưa có đối tác mặc định thì hiện dải cảnh báo ở đầu danh sách (R-03-02-27).
2. Người dùng tìm theo `Code`, `Name`, `TaxCode`, `Email`, `Phone` hoặc `Address`, lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng), đổi trang / số dòng (tối đa 100) hoặc bấm tiêu đề cột. Không có bộ lọc theo nhóm nguồn khách dù cột nhóm có hiện [OQ-M03-002].
3. Người dùng đổi ô Khách sạn ở bộ lọc để xem đối tác của khách sạn khác (mỗi lần MỘT khách sạn, chỉ khách sạn Sử dụng): khác khách sạn đang mở thì màn CHỈ ĐỌC, hiện nhãn "Đang xem khách sạn <tên> (chỉ đọc)" và khoá mọi nút ghi kể cả nút tra cứu mã số thuế (BR-M03-138).

**Thêm** (M03-F02-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống; chọn Nhóm nguồn khách trước (chỉ nhóm đang Sử dụng của khách sạn), công tắc Trạng thái bật.
2. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ. Thiếu mã số thuế, thiếu địa chỉ hoặc mã số thuế không đủ 10 hoặc 13 chữ số: cảnh báo mềm dưới ô, không chặn Lưu (R-03-02-13).
3. Bấm Lưu: máy chủ kiểm khách sạn của lệnh, bắt buộc, độ dài, định dạng email, nhóm cùng khách sạn đang Sử dụng, rồi trùng `Code`; có lỗi thì hiện dưới đúng trường, không ghi.
4. Máy chủ tìm đối tác trùng mềm (trùng `Name`, hoặc `TaxCode`, hoặc `Phone`): có thì hiện hộp cảnh báo liệt kê từng đối tác trùng với hai nút Dùng đối tác này (huỷ việc thêm, không ghi) và Vẫn tạo mới (ghi).
5. Ghi: `HotelId`, `CreatedDate`, `CreatedUser`; lõi ghi nhật ký; `IsDefault` do hệ thống đặt (R-03-02-22); đóng hộp thoại và nạp lại danh sách [theo mặc định OQ-M03-010].

**Tra cứu theo mã số thuế** (M03-F02-LOOKUP_TAX)
1. Nút kính lúp cạnh ô `TaxCode` chỉ bật khi ô có giá trị; rời ô KHÔNG tự gọi tra cứu.
2. Bấm nút: hệ thống gọi dịch vụ tra cứu doanh nghiệp theo mã số thuế. Tìm thấy: ghi đè `Name` và `Address`, hiện "Tìm thấy đơn vị {tên}". Không tìm thấy hoặc dịch vụ lỗi: hiện "Không tra cứu được mã số thuế, vui lòng nhập tay", giữ form.
3. `Name` và `Address` vẫn sửa tay được sau tra cứu.

**Sửa** (M03-F02-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại; `Email` cũ sai dạng thì hiện cảnh báo "Email cũ sai dạng, hãy sửa hoặc xoá" ở ô.
2. Đổi trường (kể cả `Code`, nhóm, trạng thái), bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi. Đối tác mặc định: công tắc Trạng thái khoá.
3. Máy chủ chỉ kiểm trùng mềm khi `Name`, `TaxCode` hoặc `Phone` đã đổi so với giá trị đang lưu: có trùng thì hiện hộp cảnh báo với nút Vẫn lưu (ghi) và Quay lại (không ghi, giữ form sửa).
4. Ghi: `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký; đóng hộp thoại, nạp lại danh sách. Đổi nhóm KHÔNG đổi nhóm của các đơn đã có (R-03-02-17).

**Xoá** (M03-F02-DELETE)
1. Bấm Xoá trong hộp thoại sửa (ẩn với đối tác mặc định): hệ thống đếm `Reservation` tham chiếu đối tác (DC-12).
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; chuyển sang Ngừng sử dụng thay vì xoá.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-03-02-1 | Mọi thao tác ghi chỉ xử lý khách sạn đang mở: máy chủ đối chiếu `HotelId` của lệnh với `HotelId` của bản ghi và từ chối khi sai (kể cả gọi thẳng API); `HotelId` bất biến sau khi tạo. | BR-M03-001, BR-M03-136, A-10 |
| R-03-02-2 | Ô Khách sạn ở bộ lọc cho xem đối tác của khách sạn khác, mỗi lần MỘT khách sạn Sử dụng (VW-07); khác khách sạn đang mở thì màn chỉ đọc: khoá Thêm mới, Sửa, Xoá, tra cứu mã số thuế, Lưu, Vẫn tạo mới, Vẫn lưu và hiện "Đang xem khách sạn <tên> (chỉ đọc)". Máy chủ vẫn từ chối lệnh ghi mang `HotelId` khác khách sạn đang mở. **ĐỔI 2026-12-28 theo dev (A-243):** máy chủ chỉ cho xem khách sạn đang Sử dụng mà người dùng CÓ VAI TRÒ (danh sách chọn cũng vậy); khách sạn khác thì từ chối «Khách sạn không hợp lệ», cùng một câu với khách sạn không tồn tại hay đã Ngừng. | BR-M03-138, D76, OQ-M03-036 (đã đóng), A-243 |
| R-03-02-3 | `PartnerGroupId` bắt buộc và là ô chọn đầu tiên khi thêm; mỗi đối tác thuộc đúng một nhóm, không có đối tác rời. Danh sách chọn chỉ có nhóm đang Sử dụng của khách sạn đang mở; máy chủ từ chối `PartnerGroupId` của khách sạn khác hoặc nhóm không tồn tại và không ghi (INV-37). Khi sửa mà ĐỔI nhóm thì nhóm mới cũng PHẢI đang Sử dụng, kể cả đối tác mặc định (dev 2026-12-09; nhóm đang chứa đối tác mặc định không ngừng được — R-03-01-23). | BR-M03-017, BR-M03-136, INV-37 |
| R-03-02-4 | `Code` bắt buộc, tối đa 50 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu (CHECK ở DB: không rỗng, đã bỏ khoảng trắng đầu cuối). | BR-M03-018, A-60, [AI đề xuất] (bỏ khoảng trắng ở máy chủ) |
| R-03-02-5 | `Code` duy nhất vĩnh viễn trong MỘT khách sạn, chặn cứng, kể cả đối tác đã Ngừng sử dụng; so không phân biệt hoa thường sau khi bỏ khoảng trắng đầu và cuối; trùng thì từ chối với "Mã đã tồn tại" dưới trường `Code`, không ghi; khi sửa loại trừ chính đối tác đang sửa và `Code` không bị khoá. Ràng buộc duy nhất thường, KHÔNG lọc theo `Status`. | BR-M03-019, INV-10, A-60 |
| R-03-02-6 | `Name` bắt buộc, tối đa 200 ký tự; bỏ khoảng trắng đầu và cuối trước khi kiểm và lưu. | BR-M03-020, A-60, [AI đề xuất] (bỏ khoảng trắng ở máy chủ) |
| R-03-02-7 | `Name` KHÔNG bị chặn cứng khi trùng: hai chi nhánh cùng tên hoặc hai cá nhân trùng tên là hợp lệ; trùng `Name` chỉ gây cảnh báo mềm (không có chỉ mục duy nhất cho `Name`). | BR-M03-021, INV-10 |
| R-03-02-8 | Khi THÊM, máy chủ tìm đối tác khác cùng `HotelId` (kể cả đã Ngừng sử dụng) có `Name` trùng (không phân biệt hoa thường, bỏ khoảng trắng đầu và cuối), hoặc `TaxCode` trùng (khi có nhập), hoặc `Phone` trùng (khi có nhập); khớp MỘT trong ba là đủ. Phạm vi một khách sạn. | BR-M03-022, QĐ #29, OQ-M03-005 [CẦN XÁC NHẬN] |
| R-03-02-9 | Có đối tác trùng lúc thêm thì hiện hộp cảnh báo liệt kê từng đối tác trùng (`Code`, `Name`, `TaxCode`, `Phone`, `CreatedDate`) với hai nút: Dùng đối tác này (huỷ việc thêm, không ghi) và Vẫn tạo mới (ghi). Cảnh báo KHÔNG tự chặn: ghi hay không chỉ theo nút người dùng chọn. | BR-M03-023, QĐ #29 |
| R-03-02-10 | Khi SỬA chỉ kiểm trùng mềm khi `Name`, `TaxCode` hoặc `Phone` đã đổi so với giá trị đang lưu, loại trừ chính đối tác đang sửa; có trùng thì hiện hộp cảnh báo với nút Vẫn lưu (ghi) và Quay lại (không ghi, giữ form). | BR-M03-024, OQ-M03-005 [CẦN XÁC NHẬN] |
| R-03-02-11 | `TaxCode` không bắt buộc, tối đa 20 ký tự (bằng giới hạn người mua của hoá đơn, `BuyerTaxCode` của MOD-09); quá 20 ký tự thì nút Lưu khoá, hiện "Tối đa 20 ký tự" và máy chủ từ chối kể cả gọi thẳng API. `Phone` không bắt buộc, tối đa 20; `Email` không bắt buộc, tối đa 100; `Address` không bắt buộc, tối đa 200 ký tự. | BR-M03-025, BR-M03-170, D89, OQ-M03-007 [CẦN XÁC NHẬN] (phần `Address`) |
| R-03-02-12 | `Email` có nhập thì PHẢI có dạng địa chỉ email (cùng định nghĩa với khách và MOD-14): bỏ khoảng trắng hai đầu, đúng một ký tự `@`, phần trước và sau `@` không rỗng, phần sau `@` có ít nhất một dấu chấm và không bắt đầu hoặc kết thúc bằng dấu chấm; sai thì nút Lưu khoá và máy chủ từ chối "Email không hợp lệ". Đối tác có từ trước với `Email` sai dạng: cảnh báo "Email cũ sai dạng, hãy sửa hoặc xoá" khi mở sửa, lưu được khi `Email` không đổi, chặn khi đổi sang giá trị sai dạng. | BR-M03-026, BR-M03-046, OQ-M03-011, OQ-M03-047 [CẦN XÁC NHẬN] |
| R-03-02-13 | Khi lưu (thêm hoặc sửa) đối tác không phải đối tác mặc định: thiếu `TaxCode` hoặc thiếu `Address` (sau khi cắt khoảng trắng) thì dưới ô thiếu hiện cảnh báo mềm "Sẽ phải nhập tay khi lập hoá đơn"; `TaxCode` có nhập mà không gồm đúng 10 hoặc đúng 13 chữ số (bỏ khoảng trắng và dấu gạch nối khi đếm) thì dưới ô `TaxCode` hiện "Mã số thuế không đủ 10 hoặc 13 chữ số, hãy kiểm tra". Cảnh báo KHÔNG chặn Lưu và không cần xác nhận thêm. | BR-M03-171, D88, D89 |
| R-03-02-14 | Nút tra cứu mã số thuế chỉ bật khi ô `TaxCode` có giá trị; hệ thống KHÔNG tự gọi tra cứu khi người dùng rời ô; nút khoá khi màn chỉ đọc. `TaxCode` không bắt buộc vì đối tác có thể là cá nhân: đối tác loại cá nhân (không `TaxCode`) là hợp lệ và được tạo từ hồ sơ khách ở F-03-03 (BR-M03-183). | BR-M03-027, BR-M03-138, D93 |
| R-03-02-15 | Tra cứu tìm thấy đơn vị: ghi đè THẲNG `Name` và `Address` bằng dữ liệu trả về (cắt về giới hạn độ dài của từng trường) và hiện "Tìm thấy đơn vị {tên}". Dịch vụ tra cứu là dịch vụ ngoài hệ thống (dịch vụ tra cứu doanh nghiệp theo mã số thuế của cơ quan thuế, như bản cũ). | BR-M03-028, OQ-M03-006 [CẦN XÁC NHẬN] |
| R-03-02-16 | Tra cứu không tìm thấy hoặc dịch vụ ngoài lỗi KHÔNG chặn: hiện "Không tra cứu được mã số thuế, vui lòng nhập tay", giữ nguyên form; `Name` và `Address` vẫn sửa tay được sau tra cứu. | BR-M03-029 |
| R-03-02-17 | Đổi `PartnerGroupId` của đối tác KHÔNG hồi tố các `Reservation` đã có: đơn lưu `PartnerGroupId` riêng và giữ nguyên; nhóm mới chỉ áp cho đơn tạo hoặc sửa từ lúc đổi. | BR-M03-030, DB Phần C Nguyên tắc 6 |
| R-03-02-18 | `Status` mặc định true (Sử dụng) khi thêm. | BR-M03-031, OQ-M03-002 [CẦN XÁC NHẬN] |
| R-03-02-19 | Đối tác Ngừng sử dụng bị ẩn khỏi danh sách chọn đối tác khi tạo đơn mới và vẫn hiện đúng ở đơn và báo cáo cũ. | BR-M03-032 |
| R-03-02-20 | Xoá: đếm bằng DC-12 `Reservation` (MOD-06) có `PartnerId` bằng `Id` đối tác, `PartnerReceipt.PartnerId` (MOD-08) và `EInvoice.BuyerSourceId` với `BuyerSourceType` 1 = đối tác (MOD-09; dev 2026-12-09: đối tác đang là người mua trên hoá đơn điện tử không xoá được, mọi trạng thái hoá đơn); cùng phép đếm dùng cho Xoá hàng loạt và đếm tham chiếu; đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng (xoá thật chỉ dùng cho đối tác tạo nhầm chưa từng dùng). Đếm cả `ChannelConnection.PartnerId`: đang làm mặc định cho đơn từ Hotel Link thì cũng không xoá được (R-16-02-9). | BR-M03-033, DC-12, A-255 |
| R-03-02-21 | Đếm bằng 0 thì luôn hiện hộp thoại xác nhận rồi xoá thật; từ chối thì không xoá, giữ hộp sửa. | BR-M03-034 |
| R-03-02-22 | Mỗi khách sạn có tối đa MỘT đối tác mặc định "Khách lẻ" (`IsDefault` true; mọi đối tác khác false): khi tạo đối tác có `Code` "KHACH_LE" (so như `Code` ở R-03-02-5: không phân biệt hoa thường, bỏ khoảng trắng đầu cuối, nên " Khach_le " cũng tính) ở khách sạn chưa có đối tác mặc định, hệ thống đặt `IsDefault` true; KHÔNG có đường nào khác bật `IsDefault` (form không có ô này). DB giữ chỉ mục duy nhất lọc `IsDefault` = 1 theo `HotelId` làm lưới an toàn (Q-60 (1)). | BR-M03-035, OQ-M03-035 [CẦN XÁC NHẬN], Q-60 |
| R-03-02-23 | ĐỔI theo A-107 (2026-11-29): khi khách sạn được tạo, hệ thống TỰ nạp nhóm «Khách lẻ» và đối tác «Khách lẻ» (`IsDefault` true) cùng bộ chuẩn (bên nhận EV-18 của MOD-02, cùng giao dịch tạo khách sạn); khách sạn tạo TRƯỚC ngày này nạp bằng script. Trước đây: Hệ thống KHÔNG tự tạo đối tác (và nhóm) "Khách lẻ" khi khách sạn mới được tạo: quản trị viên tạo tay nhóm "Khách lẻ" rồi đối tác "Khách lẻ" ở TỪNG khách sạn; không có nút tạo nhanh bộ mặc định; không có đối tác mặc định thì không tạo được đơn (XF-01 bước 7). VW-09 công bố cột `IsDefault` để MOD-08 nhận biết đơn có đối tác khác Khách lẻ hay không (GATE-09). | BR-M03-035, XF-01 bước 7, GATE-09, D75, OQ-M03-035 |
| R-03-02-24 | Đối tác mặc định KHÔNG được xoá và KHÔNG được chuyển sang Ngừng sử dụng (nút Xoá ẩn, công tắc Trạng thái khoá; DB có CHECK `IsDefault` = 0 hoặc `Status` = 1); `Name`, `Phone`, `Email`, `Address`, `TaxCode` của đối tác này vẫn sửa được. | BR-M03-036, Q-60 |
| R-03-02-25 | VW-09 tìm nhanh đối tác cho module khác (MOD-06): truy vấn bắt buộc kèm `HotelId` (thiếu thì từ chối), trả tối đa 20 đối tác đầu của khách sạn đó có `Status` true khớp chuỗi nhập ở `Code`, `Name`, `Email`, `Phone` hoặc `Address`; mỗi dòng kèm `PartnerGroupId`, tên nhóm, `TaxCode`, `IsDefault`. | BR-M03-037, OQ-M03-010 [CẦN XÁC NHẬN], VW-09 |
| R-03-02-26 | VW-09 công bố `Name`, `TaxCode`, `Address`, `Email`, `Phone` của đối tác để MOD-09 chép snapshot người mua; đổi đối tác sau đó không đổi hoá đơn đã lập. VW-09 dạng liệt kê (mọi đối tác của khách sạn kể cả `Status` false, mỗi dòng mang `Status`, phân trang mặc định 50, tối đa 100) và dạng tra theo `Id` kèm `HotelId` (kể cả `Status` false; mã không thuộc khách sạn trả "Dữ liệu không tồn tại") chỉ công bố nhóm cột (a) của đối tác. | BR-M03-038, BR-M03-173, BR-M03-071, DC-14 |
| R-03-02-27 | Khách sạn đang xem chưa có đối tác mặc định (không có đối tác `IsDefault` true) thì danh sách hiện dải cảnh báo "Khách sạn chưa có đối tác mặc định Khách lẻ: chưa tạo được đơn. Hãy tạo đối tác mới có mã KHACH_LE; nếu một đối tác thường đã mang mã KHACH_LE thì đổi mã đối tác đó trước rồi mới tạo được đối tác mặc định."; dải ẩn khi đã có; hiện cả khi màn chỉ đọc nhưng khi đó không kèm lối tạo; chỉ nhắc, không chặn thao tác nào. | BR-M03-172, BR-M03-035, D89, dev chốt 2026-11-26 (câu cảnh báo) |
| R-03-02-28 | Ẩn danh hoá chỉ áp cho khách; đối tác KHÔNG có nút Ẩn danh hoá. Đối tác là cá nhân cần xoá dữ liệu cá nhân thì chuyển sang Ngừng sử dụng và xử lý thủ công theo hướng dẫn của pháp chế. | BR-M03-107, GAP-23 |
| R-03-02-29 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo; `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. Không có dữ liệu khởi tạo. | BR-M03-039, A-59, A-68 |
| R-03-02-30 | Mỗi thao tác thêm, sửa, xoá sinh nhật ký thao tác do lõi ghi vào `adm.Log` cùng giao dịch với bản ghi; nhật ký đổi giá trị: MỘT dòng mỗi trường đổi (`Action` = "trường: cũ → mới"), `ObjectType` / `ObjectId` = chức năng / bản ghi, `DepartmentId` = khách sạn. NGOẠI LỆ: thao tác hàng loạt (Xoá hàng loạt, Đặt Sử dụng, Đặt Ngừng sử dụng — R-03-02-35) chỉ ghi MỘT dòng nhật ký tổng kết của khung xử lý lô, không ghi từng dòng / từng trường. | BR-M03-002, A-67, A-56, dev chốt 2026-11-26 (ngoại lệ hàng loạt) |
| R-03-02-31 | Danh sách phân trang, tìm `Code`, `Name`, `TaxCode`, `Email`, `Phone`, `Address` (chứa chuỗi, không phân biệt hoa thường), lọc `Status`, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100; thứ tự mặc định `Id` giảm dần; KHÔNG có bộ lọc theo nhóm nguồn khách. | LF-M03-01, M03-F02-VIEW, DC-14, OQ-M03-010, OQ-M03-002 [CẦN XÁC NHẬN] |
| R-03-02-32 | Không có cột `Note` cho đối tác dù giao diện cũ có ô ghi chú; `Address` giữ 200 ký tự theo từ điển dữ liệu (`Hotel.Address` là 1000, SRS không nói có chủ đích). | OQ-M03-001, OQ-M03-007 [CẦN XÁC NHẬN] |
| R-03-02-33 | Xuất Excel (`POST /Export`, quyền riêng `Export`), CHỈ khách sạn đang mở: đang xem khách sạn khác thì khoá nút và máy chủ từ chối; cột Mã, Tên, Nhóm nguồn khách, Mã số thuế, Điện thoại, Email, Địa chỉ, Trạng thái, Ngày tạo, Ngày sửa; toàn bộ theo bộ lọc hoặc đã chọn. Đảo ghi chú SRS «không có xuất file». | dev chốt 2026-11-26 (gen-module 16 19 20 24: «chốt hết theo đề xuất») |
| R-03-02-34 | Nhập Excel (quyền `Edit`), chỉ THÊM mới vào khách sạn đang mở (không lấy `HotelId` từ tệp): cột Mã*, Tên*, Mã nhóm nguồn khách*, Mã số thuế, Điện thoại, Email, Địa chỉ, Trạng thái; mỗi dòng áp quy tắc của thao tác Thêm; trùng `Code` (trong CSDL hoặc trong tệp) là LỖI dòng; trùng Tên / Mã số thuế / Điện thoại (R-03-02-7, R-03-02-8) và thiếu Mã số thuế hoặc Địa chỉ (R-03-02-13) chỉ CẢNH BÁO, vẫn nhập. | dev chốt 2026-11-26 (gen-module 16 19 20 24: «chốt hết theo đề xuất») |
| R-03-02-35 | Ô chọn dòng và menu «Hành động (N)»: Xuất đã chọn, Đặt Sử dụng, Đặt Ngừng sử dụng, Xoá hàng loạt; mỗi dòng áp quy tắc của thao tác đơn (xoá bị chặn khi còn đơn tham chiếu — R-03-02-20), kết quả từng dòng. | dev chốt 2026-11-26 (gen-module 16 19 20 24: «chốt hết theo đề xuất») |
| R-03-02-36 | Đợt này HOÃN nút tra cứu mã số thuế (dịch vụ ngoài chưa có tài liệu): không dựng nút, không endpoint; các quy tắc tra cứu (R-03-02-14 trở đi về tra cứu) thực hiện ở đợt sau. | dev chốt 2026-11-26 (gen-module 16 19 20 24: «chốt hết theo đề xuất») |
| R-03-02-37 | Mã (`Code`) KHÔNG đổi được sau khi tạo (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã (biểu tượng khoá). Tạo nhầm mã thì Ngừng sử dụng, hoặc Xoá khi chưa có tham chiếu, rồi tạo bản ghi mới. | dev 2026-12-09, A-60 |
| R-03-02-38 | Ngừng sử dụng khi đối tác còn đơn đặt phòng đang mở (Booked hoặc In-house, trong khách sạn đang mở) VẪN được, nhưng giao diện hỏi trước: hộp Sửa tắt `Status` rồi Lưu ⇒ hộp nêu số đơn đang mở, đồng ý mới đi tiếp (kể cả bước cảnh báo trùng), huỷ hoặc không đếm được thì không ghi; không còn đơn đang mở thì lưu thẳng. Ngừng hàng loạt: MỘT hộp xác nhận, còn đơn đang mở thì thêm tổng số và số của từng đối tác. Đơn đang mở giữ nguyên đối tác. Máy chủ không ép cờ xác nhận. | dev 2026-12-28 «ok … làm mục 23 theo đề xuất» (A-241) |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `PartnerGroupId`, `Code` hoặc `Name` rỗng | REQUIRED | "Bắt buộc nhập" dưới trường, không ghi |
| Vượt độ dài (`Code` 50, `Name` 200, `TaxCode` 20, `Phone` 20, `Email` 100, `Address` 200) | LENGTH | "Tối đa [N] ký tự" dưới trường, nút Lưu khoá, máy chủ từ chối |
| `Email` sai dạng | EMAIL_INVALID | "Email không hợp lệ" dưới ô, nút Lưu khoá, máy chủ từ chối; `Email` cũ sai dạng không đổi thì lưu được |
| Trùng `Code` trong khách sạn | DUPLICATE | "Mã đã tồn tại" dưới trường `Code`, không ghi |
| Nhóm không thuộc khách sạn, đã Ngừng sử dụng hoặc không tồn tại | GROUP_INVALID | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã và câu chữ] |
| `HotelId` của lệnh khác khách sạn của bản ghi, hoặc lệnh ghi khi đang xem khách sạn khác | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Trùng mềm `Name` / `TaxCode` / `Phone` | DUPLICATE_SOFT (cảnh báo) | Hộp cảnh báo liệt kê đối tác trùng; ghi hay không theo nút người dùng (không phải lỗi) |
| Tra cứu mã số thuế không tìm thấy hoặc dịch vụ ngoài lỗi | TAX_LOOKUP_FAILED | "Không tra cứu được mã số thuế, vui lòng nhập tay", giữ form, không chặn |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Xoá khi còn `Reservation` tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng |
| Xoá hoặc Ngừng sử dụng đối tác mặc định | DEFAULT_PROTECTED | Nút Xoá ẩn, công tắc Trạng thái khoá; gọi thẳng API thì máy chủ từ chối [AI đề xuất tên mã và câu chữ] |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; luật mới] |

## Phạm vi dữ liệu & quyền
- Quản trị viên (theo tệp luồng; SRS còn ghi Lễ tân và Kế toán, luồng phẳng D12 nên chưa tách) thấy và sửa mọi đối tác của khách sạn đang mở; xem được đối tác của khách sạn khác mà mình có vai trò, ở chế độ chỉ đọc (R-03-02-2, A-243).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M03-F02-VIEW, -ADD, -EDIT, -DELETE, -LOOKUP_TAX.
- Module khác (MOD-04, MOD-05, MOD-06, MOD-08, MOD-09, MOD-15, MOD-16) chỉ đọc đối tác qua VW-09 kèm `HotelId`, thấy đúng nhóm cột (a); hồ sơ của khách sạn khác không có trong kết quả.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Partner` | SELECT | `Id`, `PartnerGroupId`, `Code`, `Name`, `TaxCode`, `Phone`, `Email`, `Address`, `IsDefault`, `Status`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`) |
| `Partner` | SELECT (trùng mềm) | `Code`, `Name`, `TaxCode`, `Phone`, `CreatedDate` — theo `Name`, `TaxCode`, `Phone` trong cùng `HotelId`, kể cả `Status` false |
| `Partner` | INSERT | `HotelId`, `PartnerGroupId`, `Code`, `Name`, `TaxCode`, `Phone`, `Email`, `Address`, `IsDefault` (hệ thống đặt), `Status`, `CreatedDate`, `CreatedUser` |
| `Partner` | UPDATE | `PartnerGroupId`, `Code`, `Name`, `TaxCode`, `Phone`, `Email`, `Address`, `Status`, `UpdatedDate`, `UpdatedUser` (không đổi `HotelId`, không đổi `IsDefault`) |
| `Partner` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu và không phải đối tác mặc định |
| `PartnerGroup` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `Status` — ô chọn nhóm (chỉ `Status` true, cùng `HotelId`) và tên nhóm ở danh sách |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status` — danh sách chọn ở ô Khách sạn (VW-07) |
| `Reservation` (MOD-06) | SELECT COUNT | `PartnerId` — đếm tham chiếu khi xoá; bảng đã có ở `sql-table/` (A-70) |
| `PartnerReceipt` (MOD-08) | SELECT COUNT | `PartnerId` — đếm tham chiếu khi xoá (R-03-02-20) |
| `EInvoice` (MOD-09) | SELECT COUNT | `HotelId`, `BuyerSourceType` (1 = đối tác), `BuyerSourceId` — đếm tham chiếu khi xoá, xoá hàng loạt, đếm tham chiếu (R-03-02-20; dev 2026-12-09) |
| `adm.Log` (lõi) | INSERT | một dòng mỗi trường đổi, cùng giao dịch (A-67) |

Tra cứu mã số thuế gọi dịch vụ ngoài, không đọc hay ghi bảng nào. Chức năng KHÔNG phát sự kiện. Hoá đơn (MOD-09) chép snapshot người mua từ VW-09; chức năng này không ghi sang bảng hoá đơn.

## Giao diện
[dev duyệt 2026-11-21] (sửa 2026-11-26 theo R-03-02-33…R-03-02-36: UI-03-02-11 đã đảo / bổ sung; chỗ mô tả giao diện cũ trái các quy tắc này thì THEO quy tắc) (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột, ô và thông điệp lấy từ bảng Trường dữ liệu và Hành động của SRS (`04_F02_doi-tac`). Điểm chung C1–C5 của màn danh mục (đã duyệt đợt 1, Q-56) áp dụng. **SRS chỉ mô tả bằng chữ (nút, cột, ô, thông điệp), không có mockup**, nên bố cục là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Danh sách đối tác (`list`) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-lg`, dùng chung) → bấm **Lưu** có đối tác trùng mềm → M4 Cảnh báo trùng (`confirm` tự dựng, `dialog-lg`); bấm **Xoá** trong hộp sửa → M3 Xác nhận xoá (`confirm`, `dialog-sm`). Trong M2: nút kính lúp cạnh ô Mã số thuế gọi tra cứu và điền ô, không mở hộp mới. Nút **Lịch sử** ở đầu trang mở nhật ký thao tác của lõi. Đổi bộ lọc cột Khách sạn sang khách sạn khác → M1 chỉ đọc. Không có màn xem riêng (danh mục, D11).

**M1 — Danh sách đối tác.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Lịch sử`, trợ giúp; dải `g-note` cảnh báo ngay dưới đầu trang khi khách sạn chưa có đối tác mặc định (R-03-02-27, kèm liên kết chữ "Thêm đối tác" mở M2 trống; không có liên kết khi chỉ đọc). Hàng chip trạng thái: *Tất cả · Sử dụng · Không sử dụng* (kèm số đếm). Lưới (8 cột hiện mặc định): STT · Khách sạn · Nhóm nguồn khách · Mã / MST (MỘT ô hai dòng: `Code` trên, `TaxCode` dưới) · Tên · Điện thoại · Email · Trạng thái; Địa chỉ, Ngày tạo, Ngày sửa ẩn mặc định (bật ở Cấu hình cột). Hàng tìm ở tiêu đề cột: Khách sạn (chọn MỘT, mặc định khách sạn đang mở), Mã / MST (khớp `Code` hoặc `TaxCode`), Tên, Điện thoại, Email, Địa chỉ (khi bật cột), Trạng thái; cột Nhóm nguồn khách KHÔNG có ô lọc (SRS); sắp xếp mặc định `Id` giảm dần; phân trang 50 dòng (tối đa 100). Đối tác mặc định có nhãn "Mặc định" (pill xám) cạnh tên. Trạng thái là pill có viền. Cột tác vụ: `Sửa`; menu ⋮: `Lịch sử`. Chế độ chỉ đọc: dải `g-note` "Đang xem khách sạn <tên> (chỉ đọc)", nút `Thêm mới` và `Sửa` khoá. Rỗng chưa có dữ liệu: "Chưa có đối tác" + nút "Thêm đối tác"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa (`dialog-lg`, 2 cột).** 8 ô chia 2 nhóm có tiêu đề (form ≥ 5 ô). Nhóm "Thông tin chính": Nhóm nguồn khách* (ô chọn, chỉ nhóm đang Sử dụng của khách sạn; ô ĐẦU TIÊN; trống kèm "Khách sạn chưa có nhóm nguồn khách; hãy tạo nhóm trước"), Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200), Mã số thuế (chữ, ≤ 20, nút kính lúp ở cuối ô, khoá khi ô trống). Nhóm "Liên hệ và trạng thái": Điện thoại (chữ, ≤ 20), Email (chữ, ≤ 100), Địa chỉ (chữ dài, ≤ 200, `g-col-full`), Trạng thái (công tắc, bật sẵn; khoá với đối tác mặc định kèm `g-note` "Đối tác mặc định không ngừng sử dụng được"). Cảnh báo mềm hiện dưới ô bằng `g-field__note--warn` (R-03-02-13), không làm khoá Lưu; lỗi cứng dưới ô bằng lỗi của ô. Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; ẩn với đối tác mặc định), biểu tượng hợp lệ, `Lịch sử` ở đầu hộp khi sửa. Sau khi tra cứu: toast "Tìm thấy đơn vị {tên}" hoặc "Không tra cứu được mã số thuế, vui lòng nhập tay".

**M3 — Xác nhận xoá (`dialog-sm`).** "Xoá đối tác [Tên]?", câu hậu quả "Đối tác chưa có đơn nào tham chiếu; xoá xong mã dùng lại được", nút `Xoá` (đỏ) / `Huỷ`. Khi đếm lớn hơn 0 thì M3 không mở; M2 hiện "Không thể xoá vì đã có N bản ghi khác sử dụng" và gợi ý tắt công tắc Trạng thái.

**M4 — Cảnh báo trùng (`confirm` tự dựng, `dialog-lg`).** Thân theo thứ tự hậu quả → đối tượng: dòng `g-note` cảnh báo "Đã có N đối tác trùng tên, mã số thuế hoặc điện thoại với đối tác này", bảng chỉ đọc các đối tác trùng (Mã · Tên · Mã số thuế · Điện thoại · Ngày tạo; nêu cột nào trùng bằng chữ đậm). Khi thêm: nút `Dùng đối tác này` (huỷ việc thêm, đóng cả M2) và `Vẫn tạo mới` (chính). Khi sửa: nút `Quay lại` (về M2, không ghi) và `Vẫn lưu` (chính). Esc / nền không đóng.

**Hình phác (M1 / M2).**
```
 M1                                                                       M2 (lg)
 (!) Khách sạn chưa có đối tác mặc định Khách lẻ ... [Thêm đối tác]       Đối tác
 [Thêm mới] [Lịch sử]            Tất cả | Sử dụng | Ngừng                 -- Thông tin chính --
 STT KS    Nhóm      Mã / MST        Tên         Điện thoại Email  TT      Nhóm*  [ Khách quen v ]
  1  KS A  Khách lẻ  KHACH_LE        Khách lẻ    ...        ...    Sử dụng Mã*    [ KQ01         ]
                     (Mặc định)                                            Tên*    [ Anh Trọng    ]
  2  KS A  Đại lý    DL01            Cty ABC     090...     ...    Sử dụng MST     [ 0101234567 ][🔍]
                     0101234567                                            -- Liên hệ và trạng thái --
                                                                          ĐT [    ] Email [    ]  Trạng thái (●)
                                                                          Địa chỉ [                  ]
                                                                          [Xoá]            [Đóng] [Lưu]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-03-02-1 | Ô Khách sạn của SRS (BR-M03-138) là **cột "Khách sạn" có ô lọc chọn MỘT ở tiêu đề cột**, mặc định khách sạn đang mở; khác khách sạn đang mở thì màn chỉ đọc kèm dải nhãn (cùng cách với F-03-01) | Ô chọn khách sạn ngoài lưới: đúng chữ SRS, trái luật L4, cần ngoại lệ có tên; hoặc bỏ ô lọc (mất việc xem khách sạn khác) |
| UI-03-02-2 | Tìm ở **tiêu đề cột** (Mã / MST, Tên, Điện thoại, Email, Địa chỉ) thay "ô tìm nhanh" chung của SRS (điểm chung C1, L4); ô lọc cột "Mã / MST" khớp `Code` hoặc `TaxCode` | Thêm ô "Tìm nhanh" chung khớp sáu cột như SRS: trái L4, cần ngoại lệ có tên |
| UI-03-02-3 | Cột Nhóm nguồn khách hiện nhưng KHÔNG có ô lọc, đúng SRS ("không có bộ lọc theo nhóm nguồn khách", OQ-M03-002) | Thêm ô lọc chọn nhiều ở cột Nhóm (khung FE làm sẵn, trái chữ SRS; tiện khi nhiều đối tác) |
| UI-03-02-4 | 8 cột hiện mặc định theo luật ≤ 8: Địa chỉ ẩn mặc định, bật ở Cấu hình cột; tìm theo địa chỉ chỉ dùng được khi cột được bật | Hiện Địa chỉ, ẩn cột Khách sạn (mất ô chọn khách sạn nếu không có chỗ khác); hoặc BE tìm địa chỉ qua ô lọc của cột Tên (`keyword` gộp trường, chưa kiểm) |
| UI-03-02-5 | `Code` và `TaxCode` chung MỘT ô hai dòng (SRS), `Name` riêng; đối tác mặc định có nhãn "Mặc định" cạnh tên (SRS không đòi, [AI đề xuất]) để thấy `IsDefault` mà không thêm cột | Không nhãn, chỉ nhận biết qua `Code` KHACH_LE; hoặc thêm cột "Mặc định" (vượt 8 cột) |
| UI-03-02-6 | Hộp thêm / sửa `dialog-lg` 2 nhóm; nút kính lúp ở cuối ô Mã số thuế (khoá khi ô trống) | Nút chữ "Tra cứu" dưới ô: dễ bấm hơn trên máy cảm ứng, tốn thêm một hàng; kiểm khả thi ô có nút hậu tố ở `ct-field` (chưa kiểm) |
| UI-03-02-7 | Tra cứu ghi đè THẲNG `Name`, `Address` (như bản cũ, OQ-M03-006) | Hỏi xác nhận trước khi ghi đè khi hai ô đã có chữ người dùng gõ: an toàn hơn nhưng thêm một hộp xác nhận; cần SRS chốt |
| UI-03-02-8 | Cảnh báo mềm thiếu mã số thuế / địa chỉ / sai độ dài hiện dưới ô, không chặn và không hộp xác nhận (SRS BR-M03-171) | Gom thành một hộp xác nhận khi bấm Lưu: trái "không cần xác nhận thêm" của SRS |
| UI-03-02-9 | Cảnh báo trùng mềm là `confirm` tự dựng `dialog-lg` có bảng đối tác trùng và hai nút theo SRS (thêm: Dùng đối tác này / Vẫn tạo mới; sửa: Quay lại / Vẫn lưu). Hộp `confirm` chuẩn chỉ nhận chuỗi nên không đủ bảng | `confirmWithNote` / hộp chuẩn chỉ nêu số trùng ("Có 2 đối tác trùng") và liên kết xem: ngắn hơn, thiếu thông tin so với SRS BR-M03-023 |
| UI-03-02-10 | Dải cảnh báo thiếu đối tác mặc định có liên kết chữ mở hộp Thêm trống, KHÔNG điền sẵn mã "KHACH_LE" (OQ-M03-035: không nút tạo nhanh) | Liên kết điền sẵn Mã "KHACH_LE", Tên "Khách lẻ", nhóm "Khách lẻ" nếu có: nhanh hơn nhưng trái "không có nút tạo nhanh" |
| UI-03-02-11 | **CÓ** Xuất Excel, Nhập Excel, ô chọn dòng và hàng loạt — dev chốt 2026-11-26 (đảo SRS «không có xuất file») | Không Xuất / Nhập Excel |
| UI-03-02-12 | Lưu xong đóng hộp thoại và nạp lại danh sách (OQ-M03-010); không có "Lưu và thêm mới" | Thêm nút "Lưu và thêm mới" của `g-dialog-footer` để nhập nhiều đối tác liên tiếp |
| UI-03-02-13 | Chế độ chỉ đọc: nút ghi khoá (hiện nhưng không bấm được) kèm dải nhãn `g-note` | Ẩn nút ghi khi chỉ đọc |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); chưa duyệt thì không tự chốt các điểm UI-03-02-1…13.
- OQ-M03-001 (SRS): bỏ chủ đích hay sót ô `Note`; mặc định không thêm cột (R-03-02-32).
- OQ-M03-002 (SRS): `Status` mặc định true; có bộ lọc Trạng thái, KHÔNG có bộ lọc theo nhóm; đang dùng mặc định này.
- OQ-M03-005 (SRS): tiêu chí trùng đối tác (`Name` hoặc `TaxCode` hoặc `Phone`) và hộp cảnh báo khi sửa (Vẫn lưu / Quay lại) chưa được nguồn nêu; đang dùng mặc định của SRS (R-03-02-8, -10).
- OQ-M03-006 (SRS): tra cứu ghi đè thẳng `Name`, `Address` hay hỏi xác nhận; dịch vụ tra cứu nào; đang dùng mặc định "ghi đè thẳng như bản cũ" (R-03-02-15). Chưa chọn nhà cung cấp dịch vụ tra cứu: chốt ở GĐ 6.
- OQ-M03-007 (SRS): `Address` 200 ký tự trong khi `Hotel.Address` 1000; `TaxCode` đã chốt 20 (D89); `Address` giữ 200 theo từ điển dữ liệu.
- OQ-M03-010 (SRS, dùng chung ba chức năng danh mục): chờ 500 ms ở ô tìm nhanh của VW-09, tối đa 20 kết quả, sắp xếp `Id` giảm dần, sau khi lưu đóng hộp và nạp lại danh sách; đang dùng mặc định này.
- OQ-M03-011 và OQ-M03-047 (SRS): định dạng `Email` (kiểm dạng như khách và MOD-14) và cách xử lý `Email` cũ sai dạng (cảnh báo, không chặn khi không đổi); đang dùng mặc định này (R-03-02-12).
- OQ-M03-035 (SRS): cách đặt `IsDefault` cho đối tác "Khách lẻ" tạo tay (đặt khi `Code` "KHACH_LE" ở khách sạn chưa có đối tác mặc định, không nút tạo nhanh); đang dùng mặc định này (R-03-02-22).
- Đếm tham chiếu DC-12 qua `Reservation` (MOD-06): bảng đã có ở `sql-table/` (A-70) và khai ở `tables:` là chỉ đọc.
- Tác nhân: tệp luồng ghi QUAN_TRI (danh mục cấu hình), SRS ghi Lễ tân, Kế toán, Quản trị viên; theo tệp luồng, luồng phẳng nên chưa lệch hành vi. Khi bật phân quyền cần quyết ai được thêm / sửa đối tác.
