-- BatchOperation — lô thao tác hàng loạt (DC-13, SM-09, XF-26). Bảng NỀN TẢNG ứng dụng, không thuộc module nghiệp vụ (A-61).
-- Nguồn: doc/03_luong-xuyen-module.md (DC-13, SM-09, EP-16). SRS nêu: trạng thái SM-09, RequestId của lô, ExpectedDate (trừ lô khách), AcknowledgedWarnings (cảnh báo mềm đã xác nhận), loại thao tác do module chủ đăng ký (EP-16).
-- ◐ Tên và kiểu cột do AI suy ra [CẦN XÁC NHẬN] (Q-55). Thử lại dòng lỗi cập nhật CHÍNH lô này, không tạo lô mới (DC-13).
CREATE TABLE dbo.BatchOperation (
    BatchId               int            IDENTITY(1,1) NOT NULL,
    HotelId               int            NOT NULL,
    OperationType         varchar(50)    NOT NULL, -- ◐ loại thao tác: danh sách MỞ do module chủ khai (EP-16, chỉ thêm giá trị, CR-02)
    Status                tinyint        NOT NULL, -- EBatchStatus (SM-09): 0 AwaitingConfirm, 1 Running, 2 Completed, 3 CompletedWithErrors, 4 StoppedByDayError
    RequestId             varchar(64)    NULL,     -- mới sinh lúc xác nhận (SM-09: Chờ xác nhận -> Đang chạy); trống khi chưa xác nhận
    ExpectedDate          date           NULL,     -- ngày hệ thống lúc xác nhận; trống ở lô khách (D75)
    AcknowledgedWarnings  nvarchar(max)  NULL,     -- cảnh báo mềm đã được xác nhận
    CreatedDate           datetime2      NOT NULL,
    CreatedUser           int            NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate           datetime2      NULL,
    UpdatedUser           int            NULL,
    ReservationId         int            NULL,     -- đơn của lô (A-137 mục 6); trống ở lô không thuộc đơn (buồng phòng, ẩn danh khách)
    ParamsJson            nvarchar(max)  NULL,     -- tham số chung của lô để Thử lại / Tiếp tục không bắt nhập lại (A-137 mục 3); KHÔNG chứa dữ liệu cá nhân (R-06-13-19)
    CONSTRAINT PK_BatchOperation PRIMARY KEY CLUSTERED (BatchId),
    CONSTRAINT CK_BatchOperation_Status CHECK (Status BETWEEN 0 AND 4)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_BatchOperation_HotelId_RequestId ON dbo.BatchOperation (HotelId, RequestId) WHERE RequestId IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_BatchOperation_HotelId_Status ON dbo.BatchOperation (HotelId, Status);
CREATE NONCLUSTERED INDEX IX_BatchOperation_HotelId_ReservationId ON dbo.BatchOperation (HotelId, ReservationId); -- tab nhật ký lô của đơn (R-06-11-39). Script scripts/sql/2026-12-01_lo-dat-phong-them-cot-batch-operation.sql
