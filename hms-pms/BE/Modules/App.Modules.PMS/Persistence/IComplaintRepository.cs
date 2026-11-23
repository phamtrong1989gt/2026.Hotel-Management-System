using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Complaint"/> — bảng của MOD-13, ở module ComplaintCategory CHỈ ĐỌC để đếm <c>Complaint.ComplaintCategoryId</c> (R-01-06-10, DC-12; luật B1–B2). Không có dịch vụ / controller đi kèm ở đây;
/// MOD-13 dùng NGUYÊN repository này (không ghi đè). Hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn (<c>CountAsync</c> cho đếm một loại); thêm MỘT hàm đọc gom nhóm cho thao tác hàng loạt (M6 / BatchDelete — R-01-06-19/20).
/// </summary>
public interface IComplaintRepository : IEntityBaseRepository<Complaint>, IRoutedRepository<IComplaintRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm khiếu nại theo từng loại khiếu nại bằng MỘT câu GROUP BY (nền của đếm tham chiếu theo lô — R-01-06-19/20, DC-12).
    /// Tham số: <paramref name="complaintCategoryIds"/> — các Id loại khiếu nại cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «ComplaintCategoryId → số khiếu nại» chỉ gồm loại CÓ khiếu nại (cột <c>ComplaintCategoryId</c> là int NOT NULL nên không có hàng NULL cần loại). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="complaintCategoryIds">Các Id loại khiếu nại cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số khiếu nại theo từng Id loại có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByComplaintCategoryAsync(IReadOnlyCollection<int> complaintCategoryIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm khiếu nại theo từng phòng bằng MỘT câu GROUP BY trên <c>RoomId</c> (nền của đếm tham chiếu DC-12 của module Phòng — R-02-05-14), CHỈ trong phạm vi của repository (có phạm vi khách sạn khi entity theo khách sạn).
    /// Tham số: <paramref name="roomIds"/> — các Id phòng cần đếm; <paramref name="ct"/> — token huỷ. Trả về: từ điển «RoomId → số dòng» chỉ gồm phòng CÓ dòng (hàng <c>RoomId</c> NULL bị loại). Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="roomIds">Các Id phòng cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dòng theo từng Id phòng có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByRoomAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default);
}
