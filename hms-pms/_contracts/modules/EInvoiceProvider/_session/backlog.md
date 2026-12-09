# Backlog — EInvoiceProvider

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] Sinh FE hai màn `einvoice-provider`, `einvoice-tax-rate-map` (2026-11-28) · VIBE · FE
- [ ] R-09-04-17: bỏ token đệm của cấu hình khi đổi địa chỉ / tên đăng nhập / khoá — làm cùng F-09-02 (đợt 1 chưa có token đệm) · VIBE · BE
- [ ] Kiểm tra kết nối (R-09-04-24, -25; quyền `TestConnection`, `default: deny`) — đợt sau, D87 · VIBE · BE+FE
- [ ] Module hoá đơn (F-09-01…) dùng nguyên `Domain/EInvoice.cs` + `IEInvoiceRepository`; bổ sung chỉ mục duy nhất lọc và enum còn lưu `byte` · VIBE · BE
- [ ] Mất khoá chủ — ĐƯỜNG NHẬP LẠI KHOÁ (chờ dev quyết, `decisions.md` #25): Sửa và Thêm-đóng-dòng-mở của dòng đang có khoá trả `SECRET_UNREADABLE`, không ghi; hiện chỉ gỡ được bằng cách đặt lại khoá chủ cũ hoặc quản trị CSDL để trống cột `…Enc` · LÕI / FIX · BE
- [ ] LÕI: `_bmad` nhắc gate `EncryptedColumnRulesTests` (App.Tests) nhưng không có lớp nền / mẫu cho phần mềm vệ tinh — bản của PMS ở `BE/Tests/App.Tests.PMS/Architecture/EncryptedColumnRulesTests.cs` · LÕI · test
- [ ] LÕI: một module spec hai controller (C26 / C34 / R84) — hiện dùng thư mục con `EInvoiceTaxRateMap/` · LÕI · spec
- [ ] Chuyển `TransferIntent` của #40 (và `SaveIntent` #36 nếu hợp) sang `features/shared/request-intent.util.ts` — chạy lại test của hai module đó · VIBE · FE
- [ ] Trả `updatedUserName` ở `GetSetting` để dòng «Cập nhật lần cuối» nêu tên người (F-09-04 M1) · VIBE · BE+FE
- [ ] LÕI: `g-dialog-footer` xác nhận xoá không nhận tiêu đề / nhãn nút / cỡ hộp (spec F-09-05 M3) · LÕI · FE
- [ ] LÕI: ô chọn và ô tiền của lõi không vẽ lỗi máy chủ dưới ô; nút `g-header` không có trạng thái đang nạp · LÕI · FE
- [ ] Chỉ mục cho câu đếm mức thuế của khung «chưa ánh xạ» (`TransactionRepository.CountRevenueByTaxRateAsync`: lọc HotelId · Nature · Page, nhóm TaxRate): đo trên dữ liệu lớn trước rồi mới đề xuất; lượt này KHÔNG đổi DDL · FIX · sql
- [ ] Ghi nợ A-140: ApiEndpoint nhận được chuỗi query chứa token (vd ?token=…) và lưu rõ, hiện ở nhật ký / lưới — mặc định KHÔNG chặn; khi chặn: từ chối query có khoá dạng token / key / secret hoặc chuyển sang ô khoá mã hoá · VIBE · BE+FE
- [ ] A-140 review (lessons #13): EditEInvoiceSettingCommand.LateInvoiceWarnDays là int? KHÔNG [Required] (trống = tắt cảnh báo — R-09-04-29) ⇒ client bỏ trường cũng lặng lẽ tắt cảnh báo; FE luôn gửi đủ. Khi sửa: tách «trống có chủ đích» khỏi «thiếu trường» (vd cờ riêng hoặc [Required] + giá trị 0 = tắt) · VIBE · BE+FE.
