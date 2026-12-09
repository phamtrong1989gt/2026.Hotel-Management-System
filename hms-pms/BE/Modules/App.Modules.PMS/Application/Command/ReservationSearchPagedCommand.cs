using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PTCore.AspNetCore.ModelBinders;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang đơn (GET SearchPaged + GET Count; F-06-01 R-06-01-3…10). <c>HotelId</c> KHÔNG có (suy từ vai trò, R-06-01-2). <c>PageSize</c> chỉ nhận 20 / 50 / 100 (dịch vụ từ chối giá trị khác, R-06-01-3);
/// hai khoảng ngày phải đủ hai đầu (≤ 366 ngày).
/// <para>ĐỔI 2026-12-03 theo dev (decisions #94.1): điều kiện dựng bằng bộ tìm CHUẨN của lõi (<c>SearchBuilder.BuildPredicate</c>) ⇒ có «Tra cứu nâng cao» (<c>Filter</c> / <c>FilterMeta</c> của
/// <see cref="BaseSearchPagedCommand"/>). Trường lọc công bố = thuộc tính KHÔNG <c>[SearchIgnore]</c> trùng tên cột của <see cref="Reservation"/>, theo THỨ TỰ khai dưới đây. Tiêu chí trải bảng khác
/// (từ khoá, số phòng, tên khách đang ở, hai khoảng ngày nhận / trả của phòng-đơn, tạm giữ quá hạn) mang <c>[SearchIgnore]</c> — dịch vụ tự dựng (R-06-01-5…7, -10), lõi KHÔNG mô tả được trường của bảng con.</para>
/// <para>Mọi thuộc tính DANH SÁCH (Status · PartnerId · PartnerGroupId · Shortcut) PHẢI gắn bộ ghép danh sách của lõi (query «1,3» hoặc lặp khoá) + bộ đổi JSON (thân Export) — thiếu ⇒ ASP.NET từ chối «1,3»
/// với 400 «Giá trị của trường status không hợp lệ.» (lỗi dev báo 2026-12-04).</para>
/// </summary>
public class ReservationSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Mã đặt phòng — chứa chuỗi (ô lọc cột Mã).</summary>
    public string? BookingReference { get; set; }

    /// <summary>Họ tên người đặt — ô lọc cột: dịch vụ đổi sang khớp KHÔNG phân biệt dấu (R-06-01-6); điều kiện nâng cao trên trường này theo phép của lõi.</summary>
    public string? OrdererFullName { get; set; }

    /// <summary>Điện thoại người đặt — ô lọc cột: chuỗi có ≥ 2 chữ số ⇒ dịch vụ so DÃY CHỮ SỐ với số đã bỏ ký tự phân cách (R-06-01-6); còn lại chứa chuỗi.</summary>
    public string? OrdererPhone { get; set; }

    /// <summary>Email người đặt — chứa chuỗi (tra cứu nâng cao).</summary>
    public string? OrdererEmail { get; set; }

    /// <summary>Mã đặt phòng ngoài (OTA) — chứa chuỗi (tra cứu nâng cao).</summary>
    public string? OnlineCode { get; set; }

    /// <summary>Trạng thái đơn 0…4 — CHỌN NHIỀU ở ô lọc cột (danh sách nối phẩy ⇒ IN; dev 2026-12-04, decisions #94.6); trống = Tất cả (R-06-01-4).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EReservationRoomStatus>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EReservationRoomStatus>? Status { get; set; }

    /// <summary>Đối tác của đơn (kể cả đối tác Ngừng sử dụng — R-06-01-8) — CHỌN NHIỀU ở ô lọc cột (IN; dev 2026-12-04).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int>? PartnerId { get; set; }

    /// <summary>Nhóm đối tác (nhóm nguồn khách) của đơn — CỘT riêng, CHỌN NHIỀU ở ô lọc cột (IN; dev 2026-12-04).</summary>
    [ModelBinder(BinderType = typeof(CommaSeparatedIntListBinder))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<int>? PartnerGroupId { get; set; }

    /// <summary>Nguồn đặt phòng (tra cứu nâng cao).</summary>
    public int? BookingStatusId { get; set; }

    /// <summary>Hình thức thuê (tra cứu nâng cao).</summary>
    public ERentalType? RentalType { get; set; }

    /// <summary>Khách đoàn — ô lọc cột «Đoàn» (Tất cả · Khách đoàn · Khách lẻ).</summary>
    public bool? IsVisitors { get; set; }

    /// <summary>Đơn tạm giữ (tra cứu nâng cao).</summary>
    public bool? IsHold { get; set; }

    /// <summary>Người tạo (mã tài khoản — tra cứu nâng cao).</summary>
    public int? CreatedUser { get; set; }

    /// <summary>Ngày đặt (tạo đơn) từ — gồm ngày (tra cứu nâng cao).</summary>
    public DateOnly? CreatedDateFrom { get; set; }

    /// <summary>Ngày đặt (tạo đơn) đến — gồm ngày.</summary>
    public DateOnly? CreatedDateTo { get; set; }

    /// <summary>Từ khoá MỌI trường (≥ 2 ký tự sau khi cắt, tối đa 100) — R-06-01-5/6; ngăn «Bộ lọc» (tiêu chí riêng của màn).</summary>
    [SearchIgnore]
    public string? Keyword { get; set; }

    /// <summary>Số phòng của một phòng-đơn của đơn (chứa chuỗi, không phân biệt dấu) — ngăn «Bộ lọc».</summary>
    [SearchIgnore]
    public string? RoomCode { get; set; }

    /// <summary>Họ tên một khách ĐANG Ở (chưa có giờ rời) của đơn (chứa chuỗi, không phân biệt dấu) — ngăn «Bộ lọc».</summary>
    [SearchIgnore]
    public string? GuestName { get; set; }

    /// <summary>Ngày nhận từ.</summary>
    [SearchIgnore]
    public DateOnly? ArrivalFrom { get; set; }

    /// <summary>Ngày nhận đến.</summary>
    [SearchIgnore]
    public DateOnly? ArrivalTo { get; set; }

    /// <summary>Ngày trả từ.</summary>
    [SearchIgnore]
    public DateOnly? DepartureFrom { get; set; }

    /// <summary>Ngày trả đến.</summary>
    [SearchIgnore]
    public DateOnly? DepartureTo { get; set; }

    /// <summary>Lối tắt nghiệp vụ đang bật (hàng chip của lõi, nhiều giá trị nối phẩy = HOẶC; decisions #94.2). Count bỏ qua trường này.</summary>
    [SearchIgnore]
    [ModelBinder(BinderType = typeof(CommaSeparatedEnumListBinder<EReservationShortcut>))]
    [JsonConverter(typeof(CommaSeparatedListJsonConverter))]
    public List<EReservationShortcut>? Shortcut { get; set; }

    /// <summary>Ô lọc cột «Hôm nay» (decisions #94.3): 1 = Đến hôm nay (phòng-đơn Booked nhận trong NGÀY HỆ THỐNG) · 2 = Đi hôm nay (phòng-đơn Checkin trả trong ngày); khác ⇒ không lọc.</summary>
    [SearchIgnore]
    public int? TodayKind { get; set; }

    /// <summary>Chỉ đơn tạm giữ quá hạn (bấm dải cảnh báo, R-06-01-10).</summary>
    [SearchIgnore]
    public bool? OnlyOverdueHold { get; set; }

    /// <summary>Tên đặt phòng — chứa chuỗi, không phân biệt dấu, từ 2 ký tự (cùng luật <see cref="RoomCode"/>); ô lọc cột của màn chọn đơn Folio (dev 2026-12-09). KHÔNG vào «Tra cứu nâng cao».</summary>
    [SearchIgnore]
    public string? BookingName { get; set; }

    /// <summary>Đơn Đang ở đứng đầu, rồi Đã đặt, rồi phần còn lại (cùng nhóm: Id giảm dần) — chỉ khi người gọi KHÔNG chọn cột sắp. Màn chọn đơn Folio gửi; danh sách Đặt phòng không gửi ⇒ giữ thứ tự cũ.</summary>
    [SearchIgnore]
    public bool? InHouseFirst { get; set; }
}
