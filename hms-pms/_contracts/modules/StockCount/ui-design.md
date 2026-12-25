# UI/UX — StockCount (Kiểm kê kho)

> **Trạng thái:** bản 1, 2026-12-13, chế độ trả nợ `--tra-no` — **Dev «chốt UI» 2026-12-14** (gồm L1–L9) — **đã áp vào màn thật 2026-12-14** (`/vibe`). Nguồn: `F-12-04`, `F-12-06` (mục «Giao diện», dev duyệt 2026-11-21), `_session/decisions.md`, mã FE / BE đang có, luật `_bmad/custom/fe/ux/**`. Nhìn ảnh: ảnh `ui-snap` của BẢN MẪU; **chưa chụp màn thật**.

## 0. Vì sao màn này đi qua thiết kế
| Màn | Loại | Tiêu chí PHỨC TẠP | Số đo |
|---|---|---|---|
| M3 Phiếu kiểm kê (đếm) | nghiệp vụ — trả nợ | lưới con có ô nhập, màn nhập liệu chính | 2 ô nhập × tới 100 dòng / trang |
| M5 Màn xem / duyệt | nghiệp vụ — trả nợ | lưới con nhiều cột, hai cột | tới 100 dòng / trang |
| M1 + M4 Danh sách | nghiệp vụ — trả nợ | hai danh sách cùng tiêu đề, cùng dữ liệu | 2 route |

## 0b. Yêu cầu UI của dev (tích luỹ)
| # | Yêu cầu | Nguồn / vòng | Trạng thái |
|---|---|---|---|
| 1 | Kiểm kê chuẩn lõi | yêu cầu rà 2026-12-13 | đạt trên bản mẫu (bảng gọn lõi, không lớp tự đặt tên, lint 0 lỗi) |
| 2 | Dễ dùng | 2026-12-13 | đạt trên bản mẫu — chờ dev xem |
| 3 | Dễ theo dõi thao tác, hướng người dùng | 2026-12-13 | đạt trên bản mẫu — chờ dev xem |

## 0c. Nguồn đã nhìn
- Lõi: `g-simple-table`, `g-list-toolbar`, `g-status-chips`, `g-dialog-header`, `g-empty-state`, `ct-info`, `ct-money`; `ux-global`, `ux/kinds/{list,master-detail-dialog,detail-dialog,confirm}`.
- Ảnh: bản mẫu ở mục 7b. Chưa đọc ảnh doc-v3.

## 1. Người dùng và việc chính
- **Người đếm** (thủ kho, lễ tân): đứng ở kho, gõ số đếm cho vài chục mặt hàng, có thể ngắt giữa chừng rồi làm tiếp. Lỗi hay gặp: bỏ sót dòng, không biết còn bao nhiêu, đóng hộp khi chưa lưu.
- **Người duyệt** (quản lý): ít khi, cần thấy ngay dòng nào lệch, lệch bao nhiêu tiền, vì sao mình không bấm được.

## 1b. Bối cảnh và chuẩn ngành
| Mẫu thường gặp `[AI-PROPOSED]` | Vì sao dễ dùng | Áp dụng được? | Cách áp dụng |
|---|---|---|---|
| Phiếu đếm một dòng một sản phẩm, Enter xuống dòng | gõ liền không rời bàn phím | có | ô Số đếm trong bảng gọn |
| Tiến độ «đã đếm x/y» + lọc «chưa đếm» | biết còn bao nhiêu, tìm lại dòng sót | có (lọc cần thêm tham số BE) | chân hộp + chip |
| Màn duyệt lọc «chỉ dòng lệch» | người duyệt không phải đọc cả phiếu | có (cần tham số BE) | chip + câu tóm tắt |
| Một danh sách, hành động theo trạng thái | không phải nhớ màn nào làm việc gì | có | nút dòng Đếm / Duyệt / Xem |

## 2. Thiết kế từng màn

### 2.1 M1 — Một danh sách phiếu (gộp «Duyệt phiếu»)
| Khối | Nội dung | Trạng thái |
|---|---|---|
| Đầu trang | Lập phiếu (chính) · Đặt ngưỡng · Lịch sử | chỉ được xem: chỉ Lịch sử |
| Dải ngưỡng | «Ngưỡng duyệt hiện tại: … (so từng dòng)» — vẽ SẴN, chữ «—» tới khi ngữ cảnh về (không nháy; dev chốt review UX 2026-12-24, S6c) | |
| Chip | Tất cả · Nháp · Chờ duyệt · Đã ghi · Từ chối | |
| Lưới | STT · Số phiếu · Ngày đếm (+«Quá ngày» là `g-status` cam) · Kho · Trạng thái · Lý do · Số dòng · Số dòng lệch (hai cột số căn phải — S9) · Hành động (Đếm / Duyệt / Xem) | rỗng · đang tải · lỗi |

Màn thật giữ `g-table-template` và lọc ở tiêu đề cột; bảng trong bản mẫu chỉ là thế chỗ (không vẽ hàng lọc).

### 2.2 M3 — Phiếu kiểm kê khi đếm (giữ `dialog-3xl`)
| Khối | Vị trí | Nội dung | Trạng thái |
|---|---|---|---|
| Đầu hộp | trên | «Phiếu kiểm kê 118 · Kho chính» + nhãn trạng thái · Lịch sử · ⋮ (Thêm mọi sản phẩm, Lấy lại tồn, Xoá phiếu nháp) | |
| Thông tin | hàng 1 | Ngày đếm · Người lập · Lý do (một hàng) | |
| Cảnh báo | hàng 2, chỉ khi có | «N dòng có tồn đã đổi…» | |
| Hàng công cụ | hàng 3 | chip Tất cả · Chưa đếm · Tồn đã đổi — ô «Tìm trong phiếu» — ô «Thêm sản phẩm» (chọn là thêm) | |
| Dòng đếm | chính | STT · Sản phẩm (mã) · Đơn vị · Số đếm · Ghi chú dòng · Hành động (bỏ dòng). Có dòng Tồn đã đổi ⇒ thêm Tồn lúc đếm · Tồn lúc ghi · Lệch mới | rỗng (nút «Thêm mọi sản phẩm») · chỉ xem · đang tải · lỗi |
| Chân hộp | dính | «Đã đếm 41/62 · còn 21 dòng chưa đếm» — Đóng · Lưu nháp · Ghi phiếu \| Xác nhận tồn mới và ghi lại (mở hộp riêng có bảng nhỏ: Sản phẩm · Tồn lúc đếm · Tồn lúc ghi · Số đếm · Lệch mới — D5b) | |

**Thao tác:** Enter ở ô Số đếm ⇒ ô đếm dòng dưới. Bấm Ghi phiếu khi còn thiếu ⇒ lọc «Chưa đếm», ô trống báo đỏ, con trỏ tới ô đầu tiên. Bỏ dòng đã có số đếm / ghi chú ⇒ hỏi trước. Đổi dữ liệu không xoá màn để vẽ khung xương lại.

### 2.3 M5 — Màn xem / duyệt (giữ `dialog-fullscreen`, không chân hộp)
| Khối | Vị trí | Nội dung |
|---|---|---|
| Đầu hộp | trên | tiêu đề + nhãn trạng thái (+«Quá ngày») · Duyệt · Từ chối (khoá kèm lý do) · Lịch sử |
| Thông tin | cột trái 264px | Ngày đếm · Lý do · Người lập · Người gửi · Thời điểm gửi · Ngưỡng lúc gửi · người / lúc / ghi chú duyệt hoặc từ chối; dưới là câu vì sao khoá hoặc câu hướng dẫn |
| Tóm tắt | cột phải | «62 dòng · 14 dòng lệch · 1 dòng vượt ngưỡng» |
| Hàng công cụ | cột phải | chip Tất cả · Có lệch · Vượt ngưỡng — ô tìm |
| Dòng | cột phải | Chờ duyệt: Tồn lúc đếm · Tồn hiện tại (⚠ khi khác) · Số đếm · Lệch hiện tại · Giá trị lệch (đánh dấu vượt ngưỡng) · Ghi chú. Đã ghi: Tồn lúc ghi · Số đếm · Lệch đã ghi · Giá trị lệch (theo lệch đã ghi) · Kết quả · Ghi chú. Từ chối: Tồn lúc đếm · Số đếm · Lệch dự kiến · Giá trị lệch · Ghi chú |

Hộp Lập phiếu, Duyệt, Từ chối, Đặt ngưỡng: **không đổi bố cục** (đã duyệt đợt 4), không vẽ lại; chỉ bọc nhóm ô nhập trong `<section class="g-fg">` (khoảng cách hàng chuẩn 24px — dev chốt review UX 2026-12-24, S10); nhãn «Quá ngày» ở danh sách và đầu màn duyệt là `g-status` cam (không `g-badge` tự dựng).

## 3. Lệch luật lõi / spec đã duyệt — DEV ĐÃ DUYỆT 2026-12-14
| Điểm | Quy định hiện hành | Đề xuất | Lý do | Ai đề xuất | Trạng thái |
|---|---|---|---|---|---|
| L1 | F-12-06 M1: danh sách duyệt riêng | gộp vào danh sách chính, bỏ màn riêng | hai màn cùng tiêu đề, cùng dữ liệu | AI | dev duyệt 2026-12-14 |
| L2 | F-12-04 M1: nút «Mở phiếu» | Đếm / Duyệt / Xem theo trạng thái | nói rõ bấm vào làm gì | AI | dev duyệt 2026-12-14 |
| L3 | M3 / M5: khối cha có Số phiếu, Kho, Trạng thái | bỏ, đã có ở tiêu đề | đỡ đọc lại, thêm chỗ cho dòng | AI | dev duyệt 2026-12-14 |
| L4 | Lọc dòng ở tiêu đề cột (Sản phẩm, Kết quả) | ô tìm + chip | dễ thấy; trả lời đúng câu «còn dòng nào chưa đếm / dòng nào lệch» | AI | dev duyệt 2026-12-14 |
| L5 | Chọn sản phẩm rồi bấm «Thêm sản phẩm»; «Thêm mọi…» ở hàng công cụ | chọn là thêm; «Thêm mọi…» vào ⋮ khi đã có dòng | bớt một cú bấm, bớt một nút ít dùng | AI | dev duyệt 2026-12-14 |
| L6 | M3: «Ghi phiếu» khoá khi còn thiếu số đếm | không khoá; bấm thì chỉ ra dòng thiếu | nút xám không nói vì sao (cùng tinh thần quyết định #25) | AI | dev duyệt 2026-12-14 |
| L7 | M3 8 cột mặc định; dải «đếm mù» | phiếu đếm mù chỉ còn cột dùng được; lời đếm mù thành chú thích ở tiêu đề «Số đếm» | bốn cột toàn «—» | AI | dev duyệt 2026-12-14 |
| L8 | Sau Ghi phiếu, M3 nạp lại | đóng màn đếm, mở màn xem | thấy kết quả từng dòng hoặc «Chờ duyệt» | AI | dev duyệt 2026-12-14 |
| L9 | M5: đơn vị ở dòng phụ; Ghi chú dòng, Tồn lúc ghi, Lệch đã ghi ẩn; Kết quả luôn hiện | đơn vị cùng dòng; Ghi chú hiện; cột theo trạng thái; Kết quả chỉ ở phiếu Đã ghi | người duyệt cần lý do; phiếu đã ghi đang hiện toàn «—» | AI | dev duyệt 2026-12-14 |
| L9+ | L9: «Kết quả chỉ ở phiếu Đã ghi» (bổ sung 2026-12-14, sau rà soát) | cột Kết quả (kèm câu của máy chủ) hiện cả ở phiếu Chờ duyệt / Từ chối khi đã có dòng được xử lý hoặc có câu kết quả | Ghi / Duyệt dở dang không còn thấy kết quả từng dòng (F-12-04, F-12-06 bước 6) | điều phối | dev duyệt 2026-12-14 |
| L9++ | (cùng lượt bổ sung) | thêm chip «Tồn đã đổi» ở màn xem; màn đếm hiện câu kết quả dưới tên sản phẩm | cùng lý do | điều phối | **CHỜ DEV XEM** |
| L10 | Giá trị lệch = lệch dự kiến × đơn giá ở mọi phiếu | phiếu Đã ghi: theo Lệch đã ghi; dòng không ghi gì để «—» | số tiền phải khớp cột lệch bên cạnh | dev | dev duyệt 2026-12-14 |

## 4. Ánh xạ cho `/analyst`
Không thêm loại màn mới. `screens.yaml`: bỏ màn danh sách duyệt (L1), đổi cột / hàng công cụ của M3 và M5.

## 5. Cần control mới
Không.

### 5b. Đề xuất nâng lên lõi
| Tên | Vì sao | Hôm nay dùng |
|---|---|---|
| Bảng con có ô nhập (Enter xuống dòng, tên trợ năng cho ô không nhãn) | mọi phiếu đếm / nhập nhiều dòng | `g-simple-table` + `ct-money` theo dòng |

## 6. Điểm cần dev quyết
| Mã | Đang áp trên bản mẫu | Phương án khác |
|---|---|---|
| UI-39-7 | Danh sách mặc định chip «Tất cả» | người có quyền Duyệt mặc định «Chờ duyệt» |
| UI-39-8 | Màn đếm giữ `dialog-3xl` (đã duyệt UI-12-04-1) | toàn màn hình như R-fe.8: thêm chỗ cho dòng |

## 7. Tự kiểm
- 0b: #1 đạt · #2, #3 chờ dev xem.
- 1366×768: màn đếm thấy 11 dòng, chân hộp dính; màn duyệt thấy 22 dòng.
- Máy kiểm (2026-12-13): `fe-layout-lint` 0 dòng cho `sample/stock-count`; `check-i18n` đạt; `ngc --noEmit` cả FE không lỗi (lượt cuối).
- **Chưa thử bằng cú bấm thật:** gõ Enter xuống dòng, chọn sản phẩm để thêm, bỏ dòng, đóng khi còn sửa dở (`ui-snap` không cho bấm nút ghi). Trạng thái sau khi bấm «Ghi phiếu» được dựng bằng ca `missing`.

## 7b. Bản mẫu (module sample)
- Route: `/manage/<vai trò>/sample/stock-count` (chỉ dev) · `FE/src/app/features/sample/stock-count/`.
- Khối sẽ chuyển sang màn thật: `parts/count-lines`, `parts/count-view-lines`.
- Ca: danh sách `?state=list|empty|loading|error|norole` · đếm `?box=count&state=blind|missing|empty|done|changed|readonly|loading|error` · xem `?box=view&state=pending|owner|overdue|posted|rejected`.
- Ảnh (`0.Core/.local/ui-snap/`): `20261213-2340` danh sách, chờ duyệt, từ chối · `20261213-2344` đang đếm, thiếu số đếm · `20261213-2338` người lập xem, tồn đã đổi · `20261213-2334` đã ghi, phiếu rỗng. Ca quá ngày, tải, lỗi, chỉ xem: chưa chụp.
- Dev «chốt UI»: **2026-12-14** («oke chốt, áp vào màn kiểm kê thật đi») · chuyển `parts/` sang `features/main/stock-count/parts/` + xoá trang mẫu `features/sample/stock-count/` (và dòng route của nó): **2026-12-14**.

## 8. VIỆC ÁP DỤNG (sau khi dev chốt, áp bằng `/vibe`)
| Tệp | Thay đổi | Cách làm | Rủi ro |
|---|---|---|---|
| **(i) FE** `stock-count.component.*` | nút dòng theo trạng thái; mở đúng màn; Đặt ngưỡng + dải ngưỡng; bỏ độ rộng tay cột Trạng thái | giữ `g-table-template`, lọc cột | quyền: người chỉ có Duyệt phải vẫn vào được |
| `review/`, route `stock-count/approve` | bỏ màn, **giữ đường dẫn** `stock-count/approve` làm chuyển hướng về danh sách lọc «Chờ duyệt» | sửa `main.routes.ts` + menu | đường dẫn này còn được Tồn kho (`stock.util.ts`), Đóng ngày (`night-audit.util.ts`) và BE `StockIntegrityCollector` liên kết tới — giữ nó thì không phải sửa các nơi đó; cần sửa menu / quyền ở dữ liệu SSO |
| `form/stock-count-form.component.*` | bảng `parts/count-lines`, chip, tìm, chọn là thêm, tiến độ, Ghi phiếu không khoá, hỏi khi bỏ dòng, nạp lại không xoá màn | `revealErrors` sẵn có ở `stock-count.write-base`; `stable-load.util` | luồng Lưu nháp trước khi đổi trang / lọc phải giữ (R-12-04-18) |
| `review-detail/*` | bảng `parts/count-view-lines`, nhãn trạng thái ở tiêu đề, tóm tắt, chip, cột trái 264px | `g-list-toolbar` | lệnh Duyệt vẫn phải mang tồn của mọi dòng đã hiện (R-12-06-11) |
| **(ii) `api.yaml` / BE** `SearchLines` | thêm tham số: chưa đếm · có lệch · vượt ngưỡng · tìm theo sản phẩm (đã có `Key`) | lọc ở máy chủ | đếm mù: không để tham số «có lệch» lộ lệch ở phiếu Nháp |
| `GetById` | số dòng lệch và số dòng vượt ngưỡng cho câu tóm tắt / chip | đếm một lượt | |
| `StockCountRules.cs` (câu báo người thứ hai) | bỏ «ở core», «NA-27» khỏi câu người dùng đọc | sửa chữ | test so chữ |
| `screens.yaml`, `F-12-04`, `F-12-06` | ghi L1–L9 được duyệt | `/vibe` đồng bộ spec | |
| i18n | khoá mới **đã thêm** vào `stock-count/i18n/{vi,en}.json` (chỉ thêm) | | |

## 9. Vòng duyệt
| Vòng | Ngày | Ảnh | Dev nhận xét | Loại | Kết quả |
|---|---|---|---|---|---|
| mẫu-1 | 2026-12-13 | mục 7b | — | — | dev «chốt UI» 2026-12-14 |
| thật-1 | 2026-12-14 | `hms-pms/.local/ui-ops/20261214-kiem-ke-thu/` | «oke đóng nợ giao diện kiểm kê đi» | — | nợ đã trả (D-74) |
