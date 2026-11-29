# prep-prompt — Partner (dev chốt 2026-11-26)

> Ráp ở Bước 1 của `/gen-module 16 19 20 24` từ: prompt `_plan/prompts/19-Partner.md`, chức năng `F-03-02-doi-tac` (R-03-02-1…36) (nguồn chuẩn của quy tắc R-… và giao diện), DDL ở `_architecture/sql-table/`. Dev nói «chốt hết theo đề xuất» (2026-11-26) — mọi mục DEV CHỐT dưới đây là CHỐT (đã chép sang `_session/decisions.md`). 

```
Module: Partner                 (moduleName: Main; spec = thư mục = controller = Partner; route api/main/Partner; FE features/main/partner; entity gốc Partner)
Các bảng liên quan:
- Partner → (chính, OWNED)        sql-table/Partner.sql (model + repository ĐÃ CÓ — dùng nguyên)
- Hotel, PartnerGroup, Reservation → (lookup, external — chỉ đọc; Reservation để đếm tham chiếu DC-12)

── MÀN HÌNH ──
M1 Danh sách [list] (F-03-02 M1) — lọc khách sạn (xem khách sạn khác CHỈ ĐỌC), dải cảnh báo chưa có đối tác mặc định. Nút: Thêm mới, Xuất Excel, Nhập Excel, Lịch sử. Ô chọn dòng + Hành động (N): Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt
M2 Thêm / sửa [form-dialog dialog-lg, 2 nhóm] — KHÔNG nút tra cứu mã số thuế đợt này
M3 Xác nhận xoá [confirm dialog-sm]
M4 Cảnh báo trùng [confirm tự dựng dialog-lg]
+ hộp nhập Excel và bảng kết quả hàng loạt của lõi

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn

── RULE ── theo F-03-02 R-03-02-1…36.

DEV CHỐT
1. CÓ Xuất + Nhập Excel (R-03-02-33, 34) + ô chọn dòng + hàng loạt (R-03-02-35). Đảo ghi chú SRS «không có xuất file».
2. HOÃN tra cứu mã số thuế (R-03-02-36): không nút, không endpoint, không dịch vụ ngoài.
3. Xem đối tác khách sạn khác: CHỈ ĐỌC (R-03-02-2); lệnh ghi / xuất tới khách sạn khác bị máy chủ từ chối (như PartnerGroup #18).
4. Nhập: trùng mã = lỗi dòng; trùng tên / MST / điện thoại, thiếu MST / địa chỉ = cảnh báo, vẫn nhập. Khung nhập không hiện được cảnh báo ⇒ phương án gần nhất TRONG khung + GAPS.
5. Quyền: Partner/Index · Detail · Edit · Delete · Export.
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`; không `[CategorySql]` / cache danh mục cho entity theo khách sạn).
- Giao diện đã duyệt theo từng chức năng (mục Giao diện); chỗ trái quy tắc mới thêm thì theo quy tắc.
```
