# Yêu cầu sửa LÕI — phát sinh khi review toàn bộ danh mục PMS ngày 2026-12-03 (A-145)

Phiên PMS không ghi lõi. Các mục dưới đây cần sửa ở `e:\CongViec\0.Core`.

## 1. Hộp Nhập Excel không theo dõi đổi khách sạn (FE platform) — ưu tiên cao

- Chỗ: `src/Core/FE/platform/ui/base/base-main-module.component.ts:658-665` (`openImportDialog`). Lõi chỉ hỏi lại `writeRefused(opened)`, mà `writeStamp()` chỉ theo `scopeView`.
- Hậu quả: module không khai `scopeView` (đa số danh mục PMS) thì hộp Nhập không biết khách sạn đã đổi. Kịch bản: mở Nhập Excel ở khách sạn A, bấm «Kiểm tra» (thử trên A), đổi vai trò sang khách sạn B (tab khác), bấm «Nhập». Máy chủ suy khách sạn từ vai trò nên các dòng được ghi vào B.
- Phạm vi: 28 nút `importBtn` trong PMS (vd zone.component.ts:146, complaint-category.component.ts:133).
- Đề nghị: `writeStamp()` gồm cả `roleContext.currentDepartment`. Khi lượt khác thì hộp Nhập không gửi lệnh nhập thật và báo `<ns>.hotelChanged`, hoặc báo câu chung của lõi. Khi lõi sửa xong, PMS không cần vá từng module.

## 2. Gate UL22 bỏ sót hộp đặt ở `form/…-form.component.html` (_bmad probe)

- Chỗ: `_bmad/tests/probes/fe-layout-lint.mjs:261`. UL22 chỉ nhận hộp có đường dẫn `edit/` hoặc `-edit.`, hoặc hộp có `[deleteApi]`.
- Hậu quả: `einvoice-provider/form/einvoice-provider-form.component.html:107` đặt `[hideSaveNew]="true"` mà gate không bắt.
- Đề nghị: nhận diện thêm hộp có `[saveApi]` kèm `roleEdit` trên `g-dialog-footer`.

## Ghi chú (không cần sửa lõi)

- `BatchActionExecutor` bọc PerRow của lô không Atomic ở RepeatableRead, không phải Serializable. PMS tự bọc Serializable trong PerRow khi cần đọc lại cha hoặc đếm con (A-142(8), A-143(5), A-145). Nên ghi rõ điều này trong tài liệu lõi.

## 3. `ct-field type="select-api"` không chuyển `placeholder` / `filteredOptions` (FE platform) — A-146
- Hậu quả: ô chọn có tìm trong form hiện «Tất cả» (placeholder của ô lọc) và mở ra TRỐNG vì `ct-select-for-api` chỉ gọi API khi gõ ≥ 2 ký tự; PMS phải dùng thẳng `ct-select-for-api` + `[filteredOptions]`.
- Đề nghị: ct-field chuyển hai input này; cân nhắc tuỳ chọn «nạp danh sách ban đầu với key rỗng» ngay trong ct-select-for-api.

## 4. `ct-field` không chuyển `disabledField`; `ct-choice-group` không khoá được từng nút — A-146
- PMS dùng thẳng ct-select-for-storage để hiện mục «(Ngừng)» bị khoá; nút «Theo giờ» chưa cấu hình phải trả về bằng mã.

## 5. Doc `ImportCell.Value` (`PTCore.Domain/Core/ImportContracts.cs:74-76`) ghi «ô ngày = DateTime» — A-146
- Đo bằng tệp xlsx thật: EPPlus trả số sê-ri double cho ô ngày (chữ hiển thị là ngày). Sửa doc hoặc tự đổi sang DateTime.

## 6. `.g-sidebar` không được miễn margin đáy của nhóm như `.g-grid-2` (theme) — A-146
- Nhóm `section.g-fg` đặt trong `.g-sidebar` nhận margin 40 px «nhóm không đứng cuối» ⇒ khoảng trắng thừa dưới bảng trong hộp. PMS tạm thêm `g-mb-0`. Đề nghị lõi miễn như `.g-grid-2`.

## 7. `g-simple-table` chưa có `[rowTone]` và dòng mở rộng — A-146
- Tô nền cả dòng phải khai `cellTone` cho từng cột; ô nhập phụ của một dòng (giá tay) phải đặt dưới bảng.

## 8. Nút icon trong khe tiêu đề nhóm làm đội chiều cao (FE platform) — A-146
- `g-button size="sm"` (cỡ nhỏ nhất) cao 30px, dòng tiêu đề nhóm `g-h6` ~21px ⇒ hàng tiêu đề có nút ⟳ cao hơn tiêu đề nhóm bên cạnh, hai cột lệch (hộp Tạo đơn PMS).
- PMS tạm dùng lớp app `.pms-title-action { margin-block: calc(var(--g-space-1) * -1); }` (FE/src/styles.scss).
- Đề nghị lõi: cỡ `xs` cho g-button icon, hoặc luật `.g-fg-title__aside g-button` / `h3 > .g-cluster g-button` không đội dòng.

## 9. Bộ chọn số «−  n  +» (stepper) cho ô số trong form / bảng (FE platform) — A-146 — LÕI ĐÃ CÓ 2026-12-03 (`ct-stepper`, lưới `.g-pair`); PMS đã dùng ở hộp Tạo đơn
- Dùng cho: Số phòng / Số người ở bảng chọn phòng của hộp Tạo đơn đặt phòng (Reservation, canvas dev duyệt 2026-12-03); tái dùng cho mọi bảng nhập số lượng (Folio, Kho, Housekeeping).
- Lõi hiện có: `ct-numberbox` (ô số Material, ↑/↓ của trình duyệt) — không có nút −/+, trong ô bảng hẹp vẫn cao 32 px và cần ≥ 6rem.
- API đề nghị: `<ct-stepper [options]="…">` hoặc `<ct-field type="stepper">` — ControlValueAccessor; `[min]` (mặc định 0), `[max]` (null = không trần; nút + khoá, ↑ dừng ở trần), gõ thẳng được (chỉ chữ số, ô rỗng ⇒ min), ↑/↓ / PageUp / PageDown bước một, `[decLabel]` / `[incLabel]` (aria-label + tooltip), `[size]` sm|md, `role="spinbutton"` + `aria-valuenow/min/max`; hai nút = `g-button iconOnly` remove / add.
- PMS: đã chuyển Số phòng / Số người sang `ct-stepper` (size sm) và hàng thời gian lưu trú sang `.g-pair`.
- Bổ sung cho bố cục khối (cùng lượt): chưa có lưới «ô | chip | ô» (`1fr auto 1fr`) cho cặp ngày Nhận → Trả có chip «n đêm» ở giữa — PMS ghép bằng `.g-row` + `.g-col` + `.g-badge`.

## 15. QUY TRÌNH THIẾT KẾ UI form nghiệp vụ (_bmad prompts) — ƯU TIÊN CAO
Sự cố (PMS #28, form Tạo đơn, 2026-12-03): dev nhờ thiết kế lại 3 lần, kết quả gần như nhau, phải tự yêu cầu đổi vị trí ô 5–6 lần. Bản vẽ trên Claude Design (canvas) chia khối tốt hơn hẳn. Lõi KHÔNG khoá bố cục (có .g-card.g-fg, .g-sidebar, .g-grid-2…) — lỗi ở QUY TRÌNH:
(a) thiết kế bằng wireframe ASCII + screens.yaml ⇒ tư duy «hàng ô», dev không thấy hình thật để duyệt; (b) pt-ui / prompt giao «không phát minh control mới, map vào catalog» ⇒ thiếu control là lùi về bố cục an toàn; (c) agent không nhìn màn đã dựng, dev thành người chụp ảnh; (d) điều phối chuyển từng nhận xét riêng lẻ ⇒ mỗi lượt chỉ vá điểm được nêu.
Đề nghị sửa:
1. `_bmad/custom/prompts/ui-design.prompt.md` + `.claude/agents/pt-ui.md`:
   - Thứ tự tư duy BẮT BUỘC: việc người dùng → phân KHỐI (box) + cột + thứ tự mắt đọc + ô luôn thấy → rồi mới map control lõi.
   - Đầu ra phải NHÌN ĐƯỢC: canvas Claude Design (hoặc HTML dựng bằng CSS / lớp lõi) cho dev duyệt — ASCII chỉ là phụ lục.
   - Hỏi dev TRƯỚC khi vẽ (một lượt): ô quan trọng nhất, thứ tự nhập theo thói quen, khối nào luôn hiện, ảnh phần mềm cũ (`legacy/*.png`).
   - Mục bắt buộc «Yêu cầu UI của dev (tích luỹ)»: mọi nhận xét qua các vòng, mỗi dòng có trạng thái; bản mới tự kiểm TOÀN BỘ danh sách.
   - Đổi câu «không phát minh control mới» thành «control lõi trước; thiếu ⇒ control gần nhất + đề xuất lõi; KHÔNG vì thiếu control mà làm nghèo bố cục».
2. `gen-module.prompt.md` bước 1b: form nghiệp vụ phức tạp (nhiều khối / có bảng dòng / ≥ 15 ô) KHÔNG hoãn ui-design mặc định — dev duyệt bản nhìn được trước khi sinh FE; FE dựng sát bản duyệt (chia khối, cột, thứ tự).
3. `fe-ui-snap.md` + `vibe.prompt.md`: sau mỗi lượt đổi giao diện agent PHẢI chụp và so với bản duyệt + danh sách Yêu cầu UI trước khi báo dev; thiếu tài khoản ⇒ hỏi ở bước đầu phiên.
4. Điều phối (`vibe` / gen-module): dev chê bố cục ⇒ cập nhật danh sách Yêu cầu UI rồi quay lại bước thiết kế (vẽ lại khối), KHÔNG vá từng điểm trên bản cũ.

## 11. Cỡ icon chú thích trong ô nhập không có token (theme) — A-146
- `.mat-mdc-form-field .ct-label-help` (icon (?) cạnh nhãn, `labelTooltip`) đặt cứng 14px, opacity 0.65 (_custom.scss:7754); icon suffix trong ô 18–20px kèm `!important` (_custom.scss:4803, 4885). Khi dùng icon + tooltip THAY ghi chú dưới ô (để không đội chiều cao hàng), icon 14px mờ khó thấy — dev yêu cầu to hơn.
- **SỬA ĐỀ NGHỊ (dev 2026-12-03: «icon và label lệch — sửa trong _custom core luôn»).** Gốc lệch: icon đặt cỡ px cố định (lõi 14px, PMS từng ghi đè 16px) trong khi chữ nhãn thu nhỏ khi nổi lên viền ô (~12px) ⇒ icon lệch / to hơn dòng chữ. Thay khối `.mat-mdc-form-field .ct-label-help` ở `src/Core/FE/platform/theme/styles/_custom.scss` (~dòng 7754) bằng:
  ```scss
  // Icon (?) cạnh nhãn: cỡ theo CHỮ NHÃN (em) — tự co theo nhãn nổi / nhãn trong ô, căn giữa dòng chữ.
  .mat-mdc-form-field .ct-label-help {
    font-size: 1.15em; width: 1.15em; height: 1.15em; line-height: 1;
    vertical-align: -0.2em; margin-left: 0.25em; opacity: 0.85; cursor: help;
  }
  ```
  Kiểm trên doc-v3: ô có nhãn nổi, ô đang focus, ô chọn, ô tiền. PMS đang tạm ghi đè Y HỆT trong `hms-pms/FE/src/styles.scss` — lõi sửa xong thì PMS xoá khối tạm.
- (Tuỳ chọn) token `--g-field-help-icon-size` thay cho 1.15em nếu muốn chỉnh theo theme.

## 10. `ct-field` chưa chuyển `labelTooltip` cho `type="time"` / `"date"` / `"datetime"`; `ct-date-range` chưa có `labelTooltip` (FE platform) — A-146
- Dùng cho: chú thích ngắn «Từ ngày hệ thống dd/MM/yyyy» cạnh nhãn ô Khoảng ngày / Giờ nhận của hộp Tạo đơn (dev 2026-12-03: ghi chú ngắn = icon + tooltip, không dòng dưới ô).
- PMS hôm nay: khai `[labelTooltip]` trên `ct-field type="date"` Ngày nhận (dev chọn) — CHƯA HIỆN vì ct-field chưa chuyển xuống ct-date; sẽ hiện ngay khi lõi chuyển.
- Đề nghị: ct-field chuyển `[labelTooltip]` xuống ct-time / ct-date / ct-datetime (các control đã có mat-label); ct-date-range thêm input `labelTooltip`.

## 12. `ct-stepper` bề rộng ô số phụ thuộc `max` / giá trị ⇒ cột bảng nhảy; chip giữa `.g-pair` co giãn theo chữ (FE platform) — A-146
- Chỗ: `ui/forms/ct-stepper/ct-stepper.logic.ts:175` `stepperWidthDigits` — có `max` thì theo số chữ số của `max`, không `max` thì theo GIÁ TRỊ đang có (tối thiểu 2). Trong bảng, mỗi dòng một trần (tồn + giới hạn đặt vượt) hoặc không trần ⇒ ô các dòng khác bề rộng, gõ thêm chữ số ⇒ ô nở ra.
- PMS hôm nay: truyền `[max]` = trần CHUNG của cột (Số phòng = CF-10; Số người = sức chứa lớn nhất × CF-10, tối thiểu 99) và tự kẹp trần riêng của dòng bằng mã.
- Đề nghị: input `[digits]` (bề rộng cố định theo số chữ số) hoặc `[fill]` (ô số giãn hết ô chứa) để bề rộng không đổi theo giá trị / trần.
- `.g-pair`: cột giữa `auto` ⇒ chip «1 đêm →» / «12 đêm →» đổi bề rộng làm hai ô hai bên nhảy. PMS tạm thêm lớp app `.pms-pair-chip { min-inline-size: calc(var(--g-space-8) * 2.5) }` (styles.scss). Đề nghị lõi: biến `--g-pair-mid-min` hoặc lớp `.g-pair__mid` có bề rộng tối thiểu.

## 13. Cảnh báo / chú thích trong ô chưa nhận câu tự đặt; ct-field không chiếu affix (FE platform) — A-146
- Lõi có cơ chế cảnh báo TRONG Ô (`.input-warn` + `.ct-field-warning` + tooltip vàng — `ct-textbox` `warningKey`) nhưng chỉ cho cảnh báo của `kind` (idNumber / kindMode warn); màn không truyền được câu cảnh báo riêng (vd «Số điện thoại có n chữ số…», câu R-06-02-20).
- `ct-field` không có ng-content ⇒ không chiếu được `matIconSuffix` cho ô chọn / ngày / giờ; `labelTooltip` không chuyển cho type date / time / datetime (mục 10).
- PMS (dev chốt cuối 2026-12-03): KHÔNG đặt icon tạm trong ô (icon trong ô làm vỡ ô ngày) — cảnh báo dùng box `g-note--warn` cuối khối, ghi chú dùng `labelTooltip`. Mục này giờ chỉ còn là ĐỀ NGHỊ (không chặn PMS): ct-* nhận câu cảnh báo tự đặt cho cơ chế `.ct-field-warning` (viền vàng + tooltip) khi màn cần cảnh báo gắn đúng ô.
- Đề nghị: input `[warning]` (câu đã dịch / khoá) cho ct-* dùng chung cơ chế `.ct-field-warning`; input `[hint]` + `[hintTone]` (info / warn) vẽ icon «!» trong ô + tooltip; ct-field chuyển các input này cho mọi type.

## 14. Icon của `labelTooltip` đặt cứng `help_outline` (FE platform) — A-146
- Chỗ: mọi template ct-* (`grep ct-label-help`): `<mat-icon class="ct-label-help">help_outline</mat-icon>`.
- Dev muốn ghi chú ngắn MỘT loại dạng «!» / info (hộp Tạo đơn đặt phòng, 2026-12-03).
- Đề nghị: input `labelTooltipIcon` (mặc định `help_outline`) hoặc đổi mặc định sang `info`; kèm mục 10 (labelTooltip cho type date / time / datetime) để ô ngày / giờ cùng một loại.
