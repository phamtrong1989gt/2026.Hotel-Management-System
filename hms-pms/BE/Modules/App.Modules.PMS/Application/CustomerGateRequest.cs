namespace App.Modules.PMS.Application;

/// <summary>
/// Lời gọi GATE-11 gửi cho MỖI bên đăng ký (R-03-05-7, R-13-01-29): mã khách kèm <c>HotelId</c> của khách — bên đăng ký CHỈ truy vấn dữ liệu của khách sạn đó (INV-05, D75). KHÔNG mang dữ liệu cá nhân.
/// </summary>
public sealed class CustomerGateRequest
{
    /// <summary>Thao tác xin kiểm.</summary>
    public ECustomerGateOperation Operation { get; init; }

    /// <summary>Khách sạn của (các) khách — cũng là khách sạn của vai trò.</summary>
    public int HotelId { get; init; }

    /// <summary>Mã khách cần kiểm (gộp: cả hai hồ sơ; lô: một trang khách).</summary>
    public IReadOnlyList<int> CustomerIds { get; init; } = [];

    /// <summary><c>true</c> = lô ẩn danh hoá: bên đăng ký thêm kiểm «còn bản ghi trong thời hạn lưu» (R-03-05-30); MOD-13 không có kiểm này.</summary>
    public bool IsBatch { get; init; }

    /// <summary>CF-12 (<c>Hotel.GateCheckTimeoutSeconds</c>) — thời hạn đọc của MỘT bên đăng ký; quá thì bên đó tự dừng và trả cờ cắt (R-13-01-31).</summary>
    public int CheckTimeoutSeconds { get; init; } = 15;
}
