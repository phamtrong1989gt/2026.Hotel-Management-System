namespace App.Modules.PMS.Persistence;

/// <summary>
/// Một giao dịch ngày D vướng NA-12 (R-10-07-27) do CSDL lọc (nối <c>Transaction</c> với <c>Shift</c> CÙNG khách sạn): <see cref="WrongShift"/> = (a) ca không thấy trong khách sạn
/// (khác khách sạn / không còn — decisions #25) hoặc giao dịch ghi sau <c>ClosedAt</c> của ca đã đóng; <see cref="OtherOwner"/> = (b) <c>CreatedUser</c> khác chủ ca (chỉ khi thấy ca).
/// </summary>
/// <param name="TransactionId">Mã giao dịch.</param>
/// <param name="ShiftId">Mã ca gắn trên giao dịch.</param>
/// <param name="CreatedUser">Người ghi giao dịch.</param>
/// <param name="CreatedDate">Giờ ghi giao dịch.</param>
/// <param name="ShiftFound">Thấy ca trong khách sạn đang chọn.</param>
/// <param name="OwnerUserId">Chủ ca (trống khi không thấy ca).</param>
/// <param name="ClosedAt">Giờ đóng ca (trống khi chưa đóng / không thấy ca).</param>
/// <param name="WrongShift">Vướng (a).</param>
/// <param name="OtherOwner">Vướng (b).</param>
/// <param name="ReservationId">Mã đơn của giao dịch (lối sửa mở folio của đơn).</param>
public sealed record ShiftLinkIssueRow(int TransactionId, int ShiftId, int CreatedUser, DateTime CreatedDate, bool ShiftFound, int? OwnerUserId, DateTime? ClosedAt, bool WrongShift, bool OtherOwner, int ReservationId);
