# Flow — TicketPriceEarlyLate

## Sửa tiêu đề (bật / tắt) — một giao dịch (R-04-03-10…12, 40, 41)
0. Giao diện đọc lại bản ghi trước khi ghi (không đọc được ⇒ không ghi): ô Tên và công tắc người dùng chưa sửa lấy giá trị vừa đọc (R-04-03-11, R-04-03-47).
1. Nạp tiêu đề theo Id (khách sạn khác ⇒ 403; không còn ⇒ "Dữ liệu không tồn tại").
2. Từ chối đổi `RoomTypeId` / `PartnerGroupId` (R-04-03-8); kiểm trùng Tên (R-04-03-6).
3. Không đổi gì ⇒ trả bản ghi, không ghi.
4. Bật (`false → true`): đếm mốc cả hai loại = 0 ⇒ NO_ITEMS; tắt các tiêu đề đang bật khác của (khách sạn, loại phòng, nhóm), nhật ký, **lưu trước**.
5. Cập nhật tiêu đề, nhật ký từng trường, lưu, phát EV-22 một lần, commit.
6. Vi phạm chỉ mục duy nhất lọc hoặc deadlock khi đang bật ⇒ rollback toàn bộ, câu R-04-03-12.

## Thêm tiêu đề — một giao dịch Serializable (R-04-03-2, 6, 7, 9; A-145)
bắt buộc chọn → trùng Tên → TRONG giao dịch Serializable: đọc lại loại phòng rồi nhóm cùng khách sạn (khác ⇒ 403, không còn ⇒ lỗi dưới đúng ô) → INSERT (`IsActive` = false) + nhật ký từng trường + EV-22 → commit. Không có khoá ngoại ⇒ xoá loại phòng / nhóm chen giữa không để lại tiêu đề mồ côi; bế tắc 1205 ⇒ CONCURRENT_WRITE («thử lại»), không ghi.

## Xoá tiêu đề (đơn và từng dòng của lô) — Serializable (R-04-03-22/23/46)
Lô Xoá: dòng bị chặn (mốc / DC-12 chen vào giữa bước kiểm gom và giao dịch của dòng) ném `BatchRowException(câu, HAS_ITEMS | IN_USE)` — executor trả đúng câu + mã, không ghi lỗi kỹ thuật (A-145).
đếm mốc > 0 ⇒ HAS_ITEMS · DC-12 > 0 ⇒ IN_USE · ngược lại DELETE + nhật ký (giá trị mới trống) + EV-22.

## Ghi mốc (R-04-03-14…21, 24)
nạp tiêu đề cha theo điều kiện trong phạm vi khách sạn → kiểm loại, giờ, giá, trùng → ghi mốc (`IsNET` = true) + nhật ký theo cha + EV-22, một giao dịch.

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
