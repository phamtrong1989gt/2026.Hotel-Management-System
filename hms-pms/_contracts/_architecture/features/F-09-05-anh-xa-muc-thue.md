---
id: F-09-05
name: Ánh xạ mức thuế
module: EInvoice
module_no: 9
actor: KE_TOAN — Kế toán
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.5 §4, doc/modules/MOD-09_hoa-don-dien-tu/04_F05_anh-xa-muc-thue.md, doc/modules/MOD-09_hoa-don-dien-tu/01_quy-tac-chung.md, doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md, doc/modules/MOD-09_hoa-don-dien-tu/06_tich-hop.md, doc/modules/MOD-09_hoa-don-dien-tu/07_nghiem-thu_F05.md, A-09, A-10, A-31, A-33, A-59, A-60, A-67, Q-56, Q-69, Q-70, DC-04, DC-08, DC-21, CR-07, CR-09, GAP-17, D81, D92, VW-05, BR-M09-023, BR-M09-040, OQ-M09-003, OQ-M09-038, A-100]
tables:
  - sql-table/EInvoiceTaxRateMap.sql | doc-ghi
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [ETaxRateType]
open: []
---

# F-09-05 — Ánh xạ mức thuế

## Mục tiêu
Khai báo, theo từng khách sạn, bảng ánh xạ từ mức thuế suất của giao dịch (`TaxRate`, tính theo phần trăm) sang loại thuế suất của hoá đơn (`TaxRateType`: `Percent0`, `Percent5`, `Percent8`, `Percent10`, `KCT_KhongChiuThue`, `KKKNT_KhongKeKhai`), để một hoá đơn có nhiều mức thuế, để chặn khi gặp mức thuế chưa ánh xạ khi lập và ký hoá đơn, và để bộ chuyển đổi gửi đúng mã thuế của nhà cung cấp (BR-M09-130). Chức năng cho thêm, sửa loại thuế suất, xoá (xoá cứng) từng dòng, và nạp nhanh ba mức phổ biến 5, 8, 10; kèm khung chỉ đọc liệt kê mức thuế đang có trong giao dịch doanh thu mà bảng chưa ánh xạ.

Chức năng thuộc §4 của tệp luồng (`16_NEW_BusinessFlow.md`), KHÔNG là key quy trình: "Danh mục / cấu hình" (A-33, A-31). Không đổi trạng thái hồ sơ nào, không có hành động nhật ký quy trình, không phát sự kiện. Mã hành động SRS `M09-F05-VIEW`, `-ADD`, `-EDIT`, `-DELETE`, `-SEED_DEFAULT` chỉ là cột truy vết, không phải tên quyền (A-09).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Kế toán (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12). SRS nêu thêm Quản trị viên là tác nhân; tệp luồng §4 chỉ ghi `KE_TOAN`, theo tệp luồng.
- Khách sạn đang mở (A-10).
- Chưa có dòng ánh xạ nào thì chưa lập được hoá đơn có giao dịch chịu thuế (BR-M09-023, CR-07): lập hoá đơn nháp (F-09-01) chặn bill chứa mức thuế ánh xạ được mà chưa ánh xạ với vướng `MUC_THUE_CHUA_ANH_XA` và có nút mở chức năng này (mức lạ ngoài 0, 5, 8, 10 xử lý theo R-09-05-12).
- Không cần cấu hình nhà cung cấp (F-09-04) để lưu ánh xạ.

## Luồng chính
**Xem ánh xạ** (M09-F05-VIEW)
1. Kế toán mở màn Ánh xạ mức thuế: hệ thống hiện danh sách ánh xạ của khách sạn sắp theo mức thuế tăng dần (hiện đủ, không phân trang) và khung "Mức thuế chưa ánh xạ" (chỉ đọc).
2. Khung chưa ánh xạ liệt kê từng `TaxRate` khác nhau của giao dịch doanh thu (`Nature` Revenue) chưa ở trang 100 của khách sạn mà bảng chưa có, kèm số giao dịch; mức không ánh xạ được (ngoài 0, 5, 8, 10) ghi thêm "sửa tay trên hoá đơn".

**Thêm ánh xạ** (M09-F05-ADD)
1. Bấm Thêm ánh xạ (hoặc, từ F-09-01 gặp vướng `MUC_THUE_CHUA_ANH_XA`, bấm Mở Ánh xạ mức thuế rồi Thêm ánh xạ): hộp thoại mở; giao diện sinh MỘT `RequestId` cho ý định này và giữ nó khi bấm lại hoặc tải lại.
2. Nhập mức thuế (phần trăm) và chọn loại thuế suất; bấm Lưu.
3. Máy chủ tra `RequestId`, kiểm mức thuế, kiểm trùng trong khách sạn và kiểm cặp hợp lệ giữa mức thuế và loại thuế suất; hợp lệ thì ghi một dòng, lõi ghi nhật ký cùng giao dịch, đóng hộp và nạp lại danh sách và khung chưa ánh xạ.
4. Kế toán quay lại F-09-01 và lập lại: mức đã ánh xạ thì qua, mức còn thiếu tiếp tục chặn.

**Sửa ánh xạ** (M09-F05-EDIT)
1. Bấm Sửa trên dòng: hộp thoại mở với mức thuế hiện bằng chữ chỉ đọc (không dựng ô nhập) và loại thuế suất đang lưu.
2. Đổi loại thuế suất (chỉ các loại khớp mức đó mới hợp lệ, R-09-05-6) rồi Lưu; ghi `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký.

**Xoá ánh xạ** (M09-F05-DELETE)
1. Trong hộp Sửa, bấm Xoá: hộp xác nhận "Xoá ánh xạ mức thuế [x]%?" nêu hậu quả. Từ chối thì không xoá.
2. Xác nhận: xoá cứng dòng, lõi ghi nhật ký; nháp có dòng thuộc mức đó bị chặn ở bước lưu hoặc ký tới khi thêm lại ánh xạ; hoá đơn đã ký không đổi.

**Thêm ba mức phổ biến** (M09-F05-SEED_DEFAULT)
1. Bấm Thêm ba mức phổ biến (nút chỉ hiện khi khách sạn thiếu ít nhất một trong ba mức 5, 8, 10).
2. Máy chủ thêm các dòng 5 sang `Percent5`, 8 sang `Percent8`, 10 sang `Percent10` cho mức CHƯA có, bỏ qua mức đã có, trong MỘT giao dịch; KHÔNG thêm mức 0; lõi ghi nhật ký; hiện thông báo nêu mức đã thêm và mức bỏ qua.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-09-05-1 | Chỉ xử lý khách sạn đang mở: mọi dòng `EInvoiceTaxRateMap` mang `HotelId` bất biến sau khi tạo; máy chủ đối chiếu với `HotelId` của lệnh và từ chối khi sai, kể cả gọi thẳng API; khung "chưa ánh xạ" chỉ đọc giao dịch cùng `HotelId`. | BR-M09-001, A-10, INV-05 |
| R-09-05-2 | Chức năng không phải key: không đổi trạng thái hồ sơ, không có hành động nhật ký quy trình, không phát hay nhận sự kiện; mọi thao tác ghi sinh nhật ký thao tác của lõi (R-09-05-22). Quyền theo `Controller/Action`. | A-33, A-09, BR-M09-002 |
| R-09-05-3 | `TaxRate` và `TaxRateType` BẮT BUỘC. `TaxRate` là phần trăm từ 0 đến 100, tối đa 3 chữ số thập phân (`decimal(5,3)`), đơn vị theo mặc định của DC-04 và GAP-17; so sánh mức thuế với bảng đến 3 chữ số thập phân. Ngoài miền thì không lưu. | BR-M09-078, DC-04, GAP-17 |
| R-09-05-4 | `TaxRate` duy nhất trong khách sạn: thêm mức đã có ánh xạ thì từ chối "Mức thuế đã được ánh xạ", không ghi. Chỉ mục duy nhất (`HotelId`, `TaxRate`) là chốt cuối ở CSDL khi hai người thêm cùng lúc; máy chủ kiểm trước. | BR-M09-078, EInvoiceTaxRateMap.sql |
| R-09-05-5 | `TaxRateType` là một trong sáu giá trị 0 đến 5 của `ETaxRateType`. | BR-M09-078, DB Phần E |
| R-09-05-6 | Cặp hợp lệ giữa mức thuế và loại thuế suất: `Percent0` chỉ với mức 0; `Percent5` chỉ với 5; `Percent8` chỉ với 8; `Percent10` chỉ với 10; `KCT_KhongChiuThue` và `KKKNT_KhongKeKhai` chỉ với 0. Sai cặp thì từ chối "Loại «[tên]» không khớp mức thuế [x]%" (ví dụ chọn 8 với `Percent10`; chọn 5 với `KCT_KhongChiuThue`), không ghi. Khi sửa loại cũng áp cặp này. | BR-M09-079, INV-23, AC-M09-090 |
| R-09-05-7 | Hệ quả của R-09-05-3 và R-09-05-6: bảng chỉ thực sự nhận mức 0, 5, 8, 10 (CHECK `CK_EInvoiceTaxRateMap_Pair` của CSDL giữ cặp). Giá trị nằm trong miền 0 đến 100 nhưng không có loại nào khớp (ví dụ 3,5; 8,123; 100) vẫn KHÔNG lưu được; mức lạ đến từ thuế suất dịch vụ nhập tự do (A-87) hoặc dữ liệu cũ, cách xử lý khi lập hoá đơn theo R-09-05-12. | BR-M09-079, BR-M09-080, AC-M09-256, Q-69, OQ-M09-003, A-89 |
| R-09-05-8 | KHÔNG có ánh xạ ngầm và KHÔNG có dữ liệu khởi tạo: bảng rỗng cho tới khi người dùng thêm hoặc bấm Thêm ba mức phổ biến. | BR-M09-080, EInvoiceTaxRateMap.sql |
| R-09-05-9 | Nút Thêm ba mức phổ biến chỉ thêm 5 sang `Percent5`, 8 sang `Percent8`, 10 sang `Percent10` cho mức chưa có, bỏ qua mức đã có; nút chỉ hiện khi khách sạn thiếu ít nhất một trong ba mức (ẩn khi đủ); mức 0 KHÔNG được thêm tự động vì chọn `Percent0`, `KCT_KhongChiuThue` hay `KKKNT_KhongKeKhai` là quyết định của kế toán, người dùng tự thêm. | BR-M09-080, AC-M09-092 |
| R-09-05-10 | Thêm ba mức phổ biến là MỘT giao dịch và chạy lại được: mức đã có (kể cả do người khác vừa thêm) được bỏ qua, không lỗi; khi không còn mức nào để thêm thì không ghi gì và báo "Không có mức nào cần thêm" [AI đề xuất câu chữ]. | BR-M09-080, A-60 [AI đề xuất] |
| R-09-05-11 | Vì ánh xạ duy nhất theo (`HotelId`, `TaxRate`), mức 0 chỉ gán được ĐÚNG MỘT trong ba loại (`Percent0`, `KCT_KhongChiuThue`, `KKKNT_KhongKeKhai`) cho mọi dịch vụ của khách sạn; khách sạn có cả dịch vụ 0% chịu thuế và dịch vụ không chịu thuế chưa lập đúng được. Giữ thiết kế này; mặc định khách sạn không có dịch vụ không chịu thuế hay không kê khai nên ánh xạ mức 0 là `Percent0`; nếu kế toán thuế cần hai loại ở mức 0 thì ánh xạ phải theo dịch vụ (thêm cột `ServiceId` tuỳ chọn), chưa làm. | BR-M09-080, BR-M09-078, D92, OQ-M09-003 |
| R-09-05-12 | Thuế suất dịch vụ nhập tự do từ 0 đến 100 (A-87) nên giao dịch có thể mang mức ngoài 0, 5, 8, 10. Mức đó KHÔNG ánh xạ được (R-09-05-7): hoá đơn lấy nguyên thuế suất của dịch vụ, người dùng sửa tay trên hoá đơn trước khi phát hành (A-89: cảnh báo và cho sửa, không từ chối cứng; thiết kế ở F-09-01 khi sinh). Bốn mức 0, 5, 8, 10 phủ bằng nút Thêm ba mức phổ biến cộng mức 0 người dùng tự thêm. Báo cáo đối chiếu doanh thu và hoá đơn của MOD-15 gộp ba loại 0% vào nhóm "0%" (VW-12 vẫn công bố từng `TaxRateType`). | A-87, A-89, A-100, BR-M09-080, D92, KT-11 |
| R-09-05-13 | Sửa ánh xạ CHỈ đổi `TaxRateType`; `TaxRate` không đổi khi sửa (muốn đổi mức thì xoá rồi thêm); gọi thẳng API đổi `TaxRate` thì bị từ chối. | BR-M09-078, AC-M09-096 |
| R-09-05-14 | Xoá ánh xạ là xoá CỨNG sau hộp xác nhận "Xoá ánh xạ mức thuế [x]%?"; bảng không có `Status` và không có thao tác ngừng sử dụng; nút Xoá chỉ có trong hộp Sửa, không có xoá hàng loạt. | BR-M09-081, CR-09 |
| R-09-05-15 | Sửa hoặc xoá ánh xạ chỉ ảnh hưởng lần lập và lần ký sau: nháp có dòng thuộc mức đã xoá bị chặn ở bước lưu hoặc ký (`MUC_THUE_CHUA_ANH_XA`) tới khi thêm lại ánh xạ; nháp lấy `TaxRateType` mới khi lưu hoặc khi ký nên nháp lập trước khi đổi ánh xạ không bị sai; hoá đơn đã ký KHÔNG đổi vì `TaxRateType` đã ghi cứng. Chức năng không quét hay sửa hoá đơn nào. | BR-M09-081, BR-M09-083, BR-M09-040, DC-05, AC-M09-093, AC-M09-094 |
| R-09-05-16 | Khung "Mức thuế chưa ánh xạ" liệt kê các `TaxRate` KHÁC NHAU của giao dịch `Nature` Revenue, chưa ở trang 100 (giao dịch đã huỷ), của khách sạn đang mở (đọc VW-05) mà bảng ánh xạ chưa có, kèm số giao dịch; chỉ đọc. Không đếm giao dịch Payment và giao dịch ở trang 100. Mức không ánh xạ được (ngoài 0, 5, 8, 10) VẪN liệt kê, kèm chữ "sửa tay trên hoá đơn" và KHÔNG có nút Thêm ánh xạ. | BR-M09-082, VW-05, AC-M09-095, A-100 |
| R-09-05-17 | Danh sách ánh xạ sắp theo `TaxRate` tăng dần, hiện đủ, KHÔNG phân trang (tối đa bốn dòng theo R-09-05-7); cột Mức thuế, Loại thuế suất, ngày tạo, ngày sửa. | BR-M09-083 |
| R-09-05-18 | Mã thuế gửi sang nhà cung cấp do BỘ CHUYỂN ĐỔI tự ánh xạ từ `TaxRateType`, KHÔNG có bảng ánh xạ riêng từng nhà cung cấp ở chức năng này. Loại thuế suất mà bộ chuyển đổi chưa khai giá trị gửi đi thì bước Ký (F-09-02) chặn `LOAI_THUE_KHONG_HO_TRO`, không gửi giá trị đoán. ◐ `MINVOICE`: "0", "5", "8", "10", "-1" (`KCT_KhongChiuThue`), "-2" (`KKKNT_KhongKeKhai`); `FAST`: 8 và 10; `VIETTEL`: 0, 5, 8, 10; hai loại `KCT_KhongChiuThue`, `KKKNT_KhongKeKhai` chưa khai ở `FAST` và `VIETTEL`. | BR-M09-130, BR-M09-120, D81, OQ-M09-038 |
| R-09-05-19 | Lệnh thêm, sửa, xoá ánh xạ và lệnh Thêm ba mức phổ biến mang `RequestId` do giao diện sinh MỘT lần cho mỗi ý định thao tác (mở hộp thoại, bấm nút), giữ khi bấm lại hoặc tải lại; sau kết quả Thành công hoặc `ERR-STATE` giao diện sinh `RequestId` mới. Máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` theo (`HotelId`, `RequestId`); `ERR-BUSY` và mọi từ chối khác KHÔNG lưu nên bấm lại vẫn chạy. Tra `RequestId` TRƯỚC khi kiểm trùng. | BR-M09-009, DC-08, CommandRequest.sql |
| R-09-05-20 | Mỗi thao tác ghi là một giao dịch cơ sở dữ liệu: ghi dòng ánh xạ (hoặc nhiều dòng của lần nạp mặc định) cùng nhật ký; lỗi thì không đổi gì. | BR-M09-002, A-60 |
| R-09-05-21 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập; dữ liệu nạp ghi 0); `UpdatedDate`, `UpdatedUser` trống cho tới lần sửa đầu tiên. | BR-M09-002, A-59 |
| R-09-05-22 | Nhật ký ghi vào `adm.Log` của lõi, cùng giao dịch với dữ liệu nghiệp vụ: thêm, xoá ánh xạ mỗi lần MỘT dòng thao tác (nêu mức thuế và loại); Thêm ba mức phổ biến MỘT dòng cho mỗi mức được thêm; sửa MỘT dòng cho trường đổi, `Action` = "Loại thuế suất: cũ → mới"; `ObjectType` / `ObjectId` = chức năng / dòng ánh xạ, `DepartmentId` = khách sạn. Dữ liệu ánh xạ không phải dữ liệu cá nhân hay bí mật nên ghi giá trị cũ và mới bình thường. | BR-M09-002, A-67, D32 |
| R-09-05-23 | Mức thuế hiện ở giao diện theo định dạng vi-VN, bỏ chữ số 0 thừa sau dấu phẩy ("8%", "3,5%"); loại thuế suất hiện tên đọc được, KHÔNG kèm tên giá trị enum: "0%", "5%", "8%", "10%", "Không chịu thuế", "Không kê khai, không nộp thuế". | [dev 2026-12-15] |
| R-09-05-24 | Ở đợt 1 (D87) toàn bộ chức năng thuộc đợt 1; phần gửi mã thuế qua ba bộ chuyển đổi (AC-M09-190) thuộc đợt sau cùng phát hành. Bảng khai báo khả năng của bộ chuyển đổi (loại thuế suất gửi được) đã có từ đợt 1. | D87, BR-M09-144 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Thiếu `TaxRate` hoặc `TaxRateType` | REQUIRED | "[Tên trường] không được để trống"; bấm Lưu thì lỗi hiện dưới ô và con trỏ nhảy tới ô; máy chủ không ghi |
| `TaxRate` ngoài 0 đến 100 hoặc quá 3 chữ số thập phân (ví dụ -1; 100,5; 8,1234) | TAX_RATE_INVALID | "Mức thuế phải từ 0 đến 100, tối đa 3 chữ số thập phân" [AI đề xuất câu chữ]; không ghi. Giao diện chặn sớm ở ô: mọi mức ngoài 0, 5, 8, 10 báo "Mức thuế chỉ nhận 0, 5, 8 hoặc 10" |
| `TaxRateType` ngoài 0 đến 5 (gọi thẳng API) | TAX_RATE_TYPE_INVALID | Từ chối, không ghi [AI đề xuất tên mã] |
| Mức thuế đã có ánh xạ trong khách sạn | DUPLICATE_TAX_RATE | "Mức thuế đã được ánh xạ", không ghi (kể cả khi hai người thêm cùng lúc: chỉ mục duy nhất từ chối lần hai) |
| Sai cặp mức thuế và loại thuế suất | PAIR_MISMATCH | "Loại «[tên]» không khớp mức thuế [x]%", không ghi (giao diện chỉ cho chọn loại khớp mức nên chỉ gặp khi gọi thẳng API) |
| Sửa `TaxRate` của dòng đã có (gọi thẳng API) | TAX_RATE_IMMUTABLE | Từ chối, không ghi [AI đề xuất tên mã] |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên." Không ghi lần hai |
| Dòng ánh xạ đã bị người khác xoá giữa lúc mở và lúc lưu hoặc xoá | NOT_FOUND | "Dữ liệu không tồn tại"; tải lại danh sách |
| Khách sạn khác hoặc `HotelId` lệch | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Thêm ba mức phổ biến khi khách sạn đã đủ ba mức | (không lỗi) | Không ghi gì; thông báo "Không có mức nào cần thêm" |

## Phạm vi dữ liệu & quyền
- Kế toán thấy và sửa ánh xạ của khách sạn đang mở; không thấy của khách sạn khác (A-10). Khung chưa ánh xạ chỉ đọc giao dịch doanh thu cùng khách sạn (không đọc giao dịch Payment, không đọc giao dịch trang 100).
- Quyền theo `Controller/Action` ở SSO (A-09), tên chốt theo A-100: `EInvoiceTaxRateMap/Index` (xem danh sách và khung chưa ánh xạ, M09-F05-VIEW), `EInvoiceTaxRateMap/Create` (M09-F05-ADD), `EInvoiceTaxRateMap/Edit` (M09-F05-EDIT), `EInvoiceTaxRateMap/Delete` (M09-F05-DELETE), `EInvoiceTaxRateMap/SeedDefault` (M09-F05-SEED_DEFAULT). Mã truy vết SRS không dùng làm tên quyền.
- Giai đoạn 1 luồng phẳng: vai trò quản trị có tất cả quyền (D12). Tác nhân SRS (Kế toán; Quản trị viên) rộng hơn tệp luồng §4 (`KE_TOAN`); theo tệp luồng, chưa lệch hành vi vì luồng phẳng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `EInvoiceTaxRateMap` | SELECT | `Id`, `HotelId`, `TaxRate`, `TaxRateType`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`; sắp `TaxRate` tăng dần; kiểm trùng) |
| `EInvoiceTaxRateMap` | INSERT | `HotelId`, `TaxRate`, `TaxRateType`, `CreatedDate`, `CreatedUser` — thêm ánh xạ và nạp ba mức phổ biến |
| `EInvoiceTaxRateMap` | UPDATE | `TaxRateType`, `UpdatedDate`, `UpdatedUser` — chỉ khi sửa; `TaxRate` không đổi |
| `EInvoiceTaxRateMap` | DELETE | Xoá cứng một dòng sau xác nhận (không có `Status`) |
| `Transaction` | SELECT | `HotelId`, `Nature`, `Page`, `TaxRate` (nhóm theo `TaxRate`, đếm số giao dịch Revenue chưa ở trang 100; đọc qua VW-05); KHÔNG ghi |
| `Hotel` | SELECT | `Id`, `Code`, `Name` — kiểm khách sạn, hiện tên ở đầu trang |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| Nhật ký của lõi (`adm.Log`) | INSERT do lõi | Mỗi thêm, xoá, mỗi mức nạp mặc định một dòng; sửa "Loại thuế suất: cũ → mới" (R-09-05-22) |

Không đọc hay ghi bảng hoá đơn (`EInvoice`, `EInvoiceItem`, `EInvoiceTaxSummary`): hoá đơn đã ký không đổi khi sửa hoặc xoá ánh xạ. Mọi bảng của chức năng đã có tệp ở `sql-table/`.

## Giao diện
[dev duyệt 2026-11-21] [sửa 2026-11-28 theo A-100: mức lạ ở khung chưa ánh xạ không có nút `Thêm ánh xạ` (UI-09-05-3)] [dev chốt 2026-12-15 sau review màn thật: lọc loại theo mức (UI-09-05-6), bỏ tên giá trị enum (UI-09-05-7), bỏ nút `Tải lại` đầu trang, lưới cao theo số dòng; mức thuế khi sửa hiện chữ chỉ đọc thay ô khoá] (Q-70, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` và khối `readonly-table` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`); cột, ô, nút và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F05`) và AC-M09-089…096, 190, 256. **SRS chỉ mô tả bằng chữ (danh sách, khung chưa ánh xạ, hộp thêm và sửa, hộp xác nhận), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Đây là màn cấu hình dạng danh mục nên áp điểm chung đã duyệt ở đợt 1 (Q-56): **(C1)** KHÔNG có chip trạng thái vì bảng không có `Status` (xoá cứng); **(C2)** nút `Lịch sử` có; **(C3)** KHÔNG Xuất / Nhập Excel; **(C4)** thêm và sửa dùng chung MỘT `form-dialog` (`md` vì ≤ 5 ô), xoá qua `confirm`; **(C5)** không màn xem riêng (D11: hai cột dữ liệu, lưới hiện đủ).

**Màn và luồng.** M1 Màn Ánh xạ mức thuế (`list`, đứng một mình nên có `g-header`) gồm khung "Mức thuế chưa ánh xạ" phía trên lưới và lưới ánh xạ → bấm **Thêm ánh xạ** hoặc `Sửa` trên dòng (hoặc bấm đúp dòng) → M2 Hộp ánh xạ (`form-dialog`, `dialog-md`, một hộp cho thêm và sửa); trong hộp Sửa bấm **Xoá** → M3 Hộp xác nhận xoá (`confirm`, `dialog-sm`); bấm **Thêm ba mức phổ biến** (nút đầu trang) → chạy ngay, kết quả bằng toast. Từ F-09-01, vướng `MUC_THUE_CHUA_ANH_XA` có nút mở M1.

**M1 — Màn Ánh xạ mức thuế.** `g-header`: tiêu đề "Ánh xạ mức thuế", nút `Thêm ánh xạ` (chính), `Thêm ba mức phổ biến` (phụ; chỉ hiện khi khách sạn thiếu ít nhất một trong ba mức; quay khi đang xử lý), `Lịch sử`, trợ giúp; KHÔNG nút `Tải lại` (đầu cột hành động của lưới đã có). Dải `g-note` tông info đầu màn: "Mức thuế của giao dịch được đổi sang loại thuế suất của hoá đơn theo bảng này. Mức chưa ánh xạ sẽ chặn lập và ký hoá đơn." 
- **Khung "Mức thuế chưa ánh xạ"** (thẻ `g-card--titled` thu gọn được, bảng chỉ đọc `g-simple-table` viền mảnh, đặt TRÊN lưới; lúc nạp lần đầu giữ chỗ bằng khung xương để lưới không nhảy): cột Mức thuế · Số giao dịch (căn phải, phân cách hàng nghìn) · Hành động (hẹp); dòng mức 0, 5, 8, 10 có nút `Thêm ánh xạ` mở M2 với mức thuế điền sẵn [ngoài SRS, UI-09-05-3]; dòng mức khác không có nút, hiện chữ mờ "Sửa tay trên hoá đơn" (A-100). Tiêu đề thẻ kèm số mức ("Mức thuế chưa ánh xạ (2)"); khi không có: chữ "Mọi mức thuế đang dùng trong giao dịch đều đã ánh xạ" và thẻ thu lại.
- **Lưới ánh xạ** (hiện đủ, không phân trang; 5 cột kể cả STT, dưới ngưỡng 8; cao theo số dòng, trang không cuộn dọc ở 1366×768): STT · Mức thuế (số kèm "%", ví dụ "8%") · Loại thuế suất (pill xám: "0%", "5%", "8%", "10%", "Không chịu thuế", "Không kê khai, không nộp thuế") · Ngày tạo · Ngày sửa (dd/MM/yyyy HH:mm; "—" khi trống). Sắp mặc định mức thuế tăng dần. Không có hàng tìm ở cột (tối đa bốn dòng; ngoại lệ `FIND-NA`) và không cột chọn. Cột tác vụ: `Sửa`. Rỗng chưa có dữ liệu: "Khách sạn chưa có ánh xạ mức thuế" + nút "Thêm ba mức phổ biến" và "Thêm ánh xạ"; lỗi tải: "Thử lại".

**M2 — Hộp ánh xạ (`dialog-md`, một hộp cho thêm và sửa).** Đầu hộp `g-dialog-header`: "Thêm ánh xạ mức thuế" hoặc "Sửa ánh xạ mức thuế [x]%"; nút `Lịch sử` ở `[actions]` khi sửa. Thân (hai ô, một lưới không chia nhóm): *Mức thuế (%)** (ô số; chỉ nhận 0, 5, 8, 10 — mức khác báo dưới ô "Mức thuế chỉ nhận 0, 5, 8 hoặc 10"; ghi chú "Chỉ ánh xạ được mức 0, 5, 8 hoặc 10"; khi sửa KHÔNG dựng ô nhập: hiện chữ chỉ đọc «Mức thuế» + giá trị (`ct-info` xếp chồng) kèm ghi chú "Muốn đổi mức thì xoá và thêm lại", vì theme lõi tô ô khoá giống hệt ô sửa được) · *Loại thuế suất** (ô chọn CHỈ liệt kê loại khớp mức đang nhập: mức 5, 8, 10 có đúng một loại nên tự chọn; mức 0 có ba loại, không chọn sẵn; chưa có mức hợp lệ thì trống). Mở từ khung "chưa ánh xạ" rồi "Lưu và thêm mới" thì ô Mức thuế trống lại. Khi Mức thuế là 0: dải `g-note` tông cảnh báo "Mức 0% chỉ chọn được MỘT loại, áp cho mọi dịch vụ của khách sạn. Nếu có cả dịch vụ chịu thuế 0% và dịch vụ không chịu thuế, hãy hỏi kế toán thuế." [AI đề xuất, theo BR-M09-080]. Lỗi trùng hoặc sai cặp hiện `g-note` tông lỗi ở đầu thân (hoặc dưới ô), giữ giá trị đã nhập. Chân hộp `g-dialog-footer`: `Xoá` (chỉ khi sửa; nguy hiểm, bên trái), `Đóng` (phụ); Thêm: `Lưu và thêm mới` + `Lưu & đóng`, Sửa: `Lưu` + `Lưu & đóng` (khoá khi đang xử lý; form lỗi thì bấm Lưu hiện lỗi và nhảy tới ô).

**M3 — Hộp xác nhận xoá (`confirm`, `dialog-sm`).** Tiêu đề "Xoá ánh xạ mức thuế [x]%?"; câu: "Hoá đơn đã ký không đổi. Nháp có dòng thuộc mức này sẽ bị chặn lập và ký cho tới khi thêm lại ánh xạ."; nút `Xoá` (nguy hiểm) / `Huỷ`. Không có ô "Tôi hiểu" (xoá dòng cấu hình thêm lại được).

**Trạng thái và thông báo.** Nạp: `g-skeleton`; lỗi nạp: `g-error-state` + "Thử lại". Thành công: toast `success` "Đã thêm ánh xạ mức thuế [x]%", "Đã đổi loại thuế suất của mức [x]%", "Đã xoá ánh xạ mức thuế [x]%", "Đã thêm [N] mức: [danh sách]; bỏ qua [danh sách] vì đã có"; Lưu ở hộp Sửa mà không đổi loại: "Không có thay đổi nào để lưu" (không báo "Đã đổi"). Chế độ đọc (không có quyền sửa): ẩn `Thêm ánh xạ`, `Thêm ba mức phổ biến`, `Sửa` và `Xoá`; vẫn xem được lưới và khung chưa ánh xạ.

**Hình phác (M1 / M2).**
```
 M1  Ánh xạ mức thuế            [Thêm ánh xạ] [Thêm ba mức phổ biến] [Lịch sử] [?]
 (i) Mức chưa ánh xạ sẽ chặn lập và ký hoá đơn.
 ┌ Mức thuế chưa ánh xạ (2) ────────────────────────────────────────────────┐
 │ Mức thuế                              Số giao dịch   Hành động           │
 │ 10%                                              7   [Thêm ánh xạ]       │
 │ 3,5%                                             1   Sửa tay trên hoá đơn│
 └──────────────────────────────────────────────────────────────────────────┘
 STT Mức thuế  Loại thuế suất            Ngày tạo          Ngày sửa
  1  0%        0%                        20/11/2026 09:00  —            [Sửa]
  2  5%        5%                        20/11/2026 09:00  —            [Sửa]
  3  8%        8%                        20/11/2026 09:00  21/11/2026    [Sửa]
 M2 (md)  Thêm ánh xạ mức thuế                                           x
  Mức thuế (%)*      [ 10 ]
  Loại thuế suất*    [ 10%                   v ]
                                              [Xoá] [Đóng] [Lưu]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-09-05-1 | Màn là `list` không phân trang (tối đa bốn dòng) kèm hộp `form-dialog` `md` dùng chung cho thêm và sửa; ngoại lệ `FIND-NA` cho hàng tìm ở cột. Chưa kiểm khung có tắt thanh phân trang của `g-table-footer` | Giữ phân trang chuẩn của khung (một trang, thanh phân trang vô nghĩa); hoặc thẻ `child-grid` trong trang `settings-page` chung với F-09-04: ít màn hơn nhưng ánh xạ do Kế toán dùng còn cấu hình do Quản trị viên dùng |
| UI-09-05-2 | Khung "Mức thuế chưa ánh xạ" là thẻ `readonly-table` thu gọn được đặt TRÊN lưới (luật list L5 cấm khối dưới lưới); chưa kiểm khung có tiền lệ thẻ bảng phía trên một `list` | Dải `g-note` tông cảnh báo một dòng liệt kê mức và số giao dịch (gọn, khó đọc khi nhiều mức lạ ở dữ liệu cũ); hoặc nút "Mức thuế chưa ánh xạ (N)" ở đầu trang mở hộp `detail-dialog` `md` |
| UI-09-05-3 | Dòng của khung chưa ánh xạ có mức 0, 5, 8, 10 có nút `Thêm ánh xạ` mở M2 điền sẵn mức thuế (ngoài SRS); mức khác không nút, ghi "Sửa tay trên hoá đơn" (A-100) | Không nút ở mọi dòng: kế toán gõ lại mức thuế ở M2; hoặc ẩn mức lạ khỏi khung: kế toán không biết có giao dịch phải sửa tay |
| UI-09-05-4 | `Thêm ba mức phổ biến` chạy ngay, không hộp xác nhận (thao tác thêm an toàn, bỏ qua mức đã có), kết quả bằng toast nêu mức đã thêm và mức bỏ qua | Hộp xác nhận liệt kê ba dòng sẽ thêm trước khi chạy: một lớp xác nhận không cần thiết cho việc không phá huỷ |
| UI-09-05-5 | Hai điểm chung: không chip trạng thái (không có `Status`), không Xuất / Nhập Excel; có `Lịch sử` | Thêm `Xuất Excel` theo chuẩn list (R83): ngoài SRS, cần endpoint `Export` |
| UI-09-05-6 | **[dev chốt 2026-12-15]** Lọc danh sách loại theo mức thuế đã nhập, tự chọn khi chỉ một loại; máy chủ vẫn kiểm cặp (kịch bản "chọn 8 với `Percent10` bị từ chối" của AC-M09-090 nay kiểm bằng gọi API) | Liệt kê đủ sáu loại và báo lỗi sai cặp khi Lưu (mặc định cũ): đúng chữ SRS, người dùng dễ chọn sai |
| UI-09-05-7 | **[dev chốt 2026-12-15]** Nhãn loại thuế chỉ hiện tên đọc được, không tên giá trị enum (R-09-05-23; luật chung: không hiện mã kỹ thuật trên màn) | Tên tiếng Việt kèm tên giá trị enum (mặc định cũ) hoặc chỉ tên enum như SRS: người dùng phải đọc mã |
| UI-09-05-8 | Khi Mức thuế là 0 hiện dải cảnh báo hệ quả "chỉ gán được MỘT loại" trong M2 [AI đề xuất] | Không dải: gọn hơn nhưng kế toán chỉ biết khi thêm mức 0 lần hai bị "Mức thuế đã được ánh xạ" |
| UI-09-05-9 | Xoá chỉ ở chân hộp Sửa (đúng SRS), không có xoá ở dòng hay hàng loạt | Thêm nút xoá ở cột tác vụ: nhanh hơn nhưng lệch SRS ("Chỉ hiện khi sửa") |

## Còn mở
- **[dev 2026-11-22, A-89]** `Service.TaxRate` nay NHẬP TỰ DO 0–100 (A-87); dev chấp nhận hệ quả: hoá đơn điện tử lấy NGUYÊN thuế suất của dịch vụ, mức không nằm trong 0 / 5 / 8 / 10 thì người dùng sửa tay trên hoá đơn trước khi phát hành. Khi sinh MOD-09, thiết kế đường xử lý «mức lạ» (cảnh báo + cho sửa tay), không từ chối cứng; `CK_EInvoiceTaxRateMap_*` giữ nguyên. Chức năng này đã chốt theo A-100 (R-09-05-12, R-09-05-16); phần lập hoá đơn còn nợ: F-09-01 đang viết chặn `MUC_THUE_CHUA_ANH_XA` cho mọi mức chưa ánh xạ, phải sửa theo A-89 khi sinh F-09-01.
- Giao diện: đề xuất ở mục Giao diện dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), gồm chín điểm UI-09-05-1…9; mặc định đang dùng là cột "Đề xuất mặc định".
- **OQ-M09-003** (SRS còn mở, đánh dấu `[LỆCH]` ở BR-M09-078) — công thức thuế phí cần kế toán thuế xác nhận (GAP-17): đơn vị `TaxRate` là phần trăm; riêng ánh xạ, mức 0 là `Percent0`, `KCT_KhongChiuThue` hay `KKKNT_KhongKeKhai` và chỉ gán được MỘT loại cho mọi dịch vụ (báo cáo kiểm lại R10 K4-06 đặt mức TRUNG, có thể sai pháp lý trên hoá đơn). Đang dùng: phần trăm; so sánh `TaxRate` đến 3 chữ số thập phân; không ánh xạ ngầm mức 0; mức 0 mặc định `Percent0`; thuế suất dịch vụ chỉ 0, 5, 8, 10 (D92); nếu kế toán thuế cần hai loại ở mức 0 thì thêm cột `ServiceId` tuỳ chọn vào `EInvoiceTaxRateMap` (duy nhất theo `HotelId`, `TaxRate` và `ServiceId` khi có), chưa làm, không đổi hợp đồng.
- **OQ-M09-038** (SRS còn mở) ◐ — nghĩa của hai mã thuế -1 và -2: ghi chú chép từ tài liệu M-Invoice trong mã người dùng là -1 không chịu thuế và -2 không kê khai nộp thuế, tài liệu Viettel S-Invoice ghi ngược lại, chưa có bằng chứng chạy thật. Đang dùng: `MINVOICE` gửi `KCT_KhongChiuThue` là -1 và `KKKNT_KhongKeKhai` là -2 theo ghi chú đã chép; `VIETTEL` và `FAST` chưa khai hai loại này nên bước Ký chặn (R-09-05-18); chờ HD-1 và HD-3.
- **SRS tự lệch (không sửa ở đây):** AC-M09-091 ghi nhập mức 100 và 8,123 là "hợp lệ", nhưng BR-M09-079 và CHECK `CK_EInvoiceTaxRateMap_Pair` chỉ cho cặp 0, 5, 8, 10; hai giá trị đó đúng về miền (R-09-05-3) nhưng không có `TaxRateType` nào khớp nên vẫn không lưu được (R-09-05-7). Mặc định theo BR-M09-079 (và A-81 điểm 3 giữ CHECK này); nếu muốn nhận mức lạ thì phải đổi BR-M09-079, CHECK và AC-M09-091 cùng lúc.
- Tác nhân: SRS ghi Kế toán và Quản trị viên, tệp luồng §4 chỉ ghi `KE_TOAN`; theo tệp luồng (luồng phẳng nên chưa lệch hành vi).
- Câu "Không có mức nào cần thêm", thông báo "Mức thuế phải từ 0 đến 100…" là [AI đề xuất]; tên mã lỗi kỹ thuật cũng vậy, chốt ở GĐ 6 (tên quyền đã chốt theo A-100).
- Thêm ba mức phổ biến là một lệnh nhiều dòng trong một giao dịch (R-09-05-10): SRS không nêu có dùng lô DC-13 hay không; đang không dùng (chỉ ba dòng); GĐ 6 xác nhận.
- Các điểm AI tự đặt ở bảng MOD-09 (A-81, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81)): `CK_EInvoiceTaxRateMap_TaxRate`, `_TaxRateType` và `_Pair` (bảng chỉ nhận 0, 5, 8, 10).
