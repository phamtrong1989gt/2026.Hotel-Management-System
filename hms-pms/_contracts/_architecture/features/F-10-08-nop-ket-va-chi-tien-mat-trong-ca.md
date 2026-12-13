---
id: F-10-08
name: Nộp két và chi tiền mặt trong ca
module: ShiftCash
module_no: 10
actor: THU_NGAN — Thu ngân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.3 §2.14 §2.15 §3 K32 K33 K34 K35, doc/modules/MOD-10_ca-lam-viec/04_F08_nop-ket-va-chi-tien-mat-trong-ca.md, doc/modules/MOD-10_ca-lam-viec/01_quy-tac-chung.md, doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md, doc/modules/MOD-10_ca-lam-viec/07_nghiem-thu_F08.md, doc/modules/MOD-10_ca-lam-viec/08_diem-mo.md, A-09, A-10, A-16, A-18, A-59, A-60, A-67, A-72, Q-21, Q-66, BR-M10-001, BR-M10-002, BR-M10-003, BR-M10-005, BR-M10-006, BR-M10-007, BR-M10-010, BR-M10-014, BR-M10-015, BR-M10-016, BR-M10-017, BR-M10-018, BR-M10-065, BR-M10-066, BR-M10-067, BR-M10-068, BR-M10-069, BR-M10-070, BR-M10-071, BR-M10-072, BR-M10-075, BR-M10-079, BR-M10-080, BR-M10-081, BR-M10-082, BR-M10-094, BR-M10-103, OQ-M10-021, OQ-M10-022, SM-05, TX-14, INV-18, CF-19, CF-31, DC-08, DC-11, DC-14]
tables:
  - sql-table/ShiftCashMovement.sql | doc-ghi
  - sql-table/Shift.sql | chi-doc
  - sql-table/ShiftSetting.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EShiftCashMovementType, EShiftCashApprovalStatus, EShiftStatus, EProcessLogAction]
open: []
---

# F-10-08 — Nộp két và chi tiền mặt trong ca

## Mục tiêu
Cho chủ ca ghi khoản tiền mặt đưa ra khỏi két trong ca (nộp về két sắt, hoặc chi tiền mặt) để tiền mặt kỳ vọng khi đóng ca khớp tiền thực có trong két; huỷ khoản ghi nhầm; và cho người thứ hai xác nhận hoặc từ chối khoản chi vượt hạn mức CF-19. Khoản chi **chỉ để đối soát tiền mặt của ca**, không phải sổ chi phí, không tạo giao dịch (`Transaction`), không thuế, không hoá đơn.

Chức năng là chức năng chung của bốn key ở luồng 3 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.3 và §3), cùng cách K08, K09 chung F-06-08:

| Key | Tên | Tác nhân | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|---|
| **K32** | Ghi khoản nộp két hoặc chi tiền mặt (chi vượt hạn mức CF-19 thì Chờ xác nhận) | `THU_NGAN` | `AddCashMovement` | — → `KT.HieuLuc` · — → `KT.ChoXacNhan` | `ShiftCashMovement/Add` |
| **K33** | Huỷ khoản nộp két hoặc chi | `THU_NGAN` | `VoidCashMovement` | `KT.HieuLuc`, `KT.ChoXacNhan`, `KT.DaXacNhan` → `KT.DaHuy` | `ShiftCashMovement/Void` |
| **K34** | Xác nhận khoản chi vượt hạn mức | `QUAN_LY` | `ConfirmCashMovement` | `KT.ChoXacNhan` → `KT.DaXacNhan` | `ShiftCashMovement/Confirm` |
| **K35** | Từ chối khoản chi vượt hạn mức | `QUAN_LY` | `RejectCashMovement` | `KT.ChoXacNhan` → `KT.BiTuChoi` | `ShiftCashMovement/Reject` |

Trạng thái khoản (`KT.*`) không có cột riêng, suy ra từ hai cột: `IsVoided` bằng 1 là `KT.DaHuy`; ngược lại `ApprovalStatus` trống là `KT.HieuLuc` (Nộp két hoặc Chi không vượt hạn mức), 0 là `KT.ChoXacNhan`, 1 là `KT.DaXacNhan`, 2 là `KT.BiTuChoi`. `KT.BiTuChoi` và `KT.DaHuy` là trạng thái cuối (không key đi ra). Trạng thái khoản (`ApprovalStatus`) là khái niệm khác trạng thái của ca (`Shift.Status`, `CA.*`).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, khách sạn đã chọn (A-10, D13); quyền theo `Controller/Action` ở SSO, luồng phẳng: vai trò quản trị có tất cả quyền (A-09, D12).
- **Ghi và huỷ khoản (K32, K33):** người dùng có ca `Open` (`Status` 0, `CA.Mo`) ở khách sạn đang chọn (F-10-01). Ca `PendingClose` khoá cả ghi lẫn huỷ; ca `Closed` không nhận gì.
- **Xác nhận và từ chối (K34, K35):** khách sạn có khoản Chi `Chờ xác nhận` chưa huỷ do NGƯỜI KHÁC chi.
- Khoản Chi vượt hạn mức chỉ xuất hiện khi khách sạn đã đặt hạn mức CF-19 ở F-10-06; chưa đặt thì mọi khoản ghi thẳng.
- Không cần ngày hệ thống (ca độc lập với ngày kinh doanh, OQ-M10-017 đã đóng) và không cần giao dịch của MOD-08.

## Luồng chính
**Xem khoản** (M10-F08-VIEW)
1. Người dùng mở chức năng: hệ thống hiện bảng Khoản của ca (các khoản nộp két và chi của ca chưa đóng của CHÍNH người dùng, mới nhất trước); chưa có ca thì "Bạn chưa mở ca".
2. Bảng thứ hai Chi chờ xác nhận hiện mọi khoản Chi chưa huỷ ở trạng thái Chờ xác nhận của mọi ca chưa đóng trong khách sạn, khoản cũ nhất trước. Bấm Làm mới thì đọc lại cả hai.

**Ghi khoản — key K32 `AddCashMovement` (— → `KT.HieuLuc` hoặc `KT.ChoXacNhan`)** (M10-F08-ADD)
1. Người dùng bấm Nộp két hoặc Chi tiền mặt: hộp thoại mở (hai nút, một hộp); giao diện sinh MỘT `RequestId` cho ý định này và giữ nó khi bấm lại hoặc tải lại.
2. Nhập Số tiền, Lý do và (chỉ Nộp két, tuỳ chọn) Người nhận; biểu tượng hợp lệ báo đủ hoặc thiếu; nút Xác nhận ghi khoá khi chưa hợp lệ.
3. Bấm Xác nhận ghi: máy chủ kiểm đầu vào (R-10-08-4…6), tra `RequestId` (đã Thành công thì trả kết quả cũ, không ghi lần hai), mở TX-14: lấy khoá chia sẻ `TimeSystem`, rồi khoá độc quyền dòng `Shift` của người dùng; kiểm ca `Open`.
4. Ghi một dòng `ShiftCashMovement` với `ApprovalStatus` theo R-10-08-10 (khoản Chi lớn hơn hạn mức CF-19 ghi ở Chờ xác nhận); lõi ghi nhật ký cùng giao dịch; không tạo `Transaction`.
5. Đóng hộp thoại, nạp lại bảng Khoản của ca; khoản vượt hạn mức hiện "Khoản chi vượt hạn mức [hạn mức], chờ người thứ hai xác nhận."

**Huỷ khoản — key K33 `VoidCashMovement` (→ `KT.DaHuy`)** (M10-F08-VOID)
1. Người dùng bấm Huỷ khoản trên một dòng chưa huỷ và không Bị từ chối của ca `Open` của chính mình: hộp thoại có ô Lý do huỷ; giao diện sinh `RequestId` mới.
2. Nhập lý do huỷ (bắt buộc) rồi bấm Xác nhận huỷ.
3. Máy chủ mở TX-14, lấy khoá độc quyền dòng `Shift`; kiểm ca `Open` và khoản chưa huỷ (đã huỷ hoặc ca đã đổi thì `ERR-STATE`).
4. Đặt `IsVoided`, `VoidReason`, `UpdatedDate`, `UpdatedUser` (KHÔNG xoá dòng); lõi ghi nhật ký trước, sau và lý do; dòng hiện nhãn "Đã huỷ".

**Xác nhận hoặc từ chối khoản Chi — key K34 `ConfirmCashMovement` (`KT.ChoXacNhan` → `KT.DaXacNhan`), K35 `RejectCashMovement` (`KT.ChoXacNhan` → `KT.BiTuChoi`)** (M10-F08-CONFIRM, M10-F08-REJECT)
1. Người dùng thứ hai mở bảng Chi chờ xác nhận, chọn một dòng không phải của mình, bấm Xác nhận hoặc Từ chối: hộp thoại có ô ghi chú bắt buộc; giao diện sinh `RequestId`.
2. Máy chủ mở TX-14, lấy khoá chia sẻ `TimeSystem` rồi khoá độc quyền dòng `Shift` của khoản; kiểm khoản còn Chờ xác nhận, chưa huỷ và người thực hiện khác `CreatedUser` (đã quyết định hoặc đã huỷ thì `ERR-STATE`; trùng người chi thì chặn).
3. Xác nhận đặt `ApprovalStatus` 1, Từ chối đặt 2; ghi `DecidedByUserId`, `DecidedAt`, `DecisionNote`; lõi ghi nhật ký trước (Chờ xác nhận), sau và ghi chú.
4. Dòng rời bảng chờ; ca hết một khoản chờ; khoản Bị từ chối không còn tính vào tiền kỳ vọng.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-10-08-1 | Chức năng thuộc bốn key: K32 `AddCashMovement`, K33 `VoidCashMovement` (tác nhân `THU_NGAN`), K34 `ConfirmCashMovement`, K35 `RejectCashMovement` (tác nhân `QUAN_LY`). Mỗi key đổi trạng thái khoản theo bảng ở Mục tiêu (`KT.HieuLuc`, `KT.ChoXacNhan`, `KT.DaXacNhan`, `KT.BiTuChoi`, `KT.DaHuy`) và ghi nhật ký với đúng hành động đó. Thao tác xem không phải key. | 16_NEW_BusinessFlow §3 K32…K35, A-18 |
| R-10-08-2 | Chỉ chủ ca ghi khoản, vào ca `Open` của chính mình (`CreatedUser` là chủ ca). Người dùng chưa có ca chưa đóng thì chặn "Bạn chưa mở ca"; ca ở `PendingClose` thì chặn "Ca đang chờ duyệt đóng, chưa ghi được khoản này."; khoản gửi vào ca đã `Closed` (gọi thẳng API, hoặc ca vừa đóng trong lúc chờ khoá) bị từ chối `ERR-STATE`. Hai lần chặn bằng thông điệp ("Bạn chưa mở ca", ca chờ duyệt đóng) KHÔNG ghi gì và KHÔNG lưu theo `RequestId`; `ERR-STATE` lưu theo R-10-08-22. | BR-M10-066, BR-M10-070, BR-M10-005, INV-18 |
| R-10-08-3 | Hai loại khoản: `Type` 0 `NopKet` (tiền mặt đưa từ két sang két sắt hoặc về kế toán) và 1 `ChiTienMat` (tiền mặt chi ra kèm lý do), theo nút đã bấm; `Type` ngoài 0, 1 bị từ chối. Mỗi lần ghi tạo MỘT dòng `ShiftCashMovement` mang `HotelId` và `ShiftId` của ca, `CreatedDate`, `CreatedUser`, `IsVoided` false và `ApprovalStatus` theo R-10-08-10. | BR-M10-066, EShiftCashMovementType |
| R-10-08-4 | `Amount` bắt buộc, số nguyên đồng từ 1, tối đa 13 chữ số, không phần thập phân; sai thì khoá nút Xác nhận ghi và hiện "Số tiền phải là số nguyên lớn hơn 0." Máy chủ kiểm lại độc lập với giao diện (giá trị âm, thập phân, không phải số, quá 13 chữ số bị từ chối kèm thông điệp của chính trường, không ghi gì), trước khi lấy khoá của TX-14. | BR-M10-067, BR-M10-007, BR-M10-103, DC-11 |
| R-10-08-5 | `Reason` bắt buộc: bỏ khoảng trắng đầu và cuối rồi đếm, từ 1 đến 500 ký tự (chuỗi chỉ gồm khoảng trắng coi là trống); thiếu thì khoá nút Xác nhận ghi và hiện "Vui lòng nhập lý do."; máy chủ kiểm lại. | BR-M10-067, BR-M10-103 |
| R-10-08-6 | `Recipient` (Người nhận) chỉ có ở khoản Nộp két, không bắt buộc, bỏ khoảng trắng đầu và cuối rồi đếm, tối đa 200 ký tự; quá thì chặn "Người nhận tối đa 200 ký tự." (giao diện và máy chủ) và không đổi cách tính `TotalDrop`. Trống (kể cả toàn khoảng trắng) thì lưu NULL, không lưu chuỗi rỗng. Khoản Chi không có ô này và máy chủ TỪ CHỐI `Recipient` gửi kèm khoản Chi. | BR-M10-066, BR-M10-103, AC-M10-134, ShiftCashMovement.sql |
| R-10-08-7 | Khoản chưa huỷ tính vào tiền mặt kỳ vọng: `TotalDrop` là tổng `Amount` loại Nộp két, `TotalPayout` là tổng `Amount` loại Chi tiền mặt trừ khoản Bị từ chối, cả hai trừ vào `ExpectedCash` (`OpeningCash` cộng `TotalCashIn` trừ `TotalCashOut` trừ `TotalDrop` trừ `TotalPayout`). `ExpectedCash` của ca chưa đóng được tính ra mỗi lần xem, không lưu; ca `Closed` lưu giá trị lúc đóng. Nộp két không áp hạn mức. | BR-M10-068, BR-M10-010, LF-M10-01 |
| R-10-08-8 | Chi tiền mặt và Nộp két KHÔNG tạo `Transaction`, không thuế, không hoá đơn, không vào báo cáo doanh thu hay chi phí, không chuyển tiền giữa các ca; hộp thoại Chi tiền mặt ghi "Khoản chi chỉ để đối soát tiền mặt của ca, không thay chứng từ chi." | BR-M10-017, BR-M10-068, OQ-M10-010 (đã đóng) |
| R-10-08-9 | Đếm mù: hệ thống KHÔNG so `Amount` với tiền kỳ vọng và các màn của chức năng KHÔNG hiện tổng nộp két, tổng chi hay tiền kỳ vọng của ca chưa đóng cho chủ ca (chỉ từng khoản); ngoại lệ duy nhất là kết quả lệnh Xem chênh lệch ở F-10-02. **Đổi 2026-12-11, decisions Shift #38:** thêm ngoại lệ — tiền mặt kỳ vọng của ca ĐANG MỞ hiện cho chủ ca ở khối đóng ca; các màn của chức năng này vẫn không hiện tổng. **Đổi 2026-12-13, A-181 (thay câu «các màn … không hiện tổng» cho riêng hộp M2):** hộp ghi khoản hiện «Trong két phải có» (tiền mặt kỳ vọng) và «Còn lại sau khi nộp / chi» cho người đọc được phiếu đóng ca (quyền `Shift/Close`), cảnh báo mềm khi số nhập lớn hơn số đó — KHÔNG chặn, máy chủ vẫn KHÔNG so `Amount` với tiền kỳ vọng. | BR-M10-065, BR-M10-068 |
| R-10-08-10 | Hạn mức CF-19 (`ShiftSetting.PayoutApprovalLimit`): khoản Chi có `Amount` lớn hơn hạn mức (bằng hạn mức thì không vượt) KHÔNG bị chặn: ghi với `ApprovalStatus` 0 (Chờ xác nhận) và hiện "Khoản chi vượt hạn mức [hạn mức], chờ người thứ hai xác nhận." Khoản Chi không vượt, mọi khoản khi CF-19 trống (hoặc chưa có dòng `ShiftSetting`) và mọi khoản Nộp két ghi thẳng với `ApprovalStatus` trống. Hạn mức xét theo từng khoản, không cộng dồn trong ca (báo cáo bàn giao ca liệt kê từng khoản Chi để quản lý thấy khoản chia nhỏ). **Đổi 2026-12-13, A-181:** hộp ghi khoản Chi cảnh báo NGAY khi số nhập vượt hạn mức, trước khi ghi (`GetContext` trả `PayoutApprovalLimit`); thông điệp sau khi ghi giữ nguyên. | BR-M10-079, OQ-M10-020 (đã đóng), CF-19, XF-12 bước 6, D34 |
| R-10-08-11 | Khoản Chờ xác nhận VẪN tính vào `TotalPayout` và `ExpectedCash` vì tiền đã ra khỏi két. Khoản Đã xác nhận tính vào `ExpectedCash` như khoản ghi thẳng [CẦN XÁC NHẬN: OQ-M10-021]. | BR-M10-079, BR-M10-081, BR-M10-010 |
| R-10-08-12 | Huỷ khoản (K33) chỉ cho CHỦ CA, khi ca `Open` (khoá khi `PendingClose`) và khoản chưa huỷ, không Bị từ chối: tức khoản ở `KT.HieuLuc`, `KT.ChoXacNhan` hoặc `KT.DaXacNhan`. `VoidReason` bắt buộc từ 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối; trống thì khoá nút Xác nhận huỷ và hiện "Vui lòng nhập lý do huỷ." | BR-M10-069, BR-M10-103, 16_NEW_BusinessFlow §3 K33 |
| R-10-08-13 | Huỷ đặt `IsVoided` true, ghi `VoidReason`, `UpdatedDate`, `UpdatedUser`; KHÔNG xoá dòng. Khoản đã huỷ không tính vào `TotalDrop` hay `TotalPayout` nhưng vẫn hiện trong danh sách và báo cáo bàn giao ca kèm nhãn "Đã huỷ" và lý do huỷ. | BR-M10-069, BR-M10-068 |
| R-10-08-14 | Huỷ lần hai một khoản, hoặc huỷ khoản Bị từ chối, hoặc khoản thuộc ca đã đổi trạng thái: `ERR-STATE`. Huỷ khoản đang Chờ xác nhận được phép: khoản đã huỷ không còn là khoản chờ nên không chặn Đóng ca. | BR-M10-069, BR-M10-075, BR-M10-015 |
| R-10-08-15 | Xác nhận (K34) và Từ chối (K35) do NGƯỜI THỨ HAI: người thực hiện PHẢI khác người chi (`CreatedUser`); trùng thì chặn "Người xác nhận phải khác người chi." và nút khoá trên dòng của chính người dùng (máy chủ kiểm kể cả gọi thẳng API). Ràng buộc `CK_ShiftCashMovement_Decision` (`DecidedByUserId` khác `CreatedUser`) là lưới an toàn ở CSDL. Giai đoạn 1 luồng phẳng: máy chủ chỉ kiểm khác người chi, không kiểm vai trò Quản lý (quyền do SSO cấu hình sau, D12). | BR-M10-080, BR-M10-082, D12, ShiftCashMovement.sql |
| R-10-08-16 | Cả hai bắt buộc ghi chú `DecisionNote` từ 1 đến 500 ký tự (sau khi bỏ khoảng trắng đầu và cuối); thiếu thì khoá nút và hiện "Vui lòng nhập ghi chú." Chỉ khoản đang Chờ xác nhận và chưa huỷ mới quyết định được: khoản đã quyết định, đã huỷ hoặc ca đã đổi thì `ERR-STATE`. | BR-M10-080, BR-M10-103 |
| R-10-08-17 | Xác nhận đặt `ApprovalStatus` 1, Từ chối đặt 2; ghi `DecidedByUserId`, `DecidedAt` (giờ UTC+7), `DecisionNote`. Sau Xác nhận khoản vẫn tính vào `ExpectedCash`, ca hết một khoản chờ. Sau Từ chối khoản KHÔNG còn tính vào `TotalPayout` và `ExpectedCash`: tiền đã ra khỏi két mà quản lý không công nhận nên hiện thành chênh lệch thiếu khi đóng ca, chủ ca giải trình bằng `DifferenceReason` và chênh lệch vượt CF-05 vẫn cần người thứ hai duyệt [CẦN XÁC NHẬN: OQ-M10-021]. | BR-M10-080, BR-M10-081, OQ-M10-021 |
| R-10-08-18 | Khoản Bị từ chối vẫn hiện trong danh sách và báo cáo bàn giao ca kèm nhãn "Bị từ chối" và ghi chú; không huỷ được và không đổi trạng thái nữa (`KT.BiTuChoi` là trạng thái cuối). Ràng buộc `CK_ShiftCashMovement_Void` không cho khoản Bị từ chối có `IsVoided` bằng 1. | BR-M10-081, BR-M10-069, ShiftCashMovement.sql |
| R-10-08-19 | Hai hành động `M10-F08-CONFIRM` (K34) và `M10-F08-REJECT` (K35) là hành động nhạy cảm có quyền riêng (cùng ba mã nhạy cảm khác của module: đóng cưỡng bức, duyệt, từ chối chênh lệch): bắt buộc ghi chú và có nhật ký trước và sau. Ở PMS đăng ký thành hai quyền `ShiftCashMovement/Confirm` và `ShiftCashMovement/Reject` ở SSO (A-09); việc cấp mặc định (cùng vai trò duyệt chênh lệch ca theo `inherit_from`, hay không cấp mặc định `default: deny`) chờ OQ-M10-022. | BR-M10-018, BR-M10-080, OQ-M10-022, A-09 |
| R-10-08-20 | Ghi khoản, Huỷ khoản, Xác nhận và Từ chối là MỘT đơn vị nguyên tử chạy trong TX-14: lấy khoá chia sẻ `TimeSystem` của khách sạn trước, rồi khoá độc quyền dòng `Shift`; Đóng ca đang chạy thì lệnh chờ rồi nhận `ERR-STATE` nếu ca đã `Closed` hoặc `PendingClose`. Nhờ vậy mọi khoản ghi trước khi Đóng ca lấy khoá đều nằm trong số liệu đóng ca và không có khoản nào ghi vào ca đã đóng. Hoặc mọi bước thành công hoặc không đổi gì. | BR-M10-070, BR-M10-015, TX-14, INV-18 |
| R-10-08-21 | Ca `Closed` bất biến: KHÔNG ghi, huỷ, xác nhận hay từ chối khoản của ca `Closed`; sau khi ca `Closed` khoản chỉ đọc và hiện ở báo cáo bàn giao ca (khoản Nộp két ở khối 5a, khoản Chi ở khối 5b, F-10-05); chủ ca không còn ca chưa đóng nên chức năng hiện "Bạn chưa mở ca". | BR-M10-005, BR-M10-071, BR-M10-045 |
| R-10-08-22 | Bốn lệnh mang `RequestId` (DC-08): giao diện sinh MỘT lần cho mỗi ý định (mở hộp thoại), giữ khi bấm lại, gửi lại hoặc tải lại. Máy chủ tra `RequestId` TRƯỚC khi lấy khoá độc quyền dòng `Shift`: gửi lại cùng `RequestId` sau khi lần đầu đã commit trả kết quả lần đầu (`ERR-DUP`), không ghi lần hai. Chỉ kết quả Thành công và `ERR-STATE` được lưu theo (`HotelId`, `RequestId`) ở `CommandRequest`; `ERR-BUSY` và mọi từ chối khác (chặn "Bạn chưa mở ca", chặn người xác nhận, đầu vào sai) KHÔNG lưu nên gửi lại vẫn chạy; sau `ERR-STATE` giao diện sinh `RequestId` mới. | BR-M10-014, DC-08, INV-19 |
| R-10-08-23 | Lệnh chờ khoá chia sẻ `TimeSystem` mà Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ quá thời hạn chờ (CF-31 cộng 5 giây; đọc `Hotel.GateRunTimeoutSeconds` qua VW-07, MOD-10 không tự đặt thời hạn) thì trả `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút", không ghi gì, giữ hộp thoại và giá trị đã nhập. Chức năng KHÔNG phát sinh `ERR-DAY` (ca không so ngày hệ thống). | BR-M10-015, CF-31, VW-07, OQ-M10-017 (đã đóng) |
| R-10-08-24 | Bảng Khoản của ca chỉ hiện khoản của ca chưa đóng của CHÍNH người dùng (cột: Mã khoản, Giờ ghi, Loại, Số tiền, Lý do, Trạng thái Hiệu lực hoặc Đã huỷ, Trạng thái xác nhận trống, Chờ xác nhận, Đã xác nhận hoặc Bị từ chối, Lý do huỷ); chưa có ca thì "Bạn chưa mở ca". Luồng phẳng: mọi người dùng xem được khoản của mọi ca qua báo cáo bàn giao ca. | BR-M10-071, D12 |
| R-10-08-25 | Bảng Chi chờ xác nhận của khách sạn đang chọn hiện mọi khoản Chi chưa huỷ ở trạng thái Chờ xác nhận của mọi ca chưa đóng, sắp theo `CreatedDate` tăng dần (khoản cũ nhất trước), cột Mã khoản, Chủ ca, Giờ ghi, Số tiền, Lý do; mọi người dùng vào được chức năng đều xem được; nút Xác nhận và Từ chối khoá trên dòng của chính người dùng. | BR-M10-082, DC-14, D12 |
| R-10-08-26 | Hai bảng phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14): mặc định 50 dòng mỗi trang, tối đa 100, kèm tổng số dòng khớp bộ lọc; không có truy vấn trả toàn bộ. Thứ tự mặc định của bảng Khoản của ca là `CreatedDate` giảm dần rồi `Id` giảm dần [AI đề xuất]. | BR-M10-072, DC-14 |
| R-10-08-27 | Dấu vết sau lần đếm đầu: sau lần Xem chênh lệch đầu của chủ ca (`Shift.FirstCountedAt`) chủ ca vẫn ghi và huỷ khoản được, nhưng danh sách khoản và báo cáo bàn giao ca đánh dấu theo từng thao tác: dòng ghi có `CreatedDate` sau `FirstCountedAt` mang nhãn "Ghi sau lần đếm đầu"; khoản đã huỷ có `UpdatedDate` sau `FirstCountedAt` mang nhãn "Huỷ sau lần đếm đầu" (ghi trước mốc rồi huỷ sau mốc chỉ mang nhãn huỷ; vừa ghi vừa huỷ sau mốc mang cả hai nhãn). Dấu tính ra khi hiển thị, không lưu cột; ca chưa có `FirstCountedAt` không có dấu; các khoản này đếm vào kiểm NA-13 (c1) ở F-10-07. | BR-M10-094, BR-M10-095, OQ-M10-031 (đã đóng) |
| R-10-08-28 | Mọi lệnh và truy vấn mang `HotelId`; máy chủ đối chiếu `HotelId` của ca và của khoản với `HotelId` của lệnh, từ chối khi sai, kể cả gọi thẳng API. Máy chủ kiểm đầu vào của mọi lệnh ghi độc lập với giao diện, TRƯỚC khi lấy khoá. | BR-M10-001, BR-M10-103, A-10 |
| R-10-08-29 | Mọi thời điểm (`CreatedDate`, `DecidedAt`, `UpdatedDate`) là giờ máy chủ theo giờ Việt Nam UTC+7, không có cột múi giờ; mọi số tiền là VND, lưu `decimal(15,2)` và làm tròn về đồng nguyên, hiển thị có dấu phân cách hàng nghìn. | BR-M10-006, BR-M10-007, D28 |
| R-10-08-30 | Nhật ký ghi ở `adm.Log` của lõi (A-67) trong cùng giao dịch với dữ liệu nghiệp vụ, kèm `HotelId`, người thực hiện và thời điểm. K32: hành động `AddCashMovement`, ghi một dòng thao tác kèm loại, số tiền, lý do và trạng thái `KT` ban đầu; `ObjectType` / `ObjectId` là chức năng / khoản, `DepartmentId` là khách sạn. Lõi từ chối ghi thì giao dịch rollback; không có bảng `AuditLog`. Các cột của khoản không chứa bảy cột cá nhân của `Customer`; `Reason`, `Recipient`, lý do và ghi chú là chữ nhân viên nhập, ghi nguyên văn theo SRS nên quy tắc "đã đổi" của Q-62 không áp. | BR-M10-016, A-67, Q-58, Q-62 |
| R-10-08-31 | K33, K34, K35 ghi nhật ký với đúng hành động `VoidCashMovement`, `ConfirmCashMovement`, `RejectCashMovement` kèm giá trị trước và giá trị sau, MỘT dòng mỗi trường đổi, `Action` = "trường: cũ → mới": K33 `IsVoided` (false → true) và `VoidReason` (lý do huỷ); K34 và K35 `ApprovalStatus` (Chờ xác nhận → Đã xác nhận hoặc Bị từ chối), `DecidedByUserId`, `DecisionNote` (ghi chú); `Amount` và `Reason` của khoản giữ nguyên nên không có dòng. | BR-M10-016, BR-M10-069, BR-M10-080, A-67 |
| R-10-08-32 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi ghi khoản (`CreatedUser` là chủ ca); `UpdatedDate`, `UpdatedUser` là thời điểm và người HUỶ khoản, để trống cho tới khi huỷ (xác nhận và từ chối ghi ở `DecidedAt`, `DecidedByUserId`, không đổi `UpdatedDate`); người dùng không nhập. Không có dữ liệu khởi tạo. Chốt cuối ở CSDL: `CK_ShiftCashMovement_Type`, `_ApprovalStatus` (chỉ khoản Chi), `_Amount`, `_Reason`, `_Recipient` (chỉ Nộp két), `_Void`, `_Decision`. | BR-M10-066, A-59, Q-66, ShiftCashMovement.sql |
| R-10-08-33 | Ô Người nhận của khoản Nộp két hiện ở khối 5a của báo cáo bàn giao ca (F-10-05) để phía két sắt hoặc kế toán đối chiếu; không đổi cách tính `TotalDrop`. | BR-M10-066 |
| R-10-08-34 | Điểm nối với Đóng ca (F-10-02): Xem chênh lệch và Đóng ca bị chặn khi ca còn khoản Chi Chờ xác nhận chưa huỷ "Còn [n] khoản chi tiền mặt chờ xác nhận, chưa đóng được ca. Hãy nhờ người thứ hai xác nhận hoặc huỷ khoản."; kiểm lại trong TX-14. Chức năng này làm khoản thôi là khoản chờ bằng ba đường: Xác nhận, Từ chối hoặc Huỷ. | BR-M10-075, LF-M10-02 bước 3 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] trừ `ERR-STATE`, `ERR-DUP`, `ERR-BUSY` (mã của hợp đồng). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Amount` rỗng, không phải số nguyên từ 1, quá 13 chữ số | AMOUNT_INVALID | "Số tiền phải là số nguyên lớn hơn 0.", khoá nút, không ghi |
| `Reason` rỗng hoặc quá 500 ký tự | REQUIRED / LENGTH | "Vui lòng nhập lý do.", khoá nút, không ghi |
| `Recipient` quá 200 ký tự, hoặc gửi kèm khoản Chi | RECIPIENT_INVALID | "Người nhận tối đa 200 ký tự."; máy chủ từ chối `Recipient` của khoản Chi, không ghi |
| `Type` ngoài 0, 1 | TYPE_INVALID | Từ chối, không ghi |
| Người dùng chưa có ca chưa đóng | CA_CHUA_MO | Chặn "Bạn chưa mở ca"; không lưu theo `RequestId` |
| Ca đang `PendingClose` (ghi hoặc huỷ) | CA_CHO_DUYET | Chặn "Ca đang chờ duyệt đóng, chưa ghi được khoản này."; không lưu theo `RequestId` |
| Ca đã `Closed` hoặc `PendingClose` lúc lấy khoá; khoản đã huỷ hoặc đã quyết định; huỷ khoản Bị từ chối | ERR-STATE | "Trạng thái của ca đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại."; không ghi; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Huỷ khoản thiếu lý do huỷ | VOID_REASON_REQUIRED | "Vui lòng nhập lý do huỷ.", khoá nút, không ghi |
| Người xác nhận hoặc từ chối trùng người chi | SAME_USER | Chặn "Người xác nhận phải khác người chi."; nút khoá trên dòng của chính người dùng; không lưu theo `RequestId` |
| Xác nhận hoặc từ chối thiếu ghi chú | DECISION_NOTE_REQUIRED | "Vui lòng nhập ghi chú.", khoá nút, không ghi |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên."; không ghi lần hai |
| Chờ khoá `TimeSystem` quá (CF-31 cộng 5 giây) | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ hộp thoại và giá trị đã nhập; không lưu theo `RequestId` |
| Ca hoặc khoản thuộc khách sạn khác, hoặc `HotelId` lệch | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Khoản hoặc ca không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Sửa số tiền hoặc xoá khoản | NOT_SUPPORTED | Không có thao tác sửa và xoá khoản; muốn sửa thì huỷ rồi ghi lại; từ chối nếu gọi thẳng API [AI đề xuất] |

## Phạm vi dữ liệu & quyền
- Chủ ca (`THU_NGAN`) thấy và huỷ khoản của ca chưa đóng của chính mình; Quản lý (`QUAN_LY`) xác nhận hoặc từ chối khoản Chi của người khác trong khách sạn đang mở; không thấy khoản của khách sạn khác (A-10). Luồng phẳng: mọi người dùng vào được chức năng đều xem được hai bảng (D12); điều kiện "khác người chi" vẫn do máy chủ kiểm (R-10-08-15).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K32 `ShiftCashMovement/Add`, K33 `ShiftCashMovement/Void`, K34 `ShiftCashMovement/Confirm`, K35 `ShiftCashMovement/Reject`; màn xem danh sách và hộp xem khoản là thao tác chỉ xem, không phải key (tên `ShiftCashMovement/Index`, `ShiftCashMovement/Detail` [AI đề xuất]). Mã truy vết SRS (không dùng làm tên quyền): M10-F08-VIEW, -ADD, -VOID, -CONFIRM, -REJECT.
- K34 và K35 là hành động nhạy cảm (R-10-08-19); cách cấp mặc định chờ OQ-M10-022.
- Khoản của ca `Closed` đọc ở báo cáo bàn giao ca (F-10-05), không ở chức năng này.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ShiftCashMovement` | SELECT | `Id`, `ShiftId`, `Type`, `Amount`, `Reason`, `Recipient`, `IsVoided`, `VoidReason`, `ApprovalStatus`, `DecidedByUserId`, `DecidedAt`, `DecisionNote`, `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` (lọc `HotelId`, `ShiftId` hoặc `ApprovalStatus`) |
| `ShiftCashMovement` | INSERT | `HotelId`, `ShiftId`, `Type`, `Amount`, `Reason`, `Recipient` (chỉ Nộp két, trống lưu NULL), `IsVoided` (false), `ApprovalStatus` (trống hoặc 0), `CreatedDate`, `CreatedUser` — K32 |
| `ShiftCashMovement` | UPDATE | K33: `IsVoided`, `VoidReason`, `UpdatedDate`, `UpdatedUser`; K34 và K35: `ApprovalStatus` (1 hoặc 2), `DecidedByUserId`, `DecidedAt`, `DecisionNote`; không DELETE |
| `Shift` | SELECT | `Id`, `HotelId`, `UserId`, `Status`, `FirstCountedAt` — tìm ca chưa đóng của người dùng, kiểm `Status`, lấy khoá độc quyền dòng `Shift` (TX-14), tính dấu "Ghi sau lần đếm đầu"; KHÔNG ghi cột nào của `Shift` (`ExpectedCash` tính ra khi xem) |
| `ShiftSetting` | SELECT | `HotelId`, `PayoutApprovalLimit` (CF-19) — chọn Chờ xác nhận hay ghi thẳng |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) qua VW-07 — thời hạn chờ khoá |
| `TimeSystem` | SELECT | chỉ lấy khoá chia sẻ dòng của khách sạn trong TX-14, không đọc ngày |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| `Transaction` | Không đụng | Nộp két và Chi tiền mặt không tạo giao dịch (R-10-08-8) |
| Nhật ký của lõi (`adm.Log`) | INSERT do lõi | nhật ký thao tác (hành động `AddCashMovement`, `VoidCashMovement`, `ConfirmCashMovement`, `RejectCashMovement`) và nhật ký đổi giá trị từng trường (A-67), cùng giao dịch; lỗi ghi thì rollback |

Hoá đơn (MOD-09, bảng đã có ở `sql-table/`, A-74) và báo cáo (MOD-15, không có bảng riêng) không liên quan chức năng này vì khoản không phải giao dịch. Chức năng KHÔNG phát hay nhận sự kiện (không dùng outbox của lõi, A-55).

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` với `confirmWithNote`, `detail-dialog`, `g-tabs`, `g-note`, `g-empty-state` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`, `detail-dialog.md`); cột, ô, nút và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F08_nop-ket-va-chi-tien-mat-trong-ca`). **SRS chỉ mô tả bằng chữ (hai bảng, các hộp thoại), không có mockup**, nên bố cục là thiết kế mới của AI (D10). Hai bảng cùng một trang chưa có tiền lệ ở khung (chưa kiểm template hai lưới phân trang riêng trong một trang): xem UI-10-08-1.

**Đổi 2026-12-13 (A-181, dev «chốt cả gói») — khối này THAY phần M1…M5 bên dưới ở chỗ nói khác.**
- **Chữ trên màn:** «Nộp két» đổi thành **«Nộp quỹ»** (mã `NopKet`, cột và enum giữ nguyên).
- **M1 bỏ trang riêng và mục menu.** Mọi việc làm ở trang «Ca làm việc»: khối «Trong ca» có nút `Nộp quỹ`, `Chi tiền mặt`, `Huỷ`, bấm dòng để xem (M5). Đường dẫn cũ `shift-cash-movement` chuyển về `shift`, `…/pending` chuyển về `shift?view=payouts`.
- **Chi chờ xác nhận:** nút `Chi chờ xác nhận (n)` cạnh `Chờ duyệt`, CHỈ hiện khi n > 0, mở HỘP (bảng gọn: Chủ ca, Giờ ghi, Số tiền, Lý do, nút Xem · Xác nhận · Từ chối; khoản của mình ghi «Của bạn»). Người duyệt cần quyền vào «Ca làm việc».
- **M2:** đầu thân «Trong két phải có» (quyền `Shift/Close`); ô Số tiền đứng đầu; «Còn lại sau khi nộp / chi»; cảnh báo mềm vượt tiền trong két / vượt hạn mức; Nộp quỹ có nút «Nộp phần vượt tiền đầu ca», Người nhận, lý do điền sẵn; Chi có ô «Chi cho ai, việc gì» và câu R-10-08-8 chữ nhỏ; nút chính mang số tiền («Chi 200.000 đ»). Bỏ dải «Ca của bạn mở lúc».
- **Khối «Trong ca»:** giờ trên, ngày dưới (vẫn đủ dd/MM/yyyy); chữ trạng thái chỉ khi bất thường; khoản đã huỷ hoặc bị từ chối gạch số.
- **M3, M4:** tiêu đề nêu loại và số tiền («Huỷ khoản chi 200.000 đ?»); ô của hộp huỷ nhãn «Lý do huỷ».

**Màn và luồng.** M1 Trang Nộp két và chi tiền mặt (`list`, hai tab ở đầu trang: **Khoản của ca** và **Chi chờ xác nhận (n)**; mỗi tab một lưới phân trang riêng) → bấm **Nộp két** hoặc **Chi tiền mặt** → M2 Hộp ghi khoản (`form-dialog`, `dialog-md`, một hộp cho hai loại) → bấm `Huỷ khoản` trên dòng ở tab 1 → M3 Hộp huỷ khoản (`confirm` có ghi chú bắt buộc, `confirmWithNote`) → bấm `Xác nhận` hoặc `Từ chối` trên dòng ở tab 2 → M4 Hộp xác nhận hoặc từ chối khoản chi (`confirm` có ghi chú bắt buộc, `confirmWithNote`) → bấm đúp dòng hoặc nút `Xem` → M5 Hộp xem khoản (`detail-dialog`, `dialog-xl`, chỉ đọc). Không có nút Sửa và Xoá khoản.

**M1 — Trang Nộp két và chi tiền mặt.** Đầu trang là hàng tab (không `g-header` tiêu đề riêng). **Tab 1 "Khoản của ca"**: nút `Nộp két` và `Chi tiền mặt` (chính), `Làm mới`; hai nút khoá khi người dùng không có ca `Open` hoặc ca ở `PendingClose` (tooltip "Bạn chưa mở ca" hoặc "Ca đang chờ duyệt đóng, chưa ghi được khoản này."). Lưới (8 cột hiện mặc định): STT · Mã khoản · Giờ ghi (dd/MM/yyyy HH:mm) · Loại (pill xám có biểu tượng: "Nộp két", "Chi tiền mặt") · Số tiền (phân cách nghìn, `price` không tô đỏ) · Lý do (xuống dòng, `title` xem đủ) · Trạng thái (pill: "Hiệu lực" xám trung tính; "Đã huỷ" xám, chữ gạch; chữ phụ nhỏ "Ghi sau lần đếm đầu" hoặc "Huỷ sau lần đếm đầu" khi có dấu) · Xác nhận (pill: "Chờ xác nhận" cam, "Đã xác nhận" xanh, "Bị từ chối" đỏ; ô trống hiện "—"). Cột ẩn mặc định: Người nhận, Lý do huỷ. Không có hàng tổng ở chân bảng (đếm mù, R-10-08-9). Sắp mặc định `CreatedDate` giảm dần; phân trang 50 dòng. Cột tác vụ: `Huỷ khoản` (nút biểu tượng, chỉ trên dòng chưa huỷ và không Bị từ chối của ca `Open` của chính người dùng; khoá khi ca `PendingClose`), `Xem`. Rỗng chưa có ca: `g-empty-state` "Bạn chưa mở ca" + nút "Mở ca" (đi tới F-10-01) [AI đề xuất]; rỗng có ca nhưng chưa có khoản: "Ca này chưa có khoản nộp két hay chi tiền mặt" + hai nút ghi; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại". Hàng tìm ở tiêu đề cột: Loại (chọn), Xác nhận (chọn), Giờ ghi (khoảng ngày).

**Tab 2 "Chi chờ xác nhận (n)"** (n là số khoản đếm qua endpoint `Count`): lưới STT · Mã khoản · Chủ ca (tên hiển thị) · Giờ ghi · Số tiền · Lý do; sắp `CreatedDate` tăng dần (cũ nhất trước); phân trang 50 dòng. Cột tác vụ: `Xác nhận` (biểu tượng dấu tích) và `Từ chối` (biểu tượng huỷ), khoá trên dòng của chính người dùng (tooltip "Người xác nhận phải khác người chi."), `Xem`. Rỗng: "Không có khoản chi nào chờ xác nhận"; lỗi tải: "Thử lại". Tab hiện số đếm kể cả khi người dùng đang ở tab 1.

**M2 — Hộp ghi khoản (`dialog-md`).** Tiêu đề "Nộp két" hoặc "Chi tiền mặt" theo nút đã bấm; đầu thân dải chỉ đọc "Ca của bạn mở lúc [dd/MM/yyyy HH:mm]". Ô: **Số tiền*** (ô số nguyên, phân cách nghìn, hậu tố "₫", tối đa 13 chữ số), **Lý do*** (nhiều dòng, ≤ 500, đếm ký tự), **Người nhận** (chữ, ≤ 200; CHỈ ở Nộp két, không có dấu *). Ở Chi tiền mặt có `g-note` thông tin: "Khoản chi chỉ để đối soát tiền mặt của ca, không thay chứng từ chi." Lỗi chặn ("Bạn chưa mở ca", "Ca đang chờ duyệt đóng, chưa ghi được khoản này.", `ERR-STATE`, `ERR-BUSY`) hiện `g-note` tông lỗi ở đầu thân, giữ mọi giá trị, mở lại nút. Nút: `Xác nhận ghi` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Hủy` (luôn hiện), biểu tượng hợp lệ; KHÔNG có "Lưu và thêm mới". Ghi thành công: đóng hộp, nạp lại tab 1, toast "Đã ghi khoản"; khoản vượt hạn mức hiện toast cảnh báo "Khoản chi vượt hạn mức [hạn mức], chờ người thứ hai xác nhận." (UI-10-08-6).

**M3 — Hộp huỷ khoản.** Tiêu đề "Huỷ khoản [Mã]?"; thân: `g-note` hậu quả "Khoản không còn tính vào tiền mặt kỳ vọng của ca; dòng vẫn nằm trong danh sách với nhãn 'Đã huỷ' và không khôi phục được"; khung `ct-info` (Loại, Số tiền, Lý do, Giờ ghi); ô ghi chú bắt buộc (≤ 500; nhãn ô của hộp là "Ghi chú", nội dung là lý do huỷ — UI-10-08-3); nút `Xác nhận huỷ` (khoá khi lý do trống hoặc đang xử lý) và `Hủy`. Lỗi API giữ hộp và lý do đã gõ.

**M4 — Hộp xác nhận hoặc từ chối khoản chi.** Tiêu đề "Xác nhận khoản chi [Mã]?" hoặc "Từ chối khoản chi [Mã]?"; thân: `g-note` hậu quả (xác nhận, tông thông tin: "Khoản vẫn tính vào tiền mặt kỳ vọng của ca."; từ chối, tông cảnh báo: "Khoản không còn tính vào tiền mặt kỳ vọng: khi đóng ca số tiền này hiện thành chênh lệch thiếu và chủ ca phải giải trình."); khung `ct-info` (Chủ ca, Số tiền, Lý do, Giờ ghi, hạn mức CF-19 đã vượt); ô ghi chú bắt buộc (≤ 500); nút `Xác nhận chi` hoặc `Xác nhận từ chối` (từ chối dùng tông nguy hiểm) và `Hủy`. Người thực hiện là người chi: nút ở dòng đã khoá nên hộp không mở được; gọi thẳng API vẫn bị chặn "Người xác nhận phải khác người chi."

**M5 — Hộp xem khoản (`dialog-xl`, chỉ đọc, footer `Đóng`).** Đầu hộp: tiêu đề "Khoản [Mã] · [Loại]" kèm hai pill trạng thái, nút `Lịch sử` (nhật ký lõi của khoản). Thân: `ct-info layout="table" bordered` hai cột theo nhóm, ô rỗng "—": **Khoản** (Mã, Loại, Số tiền, Lý do, Người nhận chỉ ở Nộp két, Giờ ghi, Người chi); **Trạng thái** (Trạng thái, Xác nhận, dấu "Ghi sau lần đếm đầu" nếu có); **Quyết định** (Người quyết định, Giờ quyết định, Ghi chú; chỉ khi đã xác nhận hoặc từ chối); **Huỷ** (Lý do huỷ, Người huỷ, Giờ huỷ, dấu "Huỷ sau lần đếm đầu" nếu có; chỉ khi đã huỷ). Nạp: `g-skeleton`; khoản không còn: "Dữ liệu không tồn tại"; lỗi nạp: "Thử lại".

**Hình phác (M1 tab 1 / M2).**
```
 M1  [ Khoản của ca ]  Chi chờ xác nhận (2)                  [Nộp két] [Chi tiền mặt] [Làm mới]
 STT Mã   Giờ ghi          Loại        Số tiền   Lý do            Trạng thái   Xác nhận
  1  M12  21/11 16:50      Nộp két     200.000   Nộp về két sắt    Hiệu lực     —       [Xem][Huỷ khoản]
  2  M13  21/11 17:15      Chi tiền    800.000   Mua văn phòng     Hiệu lực     Chờ xác nhận [Xem][Huỷ khoản]
                           mặt                   phẩm  (Ghi sau lần đếm đầu)

 M2 (md)  Chi tiền mặt                          Ca của bạn mở lúc 21/11/2026 08:00
  (i) Khoản chi chỉ để đối soát tiền mặt của ca, không thay chứng từ chi.
  Số tiền* [ 800.000 ] ₫      Lý do* [ Mua văn phòng phẩm                    ] 0/500
                                                     [Hủy] [Xác nhận ghi]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-10-08-1 | Một trang `list` hai tab (Khoản của ca; Chi chờ xác nhận kèm số đếm), mỗi tab một lưới phân trang riêng; hai bảng của SRS đúng nghĩa hai nguồn dữ liệu. Chưa kiểm template hai lưới phân trang riêng trong cùng trang | Hai mục menu độc lập (hai màn `list`): đúng khung hơn nhưng người xác nhận phải đổi mục; hoặc một trang `analytics-dashboard` có hai `readonly-table` tương tác (lưới nhỏ, không có chọn nhiều dòng) |
| UI-10-08-2 | Hai nút `Nộp két` và `Chi tiền mặt` mở CÙNG hộp M2 (`Type` cố định theo nút, tiêu đề và `g-note` đổi theo loại), đúng SRS ("hai nút, một hộp thoại") | Một nút `Ghi khoản` và ô chọn Loại trong hộp: ít nút hơn nhưng thêm một thao tác và lệch chữ SRS |
| UI-10-08-3 | Huỷ khoản, xác nhận, từ chối dùng `confirmWithNote` của khung: ghi chú ≤ 500 khớp SRS, nút phụ "Hủy" khớp; nhãn ô cố định là "Ghi chú" nên tiêu đề và hậu quả nêu rõ đó là lý do huỷ hoặc lý do từ chối; nhãn nút chính `Xác nhận huỷ` / `Xác nhận chi` / `Xác nhận từ chối` đặt được | Hộp tự dựng (`form-dialog`, `dialog-md`) để ô đúng nhãn SRS "Lý do huỷ", "Ghi chú xác nhận", "Lý do từ chối": đúng chữ nhưng thêm ba component |
| UI-10-08-4 | Hai cột trạng thái đúng SRS (Trạng thái; Xác nhận), chỉ cột Xác nhận mang màu mạnh; ẩn mặc định Người nhận và Lý do huỷ để giữ 8 cột; dấu "Ghi sau lần đếm đầu" là chữ phụ trong ô Trạng thái | Gộp một cột Trạng thái theo `KT.*` (Hiệu lực, Chờ xác nhận, Đã xác nhận, Bị từ chối, Đã huỷ) và có bộ lọc theo trạng thái: gọn hơn, khớp trạng thái của tệp luồng, nhưng lệch hai cột của SRS và cần tham số lọc suy ra từ hai cột ở máy chủ |
| UI-10-08-5 | Có hộp xem khoản M5 (đạt D11: bản ghi hơn 8 trường, người xác nhận đọc để quyết định, có hành động nghiệp vụ gắn khoản), mở bằng bấm đúp hoặc nút `Xem`, kèm nút `Lịch sử` | Không có hộp xem, người dùng chỉ đọc qua lưới và báo cáo bàn giao ca: bỏ `ShiftCashMovement/Detail`, `Lý do huỷ` và `Ghi chú` chỉ xem được ở cột ẩn hoặc báo cáo |
| UI-10-08-6 | **Đổi 2026-12-13 (A-181): dùng phương án khác — báo cả TRƯỚC lẫn SAU khi ghi.** Đề xuất cũ: cảnh báo "Khoản chi vượt hạn mức [hạn mức], chờ người thứ hai xác nhận." hiện SAU khi ghi (toast cảnh báo, dòng mới ở trạng thái Chờ xác nhận), đúng BR-M10-079 ("KHÔNG chặn") | Báo trước khi ghi ngay trong hộp M2 khi số tiền nhập vượt hạn mức: người chi biết sớm hơn nhưng giao diện phải đọc CF-19 (thêm endpoint đọc hạn mức), ngoài SRS |
| UI-10-08-7 | KHÔNG có `Xuất Excel`, `Nhập Excel`, xoá hàng loạt, chọn nhiều dòng (SRS: không xuất file, báo cáo thuộc F-10-05 và MOD-15; điểm chung C3); nút `Lịch sử` chỉ ở hộp M5, không ở đầu trang | Thêm `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export`, ngoài SRS; thêm `Lịch sử` ở đầu trang: nhật ký của mọi khoản trong một màn |
| UI-10-08-8 | Hai nút trên dòng ở tab 2 (`Xác nhận`, `Từ chối`) là nút biểu tượng riêng, khoá có tooltip trên dòng của chính người dùng | Gộp vào menu ⋮: gọn hơn nhưng người xác nhận thêm một thao tác cho việc thường làm |
| UI-10-08-9 | Chưa có ca: `g-empty-state` "Bạn chưa mở ca" kèm nút "Mở ca" đi tới F-10-01; hai nút Nộp két và Chi tiền mặt khoá kèm tooltip | Chỉ chữ "Bạn chưa mở ca", không nút đi tới Mở ca: đúng chữ SRS, người dùng phải tự tìm mục Mở ca |

## Còn mở
- Giao diện: đề xuất M1…M5 và chín điểm UI-10-08-1…9 ở trên, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); bố cục đổi ngày 2026-12-13 theo khối A-181 ở mục Giao diện (UI-10-08-1, -6, -8, -9 không còn áp dụng nguyên văn).
- **OQ-M10-021 (mở).** Khoản Chi Bị từ chối có còn trừ vào tiền kỳ vọng không? Hợp đồng chỉ nói khoản Chờ xác nhận tính vào tiền kỳ vọng vì tiền đã ra. Mặc định đang dùng (cũng là chữ của tệp luồng §2.15): KHÔNG trừ, khoản Bị từ chối bị loại khỏi `TotalPayout` và `ExpectedCash`, chênh lệch thiếu hiện ra khi đóng ca và chủ ca giải trình; khoản Đã xác nhận tính như khoản ghi thẳng (R-10-08-11, R-10-08-17).
- **OQ-M10-022 (mở).** `M10-F08-CONFIRM` và `M10-F08-REJECT` khai `inherit_from` theo `M10-F03-APPROVE` và `M10-F03-REJECT` (cùng vai trò duyệt chênh lệch ca xác nhận được khoản Chi) hay dùng `default: deny`. Mặc định đang dùng: `inherit_from`. Ở PMS quyền đăng ký theo `Controller/Action` ở SSO (A-09) nên GĐ 6 chốt cách cấp mặc định cho hai quyền `ShiftCashMovement/Confirm` và `ShiftCashMovement/Reject`; luồng phẳng cấp tất cả (D12).
- Ghi nhận lệch để dev biết (không có mã câu hỏi, chức năng theo tệp luồng): (a) SRS ghi tác nhân ghi và huỷ khoản là "Lễ tân; Thu ngân (chủ ca)", tệp luồng gán Thu ngân cho K32 và K33 (A-16, A-28); chưa lệch hành vi vì luồng phẳng (D12); (b) hai đường chặn khi ca không còn `Open`: SRS ghi "Ca đang chờ duyệt đóng, chưa ghi được khoản này." khi ca đã `PendingClose` lúc mở lệnh (BR-M10-066) và `ERR-STATE` khi ca đổi trạng thái trong lúc chờ khoá hoặc đã `Closed` (BR-M10-070, AC-M10-061, AC-M10-062); chức năng theo cả hai (R-10-08-2); (c) `Recipient` trống phải lưu NULL vì `CK_ShiftCashMovement_Recipient` không cho chuỗi rỗng, SRS chỉ nói "trống được" (R-10-08-6); (d) `UpdatedDate`, `UpdatedUser` của bảng là của việc HUỶ khoản, không phải của xác nhận hay từ chối (R-10-08-32); (e) cột `RequestId` có trong bảng Trường dữ liệu của SRS nhưng ở `CommandRequest` của nền tảng chứ không ở `ShiftCashMovement` (ghi trong `ShiftCashMovement.sql`); chức năng này không cần cột phụ của `CommandRequest` (cột phụ là của Đóng ca, A-81).
- A-81 (đã gom ở `decisions.md`, dev duyệt sau): năm CHECK liên cột ở DB trong đó `CK_ShiftCashMovement_Decision`; tiền `decimal(15,2)` kèm CHECK số nguyên đồng; không có `Status` bit.
