using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="CommandRequest"/> (entity THEO KHÁCH SẠN, khoá tổ hợp — DC-08): chỉ tra theo (khách sạn của request, <c>RequestId</c>) rồi thêm; KHÔNG sửa, KHÔNG xoá.
/// </summary>
public interface ICommandRequestRepository : IEntityBaseRepository<CommandRequest>, IRoutedRepository<ICommandRequestRepository>
{
    /// <summary>
    /// Hàm làm gì: tra kết quả đã lưu của MỘT <paramref name="requestId"/> trong khách sạn của request (R-02-06-11: tra TRƯỚC khi ghi).
    /// Tham số: <paramref name="requestId"/> — mã ý định thao tác (đã cắt khoảng trắng); <paramref name="ct"/> — token huỷ.
    /// Trả về: dòng đã lưu hoặc <c>null</c> khi chưa có. Tác dụng phụ: một lần đọc CSDL, không ghi, không theo dõi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng đã lưu hoặc null.</returns>
    Task<CommandRequest?> GetByRequestIdAsync(string requestId, CancellationToken ct = default);
}
