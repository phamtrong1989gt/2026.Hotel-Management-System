---
id: F-12-01
name: Tồn kho theo sản phẩm
module: Inventory
module_no: 12
actor: QUAN_LY_KHO — Quản lý kho
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.8 §4, doc/modules/MOD-12_kho-toi-thieu/04_F01_ton-kho-theo-san-pham.md, doc/modules/MOD-12_kho-toi-thieu/01_quy-tac-chung.md, doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md, doc/modules/MOD-12_kho-toi-thieu/07_nghiem-thu_F01.md, doc/modules/MOD-12_kho-toi-thieu/08_diem-mo.md, A-09, A-10, A-41, A-42, A-55, A-72, Q-66, Q-67, OQ-M12-005, OQ-M12-007, OQ-M12-014, OQ-M12-030, BR-M12-001, BR-M12-003, BR-M12-005, BR-M12-006, BR-M12-013, BR-M12-014, BR-M12-016, BR-M12-017, BR-M12-018, BR-M12-019, BR-M12-020, BR-M12-045, BR-M12-064, BR-M12-080, BR-M12-084, DC-14, INV-09, INV-20, VW-13, EP-06]
tables:
  - sql-table/StockMovement.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
enums: [EStockMovementType]
open: []
---

# F-12-01 — Tồn kho theo sản phẩm

## Mục tiêu
Cho Quản lý kho (và Thu ngân, Quản lý theo SRS) tra cứu tồn hiện tại và tồn tại một ngày bất kỳ của từng sản phẩm theo dõi kho, cộng các kho hoặc theo từng kho, kèm Tình trạng so với ngưỡng tối thiểu và tối đa của sản phẩm. **Tồn luôn tính ra từ sổ biến động (`StockMovement`), không lưu và không nhập tay** (INV-09, BP-25); chức năng chỉ đọc.

Chức năng nằm ở §4 của tệp luồng (`16_NEW_BusinessFlow.md`, mục 2.8 và §4), KHÔNG phải key quy trình: tác nhân Quản lý kho (`QUAN_LY_KHO`), loại "Đọc; tồn tính ra từ sổ kho, không lưu (INV-09)" (A-42). Làm đổi tồn là việc của các chức năng khác: nhập kho là key K57 (F-12-03), chuyển kho là K58 (F-12-07), ghi kho tự động theo giao dịch Folio là K59 (F-12-05), điều chỉnh theo phiếu kiểm kê là K60 đến K64 (F-12-04, F-12-06). Sổ biến động từng dòng ở F-12-02.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12), khách sạn đã chọn thuộc tập khách sạn được gán (INV-05) và chọn rồi không đổi (D13); client gửi `HotelId` trong mỗi request (A-10).
- Khách sạn có thể chưa có ngày hệ thống hoặc chưa có sản phẩm theo dõi kho: màn vẫn mở được (R-12-01-9, R-12-01-5).
- Bảng đã có: `StockMovement`, `Product`, `Warehouse`, `Unit`, `TimeSystem` (A-72). Cờ `UseWarehouse` do F-02-11 cấu hình; danh mục kho do F-02-16.

## Luồng chính
**Xem tồn** (M12-F01-VIEW, LF-M12-01, LF-M12-02)
1. Người dùng mở chức năng với khách sạn đã chọn: hệ thống đọc ngày hệ thống từ VW-01 làm Ngày tra mặc định và hiện trang đầu (50 dòng) các sản phẩm theo dõi kho, sắp theo `Code` tăng dần [theo mặc định OQ-M12-007 của SRS]. Mặc định bộ lọc Kho trống (mọi kho) và công tắc Xem theo từng kho tắt: mỗi dòng là một sản phẩm, tồn bằng tổng các kho. Giao diện gọi VW-13 MỘT lần cho mỗi trang với ngày tra và bộ lọc Tình trạng; tồn và Tình trạng của mọi dòng đến từ lần gọi đó.
2. Người dùng nhập từ khoá vào ô tìm của cột Sản phẩm: danh sách chỉ còn sản phẩm có `Code` hoặc `Name` chứa chuỗi (không phân biệt hoa thường).
3. Người dùng đổi Ngày tra (chọn được ngày quá khứ hoặc tương lai): tồn và Tình trạng tính lại tại ngày đó (dòng có `Date` không lớn hơn ngày tra). Ngày tra lớn hơn ngày hệ thống cho đúng tồn hiện tại vì không có dòng nào mang ngày tương lai.
4. Người dùng chọn Kho (một hoặc nhiều kho của khách sạn, kể cả kho Ngừng sử dụng): tồn là tổng các kho đã chọn; Tình trạng tính trên tổng đó.
5. Người dùng chọn «Tách từng kho» ở ô lọc cột Kho: mỗi dòng là một cặp (kho, sản phẩm) có ít nhất một dòng sổ kho đến ngày tra, cột Kho ghi tên kho của dòng; tồn và Tình trạng của từng dòng tính riêng cho kho đó.
6. Người dùng lọc Tình trạng (Tất cả, Đã tắt theo dõi, Tồn âm, Dưới tối thiểu, Vượt tối đa, Bình thường): lọc ở máy chủ qua VW-13, tổng số dòng khớp đếm ở máy chủ; giao diện KHÔNG lọc lại trên trang đã tải. Đổi bất kỳ bộ lọc nào thì về trang 1.
7. Người dùng đổi trang, đổi số dòng (tối đa 100) hoặc bấm tiêu đề cột để đổi thứ tự: máy chủ trả trang mới.
8. Người dùng bấm `Làm mới`: hệ thống đọc lại ngày hệ thống từ VW-01 và tính lại tồn cho các dòng đang hiện.
9. Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống"; ô Ngày tra để trống và tồn tính mọi dòng; vẫn xem được.
10. Lối tắt trên dòng: `Xem biến động` mở F-12-02 đã lọc theo sản phẩm của dòng; `Nhập kho` mở hộp lập phiếu nhập F-12-03 (sản phẩm của dòng nằm sẵn trong bảng hàng, số lượng trống, kho của dòng khi xem theo từng kho, hoặc kho đang chọn ở cột Kho); `Chuyển kho` mở hộp F-12-07 (kho nguồn cũng vậy); `Kiểm kê` mở màn lập phiếu F-12-04 với phiếu Nháp mới đã có dòng của sản phẩm. Quyền kiểm ở nút Lưu của chức năng đích.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-12-01-1 | Chức năng chỉ ĐỌC và KHÔNG thuộc key nào (§4 tệp luồng): không ghi dữ liệu, không ghi dòng `StockMovement`, không phát sự kiện, không có ô nhập hay nút sửa số tồn; muốn đổi tồn phải ghi dòng qua Nhập kho (F-12-03), Chuyển kho (F-12-07), ghi kho tự động (F-12-05) hoặc phiếu kiểm kê (F-12-04). Gọi API ghi hay sửa tồn bị từ chối. | 16_NEW_BusinessFlow §4, A-42, BR-M12-020, INV-09, AC-M12-040 |
| R-12-01-2 | Mọi truy vấn mang `HotelId` của khách sạn đang mở; máy chủ đối chiếu `HotelId` của lệnh với sản phẩm và với kho trong bộ lọc, từ chối khi sai (kể cả gọi thẳng API) và không đọc dữ liệu khách sạn khác. | BR-M12-001, BR-M12-080, A-10, INV-05 |
| R-12-01-3 | Tồn của một (kho, sản phẩm) tại ngày D luôn TÍNH RA từ `StockMovement`: tổng `Quantity` dòng `Import` có `Date` không lớn hơn D và cùng kho, cộng tổng `Quantity` có dấu của dòng `Adjustment` cùng điều kiện, trừ tổng `Quantity` của dòng `Export` cùng điều kiện. Tồn của sản phẩm là tổng tồn các kho đã chọn (bộ lọc Kho; trống là mọi kho). Không có bảng, cột hay bộ nhớ nào lưu tồn làm nguồn sự thật. | BR-M12-003, BR-M12-018, INV-09, BP-25, LF-M12-02 |
| R-12-01-4 | Tồn có thể âm (hợp lệ: bán không bị chặn khi thiếu tồn) và hiện tối đa 3 chữ số thập phân, không đệm số 0 (96 hiện «96», 1,5 hiện «1,5»; dev chốt 2026-12-13). Chức năng không chặn và không cảnh báo thay MOD-14: cảnh báo tồn âm đi bằng EV-13 lúc ghi dòng, không do màn này phát. | BR-M12-014, BR-M12-013, GAP-09, BR-M12-003 |
| R-12-01-5 | Danh sách gồm sản phẩm của khách sạn đang mở thoả MỘT trong hai điều kiện: `UseWarehouse` true; hoặc đã có ít nhất một dòng `StockMovement`. Sản phẩm `UseWarehouse` false chưa có dòng nào KHÔNG hiện; sản phẩm `UseWarehouse` false có dòng cũ vẫn hiện với Tình trạng "Đã tắt theo dõi"; sản phẩm `UseWarehouse` true chưa có dòng nào hiện với tồn 0. | BR-M12-017, GAP-18, AC-M12-039 |
| R-12-01-6 | Danh sách KHÔNG lọc theo `Product.Status` (SRS không nêu): sản phẩm Ngừng sử dụng mà thoả R-12-01-5 vẫn hiện vì còn dữ liệu kho; nút `Nhập kho` và `Chuyển kho` trên dòng chỉ hiện khi `UseWarehouse` true và `Status` true, nút `Kiểm kê` chỉ cần `UseWarehouse` true. | BR-M12-017, 04_F01 (bảng nút), OQ-M12-004 (đã đóng) [AI đề xuất cho dòng Status] |
| R-12-01-7 | Đơn vị tính hiện tên `Unit` theo `Product.UnitId` mỗi lần xem (VW-10), kể cả đơn vị đã Ngừng sử dụng; MOD-12 không lưu bản sao tên. `Code` hiện tối đa 50 ký tự, `Name` tối đa 200. | BR-M12-017, VW-10, 04_F01 (Trường dữ liệu) |
| R-12-01-8 | Ngày tra mặc định là ngày hệ thống của khách sạn (VW-01); người dùng chọn được ngày bất kỳ, kể cả quá khứ và tương lai. Tồn tại ngày tra tính theo R-12-01-3; ngày tra lớn hơn ngày hệ thống cho cùng giá trị với tồn hiện tại vì dòng sổ luôn mang ngày hệ thống lúc ghi (không ghi lùi, không ghi tương lai). Mọi so sánh ngày dùng ngày hệ thống (DC-01), không dùng ngày đồng hồ. | BR-M12-018, BR-M12-006, INV-20, DC-01, AC-M12-008, AC-M12-037 |
| R-12-01-9 | Khách sạn chưa có dòng `TimeSystem`: VW-01 không trả ngày, màn hiện "Khách sạn chưa có ngày hệ thống"; ô Ngày tra để trống và tồn tính mọi dòng; xem tồn, xem sổ và xem danh sách phiếu vẫn dùng được (chỉ các lệnh ghi bị khoá). | BR-M12-016, GAP-01, INV-24, AC-M12-019 |
| R-12-01-10 | Bộ lọc Kho (máy chủ nhận một hoặc nhiều kho; màn chọn MỘT kho mỗi lần — UI-12-01-7) lấy kho của khách sạn đang mở, kể cả kho Ngừng sử dụng (còn dữ liệu); trống là mọi kho. Tên kho đọc qua `Warehouse` (VW-07); kho đã ngừng vẫn hiện tên. Danh sách kho trong một lần gọi VW-13 tối đa 100 kho. | BR-M12-084, BR-M12-080, BR-M12-045 |
| R-12-01-11 | Xem theo từng kho (mục «Tách từng kho» của ô lọc cột Kho; mặc định không chọn): không chọn thì mỗi dòng là một sản phẩm với tồn cộng các kho đã chọn; bật thì mỗi dòng là một cặp (kho, sản phẩm), có thêm cột Kho, và CHỈ liệt kê cặp có ít nhất một dòng `StockMovement` đến ngày tra (sản phẩm theo dõi kho chưa có dòng nào ở kho đó thì không hiện ở kho đó). | BR-M12-084, BR-M12-045, AC-M12-142 |
| R-12-01-12 | Ở chế độ cộng các kho (công tắc tắt), sản phẩm thoả R-12-01-5 vẫn hiện kể cả khi không có dòng nào ở các kho đã chọn, với tồn 0. | BR-M12-017, BR-M12-084 [AI đề xuất] |
| R-12-01-13 | Cột Tình trạng có năm giá trị, xét theo thứ tự: "Đã tắt theo dõi" (`UseWarehouse` false); "Tồn âm" (tồn đang hiện nhỏ hơn 0); "Dưới tối thiểu" (`MinimumInventory` có giá trị và tồn nhỏ hơn `MinimumInventory`); "Vượt tối đa" (`MaximumInventory` có giá trị và tồn lớn hơn `MaximumInventory`); "Bình thường" (còn lại). Bộ lọc Tình trạng thêm giá trị "Tất cả" (mặc định). Tình trạng là giá trị TÍNH RA, không lưu và không có enum ở `enums.md`. | BR-M12-019, AC-M12-038 |
| R-12-01-14 | "Tồn đang hiện" khi xét Tình trạng là tồn cộng các kho của tập kho đang xem (bộ lọc Kho; trống là mọi kho) hoặc tồn của dòng ở chế độ theo từng kho. Ngưỡng `MinimumInventory` và `MaximumInventory` luôn là của SẢN PHẨM, không có ngưỡng riêng từng kho; màn hiện chú thích "Ngưỡng là của sản phẩm". Một kho âm mà tổng các kho đang xem không âm thì KHÔNG hiện Tồn âm ở chế độ cộng các kho: xem ở chế độ theo từng kho hoặc qua EV-13 (kiểm theo từng kho). | BR-M12-019, OQ-M12-030 (đã đóng), AC-M12-142, AC-M12-161 |
| R-12-01-15 | Hai ngưỡng chỉ dùng để HIỂN THỊ Tình trạng, không phát sự kiện và không chặn thao tác nào. | BR-M12-019, OQ-M12-005 (đã đóng), AC-M12-038 |
| R-12-01-16 | Tồn tính ra và Tình trạng chỉ có MỘT nơi tính là VW-13 (MOD-15 cũng đọc hai giá trị này từ đó): giao diện gọi VW-13 MỘT lần cho mỗi trang với `AsOfDate` (Ngày tra) và bộ lọc Tình trạng làm tham số, nên tồn và Tình trạng cùng một ngày tra, tổng số dòng khớp đếm đúng ở máy chủ; giao diện KHÔNG tự cộng lại tồn từ dòng thô và KHÔNG lọc lại Tình trạng trên trang đã tải. | BR-M12-019, BR-M12-045, VW-13, AC-M12-133, AC-M12-036 |
| R-12-01-17 | Tìm theo từ khoá: danh sách chỉ còn sản phẩm có `Code` hoặc `Name` chứa chuỗi nhập, không phân biệt hoa thường. Trên giao diện ô tìm nằm ở tiêu đề cột Sản phẩm (luật L4 của khung FE) thay cho ô tìm nhanh riêng của SRS; máy chủ vẫn nhận MỘT tham số từ khoá khớp cả hai trường. | BR-M12-017, 04_F01 (Trường dữ liệu), UI-12-01-4 [AI đề xuất cách đặt ô] |
| R-12-01-18 | Danh sách sắp mặc định theo `Code` sản phẩm tăng dần; bấm tiêu đề cột đổi thứ tự; phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14), mặc định 50 dòng mỗi trang, tối đa 100, kèm tổng số dòng khớp bộ lọc. Các giá trị mặc định này do người viết SRS đề xuất. | 04_F01 (Luồng), DC-14, OQ-M12-007 (mở) |
| R-12-01-19 | Nút `Làm mới` đọc lại ngày hệ thống từ VW-01 và tính lại tồn cho các dòng đang hiện (Ngày tra mặc định theo ngày hệ thống mới; người dùng đã chọn ngày khác thì giữ ngày đó). | 04_F01 (bảng nút), BR-M12-018 |
| R-12-01-20 | Lối tắt trên dòng: `Xem biến động` (luôn hiện) mở F-12-02 đã lọc theo sản phẩm của dòng; `Nhập kho` mở F-12-03 và `Chuyển kho` mở F-12-07, chỉ hiện khi sản phẩm có `UseWarehouse` true và `Status` true, mang kho của dòng khi đang xem theo từng kho, hoặc kho đang chọn ở cột Kho (UI-12-01-7); `Kiểm kê` mở màn lập phiếu F-12-04 với phiếu Nháp mới đã có dòng của sản phẩm, chỉ hiện khi `UseWarehouse` true. Ngoài lối tắt trên dòng, đầu trang có nút chính `Nhập kho` mở F-12-03 KHÔNG điền sẵn sản phẩm, chỉ hiện khi vai trò có quyền nhập kho của F-12-03 (dev chốt 2026-12-13). Quyền kiểm ở nút Lưu của chức năng đích, không ở màn này. | 04_F01 (bảng nút), BR-M12-083, BR-M12-084 |
| R-12-01-21 | Đổi cờ `UseWarehouse` không hồi tố: bật cờ cho sản phẩm đã từng bán thì tồn bắt đầu từ 0 và tồn đầu kỳ nhập bằng Nhập kho hoặc phiếu kiểm kê (F-02-11 R-02-11-18 nhắc người dùng); tắt cờ thì ngừng ghi dòng bán, Nhập kho và kiểm kê mới, dòng đã ghi giữ nguyên và sản phẩm hiện "Đã tắt theo dõi". | BR-M12-005, GAP-18, F-02-11 |
| R-12-01-22 | Giai đoạn 1 tính tồn trực tiếp từ sổ có chỉ mục (`HotelId`, `WarehouseId`, `ProductId`, `Date`) cho tồn từng kho và (`HotelId`, `ProductId`, `Date`) cho tồn cộng các kho. MOD-12 CÓ THỂ thêm bảng đệm tồn dựng lại được (EP-06) khi đo thấy quá chậm: bảng đệm KHÔNG phải nguồn sự thật, chỉ cập nhật trong cùng giao dịch ghi `StockMovement` dưới khoá `Product`, xoá đi dựng lại được, mọi kết quả đọc PHẢI bằng tồn tính trực tiếp từ sổ (lệch thì sổ thắng). Ngưỡng thời gian "quá chậm" chưa có số. | BR-M12-064, BR-M12-003, EP-06, OQ-M12-014 (mở), AC-M12-077 |
| R-12-01-23 | Xem là thao tác chỉ đọc: không có giao dịch ghi, không khoá độc quyền `TimeSystem` hay `Product` (nên không làm giao dịch ghi kho chờ và không bị chờ), không phát sự kiện, không ghi nhật ký của lõi cho thao tác xem. | 04_F01 (Hậu điều kiện); không khoá và không nhật ký [AI đề xuất] |
| R-12-01-24 | Chức năng không xuất file và không in; báo cáo tồn kho thuộc MOD-15 (đọc VW-13). Màn không có `Xuất Excel`. | 00_index (Không làm), BR-M12-045 |
| R-12-01-25 | Quyền theo `Controller/Action` ở SSO (A-09): màn danh sách là thao tác chỉ xem, không phải key (tên `Stock/Index` [AI đề xuất]); mã truy vết SRS (không dùng làm tên quyền): M12-F01-VIEW. SRS cho cả Thu ngân và Quản lý; tệp luồng gán `QUAN_LY_KHO` cho chức năng; luồng phẳng D12. | A-09, 16_NEW_BusinessFlow §4, M12-F01-VIEW |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS khi SRS có nêu.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khách sạn chưa có ngày hệ thống | (không lỗi) | "Khách sạn chưa có ngày hệ thống"; Ngày tra để trống; tồn tính mọi dòng; vẫn xem được |
| Ngày tra sai định dạng, Tình trạng ngoài sáu giá trị, hoặc công tắc không hợp lệ | FILTER_INVALID | "Bộ lọc không hợp lệ."; từ chối, không đọc [AI đề xuất câu chữ] |
| Bộ lọc Kho có quá 100 kho | FILTER_INVALID | Từ chối, không đọc [AI đề xuất; giới hạn theo VW-13] |
| Kho trong bộ lọc hoặc truy vấn thuộc khách sạn khác, hoặc `HotelId` lệch | HOTEL_MISMATCH | Từ chối ở máy chủ, không đọc dữ liệu khách sạn kia [AI đề xuất tên mã] |
| Số trang vượt tổng số trang | (không lỗi) | Trả danh sách rỗng kèm tổng số dòng |
| Khách sạn chưa có sản phẩm nào theo dõi kho, hoặc bộ lọc không khớp dòng nào | (không lỗi) | Trạng thái rỗng (xem mục Giao diện) |
| Gọi API ghi hoặc sửa số tồn | NOT_SUPPORTED | Không có thao tác đó; từ chối, tồn không đổi |
| Tải VW-13 lỗi hoặc quá thời gian | LOAD_FAILED | Hiện trạng thái lỗi tải kèm "Thử lại"; không hiện tồn cũ [AI đề xuất] |

## Phạm vi dữ liệu & quyền
- Quản lý kho thấy tồn của mọi sản phẩm và kho của khách sạn đang mở; không thấy khách sạn khác (A-10). SRS cho cả Thu ngân và Quản lý xem; tệp luồng gán `QUAN_LY_KHO` (A-40); luồng phẳng D12.
- Quyền theo `Controller/Action` ở SSO (A-09): màn danh sách `Stock/Index` [AI đề xuất]; không có quyền ghi vì chức năng không ghi. Mã truy vết SRS: M12-F01-VIEW.
- MOD-15 đọc kho qua VW-13 (cùng nguồn tồn và Tình trạng), không qua màn này.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StockMovement` | SELECT | `ProductId`, `WarehouseId`, `Type`, `Quantity`, `Date` (lọc `HotelId`, danh sách `WarehouseId`, `Date` không lớn hơn ngày tra) — cộng dồn tồn từng kho và cộng các kho qua VW-13; không trả dòng thô ra màn |
| `Product` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `UnitId`, `MinimumInventory`, `MaximumInventory`, `UseWarehouse`, `Status` (lọc `HotelId`; tìm `Code` hoặc `Name`; sắp `Code`) |
| `Warehouse` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `IsActive` — danh sách bộ lọc Kho (kể cả kho đã ngừng) và cột Kho; bảng của MOD-02 |
| `Unit` | SELECT | `Id`, `Name` — tên đơn vị tính theo `Product.UnitId` (VW-10), kể cả đơn vị đã ngừng; bảng của MOD-01 |
| `TimeSystem` | SELECT | `HotelId`, `Date` — ngày hệ thống (VW-01) làm Ngày tra mặc định; bảng của MOD-11 |
| Mọi bảng | INSERT / UPDATE / DELETE | Không có; chức năng chỉ đọc |

Tồn và Tình trạng không có bảng lưu; nếu thêm bảng đệm tồn (EP-06, R-12-01-22) thì là bảng dựng lại được, chưa có tệp ở `sql-table/` nên không khai ở `tables:`. Báo cáo tồn kho của MOD-15 đọc kho qua VW-13, không qua chức năng này (F-15-09); MOD-15 không có bảng riêng.

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ, nút, hàng chip và hàng tìm ở cột lấy từ khung FE (`list` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `ux/ux-global.md` §4b U21); cột, bộ lọc và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F01_ton-kho-theo-san-pham`) và AC-M12-019, 038, 039, 133, 142. **SRS chỉ mô tả bằng chữ (ô tìm nhanh, ô chọn Ngày tra, bộ lọc Kho, công tắc, bộ lọc Tình trạng, phân trang), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Danh sách tồn kho (`list`, chỉ đọc, mục menu trái «Tồn kho» của nhóm «Kho hàng», xem UI-12-01-1). Từ menu ⋮ của dòng: `Xem biến động` → F-12-02 đã lọc theo sản phẩm; `Nhập kho` → hộp của F-12-03; `Chuyển kho` → hộp của F-12-07; `Kiểm kê` → màn lập phiếu của F-12-04. Không có màn thêm, sửa, xoá; không có hộp xác nhận.

**M1 — Danh sách tồn kho.** Đầu trang: tiêu đề «Tồn kho» (A-200: không còn hàng tab); bên phải nút chính `Nhập kho` (dev chốt 2026-12-13; chỉ khi có quyền nhập kho), nút `Làm mới` và nút trợ giúp; KHÔNG có `Thêm mới`, `Xuất Excel`, `Lịch sử` (UI-12-01-9). Hàng công cụ trên lưới: bên trái hàng chip Tình trạng *Tất cả · Đã tắt theo dõi · Tồn âm · Dưới tối thiểu · Vượt tối đa · Bình thường* (kèm số đếm; mặc định "Tất cả"; UI-12-01-2); không có cụm tham số riêng (UI-12-01-7): ba tham số của VW-13 đặt ở hàng lọc của lưới — ô **Kho** ở cột Kho (một ô chọn: "Cộng tất cả kho" mặc định · "Tách từng kho" · tên từng kho, kèm "(đã ngừng)" cho kho ngừng) và ô **Ngày tra** (ô ngày, điền sẵn ngày hệ thống) ở cột "Tồn đến ngày".

Lưới (8 cột hiện mặc định): STT · Sản phẩm (tên đậm, dòng phụ mã `Code`; có ô tìm ở tiêu đề cột khớp mã hoặc tên; UI-12-01-3, UI-12-01-4) · Kho (luôn hiện; dòng cộng mọi kho ghi "Tất cả kho", đang chọn một kho thì ghi tên kho đó) · Đơn vị tính · Tồn đến ngày (tại ngày tra; số căn phải, tối đa 3 chữ số thập phân, không đệm số 0, số âm có dấu trừ; UI-12-01-5) · Tối thiểu · Tối đa (`MinimumInventory`, `MaximumInventory`, căn phải, trống hiện "—") · Tình trạng (pill có viền: "Tồn âm" đỏ, "Dưới tối thiểu" cam, "Vượt tối đa" xanh dương, "Bình thường" xám, "Đã tắt theo dõi" xám có biểu tượng; UI-12-01-6). Tiêu đề hai cột ngưỡng có `title` "Ngưỡng là của sản phẩm", và dòng chú thích nhỏ "Ngưỡng là của sản phẩm" hiện dưới lưới khi ô Kho đang chọn một kho hoặc "Tách từng kho". Ngày tra lớn hơn ngày hệ thống: dòng gợi ý "Chưa có biến động sau ngày hệ thống; tồn hiện là tồn hiện tại". Sắp mặc định `Code` tăng dần; phân trang 50 dòng (tối đa 100). Cột tác vụ: menu ⋮ gồm `Xem biến động`, `Nhập kho`, `Chuyển kho`, `Kiểm kê` (hiện theo điều kiện ở R-12-01-20); bấm đúp dòng = `Xem biến động` (UI-12-01-8). Nạp lại khi đổi tham số hoặc bộ lọc; đang tải: skeleton của lưới.

Trạng thái đặc biệt: khách sạn chưa có ngày hệ thống: `g-note` tông cảnh báo "Khách sạn chưa có ngày hệ thống" ở đầu trang, ô Ngày tra trống, lưới vẫn hiện; rỗng chưa có dữ liệu: "Khách sạn chưa có sản phẩm theo dõi kho." kèm lời nhắc bật theo dõi kho ở Cấu hình khách sạn (F-02-11); rỗng do lọc: "Không có sản phẩm khớp bộ lọc." + nút "Xóa bộ lọc"; lỗi tải: `g-error-state` + "Thử lại".

**Hình phác (M1).**
```
 M1  [Tồn kho] Sổ biến động  Chuyển kho  Phiếu kiểm kê  ...   [Nhập kho] [Làm mới] [?]
 Tất cả | Đã tắt theo dõi (2) | Tồn âm (1) | Dưới tối thiểu (4) | Vượt tối đa (0) | Bình thường (113)
 STT Sản phẩm               Kho                  Đơn vị  Tồn đến ngày  Tối thiểu Tối đa  Tình trạng
     [Tìm…]                 [Cộng tất cả kho v]          [21/11/2026]
  1  Bia 333 lon (BIA333)   Tất cả kho           Lon                9          5         —     (Bình thường)
  2  Lạc rang (LAC01)       Tất cả kho           Gói               -3          —         —     (Tồn âm)        [⋮]
  3  Nước suối (NUOC01)     Tất cả kho           Chai               2         10        50     (Dưới tối thiểu)
 Ngưỡng là của sản phẩm.                                      Trang 1/3  50 dòng
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-12-01-1 | [Đảo bởi dev 2026-12-15, A-200: bỏ hàng tab chung vì «tab lồng xấu»] Các màn của module Kho là BẢY mục PHẲNG ở menu trái, nhóm «Kho hàng», theo thứ tự Tồn kho · Phiếu nhập kho · Chuyển kho · Kiểm kê · Sổ biến động · Đối soát kho · Kiểm toàn vẹn kho; mỗi màn có tiêu đề + biểu tượng đúng tên mục menu và MỘT controller riêng (lõi dựng menu một controller một mục) | Hàng tab chung ở đầu trang không có tiêu đề riêng (phương án cũ của A-118): bị dev chê, thêm một hàng chiều cao mỗi màn |
| UI-12-01-2 | Hàng chip Tình trạng có số đếm, đếm qua một endpoint `Count` (một lần quét trả đủ năm số theo ngày tra và kho đang chọn); endpoint này nằm NGOÀI SRS, lọc vẫn qua VW-13 | Chỉ ô lọc Tình trạng ở tiêu đề cột, không chip, không số đếm, không endpoint `Count`: gọn hơn, nhưng lệch điểm chung C1 và người dùng không thấy ngay số sản phẩm tồn âm |
| UI-12-01-3 | Gộp `Code` và `Name` vào MỘT cột "Sản phẩm" (tên đậm, mã ở dòng phụ) để đủ 8 cột với STT và cột Kho; SRS liệt kê `Code`, `Name` là hai cột | Tách hai cột và ẩn mặc định cột "Tối đa" (người dùng bật ở cấu hình cột): đúng danh sách cột SRS nhưng ẩn một ngưỡng |
| UI-12-01-4 | Ô tìm ở tiêu đề cột Sản phẩm (luật L4), một ô khớp cả `Code` lẫn `Name`, thay ô tìm nhanh riêng của SRS | Giữ một ô "Tìm" riêng ở hàng công cụ đúng chữ SRS: trái luật L4 và máy canh UL15 sẽ cảnh báo |
| UI-12-01-5 | Tồn hiện tối đa 3 chữ số thập phân, không đệm số 0 (96 ⇒ «96», 1,5 ⇒ «1,5»), số âm có dấu trừ, không tô đỏ riêng (pill Tình trạng đã nói "Tồn âm"); dev chốt 2026-12-13, đảo mặc định cũ (đủ 3 chữ số) | Đủ 3 chữ số (9,000): khớp chữ "3 chữ số thập phân" của SRS nhưng khó đọc với hàng đếm nguyên (lon, chai) |
| UI-12-01-6 | Pill Tình trạng: "Tồn âm" đỏ, "Dưới tối thiểu" cam, "Vượt tối đa" xanh dương, "Bình thường" xám (giá trị lặp nhiều nhất, để màu mạnh dành cho ba tình trạng cần chú ý), "Đã tắt theo dõi" xám có biểu tượng | "Bình thường" xanh lá: đúng quy ước màu "hoạt động" nhưng một cột đầy pill xanh lá, màu mạnh loãng đi |
| UI-12-01-7 | (dev chốt 2026-12-15, thay mặc định cũ) Không có hàng tham số trên lưới: cột Kho LUÔN hiện, ô lọc ở tiêu đề cột chọn một trong «Cộng tất cả kho» (mặc định) · «Tách từng kho» · một kho; Ngày tra là ô lọc của cột «Tồn đến ngày», điền sẵn ngày hệ thống | Giữ Ngày tra, Kho (chọn nhiều) và công tắc Xem theo từng kho ở hàng công cụ: cộng riêng được vài kho nhưng tốn một hàng chiều cao và ô lọc nằm xa cột của nó |
| UI-12-01-8 | Menu ⋮ trên dòng có bốn mục; bấm đúp dòng mở F-12-02 đã lọc theo sản phẩm (hành động hay dùng nhất) | Bấm đúp không làm gì, chỉ có menu ⋮: tránh mở nhầm màn khác khi bấm đúp |
| UI-12-01-9 | KHÔNG có `Xuất Excel`, `Nhập Excel`, `Lịch sử` (SRS: không xuất file, không in; báo cáo tồn kho thuộc MOD-15; màn chỉ đọc không có dòng nhật ký riêng; điểm chung C2, C3) | Thêm `Xuất Excel` theo chuẩn list: thêm endpoint `Export` và mã hành động, ngoài SRS và trùng việc của MOD-15 |

## Còn mở
- Giao diện: đề xuất của AI ở mục Giao diện, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- OQ-M12-007 (SRS, mở): giá trị mặc định của giao diện — thứ tự sắp xếp của danh sách tồn, số dòng mỗi trang. Đang dùng mặc định của SRS: `Code` tăng dần, 50 dòng mỗi trang (R-12-01-18).
- OQ-M12-014 (SRS, mở): ngưỡng thời gian nào của việc tính tồn từ sổ thì thêm bảng đệm dựng lại được (EP-06). Đang dùng mặc định của SRS: giai đoạn 1 tính trực tiếp từ sổ có chỉ mục, người triển khai đo trên dữ liệu thật rồi quyết (R-12-01-22).
- SRS lệch luật khung FE: SRS nêu "ô tìm nhanh" riêng; luật L4 của khung đòi ô tìm ở tiêu đề cột. Đang theo L4 (UI-12-01-4, R-12-01-17); SRS không sửa.
- Tình trạng tồn (năm giá trị) không có enum ở `enums.md` vì là giá trị tính ra của VW-13: nếu GĐ 6 muốn mã máy cho Tình trạng thì thêm enum sau (chỉ thêm, CR-02) [AI đề xuất].
- Sản phẩm Ngừng sử dụng có hiện trong danh sách không: SRS (BR-M12-017) chỉ nêu `UseWarehouse` và có dòng, không nêu `Status`; đang để hiện khi thoả điều kiện (R-12-01-6), đổi nếu dev muốn ẩn sản phẩm đã ngừng.
- VW-13, VW-07, VW-10, VW-01 là khung nhìn của hợp đồng liên module, chưa có mã; việc đọc khung nhìn hay đọc thẳng bảng chốt ở GĐ 6.
