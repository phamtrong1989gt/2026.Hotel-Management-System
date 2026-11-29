namespace App.Modules.PMS.Application.DTO;

/// <summary>Số tham chiếu của MỘT dòng đã chọn (đang Sử dụng) — cho hộp cảnh báo «Đặt Ngừng sử dụng» hàng loạt (R-02-11-20 / 27).</summary>
public class ProductBatchReferenceCountDTO
{
    /// <summary>Id sản phẩm.</summary>
    public int Id { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tổng số bản ghi tham chiếu.</summary>
    public int Count { get; set; }
}
