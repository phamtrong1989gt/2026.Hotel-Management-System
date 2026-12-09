# prep-prompt — Reservation ĐỢT 3 (dev chốt 2026-12-01, A-127)

```
Module: Reservation — MỞ RỘNG (đợt 1–2 đã có).
DEV CHỐT (A-127)
1. F-06-10 hoàn tác Check-in · F-06-14 hoàn tác Check-out (GATE-12, TX-04 biến thể hoàn tác) · F-06-15 hoàn tác Huỷ / NoShow (TX-06 biến thể hoàn tác). Không lô / nhập file.
2. Điều kiện cùng ngày hệ thống; CF-48 cho hoàn tác Check-in; không còn giao dịch hiệu lực (đọc qua IFolioBalanceView / VW-22 — không đọc thẳng Transaction).
3. OQ-M06-079: StatusChangedAt = giờ hoàn tác.
4. Hoàn tác Check-out: khôi phục đêm đã cắt / giá theo đặc tả; phát sự kiện cho Housekeeping trả trạng thái phòng (thêm lớp sự kiện nếu chưa có; KHÔNG sửa tệp Housekeeping — chuỗi #30 sẽ nối bên nhận).
5. Lý do bắt buộc; nhật ký trước / sau; RequestId; khoá theo thứ tự đợt 2.
6. Quyền theo tệp luồng §3; script 2026-12-01_sso-111_reservation-dot-3.sql (KHÔNG cấp quyền).
7. Test hành vi + đột biến; FE: nút hoàn tác ở hộp đơn theo quyền; một lượt, một review.
```
- Quy ước: conventions.md (H1). Bài học: lessons.md (#3 đột biến trên BẢN SAO RIÊNG ngoài cây git, #13, #22, #25, #26, #29).
