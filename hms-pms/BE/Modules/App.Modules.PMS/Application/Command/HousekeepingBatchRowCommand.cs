using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>MỘT dòng của lô gửi kèm lệnh Thử lại / Tiếp tục: khoá con (lô, số dòng) + giá trị đang hiện trong bảng kết quả (R-05-03-19, -21).</summary>
public class HousekeepingBatchRowCommand
{
    /// <summary>Lô.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Lô không hợp lệ")]
    public int BatchId { get; set; }

    /// <summary>Số thứ tự dòng.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Dòng không hợp lệ")]
    public int ItemNo { get; set; }

    /// <summary>Giá trị đang hiện trong bảng kết quả (cột «Trạng thái hiện tại»).</summary>
    [Required(ErrorMessage = "Thiếu trạng thái buồng phòng đang hiện")]
    public EHousekeepingStatus? ExpectedHousekeepingStatus { get; set; }
}
