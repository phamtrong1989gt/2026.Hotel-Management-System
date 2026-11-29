---
module: Product
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-26
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — Product

> Dev chốt 2026-11-26 (prep-prompt mục DEV CHỐT 4): hộp M2 «Thêm / sửa sản phẩm» là màn PHỨC TẠP ⇒ thiết kế UI/UX HOÃN, sinh bản CƠ BẢN theo `ux/kinds/form-dialog` + control có sẵn, không CSS riêng. Tệp này là sổ nợ; chạy `/ui-design Product --tra-no` khi trả.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| M2 — Hộp thêm / sửa sản phẩm | form-dialog `dialog-lg` | 10 ô ghi + 1 ô «Tìm dịch vụ» · 3 nhóm có tiêu đề (Thông tin chính · Giá và tồn kho · Dịch vụ bán) · ô phụ thuộc: khi sửa khoá Giá bán / Giá nhập / Theo dõi tồn kho, Đơn vị khoá theo số tham chiếu, Lưu khoá khi chưa có dịch vụ bán · 0 lưới con · 0 tab | ô phụ thuộc (≥ 5 ô và ≥ 2 nhóm) | đã sinh bản cơ bản: `FE/src/app/features/main/product/edit/product-edit.component.{ts,html}` (+ `product-service-choices.util.ts`, `product-payload.util.ts`) |

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
- M1 cột «Dịch vụ liên kết» (`product.component.{ts,html}`): chuỗi tên nối «, » cắt «…» + title, pill «Chưa gắn dịch vụ»; CHƯA có nhãn nhỏ từng dịch vụ + «+N» (khung không có ô lưới loại này).
- M2 «Dịch vụ liên kết»: HAI ô tìm (ô «Tìm dịch vụ» gọi máy chủ + ô tìm sẵn trong danh sách của lõi, chỉ lọc mục đang hiện) vì lõi chưa có ô chọn nhiều tìm phía máy chủ.
- M2 / M3 ô tiền và ô ngưỡng tồn (`ct-money`, 2 chữ số lẻ): số lẻ ở ô giá và số quá 2 chữ số lẻ ở mọi ô bị TỪ CHỐI kèm câu (không làm tròn; decisions #18).

## Gợi ý sớm
- Ô «Theo dõi tồn kho» Có / Không KHÔNG chọn sẵn khi thêm (R-02-11-9): recipe B25 (`fe-patterns.md`).
- Ô «Dịch vụ liên kết» nhiều lựa chọn có tìm (UI-02-11-2): tìm phía máy chủ qua `Product/SearchServices?key=` (≤ 50 mỗi lượt), giữ mọi mục đang chọn; khi sửa hiện cả dịch vụ đang liên kết kể cả đã ngừng (từ `Services` của DTO) để người dùng bỏ chọn.

## Trả nợ
1. `/ui-design Product --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
