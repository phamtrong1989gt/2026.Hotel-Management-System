---
module: StockTransfer
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-28
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — StockTransfer

> Dev chốt 2026-11-28 (prep-prompt mục DEV CHỐT): thiết kế UI/UX của màn PHỨC TẠP được HOÃN, sinh bản CƠ BẢN theo `ux/kinds` + control có sẵn, không CSS riêng. Tệp này là sổ nợ; chạy `/ui-design StockTransfer --tra-no` khi trả.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| M2 — Hộp «Chuyển kho» | form-dialog `dialog-lg` | 5 ô nhập + 1 ô ngày chỉ đọc · 2 nhóm (Hàng chuyển · Kho) · ô phụ thuộc: đơn vị và tồn hai kho đổi theo sản phẩm / kho, khoá nút Lưu theo tồn / ngày hệ thống / số kho · 0 lưới con | ô phụ thuộc | `FE/src/app/features/main/stock-transfer/form/stock-transfer-form.component.{ts,html}` (hàm thuần `../stock-transfer.util.ts`) |

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
- CHƯA xem trên trình duyệt (M1, M2, M3), kể cả đợt sửa 2026-12-13 (hàng tab chung, bộ lọc nạp sẵn, hộp mở từ màn Kho, tồn cũ mờ khi đọc lại, bảng gọn): bố cục, cỡ hộp, hàng lọc, chữ tràn — mới kiểm `ngc` / `tsc` và test node.
- M2: ô Sản phẩm / Số lượng / hai ô Kho có dấu * bằng CHỮ trong nhãn (không `Validators.required` vì câu lỗi phải đúng chữ F-12-07) ⇒ không có dấu bắt buộc chuẩn của Material và `aria-required`.
- M2: ô số lượng dùng ô tiền của lõi (`type="money"`, 3 chữ số lẻ, hậu tố đơn vị); số trong ô và trong câu thông báo cùng kiểu Việt Nam «1.234,5» (2026-12-13).
- M2: dải tồn là `ct-info` hai cột («Tồn hiện tại → Tồn sau chuyển»), chưa phải dải thiết kế riêng; không tự đưa tiêu điểm vào ô đầu.
- M2: «Ngày hệ thống / chưa đủ hai kho» là `g-note`; lời nhắc thêm kho là chữ, chưa có liên kết sang Danh mục kho.
- M3: `labelWidth` 140px đặt ước lượng (mục Giao diện đòi đo bằng Chrome); Ghi chú nằm ở khối `ct-info` riêng để chiếm cả hàng.
- M1: cột Sản phẩm / Kho / Người tạo không sắp được ở máy chủ (chỉ Số phiếu · Ngày · Số lượng · Thời điểm tạo).

## Trả nợ
1. `/ui-design StockTransfer --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
