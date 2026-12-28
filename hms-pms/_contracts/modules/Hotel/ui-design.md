# UI/UX — Hotel (bản thiết kế cho màn PHỨC TẠP)

> **Trạng thái:** đề xuất của `pt-agent-dev-ui-designer` 2026-11-22 — CHỜ dev duyệt (thẻ duyệt của dev chỉ ghi sau khi dev nói «chốt», không do AI ghi; câu duyệt Giao diện của F-02-01 là Q-56, đã duyệt 2026-11-21 theo mặc định — bản này là ĐỀ XUẤT BỔ SUNG, không ghi đè cho tới khi dev chốt). **Chế độ TRẢ NỢ (`/ui-design Hotel --tra-no`)**: màn đã có mã; GIỮ NGUYÊN tên trường, route, API, quyền, cấu trúc modal (`dialog-fullscreen`, không footer, M2 `form-dialog` create-only, M3 `multi-tab-dialog`); chỉ đổi TRÌNH BÀY. Nguồn: `features/F-02-01-khach-san.md` (R-02-01-x, UI-02-01-1…13), `screens.yaml`, `PRD.md` §12, `_session/decisions.md` (#10, #12, #14), `ui-debt.md`, SRS `MOD-02/04_F01_khach-san.md`, DDL `sql-table/Hotel.sql`, mã `FE/src/app/features/main/hotel/**`, luật `_bmad/custom/fe/ux/**` (form-dialog E1–E10, multi-tab-dialog, confirm, ux-global U1–U23), danh mục `fe-ui-catalog.yaml`, `platform/CHANGELOG.md` mục 2.32.0, mẫu sống `platform/doc-v3` (form-groups §6, form-sections). **Nhìn ảnh thật: KHÔNG — thiết kế từ mô tả + mã + mẫu sống, chưa nhìn ảnh** (dev chỉ nhận xét «có vấn đề UI/UX một chút»); các điểm cần dev xác nhận bằng mắt ở UI-02-01-27. Ràng buộc mới của dev (2026-11-22): Khu vực / Loại phòng / Loại dịch vụ là MÀN RIÊNG trong menu, tab 2–7 của M3 có thể không bao giờ dựng ⇒ M3 phải ĐẸP VÀ ĐỦ khi chỉ có tab 1.

## 0. Vì sao màn này đi qua thiết kế
| Màn | Tiêu chí PHỨC TẠP đạt | Số đo |
|---|---|---|
| M2 — Hộp thêm khách sạn (K77) | > 12 ô · ≥ 3 nhóm · ô phụ thuộc (Đơn vị → Tên) | 31 ô nhập đếm từ mã (8 + 4 + 4 + 13 + 2; `ui-debt.md` ghi 30) + công tắc kênh bán ngoài form · 6 nhóm · 2 phụ thuộc · 1 tab |
| M3 — Hộp khách sạn, tab 1 «Thông tin chung» | > 12 ô · ≥ 3 nhóm · phụ thuộc · chuẩn ≥ 2 tab (hiện 1) | 30 ô nhập (8 + 4 + 3 + 13 + 2) + công tắc kênh bán ngoài form · 6 nhóm · cùng thân với M2 |
| M1, M4, M5, M6 | Không đạt (danh sách / hộp xác nhận) | chỉ rà chữ và trạng thái ở 2.3 |

## 1. Người dùng và việc chính
- Actor: Quản trị viên (`QUAN_TRI`, F-02-01). Việc chính: (1) THÊM khách sạn mới = điểm khởi đầu cấu hình (một giao dịch tạo luôn ba mức thuế phí, Kho chính, ngày hệ thống bắt đầu — R-02-01-30); (2) thỉnh thoảng sửa thông tin chung, giờ chuẩn, tham số vận hành; (3) hiếm: Ngừng sử dụng, bật / tắt kết nối kênh bán.
- Tần suất: HIẾM (vài lần mỗi công ty khi mở thêm khách sạn; sửa thưa), máy tính để bàn / laptop, chuột + bàn phím, màn rộng. Không phải lễ tân nhập nhanh ⇒ ưu tiên: rõ ràng, tiết lộ dần, ít sai, nhìn một lượt biết cấu hình đã đủ chưa.
- Lỗi hay gặp `[AI-PROPOSED]`: chọn nhầm đơn vị hoặc đổi `Code` (nối sang đơn vị khác, R-02-01-5); bỏ sót giờ chuẩn / Mã số thuế; nhập sai ngày hệ thống bắt đầu (khó sửa về sau, R-02-01-27…29); đổi tham số mà không hiểu hậu quả; bật / tắt kênh bán nhầm; không biết sau khi tạo khách sạn còn phải làm gì (Khu vực, Loại phòng, Dịch vụ…).

## 1b. Bối cảnh và chuẩn ngành
- Loại phần mềm: PMS (quản lý khách sạn) nhiều cơ sở — một công ty, mỗi khách sạn ứng với một đơn vị ở SSO (R-02-01-4). MOD-02 cấu hình cấu trúc mà mọi module khác đọc (SRS `00_index.md`). Đối tượng màn này: quản trị viên cấu hình; ngữ cảnh: làm một lần, cần chính xác hơn nhanh.
- Mẫu thiết kế của phần mềm CÙNG LOẠI cho màn thiết lập cơ sở / cấu hình tương tự `[AI-PROPOSED]` (không viện dẫn tên sản phẩm):
| Mẫu thiết kế thường gặp | Vì sao dễ dùng | Áp dụng được ở khung này? | Cách áp dụng / vì sao không |
|---|---|---|---|
| Thiết lập chia THẺ GẤP có dòng tóm tắt; phần cốt lõi mở sẵn, phần có mặc định đóng (tiết lộ dần) | Một lượt nhìn thấy cả cấu hình, không cuộn cả form 30 ô; giảm lỗi vì ít ô trước mắt | ÁP DỤNG | `g-section-accordion` (lõi 2.32.0): `summary` + cờ `incomplete` / `invalid` + `defaultOpen` (UI-02-01-14) |
| Chỉ báo «còn thiếu bao nhiêu mục bắt buộc» của cả form + dấu chưa đủ trên từng phần | Biết đủ chưa mà không phải bấm Lưu thử | ÁP DỤNG | Dải tóm tắt E4 + `GSectionDef.incomplete` (UI-02-01-22); SRS có «biểu tượng hợp lệ» (04_F01 dòng 29) nhưng mã chưa có |
| Mặc định hiển thị ngay trong ô (placeholder) + dòng tóm tắt «k khác mặc định» | Người cấu hình biết ô trống = dùng mặc định (R-02-01-13) và đã đổi gì | ÁP DỤNG MỘT PHẦN | Placeholder «Mặc định N» + tóm tắt thẻ; KHÔNG làm nút «Đặt lại mặc định» (thêm hành vi, chưa có nguồn — UI-02-01-26) |
| Đơn vị đo làm hậu tố ô số (phút, giờ, giây…) thay vì nhét vào nhãn / ghi chú | Hết câu «Từ 1 đến 72 giờ» lặp ở 13 ô | ÁP DỤNG | `ControlOptions.suffixText` của `ct-numberbox` |
| Giá trị do HỆ THỐNG đặt (không sửa được) hiện dạng nhãn: giá trị ở dải tóm tắt, không dựng ô nhập mờ | Không «ô chết» khiến người dùng thử gõ; đúng E4 | ÁP DỤNG | M2: Trạng thái, hai mức thuế phí, kênh bán Tắt ⇒ dải tóm tắt + hai thẻ khoá (UI-02-01-16) |
| Hành động nhạy cảm (kênh bán) tách khỏi nút Lưu chung, có lý do + nhật ký | Tránh bật nhầm; truy vết | ÁP DỤNG (đã có M6) | Giữ công tắc theo SRS; thẻ riêng + câu «không nằm trong nút Lưu» (UI-02-01-21) |
| «Bước tiếp theo» sau khi tạo cơ sở mới (danh sách việc cần làm kế tiếp) | Người mới tạo không phải đoán việc kế | ÁP DỤNG dạng LIÊN KẾT THUẦN | Thẻ «Thiết lập tiếp theo» chỉ có nút điều hướng, KHÔNG gọi API (UI-02-01-18); KHÔNG làm danh sách «đã xong / chưa xong» vì cần API đếm |
| Một hộp chứa 7 tab cấu hình con | Tập trung một chỗ | KHÔNG ÁP DỤNG | Dev đã tách thành màn riêng trong menu; thiết kế M3 chỉ dựa vào tab 1 |
| Nhóm cột cạnh nhau ở màn rất rộng (≥ 1600px) | Ít cuộn | KHÔNG ÁP DỤNG ĐỢT NÀY | Lõi chưa có control đổi bố cục theo bề ngang; ghép `g-grid-3` tay chỉ thu về 1 cột ở 960px, không có mốc giữa (đề xuất 5b-1); accordion đã cho một màn ≈ 1 màn hình |

## 1c. Đọc bản hiện tại (từ MÃ, chưa nhìn ảnh) — điều cần cải thiện
Dùng thay cho «phê bình ảnh» (không có ảnh). Bằng chứng `tệp:dòng` ở `hotel-edit.component.html` (html), `vi.json`, `_custom.scss`.
1. **Thân phẳng trên nền xám:** `dialog-fullscreen` đặt nền xám cho vùng nội dung (`_custom.scss` 4399–4416) để thẻ trắng nổi lên; thân hiện là `form.body-modal` + `section.g-fg` đặt thẳng trên nền xám, không có thẻ (html 45–52) — E2 đòi các phần nằm trong thẻ trắng.
2. **Lưới 2 cột ở hộp toàn màn hình:** sáu `.g-form-row` mặc định 2 cột (html 57, 90, 110, 135, 195, 207); luật lưới 11.84 (`_custom.scss` 806–809): md 2 cột, lg / xl 3 cột ⇒ ô rộng gần nửa màn, 19 hàng ô.
3. **29 ghi chú `.g-field__note` trong luồng** (html 62–214; dev: «≈ 30») thêm khoảng 30 dòng; nhiều câu chỉ lặp nhãn («Tiêu đề dòng 1 của báo cáo.») hoặc lặp khoảng giá trị đã có trong câu lỗi («Từ 1 đến 500, mặc định 100.»).
4. **Thanh tab một mục** «Thông tin chung» chiếm một hàng (html 35–37) khi tab 2–7 có thể không bao giờ có.
5. **«Ô chết» ở hộp thêm:** Trạng thái, hai mức thuế phí, công tắc kênh bán đều dựng thành ô khoá (ts 178–187) — E4: «KHÔNG hiện trường chỉ đọc thành ô nhập mờ».
6. **Kênh bán hiện 3 lần** (dải tóm tắt, nhóm 5, dòng «Đổi gần nhất lúc», html 18–20, 193–202).
7. **Chữ kỹ thuật lộ ra:** «MOD-11 quản lý» (`vi.json` `note.initialBusinessDate`); hộp M5 hiện TÊN BẢNG thô (`ReservationRoomPrice`…) vì `vi.json` chưa có khoá `hotel.refTable.*` (ts 630–635 rơi về tên bảng).
8. **Chú thích còn nhắc tab không có:** «…để dùng các tab còn lại» (`vi.json` `deactivatedNote`).
9. **Thiếu «biểu tượng hợp lệ»** của SRS; Lưu chạy kiểu nhảy-tới-lỗi nên không có chỗ nào nói «còn thiếu N ô».
10. **Nhãn / chú thích 13 tham số:** SRS có chữ sẵn cho CF-29, 30, 31, 32, 48, 49 (BR-M02-123, 126, 128, 129, 167, 168) nhưng mã dùng chữ AI đặt, khác SRS, ở nhãn CF-31, CF-32 (`vi.json` 42–43) và ghi chú CF-30, 31, 32, 48 (`vi.json` 101–105) — chính là điều `decisions.md` #10 còn treo.
11. **Cái đã đúng, giữ:** nút chính ở đầu hộp qua `[saveFlow]`; dải tóm tắt E4; `g-error-state` (khung xương `g-skeleton` đã thay bằng thân vô hình giữ chỗ — 2026-12-06, xem M3 «Trạng thái»); tìm đơn vị bằng `ct-select-for-api`; ô giờ `ct-time`; M5 theo recipe B24 (`createCountConfirm`); M6 mở `BatchConfirmDialogComponent`.

**Đối chiếu control MỚI của lõi (platform 2.32.0 — nguồn cải thiện rẻ nhất):**
| Control mới | Áp được cho Hotel? | Ghi chú |
|---|---|---|
| `ct-money` / `ct-field type="money"` | KHÔNG | Hotel không có ô tiền: hai mức mặc định là PHẦN TRĂM chọn từ danh sách (R-02-01-45, 46); `ct-numberbox` vẫn đúng cho ô số khác |
| `kind` email / phone / taxCode của `ct-textbox` | KHÔNG (lý do có tên) | Ở chế độ form `kind` gắn validator CỨNG (`ct-textbox.component.ts` 99–175; CHANGELOG 2.32.0), còn R-02-01-7 / 8 đòi cảnh báo MỀM do máy chủ (M4); luật phone của lõi (VN + E.164) chặt hơn BR-M02-022 (chữ số, `+`, khoảng trắng, `.`, `-`). Bù: `autocomplete="off"` (không cần `kind`). Đề xuất lõi 5b-2 |
| `g-section-accordion` + `GSectionDef` (`summary`, `incomplete`, `invalid`, `disabled`) | CÓ | Cốt lõi bố cục mới (UI-02-01-14) |
| `g-anchor-bar` | Đã dùng | Bỏ nếu dev duyệt accordion; giữ nếu chọn phương án (a) |
| `createDialogSaveFlow` + `beforeFocusInvalid` | Đã dùng; CẦN nối `beforeFocusInvalid` khi dùng accordion | Mở thẻ chứa ô lỗi trước khi nhảy (`revealSection(sectionIdOfElement(…))`) |
| `createCountConfirm` (`ui/dialogs` 2.6.0) | Đã dùng ở M5 | Còn thiếu nhãn bảng (mục 7 trên) |
| `col(…, { codeLength })` | M1 cột Mã | UI-02-01-25 |
| Lỗi mạng có câu, cột mã (CHANGELOG 2.32.0) | Tự áp qua lõi / `codeLength` | Không cần thiết kế thêm |
| `.g-field__note--float` / `--row` (đã có từ trước, `_custom.scss` 835–868) | CÓ | Giải bài «29 ghi chú» (UI-02-01-19) |

## 2. Thiết kế từng màn
### 2.0 Khung chung của M2 và M3 (MỘT thân `HotelEditComponent`)
- Hộp: `dialog-fullscreen`, KHÔNG footer, nút ở đầu hộp (E1, E3, UL10); nền xám của lõi, các phần là thẻ nổi trên nền đó. **3 cột** (`.g-form-row--3`, luật lưới 11.84: hộp lớn dùng 3 cột; ≤ 960px lõi tự về 1 cột); ô dài `g-col-full`.
- **Thứ bậc thông tin:** (1) định danh + việc bắt buộc luôn thấy và mở sẵn: Thông tin khách sạn (Đơn vị/Mã · Tên · Mã số thuế) và Giờ chuẩn (+ ngày hệ thống ở M2); (2) việc có mặc định / hiếm đổi gom vào thẻ ĐÓNG kèm dòng tóm tắt: Công ty và báo cáo, Tham số vận hành, Kết nối kênh bán, Thuế và phí; (3) dải tóm tắt E4 luôn thấy: định danh, trạng thái, chỉ báo «còn thiếu N».
- **Bảy phần** (thứ tự = thứ tự đọc = thứ tự Tab): 1 Thông tin khách sạn · 2 Liên hệ và địa chỉ · 3 Công ty và báo cáo · 4 Giờ chuẩn và ngày hệ thống · 5 Tham số vận hành · 6 Kết nối kênh bán · 7 Thuế và phí dịch vụ mặc định (+ phần 8 «Thiết lập tiếp theo» chỉ ở M3). Phần 1 cũ (8 ô) tách đôi để mỗi nhóm ≤ 7 ô (UI-02-01-15).
- **Quy tắc ghi chú dưới ô** (UI-02-01-19; ux-global §3: ghi chú nói điều KHÔNG đoán được từ nhãn; E6): **N0** bỏ (câu lặp nhãn) · **NF** nổi `.g-field__note--float` + `title`, câu ≤ ~50 ký tự, KHÔNG ở hàng cuối thẻ · **NR** một dòng + `mat-icon` info bấm xem trọn (`.g-field__note--row` + `matTooltip` lớp `g-tooltip--multiline`, doc-v3 form-groups §6 mẫu 3) cho câu dài · **NL** `.g-field__note` trong luồng cho câu LỖI (`--warn`) và ô ở HÀNG CUỐI của thẻ (E6: ghi chú nổi cần ≥ 20px trống phía dưới) — nên ô đáng NF mà nằm ở hàng cuối của thẻ (vd phần 1 của M2 chỉ có một hàng; phần 4 của M3) thì dùng NL. Đơn vị ⇒ `suffixText`; mặc định ⇒ placeholder.
- **Chỉ báo hoàn tất:** `GSectionDef.incomplete` = còn ô bắt buộc trống (thẻ có chấm lưu ý, kiểu `smart` mở sẵn); `invalid` = có ô lỗi ĐÃ chạm hoặc lỗi máy chủ (không tô đỏ khi form còn nguyên — tránh «đỏ hết» lúc mở hộp thêm).

### 2.1 M2 — Hộp thêm khách sạn K77 (`form-dialog` create-only, modal TOÀN MÀN `dialog-fullscreen` — KHÔNG trang mới; 3 cột bên trong)
**Thứ bậc thông tin:** mở sẵn Thông tin khách sạn · Liên hệ và địa chỉ · Giờ chuẩn và ngày hệ thống (đều có ô bắt buộc hoặc hay nhập); ĐÓNG sẵn: Công ty và báo cáo («Chưa nhập»), Tham số vận hành («Mặc định cả 13 tham số»); hai thẻ KHOÁ (`disabled`): Kết nối kênh bán, Thuế và phí (dòng tóm tắt nói giá trị hệ thống đặt).

**Hình phác (ASCII, cỡ toàn màn):**
```
+----------------------------------------------------------------------------------------------------+
| [add_business] Thêm khách sạn                                  [ Đóng ]   [ + Thêm khách sạn ]       |
+----------------------------------------------------------------------------------------------------+
| Khách sạn mới - Trạng thái: Sử dụng - Kết nối kênh bán: Tắt - Phí DV 5% - Thuế 10% (hệ thống đặt)    |
|                         (!) Còn thiếu 5 trường bắt buộc                      * Trường bắt buộc       |
+----------------------------------------------------------------------------------------------------+
|  +- v [domain] Thông tin khách sạn ---------------------------------------- (!) chưa đủ ---------+   |
|  | Đơn vị / Mã *            Tên *                       Mã số thuế *                              |   |
|  | [Chọn đơn vị        v]   [...........................] [.............................]         |   |
|  |  Chỉ liệt kê đơn vị... (i)  Điền sẵn từ tên đơn vị      10 hoặc 13 chữ số; sai chỉ cảnh báo    |   |
|  +--------------------------------------------------------------------------------------------+   |
|  +- v [contact_phone] Liên hệ và địa chỉ ---------------------------------------------------+   |
|  | Điện thoại [.................]   Email [..................]   Fax [....................]     |   |
|  | Địa chỉ    [..................................................................................]  |   |
|  +--------------------------------------------------------------------------------------------+   |
|  +- > [badge] Công ty và báo cáo ................................................... Chưa nhập ---+   |
|  +- v [schedule] Giờ chuẩn và ngày hệ thống ------------------------------- (!) chưa đủ --------+   |
|  | Giờ nhận phòng chuẩn * [HH:mm v]   Giờ trả phòng chuẩn * [HH:mm v]   Phút ân hạn * [10] phút   |   |
|  |  Chỉ áp cho đơn tạo sau.                                                                      |   |
|  | Ngày hệ thống bắt đầu * [dd/MM/yyyy]   Chỉ nhập khi tạo; sau đó do Đóng ngày quản lý.           |   |
|  +--------------------------------------------------------------------------------------------+   |
|  +- > [tune] Tham số vận hành ...................................... Mặc định cả 13 tham số ---+   |
|  +- x [hub] Kết nối kênh bán (khoá) ............. Tắt - bật được sau khi tạo khách sạn ---------+   |
|  +- x [percent] Thuế và phí dịch vụ mặc định (khoá) ... Hệ thống đặt: phí 5% - thuế 10% --------+   |
+----------------------------------------------------------------------------------------------------+
```
(v = mở, > = đóng, x = khoá; «(i)» = ghi chú một dòng + icon info; nền ngoài các thẻ là xám của lõi.)

**Phần 5 khi mở (13 ô theo ĐÚNG thứ tự SRS, đọc ngang từng hàng — UI-02-01-5, AC-M02-158, 162, 165):**
```
|  | Số phòng tối đa mỗi đơn   Cỡ lô xử lý hàng loạt   Thời hạn mỗi kiểm tra (giây)               |
|  | [100] phòng               [50]                    [15]                                        |
|  | Giờ giữ tệp nhập khách    Giới hạn đặt vượt tồn   Phút đệm dọn phòng                          |
|  | [24] giờ                  [ Không giới hạn ]      [0] phút                                    |
|  | (o) Đặt lại trạng thái buồng khi đóng ngày | ( ) Đền bù phải có khiếu nại | Mở lại ngày trong vòng (giờ) [0]
|  | Thời hạn cả lần chạy kiểm tra (giây) [60]  Số ngày tối đa mỗi lần Rà soát dữ liệu [31] ngày   Hoàn tác Check-in trong vòng (phút) [15]
|  | Điều khoản chung và chính sách huỷ [ nhiều dòng .......................................... ]  |
|  |  Tối đa 2000 ký tự, tính cả xuống dòng (0/2000). Trống: xác nhận đặt phòng không in phần này.  |
```

**Nhóm và thứ tự ô** (bảng dùng chung cho M2 và M3; «chỉ M2» / «chỉ M3» ghi ở cột Ô). Ký hiệu ghi chú: N0 · NF · NR · NL như 2.0 (NF ở hàng cuối của thẻ ⇒ đổi sang NL).
| # | Nhóm | Ô | Control (tên thật trong catalog) | `controlOptions` / Input | Nhãn VI | Gợi ý / ví dụ (kiểu ghi chú) | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 1 Thông tin khách sạn | `code` | `ct-select-for-api` (rawWrappers; dùng thẳng — giữ `[class.ng-invalid]` cho nhảy-tới-lỗi) | `valueField code` · `nameField code` · placeholder «Chọn đơn vị» | Đơn vị / Mã | NR «Chỉ liệt kê đơn vị đang dùng, có mã, chưa gắn khách sạn.»; bỏ câu «Mã đơn vị đã chọn: X» (lặp giá trị ô); NL-`warn` khi lỗi máy chủ hoặc (M3) khi mã ≠ mã đã lưu: «Đổi mã là nối khách sạn sang đơn vị khác; vai trò gắn theo đơn vị đổi theo.» | có | chọn xong ⇒ điền sẵn Tên | R-02-01-1, 3, 4, 5; UI-02-01-6, 7 |
| 2 | | `name` | `ct-field` (type text) | `prefixIcon label` | Tên | NF «Điền sẵn từ tên đơn vị, sửa được.» | có | ← `code` | R-02-01-2 |
| 3 | | `taxCode` | `ct-field` (type text) | `prefixIcon receipt_long` · `autocomplete off` · KHÔNG `kind` (xem 1c) | Mã số thuế | NF «10 hoặc 13 chữ số; sai chỉ bị cảnh báo khi lưu.» | có | — | R-02-01-7; UI-02-01-9 |
| 4 | | `status` (chỉ M3) | `ct-field type=toggle` trong `.ct-toggle-field` | — | Trạng thái | NF «Tắt công tắc là ngừng sử dụng khách sạn.»; NL-`warn` khi chặn vì kênh bán còn bật (R-02-01-38) | có (bật sẵn) | Tắt chỉ khi kênh bán Tắt | R-02-01-35…39; M2: KHÔNG có ô, giá trị ở dải tóm tắt (UI-02-01-16) |
| 5 | 2 Liên hệ và địa chỉ | `phone` | `ct-field` (text) | `prefixIcon call` · `autocomplete off` | Điện thoại | N0 (cảnh báo dạng sai do M4) | không | — | R-02-01-8 |
| 6 | | `email` | `ct-field` (text) | `prefixIcon mail` · `autocomplete off` | Email | N0 | không | — | R-02-01-8 |
| 7 | | `fax` | `ct-field` (text) | `prefixIcon print` · `autocomplete off` | Fax | N0 | không | — | R-02-01-8 |
| 8 | | `address` | `ct-field type=textarea` | `rows 3` · `g-col-full` | Địa chỉ | N0 | không | — | R-02-01-8 |
| 9 | 3 Công ty và báo cáo | `companyName` | `ct-field` (text) | `prefixIcon business` · `g-col-full` | Tên công ty | N0 | không | — | R-02-01-8 |
| 10 | | `companyReportTitle1` | `ct-field` (text) | — | Tiêu đề báo cáo dòng 1 | N0 (câu cũ chỉ lặp nhãn) | không | — | R-02-01-8 |
| 11 | | `companyReportTitle2` | `ct-field` (text) | — | Tiêu đề báo cáo dòng 2 | N0 | không | — | R-02-01-8 |
| 12 | | `logoImage` (ĐỔI 2026-12-21, §10) | `g-image-picker` của lõi (KHÔNG `ct-field`) — chọn tệp hoặc dán base64, xem trước, nút bỏ ảnh | `[control]` = ô `logoImage` · `[maxLength]` 100.000 (mặc định) | Logo | hint «PNG hoặc JPG, tối đa khoảng 75 KB» (khoá i18n, không mã kỹ thuật) | không | — | R-02-01-9; UI-02-01-8; OQ-M02-009 (đóng) |
| 13 | 4 Giờ chuẩn và ngày hệ thống | `settingCheckInTime` | `ct-time` (rawWrappers) | `interval 30 minutes` · placeholder `HH:mm` | Giờ nhận phòng chuẩn | NF «Chỉ áp cho đơn tạo sau.» (MỘT câu cho cả hai giờ); lỗi: NL-`warn` | có | — | R-02-01-10, 11 |
| 14 | | `settingCheckOutTime` | `ct-time` | như trên | Giờ trả phòng chuẩn | N0 (câu dùng chung ở ô trước) | có | — | R-02-01-10, 11 |
| 15 | | `minutesBlock` | `ct-field type=number` | `suffixText phút` · placeholder «Mặc định 10» | Phút ân hạn | NF «Từ 0 đến 60; áp cho mọi lần tính tiền sau khi lưu.» | có | — | R-02-01-12; BR-M02-018 |
| 16 | | `initialBusinessDate` (chỉ M2) | `ct-field type=date` | `[minDate]` 2000-01-01 · `[maxDate]` hôm nay + 1 | Ngày hệ thống bắt đầu | NL (hàng cuối): «Chỉ nhập khi tạo khách sạn; sau đó do chức năng Đóng ngày quản lý. Lùi quá 31 ngày so với hôm nay sẽ có cảnh báo.» (bỏ «MOD-11») | có (chỉ khi thêm) | — | R-02-01-27, 28, 29 |
| 17 | 5 Tham số vận hành (13, đúng thứ tự SRS) | `maxRoomsPerReservation` (CF-10) | `ct-field type=number` | `suffixText phòng` · placeholder «Mặc định 100» | Số phòng tối đa mỗi đơn | NF «Từ 1 đến 500.» | không | — | R-02-01-13, 14; BR-M02-091 |
| 18 | | `batchChunkSize` (CF-11) | number | placeholder «Mặc định 50» | Cỡ lô xử lý hàng loạt `[NEEDS CONFIRMATION: nhãn AI đặt, SRS «kích thước lô con»]` | NF «Từ 10 đến 100.» | không | — | như trên |
| 19 | | `gateCheckTimeoutSeconds` (CF-12) | number | placeholder «Mặc định 15» | Thời hạn mỗi kiểm tra (giây) | NF «Từ 5 đến 120 giây.» | không | — | như trên |
| 20 | | `guestImportFileRetentionHours` (CF-15) | number | `suffixText giờ` · «Mặc định 24» | Giờ giữ tệp nhập khách `[NEEDS CONFIRMATION]` | NF «Từ 1 đến 72 giờ.» | không | — | như trên |
| 21 | | `overbookingLimit` (CF-16) | number | `suffixText phòng` · placeholder «Không giới hạn» | Giới hạn đặt vượt tồn | NR «Để trống: không giới hạn; 0: không cho đặt vượt tồn; tối đa 9999.» | không | — | R-02-01-15 |
| 22 | | `cleaningBufferMinutes` (CF-17) | number | `suffixText phút` · «Mặc định 0» | Phút đệm dọn phòng | NF «Từ 0 đến 240 phút.» | không | — | R-02-01-14 |
| 23 | | `resetHousekeepingOnDayClose` (CF-27) | `ct-field type=toggle` (`.ct-toggle-field`) | — | Đặt lại trạng thái buồng khi đóng ngày | N0 (nhãn tự nói; bật sẵn khi thêm) | không | — | R-02-01-16 |
| 24 | | `compensationRequiresComplaint` (CF-29) | toggle | — | Đền bù phải có khiếu nại | NR NGUYÊN VĂN SRS BR-M02-123: «Tắt: nhân viên ghi đền bù thẳng ở Folio kèm lý do, khiếu nại chỉ để ghi nhớ. Bật: chỉ ghi đền bù qua khiếu nại.» | không | — | R-02-01-17 |
| 25 | | `reopenDayWithinHours` (CF-30) | number | placeholder «Không giới hạn» | Mở lại ngày trong vòng (giờ) | NR NGUYÊN VĂN SRS BR-M02-126: «Mở lại ngày chỉ được trong số giờ này kể từ lúc Đóng ngày. 0: không cho Mở lại ngày. Để trống: không giới hạn. Quá hạn thì sửa sai bằng điều chỉnh sau đóng ngày.» | không | — | R-02-01-18 |
| 26 | | `gateRunTimeoutSeconds` (CF-31) | number | «Mặc định 60» | Thời hạn cả lần chạy kiểm tra (giây) (nhãn SRS BR-M02-128) | NR hai câu SRS (BR-M02-128, 158) + «Từ 5 đến 295, không nhỏ hơn thời hạn mỗi kiểm tra»; lỗi chéo ô: NL-`warn` | không | ≥ `gateCheckTimeoutSeconds` | R-02-01-19 |
| 27 | | `dataScanMaxDays` (CF-32) | number | `suffixText ngày` · «Mặc định 31» | Số ngày tối đa mỗi lần Rà soát dữ liệu (nhãn SRS BR-M02-129) | NR SRS: «Khoảng ngày lớn nhất của một lần Rà soát dữ liệu, tính cả hai đầu. Khoảng lớn hơn bị chặn.» | không | — | R-02-01-20 |
| 28 | | `checkInUndoWithinMinutes` (CF-48) | number | «Mặc định 15» | Hoàn tác Check-in trong vòng (phút) | NR SRS BR-M02-167: «Hoàn tác Check-in chỉ được trong số phút này kể từ lúc ghi Check-in. Quá hạn thì chặn.» | không | — | R-02-01-21 |
| 29 | | `bookingTerms` (CF-49) | `ct-field type=textarea` | `rows 4` · `g-col-full` | Điều khoản chung và chính sách huỷ | NL (hàng cuối): «Tối đa 2000 ký tự, tính cả xuống dòng (n/2000). Trống: xác nhận đặt phòng không in phần này.» | không | — | R-02-01-22 |
| 30 | 6 Kết nối kênh bán | `channelSyncEnabled` (form RIÊNG `channelForm`, ngoài lệnh Lưu) | `ct-field type=toggle` (`.ct-toggle-field`) | khoá khi M2 hoặc thiếu quyền `ChannelSync` | Kết nối kênh bán | NL «Đổi ngay khi xác nhận, không nằm trong nút Lưu; luôn hỏi lý do.»; thời điểm đổi gần nhất KHÔNG lặp ở đây (đã ở dải tóm tắt + dòng tóm tắt thẻ) | — | chỉ khi đã có `Id` | R-02-01-40…44; UI-02-01-21 |
| 31 | 7 Thuế và phí dịch vụ mặc định | `defaultServiceCharge` | `ct-field type=select` (dataSource tự tính) | `isNumber false` · placeholder «Không chọn» | Phí dịch vụ mặc định | NL (hàng cuối): `rateNoteKey` giữ (nạp / G10 / lỗi); lỗi máy chủ NL-`warn` | không | M3: nạp theo khách sạn đang mở | R-02-01-45…47 |
| 32 | | `defaultTaxRate` | như trên | như trên | Thuế mặc định | NL như trên | không | — | R-02-01-45, 46 |
| 33 | 8 Thiết lập tiếp theo (chỉ M3) | liên kết tới màn riêng | `g-card` + `g-button size=sm type=outlined` | — | Thiết lập tiếp theo | xem UI-02-01-18 | — | — | ràng buộc dev 2026-11-22 |

Phủ DDL: `Code`, `Name`, `TaxCode`, `SettingCheckInTime`, `SettingCheckOutTime`, `MinutesBlock`, 5 cột tham số `NOT NULL` + `ResetHousekeepingOnDayClose` (dòng 17–23), `Status` (dòng 4; M2: dải tóm tắt) đều có chỗ; `DepartmentMappingId` do máy chủ suy từ `Code` (không nhập); `Created*` / `Updated*` do hệ thống (M3 hiện «Sửa lần cuối» ở dải); `ReservationRetentionYears` không có ô (OQ-M02-035) nhưng vẫn mang trong lệnh Sửa; `ChannelSyncChangedAt` ở dải tóm tắt.

**Trạng thái:** rỗng — không áp dụng (form thêm; ô trống / mặc định theo R-02-01-13, 27) · đang tải — M2 không nạp bản ghi (danh sách đơn vị ban đầu nạp nền; lỗi bỏ qua) · lỗi — dưới đúng ô (ô chữ / số tự hiện khoá `server`; ô đơn vị, giờ, ngày: NL-`warn`); lỗi chung do interceptor báo; bấm «Thêm khách sạn» khi form lỗi ⇒ nhảy tới ô lỗi đầu VÀ mở thẻ chứa nó (`beforeFocusInvalid`) · chỉ xem — không có (decisions #12; nếu có quyền xem riêng: ẩn nút chính + khoá ô) · đang lưu — nút chính `loading`, Đóng / × bị chặn · lưu một phần / cảnh báo mềm — M4.
**Nút:** `Đóng` (phụ, outlined; hỏi «Bỏ thay đổi chưa lưu?» khi form đã sửa) → `Thêm khách sạn` (chính, CUỐI cụm; luồng `[saveFlow]`); Esc / Enter chưa nối (E10) — ưu tiên thấp, KHÔNG đưa vào đợt này.
**Chữ giao diện:** tiêu đề «Thêm khách sạn» (`hotel.modal-create`); nhãn phần: `hotel.sectionInfo`, `hotel.sectionContact` (MỚI «Liên hệ và địa chỉ»), `hotel.sectionCompany`, `hotel.sectionHours`, `hotel.sectionParams`, `hotel.sectionChannel`, `hotel.sectionRates`; tóm tắt: `hotel.summary.*` (MỚI: «Mặc định cả 13 tham số», «{n} khác mặc định», «Chưa nhập»…); chỉ báo: `hotel.missingCount` («Còn thiếu {n} trường bắt buộc»), `hotel.requiredOk` («Đã đủ trường bắt buộc»). Câu thường, không Title Case (ux-global §3); en.json song song.
**Tiếp cận:** Tab đi theo thứ tự DOM = thứ tự đọc (thẻ nào đóng thì ô của nó vẫn trong DOM nhưng bị ẩn; nhảy-tới-lỗi mở thẻ trước); tiêu đề thẻ là `mat-expansion-panel` có `aria-expanded`; thẻ `incomplete` / `invalid` có chữ ẩn cho trình đọc màn hình (lõi); chỉ báo «còn thiếu» dùng icon + chữ, không chỉ màu; ghi chú nổi KHÔNG gắn `aria-describedby` — chưa kiểm với trình đọc màn hình.

### 2.2 M3 — Hộp khách sạn, tab 1 «Thông tin chung» (`multi-tab-dialog`, modal TOÀN MÀN `dialog-fullscreen` — KHÔNG trang mới; 3 cột bên trong)
Cùng thân với 2.1 (bảng ô dùng chung). **Khác M2:**
- **Đầu hộp:** «Khách sạn {Tên}» + [Lịch sử] [Tải lại] [Lưu] (chính) + ×. Khách sạn ngừng sử dụng: tiêu đề nối «(ngừng sử dụng)» (cách vòng rẻ; slot cạnh tiêu đề là đề xuất lõi 5b-4).
- **Thanh tab:** CHỈ vẽ khi có ≥ 2 tab; hiện tại 1 tab ⇒ KHÔNG thanh (UI-02-01-17), thân in thẳng; module nào thêm tab ⇒ thanh tự hiện, tab 1 giữ nguyên.
- **Dải tóm tắt:** Mã (đậm) · Trạng thái (pill) · Kết nối kênh bán (pill + «đổi lúc …») · Sửa lần cuối (+ người) · bên phải chỉ báo thiếu + «* Trường bắt buộc».
- **Phần mở sẵn:** chỉ Thông tin khách sạn (+ phần nào `incomplete` / `invalid`).
- **Có ô Trạng thái** (phần 1), **công tắc kênh bán dùng được** (phần 6), **hai ô thuế phí chọn được** (phần 7, nạp qua `GetDefaultRateOptions`; G10 giữ nguyên câu báo).
- **Ngừng sử dụng:** `g-note--warn` ở đầu thân, câu mới: «Khách sạn đã ngừng sử dụng và đang ẩn khỏi danh sách chọn khách sạn. Bật lại công tắc Trạng thái rồi bấm Lưu để dùng lại.» (bỏ «các tab còn lại»; R-02-01-39).
- **Phần 8 «Thiết lập tiếp theo»** (chỉ M3 và chỉ khi khách sạn đang Sử dụng) — xem UI-02-01-18.

**Hình phác M3 (đang sửa, Sử dụng; chỉ phần 1 mở):**
```
+----------------------------------------------------------------------------------------------------+
| [hotel] Khách sạn KS Hải Đăng            [Lịch sử] [Tải lại] [ Lưu ]                       [ x ]    |
+----------------------------------------------------------------------------------------------------+
| Mã: HD | Trạng thái: [Sử dụng] | Kết nối kênh bán: [Tắt] | Sửa lần cuối: dd/MM/yyyy HH:mm (người)   |
|                                        (ok) Đã đủ trường bắt buộc            * Trường bắt buộc     |
+----------------------------------------------------------------------------------------------------+
|  +- v [domain] Thông tin khách sạn ------------------------------------------------------------+   |
|  | Đơn vị / Mã * [HD            v]   Tên * [KS Hải Đăng        ]   Mã số thuế * [............]    |   |
|  | Trạng thái    (o) Sử dụng                                                                      |   |
|  +--------------------------------------------------------------------------------------------+   |
|  +- > [contact_phone] Liên hệ và địa chỉ ........ [số điện thoại] - [email] - [địa chỉ] ---------+   |
|  +- > [badge] Công ty và báo cáo ................................ [tên công ty] ----------------+   |
|  +- > [schedule] Giờ chuẩn ........................ Nhận 14:00 - Trả 12:00 - ân hạn 10 phút -----+   |
|  +- > [tune] Tham số vận hành ........................................... 2 khác mặc định -------+   |
|  +- > [hub] Kết nối kênh bán .......................... Tắt (đổi lúc dd/MM/yyyy HH:mm) ---------+   |
|  +- > [percent] Thuế và phí dịch vụ mặc định ................ Phí dịch vụ 5% - Thuế 10% --------+   |
|  +- > [checklist] Thiết lập tiếp theo ............................... Khu vực - Loại phòng - ... +   |
+----------------------------------------------------------------------------------------------------+
Phần 8 khi mở:
|  | Khu vực, loại phòng, dịch vụ… là các màn riêng trong menu và thuộc khách sạn của VAI TRÒ đang    |
|  | dùng. Để cấu hình cho khách sạn này, chọn vai trò thuộc đơn vị «HD» rồi mở:                      |
|  | [ Khu vực ] [ Loại phòng ] [ Loại dịch vụ ] ...      (chỉ hiện nút khi có quyền Index màn đó)   |
```
**Trạng thái:** rỗng — không áp dụng · đang tải — **(2026-12-06, probe-form bước d; thay `g-skeleton` bảy thẻ giả)** thân hộp VÔ HÌNH giữ chỗ nhờ `patchDtoOnce` (form-dialog T2 + T4): form luôn có mặt, mọi thẻ mở sẵn ngay lúc mở, dải tóm tắt ẩn theo `dtoPending`, KHÔNG skeleton thay form (hộp từng mở 0 ô rồi 27 ô) · lỗi nạp `g-error-state` + «Thử lại» (đã có) · chỉ xem — như 2.1 · đang lưu — nút Lưu `loading`; thành công ⇒ toast + đồng bộ lại tóm tắt · lưu một phần / cảnh báo — M4 · ngừng sử dụng — M5 (kênh bán bật ⇒ lỗi dưới công tắc Trạng thái, công tắc về Bật).
**Nút:** `Lưu` (chính, đầu hộp, luôn hiện vì chỉ có tab 1; ẩn khi sau này có ≥ 2 tab và đang ở tab khác — mã đã có) · `Lịch sử` · `Tải lại` (icon; hỏi bỏ thay đổi). Hai nút «Kiểm tra sẵn sàng» / «Sao chép danh mục» HOÃN (F-02-14, F-02-15); khi dựng ⇒ menu ⋮ ở đầu hộp (`HeaderAction.out: false`) hoặc thẻ phần 8, không thêm thanh công cụ.
**Chữ giao diện:** như 2.1; thêm `hotel.sectionNext` («Thiết lập tiếp theo»), `hotel.next.*` (câu dẫn + nhãn nút), `hotel.codeChangeWarn` (cảnh báo đổi mã), `hotel.deactivatedNote` (câu mới), `hotel.titleEditInactive` («Khách sạn {name} (ngừng sử dụng)»).
**Tiếp cận:** như 2.1; nút liên kết có `aria-label` nêu cả đích «Mở màn Khu vực»; điều hướng từ hộp phải qua hỏi bỏ thay đổi (đóng hộp trước khi đổi trang).

### 2.3 Rà chữ / trạng thái các màn còn lại (KHÔNG thiết kế lại)
| Màn | Điểm | Hiện tại | Đề xuất | Nguồn |
|---|---|---|---|---|
| M1 Danh sách | Cột Mã | `width 190px` (UL19 «chưa biết độ dài») | Giữ; dev cho độ dài mã thật ⇒ `codeLength: N` (UI-02-01-25) | L8, U23 |
| M1 | Pill «Sử dụng / Ngừng sử dụng» | chữ cứng tiếng Việt (`cellBoolPill`, PILL-01) | Giữ; EN vẫn tiếng Việt — đã nằm trong `_pending` Hotel (mục «Thêm») | PILL-01 |
| M1 | Trạng thái rỗng / chip / tìm ở tiêu đề cột | đúng F-02-01 M1 | Giữ | L4, L7 |
| M4 Cảnh báo trước khi lưu | Tiêu đề, câu dẫn, `Vẫn lưu / Quay lại sửa` | đúng F-02-01 | Giữ; mỗi cảnh báo một dòng đã đủ | UI-02-01-9 |
| M5 Cảnh báo Ngừng sử dụng | Dòng bảng | hiện tên bảng thô (`ReservationRoomPrice: 12`) vì thiếu `hotel.refTable.*` | Thêm nhãn tiếng Việt cho các bảng DC-12 (AI soạn đủ, dev duyệt) + sắp theo số bản ghi giảm dần (UI-02-01-24) | ux-global §3 (không tên kỹ thuật lộ ra) |
| M5 | Tiêu đề | «Ngừng sử dụng khách sạn?» | Giữ (tên khách sạn đã ở đầu hộp M3); nêu tên trong tiêu đề cần lõi nhận tham số (5b-5) | confirm.md |
| M6 Lý do kênh bán | Nhãn «Ghi chú (bắt buộc)», nút «Hủy» | cứng của lõi | Giữ (UI-02-01-10) | confirm.md |
| Hộp «Bỏ thay đổi chưa lưu?» | `Bỏ thay đổi / Tiếp tục sửa` | đúng | Giữ | U17 |

## 3. Khác với khuôn mặc định (`ux/kinds`)
| Điểm | Khuôn mặc định | Đề xuất | Lý do | Luật liên quan |
|---|---|---|---|---|
| Bố cục thân | E2: ba kiểu theo bề ngang (wide cột · anchor-bar · accordion < 600px) | `g-section-accordion` ở MỌI bề ngang | Người dùng hiếm, 13 tham số có mặc định, cần «một lượt biết đủ chưa»; lõi chưa có control đổi kiểu theo bề ngang (5b-1); kiểu wide tự ghép trái luật cấm CSS riêng | E2, UI-04; đề xuất sửa luật: cho phép chọn MỘT kiểu cố định khi form có phần đa số ô có mặc định |
| Số ô mỗi nhóm | Khung thiết kế ≤ 7 ô / nhóm | Phần 5 giữ 13 ô | Đúng thứ tự SRS cho nghiệm thu AC-M02-158, 162, 165 (UI-02-01-5, dev đã duyệt); không tách tiểu nhóm vì thứ tự SRS xen kẽ các chủ đề | UI-02-01-5 |
| Ô hệ thống đặt ở hộp thêm | F-02-01 M2: 4 ô khoá hiện sẵn | Dải tóm tắt + hai thẻ khoá | E4: không dựng ô chỉ đọc thành ô nhập mờ | E4; lệch điều dev đã duyệt ⇒ UI-02-01-16 |
| Thanh tab | multi-tab-dialog: 3–7 tab | Ẩn thanh khi chỉ có 1 tab | Dev: tab 2–7 có thể không bao giờ có | multi-tab-dialog.md «Hành vi» |
| Ghi chú câu dài | E6: câu dài giữ `.g-field__note` trong luồng | `.g-field__note--row` + icon xem trọn (câu SRS nguyên văn) | doc-v3 form-groups §6 mẫu 3 («form đã chật, không rút gọn nội dung») — doc-v3 thắng | E6, UI-10 |
| `kind` của `ct-textbox` | ui-derivation suy `kind` từ tên cột Email / Phone / TaxCode | KHÔNG `kind` cho ba ô này | `kind` kiểm CỨNG, nguồn đòi cảnh báo MỀM (R-02-01-7, 8) — ngoại lệ có tên của Hotel | UI-derivation (`ctTextKinds`) |
| Nhóm / tiêu đề | C30: `section.g-fg` + `h3` | Tiêu đề thẻ accordion đóng vai tiêu đề nhóm | Cùng nghĩa; kiểm bằng `fe-layout-lint` + `screens-check` sau khi áp (spec `kind: form` + `title` giữ nguyên) | C30 |

## 4. Ánh xạ cho `/analyst` (gợi ý — `screens-check` mới chốt)
- `HotelCreateForm` (`form-dialog`, create-only, `dialog.size fullscreen`): các block `kind: form` có `title`: «Thông tin khách sạn» (`code` select-api · `name` · `taxCode`) · «Liên hệ và địa chỉ» (`phone` · `email` · `fax` · `address` textarea) · «Công ty và báo cáo» (như cũ) · «Giờ chuẩn và ngày hệ thống» (như cũ) · «Tham số vận hành» (13 ô như cũ, đúng thứ tự). Bỏ `status` khỏi form M2. Hai block «Kết nối kênh bán» và «Thuế và phí dịch vụ mặc định» của M2 đổi sang `kind: detail` (chỉ đọc: `channelSyncEnabled`, `defaultServiceCharge`, `defaultTaxRate`) — tránh GAP G5 / G6 (field không nằm trong `CreateHotelCommand`); analyst xác nhận `screens-check` cho phép.
- `HotelDialog` (`multi-tab-dialog`): block cấp 1 «Thông tin chung» giữ; lồng bảy block theo bảng trên (thêm «Liên hệ và địa chỉ»; «Giờ chuẩn» như cũ). `detail` «Kết nối kênh bán» giữ (công tắc tương tác ngoài form vẫn không biểu diễn được — GAP G6 cũ).
- KHÔNG biểu diễn được trong SLS ⇒ ghi `ui.brief` / `uxBrief` và để FE tự dựng: accordion có dòng tóm tắt; chỉ báo «còn thiếu»; thẻ «Thiết lập tiếp theo» (liên kết); ghi chú nổi / một dòng. Analyst báo `GAPS` nếu `screens-check` không cho phép `ui.brief` dài.

## 5. CẦN CONTROL MỚI (nếu có)
| Tên đề xuất | Dùng cho | Vì sao control có sẵn chưa đủ | Phương án vòng bằng control có sẵn | Tái dùng ở module nào |
|---|---|---|---|---|
| (không có) | — | Mọi phần tử ánh xạ được vào control / lớp có sẵn: `g-section-accordion`, `g-card`, `g-button` (routerLink hoặc `(click)`), `ct-field`, `ct-select-for-api`, `ct-time`, `ct-info`, `g-note`, `g-form-row--3`, `g-field__note--float` / `--row` | — | — |

### 5b. ĐỀ XUẤT NÂNG LÊN LÕI (control / mẫu HAY chưa có ở lõi — KHÔNG chặn màn này; điều phối ghi `_pending`, lõi quyết)
| Tên đề xuất | Vì sao hay (người dùng được gì) | Mẫu ở phần mềm cùng loại | Phương án vòng hôm nay (control có sẵn) | Module dùng lại được |
|---|---|---|---|---|
| 5b-1 `g-form-sections` — vỏ tự chọn bố cục theo BỀ NGANG HỘP (wide cột / anchor-bar / accordion) từ MỘT `sections` + các `ng-template gSection`, bản wide dùng lưới lõi + container query | E2 đã mô tả `layout=auto` nhưng lõi chỉ có hai mảnh (`g-anchor-bar`, `g-section-accordion`); mỗi form dài tự ghép `BreakpointObserver` + ba vỏ + CSS lưới (trái luật cấm CSS riêng) — Hotel phải chọn accordion mọi bề ngang | Thiết lập cơ sở lưu trú: thẻ gấp ở màn hẹp, nhiều cột ở màn rộng | Accordion ở mọi bề ngang (đề xuất này); hoặc `BreakpointObserver` + `g-grid-3 > .g-stack > section.g-fg` (thu về 1 cột ở 960px, không mốc giữa) | Room, Service, Customer, Partner, mọi hộp ≥ 25 ô |
| 5b-2 `ct-textbox [kindMode]="warn"` — `kind` email / phone / taxCode ở chế độ CHỈ CẢNH BÁO | Chuẩn hoá khi rời ô + bàn phím đúng + cảnh báo mềm tại chỗ (đã có tiền lệ `idNumber` chỉ cảnh báo, `.ct-field-warning`); khớp nghiệp vụ «cảnh báo mềm, xác nhận mới lưu» (R-02-01-7, 8) | Ô liên hệ / mã số thuế ở form hồ sơ: cảnh báo, không chặn | Không `kind`; cảnh báo do máy chủ (M4); `autocomplete="off"` | Hotel, Customer, Partner, hoá đơn điện tử |
| 5b-3 `ct-field [note]` + `[noteMode]` (`normal` · `float` · `row` · `warn`) | Một Input thay ~29 cụm `div.g-field` + `p.g-field__note…` lặp trong HTML (219 dòng); chuẩn hoá ghi chú nổi / một dòng + icon; tự ẩn ghi chú khi có lỗi | Form dài: ghi chú dưới ô đồng nhất | Bọc tay `div.g-field` + `p` như hôm nay | mọi form có ghi chú ô |
| 5b-4 `g-dialog-header` slot cạnh tiêu đề (pill trạng thái) | «Khách sạn {Tên} [Sử dụng]» nhìn một lượt; hiện chỉ có chuỗi `title` | Tiêu đề bản ghi kèm nhãn trạng thái | Nối «(ngừng sử dụng)» vào tiêu đề; pill ở dải tóm tắt — ĐÃ CÓ trong `_pending/2026-11-22_Hotel_fe-form-lon-thieu-control-va-hook` mục 5 (không tạo mới, bổ sung bằng chứng M3) | mọi hộp bản ghi lớn |
| 5b-5 `count-confirm`: tham số nội suy cho tiêu đề / `summary` (tên đối tượng) | Hộp «Ngừng sử dụng khách sạn {Tên}?» nêu đúng đối tượng (confirm.md) | Xác nhận phá huỷ nêu đích danh | Tên khách sạn đã ở đầu hộp M3; không nêu trong hộp | các danh mục dùng B24 (GuestClass, MeasureUnit, Hotel…) |

> Ưu tiên control + style CÓ SẴN của lõi (Angular hiện hành, theme token): không CSS / màu / component riêng. Cột «Phương án vòng» đã điền.

## 6. Điểm cần dev quyết
(Mã nối tiếp UI-02-01-1…13 đã duyệt; các mã dưới đây là ĐỀ XUẤT mới hoặc điều chỉnh có nêu rõ.)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-01-14 | Thân M2 + M3 dùng `g-section-accordion` ở mọi bề ngang (thẻ có dòng tóm tắt, cờ chưa đủ / lỗi). M2 mở sẵn Thông tin khách sạn · Liên hệ và địa chỉ · Giờ chuẩn; M3 chỉ mở phần đầu + phần chưa đủ / lỗi; thay thanh neo. Điều chỉnh UI-02-01-5 (bố cục), -11 (dải tóm tắt giữ). | (a) Giữ `g-anchor-bar` + cuộn liền, chỉ làm đợt A (lưới 3 cột, ghi chú, bỏ thanh tab): ít đổi, vẫn ≈ 1,3 màn, không có «đủ / chưa đủ» theo phần. (b) Ba kiểu theo bề ngang của E2 (wide `g-grid-3` ≥ 1600px · anchor 600–1599 · accordion < 600): đúng chữ E2 nhưng ba vỏ cho MỘT thân + `BreakpointObserver` tự viết, wide thu về 1 cột ở 960px. Lưu ý: accordion lõi CHƯA kiểm trên trình duyệt thật (CHANGELOG 2.32.0) |
| UI-02-01-15 | Tách nhóm «Thông tin khách sạn» (8 ô) thành «Thông tin khách sạn» (Đơn vị/Mã · Tên · Mã số thuế · Trạng thái) và «Liên hệ và địa chỉ» (Điện thoại · Email · Fax · Địa chỉ) ⇒ 7 nhóm; Mã số thuế ở nhóm đầu vì bắt buộc. Sửa `HOTEL_SECTION_IDS`, `screens.yaml`, i18n | Giữ 6 nhóm đã duyệt: nhóm 1 có 8 ô (vượt trần 7), hai thẻ kề nhau ít khác biệt |
| UI-02-01-16 | M2 bỏ ô Trạng thái; hai thẻ Kết nối kênh bán và Thuế và phí `disabled` có dòng tóm tắt («Tắt — bật được sau khi tạo khách sạn», «Hệ thống đặt: phí 5% · thuế 10%»); dải tóm tắt nêu cả bốn giá trị. Điều chỉnh mô tả M2 của F-02-01 (đã duyệt) cho khớp E4 | Giữ bốn ô khoá như đã duyệt (M2 giống M3 từng ô; thêm bốn «ô chết», hộp thêm dài hơn) |
| UI-02-01-17 | Thanh tab chỉ vẽ khi có ≥ 2 tab | Giữ thanh 1 tab (đúng chữ «bảy tab» của SRS, tốn một hàng) |
| UI-02-01-18 | M3 thêm thẻ cuối «Thiết lập tiếp theo»: câu dẫn + nút liên kết tới màn Khu vực · Loại phòng · Loại dịch vụ · … (đúng `path` ở `main.routes.ts` của module đó, chỉ hiện khi có quyền Index màn đó `[NEEDS CONFIRMATION: tên route + quyền khi các module dựng xong]`); KHÔNG gọi API; có câu nhắc chọn vai trò thuộc đơn vị của khách sạn (R-02-01-6 / A-83: HotelId của màn riêng suy từ VAI TRÒ, không từ hộp đang mở); bấm nút ⇒ hỏi «Bỏ thay đổi chưa lưu?» nếu form sửa, đóng hộp rồi điều hướng. Thẻ đóng sẵn; mở sẵn khi vừa tạo xong (danh sách truyền cờ `justCreated`). `[NEEDS CONFIRMATION: F-02-01 R-02-01-6 (A-83) nói khách sạn của màn riêng = vai trò; R-02-01-48 (A-10) nói = khách sạn trong hộp — hai câu mâu thuẫn, chọn A-83]` | Không thêm khối (người dùng tự vào menu); hoặc chỉ toast sau khi tạo «Đã thêm khách sạn — tiếp tục: Khu vực, Loại phòng…» (không có câu nhắc vai trò) |
| UI-02-01-19 | Ghi chú dưới ô theo bốn mức N0 / NF / NR / NL; đơn vị là hậu tố ô số; mặc định là placeholder (xem 2.0, 2.1) | Giữ 29 ghi chú trong luồng; hoặc chỉ đổi sang `--float` (rv FE #13) — câu dài bị cắt «…», form vẫn dài |
| UI-02-01-20 | Dùng NGUYÊN VĂN SRS cho nhãn + ghi chú CF-29, 30, 31, 32, 48, 49 (BR-M02-123, 126, 128, 129, 167, 168); giữ nhãn AI đặt cho CF-10, 11, 12, 15, 16, 17, 27 và đánh dấu để analyst / dev đối chiếu (decisions #10): bảng nhãn ở 2.1 | Giữ nguyên toàn bộ nhãn / ghi chú hiện có (CF-31, CF-32 lệch SRS); hoặc nhờ SRS bổ sung nhãn cho 7 tham số còn lại |
| UI-02-01-21 | Giữ CÔNG TẮC «Kết nối kênh bán» (SRS, R-02-01-40, 41) trong thẻ riêng, câu «Đổi ngay khi xác nhận, không nằm trong nút Lưu; luôn hỏi lý do»; bỏ dòng «Đổi gần nhất lúc» lặp | Thay công tắc bằng nút «Bật kết nối kênh bán…» / «Tắt kết nối…» (công tắc tự bật lại rồi mở hộp dễ gây hiểu nhầm; đổi control ⇒ sửa nghiệm thu) |
| UI-02-01-22 | Dải tóm tắt thêm chỉ báo «Còn thiếu N trường bắt buộc» / «Đã đủ trường bắt buộc» (icon + chữ, một chỗ cố định, không đẩy bố cục — U9) thay «biểu tượng hợp lệ» của SRS mà mã chưa có | Không thêm, chỉ dấu «chưa đủ» trên thẻ |
| UI-02-01-23 | Sửa mà Mã khác mã đã lưu ⇒ câu `--warn` ngay dưới ô (R-02-01-5), vẫn giữ M4 khi Lưu | Chỉ M4 |
| UI-02-01-24 | M5: thêm nhãn tiếng Việt `hotel.refTable.<Bảng>` cho các bảng DC-12 (AI soạn đủ, dev duyệt chữ), sắp theo số bản ghi giảm dần | Giữ tên bảng thô |
| UI-02-01-25 | M1 giữ `width 190px` cho cột Mã (UL19) | Dev cho độ dài mã thật ⇒ `codeLength: N` |
| UI-02-01-26 | KHÔNG làm «Đặt lại về mặc định» cho Tham số vận hành đợt này (thêm hành vi, chưa có nguồn) | Thêm nút `size=sm` ở thẻ Tham số vận hành gán lại `HOTEL_DEFAULTS` (FE thuần, không API) |
| UI-02-01-27 | Dev xác nhận BẰNG MẮT (chưa có ảnh): (a) 29 ghi chú làm form dài thật không; (b) ô rộng gần nửa màn ở lưới 2 cột; (c) thân nền xám không có thẻ trắng; (d) pill / chữ trạng thái; (e) bốn ô khoá ở hộp thêm; (f) công tắc kênh bán tự bật lại rồi mở hộp. Giả định (a)(b)(c) là «vấn đề UI/UX một chút» ⇒ đợt A xử lý trước | — |

## 7. Tự kiểm
Luật đã đối chiếu: **U1** (accordion không dùng `.g-fg` trong cha có gap — N/A; phương án (a) giữ `.g-fg` trong `.body-modal`) · **U9** (chỉ báo «còn thiếu» đổi chữ tại một chỗ cố định của dải tóm tắt, không chèn dòng) · **U10** (mọi ô nằm trong `.g-form-row--3` của thẻ) · **U13 / E1 / E3 / UL10** (fullscreen, không footer, nút ở đầu hộp) · **U14 / UL11** (không có cặp ngày từ–đến) · **U15 / E8 / UL12** (không nhóm nút) · **U18 / E6 / E9** (ghi chú nổi chỉ câu ngắn, hàng cuối dùng NL, không tự tính chiều cao) · **E2** (lệch có tên: UI-02-01-14) · **E4** (dải tóm tắt + ô chỉ đọc không dựng thành ô mờ) · **E7** (bắt buộc đứng đầu phần; công tắc kênh bán không điều khiển ô khác) · **E10** (`g-skeleton` / `g-error-state`; Tab = DOM) · **C30** (7 nhóm có tiêu đề) · **U17** (hành động chỉ đọc mở chồng — liên kết «Thiết lập tiếp theo» thì ĐÓNG hộp có hỏi bỏ thay đổi, vì đổi màn) · **R-fe.8** (không route `create` / `:id` / trang form mới; liên kết chỉ tới màn danh sách của module khác) · **R-fe.9 / ux-global §5** (nhãn + lỗi gắn ô, Tab, không chỉ màu) · **R-fe.23 / UI-11** (khoá i18n hotel.*) · **UI-04** (không CSS / màu / cỡ / `!important` riêng) · **UI-10** (ghi chú trong `.g-field` + `.g-field__note`) · **CTRL-01…10** (không `mat-*` thô, không `mat-error` trong `ct-field`) · **PILL-01** (giữ).
Số đo: **M2** 28 ô nhập (3 + 4 + 4 + 4 + 13) + 3 giá trị hệ thống đặt chỉ đọc + 2 thẻ khoá; **M3** 30 ô nhập (4 + 4 + 4 + 3 + 13 + 2) + công tắc ngoài form + thẻ liên kết; **7 nhóm** có tiêu đề (+ phần 8 chỉ M3). Ô ≤ 7 mỗi nhóm: nhóm 1 (3–4), 2 (4), 3 (4), 4 (3–4), 6 (1), 7 (2) đạt; nhóm 5 (13) ngoại lệ có nguồn (UI-02-01-5). Mọi cột DDL bắt buộc có chỗ (xem «Phủ DDL» sau bảng 2.1). Chiều cao ước lượng: M2 mở sẵn 3 phần + 4 thẻ đóng ≈ một màn hình (bản hiện tại ≈ 2 màn: 19 hàng ô + 29 dòng ghi chú) `[AI-PROPOSED, chưa đo]`. Lệnh kiểm rác khuôn (placeholder còn sót, ngoặc nội suy, mất dấu gạch chéo ngược) trên tệp này = 0 (lệnh + kết quả ở báo cáo bàn giao); tên control đối chiếu `fe-ui-catalog.yaml` + `platform/doc-v3` + `platform/ui` (ở báo cáo bàn giao). CHƯA kiểm bằng mắt / trình duyệt: accordion trong hộp toàn màn hình, ghi chú nổi ở hàng giữa thẻ, `matTooltip` ở ghi chú một dòng, `g-section-accordion` + `beforeFocusInvalid`.

## 8. VIỆC ÁP DỤNG (CHẾ ĐỘ TRẢ NỢ — KHÔNG tự áp mã; dev duyệt `ui-design.md` ⇒ áp bằng `/vibe`: `spec-update` nếu đổi `screens.yaml`, `dev-frontend`, `fe-review`, `gate-code-reviewer` đối chiếu bản này; sạch ⇒ `ui-debt.md` `da-tra` + dòng `D-xx` ở `MODULES.md`)
**GIỮ NGUYÊN:** tên trường, route (`/hotel`), API (`api.yaml`), quyền, cấu trúc modal (M2 `dialog-fullscreen` không footer; M3 `multi-tab-dialog`), mã `createDialogSaveFlow` / `createCountConfirm`, luồng M4 / M5 / M6.

### (i) Chỉ FE (HTML / TS) — chia ba đợt
| Đợt | Tệp | Thay đổi | Cách làm (control / lớp có sẵn) | Rủi ro |
|---|---|---|---|---|
| A — RẺ + AN TOÀN, làm ngay, không cần chốt cấu trúc (hợp với cả phương án accordion lẫn giữ thanh neo) | `hotel-edit.component.html` | Sáu `.g-form-row` → `.g-form-row--3`; ô dài `g-col-full` (Địa chỉ, Tên công ty, Điều khoản); Tiêu đề báo cáo 1 + 2 + Logo cùng một hàng | Lớp lõi `.g-form-row--3`, `.g-col-full` (`_custom.scss` 794–804) | Thấp: ≤ 960px tự 1 cột; xem bằng mắt ô «Đơn vị / Mã» ở cột hẹp |
| A | `hotel-edit.component.html` + `i18n/vi.json`, `en.json` | Ghi chú: bỏ N0 (hai câu tiêu đề báo cáo, «Bắt buộc, dạng HH:mm», «Bật sẵn khi thêm»…), rút gọn các câu NF / NR, bỏ «Mã đơn vị đã chọn: X»; NF = thêm `g-field__note--float` + `[title]`; NR = `g-field__note--row` + `mat-icon` + `matTooltip` `g-tooltip--multiline`; câu lỗi + hàng cuối thẻ giữ `.g-field__note` | doc-v3 form-groups §6; ví dụ `fg-field-note` | Trung bình-thấp: ghi chú nổi cắt «…» ở cột hẹp; hàng cuối cần ≥ 20px (E6); soi bằng mắt |
| A | `hotel-edit.component.ts` + i18n | `suffixText` (phòng · giờ · phút · ngày) vào `controlOptions[…]` sau `initFormWithDto`; placeholder «Mặc định N» / «Không giới hạn» bằng `translate.instant` (`ct-numberbox` KHÔNG tự dịch placeholder) | `ControlOptions.suffixText` (`app.model.ts` 28; `ct-control-base.ts` 51–52) | Thấp |
| A | `hotel-edit.component.html` | Thanh `g-tabs` chỉ khi `tabs.length > 1`, một tab ⇒ in thẳng `generalBody` | không control mới | Thấp; khi có ≥ 2 tab xem lại `scrollRoot` / `[sticky]` của thanh neo |
| A | html + ts + i18n | Dải tóm tắt: chỉ báo «Còn thiếu N trường bắt buộc» / «Đã đủ…» (icon + chữ, đếm control `required` rỗng); M2: thêm «Phí dịch vụ 5% · Thuế 10% (hệ thống đặt)» | `ct-info layout=inline`, `mat-icon`, `g-text--sm` | Thấp |
| A | html | `autocomplete="off"` cho Điện thoại, Email, Fax, Mã số thuế | Input `autocomplete` của `ct-field` (catalog `ctFieldInputs.text`) | Thấp |
| A | ts | `headerTitle` M3 khi ngừng sử dụng nối «(ngừng sử dụng)» | chuỗi i18n | Thấp; bỏ khi lõi có slot (5b-4) |
| A | `i18n/vi.json`, `en.json` | `deactivatedNote` bỏ «các tab còn lại»; `note.initialBusinessDate` bỏ «MOD-11»; THÊM `hotel.refTable.<Bảng>` cho M5 (mã đã tra khoá này, `referenceTableLabel`); đối chiếu nhãn / ghi chú SRS cho CF-29…49 | i18n thuần | Thấp; nhãn bảng + nhãn tham số cần dev duyệt chữ |
| A | html + ts | Sửa mà Mã ≠ mã đã lưu ⇒ `g-field__note--warn` dưới ô «Đơn vị / Mã» | `.g-field__note--warn` | Thấp |
| B — cần dev duyệt UI-02-01-14…18 | html + ts | Thay `g-anchor-bar` bằng `g-section-accordion [sections] [(openIds)]`; `sections` là `computed` từ `form.valueChanges` (`title`, `icon`, `summary`, `incomplete`, `invalid`, `disabled`); mỗi phần một `ng-template gSection`; hàm `beforeFocusInvalid(info)` ⇒ `revealSection(sectionIdOfElement(info.element, ids))`; `incomplete` = ô bắt buộc rỗng, `invalid` = ô lỗi đã chạm / lỗi máy chủ | `@ui/form-sections` (đã trong `SharedModule`); mẫu `section-accordion-basic` | Trung bình-cao: control lõi chưa kiểm trên trình duyệt thật; `sections` phải là mảng mới CHỈ khi tóm tắt đổi; hàng cuối thẻ dùng ghi chú trong luồng |
| B | `hotel.model.ts` | `HOTEL_SECTION_IDS` 6 → 8 mã (thêm `hotel-sec-contact`, `hotel-sec-next`) | hằng | Thấp |
| B | html + ts | M2: bỏ ô Trạng thái; thẻ Kết nối kênh bán + Thuế phí `disabled: true` có tóm tắt hệ thống đặt; M3 giữ | `GSectionDef.disabled` | Trung bình: MỘT thân cho hai chế độ ⇒ nhánh `isCreate` |
| B | html + ts (+ `hotel.component.ts` truyền cờ `justCreated`) | Thẻ «Thiết lập tiếp theo» (M3, khách sạn Sử dụng): `g-card` + `g-button size=sm type=outlined` + `(click)` ⇒ `confirmClose()` ⇒ `close()` ⇒ điều hướng | `g-button` (routerLink / click), `g-note`/`g-text--sm g-text--muted` | Trung bình: route + quyền các màn riêng chưa chốt; hộp mở `closeOnNavigation: false` nên PHẢI tự đóng |
| B (nếu dev KHÔNG duyệt accordion) | html | Giữ `g-anchor-bar`; bọc các nhóm trong MỘT `div.g-card` trắng (E2) | `g-card` | Thấp |

### (ii) Kéo theo `screens.yaml` / i18n / `api.yaml` / tài liệu
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| `screens.yaml` | Tách block «Liên hệ và địa chỉ»; M2: hai block kênh bán + thuế phí → `kind: detail`, bỏ `status`; `ui.brief` ghi accordion + thẻ liên kết (SLS không biểu diễn) | `/vibe` `spec-update` | Trung bình: `screens-check` (C20, C30) |
| `i18n/vi.json`, `en.json` | Khoá mới: `hotel.sectionContact`, `sectionNext`, `summary.*`, `missingCount`, `requiredOk`, `next.*`, `codeChangeWarn`, `titleEditInactive`, `unit.*`, `ph.*`, `refTable.*`; sửa `note.*`, `deactivatedNote`; KHÔNG xoá khoá cũ đang dùng ở nơi khác | i18n | Thấp |
| `F-02-01-khach-san.md` mục Giao diện + `PRD.md` §12 | Cập nhật UI-02-01-5 (bảy nhóm), -11, bố cục wide ⇒ accordion; thẻ duyệt chỉ do dev ghi sau khi chốt | tài liệu | Do dev / analyst |
| `api.yaml` | KHÔNG đổi (giữ endpoint, quyền, lệnh) | — | — |
| `decisions.md` #10, #14 | Cập nhật sau khi đối chiếu nhãn SRS và sau khi áp | — | — |

### (iii) Cần lõi bổ sung — KHÔNG áp ở đợt này
Các đề xuất 5b-1…5b-5 (lõi quyết, điều phối ghi `_pending`); trong lúc chờ dùng phương án vòng ở cột «Phương án vòng».

## 9. ÁP DỤNG ĐỢT C — 2026-11-22 (dev nói trực tiếp sau khi xem hộp; GHI ĐÈ các câu cũ ở §2.1 / §2.2 / §3 / §8 nói «KHÔNG footer»)
- **UI-02-01-28 — Nút theo CHUẨN footer.** Hộp `dialog-xl` KHÔNG toàn màn hình ⇒ có `g-dialog-footer` (`kinds/detail-dialog.md` «Footer theo cỡ hộp»): footer = **Đóng** (hỏi «Bỏ thay đổi chưa lưu?» khi form đã sửa) · nút chính **«Thêm khách sạn»** (M2) / **«Lưu & đóng»** (M3, lưu xong ĐÓNG hộp — đảo hành vi cũ «Lưu rồi giữ hộp»). Đầu hộp chỉ còn tiêu đề + ×; M3 thêm Lịch sử + Tải lại (icon). Lưu khi form lỗi ⇒ nhảy tới ô lỗi đầu tiên và MỞ thẻ chứa ô (`[jumpToInvalid]` + `beforeFocusInvalid`).
- **UI-02-01-29 — Dải tóm tắt BỎ «Kết nối kênh bán».** M3: chỉ Mã · chỉ báo bắt buộc (BỎ «Sửa lần cuối» — không thực sự cần thiết — và «Trạng thái» — công tắc Sử dụng đã nằm ở thân; dev 2026-11-22). M2: «Khách sạn mới — Phí dịch vụ n% · Thuế n% (hệ thống đặt)» (BỎ «Trạng thái»). Trạng thái kênh chỉ nằm ở thẻ «Kết nối kênh bán» (công tắc + thời điểm đổi gần nhất).
- **Tệp spec còn ghi bản cũ (cần `spec-update`):** `screens.yaml` M2 / M3 (`dialog-fullscreen`, «KHÔNG footer», nút ở đầu hộp, dải tóm tắt có kênh bán) · `PRD.md` §«Màn hình» (`HotelCreateForm` / `HotelDialog`) · §2.1 / §2.2 của tệp này.

## 10. YÊU CẦU UI — Logo khách sạn (2026-12-21; dev: «oke theo đề xuất, logo lấy từ hồ sơ khách sạn»; ĐÈ dòng 12 của bảng ô §2 và UI-02-01-8 cũ «ô đường dẫn»)
- **UI-02-01-30 — Logo là ô CHỌN ẢNH, không còn ô chữ đường dẫn.** Nhóm «Công ty và báo cáo» (M2 và M3 dùng chung một thân): thay ô chữ `logo` bằng `g-image-picker` của lõi (`@ui/pickers/g-image-picker`; mẫu dùng: màn «Cấu trúc phần mềm» ở SSO) ghi vào ô `logoImage`. Chọn tệp hoặc dán base64, có xem trước và nút bỏ ảnh; nhãn «Logo», gợi ý «PNG hoặc JPG, tối đa khoảng 75 KB» (khoá i18n vi + en, KHÔNG hiện mã kỹ thuật).
- **Cỡ và loại:** `maxLength` mặc định 100.000 ký tự (khớp trần máy chủ, R-02-01-9). Ô chọn ảnh của lõi còn nhận GIF / WEBP / SVG / ICO — máy chủ TỪ CHỐI các loại này khi lưu (R-02-01-9). Vì ô chọn ảnh của lõi KHÔNG hiện khoá lỗi `server` của ô (lỗi máy chủ theo trường `LogoImage` sẽ vô hình — GAP của lõi, xem backlog), FE chặn SỚM loại khác PNG / JPEG: ảnh vừa chọn bị trả về ảnh trước đó kèm câu «Logo chỉ nhận ảnh PNG hoặc JPG» ở chính ô chọn ảnh (hàm thuần `isSupportedLogoImage` + `rejectUnsupportedLogo`, không phải luồng lỗi tự viết). Máy chủ vẫn là nơi kiểm cuối (chữ ký tệp, base64, cỡ).
- **Ô `logo` cũ (đường dẫn):** KHÔNG hiện; FE giữ ô điều khiển ẩn nạp từ bản ghi và gửi lại nguyên giá trị khi Lưu, nên giá trị cũ không bị mất (decisions #29). Không còn dòng ghi chú «Tải ảnh lên chưa có».
- **Chỉ ở chi tiết:** danh sách và Xuất Excel không có cột logo; hộp Sửa lấy `logoImage` từ GetById. Hộp Sửa chỉ cho Lưu sau khi GetById xong (Sửa là PUT toàn phần — bỏ trống ô ảnh = xoá logo).
- **Việc chụp kiểm (ui-snap) khi đã có mã:** hộp Thêm + hộp Sửa có logo / chưa có logo; bản PDF 80 mm (biên lai, bàn giao ca) — đầu trang không vỡ, nếu vỡ thì bỏ logo riêng cho khổ 80 mm (phiên chính chụp sau, ngoài chặng spec).

## 10. ĐỢT REVIEW UX ĐỘC LẬP — 2026-12-24 (dev chốt; chỉ FE, KHÔNG đổi bố cục hộp)

- **Lưới danh sách:** Ngày tạo / Ngày sửa ẩn mặc định (bật ở «Cấu hình cột»); nút «Lịch sử» ở cột «Hành động» hiện thẳng, không nằm trong menu «…»; chữ «Quá thời gian» thay chữ viết tắt cũ.
- **D14 — GIỮ nguyên:** ô «Đơn vị / Mã» VẪN sửa được khi Sửa khách sạn (dev 2026-12-24 giữ, không áp chuẩn «mã không đổi khi Sửa» của các danh mục khác; nguồn: decisions #6 — đổi Code = chuyển khách sạn sang đơn vị khác, cảnh báo M4 — và UI-02-01-7).
- **Việc CHƯA làm (đã ghi backlog):** chuyển ghi chú «Tham số vận hành» sang biểu tượng ⓘ cạnh nhãn; thống nhất bộ nút Xuất / Nhập / hàng loạt giữa các danh mục.

## 11. TRANG HỒ SƠ + HỘP TAB DỌC — dev «chốt UI» 2026-12-27, màn thật đã nối (ĐÈ §2.1, §2.2 và các câu về lưới / thẻ gấp ở §9, §10)

### 11.0 Yêu cầu UI của dev
| # | Yêu cầu | Nguồn / vòng | Loại | Trạng thái |
|---|---|---|---|---|
| 1 | Làm lại trang vì ở đây không có nhiều bản ghi | dev 2026-12-27, vòng 1 | bố cục | đạt trên mẫu, đã nối |
| 2 | Làm lại cả phần form | dev 2026-12-27, vòng 1 | bố cục | đạt trên mẫu, đã nối |
| 3 | Ghi chú dưới ô đã ổn, giữ nguyên | dev 2026-12-27, vòng 1 | chi tiết | đạt trên mẫu, đã nối — không đổi câu nào |
| 4 | Trang chính dạng «Trang hồ sơ»: mở màn là thấy cấu hình chia thẻ, ✎ mở đúng nhóm; từ hai khách sạn mới có cột chọn | dev 2026-12-27, chọn phương án | bố cục | đạt trên mẫu, đã nối |
| 5 | Hộp nhập dạng «Tab dọc bên trái», cỡ `dialog-2xl`; nhóm thiếu / sai có dấu; bấm Lưu nhảy tới nhóm lỗi | dev 2026-12-27, chọn phương án | bố cục | đạt trên mẫu, đã nối |
| 6 | Tham số vận hành «Gom theo việc» | dev 2026-12-27, chọn phương án | bố cục | đạt trên mẫu, đã nối |

### 11.1 Sơ đồ khối
| Khối | Vị trí | Nội dung | Trạng thái của khối | Tệp |
|---|---|---|---|---|
| Cột chọn khách sạn | trái, chỉ khi có từ 2 khách sạn | tên (tối đa 2 dòng) + mã; ngừng sử dụng có biểu tượng | — | `hotel-side-tabs` trong `hotel-board` |
| Thẻ đầu | trên cùng | logo, tên, trạng thái, mã, mã số thuế, nút Lịch sử / Sửa | ngừng sử dụng có dòng nhắc; không có quyền sửa thì không có nút | `hotel-profile` |
| Lưới thẻ nhóm | dưới thẻ đầu, 4 / 2 / 1 cột theo bề rộng khối | 7 thẻ nhóm + thẻ «Thiết lập tiếp theo» | tham số khác mặc định in đậm kèm «Mặc định …»; ô trống «Chưa nhập»; đang nạp là khung chờ đúng chỗ của thẻ | `hotel-profile` |
| Hộp Thêm / Sửa | `dialog-2xl`, cột tab trái, nhóm đang chọn bên phải | xem 11.2 | dấu cam = còn ô bắt buộc trống, dấu đỏ = có ô sai; chân cột đếm số ô thiếu | `hotel-form-tabs` |

### 11.2 Nhóm và ô (một nguồn: `parts/hotel-groups.ts`)
| Tab | Ô |
|---|---|
| Thông tin chung | Đơn vị / Mã · Tên · Mã số thuế · Sử dụng (hộp Sửa) · Điện thoại · Fax · Email · Địa chỉ |
| Giờ chuẩn (hộp Thêm: «Giờ chuẩn và ngày hệ thống») | Giờ nhận phòng · Giờ trả phòng · Ân hạn · Ngày hệ thống bắt đầu (hộp Thêm) |
| Công ty và báo cáo | Tên công ty · Tiêu đề báo cáo 1, 2 · Logo |
| Đặt phòng và nhận phòng | Phòng tối đa mỗi đơn · Hoàn tác Check-in · Giữ tệp nhập khách · Điều khoản đặt phòng |
| Buồng phòng và đền bù | Đệm dọn phòng · Đặt lại khi đóng ngày · Đền bù cần khiếu nại |
| Đóng ngày và hệ thống | Mở lại ngày trong · Mỗi lần rà soát · Thời hạn mỗi kiểm tra · Thời hạn cả lần chạy · Cỡ lô xử lý hàng loạt |
| Thuế phí và kênh bán | Phí dịch vụ mặc định · Thuế mặc định · Kết nối kênh bán (hộp Thêm chỉ có câu giải thích) |

«Giới hạn đặt vượt tồn» không hiện (A-238, decisions #33); màn thật vẫn giữ control để Lưu gửi nguyên giá trị.

### 11.3 Lệch luật lõi / SRS
| Điểm | Luật | Bản mẫu | Ai đề xuất | Trạng thái |
|---|---|---|---|---|
| Trang danh sách không dùng lưới | `kinds/list` (L4, L7) | trang hồ sơ; bỏ tìm / lọc cột, chip trạng thái, chọn dòng + «Xuất đã chọn», cấu hình cột, phân trang | dev (phần bỏ công cụ lưới: AI) | dev duyệt 2026-12-27 |
| Hộp từ 25 ô không toàn màn hình | U13 / UL14 | `dialog-2xl`, mỗi lần chỉ hiện một nhóm | dev | dev duyệt 2026-12-27 |
| Thứ tự 13 tham số | UI-02-01-5, AC-M02-158, 162, 165 | gom theo việc | dev | dev duyệt 2026-12-27; đã ghi ở F-02-01 |
| Sau khi Thêm | R-02-01-35, UI-02-01-1 (mở ngay hộp Sửa) | đóng hộp, trang chuyển sang khách sạn vừa tạo | AI | dev duyệt 2026-12-27 |
| Không nút «Lịch sử» cả module ở đầu trang | cổng HIS-01 | «Lịch sử» của từng khách sạn ở thẻ đầu | AI | dev duyệt 2026-12-27; khai ở `ALLOW` của `FE/scripts/check-history.mjs` |
| Đầu hộp không có dải tóm tắt, «Lịch sử», «Tải lại» | UI-02-01-4, UI-02-01-11 | tiêu đề «{Mã} – {Tên}»; số ô thiếu ở chân cột tab | AI | dev duyệt 2026-12-27 |
| Hộp Sửa của khách sạn Ngừng sử dụng CÓ câu nhắc ở đầu thân, trên cột tab | PRD §9.16, F-02-01 M3 | câu ở trang hồ sơ bị hộp che khi đang sửa | dev | đã chốt 2026-12-28 |

### 11.4 Bản mẫu (module sample)
- Route: `/sample/hotel` (chỉ có ở bản dev, không cần đăng nhập). Trang mẫu: `FE/src/app/features/sample/hotel/`. Khối dùng chung với màn thật: `FE/src/app/features/main/hotel/parts/`.
- Các ca `?state=`: `one` · `many` · `custom` · `off` · `viewer` · `empty` · `loading` · `fail` · `add` · `edit` · `bad`; thêm `&group=<mã nhóm>` để mở sẵn một tab.
- Ảnh 1366 + 1920: `.local/ui-snap/hotel-ho-so/`; ui-snap mã 0 ở mọi ca (0 lỗi Console, 0 chữ cắt, 0 cuộn ngang).
- Chưa kiểm: tiếng Anh; trong khung app thật có menu.
- Dev «chốt UI» trên bản mẫu: 2026-12-27 · màn thật đã nối khối: 2026-12-28 (`hotel.component`, `edit/hotel-edit.component`).
- Chỉ có ở màn thật: vẽ ngay từ dòng danh sách rồi mới lấy logo (ô logo để trống lúc chờ); gom đủ mọi trang dữ liệu; chọn sẵn theo thứ tự vừa tạo → đang xem → khách sạn của vai trò → đang sử dụng → dòng đầu.
- Đề nghị lõi: `g-image-picker` hiện cả chuỗi `data:image/…;base64` dưới ảnh; cần cách ẩn.
