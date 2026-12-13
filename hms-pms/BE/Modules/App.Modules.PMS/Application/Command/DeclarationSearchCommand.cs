using PTCore.AspNetCore.ModelBinders;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm hồ sơ khai báo — dùng chung cho ba lưới: M1 (<c>SearchPaged</c> / <c>Count</c>), M4 (<c>SearchExportable</c>), M7 (<c>SearchProcessing</c>); mỗi action áp tập nền riêng (module #37).
/// KHÔNG có <c>HotelId</c> — máy chủ suy từ vai trò (A-83).
/// </summary>
public class DeclarationSearchCommand : BaseSearchPagedCommand
{
    /// <summary>Từ ngày đến (ngày của <c>ArrivedAt</c>, UTC+7 — R-07-01-39).</summary>
    public DateTime? ArrivalDateFrom { get; set; }

    /// <summary>Đến ngày đến (tính cả ngày).</summary>
    public DateTime? ArrivalDateTo { get; set; }

    /// <summary>Trạng thái (chọn nhiều; trống = Tất cả — M7 trống = «Chờ xử lý»).</summary>
    // Lưới lõi nối mảng ô lọc thành «a,b» (convertArrayParamsToString) — thiếu binder thì ASP.NET đọc «2,4» như cờ OR ⇒ 400 hoặc lọc SAI (lỗi gặp ở Reservation 2026-12-04, decisions #94.7).
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EStayDeclarationStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EStayDeclarationStatus> Status { get; set; } = [];

    /// <summary>Loại khách: 0 Việt Nam · 1 Nước ngoài · 2 Chưa có khách; trống = Tất cả.</summary>
    public byte? GuestKind { get; set; }

    /// <summary>Hiện hồ sơ hết hiệu lực (mặc định tắt).</summary>
    public bool? ShowObsolete { get; set; }

    /// <summary>Chỉ hồ sơ Cần huỷ khai báo (mặc định tắt).</summary>
    public bool? OnlyCheckinReverted { get; set; }

    /// <summary>Chỉ hồ sơ quá hạn (nút «Quá hạn» của màn gộp — R-07-04-3; mặc định tắt).</summary>
    public bool? OverdueOnly { get; set; }

    /// <summary>Đúng tập «Xuất tất cả theo bộ lọc» (chỉ Sẵn sàng — decisions #23); dùng để đếm số N trên nút.</summary>
    public bool? ExportableOnly { get; set; }

    /// <summary>Mã lô xuất (M7 — R-07-03-6).</summary>
    public int? ExportId { get; set; }

    /// <summary>Chuỗi tìm ở họ tên hoặc mã đặt phòng (≤ 100).</summary>
    [MaxLength(100, ErrorMessage = "Ô tìm tối đa 100 ký tự")]
    public string? Keyword { get; set; }
}
