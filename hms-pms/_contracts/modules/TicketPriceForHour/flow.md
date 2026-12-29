# Flow — TicketPriceForHour

## Lưu bảng giá — một giao dịch Serializable (R-04-02-2, 5…23, 41, 42, 48)
```
kiểm mốc (giờ, giá, trùng giờ, ≤ 25) · áp dụng thì ≥ 1 mốc
TẠO : loại phòng rồi nhóm cùng khách sạn (đọc trong giao dịch — A-145) → tên trống: «{loại phòng} · {nhóm}» (trùng thì đánh số)
      → bật: tắt bảng đang áp dụng khác của bộ ba và LƯU trước → INSERT bảng → INSERT mốc
SỬA : nạp bảng (khách sạn khác ⇒ 403) → mốc khoá ExpectedUpdatedDate → loại phòng / nhóm không đổi → tên
      → mốc vắng trong lệnh: cần quyền Delete + DC-12 → không đổi gì ⇒ dừng, không ghi
      → tắt bảng khác → bảng (UpdatedDate mới) → xoá mốc → sửa mốc → thêm mốc
nhật ký từng trường dưới Id bảng → một EV-22 → commit
```
Lỗi: mốc khoá lệch / người khác ghi chen ⇒ ERR-STATE; vi phạm chỉ mục lọc hoặc bế tắc khi đang bật, bảng bị tắt vừa đổi ⇒ câu R-04-02-12; bế tắc khi không bật ⇒ CONCURRENT_WRITE. Mọi lỗi rollback toàn bộ.

## Xoá bảng giá — Serializable (R-04-02-21/22)
nạp bảng → mốc khoá → DC-12 bảng + từng mốc (gộp theo tên) > 0 ⇒ IN_USE · ngược lại DELETE bảng + mọi mốc + nhật ký (giá trị mới trống) + EV-22.

## Đọc màn (R-04-02-24, 29)
nhóm đang Sử dụng + nhóm ngừng còn bảng → chọn nhóm (yêu cầu, không thuộc danh sách thì nhóm đầu đang có giá) → bảng + mốc của nhóm → loại phòng → tham số, phút ân hạn. Chỉ đọc.

## Lưu tham số (R-04-02-30…33, 41, 42)
```
kiểm giá trị → trong giao dịch: nạp dòng của khách sạn
  chưa có  → thêm (nhật ký «(trống) → mới», EV-22)
  có, đổi  → cập nhật (nhật ký trường đổi, EV-22)
  có, không đổi → không ghi
sau commit → tính cảnh báo mềm:
  N có giá trị → cặp (loại phòng, nhóm) có tiêu đề bật mà không có ô giá ngày nào
  chế độ 1     → tiêu đề giá giờ bật có mốc nhỏ nhất > 1; tiêu đề phụ phí bật có một loại mốc mà mốc nhỏ nhất > 1
```

## Tra giá giờ — `IHourPriceLookup` (chỉ đọc, R-04-02-34…39)
```
thiếu loại phòng / nhóm / phút / ngày, phút < 0, RatePlanId hoặc EalType có giá trị, HotelId khác ngữ cảnh → INPUT_INVALID
loại phòng hoặc nhóm không thuộc khách sạn                                       → REF_INVALID
phút = max(0, Minutes − Hotel.MinutesBlock); giờ = ceil(phút / 60)
tiêu đề đang bật của bộ ba + mốc; không có                                       → THIEU_MOC_GIO (kèm giờ)
giờ > MaxHour:
    N trống hoặc giờ − MaxHour < N → giá mốc MaxHour, PriceBasis Hour, Notice VUOT_MOC_CAO_NHAT
    ngược lại → ô giá ngày (khách sạn, nhóm, loại phòng, Date): có → PriceBasis Day, AppliedHour trống; thiếu → THIEU_GIA
ngược lại: giờ 0 → mốc nhỏ nhất; chế độ 0: mốc nhỏ nhất ≥ giờ; chế độ 1: mốc lớn nhất ≤ giờ (không có → THIEU_MOC_GIO)
giá = cột theo thứ của Date; PriceBasis Hour; IsNET của mốc
```
Bên gọi cần nhiều kết quả thì dùng `LookupManyAsync` (một lượt, số truy vấn không tăng theo số lời gọi; kết quả theo đúng thứ tự); `LookupAsync` gọi lại chính hàm đó nên chỉ có một cách tính.
