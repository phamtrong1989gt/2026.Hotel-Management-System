# prep-prompt — Customer ĐỢT 2 (dev chốt 2026-12-01, A-121)

> Ráp ở Bước 1 của `/gen-module 20-Customer` từ prompt `_plan/prompts/20-Customer-*.md`, các chức năng trong prompt (đã `[dev duyệt 2026-11-21]`), `_architecture/sql-table/*.sql`, `16_NEW_BusinessFlow.md` §3, decisions A-121.

```
Module: Customer — MỞ RỘNG (spec đợt 1 đã có; cập nhật tại chỗ).
Bảng: Customer, CustomerChannelConsent, … → dùng lại; Complaint (che dữ liệu K56) → chỉ qua interface hẹp ở Complaint.
DEV CHỐT (A-121)
1. ĐỢT 2 = F-03-05 ẩn danh khách, F-03-07 gộp khách, F-03-08 sao chép hồ sơ khách từ khách sạn khác.
2. Ẩn danh: làm cả phần che dữ liệu khiếu nại (K56 / OQ-M13-009 — #41 đã hoãn): THÊM interface hẹp phía Complaint (chuỗi #41 đang chạy song song — giữ khoá tệp, chỉ THÊM tệp / dòng, không sửa luồng của #41); khai báo lưu trú (#37 đang chạy) dùng chỗ cắm F-07-06 của họ — phát sự kiện / interface theo đặc tả, không sửa tệp Declaration.
3. Gộp khách: cập nhật tham chiếu theo đặc tả, chỉ GHI THÊM nhật ký; nguyên tử.
4. Sao chép hồ sơ: chỉ các trường đặc tả cho phép; kiểm khách sạn nguồn / đích.
5. Quyền theo tệp luồng §3 (Customer/<Action>); script 2026-12-01_sso-109_customer-dot-2.sql, KHÔNG cấp quyền.
6. Test hành vi + đột biến: ẩn danh không đảo ngược được, gộp nguyên tử + tham chiếu đúng, sao chép đúng trường, IDOR, RequestId; dữ liệu cá nhân không vào nhật ký.
7. Hai lượt pt-dev (spec,be rồi fe), một review.
```
- Quy ước dự án: conventions.md (H1, RequireSameHotelAsync, không UpdateWhereAsync / ExecuteUpdate). Bài học: lessons.md (#3 đột biến trên bản sao NGOÀI cây git, #13, #18, #22, #24, #25, #26, #29).
