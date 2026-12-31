namespace App.Modules.PMS.Application;

/// <summary>
/// Đơn kênh CHƯA vào đặt phòng vẫn giữ chỗ khi tính số phòng đẩy lên kênh (R-16-07-19) — cho module đẩy phòng trống (#51). Khách sạn của request.
/// </summary>
public interface IChannelOrderHoldView
{
    /// <summary>
    /// Mỗi dòng = một đơn giữ <c>Rooms</c> phòng của một loại phòng PMS trong một đêm của [<paramref name="from"/>, <paramref name="to"/>] (tính cả hai đầu). Bên gọi cộng theo (loại, đêm) để trừ,
    /// và lọc ra để hiện khung «vì sao còn N phòng». Loại phòng chưa ghép thì không tính được nên không có dòng.
    /// </summary>
    Task<List<ChannelOrderHold>> GetAsync(DateTime from, DateTime to, CancellationToken ct = default);
}
