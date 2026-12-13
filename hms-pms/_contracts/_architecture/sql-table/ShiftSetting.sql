-- ShiftSetting — Cấu hình ca của khách sạn: CF-05 ngưỡng chênh lệch, CF-19 hạn mức chi, CF-20 số lần đếm lại, CF-24 ca người khác kéo qua đóng ngày, CF-44 két chung, CF-45 số giờ tối đa của ca (MOD-10, F06).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F06_nguong-chenh-lech-va-tham-so-kiem-soat.md (bảng Trường dữ liệu); BR-M10-051, 052, 076, 077, 078, 097, 098. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất: MỘT dòng mỗi khách sạn (UX_ShiftSetting_HotelId, chỉ mục thường). Không có dòng nghĩa là không ngưỡng, không hạn mức, không giới hạn đếm lại, CF-24 bật, CF-44 Bật (từ decisions #49; trước đó Tắt), CF-45 bằng 24 (CR-07) — KHÔNG có dữ liệu khởi tạo. Cột "trống" = không đặt (DifferenceThreshold, PayoutApprovalLimit, MaxRecountCount) hoặc dùng mặc định 24 (MaxShiftHours).
-- Biến thể audit theo SRS: UpdatedDate NOT NULL, bằng CreatedDate khi tạo dòng, đổi ở mỗi lần Lưu — là phiên bản so sánh ExpectedUpdatedDate (BR-M10-098); UpdatedUser trống cho tới lần sửa đầu. KHÔNG có Status. UseThreshold, UseLimit, UseRecountLimit (công tắc giao diện), ExpectedUpdatedDate, RequestId là tham số lệnh, không phải cột.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): CK_ShiftSetting_DifferenceThreshold, CK_ShiftSetting_PayoutApprovalLimit, CK_ShiftSetting_MaxRecountCount, CK_ShiftSetting_MaxShiftHours; DF_ShiftSetting_AllowOtherShiftCarryOver, DF_ShiftSetting_SharedCashDrawer.
CREATE TABLE dbo.ShiftSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); duy nhất trong bảng, bất biến (BR-M10-051)
    DifferenceThreshold           decimal(15,2)   NULL,     -- CF-05: số nguyên từ 0; trống là không có ngưỡng; |chênh lệch| lớn hơn ngưỡng thì cần người thứ hai duyệt (BR-M10-030, BR-M10-052)
    PayoutApprovalLimit           decimal(15,2)   NULL,     -- CF-19: số nguyên từ 0; trống là không đặt hạn mức; khoản Chi lớn hơn hạn mức thì chờ xác nhận (BR-M10-076, BR-M10-079)
    MaxRecountCount               int             NULL,     -- CF-20: 0..99; 0 = không cho đếm lại; trống là không giới hạn (BR-M10-077)
    AllowOtherShiftCarryOver      bit             NOT NULL CONSTRAINT DF_ShiftSetting_AllowOtherShiftCarryOver DEFAULT (1), -- CF-24 — BỎ ở decisions Shift #47 (2026-12-12): không còn đọc / ghi / hiển thị, giữ cột để khỏi đổi CSDL (trước đó: true = ca người khác kéo qua đóng ngày với cảnh báo; false = chặn, BR-M10-078)
    SharedCashDrawer              bit             NOT NULL CONSTRAINT DF_ShiftSetting_SharedCashDrawer DEFAULT (0), -- CF-44: true = số bàn giao đầu ca theo ca Closed gần nhất của khách sạn (BR-M10-092, BR-M10-097)
    MaxShiftHours                 int             NULL,     -- CF-45: 1..168 giờ; trống hoặc chưa có dòng đọc là 24 (BR-M10-064, BR-M10-097)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm tạo dòng, giờ Việt Nam UTC+7
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NOT NULL, -- bằng CreatedDate khi tạo dòng (BR-M10-098)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ShiftSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftSetting_DifferenceThreshold CHECK (DifferenceThreshold IS NULL OR (DifferenceThreshold >= 0 AND DifferenceThreshold = FLOOR(DifferenceThreshold))),
    CONSTRAINT CK_ShiftSetting_PayoutApprovalLimit CHECK (PayoutApprovalLimit IS NULL OR (PayoutApprovalLimit >= 0 AND PayoutApprovalLimit = FLOOR(PayoutApprovalLimit))),
    CONSTRAINT CK_ShiftSetting_MaxRecountCount CHECK (MaxRecountCount IS NULL OR MaxRecountCount BETWEEN 0 AND 99),
    CONSTRAINT CK_ShiftSetting_MaxShiftHours CHECK (MaxShiftHours IS NULL OR MaxShiftHours BETWEEN 1 AND 168)
);
-- BR-M10-051, BR-M10-098: một dòng mỗi khách sạn (chỉ mục thường, không lọc).
CREATE UNIQUE NONCLUSTERED INDEX UX_ShiftSetting_HotelId ON dbo.ShiftSetting (HotelId);
