namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh «Phân công» (POST Assign; thao tác con của K52, R-13-03-6 / 7): người phụ trách mới (trống = Chưa phân công, chỉ khi Open).</summary>
public class AssignComplaintCommand : ComplaintStateCommand
{
    /// <summary>Mã người dùng của lõi (trống = Chưa phân công).</summary>
    public int? AssignedUserId { get; set; }
}
