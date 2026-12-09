# prep-prompt — Folio ĐỢT 3 (dev chốt 2026-12-01, A-136)

```
Module: Folio — MỞ RỘNG (đợt 1 D-49, đợt 2 D-50, các điểm nối #28 / #32 / #38 / #41 đã có — đọc _session trước).
DEV CHỐT (A-136)
1. F-08-06 tính tiền phòng hàng loạt: ROOM_DAY / ROOM_HOUR / EAL_IN / EAL_OUT cho phòng-đơn Checkin; màn xem trước từng dòng → Commit theo lô, partial-commit (mỗi dòng một giao dịch hoặc savepoint theo đặc tả), bảng kết quả từng dòng; trần số dòng một lô; RequestId cho lô + từng dòng; khoá theo thứ tự (TimeSystem → Transaction → Product theo Id tăng dần, A-125); đây là đường DUY NHẤT ghi tiền phòng hệ thống — đối chiếu kiểm NA FolioRoomChargeNightAuditCheck.
2. F-08-08 điều chỉnh sau Check-out / sau đóng ngày: không sửa giao dịch cũ; ghi giao dịch MỚI ngày hệ thống hiện tại vào bill điều chỉnh của sổ quỹ chung + dòng cân (thanh toán / hoàn tiền / công nợ đối tác) để mỗi bill bị chạm về 0; ba dạng dòng theo đặc tả; GỌI IPartnerReceiptAllocationCheck (#32) cho Receivable; OQ-M08-001 / 010 / 032 / 054 / 070 theo mặc định SRS (xem decisions A-136).
3. M7 theo screens của đặc tả.
4. DRIFT từ review #28 đợt 3: mọi lệnh ghi giao dịch có UseReservationRoomId / FolioReservationRoomId ⇒ lấy khoá S (hoặc theo khung LockRowsAsync của lõi) dòng ReservationRoom TRƯỚC INSERT, đúng thứ tự khoá chung (đọc ReservationRepository.Locks.cs + thứ tự của K07 / K10 để KHÔNG tạo khoá vòng); test: hoàn tác Check-in chen với ghi tiền phòng ⇒ một trong hai bị chặn.
5. Nợ UI: áp _contracts/modules/Folio/ui-design.md theo 5 điểm mặc định (giữ g-table, «Hành động (n) ▾», không endpoint xem trước riêng, giữ footer xl / lg, tiêu điểm vào «Tạo»); SỬA lỗi M5 «Lưu và thêm mới» mất dịch vụ đã chọn (BR-M08-047) + test.
6. Tham số mới ở hàm dựng FolioService: tuỳ chọn, không đổi nơi gọi cũ. Tệp nối chung giữ khoá tệp. Chuỗi #28 đợt 3 có thể còn sửa FolioBalanceView / FolioRoomFacts — giữ khoá tệp, chỉ THÊM.
7. Quyền theo tệp luồng §3; script 2026-12-01_sso-116_folio-dot-3.sql theo khuôn sso-099 (nhóm có sẵn Nghiệp vụ ▸ Thu ngân, KHÔNG tạo nhóm gốc; @DryRun=1; KHÔNG cấp quyền; tên hành động ≤ 100 ký tự).
8. Test hành vi + đột biến; hai lượt (spec,be rồi fe), một review.
```
- Quy ước: conventions.md (H1). Bài học: lessons.md (#3 đột biến trên BẢN SAO RIÊNG ngoài cây git, #13, #22, #25, #26, #29).
