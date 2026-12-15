---
module: Stock
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-12-01
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — Stock

> Gen-module 2026-12-01 (state Bước 1b «UI/UX HOÃN»): 8 màn sinh bản CƠ BẢN theo `ux/kinds/{list,form-dialog,detail-dialog}` + control có sẵn của lõi, KHÔNG CSS riêng. Tệp này là sổ nợ; chạy `/ui-design Stock --tra-no` để trả.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| M1 — Danh sách tồn kho | list | 7 cột · hàng chip 6 · ô Kho / Ngày tra ở hàng lọc của lưới (UI-12-01-7) | nhiều vùng trên lưới | `FE/src/app/features/main/stock/stock.component.{ts,html}` |
| M2 — Sổ biến động | list | 9 cột (2 ẩn) · chip 4 nhóm Nghiệp vụ · 5 ô lọc cột | — | `…/stock/movement/stock-movement.component.{ts,html}` |
| M5 / M7 — Đối soát kho · Kiểm toàn vẹn kho (hai màn riêng) | list ×2 | 12 / 9 cột · ô Ngày kiểm khoá theo ô lọc (M7) | — | `…/stock/reconciliation/*`, `…/stock/integrity/*` |

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
- ĐÃ TRẢ 2026-12-15 (decisions #34, A-200): hàng tab chung + hàng tab con (UI-12-01-1, UI-12-05-1) bỏ hẳn; mục menu trái phẳng, mỗi màn một controller và một route phẳng (`stock-movement`, `stock-reconciliation`, `stock-integrity`); không còn nợ «g-header chưa có khe đặt tab». CHƯA xem trên màn thật.
- M2 ⋮ trang «Phiếu kiểm kê» đã có (2026-12-13, chưa xem trên trình duyệt); «Kiểm kê» nay là mục menu riêng (#39) nên menu ⋮ này có thể bỏ nếu dev thấy thừa — chờ dev.
- M1 cụm tham số là hàng riêng dưới hàng chip (không cùng hàng — tránh SCSS bỏ đệm đáy UL7); tiêu đề hai cột ngưỡng chưa có `title` ở TIÊU ĐỀ cột (chỉ ở ô + chú thích dưới lưới).
- «Chuyển kho» từ M1 / M2 mở hộp #40 tại chỗ, điền sẵn (2026-12-13) — CHƯA xem trên trình duyệt, cùng mục «Xem phiếu chuyển kho» ở M2 / M3.
- M7 ô lọc Sản phẩm (chữ) ở tiêu đề cột chưa có: BE `StockIntegritySearchCommand` chỉ có `Date` · `CheckCode` (screens.yaml filterGaps).
- M8 khối Thông điệp là đoạn văn thường (lõi không có lớp `g-text-block` dùng chung).
- M5 «Dòng kho tự sinh» ở 1366: ĐÃ SỬA 2026-12-14 (ô Ngày bản gọn của lõi — decisions #29, thu cột, một dòng mỗi bản ghi, khoá cột `StockReconciliationV2`); CHƯA xem trên trình duyệt.
- UL21 ở M1 / M7: ĐÃ SỬA 2026-12-14 (bỏ `g-mb-2` trên hàng công cụ); CHƯA xem khoảng cách tới lưới trên trình duyệt.
- M1 ô lọc «Tình trạng» còn là `#findTpl` tự viết (M5 / M7 đã chuyển sang ô chọn của lõi 2026-12-14).

## Gợi ý sớm
- (Đã hết cần, 2026-12-15) Thanh tab thay tiêu đề trang không còn: các màn Kho là mục menu phẳng, tiêu đề trang do `g-header` giữ.

## Trả nợ
1. `/ui-design Stock --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
