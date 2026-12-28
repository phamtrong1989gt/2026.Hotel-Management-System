using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Complaint"/> (MOD-13, module #41) — THEO KHÁCH SẠN (H1, A-84): mọi truy vấn qua bộ lọc khách sạn của <c>HotelScopedRepository</c>. Module ComplaintCategory (#5) và Room (#11) dùng hai hàm đếm tham chiếu (DC-12);
/// module Khiếu nại dùng hàm chung của <see cref="IEntityBaseRepository{T}"/> + đếm theo trạng thái. Khoá hàng ở <see cref="IComplaintRowLock"/>.
/// </summary>
public interface IComplaintRepository : IEntityBaseRepository<Complaint>, IRoutedRepository<IComplaintRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm khiếu nại CỦA MỘT khách sạn theo từng loại khiếu nại bằng MỘT câu GROUP BY (nền của đếm tham chiếu một dòng và theo lô — R-01-06-8/9/10/19/20, DC-12, A-97).
    /// Tham số: <paramref name="hotelId"/> — khách sạn, lấy từ loại khiếu nại ĐÃ nạp qua repository có phạm vi (không lấy từ client); <paramref name="complaintCategoryIds"/> — các Id loại khiếu nại cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «ComplaintCategoryId → số khiếu nại» chỉ gồm loại CÓ khiếu nại. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="hotelId">Khách sạn của các loại khiếu nại cần đếm.</param>
    /// <param name="complaintCategoryIds">Các Id loại khiếu nại cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số khiếu nại theo từng Id loại có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByComplaintCategoryAsync(int hotelId, IReadOnlyCollection<int> complaintCategoryIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm khiếu nại theo từng phòng bằng MỘT câu GROUP BY trên <c>RoomId</c> (nền của đếm tham chiếu DC-12 của module Phòng — R-02-05-14), trong phạm vi khách sạn của repository.
    /// Tham số: <paramref name="roomIds"/> — các Id phòng cần đếm; <paramref name="ct"/> — token huỷ. Trả về: từ điển «RoomId → số dòng» chỉ gồm phòng CÓ dòng (hàng <c>RoomId</c> NULL bị loại). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm khiếu nại thoả <paramref name="predicate"/> theo từng <see cref="Complaint.Status"/> bằng MỘT câu GROUP BY (nền của hàng chip trạng thái — F-13-04, <c>StatusCountBuilder</c> của lõi), trong phạm vi khách sạn.
    /// Tham số: <paramref name="predicate"/> — mọi bộ lọc đang bật TRỪ trạng thái (null = mọi khiếu nại của khách sạn); <paramref name="ct"/> — token huỷ. Trả về: «trạng thái → số dòng» chỉ gồm trạng thái có dòng. Tác dụng phụ: một lần đọc, không ghi.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc (không gồm trạng thái).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số khiếu nại theo trạng thái.</returns>
    Task<Dictionary<EComplaintStatus, int>> CountByStatusAsync(Expression<Func<Complaint, bool>>? predicate, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: các mã loại khiếu nại mà khiếu nại của khách sạn đang tham chiếu — MỘT câu <c>SELECT DISTINCT</c> ở CSDL (bộ lọc Loại gồm cả loại đã Ngừng còn được tham chiếu — R-13-04-5).
    /// Tham số: <paramref name="ct"/> — token huỷ. Trả về: danh sách mã loại không trùng. Tác dụng phụ: một lần đọc, không ghi.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mã loại khiếu nại đang được tham chiếu.</returns>
    Task<List<int>> DistinctCategoryIdsAsync(CancellationToken ct = default);

    /// <summary>Hàm làm gì: như <see cref="CountByComplaintCategoryAsync"/> nhưng CHỈ đếm khiếu nại chưa xử lý xong (Mới ghi nhận / Đang xử lý) (A-241, cảnh báo khi Ngừng sử dụng). Tác dụng phụ: một lần đọc CSDL; ngữ cảnh khách sạn rỗng ⇒ ném.</summary>
    /// <param name="ids">Các Id cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo từng Id có bản ghi.</returns>
    Task<Dictionary<int, int>> CountOpenByComplaintCategoryAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
}
