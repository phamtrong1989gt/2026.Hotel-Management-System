# Backlog — Declaration

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [→] Nối bên nhận EV-03 (`ReservationRoomCheckedInEvent`), EV-19 (`ReservationGuestChangedEvent`), EV-29 (`CustomerIdentityChangedEvent`), EV-04/08/20/25/27/28 qua… ⟶ chờ lõi: nhóm 1 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] F-07-06 phần còn thiếu (bên nhận EV-24 / EV-30 và cổng GATE-11 đã có: `StayDeclarationPersonalDataHandler.cs`, `DeclarationCustomerGateCheck.cs`): tác vụ nền K50 (R-07-06-20) · dọn ngay hồ sơ Đã khai báo quá CF-25 (R-07-06-5) · xoá tệp tạm của lô (R-07-06-8) · làm mới phòng-đơn sau EV-30 (R-07-06-13) · `CON_TRONG_THOI_HAN_LUU` của lô (R-07-06-18) · VIBE · BE.
- [x] GATE-06 «sửa ngày hệ thống» (R-07-01-47, 48): ĐÃ NỐI 2026-12-01 (A-138 (1), lượt sửa #24 đợt 3) — tệp MỚI `Application/DeclarationSetDateCheck.cs` đăng ký GATE-06 (`NightAuditGate.Reopen`), chỉ chạy khi `Operation = SetDate` (Mở lại ngày ⇒ đạt), vướng Chặn `KHAI_BAO_CO_DU_LIEU` nhóm theo đơn (decisions #10 sửa lại).
- [ ] VW-15 công bố cho MOD-15 (R-07-01-46) khi #46…#48 cần · VIBE · BE.
- [x] Tác vụ nền xoá file hết hạn mỗi 5 phút (R-07-02-16) ở Worker H4; hiện làm lười khi mở lưới lô / tải file (decisions #11) · VIBE · BE. ⟶ ĐÓNG 2026-12-27 (A-238): `DeclarationFileSweeper` (BackgroundService) xoá tệp hết hạn.
- [ ] Khoá con «RequestId#số lô» cho lệnh xuất nhiều lô (R-07-02-21; decisions #13) · VIBE · BE.
- [→] Khối đầu tệp Excel F-07-07 (tên / địa chỉ / MST khách sạn, tiêu đề, người lập, chữ ký — R-07-07-28): `IExportService.ExportRowsAsync` của lõi chỉ đổ bảng; cần mẫu… ⟶ chờ lõi: nhóm 4 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] FE lượt 2: tab M1…M16 + hộp; UI/UX màn phức tạp HOÃN (DEV CHỐT 7) · VIBE · FE. — đóng 2026-12-13: đợt gộp màn (decisions #22) thay cả bộ tab / màn cũ.
- [ ] Mở rộng `CK_StayDeclaration_ErrorCode` thêm `KY_TU_KHONG_HOP_LE` (script `/migrate`, mode sql) rồi đổi `ErrorCode` của hồ sơ có ký tự không hợp lệ XML (hiện ghi LOI_TAO_FILE + Detail KY_TU_KHONG_HOP_LE — decisions #17) · SPEC · sql/BE.
- [ ] NA-05 / NA-31: ≤ 200 dòng chi tiết nhóm theo đơn (R-07-04-22, 25) khi khuôn `NightAuditIssue` có dòng chi tiết con (GAP lõi PMS #24) · VIBE · BE.
- [ ] FE M16: bỏ cờ `logViewNext` / `LogView` (máy chủ tự ghi nhật ký khi PageIndex ≤ 1 — A-130 mục 3) · VIBE · FE.
- [ ] (UI/UX đợt 4, 2026-12-09) Chưa mở thật để chụp trên dev: hộp Xác nhận / Báo lỗi / Khai báo lại và hộp xác nhận xuất — chỉ có test nối dây; màn M16 đã chụp sau khi đổi sang lưới 4 cột · UI · FE. (2026-12-13: hộp xác nhận xuất đã chụp; hộp Xác nhận / Báo lỗi / Khai báo lại chưa, vì dev chưa có lô xuất nào.)
- [ ] (UI/UX đợt 4, 2026-12-09) `guestListRange` / `guestListFilterError` ở `declaration.util.ts` còn nhánh kiểu «day» nhưng UI không còn dùng (luôn gọi với 'range'); dọn khi có lượt sửa util · VIBE · FE.
- [ ] (2026-12-10, từ rà Reservation #130) `DeclarationService.GuestList.cs` có `NaturalKey` private TRÙNG `ReservationListRooms.NaturalKey` (public): cho Declaration gọi hàm public rồi bỏ bản riêng, để hai màn không sắp mã phòng khác nhau · BE.

## Đợt gộp màn 2026-12-13 (decisions #22) — phát hiện rà soát, sửa cùng lượt áp bản mẫu

- [x] (chặn) Ô lọc Thời gian «Tất cả» gửi rỗng ⇒ máy chủ hiểu là Quá hạn (`DeclarationService.Read.cs` SearchOverdue `?? 0`). — đã sửa 2026-12-13: trang Nhắc quá hạn đã bỏ, màn gộp dùng `overdueOnly`; `SearchOverdue` giữ nguyên, không còn nơi nào ở FE gọi.
- [x] (chặn) Lưới xuất bấm sắp không có tác dụng (`ExportableFilter` đặt `SortBy = null`). — đã sửa 2026-12-13.
- [x] «Xác nhận / Báo lỗi / Khai báo lại» không xét trạng thái dòng chọn ⇒ bị loại hàng loạt với câu báo sai; đếm và bật lệnh theo dòng hợp lệ, DTO thêm cờ CanExport / CanConfirm / CanRetry / CanRedeclare. — đã sửa 2026-12-13.
- [x] «Xuất tất cả» gom cả hồ sơ Đã xuất chưa xác nhận ⇒ dễ nộp trùng; mặc định chỉ Sẵn sàng, `DeclarationExportCommand` thêm Status / DeadlineState / ExportId. — đã sửa 2026-12-13 (decisions #23).
- [x] `SearchPaged` + `Count` thêm lọc DeadlineState và sắp theo hạn (để gộp Nhắc quá hạn). — đã sửa 2026-12-13.
- [x] Ngày mặc định bị tính là bộ lọc ⇒ lần đầu mở thiếu nút «Làm mới dữ liệu». — đã sửa 2026-12-13.
- [x] «Xoá bộ lọc» ở Quá hạn làm mất deadlineState. — đã sửa 2026-12-13.
- [x] Hộp kết quả xuất chỉ hiện mã hồ sơ cho dòng bị loại (cần tên khách). — đã sửa 2026-12-13.
- [x] Đồng bộ tài khoản cùng khách sạn làm mất bộ lọc / kết quả / dòng chọn ở các trang (hộp đã sửa, trang chưa). — đã sửa 2026-12-13.
- [x] Ô giờ vẫn đỏ «Quá hạn» ở hồ sơ được miễn (`DeclarationService.cs:311`). — đã sửa 2026-12-13.
- [x] Hộp chi tiết hiện mã lỗi kỹ thuật (CONG_TU_CHOI, LOI_TAO_FILE, KHONG_DOC_DUOC_GIAY_TO). — đã sửa 2026-12-13.
- [x] Ô Quốc tịch của danh sách công an có hai mục «Tất cả». — đã sửa 2026-12-13.
- [ ] «Làm mới» 31 ngày nạp lại quốc tịch / cấu hình mỗi đơn (suy từ mã, chưa đo).
- [→] LÕI: vào trang bằng liên kết có tham số thì thiếu pageSize, bấm «trang sau» về trang 1 (`base-main-module.component.ts:824, 946` — suy từ mã, chưa chạy). ⟶ chờ lõi: nhóm 15 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] Ba endpoint `SearchExportable` / `SearchProcessing` / `SearchOverdue` không còn nơi gọi ở FE (BE, quyền và test giữ nguyên); dev chốt có gỡ không · VIBE · BE.
- [ ] Ba chip của hộp «Dữ liệu cá nhân» lấy số bằng 3 lần gọi `SearchPersonalData` pageSize 1 (chưa có endpoint Count) · VIBE · BE.
- [x] Màn gộp và ba hộp danh sách CHƯA mở thật trên trình duyệt (không chạy dev server): bố cục, ghim cột, bản in danh sách công an (kiểu in ở `FE/src/styles.scss`), chuyển hướng route cũ · VIBE · FE. — đóng 2026-12-13: đã chụp màn thật (màn chính, ba hộp, bản xem trước in, hai đường dẫn cũ); còn in ra giấy — xem mục rà soát lần 2.
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. · FIX · FE

## Rà soát độc lập lần 2 (2026-12-13) — 0 chặn · 2 lớn · 6 nhỏ; bốn chỗ đặc tả lệch đã sửa
- [x] **[LỚN — nên sửa trước khi đóng]** «Xuất tất cả» có thể xuất trùng khi hai người cùng thao tác (trái decisions #23, R-07-02-19): điều kiện chỉ lấy Sẵn sàng chỉ kiểm ở `EligibleForExportAsync`; `OpenBatchAsync` (DeclarationService.Export.cs) vẫn nhận cả Đã xuất, không khoá hàng, không đọc lại. Suy từ mã, chưa tái hiện. Hướng: khoá + đọc lại từng hàng như Process.cs, chọn-tất-cả chỉ nhận Sẵn sàng, hàng rớt vào Excluded, không tạo lô rỗng; thêm test nhánh «đã xuất trong lúc chờ» · VIBE · BE. — đã sửa 2026-12-13: khoá + đọc lại từng hồ sơ, loại hồ sơ đã đổi, không tạo lô rỗng; 5 ca test (trượt trên mã cũ).
- [x] **[CHỜ DEV CHỐT]** F-07-07 ghi bộ lọc trạng thái có «Quá hạn» (R-07-07-15), mã không có (có từ trước đợt gộp). Đề xuất: bỏ khỏi đặc tả vì màn chính đã có nút «Quá hạn» · SPEC hoặc BE + FE. — dev chốt bỏ khỏi đặc tả (decisions #26).
- [x] Bộ lọc Số phòng của danh sách công an chặn ở 20 ký tự (DeclarationGuestListCommand, DECLARATION_ROOM_CODE_MAX) trong khi mã phòng tới 50 và đặc tả ghi 50 · VIBE · BE + FE. — đã sửa 2026-12-13: 50 ký tự (BE + FE).
- [x] Ba hộp kết quả (xuất, xử lý, làm mới) không đóng khi đổi khách sạn như sáu hộp còn lại (lessons #14, A-145) · VIBE · FE. — đã sửa 2026-12-13.
- [ ] Chạy tay trên màn thật: Xuất file → tải ở «Lô đã xuất» → Xác nhận → Báo lỗi → Khai báo lại; in thử danh sách công an nhiều trang (khoá cuộn của hộp chưa đặt lại khi in) · dev.

## Review UX độc lập 2026-12-24 (cụm E, chỉ FE) — việc CHƯA làm
- [ ] «Quá hạn 75 giờ 12 phút» ⇒ «3 ngày 3 giờ» (+ tooltip giờ phút đủ) và sắp xếp được theo cột Hạn — dev chốt KHÔNG làm đợt này · VIBE · FE (`overdueParts`, `declaration.util.ts`)
- [ ] Nhóm «Phiên bản» trong chi tiết hồ sơ (phiên bản nội dung đã xuất / hiện tại) — KHÔNG làm đợt này · VIBE · FE
- [ ] **CÂU HỎI cho dev:** tệp khai báo «Định dạng chạy thử» (XML mặc định, decisions #2) đã nộp được lên cổng chưa, hay chỉ để thử? Trả lời xong mới đổi chữ cảnh báo ở hộp xác nhận xuất · SPEC · dev
- [ ] «Xuất tất cả» chỉ lấy họ tên / mã đặt phòng của các dòng ĐANG HIỆN trên lưới (trang hiện tại); hồ sơ ngoài trang hiện «—». Muốn đủ: BE trả họ tên + mã đặt phòng trong `DeclarationRowResultDTO` (nhưng DEV CHỐT 4 cấm họ tên vào nhật ký — chỉ trả cho người gọi, không ghi) · VIBE · BE+FE
- [x] (2026-12-24, dev «sửa theo mặc định», decisions #29) Dải cảnh báo của màn chính (`.dcs__warn`) chỉ giữ chỗ tới khi thẻ đếm về (`countsSettled`); về rồi không có cảnh báo thì thu lại · FE
- [x] (2026-12-24, decisions #29, R12-E) Hộp «Kết quả xuất»: thêm câu đọc được cho 5 mã lý do `ERR-BUSY` · `BATCH_FAILED` · `READ_FAILED` · `NOT_ELIGIBLE` · `FAILED` · FE
- [x] Nhãn dựng bằng `translate.instant` không dựng lại khi đổi ngôn ngữ — không làm vì app cố định tiếng Việt · FE ⟶ ĐÓNG 2026-12-27 (A-238): A-237 (14): PMS chỉ chạy tiếng Việt, chưa làm nút đổi ngôn ngữ. Khi nào mở nút đó thì xem mục «dựng lại nhãn» ở sổ Reservation.
- [ ] (2026-12-24, A-226 «Đầu trang dùng chung») Bản in «Danh sách khách lưu trú» (F-07-07) in thẳng KHÔNG qua vị trí in nên CHƯA nhận «Đầu trang dùng chung» của lõi (đầu trang đã đủ trường + đúng quy tắc tiêu đề công ty 1 / 2): khai mẫu `danh-sach-khach-luu-tru` (A4 NGANG, `Editable`, dữ liệu mẫu dựng bằng chính `PmsReportDocuments.GuestList`; chứa dữ liệu cá nhân thì mẫu chỉ dùng dữ liệu bịa) + vị trí in ở `PmsReportPrintSlots` rồi đổi `DeclarationController.PrintGuestListPdf` sang `printer.RenderAsync(slotCode, …)` · VIBE · BE (cần dev chốt tên mẫu / vị trí)
- [x] (2026-12-25, review độc lập mục G-1, decisions #31, R-07-01-53 / R-07-07-36) Khách đã gỡ khỏi phòng-đơn TRƯỚC khi phòng nhận phòng không còn được lập hồ sơ, không vào tệp xuất và không vào Danh sách khách lưu trú giao công an; hồ sơ đã lỡ lập (chưa Đã khai báo) hết hiệu lực ở lần Làm mới kế tiếp · FIX · BE
- [ ] (2026-12-25, từ G-1, CHỜ DEV — đụng module Đặt phòng + thêm cột) Nhận biết «khách gỡ trước khi nhận phòng» hiện là SUY LUẬN từ giờ vào / giờ rời / giờ lập dòng / giờ nhận thực tế (decisions #31), cố ý thận trọng nên còn GIỮ NHẦM người không đến khi: lễ tân nhập giờ nhận thực tế lùi về trước giờ gỡ khách (gỡ 15:05, nhập giờ nhận 14:30); tự nhập giờ rời lúc gỡ; thao tác khi ngày hệ thống trễ so với đồng hồ. Đề xuất làm cho chính xác: thêm cột đánh dấu trên dòng khách trong phòng, đặt khi gỡ khách lúc phòng-đơn còn Booked (và lúc Check-in cho mọi dòng đã có giờ rời), Khai báo chỉ đọc cột đó. ĐÃ THẤY TRÊN API THẬT 2026-12-25 (KS01, ngày hệ thống 24/12, đồng hồ 25/12 — trễ 1 ngày): đơn thử BK-2026-00009, thêm 2 khách, gỡ 1 khách lúc còn Booked, nhận phòng, «Làm mới» ⇒ khách bị gỡ VẪN có hồ sơ và VẪN vào Danh sách khách (giờ lập dòng là giờ đồng hồ 25/12, giờ nhận thực là 24/12 ⇒ luật giữ lại). Tức là chừng nào ngày hệ thống còn trễ đồng hồ thì R-07-01-53 / R-07-07-36 không có tác dụng — trường hợp này thường gặp (sau nửa đêm chưa Đóng ngày), nên cột đánh dấu là việc cần làm sớm. THỬ LẠI cùng ngày sau khi Đóng ngày 24/12 (ngày hệ thống = đồng hồ): đơn BK-2026-00010 (nhận muộn giờ) và BK-2026-00011 (nhận SỚM) ⇒ khách gỡ lúc còn Booked KHÔNG có hồ sơ, KHÔNG vào danh sách; khách rời sau khi đã nhận phòng vẫn được giữ — luật chạy đúng khi không trễ ngày · VIBE · BE + SQL
- [ ] (2026-12-25, từ G-1) Hồ sơ ĐÃ KHAI BÁO của một người chưa từng lưu trú (đã nộp công an trước bản sửa) hiện GIỮ NGUYÊN theo R-07-01-49. Có cần tự đánh «Cần huỷ khai báo» để lễ tân biết phải báo huỷ với công an không? · chờ dev
- [ ] (2026-12-25) CSDL đang chạy: hồ sơ đã lỡ lập cho khách gỡ trước khi nhận phòng chỉ hết hiệu lực khi bấm «Làm mới dữ liệu» cho khoảng ngày có phòng-đơn đó (chưa có bên nhận sự kiện — xem mục EV-19 ở đầu sổ) · ghi chú vận hành
- [x] (2026-12-29, từ A-249) NA-31 chỉ thấy phòng ĐANG Ở chưa có hồ sơ nào, nên bỏ sót hai cảnh: thêm khách vào phòng đã có hồ sơ của người khác, và khách đã trả phòng mà chưa ai «Làm mới dữ liệu». Nhãn «Hôm nay» của đơn đã thấy cả hai (R-06-01-30 (11)). Có mở rộng NA-31 (mức cảnh báo) cho khớp không · VIBE · BE. ⟶ ĐÓNG 2026-12-29: dev chọn mở rộng (decisions #35, A-250).
- [ ] (2026-12-29, soát độc lập NA-31) Nút «Làm mới» của dòng báo phòng còn thiếu hồ sơ lấy khoảng ngày theo số đếm lúc nạp màn: màn để mở lâu mà có người thêm khách vào phòng nhận sớm hơn mốc đó thì lần bấm đầu chưa phủ phòng ấy, bấm lần nữa mới hết. Sửa: đọc lại thẻ đếm ngay trước khi làm mới · VIBE · FE (đang có thay đổi chưa commit của #34 ở cùng tệp).
