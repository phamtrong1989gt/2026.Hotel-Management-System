namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh đếm của HÀNG CHIP trạng thái (GET Count — Rule 16): cùng bộ lọc với <see cref="ShiftDefinitionSearchPagedCommand"/>, nhưng dịch vụ BỎ QUA cột chip (<c>IsActive</c>) và phân trang / sắp xếp
/// để mỗi chip tự đếm nhóm của nó; «Tất cả» = tổng hai nhóm.
/// </summary>
public class ShiftDefinitionCountCommand : ShiftDefinitionSearchPagedCommand
{
}
