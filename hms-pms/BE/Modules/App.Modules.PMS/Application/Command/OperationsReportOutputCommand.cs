using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh Xuất / In (LF-M15-02): báo cáo + bộ lọc của lần Xem gần nhất của báo cáo đó.</summary>
public class OperationsReportOutputCommand
{
    /// <summary>Báo cáo — BẮT BUỘC (kiểu nullable + [Required]: client bỏ trường ⇒ 400 thay vì lặng lẽ thành Guest Ledger — lessons #13, review #47 minor 11).</summary>
    [Required]
    public EOperationsReportKind? Report { get; set; }

    /// <summary>Tìm kiếm (F-15-05, 06, 09).</summary>
    public string? Keyword { get; set; }

    /// <summary>Loại số dư (Guest Ledger).</summary>
    public int BalanceKind { get; set; }

    /// <summary>Đến ngày (City Ledger).</summary>
    public DateTime? AsOfDate { get; set; }

    /// <summary>Đối tác (City Ledger).</summary>
    public int? PartnerId { get; set; }

    /// <summary>Ngày (F-15-06, F-15-07).</summary>
    public DateTime? Date { get; set; }

    /// <summary>Thẻ (F-15-06).</summary>
    public int Tab { get; set; }

    /// <summary>Trạng thái (F-15-06).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int>? Statuses { get; set; }

    /// <summary>Loại phòng (F-15-06).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int>? RoomTypeIds { get; set; }

    /// <summary>Gom theo đơn (F-15-06).</summary>
    public bool GroupByReservation { get; set; }

    /// <summary>Từ ngày (F-15-09, F-15-12).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Đến ngày (F-15-09, F-15-12).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Kho (F-15-09).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int>? WarehouseIds { get; set; }

    /// <summary>Chỉ sản phẩm có cảnh báo (F-15-09).</summary>
    public bool OnlyWarning { get; set; }

    /// <summary>Xem theo (F-15-12).</summary>
    public int ViewMode { get; set; }
}
