-- Complaint — Khiếu nại của khách gắn với một đơn đặt phòng; đền bù và hoàn tiền chỉ được trỏ tới bằng mã giao dịch (MOD-13, F01 ghi khiếu nại, F02 đền bù, F03 theo dõi xử lý, F04 danh sách).
-- Nguồn: doc/modules/MOD-13_khieu-nai-den-bu/05_du-lieu.md và 04_F01..F04_*.md (bảng Trường dữ liệu); hợp đồng 03 mục 2.3 hàng Complaint, SM-08, DC-12, VW-16. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Duy nhất (chỉ mục LỌC vì SRS đòi rõ "khi khác trống"): TransactionId, RefundTransactionId — một giao dịch chỉ gắn một khiếu nại; KHÔNG duy nhất theo đơn (một đơn có nhiều khiếu nại). Không xoá dòng (BR-M13-006). Enum: EComplaintStatus (Status), EComplaintSeverity (Severity).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-13): CK_Complaint_Description, CK_Complaint_Resolved, CK_Complaint_Assigned, CK_Complaint_RoomId; IX_Complaint_ComplaintCategoryId, IX_Complaint_RoomId; tên và thứ tự cột của năm chỉ mục gợi ý; độ dài 2000 của ResolvedNote.
-- Dữ liệu cá nhân (Q-05, GAP-23): bảng KHÔNG lưu mã khách (BR-M13-001) — khách của khiếu nại suy ra qua đơn; chỉ có hai cột văn bản tự do Description, ResolvedNote (có thể chứa dữ liệu cá nhân, bị ghi đè "ĐÃ ẨN DANH" khi nhận EV-24, BR-M13-052, BR-M13-065; cách che chờ pháp chế, OQ-M13-009).
CREATE TABLE dbo.Complaint (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của đơn, BẤT BIẾN sau khi tạo (BR-M13-001)
    ReservationId                 int             NOT NULL, -- đơn đặt phòng (MOD-06) cùng khách sạn; đổi được khi sửa chỉ nếu TransactionId và RefundTransactionId đều trống (BR-M13-023)
    ReservationRoomId             int             NULL,     -- phòng-đơn liên quan (MOD-06), thuộc đơn; trống = khiếu nại chung của đơn (BR-M13-019)
    RoomId                        int             NULL,     -- "Phòng lúc ghi" (MOD-02): hệ thống chép từ phòng của phòng-đơn lúc ghi, không đổi khi đổi phòng về sau; nội bộ, không công bố VW-16; tính vào DC-12 (BR-M13-060, BR-M02-159)
    ComplaintCategoryId           int             NOT NULL, -- loại khiếu nại (MOD-01 ComplaintCategory); chọn mới thì phải đang Sử dụng (BR-M13-018); MOD-01 đếm cột này (DC-12)
    Severity                      tinyint         NOT NULL, -- EComplaintSeverity: 0 Thấp, 1 Trung bình, 2 Cao; bắt buộc, không mặc định (BR-M13-008)
    Description                   nvarchar(2000)  NOT NULL, -- mô tả khiếu nại, 1..2000 ký tự sau khi bỏ khoảng trắng đầu cuối (BR-M13-020); văn bản tự do, bị ghi đè "ĐÃ ẨN DANH" theo BR-M13-052, BR-M13-065
    Status                        tinyint         NOT NULL CONSTRAINT DF_Complaint_Status DEFAULT (0), -- EComplaintStatus (SM-08): 0 Open (KN.Mo), 1 Resolved (KN.DaXong), 2 InProgress (KN.DangXuLy, thêm ở cuối theo CR-02); khi thêm luôn 0 (BR-M13-007, BR-M13-016)
    AssignedUserId                int             NULL,     -- người phụ trách: mã người dùng của core; trống chỉ khi chưa phân công, KHÔNG trống khi InProgress (BR-M13-040, BR-M13-041)
    ResolvedNote                  nvarchar(2000)  NULL,     -- ghi chú kết quả: bắt buộc 1..2000 ký tự khi Resolved, trống ở trạng thái khác (BR-M13-042); mở lại thì xoá (BR-M13-050); văn bản tự do như Description
    ResolvedDate                  datetime2       NULL,     -- thời điểm đóng theo giờ UTC+7, hệ thống điền; chỉ có giá trị khi Resolved (BR-M13-042, BR-M13-050)
    TransactionId                 int             NULL,     -- giao dịch đền bù (MOD-08 Transaction, dịch vụ COMPENSATION, Total âm): do MOD-13 ghi từ khiếu nại hoặc gắn từ giao dịch đã ghi ở Folio; về trống khi gỡ gắn (BR-M13-034, BR-M13-058, BR-M13-063)
    RefundTransactionId           int             NULL,     -- giao dịch hoàn tiền sau Check-out (MOD-08 Transaction, Refund, PostMode Adjustment): MOD-13 chỉ gắn, không ghi tiền; về trống khi gỡ gắn (BR-M13-051, BR-M13-064)
    DateSystem                    date            NULL,     -- ngày hệ thống lúc ghi khiếu nại (VW-01), hệ thống điền khi thêm, không đổi; trống khi khách sạn chưa có ngày hệ thống; công bố VW-16 (BR-M13-061)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- trống tới lần ghi đầu tiên sau khi tạo (BR-M13-009); bộ xử lý EV-24 chỉ đặt UpdatedDate, giữ UpdatedUser, và chỉ với khiếu nại CHƯA đóng — khiếu nại đã đóng giữ nguyên UpdatedDate (F-13-01 R-13-01-34, OQ-M13-028)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Complaint PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Complaint_Severity CHECK (Severity IN (0, 1, 2)),
    CONSTRAINT CK_Complaint_Status CHECK (Status IN (0, 1, 2)),
    CONSTRAINT CK_Complaint_Description CHECK (LEN(Description) > 0 AND Description = LTRIM(RTRIM(Description))),
    -- ◐ BR-M13-042, BR-M13-050: ResolvedNote và ResolvedDate chỉ có giá trị (và phải có đủ cả hai) khi Resolved; Open và InProgress thì cả hai trống. Ghi đè EV-24 ở khiếu nại Open / InProgress chỉ đổi Description nên không chạm CHECK này.
    CONSTRAINT CK_Complaint_Resolved CHECK ((Status = 1 AND ResolvedDate IS NOT NULL AND ResolvedNote IS NOT NULL AND LEN(LTRIM(RTRIM(ResolvedNote))) > 0) OR (Status IN (0, 2) AND ResolvedDate IS NULL AND ResolvedNote IS NULL)),
    -- ◐ BR-M13-040, BR-M13-041: InProgress luôn có người phụ trách (Open và Resolved có thể chưa phân công).
    CONSTRAINT CK_Complaint_Assigned CHECK (Status <> 2 OR AssignedUserId IS NOT NULL),
    -- ◐ BR-M13-060: ReservationRoomId trống thì RoomId trống.
    CONSTRAINT CK_Complaint_RoomId CHECK (RoomId IS NULL OR ReservationRoomId IS NOT NULL)
);
-- 05_du-lieu.md: "TransactionId khi khác trống; RefundTransactionId khi khác trống (chỉ mục duy nhất có điều kiện)" — một giao dịch chỉ gắn một khiếu nại (BR-M13-051, BR-M13-058); gỡ gắn đặt cột về trống nên gắn lại được. Lọc theo NOT NULL là ngoại lệ có chủ đích của quy ước "không lọc" ở A-60 (như RoomBlock).
CREATE UNIQUE NONCLUSTERED INDEX UX_Complaint_TransactionId ON dbo.Complaint (TransactionId) WHERE TransactionId IS NOT NULL;
CREATE UNIQUE NONCLUSTERED INDEX UX_Complaint_RefundTransactionId ON dbo.Complaint (RefundTransactionId) WHERE RefundTransactionId IS NOT NULL;
-- Chỉ mục gợi ý của 05_du-lieu.md cho danh sách F04 (BR-M13-044, BR-M13-046, BR-M13-047); tên và thứ tự cột theo đúng gợi ý ◐.
CREATE NONCLUSTERED INDEX IX_Complaint_HotelId_Status_CreatedDate ON dbo.Complaint (HotelId, Status, CreatedDate); -- bộ lọc Trạng thái mặc định, sắp theo ngày ghi nhận, ba thẻ đếm
CREATE NONCLUSTERED INDEX IX_Complaint_HotelId_AssignedUserId ON dbo.Complaint (HotelId, AssignedUserId); -- bộ lọc Người phụ trách, công tắc Của tôi, thẻ "giao cho tôi"
CREATE NONCLUSTERED INDEX IX_Complaint_ReservationId ON dbo.Complaint (ReservationId); -- tìm khiếu nại theo đơn: cảnh báo trùng (BR-M13-062), ô tìm nhanh, GATE-11 và EV-24 (BR-M13-052, BR-M13-053)
CREATE NONCLUSTERED INDEX IX_Complaint_HotelId_RoomId ON dbo.Complaint (HotelId, RoomId); -- ô tìm nhanh theo phòng lúc ghi (BR-M13-045)
CREATE NONCLUSTERED INDEX IX_Complaint_HotelId_DateSystem ON dbo.Complaint (HotelId, DateSystem); -- báo cáo theo ngày kinh doanh qua VW-16 (BR-M13-061)
-- DC-12: MOD-01 đếm khiếu nại theo loại trước khi xoá cứng / Ngừng sử dụng (05_du-lieu.md); MOD-02 đếm theo RoomId khi xoá cứng phòng hoặc đổi thuộc tính khoá (BR-M02-159, 05_du-lieu.md MOD-02) — đếm theo một cột, không kèm HotelId ◐.
CREATE NONCLUSTERED INDEX IX_Complaint_ComplaintCategoryId ON dbo.Complaint (ComplaintCategoryId);
CREATE NONCLUSTERED INDEX IX_Complaint_RoomId ON dbo.Complaint (RoomId);

-- Không có dữ liệu khởi tạo (khiếu nại do nhân viên ghi, BR-M13-016): không có dòng SeedLedger.
