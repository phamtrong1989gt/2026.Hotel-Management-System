namespace App.Modules.PMS.Application.Events;

/// <summary>
/// Sự kiện EV-29 «định danh giấy tờ của khách đã đổi» (R-03-03-34) — phát qua <see cref="IEventPublisher"/> TRONG giao dịch lưu hồ sơ. Payload KHÔNG mang số giấy tờ hay giá trị trường nào.
/// </summary>
/// <param name="CustomerId">Khách.</param>
/// <param name="HotelId">Khách sạn của khách (phong bì).</param>
/// <param name="IdDocRevision">Số lần đổi MỚI.</param>
/// <param name="ChangedFields">Tên cột đã đổi trong năm cột <c>IdentificationCard</c>, <c>IdentificationType</c>, <c>FullName</c>, <c>NationalityId</c>, <c>Birthday</c>.</param>
public sealed record CustomerIdentityChangedEvent(int CustomerId, int HotelId, int IdDocRevision, IReadOnlyList<string> ChangedFields);
