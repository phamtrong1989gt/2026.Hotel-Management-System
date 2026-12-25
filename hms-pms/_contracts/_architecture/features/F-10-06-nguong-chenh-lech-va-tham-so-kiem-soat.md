---
id: F-10-06
name: Ngưỡng chênh lệch và tham số kiểm soát ca
module: ShiftCash
module_no: 10
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.3 §4, doc/modules/MOD-10_ca-lam-viec/04_F06_nguong-chenh-lech-va-tham-so-kiem-soat.md, doc/modules/MOD-10_ca-lam-viec/01_quy-tac-chung.md, doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md, doc/modules/MOD-10_ca-lam-viec/06_tich-hop.md, doc/modules/MOD-10_ca-lam-viec/07_nghiem-thu_F06.md, doc/modules/MOD-10_ca-lam-viec/08_diem-mo.md, A-09, A-10, A-56, A-59, A-60, A-67, Q-62, Q-66, Q-67, OQ-M10-030, BR-M10-051, BR-M10-052, BR-M10-053, BR-M10-076, BR-M10-077, BR-M10-078, BR-M10-097, BR-M10-098, DC-08, CF-05, CF-19, CF-20, CF-24, CF-44, CF-45, CR-07, CR-09]
tables:
  - sql-table/ShiftSetting.sql | doc-ghi
  - sql-table/Shift.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: []
open: []
---

# F-10-06 — Ngưỡng chênh lệch và tham số kiểm soát ca

## Mục tiêu
Cho Quản lý (và Quản trị viên) đặt các tham số kiểm soát ca của khách sạn đang chọn, lưu chung một lần: ngưỡng chênh lệch (CF-05) từ đó chênh lệch khi đóng ca cần người thứ hai duyệt; hạn mức khoản Chi tiền mặt cần người thứ hai xác nhận (CF-19); số lần đếm lại tối đa của ca (CF-20); dùng một két chung (CF-44); số giờ tối đa của một ca đang mở (CF-45). Không đặt ngưỡng thì chênh lệch khác 0 chỉ cần lý do; không đặt hạn mức thì mọi khoản chi ghi thẳng; không đặt số lần thì đếm lại không giới hạn.

Chức năng KHÔNG thuộc key nào: ở tệp luồng `16_NEW_BusinessFlow.md` nằm ở §4 (luồng 3), tác nhân Quản lý (`QUAN_LY`), loại "Cấu hình khách sạn, không phải thao tác quy trình". SRS ghi Quản lý và Quản trị viên; giai đoạn 1 luồng phẳng (D12) nên không chặn ai. Các tham số do chức năng khác của MOD-10 đọc: CF-05 ở F-10-02, F-10-03 và kiểm NA-13 (F-10-07); CF-19 ở F-10-08; CF-20 ở F-10-02 và F-10-04; CF-45 ở cảnh báo ca mở quá giờ (CF-24 đã bỏ; NA-08 và NA-14 không còn đọc tham số — #47) (F-10-01, F-10-02, F-10-04, F-10-05); CF-44 ở F-10-01.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và đã chọn khách sạn; client gửi `HotelId` mỗi request, chọn rồi không đổi (A-10, D13); có vai trò gán đủ quyền (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Cấu hình lưu ở bảng `ShiftSetting`, mỗi khách sạn tối đa MỘT dòng; chưa có dòng thì mọi chức năng dùng mặc định (R-10-06-3) và KHÔNG tạo dòng tự động; lưu lần đầu mới tạo dòng.
- Lưu không ghi số liệu theo ngày nên không cần ngày hệ thống và không phụ thuộc MOD-11.

## Luồng chính
**Xem tham số** (M10-F06-VIEW)
1. Người dùng mở chức năng: hệ thống nạp dòng `ShiftSetting` của khách sạn đang chọn và hiện năm tham số hiện hành (CF-05, CF-19, CF-20, CF-44, CF-45) cùng ô Cập nhật lần cuối. Chưa có dòng thì hiện "Chưa dùng ngưỡng", "Chưa dùng hạn mức chi", "Không giới hạn số lần đếm lại", CF-44 Bật (một két chung, từ decisions #49), CF-45 bằng 24 và KHÔNG tạo dòng.
2. Giao diện giữ `UpdatedDate` của dòng lúc mở (trống khi chưa có dòng) làm `ExpectedUpdatedDate` và sinh MỘT `RequestId` cho ý định này.

**Sửa và lưu** (M10-F06-EDIT)
1. Người dùng đổi từng tham số: bật công tắc rồi nhập giá trị, hoặc tắt công tắc (CF-44 chỉ bật hoặc tắt; CF-45 là ô số). Giá trị sai thì khoá nút Lưu; bấm Hủy bỏ thay đổi chưa lưu.
2. Người dùng bấm Lưu. Khi CF-05 hoặc CF-19 có giá trị mà khách sạn chỉ có một người dùng được gán, hộp xác nhận cảnh báo mềm hiện ra; người dùng xác nhận mới gửi lệnh.
3. Máy chủ kiểm đầu vào, tra `RequestId` ở `CommandRequest` (đã có kết quả Thành công hoặc `ERR-STATE` thì trả kết quả cũ, không ghi lần hai), rồi so `ExpectedUpdatedDate` với dòng hiện có: người khác đã sửa, hoặc chưa có dòng lúc mở mà nay đã có, thì `ERR-STATE`, không ghi gì.
4. Hợp lệ: trong MỘT giao dịch, chưa có dòng thì tạo dòng (`UpdatedDate` bằng `CreatedDate`), có dòng thì cập nhật cả sáu giá trị cùng một lần và đặt `UpdatedDate`, `UpdatedUser`; lưu kết quả ở `CommandRequest`; lõi ghi nhật ký cùng giao dịch.
5. Đóng hộp. Từ lúc đó các chức năng khác lấy tham số mới cho thao tác mới theo R-10-06-12; yêu cầu đang chờ, khoản chi đã ghi và ca đang mở không đổi.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-10-06-1 | Chức năng KHÔNG thuộc key nào (§4 tệp luồng): cấu hình khách sạn, không đổi trạng thái hồ sơ quy trình nào và không có hành động nhật ký quy trình (`EProcessLogAction`). | 16_NEW_BusinessFlow §4, rules.md E2 |
| R-10-06-2 | Mỗi khách sạn có tối đa MỘT dòng `ShiftSetting` (duy nhất theo `HotelId`, chỉ mục `UX_ShiftSetting_HotelId`); `HotelId` là khách sạn đang mở, bất biến sau khi tạo; máy chủ từ chối lệnh mang `HotelId` khác khách sạn đang mở, kể cả gọi thẳng API; mỗi khách sạn một bộ tham số riêng, đổi ở khách sạn này không đổi khách sạn khác. | BR-M10-051, BR-M10-001, A-10, AC-M10-041 |
| R-10-06-3 | Chưa có dòng, hoặc cột tương ứng trống, thì dùng mặc định: CF-05 không có ngưỡng (chênh lệch khác 0 chỉ cần lý do, không bao giờ cần người thứ hai duyệt); CF-19 không đặt hạn mức (mọi khoản Chi ghi thẳng, không cần xác nhận); CF-20 không giới hạn số lần đếm lại; CF-44 Bật (một két chung — decisions #49); CF-45 bằng 24. MOD-10 KHÔNG đặt giá trị mặc định cho ngưỡng và hạn mức; không có dữ liệu khởi tạo; thiếu cấu hình không làm hỏng dữ liệu đã ghi. | BR-M10-051, BR-M10-097, CR-07, ShiftSetting.sql, AC-M10-038 |
| R-10-06-4 | CF-05 (`DifferenceThreshold`) khi có là số nguyên đồng từ 0, tối đa 13 chữ số (bằng 0 nghĩa là mọi chênh lệch khác 0 cần duyệt); công tắc Dùng ngưỡng tắt thì lưu trống; bật mà giá trị trống, âm, có phần thập phân hoặc quá 13 chữ số thì khoá nút Lưu và hiện "Ngưỡng chênh lệch phải là số nguyên từ 0 trở lên."; máy chủ kiểm lại. Ràng buộc `CK_ShiftSetting_DifferenceThreshold` của CSDL là lưới an toàn. | BR-M10-052, BR-M10-007, BR-M10-103, CF-05, AC-M10-039 |
| R-10-06-5 | CF-19 (`PayoutApprovalLimit`) khi có là số nguyên đồng từ 0, tối đa 13 chữ số (bằng 0 nghĩa là mọi khoản Chi tiền mặt, số tiền tối thiểu 1, cần xác nhận); công tắc Dùng hạn mức chi tắt thì lưu trống; sai thì khoá nút Lưu và hiện "Hạn mức chi phải là số nguyên từ 0 trở lên."; hạn mức xét theo TỪNG khoản Chi, không cộng dồn. | BR-M10-076, BR-M10-007, BR-M10-103, OQ-M10-020 (đã đóng), AC-M10-076 |
| R-10-06-6 | CF-20 (`MaxRecountCount`) khi có là số nguyên từ 0 đến 99 (bằng 0 nghĩa là không cho đếm lại: lần Xem chênh lệch đầu là số đếm chính thức của chủ ca); công tắc Giới hạn số lần đếm lại tắt thì lưu trống (không giới hạn); sai thì khoá nút Lưu và hiện "Số lần đếm lại tối đa phải là số nguyên từ 0 đến 99."; CF-20 chỉ áp cho Xem chênh lệch của chủ ca, không áp cho quản lý đóng cưỡng bức (F-10-04). | BR-M10-077, BR-M10-103, CF-20, AC-M10-076 |
| R-10-06-7 | CF-24 (`AllowOtherShiftCarryOver`) ĐÃ BỎ ở decisions Shift #47 (2026-12-12): không còn ô ở «Tham số ca», không còn trong lệnh Lưu / DTO / nhật ký đổi giá trị; cột vẫn nằm ở bảng nhưng không đọc / ghi. Quy tắc thay thế: ca chưa đóng (của người khác ở NA-08, của chính người bấm ở NA-14) luôn là vướng mức Chặn ở GATE-05, không phụ thuộc cấu hình (F-10-07 R-10-07-24, 25, 31). | BR-M10-078 (thay bằng #47), BR-M10-059, BR-M10-088, decisions Shift #47 |
| R-10-06-8 | CF-44 (`SharedCashDrawer`) là công tắc, mặc định BẬT khi khách sạn chưa lưu tham số (decisions #49; trước đó Tắt) — dòng đã lưu giữ đúng giá trị đã chọn. Tắt: số bàn giao đầu ca lấy theo ca `Closed` gần nhất của chính người mở ca. Bật: lấy theo ca `Closed` gần nhất của khách sạn, bắt lý do khi nhập tiền đầu ca khác số bàn giao, và Mở ca bị chặn khi khách sạn còn ca chưa đóng của người khác (một ca chưa đóng mỗi khách sạn tại một thời điểm); đổi công tắc chỉ áp cho lần Mở ca kế tiếp. | BR-M10-097, BR-M10-092, BR-M10-022, OQ-M10-032 (đã đóng), OQ-M10-040 (đã đóng), CF-44 |
| R-10-06-9 | CF-45 (`MaxShiftHours`) là số nguyên từ 1 đến 168, trống hoặc chưa có dòng thì dùng 24; sai thì chặn "Số giờ tối đa của ca phải là số nguyên từ 1 đến 168."; giá trị thay hằng 24 giờ ở cảnh báo ca mở quá giờ, kiểm NA-08 (trường hợp ca mở quá `MaxShiftHours` giờ, mức Chặn; gọi theo điều kiện như F-10-07 R-10-07-24) và kiểm NA-14; mã vướng NA-14 là `CA_CUA_MINH_CON_MO` (decisions #48; trước đó `CA_NGUOI_DONG_QUA_24H`). Đổi áp cho lần xem và lần kiểm GATE-05 kế tiếp, không đổi ca đã đóng. | BR-M10-097, BR-M10-064, BR-M10-059, BR-M10-088, CF-45, OQ-M10-029 (đã đóng), AC-M10-111 |
| R-10-06-10 | `UseThreshold`, `UseLimit`, `UseRecountLimit` là công tắc trên giao diện, KHÔNG lưu cột: mặc định bật khi cột tương ứng không trống; bật thì ô giá trị bắt buộc, tắt thì ô giá trị khoá và lưu trống; mỗi ô nhập chỉ nhập được khi công tắc tương ứng bật. | 04_F06 Trường dữ liệu, BR-M10-052, BR-M10-076, BR-M10-077 |
| R-10-06-11 | Sáu giá trị lưu CHUNG một lần Lưu, trong MỘT giao dịch, cùng MỘT dòng `ShiftSetting`: một giá trị sai thì không ghi gì. | BR-M10-097, BR-M10-051 |
| R-10-06-12 | Đổi tham số chỉ áp cho thao tác mới: ngưỡng CF-05 chỉ áp cho yêu cầu đóng ca gửi sau lúc lưu (yêu cầu đang chờ giữ `ThresholdAtRequest`, ca đang mở không bị ảnh hưởng); hạn mức CF-19 chỉ áp cho khoản Chi ghi sau lúc lưu (khoản đã Chờ xác nhận, Đã xác nhận hoặc Bị từ chối giữ nguyên trạng thái, khoản đã ghi thẳng không bị kéo lại); CF-20 áp cho lần Xem chênh lệch kế tiếp (so `RecountCount` hiện có với giá trị mới). Ca đã đóng so ngưỡng đã lưu `ThresholdAtClose` nên đổi CF-05 không làm ca đã đóng vướng NA-13. | BR-M10-053, BR-M10-106, CR-09, AC-M10-041, AC-M10-074 |
| R-10-06-13 | Lệnh Lưu mang `ExpectedUpdatedDate` là `UpdatedDate` của dòng lúc người dùng mở màn (trống khi chưa có dòng); `UpdatedDate` được đặt bằng `CreatedDate` ngay khi tạo dòng nên dòng đã tạo luôn có `UpdatedDate`; lệch lúc lưu thì `ERR-STATE` "Cấu hình ca đã được người khác đổi, vui lòng tải lại rồi làm lại." và không ghi gì, kể cả khi người dùng gửi `ExpectedUpdatedDate` trống mà dòng đã được người khác tạo (không tạo dòng thứ hai nên chỉ mục duy nhất `HotelId` không vỡ ở CSDL với lỗi không có tên). | BR-M10-098, AC-M10-112, AC-M10-133 |
| R-10-06-14 | Lệnh Lưu mang `RequestId` do giao diện sinh MỘT lần khi mở màn hoặc hộp thoại, giữ khi bấm Lưu lại, gửi lại hoặc tải lại, sinh mới sau lần lưu thành công hoặc `ERR-STATE`; máy chủ tra `RequestId` TRƯỚC khi so `ExpectedUpdatedDate`; bấm Lưu hai lần cùng `RequestId` chỉ ghi một lần và một bộ dòng nhật ký, lần sau trả kết quả lần đầu (`ERR-DUP`). | BR-M10-014, DC-08, CommandRequest.sql |
| R-10-06-15 | Máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` theo (`HotelId`, `RequestId`) ở `CommandRequest`; mọi từ chối khác (giá trị sai, `HotelId` lệch, không quyền) KHÔNG lưu nên sửa rồi bấm lại vẫn chạy được. | BR-M10-014, DC-08, CommandRequest.sql |
| R-10-06-16 | Máy chủ kiểm đầu vào độc lập với giao diện, chạy trước khi ghi: `DifferenceThreshold` và `PayoutApprovalLimit` là số nguyên đồng từ 0 và tối đa 13 chữ số; `MaxRecountCount` từ 0 đến 99; `MaxShiftHours` từ 1 đến 168; sai thì từ chối kèm thông điệp của chính trường và không ghi gì, kể cả gọi thẳng API. | BR-M10-103, BR-M10-052, BR-M10-076, BR-M10-077, BR-M10-097 |
| R-10-06-17 | Lệnh Lưu KHÔNG thuộc TX-14 (06_tich-hop liệt kê TX-14 cho F-10-01, F-10-02, F-10-03, F-10-04, F-10-08): không lấy khoá chia sẻ `TimeSystem`, không mang `ExpectedDate` nên không có `ERR-DAY` và `ERR-BUSY`; so `ExpectedUpdatedDate` rồi ghi trong một giao dịch là đủ chống ghi đè. | 06_tich-hop TX-14, BR-M10-015, BR-M10-098 [AI đề xuất] |
| R-10-06-18 | Cảnh báo mềm khách sạn ít người: khi lưu CF-05 hoặc CF-19 có giá trị mà số người dùng của lõi được gán cho khách sạn nhỏ hơn 2 (khi lõi chưa cung cấp danh sách gán: số người dùng khác nhau có ít nhất một ca ở khách sạn, đọc từ `Shift`) thì màn hiện "Khách sạn chỉ có một người dùng: ca vượt ngưỡng và khoản chi vượt hạn mức sẽ không có người thứ hai duyệt." và VẪN lưu được sau khi người dùng xác nhận; không có nguồn nào thì bỏ cảnh báo. | BR-M10-098, BR-M10-050, OQ-M10-030 (mở), AC-M10-112 |
| R-10-06-19 | Bốn cột kiểm toán của `ShiftSetting`: `CreatedDate`, `CreatedUser` tự điền khi tạo dòng (người đang đăng nhập); `UpdatedDate` NOT NULL, bằng `CreatedDate` khi tạo dòng và đổi ở mỗi lần Lưu; `UpdatedUser` trống cho tới lần sửa đầu rồi tự điền; người dùng không nhập bốn cột này. `UpdatedDate` NOT NULL là biến thể lệch bốn cột kiểm toán chung (A-59) do SRS đòi để so sánh phiên bản. | BR-M10-098, BR-M10-016, A-59, Q-66 |
| R-10-06-20 | Mỗi lần lưu có nhật ký thao tác trước và sau của lõi, ghi vào `adm.Log` cùng giao dịch với dữ liệu nghiệp vụ: sửa ghi MỘT dòng mỗi trường đổi, `Action` = "trường: cũ → mới" (ví dụ "DifferenceThreshold: 100000 → 200000"; tắt công tắc ghi giá trị mới là trống), `ObjectType` / `ObjectId` = chức năng / `ShiftSetting.Id`, `DepartmentId` = khách sạn; lưu lần đầu (tạo dòng) ghi MỘT dòng tạo cấu hình kèm sáu giá trị [AI đề xuất phần tạo dòng]; không có bảng `AuditLog`. | BR-M10-016, BR-M10-053, A-67, A-56, AC-M10-040 |
| R-10-06-21 | Sáu giá trị là cấu hình khách sạn, không phải dữ liệu cá nhân nên nhật ký ghi "cũ → mới" đầy đủ; quy tắc che dữ liệu cá nhân của Q-62 điểm 1 không áp. | A-67, Q-62 [AI đề xuất] |
| R-10-06-22 | Lưu mà cả sáu giá trị y nguyên (không đổi gì) thì máy chủ trả thành công, KHÔNG ghi nhật ký và KHÔNG đổi `UpdatedDate`, `UpdatedUser`; nút Lưu khoá CHỈ khi đang nạp giá trị hoặc đang gửi; KHÔNG khoá khi chưa đổi gì và KHÔNG khoá theo form — bấm khi còn ô lỗi thì lõi tô đỏ các ô và nhảy tới ô lỗi đầu tiên [dev 2026-12-24 chốt review UX S5c; thay [AI đề xuất] khoá khi chưa đổi gì]. | BR-M10-098, A-67 |
| R-10-06-23 | Không có thao tác xoá dòng `ShiftSetting` (không có nút Xoá); muốn trở về mặc định thì tắt ba công tắc ngưỡng, hạn mức, đếm lại, bật CF-44 (mặc định từ decisions #49) và để trống CF-45. Dòng đã tạo giữ nguyên (lưu lại năm giá trị mặc định cũng không xoá dòng). | BR-M10-051, ShiftSetting.sql [AI đề xuất] |
| R-10-06-24 | MOD-10 là chủ của CF-05, CF-19, CF-20, CF-44, CF-45; module khác không ghi `ShiftSetting`: MOD-11 chỉ nhận mức của vướng từ kiểm NA-08, và kiểm của MOD-10 không đọc `Hotel.GateRunTimeoutSeconds` (CF-31). | BR-M10-078, BR-M10-083, 06_tich-hop |
| R-10-06-25 | Quyền theo `Controller/Action` ở SSO (A-09); mã SRS `M10-F06-VIEW` (luôn hiện, chỉ đọc), `M10-F06-EDIT` chỉ là cột truy vết, không dùng làm tên quyền; người không có quyền sửa chỉ xem, không thấy nút Lưu. | A-09, D12, BR-M10-018 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| CF-05 bật mà trống, âm, thập phân hoặc quá 13 chữ số | THRESHOLD_INVALID | "Ngưỡng chênh lệch phải là số nguyên từ 0 trở lên." dưới ô; khoá nút Lưu; máy chủ từ chối, không ghi |
| CF-19 bật mà trống, âm, thập phân hoặc quá 13 chữ số | PAYOUT_LIMIT_INVALID | "Hạn mức chi phải là số nguyên từ 0 trở lên."; khoá nút Lưu; máy chủ từ chối, không ghi |
| CF-20 bật mà trống, âm, thập phân hoặc ngoài 0 đến 99 | MAX_RECOUNT_INVALID | "Số lần đếm lại tối đa phải là số nguyên từ 0 đến 99."; khoá nút Lưu; máy chủ từ chối, không ghi |
| CF-45 ngoài 1 đến 168 hoặc không phải số nguyên | MAX_SHIFT_HOURS_INVALID | "Số giờ tối đa của ca phải là số nguyên từ 1 đến 168."; khoá nút Lưu; máy chủ từ chối, không ghi |
| Dòng đã được người khác đổi, hoặc chưa có dòng lúc mở mà nay đã có | ERR-STATE | "Cấu hình ca đã được người khác đổi, vui lòng tải lại rồi làm lại."; không ghi, không tạo dòng thứ hai; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên."; không ghi lần hai, không thêm dòng nhật ký |
| Khách sạn chỉ có một người dùng khi lưu CF-05 hoặc CF-19 có giá trị | (cảnh báo mềm) | Hộp xác nhận "Khách sạn chỉ có một người dùng: ca vượt ngưỡng và khoản chi vượt hạn mức sẽ không có người thứ hai duyệt."; xác nhận thì vẫn lưu |
| `HotelId` của lệnh khác khách sạn đang mở | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Người dùng không có quyền sửa gọi lệnh lưu | FORBIDDEN | Từ chối; giao diện đã ẩn nút Lưu [AI đề xuất tên mã] |
| Hộp thoại nạp lỗi | (lỗi tải) | `g-error-state` kèm nút Thử lại; không tạo dòng cấu hình |

## Phạm vi dữ liệu & quyền
- Quản lý xem và sửa cấu hình của khách sạn đang mở; không thấy hay sửa cấu hình của khách sạn khác (A-10). Giai đoạn 1 luồng phẳng (D12): mọi người dùng vào được mọi khách sạn.
- Quyền theo `Controller/Action` ở SSO (A-09): chức năng không thuộc key nên tên quyền chưa có ở tệp luồng; đề xuất xem `ShiftSetting/Index`, lưu `ShiftSetting/Edit` [AI đề xuất tên]. Mã truy vết SRS (không dùng làm tên quyền): M10-F06-VIEW, M10-F06-EDIT. Chức năng không có hành động nhạy cảm riêng.
- Tác nhân: tệp luồng §4 ghi `QUAN_LY`; SRS ghi Quản lý và Quản trị viên — theo tệp luồng, chưa lệch hành vi vì luồng phẳng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ShiftSetting` | SELECT | `Id`, `HotelId`, `DifferenceThreshold`, `PayoutApprovalLimit`, `MaxRecountCount`, `SharedCashDrawer`, `MaxShiftHours`, `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` (lọc `HotelId`); chưa có dòng thì dùng mặc định, không INSERT khi chỉ xem |
| `ShiftSetting` | INSERT | `HotelId`, `DifferenceThreshold`, `PayoutApprovalLimit`, `MaxRecountCount`, `SharedCashDrawer`, `MaxShiftHours`, `CreatedDate`, `CreatedUser`, `UpdatedDate` (bằng `CreatedDate`) — chỉ khi lưu lần đầu |
| `ShiftSetting` | UPDATE | `DifferenceThreshold`, `PayoutApprovalLimit`, `MaxRecountCount`, `SharedCashDrawer`, `MaxShiftHours`, `UpdatedDate`, `UpdatedUser` — lần lưu thứ hai trở đi; không DELETE |
| `Shift` | SELECT | `HotelId`, `UserId` — đếm số người dùng khác nhau có ít nhất một ca ở khách sạn (nguồn dự phòng của cảnh báo khách sạn ít người) |
| `Hotel` | SELECT | `Id`, `Code`, `Name` — tên khách sạn ở tiêu đề hộp thoại |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |

Nhật ký thao tác và nhật ký đổi giá trị ghi vào `adm.Log` của lõi (A-67), không có bảng riêng. Số người dùng của lõi được gán cho khách sạn lấy từ lõi (không phải bảng của PMS). Chức năng không phát sự kiện nên không cần outbox [chờ A-55]. Mọi bảng đã có tệp ở `sql-table/`; không có bảng nào còn thiếu tệp.

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nhóm ô, nút và thông báo lấy từ khung FE (`form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md` mục "Nhóm ô", `confirm.md`, ghi chú ô của `settings-page.md`); tên ô, giới hạn, mặc định và thông điệp lấy từ SRS (`04_F06`, bảng Hành động và Trường dữ liệu; AC-M10-038…041, 074, 076, 077, 078, 111, 112, 133). **SRS không có mockup** nhưng nói rõ "hộp thoại", công tắc, nút Lưu khoá khi chưa hợp lệ và nút Hủy, nên bố cục chi tiết là thiết kế mới của AI (D10). Không phải danh mục nên điểm chung C1–C5 (chip trạng thái, Xuất Excel) không áp; nút Lịch sử theo chuẩn khung. Không có màn xem riêng (D11). Khung `settings-page` lưu theo nhóm, mỗi nhóm một nút, nên không dùng: SRS đòi sáu giá trị lưu chung một lần (BR-M10-097) với một `ExpectedUpdatedDate`.

**Màn và luồng.** M1 Hộp ngưỡng và tham số kiểm soát ca (`form-dialog`, `dialog-lg`, chế độ chỉ sửa, mở từ mục "Ngưỡng và tham số kiểm soát ca" trong cấu hình của khách sạn) → bấm **Lưu** → (nếu khách sạn một người và CF-05 hoặc CF-19 có giá trị) M2 Hộp cảnh báo khách sạn ít người (`confirm`, `dialog-md`) → xác nhận → đóng hộp và toast. Không có thêm, không có xoá, không có "Lưu và thêm mới". Lỗi `ERR-STATE` hiện trong chính hộp.

**M1 — Hộp tham số kiểm soát ca (`dialog-lg`, 2 cột).** Đầu hộp `g-dialog-header`: tiêu đề "Ngưỡng và tham số kiểm soát ca · [Tên khách sạn]"; nút `Lịch sử` (nhật ký của lõi) ở `[actions]`, khoá kèm tooltip "Chưa có lịch sử" khi khách sạn chưa có dòng. Thân (9 ô: năm công tắc và bốn ô giá trị, chia ba nhóm có tiêu đề `section.g-fg`; công tắc đứng TRƯỚC ô giá trị nó chi phối, cùng một hàng; ô khoá `disabled` thật khi công tắc tắt):
- **Nhóm "Đóng ca và duyệt chênh lệch"**: công tắc *Dùng ngưỡng chênh lệch* + ô *Ngưỡng chênh lệch** (số nguyên VND, dấu phân cách nghìn; ghi chú: "Chênh lệch lớn hơn ngưỡng cần người thứ hai duyệt; 0 nghĩa là mọi chênh lệch khác 0 cần duyệt"; khi tắt hiện chữ mờ "Chưa dùng ngưỡng"). Công tắc *Giới hạn số lần đếm lại* + ô *Số lần đếm lại tối đa** (số nguyên 0 đến 99; ghi chú: "0 nghĩa là không cho đếm lại; quản lý đóng cưỡng bức không bị giới hạn"; khi tắt "Không giới hạn số lần đếm lại").
- **Nhóm "Chi tiền mặt và bàn giao đầu ca"**: công tắc *Dùng hạn mức chi* + ô *Hạn mức chi cần xác nhận** (số nguyên VND; ghi chú: "Khoản chi lớn hơn hạn mức chờ người thứ hai xác nhận; xét từng khoản"; khi tắt "Chưa dùng hạn mức chi"). Công tắc *Dùng két chung* (tắt mặc định; ghi chú: "Bật: Mở ca gợi ý số đếm của ca đóng gần nhất của khách sạn; chỉ có một ca chưa đóng mỗi khách sạn tại một thời điểm" và dải `g-note` tông cảnh báo khi bật: "Khách sạn cần hai ca chồng giờ thì để Tắt").
- **Nhóm "Ca kéo qua Đóng ngày"**: công tắc *Cho ca của người khác kéo qua đóng ngày* (bật mặc định; ghi chú: "Bật: ca của người khác mở chưa quá số giờ tối đa chỉ cảnh báo khi Đóng ngày; Tắt: mọi ca chưa đóng của người khác chặn Đóng ngày") và ô *Số giờ tối đa của một ca* (số nguyên 1 đến 168, điền sẵn 24 khi trống; ghi chú: "Ca mở quá số giờ này luôn chặn Đóng ngày của người khác").
- Cuối thân: dòng chỉ đọc "Cập nhật lần cuối: [dd/MM/yyyy HH:mm] bởi [tên]" (khi chưa có dòng: "Chưa lưu cấu hình ca"); dòng gợi ý: "Đổi giá trị chỉ áp cho thao tác mới: yêu cầu đóng ca đang chờ, khoản chi đã ghi và ca đang mở không đổi."
- Dải `g-note` tông info ở đầu thân chỉ khi chưa có dòng: "Khách sạn chưa lưu cấu hình ca: đang dùng giá trị mặc định."
- Chân hộp `g-dialog-footer`: `Hủy` (phụ; bỏ thay đổi chưa lưu và đóng hộp; nhãn đúng SRS) và `Lưu` (chính; khoá khi form chưa hợp lệ, chưa đổi gì hoặc đang xử lý; quay khi lưu). Không `Xoá`, không "Lưu và thêm mới".

**M2 — Hộp cảnh báo khách sạn ít người (`confirm`, `dialog-md`).** Tiêu đề "Khách sạn chỉ có một người dùng"; câu: "Khách sạn chỉ có một người dùng: ca vượt ngưỡng và khoản chi vượt hạn mức sẽ không có người thứ hai duyệt."; nút `Vẫn lưu` (chính) và `Quay lại` (phụ). Một lớp xác nhận duy nhất.

**Trạng thái và thông báo.** Nạp: `g-skeleton`; lỗi nạp: `g-error-state` + "Thử lại". `ERR-STATE`: dải `g-note` tông lỗi ở đầu thân "Cấu hình ca đã được người khác đổi, vui lòng tải lại rồi làm lại." kèm nút `Tải lại` (nạp giá trị mới, sinh `RequestId` mới). Thành công: toast `success` "Đã lưu ngưỡng và tham số kiểm soát ca" và đóng hộp. Chế độ đọc (không có quyền sửa): mọi ô `disabled`, ẩn `Lưu`, chỉ còn `Đóng`.

**Hình phác (M1).**
```
 Ngưỡng và tham số kiểm soát ca · Khách sạn Sen                    [Lịch sử]  ×
 (i) Khách sạn chưa lưu cấu hình ca: đang dùng giá trị mặc định.
 ── Đóng ca và duyệt chênh lệch ───────────────────────────────────────────
 Dùng ngưỡng chênh lệch ( ● )      Ngưỡng chênh lệch *          [ 100.000 ]
 Giới hạn số lần đếm lại ( ○ )     Chưa dùng: không giới hạn số lần đếm lại
 ── Chi tiền mặt và bàn giao đầu ca ───────────────────────────────────────
 Dùng hạn mức chi ( ● )            Hạn mức chi cần xác nhận *   [ 500.000 ]
 Dùng két chung ( ○ )
 ── Ca kéo qua Đóng ngày ──────────────────────────────────────────────────
 Cho ca của người khác kéo qua đóng ngày ( ● )   Số giờ tối đa một ca [  24 ]
 Cập nhật lần cuối: 20/11/2026 09:15 bởi Quản lý A
                                                          [Hủy] [Lưu]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-10-06-1 | Mở từ một mục menu trong khu cấu hình khách sạn, hiện hộp `form-dialog` `dialog-lg` (đúng chữ SRS "hộp thoại"; 9 ô, ba nhóm có tiêu đề) | Một trang `settings-page` lưu theo nhóm: luật khung cấm `form-dialog` cho cài đặt nhiều nhóm nhưng cần bốn lệnh lưu riêng, trái "lưu chung một lần" (BR-M10-097) và một `ExpectedUpdatedDate`; hoặc thêm một thẻ vào hộp khách sạn bảy tab (F-02-01 đã duyệt, phải sửa F-02-01) |
| UI-10-06-2 | Sáu tham số một hộp, MỘT nút `Lưu` (đúng BR-M10-097 và BR-M10-098: một dòng, một phiên bản) | Mỗi nhóm một nút Lưu: đổi một giá trị gọn hơn nhưng cần nhiều lệnh mang cùng `ExpectedUpdatedDate`, dễ ghi đè nhau |
| UI-10-06-3 | Chia ba nhóm theo nghĩa: "Đóng ca và duyệt chênh lệch" (CF-05, CF-20), "Chi tiền mặt và bàn giao đầu ca" (CF-19, CF-44), "Ca đang mở" (CF-45) | Giữ thứ tự CF-05, CF-19, CF-20, CF-44, CF-45 của SRS trong hai nhóm: đúng chữ SRS nhưng người dùng khó tìm tham số theo việc |
| UI-10-06-4 | Khi công tắc tắt, ô giá trị khoá và hiện chữ mờ "Chưa dùng ngưỡng", "Chưa dùng hạn mức chi", "Không giới hạn số lần đếm lại" (đúng SRS) | Ẩn hẳn ô giá trị khi tắt: gọn hơn nhưng nhảy bố cục khi bật tắt |
| UI-10-06-5 | Cảnh báo khách sạn một người là hộp `confirm` hiện sau khi bấm Lưu (đúng SRS "hiện cảnh báo mềm và vẫn lưu được sau khi xác nhận"); giao diện cần số người dùng được gán trong dữ liệu nạp hộp (lấy từ lõi hoặc nguồn dự phòng, OQ-M10-030) | Dải `g-note` hiện ngay khi bật Dùng ngưỡng hoặc Dùng hạn mức và không hộp xác nhận: ít thao tác nhưng lệch chữ SRS "sau khi xác nhận" |
| UI-10-06-6 | Nút `Lưu` KHÔNG khoá khi chưa đổi gì và không khoá theo form (khoá chỉ khi đang nạp / đang gửi); Lưu y nguyên: máy chủ trả thành công, không ghi gì (R-10-06-22) [dev 2026-12-24 chốt review UX S5c — thay đề xuất AI «khoá khi chưa đổi gì»] | Khoá khi chưa đổi gì: người dùng không biết vì sao nút mờ |
| UI-10-06-7 | Nút `Hủy` đúng nhãn SRS ("Bỏ thay đổi chưa lưu"), đóng hộp ngay; nếu có thay đổi chưa lưu thì hỏi "Bỏ thay đổi chưa lưu?" [AI đề xuất] | Nhãn `Đóng` theo khung: nhất quán các hộp khác nhưng lệch SRS; hoặc đóng không hỏi: dễ mất thay đổi |
| UI-10-06-8 | Sau `ERR-STATE` giữ hộp, hiện `g-note` lỗi và nút `Tải lại` (nạp giá trị mới, sinh `RequestId` mới) | Đóng hộp ngay và toast lỗi (đúng chữ SRS "tải lại rồi làm lại", nhưng mất giá trị đang gõ) |
| UI-10-06-9 | Dòng "Cập nhật lần cuối" đặt cuối thân (chỉ đọc) | Đặt ở đầu hộp cạnh tiêu đề: thấy ngay phiên bản đang sửa nhưng chiếm chỗ đầu hộp |
| UI-10-06-10 | Có nút `Lịch sử` (nhật ký của lõi, mỗi lần lưu có nhật ký trước và sau theo BR-M10-016); không Xuất Excel | Bỏ nút Lịch sử: mất tra cứu ai đổi ngưỡng khi nào |
| UI-10-06-11 | Khi bật CF-44, dải `g-note` cảnh báo "Khách sạn cần hai ca chồng giờ thì để Tắt" [AI đề xuất câu chữ; nêu hệ quả BR-M10-092 (f)] | Không dải: gọn hơn nhưng quản lý chỉ biết khi Mở ca của người thứ hai bị chặn |

## Còn mở
- Giao diện: đề xuất ở mục Giao diện dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), gồm mười một điểm UI-10-06-1…11; mặc định đang dùng là cột "Đề xuất mặc định".
- **OQ-M10-030** (SRS còn mở) — cảnh báo khi lưu CF-05 hoặc CF-19 ở khách sạn một người cần đọc số người dùng của lõi được gán cho khách sạn; lõi chưa xác minh có cung cấp. Đang dùng: danh sách của lõi khi có, nguồn dự phòng là số người dùng khác nhau có ít nhất một ca ở khách sạn (đọc từ `Shift`), không nguồn nào thì bỏ cảnh báo (R-10-06-18). Vì còn câu này nên `trang_thai: de-xuat`.
- SRS lệch A-67: BR-M10-016, AC-M10-040 và BR-M10-053 nói nhật ký "trước và sau" của lõi; theo A-67 nhật ký đổi giá trị ghi vào `adm.Log`, một dòng mỗi trường (R-10-06-20). Cách ghi lần lưu đầu (tạo dòng) là [AI đề xuất].
- `ShiftSetting.UpdatedDate` NOT NULL là biến thể lệch bốn cột kiểm toán của A-59 theo SRS (R-10-06-19); đã gom ở A-81 điểm 3.
- SRS mô tả "Mục đích" và nhan đề chức năng cho bốn tham số (CF-05, CF-19, CF-20, CF-24) nhưng bảng Hành động và Trường dữ liệu đã thêm CF-44 và CF-45 từ hợp đồng 0.4.40: tệp này viết đủ sáu tham số; tên chức năng giữ nguyên.
- SRS không nói lệnh Lưu có nằm trong TX-14 hay không (BR-M10-015 không liệt kê "Lưu ngưỡng", `06_tich-hop` cũng không xếp F06 vào TX-14): đang dùng là không (R-10-06-17), GĐ 6 xác nhận.
- Lưu mà không đổi gì (R-10-06-22) và không có thao tác xoá dòng (R-10-06-23) là [AI đề xuất]: SRS không nêu.
- Tác nhân SRS (Quản lý, Quản trị viên) khác tệp luồng §4 (QUAN_LY) — theo tệp luồng, chưa lệch hành vi vì luồng phẳng (D12).
- Tên quyền `ShiftSetting/Index`, `ShiftSetting/Edit` và tên các mã lỗi kỹ thuật là [AI đề xuất]; chốt ở GĐ 6.
- **#47 (2026-12-12).** CF-24 đã bỏ khỏi «Tham số ca» (R-10-06-7): Đóng ngày luôn chặn khi còn ca đang mở (mô hình OPERA). Các chỗ ở tệp này viết «sáu tham số» hoặc nhắc CF-24 là lịch sử của SRS; hiện còn năm tham số (CF-05, CF-19, CF-20, CF-44, CF-45).
