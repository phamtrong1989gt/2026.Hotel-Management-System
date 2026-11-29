namespace App.Modules.PMS.Application.Events;

/// <summary>
/// EV-14 «ca được đóng» (R-10-02-31, R-10-03-13, R-10-04-24): phát bằng <c>IEventPublisher</c> TRONG giao dịch đóng ca (đóng không cần duyệt · Duyệt · Đóng cưỡng bức); gửi yêu cầu duyệt và Rút yêu cầu KHÔNG phát.
/// Đợt 1 (A-104 mục 4): phát trong tiến trình, chưa có bên nhận (#45 đợt 2 / hộp sự kiện lõi A-55). Mã đối tượng của phong bì là <paramref name="ShiftId"/>.
/// </summary>
/// <param name="HotelId">Khách sạn.</param>
/// <param name="ShiftId">Mã ca (mã đối tượng của phong bì).</param>
/// <param name="UserId">Chủ ca.</param>
/// <param name="ClosedByUserId">Người bấm lệnh đóng (cũng là người thực hiện ở phong bì).</param>
/// <param name="ApprovedByUserId">Người duyệt (trống khi không qua duyệt).</param>
/// <param name="CloseKind">0 Thường · 1 Cưỡng bức.</param>
/// <param name="ExpectedCash">Tiền kỳ vọng.</param>
/// <param name="CountedCash">Tiền đếm.</param>
/// <param name="Difference">Chênh lệch có dấu.</param>
/// <param name="DifferenceReason">Lý do chênh lệch.</param>
/// <param name="FirstCountedCash">Số đếm lần đầu.</param>
/// <param name="RecountCount">Số lần đếm lại.</param>
public sealed record ShiftClosedEvent(
    int HotelId, int ShiftId, int UserId, int ClosedByUserId, int? ApprovedByUserId, byte CloseKind,
    decimal ExpectedCash, decimal CountedCash, decimal Difference, string? DifferenceReason, decimal? FirstCountedCash, int RecountCount);
