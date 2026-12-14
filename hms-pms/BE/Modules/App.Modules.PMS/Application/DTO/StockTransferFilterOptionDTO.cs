namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục của ô lọc chọn nạp sẵn ở danh sách phiếu chuyển kho (Sản phẩm, Người tạo).</summary>
public class StockTransferFilterOptionDTO
{
    /// <summary>Id sản phẩm hoặc Id người dùng.</summary>
    public int Id { get; set; }

    /// <summary>Chữ hiện: tên (kèm đuôi tình trạng của sản phẩm); thêm mã / tên đăng nhập chỉ khi trùng tên.</summary>
    public string Name { get; set; } = string.Empty;
}
