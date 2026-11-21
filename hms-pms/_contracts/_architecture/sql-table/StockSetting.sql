-- StockSetting — Cấu hình kho theo khách sạn: ngưỡng giá trị lệch kiểm kê cần duyệt CF-21 (MOD-12, F06).
-- Nguồn: doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md (bảng "Cột của StockSetting") và 04_F06_*.md (bảng Trường dữ liệu); BR-M12-062; mục 2.3 hợp đồng 0.4.1, DC-11. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Một dòng mỗi khách sạn: chỉ mục duy nhất theo HotelId. Không có dòng hoặc CountApprovalThreshold trống nghĩa là không có ngưỡng, không phiếu nào cần duyệt (CR-07); MOD-12 KHÔNG đặt giá trị mặc định cho ngưỡng. Không có cột Status (SRS không nêu). Không công bố qua khung nhìn nào.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-12): CK_StockSetting_Threshold (số nguyên đồng từ 0 trở lên, theo BR-M12-062); CountApprovalThreshold không DEFAULT.
CREATE TABLE dbo.StockSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); duy nhất (BR-M12-062)
    CountApprovalThreshold        decimal(15,2)   NULL,     -- CF-21: số nguyên đồng từ 0 trở lên, tối đa 13 chữ số (DC-11); trống = không có ngưỡng; 0 = mọi dòng có lệch khác 0 cần duyệt
    CreatedDate                   datetime2       NOT NULL, -- thời điểm tạo dòng, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- người tạo dòng; 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,     -- người đổi ngưỡng gần nhất (BR-M12-062)
    CONSTRAINT PK_StockSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockSetting_Threshold CHECK (CountApprovalThreshold IS NULL OR (CountApprovalThreshold >= 0 AND CountApprovalThreshold = ROUND(CountApprovalThreshold, 0)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_StockSetting_HotelId ON dbo.StockSetting (HotelId);
