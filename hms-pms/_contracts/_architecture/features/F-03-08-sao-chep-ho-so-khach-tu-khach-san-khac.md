---
id: F-03-08
name: Sao chép hồ sơ khách từ khách sạn khác
module: CustomerPartner
module_no: 3
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.10 §3, doc/modules/MOD-03_khach-hang-doi-tac/04_F08_sao-chep-ho-so-khach-tu-khach-san-khac.md, doc/modules/MOD-03_khach-hang-doi-tac/01_quy-tac-chung.md, doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md, A-10, A-46, A-47, A-48, A-59, A-60, A-67, A-68, A-97, Q-40, Q-60, D75, D76, D77, D88, D90, D91, DC-02, DC-07, DC-08, INV-05, INV-37, CF-11, VW-07, PC-13]
tables:
  - sql-table/Customer.sql | doc-ghi
  - sql-table/CustomerChannelConsent.sql | ghi
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/GuestClass.sql | chi-doc
enums: [ESex, EIdentificationType, ENotificationChannel, EProcessLogAction]
open: [Q-05]
---

# F-03-08 — Sao chép hồ sơ khách từ khách sạn khác

> **Thuật ngữ:** «nhóm nguồn khách» (`PartnerGroup`) giữ trong đặc tả — **hiển thị: Nhóm đối tác** (dev chốt 2026-12-03, Q1 — `modules/Reservation/_session/decisions.md` #93; câu báo lỗi / nhật ký / tiêu đề cột xuất của BE đã đổi chữ, tên mã / mã lỗi / tên cột giữ nguyên).

## Mục tiêu
Cho lễ tân đưa thông tin nhận dạng và liên hệ của khách đã có ở một khách sạn khác sang khách sạn mình đang làm việc, để khỏi nhập lại khi khách quen đến khách sạn khác. Bản sao là hồ sơ khách MỚI, độc lập với bản gốc: không liên kết, không tự đồng bộ; sửa, đổi số giấy tờ hoặc ẩn danh hoá một bên không ảnh hưởng bên kia (D75, D77). Chức năng chỉ sao hồ sơ `Customer`; không sao đồng ý nhận thông báo, đối tác hay nhóm nguồn khách.

Chức năng là chức năng của key K69 ở luồng 10 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.10 và §3), tác nhân Lễ tân (`LE_TAN`, gộp "Nhân viên chăm sóc khách hàng" của SRS, A-46):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K69** | Sao chép hồ sơ khách từ khách sạn khác (tạo hồ sơ mới ở khách sạn đang làm việc) | `CopyCustomer` | — → `KH.BinhThuong` (hồ sơ MỚI ở khách sạn đích) | `Customer/Copy` |

K69 là cách thứ hai tạo hồ sơ khách, ngang hàng với K68 (tạo tay, chức năng Khách hàng). Hồ sơ nguồn không đổi trạng thái.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có quyền `Customer/Copy` (hành động nhạy cảm có mã riêng `M03-F08-COPY`; luồng phẳng giai đoạn 1 cấp cho vai trò quản trị, A-09, D12).
- Khách sạn đích là khách sạn đang mở (chọn lúc vào chức năng Khách hàng, không đổi); khách sạn nguồn là khách sạn đang xem ở ô Khách sạn của danh sách khách, KHÁC khách sạn đích.
- Khách sạn nguồn là khách sạn Sử dụng thuộc tập khách sạn người dùng được gán (giai đoạn 1 luồng phẳng nên là mọi khách sạn Sử dụng khác đích, A-10, D12).
- Đã chọn ít nhất một khách ở danh sách (chọn từng khách hoặc Chọn tất cả trên trang).
- Chức năng mở từ danh sách khách của chức năng Khách hàng, kể cả khi màn đang ở chế độ chỉ đọc.

## Luồng chính
**Sao chép — key K69 `CopyCustomer` (— → `KH.BinhThuong`, hồ sơ mới ở khách sạn đích)** (M03-F08-COPY)
1. Ở danh sách khách, người dùng đổi bộ lọc cột Khách sạn sang khách sạn nguồn, chọn một hoặc nhiều khách rồi bấm Sao chép về khách sạn của tôi: hộp thoại mở, nêu khách sạn nguồn, khách sạn đích, số khách đã chọn; giao diện sinh MỘT `RequestId` cho ý định này và giữ nó khi bấm lại hoặc tải lại.
2. Hệ thống so số khách đã chọn với CF-11 của khách sạn đích; quá thì nút Xem trước khoá, hiện "Chỉ chọn tối đa {N} khách mỗi lần".
3. Bấm Xem trước: máy chủ kiểm khách sạn nguồn và mã khách, rồi trả cho từng khách MỘT trong năm kết quả (Không sao được vì đã bị gộp, Không sao được vì đã ẩn danh hoá, Đã có ở khách sạn đích, Cảnh báo trùng, Hợp lệ); không ghi gì.
4. Với dòng Cảnh báo trùng, người dùng chọn Bỏ qua (mặc định) hoặc Vẫn tạo. Dòng Đã có ở khách sạn đích và dòng Không sao được không có ô chọn và không được ghi.
5. Bấm Áp dụng: máy chủ tra `RequestId` (đã Thành công thì trả bảng kết quả cũ, không sao lần hai); với mỗi khách (một giao dịch riêng) đọc lại khách nguồn dưới khoá chia sẻ, chạy lại ba kiểm đầu, rồi ghi `Customer` mới cùng hai dòng đồng ý mặc định ở khách sạn đích. Kết quả khác Xem trước thì dòng đó Bỏ qua kèm lý do; một khách lỗi không hoàn lại khách khác.
6. Mỗi khách Đã sao sinh một dòng nhật ký của lõi (người, thời điểm, khách sạn nguồn, mã khách nguồn, khách sạn đích, mã khách đích; không ghi số giấy tờ). Hộp hiện bảng kết quả từng dòng: Đã sao (kèm mã khách ở đích), Bỏ qua (kèm lý do) hoặc Lỗi (kèm mã).
7. Người dùng bấm Đóng; muốn xem bản sao thì đổi ô Khách sạn về khách sạn đích. Không có thao tác hoàn tác; không phát sự kiện nào.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-03-08-1 | Chức năng thuộc key K69 `CopyCustomer` (quyền `Customer/Copy`): tạo hồ sơ khách mới ở khách sạn đích, trạng thái `KH.BinhThuong`, và ghi nhật ký với đúng hành động đó; hồ sơ nguồn không đổi. Cơ sở: SRS mô tả sao chép là hành động nhạy cảm có mã `M03-F08-COPY` riêng, lý do KHÔNG bắt buộc. | 16_NEW_BusinessFlow §3, A-46, BR-M03-149, BR-M03-003 |
| R-03-08-2 | Khách sạn đích là khách sạn đang mở của chức năng Khách hàng; khách sạn nguồn là khách sạn đang xem ở ô Khách sạn của danh sách và PHẢI khác khách sạn đích. Nút Sao chép về khách sạn của tôi bật khi đang xem khách sạn khác khách sạn đích và đã chọn ít nhất một khách; khoá khi đang xem đúng khách sạn đích. Bấm nút mở hộp nêu khách sạn nguồn, khách sạn đích, số khách đã chọn. | BR-M03-139, BR-M03-001, D77 |
| R-03-08-3 | Nút Sao chép về khách sạn của tôi bật được CẢ KHI màn đang chỉ đọc (xem khách sạn khác); đây là nút ghi duy nhất của màn còn bật ở chế độ đó, các nút Thêm mới, Sửa, Xoá vẫn khoá. | BR-M03-139, BR-M03-138, D76 |
| R-03-08-4 | Máy chủ chỉ đọc hồ sơ khách của khách sạn nguồn khi khách sạn nguồn là khách sạn Sử dụng thuộc tập khách sạn người dùng được gán (VW-07) và mỗi mã khách gửi lên thuộc khách sạn nguồn. Khách sạn nguồn trùng khách sạn đích, nguồn Ngừng sử dụng hoặc ngoài tập được gán, hoặc có mã khách không thuộc nguồn thì máy chủ từ chối CẢ lệnh và không ghi gì, kể cả gọi thẳng API. | BR-M03-140, INV-05, D76 |
| R-03-08-5 | Máy chủ chỉ GHI `Customer` và `CustomerChannelConsent` mới vào khách sạn đích; `HotelId` của bản ghi mới là khách sạn đích (ngoại lệ có tên về sao chép hồ sơ khách của INV-05 và INV-37). KHÔNG ghi gì vào khách sạn nguồn; mọi hồ sơ ở khách sạn nguồn giữ nguyên. | BR-M03-140, INV-05, INV-37, BR-M03-148 |
| R-03-08-6 | Mỗi lần sao chép tối đa số khách bằng CF-11 (`Hotel.BatchChunkSize`) của khách sạn ĐÍCH (mặc định 50, đọc qua VW-07). Chọn nhiều hơn thì nút Xem trước khoá và hộp hiện "Chỉ chọn tối đa {N} khách mỗi lần" ({N} là CF-11 của đích); máy chủ từ chối lệnh vượt trần. Một lần sao chép chạy trọn trong một lượt, KHÔNG chia lô và KHÔNG dùng `BatchOperation`. Chọn tất cả trên trang cũng chịu trần này. | BR-M03-141, CF-11, DC-13 |
| R-03-08-7 | Xem trước KHÔNG ghi gì. Với mỗi khách đã chọn, máy chủ đọc khách nguồn và trả đúng MỘT kết quả, kiểm theo thứ tự: (1) Không sao được vì khách nguồn đã bị gộp (`MergedIntoId` khác trống); (2) Không sao được vì khách nguồn đã ẩn danh hoá (`IsAnonymized` true); (3) Đã có ở khách sạn đích; (4) Cảnh báo trùng; (5) Hợp lệ (sẽ tạo) cho mọi trường hợp còn lại. | BR-M03-142, D77 |
| R-03-08-8 | Kết quả (3) Đã có ở khách sạn đích: khách sạn đích có khách chưa ẩn danh hoá, chưa bị gộp trùng cả `IdentificationCard` (có giá trị) và `NationalityId` theo cùng quy tắc của CMD-04 (so đủ toàn bộ số đã chuẩn hoá); kèm mã khách ở đích (khách có `Id` nhỏ nhất nếu có nhiều); dòng này bị bỏ qua. | BR-M03-142, BR-M03-067, BR-M03-054 |
| R-03-08-9 | Kết quả (4) Cảnh báo trùng (không thuộc kết quả (3)): khách sạn đích có khách chưa ẩn danh hoá, chưa bị gộp mà (a) trùng `IdentificationCard` khác `NationalityId`, hoặc (b) trùng `Phone` sau chuẩn hoá (bỏ khoảng trắng, dấu chấm, gạch ngang, ngoặc; `+84` và `84` đầu của số 11 chữ số thành `0`), hoặc (c) theo R-03-08-10. Kèm danh sách khách trùng (họ tên, số giấy tờ nguyên văn, quốc tịch, `Phone`, nhãn tiêu chí khớp). | BR-M03-142, BR-M03-053, BR-M03-068, BR-M03-162, QĐ #29 |
| R-03-08-10 | Tiêu chí trùng thứ ba, cho khách không có số giấy tờ và không có điện thoại (trẻ em, khách không mang giấy tờ): khách trùng trong đích có `FullName` bằng của khách nguồn (so sau khi cắt khoảng trắng đầu cuối, gộp khoảng trắng liên tiếp, không phân biệt hoa thường), cùng `Birthday` (cả hai có giá trị) và cùng `NationalityId` thì dòng là Cảnh báo trùng với nhãn "Trùng họ tên, ngày sinh và quốc tịch"; một bên thiếu `Birthday` thì không áp tiêu chí này. Tiêu chí chỉ áp cho Xem trước của chức năng này, không đổi quy tắc trùng của form thêm khách hay CMD-04. | BR-M03-174, BR-M03-143, D89 |
| R-03-08-11 | Mỗi dòng Xem trước và bảng kết quả hiện họ tên và số giấy tờ nguyên văn đã chuẩn hoá của khách nguồn (không che, không dấu `*`); bảng khách trùng cũng hiện số nguyên văn. | BR-M03-142, BR-M03-051, BR-M03-147, D90 |
| R-03-08-12 | Với dòng Cảnh báo trùng, người dùng chọn Bỏ qua hoặc Vẫn tạo cho TỪNG dòng, mặc định Bỏ qua; chỉ dòng chọn Vẫn tạo được ghi. Dòng Đã có ở khách sạn đích và dòng Không sao được KHÔNG có ô chọn và KHÔNG BAO GIỜ được ghi. Cảnh báo không tự chặn: ghi hay không chỉ theo lựa chọn của người dùng. | BR-M03-143, BR-M03-054, QĐ #29 |
| R-03-08-13 | Áp dụng ghi các dòng Hợp lệ và các dòng Cảnh báo trùng đã chọn Vẫn tạo. Nút Áp dụng khoá khi chưa Xem trước, khi không còn dòng nào sẽ ghi hoặc khi đang xử lý; đổi khách sạn nguồn hoặc tập khách đã chọn sau khi Xem trước thì phải Xem trước lại [AI đề xuất cho phần đổi lựa chọn]. | BR-M03-144, M03-F08 Hành động và nút [AI đề xuất] |
| R-03-08-14 | Lệnh Áp dụng mang `RequestId` do giao diện sinh MỘT lần cho mỗi ý định sao chép (khi mở màn Sao chép), giữ khi bấm lại, gửi lại hoặc tải lại, chỉ sinh mới sau Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác; kèm `HotelId` của khách sạn ĐÍCH và người thực hiện. Gửi lại cùng (`HotelId`, `RequestId`) trả bảng kết quả của lần đầu đã lưu (DC-08, INV-19; AC-M03-172 viết `ERR-DUP` — theo DC-08 như R-03-04-20, xem Q-62 điểm 7), không sao lần hai. | BR-M03-144, DC-02, DC-07, DC-08 |
| R-03-08-15 | Mỗi khách một giao dịch: đọc khách nguồn với khoá chia sẻ để ẩn danh hoá và gộp khách (khoá độc quyền) không chạy xen vào, chạy lại kiểm (1), (2), (3), rồi ghi `Customer` mới cùng hai dòng đồng ý mặc định. Một khách lỗi KHÔNG hoàn lại khách khác. | BR-M03-144, BR-M03-087, BR-M03-128 |
| R-03-08-16 | Kết quả lúc ghi khác Xem trước (nguồn vừa bị ẩn danh hoá hoặc bị gộp; đích vừa có khách trùng cả số giấy tờ và quốc tịch, kể cả do khách sao trước đó cùng lượt) thì dòng đó Bỏ qua kèm lý do, không ghi. Dòng Hợp lệ mà lúc ghi thành Cảnh báo trùng cũng Bỏ qua kèm lý do vì người dùng chưa quyết định. | BR-M03-144 |
| R-03-08-17 | Bảng kết quả Áp dụng cho mỗi dòng đúng một trạng thái: Đã sao (kèm mã khách ở đích), Bỏ qua (kèm lý do) hoặc Lỗi (kèm mã). Bảng được trả trọn trong phản hồi và lưu trong kết quả của `CommandRequest` để gửi lại cùng `RequestId` trả đúng bảng lần đầu. | BR-M03-144, CommandRequest.sql [AI đề xuất cách lưu] |
| R-03-08-18 | Chỉ sao mười cột nhận dạng và liên hệ của `Customer`: `FullName`, `Sex`, `Birthday`, `NationalityId`, `GuestClassId`, `IdentificationCard`, `IdentificationType`, `Phone`, `Email`, `Address`. `NationalityId` (quốc tịch dùng chung của lõi) chép nguyên, kể cả khi đã Ngừng sử dụng (bản sao dữ liệu có sẵn, không phải chọn mới). `GuestClassId` (hạng khách theo khách sạn, A-97) KHÔNG chép nguyên: ánh xạ qua `Code` của hạng ở khách sạn nguồn sang hạng cùng `Code` của khách sạn đích (không phân biệt hoa thường, kể cả hạng ở đích đã Ngừng sử dụng); đích không có `Code` đó, hoặc nguồn để trống, thì bản sao để trống `GuestClassId`; không làm dòng bị Lỗi hay Bỏ qua và không tự tạo hạng ở đích. | BR-M03-145, BR-M03-042, BR-M03-043, A-97 [AI đề xuất: ánh xạ theo `Code`, không thấy thì trống, nhận cả hạng Ngừng sử dụng, không tự tạo] |
| R-03-08-19 | Số giấy tờ và loại giấy tờ đi cùng nhau: khách nguồn có số thì khách mới có cả số và loại; khách nguồn không có số thì khách mới không có cả hai. Số giấy tờ chép NGUYÊN VĂN ở dạng đã chuẩn hoá của nguồn, không mã hoá, không cột dẫn xuất; chức năng không đọc qua VW-18. | BR-M03-145, BR-M03-151, BR-M03-147, BR-M03-161, D90 |
| R-03-08-20 | Chức năng KHÔNG sao: dòng `CustomerChannelConsent` của nguồn (khách mới có hai dòng mặc định chưa đồng ý), `IdDocRevision` của nguồn, `IsAnonymized`, `MergedIntoId`, `CareStaffId` (nhân viên chăm sóc của khách sạn nguồn), `Note`, cột kiểm toán; KHÔNG sao `Partner` và `PartnerGroup`; KHÔNG sao khách nguồn đã ẩn danh hoá hoặc đã bị gộp. | BR-M03-146, D77 |
| R-03-08-21 | Bản sao là hồ sơ `Customer` mới của khách sạn đích: `Id` mới, `HotelId` đích, `IsAnonymized` false, `IdDocRevision` 0, `MergedIntoId` trống, hai dòng đồng ý mặc định `IsAllowed` false (kênh Email và SMS, `ConsentSource` trống, `HotelId` đích), `CreatedDate` và `CreatedUser` là thời điểm và người sao, `UpdatedDate` và `UpdatedUser` trống. | BR-M03-148, BR-M03-074, BR-M03-063, A-59 |
| R-03-08-22 | Bản sao KHÔNG có cột liên kết tới bản gốc và không tự đồng bộ: sửa, đổi số giấy tờ, ẩn danh hoá hoặc gộp một bên không đổi bên kia; sự kiện EV-24, EV-29 và EV-30 của một bên chỉ mang `HotelId` của bên đó. Sao chép KHÔNG phát sự kiện nào nên không cần outbox. | BR-M03-148, D75, D77, INV-37 |
| R-03-08-23 | Mỗi khách có kết quả Đã sao sinh MỘT dòng nhật ký của lõi (`adm.Log`) ghi người thực hiện, thời điểm, khách sạn nguồn, mã khách nguồn, khách sạn đích và mã khách đích; dòng này KHÔNG ghi số giấy tờ (chỉ các mã nêu trên); dòng Bỏ qua và Lỗi KHÔNG sinh dòng nhật ký sao chép. `DepartmentId` của dòng là khách sạn đích (khách sạn ghi) [AI đề xuất]. | BR-M03-149, A-67 |
| R-03-08-24 | Việc thêm bản ghi `Customer` ở khách sạn đích vẫn sinh nhật ký thêm bản ghi của lõi như mọi lần thêm khách; nhật ký đó KHÔNG ghi giá trị của bảy cột cá nhân (kể cả số giấy tờ) mà chỉ ghi "Tên trường: đã đổi" như R-03-03-61 (thống nhất với F-03-03, F-03-05, F-03-07; A-67, Q-05), khác dòng nhật ký riêng của hành động sao chép ở R-03-08-23; SRS (D90) đòi ghi nguyên văn nên đây là điểm lệch SRS chờ pháp chế. | BR-M03-149, BR-M03-002, BR-M03-062, D90, OQ-M03-049, R-03-03-61, A-67 |
| R-03-08-25 | Hộp thoại KHÔNG có ô lý do và Áp dụng chạy được không cần lý do. Cơ sở pháp lý khi hai khách sạn là hai pháp nhân khác nhau chờ pháp chế (PC-13); mặc định cho phép và ghi nhật ký khách sạn nguồn, mã nguồn, khách sạn đích, mã đích; bản sao không ghi nguồn vì không có cột liên kết. | BR-M03-149, OQ-M03-037, PC-13 |
| R-03-08-26 | Xem trước và Áp dụng dùng cùng quyền `Customer/Copy` (một hành động `M03-F08-COPY`); kết quả Xem trước có thể khác kết quả thực tế nếu dữ liệu đổi giữa hai lần bấm. | BR-M03-003, BR-M03-144 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Hai phần: lỗi chặn cả lệnh và kết quả từng dòng (hiện ở bảng, không phải lỗi HTTP).

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn khách nào | SELECTION_REQUIRED | Nút Sao chép khoá; máy chủ từ chối lệnh không có mã khách |
| Chọn quá CF-11 khách của đích | LIMIT_EXCEEDED | "Chỉ chọn tối đa {N} khách mỗi lần"; Xem trước khoá; máy chủ từ chối cả lệnh |
| Nguồn trùng đích, nguồn Ngừng sử dụng hoặc ngoài tập được gán, mã khách không thuộc nguồn | SOURCE_INVALID | Máy chủ từ chối cả lệnh, không ghi gì |
| `HotelId` của lệnh khác khách sạn đích đang mở | CONTEXT_MISMATCH | Từ chối, không ghi |
| Khách nguồn đã bị gộp (từng dòng) | SOURCE_MERGED | "Không sao được vì khách nguồn đã bị gộp"; không có ô chọn, không ghi |
| Khách nguồn đã ẩn danh hoá (từng dòng) | SOURCE_ANONYMIZED | "Không sao được vì khách nguồn đã ẩn danh hoá"; không có ô chọn, không ghi |
| Đích đã có khách trùng cả số giấy tờ và quốc tịch (từng dòng) | ALREADY_EXISTS | "Đã có ở khách sạn đích" kèm mã khách ở đích; Bỏ qua |
| Trùng điện thoại, giấy tờ khác quốc tịch hoặc họ tên, ngày sinh, quốc tịch (từng dòng) | DUPLICATE_WARNING | Cảnh báo kèm khách trùng; Bỏ qua mặc định, ghi khi chọn Vẫn tạo |
| Lúc ghi kết quả khác Xem trước (từng dòng) | SKIPPED_CHANGED | Bỏ qua kèm lý do (nguồn vừa ẩn danh hoá hoặc bị gộp; đích vừa có trùng; Hợp lệ thành Cảnh báo trùng) |
| Lỗi ghi một khách (từng dòng) | ROW_ERROR | Dòng Lỗi kèm mã; không hoàn lại khách khác |
| Gửi lại cùng `RequestId` đã Thành công | (không lỗi; DC-08) | Trả bảng kết quả lần đầu đã lưu; không sao lần hai (SRS gọi là `ERR-DUP`, xem Q-62 điểm 7) |
| Số giấy tờ không còn (nguồn không có số) | (không phải lỗi) | Khách mới không có số và không có loại |
| Ghi khi chưa có quyền `Customer/Copy` | FORBIDDEN | Nút khoá ở giao diện; máy chủ từ chối [AI đề xuất tên mã] |

## Phạm vi dữ liệu & quyền
- Lễ tân đọc hồ sơ khách của khách sạn nguồn (ngoại lệ có tên của INV-05, chỉ đọc) và chỉ ghi vào khách sạn đích đang mở; không ghi gì vào khách sạn nguồn. Giai đoạn 1 luồng phẳng: nguồn là mọi khách sạn Sử dụng khác đích; khi sau này bật phân quyền theo khách sạn thì giới hạn theo tập khách sạn đã gán (A-57).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K69 `Customer/Copy`. Mã truy vết SRS (không dùng làm tên quyền): M03-F08-COPY.
- Hộp mở từ danh sách của chức năng Khách hàng nên cần quyền xem danh sách (`Customer/Index` [AI đề xuất]).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Hotel` | SELECT | nguồn: `Id`, `Code`, `Name`, `Status` (phải Sử dụng); đích: `Id`, `BatchChunkSize` (CF-11) |
| `Customer` | SELECT (nguồn) | `Id`, `HotelId`, `FullName`, `Sex`, `Birthday`, `NationalityId`, `GuestClassId`, `IdentificationCard`, `IdentificationType`, `Phone`, `Email`, `Address`, `IsAnonymized`, `MergedIntoId` — Xem trước và đọc lại lúc ghi (khoá chia sẻ) |
| `Customer` | SELECT (đích) | `Id`, `FullName`, `Birthday`, `NationalityId`, `IdentificationCard`, `Phone`, `IsAnonymized`, `MergedIntoId` — kiểm Đã có, Cảnh báo trùng |
| `GuestClass` | SELECT (nguồn, đích) | nguồn: `Id`, `HotelId`, `Code`; đích: `Id`, `HotelId`, `Code` — ánh xạ `GuestClassId` theo `Code` (R-03-08-18); không ghi |
| `Customer` | INSERT (đích) | `HotelId` (đích), `FullName`, `Sex`, `Birthday`, `NationalityId`, `GuestClassId` (hạng của đích theo R-03-08-18 hoặc trống), `IdentificationCard`, `IdentificationType`, `Phone`, `Email`, `Address`, `IsAnonymized` (false), `IdDocRevision` (0), `CreatedDate`, `CreatedUser`; KHÔNG ghi `CareStaffId`, `Note`, `MergedIntoId`, `UpdatedDate`, `UpdatedUser` |
| `CustomerChannelConsent` | INSERT (đích) | hai dòng mặc định (`Channel` Email, SMS): `HotelId` (đích), `CustomerId`, `IsAllowed` (false), `CreatedDate`, `CreatedUser`; KHÔNG đọc và KHÔNG sao dòng đồng ý của nguồn |
| `CommandRequest` | SELECT / INSERT | `HotelId` (đích), `RequestId`, `ResultCode` (`OK`), `ResultJson` (bảng kết quả từng dòng), `CreatedDate` — tra trước khi ghi, lưu khi Thành công |
| Nhật ký của lõi (`adm.Log`) | INSERT do lõi | Mỗi khách Đã sao: một dòng sao chép (không số giấy tờ) và dòng thêm bản ghi `Customer` |

Không ghi vào khách sạn nguồn, không ghi `Partner`, `PartnerGroup`, không dùng `BatchOperation` và không phát sự kiện (nên không cần `EventOutbox`, A-55). `Nationality` (lõi, A-58) không đọc: `NationalityId` chép nguyên.

## Giao diện
[dev duyệt 2026-11-21] (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `wizard` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `wizard.md`); nút, bảng và thông điệp lấy từ bảng Hành động và Luồng của SRS (`04_F08`). **SRS có mô tả bằng chữ** (nút ở thanh công cụ danh sách, hộp thoại nêu nguồn, đích, số khách, nút Xem trước và Áp dụng, ô chọn Bỏ qua hoặc Vẫn tạo, bảng kết quả, nút Đóng) **nhưng không có mockup hay hình vẽ**, nên bố cục là thiết kế mới của AI (D10).

**Về `wizard`.** Chức năng đúng hình dạng quy trình nhiều bước phụ thuộc nhau của `wizard.md` (xác nhận → xem trước → áp dụng → kết quả; tác dụng phụ chỉ ở bước áp dụng). Nhưng `fe-ui-catalog.yaml` và `wizard.md` ghi: hiện 0 module nghiệp vụ dùng `wizard`, `mat-stepper` chưa có wrapper `g-*`, và trước khi sinh phải xác nhận có consumer thật, nếu chưa thì ghi `CẦN QUYẾT` thay vì dựng. Vì vậy đề xuất mặc định KHÔNG dựng `wizard` mà dùng `form-dialog` dạng khối tuần tự (một hộp, ba khối hiện lần lượt), là thứ khung có sẵn; `wizard` ghi thành điểm `CẦN QUYẾT` UI-03-08-1.

**Màn và luồng.** M1 Danh sách khách (`list` của chức năng Khách hàng; lối vào: bộ lọc cột Khách sạn, hộp chọn từng khách và Chọn tất cả trên trang, nút `Sao chép về khách sạn của tôi` ở thanh công cụ) → M2 Hộp sao chép (`form-dialog` dạng khối, `dialog-xl`) có ba khối hiện tuần tự: **A Xác nhận lựa chọn** → `Xem trước` → **B Xem trước** → `Áp dụng` → **C Kết quả**. Từ B có `Quay lại` (về A). Không có màn xem riêng và không có danh sách (D11 không áp dụng: tiện ích một thao tác mở từ danh sách).

**M1 — phần liên quan.** Hộp chọn ở cột đầu của lưới (chọn dòng chỉ trong trang hiện tại, tự mất khi đổi trang, lọc, sắp xếp). Nút `Sao chép về khách sạn của tôi` ở thanh công cụ: bật theo R-03-08-2, R-03-08-3; khi khoá, tooltip "Hãy đổi bộ lọc Khách sạn sang khách sạn khác và chọn ít nhất một khách". Hộp chọn của dòng khách đã ẩn danh hoá hoặc đã bị gộp vẫn chọn được (để Xem trước báo "Không sao được").

**M2 — Hộp sao chép (`dialog-xl`, có footer tự dựng, mở với `disableClose`).** Đầu hộp: tiêu đề "Sao chép hồ sơ khách về [Tên khách sạn đích]".
- **Khối A — Xác nhận lựa chọn.** Dải chỉ đọc: "Từ [Khách sạn nguồn] về [Khách sạn đích] · [N] khách đã chọn (tối đa [CF-11])"; danh sách khách đã chọn (bảng nhỏ STT · Họ tên · Số giấy tờ nguyên văn · Quốc tịch); ghi chú: "Chỉ sao thông tin nhận dạng và liên hệ. KHÔNG sao đồng ý nhận thông báo, đối tác, nhóm nguồn khách, nhân viên chăm sóc, ghi chú. Bản sao là hồ sơ mới, độc lập với bản gốc." Quá CF-11: dòng lỗi "Chỉ chọn tối đa [N] khách mỗi lần". Footer: `Xem trước` (chính; khoá khi quá CF-11 hoặc đang xử lý), `Đóng`. KHÔNG có ô lý do.
- **Khối B — Xem trước.** Dải đếm theo kết quả (pill có viền): Hợp lệ N (xanh) · Cảnh báo trùng N (cam) · Đã có ở khách sạn đích N (xám) · Không sao được N (xám). Bảng (có STT): Họ tên · Số giấy tờ · Quốc tịch · Kết quả (pill) · Chi tiết (mã khách ở đích, hoặc lý do, hoặc danh sách khách trùng gồm họ tên, số giấy tờ, quốc tịch, điện thoại, nhãn tiêu chí) · Lựa chọn (chỉ dòng Cảnh báo trùng: `choice` "Bỏ qua" · "Vẫn tạo", mặc định Bỏ qua). Số dòng tối đa bằng CF-11 (10 đến 100) nên không phân trang. Ghi chú: "Kết quả thực tế có thể khác nếu dữ liệu đổi giữa hai lần bấm." Footer: `Áp dụng` (chính; khoá khi chưa có dòng nào sẽ ghi hoặc đang xử lý), `Quay lại`, `Đóng`.
- **Khối C — Kết quả.** Dải đếm: Đã sao N · Bỏ qua N · Lỗi N; bảng như B nhưng cột Kết quả là Đã sao (kèm mã khách ở đích), Bỏ qua (kèm lý do) hoặc Lỗi (kèm mã). Footer: `Đóng` (chính), `Xem ở khách sạn của tôi` (đóng hộp và đổi ô Khách sạn của danh sách về khách sạn đích).
- Đang xử lý: nút `Áp dụng` quay vòng và khoá, `Đóng` và `Quay lại` khoá, không đóng được bằng Esc.

**Trạng thái và thông báo.** Dựng Xem trước hoặc chạy lệnh lỗi cả lệnh (nguồn không hợp lệ, quá trần): `g-note` tông lỗi ở đầu thân kèm nút `Thử lại`; Xem trước không có dòng nào sẽ ghi: dải "Không có khách nào để sao chép", `Áp dụng` khoá. Thành công: toast `success` "Đã sao chép: N đã sao, N bỏ qua, N lỗi". Chế độ chỉ đọc: hộp là thao tác ghi duy nhất còn mở khi màn chỉ đọc (R-03-08-3), nên không có chế độ đọc riêng.

**Hình phác (khối B).**
```
 M2 (xl)  Sao chép hồ sơ khách về KS Biển Xanh                                   [x]
 Từ KS Hải Đăng · 4 khách đã chọn (tối đa 50)
 -- Xem trước --  Hợp lệ 1 | Cảnh báo trùng 1 | Đã có ở đích 1 | Không sao được 1
 STT Họ tên         Số giấy tờ    Quốc tịch  Kết quả            Chi tiết               Lựa chọn
  1  Nguyễn Văn A   079123456789  Việt Nam   Đã có ở đích       Khách #100
  2  Trần Thị B     —             Việt Nam   Cảnh báo trùng     Trùng điện thoại: #101 (o) Bỏ qua ( ) Vẫn tạo
  3  Lê Văn C       M0000001      Nhật Bản   Hợp lệ
  4  Phạm D         —             Việt Nam   Không sao được     Khách nguồn đã ẩn danh hoá
                                                   [Quay lại]  [Áp dụng]  [Đóng]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, A-81)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-03-08-1 | **Đã quyết theo mặc định (dev 2026-11-21, A-81).** Dùng `form-dialog` dạng khối tuần tự (A Xác nhận → B Xem trước → C Kết quả) trong một hộp `dialog-xl`, footer tự dựng; không dựng `wizard` vì khung chưa có consumer và `mat-stepper` chưa có wrapper `g-*` | Dựng `wizard` ba bước (`mat-stepper`, bước cuối không sửa lại): trở thành consumer đầu tiên, cần dev xác nhận và thêm wrapper ở lõi (việc của dev, không tự sửa `src/Core/FE`); chưa kiểm bằng gate nào |
| UI-03-08-2 | Lối vào là nút ở thanh công cụ danh sách khách cùng hộp chọn trong lưới (đúng SRS); chọn dòng chỉ trong trang hiện tại, nên một lần sao tối đa một trang (50 dòng, và CF-11 của đích) | Giữ lựa chọn qua nhiều trang (ngoài khung `list`, cần thêm cơ chế giữ chọn); thêm nút "Sao chép tất cả khớp bộ lọc" (ngoài SRS, vượt CF-11) |
| UI-03-08-3 | Hộp `dialog-xl` mở với `disableClose`, đóng bị khoá khi đang xử lý | Cỡ `2xl` cho bảng rộng hơn; hộp `fullscreen` không footer: quá lớn cho tối đa 100 dòng |
| UI-03-08-4 | Xem trước và Kết quả trả trọn trong phản hồi và hiện hết (tối đa CF-11 ≤ 100 dòng), không phân trang | Phân trang 50 dòng ở trình duyệt (thêm thao tác, không cần vì tối đa 100 dòng) |
| UI-03-08-5 | Lựa chọn Bỏ qua hoặc Vẫn tạo là `choice` hai giá trị trên TỪNG dòng Cảnh báo trùng, mặc định Bỏ qua (đúng SRS) | Thêm nút "Vẫn tạo tất cả cảnh báo" (ngoài SRS, dễ tạo trùng hàng loạt); hộp chọn một lần cho cả lô |
| UI-03-08-6 | Đổi ô Khách sạn nguồn hoặc tập khách đã chọn sau khi mở hộp không làm được (hộp đóng, chọn lại ở danh sách); sau khi Áp dụng, nút `Xem ở khách sạn của tôi` ở khối C đưa người dùng sang khách sạn đích [AI đề xuất] | Bỏ nút (người dùng tự đổi ô Khách sạn, đúng bước 8 của SRS); thêm bước tự chuyển sang khách sạn đích không hỏi (mất ngữ cảnh nguồn) |
| UI-03-08-7 | Số giấy tờ hiện nguyên văn ở khối A, B, C và bảng khách trùng (D90) | Che một phần số (trái D90 và BR-M03-051) |
| UI-03-08-8 | Không có ô lý do, không Xuất Excel kết quả, không nút "Dừng" khi đang chạy (SRS: lý do không bắt buộc, không xuất file; mỗi khách một giao dịch, không có đường huỷ giữa chừng) | Thêm "Sao chép danh sách lỗi" hoặc `Xuất Excel` kết quả (ngoài SRS); thêm "Dừng" cần cơ chế dừng ở máy chủ, các khách đã ghi vẫn giữ |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) (đợt 2 MOD-03), tám điểm UI-03-08-1…8; riêng UI-03-08-1 là `CẦN QUYẾT` vì `wizard` chưa có consumer.
- [AI đề xuất, A-97] Hạng khách theo khách sạn: bản sao ánh xạ hạng theo `Code` ở khách sạn đích, không thấy thì để trống; bảng Xem trước và Kết quả không báo riêng việc để trống (R-03-08-18).
- **OQ-M03-037** (pháp chế PC-13): cơ sở pháp lý khi hai khách sạn là hai pháp nhân khác nhau và việc bản sao có ghi nguồn. Mặc định đang dùng: cho phép, ghi nhật ký khách sạn nguồn, mã nguồn, khách sạn đích, mã đích; không sao đồng ý nhận thông báo và khách đã ẩn danh hoá; bản sao không ghi nguồn vì không có cột liên kết. PC-8 (hồ sơ dùng chung giữa các khách sạn) đã đóng theo D93 (chuỗi chung pháp nhân).
- **OQ-M03-049** (liên quan Q-05): tệp luồng ghi K69 "không ghi số giấy tờ" ở nhật ký, nhưng SRS (D90, BR-M03-062) đòi nhật ký thêm bản ghi `Customer` ghi số giấy tờ nguyên văn như mọi cột; chờ pháp chế. Theo A-67 chuỗi nhật ký do PMS soạn nên đang dùng hướng giảm thiểu của Q-05: dòng thêm bản ghi của bản sao KHÔNG chứa giá trị bảy cột cá nhân (R-03-08-24, thống nhất R-03-03-61); dev xác nhận ở A-81.
- Ghi nhận để dev biết (không có mã câu hỏi): (a) SRS không nói rõ kết quả Xem trước và bảng kết quả có lưu hay không; đang trả trọn trong phản hồi và lưu `ResultJson` ở `CommandRequest` chỉ để trả lại khi gửi lại cùng `RequestId` (R-03-08-17) [AI đề xuất]; (b) `DepartmentId` của dòng nhật ký sao chép đặt là khách sạn đích (R-03-08-23) [AI đề xuất]; (c) chọn tất cả trên trang có thể vượt CF-11 khi CF-11 nhỏ hơn cỡ trang (CF-11 trong `Hotel.BatchChunkSize` là 10 đến 100): khi đó Xem trước khoá và người dùng bỏ bớt dòng; (d) giai đoạn 1 luồng phẳng nên "tập khách sạn người dùng được gán" là mọi khách sạn Sử dụng (A-10, D12).
