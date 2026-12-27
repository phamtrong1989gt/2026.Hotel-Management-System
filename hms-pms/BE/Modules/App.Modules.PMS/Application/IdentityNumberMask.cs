namespace App.Modules.PMS.Application;

/// <summary>Che số giấy tờ ở BẢNG nhiều dòng (R-03-03-20, A-237): 8 chấm cố định (không lộ độ dài) + 4 ký tự cuối; số từ 4 ký tự trở xuống che hết; trống giữ nguyên.</summary>
public static class IdentityNumberMask
{
    private const int Visible = 4;
    public const char HiddenChar = '•';

    private const string Hidden = "••••••••";

    /// <summary>Hàm làm gì: dạng đã che của một số giấy tờ. Tác dụng phụ: không.</summary>
    public static string? Apply(string? number)
        => string.IsNullOrEmpty(number) ? number : number.Length <= Visible ? Hidden : Hidden + number[^Visible..];
}
