using System.Linq.Expressions;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// «Người phụ trách bằng Chưa phân công» trong bộ lọc nâng cao: danh sách chọn của cột Người phụ trách dùng giá trị 0 cho «Chưa phân công» (decisions #18), nhưng cột
/// <c>AssignedUserId</c> lưu NULL ⇒ so <c>= 0</c> sẽ ra rỗng lặng lẽ. Bộ này đổi <c>AssignedUserId = 0</c> thành «để trống» và <c>≠ 0</c> thành «không để trống»
/// (phép «thuộc danh sách» của lõi là chuỗi HOẶC của phép bằng nên cũng đi qua đây).
/// </summary>
public sealed class ComplaintUnassignedRewriter : ExpressionVisitor
{
    /// <summary>Hàm làm gì: đổi mọi phép so <c>AssignedUserId</c> với 0 trong điều kiện. Tham số: <paramref name="predicate"/>. Trả về: điều kiện đã đổi. Tác dụng phụ: không.</summary>
    /// <param name="predicate">Điều kiện của lõi.</param>
    /// <returns>Điều kiện đã đổi.</returns>
    public static Expression<Func<Complaint, bool>> Rewrite(Expression<Func<Complaint, bool>> predicate)
        => (Expression<Func<Complaint, bool>>)new ComplaintUnassignedRewriter().Visit(predicate);

    /// <inheritdoc />
    protected override Expression VisitBinary(BinaryExpression node)
    {
        if (node.NodeType is ExpressionType.Equal or ExpressionType.NotEqual
            && node.Left is MemberExpression { Expression: ParameterExpression, Member.Name: nameof(Complaint.AssignedUserId) } column
            && node.Right is not ConstantExpression
            // preferInterpretation: chỉ đọc một giá trị đã đóng gói — không sinh mã mỗi lần tìm.
            && Expression.Lambda<Func<object?>>(Expression.Convert(node.Right, typeof(object))).Compile(preferInterpretation: true)() is 0)
        {
            var empty = Expression.Constant(null, column.Type);
            return node.NodeType == ExpressionType.Equal ? Expression.Equal(column, empty) : Expression.NotEqual(column, empty);
        }
        return base.VisitBinary(node);
    }
}
