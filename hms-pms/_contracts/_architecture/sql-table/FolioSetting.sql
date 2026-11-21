-- FolioSetting — Cấu hình Folio của khách sạn: số trang tối đa (CF-08), số lượng tối đa của một dòng giao dịch (CF-43), cho nhập tay tiền giờ khi thiếu mốc giờ (CF-46) (MOD-08, F10).
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (đoạn "Các cột của FolioSetting") và 04_F10_*.md (bảng Trường dữ liệu); BR-M08-109, BR-M08-110, BR-M08-111, BR-M08-195, BR-M08-203. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Mỗi khách sạn TỐI ĐA MỘT dòng: duy nhất HotelId. Thiếu dòng thì mọi chức năng dùng 6, 100 và tắt, KHÔNG tạo dòng tự động (CR-07, BR-M08-111); lưu lần đầu mới tạo dòng. AUD4. Không có Status. Đổi giá trị chỉ áp cho thao tác mới.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (chi tiết ở qs-MOD-08): CK_FolioSetting_MaxPage, CK_FolioSetting_MaxQuantity (SRS không viết CHECK; khoảng lấy từ cột Giới hạn).
CREATE TABLE dbo.FolioSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến; duy nhất
    MaxPage                       int             NOT NULL CONSTRAINT DF_FolioSetting_MaxPage DEFAULT (6), -- số trang (bill) tối đa của một Folio, CF-08: số nguyên 1..99 (100 dành cho giao dịch huỷ)
    MaxQuantity                   decimal(15,3)   NOT NULL CONSTRAINT DF_FolioSetting_MaxQuantity DEFAULT (100), -- số lượng tối đa của một dòng giao dịch, CF-43: 1..9,999.999, tối đa 3 chữ số thập phân
    AllowManualHourPrice          bit             NOT NULL CONSTRAINT DF_FolioSetting_AllowManualHourPrice DEFAULT (0), -- CF-46: bật = cho nhập tay tiền giờ ở hộp thoại Check-out khi thiếu mốc giờ; mặc định tắt
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- trống đến lần sửa đầu tiên; lệnh lưu so ExpectedUpdatedDate với UpdatedDate (trống thì CreatedDate), BR-M08-212
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_FolioSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_FolioSetting_MaxPage CHECK (MaxPage BETWEEN 1 AND 99),
    CONSTRAINT CK_FolioSetting_MaxQuantity CHECK (MaxQuantity BETWEEN 1 AND 9999.999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_FolioSetting_HotelId ON dbo.FolioSetting (HotelId);
