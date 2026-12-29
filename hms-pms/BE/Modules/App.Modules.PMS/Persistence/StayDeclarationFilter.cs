using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Điều kiện lọc hồ sơ khai báo cho truy vấn của <see cref="IStayDeclarationRepository"/> (module #37). Mọi điều kiện thoả đồng thời; điều kiện trống bị bỏ qua.
/// Khoảng ngày đến là [<see cref="ArrivalFrom"/>, <see cref="ArrivalToExclusive"/>) theo giờ của <c>ArrivedAt</c> (UTC+7, R-07-01-11).
/// </summary>
public sealed record StayDeclarationFilter
{
    /// <summary>Chỉ các hồ sơ có Id thuộc tập này (Xuất từng dòng).</summary>
    public IReadOnlyCollection<int>? Ids { get; init; }

    /// <summary>Chỉ hồ sơ của một đơn («Việc hôm nay» của đơn — F-06-01 R-06-01-30).</summary>
    public int? ReservationId { get; init; }

    /// <summary>Trạng thái cho phép (trống = mọi trạng thái).</summary>
    public IReadOnlyCollection<EStayDeclarationStatus>? Statuses { get; init; }

    /// <summary>Đầu khoảng ngày đến (tính cả).</summary>
    public DateTime? ArrivalFrom { get; init; }

    /// <summary>Cuối khoảng ngày đến (KHÔNG tính) = ngày cuối + 1.</summary>
    public DateTime? ArrivalToExclusive { get; init; }

    /// <summary>Loại khách theo quốc tịch: chỉ hồ sơ có khách và <c>NationalityId</c> thuộc tập này (Việt Nam / Nước ngoài — R-07-01-15).</summary>
    public IReadOnlyCollection<int>? NationalityIds { get; init; }

    /// <summary>Chỉ dòng thiếu khách (<c>CustomerId</c> trống).</summary>
    public bool NoGuestOnly { get; init; }

    /// <summary>Gồm cả hồ sơ <c>IsObsolete</c> (công tắc Hiện hồ sơ hết hiệu lực — R-07-01-39).</summary>
    public bool IncludeObsolete { get; init; }

    /// <summary>Chỉ hồ sơ có <c>CheckinRevertedAt</c> (công tắc Cần huỷ khai báo).</summary>
    public bool OnlyCheckinReverted { get; init; }

    /// <summary>Loại hồ sơ có <c>CheckinRevertedAt</c> (lưới xuất — R-07-02-3).</summary>
    public bool ExcludeCheckinReverted { get; init; }

    /// <summary>Loại hồ sơ đã dọn dữ liệu cá nhân (lưới xuất, nhắc quá hạn).</summary>
    public bool ExcludeCleared { get; init; }

    /// <summary>Chỉ hồ sơ có <c>MissingCodes</c> rỗng (lưới xuất).</summary>
    public bool RequireComplete { get; init; }

    /// <summary>Lô xuất gần nhất (<c>LastExportId</c>) — lọc của M7 (R-07-03-6).</summary>
    public int? ExportId { get; init; }

    /// <summary>Chuỗi tìm (đã bỏ khoảng trắng hai đầu): chứa ở họ tên hoặc mã đặt phòng của đơn.</summary>
    public string? Keyword { get; init; }

    /// <summary>Cột sắp xếp đã kiểm (trống = mặc định: dòng thiếu khách trước, rồi giờ đến tăng, rồi Id).</summary>
    public string? SortBy { get; init; }

    /// <summary>Chiều sắp xếp của <see cref="SortBy"/>.</summary>
    public bool Ascending { get; init; } = true;

    /// <summary>Không chọn cột sắp ⇒ mới đến trước (màn gộp — R-07-01-40, decisions #24); tắt ⇒ dòng thiếu khách trước rồi giờ đến tăng.</summary>
    public bool NewestFirst { get; init; }
}
