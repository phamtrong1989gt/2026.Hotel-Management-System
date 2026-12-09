namespace App.Modules.PMS.Persistence;

/// <summary>Số liệu gộp theo phiếu (#39 — M1 / M4): số dòng và số dòng lệch (có số đếm và số đếm ≠ tồn lúc bắt đầu đếm — UI-12-04-7).</summary>
/// <param name="StockCountId">Phiếu.</param>
/// <param name="LineCount">Số dòng.</param>
/// <param name="DiffLineCount">Số dòng lệch.</param>
public sealed record StockCountLineStat(int StockCountId, int LineCount, int DiffLineCount);
