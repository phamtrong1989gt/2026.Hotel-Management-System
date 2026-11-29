namespace App.Modules.PMS.Application.DTO;

/// <summary>Phần 5d của báo cáo bàn giao (R-10-05-24): giao dịch đảo dấu tiền mặt (<c>ReferentType</c> 1 hoặc 2) — đảo dấu có tiền thật (đã vào tiền kỳ vọng) và danh sách sửa sổ.</summary>
public class ShiftReversalDTO
{
    /// <summary>Số giao dịch đảo dấu có tiền thật (<c>HasRealCash</c> = 1).</summary>
    public int RealCount { get; set; }

    /// <summary>Tổng giao dịch đảo dấu có tiền thật (có dấu).</summary>
    public decimal RealTotal { get; set; }

    /// <summary>Danh sách sửa sổ (<c>HasRealCash</c> = 0).</summary>
    public List<ShiftSettleRowDTO> Settles { get; set; } = [];
}
