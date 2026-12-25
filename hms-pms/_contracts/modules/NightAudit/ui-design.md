# UI/UX — NightAudit · M1 «Đóng ngày» (bản thiết kế cho màn PHỨC TẠP)

> **Trạng thái:** ĐÃ ÁP vào màn thật 2026-12-12: áp bản mẫu theo «Tiếp tục» của dev (NightAudit decisions #40); chờ dev xem màn thật. Trang mẫu đã xoá; mục 2 và 7b bên dưới là hồ sơ thiết kế. Bản 1 của `pt-ui` 2026-12-12 — AI toàn quyền thiết kế ban đầu TRONG luật lõi `ux/kinds` + `ux-global`, lệch ⇒ mục 3 (dev 2026-12-03); dev chốt trên BẢN MẪU `features/sample/night-audit-close-preview` (mục 7b — dev 2026-12-06), không duyệt bản chữ này riêng. Nguồn: `_architecture/features/F-11-02-dong-ngay.md` (mục «Giao diện», R-11-02-6/7/8/9/15/16/23/27/54/55, UI-11-02-1…9), `screens.yaml` (NightAuditCloseBoard), `ui-debt.md` (UD-1, UD-2, UD-8, UD-12), mã màn thật `FE/src/app/features/main/night-audit/close/**`, luật `_bmad/custom/fe/ux/**`, ví dụ `src/Core/FE/platform/doc-v3/examples`. Nhìn ảnh: CÓ — ảnh màn thật `.local/ui-ops/folio-that/na-1-dong-ngay.jpg` + `na-3-dong-vuong.jpg` (1366×768, điều phối chụp), ảnh doc-v3 tự chụp `.local/ui-snap/na-doc-cards` + `na-doc-data`, và ảnh bản mẫu ở mục 7b. Phạm vi: CHỈ màn M1 (hộp xác nhận M2 `close/night-audit-close-confirm.*` GIỮ NGUYÊN, không vẽ lại; nút «Đóng ngày» của bản mẫu chỉ mô phỏng).

## 0. Vì sao màn này đi qua thiết kế
| Màn | Loại (nghiệp vụ — thiết kế ngay · danh mục — trả nợ / `--ui-ngay`) | Tiêu chí PHỨC TẠP đạt | Số đo |
|---|---|---|---|
| M1 Đóng ngày (`NightAuditCloseBoard`, trang) | Nghiệp vụ — thiết kế ngay (màn lễ tân / thu ngân dùng MỖI CUỐI NGÀY, ra quyết định «đóng được hay chưa») | dev yêu cầu (2026-12-12) · ≥ 2 thẻ (tab) · bảng có lọc + phân trang + hàng nhóm · nhiều trạng thái (đang chạy / giữ dữ liệu / lỗi / chưa có ngày) · ô phụ thuộc quyền (nút tính tiền phòng) | 6 khối · 2 tab · 2 ô lọc · 4 nút đầu trang · 11 ca mẫu |

## 0b. Yêu cầu UI của dev (tích luỹ) — BẮT BUỘC
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | «Giờ ta làm giao diện màn chốt ngày nhỉ nhìn nó chỉ đang dạng cơ bản» — màn phải trông ĐƯỢC thiết kế, không còn dạng bảng xếp chồng cơ bản | dev, 2026-12-12 (phiên điều phối, mở đợt thiết kế M1) | đạt trên bản mẫu (dev chưa xem — chờ vòng mẫu-1) |
| 2 | Người dùng cuối là lễ tân / thu ngân: càng đơn giản càng tốt (dev nói nhiều lần trong dự án) — mỗi lúc nhìn ra NGAY «còn vướng gì, bấm gì tiếp» | dev, nhiều lần (bộ nhớ dự án «giải pháp đơn giản, dùng cái sẵn có») | đạt (dải có dòng «Việc tiếp theo», vướng lên trước, kết quả kiểm gọn ở tab sau) |
| 3 | Danh sách trong khung: cuộn TRONG khung, thanh lọc đứng yên, cột tác vụ ghim, ô thông điệp đủ rộng (không rớt nhiều dòng) | dev (bộ nhớ «danh sách cuộn trong khung, cột cố định, ô tên đủ rộng») | đạt (thông điệp ~470px ở 1366 thay vì ~140px; đầu bảng + cột Tác vụ dính; lệch luật lõi `analytics-dashboard` ghi ở mục 3 DV-2) |
| 4 | Bảng trong hộp là bảng gọn có viền (`g-simple-table dense`), không vạch thừa, không ô số to | dev (bộ nhớ «danh sách trong hộp dùng bảng gọn có viền», «chi tiết gọn không vạch thừa») | đạt |
| 5 | Dùng control / lớp / token / dữ liệu CÓ SẴN của lõi, không vẽ chức năng phức tạp; thiếu thì «đề xuất nâng lên lõi» | dev (bộ nhớ «giải pháp đơn giản», «thiết kế UI: bố cục khối theo canvas») | đạt (mục 5b; bảng nhóm dùng `cellSpan` + `rowTone` có sẵn) |
| 6 | Bản mẫu bám SRS + màn thật, KHÔNG sáng tác tính năng; hình thức Material | dev (bộ nhớ «bản mẫu UI bám SRS + màn thật không sáng tác») | đạt (bảng SRS ↔ mẫu ↔ thật ở mục 2; chữ mới duy nhất = dòng «Việc tiếp theo», ghi DV-5) |
| 7 | Không cột / ô lọc «Khách sạn» (một vai trò = một khách sạn) | dev (bộ nhớ «một vai trò một khách sạn không lọc khách sạn») | đạt |
| 8 | Nạp không nháy: lần đầu khung xương, lần sau giữ bố cục + dữ liệu cũ + vạch tiến trình | dev (bộ nhớ «form gọi API không nháy», «hiện ngay từ cache rồi cập nhật») | đạt (ca `loading`, `refreshing`) |
| 9 | Validate chỉ dùng lõi, không tự viết luồng lỗi / tự focus khi mở | dev (bộ nhớ «validate chỉ dùng lõi») | đạt (màn không có ô nhập; chỉ hai ô chọn lọc; không focus khi mở) |
| 10 | Trạng thái và nhãn tiếng Việt như màn thật (Chặn, Cảnh báo…), ngày dd/MM/yyyy | dev (bộ nhớ «trạng thái hiện tiếng Anh» chỉ cho đơn phòng — màn này giữ nhãn mức của màn thật) | đạt |
| 11 | Một thao tác phụ hiện thẳng, không menu «⋮» chỉ có một mục | dev (bộ nhớ «một thao tác hiện thẳng, ít lựa chọn dùng radio») | đạt trên bản mẫu (Nhật ký đóng ngày hiện thẳng; màn thật còn để trong ⋮) |
| 12 | dev 2026-12-24 chốt review UX (cụm D, FE, không đổi nghiệp vụ — Đóng ngày vẫn CHẶN cứng khi còn ca mở): S5a nút chính các hộp xác nhận không khoá theo form (lõi tô đỏ + nhảy tới ô); S5b ô «Từ / Đến ngày» và «Ngày mới» tự báo lỗi theo ô, «Chạy rà soát» không khoá theo khoảng ngày; S10 × / «Huỷ» sau khi đã gõ hỏi «Bỏ thay đổi chưa lưu?»; S9 số trong câu kiểu Việt («1.234»); S1 bỏ mã NA-nn / «ms» / «UTC+7» khỏi chữ trên màn (mã chỉ còn ở tooltip biểu tượng «Cần hỗ trợ kỹ thuật»); D2 Đóng ngày thành công thì đóng cả hộp M1 và về trang «Ngày hệ thống» | dev 2026-12-24 (decisions #52) | đã áp trên mã + test nối dây; CHƯA chụp màn thật |

## 0c. Nguồn đã nhìn
- Ví dụ doc-v3 đã đọc mã: `cards/cards-status-band` · `cards/cards-stat-tile` · `cards/cards-stat-alert` · `ct-info/ct-info-layouts` · `tabs/tabs-gtabs-badge` · `table/simple-table-fill` · `table/simple-table-cell-span` · `table/simple-table-sticky` · `toolbar/g-header-actions` · `cards/cards-note` · `golden/golden-list` (trạng thái rỗng / lỗi).
- Ảnh đã nhìn: doc-v3 `/doc-v3/cards` + `/doc-v3/data` (`E:\CongViec\Hotel Management System\hms-pms\.local\ui-snap\na-doc-cards`, `…\na-doc-data`, 1366); màn thật `.local/ui-ops/folio-that/na-1-dong-ngay.jpg` (đầu trang) + `na-3-dong-vuong.jpg` (thẻ Vướng); mọi ca bản mẫu (mục 7b).
- Mẫu cùng cách làm trong dự án: `features/sample/shift-close-preview/`, `features/sample/folio-adjust-preview/` (`parts/` thuần Input / Output, thanh chọn ca, route chỉ dev).

## 1. Người dùng và việc chính
- Actor: lễ tân / thu ngân (quyền `NightAudit/CloseDay`); đôi khi quản lý khách sạn xem trước. Việc chính: cuối ngày kinh doanh, nhìn ra **còn vướng gì chặn đóng ngày → mở chỗ sửa / tính tiền phòng → kiểm tra lại → đóng ngày** (SRS F-11-02). Tần suất: 1 lần mỗi ngày, nhưng mỗi lần có thể lặp «sửa → kiểm lại» nhiều vòng. Lỗi hay gặp: bỏ sót vướng Chặn; không biết bấm gì tiếp; hàng chục vướng cùng loại (14 khách chưa đến, 12 kiểm chưa đăng ký) lặp từng phòng-đơn làm bảng dài, vướng cần làm bị đẩy xuống dưới 23 dòng kiểm đạt.
- Quan sát của điều phối trên màn thật 1366 (gợi ý, đã đối chiếu ảnh): hai ô lọc xếp dọc kéo hết bề ngang; cột Thông điệp ~140px nên rớt 4–6 dòng; thẻ Kết quả kiểm 23 dòng chiếm gần hết màn đầu; năm ô số cùng cỡ cùng tông, dải đỏ không nói «làm gì tiếp»; vướng cùng loại lặp từng phòng-đơn.

## 1b. Bối cảnh và chuẩn ngành
- Phần mềm quản lý khách sạn (PMS), màn «Đóng ngày» = bước kiểm trước khi chốt ngày kinh doanh; màn LỄ TÂN / THU NGÂN đứng quầy, 1366×768 là chuẩn, bấm chuột, nhìn nhanh (từ `MODULES.md` MOD-11 / SRS F-11-02).
- Mẫu thiết kế của phần mềm CÙNG LOẠI cho màn tương tự `[AI-PROPOSED]`:
| Mẫu thiết kế thường gặp | Vì sao dễ dùng | Áp dụng được ở khung này? | Cách áp dụng / vì sao không |
|---|---|---|---|
| «Danh sách việc tồn đọng» đặt trước, kết quả đạt thu gọn | Người dùng chỉ cần thấy cái PHẢI làm | Có | Tab «Vướng» đứng đầu và mở sẵn; «Kết quả kiểm» là tab sau (DV-1) |
| Tiêu đề trạng thái kèm bước tiếp theo («Còn n lỗi — sửa rồi kiểm lại») | Giảm câu hỏi «giờ làm gì» | Có | Dải trạng thái thêm một dòng phụ (DV-5) |
| Gom lỗi cùng loại thành nhóm thu / mở | Hàng chục lỗi lặp thành một dòng đọc được | Có | Hàng nhóm của `g-simple-table` bằng `cellSpan` + `rowTone` (DV-3; đề xuất lên lõi ở 5b) |
| Chỉ MỘT mảng màu lớn; số nhấn chỉ ở mục đang chặn | Mắt dừng đúng chỗ | Có (luật `analytics-dashboard`) | Dải là mảng màu; chỉ ô «Chặn» > 0 có viền nhấn |
| Nút chính bị khoá kèm lý do khi chưa đủ điều kiện | Không bấm hụt | Có (đã có ở màn thật) | Giữ `tooltip` lý do trên nút «Đóng ngày» |

## 2. Thiết kế từng màn
### 2.1 M1 — Màn Đóng ngày (trang kiểu `analytics-dashboard` mượn khuôn — SRS UI-11-02-1; KHÔNG modal)
**Sơ đồ KHỐI (bố cục trước, control sau):**
| Khối | Vị trí (cột / hàng · tỉ lệ cột) | Nội dung chính | Luôn thấy ở 1366×768? | Trạng thái của khối | Ví dụ doc-v3 dựng khối |
|---|---|---|---|---|---|
| Đầu trang `g-header` | Hàng 0 · cả bề ngang | Tiêu đề «Đóng ngày · [khách sạn]»; nút: **Kiểm tra lại** (viền) · **Nhật ký đóng ngày** | Có | «Đóng ngày» khoá + chú thích lý do (đang chạy / chưa có kết quả / còn Chặn / chưa có ngày); «Kiểm tra lại» quay vòng khi đang chạy, khoá khi chưa có ngày | `toolbar/g-header-actions` |
| ① Hàng ngày | Hàng 1 · 3 cột đều | Ngày hệ thống · Ngày thật hôm nay · Ngày sau khi đóng (`ct-info` ngang, chỉ đọc) | Có | Đang chạy lần đầu / chưa có ngày: «—» | `ct-info/ct-info-layouts` |
| ② Dải trạng thái (dev 2026-12-12: đóng được ⇒ KHỐI LỚN mang nút «Đóng ngày [D]») | Hàng 2 · cả bề ngang (mảng màu DUY NHẤT) | Tiêu đề theo SRS (đỏ «Không thể đóng ngày [D]: còn [N] vướng mức Chặn.» · vàng «Có [n] cảnh báo, đóng được sau khi xác nhận» · xanh «Sẵn sàng đóng ngày [D]») + dòng phụ **«Việc tiếp theo: …»** + bên phải «Tổng [N] vướng · [T] ms» | Có | Lần đầu: dải trung tính «Đang chạy các kiểm (tối đa vài chục giây)…» CÙNG chiều cao 2 dòng (không nhảy); chưa có ngày: ẩn dải | `cards/cards-status-band` |
| ③ Hàng 5 ô số | Hàng 3 · 5 cột đều | Kiểm đã chạy · Chặn · Cảnh báo cần lý do · Cảnh báo · Cảnh báo cao (kèm «vướng»); ô «Chặn» > 0 có viền nhấn đỏ + số đỏ, các ô khác trung tính | Có | KHÔNG skeleton: luôn đủ 5 ô, số «0» mờ khi đang chạy; mờ nhẹ khi tải lại | `cards/cards-stat-tile`, `cards/cards-stat-alert` |
| ④ Thẻ làm việc | Hàng 4 · cả bề ngang, LẤP phần còn lại của khung nhìn (trang không cuộn) | Đầu thẻ = `g-tabs` chỉ-đầu-tab **Vướng [số vướng]** \| **Kết quả kiểm [số kiểm]** + (chỉ tab Vướng, khi có vướng) hàng lọc MỘT hàng cỡ sm: Module · Mức · Xóa lọc; thân = bảng cuộn TRONG khung (đầu bảng + cột Tác vụ đứng yên); chân = phân trang 50 / 100 khi tổng > 50 | Có (≈ 6 dòng ở 1366×768; còn lại cuộn trong khung) | Lần đầu: khung xương 8 dòng; tải lại: vạch tiến trình ở đỉnh thẻ + giữ dữ liệu; lỗi: thay cả thẻ bằng thẻ lỗi + Thử lại; sạch: «Mọi kiểm đều đạt, không có vướng» (thẻ gọn); lọc không khớp: «Không có vướng nào khớp bộ lọc» + Xóa lọc | `tabs/tabs-gtabs-badge`, `table/simple-table-fill`, `table/simple-table-sticky`, `table/simple-table-cell-span` |
| ⑤ Thẻ lỗi / ghi chú | Thay ②③④ | Lỗi tải: `g-error-state` «Không chạy được các kiểm trước khi đóng ngày» + Thử lại · Chưa có ngày hệ thống: `g-note--warn` «Khách sạn chưa có ngày hệ thống» (ẩn ① ② ③ ④, khoá cả hai nút) | Có | — | `cards/cards-note`, `golden/golden-list` |

**Bảng Vướng (trong ④):** dòng đầu nhóm = [mũi tên thu / mở] + nhãn Mức (pill) + **Mã vướng** + «mã kiểm · module» (chữ phụ) + «n vướng» (+ «ở trang này» khi nhóm bị cắt trang) + câu «Hiện n trong N vướng của NA-nn» và nút «Xem đầy đủ» khi kiểm có nhiều vướng hơn số dòng chi tiết; trải ba cột đầu bằng `cellSpan`, nền mờ (`rowTone: muted`). Dòng vướng (4 cột): **Thông điệp** (nhận phần dư, ~470px ở 1366, xuống dòng) · **Nhóm** (170px) · **Người thực hiện** (170px; chữ phụ = thời điểm ghi, trống ⇒ «Không xác định») · **Tác vụ** (180px, dính mép phải): «Mở chỗ sửa» · «Tính tiền phòng» (dòng THIEU_TIEN_PHONG, chỉ khi có quyền) · «Cần hỗ trợ kỹ thuật» (không có lối sửa — kèm giải thích khi rê). Thứ tự = thứ tự máy chủ (mức nặng → module → mã kiểm, R-11-02-27); nhóm = các dòng LIÊN TIẾP cùng mã vướng + mức, nên không đổi thứ tự, không đổi số dòng.
**Bảng Kết quả kiểm:** Mã kiểm · Module · Trạng thái (pill + icon) · Số vướng (số 0 mờ) · Thời gian (ms); đủ mọi kiểm kể cả đạt; không phân trang.

**Thứ tự mắt đọc = thứ tự Tab:** đầu trang (Kiểm tra lại → Đóng ngày → Tính tiền phòng → Nhật ký) → ① → ② → ④ (tab Vướng → Tab Kết quả kiểm → ô Module → ô Mức → Xóa lọc → nút thu / mở nhóm → Mở chỗ sửa theo từng dòng → phân trang). Không ô nào tự nhận focus khi mở màn (luật lõi).
**Ô bắt buộc trong khung đầu (không cuộn):** màn KHÔNG có ô nhập bắt buộc. Việc chính hiện ở khung đầu 1366×768: dải trạng thái + «Việc tiếp theo» + số Chặn + 6 dòng vướng đầu + nút Đóng ngày. **Khối dính:** đầu trang, ① ② ③ (trang không cuộn), hàng tab + lọc, đầu bảng, cột Tác vụ.

**Hình phác theo khối (phụ lục, 1366×768):**
```
 Đóng ngày · KS Mẫu 1         [Kiểm tra lại] [Đóng ngày] [Nhật ký đóng ngày]
 Ngày hệ thống 01/12/2026      Ngày thật hôm nay 11/12/2026 Ngày sau khi đóng 02/12/2026
 ┌ ĐỎ ─────────────────────────────────────────────────────────────────────────────────────────────────┐
 │ (⊘) Không thể đóng ngày 01/12/2026: còn 26 vướng mức Chặn.                           Tổng 28 vướng │
 │     Việc tiếp theo: mở chỗ sửa ở từng vướng Chặn, xử lý xong bấm Kiểm tra lại.                      │
 └──────────────────────────────────────────────────────────────────────────────────────────────────────┘
 [23 Kiểm đã chạy] [▌26 Chặn] [1 Cần lý do] [1 Cảnh báo] [0 Cảnh báo cao]
 ┌───────────────────────────────────────────────────────────────────────────────────────────────────────┐
 │ (!) Vướng ②⑧ │ Kết quả kiểm ㉓                                    [Module ▾] [Mức ▾] [⊘]            │
 ├───────────────────────────────────────────────────────────────────────────────────────────────────────┤
 │ Thông điệp (~470px)                          │ Nhóm            │ Người thực hiện  │                    │
 │ v [Chặn] Khách chưa đến · Đặt phòng  14 vướng                                                         │
 │ Phòng-đơn 2 của đơn BK-… chưa đến, …         │ Đơn BK-2026-001 │ Nguyễn Văn An    │ [Mở chỗ sửa]       │
 │ … (cuộn trong khung; đầu bảng + cột Tác vụ đứng yên)                                                  │
 └───────────────────────────────────────────────────────────────────────────────────────────────────────┘
```

**Ô trong từng khối** (màn chỉ đọc + 2 ô chọn lọc; dữ liệu theo `NightAuditClosePreviewDTO` / `NightAuditIssueDTO` / `NightAuditCheckRowDTO` thật):
| # | Khối | Ô | Control (tên thật) | Tham số | Nhãn VI | Gợi ý / ví dụ | Bắt buộc | Phụ thuộc | Nguồn |
|---|---|---|---|---|---|---|---|---|---|
| 1 | ① | Ngày hệ thống / đồng hồ / sau khi đóng | `ct-info` (layout inline, 3 cột) | `isTranslate:false`, `valueClass` | Ngày hệ thống · Ngày thật hôm nay · Ngày sau khi đóng | 01/12/2026 | — | — | F-11-02 M1, R-11-02-6 |
| 2 | ② | Dải trạng thái | `g-status-band` (`--ok / --warn / --error`, `__row--center`) | `closeBand()` (util thật) + `nextKey` | «Không thể đóng ngày [D]: còn [N] vướng mức Chặn.» … | — | — | `blockCount`, `canClose` | R-11-02-7 |
| 3 | ③ | 5 ô số | `g-stat-tiles` / `g-stat-tile` (`--error` chỉ ô Chặn > 0) | — | Kiểm đã chạy · Chặn (vướng) · Cảnh báo cần lý do (vướng) · Cảnh báo (vướng) · Cảnh báo cao (vướng) | 23 · 26 · 1 · 1 · 0 | — | — | R-11-02-8 |
| 4 | ④ | Thẻ | `g-tabs` `headerOnly` + badge | `badgeColor` warn khi còn Chặn | Vướng · Kết quả kiểm | — | — | `totalIssueCount`, `checkCount` | UI-11-02-2 (DV-1) |
| 5 | ④ | Lọc Module | `ct-select-for-storage` (`input-sm mb-0`) | `dataSource = moduleOptions(checks)` | Module | Tất cả | Không | chỉ tab Vướng, chỉ khi có vướng | R-11-02-23, UD-1 |
| 6 | ④ | Lọc Mức | `ct-select-for-storage` (`input-sm mb-0`) | `NIGHT_AUDIT_LEVELS` | Mức | Tất cả · Chặn · Cảnh báo cao · Cảnh báo cần lý do · Cảnh báo | Không | như trên | R-11-02-23 |
| 7 | ④ | Xóa lọc | `g-button` icon-only | `disabled` khi chưa lọc | Xóa lọc | — | — | — | R-11-02-23 |
| 8 | ④ | Bảng Vướng | `g-simple-table` `fillHeight dense fixed stickyHeader stickyEnd` | `column.fill` (Thông điệp), `cellSpan`, `rowTone` | Thông điệp · Nhóm · Người thực hiện · (Tác vụ) | — | — | — | R-11-02-27 |
| 9 | ④ | Phân trang | `mat-paginator.paginator-table` | 50 / 100 | — | 1 – 50 / 219 | — | tổng > 50 | R-11-02-27 |
| 10 | ④ | Bảng Kết quả kiểm | `g-simple-table` `dense fixed` | `mutedWhenZero`, `mono` | Điều kiện · Module · Trạng thái · Số vướng (tên đọc được, không hiện mã NA-nn / MOD-nn — review UX 24/12) | Khách chưa đến · Đặt phòng · Chặn · 14 | — | — | R-11-02-9 |

**Nút:** chính = «Đóng ngày [D]» (cỡ lớn TRONG khối trạng thái, chỉ khi đóng được — dev 2026-12-12; KHÔNG nguy hiểm; đang chạy kiểm thì khoá); phụ = «Kiểm tra lại» (viền, luôn hiện), «Nhật ký đóng ngày» (viền, hiện thẳng — dev: một thao tác hiện thẳng); trong bảng: «Mở chỗ sửa», «Xem đầy đủ» (nút icon cỡ sm + chú thích). Không phím tắt riêng; không Xuất / Lịch sử (UI-11-02-8).
**Chữ giao diện:** khoá có sẵn `night-audit.closeDay.*`, `night-audit.issue.*`, `night-audit.check.*`, `night-audit.tile.*`, `night-audit.filter.*`; khoá MỚI (đã THÊM vào `features/main/night-audit/i18n/{vi,en}.json`, không đổi / xoá khoá cũ): `closeDay.nextBlocked` · `closeDay.nextWarn` · `closeDay.nextReady` · `issue.chargeRooms` · `issue.collapse` · `issue.expand` · `issue.groupCount` · `issue.groupCountPage` · `issue.noMatch`. Chữ phụ của thanh dev (`NA_SAMPLE_BAR`) viết thẳng trong `*.sample-data.ts` (thanh không chuyển sang màn thật).
**Tiếp cận:** nhãn nút thu / mở nhóm có `aria-expanded` + `aria-label` theo mã vướng; vùng tải `aria-busy`; màu KHÔNG là kênh duy nhất (mức luôn có chữ + icon); tương phản bằng token lõi.

### 2.1b Bảng SRS ↔ bản mẫu ↔ màn thật (KHỚP · LỆCH-có-duyệt · LỆCH-chưa-duyệt · SRS-im-lặng)
| # | Khối / điều SRS | Trong bản mẫu | Trên màn thật hiện nay | Trạng thái |
|---|---|---|---|---|
| 1 | Đầu trang: tiêu đề + tên khách sạn; «Kiểm tra lại» (viền, luôn hiện), «Đóng ngày» (chính; khoá + chú thích) | Như SRS | Như SRS | KHỚP |
| 2 | Lối sang Nhật ký đóng ngày: «liên kết văn bản ở đầu trang theo quyền» (UI-11-02-8) | Nút viền hiện thẳng | Mục trong menu ⋮ (menu một mục, trái lời dev) | LỆCH-chưa-duyệt (mẫu gần SRS hơn màn thật; DV-6) |
| 3 | «Tính tiền phòng toàn khách sạn» | ĐÃ BỎ khỏi Đóng ngày (dev 2026-12-12) — chuyển về nút đầu trang màn Folio | — | dev 2026-12-12: module chuyên trách; dòng THIEU_TIEN_PHONG «Mở chỗ sửa» sang Folio của đơn |
| 4 | Hàng thông tin `ct-info` ngang (3 ngày) | Như SRS | Như SRS | KHỚP |
| 5 | Dải `g-status-band` 3 tông + «Tổng N vướng · T ms» | Như SRS + dòng phụ «Việc tiếp theo» | Chỉ tiêu đề + tổng | LỆCH-chưa-duyệt (DV-5, chữ ngoài SRS) |
| 6 | Hàng 5 ô số, ô 0 vẫn vẽ, không skeleton | Như SRS; ô «Chặn» > 0 có viền nhấn (luật `card-stat--alert`: chỉ 1–2 ô) | 5 ô cùng cỡ cùng tông | KHỚP (nhấn thêm đúng luật lõi) |
| 7 | Hàng lọc MỘT hàng, ô cỡ sm: Module · Mức · Xóa lọc; lọc chỉ cắt bảng Vướng, không chạy lại kiểm | MỘT hàng cỡ sm, nằm đầu thẻ cạnh tab, ẩn khi không có vướng | Hai ô xếp dọc kéo hết bề ngang (lệch SRS) | LỆCH-chưa-duyệt (DV-4 = UD-1); màn thật còn lỗi so với SRS |
| 8 | Hai thẻ `g-card--titled` xếp dọc, trang cuộn tự nhiên (UI-11-02-2, dev duyệt A-81) | Một thẻ hai tab, trang KHÔNG cuộn, cuộn trong khung | Hai thẻ xếp dọc, trang cuộn | LỆCH-chưa-duyệt (DV-1, DV-2) |
| 9 | Thẻ Kết quả kiểm: Mã kiểm · Module · Trạng thái (pill) · Số vướng · Thời gian; nhóm theo module (có Chặn trước), kiểm đạt vẫn hiện, không phân trang | Đủ cột, đủ 23 dòng (tab «Kết quả kiểm»), số 0 mờ | Như SRS | KHỚP (vị trí chuyển sang tab — DV-1) |
| 10 | Thẻ Vướng: Mức · Mã vướng (+ mã kiểm) · Thông điệp · Module · Nhóm · Số vướng · Người thực hiện (+ thời điểm) · tác vụ (UI-11-02-4, ≤ 8 cột) | Mức · Mã vướng · mã kiểm · Module · Số vướng chuyển lên DÒNG NHÓM; dòng còn Thông điệp · Nhóm · Người thực hiện (+ thời điểm) · Tác vụ. «Số vướng» của SRS không có ở DTO từng dòng ⇒ thay bằng số dòng của nhóm | 7 cột phẳng, Thông điệp ~140px | LỆCH-chưa-duyệt (DV-3) |
| 11 | Tác vụ: «Mở chỗ sửa» / «Cần hỗ trợ kỹ thuật» + lý do / «Tính tiền phòng» (THIEU_TIEN_PHONG) / «Xem đầy đủ» kèm «Hiện [200] trong [250] vướng của [NA-nn]» | Như SRS (câu «Hiện n trong N» + «Xem đầy đủ» đặt ở dòng nhóm) | Như SRS (đã có nợ UD-8, UD-12) | KHỚP |
| 12 | Thứ tự mặc định: mức nặng → module → mã kiểm | Giữ thứ tự máy chủ (nhóm = dòng liên tiếp) | Như SRS | KHỚP |
| 13 | Phân trang 50 dòng, chọn 50 / 100 | `mat-paginator`, chỉ hiện khi tổng > 50 | Như SRS | KHỚP |
| 14 | Lần đầu: khung xương + câu «Đang chạy các kiểm (tối đa [CF-31] giây)…» | Dải chờ cùng chiều cao + khung xương trong thẻ | Skeleton hai thẻ | KHỚP (câu «tối đa vài chục giây» — UD-4) |
| 15 | Tải lại: giữ dữ liệu cũ + vạch tiến trình | Vạch tiến trình ở đỉnh thẻ + ô số mờ nhẹ | Vạch tiến trình đầu trang | KHỚP |
| 16 | Lỗi tải: `g-error-state` + Thử lại | Như SRS (chữ như màn thật) | Như SRS | KHỚP |
| 17 | Không có vướng: «Mọi kiểm đều đạt, không có vướng» | Như SRS (thẻ gọn, ẩn hàng lọc) | Như SRS | KHỚP |
| 18 | Chưa có ngày hệ thống: `g-note`, ẩn hai thẻ, khoá cả hai nút | Như SRS (khoá «Kiểm tra lại» + «Đóng ngày») | Chưa khoá «Kiểm tra lại» | KHỚP với SRS; màn thật lệch SRS (sửa bằng `/vibe`, không cần dev duyệt) |
| 19 | Kiểm Lỗi / Quá hạn hiện thành dòng Chặn; đổi trang / lọc không tải lại bảng Kết quả kiểm | Dữ liệu giữ nguyên; lọc chỉ cắt trang Vướng | Như SRS | KHỚP |
| 20 | Hộp xác nhận M2 | KHÔNG vẽ lại; nút «Đóng ngày» chỉ mô phỏng | Giữ nguyên | KHỚP (ngoài phạm vi) |

## 3. Lệch luật lõi (`ux/kinds`, `ux-global`) và lệch SRS — CHỜ DEV DUYỆT
> Sáu điểm đã dựng theo đề xuất ở màn thật: điều phối hiểu «Tiếp tục» (2026-12-12, trả lời câu hỏi «chốt» bản mẫu) là đồng ý. Dev chê điểm nào khi xem màn thật thì sửa lại điểm đó.

| Điểm | Luật lõi / SRS (mã) | Khuôn mặc định | Đề xuất | Lý do | Ai đề xuất | Trạng thái |
|---|---|---|---|---|---|---|
| DV-1 Vướng và Kết quả kiểm thành HAI TAB (Vướng đứng đầu, có số vướng) | `ux/kinds/analytics-dashboard.md` dòng «≥ 2 báo cáo ⇒ mỗi báo cáo một card, KHÔNG tab»; SRS UI-11-02-2 (dev duyệt A-81: hai thẻ xếp dọc, không tab) | Hai thẻ xếp dọc, Kết quả kiểm trước, Vướng sau (như màn thật) | Một thẻ hai tab: Vướng (mở sẵn, badge đỏ khi còn Chặn) · Kết quả kiểm (badge số kiểm) | 23 dòng kiểm đạt đẩy việc cần làm ra khỏi màn đầu (ảnh `na-3-dong-vuong.jpg`); rủi ro «bỏ sót kiểm Lỗi» mà SRS nêu bị chặn vì kiểm Lỗi / Quá hạn vẫn thành dòng Chặn trong Vướng (SRS M1 «Trạng thái») và badge tab đỏ | AI (theo gợi ý điều phối) | áp 2026-12-12 |
| DV-2 Trang không cuộn: thẻ làm việc LẤP khung nhìn, cuộn TRONG khung (đầu bảng, hàng lọc, cột Tác vụ đứng yên) | `analytics-dashboard.md` «KHÔNG ép vừa khung nhìn: trang cuộn tự nhiên»; SRS M1 «trang cuộn tự nhiên» | Trang cuộn tự nhiên, bảng cao theo nội dung | `.fix-page--fill` + `.g-fill` + `g-simple-table fillHeight` | Lời dev «danh sách cuộn trong khung, thanh lọc đứng yên, cột tác vụ ghim» (mục 0b #3); 26 vướng làm trang dài ~2000px, mất dải trạng thái khi cuộn | AI (theo dev) | áp 2026-12-12 |
| DV-3 Bảng Vướng GOM theo mã vướng: dòng nhóm (Mức + Mã vướng + mã kiểm · Module + số vướng; thu / mở) và bỏ 3 cột Mức · Mã vướng · Module khỏi từng dòng | SRS UI-11-02-4 (dev duyệt A-81: ≤ 8 cột phẳng) | 7 cột phẳng như màn thật | Dòng nhóm + 4 cột (Thông điệp · Nhóm · Người thực hiện · Tác vụ) | Thông điệp rộng ~470px thay ~140px; 14 + 12 dòng lặp thành 2 nhóm đọc được; không mất thông tin (mức, mã, module ở dòng nhóm); «Số vướng» SRS không có ở DTO từng dòng | AI | áp 2026-12-12 |
| DV-4 Hàng lọc Module · Mức · Xóa lọc nằm trong đầu thẻ cạnh tab (một hàng, cỡ sm), ẩn khi không có vướng | SRS M1 «Hàng lọc … trên hai thẻ»; nợ UD-1 | Hàng lọc riêng trên hai thẻ | Trong đầu thẻ Vướng | Lọc chỉ thu hẹp bảng Vướng nên đặt cạnh bảng; tiết kiệm một hàng 56px ở 1366×768; sạch hết vướng thì không còn gì để lọc | AI | áp 2026-12-12 |
| DV-5 Dải trạng thái thêm DÒNG PHỤ «Việc tiếp theo: …» (3 câu theo tông đỏ / vàng / xanh) | SRS M1 (dải chỉ có tiêu đề + «Tổng N vướng · T ms»; chữ giao diện «là đề xuất của người viết») | Dải một dòng như màn thật | Thêm dòng phụ: đỏ «mở chỗ sửa ở từng vướng Chặn, xử lý xong bấm Kiểm tra lại» · vàng «bấm Đóng ngày và xác nhận các cảnh báo (nhập lý do nếu được hỏi)» · xanh «bấm Đóng ngày» | Dev: lễ tân / thu ngân càng đơn giản càng tốt; điều phối nêu «dải đỏ không nói phải làm gì tiếp». Chữ mới, KHÔNG thêm chức năng | AI | áp 2026-12-12 |
| DV-6 «Nhật ký đóng ngày» hiện thẳng thành nút viền (không menu ⋮ một mục) | SRS UI-11-02-8 (liên kết văn bản ở đầu trang theo quyền) | Mục trong menu ⋮ (như màn thật) | Nút viền hiện thẳng (gần chữ SRS hơn, đúng lời dev) | Menu một mục tốn một lần bấm mà không giúp gì; 4 nút vừa 1366 | AI (theo dev) | áp 2026-12-12 |

## 4. Ánh xạ cho `/analyst` (gợi ý — `screens-check` mới chốt)
- `NightAuditCloseBoard` giữ `kind: analytics-dashboard`. Sau khi dev duyệt DV-1…DV-6: (a) hai khối `readonly-table` thành MỘT khối `g-tabs` `headerOnly` + hai bảng; (b) bảng Vướng cần HÀNG NHÓM (`cellSpan` + thu / mở) — `readonly-table` chưa biểu diễn được ⇒ ghi `GAPS`, dựng bằng khối tuỳ biến `parts/` (đúng cách bản mẫu); (c) khối `status-band` thêm dòng phụ; (d) hàng lọc nằm trong đầu thẻ. `[AI-PROPOSED]` — chưa đụng `screens.yaml` trong đợt này.

## 5. CẦN CONTROL MỚI (nếu có)
Không có — mọi khối dựng bằng control / lớp lõi có sẵn (`g-header`, `ct-info`, `g-status-band`, `g-stat-tiles`, `g-tabs`, `g-simple-table`, `ct-select-for-storage`, `g-button`, `g-empty-state`, `g-error-state`, `g-skeleton`, `mat-paginator`).

### 5b. ĐỀ XUẤT NÂNG LÊN LÕI (không chặn màn này; điều phối ghi `_pending` nếu dev xác nhận)
| Tên đề xuất | Vì sao hay (người dùng được gì) | Mẫu ở phần mềm cùng loại | Phương án hôm nay (control / lớp có sẵn) | Module dùng lại được |
|---|---|---|---|---|
| `g-simple-table` có HÀNG NHÓM (`groupBy`, thu / mở, số dòng, hàng nhóm mờ, nhóm cắt trang ghi «ở trang này») | Gom dòng lặp thành nhóm đọc được, đỡ viết lại nút thu / mở + `cellSpan` ở từng màn | Bảng lỗi / vướng gom theo mã lỗi | `cellSpan` + `rowTone: muted` + nút `g-cell-btn` + hàm gom `na-issue-groups.ts` trong `parts/` | Rà soát dữ liệu F-11-06, Tồn kho, Báo cáo theo nhóm, Giao dịch folio theo ngày |
| `g-status-band` có vùng «Việc tiếp theo» (`__next`) dưới tiêu đề | Dải nói luôn «làm gì tiếp», chữ phụ cùng nhịp mọi màn | Banner trạng thái có hành động gợi ý | `g-stack--xs` + `g-text--sm g-text--muted` trong `__text` | Đóng ca, Mở lại ngày, Cổng đóng ca |
| Khuôn «thẻ làm việc» = `g-tabs headerOnly` + hàng lọc cùng đầu thẻ + thân lấp khung + khe tiến trình (lớp `.g-card--work` hoặc mẫu doc-v3) | Mọi màn «danh sách có tab + lọc» cùng nhịp, không mỗi màn tự viết scss `.ncw__head` | Thẻ có tab + thanh công cụ | `.tParentLoading` + `.g-table-progress-slot` + scss riêng `na-close-work.component.scss` (chỉ token lõi) | Đóng ngày, Mở lại ngày, Rà soát dữ liệu |

## 6. Điểm cần dev quyết (không chặn — đã áp mặc định; đưa vào vòng chốt trên bản mẫu)
| Mã | Đề xuất mặc định (ĐÃ ÁP trên bản mẫu) | Phương án khác (hệ quả) |
|---|---|---|
| UI-11-02-10 | Hai tab Vướng \| Kết quả kiểm (DV-1) | Giữ hai thẻ xếp dọc như SRS: không đổi luật, nhưng vướng nằm dưới 23 dòng kiểm |
| UI-11-02-11 | Bảng Vướng gom nhóm theo mã vướng, mở sẵn (DV-3) | Bảng phẳng 7 cột như màn thật: thông điệp ~140px, bảng dài gấp đôi |
| UI-11-02-12 | Trang lấp khung, cuộn trong khung (DV-2) | Trang cuộn tự nhiên theo `analytics-dashboard`: mất dải trạng thái khi cuộn xuống bảng |
| UI-11-02-13 | Dòng «Việc tiếp theo» dưới tiêu đề dải (DV-5) | Bỏ dòng phụ: dải gọn hơn nhưng người mới không biết làm gì tiếp |
| UI-11-02-14 | Hàng lọc nằm đầu thẻ cạnh tab, ẩn khi sạch vướng (DV-4) | Hàng lọc riêng trên thẻ như SRS: thêm 56px chiều cao |
| UI-11-02-15 | «Nhật ký đóng ngày» hiện thẳng (DV-6) | Giữ trong ⋮ như màn thật |
| UI-11-02-16 | Thẻ Vướng rỗng + chưa lọc ⇒ thẻ GỌN theo nội dung (không kéo hết khung) | Thẻ luôn lấp khung: thêm khoảng trắng lớn khi sạch |
| UI-11-02-17 | Ca `norole`: dòng THIEU_TIEN_PHONG hiện «Cần hỗ trợ kỹ thuật» khi không quyền Folio/PostRoomCharge (như màn thật, UD-12) | Hiện nút «Tính tiền phòng» khoá kèm lý do thiếu quyền (cần luật quyền riêng, ngoài SRS) |

## 7. Tự kiểm
- Từng dòng mục 0b: #1 đạt · #2 đạt · #3 đạt (kèm DV-2) · #4 đạt · #5 đạt · #6 đạt · #7 đạt · #8 đạt · #9 đạt · #10 đạt · #11 đạt — «đạt» = trên BẢN MẪU, đã xem ảnh; dev CHƯA xem bản mẫu (vòng mẫu-1 chưa diễn ra).
- Vừa 1366×768: không ô nhập bắt buộc; khung đầu (đầu trang + ngày + dải + ô số) cao ≈ 330px, phần còn lại ≈ 380px là thẻ làm việc (≈ 6 dòng vướng, thanh cuộn TRONG khung); trang không cuộn; không cuộn ngang (ui-snap «cuộn ngang 0»).
- Ví dụ doc-v3 của mọi khối tồn tại (đã `ls` các thư mục ở mục 0c): ok.
- Luật đã đối chiếu: `analytics-dashboard.md` (dải là mảng màu duy nhất · ô số không skeleton · `card-stat--alert` chỉ ô đếm > 0 một–hai ô · card lấp viewport — lệch ghi DV-1, DV-2), `list.md` L6 / UL18 (ô số không skeleton), `ux-global` U7 / U11 / U12 / U21 / U22, UL25 / UL35 (bản mẫu). Mọi chữ mới có khoá i18n vi + en. Không màu / cỡ cứng, không `!important` (`check-ui-rules` 0 vi phạm).
- Lệnh grep kiểm chỗ trống còn sót của khuôn (dấu mở tham số kiểu JS, ngoặc nhọn đôi, ngoặc toán học) trên tệp này = 0 dòng (lệnh + kết quả ở báo cáo bàn giao).

## 7b. Bản mẫu (module sample)
- Route: `/manage/<vai trò>/sample/night-audit-close-preview` (vd `/manage/QUAN_TRI-2038/sample/night-audit-close-preview?state=blocked`) — chỉ dev (`canMatch` `!environment.production`), không vào menu · thư mục `FE/src/app/features/sample/night-audit-close-preview/` (trang `night-audit-close-preview.sample.component.{ts,html}` · `night-audit-close.sample-data.ts` · `parts/`). MỘT dòng mới ở `features/sample/sample.routes.ts`; khoá i18n mới THÊM vào `features/main/night-audit/i18n/{vi,en}.json`.
- Khối `parts/` (Input / Output thuần — phần sẽ CHUYỂN sang `features/main/night-audit/parts/`): `na-close-summary` (ngày + dải + ô số) · `na-close-work` (thẻ tab + lọc + tiến trình + khung xương) · `na-issue-list` (+ `na-issue-groups.ts` hàm gom thuần) · `na-check-list` · `na-sample-bar` (thanh dev — KHÔNG chuyển). Bản mẫu nhập kiểu và hàm thuần từ module thật (`night-audit.model.ts`, `night-audit.util.ts`: `closeBand`, `closeLockReason`, `levelTone`, `resolveFixLink`, `moduleOptions`…) — không import ngược (UL35).
- Các ca `?state=` (11) + `?tab=checks`; ảnh `ui-snap` 1366 + 1920 (`--focus .fix-page` cho ảnh ĐÚNG khung 1366×768 / 1920×1080; ảnh trần là ảnh trang kéo dài): thư mục `E:\CongViec\Hotel Management System\hms-pms\.local\ui-snap\na-close-v1a\` (đặt tên tệp `…-state[-n]-<rộng>[-focus].png` theo THỨ TỰ route: `state`=blocked, `-2`=roomfee, `-3`=warn, `-4`=clean, `-5`=loading, `-6`=refreshing) và `…\na-close-v1b\` (`state`=nodate, `-2`=error, `-3`=many, `-4`=long, `-5`=norole, `-6`=blocked + `tab=checks`, `-7`=clean + `tab=checks`) · mã thoát 0 · lỗi Console 0 · mạng lỗi 0 · chữ bị cắt 0 · cuộn ngang 0.
- Ca: `blocked` (mặc định, như thật: 23 kiểm · 26 Chặn = 14 KHACH_CHUA_DEN + 12 NA-32 · 1 cần lý do NA-37 · 1 cảnh báo) · `roomfee` (THIEU_TIEN_PHONG NA-06 → nút «Tính tiền phòng») · `warn` (chỉ cảnh báo → vàng, «Đóng ngày» mở) · `clean` (xanh, «Mọi kiểm đều đạt, không có vướng») · `loading` · `refreshing` (giữ dữ liệu + vạch tiến trình) · `error` (+ Thử lại) · `nodate` · `many` (219 dòng, 50 / 100, «Hiện 200 trong 250 vướng của NA-03») · `long` (thông điệp, nhóm, tên người rất dài) · `norole` (không quyền tính tiền phòng).
- Thao tác THẬT đã bấm bằng `ui-snap --click` (mã thoát 0, lỗi Console 0): thu gọn nhóm cuối danh sách (`…\na-close-v1c\…-click1.png`: bảng tự cuộn TRONG khung tới cuối, đầu bảng + hàng lọc + cột Tác vụ đứng yên, nhóm gập, mũi tên đổi chiều) · đổi thẻ «Kết quả kiểm» rồi về «Vướng» (`…-click2.png`, `…-click3.png`: bảng Vướng về đầu danh sách) · sang trang 2 ở ca `many` (`…\na-close-v1d\…-click1.png`: «51 – 100 / 219», nhóm tiếp nối ghi «50 vướng ở trang này»). Lần chạy đầu của bước này bắt được lỗi dữ liệu giả (giờ ghi «18:100» làm `DatePipe` ném lỗi ở trang 2) — đã sửa ở `night-audit-close.sample-data.ts`, chạy lại sạch.
- Chưa chụp / chưa thử: bấm «Kiểm tra lại» và «Đóng ngày» bằng `ui-snap` (nút mô phỏng; ca `refreshing` đã chụp trạng thái giữ dữ liệu), chọn giá trị ở hai ô lọc Module / Mức (ô chọn là control lõi; lọc chạy ở «máy chủ giả» `issuePage`).
- Chuyển sang màn thật: 2026-12-12. `parts/` thành `features/main/night-audit/parts/night-audit-{close-summary,close-work,issue-list}.component.*` + `night-audit-issue-groups.ts`; «Kết quả kiểm» dùng lại `night-audit-check-table` (thêm `fill`); thư mục mẫu và dòng route đã xoá. Ảnh ở trên là ảnh BẢN MẪU, màn thật CHƯA chụp.

## 8. VIỆC ÁP DỤNG
Đã làm 2026-12-12: nối dữ liệu thật (`previewClose`, `closeIssues`, quyền `Folio/PostRoomCharge`), giữ route, API, quyền, hộp xác nhận M2; bảng Vướng phẳng chỉ còn cho Mở lại ngày / Sửa ngày / Rà soát. `screens.yaml` cập nhật chú thích bố cục (khối `g-tabs` + hàng nhóm chưa biểu diễn được trong SLS, giữ hai nút `readonly-table` làm nguồn cột).

## 9. Vòng duyệt — BẮT BUỘC (dev xem BẢN MẪU trước; AI không tự kết luận «đẹp»)
| Vòng | Ngày | Ảnh `ui-snap` (thư mục) | Dev nhận xét → dòng 0b | Loại (bố cục ⇒ vẽ lại khối · chi tiết ⇒ sửa thẳng một lượt) | Kết quả |
|---|---|---|---|---|---|
| mẫu-1 | 2026-12-12 | `.local/ui-snap/na-close-v1a`, `na-close-v1b` | #1, #2 (dev yêu cầu mở đợt) | bố cục — vẽ cả màn theo mọi dòng 0b | «Tiếp tục» ⇒ áp vào màn thật; chờ dev xem màn thật |
