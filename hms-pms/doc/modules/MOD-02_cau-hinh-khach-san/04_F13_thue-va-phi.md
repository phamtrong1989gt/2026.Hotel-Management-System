---
part_of: MOD-02
file: 04_F13_thue-va-phi.md
kind: function
function: M02-F13
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F13.md]
---
### M02-F13 Thuế và phí

#### Mục đích
Quản lý danh sách các mức phần trăm thuế và phí dịch vụ của khách sạn để chọn nhanh khi cấu hình `TaxRate` và `ServiceCharge` của dịch vụ, tránh gõ tay lặp lại. Mỗi khách sạn tự cấu hình riêng; khi tạo khách sạn, hệ thống sao chép ba mức mặc định (BR-M02-016).

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `per_hotel`. Tiền điều kiện: khách sạn đang mở đã có `Id`. Chức năng mở bằng hộp thoại nhỏ từ nút Mức thuế phí ở khung dịch vụ (tab 2).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F13-VIEW | Hộp thoại Mức thuế phí; bộ lọc `Type`; bộ lọc Trạng thái; phân trang | Xem danh sách mức của khách sạn đang mở; cột: `Type`, `Percentage`, `Status` | Luôn hiện |
| M02-F13-ADD | Nút Thêm mới; nút Lưu khi thêm | Thêm một mức | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M02-F13-EDIT | Nút Sửa trên dòng; nút Lưu khi sửa; công tắc Trạng thái | Sửa mức, đổi trạng thái; không có trường nào bị khoá, trừ mức đang là mặc định của khách sạn (BR-M02-138) | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M02-F13-DELETE | Nút Xoá trong hộp thoại sửa | Xoá mức | Chỉ hiện khi sửa; khoá khi đang xử lý; chặn khi mức đang là mặc định của khách sạn (BR-M02-138); hiện hộp thoại xác nhận |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | khách sạn đang mở | khách sạn đang mở | BR-M02-002 |
| `Type` | tinyint | có | 0 là Tax (thuế), 1 là ServiceCharge (phí dịch vụ) | - | BR-M02-085 |
| `Percentage` | decimal(5,3) | có | mức `Type` Tax chỉ nhận 0, 5, 8 hoặc 10 (D92); mức `Type` ServiceCharge từ 0 đến 100, nhập tối đa 2 chữ số thập phân (cột lưu decimal(5,3)); độ chính xác theo thuế: [CẦN XÁC NHẬN: OQ-M02-005] | - | BR-M02-085, BR-M02-087, BR-M02-151, BR-M02-163 |
| `Status` | bit | có | true hoặc false | true | BR-M02-009 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M02-013 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M02-013 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M02-013 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M02-013 |

`TaxAndServiceCharge` KHÔNG có `Code` và `Name`; BR-M02-005, BR-M02-006, BR-M02-007 và BR-M02-008 không áp dụng cho bảng này.

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-085 | PHẢI | `Type` là bắt buộc, chỉ nhận 0 (Tax) hoặc 1 (ServiceCharge). `Percentage` là bắt buộc, là số phần trăm (5 nghĩa là 5%): mức `Type` Tax chỉ nhận 0, 5, 8 hoặc 10 và bị từ chối "Thuế suất chỉ nhận 0, 5, 8 hoặc 10" nếu khác (BR-M02-163); mức `Type` ServiceCharge nhận từ 0 đến 100, nhập tối đa 2 chữ số thập phân, ngoài khoảng hoặc quá 2 chữ số thập phân bị máy chủ từ chối "Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân" (BR-M02-151). Bảng KHÔNG có trường `taxPrice` (bản giao diện cũ có thêm một trường trùng ý nghĩa với `Percentage`, đã bỏ). | `02_DanhMuc/02_TaxAndServiceCharge.md` mục Chức năng và bảng; `UX_PhanTichManHinh.md` mục 11; GAP-17 |
| BR-M02-086 | PHẢI | Mức là danh sách chọn nhanh: dịch vụ lưu số phần trăm đã chọn vào `TaxRate` hoặc `ServiceCharge`, KHÔNG tham chiếu khoá ngoại tới bảng này. Form dịch vụ chỉ liệt kê mức `Status` true theo đúng `Type` (Tax cho `TaxRate`, ServiceCharge cho `ServiceCharge`). Sửa, ngừng sử dụng hoặc xoá một mức không đổi dịch vụ đã có và không đổi giao dịch đã ghi (mức đang là mặc định của khách sạn thì bị chặn theo BR-M02-138). Điều kiện xoá mức: [CẦN XÁC NHẬN: OQ-M02-007] | `02_DanhMuc/02_TaxAndServiceCharge.md` mục Mô tả; `M12_PhapLyTuanThu.md` mục 2 (tham số hoá thuế suất) |
| BR-M02-087 | PHẢI | Trong một khách sạn, cặp (`Type`, `Percentage`) là duy nhất; thêm hoặc sửa tạo mức trùng thì từ chối với "Mức này đã tồn tại" và không ghi. [CẦN XÁC NHẬN: OQ-M02-008] | `02_DanhMuc/02_TaxAndServiceCharge.md` mục Điểm lệch |
| BR-M02-138 | PHẢI | Mức đang là `Hotel.DefaultServiceCharge` (mức `Type` ServiceCharge có `Percentage` bằng cột này) hoặc `Hotel.DefaultTaxRate` (mức `Type` Tax có `Percentage` bằng cột này) của chính khách sạn đó KHÔNG được xoá, KHÔNG được ngừng sử dụng và KHÔNG được đổi `Type` hay `Percentage`: hệ thống từ chối và không ghi gì, báo "Mức này đang là mức thuế mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước" (hoặc "mức phí dịch vụ mặc định"). Muốn bỏ mức đó thì đổi hoặc bỏ chọn mức mặc định ở M02-F01 trước. Mức không phải mặc định giữ quy tắc cũ (BR-M02-086). Hai cột mặc định không phải khoá ngoại: kiểm theo cặp (`Type`, `Percentage`) trong cùng khách sạn. | CF-42; BR-M02-136; D62 |
| BR-M02-163 | PHẢI | Thuế suất chỉ nhận 0, 5, 8 hoặc 10 (D92). (a) `Service.TaxRate` (khi thêm dịch vụ và khi Đổi giá, thuế, phí), `TaxAndServiceCharge.Percentage` của mức `Type` Tax và `Hotel.DefaultTaxRate` chỉ nhận bốn giá trị 0, 5, 8, 10 (số nguyên, không có phần thập phân); giá trị khác bị từ chối ở giao diện lẫn máy chủ với "Thuế suất chỉ nhận 0, 5, 8 hoặc 10" và không ghi. Lý do: hoá đơn điện tử chỉ lập được bốn mức thuế suất này; mức khác làm bill nằm mãi ở nhóm Khác của báo cáo đối chiếu doanh thu và hoá đơn (KT-11, VW-12). (b) Phí dịch vụ không đổi: `Service.ServiceCharge`, `Percentage` của mức `Type` ServiceCharge và `Hotel.DefaultServiceCharge` vẫn nhận 0 đến 100, tối đa 2 chữ số thập phân. (c) Dữ liệu tạo trước hợp đồng 0.4.46 mang thuế suất ngoài bốn giá trị (nếu có): MOD-02 KHÔNG tự sửa và KHÔNG ghi hồi tố; giá trị vẫn hiển thị đúng; lệnh chỉ bị từ chối khi chính lệnh đó đặt thuế suất mới ngoài tập (đổi tên, giá hay trạng thái của dịch vụ mà không đổi thuế suất vẫn lưu được); mức Tax ngoài tập không đổi `Percentage` sang giá trị ngoài tập và chỉ Ngừng sử dụng hoặc xoá được (BR-M02-138 vẫn áp dụng). (d) Cảnh báo mềm của BR-M02-064 (thuế suất hợp lệ nhưng chưa có trong danh sách mức của khách sạn) giữ nguyên. | GAP-10; KT-11; DC-04; VW-12; D92 |

#### Luồng
Áp dụng LF-M02-01, LF-M02-02, LF-M02-03, LF-M02-04. Khác biệt: không có ô tìm nhanh theo `Code` hoặc `Name`; ở LF-M02-02 bước 3 và LF-M02-03 bước 2, hệ thống kiểm cặp (`Type`, `Percentage`) trùng (BR-M02-087) thay cho kiểm `Code` và `Name`; ở LF-M02-04 bước 1, số tham chiếu luôn bằng 0 vì không có khoá ngoại (BR-M02-086).

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: mức có trong danh sách và xuất hiện trong ô chọn nhanh của form dịch vụ. Sau xoá thành công: mức không còn trong ô chọn nhanh; dịch vụ đã dùng mức đó giữ nguyên số phần trăm đã lưu. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M02-001, AC-M02-009, AC-M02-010, AC-M02-012, AC-M02-014, AC-M02-015, AC-M02-017, AC-M02-101, AC-M02-102, AC-M02-103, AC-M02-179, AC-M02-230, AC-M02-250.

#### Nguồn
`02_DanhMuc/02_TaxAndServiceCharge.md`; `DB_CoSoDuLieu.md` Phần B.1 (`TaxAndServiceCharge`), Phần D và Phần E (`ETaxServiceChargeType`); `UX_PhanTichManHinh.md` mục 11; `M16_OnboardingHotelMoi.md` mục 2; `M12_PhapLyTuanThu.md` mục 2; `M17_MappingDuLieuCuMoi.md` dòng 11; GAP-10, GAP-17. Khác bản cũ: bảng mang `HotelId` (mỗi khách sạn tự cấu hình). Điểm chưa rõ của nguồn: "đang được khách sạn hoặc dịch vụ tham chiếu" khi xoá (không có khoá ngoại): [CẦN XÁC NHẬN: OQ-M02-007]; trùng cặp: [CẦN XÁC NHẬN: OQ-M02-008].

