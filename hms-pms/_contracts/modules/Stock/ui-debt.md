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
| M2 — Sổ biến động | list | 9 cột (2 ẩn) · chip 4 nhóm Nghiệp vụ · 5 ô lọc cột | hàng tab chung | `…/stock/movement/stock-movement.component.{ts,html}` |
| M4 — Hộp Nhập kho | form-dialog `dialog-md` | 5 ô · 2 nhóm · dải tồn phụ thuộc (sản phẩm, kho, số lượng) | ô phụ thuộc, dải tồn | `…/stock/receive/stock-receive-form.component.{ts,html}` |
| M5 / M7 — Đối soát kho (2 tab con) | list ×2 | 12 / 9 cột · hàng tab chung + tab con · ô Ngày kiểm khoá theo ô lọc | tab trong trang | `…/stock/reconciliation/*`, `…/stock/integrity/*` |

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
- Hàng tab chung (UI-12-01-1, UI-12-05-1) dựng bằng `g-tabs headerOnly` của lõi NẰM DƯỚI `g-header` (giữ tiêu đề trang + nút trang): đặc tả muốn tab THAY tiêu đề trang; `g-header` của lõi chưa có khe đặt tab vào chỗ tiêu đề. M5 / M7 là HAI route (`stock/reconciliation`, `stock/integrity`) + hàng tab con, không phải hai tab trong một component.
- Tab «Phiếu kiểm kê» chưa có trong hàng tab chung (#39); tab «Chuyển kho» đã có (2026-12-13). M2 ⋮ trang «Phiếu kiểm kê» đã có (2026-12-13, chưa xem trên trình duyệt).
- M1 cụm tham số là hàng riêng dưới hàng chip (không cùng hàng — tránh SCSS bỏ đệm đáy UL7); tiêu đề hai cột ngưỡng chưa có `title` ở TIÊU ĐỀ cột (chỉ ở ô + chú thích dưới lưới).
- «Chuyển kho» từ M1 / M2 mở hộp #40 tại chỗ, điền sẵn (2026-12-13) — CHƯA xem trên trình duyệt, cùng mục «Xem phiếu chuyển kho» ở M2 / M3.
- M7 ô lọc Sản phẩm (chữ) ở tiêu đề cột chưa có: BE `StockIntegritySearchCommand` chỉ có `Date` · `CheckCode` (screens.yaml filterGaps).
- M8 khối Thông điệp là đoạn văn thường (lõi không có lớp `g-text-block` dùng chung).
- M5 «Dòng kho tự sinh» ở 1366: ĐÃ SỬA 2026-12-14 (ô Ngày bản gọn của lõi — decisions #29, thu cột, một dòng mỗi bản ghi, khoá cột `StockReconciliationV2`); CHƯA xem trên trình duyệt.
- UL21 ở M1 / M7: ĐÃ SỬA 2026-12-14 (bỏ `g-mb-2` trên hàng công cụ); CHƯA xem khoảng cách tới lưới trên trình duyệt.
- M1 ô lọc «Tình trạng» còn là `#findTpl` tự viết (M5 / M7 đã chuyển sang ô chọn của lõi 2026-12-14).

## Gợi ý sớm
- Thanh tab thay tiêu đề trang: cần `g-header` nhận khe tiêu đề (hoặc hàng nút trang đứng riêng) — việc lõi, ghi backlog.
- Dải tồn M4: đổi tông cả dải khi vẫn âm (hiện chỉ đổi màu giá trị + dòng ghi chú).

## Trả nợ
1. `/ui-design Stock --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
