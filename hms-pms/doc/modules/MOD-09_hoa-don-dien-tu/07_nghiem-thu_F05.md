---
part_of: MOD-09
file: 07_nghiem-thu_F05.md
kind: acceptance
function: M09-F05
read_first: 00_index.md
also_read: [04_F05_anh-xa-muc-thue.md]
---
# MOD-09 Nghiệm thu M09-F05 Ánh xạ mức thuế

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M09-089 | Chưa có ánh xạ cho mức 8 | Thêm 8 sang `Percent8`; thêm lại 8 | Lần đầu lưu được; lần hai từ chối "Mức thuế đã được ánh xạ" | BR-M09-078 |
| AC-M09-090 | Form ánh xạ | Chọn 8 với `Percent10`; chọn 0 với `KCT_KhongChiuThue`; chọn 5 với `KCT_KhongChiuThue` | Lần một từ chối "Loại thuế suất Percent10 không khớp mức thuế 8%"; lần hai lưu được; lần ba từ chối | BR-M09-079 |
| AC-M09-091 | Form ánh xạ | Nhập mức thuế -1; 100.5; 8.1234 | Cả ba bị từ chối; 100 và 8.123 hợp lệ | BR-M09-078 |
| AC-M09-092 | Khách sạn đã có mức 8 | Bấm Thêm ba mức phổ biến; rồi thêm 0 sang `KCT_KhongChiuThue` và thêm 0 sang `Percent0` | Thêm 5 sang `Percent5` và 10 sang `Percent10`, bỏ qua 8; không thêm mức 0; nút ẩn khi đủ ba mức; thêm 0 sang `KCT_KhongChiuThue` lưu được, thêm 0 sang `Percent0` bị từ chối "Mức thuế đã được ánh xạ" vì mức 0 chỉ gán được một loại cho mọi dịch vụ | BR-M09-080, BR-M09-078 |
| AC-M09-093 | Ánh xạ 10 sang `Percent10`; hoá đơn I1 đã ký có dòng 10%; nháp N có dòng 10% | Xoá ánh xạ 10 | I1 giữ `TaxRateType` đã ghi; lưu hoặc ký N bị chặn `MUC_THUE_CHUA_ANH_XA` cho tới khi thêm lại | BR-M09-081, BR-M09-083 |
| AC-M09-094 | Nháp N có dòng `TaxRate` 0 tại thời điểm lập ánh xạ 0 là `Percent0` | Đổi ánh xạ 0 sang `KCT_KhongChiuThue` rồi ký N | N lấy `KCT_KhongChiuThue` khi ký; hoá đơn đã ký trước đó giữ `Percent0` | BR-M09-083 |
| AC-M09-095 | Có 7 giao dịch Revenue `TaxRate` 10 chưa ánh xạ, một giao dịch Payment và một giao dịch ở trang 100 cùng `TaxRate` 10 | Mở khung Mức thuế chưa ánh xạ | Hiện mức 10 với 7 giao dịch; không đếm giao dịch Payment và trang 100 | BR-M09-082 |
| AC-M09-096 | Dòng ánh xạ 8 sang `Percent8` | Mở sửa dòng | Chỉ đổi được loại thuế suất; mức thuế khoá; sửa sang loại không khớp bị từ chối | BR-M09-078, BR-M09-079, BR-M09-083 |
| AC-M09-190 | Bốn nháp: N1 chỉ có dòng `Percent10`; N2 chỉ có dòng `Percent5`; N3 chỉ có dòng `KCT_KhongChiuThue`; N4 chỉ có dòng `KKKNT_KhongKeKhai` | Ký và phát hành mỗi nháp lần lượt qua `MINVOICE`, `FAST`, `VIETTEL` | `MINVOICE` gửi mã thuế "10", "5", "-1", "-2" cho N1, N2, N3, N4; `FAST` gửi 10 cho N1 còn N2, N3, N4 bị chặn ở bước Ký với `LOAI_THUE_KHONG_HO_TRO`; `VIETTEL` gửi 10 và 5 cho N1 và N2 còn N3, N4 bị chặn ở bước Ký với `LOAI_THUE_KHONG_HO_TRO`; không giá trị nào được đoán | BR-M09-120, BR-M09-130 |
| AC-M09-256 | Khách sạn H1 đã ánh xạ 0 sang `KCT_KhongChiuThue`, 5 sang `Percent5`, 8 sang `Percent8`, 10 sang `Percent10`; bill X có hai giao dịch Revenue mới `TaxRate` 5 và 10 (dịch vụ chỉ chọn được trong 0, 5, 8, 10); bill Y là dữ liệu cũ có một giao dịch Revenue `TaxRate` 3.5 | Lập nháp từ bill X; lập nháp từ bill Y; thử thêm ánh xạ cho mức 3.5 bằng `Percent5` | Bill X lập được, dòng mức 5 lấy `Percent5` và dòng mức 10 lấy `Percent10`, không có vướng `MUC_THUE_CHUA_ANH_XA`; bill Y bị chặn với "Mức thuế 3.5% của 1 giao dịch chưa được ánh xạ sang loại thuế suất của hoá đơn; vào Ánh xạ mức thuế để thêm rồi lập lại" và mã `MUC_THUE_CHUA_ANH_XA`; thêm 3.5 sang `Percent5` bị từ chối vì sai cặp (`Percent5` chỉ với 5, BR-M09-079), nên bill Y không lập được hoá đơn bằng ánh xạ; mức 0 vẫn chỉ gán được một trong ba loại (OQ-M09-003) | BR-M09-080, BR-M09-079, BR-M09-023 |
