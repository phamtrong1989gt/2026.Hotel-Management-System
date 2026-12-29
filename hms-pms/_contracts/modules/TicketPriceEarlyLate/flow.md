# Flow — TicketPriceEarlyLate

## Lưu bảng phụ phí — một giao dịch Serializable (R-04-03-2, 5…23, 40, 41, 48)
```
kiểm mốc (loại, giờ, giá, trùng giờ trong cùng loại) · áp dụng thì ≥ 1 mốc
TẠO : loại phòng rồi nhóm cùng khách sạn (đọc trong giao dịch — A-145) → tên trống: «{loại phòng} · {nhóm}» (trùng thì đánh số)
      → bật: tắt bảng đang áp dụng khác của bộ ba và LƯU trước → INSERT bảng → INSERT mốc
SỬA : nạp bảng (khách sạn khác ⇒ 403) → mốc khoá ExpectedUpdatedDate → loại phòng / nhóm không đổi → tên
      → mốc gửi lên phải còn và không đổi loại → mốc vắng trong lệnh: cần quyền Delete + DC-12 → không đổi gì ⇒ dừng, không ghi
      → tắt bảng khác → bảng (UpdatedDate mới) → xoá mốc → sửa mốc → thêm mốc (mốc đổi giờ cho nhau thì xoá rồi chèn lại)
nhật ký từng trường dưới Id bảng → một EV-22 → commit
```
Lỗi: mốc khoá lệch / người khác ghi chen ⇒ ERR-STATE; vi phạm chỉ mục lọc hoặc bế tắc khi đang bật, bảng bị tắt vừa đổi ⇒ câu R-04-03-12; bế tắc khi không bật ⇒ CONCURRENT_WRITE. Bế tắc 1205 ở Lưu / Xoá thì chạy lại cả giao dịch, tối đa 3 lượt (A-213): các câu do bế tắc ở trên chỉ hiện khi hết lượt, riêng câu R-04-03-12 còn hiện khi lượt ghi thấy bảng đang áp dụng đã khác bản chụp trước lượt đầu. Mọi lỗi rollback toàn bộ.

## Xoá bảng phụ phí — Serializable (R-04-03-22/23)
nạp bảng → mốc khoá → DC-12 bảng + từng mốc (gộp theo tên) > 0 ⇒ IN_USE · ngược lại DELETE bảng + mọi mốc + nhật ký (giá trị mới trống) + EV-22.

## Đọc màn (R-04-03-25, 30)
nhóm đang Sử dụng + nhóm ngừng còn bảng → chọn nhóm (yêu cầu, không thuộc danh sách thì nhóm đầu đang có phụ phí) → bảng + mốc của nhóm → loại phòng → cách chọn mốc, phút ân hạn, giờ chuẩn. Chỉ đọc.

## Tra phụ phí — `IEarlyLatePriceLookup` (chỉ đọc, R-04-03-33…38)
```
đầu vào sai (thiếu / EalType ∉ {0,1} / RatePlanId có giá trị / thiếu ngày)      → INPUT_INVALID
loại phòng hoặc nhóm không thuộc khách sạn                                      → REF_INVALID
phút = Minutes − Hotel.MinutesBlock; phút ≤ 0                                   → INPUT_INVALID
giờ = ceil(phút / 60)
tiêu đề đang bật của bộ ba; mốc cùng EalType; không có                          → THIEU_MOC_GIO (kèm giờ, loại)
giờ > mốc lớn nhất                                                              → giá mốc lớn nhất + Notice VUOT_MOC_CAO_NHAT
chế độ 0: mốc nhỏ nhất ≥ giờ ; chế độ 1: mốc lớn nhất ≤ giờ (không có → THIEU_MOC_GIO)
giá = cột theo thứ của Date; PriceBasis = "EAL"; IsNET của mốc
```
Bên gọi cần nhiều kết quả thì dùng `LookupManyAsync` (một lượt, số truy vấn không tăng theo số lời gọi; kết quả theo đúng thứ tự); `LookupAsync` gọi lại chính hàm đó nên chỉ có một cách tính.
