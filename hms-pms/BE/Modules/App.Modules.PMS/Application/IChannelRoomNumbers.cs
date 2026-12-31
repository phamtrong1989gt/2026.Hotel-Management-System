namespace App.Modules.PMS.Application;

/// <summary>
/// MỘT hàm tính số phòng đẩy lên kênh (R-16-04-1, R-16-05-2) — job, màn lịch, đẩy tay và khung «vì sao còn N phòng» đều dùng. Chỉ đọc, khách sạn của request.
/// </summary>
public interface IChannelRoomNumbers
{
    /// <summary>Các đêm [<paramref name="from"/>, <paramref name="to"/>] (tính cả hai đầu). <c>null</c> = khách sạn chưa có ngày hệ thống.</summary>
    Task<ChannelRoomNumberSet?> GetAsync(DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>Số và phòng đang giữ chỗ của một ô. <c>null</c> = chưa có ngày hệ thống hoặc loại phòng chưa ghép.</summary>
    Task<ChannelNightHolds?> GetHoldsAsync(int roomTypeId, DateTime night, CancellationToken ct = default);
}
