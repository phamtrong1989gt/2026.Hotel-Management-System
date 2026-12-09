# prep-prompt — GuestReport (dev chốt 2026-12-01, A-133)

```
Module: GuestReport (spec = thư mục = controller = GuestReport; route api/main/GuestReport; FE features/main/guest-report) — module XEM, không sở hữu bảng.
CHỨC NĂNG: F-15-14 khách theo quốc tịch và hạng · F-15-15 tỷ lệ huỷ và NoShow · F-15-16 số đêm lưu trú trung bình và số khách · F-15-17 danh sách dịch vụ sử dụng · F-15-18 báo cáo thanh toán của khách · F-15-19 báo cáo theo đơn (+ hộp chi tiết).
DEV CHỐT (A-133)
1. Khuôn #46 RevenueReport / #47 OperationsReport (A-124, A-128, A-131): đọc qua dịch vụ / view có sẵn (VW-01, 03, 04, 05, 06, 07, 09, 10, 20 của module chủ), KHÔNG sửa tệp module khác; tổng hợp ở CSDL, hoặc nếu cộng trong bộ nhớ thì trần quét cứng, đếm trước khi đọc, vượt trần trả lỗi rõ (RANGE_TOO_HEAVY); trần Xuất 50.000 / In 2.000 / 60 giây; mọi List<int> / List<enum> trên query / body có CommaSeparated*ListBinder + JsonConverter, kèm test bind thật.
2. Định nghĩa chỉ số theo đề xuất SRS: OQ-M15-033 (a–f), OQ-M15-039 (a–c), OQ-M15-052 quy ước dấu; đơn tạm giữ đếm như Booked (OQ-M15-059); đọc lặp phần ngày D tối đa 5 lượt (OQ-M15-056); F-15-19 chạy lại một lần với mốc đọc mới trước khi báo lệch (OQ-M15-051).
3. «Trong nước» = Nationality.IsMainCurrency (A-15, A-58), khách đã ẩn danh vào dòng riêng.
4. Ghi chú tự do (F-15-17): hiện ở màn, KHÔNG xuất / KHÔNG in (OQ-M15-043). Nhật ký không chứa dữ liệu cá nhân. Báo cáo không hiện họ tên ⇒ không đọc FullName của VW-09.
5. F-15-19 THÊM cột Trạng thái đơn. F-15-18 không có ô lọc Người ghi (theo bảng Trường dữ liệu). Ô Ca nhập mã ca (D89 phương án A).
6. Không thêm chỉ mục (BR-M15-004 chưa đo); ghi backlog.
7. Quyền GuestReport/Index · Detail · Export · Print; script 2026-12-01_sso-114_guest-report.sql, menu «Báo cáo ▸ Khách» dưới nhóm «Báo cáo» ĐÃ CÓ trong HMS.SSO (con của «Nghiệp vụ», khớp cách sso-110 khai), KHÔNG cấp quyền, KHÔNG tạo nhóm gốc thừa.
8. FE: route con theo khuôn #46 (6 báo cáo + thanh chọn), control có sẵn, HOÃN UI/UX; lối mở đơn / Folio chỉ hiện khi có quyền.
9. Test số liệu trên dữ liệu gieo + đột biến công thức; hai lượt (spec,be rồi fe), một review.
```
- Quy ước: conventions.md (H1). Bài học: lessons.md (#3 đột biến trên BẢN SAO RIÊNG ngoài cây git, #13, #22, #25, #26, #29).
