# GĐ 2 — Tệp nháp lưu đồ: ĐÃ HOÀN TẤT

> **Không còn nội dung nháp.** Cả 13 luồng đã được dev duyệt (A-16…A-54) và ghép vào tệp chuẩn [`../16_NEW_BusinessFlow.md`](../16_NEW_BusinessFlow.md) — nguồn DUY NHẤT của luồng và danh sách key. Muốn sửa luồng thì sửa **ở tệp chuẩn** rồi chạy `node scripts/features/check-flow-keys.mjs --app PMS` (luật E4).
> Tệp này và [gd2-ghep-luong.mjs](gd2-ghep-luong.mjs) chỉ là **công cụ làm việc của GĐ 2** (nhập bản nháp từng luồng, ghép vào tệp chuẩn, dựng bản sao thử). Cả hai **xoá được** khi dev đồng ý; nếu giữ thì không sửa nội dung luồng ở đây.

## Kết quả

| Chỉ số | Số |
|---|---|
| Luồng có lưu đồ | 13 (luồng 13 — xem dữ liệu — không có key) |
| Key quy trình | 80 (`chot` 68, `he-thong` 12, `hoan` 0) |
| Tác nhân | 7 người + Hệ thống (A-16) |
| Chức năng ở §3 (thuộc key) / ở §4 (không đổi trạng thái) | 53 / 74 |
| Tổng chức năng | **127** = số chức năng SRS của 15 module giai đoạn 1 (A-13); MOD-16 hoãn (A-05) |
| Mã trạng thái (`flow.states`) | 52 mã, 16 tiền tố đối tượng (A-17) |

## Trạng thái công cụ kiểm (đã đối chiếu)

- **Tệp chuẩn + `features/` rỗng:** `check-flow-keys` báo 158 dòng lỗi, gồm 157 dòng "F-xx không có tệp trong features/" và 1 dòng "§5 ghi 127 chức năng nhưng `features/` có 0" — đều là **lỗi chờ được** tới GĐ 4 (viết tệp chức năng).
- **Tệp chuẩn + 127 tệp chức năng giả (bản sao tạm):** **0 lỗi**. Vì vậy mọi lỗi còn lại ở trạng thái thật chỉ thuộc hai loại trên; lỗi loại khác mới là lỗi thật.

## Bài học khi vẽ và khi ghi bảng key (đã áp dụng cho cả 13 luồng)

1. Công cụ coi mọi mã `Kxx` có trong khối mermaid là một bước của luồng đó — ghi chú nhắc luồng khác viết bằng **tên bước**, không ghi mã `Kxx`.
2. Một key chỉ được coi là "tạo hồ sơ" khi **không** có trạng thái nguồn; key vừa tạo vừa chuyển trạng thái phải **tách làm hai** (A-35).
3. Ô "Từ → Sang" phải có đích là một mã trạng thái hoặc `giữ` thì công cụ mới đọc được trạng thái nguồn.
4. Khi dựng bản sao thử, chức năng giả chỉ lấy từ cột "Chức năng" của hàng key và cột đầu của hàng §4, không lấy từ văn bản.
5. Sổ chỉ ghi thêm (giao dịch, sổ kho, nhật ký gửi thông báo) có MỘT trạng thái "đã ghi" hoặc trạng thái theo SM của SRS; kết quả của dòng là cột chứ không là trạng thái (A-24, A-41, A-50).
