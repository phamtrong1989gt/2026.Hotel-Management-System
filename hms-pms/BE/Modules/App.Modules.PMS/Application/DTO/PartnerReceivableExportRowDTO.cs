namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của tệp Excel «Công nợ chi tiết của đối tác»: khoản công nợ kèm mã / tên đối tác để tệp gửi đối chiếu tự nói rõ của ai.</summary>
public class PartnerReceivableExportRowDTO : PartnerReceivableLineDTO
{
    /// <summary>Mã đối tác.</summary>
    public string PartnerCode { get; set; } = string.Empty;

    /// <summary>Tên đối tác.</summary>
    public string PartnerName { get; set; } = string.Empty;
}
