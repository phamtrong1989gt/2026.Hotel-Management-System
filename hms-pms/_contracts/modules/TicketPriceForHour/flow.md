# Flow — TicketPriceForHour

## Sửa tiêu đề (bật / tắt) — một giao dịch (R-04-02-10…12, 41, 42)
0. Giao diện đọc lại bản ghi trước khi ghi (không đọc được ⇒ không ghi): ô Tên và công tắc người dùng chưa sửa lấy giá trị vừa đọc (R-04-02-11, R-04-02-48).
1. Nạp tiêu đề theo Id (khách sạn khác ⇒ 403; không còn ⇒ "Dữ liệu không tồn tại").
2. Từ chối đổi `RoomTypeId` / `PartnerGroupId` (R-04-02-8); kiểm trùng Tên (R-04-02-6).
3. Không đổi gì ⇒ trả bản ghi, không ghi.
4. Bật (`false → true`): đếm mốc = 0 ⇒ NO_ITEMS; tắt các tiêu đề đang bật khác của (khách sạn, loại phòng, nhóm), nhật ký, **lưu trước**.
5. Cập nhật tiêu đề, nhật ký từng trường, lưu, phát EV-22 một lần, commit.
6. Vi phạm chỉ mục duy nhất lọc hoặc deadlock khi đang bật ⇒ rollback toàn bộ, câu R-04-02-12.

## Thêm tiêu đề — một giao dịch Serializable (R-04-02-2, 6, 7, 9; A-145)
bắt buộc chọn → trùng Tên → TRONG giao dịch Serializable: đọc lại loại phòng rồi nhóm cùng khách sạn (khác ⇒ 403, không còn ⇒ lỗi dưới đúng ô) → INSERT (`IsActive` = false) + nhật ký từng trường + EV-22 → commit. Không có khoá ngoại ⇒ xoá loại phòng / nhóm chen giữa không để lại tiêu đề mồ côi; bế tắc 1205 ⇒ CONCURRENT_WRITE («thử lại»), không ghi.

## Xoá tiêu đề (đơn và từng dòng của lô) — Serializable (R-04-02-21/22/47)
Lô Xoá: dòng bị chặn (mốc / DC-12 chen vào giữa bước kiểm gom và giao dịch của dòng) ném `BatchRowException(câu, HAS_ITEMS | IN_USE)` — executor trả đúng câu + mã, không ghi lỗi kỹ thuật (A-145).
đếm mốc > 0 ⇒ HAS_ITEMS · DC-12 > 0 ⇒ IN_USE · ngược lại DELETE + nhật ký (giá trị mới trống) + EV-22.

## Ghi mốc (R-04-02-14…20, 23)
nạp tiêu đề cha theo điều kiện trong phạm vi khách sạn → kiểm giờ, giá, trùng → ghi mốc (`IsNET` = true) → (thêm) đọc lại cha, mất ⇒ huỷ → nhật ký theo cha + EV-22, một giao dịch.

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
