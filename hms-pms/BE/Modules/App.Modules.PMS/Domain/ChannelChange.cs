using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Hàng đợi thay đổi đi lên kênh bán (Hotel Link) — <c>dbo.ChannelChange</c> (MOD-16, M16-F04). Một dòng = «số phòng trống của loại phòng <see cref="RoomTypeId"/>
/// từ đêm <see cref="DateFrom"/> đến đêm <see cref="DateTo"/> có thể đã đổi». KHÔNG mang số phòng trống: job đẩy tính lại tại lúc đẩy (BR-M16-016).
/// <para>Ghi bởi <c>ChannelChangeEventHandler</c>, cùng giao dịch của lệnh phát sự kiện, CHỈ khi khách sạn bật kết nối kênh bán. Nguồn DDL: <c>_architecture/sql-table/ChannelChange.sql</c>.</para>
/// </summary>
public class ChannelChange : IAggregateRoot, IHotelScoped
{
    public int Id { get; set; }

    public int HotelId { get; set; }

    public int RoomTypeId { get; set; }

    /// <summary>Đêm đầu tiên bị ảnh hưởng.</summary>
    public DateOnly DateFrom { get; set; }

    /// <summary>Đêm cuối cùng bị ảnh hưởng (tính cả đêm này).</summary>
    public DateOnly DateTo { get; set; }

    /// <summary>Mã sự kiện sinh ra dòng (<c>EV-nn</c>).</summary>
    public string SourceEventCode { get; set; } = string.Empty;

    /// <summary>Mã lần thao tác của lệnh nguồn khi sự kiện có mang.</summary>
    public string? SourceEventId { get; set; }

    public EChannelChangeStatus Status { get; set; } = EChannelChangeStatus.Pending;

    /// <summary>Số lần job đã thử đẩy.</summary>
    public int Attempts { get; set; }

    public DateTime NextAttemptAt { get; set; }

    /// <summary>Hạn thuê khi job đang xử lý.</summary>
    public DateTime? LeaseUntil { get; set; }

    public string? LastErrorCode { get; set; }

    public string? LastErrorMessage { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public DateTime? ProcessedDate { get; set; }
}
