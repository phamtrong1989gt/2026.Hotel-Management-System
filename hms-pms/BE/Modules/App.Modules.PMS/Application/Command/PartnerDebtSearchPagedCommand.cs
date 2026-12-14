using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm danh sách công nợ đối tác (GET SearchPaged; M1 — R-08-11-42): ô tìm ở tiêu đề cột Mã / Tên (UI-08-11-3) và «Bộ lọc nâng cao» của lõi (mỗi thuộc tính = một cột của Đối tác); KHÔNG nhận <c>HotelId</c>.</summary>
public class PartnerDebtSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Mã đối tác chứa chuỗi; trống = tất cả.</summary>
    public string? Code { get; set; }

    /// <summary>Tên đối tác chứa chuỗi; trống = tất cả.</summary>
    public string? Name { get; set; }

    /// <summary>Trạng thái đối tác: <c>true</c> = đang sử dụng, <c>false</c> = ngừng sử dụng, <c>null</c> = tất cả.</summary>
    public bool? Status { get; set; }

    /// <summary>Chip công nợ: còn nợ / hết nợ; <c>null</c> = tất cả đối tác đã phát sinh công nợ. Tính từ sổ công nợ, KHÔNG phải cột của Đối tác nên bộ dựng điều kiện bỏ qua.</summary>
    [SearchIgnore]
    public EPartnerDebtState? DebtState { get; set; }
}
