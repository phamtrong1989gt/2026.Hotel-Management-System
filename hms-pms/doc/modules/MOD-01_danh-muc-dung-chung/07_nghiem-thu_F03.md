---
part_of: MOD-01
file: 07_nghiem-thu_F03.md
kind: acceptance
function: M01-F03
read_first: 00_index.md
also_read: [04_F03_don-vi-tinh.md]
---
# MOD-01 Nghiệm thu M01-F03 Đơn vị tính

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M01-026 | Đơn vị tính đang được một `Service` hoặc `Product` tham chiếu | Bấm Xoá | Hệ thống chặn xoá | BR-M01-023 |
| AC-M01-072 | Đơn vị tính "Chai" (`Code` "CHAI") đang được 5 `Service` và 2 `Product` tham chiếu; đơn vị tính "Phần" chưa được tham chiếu | (a) Sửa "Chai": đổi `Name` sang "Thùng" rồi bấm Lưu, bấm Từ chối ở hộp thoại cảnh báo; (b) lặp lại và bấm Xác nhận; (c) gọi thẳng máy chủ đổi `Name` của "Thùng" sang "Két" không kèm `ConfirmUnitRename` true; (d) đổi `Name` của "Phần" sang "Suất" rồi Lưu; (e) đổi `Code` của "Thùng" sang "THUNG" giữ nguyên `Name`, rồi mở sửa nhập `Name` " Thùng " (có khoảng trắng đầu và cuối) và Lưu; (f) đổi `Name` của "Thùng" sang "Két" và tắt `Status` trong cùng một lần Lưu | (a) hiện cảnh báo nêu tổng 7 bản ghi tham chiếu kèm số theo từng bảng (`Service` 5, `Product` 2); từ chối thì không ghi, `Name` còn "Chai"; (b) xác nhận thì lưu "Thùng", `UpdatedDate` và `UpdatedUser` được điền, nhật ký của core ghi `Name` trước và sau; (c) máy chủ từ chối "Đơn vị tính đang được sử dụng, cần xác nhận đổi tên", không ghi, `Name` còn "Thùng"; (d) lưu ngay, không cảnh báo vì đếm bằng 0; (e) đổi `Code` lưu ngay không cảnh báo, `Name` " Thùng " sau khi bỏ khoảng trắng bằng giá trị đang lưu nên không phải đổi tên và không cảnh báo; (f) hiện hộp thoại của BR-M01-056 trước rồi hộp thoại của BR-M01-039 sau, xác nhận cả hai thì lưu cả hai thay đổi, từ chối hộp thoại thứ nhất thì không hiện hộp thoại thứ hai và không ghi gì | BR-M01-056, BR-M01-008, BR-M01-039 |
