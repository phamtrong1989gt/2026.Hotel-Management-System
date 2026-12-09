# prep-prompt — NightAudit ĐỢT 3 (dev chốt 2026-12-01, A-135)

```
Module: NightAudit — MỞ RỘNG (đợt 1 F-11-01, đợt 2 F-11-02…04 đã có).
DEV CHỐT (A-135)
1. F-11-05 Sửa ngày hệ thống: lý do bắt buộc; GATE-06 chạy cho khoảng ảnh hưởng với BusinessDate / FromDate = min(ngày mới, ngày hệ thống); một dòng NightAuditLog SetDate (ngày cũ, ngày mới, lý do); không phát sự kiện; khoá TimeSystem như Đóng / Mở lại ngày; RequestId; nhật ký lõi theo A-67.
2. F-11-06 Rà soát dữ liệu: chạy bộ kiểm NA chế độ Scan (GATE-05) theo từng ngày đã qua trong khoảng ≤ 31 ngày; kết quả nhóm theo module và ngày; 200 dòng chi tiết mỗi kiểm mỗi ngày + tổng thật; Xuất giữ đúng phần hiển thị (OQ-M11-020); lưu tạm 60 phút theo (người dùng, khách sạn, ScanRunId) bằng bộ nhớ đệm của lõi (OQ-M11-022); trần / huỷ (ct) như A-131.
3. Chế độ Scan: mở rộng INightAuditCheck (NightAuditCheckMode đã có) — các kiểm đã đăng ký của module khác chỉ THÊM khả năng Scan khi đơn giản (đọc theo ngày); kiểm không hỗ trợ ⇒ kết quả «không hỗ trợ rà soát» (không giả đạt). Sửa tệp kiểm của module khác thì chỉ THÊM, giữ khoá tệp.
4. CHỜ: một lượt sửa nhỏ (A-134, CanReopen ở NightAuditService.Preview.cs) đang chạy — đừng sửa NightAuditService.Preview.cs cho tới khi tệp state có dòng «sửa A-134 ✔» hoặc điều phối báo; làm các phần khác trước.
5. Quyền theo tệp luồng §3 (NightAudit/SetDate, NightAudit/Scan…); script 2026-12-01_sso-115_night-audit-dot-3.sql theo khuôn sso-102 ĐÃ SỬA (nhóm 'NV' Nghiệp vụ ▸ 'DONG' Đóng ngày — KHÔNG tạo nhóm gốc thừa; @DryRun=1; KHÔNG cấp quyền; tên hành động ≤ 100 ký tự).
6. Test hành vi + đột biến; FE màn Sửa ngày hệ thống + màn Rà soát; một lượt (spec,be,fe), một review.
```
- Quy ước: conventions.md (H1). Bài học: lessons.md (#3 đột biến trên BẢN SAO RIÊNG ngoài cây git, #13, #22, #25, #26, #29).
