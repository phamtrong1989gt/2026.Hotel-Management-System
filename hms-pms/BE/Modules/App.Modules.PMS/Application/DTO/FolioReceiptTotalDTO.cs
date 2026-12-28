namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng ở phần tổng của Phiếu thanh toán (R-08-07-9). Số luôn KHÔNG âm: số nào của sổ ra âm thì đổi sang mã có nhãn khác («Còn phải trả» ⇒ «Khách sạn còn phải hoàn khách»), không in dấu trừ.</summary>
public class FolioReceiptTotalDTO
{
    /// <summary>Mã dòng (<see cref="FolioReceiptTotalKeys"/>) — giao diện dịch theo mã, bản in lấy nhãn từ <see cref="FolioReceiptTotalKeys.Label"/>.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Số tiền, không âm.</summary>
    public decimal Amount { get; set; }

    /// <summary>In đậm (số phải thanh toán và số còn lại).</summary>
    public bool Strong { get; set; }
}
