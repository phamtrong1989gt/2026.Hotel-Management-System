---
part_of: MOD-12
file: 07_nghiem-thu_F02.md
kind: acceptance
function: M12-F02
read_first: 00_index.md
also_read: [04_F02_so-bien-dong-kho.md]
---
# MOD-12 Nghiệm thu M12-F02 Sổ biến động kho

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M12-041 | Sổ có dòng thủ công và dòng tự sinh của nhiều sản phẩm, nhiều ngày | Lọc Loại 1; rồi Nguồn "Tự sinh"; rồi Từ ngày 2026-11-12 và Đến ngày 2026-11-13; rồi đặt Từ ngày 2026-11-14 và Đến ngày 2026-11-13 | Chỉ còn dòng Export tự sinh có `Date` trong khoảng; dòng thủ công không hiện; mỗi dòng Tự sinh hiện mã dòng chi tiết; Từ ngày lớn hơn Đến ngày hiện "Từ ngày không được lớn hơn Đến ngày." và không tải danh sách | BR-M12-021, BR-M12-023 |
| AC-M12-042 | Sổ có dòng Import 10, Export 4, Adjustment -3 | Xem M12-F02 | Cột Số lượng là 10, 4, -3 (Export hiển thị số dương); cột Thay đổi tồn là +10, -4, -3 | BR-M12-022 |
| AC-M12-043 | Sổ có hơn 50 dòng | Mở M12-F02 lần đầu; bấm tiêu đề cột Số lượng | Lần đầu: sắp theo `Date` giảm dần rồi `Id` giảm dần, 50 dòng mỗi trang kèm tổng số dòng khớp bộ lọc; sau khi bấm: sắp theo Số lượng | BR-M12-024 |
| AC-M12-143 | Sổ có bốn dòng của "Bia": Import 24 ở "Kho chính" ngày 2026-11-10; phiếu chuyển #1 ngày 2026-11-14 sinh Export 10 ở "Kho chính" và Import 10 ở "Quầy bar"; Export 2 tự sinh ở "Quầy bar" ngày 2026-11-14 | Mở M12-F02 với bộ lọc Kho trống; lọc Kho "Quầy bar"; lọc Kho "Kho chính" và "Quầy bar" cùng Loại Export | Kho trống: 4 dòng, mới nhất trước, mỗi dòng có cột Kho, hai dòng của phiếu chuyển mang số phiếu 1 ở cột Phiếu chuyển kho; lọc "Quầy bar": 2 dòng (Import 10 của phiếu 1 và Export 2 tự sinh); lọc hai kho cùng Loại Export: 2 dòng (Export 10 ở "Kho chính" của phiếu 1 và Export 2 ở "Quầy bar"); không có nút sửa hoặc xoá dòng | BR-M12-021, BR-M12-084, BR-M12-002 |
