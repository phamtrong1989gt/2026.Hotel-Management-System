namespace App.Modules.PMS.Application;

/// <summary>Lỗi đầu vào của ca: tên ô bị lỗi (<paramref name="Field"/> — «Name» · «StartTime» · «EndTime» · «Order») + câu báo của SRS (<paramref name="Message"/>) — để dịch vụ đặt lỗi dưới đúng ô (R-10-09-4…9).</summary>
/// <param name="Field">Tên ô lỗi.</param>
/// <param name="Message">Câu báo lỗi.</param>
public readonly record struct ShiftDefinitionInputError(string Field, string Message);
