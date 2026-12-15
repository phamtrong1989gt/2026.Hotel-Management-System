namespace App.Modules.PMS.Application.DTO;

/// <summary>Một người của ô lọc Người ở danh sách phiếu nhập kho — tài khoản đã lập HOẶC huỷ ít nhất một phiếu của khách sạn (0 = «Hệ thống»).</summary>
public class StockReceiptFilterUserDTO
{
    /// <summary>Id người dùng.</summary>
    public int Id { get; set; }

    /// <summary>Tên hiển thị.</summary>
    public string Name { get; set; } = string.Empty;
}
