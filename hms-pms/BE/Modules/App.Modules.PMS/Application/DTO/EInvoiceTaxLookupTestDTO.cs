namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả «Gọi thử» một nguồn tra cứu. Giá trị khoá đã gửi được che nếu nguồn trả ngược lại.</summary>
public class EInvoiceTaxLookupTestDTO
{
    /// <summary>Nhận được phản hồi 2xx dạng JSON.</summary>
    public bool Ok { get; set; }

    /// <summary>Mã HTTP (0 khi không tới được).</summary>
    public int Status { get; set; }

    /// <summary>Câu lỗi đọc được.</summary>
    public string? Error { get; set; }

    /// <summary>Máy chủ đã ghi kết quả này vào nguồn đã lưu (chỉ khi gọi đúng cấu hình đã lưu) — màn danh sách cần nạp lại để thấy «Thử lần cuối».</summary>
    public bool Recorded { get; set; }

    public string? ResponseText { get; set; }

    public List<EInvoiceTaxLookupPathDTO> Paths { get; set; } = [];
}
