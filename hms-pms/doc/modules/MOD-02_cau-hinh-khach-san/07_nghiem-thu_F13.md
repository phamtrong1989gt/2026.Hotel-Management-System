---
part_of: MOD-02
file: 07_nghiem-thu_F13.md
kind: acceptance
function: M02-F13
read_first: 00_index.md
also_read: [04_F13_thue-va-phi.md]
---
# MOD-02 Nghiệm thu M02-F13 Thuế và phí

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M02-101 | Hộp thoại thêm mức thuế phí đang mở | Để trống `Type`; nhập `Percentage` -1; nhập `Percentage` 101; sau đó chọn `Type` Tax với `Percentage` 8 | Ba trường hợp đầu làm Lưu khoá; trường hợp cuối lưu được; hộp thoại không có trường `taxPrice`, `Code`, `Name` | BR-M02-085 |
| AC-M02-102 | Khách sạn có mức Tax 8; dịch vụ "MB01" đã chọn nhanh 8 cho `TaxRate` và đã có giao dịch | Sửa mức Tax 8 thành 5; sau đó xoá mức đó; mở form dịch vụ để chọn nhanh | "MB01" vẫn có `TaxRate` 8; giao dịch cũ không đổi; form dịch vụ chỉ liệt kê mức đang Sử dụng theo đúng `Type` | BR-M02-086 |
| AC-M02-103 | Khách sạn đã có mức Tax 8 | Thêm mức Tax 8 lần nữa; thêm mức ServiceCharge 8 | Lần đầu bị từ chối với "Mức này đã tồn tại"; lần hai lưu được | BR-M02-087 |
| AC-M02-179 | Khách sạn có mức Tax 8, Tax 10, ServiceCharge 5; `DefaultTaxRate` 10, `DefaultServiceCharge` 5 | (a) Xoá mức Tax 10; (b) ngừng sử dụng mức ServiceCharge 5; (c) sửa mức Tax 10 thành 5; (d) xoá mức Tax 8; (e) đổi `DefaultTaxRate` sang 8 ở tab 1 rồi xoá mức Tax 10 | (a), (b), (c) bị từ chối với "Mức này đang là mức thuế mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước" (mức phí dịch vụ nói "mức phí dịch vụ mặc định"), không ghi gì; (d) xoá được vì không phải mức mặc định; (e) sau khi đổi mặc định, xoá mức Tax 10 thành công | BR-M02-138 |
| AC-M02-230 | Hộp thoại thêm mức thuế phí đang mở, đã chọn `Type` ServiceCharge | Nhập `Percentage` 8,125; 100,001; 8,12; 100; gọi thẳng máy chủ với `Percentage` 8,125 | 8,125 và 100,001 bị từ chối "Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân" ở giao diện và ở máy chủ, không ghi; 8,12 và 100 lưu được | BR-M02-085, BR-M02-151 |
| AC-M02-250 | Hộp thoại thêm mức thuế phí đang mở ở khách sạn có mức Tax 8, Tax 10 và ServiceCharge 5; Tax 10 đang là `DefaultTaxRate` | Chọn `Type` Tax rồi lần lượt nhập `Percentage` 7, 3,5, 12; nhập 0 rồi Lưu; nhập 5 rồi Lưu; gửi thẳng lệnh thêm mức Tax 9; chọn `Type` ServiceCharge, nhập 12 rồi Lưu; mở ô Thuế mặc định ở tab 1; gửi thẳng lệnh đặt `DefaultTaxRate` 7 | 7, 3,5, 12 và lệnh Tax 9 bị từ chối "Thuế suất chỉ nhận 0, 5, 8 hoặc 10" ở giao diện và máy chủ, không ghi; Tax 0 và Tax 5 lưu được (mỗi mức một dòng, cặp (`Type`, `Percentage`) duy nhất); ServiceCharge 12 lưu được vì phí dịch vụ vẫn nhận 0 đến 100; ô Thuế mặc định liệt kê các mức Tax đang Sử dụng 0, 5, 8, 10; lệnh `DefaultTaxRate` 7 bị từ chối và không ghi | BR-M02-163, BR-M02-085, BR-M02-136 |
