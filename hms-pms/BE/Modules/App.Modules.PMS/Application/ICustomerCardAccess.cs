namespace App.Modules.PMS.Application;

/// <summary>Vai trò đang chọn có được TÌM theo một phần số giấy tờ không (R-03-03-20, A-237).</summary>
public interface ICustomerCardAccess
{
    /// <summary>
    /// Có quyền <c>Customer/Detail</c> ⇒ true (được lọc «chứa»); không ⇒ chỉ khớp đủ số hoặc đúng 4 ký tự cuối.
    /// Thiếu vai trò / đơn vị (việc nền) ⇒ false. Tác dụng phụ: không.
    /// </summary>
    bool CanSearchPartialNumber();
}
