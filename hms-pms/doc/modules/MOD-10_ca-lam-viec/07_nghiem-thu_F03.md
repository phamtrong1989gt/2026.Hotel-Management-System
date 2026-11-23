---
part_of: MOD-10
file: 07_nghiem-thu_F03.md
kind: acceptance
function: M10-F03
read_first: 00_index.md
also_read: [04_F03_duyet-chenh-lech-ca.md]
---
# MOD-10 Nghiệm thu M10-F03 Duyệt chênh lệch ca

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M10-019 | Ca của A ở PendingClose, yêu cầu Pending: `CountedCash` 3,850,000, `ExpectedCash` 4,000,000, `Difference` -150,000, lý do "Trả nhầm"; quản lý M khác A | M bấm Duyệt, nhập ghi chú "Đã kiểm camera", xác nhận | Ca chuyển PendingClose sang Closed, `CloseKind` 0, `ClosedByUserId` M, `ApprovedByUserId` M, `Shift.UserId` vẫn A, `CountedCash` 3,850,000, `Difference` -150,000, `DifferenceReason` "Trả nhầm"; yêu cầu Approved kèm `DecisionNote`; EV-14 mang `UserId` A, `ClosedByUserId` M và `ApprovedByUserId` M, người thực hiện ở phong bì là M; core có nhật ký trước, sau và ghi chú | BR-M10-016, BR-M10-018, BR-M10-034, BR-M10-035 |
| AC-M10-020 | Yêu cầu Pending của A | A mở Duyệt; M để trống ghi chú | Trên dòng của A nút Duyệt và Từ chối khoá, gọi thẳng API bị chặn "Người duyệt phải khác người đóng ca."; M để trống ghi chú thì nút xác nhận khoá và hiện "Vui lòng nhập ghi chú." | BR-M10-033, BR-M10-034 |
| AC-M10-021 | Ca của A ở PendingClose, yêu cầu Pending | M bấm Từ chối với lý do "Đếm lại" | Yêu cầu Rejected kèm `DecisionNote`; ca chuyển PendingClose sang Open và nhận giao dịch tiền mặt; không có EV-14; A đếm lại và gửi được yêu cầu mới | BR-M10-036 |
| AC-M10-022 | Yêu cầu Pending có `ThresholdAtRequest` 100,000 | Quản lý đổi ngưỡng sang 500,000; sau đó A rút yêu cầu và đóng lại ca với chênh lệch -150,000 | Yêu cầu cũ vẫn Pending với `ThresholdAtRequest` 100,000 cho tới khi A rút, không bị huỷ hay tự duyệt; lần đóng sau dùng ngưỡng 500,000 nên -150,000 không cần duyệt | BR-M10-037, BR-M10-053 |
| AC-M10-023 | Có ba yêu cầu: Pending gửi 09:00, Pending gửi 08:00, Approved | M mở Duyệt chênh lệch ca; rồi chọn bộ lọc Tất cả | Mặc định hiện hai yêu cầu Pending, yêu cầu 08:00 trước 09:00; chọn Tất cả hiện cả ba | BR-M10-038 |
| AC-M10-024 | Yêu cầu Pending; A đã rút yêu cầu; một yêu cầu khác có `ExpectedCash` lệch với số tính lại | M bấm Xác nhận duyệt trên yêu cầu đã rút; M duyệt yêu cầu lệch | Yêu cầu đã rút: `ERR-STATE`, ca không đóng; yêu cầu lệch: `ERR-STATE`, yêu cầu giữ Pending và chủ ca phải rút rồi đếm lại | BR-M10-015, BR-M10-035 |
