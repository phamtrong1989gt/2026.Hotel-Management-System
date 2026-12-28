namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh đếm của HÀNG CHIP hạng khách (POST Count): cùng bộ lọc với <see cref="CustomerSearchPagedCommand"/>, nhưng dịch vụ BỎ QUA <c>GuestClassId</c> và phân trang / sắp xếp để mỗi chip tự đếm nhóm của nó.
/// </summary>
public class CustomerCountCommand : CustomerSearchPagedCommand
{
}
