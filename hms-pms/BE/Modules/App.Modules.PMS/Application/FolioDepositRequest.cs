namespace App.Modules.PMS.Application;

/// <summary>Lệnh ghi cọc mà MOD-06 truyền cho Folio khi tạo đơn có đặt cọc (F-06-02 R-06-02-36; F-08-03 R-08-03-8 «cọc cấp đơn»): sổ quỹ chung, trang 1 do Folio đặt — người gọi KHÔNG chọn Folio / trang.</summary>
/// <param name="ReservationId">Id đơn vừa tạo trong CÙNG giao dịch.</param>
/// <param name="ServiceId">Dịch vụ «Phương thức cọc» người dùng chọn (loại Payment + PaymentKind Deposit).</param>
/// <param name="Amount">Số tiền cọc người dùng nhập — số DƯƠNG, nguyên đồng; Folio gán dấu âm.</param>
/// <param name="PaymentRef">Mã tham chiếu (bắt buộc khi dịch vụ <c>RequirePaymentRef</c>; tối đa <see cref="FolioRules.PaymentRefMaxLength"/> ký tự).</param>
/// <param name="SystemDate">Ngày hệ thống người gọi đã đọc DƯỚI khoá chia sẻ <c>TimeSystem</c> (thành <c>DateSystem</c> của giao dịch).</param>
public sealed record FolioDepositRequest(int ReservationId, int ServiceId, decimal Amount, string? PaymentRef, DateTime SystemDate);
