namespace App.Modules.PMS.Application.DTO;

/// <summary>MỘT dòng của hộp cảnh báo M5 (R-02-06-13): đơn đặt phòng trùng khoảng ngày khoá — mã đặt phòng, khoảng ngày trùng, câu của bên đăng ký (vd ngày khách trả). Khoá VẪN hiệu lực.</summary>
public class RoomBlockWarningDTO
{
    /// <summary>Mã đặt phòng (trống khi cảnh báo không gắn đơn cụ thể).</summary>
    public string ReservationCode { get; set; } = string.Empty;

    /// <summary>Ngày đầu của khoảng trùng.</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Ngày cuối của khoảng trùng.</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Câu của bên đăng ký (vd khoá bắt đầu từ ngày trả — nêu ngày khách trả); có thể trống.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Dòng của khách ĐANG Ở sẽ trả phòng, KHÔNG trùng thời gian khoá (chỉ nhắc ngày trả); <c>false</c> = đơn đặt trước trùng thời gian khoá, hoặc ghi chú không gắn đơn.</summary>
    public bool IsDeparting { get; set; }
}
