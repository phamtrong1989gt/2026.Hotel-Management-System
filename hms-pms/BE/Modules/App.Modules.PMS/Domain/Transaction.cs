using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Giao dịch tiền (MOD-08; DDL <c>sql-table/Transaction.sql</c>, bảng <c>dbo.[Transaction]</c>) — bảng DO MODULE KHÁC SỞ HỮU; ở module Dịch vụ chỉ ĐẾM <c>Transaction.ServiceId</c> (DC-12: xoá chặn, khoá <c>IsCash</c>, cảnh báo Ngừng sử dụng — R-02-10-26/35/37).
/// KHÔNG controller, dịch vụ, DTO. Entity THEO KHÁCH SẠN: cài <see cref="IHotelScoped"/>. Chép đủ cột của DDL để module Giao dịch / Folio dùng nguyên model (các cột enum lưu <c>byte</c> theo DDL; enum thật do module chủ định nghĩa).
/// </summary>
public class Transaction : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10), chép từ đơn lúc ghi, bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Đơn đặt phòng (MOD-06) cùng khách sạn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Phòng-đơn phát sinh dịch vụ.</summary>
    public int? UseReservationRoomId { get; set; }

    /// <summary>Phòng-đơn chịu ghi nợ (Folio); trống = sổ quỹ chung.</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Snapshot phòng của phòng-đơn phát sinh lúc ghi.</summary>
    public int? RoomId { get; set; }

    /// <summary>Dịch vụ (MOD-02) cùng khách sạn — cột được đếm bởi DC-12 của Dịch vụ (<c>IX_Transaction_ServiceId</c>).</summary>
    public int ServiceId { get; set; }

    /// <summary>Snapshot tên dịch vụ lúc ghi (DC-05).</summary>
    [MaxLength(200)]
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Snapshot mã gán EBindingCode của dịch vụ lúc ghi.</summary>
    [MaxLength(50)]
    public string? BindingCode { get; set; }

    /// <summary>Snapshot <c>Service.IsDiscountTrans</c>.</summary>
    public bool IsDiscountTrans { get; set; }

    /// <summary>Snapshot Nature: 0 Revenue, 1 Payment.</summary>
    public byte Nature { get; set; }

    /// <summary>Snapshot PaymentKind (trống với Revenue).</summary>
    public byte? PaymentKind { get; set; }

    /// <summary>Snapshot IsCash.</summary>
    public bool IsCash { get; set; }

    /// <summary>Snapshot BillType.</summary>
    public byte BillType { get; set; }

    /// <summary>Trang (bill) 1..99; 100 = giao dịch riêng.</summary>
    public int Page { get; set; } = 1;

    /// <summary>Đơn giá.</summary>
    [Precision(15, 2)]
    public decimal Price { get; set; }

    /// <summary>Số lượng (khác 0).</summary>
    [Precision(15, 3)]
    public decimal Quantity { get; set; }

    /// <summary>Snapshot thuế suất (%).</summary>
    [Precision(5, 3)]
    public decimal TaxRate { get; set; }

    /// <summary>Snapshot phí phục vụ (%).</summary>
    [Precision(5, 3)]
    public decimal ServiceRate { get; set; }

    /// <summary>Phần trăm chiết khấu 0..100.</summary>
    [Precision(15, 3)]
    public decimal? DiscountRate { get; set; }

    /// <summary>Số tiền chiết khấu nhập.</summary>
    [Precision(15, 2)]
    public decimal? DiscountPrice { get; set; }

    /// <summary>Chiết khấu thực áp dụng.</summary>
    [Precision(15, 2)]
    public decimal TotalDiscount { get; set; }

    /// <summary>Giá gốc thuần sau chiết khấu, trước thuế và phí.</summary>
    [Precision(15, 2)]
    public decimal TotalFirstTax { get; set; }

    /// <summary>Phí dịch vụ.</summary>
    [Precision(15, 2)]
    public decimal TotalService { get; set; }

    /// <summary>Thuế.</summary>
    [Precision(15, 2)]
    public decimal TotalTax { get; set; }

    /// <summary>Tổng = TotalFirstTax + TotalService + TotalTax.</summary>
    [Precision(15, 2)]
    public decimal Total { get; set; }

    /// <summary>Snapshot IsNET.</summary>
    public bool IsNET { get; set; }

    /// <summary>Giao dịch liên quan (huỷ hoặc điều chỉnh).</summary>
    public int? ReferentId { get; set; }

    /// <summary>EReferentType: 0 Cancel, 1 CreateCancel, 2 Edit, 3 Replace.</summary>
    public byte? ReferentType { get; set; }

    /// <summary>Ngày hệ thống lúc commit (giờ 00:00:00).</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Ca đang mở lúc ghi (MOD-10).</summary>
    public int? ShiftId { get; set; }

    /// <summary>Mã tham chiếu chuyển khoản / máy POS.</summary>
    [MaxLength(50)]
    public string? PaymentRef { get; set; }

    /// <summary>EPostMode: 0 Normal, 1 Adjustment.</summary>
    public byte? PostMode { get; set; }

    /// <summary>0 chỉ với dòng đảo dấu / đối ứng.</summary>
    public bool HasRealCash { get; set; } = true;

    /// <summary>Giờ ra đã dùng để tính tiền (ROOM_HOUR, EAL_OUT).</summary>
    public DateTime? ChargedToTime { get; set; }

    /// <summary>Phiên bản công thức thuế.</summary>
    public int? TaxFormulaVersion { get; set; } = 1;

    /// <summary>Ghi chú (≤ 500 ký tự).</summary>
    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>Ngày tạo (thời điểm ghi thật, AUD4).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }
}
