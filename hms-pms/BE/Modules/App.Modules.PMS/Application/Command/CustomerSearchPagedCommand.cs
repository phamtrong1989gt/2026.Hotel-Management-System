using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm danh sách khách (GET SearchPaged; thân <c>search</c> của Xuất) — lọc theo R-03-03-41: Khách sạn, Nhân viên chăm sóc, Hạng khách, Quốc tịch (nhiều), Giới tính, Đồng ý email, Đồng ý SMS. KHÔNG lọc trạng thái, KHÔNG lọc loại giấy tờ.
/// </summary>
public class CustomerSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Khách sạn đang xem; trống hoặc đúng khách sạn của vai trò = danh sách thường, khác = đọc chéo CHỈ ĐỌC (R-03-03-4). Xuất từ chối khách sạn khác (R-03-03-62).</summary>
    [SearchIgnore]
    public int? HotelId { get; set; }

    /// <summary>Ô tìm nhanh ở cột Họ tên: khớp họ tên, email, điện thoại chuẩn hoá, số giấy tờ (R-03-03-40).</summary>
    [SearchIgnore]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Nhân viên chăm sóc.</summary>
    public int? CareStaffId { get; set; }

    /// <summary>Hạng khách.</summary>
    public int? GuestClassId { get; set; }

    /// <summary>Giới tính.</summary>
    public ESex? Sex { get; set; }

    /// <summary>Quốc tịch (chọn nhiều; chuỗi phân tách dấu phẩy).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int> NationalityId { get; set; } = [];

    /// <summary>Đồng ý nhận thông báo qua email (kênh chưa có dòng = không đồng ý — R-03-04-4).</summary>
    [SearchIgnore]
    public bool? ConsentEmail { get; set; }

    /// <summary>Đồng ý nhận thông báo qua SMS.</summary>
    [SearchIgnore]
    public bool? ConsentSms { get; set; }

    /// <summary>Đợt 2 (A-121): <c>true</c> = bỏ khách đã ẩn danh hoá / đã bị gộp — ô tìm hồ sơ còn lại của hộp Gộp khách (F-03-07 R-03-07-2/4). Trống / false = không lọc.</summary>
    [SearchIgnore]
    public bool? ExcludeReadOnly { get; set; }
}
