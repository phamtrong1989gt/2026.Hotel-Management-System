-- ShiftDefinition — Danh mục ca (ca sáng, chiều, đêm...) của khách sạn: nhãn và khoảng giờ gợi ý cho Mở ca, KHÔNG phải lịch phân ca (MOD-10, F09; D93).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F09_danh-muc-ca.md (bảng Trường dữ liệu); BR-M10-107 đến BR-M10-115. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất: (HotelId, Name), không phân biệt hoa thường, tính cả ca Ngừng dùng (BR-M10-108) — chỉ mục thường, không lọc; không phân biệt hoa thường nhờ collation của CSDL (A-60: Vietnamese_100_CI_AS). Không xoá dòng: chỉ Ngừng dùng và Dùng lại (BR-M10-107, BR-M10-111). Không có dữ liệu khởi tạo.
-- Trạng thái là IsActive (bit, mặc định 1) theo SRS thay cho Status. EndTime nhỏ hơn StartTime là ca qua nửa đêm (BR-M10-109); IsOvernight, UsedCount tính ra, không lưu; ConfirmUsed, ExpectedUpdatedDate, RequestId là tham số lệnh, không phải cột. Biến thể audit theo SRS: UpdatedDate NOT NULL, bằng CreatedDate khi tạo dòng, đổi ở mỗi lần sửa, ngừng dùng, dùng lại (BR-M10-115). Order là từ khoá của T-SQL nên viết [Order].
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): kiểu time(0) của StartTime, EndTime; CK_ShiftDefinition_Name, CK_ShiftDefinition_Time, CK_ShiftDefinition_Order; DF_ShiftDefinition_IsActive; chỉ mục thường IX_ShiftDefinition_HotelId_IsActive_Order.
CREATE TABLE dbo.ShiftDefinition (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến (BR-M10-107)
    Name                          nvarchar(100)   NOT NULL, -- 1..100 ký tự sau khi cắt khoảng trắng đầu và cuối (BR-M10-108)
    StartTime                     time(0)         NOT NULL, -- giờ bắt đầu, giờ Việt Nam UTC+7, từ 00:00 đến 23:59, giây luôn 0 (BR-M10-109)
    EndTime                       time(0)         NOT NULL, -- giờ kết thúc, khác StartTime; nhỏ hơn StartTime là ca qua nửa đêm; khoảng giờ tính từ StartTime đến trước EndTime
    IsActive                      bit             NOT NULL CONSTRAINT DF_ShiftDefinition_IsActive DEFAULT (1), -- 1 Đang dùng, 0 Ngừng dùng (BR-M10-111)
    [Order]                       int             NOT NULL, -- 0..9999, cho phép trùng giữa các ca (BR-M10-110)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm tạo dòng, giờ Việt Nam UTC+7
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NOT NULL, -- bằng CreatedDate khi tạo dòng (BR-M10-115)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ShiftDefinition PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftDefinition_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_ShiftDefinition_Time CHECK (StartTime <> EndTime AND DATEPART(SECOND, StartTime) = 0 AND DATEPART(SECOND, EndTime) = 0),
    CONSTRAINT CK_ShiftDefinition_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ShiftDefinition_HotelId_Name ON dbo.ShiftDefinition (HotelId, Name);
-- Ô chọn ca của Mở ca: ca Đang dùng của khách sạn sắp theo [Order], StartTime, Id (BR-M10-110, BR-M10-113) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftDefinition_HotelId_IsActive_Order ON dbo.ShiftDefinition (HotelId, IsActive, [Order], StartTime);
