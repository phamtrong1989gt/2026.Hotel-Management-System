# UI/UX — EInvoiceProvider (bản thiết kế cho màn PHỨC TẠP — M2 «Hộp Thêm / Sửa cấu hình nhà cung cấp» và M5/M6 «Hộp Bảng khả năng»)

> **Trạng thái:** bản 2 (2026-12-15) — chế độ trả nợ (`--tra-no`) cho M2 của `ui-debt.md`; dev chọn bố cục «Bảng tài khoản và khoá» (vòng mẫu-1), xem bản mẫu rồi **«chốt UI, dựng hộp thật đi»** (vòng mẫu-2). **ĐÃ DỰNG hộp thật** (`features/main/einvoice-provider/form/`), bản mẫu đã xoá. M1 (trang) đã trả 2026-12-15 (decisions #41).
>
> **Bản 3 (2026-12-15):** chế độ trả nợ cho M5/M6 «Hộp Bảng khả năng»; dev chọn bố cục «Nhóm theo việc» (vòng mẫu-3). bản mẫu `features/sample/einvoice-provider-capability` (6 ca, chụp 1366 + 1920) dev xem rồi **«chốt UI, dựng hộp khả năng thật đi»** (vòng mẫu-4). **ĐÃ DỰNG hộp thật** (`features/main/einvoice-provider/capability/`), bản mẫu đã xoá; dev đã xem hộp thật và đóng nợ giao diện 2026-12-15 (decisions #46).

## 0. Vì sao màn này đi qua thiết kế
| Màn | Loại | Tiêu chí PHỨC TẠP đạt | Số đo |
|---|---|---|---|
| M2 — Hộp Thêm / Sửa cấu hình nhà cung cấp | danh mục — trả nợ `--tra-no` (`ui-debt.md`) | > 12 ô (Sửa FAST: 10 ô chung + 5 khoá riêng = 15) · ≥ 3 nhóm · ô phụ thuộc (khoá riêng đổi theo nhà cung cấp; Môi trường lọc danh sách nhà cung cấp; ô khoá khi dòng đã dùng; «Đã đặt» / «Xoá giá trị») | 8 ô chung khi Thêm (+2 khi Sửa) + 0–5 khoá riêng · 3 nhóm · 0 lưới con · 0 tab |
| M5/M6 — Hộp Bảng khả năng | danh mục — trả nợ `--tra-no` (`ui-debt.md`) | ≥ 2 nhóm, ≥ 10 trường chỉ đọc (ngưỡng ước lượng của `detail-dialog`); cao hơn một khung đầu | 22 dòng chỉ đọc · 5 nhóm · 0 ô nhập · 0 lưới con · 0 tab |

## 0b. Yêu cầu UI của dev (tích luỹ)
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | Ô bắt buộc đứng trước ô tuỳ chọn; «Hiệu lực đến» và «Đang hoạt động» (chỉ khi Sửa) xuống nhóm «Tuỳ chọn khác» | đợt 5, 2026-12-09 «ok duyệt, làm đi» | đạt |
| 2 | Hộp cỡ lớn (`dialog-lg`), thêm + sửa dùng MỘT hộp, chân hộp Lưu + Đóng, không «Lưu và thêm mới» | A-81 (2026-11-21) · decisions #34 / A-145 | đạt |
| 3 | «Hộp Thêm/Sửa cấu hình giờ dựng bản mẫu tiếp đi» | dev 2026-12-15 | đạt (bản mẫu vẽ + chụp) |
| 4 | Bố cục khối tài khoản và khoá: «Bảng tài khoản và khoá» (mỗi mục một dòng, trạng thái cạnh ô, «Xoá giá trị» ngay dòng) — cả hai phương án giữ cỡ lg và hàng ô thẳng cột theo một lưới chung | vòng mẫu-1, 2026-12-15 (dev chọn trong hai hình bố cục) | đạt |
| 5 | Các hàng ô thẳng cột theo MỘT lưới chung (hàng 50/50 → hàng sau 25/25/50) | chuẩn chung dev (form PMS) | đạt: lưới 4 cột, hàng 2+2, 1+1+2, 4 |
| 6 | Ô hay nhập trước, ô ít dùng xuống «Tuỳ chọn khác» | chuẩn chung dev | đạt |
| 7 | Không dùng nhóm nút liền khối; công tắc / ô chọn có nhãn | chuẩn chung dev | đạt (công tắc «Đang hoạt động») |
| 8 | Bảng ô nhập truyền `trackBy` (mặc định theo số thứ tự ⇒ ghi nhầm dòng khi lọc / phân trang) | chuẩn chung dev | đạt (`trackBy` theo tên control) |
| 9 | Validate chỉ dùng lõi: không tự vẽ chữ lỗi, không tự đặt con trỏ khi mở | chuẩn chung dev | đạt (hộp thật: `--probe-form` XANH 0 lỗi 0 cảnh báo; bấm Lưu khi ô trống hiện đủ lỗi của lõi) |
| 10 | Giải pháp đơn giản, dùng control sẵn có | chuẩn chung dev | đạt (`g-simple-table`, `ct-field`, `g-badge`, `g-note`, `g-button`; không CSS riêng cho hộp) |
| 11 | «chốt UI, dựng hộp thật đi» | dev 2026-12-15 (vòng mẫu-2) | đạt (hộp thật dựng đúng bản mẫu; sửa kèm F-1, F-2, UI-09-04-16) |
| 12 | «dựng bản mẫu hộp Bảng khả năng đi» | dev 2026-12-15 | đạt (bản mẫu vẽ + chụp) |
| 13 | Bố cục hộp khả năng: «Nhóm theo việc» — 5 nhóm có tiêu đề (22 hàng), bỏ số thứ tự «(1)», «(3a)», giữ cỡ lớn và cuộn trong hộp, chân hộp chỉ «Đóng» | vòng mẫu-3, 2026-12-15 (dev chọn trong hai hình bố cục) | đạt |
| 14 | Có / không bằng CHỮ, không biểu tượng ✓ ✗ (hộp chỉ đọc nhiều nhóm); «không có» tô mờ | luật lõi `detail-dialog` (dev bác ✓/✗ ở hộp «Xem camera», 2026-10-21) | đạt — xem mục 3 dòng 5 |
| 15 | «tự review test đi để đóng» | dev 2026-12-15 | đạt — kiểm nêu ở mục 7 |
| 16 | «chốt UI, dựng hộp khả năng thật đi» (sau báo cáo bản mẫu nêu hai điểm lệch luật và UI-09-04-17…19) | dev 2026-12-15 (vòng mẫu-4) | đạt (hộp thật dựng đúng bản mẫu; xem mục 8b, 9) |
| 17 | Đợt review UX độc lập: bỏ cột «Hỗ trợ kiểm tra kết nối» khỏi hộp «Bảng khả năng» (người dùng không cần); trạng thái dùng chữ chung «Sử dụng / Ngừng sử dụng» | dev 2026-12-24 (chốt review UX S1, D13) | đạt — FE bỏ ô, cờ vẫn nhận từ API; chữ trong i18n vi/en |

## 0c. Nguồn đã nhìn
- Ví dụ doc-v3 đã đọc mã: `ct-field/ct-field-label-help` (ⓘ cạnh nhãn `labelTooltip`; icon cuối ô `suffixIcon` chỉ cho trạng thái «khoá khi sửa»). Các ví dụ còn lại ở mục 2 (`form/form-group-card`, `form/form-group-grid`, `table/simple-table-rows`, `cards/cards-note`) đã kiểm `ls` có thật, **chưa chụp trang doc-v3** — khối bảng ô nhập dựng theo hộp «Nguồn tra cứu mã số thuế» (EInvoice #41, dev đã chốt, cùng trang này) là mẫu sống trong chính ứng dụng.
- Luật đã đọc: `ux/kinds/form-dialog.md` (F1–F5, lỗi nhập, T1–T6, E1–E10).
- Ảnh đã nhìn: màn thật hộp Thêm và năm lượt chụp bản mẫu (ảnh `ui-snap` đã xoá 2026-12-16; còn mô tả ở mục 9).
- M5/M6: luật `ux/kinds/detail-dialog.md` (bảng chọn `ct-info`: hộp chỉ đọc ≥ 2 nhóm, ≥ 10 trường ⇒ `table` + `bordered`, có / không bằng chữ, footer chỉ «Đóng»); ví dụ doc-v3 `ct-info/ct-info-sections` (nhóm bằng `{ header, icon }`); dữ liệu thật 22 hàng của `BE/.../EInvoiceProviderAdapters.cs`; hộp hiện có `features/main/einvoice-provider/capability/`. Ảnh: bản mẫu và hộp thật đã chụp (ảnh `ui-snap` đã xoá 2026-12-16; mô tả ở mục 9).

## 1. Người dùng và việc chính
- Actor: quản trị viên khách sạn / kế toán phụ trách hoá đơn điện tử (khai nhà cung cấp một lần, sửa khi đổi khoá, đổi mẫu số, đổi nhà cung cấp).
- Việc chính: khai kết nối tới nhà cung cấp hoá đơn (nhà cung cấp, môi trường, mẫu số, ký hiệu, hiệu lực, địa chỉ) và các khoá xác thực; sửa khoá khi nhà cung cấp cấp khoá mới.
- Tần suất: hiếm (vài lần mỗi năm); mỗi lần phải đúng vì sai khoá thì không ký / phát hành được hoá đơn.
- Lỗi hay gặp: nhầm môi trường Thử / Thật; bỏ sót một khoá riêng; không biết khoá nào đã đặt; xoá nhầm khoá của dòng đã có hoá đơn.

## 1b. Bối cảnh và chuẩn ngành
- Phần mềm quản lý khách sạn (PMS), màn cấu hình tích hợp bên thứ ba trong khung quản trị; dùng bằng bàn phím và chuột ở máy tính, không cần nhập nhanh.
- Mẫu thiết kế của phần mềm cùng loại `[AI-PROPOSED]`:
| Mẫu thiết kế thường gặp | Vì sao dễ dùng | Áp dụng được ở khung này? | Cách áp dụng |
|---|---|---|---|
| Danh sách «khoá API» mỗi mục một dòng kèm trạng thái «đã đặt» và thao tác «thay / xoá» ngay dòng | Nhìn một lượt biết khoá nào có rồi, không phải đoán | Có | Bảng «Tài khoản và khoá»: tên mục · ô nhập · trạng thái + «Xoá giá trị» |
| Khoá bí mật chỉ ghi vào, không hiện lại; để trống = giữ | Không lộ khoá cho người xem màn | Có (A-100, UI-09-04-2) | Ô mật khẩu luôn trống, chú thích một lần dưới bảng |
| Ô khoá chỉ đọc kèm lý do một lần | Người dùng biết vì sao không sửa được | Có | Dải thông tin đầu hộp + biểu tượng khoá cuối ô + trạng thái «Đã có hoá đơn» ở dòng khoá |

## 2. Thiết kế từng màn
### 2.1 M2 — Hộp Thêm / Sửa cấu hình nhà cung cấp (`form-dialog`, `dialog-lg`)
> Giữ cỡ `dialog-lg` (không toàn màn) — xem mục 3 dòng 1.

**Sơ đồ KHỐI (bố cục trước, control sau):**
| Khối | Vị trí (cột / hàng · tỉ lệ cột) | Nội dung chính | Luôn thấy ở 1366×768? | Trạng thái của khối | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| Dải đầu thân | hàng đầu, cả bề rộng | lỗi chặn của máy chủ (`g-note--error`) · dải «đã có N hoá đơn dùng…» (`g-note--info`, chỉ khi Sửa dòng đã dùng) | có | ẩn khi không có | `cards/cards-note` |
| ① Nhà cung cấp | nhóm `section.g-fg`, lưới 4 cột: [Nhà cung cấp 2 · Môi trường 2] · [Mẫu số 1 · Ký hiệu 1 · Hiệu lực từ 2] · [Địa chỉ kết nối 4] | 6 ô bắt buộc | có | ô khoá khi dòng đã dùng (Nhà cung cấp mờ, Mẫu số / Ký hiệu có biểu tượng khoá, Hiệu lực từ khoá) | `form/form-group-card` · `form/form-group-grid` |
| ② Tài khoản và khoá của {nhà cung cấp} | nhóm `section.g-fg`: bảng gọn 3 cột «Mục» 10rem · «Giá trị» còn lại · «Trạng thái» 15rem; 2 dòng cố định (Tên đăng nhập, Khoá) + 0–5 dòng khoá riêng | một dòng mỗi mục; trạng thái cạnh ô; «Xoá giá trị» / «Hoàn tác» ngay dòng | Tên đăng nhập + Khoá: có · khoá riêng: cuộn nhẹ khi Sửa FAST | chưa chọn nhà cung cấp ⇒ chỉ 2 dòng + «Chọn nhà cung cấp để nhập khoá riêng» · bộ giả lập ⇒ 2 dòng không dấu * · chờ xoá ⇒ ô khoá + «Sẽ xoá khi lưu» · khoá khi có hoá đơn ⇒ «Đã có hoá đơn» | `table/simple-table-rows` · mẫu sống: hộp Nguồn tra cứu MST |
| ③ Tuỳ chọn khác | nhóm `section.g-fg`, CHỈ khi Sửa, đứng cuối: [Hiệu lực đến 2 + «Bỏ ngày hết hiệu lực» · Đang hoạt động 2] | 2 ô tuỳ chọn | không (cuối) | — | `form/form-group-action` |
| Chân hộp | `g-dialog-footer` | Đóng · Lưu | có | chỉ xem ⇒ chỉ «Đóng» · nạp ⇒ khung xương · nạp hỏng ⇒ khung lỗi + «Thử lại», chỉ «Đóng» | — |

**Thứ tự mắt đọc = thứ tự Tab:** Nhà cung cấp → Môi trường → Mẫu số → Ký hiệu → Hiệu lực từ → Địa chỉ kết nối → Tên đăng nhập → Khoá → khoá riêng theo thứ tự nhà cung cấp khai → (Sửa) Hiệu lực đến → Đang hoạt động. Không tự đặt con trỏ khi mở hộp (UL31).
**Ô bắt buộc trong khung đầu (không cuộn):** ở khung 1366×866 của ui-snap, hộp Thêm FAST vừa không cuộn; ở 1366×768 và ca Sửa có dải khoá, cuộn nhẹ tới các dòng khoá riêng cuối và nhóm ③. Ô nhập bắt buộc ① + Tên đăng nhập + Khoá luôn thấy. **Khối dính:** chân hộp.

**Hình phác theo khối (phụ lục):**
```
┌ Sửa cấu hình FAST · 1 C26TAA ─────────────────── [Lịch sử] x ┐
│ ⓘ Cấu hình đã có 37 hoá đơn dùng: … không sửa được.            │
│ ▣ Nhà cung cấp                                                  │
│  Nhà cung cấp* [FAST v](mờ)        Môi trường ⓘ* [Thật v]       │
│  Mẫu số* [1 🔒]  Ký hiệu* [C26TAA 🔒]  Hiệu lực từ* [01/01/2026 00:00] │
│  Địa chỉ kết nối ⓘ* [https://einvoice-api.…/v1               ]  │
│ ⚿ Tài khoản và khoá của FAST                                    │
│  Mục              Giá trị              Trạng thái               │
│  Tên đăng nhập *  [ketoan.khachsan  ]                           │
│  Khoá             [                 ]  ● Đã đặt                  │
│  ProxyCode        [                 ]  ● Đã đặt                  │
│  …                                                              │
│  AccountTaxCode   [                 ]  🔒 Đã có hoá đơn           │
│  Khoá đã lưu không hiện lại: để trống ô để giữ, nhập mới để thay.│
│ ⚙ Tuỳ chọn khác                                                  │
│  Hiệu lực đến [          ] Bỏ ngày hết hiệu lực   Đang hoạt động (●)│
│ [Đóng]                                                  [Lưu]    │
└──────────────────────────────────────────────────────────────────┘
```
**Ô trong từng khối**
| # | Khối | Ô | Control | Tham số | Nhãn VI | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|---|---|---|
| 1 | ① | providerCode | `ct-field type="select"` | `dataSource` từ bộ chuyển đổi đã cài, `[isNumber]=false` | Nhà cung cấp | có | khoá khi dòng đã dùng; lọc theo Môi trường (Thật ⇒ bỏ SIMULATOR) | model.yaml |
| 2 | ① | environmentLabel | `type="select"` | hai mục «Thử» / «Thật», `labelTooltip` giải thích | Môi trường | có | — | decisions #33 |
| 3 | ① | templateNo | `ct-field` chữ | `maxLength` 20 · biểu tượng khoá khi đã dùng | Mẫu số | có | khoá khi dòng đã dùng | R-09-04-16 |
| 4 | ① | seriesSymbol | `ct-field` chữ | `maxLength` 20 · biểu tượng khoá khi đã dùng | Ký hiệu | có | khoá khi dòng đã dùng | R-09-04-16 |
| 5 | ① | effectiveFrom | `type="datetime"` | giá trị điền sẵn khi Thêm: giờ hiện tại | Hiệu lực từ | có | khoá khi dòng đã dùng | UI-09-04-6 |
| 6 | ① | apiEndpoint | `ct-field` chữ | `maxLength` 500, `labelTooltip` «Phải bắt đầu bằng https://» | Địa chỉ kết nối | có | — | model.yaml |
| 7 | ② | apiUsername | `ct-field size="sm"` chữ, không nhãn (nhãn ở cột «Mục») | `maxLength` 200 | Tên đăng nhập | khi bộ yêu cầu | — | adapter.requiresUsername |
| 8 | ② | apiSecret | `ct-field type="password" size="sm"` | `maxLength` 1000, luôn mở trống | Khoá | khi bộ yêu cầu và chưa đặt | «Xoá giá trị» khi đã đặt và bộ không yêu cầu | R-09-04-9 |
| 9 | ② | key_{KeyName} (0–5) | `ct-field size="sm"` chữ | `maxLength` 2000; nhãn = KeyName; điền sẵn `defaultValue` khi Thêm | {KeyName} | theo khai báo của bộ | khoá khi là AccountTaxCode của dòng đã dùng; «Xoá giá trị» khi đã đặt và không bắt buộc | R-09-04-7, -8, -16 |
| 10 | ③ | effectiveTo | `type="datetime"` + nút «Bỏ ngày hết hiệu lực» | khoảng sau Hiệu lực từ | Hiệu lực đến | không | — | UI-09-04-6 |
| 11 | ③ | isActive | `type="toggle"` | — | Đang hoạt động | không | chỉ khi Sửa | UI-09-04-5 |

**Nút:** `Lưu` (chính, chân hộp), `Đóng` (phụ), `Lịch sử` ở đầu hộp khi Sửa; «Xoá giá trị» / «Hoàn tác» văn bản cỡ `sm` ngay dòng khoá. Không Xoá, không «Lưu và thêm mới».
**Chữ giao diện:** khoá i18n đã thêm vào `einvoice-provider/i18n/{vi,en}.json`: `groupProvider`, `groupCredentials`, `groupCredentialsOf`, `credItem`, `credValue`, `credStatus`, `credLocked`, `credHint` (+ `sample.*` chỉ cho bản mẫu, xoá khi chuyển).
**Tiếp cận:** bảng có `caption`; ô trong bảng không nhãn riêng nhưng đã có cột «Mục» trong cùng dòng; trạng thái là chữ kèm biểu tượng, không chỉ màu; lỗi do lõi gắn ô.

### 2.2 M5/M6 — Hộp «Bảng khả năng» (`detail-dialog`, `dialog-xl`, chỉ đọc)
> Mở từ nút «Xem khả năng» ở thẻ «Bộ chuyển đổi đã cài» của trang. Hộp KHÔNG gọi API (bộ chuyển đổi truyền từ trang) ⇒ không có trạng thái nạp / lỗi. Bố cục do dev chọn: «Nhóm theo việc» (vòng mẫu-3).

**Sơ đồ KHỐI (bố cục trước, control sau):**
| Khối | Vị trí | Nội dung chính | Luôn thấy ở 1366×768? | Trạng thái của khối | Ví dụ doc-v3 |
|---|---|---|---|---|---|
| Đầu hộp | `g-dialog-header` | «Khả năng của {nhà cung cấp}» + biểu tượng `fact_check` + × | có | — | — |
| Thân hộp | `mat-dialog-content` cuộn TRONG hộp; MỘT `ct-info layout="table" bordered columns=1 labelWidth=232px` | 5 hàng tiêu đề nhóm (biểu tượng + tên) rồi các khả năng của nhóm: nhãn = tên khả năng (bỏ số «(3a)»), giá trị = mô tả của bộ | nhóm ① + ② + đầu ③ (~11 hàng); phần còn lại cuộn. Ở 1920×1080 thấy ~19 hàng | khả năng khai «không có» ⇒ câu «Không có (chưa xác nhận hoặc nhà cung cấp không hỗ trợ)» chữ MỜ · bộ không khai khả năng nào ⇒ `g-empty-state` «Bộ chuyển đổi này chưa khai khả năng nào» · nhóm không có hàng nào ⇒ bỏ cả nhóm · mã khả năng lạ (bộ mới) ⇒ nhóm «Khác» cuối | `ct-info/ct-info-sections` |
| Chân hộp | `mat-dialog-actions align="end"` | «Đóng» (nút phụ) | có | — | — |

**5 nhóm theo việc (22 hàng; nhóm là phép ánh xạ MÃ → nhóm ở FE, thuần trình bày):**
| Nhóm | Biểu tượng | Khả năng (mã BE) |
|---|---|---|
| ① Phát hành và xem hoá đơn | `send` | 1 Kiểu phát hành · 2 Tra cứu · 13 Kiểu xác thực · 16 Khoá chống trùng và thời hạn · 17 Kiểm tra kết nối · 20 Xem file hoá đơn |
| ② Huỷ, điều chỉnh, thay thế | `edit_note` | 3a Huỷ hoá đơn đã phát hành · 3b Điều chỉnh hoá đơn · 3c Thay thế hoá đơn |
| ③ Nội dung hoá đơn | `receipt_long` | 4 Số thuế suất tối đa · 5 Loại thuế suất gửi được · 6 Dòng chiết khấu · 7 Mã hàng từng dòng · 8 Số dòng tối đa · 9 Ngoại tệ · 18 Dung sai thành tiền và số lẻ đơn giá |
| ④ Người mua, người bán | `groups` | 10 Trường người mua mở rộng · 11 Nhà cung cấp tự gửi email người mua · 12 Trả mã của cơ quan thuế · 15 Người bán |
| ⑤ Khoá và mã | `key` | 14 Khoá cấu hình · 19 Mã chính và khoá tham chiếu |

**Thứ tự mắt đọc:** từ trên xuống, theo nhóm; hộp chỉ đọc nên không có thứ tự Tab ngoài nút «Đóng». Không tự đặt con trỏ khi mở (`autoFocus: false`).
**Hình phác theo khối (phụ lục):**
```
┌ Khả năng của MINVOICE ────────────────────────────────── x ┐
│ ┌────────────────────────────────────────────────────────┐ │
│ │ ➤ Phát hành và xem hoá đơn                              │ │
│ │ Kiểu phát hành │ Hai bước: lệnh tạo nháp rồi lệnh ký     │ │
│ │ Tra cứu        │ Không có (chưa xác nhận hoặc …)  (mờ)   │ │
│ │ …              │ …                                       │ │
│ │ ✎ Huỷ, điều chỉnh, thay thế                              │ │
│ │ …                                                        │ │
│ └────────────────────────────────────────────────────────┘ │
│                                                   [Đóng]   │
└─────────────────────────────────────────────────────────────┘
```
**Ô trong khối**
| # | Khối | Thành phần | Control | Tham số | Nhãn | Nguồn |
|---|---|---|---|---|---|---|
| 1 | Thân | bảng nhãn – giá trị | `ct-info` | `layout="table" [bordered]="true" [columns]="1" labelWidth="232px"` (nhãn dài nhất «Nhà cung cấp tự gửi email người mua» đo bằng Chrome ≈ 227px) | tên khả năng | `capabilities[].name` / `description` |
| 2 | Thân | hàng tiêu đề nhóm | `{ header, icon }` của `ct-info` | `isTranslate: false` (chữ đã dịch) | tên nhóm (khoá `capGroup.*`) | ánh xạ ở FE |
| 3 | Thân | «không có» | `valueClass: 'g-text--muted'` | giá trị = câu `notSupported` | — | `isSupported === false` |
| 4 | Thân | trạng thái rỗng | `g-empty-state` | `icon="fact_check"` | «Bộ chuyển đổi này chưa khai khả năng nào» | `capabilities` rỗng |

**Nút:** chỉ «Đóng» ở chân hộp. **Chữ giao diện:** khoá i18n thêm vào `einvoice-provider/i18n/{vi,en}.json`: `capGroup.{issue,revise,content,party,keys,other}`, `capabilityEmpty` (khối `sample.*` của bản mẫu và `capabilityName`, `capabilityValue` của bảng cũ đã xoá khi dựng hộp thật).
**Tiếp cận:** có / không là CHỮ (không chỉ màu — «không có» vừa mờ vừa mang chữ «Không có …»); ô nhãn tô nền, nhóm là hàng tiêu đề có biểu tượng + chữ.

## 3. Lệch luật lõi (`ux/kinds`, `ux-global`)
| Điểm | Luật lõi (mã) | Khuôn mặc định | Đề xuất | Lý do | Ai đề xuất | Trạng thái |
|---|---|---|---|---|---|---|
| Cỡ hộp | E1 | > 12 ô hoặc ≥ 3 nhóm + ô phụ thuộc ⇒ `dialog-fullscreen` | giữ `dialog-lg` | ca đông nhất 15 ô chỉ khi Sửa FAST; mở hiếm; đã cân với bảng gọn | dev (A-81) | dev duyệt 2026-11-21 (A-81) và 2026-12-09 (đợt 5); dev chọn bố cục giữ lg 2026-12-15 |
| Cặp ngày ở hai hàng | UL11 / E7 | «Hiệu lực từ» và «Hiệu lực đến» cùng một hàng | «Hiệu lực đến» ở nhóm «Tuỳ chọn khác» (chỉ khi Sửa) | ô hiếm dùng xuống cuối | dev (đợt 5) | dev duyệt 2026-12-09 |
| «Lưu và thêm mới» | F4 / UL22 | có | ẩn (`hideSaveNew`) | mỗi khách sạn một cấu hình mở | dev (#34 / A-145) | dev duyệt (miễn trừ UL22 ở `hms/scripts/ui-known-debt.txt`) |
| Một cặp mỗi hàng (M5/M6) | `detail-dialog` «chỉ đọc nhiều nhóm» | `ct-info table bordered columns="2"` | `columns="1"` | giá trị dài tới ~120 chữ: ở 2 cặp mỗi hàng giá trị bị bóp còn ~170px, xuống 3–4 dòng, hộp cao gần gấp đôi và hàng lẻ («Thay thế hoá đơn») đứng một mình (ảnh bản mẫu thử 2 cặp mỗi hàng, đã xoá); một cặp mỗi hàng mỗi giá trị thường một dòng (ảnh bản mẫu 1 cặp mỗi hàng, đã xoá) | AI (tự soi ảnh) | dev duyệt 2026-12-15 («chốt UI, dựng hộp khả năng thật đi» sau báo cáo bản mẫu nêu điểm này) |
| Có / không (M5/M6) | `detail-dialog` | có / không bằng CHỮ, không ✓ ✗ | giữ luật: «không có» là chữ mờ, không vẽ dấu | hình bố cục dev chọn mô tả cột có / không bằng dấu ✔ / ✕; luật lõi bác biểu tượng ✓/✗ (khó phân biệt); dữ liệu còn là CÂU mô tả (không chỉ cờ), nên bản mẫu để chữ mô tả và chữ mờ cho «không có». Nếu dev vẫn muốn dấu: thêm một cột hẹp (cần ý kiến, trái luật) | AI | dev duyệt 2026-12-15 («chốt UI, dựng hộp khả năng thật đi» sau báo cáo bản mẫu nêu điểm này) |

## 4. Ánh xạ cho `/analyst` (gợi ý — `screens-check` mới chốt)
M2 `EInvoiceProviderForm` (`form-dialog`, `dialog lg`) đổi nhóm: `form` «Nhà cung cấp» (providerCode, environmentLabel · templateNo, seriesSymbol, effectiveFrom · apiEndpoint) → `form` «Tài khoản và khoá của nhà cung cấp» (một khối động `keys`: dòng apiUsername, apiSecret, và mỗi khoá riêng; không biểu diễn được bằng `control` tĩnh ⇒ ghi chú một field `keys` như hiện nay, kèm tả bảng) → `form` «Tuỳ chọn khác» (effectiveTo, isActive; `visibleWhen: edit`). Hiện spec là «Kết nối» (kèm username / secret) + «Khoá riêng»; cần đổi tên nhóm và chuyển apiUsername / apiSecret sang nhóm thứ hai. Không có `GAPS` mới.
M5/M6 `EInvoiceProviderCapability` (`detail-dialog`, `dialog xl`): một nhóm `info` chia 5 nhóm tiêu đề (ánh xạ mã → nhóm ở FE, nhãn = tên khả năng, không «(mã)») thay cho bảng hai cột «Khả năng / Khai báo»; trạng thái rỗng khi bộ không khai khả năng nào. Mục F-09-04 M6 đổi «bảng hai cột 20 mục (số) tên» thành «5 nhóm, 22 dòng, nhãn không số». Không có `GAPS` mới.

## 5. CẦN CONTROL MỚI
Không có — mọi khối dựng bằng control và lớp lõi có sẵn.

### 5b. ĐỀ XUẤT NÂNG LÊN LÕI
| Tên đề xuất | Vì sao hay | Mẫu ở phần mềm cùng loại | Phương án hôm nay | Module dùng lại được |
|---|---|---|---|---|
| `ct-datetime` (và `ct-select`) nhận `suffixIcon` + `suffixTooltip` để báo «ô khoá khi sửa» | theme lõi tô ô khoá giống ô nhập được (decisions #42), ô chữ đã có biểu tượng khoá, ô ngày giờ chưa | cùng chuẩn ô chữ | ô chọn mờ nhờ lõi; ô ngày giờ chỉ có dải thông tin đầu hộp | mọi hộp Sửa có ô ngày giờ khoá |
| Khối dùng chung `features/shared` «ô khoá chỉ ghi vào» (ô mật khẩu + «Đã đặt / Chưa đặt» + «Xoá giá trị» / «Thay») | hộp Nguồn tra cứu MST (khoá API ở bảng tiêu đề) và M2 (khoá riêng) đang có hai bản cùng ý | hai nơi trong cùng phần mềm | giữ hai bản riêng cho tới khi dev quyết gộp | M2 · Nguồn tra cứu MST |

## 6. Điểm cần dev quyết (không chặn — đã áp mặc định)
| Mã | Đề xuất mặc định (ĐÃ ÁP) | Phương án khác (hệ quả) |
|---|---|---|
| UI-09-04-13 | Hộp Thêm không hiện «Chưa đặt» ở từng dòng (mọi dòng đều trống, thêm nhiễu); trạng thái chỉ hiện khi Sửa và còn cùng nhà cung cấp | Hiện «Chưa đặt» cả khi Thêm: đúng chữ SRS «kèm Đã đặt hoặc Chưa đặt» nhưng cột trạng thái toàn nhãn giống nhau |
| UI-09-04-14 | Hai câu giải thích «Chọn Thử nếu tài khoản dưới đây là tài khoản thử…» và «Phải bắt đầu bằng https://» thành ⓘ cạnh nhãn (`ux-global` «Giải thích một ô») | Giữ ghi chú dưới ô: hộp Thêm FAST cao thêm ~70px, hiện phải cuộn ở 1366×866 |
| UI-09-04-15 | Câu «Để trống để giữ khoá đang dùng» là MỘT dòng chú dưới bảng (chỉ khi Sửa và có khoá đã đặt) thay cho câu lặp ở từng ô | Giữ câu ở từng ô: lặp 6 lần trên một bảng |
| UI-09-04-16 | Dải khoá đầu hộp (`usedNote`) thêm «Hiệu lực từ» vào danh sách ô không sửa được (R-09-04-16 khoá cả Hiệu lực từ; câu hiện thiếu) | Giữ câu hiện có: người dùng thấy Hiệu lực từ bị khoá mà câu không nhắc |
| UI-09-04-17 | [dev chốt UI 2026-12-15] Giữ câu SRS «Không có (chưa xác nhận hoặc nhà cung cấp không hỗ trợ)» ở MỌI hàng khai không có (R-09-04-26 / F-09-04 M6) | Rút gọn «Không có» ở từng hàng + MỘT dòng chú đầu hộp giải thích «chưa xác nhận hoặc nhà cung cấp không hỗ trợ»: hộp bớt lặp (M-Invoice 8 hàng, SIMULATOR 5 hàng). Kèm: hàng khai không có nhưng BE có mô tả riêng («Không nhận (chỉ VND)», «Không có lệnh chỉ đọc đã biết», «Không trả») hiện mô tả thay câu chung ⇒ thêm thông tin, đổi chữ SRS |
| UI-09-04-18 | [dev chốt UI 2026-12-15] Gom 5 nhóm là ánh xạ mã → nhóm ở FE (không đổi BE / hợp đồng); mã lạ rơi nhóm «Khác» | BE trả thêm trường nhóm: đúng chỗ khi thêm khả năng mới nhưng đổi hợp đồng API + DTO |
| UI-09-04-19 | [dev chốt UI 2026-12-15] Bỏ số thứ tự «(1)», «(3a)» khỏi nhãn (dev chọn ở hình bố cục; cũng khớp luật «không hiện mã kỹ thuật») — SRS vẫn gọi «20 mục» (3a–3c tính một) | Giữ số: đối chiếu với tài liệu nguồn dễ hơn nhưng nhãn thành mã kỹ thuật trên màn |

## 7. Tự kiểm
- Từng dòng mục 0b: #1–#11 đạt (#9: thăm dò `--probe-form` đã chạy ở hộp thật — xem mục 9, vòng thật-1).
- Vừa 1366×768: ô bắt buộc ① + Tên đăng nhập + Khoá nằm trong khung đầu; cần cuộn nhẹ cho các khoá riêng cuối và nhóm ③ (ca Sửa FAST có dải khoá).
- Ví dụ doc-v3 mục 2 tồn tại (`ls` đủ 6). Luật đối chiếu: U-ux-global «Giải thích một ô», L/E: F1–F5, E6 (lưới, nhịp), E7, T4 (bố cục chốt lúc mở), C30 (nhóm có tiêu đề + icon), UL11 (đã duyệt), UL22 (miễn trừ).
- Máy canh: `fe-layout-lint` — sample: chỉ UL11 (đã duyệt); UL33 là của `sample/e-invoice-list` (phiên khác); `check:ui-rules` · `check:i18n` · `check:module-parity` xanh; `ngc --noEmit` thoát 0.
- **M5/M6 (bản mẫu, 2026-12-15):** từng dòng mục 0b #12–#15 đạt. Vừa 1366×768: thấy nhóm ① + ② + đầu ③ trong khung đầu, phần còn lại cuộn TRONG hộp (không cuộn trang; `cuộn ngang 0`, `chữ bị cắt 0`); 1920×1080 thấy ~19 hàng. Nhãn dài nhất không xuống dòng với `labelWidth="232px"`. Sáu ca đã chụp (mục 9): `minv`, `fast`, `viet`, `vend` (cuộn tới cuối: nhóm ④ ⑤ và khoá cấu hình dài nhất vẫn một dòng ở 1366), `sim` (22 hàng cùng một câu), `none` (trạng thái rỗng); console 0 lỗi, mạng 0 lỗi.
- Máy canh (M5/M6): `fe-layout-lint` 0 lỗi (22 tệp; chỉ UL11 cũ của hộp cấu hình, đã duyệt); `check:ui-rules` · `check:controls` · `check:cells` · `check:architecture` · `check:module-parity` · `check:i18n` xanh; `ngc --noEmit` thoát 0; test node einvoice (util · wiring · lot5-ui-ux · e-invoice-dialogs-wiring) 83/83. Hàm gom nhóm khi đó CHƯA có test riêng — đã thêm khi dựng hộp thật (mục dưới).
- **M5/M6 (hộp thật, 2026-12-15):** `ngc --noEmit` + `tsc --noEmit` thoát 0; `check:i18n` (build gói + kiểm) · `check:architecture` · `check:module-parity` · `check:cells` · `check:controls` · `check:ui-rules` · `check:history` · `check:doc-v3` · `check:dependent` · `check:export` xanh; `screens-check` RESULT PASS (M5 khai 5 nhóm có tiêu đề); test node `einvoice-provider-util` + `einvoice-provider-wiring` 46/46 (thêm 3 ca gom nhóm: 22 mã vào đủ 5 nhóm đúng thứ tự khai · mã lạ ⇒ «Khác» cuối, nhóm rỗng bị bỏ, bộ rỗng / `null` ⇒ mảng rỗng · «không có» chữ mờ, không lộ bằng chứng, nhãn không số; và 1 ca nối dây hộp: MỘT `ct-info`, một cặp mỗi hàng, `g-empty-state`, chỉ nút «Đóng», `dialog-xl`, khoá i18n). Thử đột biến trên bản sao (bỏ mã 20 khỏi nhóm ① · bỏ nhóm «Khác» · bỏ chữ mờ): mỗi lần đúng một ca đỏ. Chụp `ui-snap` trên màn thật (mục 9): console 0 lỗi, mạng 0 lỗi, chữ bị cắt 0, cuộn ngang 0.

## 7b. Bản mẫu (module sample) — ĐÃ CHUYỂN và XOÁ (2026-12-15)
- Dev «chốt UI, dựng hộp thật đi» (2026-12-15). `parts/einvoice-provider-credentials.component.{ts,html}` đã chuyển sang `features/main/einvoice-provider/form/`; khối nhóm ① ③ đã vào `einvoice-provider-form.component.html`; trang mẫu, hộp mẫu, `*.sample-data.ts` và dòng route `einvoice-provider-form` ở `sample.routes.ts` đã xoá; khối `sample` trong `i18n` đã xoá.
- Mô tả bản mẫu (tra cứu lịch sử vòng mẫu-2): 10 ca `?state=` (`add` · `fast` · `edit` · `used` · `clear` · `sim` · `view` · `error` · `load` · `fail`), ảnh đã xoá 2026-12-16.

## 7c. Bản mẫu M5/M6 (module sample) — ĐÃ CHUYỂN và XOÁ (2026-12-15)
- Dev «chốt UI, dựng hộp khả năng thật đi» (2026-12-15). `parts/capability-groups.ts` (gom nhóm) đã chuyển vào `einvoice-provider.util.ts` (`CAPABILITY_GROUPS` + `capabilityOptions`); phần hiển thị (`ct-info` hoặc `g-empty-state`) gộp thẳng vào hộp `capability/` (không giữ part riêng vì chỉ một nơi dùng); trang mẫu, hộp mẫu, `*.sample-data.ts`, dòng route ở `sample.routes.ts` và khối `sample` trong `i18n` đã xoá. Mô tả dưới đây để tra cứu lịch sử vòng mẫu-3.
- Đường dẫn (đã xoá): `FE/src/app/features/sample/einvoice-provider-capability/` — `*.sample.component` (trang «Cấu hình hoá đơn điện tử» chỉ giữ thẻ «Bộ chuyển đổi đã cài» làm nền, cột như trang thật; nút «Xem khả năng» mở hộp), `*.dialog.sample.component` (hộp), `*.sample-data.ts` (22 hàng chép từ BE cho MINVOICE · FAST · VIETTEL; SIMULATOR; một bộ không khai gì), `parts/capability-groups.ts` (gom nhóm, thuần) + `parts/capability-groups.part.component.{ts,html}` (hiển thị thuần; CHUYỂN NGUYÊN sang hộp thật khi chốt). Route: `/manage/<vai trò>/sample/einvoice-provider-capability?state=<ca>`; một dòng ở `sample.routes.ts`; khoá i18n `sample.*` + `capGroup.*` + `capabilityEmpty` ở `einvoice-provider/i18n/{vi,en}.json`.
- 6 ca `?state=`: `minv` (M-Invoice) · `fast` · `viet` (Viettel, chữ dài nhất) · `vend` (Viettel, hộp cuộn tới cuối — chỉ để soi nhóm dưới) · `sim` (22 hàng cùng một câu) · `none` (bộ không khai khả năng nào). Thanh dev ở chân trang: huy hiệu «Bản mẫu giao diện», menu chọn ca, «Đặt lại ca».
- Bảng SRS ↔ bản mẫu ↔ màn thật:
| SRS (F-09-04) | Bản mẫu | Màn thật hiện có |
|---|---|---|
| M5/M6 hộp bảng khả năng, 20 mục, mục «không có» chữ mờ | 5 nhóm · 22 dòng · «không có» chữ mờ | bảng `g-table-bordered` hai cột «Khả năng / Khai báo», nhãn «(mã) tên» |
| Tiêu đề «Khả năng của {nhà cung cấp}», chân hộp «Đóng» | giữ nguyên | giữ nguyên |

## 8. VIỆC ÁP DỤNG — ĐÃ ÁP 2026-12-15 (GIỮ route / API / tên trường / quyền)
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| (i) `FE/.../einvoice-provider/form/einvoice-provider-form.component.html` | thay bằng khối ①②③ của HTML hộp mẫu | sao khối; giữ `[jumpToInvalid]`, `[hideSaveNew]`, `[attr.inert]`, dải `topNote` | giữ `SAVENEW-NA` và các chú thích cũ |
| (i) `form/einvoice-provider-credentials.component.{ts,html}` | `git mv` từ `features/sample/einvoice-provider-form/parts/` | màn thật dựng `rows: CredentialRow[]` từ `fields`, `detail`, `cleared`, `controlOptions`; `clear` nối `toggleClear` | `ControlOptions` của ô trong bảng phải có `label: ''` |
| (i) `form/einvoice-provider-form.component.ts` | thêm getter `rows`; bỏ `secretStatus`, `secretKeepable`, `secretClearable` (thay bằng `status` / `canClear` trong dòng); `lockIcon(control)` | dùng hàm có sẵn `storedValuesCount`, `canClearSecret`, `lockedControls` | không đổi payload / ý định gửi |
| (i) `form/…component.html` `[loading]` | `state === 'loading'` thay `state !== 'ready'`; nạp hỏng ẩn nút Lưu | xem phát hiện F-2 | — |
| (i) Hiệu lực từ khi Thêm | gán dạng ISO («yyyy-MM-ddTHH:mm:ss») vào ô; GIỮ dạng gửi lên như hiện nay | xem phát hiện F-1 | `einvoice-provider-util.test.mjs` đang khẳng định dạng của `nowMinute` |
| (ii) `i18n/{vi,en}.json` | xoá khối `sample`; sửa `usedNote` (UI-09-04-16) | — | `check:i18n` |
| (ii) `screens.yaml` M2, F-09-04 mục M2 + UI-09-04-13…16, `ui-debt.md`, `_session` | đổi tên nhóm, thêm bốn điểm, đóng nợ M2 | `/spec-update` | `screens-check` |
| (ii) `FE/scripts/tests/einvoice-provider-wiring.test.mjs` | thêm khẳng định nhóm ②, `lockIcon`, `[loading]` | — | — |

### 8b. M5/M6 — việc áp dụng — ĐÃ ÁP 2026-12-15 (GIỮ route / API / tên trường / quyền; không đổi chữ ký `dialog.open`)
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| (i) `FE/.../einvoice-provider/capability/einvoice-provider-capability.component.{ts,html}` | thay `<table>` tay bằng `<ct-info layout="table" bordered columns=1 labelWidth=232px>` (hoặc `g-empty-state` khi rỗng); `rows` ⇒ `options` dựng ở constructor | gộp phần hiển thị của part vào hộp (một nơi dùng, không giữ part riêng); `autoFocus: false`, `panelClass: 'dialog-xl'` giữ nguyên ở trang | hộp thật nhận `adapter` từ trang |
| (i) `einvoice-provider.util.ts` | `capabilityRows` ⇒ `capabilityOptions` + `CAPABILITY_GROUPS` (hàm gom đã viết ở mẫu; nhận `adapter` hoặc `null`) | `capabilityText` giữ cho bảng «Bộ chuyển đổi đã cài»; `import type { CtInfoOption }` (kiểu, bị xoá khi biên dịch ⇒ util vẫn thuần) | test util đổi sang `capabilityOptions` |
| (ii) `i18n/{vi,en}.json` | xoá `sample`, `capabilityName`, `capabilityValue`; giữ `capGroup.*`, `capabilityEmpty` | `i18n:build` + `check:i18n` | — |
| (ii) `screens.yaml` M5, F-09-04 mục M6 + UI-09-04-9 / -17…19, `ui-debt.md`, `_session` | nhóm + nhãn không số | sửa tay, chốt bằng `screens-check` | — |
| (ii) `FE/scripts/tests/einvoice-provider-util.test.mjs` · `einvoice-provider-wiring.test.mjs` | 3 ca gom nhóm + 1 ca nối dây hộp (mục 7) | thử đột biến trên bản sao | — |
| (iii) xoá `features/sample/einvoice-provider-capability/` + dòng route ở `sample.routes.ts` | theo luật mô-đun mẫu | — | — |

**Phát hiện ngoài phạm vi bản mẫu (lỗi ở hộp THẬT cũ — ĐÃ SỬA khi chuyển):**
- **F-1 «Hiệu lực từ» để trống ở hộp Thêm — ĐÃ SỬA bằng `toPickerMoment` (ảnh hộp thật sau khi sửa hiện «15/12/2026 16:56:00»; ảnh đã xoá 2026-12-16)** dù UI-09-04-6 ghi điền sẵn giờ hiện tại (ảnh hộp thật trước khi sửa; đã xoá). Nghi: `nowMinute()` trả «yyyy-MM-dd HH:mm:ss» (dấu cách) và ô ngày giờ của lõi chỉ đọc chuỗi ISO có «T»; bản mẫu đổi sang «T» thì hiện đúng. Chưa kiểm giá trị trong form khi lưu (ô trống có thể vẫn mang chuỗi).
- **F-2 Nạp hỏng — ĐÃ SỬA (`[readonly]="state === 'failed'" [loading]="state === 'loading'"`):** `[loading]="state !== 'ready'"` ở chân hộp phủ vòng quay lên khung lỗi, làm mờ nút «Thử lại» (ảnh bản mẫu ca `fail` trước khi sửa; ảnh đã xoá 2026-12-16).

## 9. Vòng duyệt
| Vòng | Ngày | Ảnh `ui-snap` (đã xoá 2026-12-16) | Dev nhận xét → dòng 0b | Loại | Kết quả |
|---|---|---|---|---|---|
| mẫu-1 | 2026-12-15 | hai hình bố cục chữ (không ảnh) | dev chọn «Bảng tài khoản và khoá», cho chụp → #4 | bố cục | bản mẫu đã vẽ |
| mẫu-2 | 2026-12-15 | ba lượt chụp bản mẫu | dev xem bản mẫu: «chốt UI, dựng hộp thật đi» → #11 | bố cục | chốt — dựng hộp thật |
| thật-1 | 2026-12-15 | Thêm 1366 + 1920 · Sửa SIMULATOR · `--probe-form` XANH · Thêm MINVOICE · Thêm FAST | tự soi hộp thật so bản mẫu: cùng bố cục, «Hiệu lực từ» hiện giá trị, hộp Thêm không «Chưa đặt» từng dòng | — | dev đã xem, đóng nợ giao diện 2026-12-15 (decisions #46) |
| mẫu-3 | 2026-12-15 | thử 2 cặp mỗi hàng (bỏ) · M-Invoice 1 cặp mỗi hàng, 1366 + 1920 · Viettel cuộn tới cuối (2 lượt) · FAST · SIMULATOR · chưa khai khả năng | dev chọn «Nhóm theo việc», cho chụp, «tự review test đi để đóng» → #12–#15; tự soi: đổi 2 cặp → 1 cặp mỗi hàng, `labelWidth` 250 → 232px | bố cục | bản mẫu đã vẽ |
| mẫu-4 | 2026-12-15 | — (dev xem bản mẫu) | dev xem bản mẫu và báo cáo hai điểm lệch luật + UI-09-04-17…19: «chốt UI, dựng hộp khả năng thật đi» → #16 | bố cục | chốt — dựng hộp thật |
| thật-2 | 2026-12-15 | MINVOICE 1366 + 1920, cuộn tới cuối · VIETTEL 1366, cuộn tới cuối | tự soi hộp thật so bản mẫu: cùng bố cục; nhóm ④ ⑤ thấy khi cuộn; khoá cấu hình dài nhất vẫn một dòng ở 1366; console 0 · mạng 0 · chữ cắt 0 · cuộn ngang 0 | — | dev đã xem, đóng nợ giao diện 2026-12-15 (decisions #46) |
