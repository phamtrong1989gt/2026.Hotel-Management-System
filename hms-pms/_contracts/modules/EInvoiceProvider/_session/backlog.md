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
- [x] UI/UX đợt 5 (2026-12-09): hộp nhà cung cấp — bắt buộc trước, «Tuỳ chọn khác» khi Sửa; sửa nhãn hai công tắc; Lưu thiết lập không khoá theo lỗi ô — decisions #38.
- [x] Review 2026-12-15 «Ánh xạ mức thuế» (dev chốt sửa hết 2026-12-15): trang cuộn dọc ở 1366×768 vì lưới cao cố định 700px (`isAutoHeightTable = false`, thiếu `fitContent`) · FIX · FE
- [x] Review 2026-12-15: hai nút tải lại (đầu trang và đầu cột hành động) — bỏ nút đầu trang (F-09-05 M1 còn ghi «Tải lại») · VIBE · FE+spec
- [x] Review 2026-12-15: mã kỹ thuật trên màn (`Percent8`, `KCT_KhongChiuThue`, `KKKNT_KhongKeKhai`) ở lưới, ô chọn, cảnh báo 0% — dùng tên đọc được; đổi R-09-05-23 / UI-09-05-7 · VIBE · FE+spec
- [x] Review 2026-12-15: ô «Loại thuế suất» cho chọn cả loại sai cặp (mức 5/8/10 chỉ có 1 loại đúng ⇒ Sửa không đổi được gì) — lọc theo mức, tự chọn khi 1 loại, chặn mức ngoài 0/5/8/10 ngay ở ô; đổi UI-09-05-6 (cần dev chốt) · VIBE · FE+spec
- [x] Review 2026-12-15: bảng «chưa ánh xạ» viết `<table>` tay, lệch kiểu lưới, cột hành động giãn, số giao dịch không phân cách nghìn — dùng `g-simple-table` · VIBE · FE
- [x] Review 2026-12-15: câu `PAIR_MISMATCH` lặp chữ («Loại thuế suất Thuế suất 10% …») — `EInvoiceTaxRateRules.PairMismatch` + 4 ca test · FIX · BE
- [x] Review 2026-12-15 (nhỏ): Sửa không đổi gì vẫn báo «Đã đổi loại thuế suất»; thẻ «chưa ánh xạ» hiện sau khi nạp làm lưới bị đẩy xuống · VIBE · FE
- [x] Review 2026-12-15 (nhỏ): ô «Mức thuế» khoá khi Sửa trông như nhập được — theme lõi cố ý tô ô khoá giống ô sửa được; hộp Sửa nay hiện chữ chỉ đọc (ct-info) thay ô khoá (dev chốt sửa 2026-12-15, decisions #42) · VIBE · FE+spec
- [x] UI M2 (decisions #43): dev xem bản mẫu `features/sample/einvoice-provider-form` rồi «chốt UI»; sau đó `/vibe` chuyển `parts/` + khối HTML sang `form/`, xoá thư mục mẫu và dòng ở `sample.routes.ts`, đồng bộ screens.yaml M2 / F-09-04 (UI-09-04-13…16) / ui-debt · VIBE · FE+spec — XONG 2026-12-15
- [x] Phát hiện khi vẽ bản mẫu M2 (2026-12-15): hộp THẬT Thêm để trống «Hiệu lực từ» dù UI-09-04-6 ghi điền sẵn giờ hiện tại — nghi `nowMinute()` trả dạng có dấu cách, ô ngày giờ của lõi chỉ đọc ISO có «T» (bản mẫu dùng «T» thì hiện); chưa kiểm giá trị gửi đi · FIX · FE — XONG 2026-12-15
- [x] Phát hiện khi vẽ bản mẫu M2 (2026-12-15): hộp THẬT nạp hỏng — `[loading]="state !== 'ready'"` ở chân hộp phủ vòng quay lên khung lỗi, mờ nút «Thử lại» · FIX · FE — XONG 2026-12-15
- [x] Phát hiện khi vẽ bản mẫu M2 (2026-12-15): `usedNote` («Nhà cung cấp, Mẫu số, Ký hiệu và AccountTaxCode không sửa được») thiếu «Hiệu lực từ» dù R-09-04-16 khoá cả ô này (UI-09-04-16) · FIX · FE — XONG 2026-12-15
- [x] /fe-review 2026-12-15 «Ánh xạ mức thuế» (dev chốt sửa 2026-12-15, decisions #44): cột «Loại thuế suất» dùng `.g-badge` vẽ tay ⇒ `cellPill` xám + icon; chữ ghi chú / tên loại của hộp Sửa không đổi theo ngôn ngữ khi hộp đang mở ⇒ dựng lại · VIBE · FE
- [x] UI M5/M6 (decisions #45): dev xem bản mẫu rồi «chốt UI, dựng hộp khả năng thật đi»; `/vibe` chuyển gom nhóm vào `einvoice-provider.util.ts`, hộp `capability/` dùng `ct-info`, xoá thư mục mẫu + dòng ở `sample.routes.ts` + khối i18n `sample`, đồng bộ screens.yaml M5 / F-09-04 M6 (UI-09-04-9, -17…19) / ui-debt · VIBE · FE+spec — XONG 2026-12-15
- [ ] Dev xem hộp thật «Xem khả năng» (và hộp Thêm / Sửa cấu hình) rồi «đóng nợ giao diện» ⇒ ui-debt `trang_thai: da-tra`, `tra_ngay`, thêm 1 dòng D-xx ở `_contracts/_plan/MODULES.md`; chạy `/fe-review` cho hai hộp trước khi commit · VIBE · FE+spec
- [x] /fe-review 2026-12-15 hop «Xem kha nang» (M5/M6) + hop cau hinh (M2): hop kha nang dung translate.instant mot lan o constructor ⇒ doi ngon ngu luc hop dang mo thi chu nhom + cau «khong co» khong doi (cung loi fe-review hop Sua anh xa muc thue, decisions #44) · FIX · FE — XONG 2026-12-15 (onLangChange + takeUntilDestroyed, test noi day + dot bien)
- [x] /fe-review 2026-12-15 (2 WARN hop cau hinh M2): (1) dai `g-note--error` dau than hop them chu thich `<!-- NOFIELD-OK: ... -->`; (2) `app-einvoice-provider-credentials` doi `Eager` ⇒ `OnPush` (cha luon dung `rows` bang mang MOI, signal input; test noi day canh ca hai + dot bien; chup man that: chon FAST bang khoa dung lai 7 dong, probe-form XANH) · FIX · FE — XONG 2026-12-15
- [x] Hop cau hinh (M2): nhan cot «Muc» cua bang «Tai khoan va khoa» (apiUsername / apiSecret) va ten «Thu» / «That» cua o Moi truong dung translate.instant mot lan ⇒ doi ngon ngu luc hop dang mo thi khong doi (dev «sua luon nhan cot Muc doi theo ngon ngu di») · FIX · FE — XONG 2026-12-15 (buildEnvironmentChoices + onLangChanged: dung lai tên mục + rebuildOptions, khong goi API, giu gia tri dang go; test noi day + dot bien 3/3 do; /fe-review PASS 2026-12-15, chay lai test 94/94 + ngc xanh) — DONG CA
