# Backlog — Folio

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Lượt FE của #31 (M1–M6, M8–M10, M13, M25; route `folio`; `features/shared/request-intent.util.ts` — bài học #22; FE KHÔNG tính tiền để ghi — `FolioMath` chỉ ở BE) · SPEC · FE
- [ ] ĐỢT 2 (A-110): F-08-05 chuyển trang / chuyển Folio · F-08-07 phiếu thanh toán · F-08-09 số dư và kiểm điều kiện + M11 thanh toán thay khách bỏ đi, M12 thanh toán các bill còn dư, M14 huỷ và ghi lại (K18) · SPEC · BE+FE
- [ ] ĐỢT 3: F-08-06 tính tiền phòng hàng loạt, F-08-08 điều chỉnh sau Check-out / đóng ngày + M7 ghi theo số phòng (cần `BatchOperation` / `BatchOperationItem`) · SPEC · BE+FE
- [ ] EV-05 (RoomPlan #29, trừ kho #38) và EV-06 (huỷ trả kho): phát ĐỒNG BỘ trong cùng giao dịch khi có bên nhận; EV-26 (lô) khi có hộp sự kiện lõi (A-55) · VIBE · BE
- [ ] Bán sản phẩm bật kho: nối trừ kho khi làm #38 Stock (đợt 1 KHÔNG trừ kho — DEV CHỐT 3) · VIBE · BE
- [ ] Kiểm hoá đơn MOD-09 (`BILL_TRONG_HOA_DON` / `GIAO_DICH_TRONG_HOA_DON`) khi có #34; kiểm phân bổ phiếu thu công nợ khi có #32; kiểm đóng ngày NA khi có #24 đợt 2 · VIBE · BE
- [ ] `TransactionCashReader` (Shift #26): giữ nguyên — #31 chỉ GHI đúng cột; nếu khối «Sửa sổ» của ca cần thêm trường thì sửa ở #26, không ở đây · VIBE · BE
- [ ] Điều chỉnh một phần nhiều giao dịch theo % / số tiền cho dịch vụ `BillType` 1 (đợt 1 chỉ `BillType` 0 — decisions #14) · SPEC · BE
- [ ] Làm tròn số ÂM của thuế phí: đang nửa ra xa số 0 (đối xứng); chờ kế toán thuế OQ-M08-001 · SPEC · BE
- [ ] Kiểm khoá TX-05 / TX-07 (`TransactionRepository.Locks.cs`) và thứ tự khoá trên SQL Server thật (test BE dùng khoá giả ghi thứ tự) · FIX · BE
- [ ] Đơn nhiều phòng-đơn: GetFolio tự làm mới 5 giây quét MỌI giao dịch của đơn (SumByBillAsync đọc ba cột hẹp + FillTotalsAsync) — cân nhắc GROUP BY ở CSDL SQL Server khi có số đo · FIX · BE
- [ ] G4: liệt kê mã giao dịch vướng GATE-07 ở thông điệp huỷ (hiện nối theo giao dịch); G5: số bill có thông tin khách ở bảng bill · SPEC · BE
- [ ] (a) FillTotalsAsync / SearchBills / SumByBillAsync nhóm trong bộ nhớ (đọc ba cột hẹp của cả đơn) — đã ghi ở dòng «Đơn nhiều phòng-đơn» phía trên; giữ · FIX · BE
- [ ] (b) Giảm MaxPage (R-08-10-6) không khoá với PostService đang chạy: một giao dịch commit đúng lúc có thể nằm ở trang vừa vượt — xác suất thấp, GĐ 6 xác nhận có cần khoá hay không · SPEC · BE
- [ ] (c) Số CÒN LẠI theo sản phẩm (và theo giao dịch) chưa có trong API cho hộp Điều chỉnh một phần (M6) — FE chỉ biết số gốc; thêm vào GetTransaction hoặc endpoint riêng · VIBE · BE+FE
- [ ] (d) FE hộp đền bù so «Số tiền» với số dư, còn BE so |Total| (gồm thuế phí khi dịch vụ không IsNET) ⇒ lệch hiển thị; chốt khi làm lượt sửa FE (dịch vụ COMPENSATION bắt buộc IsNET nên thường khớp) · SPEC · FE
- [ ] (e) Màn chọn đơn (mục menu «Folio», route folio) dùng Reservation/Index để tìm đơn: cần cấp kèm quyền Reservation/Index cho vai trò thu ngân hoặc endpoint tìm đơn riêng ở Folio · SPEC · BE+FE
- [ ] (f) RowVersion trên Transaction (R49) chưa có — chống ghi đè đồng thời đang bù bằng khoá hàng độc quyền (giao dịch gốc, FolioPageInfo, FolioSetting); thêm cột khi có migration · LÕI · BE

