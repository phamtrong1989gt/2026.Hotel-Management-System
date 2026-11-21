-- FolioPageInfo — Thông tin khách nhập tay của từng bill để in Phiếu thanh toán Folio (MOD-08, F01, F07; D37). KHÔNG thuộc sổ cái: sửa được tới khi Folio đóng sổ, xoá bằng M08-F01-CLEAR_PAGE_INFO (BR-M08-002, BR-M08-112, BR-M08-113).
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (đoạn "Các cột của FolioPageInfo") và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Duy nhất (HotelId, ReservationId, FolioReservationRoomId, Page): mỗi bill tối đa một dòng; khoá trống (sổ quỹ chung) tính là MỘT giá trị — chỉ mục duy nhất của SQL Server coi các NULL bằng nhau nên đúng ý SRS. Không có Status. AUD4 (BR-M08-111). Không liên kết hồ sơ khách (D37).
-- Bản sao dữ liệu cá nhân không có khoá khách: thời hạn lưu, ẩn danh hoá chờ pháp chế [CẦN XÁC NHẬN: OQ-M08-026]. Nhóm cột công bố cho MOD-09 qua VW-22.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (chi tiết ở qs-MOD-08): CK_FolioPageInfo_Page, CK_FolioPageInfo_Trim, CK_FolioPageInfo_NotEmpty.
CREATE TABLE dbo.FolioPageInfo (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10), bất biến (BR-M08-001)
    ReservationId                 int             NOT NULL, -- đơn đặt phòng (MOD-06) của khách sạn đã chọn
    FolioReservationRoomId        int             NULL,     -- phòng-đơn của Folio, cùng đơn; TRỐNG = sổ quỹ chung
    Page                          int             NOT NULL, -- trang (bill) từ 1 đến CF-08 (cận trên 99); bill ở trang 100 không có thông tin khách
    ReceiverName                  nvarchar(200)   NULL,     -- tên người nhận bill; đã cắt khoảng trắng đầu cuối
    ReceiverAddress               nvarchar(500)   NULL,
    ReceiverTaxCode               nvarchar(20)    NULL,     -- máy chủ chỉ cảnh báo mềm khi không đủ 10 hoặc 13 chữ số
    ReceiverPhone                 nvarchar(20)    NULL,
    ReceiverEmail                 nvarchar(100)   NULL,     -- đúng định dạng email nếu có (máy chủ kiểm)
    Note                          nvarchar(500)   NULL,     -- ghi chú của bill
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- trống đến lần sửa đầu tiên; lệnh lưu so ExpectedUpdatedDate với UpdatedDate (trống thì CreatedDate)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_FolioPageInfo PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_FolioPageInfo_Page CHECK (Page BETWEEN 1 AND 99),
    CONSTRAINT CK_FolioPageInfo_Trim CHECK (
        (ReceiverName IS NULL OR (LEN(ReceiverName) > 0 AND ReceiverName = LTRIM(RTRIM(ReceiverName))))
        AND (ReceiverAddress IS NULL OR (LEN(ReceiverAddress) > 0 AND ReceiverAddress = LTRIM(RTRIM(ReceiverAddress))))
        AND (ReceiverTaxCode IS NULL OR (LEN(ReceiverTaxCode) > 0 AND ReceiverTaxCode = LTRIM(RTRIM(ReceiverTaxCode))))
        AND (ReceiverPhone IS NULL OR (LEN(ReceiverPhone) > 0 AND ReceiverPhone = LTRIM(RTRIM(ReceiverPhone))))
        AND (ReceiverEmail IS NULL OR (LEN(ReceiverEmail) > 0 AND ReceiverEmail = LTRIM(RTRIM(ReceiverEmail))))
        AND (Note IS NULL OR (LEN(Note) > 0 AND Note = LTRIM(RTRIM(Note))))),
    CONSTRAINT CK_FolioPageInfo_NotEmpty CHECK (ReceiverName IS NOT NULL OR ReceiverAddress IS NOT NULL OR ReceiverTaxCode IS NOT NULL OR ReceiverPhone IS NOT NULL OR ReceiverEmail IS NOT NULL OR Note IS NOT NULL)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_FolioPageInfo_HotelId_ReservationId_FolioReservationRoomId_Page ON dbo.FolioPageInfo (HotelId, ReservationId, FolioReservationRoomId, Page);
