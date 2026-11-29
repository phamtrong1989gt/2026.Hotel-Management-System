namespace App.Modules.PMS.Application.Command;

/// <summary>Chế độ của CMD-04 (R-03-03-48): chỉ xem kết quả dự kiến hay ghi thật.</summary>
public enum ECustomerCommandMode
{
    /// <summary>Trả kết quả dự kiến, không ghi gì (mặc định khi trống [AI-PROPOSED]: an toàn hơn).</summary>
    Check = 0,

    /// <summary>Thực hiện (ghi, chống gửi trùng bằng <c>RequestId</c>).</summary>
    Apply = 1,
}
