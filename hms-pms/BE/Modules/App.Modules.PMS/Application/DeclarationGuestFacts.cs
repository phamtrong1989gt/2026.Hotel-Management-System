using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Dữ kiện của MỘT khách (hoặc dòng thiếu khách) đọc lúc làm mới để tính mục còn thiếu (R-07-01-13, 26) — chỉ nằm trong bộ nhớ, ngày sinh KHÔNG lưu (R-07-01-27).</summary>
/// <param name="HasGuest">Có khách (false = dòng thiếu khách).</param>
/// <param name="IdentificationCard">Số giấy tờ của khách.</param>
/// <param name="IdentificationType">Loại giấy tờ.</param>
/// <param name="NoIdDocument">Khách trong phòng tick «Không có giấy tờ».</param>
/// <param name="Birthday">Ngày sinh (chỉ để tính miễn theo tuổi).</param>
/// <param name="ArrivedAt">Giờ đến (R-07-01-11).</param>
/// <param name="NationalityResolved">Tra được quốc tịch theo Id.</param>
public sealed record DeclarationGuestFacts(
    bool HasGuest,
    string? IdentificationCard,
    EIdentificationType? IdentificationType,
    bool NoIdDocument,
    DateTime? Birthday,
    DateTime? ArrivedAt,
    bool NationalityResolved);
