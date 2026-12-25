# UI/UX — EInvoice (MOD-09 · #34) (bản thiết kế cho màn PHỨC TẠP)

> **Trạng thái:** bản 1 của `pt-ui` 2026-12-10 — AI toàn quyền thiết kế ban đầu TRONG luật lõi `ux/kinds` + `ux-global`, lệch ⇒ mục 3 (dev 2026-12-03); dev chốt trên BẢN MẪU `features/sample/<màn>` (mục 7b — dev 2026-12-06), không duyệt bản chữ này riêng. Nguồn: `features/F-09-01-lap-hoa-don-nhap.md` (R-09-01-…, UI-09-01-1…11), `features/F-09-03-dieu-chinh-thay-the-va-huy-hoa-don-da.md` (UI-09-03-1…9), `ui-debt.md` (DEV CHỐT 9 / A-144), luật `_bmad/custom/fe/ux/**`, ví dụ `src/Core/FE/platform/doc-v3/examples`. Nhìn ảnh: **KHÔNG có ảnh / bản vẽ của dev, KHÔNG có `legacy/*.png`** — thiết kế từ SRS dạng chữ (F-09-01 / F-09-03 ghi «SRS chỉ mô tả bằng chữ, không có mockup», D10) + mẫu sống của lõi + màn thật đang có ở `features/main/e-invoice/**`; ảnh `ui-snap` bên dưới là ảnh CỦA BẢN MẪU này, không phải ảnh của dev.
> Bản mẫu bám SRS + màn thật, không sáng tác chức năng: mọi chỗ khác SRS hoặc khác màn thật đều nằm trong bảng «SRS ↔ bản mẫu ↔ màn thật» (mục 2.0) và (nếu lệch luật lõi) mục 3.
> **Vòng 2 (2026-12-15, decisions #35):** gộp còn MỘT danh sách hoá đơn + hộp «Thêm hoá đơn». Bản mẫu `features/sample/e-invoice-list` — **CHỜ dev «chốt UI»**; màn thật CHƯA đổi. Phần của vòng này: mục 0b #11–#15 · 2.0b · 2.4 · 2.5 · 3 (L11–L13) · 6 (UI-09-01-20…25) · 7 · 7b · 8 · 9.

## 0. Vì sao ba màn này đi qua thiết kế
| Màn | Loại (nghiệp vụ — thiết kế ngay · danh mục — trả nợ) | Tiêu chí PHỨC TẠP đạt | Số đo |
|---|---|---|---|
| M4 `EInvoiceDraftCreate` (F-09-01) — Hộp lập hoá đơn nháp | nghiệp vụ — thiết kế ngay (đang nợ `ui-debt.md`) | > 12 ô · ≥ 3 nhóm · ô phụ thuộc (nguồn → ô tìm → MST / địa chỉ bắt buộc) · lưới con (xem trước dòng) · màn nhập liệu chính · hộp 3 lựa chọn khi vượt trần | 13 ô (8 thường trực + 5 trong «Tuỳ chọn khác») · 3 khối + thẻ tóm tắt · 0 tab |
| M5 `EInvoiceDraftEdit` (F-09-01) — Hộp sửa nháp | nghiệp vụ — thiết kế ngay (đang nợ) | ≥ 2 tab · lưới con sửa tại chỗ · ô phụ thuộc · khung 1·2 toàn màn | 4 tab · 13 ô chung với M4 + 3 ô sửa trên mỗi dòng · 4 nút đầu hộp |
| M10 `EInvoiceAdjustmentEdit` (F-09-03, mã M5 trong SRS F-09-03) — Hộp sửa nháp điều chỉnh | nghiệp vụ — thiết kế ngay (đang nợ) | lưới con có cột chọn · khối cha–con–con · tổng phụ thuộc lựa chọn · `master-detail-dialog` chưa có mẫu sống | 3 ô sửa · 3 khối · 1 dải tổng |
| M1 «Hoá đơn điện tử» một danh sách (decisions #35) | nghiệp vụ — dev yêu cầu | màn nhập liệu chính · dev yêu cầu | 1 bảng 9 cột (+4 ẩn) · 7 chip trạng thái |
| Hộp «Thêm hoá đơn» (thay màn M2 / M3) | nghiệp vụ — dev yêu cầu | lưới chọn nhiều dòng · dòng mở rộng · dev yêu cầu | 1 bảng 9 cột + bảng con 5 cột · 4 ô lọc |

## 0b. Yêu cầu UI của dev (tích luỹ) — BẮT BUỘC
Mọi điều dev đã nói qua các vòng. Mỗi ý một dòng; KHÔNG xoá dòng cũ. Bản mới phải đạt MỌI dòng còn hiệu lực — tự kiểm ở mục 7.
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | Giải pháp đơn giản, người dùng cuối là kế toán: ưu tiên dữ liệu / chức năng / control đã có, không vẽ chức năng phức tạp mới | ghi nhớ dev «Giải pháp đơn giản, dùng cái sẵn có» · phong bì giao việc 2026-12-10 | đạt |
| 2 | KHÔNG dùng nhóm nút liền khối (`ct-choice-group`, `ct-field choice`, segmented) trong form / bộ lọc: Nguồn người mua, Loại hoá đơn, Hình thức thanh toán dùng ô chọn (select) — chỉ hàng tab `g-tabs` của module được giữ | ghi nhớ dev «Không dùng nhóm nút liền khối trong form» · phong bì 2026-12-10 | đạt (lệch SRS UI-09-01-8 ghi ở mục 3, chờ dev) |
| 3 | Ô hay nhập đứng trước, ô ít dùng xuống «Tuỳ chọn khác» (thu gọn): Mã đơn vị QHNS, Loại + Số giấy tờ, «Có mã của cơ quan thuế», «Gộp dòng»; hộp vừa đủ rộng; ô bắt buộc thấy ở 1366×768 không cuộn | ghi nhớ dev «Ô hay nhập trước, ô ít dùng xuống dưới» · phong bì 2026-12-10 | đạt (ảnh 1366 mục 7b) |
| 4 | Validate CHỈ bằng cơ chế lõi: lỗi nằm TRÊN ô (hiện khi chạm / bấm Lưu), không tự focus khi mở hộp, nút chính KHÔNG khoá mờ khi form lỗi (`g-dialog-footer [jumpToInvalid]="true"`); M5 không footer ⇒ nút `Lưu` ở đầu hộp theo cùng tinh thần (`createDialogSaveFlow`, mặc định nhảy tới ô lỗi đầu) | ghi nhớ dev «Validate chỉ dùng lõi» · phong bì 2026-12-10 | đạt |
| 5 | Form gọi API không nháy: khung xương `.g-skeleton` cùng hình bố cục, giữ bố cục / nội dung cũ khi nạp lại | ghi nhớ dev «Form gọi API không nháy» | đạt (ca `loading` mỗi màn) |
| 6 | Hình thức Material, chỉ token `--g-*`; biểu tượng trong đĩa nền nhạt; không màu / cỡ cứng, không `!important` | phong bì 2026-12-10 | đạt (`_ei-visual.scss`, lint 0 lỗi) |
| 7 | Control lõi thiếu ⇒ dùng control lõi GẦN NHẤT, ghi «ĐỀ XUẤT NÂNG LÊN LÕI» (mục 5b), bố cục không nghèo đi | phong bì 2026-12-10 · dev 2026-11-21 / 2026-12-03 | đạt |
| 8 | Tiền căn PHẢI, có dấu phân cách nghìn, số âm màu ĐỎ (kèm chữ nói rõ — màu không là kênh duy nhất) | phong bì 2026-12-10 | đạt |
| 9 | Nhật ký / giờ không liên quan màn này (không vẽ cột / ô nhật ký) | phong bì 2026-12-10 · ghi nhớ «Log giờ thật» | đạt |
| 10 | Bản mẫu bám SRS + màn thật, không sáng tác; vẽ cả màn; có bảng SRS ↔ mẫu ↔ thật | ghi nhớ dev «Bản mẫu UI bám SRS + màn thật không sáng tạo» | đạt (mục 2.0) |
| 11 | Chỉ MỘT danh sách chính là danh sách hoá đơn điện tử (bỏ cách chia nhiều tab / nhiều danh sách) | dev 2026-12-15, vòng 2 (decisions #35) | đạt trên mẫu |
| 12 | Thêm hoá đơn ⇒ mở hộp danh sách các trang dữ liệu phát sinh dịch vụ: của đơn nào, ngày nào… | dev 2026-12-15 (decisions #35) | đạt trên mẫu |
| 13 | Tìm ngay ở các cột của danh sách trong hộp | dev 2026-12-15 (decisions #35) | đạt (mã đặt phòng · khách / đối tác · ngày hoàn tất · phòng) |
| 14 | Tích 1 hoặc nhiều dòng rồi thêm vào hoá đơn điện tử | dev 2026-12-15 (decisions #35) | đạt (giữ lựa chọn khi lọc / đổi trang; nút «Chọn tất cả n dòng đang lọc») |
| 15 | Vẽ bản mẫu cho dev xem trước, chưa sửa màn thật | dev 2026-12-15 | đạt |
| 16 | Review UX độc lập — hộp Ký / Phát hành chỉ hiện CÂU vướng (không mã) + nút «Mở Ánh xạ mức thuế»; hộp Điều chỉnh cột «Điều kiện» hiện câu; hộp Lý do khoá nút theo trạng thái (lõi hiện lỗi ô + nhảy); bảng trong hộp gọn + khoá dòng; dải cảnh báo chỉ giữ chỗ tới khi ngữ cảnh về (về rồi không có cảnh báo thì thu lại — decisions #56, thay giữ chỗ cố định của #55), hộp Ký nạp lỗi ⇒ «Thử lại»; nhãn «Ngày lập» / «Ngày phát hành» thống nhất; Huỷ / Xoá | dev 2026-12-24 (S1–S6, S11; decisions #55) | đã áp |
| 17 | «Ký (N)» hàng loạt có dòng lỗi ⇒ hộp kết quả lô của lõi (số hoá đơn + lý do), giữ chọn các dòng lỗi; viết lại hộp «?» theo luồng hiện tại | dev 2026-12-24 (S10a, S10d) | đã áp |
| 18 | «Đối soát» báo theo kết cục (vẫn Đã ký mà hết lượt thử ⇒ câu «hãy Huỷ hoá đơn đã ký», không mời bấm «Thử lại phát hành» đã ẩn — decisions #56); hết lượt thử ⇒ g-note đầu chi tiết + tooltip dòng; biểu tượng lỗi đỏ mở nhật ký nhà cung cấp (khi có quyền xem nhật ký); nút «Ký» / «Ký và phát hành» ở đầu nháp đã lưu | dev 2026-12-24 (D8a–D8d) | đã áp |

## 0c. Nguồn đã nhìn
- Ví dụ doc-v3 đã ĐỌC MÃ (`ls` xác nhận có thật): `dialog-parts/dialog-parts-size` · `dialog-parts/dialog-parts-summary-band` · `form/form-group-numbered` · `form/form-group-card` · `expansion/expansion-size-sm` · `ct-info/ct-info-layouts` · `ct-field/ct-field-label-help` · `ct-select` · `table/simple-table-row-detail` · `table/simple-table-custom` · `table/simple-table-invalid` · `popover/popover-basic` · `layout/layout-split` · `pattern-multi-tab-dialog/multitab-skeleton` · `states/states-lifecycle`.
- Ảnh doc-v3: **chưa chụp trang `/doc-v3/…` trong lượt này** (chỉ đọc mã ví dụ; bản mẫu dựng bằng đúng lớp / control của ví dụ rồi soi bằng ảnh `ui-snap` của chính bản mẫu).
- Màn đã sinh cùng phần mềm đã đọc: `features/main/e-invoice/{create,edit,adjustment}/**` (màn thật hiện tại — form-dialog thường + khối chỉ đọc, đúng khoản nợ `ui-debt.md`).
- Ảnh của dev / canvas / `legacy/*.png`: không có.
- Vòng 2: ví dụ `table/simple-table-find` · `table/simple-table-row-detail` · `states/states-lifecycle` · `dialog-parts/dialog-parts-size`; màn thật `features/main/e-invoice/{e-invoice.component, bills, sign, issued, edit}`; SRS F-09-01 (R-09-01-6, R-09-01-56, UI-09-01-1). Chưa chụp ảnh `/doc-v3/…` bản mẫu vòng này đã chụp bằng `ui-snap` (mục 7b).

## 1. Người dùng và việc chính
- Actor: kế toán / nhân viên thu ngân hậu kiểm của khách sạn (làm hoá đơn điện tử theo hoá đơn của khách; kỹ năng văn phòng, màn 1366×768 hoặc 1920×1080, thao tác bằng chuột + bàn phím).
- Việc chính: (M4) gom 1–n bill đã chọn thành hoá đơn nháp, điền người mua + loại + hình thức thanh toán rồi lưu; (M5) soát / sửa nháp trước khi ký: người mua, mô tả dòng, thêm bớt bill, đối chiếu thuế; (M10) soạn nháp điều chỉnh cho hoá đơn đã phát hành: chọn bill, thấy tổng sau điều chỉnh không âm.
- Tần suất: M4 hằng ngày nhiều lần (nhập nhanh); M5 thỉnh thoảng (sửa nháp sai); M10 hiếm (kỳ đối soát). Lỗi hay gặp: đối tác thiếu MST / địa chỉ; MST sai định dạng; bill nằm trong nháp khác; vượt trần 100 dòng / 20 đơn; dòng âm; tổng sau điều chỉnh âm.

## 1b. Bối cảnh và chuẩn ngành
- Phần mềm quản lý khách sạn (PMS) — module Hoá đơn điện tử (MOD-09); người dùng là kế toán, thao tác chính xác hơn tốc độ; số liệu tiền phải đọc được nhanh và đối chiếu được.
- Mẫu thiết kế của phần mềm lập hoá đơn / kế toán cùng loại `[AI-PROPOSED]`:
| Mẫu thiết kế thường gặp | Vì sao dễ dùng | Áp dụng được ở khung này? | Cách áp dụng / vì sao không |
|---|---|---|---|
| Hộp hai cột: form bên trái, tóm tắt tiền bên phải luôn thấy | Người nhập thấy ngay hệ quả của mỗi lựa chọn lên tổng tiền | Có (M4 `dialog-xl`) | Cột trái = Người mua · Hoá đơn · Tuỳ chọn khác; cột phải = thẻ Tóm tắt (đếm + 3 số tiền + bằng chữ + ghi chú) |
| Thông tin hay nhập hiện sẵn, tuỳ chọn hiếm cất vào mục thu gọn có dòng tóm tắt | Giảm số ô trước mắt, vẫn biết đang chọn gì | Có | «Tuỳ chọn khác» thu gọn, dòng tóm tắt «Có mã của cơ quan thuế · Gộp dòng: tắt»; tự mở khi Lưu nhảy tới ô lỗi nằm trong đó |
| Khung chi tiết 1·2: thẻ thông tin hẹp bên trái, tab bên phải, thân không cuộn | Luôn thấy số nháp / tổng tiền khi đổi tab | Có (M5 toàn màn, `multi-tab-dialog.md`) | Thẻ «Thông tin hoá đơn» + 4 tab; cột tự cuộn trong khung |
| Dải tổng cố định chân hộp khi nhập theo lựa chọn | Người nhập thấy ngay tổng sau điều chỉnh khi tick bill | Có (M10) | Dải `g-band-items` giữa thân và footer; âm ⇒ đỏ + câu «không được âm» |
| Dòng hoá đơn xem ở dạng bảng, sửa từng dòng bằng dòng mở rộng | Bảng gọn, chỉ ô cần sửa mới thành ô nhập | Có | `g-simple-table` + `rowDetailTemplate` (nút bút chì ở cuối dòng) |

## 2.0 Bảng SRS ↔ bản mẫu ↔ màn thật (BẮT BUỘC — mỗi dòng một điểm)
Trạng thái: **KHỚP** · **LỆCH — có duyệt** · **LỆCH — chưa duyệt** (nằm ở mục 3, dựng THEO LUẬT LÕI tới khi dev duyệt) · **SRS im lặng** (AI đề xuất `[AI-PROPOSED]`). Màn thật = `features/main/e-invoice/{create,edit,adjustment}`.
| # | Điểm (nguồn SRS) | Bản mẫu | Màn thật hiện tại | Trạng thái |
|---|---|---|---|---|
| 1 | M4 `dialog-xl` hai cột: form trái + thẻ tóm tắt chỉ đọc phải (F-09-01 M4) | đúng: trái 3fr / phải 2fr, xếp dọc < 720 px | một cột form + khối chỉ đọc dưới (khoản nợ) | KHỚP SRS; thật sẽ đổi theo mẫu |
| 2 | Nguồn người mua = nhóm nút phân đoạn `ct-choice-group` (F-09-01 M4, UI-09-01-8) | ô chọn `ct-field select` (3 giá trị) | `ct-field select` | **LỆCH — chưa duyệt** (mục 3 dòng L1) — thật đã là ô chọn |
| 3 | Loại hoá đơn = nhóm nút; Hình thức thanh toán = nhóm nút | hai ô chọn cùng hàng (`g-form-row--2`) | ô chọn | **LỆCH — chưa duyệt** (L1) |
| 4 | Tìm đối tác / khách = ô gợi ý gọi API, tối đa 20 (UI-09-01-8) | `ct-autocomplete` danh sách giả cục bộ (nhãn + gợi ý theo nguồn); ô luôn có mặt, khoá khi nguồn = Nhập tay (bố cục không nhảy) | `ct-autocomplete-api` | **LỆCH — chưa duyệt** (L2: mẫu chỉ FE nên không gọi API; màn thật dùng `ct-autocomplete-api` đúng SRS) |
| 5 | Tên người mua* ≤ 200 · MST ≤ 20 · Địa chỉ ≤ 500 · Email ≤ 100 (R-09-01-…) | 4 ô thường trực ở khối ① | có | KHỚP |
| 6 | MST bắt buộc / Địa chỉ bắt buộc khi nguồn = Đối tác; lỗi dưới ô (`g-field__note`) | lỗi nằm TRÊN ô (viền đỏ + biểu tượng, câu hiện khi rê / focus — chế độ mặc định của lõi) | có | KHỚP |
| 7 | «Cảnh báo mã số thuế sai định dạng» nằm ở THẺ TÓM TẮT (F-09-01 M4) | cảnh báo cam `kind="taxCode" kindMode="warn"` ngay TRÊN ô MST; thẻ tóm tắt không lặp | — | **LỆCH — chưa duyệt** (L3: luật «lỗi nằm trên ô») |
| 8 | Loại giấy tờ + Số giấy tờ + Mã đơn vị QHNS (R-09-01-…) | trong «Tuỳ chọn khác» (thu gọn); nút «Lấy số giấy tờ của khách» chỉ khi nguồn = Khách | cùng khối thường trực | LỆCH — chưa duyệt (L4: nhóm thu gọn theo dev #3, ô vẫn là ô thật của form) |
| 9 | «Hoá đơn có mã của cơ quan thuế» = ô tick; «Gộp dòng» = ô tick | công tắc `ct-field type="toggle"` (UL23: không checkbox trong form có chân lưu), nằm trong «Tuỳ chọn khác» | ô tick | **LỆCH — chưa duyệt** (L5, bắt buộc theo luật UL23; kèm L4) |
| 10 | `Lưu nháp` khoá khi form chưa hợp lệ (F-09-01 M4) | KHÔNG khoá: bấm Lưu nháp ⇒ hiện mọi lỗi trên ô + nhảy tới ô lỗi đầu (`[jumpToInvalid]`) | khoá mờ | **LỆCH — chưa duyệt** (L6: dev #4) |
| 11 | Lỗi chặn (mức thuế chưa ánh xạ…) = `g-note` tông lỗi ở đầu thân + nút `Mở Ánh xạ mức thuế` | đúng | có | KHỚP |
| 12 | Vượt trần: hộp M10 tự dựng 3 nút `Bật gộp dòng` / `Tách thành k hoá đơn nháp` / `Huỷ` (R-09-01-10) | đúng, `dialog-lg` để 3 nút một hàng; `Huỷ` đóng cả hộp lập; còn vượt trần chưa xử lý thì cột phải có nút `Chọn cách xử lý` để mở lại hộp | hộp thường | KHỚP SRS (cỡ hộp lớn hơn SRS `dialog-md` — SRS im lặng về chiều rộng thật; xem UI-09-01-15) |
| 13 | Thẻ tóm tắt: N bill · M đơn · K dòng · Tổng tiền · Tổng thuế · Số dòng âm; ghi chú dòng âm; ghi chú bill nằm nháp khác | đúng; thêm «Thành tiền trước thuế» và «Bằng chữ» (R-09-01-18) | khối chỉ đọc | KHỚP (hai dòng thêm lấy từ R-09-01-17 / 18) |
| 14 | M5 `dialog-fullscreen` KHÔNG footer; khung 1·2; 4 tab (F-09-01 M5) | đúng: thẻ trái + `g-tabs` 4 tab, thân không cuộn, cột tự cuộn | tab thường | KHỚP |
| 15 | Đầu hộp M5: `Lưu` · `Kiểm tra` · `Xem trước hoá đơn` · `Lịch sử` · `Xoá nháp` (`g-dialog-header [actions]`) | `Lưu` (chính) + `Kiểm tra` + `Xem trước hoá đơn` + `Xoá nháp` (nguy hiểm) hiện ngoài; chỉ `Lịch sử` vào ⋮ (nút `out:false`, chỉ khi có quyền); × hỏi «bỏ thay đổi chưa lưu?» | có | đạt — dev yêu cầu `Xoá nháp` hiện thẳng 2026-12-15 (decisions #52; đã soi ở 1366: một hàng, không tràn) |
| 16 | M5 `Lưu` khoá khi chưa đổi hoặc không hợp lệ | KHÔNG khoá khi lỗi (dev #4); nút Lưu nhảy tới ô lỗi đầu, mở đúng tab / dòng / «Tuỳ chọn khác» chứa ô lỗi | — | **LỆCH — chưa duyệt** (L6) |
| 17 | Tab *Dòng hoá đơn*: STT · Mô tả* · Mã hàng · ĐVT* · SL · Đơn giá · Tiền trước thuế · Loại thuế (pill) · Tiền thuế; dòng giảm giá gắn «Chiết khấu»; dòng gộp có `Bảng kê` | đúng; sửa Mô tả / Mã hàng / ĐVT trong dòng mở rộng (nút bút chì); `Mã hàng` hiện dòng mờ DƯỚI Mô tả; tiêu đề cột «ĐVT», «Trước thuế», «Loại thuế» viết gọn; pill thuế viết gọn (10%, KCT, KKKNT) có `title` đầy đủ | lưới chỉ đọc | LỆCH — chưa duyệt (UI-09-01-18: Mô tả phải đủ rộng ở 1366) |
| 18 | Tab *Bill*: lưới bill + `Bỏ bill` (hộp xác nhận nêu số dòng bị bỏ) + `Thêm bill` mở danh sách đủ điều kiện (như M3) | đúng; danh sách thêm bill hiện ngay trong tab (không mở hộp thứ hai) | có | KHỚP (cách mở danh sách là SRS im lặng `[AI-PROPOSED]`) |
| 19 | Tab *Tổng hợp thuế*: bảng chỉ đọc theo loại thuế suất | đúng | có | KHỚP |
| 20 | Đổi nguồn người mua ⇒ xác nhận «Đổi nguồn sẽ xoá thông tin người mua hiện tại» | đúng (`ConfirmationDialogComponent`) | có | KHỚP |
| 21 | Nháp không còn Draft: mọi ô chỉ đọc, chỉ còn `Lịch sử` | đúng (`form.disable()`, ghi chú «chỉ xem» ở thẻ trái) | có | KHỚP |
| 22 | M10 `dialog-2xl`: đầu hộp `Lưu` · `Kiểm tra` · `Xoá nháp` · `Lịch sử` · `Đóng` (F-09-03 M5) | `Lưu` + `Đóng` ở FOOTER (`g-dialog-footer [jumpToInvalid]`); `Kiểm tra` + `Xoá nháp` (nguy hiểm) ngoài đầu hộp, chỉ `Lịch sử` vào ⋮ (khi có quyền; decisions #52) | có | **LỆCH — chưa duyệt** (L7: `master-detail-dialog` / `form-dialog` có footer — nút chính ở chân hộp, nhảy tới ô lỗi) |
| 23 | M10 khối cha `ct-info` 3 cột + ô Lý do* / Số văn bản / Ngày văn bản | `ct-info` 4 cột (số gốc, ký hiệu, ngày lập, người mua, tổng gốc …) + hàng ô (`Lý do` rộng 2 cột) | có | KHỚP |
| 24 | M10 khối con 1: lưới bill có cột chọn; dòng vướng xám + câu vướng (không hiện mã — dev 2026-12-24) | cột chọn = CÔNG TẮC `ct-slide-toggle` (UL23); dòng vướng xám, công tắc khoá, `title` nêu lý do | `ct-checkbox` ở lưới | **LỆCH — chưa duyệt** (L8: UL23 cấm checkbox trong hộp có chân lưu) |
| 25 | M10 khối con 2 chỉ xem, KHÔNG nút Thêm dòng; cột «Loại thuế dòng gốc»; cảnh báo cam khi thuế khác | đúng (`showOriginal`); cột viết gọn «Thuế gốc» | có | KHỚP |
| 26 | M10 dải tổng cuối hộp, căn phải: Tổng hoá đơn điều chỉnh · Tổng sau điều chỉnh (đỏ + «không được âm» khi âm) | dải 4 ô: Tổng gốc · Đã phát hành · Nháp này · Tổng sau điều chỉnh; âm ⇒ đỏ + `g-note` lỗi; căn lề trái từng ô (khuôn `g-band-items`) | dải chữ | LỆCH — chưa duyệt (UI-09-03-10: thêm hai ô đối chiếu từ R-09-03-…; khuôn lõi không có căn phải) |
| 27 | Lỗi «chưa chọn bill» (không gắn ô) | viền đỏ khung bảng `[invalid]` + một dòng chữ dưới bảng (đúng mẫu lõi `simple-table-invalid`) | có | LỆCH — chưa duyệt (L9: UL34 cấm chữ lỗi tự vẽ; bảng không có ô nhập để gắn lỗi) |
| 28 | Rỗng / lỗi tải / đang tải mọi màn | `g-empty-state` / `g-error-state` + Thử lại / `g-skeleton` cùng hình | có | KHỚP (SRS ghi «Thử lại») |
| 29 | Cột «Số giấy tờ» hiện nguyên văn ở M5 / M10 (D90, UI-09-01-10) | M5: ô thường trong «Tuỳ chọn khác»; M10: thông tin cha chỉ đọc nguyên văn | có | KHỚP |
| 30 | Ảnh / bản vẽ của dev | không có | — | SRS im lặng |

## 2. Thiết kế từng màn
### 2.1 M4 — Hộp lập hoá đơn nháp (`form-dialog`, `dialog-xl`, hai cột; tạo xong mở M5 hoặc M8)
**Sơ đồ KHỐI (phần chính — bố cục trước, control sau):**
| Khối | Vị trí (cột / hàng · tỉ lệ cột) | Nội dung chính | Luôn thấy ở 1366×768? | Trạng thái của khối | Ví dụ doc-v3 dựng khối |
|---|---|---|---|---|---|
| ① Người mua | cột trái, hàng 1 · 3fr | Nguồn người mua* · Tìm đối tác / khách · Người mua* · MST · Địa chỉ · Email | có | khoá ô tìm khi nguồn = Nhập tay; lỗi trên ô; MST sai ⇒ cảnh báo cam trên ô | `form/form-group-numbered` · `ct-field/ct-field-label-help` |
| ② Hoá đơn | cột trái, hàng 2 · 3fr | Loại hoá đơn* · Hình thức thanh toán* | có | Hình thức thanh toán trống + bắt buộc khi chưa suy ra được | `form/form-group-numbered` · `ct-select` |
| ③ Tuỳ chọn khác | cột trái, hàng 3 · 3fr (thu gọn) | Loại giấy tờ · Số giấy tờ · Mã đơn vị QHNS · Có mã của cơ quan thuế · Gộp dòng | dòng tiêu đề + tóm tắt có; thân đóng | tự mở khi Lưu nhảy tới ô lỗi trong nhóm | `expansion/expansion-size-sm` |
| ④ Tóm tắt hoá đơn | cột phải · 2fr | Số bill · Số đơn · Số dòng · Dòng âm · Trước thuế · Tiền thuế · Tổng tiền · Bằng chữ · ghi chú (dòng âm, bill nằm nháp khác, vượt trần) | có | đếm / tiền tính lại khi bật Gộp dòng; âm ⇒ đỏ | `dialog-parts/dialog-parts-summary-band` · `ct-info/ct-info-layouts` |
| ⑤ Xem trước dòng hoá đơn | hàng cuối, toàn chiều rộng (thu gọn) | bảng dòng + bảng tổng hợp thuế (chỉ xem) | tiêu đề + «12 dòng · 4 loại thuế suất» có; thân đóng | — | `expansion/expansion-size-sm` · `table/simple-table-custom` |
| ⓪ Lỗi chặn | đầu thân, chỉ khi có | `g-note` đỏ «thông điệp» (không hiện mã vướng — dev 2026-12-24) + nút `Mở Ánh xạ mức thuế` | có (đẩy các khối xuống) | chỉ khi `blockIssues` ≠ rỗng | `dialog-parts/dialog-parts-status` |
| Chân hộp | dưới cùng | `Đóng` · `Lưu nháp` (chính, không khoá, `jumpToInvalid`) | có | đang lưu ⇒ vòng quay trên nút, hộp khoá | `dialog-parts/dialog-parts-create` |

**Thứ tự mắt đọc = thứ tự Tab:** Nguồn người mua → Tìm đối tác → Người mua → MST → Địa chỉ → Email → Loại hoá đơn → Hình thức thanh toán → (Tuỳ chọn khác: Loại giấy tờ → Số giấy tờ → Mã QHNS → Có mã CQT → Gộp dòng) → Xem trước → Đóng → Lưu nháp. Không tự focus khi mở hộp (`autoFocus: false`, dev #4).
**Ô bắt buộc trong khung đầu (không cuộn):** Nguồn người mua*, Người mua*, Loại hoá đơn*, Hình thức thanh toán* — thấy cả ở 1366×768 (ảnh mục 7b); chỉ ca «lỗi chặn» có thêm hộp đỏ đẩy các khối xuống nhưng bốn ô vẫn nằm trong khung. **Khối dính:** chân hộp; thẻ Tóm tắt nằm cùng hàng với form (không cuộn riêng).

**Hình phác theo khối (phụ lục):**
```
+-- Lập hoá đơn nháp từ 5 bill -------------------------------------------------------[x]--+
| [!] Có mức thuế chưa ánh xạ ...   [Mở Ánh xạ mức thuế]      (chỉ khi có lỗi chặn)       |
| +-- Người mua ---------------------------+  +-- Tóm tắt hoá đơn ----------------------+ |
| | Nguồn* [Đối tác v]  Tìm [Công ty ... x]|  | Số bill 5  Số đơn 3  Số dòng 12  Âm 0   | |
| | Người mua* [............] MST [.......]|  | Trước thuế | Tiền thuế | Tổng tiền      | |
| | Địa chỉ [..............] Email [......]|  | Bằng chữ: ...                            | |
| +-- Hoá đơn -----------------------------+  | [ghi chú dòng âm / bill nằm nháp khác]   | |
| | Loại* [GTGT v]  Thanh toán* [CK v]     |  +------------------------------------------+ |
| +-- Tuỳ chọn khác  Có mã CQT · Gộp: tắt  v |                                              |
| +-- Xem trước dòng hoá đơn  12 dòng · 4 loại thuế  v ------------------------------------+ |
| [Đóng]                                                                      [Lưu nháp]  |
+-----------------------------------------------------------------------------------------+
```
**Ô trong từng khối**
| # | Khối | Ô | Control (tên thật) | Tham số | Nhãn VI | Gợi ý | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|---|---|---|---|
| 1 | ① | `buyerSourceType` | `ct-field type="select"` | `valueField=id nameField=name isNumber`, `labelTooltip` | Nguồn người mua | Nhập tay · Đối tác · Khách | có | đổi ⇒ xoá người mua đang điền | F-09-01 M4, R-09-01-… |
| 2 | ① | `buyerSourceId` | `ct-autocomplete` (cục bộ trong mẫu) | `[label]` + `[placeholder]` theo nguồn | Tìm đối tác / Tìm khách | «Gõ tên hoặc mã» | không | khoá khi nguồn = Nhập tay; chọn ⇒ điền Người mua / MST / Địa chỉ / Email | UI-09-01-8 |
| 3 | ① | `buyerName` | `ct-field` text | max 200 | Người mua | — | có | — | F-09-01 |
| 4 | ① | `buyerTaxCode` | `ct-field` | `kind="taxCode" kindMode="warn"`, max 20 | Mã số thuế | — | có khi nguồn = Đối tác | MST sai định dạng ⇒ cảnh báo cam trên ô | R-09-01-… |
| 5 | ① | `buyerAddress` | `ct-field` text | max 500 | Địa chỉ | — | có khi Đối tác hoặc đã có MST | — | R-09-01-… |
| 6 | ① | `buyerEmail` | `ct-field` | `kind="email"`, max 100 | Email | — | không | — | F-09-01 |
| 7 | ② | `invoiceType` | `ct-field type="select"` | 2 giá trị | Loại hoá đơn | GTGT · Bán hàng | có | — | F-09-01 |
| 8 | ② | `paymentMethod` | `ct-field type="select"` | 2 giá trị | Hình thức thanh toán | Tiền mặt · Chuyển khoản | có | điền sẵn khi suy ra được (R-09-01-27), không thì trống | R-09-01-27 |
| 9 | ③ | `buyerIdType` | `ct-field type="select"` | 2 giá trị | Loại giấy tờ | CCCD · Hộ chiếu | không | — | F-09-01 |
| 10 | ③ | `buyerIdCard` | `ct-field type="text"` | max 20, `note` | Số giấy tờ | — | không | nút `Lấy số giấy tờ của khách` khi nguồn = Khách | UI-09-01-10 |
| 11 | ③ | `buyerBudgetUnitCode` | `ct-field type="text"` | ≤ 7 chữ / số | Mã đơn vị quan hệ ngân sách | — | không | — | F-09-01 |
| 12 | ③ | `hasTaxAuthorityCode` | `ct-field type="toggle"` | trong `.ct-toggle-field` | Có mã của cơ quan thuế | mặc định bật | không | — | F-09-01 |
| 13 | ③ | `linesMerged` | `ct-field type="toggle"` | — | Gộp dòng | mặc định tắt | không | bật ⇒ thẻ Tóm tắt + xem trước dùng dòng gộp | R-09-01-10 |

**Nút:** chính `Lưu nháp` (biểu tượng lưu, không khoá); phụ `Đóng`; hộp vượt trần: `Bật gộp dòng` (chính khi gộp đang tắt) · `Tách thành k hoá đơn nháp` · `Huỷ`; lỗi chặn: `Mở Ánh xạ mức thuế`. Không «Lưu và thêm mới» (`<!-- SAVENEW-NA -->`: lập xong cần xem kết quả M5 / M8).
**Chữ giao diện:** khoá `e-invoice.createDialog.*`, `e-invoice.section.*`, `e-invoice.summary.*`, `e-invoice.more.*`, `e-invoice.overLimit.*`, `e-invoice.previewLines.*` (đã THÊM vào `features/main/e-invoice/i18n/{vi,en}.json`; không đổi / xoá khoá cũ).
**Tiếp cận:** nhãn + lỗi gắn ô do lõi (`aria-invalid`, `aria-describedby`); tổng âm có chữ; thân hộp `aria-busy` khi tải / lưu; khung xương có `role="status"` ẩn.

### 2.2 M5 — Hộp sửa nháp (`multi-tab-dialog`, `dialog-fullscreen`, KHÔNG footer)
**Sơ đồ KHỐI:**
| Khối | Vị trí | Nội dung chính | Luôn thấy ở 1366×768? | Trạng thái của khối | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| Đầu hộp | trên cùng | tiêu đề «Sửa hoá đơn nháp Nháp số N» + pill trạng thái / «Cần kiểm lại» / «Người mua đã bị che»; `Kiểm tra` · `Xem trước hoá đơn` · `Xoá nháp` · `Lưu` · ⋮ (Lịch sử, chỉ khi có quyền) · × | có | `Lưu` ẩn khi không còn Draft; lỗi tải ⇒ chỉ ⋮ + × | `dialog-parts/dialog-parts-title-suffix` · `dialog-parts/dialog-parts-slots` |
| Thẻ «Thông tin hoá đơn» | cột trái hẹp (1fr, tối thiểu `--g-split-aside-min`) | `ct-info` 2 cột: Số nháp · Ngày lập · Trạng thái · Trước thuế · Tiền thuế · Tổng tiền · Bằng chữ · Người tạo · Cập nhật cuối; ghi chú «Cần kiểm lại» / «Người mua đã bị che» / «Nháp thay thế …» / «chỉ xem» ngay dưới (KHÔNG banner phía trên tab) | có | skeleton khi tải | `layout/layout-split` · `pattern-multi-tab-dialog/multitab-skeleton` · `ct-info/ct-info-layouts` |
| Tab 1 «Người mua và thiết lập» | cột phải, tab đầu | khối ① + ② + ③ giống M4 (cùng `parts/`) | có | nhãn «Người mua đã bị che» ở tiêu đề khối khi bị che | như M4 |
| Tab 2 «Dòng hoá đơn (n)» | cột phải | lưới dòng + dòng mở rộng sửa Mô tả* / Mã hàng / ĐVT* | có (≥ 30 dòng ⇒ cuộn TRONG tab) | dòng lỗi tô đỏ; dòng gộp có `Bảng kê`; dòng giảm giá có nhãn «Chiết khấu» | `table/simple-table-row-detail` · `popover/popover-basic` |
| Tab 3 «Bill (n)» | cột phải | lưới bill + `Bỏ bill` + `Thêm bill` (danh sách bill đủ điều kiện hiện ngay trong tab) | có | rỗng ⇒ `g-empty-state` + `Thêm bill` | `table/simple-table-custom` · `states/states-lifecycle` |
| Tab 4 «Tổng hợp thuế» | cột phải | bảng chỉ xem theo loại thuế suất | có | — | `table/simple-table-basic` |

**Thứ tự Tab:** đầu hộp (Kiểm tra → Xem trước → Xoá nháp → Lưu → ⋮ → ×) → thẻ trái (chỉ đọc) → hàng tab → nội dung tab đang mở. Không tự focus khi mở. **Ô bắt buộc không cuộn:** bốn ô như M4 nằm trong tab 1 (ảnh 1366 mục 7b). **Khối dính:** đầu hộp + thẻ trái + hàng tab (thân hộp không cuộn; từng cột tự cuộn).
**Hình phác:**
```
+-- Sửa hoá đơn nháp Nháp số 131 [Nháp]              [Kiểm tra][Xem trước][Xoá nháp][Lưu][⋮][x] --+
| +-- Thông tin hoá đơn --+  [Người mua và thiết lập][Dòng hoá đơn 8][Bill 3][Tổng hợp thuế] |
| | Số nháp  | Ngày lập   |  +---------------------------------------------------------+ |
| | Trạng thái| Trước thuế |  | ① Người mua   ② Hoá đơn   ③ Tuỳ chọn khác (như M4)     | |
| | Tiền thuế | Tổng tiền  |  |                                                         | |
| | Bằng chữ ...           |  | (tab Dòng: bảng + bút chì → ô sửa Mô tả / Mã hàng / ĐVT) | |
| | [ghi chú trạng thái]   |  +---------------------------------------------------------+ |
+-----------------------+   (không footer)
```
**Ô trong từng khối:** tab 1 như M4 #1–#13 (cùng khối `parts/`); mỗi dòng ở tab 2 có form riêng: `description` (`ct-field` text, max 500, bắt buộc, rộng 2 cột) · `itemCode` (max 50) · `unit` (max 50, bắt buộc) — nằm trong dòng mở rộng `g-form-row--4`. Ô không sửa được (SL, đơn giá, tiền, thuế) chỉ hiển thị.
**Nút:** chính `Lưu` (đầu hộp, `createDialogSaveFlow`: toast · lỗi theo ô · nhảy tới ô lỗi đầu, tự chuyển tab / mở dòng / mở «Tuỳ chọn khác»); phụ `Kiểm tra`, `Xem trước hoá đơn`; nguy hiểm `Xoá nháp` (nút hiện thẳng ở đầu hộp, decisions #52); × hỏi «bỏ thay đổi chưa lưu?» khi đã sửa. Hộp xác nhận: đổi nguồn người mua; bỏ bill (nêu số dòng sẽ bị bỏ).
**Chữ giao diện / Tiếp cận:** `e-invoice.editDialog.*`, `e-invoice.tab.*`, `e-invoice.info.title`, `e-invoice.bills.*`, `e-invoice.changeSource.*`, `e-invoice.discard.*`, `e-invoice.removeBillConfirm.*`; tab có số đếm (badge); nút bút chì có `aria-label` + `aria-expanded`.

### 2.3 M10 — Hộp sửa nháp điều chỉnh (`master-detail-dialog`, `dialog-2xl`)
**Sơ đồ KHỐI:**
| Khối | Vị trí | Nội dung chính | Luôn thấy ở 1366×768? | Trạng thái | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| Đầu hộp | trên cùng | «Sửa hoá đơn điều chỉnh nháp …» + pill trạng thái; `Kiểm tra` · `Xoá nháp` · ⋮ (Lịch sử, chỉ khi có quyền) · × | có | không còn Draft ⇒ chỉ Lịch sử | `dialog-parts/dialog-parts-size` (2xl) |
| ① Cha: thông tin gốc + lý do | hàng 1 | `ct-info` 4 cột (hoá đơn gốc, ký hiệu, ngày lập, người mua, số giấy tờ nguyên văn, tổng gốc) + Lý do* (2 cột) · Số văn bản · Ngày văn bản | có | ô sửa được khoá khi không còn Draft | `ct-info/ct-info-layouts` · `form/form-group-numbered` |
| ② Con 1: bill điều chỉnh khả dụng | hàng 2 | lưới bill: công tắc chọn · mã đặt phòng · Folio · Trang · Số GD · Tổng Revenue · Có GD điều chỉnh · Điều kiện | có phần đầu; lưới dài cuộn trong thân | dòng vướng xám + công tắc khoá + mã vướng; chưa chọn bill ⇒ viền đỏ + chữ dưới bảng; rỗng ⇒ `g-empty-state` | `table/simple-table-invalid` · `table/simple-table-custom` |
| ③ Con 2: dòng điều chỉnh | hàng 3 | bảng chỉ xem (không ô nhập / không `Thêm dòng`) + cột «Thuế gốc» + cảnh báo cam khi thuế khác | cuộn | rỗng khi chưa chọn bill | `table/simple-table-custom` |
| Dải tổng | giữa thân và chân hộp, luôn thấy | Tổng gốc · Đã phát hành · Nháp này · Tổng sau điều chỉnh (+ bằng chữ) | có | âm ⇒ đỏ + `g-note` lỗi «không được âm» | `dialog-parts/dialog-parts-summary-band` |
| Chân hộp | dưới | `Đóng` · `Lưu` (không khoá, `jumpToInvalid`) | có | không còn Draft ⇒ `readonly` | `dialog-parts/dialog-parts-edit` |

**Thứ tự Tab:** ô Lý do → Số văn bản → Ngày văn bản → công tắc từng bill → (lưới dòng chỉ đọc) → Đóng → Lưu. **Ô bắt buộc không cuộn:** Lý do*. **Khối dính:** dải tổng + chân hộp.
**Ô:** `reason` (`ct-field type="textarea"`, 5–500, đếm ký tự, `note` nhắc không ghi dữ liệu cá nhân) · `agreementRef` (text ≤ 100) · `agreementDate` (`ct-field type="date"`, không sau ngày hệ thống do máy chủ kiểm) · `billsPicked` (control ẩn, `required` — gắn lỗi cho bảng) · công tắc chọn mỗi dòng bill (`ct-slide-toggle`, khoá khi `isEligible=false`).
**Nút:** chính `Lưu`; phụ `Đóng`, `Kiểm tra`; nguy hiểm `Xoá nháp` (nút hiện thẳng ở đầu hộp, decisions #52). **Chữ / Tiếp cận:** `e-invoice.adjustBox.*`, `e-invoice.adjustDialog.*`; công tắc có nhãn đọc màn hình «Chọn bill {mã} – {folio}»; âm có chữ, không chỉ màu.

## 2.0b Vòng 2 — SRS ↔ bản mẫu ↔ màn thật (một danh sách + hộp «Thêm hoá đơn»)
| # | Điểm (nguồn) | Bản mẫu | Màn thật hiện tại | Trạng thái |
|---|---|---|---|---|
| V1 | Ba màn danh sách chuyển bằng tab (UI-09-01-1) + tab Ký / Đã phát hành (F-09-02, F-09-03) | MỘT danh sách mọi trạng thái, chip: Tất cả · Nháp · Đã ký · Đã phát hành · Đã điều chỉnh · Đã thay thế · Đã huỷ | 5 tab | LỆCH — có duyệt (decisions #35) |
| V2 | Màn M2 «Bill chưa lập hoá đơn» riêng (R-09-01-56) | nhập vào hộp chọn; mặc định 30 ngày tính tới ngày hệ thống | tab riêng | LỆCH — chưa duyệt (UI-09-01-20: quyền `VIEW_UNINVOICED` riêng và xuất Excel của M2 cần chỗ) |
| V3 | Đơn vị chọn là bill (trang Folio), không chọn từng giao dịch (R-09-01-6, BR-M09-020) | đúng; mở dòng chỉ để XEM các lần phát sinh dịch vụ (không tích) | chọn theo bill, không xem được dịch vụ | KHỚP; phần mở dòng là SRS im lặng `[AI-PROPOSED]` |
| V4 | Công tắc «Hiện bill không đủ điều kiện» mặc định bật (R-09-01-6) | đúng (ô tick ở đầu bảng), dòng vướng mờ + lý do + khoá ô tích | đúng | KHỚP |
| V5 | Chọn tất cả ≤ 1000 bill đủ điều kiện theo bộ lọc | «Chọn tất cả n dòng đang lọc» hiện khi kết quả dài hơn một trang; ô ở tiêu đề tích trang đang xem | nút «Chọn tất cả bill đủ điều kiện» | KHỚP (máy chủ giữ trần 1000) |
| V6 | Lập nháp xong qua hộp M4 | bấm «Thêm vào hoá đơn» ⇒ mẫu thêm thẳng một dòng nháp (không vẽ lại M4) | M4 | KHỚP khi dựng thật: mở M4 đang có |
| V7 | Thêm bill vào nháp: theo mã đặt phòng (M5, tab Bill) | cùng hộp chọn, tiêu đề «Thêm bill vào Nháp số N»; mở được từ ⋮ của dòng nháp (trừ nháp điều chỉnh) | chỉ trong M5, tìm theo mã | LỆCH — chưa duyệt (UI-09-01-21: lối tắt `[AI-PROPOSED]`) |
| V8 | Danh sách hoá đơn không có cột mã đặt phòng | thêm cột «Mã đặt phòng» (mã đầu + «+n») và ô lọc | không có | SRS im lặng `[AI-PROPOSED]` — cần máy chủ (mục 8) |
| V9 | «Tất cả» trạng thái (máy chủ chỉ có 3 góc nhìn Nháp / Ký / Đã phát hành) | chip «Tất cả» + đếm theo từng trạng thái | mỗi tab một góc nhìn | cần máy chủ (mục 8) |
| V10 | Hành động theo trạng thái | dùng chính `signActions` / `issuedActions` / `isAdjustmentDraft` của màn thật; việc kế tiếp hiện thẳng, còn lại trong ⋮ | mỗi tab một bộ nút | KHỚP quy tắc; gom một cột |
| V11 | Menu «Tra cứu hoá đơn điện tử» (nhật ký, bill đã khoá) | giữ nguyên, không vẽ | menu riêng | SRS im lặng — UI-09-01-22 |
| V12 | Phân trang danh sách bill | 20 / 50 / 100, mặc định 50 | M3 có phân trang | KHỚP |

### 2.4 M1 — «Hoá đơn điện tử» (`list`, một danh sách)
| Khối | Vị trí | Nội dung chính | Luôn thấy ở 1366×768? | Trạng thái của khối | Ví dụ / mẫu dựng khối |
|---|---|---|---|---|---|
| Đầu trang | trên cùng | tiêu đề · «Thêm hoá đơn» (chính) · «Xuất Excel» · ⋮ | có | vai chỉ xem: không «Thêm hoá đơn» | `g-header` như màn thật |
| Cảnh báo cấu hình | dưới đầu trang, khi có | `g-note` | có | — | như màn thật |
| Chip trạng thái + «Bộ lọc nâng cao» | hàng công cụ | 7 chip có số đếm | có | — | `g-list-toolbar` · `StatusChipsState` |
| Bảng | thân | ô chọn · STT · Số · Trạng thái · Ngày lập · Người mua · Tổng tiền · Mã đặt phòng · Ngày phát hành · Hành động (ẩn: mã tra cứu, quan hệ, số bill, người tạo). Tiền đứng sau người mua để thấy được ở 1366 | cuộn trong khung | rỗng / lọc không ra / đang tải / lỗi | `g-table-template`, lọc ở tiêu đề cột |
| Chân bảng | dưới | tổng · «Ký (n)» · «Xuất dòng chọn» · «Xoá nháp (n)» · phân trang | có | nút hàng loạt mờ khi n = 0 (như màn thật) | `g-table-footer` |

### 2.5 Hộp «Thêm hoá đơn» (hộp chọn, `dialog-2xl`, không chân lưu)
| Khối | Vị trí | Nội dung chính | Luôn thấy ở 1366×768? | Trạng thái của khối | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| Đầu hộp | trên | «Thêm hoá đơn — chọn dữ liệu phát sinh dịch vụ» hoặc «Thêm bill vào Nháp số N» | có | — | `dialog-parts/dialog-parts-size` |
| Dòng quy tắc | hàng 1 | câu điều kiện · ô tick «Hiện bill không đủ điều kiện» | có | — | `g-cluster--between` |
| Bảng chọn | thân | tích · mở · Mã đặt phòng · Khách / đối tác · Ngày hoàn tất · Phòng · Trang · Tiền DV · Ghi chú (vướng / đang ở nháp khác) | có; khung cao cố định 52vh (lọc / đổi trang / đang tải thì hộp không nhảy), dòng cuộn trong khung, tiêu đề + hàng lọc đứng yên | rỗng · khoảng ngày quá 31 · đang tải (`g-skeleton`) · lỗi (`g-error-state`) | `table/simple-table-find` · `table/simple-table-row-detail` |
| Bảng con | dòng mở rộng | Ngày · Dịch vụ · Số lượng · Đơn giá · Tiền DV (chỉ xem) | khi mở | — | `table/simple-table-row-detail` |
| Phân trang | dưới bảng | 20 / 50 / 100 | có | — | `mat-paginator` |
| Chân hộp | dưới | trái: «Đã chọn n dòng · đơn · Tiền DV» · Bỏ chọn · Chọn tất cả; phải: Đóng · «Thêm vào hoá đơn (n)» (không khoá — chưa tích thì nhắc) | có | — | `mat-dialog-actions` |

```
+-- Thêm hoá đơn — chọn dữ liệu phát sinh dịch vụ ------------------------------------[x]--+
| Chỉ đơn đã hoàn tất; khoảng ngày tối đa 31 ngày...      [x] Hiện bill không đủ điều kiện |
| [ ] v  Mã đặt phòng  Khách / đối tác  Ngày hoàn tất  Phòng   Trang   Tiền DV   Ghi chú   |
|        [.........]   [...........]    [từ - đến]     [....]                              |
| [x] >  BK-...00021   Nguyễn Văn Minh  15/12          402        1    1.400.000           |
| [ ] >  BK-...00025   Đối tác Agoda    10/12          103        1      850.000 Đã nằm... |
|                                                                   1 - 50 / 132   <  >    |
| Đã chọn 1 dòng · 1 đơn  [Bỏ chọn] [Chọn tất cả 110]              [Đóng] [Thêm vào (1)]  |
+------------------------------------------------------------------------------------------+
```

## 3. Lệch luật lõi (`ux/kinds`, `ux-global`) — CHỜ DEV DUYỆT
> FE dựng THEO LUẬT LÕI cho mọi dòng `chờ dev`; chỉ dòng `dev duyệt YYYY-MM-DD` mới dựng theo đề xuất. Bản mẫu vẽ theo đề xuất để dev nhìn.
| Điểm | Luật lõi (mã) | Khuôn mặc định | Đề xuất | Lý do | Ai đề xuất | Trạng thái |
|---|---|---|---|---|---|---|
| L1. Thay nhóm nút `ct-choice-group` của SRS (Nguồn người mua / Loại hoá đơn / Hình thức thanh toán) bằng ô chọn | `kinds/form-dialog.md` (khuôn nhóm lựa chọn ít giá trị) · UI-09-01-8 | nhóm nút phân đoạn | `ct-field type="select"` (3 / 2 / 2 giá trị). Phương án khác: `ct-radio-group` có nhãn nếu dev muốn thấy cả hai giá trị | dev «không đẹp, không dùng nhóm nút liền khối trong form» | dev (yêu cầu — 0b #2) | dev duyệt 2026-12-10 |
| L2. Ô tìm đối tác / khách cục bộ trong mẫu | `ct-autocomplete-api` (UI-09-01-8) | gọi API ≤ 20 | mẫu dùng `ct-autocomplete` danh sách giả (chỉ FE); màn thật dùng `ct-autocomplete-api` | bản mẫu không có API | AI | dev duyệt 2026-12-10 |
| L3. Cảnh báo MST sai nằm TRÊN ô, không ở thẻ tóm tắt | `kinds/form-dialog.md` «Validate chuẩn form» (lỗi trên ô) | cảnh báo trong thẻ tóm tắt (SRS) | `ct-field kind="taxCode" kindMode="warn"` + thẻ tóm tắt không lặp | luật lõi lỗi nằm trên ô (dev 2026-12-04) | AI | dev duyệt 2026-12-10 |
| L4. Nhóm «Tuỳ chọn khác» thu gọn (accordion) trong hộp nhập | `kinds/form-dialog.md` (nhóm ô có tiêu đề + biểu tượng; không giấu ô bắt buộc) | mọi ô hiện | Loại + Số giấy tờ, Mã QHNS, hai công tắc vào accordion có dòng tóm tắt; tự mở khi Lưu nhảy tới ô lỗi trong nhóm; không có ô bắt buộc bên trong | dev «ô hay nhập trước, ô ít dùng xuống dưới» | dev (yêu cầu — 0b #3) | dev duyệt 2026-12-10 |
| L5. Cờ đúng / sai là công tắc, không ô tick | UL23 | công tắc `type="toggle"` | áp đúng luật (không phải lệch) | UL23 | — | không lệch — ghi để đối chiếu SRS «ô tick» |
| L6. `Lưu nháp` / `Lưu` không khoá khi form lỗi | SRS khoá khi chưa hợp lệ; luật lõi `form-dialog.md` «jumpToInvalid» | khoá mờ | không khoá; bấm ⇒ hiện mọi lỗi + nhảy tới ô lỗi đầu | dev «validate chỉ dùng lõi / nút chính không khoá» | dev (yêu cầu — 0b #4) | dev duyệt 2026-12-10 |
| L7. M10: `Lưu` ở chân hộp, không ở đầu hộp (SRS F-09-03 M5) | `kinds/master-detail-dialog.md` + `form-dialog.md` (nút chính ở `g-dialog-footer`) | `Lưu` ở đầu hộp (SRS) | `Lưu` + `Đóng` ở footer; `Kiểm tra` ngoài đầu hộp | hộp có footer đã có chỗ chuẩn; tránh hai nút `Lưu` | AI | dev duyệt 2026-12-10 |
| L8. Cột chọn bill = công tắc `ct-slide-toggle` | UL23 (cấm `ct-checkbox` trong hộp có chân lưu) | checkbox ở lưới | công tắc có nhãn đọc màn hình | UL23 bắt buộc; lưới `g-simple-table` không có cột chọn dựng sẵn (đề xuất 5b-2) | AI | dev duyệt 2026-12-10 |
| L9. Lỗi «chưa chọn bill» = viền đỏ khung bảng + MỘT dòng chữ dưới bảng | UL34 (cấm chữ lỗi tự vẽ), `NOFIELD-OK` (hộp `g-note--error` cho lỗi không thuộc ô) | `g-note--error` | giữ đúng mẫu lõi `table/simple-table-invalid` (`[invalid]` + dòng chữ), đánh dấu `<!-- VALIDATE-OK: … -->` | lõi tự dùng mẫu này; dòng chữ ngắn nằm dưới bảng, không chen vào luồng form | AI | dev duyệt 2026-12-10 |
| L10. Đầu hộp M5 có BA nút chữ (`Kiểm tra`, `Xem trước hoá đơn`, `Xoá nháp`) + một nút chính + ⋮ | `ux-global` (nút hay dùng không giấu trong ⋮; không menu ⋮ một mục) | — | `Kiểm tra`, `Xem trước hoá đơn`, `Xoá nháp` (nguy hiểm) ngoài (`out:true`); chỉ `Lịch sử` vào ⋮ | ban đầu AI cho `Xoá nháp` vào ⋮ vì hiếm dùng (dev duyệt 2026-12-10); dev yêu cầu hiện thẳng 2026-12-15 vì menu ⋮ chỉ còn một mục | dev | dev yêu cầu 2026-12-15 (decisions #52) |
| L11. Một danh sách gộp ba góc nhìn thay ba màn `list` chuyển tab | UI-09-01-1 (SRS) | tab theo việc | một danh sách + chip trạng thái | dev yêu cầu (decisions #35) | dev | dev duyệt 2026-12-15 |
| L12. Ô tick trong hộp chọn (chọn dòng, hiện bill vướng) | UL23 chỉ cấm ở hộp có chân lưu | — | `ct-checkbox` | hộp chọn không phải form nhập, không có chân lưu; màn chọn bill thật cũng dùng ô tick | — | không lệch |
| L13. Chân hộp chọn dùng `mat-dialog-actions` có dòng tóm tắt, không `g-dialog-footer` | `g-dialog-footer` là chân của form lưu | — | `mat-dialog-actions` | hộp chỉ trả lựa chọn về màn gọi, không lưu | AI | chờ dev |

## 4. Ánh xạ cho `/analyst` (gợi ý — `screens-check` mới chốt)
- M4: `kind: form-dialog`, `size: dialog-xl`, `nodes`: nhóm `buyer` (select nguồn, autocomplete-api, text ×2, text `kind:taxCode`, text `kind:email`), nhóm `invoice` (select ×2), nhóm thu gọn `more` (select, text ×2, toggle ×2), khối chỉ đọc `summary` (ct-info + tổng), bảng chỉ đọc `previewLines`; `footer: save` với `hideSaveNew` có lý do.
- M5: `kind: multi-tab-dialog`, `size: fullscreen`, không footer, `tabs: [buyer, lines, bills, tax]`; tab `lines` = `readonly-table` + `rowDetail` (3 ô).
- M10: `kind: master-detail-dialog`, `size: dialog-2xl`; con 1 = bảng chọn (công tắc), con 2 = bảng chỉ xem, `summaryBand`.
- Ô / khối analyst có thể không biểu diễn được `[AI-PROPOSED]` ⇒ báo `GAPS`: nhóm thu gọn `more` (accordion có dòng tóm tắt), công tắc chọn trong bảng, dải tổng `summaryBand` — mục 5b.

## 5. CẦN CONTROL MỚI (nếu có)
| Tên đề xuất | Dùng cho | Vì sao control có sẵn chưa đủ | Control lõi GẦN NHẤT dùng hôm nay | Tái dùng ở module nào |
|---|---|---|---|---|
| — (không cần control mới để dựng đúng bố cục) | — | mọi khối ghép được từ lớp / control lõi đã có | — | — |

### 5b. ĐỀ XUẤT NÂNG LÊN LÕI (HAY, chưa có ở lõi — KHÔNG chặn màn này; điều phối quyết có ghi `_pending`)
| Tên đề xuất | Vì sao hay | Mẫu ở phần mềm cùng loại | Phương án hôm nay | Module dùng lại được |
|---|---|---|---|---|
| 5b-1. Lớp `g-group-head` (tiêu đề nhóm có biểu tượng trong đĩa nền nhạt) | UL24 đã đòi biểu tượng ở tiêu đề nhóm; mỗi màn tự vẽ đĩa | thẻ nhóm có biểu tượng tròn | mixin scss `parts/_ei-visual.scss` dùng token lõi (`--g-*`) | mọi form nhiều nhóm |
| 5b-2. `g-simple-table` hỗ trợ cột chọn dạng công tắc / ô tick có nhãn đọc màn hình + `selectionChange` | tránh tự dựng `ct-slide-toggle` trong từng ô (UL23 cấm ô tick trong hộp có chân lưu) | bảng chọn dòng | `gSimpleCell` + `ct-slide-toggle [ngModel]` + nhãn `g-sr-only` | M10, chọn bill ở các màn khác |
| 5b-3. `g-simple-table [errorText]` (chữ lỗi mức bảng do lõi vẽ, gắn `aria-describedby`) | bảng không có ô nhập vẫn có lỗi (chưa chọn dòng); hiện màn phải `VALIDATE-OK` | bảng chọn có thông điệp lỗi | `[invalid]` + `<p role="alert">` | M10, mọi bảng chọn bắt buộc |
| 5b-4. `g-band-items` biến thể xuống dòng nhãn (`--wrap`, giá trị dính đáy ô) | nhãn dài trong cột hẹp đè nhau (gặp ở thẻ tóm tắt) | dải số liệu rộng thay đổi | scss riêng `white-space: normal` + `justify-content: space-between` | thẻ tóm tắt mọi màn |
| 5b-5. «Nhóm thu gọn có dòng tóm tắt» (`g-form-more`: tiêu đề, tóm tắt giá trị đang chọn, tự mở khi nhảy tới ô lỗi) | ô ít dùng cất đi mà vẫn thấy trạng thái; đang ghép `mat-accordion` + hook `beforeFocusInvalid` | mục «Tuỳ chọn nâng cao» | `mat-accordion.accordion-flat.accordion-sm` + `beforeFocusInvalid` | mọi form có ô hiếm |
| 5b-6. `g-tabs` điền đầy chiều cao thân với cuộn trong tab | khung 1·2 cần cuộn từng tab, hiện phải tự đặt scss khung | tab toàn màn | `eie__tabs` (scss token) | mọi hộp đa tab toàn màn |

## 6. Điểm cần dev quyết (không chặn — đã áp mặc định; đưa vào vòng chốt trên bản mẫu)
| Mã | Đề xuất mặc định (ĐÃ ÁP) | Phương án khác (hệ quả) |
|---|---|---|
| UI-09-01-12 | Nguồn người mua / Loại hoá đơn / Hình thức thanh toán là ô chọn (select) | `ct-radio-group` có nhãn (thấy mọi lựa chọn, chiếm thêm dòng; thêm ~40 px chiều cao ở 1366) |
| UI-09-01-13 | «Tuỳ chọn khác» thu gọn mặc định đóng, có dòng tóm tắt | luôn mở (thêm ~120 px chiều cao; ô bắt buộc vẫn trong khung 1366×768) |
| UI-09-01-14 | MST sai định dạng: cảnh báo cam trên ô, thẻ tóm tắt không lặp | thêm dòng «MST sai định dạng» ở thẻ tóm tắt theo đúng chữ SRS (lệch luật lỗi trên ô) |
| UI-09-01-15 | Hộp vượt trần `dialog-lg` để ba nút một hàng; `Huỷ` đóng cả hộp lập; có nút `Chọn cách xử lý` ở cột phải để mở lại | `dialog-md` đúng chữ SRS (nút xuống hai hàng); `Huỷ` chỉ đóng hộp vượt trần và quay lại form |
| UI-09-01-16 | M5: `Kiểm tra` + `Xem trước hoá đơn` + `Xoá nháp` ngoài đầu hộp; chỉ `Lịch sử` trong ⋮ (đổi 2026-12-15 theo dev; đã soi ở 1366: một hàng, không tràn) | cả bốn nút ngoài (`Lịch sử` cũng ngoài) |
| UI-09-01-17 | M5: `Thêm bill` hiện danh sách bill đủ điều kiện ngay trong tab Bill | mở hộp M3 chồng lên (thêm một lớp hộp) |
| UI-09-01-18 | Lưới dòng: Mã hàng là dòng mờ dưới Mô tả; tiêu đề cột viết gọn (ĐVT, Trước thuế, Loại thuế); pill thuế viết gọn | giữ cột Mã hàng riêng đúng SRS (Mô tả chỉ còn ~185 px ở 1366 ⇒ cắt «…» sớm) |
| UI-09-01-19 | Tiêu đề hộp giữ khoá cũ (`e-invoice.editDialog.title`, `e-invoice.adjustDialog.title`) ghép với số nháp ⇒ đọc «Sửa hoá đơn nháp Nháp số 131» (lặp chữ «nháp») | đổi khoá tiêu đề thành «Sửa» + số nháp (đổi chữ khoá cũ — ngoài phạm vi add-only của bản mẫu, để màn thật quyết) |
| UI-09-03-10 | M10: `Lưu` + `Đóng` ở chân hộp; dải tổng 4 ô (Tổng gốc · Đã phát hành · Nháp này · Sau điều chỉnh) | `Lưu` ở đầu hộp đúng SRS; dải tổng 2 ô (bớt hai ô đối chiếu) |
| UI-09-03-11 | M10: chọn bill bằng công tắc trên dòng | ô tick (`ct-checkbox`) — bị UL23 chặn ở hộp có chân lưu |
| UI-09-03-12 | M10: hộp 3 khối cha → con 1 → con 2 + dải tổng, cuộn trong thân | tách thành hai tab (bill / dòng) — mất cái nhìn đồng thời bill ↔ dòng |
| UI-09-01-20 | Bill chưa lập hoá đơn xem trong hộp «Thêm hoá đơn», bỏ màn riêng | giữ một màn riêng để theo dõi tồn chưa xuất (và xuất Excel); quyền `VIEW_UNINVOICED` riêng |
| UI-09-01-21 | Dòng nháp có «Thêm bill» trong ⋮, mở cùng hộp chọn | chỉ thêm bill trong hộp sửa nháp |
| UI-09-01-22 | Menu «Tra cứu hoá đơn điện tử» giữ nguyên | gộp nhật ký / bill đã khoá vào màn một danh sách |
| UI-09-01-23 | Một dòng trong hộp = một bill (trang Folio); mở dòng để xem dịch vụ | chọn từng lần phát sinh — phải đổi bảng và cách khoá chống xuất trùng (đang khoá theo trang) |
| UI-09-01-24 | Mặc định khoảng ngày hoàn tất 30 ngày; tìm theo mã đặt phòng thì bỏ lọc ngày | bắt buộc chọn khoảng ngày trước khi hiện dữ liệu |
| UI-09-01-25 | Danh sách không sắp xếp theo cột (mới nhất trước) | bật sắp xếp — cần máy chủ |

## 7. Tự kiểm
- Từng dòng mục 0b: #1 đạt · #2 đạt (đã thay bằng select; lệch SRS ở mục 3 L1) · #3 đạt · #4 đạt (`createDialogSaveFlow` / `jumpToInvalid`; không có hàm tự focus / tự vẽ lỗi, trừ một dòng `VALIDATE-OK` đúng mẫu lõi ở M10) · #5 đạt (ca `loading` cùng hình) · #6 đạt · #7 đạt (5b) · #8 đạt · #9 đạt · #10 đạt (mục 2.0).
- Vừa 1366×768: M4 — bốn ô bắt buộc trong khung đầu, không cuộn (ca thường); ca «lỗi chặn» thêm hộp đỏ ⇒ cuộn nhẹ phần «Xem trước» (ô bắt buộc vẫn thấy). M5 — thân không cuộn, tab 1 thấy đủ ô; tab Dòng cuộn trong tab. M10 — ô bắt buộc Lý do* thấy ngay; khối «Bill điều chỉnh» chỉ thấy tiêu đề + 2 dòng bill đầu (thân hộp cuộn; chưa nén được thêm vì khối cha đã 3 hàng) — dải tổng + chân hộp luôn thấy; xem UI-09-03-12 (phương án tách hai tab nếu dev muốn bảng bill hiện trọn không cuộn). Ghi chú đo: ảnh chụp có thêm thanh dev «Bản mẫu» ở chân hộp (~55 px) mà màn thật không có.
- Ví dụ doc-v3 của mọi khối tồn tại (`ls` đã chạy, xem 0c): ok.
- Luật đã đối chiếu: UL6 · UL9 · UL22 (SAVENEW-NA) · UL23 · UL24 · UL30 · UL31 · UL34 · UL35 · `form-dialog.md` (T4, F5) · `multi-tab-dialog.md` (khung 1·2, không footer) · `master-detail-dialog.md` · `ux-global`. Mọi ô bắt buộc của DDL / SRS có chỗ: ok. Dò dấu thay thế mẫu chưa điền / dấu `$` + ngoặc nhọn / ngoặc kép toán học trên tệp này = 0 (đã chạy).
- **Vòng 2:** 0b #11–#15 đạt trên mẫu. Kiểm đã chạy: `ngc --noEmit` 0 lỗi · `fe-layout-lint` 0 lỗi 0 cảnh báo (9 tệp) · `check-ui-rules` / `check-cells` / `check-i18n` / `check-module-parity` / `check-controls` / `check-envelope` mã 0 · `i18n-build` mã 0. **Đã chụp `ui-snap` và soi** (dev cho phép 2026-12-15): 0 lỗi Console / mạng. Sửa sau lượt chụp đầu: «Thêm hoá đơn» thành nút chính tô đầy · cột «Tổng tiền» bị che ở 1366 (đổi thứ tự, thu cột, cột hành động 132px — `WIDTH-OK`) · hộp nhảy chiều cao theo số dòng (khung cố định) · cột «Ghi chú» cắt mất lý do vướng · chữ gợi ý ô lọc bị cắt. Còn ở 1366: danh sách cuộn ngang để xem «Ngày phát hành»; tên người mua dài cắt «…» (có chú thích nổi). Lượt chụp «toàn trang» kéo khung nhìn cao hơn 768 ⇒ xem đúng khung bằng ảnh `-focus` (`--focus ".eils"`).

## 7b. Bản mẫu (module sample)
- Route (chỉ dev — `canMatch` `!environment.production`; không vào menu): `/manage/QUAN_TRI-2038/sample/e-invoice-draft-create` · `/manage/QUAN_TRI-2038/sample/e-invoice-draft-edit` · `/manage/QUAN_TRI-2038/sample/e-invoice-adjustment-edit`; thư mục `FE/src/app/features/sample/{e-invoice-draft-create, e-invoice-draft-edit, e-invoice-adjustment-edit, e-invoice-common}/` (trang mẫu · `*.sample-data.ts` · `parts/`); dòng route nằm ở `features/sample/sample.routes.ts`.
- Khối `parts/` (Input / Output thuần — phần sẽ CHUYỂN sang màn thật `features/main/e-invoice/…`): `e-invoice-common/parts/` = buyer-block · invoice-block · more-options · lines-table · tax-table · totals · ghost-list (giá đỡ phía sau hộp, bỏ khi chuyển) · sample-bar (thanh dev, bỏ khi chuyển); `e-invoice-draft-create/parts/` = create-box · create-summary · over-limit-box; `e-invoice-draft-edit/parts/` = edit-box · edit-bills; `e-invoice-adjustment-edit/parts/` = adjust-box. Hộp (`*-box`) là component hộp thoại: màn thật nối dữ liệu / API vào các Input đó.
- Các ca `?state=` + ảnh `ui-snap` 1366 và 1920 (mỗi ca chụp riêng, chạy tuần tự; mã thoát 0; 0 lỗi Console / mạng / chữ cắt / cuộn ngang):
  - M4 (`?state=`): `default` · `partner-missing` · `negative-lines` · `block-tax-map` · `over-limit` · `saving` · `loading` — thư mục `E:/CongViec/0.Core/.local/ui-snap/20261210-1507/` (7 ca × 1366 + 1920)
  - M5: `normal` · `needs-recheck` · `masked` · `replacement` · `not-draft` · `merged-lines` · `discount-line` · `many-lines` · `empty-bills` · `load-error` · `loading` — thư mục `E:/CongViec/0.Core/.local/ui-snap/20261210-1511/` (11 ca × 1366 + 1920); chụp lại ca `many-lines` sau khi chỉnh cột STT: `E:/CongViec/0.Core/.local/ui-snap/20261210-1523/`
  - M10: `normal` · `negative-total` · `tax-differs` · `not-eligible` · `not-draft` · `empty` · `loading` — thư mục `E:/CongViec/0.Core/.local/ui-snap/20261210-1517/` (7 ca × 1366 + 1920); ảnh cận bảng bill (ca `not-eligible`) `E:/CongViec/0.Core/.local/ui-snap/20261210-1521/`, cận bảng dòng (ca `tax-differs`) `E:/CongViec/0.Core/.local/ui-snap/20261210-1522/`
  - Ghi chú ca: các ca `merged-lines`, `discount-line`, `many-lines`, `empty-bills` mở sẵn đúng tab cần xem; ca `partner-missing` / `negative-lines` đặt «đã chạm» để câu lỗi của lõi hiện sẵn khi chụp (người dùng thật gặp khi bấm qua ô / bấm Lưu).
- Ảnh doc-v3: không chụp (đã đọc mã).
- Dev «chốt UI» trên bản mẫu: **2026-12-10** («chốt mặc định cả 5 câu, dựng màn thật đi») · đã chuyển `parts/` sang `features/main/e-invoice/…` và xoá trang mẫu + 3 dòng route **2026-12-10** (đường dẫn mẫu ở các mục trên nay chỉ còn là lịch sử).

### Vòng 2 (decisions #35)
- Route (chỉ dev): `/manage/QUAN_TRI-2038/sample/e-invoice-list` · thư mục `FE/src/app/features/sample/e-invoice-list/` · dòng route trong `features/sample/sample.routes.ts` · khoá i18n `e-invoice.unified.*`, `e-invoice.pick.*`, `e-invoice.sample.*`.
- `parts/` sẽ chuyển sang màn thật: `e-invoice-bill-pick-table`.
- Ca `?state=`: `default` · `empty` · `loading` · `error` · `warning` · `viewer` · `pick` · `pick-add` · `pick-many` · `pick-loading` · `pick-empty` · `pick-error` · `detail-new` · `detail-draft` · `detail-adjust` · `detail-unit` · `detail-issued` (thanh «Bản mẫu» ở chân trang đổi ca).
- **Chi tiết hoá đơn (decisions #37, #38):** hộp `e-invoice-detail.dialog.sample` (`dialog-2xl`), MỘT màn cho mọi trạng thái, mở từ «Thêm vào hoá đơn» ở hộp chọn, nút «Sửa» (nháp) hoặc «Xem» trên dòng. Đầu hộp: trạng thái + nút theo trạng thái (nháp: Kiểm tra · Xem trước · Xoá nháp · Lưu nháp; đã ký trở đi: nút của màn thật; người chỉ xem: không nút). Bốn nhóm xếp dọc, lưới ô bốn phần:
  1. Người mua: radio Cá nhân / Đơn vị / Người tiêu dùng; «Lấy từ khách của đơn»; công tắc «Khách nước ngoài» đổi CCCD + địa chỉ sang hộ chiếu + quốc tịch.
  2. Hoá đơn: ngày lập, ký hiệu (khoá) · hình thức thanh toán · loại hoá đơn.
  3. Dòng hoá đơn: công tắc «Gom tiền phòng» (mặc định bật) · bảng dòng + dải tổng + bằng chữ là `parts/` của màn thật. Ví dụ: P201 bốn đêm × 1.200.000.
  4. Bill nguồn: bảng gọn, «Thêm bill» / bỏ bill (giữ ít nhất một bill).
- **Điều chỉnh tay (decisions #39):** nút «Điều chỉnh tay» đầu nhóm 3 đổi bảng sang `parts/e-invoice-lines-edit` (mọi ô là ô nhập, nút xoá cuối dòng, «Thêm dòng» dưới bảng; đầu bảng tô màu + viền dọc mảnh; ô lỗi chỉ viền đỏ, câu lỗi dưới bảng). «Xong» về bảng đọc, nhãn «Đã điều chỉnh tay»; «Bỏ điều chỉnh» dựng lại dòng từ bill. Tổng khác tiền dịch vụ của bill: câu đỏ, bấm Lưu nháp thì báo và không lưu.
- **Khoá khi đã ký (decisions #40):** nút sửa hiện mờ + câu «không sửa được»; người chỉ xem không thấy nút.
- **Tra cứu mã số thuế (decisions #41):** người mua là Đơn vị — ô mã số thuế đứng đầu hàng kèm nút «Tra cứu» (đang gọi: nút quay; không thấy: câu báo, nhập tay). Bản mẫu dùng sổ giả `SAMPLE_COMPANIES` (0101234567, 0309876543).
- **Cài đặt nguồn tra cứu (decisions #41):** route `/manage/QUAN_TRI-2038/sample/tax-lookup-source` (`?state=` `default` · `empty` · `add` · `edit` · `tested`), thư mục `features/sample/tax-lookup-source/`, khoá `e-invoice.lookupSource.*`. Thẻ mới trên trang «Cấu hình hoá đơn điện tử» (bảng nguồn: thứ tự, tên, địa chỉ, lần thử, trạng thái, sửa / xoá). Hộp bốn nhóm: Nguồn → Lời gọi API (GET / POST, `{mst}`, khoá đã lưu không hiện lại) → Gọi thử (kết quả + câu kết luận) → Điền vào hoá đơn (gọi thử xong thì chọn trường từ danh sách, có cột giá trị thử). Chưa chụp ảnh.
  Nút chưa vẽ (Kiểm tra, Xem trước, Ký / Phát hành / Huỷ…) chỉ báo tên. Chưa chụp ảnh màn này.
- Ảnh `ui-snap` (trong `.local/ui-snap/`): `20261215-0057` (12 ca × 1366 + 1920, trước khi sửa) · `20261215-0107` (6 ca ở 1366, sau khi sửa, có ảnh `-focus` đúng khung 768) · `20261215-0110` (hộp chọn) + `20261215-0114` (danh sách) ở 1366 và 1920 sau lượt sửa cuối. Dev «chốt UI»: **2026-12-15** («Oke chốt giao diện như thế» — gồm danh sách, hộp chọn, màn chi tiết, cài đặt nguồn tra cứu; các màn sau lượt 0114 dev xem trực tiếp trên trình duyệt). Màn thật CHƯA dựng.

## 8. VIỆC ÁP DỤNG (sau khi dev «chốt UI» trên bản mẫu — `pt-dev`/`/vibe` áp; `pt-ui` không tự áp mã)
| Tệp (màn thật) | Thay đổi | Cách làm (control / lớp có sẵn) | Rủi ro |
|---|---|---|---|
| `features/main/e-invoice/create/e-invoice-create.component.{ts,html}` | đổi sang hộp hai cột theo M4 | `git mv` `parts/` của mẫu (buyer-block, invoice-block, more-options, summary, over-limit-box) sang `features/main/e-invoice/create/`; nối `getAllControlOptions` + `ct-autocomplete-api`; giữ nguyên tên trường, API `Create…`, quyền | R-09-01-10 (vượt trần) nối đúng kết quả `Preview` của BE; kiểm 1366×768 lại bằng `ui-snap` |
| `features/main/e-invoice/edit/e-invoice-edit.component.{ts,html}` | khung 1·2 + 4 tab + nút `Lưu` đầu hộp | chuyển edit-box + edit-bills + lines-table + tax-table; `createDialogSaveFlow`; giữ `EditDraft.Lines` gửi một lần | UI-09-01-4 (một nút Lưu cả dòng + bill — đã nêu ở F-09-01); hook `beforeFocusInvalid` phải khớp tên tab thật |
| `features/main/e-invoice/adjustment/e-invoice-adjustment.component.{ts,html}` | master-detail + dải tổng + công tắc chọn bill | chuyển adjust-box + lines-table (`showOriginal`) + totals | UI-09-03-3 (một nút Lưu ghi cả bill đã chọn + dựng lại dòng); bảng chọn dùng `ct-slide-toggle` ngoài lõi bảng (5b-2) |
| `features/main/e-invoice/i18n/{vi,en}.json` | các khoá đã thêm (chỉ thêm) | không đổi tên / xoá khoá cũ; `npm run i18n:build` | namespace trùng ⇒ lỗi build (đã kiểm: build sạch) |
| **Vòng 2** — BE `SearchPaged` / đếm / xuất Excel | thêm góc nhìn «Tất cả»; trả mã đặt phòng từng hoá đơn + lọc theo mã đặt phòng | `EInvoiceListView` / `ViewStatuses` | quyền từng góc nhìn (xem / ký / phát hành) phải giữ đúng khi gộp |
| **Vòng 2** — BE `SearchBills` | thêm lọc theo tên khách / đối tác + phòng; trả dòng dịch vụ của một bill | endpoint đang có | trần 31 ngày, ≤ 50 mã đặt phòng, ≤ 1000 chọn tất cả giữ nguyên |
| **Vòng 2** — BE `SearchBills` (decisions #36) | đơn chưa kết thúc không trả về, KỂ CẢ khi tìm theo mã đặt phòng (hiện `EInvoiceBillReader.CandidatesAsync` chỉ lọc khi không có mã); câu lý do bỏ tiền tố mã kỹ thuật | lọc `IsCompleted` cho đường hộp «Thêm hoá đơn» / «Thêm bill» | bill điều chỉnh (phạm vi đơn của hoá đơn gốc) giữ nguyên; thêm test `DON_CHUA_HOAN_TAT` (chưa có) |
| **Vòng 2** — BE dòng hoá đơn (decisions #37, «Gom tiền phòng») | cờ gom tiền phòng (riêng với `LinesMerged`): nhóm theo phòng + đơn giá + thuế suất + đêm liền nhau; mô tả «Tiền phòng {phòng} từ ngày {đầu} đến ngày {đêm cuối + 1}», ĐVT đêm | `EInvoiceLineBuilder.Build` + `EInvoiceSourceRow` thêm dấu giao dịch tiền phòng theo ngày (`BindingCode` `ROOM_DAY`); xem trước, tạo, sửa nháp truyền cờ | cột lưu cờ ở `EInvoice` (script SQL Database-First); INV-23 (tổng dòng = tổng giao dịch) giữ; đêm ghi bù / ghi muộn có `DateSystem` khác đêm ở — phải chốt ngày lấy từ đâu |
| **Vòng 2** — FE màn chi tiết (decisions #38) | một màn thay hộp lập nháp M4, hộp sửa nháp bốn tab M5 và hộp xem chi tiết; công tắc «Gom tiền phòng» ngay trên bảng dòng | mẫu `e-invoice-detail.dialog.sample`; dùng lại lines-table + totals | M5 đang cho sửa tay dòng (và có tab bảng thuế chỉ xem), bản mẫu chưa có: phải chốt trước khi bỏ tab; đổi công tắc phải dựng lại dòng như `linesMerged` |
| **Vòng 2** — BE + FE điều chỉnh tay (decisions #39) | `EditDraft.Lines` nhận thêm số lượng, đơn giá, tiền, loại thuế, dòng thêm / xoá; chuyển `parts/e-invoice-lines-edit` | hiện chỉ sửa Mô tả / Mã hàng / ĐVT; INV-23 kiểm tổng dòng = tổng giao dịch lúc lưu và lúc ký | **đổi INV-23** — phải chốt: cho lệch tới đâu, ai được quyền, ghi nhật ký giá trị cũ / mới; báo cáo doanh thu không còn khớp hoá đơn |
| **Vòng 2** — BE tra cứu mã số thuế (decisions #41) | bảng nguồn tra cứu (URL mẫu `{mst}`, header / khoá mã hoá, ánh xạ đường dẫn JSON → ô, điều kiện thành công, thứ tự, bật / tắt) + màn cài đặt có nút «Thử» + API `LookupTaxCode` | máy chủ gọi (không gọi từ trình duyệt), `PTCore.Common.SsrfGuard`, mã hoá bí mật như `MessageProviderProfile` của lõi | nguồn cần đăng nhập lấy token / ký yêu cầu / captcha thì vẫn phải viết mã; nên đặt ở lõi nếu phần mềm khác cũng cần |
| **Vòng 2** — BE người mua (decisions #38, NĐ 254/2026) | thêm kiểu người mua «người tiêu dùng» (không bắt buộc tên, in «Bán cho người tiêu dùng»), quốc tịch / hộ chiếu trên hoá đơn; kiểm ô bắt buộc theo kiểu | kiểm người mua hiện bắt buộc `BuyerName` | cột mới ở `EInvoice` (script SQL Database-First); dữ liệu gửi nhà cung cấp phải mang đủ trường; chờ đọc Thông tư 91/2026 (xem `_session/backlog.md`) |
| **Vòng 2** — `features/main/e-invoice` | một danh sách thay 5 tab + route; hộp chọn dùng cho cả «Thêm hoá đơn» và «Thêm bill» ở M5 | chuyển `parts/e-invoice-bill-pick-table`; giữ M4 / M5 / hộp ký / hộp lý do | menu + quyền màn cũ (`adm.Menu` / `adm.Role`) phải rà — việc SQL nêu riêng |
(i) chỉ FE (HTML / TS / scss) · (ii) kéo theo `screens.yaml` (nhóm thu gọn, bảng chọn công tắc — xem mục 4) và i18n — nêu riêng. **GIỮ NGUYÊN** tên trường, route, API, quyền, cấu trúc hộp.

### 8b. Chức năng hộp hiện nay mà bản mẫu CHƯA vẽ — GIỮ khi dựng màn thật (không đổi bố cục đã chốt)
- Tìm người mua trong khách / đối tác (đầu nhóm Người mua).
- «Tuỳ chọn khác»: loại giấy tờ, có mã của cơ quan thuế, nạp số giấy tờ đã che (dưới nhóm Hoá đơn).
- Vượt trần dòng / đơn trên một hoá đơn ⇒ hỏi tách nhiều hoá đơn (lúc tạo).
- Khối vướng mắc khi «Kiểm tra» (đầu màn); Xem trước PDF, Lịch sử (nút đầu hộp).
- Bảng thuế theo thuế suất, chỉ xem (dưới bảng dòng).
- Nháp điều chỉnh (M10), hộp ký, hộp lý do: giữ nguyên.

## 9. Vòng duyệt — BẮT BUỘC (dev xem BẢN MẪU trước)
| Vòng | Ngày | Ảnh `ui-snap` (thư mục) | Dev nhận xét → dòng 0b | Loại | Kết quả |
|---|---|---|---|---|---|
| mẫu-1 | 2026-12-10 | 20261210-1507 (M4) · 20261210-1511 (M5) · 20261210-1517 (M10) — chi tiết mục 7b | «chốt mặc định cả 5 câu, dựng màn thật đi» | chốt | chốt: UI-09-01-12…19, UI-09-03-10…12 theo mặc định; L1–L10 duyệt; đã dựng màn thật (CHƯA nghiệm thu trên màn thật: vai chưa có quyền EInvoice) |
| mẫu-2 | 2026-12-15 | `20261215-0057` · `20261215-0107` | yêu cầu gốc → 0b #11–#15; thêm qua các lượt: gom tiền phòng, màn chi tiết, điều chỉnh tay, khoá khi đã ký, tra mã số thuế + cài đặt nguồn (decisions #36–#41) | chốt | «Oke chốt giao diện như thế» |
