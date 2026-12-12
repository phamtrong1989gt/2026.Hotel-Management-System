-- ShiftOpeningEdit — Lịch sử Sửa tiền đầu ca: mỗi lần sửa thêm đúng một dòng (MOD-10, F01; in ở khối 5c của báo cáo bàn giao ca, F05). CHỈ GHI THÊM: không sửa, không xoá (INV-01, BR-M10-024, BR-M10-045).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F01_mo-ca.md (bảng Trường dữ liệu); mục 2.3 hợp đồng 0.4.1. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể audit theo SRS: CHỈ CreatedDate và CreatedUser (người sửa); KHÔNG có UpdatedDate, UpdatedUser, Status (bảng chỉ ghi thêm). Không có ràng buộc duy nhất. RequestId (DC-08) nằm ở sổ lệnh của nền tảng, không phải cột ở đây. Tiền: VND nguyên, decimal(15,2) (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): CK_ShiftOpeningEdit_Cash, CK_ShiftOpeningEdit_Changed, CK_ShiftOpeningEdit_EditReason; chỉ mục thường IX_ShiftOpeningEdit_ShiftId.
CREATE TABLE dbo.ShiftOpeningEdit (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn của ca (A-10); bất biến (BR-M10-001)
    ShiftId                       int             NOT NULL, -- ca bị sửa tiền đầu ca (ca còn Open)
    OldOpeningCash                decimal(15,2)   NOT NULL, -- tiền đầu ca ngay trước lần sửa
    NewOpeningCash                decimal(15,2)   NOT NULL, -- số nguyên từ 0, tối đa 13 chữ số, khác số cũ (BR-M10-020, BR-M10-024)
    EditReason                    nvarchar(500)   NOT NULL, -- từ 1 đến 500 ký tự (BR-M10-024, BR-M10-103)
    CreatedDate                   datetime2       NOT NULL, -- giờ Việt Nam UTC+7 (BR-M10-006)
    BusinessDate                  date            NULL,     -- ngày hệ thống lúc sửa (VW-01), CHỈ để hiển thị «ngày hệ thống + giờ»; trống = lần sửa cũ / chưa có ngày hệ thống (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    CreatedUser                   int             NOT NULL, -- người sửa (mã người dùng của core)
    CONSTRAINT PK_ShiftOpeningEdit PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftOpeningEdit_Cash CHECK (OldOpeningCash >= 0 AND OldOpeningCash = FLOOR(OldOpeningCash) AND NewOpeningCash >= 0 AND NewOpeningCash = FLOOR(NewOpeningCash)),
    CONSTRAINT CK_ShiftOpeningEdit_Changed CHECK (NewOpeningCash <> OldOpeningCash),
    CONSTRAINT CK_ShiftOpeningEdit_EditReason CHECK (LEN(LTRIM(RTRIM(EditReason))) > 0)
);
-- Cột tham chiếu ca (đếm tham chiếu DC-12) và đọc theo ca, sắp theo giờ sửa tăng dần (khối 5c, BR-M10-045) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftOpeningEdit_ShiftId ON dbo.ShiftOpeningEdit (ShiftId, CreatedDate);
