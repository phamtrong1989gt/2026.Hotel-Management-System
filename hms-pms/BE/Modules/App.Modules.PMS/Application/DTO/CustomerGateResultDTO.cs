namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả GATE-11 (nút «Kiểm tra điều kiện» và phần vướng của lệnh ghi): toàn bộ vướng + nguồn đã cắt danh sách (hai cờ cắt hiện riêng — R-03-05-8, R-03-07-10).</summary>
public class CustomerGateResultDTO
{
    /// <summary>Thao tác đã kiểm.</summary>
    public ECustomerGateOperation Operation { get; set; }

    /// <summary>Mọi vướng.</summary>
    public List<CustomerGateIssueDTO> Issues { get; set; } = [];

    /// <summary>Có ít nhất một vướng mức Chặn.</summary>
    public bool HasBlocking { get; set; }

    /// <summary>Nguồn đã cắt danh sách «có thể chưa đủ» (vd «MOD-13»).</summary>
    public List<string> TruncatedSources { get; set; } = [];
}
