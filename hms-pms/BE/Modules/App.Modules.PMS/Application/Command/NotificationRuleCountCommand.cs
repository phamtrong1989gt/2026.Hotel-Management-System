namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đếm của hàng chip trạng thái (GET Count): cùng bộ lọc với <see cref="NotificationRuleSearchPagedCommand"/>, dịch vụ bỏ qua cột chip (<c>IsActive</c>) và phân trang.</summary>
public class NotificationRuleCountCommand : NotificationRuleSearchPagedCommand
{
}
