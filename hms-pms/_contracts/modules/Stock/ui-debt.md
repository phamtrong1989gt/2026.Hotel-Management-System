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
| M1 — Danh sách tồn kho | list | 7 cột · hàng chip 6 · cụm tham số 3 ô (Ngày tra · Kho · công tắc) · cột Kho hiện theo công tắc · hàng tab chung | nhiều vùng trên lưới, tab chung | `FE/src/app/features/main/stock/stock.component.{ts,html}` |
| M2 — Sổ biến động | list | 11 cột (4 ẩn) · chip 4 · 5 ô lọc cột | hàng tab chung | `…/stock/movement/stock-movement.component.{ts,html}` |
| M4 — Hộp Nhập kho | form-dialog `dialog-md` | 5 ô · 2 nhóm · dải tồn phụ thuộc (sản phẩm, kho, số lượng) | ô phụ thuộc, dải tồn | `…/stock/receive/stock-receive-form.component.{ts,html}` |
| M5 / M7 — Đối soát kho (2 tab con) | list ×2 | 12 / 9 cột · hàng tab chung + tab con · ô Ngày kiểm khoá theo ô lọc | tab trong trang | `…/stock/reconciliation/*`, `…/stock/integrity/*` |

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
- Hàng tab chung (UI-12-01-1, UI-12-05-1) dựng bằng `g-tabs headerOnly` của lõi NẰM DƯỚI `g-header` (giữ tiêu đề trang + nút trang): đặc tả muốn tab THAY tiêu đề trang; `g-header` của lõi chưa có khe đặt tab vào chỗ tiêu đề. M5 / M7 là HAI route (`stock/reconciliation`, `stock/integrity`) + hàng tab con, không phải hai tab trong một component.
- Tab «Chuyển kho» / «Phiếu kiểm kê» chưa có trong hàng tab chung: #40 là màn riêng (không có hàng tab), #39 chưa sinh. Nút «Phiếu kiểm kê» (M2 ⋮ trang) và mục «Kiểm kê» (M1 ⋮ dòng) chưa có.
- M1 cụm tham số là hàng riêng dưới hàng chip (không cùng hàng — tránh SCSS bỏ đệm đáy UL7); tiêu đề hai cột ngưỡng chưa có `title` ở TIÊU ĐỀ cột (chỉ ở ô + chú thích dưới lưới).
- «Chuyển kho» từ M1 / M2 chỉ MỞ màn #40, chưa điền sẵn sản phẩm / kho của dòng (hộp #40 không nhận dữ liệu điền sẵn).
- M7 ô lọc Sản phẩm (chữ) ở tiêu đề cột chưa có: BE `StockIntegritySearchCommand` chỉ có `Date` · `CheckCode` (screens.yaml filterGaps).
- M8 khối Thông điệp là đoạn văn thường (lõi không có lớp `g-text-block` dùng chung).

## Gợi ý sớm
- Thanh tab thay tiêu đề trang: cần `g-header` nhận khe tiêu đề (hoặc hàng nút trang đứng riêng) — việc lõi, ghi backlog.
- Dải tồn M4: đổi tông cả dải khi vẫn âm (hiện chỉ đổi màu giá trị + dòng ghi chú).

## Trả nợ
1. `/ui-design Stock --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
