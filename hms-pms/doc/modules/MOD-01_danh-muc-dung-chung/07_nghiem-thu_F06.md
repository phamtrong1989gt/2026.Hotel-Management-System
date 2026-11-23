---
part_of: MOD-01
file: 07_nghiem-thu_F06.md
kind: acceptance
function: M01-F06
read_first: 00_index.md
also_read: [04_F06_loai-khieu-nai.md]
---
# MOD-01 Nghiệm thu M01-F06 Loại khiếu nại

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M01-029 | Loại khiếu nại đang được một `Complaint` tham chiếu | Bấm Xoá | Hệ thống chặn xoá | BR-M01-028 |
| AC-M01-048 | Đã nạp dữ liệu khởi tạo; danh mục Loại khiếu nại chưa có bản ghi `Status` true nào | Nhân viên mở form ghi khiếu nại ở MOD-13; sau đó quản trị viên thêm loại `Code` "ONAO", `Name` "Ồn ào" bằng chức năng Loại khiếu nại | Lúc đầu danh sách chọn loại khiếu nại rỗng và khiếu nại không ghi được; sau khi thêm loại, chọn được loại "Ồn ào" và ghi được khiếu nại | BR-M01-041 |
