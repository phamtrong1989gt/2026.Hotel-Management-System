namespace App.Modules.PMS.Application.Command;

/// <summary>Bộ lọc của hàng chip trạng thái — kế thừa bộ lọc SearchPaged; cột chip (<c>Status</c>) và phân trang bị bỏ qua khi đếm (mỗi chip tự đếm nhóm của nó).</summary>
public class TaxAndServiceChargeCountCommand : TaxAndServiceChargeSearchPagedCommand
{
}
