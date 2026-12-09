namespace App.Modules.PMS.Application;

/// <summary>Kết quả một lượt quét của một khách sạn (F-14-05 R-14-05-24): tổng ứng viên, tổng EV-17 đã phát, các lỗi ghi vào <c>LastError</c>.</summary>
/// <param name="CandidateCount">Số ứng viên.</param>
/// <param name="EmittedCount">Số EV-17 đã phát.</param>
/// <param name="Errors">Lỗi theo loại mốc.</param>
public sealed record NotificationScanResult(int CandidateCount, int EmittedCount, IReadOnlyList<string> Errors);
