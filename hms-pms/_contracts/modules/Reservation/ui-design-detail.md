# UI/UX — Reservation · Hộp CHI TIẾT ĐƠN ĐẶT PHÒNG (`ReservationDialog`, F-06-01 M2)

> Tệp gồm hai bản: **v2 — 2026-12-04** (ngay dưới — đề xuất mới, CHỜ DEV DUYỆT) và **v1 — 2026-12-03** (phía dưới, giữ làm LỊCH SỬ). Mục **0b của v1** là danh sách yêu cầu UI tích luỹ DUY NHẤT của hộp (dùng chung cho cả hai bản; dòng mới DT-25). Chạy lại: sửa tại chỗ mục v2, không nhân bản.

## v2 — 2026-12-04 · thiết kế lại theo ảnh màn THẬT (đề xuất `pt-ui`; DEV CHỐT 2026-12-04 — decisions #108, ĐÃ ÁP — kết quả ở v2.11)

> **Yêu cầu:** dev 2026-12-04 «màn view chi tiết đơn … chụp ảnh rồi thiết kế lại UI UX tốt hơn» (DT-25) + tiêu chí chung đã chốt «giải pháp dùng cái sẵn có, không vẽ chức năng phức tạp, người dùng cuối càng đơn giản càng tốt» (decisions #105).
> **Phạm vi:** CHỈ trình bày. GIỮ nghiệp vụ, tên trường, API, quyền, cấu trúc hộp (`dialog-fullscreen` không footer, 4 tab, bảng điều khiển phòng, chế độ Sửa giá, mọi hộp con). Mặc định **BE KHÔNG đổi** — mọi số đã có trong GetById / GetRoomCounts / GetMoneySummary / SearchPayments / GetHistory.
> **Nguồn đã nhìn (v2):** 4 ảnh màn THẬT 1920×1080, đơn BK-2026-00005 (4 phòng-đơn Family chưa xếp, 4 đêm, chưa có tiền) — `.local/ui-snap/20261204-2246/manage-quan-tri-2038-reservation-1920-click1.jpg` (Phòng & giá) · `20261204-2247/…-click2.jpg` (Thanh toán) · `20261204-2249/…-click2.jpg` (Thông tin đơn) · `20261204-2248/…-click2.jpg` (Lịch sử). Ảnh doc-v3 (FE PMS dev `https://localhost:4900`, rộng 1366) ở `E:\CongViec\0.Core\.local\ui-snap\`: `20261204-2252/doc-v3-cards-1366-focus.png` (`.g-stat-tile` + `.g-kpi`), `20261204-2253/doc-v3-data-1366-focus.png` + `20261204-2254/doc-v3-data-1366-click1.png` (hộp mẫu `g-list-toolbar` bảng con), `20261204-2253-2/doc-v3-overlays-1366-focus.png` (khe `[summary-band]`). Mã đọc: `detail/reservation-detail.component.{html,ts}`, `reservation-payments-tab.*`, `reservation-history-tab.*`, `reservation.detail.util.ts`, BE `ReservationDetailService.History.cs:148`; luật `detail-dialog.md` (mục MỚI «Bảng con có hàng công cụ» 2026-12-04), `multi-tab-dialog.md` (khe `[summary-band]`), `list.md` L6, `ux-global.md` U3 · U6 · U11 · U12 · U22; lõi `src/Core/FE/CHANGELOG.md` UNRELEASED 2026-12-03/04 (`g-list-toolbar` không `[host]` + khe `toolbar-actions`; `g-simple-table` `stickyStart` / `stickyEnd` / `stickyHeader` / `stickyFooter` · `headerClass` · `headerTooltip` · `cellSpan`; `g-dialog-header [summary-band]`).

### v2.0 Phê bình ảnh màn thật (trước khi đề xuất)
| # | Tab | Thấy trên ảnh | Vấn đề |
|---|---|---|---|
| A1 | chung | Dải đầu cao ~120 px, 5 ô, mỗi nhãn một icon; ô Tiền = 3 số × (nhãn + ⓘ + số + chú thích) = 12 mẩu chữ / icon | Đọc 3 tầng chữ để lấy 1 số; ba ⓘ; dải ăn chỗ ~2 dòng lưới |
| A2 | chung | Pill «Đã đặt» + dòng «4 đã đặt» | Lặp khi mọi phòng-đơn cùng trạng thái |
| A3 | chung | «16 khách (16 NL, 0 TE, 0 EB)»; nhãn «Lưu trú · Theo ngày» | Số 0 thừa; «Theo ngày» là ca thường |
| A4 | chung | «Số dư Folio 0 · Chưa ghi Folio» trên đơn chưa ở | Không trả lời câu khách hỏi nhiều nhất «còn phải trả bao nhiêu?» dù GetMoneySummary đã có `expectedToCollect` (#89) |
| A5 | Phòng & giá | 8 chip, 4 chip = 0 (Đang ở · Đã trả · Huỷ · Không đến) | Nhiễu; đơn 1 phòng thì cả hàng chip vô ích |
| A6 | Phòng & giá | Khoảng trắng ~600 px giữa cột «T6 04/12» và «Tổng» | Mắt đi rất xa mới đọc được tổng của dòng (hệ quả cách lấp DT-22) |
| A7 | Phòng & giá | Bảng điều khiển: Nhận · Trả · Số đêm · người · Tiền phòng · Số dư Folio | «Tiền phòng» = cột Tổng cùng dòng; số đêm đã thấy trên lưới; khối Khách bị đẩy xuống |
| A8 | Phòng & giá | Chân: «Phòng-đơn: 4 ⓘ» + 3 ô chú giải + phân trang «1 – 4 / 4» | Chữ nội bộ «Phòng-đơn»; chú giải mục không có trên trang; phân trang khi chỉ một trang |
| A9 | Phòng & giá | Hàng công cụ `.rv-top` tự dựng | `detail-dialog.md` (2026-12-04) nay CẤM dựng tay — lõi đã có `g-list-toolbar` không `[host]` (làm theo phiếu của chính PMS) |
| A10 | Thanh toán | 5 thẻ `card-stat` to toàn số 0; câu mô tả dài; 3 lối vào Folio (đầu hộp · cạnh câu mô tả · trạng thái rỗng) | Thẻ lặp ô «Đã thu» của dải đầu; nhiều lối vào cùng một việc |
| A11 | Thông tin đơn | 2 thẻ 18 hàng; 7 hàng lặp dải đầu / tiêu đề; nút «Sửa», «Đổi đối tác» lặp đầu hộp; «Tự chuyển qua FOLIO Main» | Thông tin MỚI chỉ ~8 hàng; thuật ngữ kỹ thuật; công tắc đã bỏ khỏi form Tạo (#105 S4) nên gần như luôn «Không» |
| A12 | Lịch sử | Chip «Tất cả –» «Đổi phòng –» (số chờ «–» vì GetHistory không trả số theo loại) · ô «Phòng» kéo hết bề ngang · giờ «15:4 / 5» · «Hàng loạt: ChangeCheckOutDate» · mỗi mục 3 dòng | Dấu «–» khó hiểu; tên enum thô (`ToDisplayName()` không có `[Display]`); giờ bị bẻ do `.g-meta-list__row > span { overflow-wrap: anywhere }` |
| A13 | Lịch sử | Chỉ có loại Đổi phòng + Hàng loạt (vai trò thiếu `ActivityLogs/Index` ⇒ máy chủ bỏ LOG / PRICE, #90) | Tab gần trống mà không nói vì sao |

### v2.1 Mục tiêu người dùng (lễ tân mở đơn để làm gì — theo tần suất)
1. Làm **bước kế tiếp cho từng phòng**: Xếp phòng → thêm khách → Check-in → (Đổi phòng) → Check-out. ⇒ lưới + bảng điều khiển thấy ngay, một nút chính theo trạng thái (giữ DT-4, DT-18, DT-19).
2. Trả lời khách về **tiền**: tổng tiền phòng, đã cọc / đã trả, còn phải trả. ⇒ 3 số ở dải đầu, đọc trong 1 giây, không mở tab.
3. Xem / **sửa giá từng đêm** (thoả thuận, sau đổi nhóm giá). ⇒ lưới giá + «Sửa giá» (giữ DT-7, DT-8).
4. Tra **lịch sử** khi khiếu nại: ai · lúc nào · làm gì. ⇒ bảng thẳng cột.
5. Xem / sửa **thông tin đơn** (email, nguồn, ghi chú, tạm giữ): hiếm. ⇒ một bảng ngắn, chỉ cái dải đầu chưa có.

`[AI-PROPOSED]` Mẫu chung của phần mềm khách sạn (không viện dẫn sản phẩm): hồ sơ đặt phòng có MỘT dải tóm tắt (khách · ngày ở · tổng · đã trả · còn lại), các tab chỉ chứa cái dải chưa nói; thanh toán là bảng có cột Loại + hàng tổng, lọc theo loại; nhật ký là bảng «thời điểm · người · việc».

### v2.2 Danh sách thay đổi (BE: mặc định KHÔNG ở mọi mục)
| Mã | Hiện tại | Đề xuất | Lý do | Control / lớp lõi (ví dụ doc-v3) | BE |
|---|---|---|---|---|---|
| **V2-1** | Dải đầu = `section.g-card` 5 ô trong thân hộp, icon mỗi nhãn, cao ~120 px | Dải chuyển vào khe **`[summary-band]`** của `g-dialog-header`, lớp `g-card g-card--band` (phẳng, kẻ đáy, lề = lề hộp). **7 ô cùng một khuôn** [nhãn nhỏ muted / giá trị đậm / dòng phụ khi có]: Trạng thái · Đối tác · Người đặt · Lưu trú · Tiền phòng · Đã thu · Số dư Folio (tỉ lệ `0.8 · 1 · 1 · 1.5 · 0.9 · 0.9 · 1fr`). Bỏ icon nhãn. Cao ~68 px. Luôn vẽ đủ ô: tiền «0» rồi điền, mờ khi tải (U22 / L6); lỗi tải tiền ⇒ «—» + chú thích `STAT-NA` («0» khi lỗi = hiểu nhầm không nợ) + nút ⟳ cuối dải | Gọn (+2 dòng lưới thấy được), một khuôn quét nhanh, dùng khe lõi sẵn có (khe được phép khi thiết kế đã duyệt dải ngang — KH-1 dev duyệt 2026-12-03) | `g-dialog-header [summary-band]` + `.g-card--band` (`dialog-parts/dialog-parts-summary-band`); lưới ô = lớp màn `.rv-band` (chỉ token) | không |
| **V2-2** | Ô Trạng thái: pill + «4 đã đặt» | Pill; dòng đếm CHỈ khi phòng-đơn có ≥ 2 trạng thái («1 đang ở · 3 đã đặt») | Bớt lặp (tinh chỉnh DT-21, vẫn bỏ số 0) | `.g-status` + `RESERVATION_STATUS_PILL`, `roomStatusCounts` | không |
| **V2-3** | «Lưu trú · Theo ngày» / «4 phòng · 16 khách (16 NL, 0 TE, 0 EB)» | Nhãn «Lưu trú» (thuê giờ: giá trị tự nói «14:00 → 17:00 · 3 giờ»); dòng phụ «4 phòng · 16 khách», phần NL / TE / EB chỉ khi có TE hoặc EB > 0 và bỏ phần 0 | Bớt chữ thừa | chữ thường + i18n | không |
| **V2-4** | Một ô «Tiền của đơn» 3 số + 3 ⓘ + 3 chú thích | 3 ô riêng (V2-1). Dòng phụ CHỈ khi có nghĩa: Tiền phòng «đã ghi Folio x» khi x > 0; Đã thu «gồm cọc y» khi y > 0; Số dư Folio giữ màu + câu tình trạng (DT-18 (5)). MỘT ⓘ duy nhất ở nhãn «Số dư Folio» (không phải tổng − đã thu, R-08-01-7). Còn đêm CHƯA ghi Folio ⇒ dòng phụ của Số dư = «Dự kiến còn thu x» (`expectedToCollect`, #89) thay «Chưa ghi Folio» — [UI-06-01-16] | Trả lời ngay «còn phải trả bao nhiêu» bằng số đã có | `.g-num`, tông theo `balanceTone`, `matTooltip` | không (trường đã có) |
| **V2-5** | Hàng công cụ `.rv-top` tự dựng | **`g-list-toolbar` KHÔNG `[host]`** đặt trong `.g-table-wrap` cùng `g-simple-table [framed]="false"`; chip ở `[chips]`; nút «Tìm» (giữ ô nổi `gPopover` — DT-11 «không ô có nhãn nổi trên hàng» ⇒ KHÔNG khai `searchLabel`) + «Sửa giá» ở khe `toolbar-actions`. Chế độ Sửa giá: dải hướng dẫn thay hàng, cùng chỗ, cùng cao (như nay) | Luật `detail-dialog.md` «Bảng con có hàng công cụ»; một đường kẻ (DT-24) do lõi lo | `toolbar/list-toolbar-child` (`/doc-v3/data` §13b) | không |
| **V2-6** | 8 chip cố định | Chỉ chip có số > 0; «Tất cả» và chip ĐANG CHỌN luôn hiện. Đơn ≤ 1 phòng-đơn: không chip, không nút Tìm; hàng không còn nút nào ⇒ không vẽ hàng. Hẹp ⇒ lõi tự gom «+N» | Bớt 4/8 chip ở ảnh; ca khách lẻ 1 phòng (nhiều nhất) gọn hẳn. Lõi chủ ý mờ chứ không ẩn chip 0 ⇒ mục v2.6 + [UI-06-01-17] | màn lọc mảng `roomChips` (`roomChipCount`), không đổi lõi | không |
| **V2-7** | Ít đêm: cột «Tổng» giãn lấp phần dư (DT-22) | Cột **«Loại phòng»** (chữ, đã `ellipsis`) nhận phần dư; «Tổng» giữ 130 px, VẪN sát mép phải (không mảng trắng sau bảng — ý của DT-22) và SÁT cột đêm cuối | Tổng của dòng đọc liền với giá đêm (A6) — [UI-06-01-18] | cột `type` không khai `width` (bảng `fixed` dồn phần dư vào cột không khai); `--rv-grid-w` tính bề rộng tối thiểu của Loại phòng | không |
| **V2-8** | Khối dính tự quản bằng CSS (`nth-child(-n+5)`, `--rv-l1..5`), tô tiêu đề hôm nay sau khi vẽ, dòng thuê giờ «—» từng ô (GAP-1 / 5 / 6) | Thuộc tính lõi MỚI: `[stickyStart]="5" [stickyEnd]="1" stickyHeader stickyFooter` (đo bề rộng lúc chạy, nền đặc, bóng mép); cột hôm nay `headerClass` + `headerTooltip`; dòng thuê giờ `[cellSpan]` | Không đổi hình; bớt mã tự dựng; đóng GAP-1/5/6 | `table/simple-table-sticky`, `table/simple-table-cell-span` | không |
| **V2-9** | «Phòng-đơn: 4 ⓘ» · 3 ô chú giải · phân trang «1 – 4 / 4» | «4 phòng ⓘ» (ⓘ = đơn vị giá); chú giải chỉ mục CÓ trên trang; `mat-paginator` chỉ khi tổng phòng-đơn > 20 (cỡ trang nhỏ nhất) — cùng hàng `g-table-footer`, cao không đổi | Bớt nhiễu; bỏ chữ nội bộ | `g-table-footer` khe `footer-idle` / `footer-paginator` (như nay) | không |
| **V2-10** | Bảng điều khiển «Lưu trú» 5 dòng | 3 dòng: (1) «01/12 14:00 → 05/12 12:00 · 4 đêm» (+ «thực HH:mm» khi đã Check-in); (2) «4 người lớn · không ăn sáng»; (3) «Folio phòng 0 · Mở Folio» (có quyền). Bỏ «Tiền phòng» (= cột Tổng cùng dòng). Câu chưa có khách: «Phòng chưa có khách. Thêm ít nhất một khách để Check-in.» Giữ nút chính / phụ / ⋮ | Khối Khách lên cao; bớt lặp | `ct-info layout="inline"` (thẻ ≤ 8 dòng — `detail-dialog.md`) thay `dl.rv-kv`; `g-meta-list--wrap` cho cảnh báo | không |
| **V2-11** | Thanh toán: 5 thẻ `card-stat` | Bỏ thẻ. Lọc loại bằng **chip CÓ SỐ** trong `g-list-toolbar` (Tất cả · Đặt cọc · Thanh toán · Hoàn tiền · Công nợ đối tác; số = `totalsByKind[].count`, ẩn chip 0 như V2-6). Tổng tiền theo loại = hàng tổng của bảng khi bấm chip («Tổng đặt cọc: x»). «Đã thu ròng» đã có ở dải đầu | Thẻ lặp dải đầu, toàn 0 ở ca thường, tốn ~90 px | `g-list-toolbar` + `g-simple-table [footer]` (`table/simple-table-custom`) | không |
| **V2-12** | 3 lối vào Folio; câu «Chỉ xem — … sổ quỹ chung MAIN»; ô tích «Hiện giao dịch đã huỷ» | Nút «Folio» đầu hộp (luôn) + nút ở TRẠNG THÁI RỖNG (chỉ khi 0 giao dịch); bỏ nút ở hàng công cụ. Câu dài → một dòng dưới bảng «Chỉ xem. Ghi đặt cọc, thanh toán, hoàn tiền ở Folio.» (U6). Liên kết «Folio · trang» trên dòng GIỮ. Ô tích → `g-button size="sm" shape="pill" toggle [pressed]` ở khe `toolbar-actions` (mặc định BẬT như nay) | Một việc một lối | `g-button` toggle | không |
| **V2-13** | Rỗng: 5 thẻ 0 + hàng công cụ + khối rỗng | 0 giao dịch (kể cả đã huỷ) ⇒ CHỈ `g-empty-state` («Chưa có giao dịch thanh toán hay đặt cọc» · «Ghi ở Folio của đơn.» · «Mở Folio» khi có quyền) | Không vẽ hàng toàn 0 | `states/states-lifecycle` | không |
| **V2-14** | Thông tin đơn: 2 thẻ, 18 hàng, 2 nút | MỘT `ct-info layout="table" [bordered]="true" columns="2"`, không thẻ / tiêu đề riêng (U3). Hàng: Email người đặt · Nguồn đặt phòng · Mã đặt phòng trực tuyến · Hình thức thanh toán · Có bữa sáng · Khách đoàn · Tạm giữ phòng · Ghi chú (`g-col-full`). Hàng THEO ĐIỀU KIỆN như form Tạo / Sửa: Tên đặt phòng (khi Khách đoàn — #105 S3) · Giữ phòng đến (khi Tạm giữ — #106 (3)) · «Ghi tiền mặc định vào sổ quỹ chung» (khi bật — thay chữ «Tự chuyển qua FOLIO Main», R-08-02-9). Bỏ hàng đã có ở dải đầu / tiêu đề; bỏ nút «Sửa» (= «Sửa đơn» đầu hộp) và «Đổi đối tác» (= mục ⋮ đầu hộp, #100). Giữ `g-audit-line` | Chỉ cái dải chưa nói; một chỗ cho mỗi thao tác | `ct-info/ct-info-layouts` (cờ chữ Có / Không, ô rỗng «—» — `detail-dialog.md`) | không |
| **V2-15** | Lịch sử: chip «–», ô Phòng kéo hết hàng | Lọc loại = **`ct-choice-group size="sm" [stretch]="false" [hideLabel]="true"`** (nút phân đoạn, KHÔNG số), chỉ loại trong `allowedKinds`, ≤ 1 loại ⇒ không vẽ. Ô «Phòng» cỡ sm (U12), bề rộng theo biến CSS đầu khối style `--rv-w-room` (U11), mục đầu «Mọi phòng». «Nhật ký đầy đủ» phải hàng. Hàng = `.g-cluster` (flex wrap) | Hết dấu «–»; hàng lọc gọn | `ct-radio/ct-choice-icons`; `ct-select-for-storage plain` | không |
| **V2-16** | Dòng thời gian nhóm ngày, 3 dòng / mục (`g-meta-list`) | **Bảng `g-simple-table dense`**: Thời điểm (`cellDateTime`, không xuống dòng) · Phòng («—» khi cấp đơn) · Việc (icon loại có màu + tiêu đề đậm; dòng «Trường: cũ → mới»; «Lý do: …» muted; cột co giãn, chữ xuống dòng — D1c) · Người làm · nút «Xem kết quả lô» (mục Hàng loạt, có quyền). Mới nhất trên cùng; «Tải thêm» dưới bảng như nay | Quét «ai · lúc nào · làm gì» theo cột; ~2,5 lần số mục trên màn — [UI-06-01-19] | `table/simple-table-custom` | không |
| **V2-17** | «Hàng loạt: ChangeCheckOutDate» / «4 dòng; đã xử lý 4, lỗi 0» | «Đổi ngày trả (hàng loạt)» / «4 phòng · xong 4 · lỗi 0»: FE dựng tiêu đề mục BATCH từ khoá i18n SẴN CÓ `reservation.batch.op.*` qua `batchOpOfAction(action)` + `batchTotal / batchProcessed / batchErrors` (đã có trong DTO) | Hết tên enum thô | i18n có sẵn | không (tuỳ chọn sạch hơn: `[Display(Name = …)]` cho `EReservationBatchOperation`) |
| **V2-18** | Thiếu quyền nhật ký ⇒ tab gần trống, không lý do | Máy chủ không trả LOG / PRICE ⇒ một dòng muted dưới hàng lọc: «Thao tác sửa đơn và sửa giá chỉ hiện với quyền Nhật ký hành động.» (không `g-note` to) — [UI-06-01-20] | Người dùng biết vì sao | `g-text--xs g-text--muted` | không |

**Giữ nguyên (không đổi):** nút đầu hộp (Folio · Thêm phòng · ⋮ · «Sửa đơn» chính cuối cụm — D2); 4 tab kiểu folder (DT-2, DT-16); khung lưới sát đáy + «Tổng theo đêm» dính đáy — khoảng trống dưới dòng cuối là CHỦ Ý của DT-10; cột đêm 110 px (DT-12); cuộn tới hôm nay (DT-14); bảng điều khiển 340 px + kế hoạch nút (DT-18, DT-19); chế độ Sửa giá + hộp lưu giá (DT-7, DT-8); nút Tìm mở ô nổi (DT-11); mọi hộp con và validate trên ô (DT-20).

### v2.3 Bố cục sau khi sửa (1920×1080)
**Phần chung (mọi tab):**
```
┌ g-dialog-header (56) ───────────────────────────────────────────────────────────────────────────────────────────┐
│ [hotel] Đơn BK-2026-00005 [Ngày HT: T3 01/12/2026] [★ n khách VIP] [Tạm giữ đến …]   (Folio) (+ Thêm phòng) (⋮) [Sửa đơn] x │
├ [summary-band] .g-card--band (~68) ─────────────────────────────────────────────────────────────────────────────┤
│ Trạng thái    Đối tác       Người đặt       Lưu trú                             Tiền phòng   Đã thu     Số dư Folio (i) │
│ [Đã đặt]      Khách lẻ      fdfsdf          T3 01/12 → T7 05/12/2026 · 4 đêm     22.400.000   0          0               │
│                             0987265582      4 phòng · 16 khách                                          Dự kiến còn thu 22.400.000 │
└──────────────────────────────────────────────────────────────────────────────────────────────────────────────────┘
  [Phòng & giá · 4] [Thanh toán] [Thông tin đơn] [Lịch sử]                         ← g-tabs variant="folder"
```
**Tab Phòng & giá** (`.g-sidebar`: lưới `minmax(0,1fr)` | bảng điều khiển 340):
```
┌ .g-table-wrap ──────────────────────────────────────────────────────────────────────────┐ ┌ bảng điều khiển (340) ────────┐
│ g-list-toolbar: (Tất cả 4) (Đã đặt 4) (Chưa xếp 4) (Chưa có khách 4)       (Tìm) (Sửa giá) │ │ Chưa xếp phòng [Đã đặt]        │
├──┬──────────┬───────────┬───────────────────────────┬──────┬─────────┬────────┬────────┬────────┬───────────┤ │ Family                         │
│☐ │ Phòng    │ Trạng thái│ Loại phòng (nhận phần dư) │ Khách│T3 01/12•│T4 02/12│T5 03/12│T6 04/12│      Tổng │ │ [Xếp phòng] (Sửa phòng) (⋮)    │
│☐ │ Chưa xếp │ [Đã đặt]  │ Family                    │  0/4 │1.400.000│1.400.000│…      │…       │ 5.600.000 │ │ ─ Lưu trú ─                    │
│☐ │ Chưa xếp │ [Đã đặt]  │ Family                    │  0/4 │1.400.000│…        │…      │…       │ 5.600.000 │ │ 01/12 14:00 → 05/12 12:00 · 4 đêm │
│  … (khoảng dưới dòng cuối — DT-10, chủ ý)                                                              │ │ 4 người lớn · không ăn sáng    │
├ Tổng theo đêm (stickyFooter)                        5.600.000 5.600.000 5.600.000 5.600.000  22.400.000 ┤ │ Folio phòng 0 · Mở Folio       │
└ g-table-footer: 4 phòng (i)  [chú giải: chỉ mục có trên trang]          [phân trang chỉ khi > 20] ┘ │ ─ Khách (0) ─         Khách cũ │
   ← stickyStart = 5 cột trái · stickyEnd = «Tổng» · stickyHeader                                    │ (!) Phòng chưa có khách. Thêm… │
                                                                                                     └────────────────────────────────┘
```
**Tab Thanh toán** (có giao dịch / không có giao dịch — ca ảnh hiện tại):
```
┌ .g-table-wrap ───────────────────────────────────────────────────────────────────────────────────────────────┐
│ g-list-toolbar: (Tất cả 3) (Đặt cọc 1) (Thanh toán 2)                                (Hiện giao dịch đã huỷ ✓) │
├─────────┬──────────────┬───────────┬─────────────┬───────────────┬────────┬───────────┬────────────┬──────────┤
│ Ngày HT │ Ghi lúc      │ Loại      │ Phương thức │ Folio · trang │ Mã TC  │   Số tiền │ Người ghi  │ Ghi chú  │
│ 01/12   │ 01/12 09:12  │ [Đặt cọc] │ Tiền mặt    │ MAIN · T1     │ —      │ 2.000.000 │ …          │ …        │
│ 3 dòng · Tổng ròng (bấm chip ⇒ «Tổng đặt cọc»)                                     2.400.000                     │
└──────────────────────────────────────────────────────────────────────────────────────────────────────────────┘
Chỉ xem. Ghi đặt cọc, thanh toán, hoàn tiền ở Folio.                                       (g-text--xs muted)

─ KHÔNG có giao dịch ─  (giữa thân tab, g-empty-state)
                    [payments]
     Chưa có giao dịch thanh toán hay đặt cọc
               Ghi ở Folio của đơn.
                  ( Mở Folio )            ← chỉ khi có quyền Folio/Index và không chỉ xem
```
**Tab Thông tin đơn:**
```
┌ ct-info layout="table" bordered columns=2 ───────────────────────────────────────────────────────────────────┐
│ Email người đặt          │ —                        │ Nguồn đặt phòng          │ —                           │
│ Mã đặt phòng trực tuyến  │ —                        │ Hình thức thanh toán     │ Ghi nợ công ty              │
│ Có bữa sáng              │ Không                    │ Khách đoàn               │ Không                       │
│ Tạm giữ phòng            │ Không                    │ (Giữ phòng đến — chỉ khi tạm giữ)                       │
│ (Tên đặt phòng — chỉ khi khách đoàn)                │ (Ghi tiền mặc định vào sổ quỹ chung — chỉ khi bật)       │
│ Ghi chú                  │ — (cả hàng, g-text-block)                                                          │
└──────────────────────────────────────────────────────────────────────────────────────────────────────────────┘
Tạo 04/12/2026 12:27 · Phạm Văn Trọng · Sửa lần cuối …                                      (g-audit-line)
(Sửa → nút «Sửa đơn» đầu hộp · Đổi đối tác → menu ⋮ đầu hộp)
```
**Tab Lịch sử:**
```
[ Tất cả | Thao tác đơn | Giá | Đổi phòng | Hàng loạt ]  [Phòng: Mọi phòng ▾] (~220)                    (Nhật ký đầy đủ ↗)
Thao tác sửa đơn và sửa giá chỉ hiện với quyền Nhật ký hành động.          ← chỉ khi máy chủ bỏ LOG / PRICE (V2-18)
┌ g-simple-table dense ────────────────────────────────────────────────────────────────────────────────────────┐
│ Thời điểm        │ Phòng │ Việc                                                   │ Người làm       │          │
│ 04/12/2026 15:45 │ —     │ [auto_awesome] Đổi ngày trả (hàng loạt)                │ Phạm Văn Trọng  │ (Xem kết quả lô) │
│                  │       │ 4 phòng · xong 4 · lỗi 0                               │                 │          │
│ 04/12/2026 12:27 │ P.301 │ [price_change] Sửa giá đêm                             │ …               │          │
│                  │       │ Giá đêm 05/12: 1.400.000 → 1.500.000 · Lý do: …        │                 │          │
└──────────────────────────────────────────────────────────────────────────────────────────────────────────────┘
(Tải thêm)
```
**Ước lượng chiều cao:** 1920×1080 ⇒ phần cố định ≈ 56 + 68 + 20 + 48 + 16 + 44 + 40 + 40 + 48 + 36 ≈ 416 px ⇒ thân lưới ≈ 660 px ≈ **14 dòng** (nay ≈ 12) — đơn ≤ 10 phòng-đơn không cuộn gì. 1366×768 ⇒ ≈ 350 px ≈ **7 dòng** (nay ≈ 5–6). Dải 7 ô ở 1366: ô Lưu trú ≈ 280 px đủ «T3 01/12 → T7 05/12/2026 · 4 đêm» một dòng.

### v2.4 BỎ / GỘP — dev duyệt từng dòng
| Mã | Bỏ / gộp | Thay bằng | Có mất thông tin? |
|---|---|---|---|
| B-1 | 5 icon ở nhãn ô dải đầu | nhãn chữ | không |
| B-2 | Dòng «4 đã đặt» khi chỉ MỘT trạng thái | pill đã nói | không |
| B-3 | «(16 NL, 0 TE, 0 EB)» phần số 0; «Theo ngày» trong nhãn Lưu trú | chỉ phần > 0; thuê giờ tự nói | không |
| B-4 | Hai ⓘ (Tiền phòng, Đã thu); chú thích «Đã ghi Folio 0», «trong đó cọc 0» | chú thích chỉ khi > 0; một ⓘ ở Số dư Folio | không |
| B-5 | Chip số 0 (Đang ở · Đã trả · Huỷ · Không đến…); hàng chip + Tìm ở đơn 1 phòng | chip hiện khi > 0 | không (chip hiện lại khi có) |
| B-6 | Dòng «Tiền phòng» và «Số đêm · người» rời ở bảng điều khiển | cột Tổng cùng dòng; số đêm gộp dòng ngày | không |
| B-7 | Phân trang khi ≤ 20 phòng-đơn; mục chú giải không có trên trang | — | không |
| B-8 | 5 thẻ số Thanh toán (Đặt cọc · Thanh toán · Hoàn tiền · Công nợ · Đã thu ròng) | chip loại có SỐ GIAO DỊCH + hàng tổng theo chip + «Đã thu» ở dải đầu | tổng TIỀN của từng loại không còn thấy CÙNG LÚC (bấm chip để xem) — DT-5 đạt một phần |
| B-9 | Nút «Mở Folio để thao tác» ở hàng công cụ Thanh toán; câu «Chỉ xem — … MAIN» dài | nút Folio đầu hộp + nút ở trạng thái rỗng; một dòng ngắn | không |
| B-10 | Thông tin đơn: hàng Mã đặt phòng · Đối tác · Nhóm đối tác · Người đặt · Điện thoại · Trạng thái · Hình thức thuê; thẻ thứ hai; nút «Sửa» và «Đổi đối tác» trong tab; hàng cờ «Tự chuyển qua FOLIO Main = Không» | dải đầu / tiêu đề / nút đầu hộp; hàng sổ quỹ chung chỉ khi bật | không |
| B-11 | Lịch sử: số «–» trên chip; tiêu đề nhóm theo ngày; 3 dòng mỗi mục | `ct-choice-group` không số; cột Thời điểm có ngày | không |
| G-1 | GỘP: ô «Tiền của đơn» (1 ô 3 số) | TÁCH thành 3 ô cùng khuôn với các ô khác | không |
| G-2 | GỘP: tổng theo loại thanh toán + lọc | vào chip lọc + hàng tổng | xem B-8 |

### v2.5 Đối chiếu yêu cầu tích luỹ (mục 0b) — từng dòng
| DT | v2 làm gì | Kết quả (thiết kế) |
|---|---|---|
| DT-1 dải đầu cố định + tab | V2-1…4: dải vào khe `[summary-band]` (vẫn cố định trên tab), đủ mã (tiêu đề), trạng thái, đối tác · nhóm, người đặt, lưu trú, 3 số tiền; nút cấp đơn ở đầu hộp | đạt |
| DT-2 bốn tab, thứ tự | giữ | đạt |
| DT-3 lưới phòng × đêm, cột đầu / tổng, tô ô, phân trang | giữ; V2-7 đổi cột nhận phần dư; V2-9 phân trang khi > 20; #118 (v2.20): mặc định CHỈ cột đêm của ngày hệ thống, nút «Xem tất cả lược đồ giá» ⇄ «Chỉ xem hôm nay» hiện đủ đêm | đạt |
| DT-4 chọn phòng ⇒ khách + thao tác | giữ; V2-10 khách lên cao hơn | đạt |
| DT-5 Thanh toán chỉ xem, PaymentKind 0..3, tổng theo loại, liên kết Folio | V2-11…13 | **đạt một phần** — tổng từng loại xem bằng bấm chip (B-8, dev duyệt) |
| DT-6 Lịch sử gộp 3 nguồn + lọc theo loại | V2-15…18; vẫn sắp theo thời gian | đạt; dạng bảng thay dòng thời gian — UI-06-01-19 |
| DT-7 / DT-8 sửa giá từng đêm, chế độ Sửa giá | không đụng (dải hướng dẫn vẫn thay hàng công cụ); #118 (v2.20): «Sửa giá» CHỈ ở chế độ xem tất cả (lưới ≤ 1 đêm thì luôn có), đang sửa khoá chuyển chế độ | đạt |
| DT-9 hộp full chiều cao bằng flex | dải lên đầu hộp; thân tab vẫn flex | đạt — phải chụp lại |
| DT-10 lưới sát đáy, Tổng theo đêm dính đáy | giữ (bằng `stickyFooter` lõi) | đạt |
| DT-11 hàng công cụ khuôn `g-list-toolbar`, không ô nhãn nổi | V2-5 dùng THẲNG `g-list-toolbar` không `searchLabel` | đạt — đóng GAP lõi cũ |
| DT-12 dính trái / phải, đêm 110 px | V2-8 bằng `stickyStart` / `stickyEnd` lõi; #118 (v2.20): đêm 110 px ở chế độ «tất cả», 150 px (`GRID_TODAY_WIDTH`) ở chế độ «hôm nay» (nhãn dài) | đạt |
| DT-13 ô Phòng một dòng | giữ | đạt |
| DT-14 cuộn tới hôm nay | giữ; V2-8 đổi nguồn bề rộng khối dính; #118 (v2.20): chỉ chế độ «tất cả» mới cuộn tới hôm nay (chế độ «hôm nay» một cột luôn đầu lưới — `todayScrollLeft` tính trên cột đang vẽ) | đạt — chạy lại test 4 ca |
| DT-15 dùng đúng control lõi | V2-5, V2-8, V2-11, V2-15 tăng dùng lõi | đạt |
| DT-16 tab folder | giữ | đạt |
| DT-17 thuộc tính phòng-đơn là cột, khối dính 5 cột | giữ; V2-8 lõi lo phần dính | đạt |
| DT-18 vòng 7 (1)–(8) | giữ (1)(2)(3)(6)(7)(8); (4) tỉ lệ dải → 7 ô (V2-1); (5) câu dưới Số dư → «Dự kiến còn thu» khi còn đêm chưa ghi | (4) (5) chờ dev — UI-06-01-16 |
| DT-19 ẩn «Khách mới» trùng | giữ | đạt |
| DT-20 validate trên ô | không đụng hộp con | đạt |
| DT-21 ô Trạng thái + đếm | V2-2 dòng đếm chỉ khi ≥ 2 trạng thái | đạt (tinh chỉnh — B-2) |
| DT-22 cột Tổng giãn | V2-7: Loại phòng nhận phần dư, Tổng vẫn sát mép phải | **khác chữ của DT-22** — chờ dev UI-06-01-18 |
| DT-23 thanh cuộn ngang mảnh | giữ | đạt — kiểm lại khi đổi sang `stickyStart` lõi |
| DT-24 một đường kẻ dưới chip | V2-5 (`.g-table-wrap` + `[framed]="false"`) | đạt |
| DT-25 thiết kế lại đơn giản theo ảnh thật | toàn bộ v2 | mới — chờ dev xem bản dựng |

### v2.6 Lệch luật lõi / khác thiết kế lõi — CHỜ DEV DUYỆT
| Điểm | Luật / thiết kế lõi | Khuôn mặc định | Đề xuất | Lý do | Ai đề xuất | Trạng thái |
|---|---|---|---|---|---|---|
| V2-6 / V2-11 chip số 0 | KHÔNG phải mã luật U / L / D / E — chú thích thiết kế của `g-status-chips` (`g-status-chips.component.ts:38`: chip 0 mờ 0.75, «không ẩn — ẩn làm hàng đổi chiều dài») | 8 chip, chip 0 mờ | Màn chỉ truyền chip > 0 (+ Tất cả + chip đang chọn) | Bộ chip ở hộp này chỉ đổi sau một lần GHI (lưới nạp lại) nên không nhảy khi đang đọc; ca 1 phòng gọn hẳn | AI | chờ dev (UI-06-01-17) |
| Dải ngang trên tab (KH-1) | `multi-tab-dialog.md` «Cấm dải ngang trên tab» | khung 1·2 | dải ở khe `[summary-band]` | ĐÃ duyệt UI-06-01-10 (2026-12-03); `multi-tab-dialog.md` dòng 25 cho phép khe khi thiết kế đã duyệt | dev | dev duyệt 2026-12-03 — không lệch mới |
| Tab Lịch sử (KH-2) | `detail-dialog.md` D1 | nút đầu hộp | giữ tab | ĐÃ duyệt UI-06-01-10 | dev | dev duyệt 2026-12-03 — không lệch mới |

Ngoài các dòng trên: **không có lệch luật mới**. Tiền lỗi hiện «—» thay «0» có chú thích `STAT-NA` đúng cách U22 cho phép.

### v2.7 Câu hỏi cho dev (không chặn — đã áp mặc định)
| Mã | Câu hỏi | Mặc định đã áp | Phương án khác (hệ quả) |
|---|---|---|---|
| UI-06-01-16 | Dưới «Số dư Folio», khi đơn còn đêm CHƯA ghi Folio: hiện «Dự kiến còn thu x» (`expectedToCollect` sẵn có) thay «Chưa ghi Folio»? | CÓ | Giữ «Chưa ghi Folio» (khách hỏi còn bao nhiêu thì lễ tân tự cộng) |
| UI-06-01-17 | Ẩn chip số 0 (giữ «Tất cả» + chip đang chọn; đơn 1 phòng không chip / không Tìm) ở tab Phòng & giá và Thanh toán? | ẨN | Giữ đủ chip mờ như lõi (8 chip, phần lớn «0») |
| UI-06-01-18 | Ít đêm: phần dư bề ngang cho cột «Loại phòng», «Tổng» 130 px sát cột đêm cuối và vẫn sát mép phải (thay cách lấp của DT-22)? | CÓ | Giữ DT-22 (khoảng trắng lớn giữa đêm cuối và Tổng) |
| UI-06-01-19 | Lịch sử thành BẢNG (Thời điểm · Phòng · Việc · Người làm)? | BẢNG | Giữ dòng thời gian nhóm theo ngày, chỉ sửa giờ / tên / chip |
| UI-06-01-20 | Nhật ký CỦA CHÍNH ĐƠN (thao tác đơn, sửa giá) xem bằng quyền Xem đơn (`Reservation/Detail`) thay `ActivityLogs/Index` (#90)? | GIỮ #90 + dòng giải thích V2-18 (BE không đổi) | Đổi ⇒ BE GetHistory kiểm `Detail` cho LOG / PRICE của đơn (sửa nhỏ) + `/analyst` cập nhật #90 |

### v2.8 Phiếu lõi đề xuất (không chặn — điều phối hỏi dev rồi mới ghi `_pending`)
| Mã | Đề xuất | Vì sao hay | Module dùng lại | Hôm nay làm vòng |
|---|---|---|---|---|
| P-1 | `g-status-chips` / `g-list-toolbar` thêm `[hideZero]` (mặc định tắt): ẩn chip số 0, luôn giữ «Tất cả» + chip đang chọn | Bảng con / hộp chi tiết ít dòng không cần chip 0; mỗi màn khỏi tự lọc | Reservation (phòng, thanh toán), Folio, RoomPlan | màn lọc mảng chip (V2-6) |
| P-2 | `StatusChip` «không số»: `count: undefined` ⇒ không vẽ số (khác `null` = dấu chờ «–») | Chip lọc theo loại khi máy chủ không đếm | Reservation (Lịch sử), nhật ký các module | `ct-choice-group` (V2-15) |
| P-3 | Lớp `.g-band-item` (nhãn nhỏ / giá trị / dòng phụ, tông số) cho khe `[summary-band]` | Ví dụ lõi dùng lớp riêng `.ex-sb__item` ⇒ mỗi màn sẽ tự chép một khuôn ô | Reservation, Folio, Shift | lớp màn `.rv-band__cell` (token) |
| P-4 | `SimpleTableColumn.fill` — cột nhận phần dư khi bảng hẹp hơn khung (các cột khác giữ bề rộng) | Bảng ma trận ít cột không còn mảng trắng / cột số giãn | Reservation, TicketPriceForDay, RoomPlan | màn tự tính `--rv-grid-w` + cột không khai `width` (V2-7) |
GAP-3 (`g-timeline`) của v1 không còn cần nếu dev chọn bảng (UI-06-01-19). GAP-2 (chọn vùng ô sửa được) giữ nguyên.

### v2.9 Việc áp dụng (cho `/vibe` — `pt-ui` KHÔNG tự áp)
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| `FE/…/reservation/detail/reservation-detail.component.html` | V2-1 dải vào `[summary-band]`; V2-5 `.g-table-wrap` + `g-list-toolbar`; V2-8 thuộc tính dính lõi; V2-9 chân lưới; V2-10 bảng điều khiển; V2-14 tab Thông tin đơn | control / lớp ở v2.2 | trung bình — test nối dây DOM (lessons #3) phải viết lại |
| `…/detail/reservation-detail.component.ts` | getter 7 ô dải + dòng phụ có điều kiện (`expectedToCollect`); lọc chip; bỏ CSS dính tự quản (`nth-child`, `--rv-l*`); `todayScrollLeft` đọc bề rộng khối dính của lõi; `buildStayInfo` 3 dòng; `buildInfo` theo V2-14; cột `type` không khai `width` (V2-7) | signal / getter như nay | DT-14: chạy lại `reservation-time-window.test.mjs` 4 ca |
| `…/reservation/reservation.detail.util.ts` | hàm thuần mới: `visibleChips(chips, isActive, total)` · `statusLineShown` · `guestBreakdown` · `moneySubLine` · `historyTitle(item)` | test node + đột biến | thấp |
| `…/detail/reservation-payments-tab.component.{html,ts}` | V2-11…13 | `g-list-toolbar` + `g-simple-table [footer]` theo chip | thấp |
| `…/detail/reservation-history-tab.component.{html,ts}` | V2-15…18 | `ct-choice-group`, `g-simple-table`, tiêu đề BATCH từ i18n | thấp |
| i18n vi / en (`features/main/reservation/i18n/*.json` + `node scripts/i18n-build.mjs`) | khoá mới: nhãn / dòng phụ dải (7 ô), «Dự kiến còn thu», «Ghi tiền mặc định vào sổ quỹ chung», cột Lịch sử, câu V2-18, câu ngắn Thanh toán, «n phòng» | — | thấp |
| `scripts/tests/*` | cập nhật test DOM + test hàm mới | — | — |
| BE | KHÔNG (tuỳ chọn: `[Display]` cho `EReservationBatchOperation`; nếu dev đổi UI-06-01-20 ⇒ kiểm quyền GetHistory) | — | — |
| `screens.yaml` | không đổi `nodes` / `uses` (cùng endpoint); mô tả bố cục do `/analyst` nếu cần | — | — |

### v2.10 Tự kiểm
- **Luật đã đối chiếu:** `detail-dialog.md` — fullscreen không footer ✓; D2 menu ⋮ + «Sửa» chính ✓; «Bảng con có hàng công cụ» ✓ (V2-5); `ct-info` table bordered cho tab chỉ đọc ✓ (V2-14); không `g-note` dải ngang ✓ (V2-18 chữ muted); D1c cột nội dung co giãn ✓ (V2-16). `multi-tab-dialog.md` — khe `[summary-band]` chỉ khi thiết kế đã duyệt ✓ (KH-1); 4 tab ✓; U3 không tiêu đề lặp nhãn tab ✓. `list.md` L6 / `ux-global` U22 — ô tiền luôn vẽ «0» rồi điền ✓, lỗi «—» có `STAT-NA` ✓; dải `card-stat` bỏ hẳn (không còn luật áp). U6 một chỗ gợi ý ✓; U11 / U12 ô Phòng gọn cỡ sm ✓; L10 / L11 cột hành động không khai bề rộng, số canh phải bằng `align` ✓.
- **Ví dụ doc-v3 tồn tại (`ls`):** `dialog-parts/dialog-parts-summary-band`, `toolbar/list-toolbar-child`, `table/simple-table-sticky`, `table/simple-table-cell-span`, `table/simple-table-custom`, `ct-radio/ct-choice-icons`, `ct-info/ct-info-layouts`, `states/states-lifecycle`, `layout/layout-split`, `tabs/tabs-folder`, `cards/cards-stat-tile` (đã xem, KHÔNG dùng — dải số bỏ).
- **Chưa nhìn:** bản dựng v2 (chưa có mã); ảnh 1366 của màn thật; trạng thái đơn đang ở / có tiền / có Sửa giá (ảnh chỉ có đơn chưa xếp, chưa tiền; nút «Sửa giá» không hiện — có lẽ vai trò chưa được cấp `EditRoomPrice`, script SSO-121 chưa chạy).
- **Giữ chỗ:** đã grep tệp này tìm chỗ giữ chỗ khuôn (hai ngoặc nhọn, đô-la + ngoặc nhọn, ngoặc vuông kép) và đường dẫn mất dấu `\` — 0 chỗ.


### v2.11 Kết quả áp dụng (`/vibe` 2026-12-04, decisions #108)
Trạng thái từng mục (✓ = đúng thiết kế · ≈ = lệch nhỏ, lý do bên phải). 5 câu v2.7 áp đúng mặc định.
| Mã | KQ | Ghi chú lệch / cách làm |
|---|---|---|
| V2-1 | ✓ | khe `[summary-band]`, `g-card g-card--band`, 7 ô; khuôn ô = lớp màn `.rv-band__cell` (chờ P-3); nạp lần đầu = khung xương cùng khe |
| V2-2 · V2-3 | ✓ | `statusLineShown` · `guestParts` |
| V2-4 | ✓ | «Dự kiến còn thu x» (UI-06-01-16); MỘT ⓘ; lỗi «—» `STAT-NA` + ⟳ `retryMoney` |
| V2-5 | ✓ | `.g-table-wrap` > `g-list-toolbar` (không [host]) + bảng `[framed]=false`; khung thêm `box-sizing: border-box` (khi dải Sửa giá thay hàng công cụ) |
| V2-6 | ✓ | lọc ở màn `visibleChips` / `roomToolbarPlan` (UI-06-01-17; chờ P-1); không `::ng-deep` mới |
| V2-7 | ≈ | «Loại phòng» nhận phần dư bằng biến `--rv-type-w` do màn ĐO khung (`typeColumnWidth`, ResizeObserver) — bảng `fixed` của lõi không dồn phần dư vào cột không khai `width` như dự kiến; chờ P-4 |
| V2-8 | ✓ | `[stickyStart]="5" [stickyEnd]="1" stickyHeader stickyFooter [cellSpan]`; hôm nay `headerClass` + `headerTooltip`; DT-14 tự cuộn theo khối dính THẬT (`todayScrollLeft(…, block)`), 4 ca test chạy lại |
| V2-9 | ≈ | chân «Phòng: 4 ⓘ» — `g-table-footer` chỉ có khuôn «Nhãn: n» (không «4 phòng»); chú giải theo trang; phân trang khi > 20. **Dev CHẤP NHẬN «Phòng: 4» 2026-12-05 (#109 mục 7) — không sửa mã, CHỜ LÕI** (phiếu do điều phối) |
| V2-10 | ≈ | `ct-info layout="inline"` 3 dòng có NHÃN NGẮN «Ngày / Người / Folio» (ct-info bắt buộc nhãn; phác thảo không nhãn); «Folio» bấm được = `click` của ct-info; câu chưa có khách lấy ở FE cho phòng Đã đặt |
| V2-11 · V2-12 · V2-13 | ✓ | chip có số (ẩn 0) + `g-button toggle [pressed]`; hàng tổng theo chip; MỘT dòng chỉ xem; rỗng thật ⇒ chỉ `g-empty-state` + «Mở Folio» |
| V2-14 | ✓ → thay | MỘT `ct-info` bảng 2 cột; hàng theo điều kiện (#105 S3, #106, R-08-02-9); bỏ nút Sửa / Đổi đối tác — **thay bằng tab đầy đủ #109 mục 11 (v2.12)** |
| V2-15 | ≈ | `ct-choice-group` (chờ P-2); ô Phòng: `ct-select-for-storage plain` KHÔNG vẽ `placeholderOptionSelect` ⇒ «Mọi phòng» (0) đưa vào `dataSource`; hàng lọc chừa đệm trên để nhãn nổi không bị `.rv-scroll` cắt |
| V2-16 | ≈ | bảng dense 5 cột (thêm cột nút «Xem kết quả lô» không nhãn); khung tự bọc `.g-table-wrap` border-box (`.g-table-wrap` lõi content-box tràn 2px ⇒ thanh cuộn ngang — phiếu) |
| V2-17 · V2-18 | ✓ | tiêu đề lô từ `reservation.batch.op.*`; dòng muted khi vai trò thiếu LOG / PRICE (UI-06-01-20 GIỮ #90) |
| Thanh cuộn mảnh | ≈ | `scrollbar-color` di truyền (CSS khung `.rv-grid`); `scrollbar-width` KHÔNG di truyền ⇒ màn đặt `style.scrollbarWidth = 'thin'` lên `.g-simple-table__scroll` (phiếu lõi) |

Ảnh chụp kiểm (1920, đơn BK-2026-00005): `.local/ui-snap/v108-rooms-2/…-click1.jpg` · `v108-pay-1/…-click2.jpg` · `v108-info-1/…-click2.jpg` · `v108-hist-2/…-click2.jpg` (chụp lại sau khi sửa nhãn nổi «Phòng», «Mọi phòng», thanh cuộn ngang thừa — `v108-hist-1` là bản trước sửa). Chưa nhìn: đơn đang ở / có tiền / chế độ Sửa giá / khung 1366.

### v2.12 — đợt #109 (`/vibe` 2026-12-05 — dev CHỐT 11 mục theo mặc định sau review lần 4; decisions #109)
| Mục | KQ | Đã làm / lệch |
|---|---|---|
| 1 W1 | ✓ | `unbindGrid` đặt lại `typePx` (cùng `fillerPx`) ⇒ host mới (Tìm 0 dòng → Xoá lọc; lỗi → Thử lại) ghi lại `--rv-type-w` |
| 2 W2 | ✓ | ô Người đặt ở dải: dòng phụ CHỈ SĐT (`ordererBandSub`); ẩn danh ⇒ không SĐT / email |
| 3 W3 | ≈ | screens.yaml khớp mã (nodes tab Thông tin đơn theo mục 11; chú thích Thanh toán / Lịch sử theo v2). Bỏ `maxColumns: 31` + «Tuần trước / Tuần sau» — screens-check CHECK 46 BẮT BUỘC `maxColumns` 1..100 khi khai `matrix` ⇒ bỏ luôn khoá `matrix:`, mô tả cột đêm chuyển vào chú thích [AI-PROPOSED] (GAP khung: chưa khai được ma trận cuộn ngang không trần) |
| 4 W4 | ✓ | Sơ đồ phòng mở Chi tiết đơn `dialog-fullscreen` (RoomPlan #12); test room-plan-wiring canh fullscreen + Tạo đơn 2xl |
| 5 W5 | ✓ | BE — UndoCheckOut + xem trước: một `businessNow` cho khoảng sẽ chiếm + quét Tồn |
| 6 | ✓ | tự cuộn «hôm nay» CHỈ mở hộp / đổi trang / đổi lọc (`autoScrollToday` theo lý do nạp `GridLoadCause`); sau thao tác ghi / «Tải lại» chỉ đo lại, GIỮ vị trí cuộn; DT-14 khi mở hộp giữ (host mới ⇒ `scrollPending`) |
| 7 | — | chân «Phòng: 4» CHẤP NHẬN, chờ lõi (V2-9 ở v2.11) |
| 8 | ✓ | GIỮ hai lối «Mở Folio» ở bảng điều khiển; test canh `case 'folio'` (gác + mở) + liên kết dòng tab Thanh toán; chú thích `folio-dot2-wiring` kể đủ 4 lối |
| 9 | ✓ | khoá `reservation.label.{room, roomRef, user, page}` thay `P.` / `#id` / `T<trang>` (hộp chi tiết, Lịch sử, Thanh toán); ⓘ Số dư + ⓘ đơn vị giá: `tabindex="0" role="button"` + aria-label + Enter / bấm bật tooltip (khuôn doc-v3 config-card-two-tier); Lịch sử không vẽ nhóm nút trước phản hồi đầu (`kindsKnown`); dòng giải thích V2-18 `g-mt-2 g-mb-2` (lớp lõi); `bindGrid` ngắt observer cũ; test BE B1 `reads == 1`, B2 `date → availability`. CÒN (backlog «N-còn»): `P.` cứng ở `reservation-price-save` / satellite util (ngoài phạm vi) |
| 10 | — | phiếu lõi: điều phối |
| 11 | ✓ / ≈ | tab Thông tin đơn: MỘT `ct-info` bảng 2 cột có viền, BA nhóm = hàng tiêu đề nhóm của ct-info (`header` — doc-v3 ct-info-sections, không ::ng-deep): **Đơn đặt phòng** (Mã │ Trạng thái pill sẵn có `cellPill(RESERVATION_STATUS_PILL)` · Nhóm đối tác │ Đối tác · Nguồn │ Mã OTA · Hình thức thuê │ Hình thức thanh toán · Ngày giờ đến │ Ngày giờ đi · Số phòng │ Số khách (GetRoomCounts = số dải đầu) · Bữa sáng │ Khách đoàn · [đoàn] Tên đặt phòng │ Màu đoàn · Tạm giữ │ [tạm giữ] Giữ phòng đến («· Quá hạn» warn) · [bật] sổ quỹ chung) · **Người đặt** (Họ tên │ Điện thoại · Email; ẩn danh ⇒ MỘT dòng «Đã ẩn danh») · **Theo dõi** (Ngày tạo │ Người tạo · Sửa lần cuối │ Người sửa; chưa sửa «—») + Ghi chú hết hàng cuối; bỏ g-audit-line. Lệch [AI-PROPOSED]: Màu đoàn hiện MÃ MÀU (lõi chưa có ô hiện màu chỉ đọc — chỉ `g-color-swatches` nhập); dòng lẻ cuối nhóm trải hết hàng (bảng viền không chừa lỗ); nhãn autoMoveToMain GIỮ «Ghi tiền mặc định vào sổ quỹ chung» (#108, R-08-02-9) — danh sách #109 gọi «Tự chuyển sang Folio chính», hỏi dev; dòng Mã đặt phòng cao theo pill Trạng thái cùng hàng (chữ hơi lệch trên — ô pill của lõi) |

Ảnh chụp kiểm (1920, đơn BK-2026-00005, vai trò KHÔNG có quyền Nhật ký hành động ⇒ thấy dòng V2-18): tab Thông tin đơn `.local/ui-snap/v109-info-2/…-click2.jpg` ·tab Lịch sử + Phòng & giá `.local/ui-snap/v109-hist-1/…-click2.jpg` / `…-click1.jpg`. Chưa nhìn: đơn khách đoàn / tạm giữ quá hạn / ẩn danh / đã sửa (hàng theo điều kiện chỉ canh bằng test hàm thuần), khung 1366.
### v2.13 — đợt #110 phần C (`/vibe` 2026-12-05 — sửa sau review lần 5, dev CHỐT theo mặc định; decisions #110)
| Mục | KQ | Đã làm / lệch |
|---|---|---|
| C1 (blocker ui-snap §1b) | ✓ | lưới danh sách: Nhóm đối tác / Đối tác bị cắt «…» KHÔNG tooltip ⇒ ô `@case` riêng `span.g-stack.g-min-w-0 > span.g-text--truncate [attr.title]` (lớp lõi, cùng khuôn ô Người đặt). GIỮ bề rộng 130 / 100 px (nới làm vỡ test ngân sách bề rộng lưới 1618 px). ui-snap danh sách mã 0, 3 chữ cắt đều có tooltip, không «LẶP LẠI» |
| C2 | ✓ | tab Thông tin đơn: `ordererAnonymized` ⇒ ẩn dòng «Tên đặt phòng» (`infoLines`); BE che `BookingName` theo EV-24 ⇒ backlog (không sửa lượt này) |
| C3 | ✓ | test BE đồng hồ nhảy cho `GetUndoPrecheck` (Check-out): một mốc giờ nghiệp vụ, không HET_PHONG oan, `reads == 1` |
| C4 | ✓ | `g-mono` → `g-text--mono`; bỏ nhánh chết `withCounts` (`loadRooms`); fixture test 109 (updatedUser 9 + object tên, updatedDate null); screens.yaml chú thích vì sao không khai `matrix` (screen-layout-standard §3.6 / gate C46) + `isHoldOverdue` gộp vào giá trị `holdUntil`; chú thích util dùng nhãn «Ghi tiền mặc định vào sổ quỹ chung»; Lịch sử đặt `kindsKnown = false` TRƯỚC `load(false)`; ⓘ Số dư / đơn vị giá `matTooltipClass="g-tooltip--multiline"`; «P.» / «#id» ở price-save + `satellite.util` ⇒ khoá `reservation.label.room` / `roomRef` |

Ảnh chụp kiểm (1920): danh sách `.local/ui-snap/20261205-0717/manage-quan-tri-2038-reservation-1920.jpg` · tab Thông tin đơn (đơn đoàn BK-2026-00004) `.local/ui-snap/20261205-0722/manage-quan-tri-2038-reservation-1920-click2.jpg`.


### v2.14 — dải đầu + cột Số dư Folio #111 (`/vibe` 2026-12-05 — dev CHỐT; decisions #111)
Dev: «UI UX lại nội dung, trạng thái thêm ngày lập vào, thêm cột tổng tiền dịch vụ»; «thanh top cách ngắt không bằng nhau, nhìn không thuận mắt» (ảnh BK-2026-00004: dòng phụ Đối tác bị cắt, «Dự kiến còn thu» tràn mép phải, vạch ngăn so le vì ô rộng theo nội dung). THAY V2-1 (7 ô tỉ lệ 0.8 · 1 · 1 · 1.5 · 0.9 · 0.9 · 1fr).

| Mục | KQ | Đã làm / lệch |
|---|---|---|
| Bố cục | ✓ | `.rv-band` lưới 8 × `minmax(0, 1fr)` ⇒ 8 ô RỘNG BẰNG NHAU, vạch ngăn đều, lề trong `--g-space-4` hai bên vạch (ô đầu / cuối sát lề dải — thẳng biểu tượng tiêu đề). Mỗi ô `display: grid; grid-row: span 3; grid-template-rows: subgrid` ⇒ nhãn / giá trị / dòng phụ THẲNG giữa các ô (nhãn «Số dư Folio ⓘ» cao hơn không đẩy lệch giá trị ô khác — lỗi cũ thấy ở ảnh trước). Giá trị + dòng phụ `display: block` + nowrap + ellipsis (dòng phụ cũ là flex ⇒ «…» không chạy, chữ tràn) + `title`. < 1600 px (gồm 1366): 2 hàng × 4 — hàng 1 đơn, hàng 2 bốn ô tiền (chọn theo `data-band` / `data-money`, không thứ tự con); không ::ng-deep mới, không !important; lớp màn `.rv-band__cell` chờ phiếu lõi P-3 |
| 1 Trạng thái | ✓ | pill sẵn có + «Lập dd/MM/yyyy HH:mm» (`createdBandSub`, CreatedDate — giờ thật của bản ghi; người lập ở tab Thông tin đơn). Câu đếm phòng-đơn theo trạng thái (khi ≥ 2 trạng thái) chuyển vào `title` của pill [AI-PROPOSED — chip lưới đã có số từng trạng thái] |
| 2 Đối tác | ✓ | tên + CHỈ nhóm đối tác (`partnerBandSub`; nhóm trùng tên đối tác ⇒ không dòng phụ); bỏ «nguồn …» (khoá `band.source` bỏ — Nguồn đặt phòng ở tab Thông tin đơn) |
| 3 Người đặt | ✓ | giữ (#109 W2: CHỈ SĐT; ẩn danh ⇒ «Đã ẩn danh», không SĐT) |
| 4 Lưu trú | ✓ | `stayBand`: chính «01/12 → 05/12/2026» (khác năm ⇒ cả hai có năm; thuê giờ «05/12 14:00 → 17:00», khác ngày thêm ngày trả), phụ «4 đêm · 4 phòng · 16 khách» (chưa có số đếm ⇒ chỉ số đêm); thứ trong tuần + NL / TE / EB (khi có TE / EB) CHỈ ở tooltip |
| 5 Tiền phòng | ✓ | giữ (phụ «đã ghi Folio x» khi > 0) |
| 6 Tổng tiền dịch vụ (MỚI) | ✓ | `serviceBand` = `balance + paidNet` của GetMoneySummary = Σ phí đã ghi Folio (Nature 0 — tiền phòng đã ghi, dịch vụ, phụ thu, phí huỷ, giảm giá âm) — CÙNG số cột `ServiceAmount` của danh sách (#94.6: Tổng = dịch vụ + đã thu có dấu = số dư). GetById KHÔNG điền `ServiceAmount` (chỉ `GetPaged` điền — `ReservationService.Read.cs:497`) ⇒ dùng nguồn tiền sẵn có của hộp, KHÔNG đổi BE. Dấu «−» như danh sách (`signedMoneyText`); phụ «gồm tiền phòng đã ghi x» khi `roomPosted` ≠ 0; lỗi tải ⇒ «—» (STAT-NA), mờ + aria-busy khi nạp lại |
| 7 Đã thu | ✓ | giữ + «gồm cọc x» |
| 8 Số dư Folio | ✓ | giữ ⓘ + «Dự kiến còn thu x» — ô bằng nhau + ellipsis ⇒ không tràn mép phải |
| Số tiền | ✓ | căn trái như nhãn (giữ `.rv-band__value.g-num { text-align: start }`) |
| 9 Cột «Số dư Folio» | ✓ | `GRID_LEFT_COLS` thêm `folio` 112 px ngay sau «Khách» ⇒ khối dính 6 cột `[stickyStart]="6"` (564 px; `gridWidth` / `typeColumnWidth` / `--rv-type-w` / tự cuộn hôm nay tính theo `GRID_ROOM_WIDTH` mới; Loại phòng vẫn nhận phần dư, W1 #109 giữ). Nguồn `folioBalance` lưới giá → phòng-đơn (CÙNG thứ tự dòng «Folio» bảng điều khiển); số căn phải, tông `folioColumnTone` (phân loại theo `balanceTone`: > 0 warn · < 0 info · 0 muted), null ⇒ «—»; hàng «Tổng theo đêm» ô trống (không khoá `folio` trong footer); hàng đệm rỗng; template không nhánh Sửa giá ⇒ chế độ Sửa giá vẫn hiện, chỉ đọc; bấm số không mở gì (bấm dòng vẫn chọn phòng-đơn như mọi ô) |
| Lệch | ! | Màu: dev viết «màu theo balanceTone như bảng điều khiển (> 0 cảnh báo, < 0 thông tin, 0 chữ mờ)» — nhưng dòng «Folio» bảng điều khiển hiện dùng `balanceTone` TRỰC TIẾP (0 xanh · > 0 đỏ · < 0 cam). Đã áp bảng màu dev MÔ TẢ cho cột (phân loại vẫn bằng `balanceTone`), bảng điều khiển GIỮ ⇒ hai màu cho cùng số trên một hàng — backlog «Đợt #111» chờ dev chọn MỘT bảng màu |

Hàm thuần mới (`reservation.detail.util.ts`): `createdBandSub` · `partnerBandSub` · `stayBand` · `serviceBand` · `folioColumnTone`. Test: `scripts/tests/reservation-detail-111.test.mjs` (12 ca; đột biến 10/10 trên bản sao).

Ảnh chụp kiểm: đơn đầu BK-2026-00005 1920 `.local/ui-snap/v111-r1/manage-quan-tri-2038-reservation-1920-click1.jpg` · 1366 `.local/ui-snap/v111-r1/manage-quan-tri-2038-reservation-1366-click1.jpg`; đơn có tiền BK-2026-00004 (dòng 2) `.local/ui-snap/v111-bk4b/manage-quan-tri-2038-reservation-1920-click1.jpg` · `.local/ui-snap/v111-bk4b/manage-quan-tri-2038-reservation-1366-click1.jpg`.

### v2.15 — lưới #113 (`/vibe` 2026-12-05 — dev CHỐT; decisions #113)
Dev: thanh tìm lên hàng công cụ (khỏi bấm «Tìm»), hoặc lọc trong cột; thêm tiền dịch vụ / đã thanh toán của từng phòng. THAY V2-6 (nút «Tìm» + ô nổi) và vị trí cột «Số dư Folio» của v2.14 mục 9.

| Mục | KQ | Đã làm / lệch |
|---|---|---|
| 1 Ô tìm | ✓ / ! | BỎ nút «Tìm» + ô nổi (`rvSearchPop`, `searchButtonText`, `search()`). Ô tìm SẴN CÓ của `g-list-toolbar` (chế độ bảng con) LUÔN HIỆN mép phải: `searchPlaceholder` «Phòng, tên khách…», `searchMaxlength` 100, `searchDebounce` 400; Enter / ✕ / ngừng gõ mới chốt (lõi `ListToolbarSearch`: không phát lại cùng từ khoá) ⇒ `onSearch` → hàm thuần `keywordStep` (cùng luật `checkKeyword` ↔ `ReservationRules.CheckKeyword`): 1 ký tự = CHỜ (không gọi API, không đỏ, lưới giữ lọc cũ) · > 100 ⇒ `reservation.err.keywordLong` · không đổi ⇒ không gọi lại · đổi ⇒ trang 1. Phạm vi tìm, chip, luật «≤ 1 phòng-đơn ⇒ không chip / ô tìm» (V2-6) giữ. **Lệch DT-11**: lõi CHỈ vẽ ô khi có `searchLabel` (`hasSearchBox = !host && !!searchLabel`; ô `ct-textbox plain` nhãn nổi — UI-12 «CÓ nhãn») ⇒ khai nhãn «Tìm phòng / khách»; không có chế độ nhãn-chỉ-cho-trình-đọc (GAP — điều phối hỏi dev) |
| 2 Lọc trong cột | — | KHÔNG vẽ ô lọc trong `<th>`, không ô lọc tạm trên hàng công cụ; backlog #113 chờ lõi có hàng lọc cột của `g-simple-table` |
| 3 Ba cột tiền | ✓ | «Tiền DV» = `folioCharges` (Σ phí Nature 0 giữ dấu của Folio PHÒNG-ĐƠN, không trang 100 — #94.6), tooltip «Tiền phòng đã ghi x · Dịch vụ, phụ thu y» (x = `folioRoomPosted`, y = DV − x); «Đã TT» = `folioPaid` (Σ Nature 1 ĐỔI DẤU — số dương); «Số dư Folio» giữ nguồn + `folioColumnTone` #111. Số căn phải; 0 ⇒ chữ mờ; null ⇒ «—» mờ. Hàm thuần `roomMoneyColumns` (nguồn lưới giá → phòng-đơn, như #111) |
| 4 Vị trí | ✓ | Nhóm dính PHẢI Tổng 130 → Tiền DV 96 → Đã TT 96 → Số dư Folio 112 (`GRID_END_COLS`, 434 px; `[stickyEnd]="4"`); khối trái lại 5 cột (`GRID_LEFT_COLS`, 452 px; `[stickyStart]="5"`). `gridWidth` / `typeColumnWidth` / tự cuộn hôm nay (`todayScrollLeft` / `todayVisible`) tính theo `GRID_END_WIDTH` ⇒ Loại phòng vẫn nhận phần dư. Tiêu đề ngắn + `headerTooltip` (Tổng [AI-PROPOSED] · Tiền DV · Đã TT · Số dư Folio) |
| 5 Hàng tổng | ✓ | «Tổng theo đêm»: ba ô tiền TRỐNG (footer chỉ khoá `total` + đêm) |
| 6 Bấm số | ✓ | template ô tiền không `(click)` / không nhánh Sửa giá ⇒ bấm số không làm gì; Sửa giá: ba cột vẫn hiện, chỉ đọc |
| 7 1366 / 1920 | ! | Đêm thấy TRỌN giữa hai nhóm dính (`visibleNights`): 1920 (khung ~1480) **5** (trước 7) · 1366 (khung ~926 đo ở ảnh v111-bk4b) **0** (trước 2 — còn dải ~40 px). Ngưỡng: 1 đêm 996 px · 2 đêm 1106 px. Dev đã chấp nhận ở brief; QUESTIONS #113 hỏi có thu nhóm phải ở khung hẹp không |
| 8–11 BE / api | ✓ | `ReservationRoomDTO` + `ReservationPriceGridRowDTO` thêm `FolioCharges` / `FolioPaid` / `FolioRoomPosted` (decimal?, chỉ khi `withBalance`); nguồn `FolioOrderBalance.RoomMoney` tính TRONG lần đọc của `GetOrderBalanceAsync` (công thức chung `SumMoney` với `GetListMoneyAsync`) — 0 truy vấn thêm |
| 12 Nạp mượt | ✓ | `gridGate` (LoadGate riêng của lưới) + `reloadView` sẵn có: tìm / chip / đổi trang / tải lại GIỮ lưới cũ, mờ `is-loading` (lõi — không bấm được) + `mat-spinner.spinner-xs` ở hàng công cụ khi chờ > 250 ms; `aria-busy` trên khung; bấm dòng bị chặn khi `roomsLoading`; thay một lượt khi SearchRooms + GetPriceGrid cùng về (`loadAll` sẵn có của #110) |

Đẳng thức trang 100: huỷ LUÔN ghi CẶP (gốc chuyển trang 100 + dòng đảo −Total, cùng Folio — R-08-04-14/27, R-08-09-4/5) ⇒ tổng trang 100 = 0 ⇒ `Tiền DV − Đã TT = Số dư Folio` đúng với dữ liệu ứng dụng ghi (test BE mọi phòng). Dòng trang 100 LẺ (dữ liệu ngoài ứng dụng) làm lệch đúng bằng tổng dòng lẻ — công thức số dư GIỮ (test BE ghi lại ca lệch).

Hàm thuần mới (`reservation.detail.util.ts`): `GRID_END_COLS` · `GRID_END_WIDTH` · `visibleNights` · `roomMoneyColumns` · `keywordStep`. Test: `scripts/tests/reservation-grid-113.test.mjs` (12 ca; đột biến 13/13 trên bản sao); BE `ReservationRoomMoney113Tests` (5 ca; đột biến 6/6). Ảnh: điều phối chụp sau khi khởi động lại API.

### v2.16 — #114 (`/vibe` 2026-12-05 — dev CHỐT; decisions #114)
Dev: «ở khung hẹp chỉ cột Tổng dính phải»; «lọc trong cột» (lõi đã có hàng lọc của `g-simple-table` — 7.2.3). THAY v2.15 mục 1 (ô tìm chung hàng công cụ), mục 2 (chờ lõi) và mục 7 (1366 thấy 0 đêm).

| Mục | KQ | Đã làm / lệch |
|---|---|---|
| 6 Dính phải theo khung | ✓ | `gridStickyEnd(khung)`: còn ≥ 2 đêm TRỌN khi dính cả 4 cột tiền (`visibleNights` ≥ `GRID_STICKY_MIN_NIGHTS`, ngưỡng 1106 px) ⇒ `[stickyEnd]`=4 (như #113); hẹp hơn ⇒ 1 — CHỈ «Tổng» dính. Lõi dính N cột CUỐI ⇒ khung hẹp đặt ba cột tiền TRƯỚC «Tổng» (`gridEndKeys` / `arrangeGridEnd`: Tiền DV → Đã TT → Số dư Folio → Tổng [AI-PROPOSED thứ tự]). Đo trong `fitGrid` (CÙNG ResizeObserver của lưới — không cái thứ hai), đổi ngưỡng ⇒ dựng lại cột trong `NgZone.run`. Tự cuộn hôm nay dùng bề rộng nhóm dính ĐANG áp (`stickyEndWidth`). 1366 (khung ~926–950): **3** đêm trọn (#113: 0) · 1920 (~1480): 5 (giữ) |
| 7 Lọc trong cột | ✓ | `column.find` của lõi: Phòng ô chữ «Số phòng» (`roomCode`) · Khách ô chữ «Tên khách» (`guestName` — khách ĐANG Ở) · Loại phòng ô chọn «Mọi loại phòng» (`roomTypeId`; danh mục = loại CÓ trong đơn từ các phòng-đơn đã nạp — `roomTypeFindItems`, cùng mảng khi không đổi) · Trạng thái GIỮ chip. `[(findValue)]="gridFind" (findChange)="onFind($event)" findDebounce="400"`; `gridFindStep` = luật máy chủ (< 2 ký tự không lọc — không gọi API, không đỏ; > 100 ⇒ `reservation.err.keywordLong` cạnh hàng công cụ — `NOFIELD-OK`: ô lọc bảng không phải control form). Đổi ô lọc ⇒ TRANG 1, `gridGate` giữ lưới cũ. BỎ ô tìm của hàng công cụ (`searchLabel`, `onSearch`, `keyword`, `keywordStep`; i18n `grid.search` / `grid.searchHint`). Đang lọc cột mà 0 dòng ⇒ bảng VẪN vẽ (giữ hàng lọc, `emptyText` «Không có phòng-đơn khớp bộ lọc») + nút «Xoá bộ lọc» ở hàng công cụ [AI-PROPOSED] |
| 8 BE | ✓ | `ReservationRoomSearchCommand.RoomCode` / `GuestName` (string?, `CheckKeyword` — cùng lỗi `MsgSearchLong` gắn ĐÚNG trường, `Folded` không dấu) áp CÙNG cho SearchRooms · GetPriceGrid · GetRoomCounts · ExportRooms (`CheckRoomListInput`); `Keyword` giữ. Ô đếm chip gọi không kèm ô lọc cột (số = cả đơn, như #113) |

Hàm thuần mới (`reservation.detail.util.ts`): `GRID_STICKY_MIN_NIGHTS` · `gridStickyEnd` · `stickyEndWidth` · `gridEndKeys` · `arrangeGridEnd` · `GridFind` / `NO_GRID_FIND` / `GRID_FIND_PARAMS` · `gridFindStep` · `gridFindParams` · `gridFindActive` · `roomTypeFindItems`; `visibleNights` / `todayScrollLeft` / `todayVisible` nhận thêm `end`. BỎ `keywordStep`. Test: `scripts/tests/reservation-grid-114.test.mjs` (14 ca; đột biến 14/14 trên bản sao); BE `ReservationRoomFilter114Tests` (5 ca). Ảnh 1366 / 1920: điều phối chụp sau khi khởi động lại API.

### v2.17 — #114b (`/vibe` 2026-12-06 — dev CHỐT; decisions #114b)
Dev xem ảnh #114: ô lọc cột Phòng chỉ thấy 1 ký tự; cột Khách hiện SỐ nên ô lọc tên ở đó vô nghĩa; «Mọi loại phòng» bị cắt ở 1366. SỬA v2.16 mục 7 (ô Khách) và mục 6 (thứ tự hẹp nay dev chốt).

| Mục | KQ | Đã làm / lệch |
|---|---|---|
| 1 Cột Phòng rộng | ✓ (lệch nhỏ) | `GRID_LEFT_COLS.room` 84 → **132** px (dev «~120»; đo thật 120 vẫn còn «Số phò», 132 đọc trọn «Số phòng») ⇒ khối trái 500, `leftOffset` 0 · 40 · 172 · 300 · 416 · 500; «Loại phòng» vẫn nhận phần dư (`typeColumnWidth`); ngưỡng dính 4 = 1154 px; 1366 (khung ~926) dính «Tổng», thấy 2 đêm trọn + một phần đêm thứ ba; 1920 thấy 4 đêm |
| 2 «Tìm tên khách» ở hàng công cụ | ✓ | Cột Khách KHÔNG `find`. Ô tìm của LÕI `g-list-toolbar` (mép phải): `searchLabel` «Tìm tên khách» · `searchPlaceholder` «Họ tên khách đang ở…» · `searchMaxlength` 100 · `searchDebounce` 400 · `[search]="guestSearch"` · `(searchChange)="onGuestSearch($event)"`. `guestSearchStep` (cùng `CheckKeyword` máy chủ): 1 ký tự chờ (không gọi API) · xoá ⇒ bỏ lọc tên · đổi ⇒ trang 1 qua `loadRooms` (gridGate giữ lưới cũ). Ô lọc cột GIỮ `guestName` đang áp (`gridFindStep`), túi ô lọc bảng chỉ `TABLE_FIND_PARAMS` (`tableFindValue`). Hiện cùng điều kiện chip (`roomToolbarPlan.search`) |
| 3 Ô lọc Loại phòng | ✓ (+BE) | Bỏ `placeholder` ⇒ chữ chuẩn «Tất cả» của lõi. Danh mục = MỌI loại của đơn: dữ liệu sẵn có KHÔNG có (ReservationDTO / DetailDTO / RoomCounts / MoneySummary đều thiếu) ⇒ THÊM `ReservationRoomCountsDTO.RoomTypes` (cùng các dòng GetRoomCounts đã đọc — không truy vấn thêm); FE `roomTypeFindSource` (máy chủ cũ ⇒ phòng-đơn đã nạp) |
| 4 Khung hẹp | ✓ | Giữ Tiền DV → Đã TT → Số dư Folio → Tổng (Tổng dính mép phải) — dev chốt, hết [AI-PROPOSED] |

Ảnh sau sửa (`ui-snap` «sạch (mã 0)»): `E:/CongViec/Hotel Management System/hms-pms/.local/ui-snap/114b-luoi/manage-quan-tri-2038-reservation-1366-click1.jpg` · `…-1920-click1.jpg`. Hàm thuần mới: `TABLE_FIND_PARAMS` · `tableFindValue` · `guestSearchStep` · `roomTypeFindSource`; i18n `grid.searchGuest` / `grid.searchGuestHint` (bỏ `findGuest` / `findTypeAll`). Test: `scripts/tests/reservation-grid-114b.test.mjs`.

### v2.18 — #115 + #116 (`/vibe` 2026-12-06 — dev CHỐT; decisions #115 + #116; RoomPlan decisions #14)
**#115 — trả nợ UL31 «Validate = CHỈ lõi» cho 9 form + Check-in (cùng module, cùng lỗi).** Luật: không tự đặt con trỏ khi mở · không getter «lỗi đầu» · không cờ attempted / submitted · không `setErrors` tay — nút chính khi form sai ⇒ `markAllAsTouched` + `focusFirstInvalid` của lõi (`revealFieldErrors`); lỗi máy chủ có field ⇒ `placeServerFieldError`; «một trong hai ô» đỏ trên CẢ HAI ô.

| Form | Việc đã làm | Thăm dò thật (`ui-snap --probe-form`, 1366) |
|---|---|---|
| Tạo đơn | `setRowServerError` → `placeServerFieldError(row.form…)` (bỏ khoá `serverShort`, bỏ tham số `code`) | XANH — bấm «Đặt phòng»: Họ tên · Điện thoại · Email đỏ, con trỏ ở Họ tên: `…/115-create/manage-quan-tri-2038-reservation-1366-them-probe-c.jpg` |
| Sửa đơn | `emailIssue` thêm `contactRequired` (đỏ cả Điện thoại lẫn Email — luật «một trong hai») | XANH (hộp đã điền sẵn ⇒ bước c bỏ qua): `…/115-edit/manage-quan-tri-2038-reservation-1366-probe-b.jpg` |
| Thêm phòng | rà — giữ (`form.invalid` ⇒ `revealFieldErrors`) | XANH: `…/115-room-add/manage-quan-tri-2038-reservation-1366-probe-b.jpg` |
| Sửa phòng | rà — giữ | XANH: `…/115-room-edit/manage-quan-tri-2038-reservation-1366-probe-b.jpg` |
| Huỷ phòng | BỎ getter `feeError`; «Ghi phí huỷ» (nút phụ) bật validator Phí / Trang rồi `revealFieldErrors(['feeAmount','page'])`; cờ `feeTried` giữ có `// VALIDATE-OK` — **THAY ở #117 (v2.19): bỏ cờ, nút phụ KHOÁ tới khi đủ** | XANH (không ô bắt buộc trống ⇒ bước c bỏ qua): `…/115-cancel/manage-quan-tri-2038-reservation-1366-probe-b.jpg` |
| Đổi loại phòng (sensitive) | rà — giữ (validator `target` trả `{server}`) | XANH — bấm nút chính: Loại phòng mới + Lý do đỏ, con trỏ ở Loại phòng mới: `…/115-sensitive-roomtype/manage-quan-tri-2038-reservation-1366-probe-c.jpg` |
| Check-in | (ngoài 9 form, cùng lỗi) giờ sai ⇒ `markAllAsTouched` + `focusFirstInvalid`; lỗi máy chủ ⇒ `placeServerFieldError` thay `setErrors` | XANH (đã điền sẵn): `…/115-check-in/manage-quan-tri-2038-reservation-1366-probe-b.jpg` |
| RoomPlan Tạo đơn | lỗi máy chủ có field ⇒ `placeServerFieldError` (trước: chỉ chạm ô, câu ở dải đầu) | XANH — bấm «Lưu»: Họ tên · Điện thoại · Email · Hình thức thanh toán đỏ, con trỏ ở Họ tên: `…/115-roomplan-create/manage-quan-tri-2038-room-plan-1366-probe-c.jpg` |
| Check-out · Đổi phòng · Hoàn tác | Check-out: bỏ `setErrors` tay (khung `write` đã đặt lỗi `ActualCheckOutTime`); Đổi phòng: rà — giữ; Hoàn tác: `undoBlockKey` vẫn khoá nút theo vướng NGHIỆP VỤ (chưa nạp · bị chặn · chưa ngày HT · khác ngày), dải chặn = câu máy chủ | KHÔNG MỞ ĐƯỢC trên dữ liệu dev: 5 đơn đều «Đã đặt», «Đang ở 0» ⇒ không có phòng-đơn Checkin / Checkout / Cancel để mở (cần dữ liệu đang ở; không chạy SQL) — chỉ soát mã + `reservation-validate-115.test.mjs` |

Thăm dò: ghi chú «2 yêu cầu ghi đã chặn» = máy chủ ngoài (Kaspersky), không tính. Giới hạn nói thẳng: Huỷ phòng / Sửa đơn / Sửa phòng / Check-in tải sẵn giá trị ⇒ bước c (bấm nút chính khi trống) tool bỏ qua; nhánh «sai ⇒ nhảy ô» của chúng được giữ bằng test mã nguồn + đột biến.

**#116 — sửa sau review lần 6.**

| Mục | KQ | Đã làm |
|---|---|---|
| W1 Xuất Excel theo bộ lọc đang áp | ✓ | FE `roomListFilter(chip, appliedFind)` (hàm thuần MỘT nguồn: lưới `roomsParams` + `exportRooms`); `ExportRoomsPayload` + `roomCode` / `guestName` (`buildExport`); «Xuất {{n}} dòng» và `exportDisabled` theo `roomsTotal` (đã lọc). BE `ExportRooms` đã lọc đủ (kế thừa lệnh tìm) ⇒ KHÔNG đổi BE, api.yaml chỉ ghi chú. Test BE `Xuat116_…` (RoomCode / GuestName / RoomTypeId / trạng thái, một mình + kết hợp, = tập lưới) |
| W3 INV-15 một mốc giờ | ✓ | `IReservationAvailability.FindConflictAsync` + overload nhận `businessNow` (đường cũ giữ; lõi `FindConflictCoreAsync` như `CheckDemandCoreAsync`); `HolderOfRoomAsync` / `UndoCancelRoomCheckAsync` truyền MỘT mốc — UndoCheckOut, GetUndoPrecheck (cả nhánh Huỷ / NoShow), UndoCancel. Test đồng hồ giả (lần đọc đầu 11:59, sau đó 12:01): 3 ca W3 |
| N1 Khách mới — kết quả lạ | ✓ | `AddNewGuest`: mọi kết quả ngoài Created / Existing / Duplicate (gồm `None`) ⇒ `MsgGuestNotCreated`; + 1 Fact |
| N2 Tên dự phòng loại phòng | ✓ | `roomTypeFindItems(…, fallbackName)` nhận hàm; màn dùng i18n `reservation.label.roomTypeRef` (vi «Loại phòng #{{id}}» / en); `i18n-build` đã chạy |
| N3 screens.yaml | ✓ | gọn theo v2.17: bỏ «Tìm phòng / khách», `[stickyEnd]=4` ⇒ `1\|4 THEO KHUNG`, bỏ `keywordLong` ở ô lọc cột, «1366 thấy 2 đêm trọn» |
| N4 Căn số «Tổng» | ✓ | `.rv-cell--stack` thêm `justify-content: center` (nguyên nhân: `.rv-cell` có `justify-content: flex-end`, trong cột flex dọc đẩy số xuống ĐÁY ô 27 px, thấp ~3 px) — CSS của thành phần, KHÔNG `::ng-deep` mới. Đo ảnh 1366: `E:/CongViec/Hotel Management System/hms-pms/.local/ui-snap/115-edit/manage-quan-tri-2038-reservation-1366-click1.jpg` (số «Tổng» cùng đường chân chữ với số đêm) |
| N4b Ô lọc «Số phòng» sát biểu tượng phễu | đề nghị lõi | là control lọc cột của lõi (`g-simple-table` `column.find`): chữ gợi ý «Số phòng» và icon phễu sát nhau ở 132 px. KHÔNG vá ở phần mềm — đề nghị phiếu lõi: tăng đệm phải của ô chữ khi có icon hậu tố |
| Phòng cột 132 | ✓ | dev giữ 132 (v2.17 mục 1) — đóng mục backlog #114b |

Test: FE `scripts/tests/reservation-validate-115.test.mjs` (6) · `reservation-detail-116.test.mjs` (6) + cập nhật test cũ; BE `ReservationOverdueBusinessTimeTests` (+3) · `ReservationGuest112Tests` (+1) · `ReservationRoomFilter114Tests` (+1). Đột biến trên bản sao: FE 22/22 · BE 6/6 bị bắt.

### v2.19 — #117 (`/vibe` 2026-12-06 — dev CHỐT «chốt theo đề xuất»; decisions #117; sửa sau review lần 7 W1 / W2 / N2 / N3)
**A — hộp Huỷ phòng về THUẦN LÕI (W1 + W2).** Lỗi: cờ `feeTried` không bao giờ reset ⇒ sau «Ghi phí huỷ» phí trống rồi bấm «Huỷ» với lý do sai, `revealFieldErrors()` chạm cả ô Phí và con trỏ nhảy ô Phí (đứng trước Lý do theo DOM). Nay:

| Điểm | Trước (#115) | Sau (#117) |
|---|---|---|
| Validator ô Phí / Trang | bắt buộc theo cờ `feeTried` (`// VALIDATE-OK`) | CHỈ định dạng: `cancelFeeValidator` (số nguyên đồng > 0 ≤ 9.999.999.999.999 — R-06-08-11; trống KHÔNG lỗi) · `cancelPageValidator` (số nguyên ≥ 1; trống không lỗi) — hàm thuần ở `reservation.edit.util.ts` |
| Nút PHỤ «Ghi phí huỷ» | bấm với phí trống ⇒ lỗi «Nhập phí huỷ» + `revealFieldErrors(['feeAmount','page'])` | KHOÁ tới khi Phí + Trang đủ và hợp lệ (`cancelFeePostable`, getter `feePostable` đọc CHÍNH hai ô; ô tiền bị ô lõi từ chối tính chưa hợp lệ — lessons #18); `postFee` không còn đường «lỗi khi bấm». F-06-08 M2 đã ghi «nút Ghi phí huỷ khoá khi số không hợp lệ» ⇒ spec feature KHÔNG đổi |
| Nút chính «Huỷ» | `if (reason.invalid) revealFieldErrors()` | `if (form.invalid) revealFieldErrors()` — `markAllAsTouched` + `focusFirstInvalid` của LÕI như mọi hộp: chỉ ô sai đỏ, con trỏ ô sai ĐẦU theo DOM; phí trống không còn bị chạm oan |
| Phí điền sẵn (BK-2026-00004 phòng 103: 2.000.000) | — | vẫn hiện đúng, nút phụ MỞ (ảnh `.local/ui-snap/117-cancel/…-probe-b.jpg`) |

Lý do chọn khoá nút PHỤ (không dùng cách khác của lõi): `form-dialog.md` «Validate = CHỈ lõi» + ví dụ lõi `screens-my-account` (`<g-button … [disabled]="pwd.invalid">` ở nút của khối riêng) — lõi KHÔNG có nút phụ chuẩn khác; khoá theo `valid` của chính ô là đúng lõi. Y2 «ô thiếu / sai = lỗi đỏ TRÊN ô; không lỗi đỏ khi vừa mở» vẫn đúng: ô sai ĐỊNH DẠNG đỏ khi chạm / bấm nút chính (validator lõi), ô trống chưa bao giờ đỏ vì không bắt buộc.
Chữ bỏ: `cancelRoom.feeErr.required` («Nhập phí huỷ») · `feeErr.bad`.

**B — dọn mã chết + khoá i18n mồ côi (N2).** Xoá (đã grep: không mã production nào gọi): `writeBlocked`, `cancelGuideKey` (`reservation.ui.util.ts`) · `FIELD_ERROR_KEYS`, `primaryLocked` (`reservation.dialog.util.ts`) · `undoErrorKey` (`reservation.undo.util.ts`; `undoBlockKey` giữ) · `RowErrorView` + `rowErrorView` (`reservation.create.util.ts`; khoá lỗi dòng `err.*` do ô lõi hiện) cùng test tham chiếu riêng chúng. i18n: **47 khoá xoá (mỗi khoá ở cả vi và en)** — `cancelRoom.err.*` (6) · `cancelRoom.guide.*` (2) · `cancelRoom.feeErr.required|bad` (2) · `undo.err.*` (4) · `checkOut.err.{noSystemDate,gate,actualFuture,actualReason,reasonLong,earlyReason}` (6) · `edit.err.{readOnly,name,nameLong,payment,textLong,colorLong,noteLong}` (7) · `move.err.*` (4) · `sensitive.err.{noSystemDate,readOnly,reason,reasonLong}` (4) · `roomForm.err.{noSystemDate,roomType,dates,noteLong,shortenReason,reasonLong}` (6) · `create.rowErr.{countOver,countNone,priceMissing,noRooms,invalid,adults}` (6, mồ côi vì `rowErrorView` bỏ; giữ `rowErr.manualPrice` — html dùng). Quy trình: mỗi khoá 0 tham chiếu tĩnh (ts / html / util / test / screens.yaml / ui-design) và không thuộc họ dựng ĐỘNG (`checkIn|checkOut.err.actual.*`, `create.err.*`, `guest.err.time.*`, `err.range.*`, `price.lock.*` … — GIỮ). **Giữ 5 khoá ngoài phạm vi phiếu**: `guest.err.{fullName,sex,nationality,checkIn,checkOut}` (0 tham chiếu trong mã nhưng thuộc hộp Khách; `guest.err.sex` còn nằm ở `ui-design-guest.md` G-3 đã lỗi thời từ #112) — đề nghị dọn cùng đợt hộp Khách. `i18n-build` + `check:i18n` xanh, vi = en = 1350 khoá.
**Gom helper reveal:** MỘT hàm `revealInvalidFields(forms, host, cdr, destroyed)` ở `reservation.write-base.ts` (`markAllAsTouched` mọi form → `detectChanges` → `focusFirstInvalid` lõi); hộp nền `revealFieldErrors`, Tạo đơn (form + từng dòng bảng), Check-in, RoomPlan Tạo đơn gọi nó — bỏ 3 bản sao 4 dòng; `revealFieldErrors(only)` của #115 bỏ tham số (hết nơi dùng). KHÔNG đụng `focusField / focusAt / focusRow` của Tạo đơn (review lần 7 N1 — chờ dev) và `reservation-assign-form.component.ts:190` (N5).

**C — test xuất chip (N3).** `ReservationRoomFilter114Tests`: +2 ca `Xuat117_ApChipChuaXepPhong_Unassigned…` và `Xuat117_ApChipChuaCoKhach_NoGuest…` (dữ liệu thêm E đã xếp-chưa khách + F chưa xếp-có khách để hai chip cho HAI tập khác nhau; mỗi lần xuất = đúng tập lưới); trích helper `ExportedIdsAsync`.

**Thăm dò thật (`ui-snap --probe-form`, 1366):** hộp Huỷ phòng 103 / BK-2026-00004 — XANH (0 lỗi · 0 cảnh báo; 2 yêu cầu ghi chặn = máy ngoài Kaspersky, không tính): chạm Phí → Ghi vào Folio → Trang → Lý do → Tab: không ô nào đỏ; bước c bỏ qua (không ô bắt buộc trống); KHÔNG bấm «Ghi phí huỷ»: `E:/CongViec/Hotel Management System/hms-pms/.local/ui-snap/117-cancel/manage-quan-tri-2038-reservation-1366-probe-b.jpg`. Giới hạn nói thẳng: probe không gõ ⇒ trạng thái «phí trống ⇒ nút khoá» và «gõ sai ⇒ nhảy ô» được giữ bằng test HÀNH VI hàm thuần + `findFirstInvalidControl` của lõi (`reservation-cancel-117.test.mjs`) và soát nối dây, không bằng thao tác thật (phiếu lõi W3 «probe gõ thật» đã có, chờ lõi).
Test: FE `reservation-cancel-117.test.mjs` (5 ca hành vi / nối dây) + `reservation-validate-115.test.mjs` (test 2–3 viết lại); đột biến BẢN SAO FE 10/10 đỏ (đối chứng 0), BE 4/4 đỏ (đối chứng 0).


**Rà lần 8 (2026-12-06, sửa sau rà độc lập).** (W1) Hộp Huỷ: Phí / Trang điền sẵn qua hàm thuần `cancelPrefill(feeVisible, suggestedFee, defaultPage)` — Phí chỉ khi khối Phí HIỆN và số nguyên đồng dương ≤ trần; khối ẩn / gợi ý lẻ / quá trần ⇒ ô trống (hợp lệ) nên nút chính «Huỷ» không bị khoá bởi ô không thấy. (W2) Câu lỗi Phí «Phí huỷ phải là số nguyên đồng từ 1 đến {{max}}» (R-06-08-13; trần = `RESERVATION_FEE_MAX` → `CANCEL_FEE_MAX_TEXT`). (Nit) 3 hộp `g-note--error` có `NOFIELD-OK`; xoá thêm 10 khoá i18n mồ côi (`cancelRoom.{reasonRequired,feePosted,roomLine}`, `undo.{roomLine,reasonNote,confirm}`, `checkOut.{question,systemDate,noBills,confirmEarly}`) ⇒ tổng đợt #117 = 57 khoá mỗi ngôn ngữ (vi = en = 1340).
### v2.20 — #118 (`/vibe` 2026-12-06 — dev CHỐT «chốt theo mặc định»; decisions #118)
Lời dev: «sửa lại chút lược đồ giá, không cần show hết, chỉ cần show lược đồ giá của NGÀY HIỆN TẠI cần thanh toán; còn lại muốn xem thì click vào «xem all lược đồ giá» — khi đó có thể edit». Phạm vi: CHỈ cột đêm của lưới «Phòng & giá» (FE); **BE KHÔNG đổi** (lưới vẫn nạp đủ đêm của trang, FE chỉ ẩn cột) — tối ưu nạp riêng đêm hôm nay cho đơn rất dài / nhiều phòng ghi backlog «Đợt #118».

| Điểm | Trước (#113 / #114b) | Sau (#118) |
|---|---|---|
| Cột đêm mặc định | MỌI đêm của trang (cuộn ngang, tự cuộn tới hôm nay) | MỘT cột = đêm của NGÀY HỆ THỐNG, nhãn «Hôm nay · T3 01/12» (hàm `shownNights`); vẫn tô nổi (`headerClass` + tooltip «Hôm nay»). «Đêm cần thanh toán hôm nay» = đêm của NGÀY HỆ THỐNG (KHÔNG ngày đồng hồ — memory «giao dịch theo ngày hệ thống»); phương án «mọi đêm chưa ghi Folio từ hôm nay» đã BỎ (phức tạp, dev chọn mặc định đơn giản) |
| Ngày hệ thống NGOÀI kỳ lưu trú | — | hiện đêm GẦN NHẤT: ĐẦU nếu hôm nay trước ngày đến (`outside = 'before'`), CUỐI nếu sau (`'after'`); nhãn cột ghi NGÀY THẬT (không «Hôm nay», không tô); chú thích `reservation.grid.outsideBefore` / `outsideAfter` ở hàng dưới lưới, CÙNG hàng «Phòng: n ⓘ» (khe `footer-idle`, tông warn + icon `event_busy`) — không thêm hàng ⇒ không nháy bố cục. Khoảng trống giữa hai đêm ⇒ đêm kế tiếp + «before»; ngày hệ thống trống ⇒ đêm đầu, không chú thích |
| Nút chuyển chế độ | — | ở hàng công cụ lưới (khe `toolbar-actions`, trước «Sửa giá»): `g-button` lõi `sm` · pill · outlined · icon `calendar_view_month` «Xem tất cả lược đồ giá» ⇄ icon `today` «Chỉ xem hôm nay». Lưới ≤ 1 đêm ⇒ không nút (`nightsView`). Chế độ «tất cả» = như #114b (đủ đêm, tự cuộn tới hôm nay — DT-14, `visibleNights` / `GRID_END_WIDTH` / dính theo khung giữ nguyên) |
| «Sửa giá» | hiện khi có quyền EditRoomPrice | CHỈ khi đang xem MỌI đêm: `priceEditVisible` thêm `nightsToggle.all`; `startEdit` (điểm vào DUY NHẤT — nút ở hàng công cụ) tự chặn theo getter ⇒ không ngõ cụt, không lỗi. Lưới chỉ 1 đêm ⇒ «hôm nay» = «tất cả» ⇒ Sửa giá vẫn có. Đang Sửa giá: dải hướng dẫn THAY hàng công cụ (nút chuyển vắng mặt) + `toggleNights` chặn `editing` ⇒ không thu gọn khi đang sửa dở; lưu / thoát xong GIỮ «tất cả» |
| Mở hộp / nạp lại | — | mỗi lần MỞ hộp = «hôm nay» (`allNights = false`, KHÔNG nhớ, không localStorage); nạp lại (đổi trang / lọc / sau lưu / Tải lại) GIỮ chế độ đang chọn và GIỮ lưới cũ khi nạp (gridGate #113, không nháy) |
| Hàng «Tổng theo đêm» · chú giải · thuê giờ · đo cột | theo mọi đêm | theo CỘT ĐANG VẼ: hàng tổng chỉ còn ô đêm đó + ô «Tổng» (cả kỳ lưu trú, `footerWith` vẫn tính MỌI đêm + nháp); chú giải ⓘ chỉ mục có trên cột đang vẽ (`legendKeys(…, only)`); dòng thuê giờ ở một cột: ô duy nhất ghi «Theo giờ · n giờ» (`hourlySpan` chỉ trải khi ≥ 2 cột); `typeColumnWidth` / cuộn theo số cột đang vẽ |
| Bề rộng cột đêm | 110 px | chế độ «hôm nay» 150 px (`GRID_TODAY_WIDTH`) — nhãn «Hôm nay · T3 01/12» (18 ký tự) bị cắt «…» ở 110 px (ảnh đo trước khi nới); chế độ «tất cả» giữ 110. «Loại phòng» vẫn nhận phần dư theo bề rộng đó |

Bảng đối chiếu DT bị ảnh hưởng (cập nhật tại chỗ ở v2.5 / 0b): **DT-3** (lưới phòng × đêm — mặc định MỘT đêm + nút «Xem tất cả lược đồ giá»); **DT-7 / DT-8** (sửa giá từng đêm / chế độ Sửa giá — CHỈ ở chế độ xem tất cả); **DT-12** (đêm 110 px — «tất cả» 110, «hôm nay» 150); **DT-14** (tự cuộn tới hôm nay — CHỈ ở chế độ xem tất cả; chế độ hôm nay một cột luôn ở đầu lưới).

**Ảnh thật (1366 / 1920, BK-2026-00004 ở 01/12–04/12, ngày hệ thống 01/12):** `.local/ui-snap/118-hom-nay` (một cột «Hôm nay · T3 01/12», không «Sửa giá», nút «Xem tất cả lược đồ giá») · `118-tat-ca` (3 đêm + «Chỉ xem hôm nay»; tài khoản thử KHÔNG có quyền EditRoomPrice ⇒ không thấy «Sửa giá» — nút kiểm bằng test nối dây) · `118-ngoai-truoc` / `118-ngoai-sau` (ngoài kỳ — dữ liệu dev KHÔNG có đơn nào ngoài kỳ nên chụp MÔ PHỎNG: sửa TẠM ngày hệ thống ở FE rồi hoàn nguyên, sha mã nguồn khớp bản trước khi thử) · `118-hop-con-khach-cu` / `118-hop-con-khach-moi` (hộp con vẫn mở, không hồi quy).
**Giới hạn nói thẳng (1366):** khung lưới ~926 px < bảng (khối trái 500 + đêm 150 + nhóm phải 434 = 1084 px) ⇒ chế độ «hôm nay» vẫn có thanh cuộn ngang ~158 px (thấy Phòng → Khách · đêm hôm nay · Tiền DV · Tổng dính phải; «Đã TT» / «Số dư Folio» cuộn tới). Không thể thấy trọn mọi cột ở 1366 nếu giữ nguyên bề rộng cột hiện có — câu hỏi cho dev ở decisions #118.
Test: FE `reservation-grid-118.test.mjs` (17 ca: hàm thuần `shownNights` / `nightsView` / `legendKeys(only)` / `roomToolbarPlan` / `gridWidth` + nối dây) + sửa các ca nối dây cũ của 5 tệp test theo mã mới (ghim `nightCols` / `priceEditVisible` / bề rộng cột đêm); đột biến BẢN SAO 9/9 đỏ (đối chứng 0).

---

# v1 — bản thiết kế lại 2026-12-03 (LỊCH SỬ — dev duyệt 2026-12-03, các vòng DT-9…DT-24)

> **Trạng thái:** đề xuất của `pt-ui` 2026-12-03 (chế độ TRẢ NỢ / thiết kế lại cho màn ĐÃ CÓ MÃ). Dev chưa xem. Tệp RIÊNG cho hộp chi tiết; `ui-design.md` (hộp Tạo đơn) KHÔNG bị sửa. Khi chạy lại: sửa tại chỗ, không nhân bản mục.
> **Bản nhìn được (dev duyệt cái này):** `C:\Users\TRONG\AppData\Local\Temp\claude\3fb9f15a4b05abb1\d80a1b14-edc5-48e4-8001-0c2c7975ac2b\scratchpad\chi-tiet-don-mock.html`. Đây là tệp HTML tĩnh tự chứa. Màu, khoảng cách, bo góc và cỡ chữ lấy từ token lõi. Mở thẳng một trạng thái bằng địa chỉ có `#edit`, `#save`, `#pay`, `#info`, `#hist`, `#empty`, `#ro` hoặc `#loading`. Góc dưới phải có nút chuyển giữa Có dữ liệu, Rỗng, Đang tải và Chỉ xem.
> **Nguồn đã đọc:** bản đang chạy `FE/src/app/features/main/reservation/detail/reservation-detail.component.{html,ts}`; `screens.yaml` (`ReservationDialog`); `api.yaml`; `ui-design.md` mục 9.1; `_plan/lessons.md` #31; `features/F-06-01` (R-06-01-11…29, UI-06-01-1…9), `F-06-04` (R-06-04-15…18), `F-08-01` (R-08-01-4…19), `F-08-03` (R-08-03-1…14), `F-08-06` (R-08-06-2…12); DDL `ReservationRoom`, `ReservationRoomPrice`, `Transaction`; BE `ReservationService.Read.cs`, `FolioService.Read.cs`, `FolioBalanceView.cs`, `FolioOrderBalance.cs`, `IFolioTransactionView.cs`, các DTO `Reservation*DTO`, `ReservationService.Helpers.cs:159` (`LogAsync` ⇒ `adm.Log` Object `Reservation`, ObjectId = mã đơn); luật `_bmad/custom/fe/ux/kinds/detail-dialog.md`, `multi-tab-dialog.md`; lõi `platform/ui/simple-table`, `ui/tabs`, `ui/dialogs/dialog-header`, `ui/base/object-history.ts`, `modules/audit-log/activity-log/history/object-history-list.component.ts`, `theme/styles/_custom.scss`, `CHANGELOG.md` (2.37.0).

---

## 0. Vì sao màn này đi qua thiết kế
| Màn | Tiêu chí PHỨC TẠP | Số đo |
|---|---|---|
| M2 `ReservationDialog` (F-06-01 M2 + điểm vào F-06-03…15) | Màn nghiệp vụ chính: ≥ 2 khối, bảng dòng con có chọn nhiều dòng, nhiều tab. Dev yêu cầu thiết kế lại (2026-12-03) | 4 tab · lưới phòng-đơn × đêm (tới 500 dòng, có phân trang) · 13 thao tác phòng · 9 thao tác cấp đơn · 3 nguồn lịch sử |

## 0b. Yêu cầu UI của dev (tích luỹ) — hộp CHI TIẾT
Các dòng `DT-*` dưới đây là yêu cầu của dev cho riêng hộp này. Các dòng chung đã chốt cho mọi form nghiệp vụ nằm ở `ui-design.md` 9.1; phần tự kiểm các dòng đó ở mục 7b.

| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| DT-1 | Bố cục: dải đầu đơn CỐ ĐỊNH + tab. Dải gồm mã, trạng thái, đối tác · nhóm giá, người đặt, lưu trú, tiền (tổng · đã cọc/đã trả · còn lại = số dư Folio) và nút hành động cấp đơn | dev 2026-12-03, lượt giao 1 | mới — đạt trong bản vẽ (2.1, 2.2) |
| DT-2 | Bốn tab: Phòng & giá · Thanh toán · Lịch sử · Thông tin đơn (AI đề xuất thứ tự và tên tốt nhất kèm lý do) | dev 2026-12-03 | mới — đạt; đổi thứ tự `[AI-PROPOSED]` (2.3, UI-06-01-11) |
| DT-3 | Giá là LƯỚI phòng-đơn × đêm: cột đầu đóng băng, cột tổng ở cuối; tô phân biệt giá tay / khác giá chuẩn / đã ghi Folio; thuê giờ thể hiện hợp lý; đơn tới 500 phòng có phân trang | dev 2026-12-03 | mới — đạt (2.4); #118: mặc định MỘT đêm + «Xem tất cả lược đồ giá» (v2.20) |
| DT-4 | CHỌN PHÒNG là trọng tâm. Chọn phòng ⇒ thấy khách trong phòng + thao tác phòng. KHÔNG đặt 9 nút chữ trên mỗi dòng | dev 2026-12-03 | mới — đạt (2.4.4) |
| DT-5 | Tab Thanh toán CHỈ XEM: giao dịch thanh toán / đặt cọc / hoàn tiền / công nợ (PaymentKind 0..3), kể cả cọc lúc tạo đơn ở sổ quỹ chung trang 1; tổng theo loại; có liên kết mở Folio | dev 2026-12-03 | mới — đạt (2.5) |
| DT-6 | Tab Lịch sử: nhật ký thao tác của đơn (`adm.Log`, dòng thời gian) + lịch sử đổi phòng (moves) + nhật ký hàng loạt (batchLog); có gộp và lọc theo loại | dev 2026-12-03 | mới — đạt (2.6) |
| DT-7 | Lưới giá là LƯỢC ĐỒ GIÁ SỬA ĐƯỢC theo TỪNG ĐÊM. Giá chụp lúc tạo, nên đổi bảng giá danh mục không ảnh hưởng. Sau khi đổi nhóm khách, người dùng tự sửa từng đêm. Hỗ trợ chọn nhiều ô / cả dòng để áp một giá và «tra lại theo bảng giá». Giữ ràng buộc của R-06-04-17. Ô khoá phải cho thấy vì sao khoá | dev 2026-12-03, bổ sung qua điều phối | mới — đạt trong bản vẽ (2.4.5). Đổi nghiệp vụ R-06-04-17 ⇒ dev chốt (UI-06-01-14); #118: Sửa giá CHỈ ở chế độ xem tất cả (v2.20) |
| DT-8 | Lưới có chế độ «Sửa giá» bật / tắt cho cả lưới, lưu MỘT lần, hiện tổng chênh lệch, phân biệt ô sửa được / khoá / giá tay / đang sửa chưa lưu | dev 2026-12-03, bổ sung qua điều phối | mới — đạt (2.4.5); #118: chỉ vào được từ chế độ xem tất cả (v2.20) |
| DT-9 | Hộp LUÔN FULL chiều cao: dải đầu cao cố định, vùng tab giãn tới ĐÁY hộp (kể cả ít dòng / tab trống); không mảng xám thừa dưới đáy. Tính bằng flex, KHÔNG trừ số cứng / max-height | dev 2026-12-03 (ảnh 26.png, vòng 5) | đạt (ui-snap 1366 + 1920) — `mat-dialog-content.rv-content` cột flex, `.rv-fill` |
| DT-10 | Khung lưới phòng × đêm giãn SÁT đáy, cuộn dọc + ngang bên trong; tiêu đề dính trên, hàng «Tổng theo đêm» dính ĐÁY KHUNG (ít dòng vẫn ở đáy); chú thích + phân trang một hàng ngay dưới khung; panel phải cao bằng vùng chính, cuộn trong | dev 2026-12-03 (vòng 5) | đạt — hàng đệm cuối thân bảng (ResizeObserver) |
| DT-11 | Hàng công cụ trên lưới = khuôn `g-list-toolbar` của trang danh sách: chip trạng thái `status-chips--flush` KHÔNG ghi đè style, nút sm pill bên phải (Tìm · Sửa giá); không ô có nhãn nổi trên hàng | dev 2026-12-03 (vòng 5) | đạt bằng cùng khuôn (`.rv-top`) — `g-list-toolbar` chỉ vẽ khi có AdvancedSearchController và không có khe nút phải (GAP lõi) |
| DT-12 | Cột dính TRÁI «Phòng-đơn» 340 px và cột dính PHẢI «Tổng»; nền đặc theo trạng thái dòng, bóng khi còn nội dung phía sau; cột đêm cố định 110 px (không giãn) | dev 2026-12-03 (vòng 3–4) | đạt; #118: 150 px ở chế độ «hôm nay» (v2.20) |
| DT-13 | Ô «Phòng-đơn» MỘT dòng: [☐] mã phòng · pill · loại · khách/sức chứa (0 khách ⇒ tông warn + tooltip «Chưa có khách»); KHÔNG mã phòng-đơn nội bộ; không cắt giữa từ ở trường hợp thường | dev 2026-12-03 (vòng 4–5) | đạt |
| DT-14 | Mở hộp tự cuộn ngang tới HÔM NAY mà cột hôm nay KHÔNG bao giờ bị cột dính che: hôm nay là đêm đầu / ngoài khoảng ⇒ đầu lưới; còn lại chừa một đêm trước ngay sau cột dính | dev 2026-12-03 (vòng 5) | đạt — `todayScrollLeft` + `todayVisible` (test 4 ca); #118: chỉ chế độ «tất cả» (v2.20) |
| DT-15 | Mọi control CÓ SẴN ở lõi (phân trang, thanh công cụ, chip, ô tìm, footer bảng…) dùng ĐÚNG control lõi như trang danh sách; chỉ tự dựng khi lõi KHÔNG có và ghi lý do. Phân trang = `g-table-footer` + `mat-paginator footer-paginator`; chọn lô = SelectionModel của footer («Thao tác lô (n)», ✕ Bỏ chọn); chú thích ở khe `footer-idle` | dev 2026-12-03 (vòng 5) | đạt (ui-snap 1366 + 1920: footer một hàng) — tự dựng còn lại: hàng công cụ `.rv-top` (khuôn g-list-toolbar, lõi chặn — DT-11) |
| DT-17 | Các thuộc tính của phòng-đơn là CỘT riêng thẳng hàng (☐ · Phòng · Trạng thái · Loại phòng · Khách), cùng dính trái thành MỘT khối (nền đặc theo trạng thái dòng, bóng khi cuộn); nội dung ô dùng builder / lớp lõi (`g-status g-status--sm`, `g-cluster` + `mat-icon.g-icon-baseline`, chữ mặc định của `g-simple-table` cho Loại phòng), KHÔNG ghi đè cỡ icon / font của lõi; «Giá tay» / «Cần xếp lại» = icon có tooltip trong cột Phòng; panel không mã phòng-đơn nội bộ; một khoảng chuẩn (`g-stack--lg`) giữa dải đầu và tab | dev 2026-12-03 (ảnh 27.png, vòng 6) | đạt (ui-snap 1366 + 1920) — khối dính 5 cột tự quản bằng CSS vì lõi chỉ có `stickyFirstColumn` (GAP-6) |
| DT-16 | Tab kiểu FOLDER của lõi (`g-tabs variant="folder"`): tab đang chọn nối liền khung nội dung, khung giãn tới đáy | dev 2026-12-03 (vòng 5) | đạt — không ghi đè style tab (chỉ `box-sizing` của thân tab để chiều cao 100% không tràn đáy) |
| DT-18 | Vòng 7 (dev, chỉ 1920): (1) nút chính bảng điều khiển THEO ĐIỀU KIỆN — Check-in bị chặn vì lý do máy khách biết (đơn tạm giữ · ngày nhận ≠ ngày hệ thống · chưa có khách · khách thiếu giấy tờ — cùng thứ tự máy chủ) thì HIỆN nhưng khoá, tooltip = lý do (cùng câu với dòng cảnh báo); chưa có khách ⇒ «Khách mới» là nút chính; lý do không có thao tác gỡ ở panel ⇒ không tô đặc nút nào [AI-PROPOSED]; (2) nút panel MỘT hàng: nút chính + nút phụ vừa ngân sách bề rộng, còn lại vào ⋮; (3) tiêu đề cột canh theo nội dung (chữ trái · số phải — Khách «0/2» · ô chọn giữa), tiêu đề đêm theo cột số; (4) dải đầu chia `1fr 1fr 1.2fr 1.8fr`, không lặp «Nhóm: x» khi trùng tên đối tác; (5) dưới Số dư Folio: «Đã cân» / «Chưa ghi Folio» (0 vì chưa ghi gì — không tô xanh); (6) chip Huỷ / Không đến có số (gộp 0 ⇒ 0; gộp > 0 ⇒ đếm riêng bằng SearchRooms); (7) cảnh báo sức chứa «2 khách > sức chứa 1 (Standard đơn)»; (8) tiêu đề đêm MỘT dòng, hôm nay «T3 01/12 •» + tông + title «Hôm nay» | dev 2026-12-03 (vòng 7) | đạt (ui-snap 1920) — tông / title tiêu đề hôm nay gắn sau khi bảng vẽ vì lõi chưa có lớp / tooltip cho tiêu đề cột (GAP-5); sức chứa đọc số từ câu máy chủ (đề nghị BE trả `capacity`); số riêng Huỷ / Không đến tốn 2 lượt SearchRooms khi gộp > 0 (đề nghị GetRoomCounts trả riêng) |
| DT-19 | Vòng 8 (dev «làm»): «Khách mới» đã là NÚT CHÍNH của panel ⇒ ẩn nút chữ «Khách mới» trùng ở đầu khu Khách (giữ «Khách cũ»); nút chính khác ⇒ nút chữ hiện như cũ | dev 2026-12-03 (vòng 8) | đạt (ui-snap 1920 + test + đột biến) — điều kiện đọc CÙNG kế hoạch nút `roomPlan.primary` |
| DT-20 | **LUẬT (dev chốt 2026-12-04): «LUÔN LUÔN ƯU TIÊN hiển thị validate CHUẨN FORM»** — mọi hộp mở từ hộp chi tiết (Sửa đơn, Thêm / Sửa phòng, đổi nhóm / đối tác / loại phòng, Khách, Check-in / Check-out / Huỷ, hộp lưu giá…): luật gắn được vào ô = validator của control, lỗi trên CHÍNH ô; không hộp `g-note--error` cho lỗi thuộc ô; lỗi máy chủ có `field` ⇒ đúng ô (khung chung `ReservationWriteBase.write` đặt `server` lên ô trước khi rơi về dải lỗi đầu hộp). Hộp lỗi chỉ cho chặn nghiệp vụ của kiểm trước / lỗi máy chủ không field | dev 2026-12-04 | đạt (mã + test + đột biến M75) — chi tiết ui-design.md 9.1 dòng 37 |
| DT-21 | **Dev chốt 2026-12-04 (decisions #100 B): «Phải hiển thị TRẠNG THÁI ở màn chi tiết»** — dải đầu thêm ô ĐẦU hẹp «Trạng thái đơn»: pill cùng bảng / màu với cột Trạng thái của danh sách (`RESERVATION_STATUS_PILL`, nhãn ngắn) + dòng phụ đếm phòng-đơn theo trạng thái («1 đang ở · 2 đã đặt», bỏ số 0 — GetRoomCounts); BỎ pill ở đầu hộp (một chỗ, khỏi lặp); 5 ô tỉ lệ 0.8 · 1 · 1 · 1.1 · 1.7. Menu ⋮ / thẻ Thông tin đơn: «Đổi nhóm» GỘP vào «Đổi đối tác» (decisions #100 A). | Đạt (mã + test nối dây) — ảnh 1920 xem báo cáo |
| DT-22 | **Dev chốt 2026-12-04 (ảnh 30.png) — lưới giá D1:** đơn ít đêm (bảng hẹp hơn khung) ⇒ cột «Tổng» GIÃN lấp phần còn lại (tối thiểu 130 px), luôn dính mép phải; nhiều đêm ⇒ như cũ (cuộn ngang) | dev 2026-12-04 | Đạt (mã + test node — chưa chụp): `detail/…component.ts` `.g-table-lite { width: max(100%, var(--rv-grid-w)) }`, cột `total` không khai bề rộng (bảng fixed ⇒ nhận phần dư; 130 px nằm trong `gridWidth`); `scripts/tests/reservation-time-window.test.mjs` · **v2 (2026-12-04):** ảnh màn thật cho thấy khoảng trắng ~600 px giữa đêm cuối và Tổng ⇒ đề xuất phần dư vào cột «Loại phòng», Tổng vẫn sát mép phải (V2-7, chờ dev UI-06-01-18) |
| DT-23 | **D2:** bỏ «đoạn dư» — dải trống chứa thanh cuộn ngang giữa hàng «Tổng theo đêm» và chân bảng: thanh cuộn sát / phủ đáy lưới, không chiếm thêm hàng | dev 2026-12-04 | Đạt GẦN NHẤT (GAP lõi): thanh cuộn gốc của trình duyệt luôn chiếm chỗ (không phủ được — lõi chưa có thanh cuộn phủ); làm: thanh mảnh, RÃNH cùng nền hàng «Tổng theo đêm» ⇒ liền một dải với hàng tổng, không còn dải trắng riêng; ít đêm ⇒ không có thanh cuộn (DT-22). Phiếu lõi đề xuất: thanh cuộn ngang phủ (overlay) cho `g-simple-table` |
| DT-24 | **D3:** bỏ `border-bottom` dưới hàng chip lọc (đang thành hai đường kẻ với viền trên bảng) — chỉ giữ một đường | dev 2026-12-04 | Đạt (mã + test node — chưa chụp): `.rv-top { border-bottom-width: 0 }`, bỏ `border-top: 0` của khung bảng ⇒ đường duy nhất = viền trên của bảng |
| DT-25 | **Dev 2026-12-04:** «màn view chi tiết đơn … chụp ảnh rồi thiết kế lại UI UX tốt hơn» — tiêu chí «giải pháp dùng cái sẵn có, không vẽ chức năng phức tạp, người dùng cuối càng đơn giản càng tốt; nhiều phần mềm khách sạn trên thế giới làm rất đơn giản mà nhiều người dùng» (4 ảnh 1920 qua điều phối) | dev 2026-12-04, qua điều phối | mới — bản **v2** ở đầu tệp (V2-1…V2-18), chờ dev duyệt; v2 đề xuất đổi DT-22 (UI-06-01-18) và câu dưới Số dư của DT-18 (5) (UI-06-01-16) |
| DT-26 | **Dev 2026-12-25:** sau khi sửa bảng giao dịch của Màn Folio (Folio #93) — «giữ nhãn «Phí», sửa luôn tab Giao dịch của đơn đặt phòng» ⇒ tab «Giao dịch» cùng kiểu: bỏ cột số tiền «Thuế & phí», thêm cột «Phí» (chú thích đầu cột «Phí phục vụ (%)») · «Thuế» ghi PHẦN TRĂM, dòng thanh toán để trống như SL / Đơn giá; hàng tổng không cộng lẫn dịch vụ với thanh toán: «Tiền DV (n dòng)» = Giảm giá + Tổng của các dòng dịch vụ đang hiện, đang bấm chip «Thanh toán» thì «Tiền thanh toán (n dòng)»; lọc theo phòng giữ nhãn ba số của phòng. Máy chủ trả thêm thuế suất + tỷ lệ phí phục vụ của từng dòng | dev 2026-12-25 (decisions #170) | đã áp màn thật 2026-12-25 — ảnh `.local/ui-snap/res-tx-tab-20261225-b/` (1366 · 1920) và `res-tx-tab-20261225/` (ba chế độ chip): tiêu đề «Phí» · «Thuế» đủ chữ, hàng tổng «Tiền DV (1 dòng)» / «Tiền thanh toán (1 dòng)», dòng nhóm trải đúng ô; sau khi dựng lại + khởi động lại API dev (dev cho phép 25/12) chụp lại `.local/ui-snap/res-tx-tab-20261225-c/`: dòng dịch vụ ghi «Phí» 0% (mờ) · «Thuế» 8%, dòng thanh toán để trống; chờ dev xem |

## 0c. Nguồn đã nhìn
- Có xem doc-v3 bằng `ui-snap` (FE PMS dev chạy ở `https://localhost:4900`). Đã xem ví dụ `simple-table-matrix` (ảnh `E:\CongViec\0.Core\.local\ui-snap\20261203-1727\doc-v3-data-1366-focus.png`). Lưới ma trận của lõi có cột đầu dính, tiêu đề hai dòng nhóm theo tuần và nền ô theo `cellTone`.
- Bản vẽ HTML đã chụp bằng Chrome headless ở 1366×768 và đã xem từng ảnh: thư mục `…\scratchpad\snap\` (`main`, `edit`, `save`, `pay`, `info`, `hist`, `empty`, `ro`).
- Chưa xem ảnh màn THẬT đang chạy (hộp cần đăng nhập). Không có ảnh phần mềm cũ hay bản vẽ của dev cho màn này. Bố cục được thiết kế từ mô tả của dev, mã đang chạy và mẫu sống.

## 1. Người dùng và việc chính
- **Actor:** Lễ tân / trưởng ca, có thu ngân xem cùng. Ngồi ở quầy, dùng máy bàn hoặc laptop; màn 1366×768 phổ biến. Dùng chuột là chính; phím dùng cho tìm và nhập giá.
- **Việc theo tần suất:**
  1. Mở đơn, **tìm phòng-đơn rồi làm thao tác kế tiếp**: Xếp phòng → thêm khách → Check-in → Đổi phòng → Check-out. Đây là việc nhiều lần mỗi ca.
  2. **Đọc tiền** khi khách hỏi đã cọc bao nhiêu, còn bao nhiêu. Việc này thường đi kèm Check-in / Check-out.
  3. **Sửa giá đêm** sau thoả thuận với khách hoặc đại lý, hoặc sau khi đổi nhóm nguồn khách. Ít lần nhưng rủi ro tiền.
  4. **Tra lịch sử** khi có khiếu nại («ai đổi phòng tôi?», «sao giá đêm 07 khác?»).
  5. Sửa thông tin đơn: hiếm.
- **Lỗi hay gặp với bản đang chạy:** 9 nút chữ trên mỗi dòng nên dòng rất dài, khó tìm nút. Giá và khách nằm dưới bảng phòng, phải cuộn mới thấy. Không thấy tiền của đơn. Lịch sử đổi phòng chỉ xem được theo từng phòng. Lược đồ giá chỉ là danh sách dọc của MỘT phòng.

## 1b. Bối cảnh và chuẩn ngành `[AI-PROPOSED]` (mẫu thiết kế chung, không viện dẫn sản phẩm)
| Mẫu thường gặp ở PMS khách sạn | Vì sao dễ dùng | Áp dụng ở đây |
|---|---|---|
| Đầu hồ sơ đặt phòng cố định: mã, trạng thái, khách, ngày ở, số dư | Trả lời ngay «đơn nào, của ai, ở mấy hôm, nợ bao nhiêu» mà không phải bấm | Dải đầu 4 ô (2.2) |
| «Rate grid / daily rate breakdown» theo phòng × ngày, ô giá sửa được trong khung «Edit rates» rồi lưu kèm lý do | Thấy cả lược đồ giá một lần, đối chiếu từng đêm với khách | Lưới phòng-đơn × đêm + chế độ Sửa giá (2.4) |
| Danh sách phòng của đơn nhóm + khung chi tiết phòng bên phải (master–detail) | Một chỗ cho thao tác phòng; dòng gọn | Bảng điều khiển phòng đang chọn (2.4.4) |
| Nút «bước kế tiếp» theo trạng thái (Assign / Check-in / Check-out) nổi bật, thao tác hiếm vào menu | Giảm bấm nhầm, giảm tải mắt | 1 nút chính + ≤ 2 nút phụ + menu ⋮ |
| Tab «Payments / Deposits» chỉ xem + nút sang Folio để ghi | Tách «xem» và «ghi tiền», tránh ghi sai chỗ | Tab Thanh toán (2.5) |
| Nhật ký hoạt động gộp theo ngày, lọc theo loại | Trả lời khiếu nại nhanh | Tab Lịch sử (2.6) |

## 2. Thiết kế — `dialog-fullscreen`, KHÔNG footer (`detail-dialog.md` «Footer theo cỡ hộp», UL10)

### 2.0 Sơ đồ khối (1366×768; số px là ước lượng, xem 7c)
```
┌ g-dialog-header (56) ─────────────────────────────────────────────────────────────────────────────┐
│ 🏨 Đơn BK-2026-000318 [Đang ở] [★ 1 khách VIP] [Chỉ xem*]          (Folio) (+ Thêm phòng) (⋮) [Sửa đơn] ✕ │
├───────────────────────────────────────────────────────────────────────────────────────────────────┤
│ ┌ DẢI ĐẦU ĐƠN (.g-card, 4 ô, ~86) ──────────────────────────────────────────────────────────────┐ │
│ │ Đối tác · nhóm giá │ Người đặt          │ Lưu trú · theo ngày     │ Tiền của đơn                      │ │
│ │ Vietravel – CN ĐN  │ Nguyễn Minh Anh    │ T7 05/12 → T4 09/12 · 4đ │ Tiền phòng DK │ Đã thu │ Số dư Folio │ │
│ │ Đại lý lữ hành     │ 0912… · email      │ 4 phòng · 7 khách        │ 17.350.000    │6.300.000│ −3.750.000  │ │
│ └────────────────────────────────────────────────────────────────────────────────────────────────┘ │
│ ┌ g-tabs pill bar (48) ─ [Phòng & giá 4] [Thanh toán 4] [Thông tin đơn] [Lịch sử 9]   Ngày HT: CN 06/12 ┐ │
│ │ TAB Phòng & giá: .g-sidebar  ( lưới  minmax(0,1fr) │ 340px panel phòng )                         │ │
│ │ ┌ chips trạng thái + tìm + (Sửa giá) ─────────────────────┐ ┌ P.301 [Đang ở]               ┐ │ │
│ │ │☐│Phòng-đơn (dính)    │T7 05/12│CN 06/12│T2 07│T3 08│Tổng│ │ [Check-out] (Đổi phòng)(Sửa)(⋮) │ │ │
│ │ │☐│P.301 Đang ở        │✓1.350k │1.200k  │…    │…    │4,95tr│ │ Lưu trú: nhận / trả / đêm / tiền │ │ │
│ │ │☐│P.302 Giá tay       │✎✓1.050k│✎1.050k │…    │…    │…   │ │ Khách (2) [Khách cũ][Khách mới]  │ │ │
│ │ │ …                     (thân lưới tự cuộn)              │ │  AN Nguyễn Minh Anh ★  ⋮          │ │ │
│ │ │ Tổng theo đêm (dính đáy)                                │ │  HT Trần Thu Hà        ⋮          │ │ │
│ │ └ chú giải màu · phân trang 50/trang ──────────────────────┘ └──────────────────────────────────┘ │ │
│ └────────────────────────────────────────────────────────────────────────────────────────────────┘ │
└───────────────────────────────────────────────────────────────────────────────────────────────────┘
```

| Khối | Vị trí | Nội dung | Thứ tự mắt / Tab | Trạng thái | Ví dụ doc-v3 / mẫu |
|---|---|---|---|---|---|
| A. Đầu hộp | hàng 1, cố định | Tên đơn · `title-suffix` (pill trạng thái đơn, badge VIP, badge «Chỉ xem») · `[actions]` | 1 | đang tải: pill xương | `dialog-parts/dialog-parts-title-suffix`, `toolbar/g-header-actions` |
| B. Dải đầu đơn | hàng 2, cố định | 4 ô: Đối tác · nhóm giá / Người đặt / Lưu trú / Tiền | 2 (chỉ đọc, không nhận Tab) | đang tải: 4 khối xương; đơn rỗng: tiền = 0, «Sạch» | `screens/screens-workspace` (băng đầu `.g-grid-3` → 4 ô), `cards/cards-stat-light` |
| C. Thanh tab | hàng 3 | 4 tab có icon + badge số; bên phải «Ngày hệ thống» | 3 | — | `tabs/tabs-badge`, `pattern-multi-tab-dialog/multitab-skeleton` (`g-tabs variant="pill" styleClass="tabs-pill--bar" lazy preserveContent`) |
| D. Thân tab | lấp phần còn lại; THÂN TAB tự cuộn, hộp không cuộn | 2.4–2.7 | 4… | theo tab | `multi-tab-dialog.md` «Khung 1·2» (thân không cuộn, tab tự cuộn) |

### 2.1 Đầu hộp (`g-dialog-header`)
- **Tiêu đề:** `Đơn {bookingReference}`, icon `hotel`.
- **`[title-suffix]`:** (1) pill trạng thái đơn `.g-status` theo `Reservation.Status` (Đã đặt `info` · Đang ở `success` · Đã trả `neutral` · Huỷ / NoShow `error`), dùng CÙNG builder nhãn với lưới (`detail-dialog.md` «Hàng chi tiết dùng CHUNG nhãn»). (2) Khi `GetHighlightedGuests` có dòng: `g-badge--warn` «★ n khách VIP», bấm được (`g-badge--btn`) ⇒ popover liệt kê họ tên · hạng · phòng-đơn (R-06-01-18). Badge này THAY cho các dải `g-note` VIP hiện tại. (3) «Tạm giữ đến dd/MM HH:mm» (`g-badge--warn`, đỏ khi `IsHoldOverdue`). (4) Chỉ xem: «Chỉ xem» (`neutral`) khi `ReadOnly`; khi đổi khách sạn thì `g-status--error` có `role="alert"` và chữ «Khách sạn đã đổi — chỉ xem» (A-146).
- **`[actions]`** (D2; nút `sm pill`; chỉ hiện khi đủ quyền và đơn không chỉ xem, đúng như mã đang chạy):
  - Nút riêng: `Folio` (viền, icon `receipt_long`, quyền `Folio/Index`) · `Thêm phòng` (viền, `AddRoom`) · menu ⋮ · `Sửa đơn` (primary, `Edit`, CUỐI cụm — E3).
  - Menu ⋮ (`out: false`), chia nhóm: **Đơn** — Đổi đối tác… (`ChangePartner`; đổi nhóm giá nằm trong hộp này — bỏ mục riêng 28/12/2026, A-243). **Phòng** — Thêm nhiều phòng…, Xếp phòng tự động…, Nhập khách từ Excel…. Cuối: Xuất danh sách phòng (`Export`, khoá khi vượt `ExportLimit`), Tải lại.
  - **Không có** nút «Lịch sử» ở đầu hộp vì đã có tab Lịch sử (khác D1 — mục 3, KH-2).
- Lý do thứ tự `[AI-PROPOSED]`: Folio là nơi thu tiền hay dùng nhất khi Check-in / Check-out, nên đặt ngoài. Thêm phòng là việc ghi hay gặp thứ hai. Đổi đối tác / nhóm giá là thao tác nhạy cảm và hiếm, nên vào menu.

### 2.2 Dải đầu đơn (khối B) — `section.g-card` một hàng, 4 ô ngăn bằng vạch dọc
> **ĐỔI 2026-12-04 (DT-21, decisions #100 B):** thêm ô ĐẦU «Trạng thái đơn» (DT-21 — pill `RESERVATION_STATUS_PILL` + «1 đang ở · 2 đã đặt», bỏ số 0) ⇒ dải 5 ô; pill trạng thái ở đầu hộp (2.1) bỏ.
| Ô | Dòng 1 (đậm) | Dòng 2 (nhỏ) | Nguồn |
|---|---|---|---|
| Đối tác · nhóm giá | `partnerName` | `partnerGroupName` · nguồn `bookingStatusName` | GetById |
| Người đặt | `ordererFullName` (`OrdererAnonymized` ⇒ «Đã ẩn danh», muted) | `ordererPhone` (mono) · `ordererEmail`; quá dài thì cắt «…» và có `title` | GetById |
| Lưu trú · hình thức thuê | `Arrival → Departure` (thứ + ngày) · n đêm (thuê giờ: «n giờ») | `total` phòng · tổng khách (NL, TE, EB) | GetById + GetRoomCounts |
| Tiền của đơn | 3 số: **Tiền phòng dự kiến** · **Đã thu** · **Số dư Folio** | dưới mỗi số: «Đã ghi Folio x» · «trong đó cọc y» · «Âm = khách đang dư tiền» | **BE mới B3** (mục 4) |

- Màu Số dư Folio theo R-08-01-6: 0 xanh, dương đỏ (khách còn nợ), âm cam (khách dư). Màu luôn đi kèm chữ.
- Mỗi số có ⓘ (`labelTooltip`) giải thích cách tính. Đặc biệt «Số dư Folio» KHÔNG phải «tổng − đã thu» (R-08-01-7) `[AI-PROPOSED]`.
- Khi đang sửa giá, dải đầu vẫn hiện số ĐÃ LƯU; chênh lệch nháp chỉ ở thanh lưu dưới lưới.
- Dải đầu KHÔNG chứa `g-note`. Mọi cảnh báo ở đây là badge cạnh tiêu đề (luật `multi-tab-dialog.md` «Cấm box g-note nằm ngang trên tab»).
- Người không có quyền xem tiền: ô Tiền hiện «—» kèm ⓘ «Cần quyền …» `[NEEDS CONFIRMATION: quyền xem tiền — UI-06-01-13]`.

### 2.3 Thanh tab — tên, thứ tự, cấu hình
| # | Tab (icon) | Badge | `g-tabs` | Vì sao ở vị trí này |
|---|---|---|---|---|
| 1 | **Phòng & giá** (`bed`) | tổng phòng-đơn | `lazy preserveContent`. Giữ trang lưới, lựa chọn lô, phòng đang chọn và NHÁP sửa giá; vào lại tab thì nạp lại lưới nếu không có nháp | Việc nhiều nhất (DT-4); mở hộp là vào thẳng |
| 2 | **Thanh toán** (`payments`) | số giao dịch hiệu lực | `lazy` (vào lại thì nạp mới) | Đọc tiền đi kèm Check-in / Check-out |
| 3 | **Thông tin đơn** (`description`) | — | mặc định | Ít đọc vì dải đầu đã tóm; sửa hiếm |
| 4 | **Lịch sử** (`history`) | tổng mục | `lazy` | Tra khiếu nại / kiểm toán, ít nhất |

`[AI-PROPOSED]` Đổi chỗ «Lịch sử» và «Thông tin đơn» so với thứ tự dev nêu. Lý do: tần suất (Thông tin đơn có nút Sửa, Đổi đối tác, Đổi nhóm giá — vẫn là nơi làm việc); và quy ước chung đặt lịch sử / nhật ký ở CUỐI. Dev chọn ở UI-06-01-11.

Bên phải thanh tab có «Ngày hệ thống: CN 06/12/2026». Ngày này là mốc khoá giá (R-06-04-17) và mốc của nhãn «hôm nay» trên lưới.

### 2.4 Tab 1 — Phòng & giá
Bố cục `.g-sidebar`: cột trái là lưới, chiếm `minmax(0, 1fr)`; cột phải là bảng điều khiển phòng rộng 340 px (`layout/layout-split`). Dưới 1180 px, bảng điều khiển xuống dưới lưới.

#### 2.4.1 Thanh công cụ (một hàng, 32 px)
- **Trái:** chip trạng thái có số (`g-status-chips`, `chips/status-chips-basic`; số từ `GetRoomCounts`): Tất cả · Đã đặt · Đang ở · Đã trả · Huỷ/NoShow · Chưa xếp (chấm cam) · Chưa có khách. Bấm chip = lọc ở máy chủ (`SearchRooms` Status / Unassigned / NoGuest — R-06-01-13). Lọc Loại phòng, Tầng và «Gán phòng đang bị khoá» vào popover «Lọc khác» `[AI-PROPOSED]`.
- **Phải:** ô tìm «Phòng / tên khách» (Keyword ≤ 100 ký tự) · nút `Sửa giá` (viền, icon `edit`). Nút này chỉ hiện khi có quyền `EditRoomPrice`, đơn không chỉ xem và trang có ít nhất một phòng thuê ngày.
- **Có dòng được tick:** thanh công cụ ĐỔI thành thanh lô (giữ đúng chiều cao 32 px, luật 21): «Đã chọn n / {CF-10}» + nút cho từng thao tác lô hợp lệ, có số đếm (`batchOpVisible`, `batchOpCount` như mã đang chạy) + «Bỏ chọn».

#### 2.4.2 Lưới phòng-đơn × đêm (`g-simple-table` dạng ma trận — `table/simple-table-matrix`)
| Cột | Rộng | Nội dung | Ghi chú |
|---|---|---|---|
| ☐ | 40 | `ct-checkbox` chọn lô; chỉ có ở dòng `batchSelectable` | dính trái |
| **Phòng-đơn** | 220 | Dòng 1: `P.{roomCode}` đậm, hoặc «⚠ Chưa xếp phòng» (cam). Pill trạng thái `.g-status--sm`. Pill «Giá tay» khi `IsDefaultPrice = false`. Huy hiệu «Cần xếp lại» khi `NeedsReassign`. Dòng 2 (muted): `#{id} · {roomTypeName} · 👤 khách/sức người`; «chưa có khách» màu cam | `stickyFirstColumn`. Ô này chứa một `g-button type="text"` vô hình làm điểm vào cho bàn phím (luật `rowClickable`) |
| **Mỗi đêm** | 112 | Giá đêm (nguyên đồng, `tabular-nums`, căn phải) + dấu trạng thái 14 px. Tiêu đề hai dòng: nhóm «Tháng 12/2026 · giá / đêm (VND, đã gồm thuế phí)», rồi «T7 / 05/12». Cột ngày hệ thống tô nhạt + chữ «hôm nay» | cột sinh lúc chạy từ `[minNight, maxNight]` của trang (`group` theo tháng) |
| **Tổng** | 130 | Tổng đêm hiệu lực của dòng. Khi đang sửa có thêm dòng chênh lệch nhỏ (±) | |
| Hàng tổng | — | «Tổng theo đêm» + tổng mỗi cột + tổng chung | `footer` dính đáy |

**Tô ô (`cellTone`; luôn kèm biểu tượng — màu không là kênh duy nhất):**
| Trạng thái đêm | Tông | Biểu tượng | Nguồn dữ liệu |
|---|---|---|---|
| Giá bảng giá chốt lúc tạo | không tô | — | mặc định |
| Giá tay | `primary` (nhạt) | ✎ `edit` | `ReservationRoom.IsDefaultPrice = false` hôm nay (cả phòng). Theo đêm cần cờ mới `IsManual` (BE B2) |
| Đã ghi tiền phòng vào Folio | `success` | ✓ `check_circle` | **BE mới B1** `isPosted`: có `ROOM_DAY` hiệu lực cùng `UseReservationRoomId` và `DateSystem` = đêm, không ở trang 100, chưa huỷ (R-08-06-5, 12) |
| Khác giá bảng giá hiện hành | (không tô) | `≠` nhỏ + tooltip «Bảng giá hiện hành: x» | TUỲ CHỌN B1 `ratePrice`. Hoãn nếu tốn truy vấn — UI-06-01-15 |
| Đêm trước ngày hệ thống, chưa ghi | chữ muted | — | so `Date < systemDate` |
| Ngoài thời gian ở của phòng-đơn | `muted` | «—» | không có dòng giá |
| Đêm đã bị cắt (`IsEffective` false) | KHÔNG hiện (R-06-01-15) | — | — |
| Thuê giờ | dòng một ô «Theo giờ · n giờ · tính khi Check-out» trải ở cột đêm nhận; các cột khác «—» muted | `schedule` | không có `ReservationRoomPrice` (BR-M06-050). Lõi chưa có colspan theo dòng ⇒ GAP-1 |

- **Chú giải** dưới lưới (một hàng `g-text--xs muted`), giống ví dụ ma trận của lõi.
- **Số đêm nhiều:** lưới cuộn ngang trong khung, cột Phòng-đơn và cột tổng đứng yên. Ở 1366 px thấy được khoảng 5 đêm cùng lúc (mục 7c). Đơn dài hơn 14 đêm có thêm nhóm nút «‹ Tuần trước · Tuần sau ›» ở tiêu đề nhóm `[AI-PROPOSED]`.
- **Phân trang:** 50 dòng / trang (20 / 50 / 100) ở máy chủ, `g-table-footer` bên phải dưới lưới. Thân lưới tự cuộn dọc; tiêu đề và hàng tổng dính.
- **Dòng đang chọn:** `rowTone: 'primary'` + vạch trái 3 px ở ô Phòng-đơn. Mở hộp thì chọn sẵn dòng đầu.
- **Trạng thái:** đang tải ⇒ `g-skeleton [rows]="6"`. Lỗi ⇒ `g-error-state` + Thử lại (`reservation.room.loadError`). Đơn chưa có phòng ⇒ `g-empty-state` «Đơn chưa có phòng-đơn» + nút Thêm phòng (nếu có quyền). Lọc không khớp ⇒ `g-empty-state` + «Xoá bộ lọc». Đổi khách sạn ⇒ lưới giữ nguyên, không nạp lại, ẩn ô chọn lô và nút Sửa giá.

#### 2.4.3 Một lưới hay hai bảng? `[AI-PROPOSED]`
Lưới ma trận THAY bảng phòng 10 cột đang chạy. Các cột cũ được chuyển chỗ như sau:
- Mã, loại, phòng, trạng thái, số khách ⇒ ô Phòng-đơn.
- Nhận, trả, số đêm, giờ thực tế, bữa sáng, khách đại diện, số dư Folio phòng ⇒ bảng điều khiển phòng.

Xuất Excel vẫn giữ đủ cột R-06-01-19. Nếu dev muốn xem dạng bảng, có thể thêm nút chuyển «Lưới giá | Danh sách» (UI-06-01-12).

#### 2.4.4 Bảng điều khiển «Phòng đang chọn» (cột phải, 340 px) — trả lời DT-4
| Phần | Nội dung | Control |
|---|---|---|
| Đầu (nền `surface-container-low`) | `P.301` (chữ 18) + pill trạng thái; dòng nhỏ «Phòng-đơn #1021 · Deluxe Double · Tầng 3» | `.g-cluster` |
| **Thanh thao tác phòng** (`role="toolbar"`) | **MỘT nút chính theo trạng thái** · tối đa 2 nút phụ · menu ⋮ — bảng dưới. Chỉ hiện thao tác hợp lệ theo trạng thái (`canAssign`, `canCheckIn`…) VÀ có quyền. Chỉ xem ⇒ thay bằng `g-note` «Chỉ xem — …» | `g-button` filled / outlined `sm` + `g-row-actions` (`table/table-action-primary-menu`) |
| Lưu trú | `ct-info layout="inline"` (≤ 8 dòng): Nhận (+ «thực HH:mm»), Trả, Số đêm · người · bữa sáng, Tiền phòng (tổng dòng), Số dư Folio phòng + liên kết «Mở Folio» (mở Folio chọn sẵn phòng-đơn, R-08-01-5). Có đổi phòng ⇒ «Đã đổi phòng n lần · gần nhất … — xem Lịch sử» (mở tab 4 lọc sẵn phòng) | `ct-info` (`ct-info/ct-info-layouts`) |
| Khách (n) | Đầu phần: «Khách cũ» · «Khách mới» (`ManageGuest`). Mỗi khách một hàng: chữ tắt · họ tên (★ khách đại diện) · số giấy tờ (mono, D90) · trạng thái giấy tờ (pill cam khi thiếu) · «Vào dd/MM HH:mm» · ⋮ (Sửa giờ · Không có giấy tờ (công tắc) · Gỡ khỏi phòng — khoá khi là khách cuối). Có `hint` / `capacityWarning` ⇒ `g-note--warn` ĐẦU phần. Không có khách ⇒ `g-note--warn` «Chưa có khách trong phòng. Thêm khách trước khi Check-in.» | `.g-meta-list--wrap` (`lists/lists-meta-list`) + `g-row-actions` |
| Đang sửa giá | Bảng điều khiển ĐỔI thành «Sửa giá» (2.4.5) | — |

**Thao tác theo trạng thái phòng-đơn** (thay 9 nút chữ trên mỗi dòng):
| Trạng thái | Nút chính | Nút phụ | Menu ⋮ |
|---|---|---|---|
| Đã đặt, chưa xếp | Xếp phòng | Sửa phòng | Đổi loại phòng · Huỷ phòng (đỏ) · NoShow (đỏ, khi đã tới ngày) |
| Đã đặt, đã xếp | Check-in | Xếp lại phòng · Sửa phòng | Đổi loại phòng · NoShow (đỏ) · Huỷ phòng (đỏ) |
| Đang ở | Check-out | Đổi phòng · Sửa phòng | Đổi loại phòng · Hoàn tác Check-in (khi được) |
| Đã trả / Huỷ / NoShow trong ngày HT | Hoàn tác … (nếu được) | — | Mở Folio phòng |
| Còn lại | — | — | Mở Folio phòng |

Cuối menu luôn có «Mở Folio phòng». Hộp con giữ đúng cỡ và `disableClose` như mã đang chạy.

**Bàn phím:** Tab đi theo thứ tự thanh công cụ → ô Phòng-đơn (nút) của từng dòng → bảng điều khiển. Enter / Space trên ô Phòng-đơn = chọn dòng. ↑ / ↓ khi con trỏ ở cột Phòng-đơn = dòng trên / dưới `[AI-PROPOSED]`.

#### 2.4.5 Chế độ «Sửa giá» — trả lời DT-7, DT-8
**Vì sao chọn chế độ bật / tắt cho cả lưới và lưu một lần** `[AI-PROPOSED]`:
1. Lưới là màn vận hành, bấm nhiều. Ô nhập luôn mở thì dễ sửa nhầm giá.
2. R-06-04-17 đòi lý do + hộp xác nhận + danh sách đêm bị loại. Lưu từng ô sẽ hỏi lý do nhiều lần.
3. Lưu một lần ⇒ MỘT lệnh, nguyên tử, một lý do, nhật ký từng đêm cùng lý do. Có tổng chênh lệch trước khi lưu.
4. Hành vi giống «Edit rates» của PMS cùng loại.

**Luồng:**
1. Bấm `Sửa giá`:
   - Thanh công cụ đổi thành dải hướng dẫn `g-note--warn` (TRONG thân tab, không phải dải đầu hộp): «Đang sửa giá theo đêm. Gõ thẳng vào ô · Ctrl/Shift + bấm để chọn nhiều ô · bấm tên phòng = cả dòng · bấm tiêu đề đêm = cả cột. Ô sọc là ô khoá — rê chuột để xem lý do.»
   - Ô chọn lô bị khoá; bảng điều khiển phòng đổi thành bảng «Sửa giá»; phân trang bị khoá (nháp chỉ trong trang đang xem).
2. **Ô sửa được** thành ô nhập tiền nhỏ (`ct-money .input-sm`, căn phải). Gõ xong (blur / Enter) ⇒ ô thành NHÁP: nền `warn` nhạt + vạch trái cam + chữ đậm; tooltip «Trước: x → mới: y». Gõ lại đúng giá cũ ⇒ bỏ nháp.
3. **Ô khoá** có nền sọc + 🔒 + tooltip nêu lý do (thứ tự kiểm):
   - (a) đã ghi tiền phòng: «Đêm dd/MM đã ghi tiền phòng vào Folio — không sửa được (sửa ở Folio bằng huỷ / điều chỉnh).»
   - (b) «Đêm trước ngày hệ thống (dd/MM/yyyy) — không sửa được.»
   - (c) «Phòng-đơn đã ở trạng thái cuối — không sửa giá.»
   - (d) dòng thuê giờ: «Thuê giờ — giá tính khi Check-out.»
   - Bấm ô khoá ⇒ không chọn được; lý do thêm vào danh sách «Đêm không sửa được» của bảng điều khiển.
4. **Chọn nhiều:**
   - Bấm ô = chọn một ô. Ctrl/Shift + bấm = thêm / bớt ô.
   - Bấm tên phòng = mọi đêm sửa được của dòng. Bấm tiêu đề đêm = mọi dòng sửa được của cột đó.
   - Ô khoá trong vùng chọn tự bị bỏ qua và được liệt kê.
   - Ô đang chọn có viền `primary` 2 px.
5. **Bảng «Sửa giá»** (cột phải):
   - «n đêm đang chọn» + danh sách ngắn; «Giá hiện tại» (một giá, hoặc «min – max»).
   - Ô «Giá mới / đêm (VND, đã gồm thuế phí) *».
   - `Áp cho n đêm` (primary): đặt nháp, nguồn = giá tay. `Tra lại bảng giá` (viền): đặt nháp = giá VW-08 theo nhóm nguồn khách hiện tại, nguồn = bảng giá (bỏ giá tay của các đêm đó).
   - Ghi chú «Áp xong vẫn CHƯA lưu».
   - Phần «Đêm không sửa được»: liệt kê đêm bị loại + một dòng luật.
6. **Thanh lưu** dính dưới lưới (thay chỗ phân trang): «Đã sửa **n đêm** của **m phòng** · chênh lệch **±x ₫** · tổng đơn mới y ₫» + `Huỷ thay đổi` + `Lưu giá…` (primary; khoá khi chưa có nháp). Hàng tổng và cột Tổng tính lại theo nháp; dải đầu giữ số đã lưu.
7. `Lưu giá…` ⇒ hộp `dialog-md` «Lưu giá theo đêm» (CÓ footer):
   - `g-note--info` «Giá nhập tay luôn đã gồm thuế phí. Chỉ đêm từ ngày hệ thống và chưa ghi tiền phòng được đổi. Mỗi đêm đổi ghi nhật ký kèm lý do.»
   - Bảng thay đổi `g-simple-table dense`: Phòng-đơn · Đêm · Giá cũ · Giá mới · Nguồn, có hàng tổng chênh lệch.
   - «Đêm bị loại (không đổi)»: «Đêm [ngày] đã có giao dịch tiền phòng» (R-06-04-17).
   - «Lý do đổi giá *» (`ct-textarea`, ≤ 500).
   - Footer: «Quay lại sửa» · `Lưu giá` (khoá tới khi có lý do).
   - Máy chủ trả các đêm bị loại vì đổi trạng thái trong lúc sửa (đã ghi tiền phòng giữa chừng) ⇒ hộp hiện lại danh sách mới, không lưu nửa vời.
8. Lưu xong ⇒ thoát chế độ, nạp lại lưới + dải đầu + đếm của tab Lịch sử; toast «Đã lưu giá n đêm».
9. Thoát khi còn nháp (bấm `Huỷ thay đổi`, chuyển tab, đổi trang, đóng ×) ⇒ hỏi «Bỏ n thay đổi giá chưa lưu?» (`confirmDiscard` của lõi `unsaved-changes`, hộp `[canClose]`).

**Ràng buộc giữ từ R-06-04-17:** quyền `EditRoomPrice` (`M06-F04-EDIT_ROOM_PRICE`); lý do bắt buộc; chỉ đêm `Date ≥ ngày HT` và chưa có `ROOM_DAY` hiệu lực; giá tay `IsNET = true`; khoá thuê giờ; hộp liệt kê đêm bị loại; ghi nhật ký từng đêm. Giá nguyên đồng 0..9.999.999.999.999 (DC-11). Kiểm `ExpectedUpdatedDate` của phòng-đơn (R-06-04-7) để chặn sửa chồng.

### 2.5 Tab 2 — Thanh toán (CHỈ XEM — R-06-01-27, R-08-01-3)
| Hàng | Nội dung | Control / ví dụ |
|---|---|---|
| Thẻ số | 5 thẻ cùng hàng: Đặt cọc (PaymentKind 1) · Thanh toán (0) · Hoàn tiền (2) · Công nợ đối tác (3) — mỗi thẻ: tổng + «n giao dịch hiệu lực»; thẻ thứ 5 «Đã thu ròng» = cọc + thanh toán + công nợ − hoàn (khớp ô «Đã thu» ở dải đầu, R-08-01-13). Bấm thẻ 1–4 = lọc bảng theo loại (bấm lại = bỏ lọc) | `cards/cards-stat-light` (vạch trái màu theo loại) |
| Thanh công cụ | Câu mô tả «Chỉ xem — giao dịch … của mọi Folio của đơn (kể cả sổ quỹ chung MAIN)» · công tắc «Hiện giao dịch đã huỷ» (mặc định bật) · `Mở Folio để thao tác` (viền, `Folio/Index`) | `multi-tab-dialog.md` «Thanh công cụ trong tab» |
| Bảng | Ngày HT · Ghi lúc · Loại (pill màu theo loại; huỷ ⇒ thêm pill «Đã huỷ») · Phương thức (`ServiceName`) · Folio · trang (liên kết: MAIN / P.xxx · T1, trang 100 ⇒ «Huỷ») · Mã tham chiếu (`PaymentRef`, mono) · Số tiền (DƯƠNG theo loại người dùng nhập; Hoàn tiền hiện «−», cam) · Người ghi · Ghi chú (co giãn, xuống dòng). Dòng đã huỷ: chữ muted + số tiền gạch ngang, không vào tổng. Hàng tổng: số dòng + tổng ròng của dòng đang hiện | `g-simple-table` (`table/simple-table-custom`); ≤ 200 dòng thì không phân trang, quá thì phân trang 50 ở máy chủ |

- Bấm liên kết Folio · trang ⇒ mở Folio chọn sẵn Folio và trang đó (R-08-01-9).
- Cọc lúc tạo đơn (tính năng đang làm song song) là một dòng PaymentKind 1 ở MAIN · T1. Không cần màn riêng.
- **Trạng thái:** đang tải ⇒ xương 5 thẻ + bảng. Rỗng ⇒ `g-empty-state` «Chưa có giao dịch thanh toán hay đặt cọc» + «Ghi cọc / thanh toán ở Folio của đơn.» + `Mở Folio`. Lỗi ⇒ `g-error-state`. Thiếu quyền ⇒ tab `disabled` + tooltip lý do (KHÔNG ẩn — `multi-tab-dialog.md`) `[NEEDS CONFIRMATION: quyền — UI-06-01-13]`.

### 2.6 Tab 4 — Lịch sử (dòng thời gian gộp ba nguồn)
- **Thanh công cụ:**
  - Chip loại có số: Tất cả · Thao tác đơn (`adm.Log`) · Giá (`adm.Log` của sửa giá / đổi nhóm giá / đối tác) · Đổi phòng (RoomMoveHistory) · Hàng loạt (BatchOperation).
  - Ô chọn «Mọi phòng / P.xxx» lọc theo phòng-đơn.
  - Bên phải `Nhật ký đầy đủ` (text, `open_in_new`, quyền `ActivityLogs/Index`) ⇒ mở hộp Nhật ký hành động của lõi đã lọc theo đơn (`openObjectHistory(…, 'Reservation', id, opener)`), đủ cột IP / kết quả.
- **Dòng thời gian:**
  - Nhóm theo NGÀY (tiêu đề ngày dính, chữ hoa nhỏ), mới nhất trên cùng.
  - Mỗi mục một hàng lưới `52px | 32px | 1fr | auto`: giờ · vòng icon màu theo loại (Thao tác đơn `primary`, Giá `warn`, Đổi phòng `info`, Hàng loạt `amber`) · tiêu đề hành động + badge phòng-đơn · dòng «trước → sau» (giá trị cũ muted, mới đậm) · dòng lý do (nếu có) · người làm · bên phải nút `Xem kết quả lô` (mục Hàng loạt, mở hộp kết quả lô hiện có `openBatchResult`).
  - Nội dung dài xuống dòng bình thường, không cột hẹp (D1c).
- **Nguồn:**
  - Thao tác đơn = `adm.Log` với Object `Reservation`, ObjectId = mã đơn (mọi thao tác MOD-06 đều ghi theo đơn — `ReservationService.Helpers.cs:159`). Câu nhật ký có dạng `"<Action>: phòng-đơn <id> của đơn <ref>: <Trường>: «cũ» → «mới»"` ⇒ BE tách thành hành động · phòng-đơn · nội dung (B5). FE KHÔNG tự phân tích chuỗi.
  - Đổi phòng = RoomMoveHistory của mọi phòng-đơn của đơn.
  - Hàng loạt = `BatchLog` (đã có, theo đơn).
- **Phân trang:** «Tải thêm» 50 mục / lượt (cuộn vô hạn có nút; không cuộn tự nạp) `[AI-PROPOSED]`.
- **Trạng thái:** đang tải ⇒ xương 4 mục. Rỗng theo bộ lọc ⇒ `g-empty-state` «Chưa có mục nào thuộc loại này». Thiếu quyền `ActivityLogs/Index` ⇒ ẩn chip «Thao tác đơn» / «Giá» và nút Nhật ký đầy đủ; vẫn thấy Đổi phòng (quyền `Detail`) và Hàng loạt (`BatchLog`). Không có nguồn nào ⇒ tab `disabled` + lý do.

### 2.7 Tab 3 — Thông tin đơn
- Hai thẻ `section.g-card` cạnh nhau (`.g-grid-2`), mỗi thẻ có `ct-info layout="table" [bordered]="true"` 1 cột, `labelWidth="196px"` (đo lại bằng Chrome — `detail-dialog.md` quy tắc 1):
  - **Người đặt và đối tác** (`person`): mã đơn (có nút chép), đối tác, nhóm nguồn khách (ghi chú «quyết định bảng giá»), người đặt (+ badge hạng khách), điện thoại (mono), email, tên đặt phòng. Đầu thẻ phải: `Đổi đối tác` · `Đổi nhóm giá` (text `sm`, cùng quyền và điều kiện với mục menu ở 2.1).
  - **Thông tin đặt phòng** (`event_note`): hình thức thuê, nguồn đặt phòng, mã OTA, hình thức thanh toán, có bữa sáng, khách đoàn, tự chuyển qua FOLIO Main, tạm giữ (+ «đến …» đỏ khi quá hạn), ghi chú (`g-text-block`). Đầu thẻ phải: `Sửa` (`Edit`, mở `ReservationEditFormComponent` dialog-lg như mã đang chạy).
- Cờ có / không hiện chữ «Có» / «Không», trong đó «Không» màu muted. Ô rỗng hiện «—» (`detail-dialog.md` quy tắc 2, 4).
- Dưới hai thẻ là dòng kiểm toán `g-audit-line`: «Tạo dd/MM/yyyy HH:mm · người» · «Sửa lần cuối … · người».

### 2.8 Chỉ xem và đổi khách sạn (R-06-01-12, A-146)
| Tình huống | Hiển thị |
|---|---|
| `ReadOnly` (đơn khác Booked / Checkin) | Pill «Chỉ xem». Ẩn mọi nút ghi ở đầu hộp, bảng điều khiển, thẻ Thông tin đơn và nút Sửa giá. NGOẠI LỆ: «Hoàn tác Check-out / Huỷ / NoShow» trong ngày HT vẫn hiện ở bảng điều khiển phòng (R-06-01-12) |
| Đổi khách sạn khi hộp đang mở | Hộp GIỮ. Pill đỏ «Khách sạn đã đổi — chỉ xem» (`role="alert"`). Ẩn MỌI nút ghi kể cả Hoàn tác. Không nạp lại (phân trang, chip và tìm bị khoá). Đang ở chế độ Sửa giá ⇒ giữ nháp trên màn nhưng khoá `Lưu giá…` + câu «Không lưu được vì khách sạn đã đổi» |
| Thiếu quyền | Nút ẩn (không khoá) theo luật hiện hành. Tab thiếu quyền thì `disabled` + lý do |

## 3. Khác với khuôn mặc định (`ux/kinds`) — đề xuất cho dev
| Mã | Luật | Thiết kế này | Lý do | Đề xuất sửa luật |
|---|---|---|---|---|
| KH-1 | `multi-tab-dialog.md` «Khung 1·2» + Cấm «dải thông tin chỉ đọc nằm NGANG trên tab» | Dải đầu đơn NGANG trên tab (DT-1, dev chốt) | Lưới đêm cần trọn bề ngang. Cột trái 280–340 px sẽ làm mất ~2–3 cột đêm ở 1366 px. Dải cao ~86 px chỉ bằng chỗ mất của một box `g-note`. Không có `g-note` trong dải | Ngoại lệ «hub nghiệp vụ có lưới ngày ngang: cho phép dải tóm tắt ngang ≤ 2 dòng, không g-note» — dev quyết |
| KH-2 | `detail-dialog.md` D1 / UL13: hộp chi tiết KHÔNG có tab «Lịch sử» | Có tab Lịch sử (DT-6, dev chốt). Không có nút «Lịch sử» ở đầu hộp; tab có nút «Nhật ký đầy đủ» | Ba nguồn lịch sử nghiệp vụ cần gộp và lọc; hộp phụ chồng sẽ che lưới | Ngoại lệ D1 cho hộp hub có ≥ 2 nguồn lịch sử nghiệp vụ — UL13 sẽ WARN tới khi luật đổi |
| KH-3 | R-06-01-11 «bốn khối I–IV»; UI-06-01-1 (khung 1·2), UI-06-01-8 (khối IV hai bảng cạnh nhau) | Khối I, II ⇒ dải đầu + tab Thông tin đơn. III ⇒ lưới. IV ⇒ bảng điều khiển phòng (giá đã nằm trong lưới) | DT-1…4 | `/analyst` cập nhật mục Giao diện F-06-01 (`spec-update`) |
| KH-4 | R-06-04-17 (một giá cho mọi đêm từ ngày HT, đợt 2, chưa có BE) | Sửa giá TỪNG ĐÊM + chọn nhiều ô + tra lại bảng giá | DT-7 (dev 2026-12-03) | ĐỔI NGHIỆP VỤ ⇒ dev chốt + `spec-update` F-06-04 (UI-06-01-14) |
| KH-5 | `screens.yaml` `ReservationDialog` `type: detail-dialog`, `uses` hiện có | Thêm tab, chế độ sửa, `uses` mới (B1–B5) | — | `/analyst` sửa `screens.yaml` sau khi dev duyệt (không phải việc của `pt-ui`) |

## 4. Dữ liệu BE: CÓ SẴN và CẦN THÊM (đầu vào cho bước BE)
**Có sẵn (dùng nguyên):**
| Endpoint | Dùng cho | Ghi chú |
|---|---|---|
| `Reservation/GetById/{id}` (Detail) | đầu hộp, dải đầu ô 1–3, tab Thông tin đơn | có `ReadOnly`, `OrdererAnonymized`, `CreatedUserObject`, `UpdatedUserObject` |
| `Reservation/GetRoomCounts` (Detail) | chip trạng thái, ô Lưu trú | |
| `Reservation/SearchRooms` (Detail) | dòng lưới (phòng-đơn) | phân trang 20/50/100, lọc đủ. `FolioBalance` vẫn **null** (chờ MOD-08) ⇒ xem B1 |
| `Reservation/GetRoom/{id}`, `GetRoomGuests/{id}` | bảng điều khiển phòng | |
| `Reservation/GetHighlightedGuests/{id}` | badge VIP | |
| `Reservation/GetRoomPrices/{id}` | — | chỉ MỘT phòng, không cờ ⇒ thay bằng B1 cho lưới |
| `Reservation/GetRoomMoves/{id}` | — | theo phòng-đơn ⇒ B5 cần theo đơn |
| `Reservation/BatchLog`, `GetBatch/{id}` (BatchLog) | Lịch sử · Hàng loạt | đã có theo đơn |
| `Reservation/ExportRooms` | menu Xuất | |
| `Folio/GetFolio` (Folio/Index) | (tạm) số tiền dải đầu: `TotalBalance`, `TotalPaid`, `TotalRoom`, `PartnerDebt` | nặng (dựng thẻ Folio) và cần quyền Folio ⇒ B3 |
| Core `ActivityLogs` (object `Reservation` + objectId) | nút «Nhật ký đầy đủ»; tạm cho tab Lịch sử | cần `ActivityLogs/Index` |

**Cần thêm:**
| Mã | Endpoint đề xuất | Trả về | Quyền | Vì sao |
|---|---|---|---|---|
| **B1** | `GET Reservation/GetPriceGrid` (query giống `ReservationRoomSearchCommand` + PageIndex/PageSize) | `{ systemDate, nights: [date…], rows: [{ reservationRoomId, rentalType, status, isDefaultPrice, folioBalance, cells: [{ date, price, isNET, isManual, isPosted, lockReason: NONE·PAST·POSTED·FINAL·HOURLY, ratePrice? }], rowTotal }], footer: { byDate, total }, total }` — MỘT lần gọi cho cả trang. Hoặc mở rộng `SearchRooms` với `includeNights=true` | Detail | Lưới cần giá mọi phòng của trang + cờ khoá từng đêm. Hiện phải gọi `GetRoomPrices` N lần. `isPosted` đọc `Transaction` `ROOM_DAY` qua VW-06 (không đọc bảng của MOD-08 trực tiếp). `ratePrice` (VW-08) tuỳ chọn — UI-06-01-15 |
| **B2** | `POST Reservation/PreviewRoomPrices` + `POST Reservation/EditRoomPrices` | Preview: `{ changes:[{rrId,date,old,new,source}], excluded:[{rrId,date,reason}], missingRate:[…], diff }`. Edit body: `{ reservationId, reason (≤500), requestId, items:[{ reservationRoomId, expectedUpdatedDate, nights:[{ date, price \| null = tra lại bảng giá }] }] }` | **EditRoomPrice** (mới, `M06-F04-EDIT_ROOM_PRICE`) | Thay R-06-04-17 (đổi nghiệp vụ — dev chốt). Cần cột mới `ReservationRoomPrice.IsManual bit` (giá tay theo ĐÊM). R-06-04-16 / 18 phải bỏ qua đêm `IsManual` thay vì cả phòng `IsDefaultPrice=false`. Ghi `adm.Log` mỗi đêm + EV-20. Khoá theo TX như R-06-04-16 |
| **B3** | `GET Reservation/GetMoneySummary/{id}` | `{ roomPlanned, roomPosted, paidNet, depositTotal, balance, partnerDebt, expectedToCollect }` | Detail `[NEEDS CONFIRMATION: UI-06-01-13]` | Dải đầu không phụ thuộc quyền Folio và không dựng thẻ Folio. Đọc `IFolioBalanceView.GetOrderBalanceAsync` + tổng đêm hiệu lực |
| **B4** | `GET Reservation/SearchPayments` (reservationId, kind?, includeCancelled, PageIndex/PageSize) | `{ items:[{ id, dateSystem, createdDate, kind, serviceName, folioKey, folioLabel, page, paymentRef, amount (dương theo loại), cancelled, createdUser, note }], totalsByKind:{0..3: {sum,count}}, net, total }` | Folio/Index hoặc Detail `[NEEDS CONFIRMATION: UI-06-01-13]` | Folio chỉ có `SearchTransactions` theo MỘT Folio + MỘT trang. Cần mọi Folio, chỉ `Nature = 1`. Có thể làm ở `IFolioTransactionView` (VW-05) thêm hàm `ListPaymentsAsync(reservationId, …)` |
| **B5** | `GET Reservation/GetHistory` (reservationId, kinds[], reservationRoomId?, before?, take=50) | `{ items:[{ at, kind: LOG·PRICE·MOVE·BATCH, action, reservationRoomId?, roomLabel?, changes:[{field,old,new}]?, reason?, user, batchId? }], hasMore }` | Detail (mục LOG/PRICE cần `ActivityLogs/Index` — BE lọc) | Gộp ba nguồn + tách chuỗi nhật ký ở máy chủ. Tối thiểu nếu hoãn: `GetMovesByReservation(reservationId)` + nhúng `app-object-history-list` của lõi (GAP-3) |
| B6 | `SearchRooms`: điền `FolioBalance` từ VW-06 | — | Detail | Hiện luôn null ⇒ bảng điều khiển không có số dư phòng |

## 5. Ánh xạ control lõi
| Khối | Control / lớp lõi | Tham số chính | Ví dụ doc-v3 |
|---|---|---|---|
| Đầu hộp | `g-dialog-header` | `[title]`, `icon="hotel"`, `[actions]` (`out:false` cho menu), slot `[title-suffix]` | `dialog-parts/dialog-parts-title-suffix`, `toolbar/g-header-actions` |
| Pill trạng thái | `.g-status--{info,success,error}`, `.g-status--sm` trong lưới | builder dùng chung với lưới đơn | `table` §7 «Nhãn trạng thái» |
| Badge VIP / tạm giữ | `.g-badge--warn` + `g-badge--btn` + popover | — | `badge/badge-basic`, `popover/popover-basic` |
| Dải đầu | `section.g-card` + lưới 4 cột (lớp màn `.rv-band`, scss chỉ dùng token) | ⓘ = `matTooltip` | `screens/screens-workspace`, `cards/cards-stat-light` |
| Tab | `g-tabs variant="pill" styleClass="tabs-pill--bar" lazy preserveContent` | `GTabDef.badge` + `ariaLabel` có số | `tabs/tabs-badge`, `pattern-multi-tab-dialog/multitab-skeleton` |
| Chip lọc | `g-status-chips` | số từ GetRoomCounts | `chips/status-chips-basic` |
| Lưới giá | `g-simple-table` `stickyFirstColumn dense framed rowClickable [rowTone] [footer]`, cột `group` + `cellTone` + `<ng-template gSimpleCell>` cho ô Phòng-đơn / ô nhập | cột sinh bằng `computed()` | `table/simple-table-matrix`, `table/simple-table-row-detail` |
| Ô nhập giá | `ct-money` `.input-sm` trong `gSimpleCell` | `[min]=0`, nguyên đồng | `ct-money/ct-money-form-mode`, `inline-edit/inline-edit-row` |
| Bảng điều khiển phòng | `.g-sidebar` + `section.g-card` + `ct-info layout="inline"` + `.g-meta-list--wrap` + `g-row-actions` | — | `layout/layout-split`, `ct-info/ct-info-layouts`, `lists/lists-meta-list`, `table/table-action-primary-menu` |
| Thanh lô | như mã đang chạy (`batchOp*`) | — | — |
| Hộp lưu giá | `dialog-md` + `g-dialog-footer` + `g-simple-table dense` + `ct-textarea` | — | `dialog-parts/dialog-parts-edit` |
| Rời khi còn nháp | `unsaved-changes` (`confirmDiscard`) + `g-dialog-header [canClose]` | — | CHANGELOG 2.37.0 |
| Thẻ số Thanh toán | `mat-card.card-stat` (light) | — | `cards/cards-stat-light` |
| Bảng Thanh toán | `g-simple-table` | `cellTone` muted cho dòng huỷ | `table/simple-table-custom` |
| Thông tin đơn | `ct-info layout="table" [bordered]="true"` + `g-audit-line` | `labelWidth="196px"` | `ct-info/ct-info-layouts`, `ct-info/ct-info-path-audit` |
| Lịch sử | `.g-meta-list--wrap` + tiêu đề ngày `h4.g-fg-legend` (đến khi có `g-timeline` — 5b) | — | `lists/lists-meta-list`, `screens/screens-workspace` |
| Trạng thái | `g-skeleton`, `g-empty-state`, `g-error-state` | — | `states/states-lifecycle` |

## 5a. GAP (lõi chưa có — đã làm vòng trong khung)
| Mã | Cần | Đã xem | Làm vòng hôm nay | Giả thuyết |
|---|---|---|---|---|
| GAP-1 | Ô trải nhiều cột trong MỘT dòng (dòng thuê giờ) | `simple-table.state.ts` (không có colspan theo dòng; chỉ `rowDetailTemplate` trải hết cột) | Ô đêm nhận phòng ghi «Theo giờ · n giờ», các ô còn lại «—» muted | lõi chưa hỗ trợ |
| GAP-2 | Chọn VÙNG ô + điều hướng phím trong lưới ma trận sửa được | `g-simple-table` (chỉ `rowClick`) | Trạng thái chọn giữ ở component màn (`Set<key>`), sự kiện chuột trên `gSimpleCell`, viền chọn bằng `cellTone`/lớp | lõi chưa hỗ trợ |
| GAP-3 | Dòng thời gian nhúng trong tab, gộp nhiều nguồn | `object-history-list.component.ts` (bảng lõi một nguồn, `heightTable` cố định) | `.g-meta-list--wrap` + tiêu đề ngày; nút mở hộp lõi | lõi chưa có `g-timeline` |

## 5b. ĐỀ XUẤT NÂNG LÊN LÕI (không chặn màn này; điều phối ghi `_pending`)
| Tên | Vì sao hay | Module dùng lại | Hôm nay |
|---|---|---|---|
| `g-simple-table` chế độ **ô sửa được + chọn vùng** (`editableCell`, `cellSelection: 'range'`, phím ←↑→↓ / Enter / Ctrl+C-V, sự kiện `cellsChange`) | Lưới giá, lưới tồn, phân ca — nhiều màn dạng ma trận | Reservation, TicketPriceForDay, RoomPlan, ShiftDefinition | GAP-2 |
| `g-simple-table` **colspan theo dòng** (`cellSpan(row, col)`) | Dòng tóm tắt / thuê giờ trong ma trận | Reservation, RoomPlan | GAP-1 |
| **`g-timeline`** (nhóm theo ngày, icon theo loại, trước → sau, «tải thêm») | Lịch sử nghiệp vụ gộp — D1b đang dựng tay ở nhiều module | Reservation, Complaint, Folio, Customer | GAP-3 |
| `g-dialog-header` **slot dải tóm tắt** dưới tiêu đề (`[summary-band]`) | Hub nghiệp vụ cần dải số cố định chuẩn | Reservation, Folio, Shift | `g-card` tự dựng (lớp màn) |

## 6. Điểm cần dev quyết (đã áp MẶC ĐỊNH)

> **DEV CHỐT 2026-12-03: đồng ý CẢ 5 mặc định UI-06-01-10…15** (dải đầu + tab Lịch sử là ngoại lệ cho hub nghiệp vụ; thứ tự tab Phòng & giá · Thanh toán · Thông tin đơn · Lịch sử; lưới thay bảng phòng; tiền + Thanh toán theo quyền Reservation/Detail; sửa giá TỪNG ĐÊM với cột IsManual; không so giá hiện hành). Bản HTML duyệt: scratchpad/chi-tiet-don-mock.html. Mọi [NEEDS CONFIRMATION] UI-06-01-13/14 ở trên coi như đã chốt theo mặc định.
| Mã | Đề xuất mặc định (đã áp) | Phương án khác (hệ quả) |
|---|---|---|
| UI-06-01-10 | Dải đầu ngang (KH-1) + tab Lịch sử (KH-2), coi là ngoại lệ luật cho hub nghiệp vụ | Theo luật: khung 1·2 + nút «Lịch sử» ở đầu hộp (lưới hẹp hơn ~25%, lịch sử ở hộp phụ) |
| UI-06-01-11 | Thứ tự tab: Phòng & giá · Thanh toán · Thông tin đơn · Lịch sử | Thứ tự dev nêu (Lịch sử trước Thông tin đơn) |
| UI-06-01-12 | Lưới ma trận THAY bảng phòng; chi tiết phòng ở bảng điều khiển | Thêm nút chuyển «Lưới giá / Danh sách» (thêm một bảng phải giữ) |
| UI-06-01-13 | Ô tiền ở dải đầu và tab Thanh toán theo quyền `Reservation/Detail` (B3, B4 đọc VW-06 / VW-05 trong tiến trình) | Cần `Folio/Index`: người không có quyền thấy «—» và tab Thanh toán `disabled` |
| UI-06-01-14 | Sửa giá TỪNG ĐÊM (B2, cột `IsManual`), lưu một lần kèm một lý do; R-06-04-16/18 bỏ qua đêm giá tay | Giữ R-06-04-17 (một giá cho mọi đêm từ ngày HT): đơn giản hơn, không đúng ý dev |
| UI-06-01-15 | Chưa so «khác giá bảng giá hiện hành» (bỏ `ratePrice` ở B1); chỉ tô giá tay / đã ghi | Có `ratePrice`: thêm một lần tra VW-08 mỗi trang, ô có dấu `≠` |

## 7. Tự kiểm
**7a. Dòng DT-*:** DT-1…DT-8 đạt trong bản vẽ (bằng chứng: ảnh `snap/main.png`, `edit.png`, `save.png`, `pay.png`, `hist.png`, `info.png`, `empty.png`, `ro.png`). Chưa đạt trên màn thật (chưa sinh mã).

**7b. Dòng chung `ui-design.md` 9.1 áp được:**
| # | Áp ở đây | Kết quả |
|---|---|---|
| 1 Tư duy người dùng cuối | Thứ tự tab theo tần suất; nút chính theo trạng thái | đạt (thiết kế) |
| 6 Không lệch lõi; thông tin chính thấy không cuộn | Chỉ lớp / control lõi + 1 lớp màn cho dải (token). Dải đầu + 8–9 dòng lưới + bảng điều khiển trong khung đầu | đạt (thiết kế) — lệch luật KH-1/2 đã nêu |
| 10 Tiêu đề cột không bị cắt, bảng không cuộn ngang | Tiêu đề đêm hai dòng ngắn «T7 / 05/12». Lưới CỐ Ý cuộn ngang khi đêm nhiều, có cột đầu dính (ví dụ ma trận của lõi) | lệch có chủ đích — DT-3 yêu cầu |
| 13 Bố cục chia khối | Đầu hộp / dải / tab / lưới + bảng điều khiển | đạt |
| 15 Ô chọn mở ra có danh sách ngay | Ô «Mọi phòng» ở Lịch sử nạp sẵn danh sách phòng của đơn | đạt (thiết kế) |
| 21 Đổi trạng thái không làm nhảy bố cục | Thanh công cụ / thanh lô / dải sửa giá cùng chỗ. Bảng điều khiển rộng cố định. Ô khoá / nháp giữ cao dòng 44 px. Dấu trạng thái có chỗ dành sẵn 14 px. Thanh lưu thay chỗ phân trang | đạt (bản vẽ). Riêng dải sửa giá cao 2 dòng ở 1366 ⇒ khi bật, lưới thấp đi ~20 px (chấp nhận — lần bật có chủ đích) |
| 24 Một lớp khoảng cách | Khoảng 16 giữa khối, 8–10 trong tab | đạt (bản vẽ) |
| 25 Ghi chú = labelTooltip; g-note chỉ cho cảnh báo dài | ⓘ ở 3 số tiền. `g-note` chỉ ở: chưa có khách, chỉ xem trong bảng điều khiển, dải sửa giá, hộp lưu giá | đạt |
| 2–5, 7–9, 11–12, 14, 16–20, 22–23, 26–29 | Riêng của form Tạo đơn | không áp dụng |

**7c. Ước lượng 1366×768 (hộp toàn màn):**
- **Chiều dọc** (cao ~765): đầu 56 + lề 20 + dải 86 + khe 16 + thanh tab 50 + đệm 12 + thanh công cụ 32 + khe 8 + tiêu đề lưới 64 + hàng tổng 36 + chú giải / phân trang 32 + đệm 12 ≈ 424 px cố định ⇒ thân lưới ~320 px ≈ **7 dòng** phòng-đơn thấy cùng lúc (dòng 44). Bảng điều khiển thấy trọn phần Lưu trú + 2 khách; phần còn lại tự cuộn.
- **Chiều ngang** (thân 1326): bảng điều khiển 340 + khe 16 ⇒ lưới 970 − 40 (☐) − 220 (Phòng-đơn) − 130 (Tổng) ≈ 580 ⇒ **5 đêm × 112** thấy không cuộn.
- **Đo trên bản vẽ:** 4 phòng × 4 đêm vừa khít, không cuộn (ảnh `snap/main.png`).

**7d. Ví dụ doc-v3 đã dẫn đều tồn tại (`ls`):** `table/simple-table-matrix`, `table/simple-table-row-detail`, `table/simple-table-custom`, `table/table-action-primary-menu`, `tabs/tabs-badge`, `pattern-multi-tab-dialog/multitab-skeleton`, `screens/screens-workspace`, `cards/cards-stat-light`, `chips/status-chips-basic`, `lists/lists-meta-list`, `layout/layout-split`, `ct-info/ct-info-layouts`, `ct-info/ct-info-path-audit`, `dialog-parts/dialog-parts-title-suffix`, `dialog-parts/dialog-parts-edit`, `toolbar/g-header-actions`, `badge/badge-basic`, `popover/popover-basic`, `inline-edit/inline-edit-row`, `ct-money/ct-money-form-mode`, `states/states-lifecycle`.

**7e. Luật đã đối chiếu:**
- `detail-dialog.md`: footer theo cỡ (fullscreen không footer — đạt); D1 (lệch KH-2); D2 (menu ⋮ — đạt); vị trí `g-note` (đạt — không dải ngang); `ct-info` table bordered (đạt).
- `multi-tab-dialog.md`: 3–7 tab; icon + badge + ariaLabel; lazy / preserveContent theo bảng; thân không cuộn; tab thiếu quyền `disabled` (đạt); dải ngang trên tab (lệch KH-1).
- U4 (không `!important`, màu cứng — bản vẽ HTML dùng giá trị token, mã FE thật phải dùng biến).

**7f. Mọi trường DDL bắt buộc có chỗ:** màn chỉ đọc + một lệnh sửa giá (`price`, `reason` có chỗ).

**7g. Kiểm chỗ giữ chỗ:** đã grep tệp này và tệp HTML (mục CHECKS của báo cáo).

## 8. VIỆC ÁP DỤNG (sau khi dev duyệt bản vẽ — áp bằng `/vibe`; `pt-ui` KHÔNG tự áp)
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| (i) `FE/…/reservation/detail/reservation-detail.component.html` | Dựng lại theo 2.0–2.8: header actions + title-suffix, dải đầu, `g-tabs`, lưới ma trận, bảng điều khiển, chế độ sửa giá; bỏ 9 nút / dòng và các dải VIP | lớp / control mục 5; GIỮ mọi hàm `*Allowed`, `open*`, lô, khách | lớn — tách component con: `reservation-price-grid`, `reservation-room-panel`, `reservation-payments-tab`, `reservation-history-tab` |
| (i) `…detail.component.ts` | Tab state, lưới cột `computed()`, nháp giá, `canClose` | signal | test nối dây hiện có (lessons #3) cần viết lại theo DOM mới |
| (i) i18n vi/en | khoá mới `reservation.detail.*`, `reservation.price.*`, `reservation.history.*` | — | — |
| (ii) `screens.yaml` `ReservationDialog` | `nodes` theo tab, `uses` thêm B1–B5 | `spec-update` qua `/analyst` | phải khớp `screens-check` C46 |
| (ii) `api.yaml` + BE | B1–B6; cột `ReservationRoomPrice.IsManual` (script SQL) | `/gen-module` đợt BE sau khi dev chốt UI-06-01-13/14 | đổi nghiệp vụ R-06-04-16/17/18 |
| (ii) `features/F-06-01`, `F-06-04` | mục Giao diện (KH-3), R-06-04-17 (KH-4) | `/analyst` | — |

## 9. Vòng duyệt màn thật — BẮT BUỘC
Dev xem bản vẽ HTML trước, rồi xem màn THẬT sau khi `/vibe` dựng. Mọi nhận xét thêm dòng DT-9… vào mục 0b. Nhận xét về BỐ CỤC ⇒ `pt-ui` vẽ lại cả sơ đồ khối. Nhận xét CHI TIẾT ⇒ `/vibe` sửa thẳng. AI không tự kết luận «đẹp».
