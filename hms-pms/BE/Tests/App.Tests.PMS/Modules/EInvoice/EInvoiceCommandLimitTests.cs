using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>
/// Trần kích thước của lệnh lập / sửa nháp, kiểm bằng DataAnnotations THẬT (khung chạy cùng bộ kiểm này trước khi vào dịch vụ): tối đa 500 dòng mỗi hoá đơn và 10.000 giao dịch nguồn mỗi dòng.
/// Số trần viết thẳng ở đây (không đọc lại từ hằng của mã) để đổi trần phải đổi cả test. Chỉ xét lỗi gắn đúng thuộc tính cần thử — các lỗi bắt buộc khác của lệnh không liên quan.
/// </summary>
public sealed class EInvoiceCommandLimitTests
{
    private const int LinesCap = 500;
    private const int SourcesCap = 10_000;

    private static List<ValidationResult> Validate(object command)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(command, new ValidationContext(command), results, validateAllProperties: true);
        return results;
    }

    private static bool HasError(object command, string member) => Validate(command).Any(x => x.MemberNames.Contains(member));

    private static List<EInvoiceLineInput> Lines(int count) => Enumerable.Range(0, count).Select(_ => new EInvoiceLineInput()).ToList();

    [Theory]
    [InlineData(0, false)]
    [InlineData(LinesCap, false)]
    [InlineData(LinesCap + 1, true)]
    public void LapNhap_SoDongToiDa500(int count, bool rejected)
        => Assert.Equal(rejected, HasError(new CreateEInvoiceDraftCommand { Lines = Lines(count) }, nameof(CreateEInvoiceDraftCommand.Lines)));

    [Theory]
    [InlineData(0, false)]
    [InlineData(LinesCap, false)]
    [InlineData(LinesCap + 1, true)]
    public void SuaNhap_SoDongToiDa500(int count, bool rejected)
        => Assert.Equal(rejected, HasError(new EditEInvoiceDraftCommand { Lines = Lines(count) }, nameof(EditEInvoiceDraftCommand.Lines)));

    [Fact]
    public void LapNhapVaSuaNhap_KhongGuiDong_KhongBiBaoLoiDong()
    {
        Assert.False(HasError(new CreateEInvoiceDraftCommand { Lines = null }, nameof(CreateEInvoiceDraftCommand.Lines)));
        Assert.False(HasError(new EditEInvoiceDraftCommand { Lines = null }, nameof(EditEInvoiceDraftCommand.Lines)));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(SourcesCap, false)]
    [InlineData(SourcesCap + 1, true)]
    public void MotDong_SoGiaoDichNguonToiDa10000(int count, bool rejected)
    {
        var line = new EInvoiceLineInput { SourceTransactionIds = Enumerable.Repeat(1, count).ToList() };

        Assert.Equal(rejected, HasError(line, nameof(EInvoiceLineInput.SourceTransactionIds)));
    }

    [Fact]
    public void TranGiaoDichNguon_KhopHangCuaMa_VaMotDongKhongGuiNguon_HopLe()
    {
        Assert.Equal(SourcesCap, EInvoiceLineInput.MaxSourceTransactionIds);
        Assert.False(HasError(new EInvoiceLineInput { SourceTransactionIds = null }, nameof(EInvoiceLineInput.SourceTransactionIds)));
    }
}
