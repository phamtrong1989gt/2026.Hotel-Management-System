# Backlog — EInvoice

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Thêm khai báo `SIMULATOR` vào danh sách chọn bộ chuyển đổi của F-09-04 (`EInvoiceProviderAdapters.All`, module #33) để tạo được cấu hình nhãn Thử dùng bộ giả lập — hiện bộ giả lập đã cài ở #34 nhưng màn cấu hình chưa cho chọn mã này (DEV CHỐT 2) · VIBE EInvoiceProvider · BE
- [ ] Bộ chuyển đổi thật `MINVOICE` / `FAST` / `VIETTEL` (cài `IEInvoiceAdapter`, token đệm theo `ProviderConfigId`, dung sai đơn giá `DON_GIA_KHONG_KHOP`, tra cứu theo số + khoảng ngày khi hết hạn khoá chống trùng R-09-02-22) — chờ tài liệu API (OQ-M09-001) · VIBE · BE
- [ ] Nối hộp sự kiện lõi (A-55): cài `IEInvoiceEventHandler` (EV-11 R-09-01-41, EV-24 R-09-01-42, EV-30 R-09-01-44, phong bì thiếu mã R-09-01-45) và thay `NoOpEInvoiceIssuedPublisher` bằng outbox (EV-12 R-09-02-16) · VIBE · BE
- [ ] (GATE-06 đã bỏ — dev 2026-12-13: hoá đơn điện tử không liên quan đến đóng ngày) Vướng `CON_THOI_HAN_LUU` của GATE-11 (XF-24, R-09-01-43) · VIBE · BE
- [ ] Chỉ mục của `EInvoice` theo DDL chưa khai ở cấu hình EF (#33 chỉ khai 2): `UX_EInvoice_RelatedInvoiceId_Open`, `UX_EInvoice_HotelId_TemplateNo_SeriesSymbol_InvoiceNumber`, `UX_EInvoice_HotelId_IssueRequestId`, các `IX_` — lượt này KHÔNG sửa cấu hình EF (EXTRA); CSDL vẫn là chốt cuối · FIX · BE
- [ ] Folio công bố khung nhìn đủ cột cho VW-05 / VW-22 / VW-03 / VW-04 (giao dịch Revenue kèm TaxRate / BillType / PostMode / ReferentId, thông tin khách của bill) — #34 đang đọc thẳng repository chỉ đọc (`EInvoiceBillReader`) · VIBE Folio · BE
- [ ] Bảng mới `EInvoiceItem`, `EInvoiceItemSource`, `EInvoiceReservation`, `EInvoiceTaxSummary`, `EInvoiceProviderLog`, `EInvoiceProviderRef`: thêm vào `$want['dbo']` của `scripts/sql/gen-baseline.ps1`, chạy DDL ở `sql-table/` lên CSDL dev, xuất lại baseline (R79) — việc của coder · SQL
- [ ] Hiệu năng `SearchBills`: kiểm DC-16 gọi `IFolioBalanceView.IsOrderCompletedAsync` từng đơn — khoảng ngày rộng nhiều đơn sẽ chậm; cân nhắc khung nhìn đếm theo lô · FIX · BE
- [ ] `_contracts/_plan/menu.md` chưa có dòng cho #34 — script sso-118 đặt «Nghiệp vụ ▸ Thu ngân ▸ Hoá đơn điện tử» [AI-PROPOSED] · SPEC · plan
- [ ] FE: «Ký (N)» gửi tuần tự từng hoá đơn (không có lô ở BE) — cân nhắc tiến trình / huỷ giữa chừng · FE
- [ ] FE: lưới dòng M5 sửa tại chỗ (đang dùng bảng chỉ xem + ô sửa dưới bảng); bộ lọc Đối tác (PartnerId) của M2 / M3 chưa có ô chọn — đang lọc theo tên đối tác (Keyword) · FE
- [ ] FE test hàm thuần (e-invoice.util: signActions / issuedActions / commandFingerprint) — hoãn theo D-32 · FE
- [ ] [review vòng 2 mục 9] CancelIssued (Relation.cs ~166–194): nhà cung cấp đã huỷ mà lần kiểm lại dưới khoá TX-15 chặn ⇒ cục bộ còn Issued. Cần: luồng đối soát (tra cứu thấy Cancelled ⇒ ghi huỷ cục bộ) hoặc cờ lệch hiển thị ở M8 — decisions #29, chờ coder chốt.
- [x] 2026-12-14 (lượt TicketPriceEarlyLate) `PmsModule.cs` và `main.routes.ts` chỉ đổi ở khối phụ phí đến sớm / về muộn; khối của module này không đổi · VIBE · BE+FE
