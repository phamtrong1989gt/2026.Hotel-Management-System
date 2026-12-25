using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// «Bộ lọc nâng cao» của danh sách khiếu nại (F-13-04 R-13-04-22): dựng cây điều kiện VÀ / HOẶC của lõi (<c>SearchBuilder.BuildPredicate</c>) THÀNH MỘT điều kiện riêng.
/// Nơi gọi VÀ nó với các điều kiện tự viết (chip, ô lọc cột, ô từ khoá) và repository thêm phạm vi khách sạn — cây điều kiện, kể cả nhóm HOẶC, không nới được phạm vi nào.
/// </summary>
public static class ComplaintAdvancedFilter
{
    /// <summary>
    /// Hàm làm gì: dựng điều kiện của <c>filter</c> trong lệnh tìm. Các ô lọc cột đã được <c>ComplaintService</c> tự lọc nên được gỡ tạm khỏi lệnh trong lúc dựng (trả lại sau đó) —
    /// chỉ cây điều kiện nâng cao đi vào kết quả. Tham số: <paramref name="command"/> — lệnh tìm.
    /// Trả về: điều kiện, hoặc null khi lệnh không gửi bộ lọc. Tác dụng phụ: ghi trạng thái bộ lọc vào lệnh (lõi đọc để trả danh sách trường và từ chối bộ lọc sai bằng HTTP 400)
    /// — vì vậy phải gọi TRƯỚC mọi nhánh trả lỗi của lời tìm.
    /// </summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <returns>Điều kiện nâng cao hoặc null.</returns>
    public static Expression<Func<Complaint, bool>>? Build(ComplaintSearchPagedCommand command)
    {
        var severity = command.Severity;
        var category = command.ComplaintCategoryId;
        var assigned = command.AssignedUserId;
        var createdFrom = command.CreatedDateFrom;
        var createdTo = command.CreatedDateTo;
        Expression<Func<Complaint, bool>> predicate;
        try
        {
            command.Severity = null;
            command.ComplaintCategoryId = null;
            command.AssignedUserId = null;
            command.CreatedDateFrom = null;
            command.CreatedDateTo = null;
            predicate = SearchBuilder.BuildPredicate<Complaint, ComplaintSearchPagedCommand>(command);
        }
        finally
        {
            command.Severity = severity;
            command.ComplaintCategoryId = category;
            command.AssignedUserId = assigned;
            command.CreatedDateFrom = createdFrom;
            command.CreatedDateTo = createdTo;
        }
        return string.IsNullOrWhiteSpace(command.Filter) ? null : ComplaintUnassignedRewriter.Rewrite(predicate);
    }
}
