-- BatchOperationItem — một dòng của lô: một phòng-đơn, một phòng hoặc một khách (DC-13, SM-09). Bảng NỀN TẢNG ứng dụng (A-61).
-- Nguồn: doc/03_luong-xuyen-module.md (DC-08: khoá con (BatchId, số thứ tự dòng của lô); DC-13; SM-09). Không dùng mã phòng-đơn / phòng / khách làm khoá con vì một lô ghi dịch vụ theo số phòng có thể có nhiều dòng cùng phòng-đơn (D91).
-- ◐ Tên và kiểu cột do AI suy ra [CẦN XÁC NHẬN] (Q-55). Kết quả mới thay kết quả Lỗi của dòng khi Thử lại (DC-13).
CREATE TABLE dbo.BatchOperationItem (
    BatchId       int            NOT NULL,
    ItemNo        int            NOT NULL, -- số thứ tự dòng trong lô (theo mã dòng tăng dần)
    TargetId      bigint         NOT NULL, -- ◐ mã phòng-đơn, phòng hoặc khách tuỳ loại thao tác của lô
    Result        tinyint        NOT NULL, -- ◐ EBatchItemResult: 0 NotProcessed (Chưa xử lý), 1 Processed (Đã xử lý), 2 Skipped (Bỏ qua), 3 Error (Lỗi)
    ResultCode    varchar(50)    NULL,     -- mã lý do (Bỏ qua) hoặc mã lỗi (Lỗi, Chưa xử lý), vd. SO_DU_BILL, ERR-STATE, ERR-BUSY, ERR-DAY — danh sách mở do module chủ khai (SM-09)
    FeeAmount     decimal(15,2)  NULL,     -- phí huỷ đã ghi của dòng lô Huỷ / NoShow (R-06-11-17); trống ở lô loại khác
    CustomerId    int            NULL,     -- khách đã gán ở dòng lô Nhập danh sách khách (R-06-13-19); trống ở lô loại khác
    CONSTRAINT PK_BatchOperationItem PRIMARY KEY CLUSTERED (BatchId, ItemNo),
    CONSTRAINT CK_BatchOperationItem_Result CHECK (Result BETWEEN 0 AND 3)
);
CREATE NONCLUSTERED INDEX IX_BatchOperationItem_TargetId ON dbo.BatchOperationItem (TargetId); -- đếm tham chiếu phòng (MOD-02 F-02-05, DC-12, R-02-05-14): dòng của lô Buồng phòng có TargetId = Id phòng; khoá chính (BatchId, ItemNo) tự thành con trỏ dòng ⇒ không cần INCLUDE; KHÔNG lọc theo loại lô (TargetId đa nghĩa, loại lô lọc ở truy vấn). Script scripts/sql/2026-12-09_batch-operation-item-chi-muc-target-id.sql
