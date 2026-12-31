namespace App.Modules.PMS.Application;

/// <summary>Tham số NỘI BỘ của đường ghi đặt phòng khi lệnh đến từ kênh bán.</summary>
internal sealed record ChannelReservationOverride
{
    /// <summary>Bỏ qua RIÊNG bước kiểm số trống («Áp dù hết phòng» — R-16-07-15). Mọi kiểm tra khác giữ nguyên.</summary>
    public bool SkipStockCheck { get; init; }

    public string? OverbookReason { get; init; }

    /// <summary>Số trẻ em, em bé theo CHỈ SỐ DÒNG của lệnh tạo đơn (lệnh công khai chỉ mang người lớn).</summary>
    public IReadOnlyList<(int Children, int Babies)> LineGuests { get; init; } = [];

    /// <summary>Giá kênh theo đêm cho đêm mới của Thêm phòng / Sửa phòng-đơn (không tra bảng giá).</summary>
    public IReadOnlyDictionary<DateTime, decimal>? NightPrices { get; init; }

    /// <summary>Sửa phòng-đơn: phòng đã xếp trùng lịch / bị khoá thì bỏ xếp phòng thay vì từ chối (R-06-04-32 <c>CAN_XEP_LAI</c>).</summary>
    public bool UnassignOnConflict { get; init; }

    public List<string> Notes { get; } = [];

    /// <summary>Ngày nhận của đơn kênh đã qua nhưng KHÔNG đổi so với đặt phòng ⇒ lệnh Thêm / Sửa phòng không chặn vì ngày quá khứ.</summary>
    public bool AllowPastArrival { get; init; }

    /// <summary>Loại phòng thiếu mà lệnh Thêm / Sửa phòng gặp — để cổng viết đúng câu «Hết loại đêm, thiếu n».</summary>
    public List<App.Modules.PMS.Application.DTO.ReservationStockShortageDTO> Shortages { get; } = [];
}
