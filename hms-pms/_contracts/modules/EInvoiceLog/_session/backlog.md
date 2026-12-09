# Backlog — EInvoiceLog

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] M6 «Xem hoá đơn đã phát hành» + quyền `ViewFile` (R-09-06-30…41; ghi `EInvoiceProviderLog` Action 8 + adm.Log) — HOÃN (DEV CHỐT 1, D87; chưa có nhà cung cấp thật, CSP frame-src chưa mở) · VIBE · BE+FE+spec
- [ ] M2 UI/UX đầy đủ + ô lọc Người huỷ (ui-debt.md) · VIBE · FE
- [ ] #34 `EInvoiceSearchPagedCommand.Status` (List) thiếu `CommaSeparatedEnumListBinder` ⇒ chip chọn nhiều «2,4» có thể không bind — kiểm ở #34 (không sửa ở #35) · FIX · BE (#34)
- [ ] FixLink của NA-30 mở chi tiết ở màn #34 (`/main/e-invoice?id=`) — FE của EInvoice chưa đọc tham số `id` (decisions #16) · VIBE · FE (#34)
- [ ] Đường dẫn bộ lọc từ kết quả GATE-05 sang M1 (R-09-06-10, 51) — chờ MOD-11 hỗ trợ đường dẫn theo nhóm (decisions #22) · VIBE · FE (MOD-11)
- [ ] VW-12 (`IEInvoiceReportView`) chưa có bên đọc — nối khi làm MOD-15 · VIBE · BE (MOD-15)
- [ ] Đếm chip cho M3 (Thành công / Lỗi) nếu dev muốn số đếm: thêm endpoint `LogCount` (decisions #18) · SPEC · BE+FE
