namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh CMD-04 «tạo hoặc tìm khách» cho module khác (MOD-06; không endpoint — gọi qua <c>ICustomerCommands</c>; R-03-03-44…49). Thông tin khách cùng các ô của form thêm (<see cref="CustomerInputCommand"/>).
/// </summary>
public class FindOrCreateCustomerCommand : CustomerInputCommand
{
    /// <summary>Khách sạn của đơn gọi — BẮT BUỘC, phải bằng khách sạn của ngữ cảnh (thiếu ⇒ HOTEL_REQUIRED).</summary>
    public int? HotelId { get; set; }

    /// <summary>Mã ý định thao tác (≤ 64) — bắt buộc ở chế độ <c>Apply</c> (DC-08).</summary>
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Chế độ; trống = <see cref="ECustomerCommandMode.Check"/> [AI-PROPOSED].</summary>
    public ECustomerCommandMode? Mode { get; set; }

    /// <summary>Chính sách khi trùng; trống = theo <see cref="ForceCreate"/> (R-03-03-47).</summary>
    public ECustomerDuplicatePolicy? DuplicatePolicy { get; set; }

    /// <summary>true = tạo dù có ứng viên trùng (không áp cho trùng cả số giấy tờ và quốc tịch).</summary>
    public bool ForceCreate { get; set; }
}
