namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Tham số đếm cho hàng chip trạng thái (GET Count): CÙNG bộ lọc với <see cref="ServiceSearchPagedCommand"/>; dịch vụ bỏ qua cột chip (<c>Status</c>) và phân trang khi đếm để mỗi chip hiện đúng số của chính nó.
/// </summary>
public class ServiceCountCommand : ServiceSearchPagedCommand
{
}
