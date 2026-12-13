using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc danh sách tra cứu hoá đơn (M1 + hộp M7; F-09-06 R-09-06-6…11). KHÔNG có <c>HotelId</c> — máy chủ suy từ vai trò (A-83). Các bộ lọc không lưu.</summary>
public class EInvoiceLogSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Trạng thái (rỗng = Tất cả) — hàng chip gửi «0,2» ⇒ binder dấu phẩy của lõi.</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EInvoiceStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    [SearchIgnore]
    public List<EInvoiceStatus> Status { get; set; } = [];

    /// <summary>Số hoá đơn — khớp CHỨA chuỗi (R-09-06-7).</summary>
    [MaxLength(20, ErrorMessage = "Số hoá đơn tối đa 20 ký tự")]
    public string? InvoiceNumber { get; set; }

    /// <summary>Người mua — khớp CHỨA chuỗi ở <c>BuyerName</c> hoặc <c>BuyerTaxCode</c> (R-09-06-6, 7).</summary>
    [MaxLength(200, ErrorMessage = "Ô tìm người mua tối đa 200 ký tự")]
    public string? Buyer { get; set; }

    /// <summary>Mã đặt phòng — khớp đầu hoặc đủ chuỗi, qua <c>EInvoiceReservation</c> + <c>Reservation</c> cùng khách sạn (R-09-06-6, 7).</summary>
    [MaxLength(50, ErrorMessage = "Mã đặt phòng tối đa 50 ký tự")]
    public string? BookingReference { get; set; }

    /// <summary>Từ ngày hoá đơn (<c>InvoiceDate</c>, phần ngày, tính cả — R-09-06-8).</summary>
    public DateTime? InvoiceDateFrom { get; set; }

    /// <summary>Đến ngày hoá đơn (tính cả).</summary>
    public DateTime? InvoiceDateTo { get; set; }

    /// <summary>Loại hoá đơn (trống = Tất cả).</summary>
    public EInvoiceType? InvoiceType { get; set; }

    /// <summary>Người huỷ — một mã người dùng của lõi.</summary>
    public int? CancelledBy { get; set; }

    /// <summary>Môi trường Thử / Thật (trống = Tất cả; hoá đơn chưa phát hành lần nào chỉ khớp Tất cả — R-09-06-7).</summary>
    public EInvoiceEnvironment? ProviderEnvironment { get; set; }

    /// <summary>Chỉ hoá đơn đã quá thời hạn lưu (R-09-06-9; mặc định tắt).</summary>
    public bool? RetentionExpired { get; set; }

    /// <summary>«Hoá đơn cần xem lại» (R-09-06-10; mặc định Không lọc).</summary>
    public EInvoiceNightCheckFilter? NightCheckFilter { get; set; }

    /// <summary>Ngày D của bộ lọc «Hoá đơn cần xem lại» (giá trị 1 và 3; mặc định ngày hệ thống — VW-01).</summary>
    public DateTime? NightCheckDate { get; set; }

    /// <summary>Mốc đầu (không tính) của khoảng ký — chỉ giá trị 1.</summary>
    public DateTime? SignedFrom { get; set; }

    /// <summary>Mốc cuối (tính) của khoảng ký — chỉ giá trị 1; không trước <see cref="SignedFrom"/>.</summary>
    public DateTime? SignedTo { get; set; }
}
