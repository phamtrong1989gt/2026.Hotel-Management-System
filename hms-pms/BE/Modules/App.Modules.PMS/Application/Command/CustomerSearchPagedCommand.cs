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

    // Mỗi cột một ô lọc (dev 2026-12-10): bốn tham số «…Keyword» lọc ĐÚNG cột của mình (khớp đã chuẩn hoá) và ghép VÀ với nhau; tìm gộp là <see cref="Keyword"/>.
    // Các thuộc tính trùng tên cột phía dưới chỉ để «Bộ lọc nâng cao» của lõi nhận ra trường (so đúng chữ đang lưu) — ô lọc cột không dùng.
    // KHÔNG khai IdentificationCard: bộ lọc nâng cao đi trên địa chỉ (lõi chỉ nhận ở GET) và khớp được từng đoạn số ⇒ số giấy tờ chỉ tìm bằng <see cref="CardKeyword"/> (A-237, A-243).

    /// <summary>Ô lọc cột Khách: chỉ khớp họ tên (không phân biệt hoa thường và dấu).</summary>
    [SearchIgnore]
    public string? NameKeyword { get; set; }

    /// <summary>Ô lọc cột Điện thoại: khớp chứa sau khi chuẩn hoá cả hai vế (<c>+84</c> = <c>0</c>, bỏ ký tự phân cách).</summary>
    [SearchIgnore]
    public string? PhoneKeyword { get; set; }

    /// <summary>Ô lọc cột Email: khớp chứa, không phân biệt hoa thường.</summary>
    [SearchIgnore]
    public string? EmailKeyword { get; set; }

    /// <summary>Ô lọc cột Số giấy tờ: từ 4 ký tự khớp chứa, dưới 4 khớp đủ (sau chuẩn hoá).</summary>
    [SearchIgnore]
    public string? CardKeyword { get; set; }

    /// <summary>Họ tên — trường của bộ lọc nâng cao.</summary>
    public string? FullName { get; set; }

    /// <summary>Điện thoại — trường của bộ lọc nâng cao.</summary>
    public string? Phone { get; set; }

    /// <summary>Email — trường của bộ lọc nâng cao.</summary>
    public string? Email { get; set; }

    /// <summary>Địa chỉ — trường của bộ lọc nâng cao.</summary>
    public string? Address { get; set; }

    /// <summary>Ghi chú — trường của bộ lọc nâng cao.</summary>
    public string? Note { get; set; }

    /// <summary>Ngày sinh — trường của bộ lọc nâng cao.</summary>
    public DateTime? Birthday { get; set; }

    /// <summary>Ngày tạo — trường của bộ lọc nâng cao.</summary>
    public DateTime? CreatedDate { get; set; }

    /// <summary>Ngày sửa — trường của bộ lọc nâng cao.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Tìm gộp một chuỗi ở họ tên, email, điện thoại, số giấy tờ (R-03-03-40) — chỉ ô tìm hồ sơ còn lại của hộp Gộp khách (F-03-07).</summary>
    [SearchIgnore]
    public string? Keyword { get; set; }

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
