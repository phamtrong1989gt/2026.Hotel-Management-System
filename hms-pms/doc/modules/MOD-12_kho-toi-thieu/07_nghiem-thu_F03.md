---
part_of: MOD-12
file: 07_nghiem-thu_F03.md
kind: acceptance
function: M12-F03
read_first: 00_index.md
also_read: [04_F03_nhap-kho.md]
---
# MOD-12 Nghiệm thu M12-F03 Nhập kho

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M12-001 | Khách sạn A có sản phẩm "Bia" với `UseWarehouse` true và `Status` true, chưa có dòng kho; ngày hệ thống 2026-11-14 | Nhân viên kho mở Nhập kho, chọn "Bia", nhập `Quantity` 24, không đổi ô Ngày (chỉ đọc, bằng ngày hệ thống), để trống `Note`, bấm Lưu | Ghi đúng một dòng `Type` 0, `Quantity` 24, `Date` 2026-11-14, `ReferenceTransactionItemId` trống, `HotelId` của khách sạn A, `CreatedDate` và `CreatedUser` có giá trị; tồn hiện tại là 24 và M12-F01 hiện 24 | BR-M12-003, BR-M12-004, BR-M12-008, BR-M12-010, BR-M12-027, BR-M12-029 |
| AC-M12-002 | Hộp thoại Nhập kho đang mở | Nhập `Quantity` 0, rồi nhập -5 | Hiện "Số lượng nhập phải lớn hơn 0" dưới ô Số lượng và nút Lưu bị khoá; lệnh gọi thẳng với `Quantity` 0 hoặc âm bị từ chối, không ghi dòng nào | BR-M12-004, BR-M12-026 |
| AC-M12-003 | Hộp thoại Nhập kho đang mở | Nhập `Quantity` 10000000, rồi nhập 1.2345, rồi nhập 9999999.999 | Giá trị đầu hiện "Số lượng nhập tối đa 9,999,999.999" và giá trị hai hiện "Số lượng nhập tối đa 3 chữ số thập phân", cả hai khoá nút Lưu; giá trị 9999999.999 lưu được; ô Số lượng hiện đơn vị tính của sản phẩm và không có ô quy đổi đơn vị | BR-M12-004, BR-M12-026 |
| AC-M12-004 | Sản phẩm "Khăn" có `UseWarehouse` false | Mở Nhập kho; gọi thẳng lệnh Nhập kho với "Khăn" | Danh sách chọn không có "Khăn"; lệnh gọi thẳng bị từ chối "Sản phẩm không theo dõi kho"; không ghi dòng nào | BR-M12-005, BR-M12-025 |
| AC-M12-007 | Ngày hệ thống 2026-11-14 | Gọi thẳng lệnh Nhập kho với `Date` 2026-11-13, rồi với `Date` 2026-11-15 | Cả hai lệnh bị từ chối với "Ngày phải bằng ngày hệ thống 2026-11-14"; không ghi dòng nào | BR-M12-006, BR-M12-027 |
| AC-M12-009 | Hộp thoại Nhập kho đang mở | Nhập `Note` 501 ký tự; sau đó nhập 500 ký tự; sau đó để trống | 501 ký tự: nút Lưu bị khoá và hiện "Ghi chú tối đa 500 ký tự."; 500 ký tự và trống: lưu được | BR-M12-028 |
| AC-M12-134 | Hộp thoại Nhập kho vừa mở, chưa chọn sản phẩm | Nhập `Quantity` 5 và quan sát nút Lưu; rồi gọi thẳng lệnh Nhập kho không có `ProductId` | Hiện "Vui lòng chọn sản phẩm." dưới ô Sản phẩm và nút Lưu bị khoá; lệnh gọi thẳng bị từ chối với cùng thông điệp, không ghi dòng nào | BR-M12-025 |
| AC-M12-144 | Ngày hệ thống 2026-11-14; "Bia" có tồn 24 ở "Kho chính" và 6 ở "Quầy bar"; kho "Kho cũ" Ngừng sử dụng; kho "Kho B" thuộc khách sạn khác | (a) Mở Nhập kho "Bia" không đổi kho, nhập 10 và Lưu; (b) mở Nhập kho, chọn "Quầy bar", nhập 5 và Lưu; (c) xem danh sách ô Kho; (d) gọi thẳng lệnh Nhập kho không mang kho; (e) gọi thẳng lệnh với "Kho cũ"; (f) gọi thẳng lệnh với "Kho B" | (a) ô Kho điền sẵn "Kho chính"; hộp thoại hiện Tồn hiện tại 24 và Tồn sau nhập 34; ghi một dòng Import 10 ở "Kho chính" (tồn 34, "Quầy bar" vẫn 6); (b) hộp thoại hiện Tồn hiện tại 6 và Tồn sau nhập 11; ghi Import 5 ở "Quầy bar" (tồn 11, "Kho chính" vẫn 34); (c) danh sách chỉ có "Kho chính" và "Quầy bar", không có "Kho cũ"; (d) bị từ chối "Vui lòng chọn kho."; (e) và (f) bị từ chối "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng"; (d), (e), (f) không ghi dòng nào | BR-M12-083, BR-M12-080, BR-M12-001 |
