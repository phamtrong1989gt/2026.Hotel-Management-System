using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="ShiftCloseRequest"/> (ca B — Operational, gắn route; THEO KHÁCH SẠN, H1): yêu cầu đóng ca chờ duyệt (R-10-02-27, F-10-03).</summary>
public interface IShiftCloseRequestRepository : IEntityBaseRepository<ShiftCloseRequest>, IRoutedRepository<IShiftCloseRequestRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm yêu cầu đóng ca của khách sạn đang làm việc theo trạng thái (hàng chip hộp «Chờ duyệt»).
    /// Tham số: <paramref name="predicate"/> bộ lọc của danh sách TRỪ trạng thái.
    /// Trả về: từ điển «trạng thái → số dòng» chỉ gồm nhóm CÓ dòng (nhóm trống do <c>StatusCountBuilder</c> điền 0). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    Task<Dictionary<EShiftCloseRequestStatus, int>> CountByStatusAsync(Expression<Func<ShiftCloseRequest, bool>> predicate, CancellationToken ct = default);
}
