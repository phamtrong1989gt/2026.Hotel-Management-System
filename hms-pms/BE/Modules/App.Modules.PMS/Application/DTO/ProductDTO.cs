using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Sản phẩm trả cho giao diện và cho Xuất Excel (F-02-11 M1 / M2 / M5). Tên đơn vị, dịch vụ liên kết và nhãn «Chưa gắn dịch vụ» do dịch vụ gắn theo lô (không N+1); không có <c>HotelId</c> (giao diện không cần).
/// </summary>
public class ProductDTO
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Mã sản phẩm.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên sản phẩm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đơn vị tính.</summary>
    public int UnitId { get; set; }

    /// <summary>Tên đơn vị tính (tra cứu).</summary>
    public string UnitName { get; set; } = string.Empty;

    /// <summary>Giá bán.</summary>
    public decimal Price { get; set; }

    /// <summary>Giá nhập tham khảo.</summary>
    public decimal ImportPrice { get; set; }

    /// <summary>Tồn tối thiểu.</summary>
    public decimal? MinimumInventory { get; set; }

    /// <summary>Tồn tối đa.</summary>
    public decimal? MaximumInventory { get; set; }

    /// <summary>Theo dõi tồn kho.</summary>
    public bool UseWarehouse { get; set; }

    /// <summary>Sử dụng / Ngừng sử dụng.</summary>
    public bool Status { get; set; }

    /// <summary>Id các dịch vụ liên kết (nạp vào ô nhiều lựa chọn của hộp sửa).</summary>
    public List<int> ServiceIds { get; set; } = [];

    // R88-OK: dịch vụ liên kết là quan hệ N-N qua ProductsService (lookupHydration N-N id-name của model.yaml), không phải bản ghi con 1-N.
    /// <summary>Dịch vụ liên kết, Mã tăng dần.</summary>
    public List<ProductServiceOptionDTO> Services { get; set; } = [];

    /// <summary>Tên các dịch vụ liên kết nối bằng dấu phẩy; không còn liên kết ⇒ «Chưa gắn dịch vụ» (cột Xuất Excel — R-02-11-25).</summary>
    public string ServiceNames { get; set; } = string.Empty;

    /// <summary>Sản phẩm không còn dòng liên kết dịch vụ nào (R-02-11-21).</summary>
    public bool HasNoService { get; set; }

    /// <summary>CHỈ do «Đổi giá, giá nhập và cờ kho» đặt true: cờ kho vừa đổi Không → Có, giao diện nhắc nhập tồn đầu kỳ (R-02-11-18); không lưu CSDL.</summary>
    public bool NeedsOpeningStock { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Thông tin người tạo.</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Thông tin người sửa.</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
