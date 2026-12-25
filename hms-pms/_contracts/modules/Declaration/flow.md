# Flow — Declaration (Khai báo lưu trú, MOD-07)

> Luồng 6 của `16_NEW_BusinessFlow.md` §3 (K43…K50). Quy tắc chuẩn ở `_architecture/features/F-07-0n-*.md` — ở đây chỉ trích mã.

## Máy trạng thái SM-07 (`StayDeclaration.Status`)

```
            K43 (đủ dữ liệu)                      K45 Export                 K46 Confirm
   — ────────────────────────▶ Ready(1) ───────────────────▶ Exported(2) ───────────────▶ Declared(3)
   │ K43 (thiếu)                 ▲   │ K44 (thiếu lại)        │  │ K45 lỗi giấy tờ / file      │
   ▼                             │   ▼                        │  │ K47 ReportError              │ K44 (nội dung đổi) ⇒ Incomplete
 Incomplete(0) ◀─── K44 ─────────┘ Incomplete(0)              │  ▼                              │ K49 Redeclare ⇒ Ready
   ▲  K44 (đủ) ⇒ Ready                                        │ Error(4) ── K48 Retry ⇒ Ready  ▼
   └──────────── K44 (Error + thiếu) ◀────────────────────────┘          (K44: Exported + nội dung đổi ⇒ Ready)
```

| Key | Từ → đến | Ai | Quyền | Quy tắc |
|---|---|---|---|---|
| K43 | — → Incomplete \| Ready | Hệ thống (làm mới) | — | R-07-01-1, 18, 24 |
| K44 | Incomplete ↔ Ready · Error → Incomplete · Exported → Ready · Declared → Incomplete | Hệ thống / nút Làm mới | Index [AI-PROPOSED] | R-07-01-2, 19…22 |
| K45 | Ready → Exported · Exported → Exported · Exported → Error | Lễ tân | Export | R-07-02-1, 6, 8, 18 |
| K46 | Exported → Declared | Lễ tân | Confirm | R-07-03-1, 7, 8 |
| K47 | Exported → Error | Lễ tân | ReportError | R-07-03-2, 12 |
| K48 | Error → Ready | Lễ tân | Retry | R-07-03-3, 13 |
| K49 | Declared → Ready | Lễ tân | Redeclare | R-07-03-4, 14…16 |
| K50 | Declared (giữ) — dọn cột cá nhân khi hết thời hạn lưu | Hệ thống | — | F-07-06 (CHỖ CẮM — backlog) |

Mỗi lần đổi `Status` ghi MỘT dòng `StayDeclarationHistory` (R-07-01-23); `IsObsolete` đổi do làm mới ⇒ thêm dòng `OBSOLETE` (`FromStatus` trống) (R-07-01-51).

## Màn (từ đợt gộp 2026-12-13 — decisions #22–#24)

Một màn «Khai báo lưu trú» cho K43…K49: lọc chip trạng thái / «Quá hạn», chọn dòng ⇒ Xuất file (K45), Xác nhận (K46), Báo lỗi (K47), Khai báo lại (K49); Thử lại (K48) là nút dòng. Cờ `CanExport` / `CanConfirm` / `CanReportError` / `CanRetry` / `CanRedeclare` do máy chủ tính cùng luật với lệnh. «Xuất tất cả theo bộ lọc» chỉ lấy Sẵn sàng (#23). Lô đã xuất, dữ liệu cá nhân, danh sách giao công an là hộp danh sách.

## Bước làm mới chung (DeclarationRefresher)

1. Đọc phòng-đơn (trạng thái, phòng, giờ nhận thực / dự kiến, giờ trả, `StatusDateSystem`) → khách trong phòng (`CheckOutTime`, `NoIdDocument`) → khách (9 cột R-07-01-35, cùng khách sạn; khách không thấy ⇒ bỏ qua) → quốc tịch (kể cả ngừng dùng).
2. Phòng-đơn ngoài {Checkin, Checkout} ⇒ hồ sơ chưa Declared đặt `IsObsolete` (+ dòng OBSOLETE); Declared giữ (R-07-01-4, 49).
Phòng-đơn thuộc loại «Không lưu trú» (A-186, R-07-01-52): dừng sau bước 2 — không lập, không cập nhật hồ sơ; hồ sơ cũ giữ nguyên.
3. Mỗi khách (không `IsAnonymized`, R-07-01-6): nội dung (họ tên, quốc tịch, số / loại giấy tờ, giờ đến) khác ⇒ `ContentVersion` + 1 (R-07-01-16); `MissingCodes` theo R-07-01-13 + miễn tuổi R-07-01-26; trạng thái theo `DeclarationRules.Evaluate` (R-07-01-19…22).
3a. Khách đã gỡ khỏi phòng-đơn TRƯỚC khi phòng nhận phòng (R-07-01-53, 2026-12-25; `DeclarationRules.LeftBeforeArrival`: dòng đã có giờ rời, lập trước giờ nhận thực tế, và hoặc «giờ vào < giờ nhận thực tế, giờ rời ≤ giờ nhận thực tế» hoặc «giờ vào > giờ nhận thực tế, giờ rời ≤ giờ vào»): KHÔNG lập / cập nhật hồ sơ, không đọc / khoá khách đó; hồ sơ đã lỡ lập mà chưa Declared đặt `IsObsolete` (+ dòng OBSOLETE); gỡ rồi gán lại thì vẫn tính theo dòng còn hiệu lực; mọi khách đều thuộc trường hợp này ⇒ coi như không khách (bước 4). Nghi ngờ thì giữ khách (dòng đóng dấu lúc nhận phòng, dòng lập sau khi nhận phòng không bao giờ bị bỏ).
4. Không khách ⇒ một dòng thiếu khách; có khách ⇒ dòng thiếu khách `IsObsolete` (R-07-01-8, 9).
5. Hồ sơ đóng băng (`IsPersonalDataCleared` / `ErasureRequestedAt`) bỏ qua (R-07-01-36).
6. Ghi trong MỘT giao dịch RepeatableRead (TX-17).

## Xuất file (K45) — hai giao dịch mỗi lô

A: lô `Creating` + hồ sơ → Exported + lịch sử EXPORT + nhật ký → commit · đọc số giấy tờ (bộ nhớ) · dựng XML + ghi file tạm · C: kết quả lô + hồ sơ lỗi → Error. Lô `Creating` quá 15 phút ⇒ Failed (R-07-02-17).

## Ngoài phạm vi lượt này (backlog)
Bên nhận EV-03 / 04 / 08 / 19 / 20 / 25 / 27 / 28 / 29 (decisions #9) · EV-24 / EV-30 + GATE-11 + K50 (F-07-06, DEV CHỐT 3) · GATE-06 (decisions #10) · VW-15 · tác vụ nền xoá file 5 phút (decisions #11).
