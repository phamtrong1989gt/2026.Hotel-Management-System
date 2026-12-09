using PTCore.AspNetCore.ModelBinders;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc danh sách hoá đơn (SearchPaged / Count / Export). KHÔNG có <c>HotelId</c> — máy chủ suy từ vai trò (A-83).</summary>
public class EInvoiceSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Nhóm danh sách (mặc định Nháp).</summary>
    public EInvoiceListView? View { get; set; }

    /// <summary>Trạng thái (chọn nhiều; trống = mọi trạng thái của nhóm; M8 trống = Issued).</summary>
    // Lưới lõi nối mảng ô lọc thành «a,b» (convertArrayParamsToString) — thiếu binder thì ASP.NET đọc «2,4» như cờ OR ⇒ 400 hoặc lọc SAI (lỗi gặp ở Reservation 2026-12-04, decisions #94.7).
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EInvoiceStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EInvoiceStatus> Status { get; set; } = [];

    /// <summary>Người mua: khớp tên hoặc mã số thuế (≤ 200).</summary>
    [MaxLength(200, ErrorMessage = "Ô tìm người mua tối đa 200 ký tự")]
    public string? Keyword { get; set; }

    /// <summary>Mã đặt phòng của bill trong hoá đơn.</summary>
    [MaxLength(50, ErrorMessage = "Mã đặt phòng tối đa 50 ký tự")]
    public string? BookingReference { get; set; }

    /// <summary>Số hoá đơn.</summary>
    [MaxLength(20, ErrorMessage = "Số hoá đơn tối đa 20 ký tự")]
    public string? InvoiceNumber { get; set; }

    /// <summary>Từ ngày lập nháp.</summary>
    public DateTime? InvoiceDateFrom { get; set; }

    /// <summary>Đến ngày lập nháp.</summary>
    public DateTime? InvoiceDateTo { get; set; }

    /// <summary>Từ ngày lập pháp lý.</summary>
    public DateTime? LegalInvoiceDateFrom { get; set; }

    /// <summary>Đến ngày lập pháp lý.</summary>
    public DateTime? LegalInvoiceDateTo { get; set; }

    /// <summary>Từ ngày tạo.</summary>
    public DateTime? CreatedDateFrom { get; set; }

    /// <summary>Đến ngày tạo.</summary>
    public DateTime? CreatedDateTo { get; set; }

    /// <summary>Cần kiểm lại (trống = Tất cả).</summary>
    public bool? NeedsRecheck { get; set; }

    /// <summary>Tổng tiền từ (lọc nâng cao).</summary>
    public decimal? TotalAmountFrom { get; set; }

    /// <summary>Tổng tiền đến (lọc nâng cao).</summary>
    public decimal? TotalAmountTo { get; set; }
}
