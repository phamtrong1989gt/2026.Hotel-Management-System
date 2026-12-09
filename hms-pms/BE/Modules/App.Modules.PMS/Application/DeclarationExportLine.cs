namespace App.Modules.PMS.Application;

/// <summary>Một dòng khai báo đưa vào bộ chuyển đổi định dạng (R-07-02-10): chỉ nằm trong bộ nhớ của lệnh xuất (R-07-02-7).</summary>
/// <param name="FullName">Họ tên (từ hồ sơ vừa làm mới).</param>
/// <param name="Nationality">Quốc tịch (mã).</param>
/// <param name="IdNumber">Số giấy tờ NGUYÊN VĂN (VW-18) — trống khi miễn theo tuổi.</param>
/// <param name="IdTypeName">Tên loại giấy tờ («Không có giấy tờ» khi miễn).</param>
/// <param name="ArrivedAt">Giờ đến (UTC+7).</param>
public sealed record DeclarationExportLine(string FullName, string Nationality, string IdNumber, string IdTypeName, DateTime ArrivedAt);
