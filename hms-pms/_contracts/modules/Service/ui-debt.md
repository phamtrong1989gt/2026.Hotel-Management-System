---
module: Service
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-22
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — Service

> Dev chốt 2026-11-22 (prep-prompt mục 6): hộp M2 «Thêm / sửa dịch vụ» là màn PHỨC TẠP ⇒ thiết kế UI/UX HOÃN, lượt này sinh bản CƠ BẢN theo `ux/kinds/form-dialog` (không `pt-ui`). Tệp này là sổ nợ; chạy `/ui-design Service --tra-no` khi trả.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE đã sinh |
|---|---|---|---|---|
| S2 — Hộp thêm / sửa dịch vụ | form-dialog (`dialog-lg` cho CẢ HAI Nature — khung chỉ cho MỘT cỡ, GAP G2) | Revenue 14 ô · 3 nhóm có tiêu đề (Thông tin chính · Thanh toán · Tuỳ chọn khác) · ô phụ thuộc: bố cục theo Nature của loại, Kho xuất theo BillType, ngày hiệu lực + khoá giá / BillType theo Giao dịch Discount, Thuế / Phí điền sẵn mặc định khách sạn · 0 lưới con · 0 tab · khoá khi sửa: Loại dịch vụ, nhóm Giá thuế phí | ô phụ thuộc (≥ 5 ô và ≥ 2 nhóm) · form > 12 ô | `FE/src/app/features/main/service/edit/service-edit.component.{ts,html}` (+ `pricing/`, `rate-bulk/`) |

## Gợi ý sớm
- 2026-12-09: dev bỏ bước thiết kế riêng cho module trung bình và duyệt bố cục ngay trên màn thật (decisions #33–#36) — nợ còn giữ ở trạng thái `no` tới khi dev nói «chốt UI».
- Cách làm ô phụ thuộc đã có recipe B25 (`fe-patterns.md`): hàm thuần + `valueChanges`; mẫu `ServiceType` (`applyNatureChange`).
- Hai hộp xác nhận mềm (thuế suất chưa có trong danh mục · Đặt cọc / Hoàn tiền không tiền mặt) hiện lần lượt, mỗi hộp một câu (UI-02-10-6) — giữ khi thiết kế lại.
- Khi trả nợ: cân nhắc hai cỡ hộp theo Nature nếu khung bổ sung (hiện `dialog-lg` cho cả hai, ẩn nhóm không áp dụng).

## Trả nợ
1. `/ui-design Service --tra-no` → viết `ui-design.md` (có mục 8 «VIỆC ÁP DỤNG»); `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe` (`spec-update` nếu đổi `screens.yaml`, `dev-frontend`, `fe-review`, `gate-code-reviewer` đối chiếu `ui-design.md`). GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`, thêm dòng `D-xx` ở `MODULES.md`.
