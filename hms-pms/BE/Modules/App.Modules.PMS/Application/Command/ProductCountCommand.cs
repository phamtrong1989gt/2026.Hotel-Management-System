namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Điều kiện đếm của hàng chip trạng thái — cùng bộ lọc với danh sách; dịch vụ bỏ qua <c>Status</c> (cột chip) và phân trang.
/// </summary>
public class ProductCountCommand : ProductSearchPagedCommand
{
}
