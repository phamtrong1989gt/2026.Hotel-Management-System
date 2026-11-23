---
part_of: MOD-03
file: 04_F08_sao-chep-ho-so-khach-tu-khach-san-khac.md
kind: function
function: M03-F08
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F08.md]
---
### M03-F08 Sao chép hồ sơ khách từ khách sạn khác

#### Mục đích
Cho lễ tân đưa thông tin nhận dạng và liên hệ của khách đã có ở một khách sạn khác sang khách sạn mình đang làm việc, để khỏi nhập lại khi khách quen đến khách sạn khác. Bản sao là hồ sơ khách mới, độc lập với bản gốc: không liên kết, không tự đồng bộ, sửa hay ẩn danh hoá một bên không ảnh hưởng bên kia (D75, D77). Chức năng chỉ sao hồ sơ `Customer`; không sao đồng ý nhận thông báo, đối tác hay nhóm nguồn khách.

#### Tác nhân và tiền điều kiện
Lễ tân, Nhân viên chăm sóc khách hàng. Phạm vi `per_hotel`: khách sạn đích là khách sạn đã chọn khi vào M03-F03, chọn rồi không đổi (D13); khách sạn nguồn là khách sạn đang xem ở ô Khách sạn của danh sách khách (BR-M03-138). Chức năng mở từ danh sách khách M03-F03 đang xem khách sạn khác với khách sạn đích. Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn nguồn là khách sạn Sử dụng thuộc tập khách sạn người dùng được gán (VW-07, BR-M03-140); đã chọn ít nhất một khách ở danh sách.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M03-F08-COPY | Nút Sao chép về khách sạn của tôi trên thanh công cụ danh sách khách (M03-F03); ô chọn từng khách và ô Chọn tất cả trên trang của danh sách; nút Xem trước; ô chọn Bỏ qua hoặc Vẫn tạo ở dòng Cảnh báo trùng; nút Áp dụng | Chọn khách ở khách sạn đang xem, xem trước từng khách rồi sao chép thành hồ sơ mới ở khách sạn đích; hành động nhạy cảm, lý do không bắt buộc, có nhật ký (BR-M03-149) | Nút Sao chép về khách sạn của tôi bật khi danh sách đang xem khách sạn khác với khách sạn đích và đã chọn ít nhất một khách, kể cả khi màn đang chỉ đọc; khoá khi đang xem đúng khách sạn đích (BR-M03-139); nút Xem trước khoá khi chọn quá CF-11 khách (BR-M03-141); nút Áp dụng khoá khi chưa xem trước, khi không còn dòng nào sẽ ghi hoặc đang xử lý |
| - | Bảng kết quả xem trước; bảng kết quả áp dụng | Mỗi khách một dòng: họ tên và số giấy tờ nguyên văn của khách nguồn, kết quả (BR-M03-142), mã khách ở đích khi có, lý do khi Bỏ qua, mã khi Lỗi | Luôn hiện trong hộp thoại sau Xem trước hoặc Áp dụng |
| - | Nút Đóng | Đóng hộp thoại; chưa Áp dụng thì không ghi gì | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (khách sạn đích) | int, tham chiếu `Hotel` | có | khách sạn đã chọn lúc mở, không đổi | khách sạn đã chọn lúc mở | BR-M03-001, BR-M03-140 |
| `SourceHotelId` | int, tham chiếu `Hotel` | có | khách sạn Sử dụng thuộc tập người dùng được gán, khác `HotelId` | khách sạn đang xem ở ô Khách sạn | BR-M03-139, BR-M03-140 |
| `SourceCustomerIds` | danh sách int, tham chiếu `Customer` | có | từ 1 tới CF-11 của khách sạn đích; mọi khách thuộc `SourceHotelId` | khách đã chọn | BR-M03-140, BR-M03-141 |
| `DuplicateChoice` | một giá trị cho mỗi dòng Cảnh báo trùng | không | Bỏ qua hoặc Vẫn tạo | Bỏ qua | BR-M03-143 |
| `RequestId` | mã do giao diện sinh | có | một mã cho mỗi ý định sao chép (sinh khi mở màn Sao chép), giữ khi bấm lại hoặc tải lại, mã mới sau Thành công hoặc `ERR-STATE` | tự sinh | BR-M03-144 |
| `FullName` (của khách mới) | nvarchar | có | tối đa 100 ký tự | chép từ khách nguồn | BR-M03-145 |
| `Sex` (của khách mới) | tinyint | có | 0 Nam; 1 Nữ; 2 Khác | chép từ khách nguồn | BR-M03-145 |
| `Birthday` (của khách mới) | datetime2, chỉ dùng phần ngày | không | - | chép từ khách nguồn | BR-M03-145 |
| `NationalityId` (của khách mới) | int, tham chiếu `Nationality` | có | - | chép từ khách nguồn | BR-M03-145 |
| `GuestClassId` (của khách mới) | int, tham chiếu `GuestClass` | không | - | chép từ khách nguồn | BR-M03-145 |
| `IdentificationCard` (của khách mới) | nvarchar | không | tối đa 50 ký tự | chép nguyên văn từ khách nguồn | BR-M03-145, BR-M03-147 |
| `IdentificationType` (của khách mới) | tinyint | có khi khách nguồn có số giấy tờ | 0, 1, 2, 3 hoặc 9 | chép từ khách nguồn; trống khi khách nguồn không có số | BR-M03-145, BR-M03-151 |
| `Phone` (của khách mới) | nvarchar | không | tối đa 20 ký tự | chép từ khách nguồn | BR-M03-145 |
| `Email` (của khách mới) | nvarchar | không | tối đa 100 ký tự | chép từ khách nguồn | BR-M03-145 |
| `Address` (của khách mới) | nvarchar | không | tối đa 200 ký tự | chép từ khách nguồn | BR-M03-145 |
| `CareStaffId`, `Note` (của khách mới) | int, nvarchar | không | - | trống | BR-M03-146 |
| `IsAnonymized`, `IdDocRevision`, `MergedIntoId` (của khách mới) | bit, int, int | `IsAnonymized` và `IdDocRevision` có | - | false, 0, trống | BR-M03-148 |
| `CreatedDate`, `CreatedUser` (của khách mới) | datetime2, int | có | - | thời điểm sao, người dùng đang đăng nhập | BR-M03-148 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M03-001, BR-M03-002, BR-M03-003, BR-M03-136, BR-M03-138.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M03-139 | PHẢI | Nút Sao chép về khách sạn của tôi nằm ở thanh công cụ danh sách khách của M03-F03. Khách sạn đích là khách sạn đã chọn lúc mở chức năng; khách sạn nguồn là khách sạn đang xem ở ô Khách sạn. Nút bật khi khách sạn đang xem khác khách sạn đích và đã chọn ít nhất một khách; nút bật được cả khi màn đang chỉ đọc (BR-M03-138), là nút ghi duy nhất của màn còn bật ở chế độ đó; nút khoá khi đang xem đúng khách sạn đích. Bấm nút mở hộp thoại nêu khách sạn nguồn, khách sạn đích và số khách đã chọn. | D77; D76; BR-M03-138 |
| BR-M03-140 | PHẢI | Máy chủ chỉ đọc hồ sơ khách của khách sạn nguồn khi khách sạn nguồn là khách sạn Sử dụng thuộc tập khách sạn người dùng được gán (VW-07, INV-05) và mỗi mã khách gửi lên thuộc khách sạn nguồn. Máy chủ chỉ ghi `Customer` và `CustomerChannelConsent` mới vào khách sạn đích, `HotelId` của bản ghi mới là khách sạn đích (ngoại lệ có tên về sao chép hồ sơ khách của INV-05, INV-37). Khách sạn nguồn trùng khách sạn đích, khách sạn nguồn Ngừng sử dụng hoặc ngoài tập được gán, hoặc có mã khách không thuộc khách sạn nguồn thì máy chủ từ chối cả lệnh và không ghi. | D77; INV-05; INV-37; D76 |
| BR-M03-141 | PHẢI | Mỗi lần sao chép tối đa số khách bằng CF-11 của khách sạn đích (kích thước lô con, mặc định 50), đọc qua VW-07 như BR-M03-118 đọc CF-10 và CF-11. Chọn nhiều hơn thì nút Xem trước khoá và hộp thoại hiện "Chỉ chọn tối đa {N} khách mỗi lần" ({N} là CF-11 của khách sạn đích); máy chủ từ chối lệnh vượt trần. Một lần sao chép chạy trọn trong một lượt, không chia lô và không dùng `BatchOperation`. | D77; CF-11; DC-13 |
| BR-M03-142 | PHẢI | Xem trước không ghi gì. Với mỗi khách đã chọn, hệ thống đọc khách nguồn và trả đúng một trong năm kết quả, kiểm theo thứ tự: (1) Không sao được vì khách nguồn đã bị gộp (`MergedIntoId` khác trống); (2) Không sao được vì khách nguồn đã ẩn danh hoá (`IsAnonymized` true); (3) Đã có ở khách sạn đích: khách sạn đích có khách chưa ẩn danh hoá và chưa bị gộp trùng cả `IdentificationCard` (có giá trị) và `NationalityId` theo cùng quy tắc của CMD-04 (BR-M03-067), kèm mã khách ở đích (khách có `Id` nhỏ nhất nếu có nhiều), dòng này bị bỏ qua; (4) Cảnh báo trùng: không thuộc kết quả (3) và khách sạn đích có khách chưa ẩn danh hoá và chưa bị gộp trùng `IdentificationCard` khác `NationalityId`, hoặc trùng `Phone` theo tiêu chí cảnh báo mềm của QĐ #29 (BR-M03-053, BR-M03-068), hoặc trùng cả họ tên, `Birthday` và `NationalityId` theo BR-M03-174, kèm danh sách khách trùng (họ tên, số giấy tờ nguyên văn, quốc tịch, `Phone`, nhãn tiêu chí khớp); (5) Hợp lệ (sẽ tạo): mọi trường hợp còn lại. Mỗi dòng hiện họ tên và số giấy tờ nguyên văn của khách nguồn. | D77; BR-M03-053; BR-M03-067; BR-M03-068; QĐ #29 |
| BR-M03-174 | PHẢI | Tiêu chí cảnh báo trùng thứ ba của xem trước (kết quả (4) của BR-M03-142), dành cho khách không có số giấy tờ và không có điện thoại (trẻ em, khách không mang giấy tờ) vốn luôn Hợp lệ nếu chỉ xét hai tiêu chí cũ: khách sạn đích có khách chưa ẩn danh hoá và chưa bị gộp có `FullName` bằng của khách nguồn (so sau khi cắt khoảng trắng đầu và cuối, gộp khoảng trắng liên tiếp, không phân biệt hoa thường), cùng `Birthday` (cả hai có giá trị) và cùng `NationalityId` thì dòng là Cảnh báo trùng với nhãn "Trùng họ tên, ngày sinh và quốc tịch"; một bên thiếu `Birthday` thì không áp tiêu chí này. Cùng cơ chế chọn Bỏ qua hoặc Vẫn tạo của BR-M03-143. Tiêu chí chỉ áp cho xem trước của M03-F08, không đổi quy tắc trùng của form thêm khách (BR-M03-053) hay CMD-04. | D89; R6-03-05; BR-M03-143 |
| BR-M03-143 | PHẢI | Với dòng Cảnh báo trùng, người dùng chọn Bỏ qua hoặc Vẫn tạo cho từng dòng, mặc định Bỏ qua; chỉ dòng chọn Vẫn tạo được ghi. Dòng Đã có ở khách sạn đích và dòng Không sao được không có ô chọn và không bao giờ được ghi. Cảnh báo KHÔNG tự chặn: ghi hay không chỉ theo lựa chọn của người dùng (như BR-M03-054). | D77; QĐ #29; BR-M03-054 |
| BR-M03-144 | PHẢI | Áp dụng ghi những dòng Hợp lệ và những dòng Cảnh báo trùng đã chọn Vẫn tạo. Lệnh Áp dụng mang `RequestId` do giao diện sinh một lần cho mỗi ý định sao chép (khi mở màn Sao chép; bấm lại, gửi lại hoặc tải lại màn hình vẫn dùng mã đó, chỉ sinh mã mới sau Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác; DC-08 từ hợp đồng 0.4.45), `HotelId` của khách sạn đích và người thực hiện (DC-02, DC-07, DC-08): gửi lại cùng (`HotelId`, `RequestId`) trả bảng kết quả của lần đầu (`ERR-DUP`) và không sao lần hai. Mỗi khách một giao dịch: đọc khách nguồn với khoá chia sẻ để ẩn danh hoá và gộp khách (khoá độc quyền, BR-M03-087, BR-M03-128) không chạy xen vào, chạy lại kiểm (1), (2), (3), rồi ghi `Customer` mới cùng các dòng đồng ý mặc định (BR-M03-074). Kết quả khác xem trước (nguồn vừa ẩn danh hoá hoặc bị gộp, đích vừa có khách trùng cả số giấy tờ và quốc tịch, kể cả do khách sao trước đó cùng lượt) thì dòng Bỏ qua kèm lý do, không ghi; dòng Hợp lệ mà lúc ghi thành Cảnh báo trùng cũng Bỏ qua kèm lý do vì người dùng chưa quyết định. Một khách lỗi không hoàn lại khách khác. Bảng kết quả mỗi dòng một trạng thái: Đã sao (kèm mã khách ở đích), Bỏ qua (kèm lý do) hoặc Lỗi (kèm mã). | D77; DC-08; INV-19; BR-M03-074 |
| BR-M03-145 | PHẢI | Chỉ sao các cột nhận dạng và liên hệ của `Customer`: `FullName`, `Sex`, `Birthday`, `NationalityId`, `GuestClassId`, `IdentificationCard`, `IdentificationType`, `Phone`, `Email`, `Address`. Số giấy tờ và loại giấy tờ đi cùng nhau: khách nguồn có số giấy tờ thì khách mới có cả số và loại, khách nguồn không có số thì khách mới không có cả hai (BR-M03-151; OQ-M03-025 đã đóng theo D88). Giá trị `NationalityId` và `GuestClassId` chép nguyên, kể cả khi danh mục đó đã Ngừng sử dụng (bản sao dữ liệu có sẵn, không phải chọn mới). | D77; BR-M03-042; BR-M03-043; D88 |
| BR-M03-146 | KHÔNG ĐƯỢC | Chức năng KHÔNG ĐƯỢC sao: dòng `CustomerChannelConsent` của khách nguồn (khách mới có hai dòng mặc định chưa đồng ý, BR-M03-074), `IdDocRevision` của nguồn (khách mới bắt đầu từ 0), `IsAnonymized`, `MergedIntoId`, `CareStaffId` (nhân viên chăm sóc của khách sạn nguồn), `Note` (ghi chú nội bộ), cột audit; KHÔNG ĐƯỢC sao `Partner` và `PartnerGroup`; KHÔNG ĐƯỢC sao khách nguồn đã ẩn danh hoá hoặc đã bị gộp. | D77 |
| BR-M03-147 | PHẢI | Máy chủ chép `IdentificationCard` của khách nguồn nguyên văn sang khách sạn đích (đã chuẩn hoá theo BR-M03-161, không mã hoá, không cột dẫn xuất). Xem trước, bảng kết quả và bảng khách trùng hiện số nguyên văn (BR-M03-051); dòng nhật ký riêng của hành động sao chép không ghi số giấy tờ (BR-M03-149). Chức năng không đọc qua VW-18. | D77; D90; BR-M03-050; BR-M03-051 |
| BR-M03-148 | PHẢI | Bản sao là hồ sơ `Customer` mới của khách sạn đích: `Id` mới, `HotelId` của khách sạn đích, `IsAnonymized` false, `IdDocRevision` 0, `MergedIntoId` trống, hai dòng đồng ý mặc định chưa đồng ý (BR-M03-074), `CreatedDate` và `CreatedUser` là thời điểm và người sao. Không có cột liên kết tới bản gốc và không tự đồng bộ: sửa, đổi số giấy tờ, ẩn danh hoá hoặc gộp một bên không đổi bên kia; sự kiện EV-24, EV-29 và EV-30 của một bên chỉ mang `HotelId` của bên đó. Sao chép không phát sự kiện nào. | D75; D77; INV-37 |
| BR-M03-149 | PHẢI | `M03-F08-COPY` là hành động nhạy cảm có mã riêng (mục 12 của hợp đồng); lý do KHÔNG bắt buộc và hộp thoại không có ô lý do. Mỗi khách có kết quả Đã sao sinh một dòng nhật ký của core ghi người thực hiện, thời điểm, khách sạn nguồn, mã khách nguồn, khách sạn đích và mã khách đích; dòng nhật ký riêng của hành động sao chép KHÔNG ghi số giấy tờ (chỉ ghi các mã nêu trên). Việc thêm bản ghi `Customer` ở khách sạn đích vẫn sinh nhật ký thêm bản ghi của core như mọi lần thêm khách (BR-M03-002), và nhật ký đó ghi số giấy tờ nguyên văn như mọi cột theo D90 (BR-M03-062, OQ-M03-049). Dòng Bỏ qua và Lỗi không sinh dòng nhật ký sao chép. Cơ sở pháp lý khi hai khách sạn là hai pháp nhân khác nhau chờ pháp chế (PC-13); mặc định cho phép và ghi nhật ký [CẦN XÁC NHẬN: OQ-M03-037]. | D77; mục 12; PC-13; BR-M03-062; D91 |

#### Luồng
Không áp dụng luồng chuẩn LF-M03-01, LF-M03-02, LF-M03-03, LF-M03-04 vì chức năng là một thao tác ghi riêng mở từ danh sách khách. Luồng riêng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Ở M03-F03 đổi ô Khách sạn sang khách sạn nguồn, chọn một hoặc nhiều khách ở danh sách, bấm Sao chép về khách sạn của tôi | Nút bật khi đang xem khách sạn khác khách sạn đích và đã chọn khách; hộp thoại nêu khách sạn nguồn, khách sạn đích, số khách (BR-M03-139) |
| 2 | Hệ thống | Kiểm số khách đã chọn so với CF-11 của khách sạn đích (VW-07) | Quá CF-11: nút Xem trước khoá, hiện "Chỉ chọn tối đa {N} khách mỗi lần" (BR-M03-141) |
| 3 | Người dùng | Bấm Xem trước | Máy chủ kiểm khách sạn nguồn và mã khách (BR-M03-140), trả năm kết quả từng khách, không ghi gì (BR-M03-142); sai điều kiện máy chủ: từ chối cả lệnh |
| 4 | Người dùng | Với dòng Cảnh báo trùng, chọn Bỏ qua hoặc Vẫn tạo; bấm Áp dụng | Mặc định Bỏ qua; nút Áp dụng khoá khi không còn dòng nào sẽ ghi (BR-M03-143) |
| 5 | Hệ thống | Với mỗi khách một giao dịch: đọc lại khách nguồn, chạy lại kiểm (1), (2), (3), ghi `Customer` mới và hai dòng đồng ý mặc định ở khách sạn đích | Khác xem trước: Bỏ qua kèm lý do; lỗi một khách: Lỗi kèm mã, không hoàn lại khách khác (BR-M03-144) |
| 6 | Hệ thống | Chép các cột ở BR-M03-145, gồm số giấy tờ nguyên văn; không sao các thứ ở BR-M03-146 | Bản sao độc lập với bản gốc (BR-M03-147, BR-M03-148) |
| 7 | Hệ thống | Ghi nhật ký cho mỗi khách Đã sao (BR-M03-149) rồi hiện bảng kết quả từng dòng | Đã sao kèm mã khách ở đích, Bỏ qua kèm lý do, Lỗi kèm mã |
| 8 | Người dùng | Bấm Đóng; muốn xem bản sao thì mở lại M03-F03 và chọn khách sạn đích ở ô Khách sạn | Danh sách của khách sạn đích có khách mới; khách ở khách sạn nguồn không đổi |

#### Hậu điều kiện
Sau Áp dụng: mỗi dòng Đã sao có một khách mới ở khách sạn đích (mười cột nhận dạng và liên hệ chép từ nguồn, số giấy tờ chép nguyên văn, hai dòng đồng ý chưa đồng ý, `IdDocRevision` 0) và một dòng nhật ký của core; dòng Bỏ qua và Lỗi không để lại dữ liệu; khách nguồn và mọi hồ sơ ở khách sạn nguồn không đổi; không có sự kiện nào được phát.

#### Nghiệm thu
AC-M03-001, AC-M03-002, AC-M03-003, AC-M03-137, AC-M03-138, AC-M03-139, AC-M03-140, AC-M03-141, AC-M03-142, AC-M03-143, AC-M03-144, AC-M03-145, AC-M03-146, AC-M03-147, AC-M03-155, AC-M03-179.

#### Nguồn
D77; D75; D76; hợp đồng INV-05 (ngoại lệ có tên về sao chép hồ sơ khách), INV-37, INV-19, DC-02, DC-07, DC-08, mục 12 (Sao chép hồ sơ khách từ khách sạn khác), mục 14 (PC-13); QĐ #29; quy tắc trùng của M03-F03 (BR-M03-053, BR-M03-067, BR-M03-068); D88.

