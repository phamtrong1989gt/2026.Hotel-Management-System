namespace App.Modules.PMS.Application;

/// <summary>Ngữ cảnh ĐÃ KIỂM của một lần Tìm kiếm / lệnh ghi giá ngày (R-04-01-14, 15, 19).</summary>
/// <param name="From">Ngày đầu (phần ngày).</param>
/// <param name="To">Ngày cuối (phần ngày, tính cả).</param>
/// <param name="RoomTypeIds">Các loại phòng đã chọn, đã bỏ trùng.</param>
/// <param name="PartnerGroupId">Nhóm nguồn khách.</param>
public sealed record DayPriceContext(DateTime From, DateTime To, List<int> RoomTypeIds, int PartnerGroupId);
