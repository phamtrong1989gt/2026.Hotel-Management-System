---
module: ServiceType
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-22
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — ServiceType

> `/gen-module` Bước 1b mặc định HOÃN thiết kế UI/UX (dev 2026-11-21: «chạy cơ bản hết đã, khi đó nó sẽ là việc tồn đọng»). Module đã sinh bản CƠ BẢN theo `ux/kinds` (hộp `dialog-lg`, không trang mới). Tệp này là sổ nợ; chạy `/ui-design --no` để liệt kê mọi nợ.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE đã sinh |
|---|---|---|---|---|
| M2 — Hộp thêm / sửa loại dịch vụ | form-dialog (`dialog-lg`) | 6 ô · 2 nhóm có tiêu đề · 2 ô phụ thuộc (Bản chất ⇒ Loại thanh toán hiện / ẩn, Gắn phòng điền sẵn) · 0 lưới con · 0 tab · 3 ô khoá khi sửa | ô phụ thuộc (≥ 5 ô và 2 nhóm chưa tới ngưỡng) | `FE/src/app/features/main/service-type/edit/service-type-edit.component.{ts,html}` + `service-type-payload.util.ts` + `i18n/{vi,en}.json` |

## Gợi ý sớm
- (2026-12-09) Đã làm lượt «dễ nhập» thẳng trên màn thật (không qua bản mẫu): nút chọn tròn, chú giải một dòng, khoá Mã khi sửa. Tiêu đề nhóm giữ khuôn `g-fg__head` (test chung UL24).
- Cách làm ô phụ thuộc đã có recipe B25 ở `fe-patterns.md` (Platform 2.33.0) — thiết kế UI/UX giữ nguyên hành vi (hàm thuần + valueChanges), chỉ đổi trình bày.
- Nên trả nợ THEO LÔ cùng kiểu màn với các danh mục theo khách sạn (Hotel đã trả đợt A+B, Zone / RoomType màn đơn giản).

## Trả nợ
1. `/ui-design ServiceType --tra-no` → viết `ui-design.md` (có mục 8 «VIỆC ÁP DỤNG»); `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe` (`spec-update` nếu đổi `screens.yaml`, `dev-frontend`, `fe-review`, `gate-code-reviewer` đối chiếu `ui-design.md`). GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`, thêm dòng `D-xx` ở `MODULES.md`.
