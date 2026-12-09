using System.ComponentModel.DataAnnotations;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh của Danh sách khách lưu trú giao công an (M16 — R-07-07-10…13): Xem (phân trang), Xuất Excel và In (mọi dòng, cùng bộ lọc).</summary>
public class DeclarationGuestListCommand : BaseSearchPagedCommand
{
    /// <summary>Từ ngày (Một ngày: bằng <see cref="ToDate"/>).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày (tính cả; tối đa 31 ngày).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Quốc tịch: 0 Tất cả · 1 Trong nước · 2 Nước ngoài.</summary>
    public byte? NationalityKind { get; set; }

    /// <summary>Trạng thái khai báo: trống Tất cả · 0 Chưa đủ · 1 Chờ khai báo · 2 Đã khai báo · 3 Lỗi · 4 Chưa có hồ sơ.</summary>
    public byte? DeclarationState { get; set; }

    /// <summary>Số phòng — khớp ĐÚNG, không phân biệt hoa thường (R-07-07-13).</summary>
    [MaxLength(20, ErrorMessage = "Số phòng tối đa 20 ký tự")]
    public string? RoomCode { get; set; }

    /// <summary>KHÔNG còn dùng để quyết định ghi nhật ký (A-130 mục 3: máy chủ ghi khi PageIndex ≤ 1) — giữ để tương thích giao diện cũ.</summary>
    public bool? LogView { get; set; }
}
