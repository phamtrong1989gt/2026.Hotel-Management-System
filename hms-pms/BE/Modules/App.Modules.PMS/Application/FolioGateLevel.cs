namespace App.Modules.PMS.Application;

/// <summary>Mức của vướng ở cổng kiểm (F-08-09 R-08-09-30): <see cref="Block"/> chặn cổng; <see cref="Warn"/> chỉ cảnh báo.</summary>
public enum FolioGateLevel
{
    /// <summary>Chặn (mặc định).</summary>
    Block = 0,

    /// <summary>Cảnh báo, không chặn.</summary>
    Warn = 1,
}
