using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO rút gọn của loại dịch vụ — dành cho API CÓ PHẠM VI nạp ô chọn loại dịch vụ của module Dịch vụ (#15; làm cùng #15 — backlog). KHÔNG dùng cho <c>categoryData</c>: entity THEO KHÁCH SẠN không được cache danh mục (A-84 mục 3, cache lõi khoá theo TÊN KIỂU, dùng chung mọi khách sạn).
/// Mang các thuộc tính mà dịch vụ con cần để kiểm luật «gắn phòng» (<see cref="RequireRoom"/>, <see cref="Nature"/>) và giữ MỌI bản ghi kể cả Ngừng sử dụng để dữ liệu lịch sử vẫn tra được tên — bên dùng tự ẩn <see cref="Status"/> = false khi TẠO MỚI (R-02-09-15).
/// Không mang cột kiểm toán — màn quản trị dùng <see cref="ServiceTypeDTO"/>.
/// </summary>
public class MinServiceTypeDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã loại dịch vụ.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Bản chất: Doanh thu (0) / Thanh toán (1).</summary>
    public EServiceTypeNature Nature { get; set; }

    /// <summary>Mọi giao dịch của loại này có BẮT BUỘC gắn phòng không.</summary>
    public bool RequireRoom { get; set; }

    /// <summary>Loại thanh toán (chỉ có khi Bản chất = Thanh toán).</summary>
    public EServiceTypePaymentKind? PaymentKind { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }
}
