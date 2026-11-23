using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Phiếu thu đối tác (MOD-08; DDL <c>sql-table/PartnerReceipt.sql</c>) — bảng DO MODULE KHÁC SỞ HỮU; ở module Dịch vụ chỉ ĐẾM <c>PartnerReceipt.ServiceId</c> (DC-12: xoá chặn, khoá <c>IsCash</c> — R-02-10-26/37). KHÔNG controller, dịch vụ, DTO.
/// Entity THEO KHÁCH SẠN: cài <see cref="IHotelScoped"/>. Chép đủ cột để module Phiếu thu đối tác dùng nguyên model.
/// </summary>
public class PartnerReceipt : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Đối tác (MOD-03) — chỉ mục <c>IX_PartnerReceipt_PartnerId</c>.</summary>
    public int PartnerId { get; set; }

    /// <summary>Dịch vụ Payment không tiền mặt (<see cref="Service.Id"/>) — cột được đếm bởi DC-12 của Dịch vụ (<c>IX_PartnerReceipt_ServiceId</c>).</summary>
    public int ServiceId { get; set; }

    /// <summary>Loại phiếu: 0 Receipt (phiếu thu), 1 Reversal (phiếu đảo).</summary>
    public byte Kind { get; set; }

    /// <summary>Số tiền (số nguyên đồng, luôn dương).</summary>
    [Precision(15, 2)]
    public decimal Amount { get; set; }

    /// <summary>Mã tham chiếu chuyển khoản (≤ 50 ký tự).</summary>
    [MaxLength(50)]
    public string? PaymentRef { get; set; }

    /// <summary>Phiếu bị đảo (chỉ phiếu đảo).</summary>
    public int? ReversesReceiptId { get; set; }

    /// <summary>Ghi chú (≤ 500 ký tự).</summary>
    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>Ngày hệ thống lúc commit (giờ 00:00:00).</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Ngày tạo (AUD4).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }
}
