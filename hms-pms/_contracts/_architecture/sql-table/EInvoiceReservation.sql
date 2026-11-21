-- EInvoiceReservation — Bill của hoá đơn, kiêm KHOÁ BILL chống xuất trùng: mỗi dòng là một bill (đơn, Folio, trang) nằm trong một hoá đơn (MOD-09, F01 chọn bill; F02 khoá khi ký; F03 chuyển khoá khi thay thế).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F01, F02_*.md (bảng Trường dữ liệu); BR-M09-004, BR-M09-005, BR-M09-043, BR-M09-065; hợp đồng 03 INV-13, DC-15, mục 2.3 (FolioReservationRoomId, Page). Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể theo SRS: KHÔNG có bốn cột kiểm toán và KHÔNG có Status ("Audit: không (có LockedAt)"). IsLocked true khi hoá đơn Signed, Issued hoặc Adjusted; chỉ IsLocked và LockedAt đổi sau Signed (BR-M09-004, BR-M09-005). FolioReservationRoomId trống = sổ quỹ chung; trống tính là MỘT giá trị trong mọi ràng buộc duy nhất vì chỉ mục duy nhất của SQL Server coi hai NULL là bằng nhau (INV-13).
-- Duy nhất: (EInvoiceId, ReservationId, FolioReservationRoomId, Page) và — chỉ mục LỌC vì SRS đòi rõ điều kiện IsLocked true — (ReservationId, FolioReservationRoomId, Page) (INV-13, ngoại lệ có chủ đích của quy ước "không lọc" ở A-60).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceReservation_Page, CK_EInvoiceReservation_LockedAt; chỉ mục thường IX_EInvoiceReservation_ReservationId_FolioReservationRoomId_Page.
CREATE TABLE dbo.EInvoiceReservation (
    Id                            int             IDENTITY(1,1) NOT NULL, -- khoá chính thay thế vì FolioReservationRoomId trống được
    EInvoiceId                    int             NOT NULL, -- hoá đơn chứa bill (EInvoice); không khoá ngoại; xoá cứng cùng nháp (BR-M09-033)
    ReservationId                 int             NOT NULL, -- đơn đặt phòng (MOD-06) cùng HotelId với hoá đơn, đơn hoàn tất (DC-16); không khoá ngoại; số đơn của hoá đơn là số ReservationId khác nhau
    FolioReservationRoomId        int             NULL,     -- phòng-đơn chịu ghi nợ (Folio) của cùng đơn; TRỐNG = sổ quỹ chung (BR-M09-005)
    Page                          int             NOT NULL, -- trang (bill) từ 1 đến 99 (CF-08); trang 100 là giao dịch đã huỷ, không chọn được (BR-M09-018)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hoá đơn và của đơn, bất biến (BR-M09-001)
    IsLocked                      bit             NOT NULL CONSTRAINT DF_EInvoiceReservation_IsLocked DEFAULT (0), -- true khi hoá đơn Signed, Issued hoặc Adjusted; false khi Draft, Cancelled hoặc Replaced; đặt true khi ký, false khi huỷ hoặc thay thế (BR-M09-005, BR-M09-043, BR-M09-065)
    LockedAt                      datetime2       NULL,     -- thời điểm gần nhất IsLocked đổi sang true, giờ Việt Nam UTC+7; trống khi chưa từng khoá (BR-M09-005)
    CONSTRAINT PK_EInvoiceReservation PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceReservation_Page CHECK (Page BETWEEN 1 AND 99),
    CONSTRAINT CK_EInvoiceReservation_LockedAt CHECK (IsLocked = 0 OR LockedAt IS NOT NULL) -- đang khoá thì đã có thời điểm khoá (BR-M09-005)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceReservation_EInvoiceId_ReservationId_FolioReservationRoomId_Page ON dbo.EInvoiceReservation (EInvoiceId, ReservationId, FolioReservationRoomId, Page); -- mỗi bill tối đa một dòng trong một hoá đơn (05_du-lieu.md)
-- INV-13, BR-M09-005: mỗi bill nằm trong tối đa MỘT hoá đơn còn hiệu lực. LỌC IsLocked = 1; vi phạm duy nhất lúc đặt IsLocked true thì dừng, không ký.
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceReservation_ReservationId_FolioReservationRoomId_Page_Locked ON dbo.EInvoiceReservation (ReservationId, FolioReservationRoomId, Page) WHERE IsLocked = 1;
CREATE NONCLUSTERED INDEX IX_EInvoiceReservation_ReservationId_FolioReservationRoomId_Page ON dbo.EInvoiceReservation (ReservationId, FolioReservationRoomId, Page) INCLUDE (EInvoiceId, IsLocked); -- màn Bill chưa lập hoá đơn, Bill đã lập hoá đơn, kiểm bill của đơn đã nằm trong hoá đơn nào, kể cả nháp và đã đóng (BR-M09-095, M09-F06-VIEW_LOCKS) ◐
