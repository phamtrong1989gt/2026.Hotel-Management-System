namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Làm mới dữ liệu (K44 do Lễ tân bấm — R-07-01-37): khoảng ngày đến bắt buộc, tối đa 31 ngày. Không <c>RequestId</c> (lặp lại vô hại).</summary>
public class DeclarationRefreshCommand
{
    /// <summary>Từ ngày đến.</summary>
    public DateTime? ArrivalDateFrom { get; set; }

    /// <summary>Đến ngày đến (tính cả).</summary>
    public DateTime? ArrivalDateTo { get; set; }
}
