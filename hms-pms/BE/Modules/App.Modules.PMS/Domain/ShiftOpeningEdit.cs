using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Lịch sử Sửa tiền đầu ca (MOD-10 · F-10-01, R-10-01-27): mỗi lần sửa thêm đúng MỘT dòng; CHỈ GHI THÊM (không sửa, không xoá — INV-01). Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, H1).
/// Biến thể audit theo SRS: chỉ <see cref="CreatedDate"/> / <see cref="CreatedUser"/> (người sửa). Nguồn DDL: <c>_architecture/sql-table/ShiftOpeningEdit.sql</c>.
/// </summary>
public class ShiftOpeningEdit : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn của ca (A-10) — bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Ca bị sửa tiền đầu ca (ca còn Open).</summary>
    public int ShiftId { get; set; }

    /// <summary>Tiền đầu ca ngay trước lần sửa.</summary>
    [Precision(15, 2)]
    public decimal OldOpeningCash { get; set; }

    /// <summary>Tiền đầu ca mới (số nguyên từ 0, khác số cũ — R-10-01-26).</summary>
    [Precision(15, 2)]
    public decimal NewOpeningCash { get; set; }

    /// <summary>Lý do sửa (1–500 ký tự).</summary>
    [MaxLength(500)]
    public string EditReason { get; set; } = string.Empty;

    /// <summary>Giờ sửa (giờ Việt Nam UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người sửa (mã người dùng của lõi).</summary>
    public int CreatedUser { get; set; }
}
