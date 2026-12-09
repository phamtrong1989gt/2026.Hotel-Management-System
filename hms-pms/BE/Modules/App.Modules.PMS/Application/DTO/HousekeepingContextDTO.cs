namespace App.Modules.PMS.Application.DTO;

/// <summary>Ngữ cảnh của hộp lô M3 / M4 (GET GetContext — F-05-03 R-05-03-15, -18, -21): ngày hệ thống D (VW-01) + cỡ lô CF-10 + cỡ lô con CF-11.</summary>
public class HousekeepingContextDTO
{
    /// <summary>Ngày hệ thống của khách sạn (00:00); null khi khách sạn chưa có ngày hệ thống.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Số phòng tối đa mỗi lô (CF-10 <c>MaxRoomsPerReservation</c>).</summary>
    public int BatchSize { get; set; }

    /// <summary>Cỡ lô con (CF-11 <c>BatchChunkSize</c>).</summary>
    public int ChunkSize { get; set; }
}
