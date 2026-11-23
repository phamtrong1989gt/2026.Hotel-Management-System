---
part_of: MOD-03
file: 10_kiem-tra.md
kind: checklist
read_first: 00_index.md
---
## 10. Danh sách kiểm tra

- [ ] Khối YAML đủ khoá; `functions` khớp các chức năng ở mục 4
- [ ] Đủ 10 tiêu đề `##` đúng thứ tự; mỗi chức năng đủ 9 khối `####` đúng thứ tự
- [ ] Mọi mã đúng biểu thức và không trùng
- [ ] Mọi mã được nhắc tới đã được định nghĩa
- [ ] Mọi `BR` có ít nhất một `AC`
- [ ] Mọi mã hành động nằm đúng chức năng và có trong mục 2
- [ ] Mọi thẻ điểm chưa chắc trong thân file có mã `OQ` ở mục 8; mọi `OQ` được nhắc trong thân file
- [ ] Không còn cụm bị cấm theo mục 8 và mục 9 của chuẩn (`02_chuan-md.md`)
- [ ] Mọi file trong `sources` có hàng ở mục 9
- [ ] Bốn bảng có `HotelId`, mọi chức năng nêu phạm vi `per_hotel` và việc chọn khách sạn, không còn câu nói khách hoặc đối tác dùng chung hay không có `HotelId` (D75)
- [ ] Cột `Customer.IdentificationType` có ở mục 5, form M03-F03, CMD-04, VW-09, VW-18, M03-F05, M03-F07 và M03-F08 (D88; mỗi quy tắc mới đều có AC)
- [ ] Pháp chế xác nhận thị thực và ngưỡng tuổi trẻ em (OQ-M03-038); hợp đồng xác nhận đổi riêng loại giấy tờ (OQ-M03-039), giữ loại sau ẩn danh hoá (OQ-M03-040)
- [ ] VW-18 đọc số nguyên văn theo lô, không mục đích đọc, mã lý do hay nhật ký riêng, khớp hợp đồng 0.4.42 (BR-M03-104, BR-M03-106, BR-M03-155, BR-M03-159, AC-M03-156, AC-M03-157; D90; OQ-M03-050)
- [ ] Hợp đồng 0.4.40: `IdDocRevision` và EV-29 tính cả đổi họ tên, quốc tịch, loại giấy tờ và ngày sinh kèm `ChangedFields` (BR-M03-109, BR-M03-110, BR-M03-152, AC-M03-168); VW-09 chia ba nhóm cột và mỗi người đọc nhận đúng nhóm (BR-M03-114, AC-M03-169); CMD-09 và TX-25 ghi đồng ý kèm `ConsentSource` (BR-M03-167, BR-M03-168, AC-M03-170)
- [ ] Số giấy tờ lưu nguyên văn đã chuẩn hoá, hiện đầy đủ, không mã hoá, không che, không hành động xem riêng (BR-M03-050, BR-M03-051, BR-M03-052, BR-M03-161, BR-M03-178, AC-M03-037, AC-M03-038, AC-M03-159, AC-M03-187; OQ-M03-048); điện thoại, ngày sinh và họ tên (BR-M03-162, BR-M03-163, BR-M03-164); mã số thuế đối tác tối đa 20 ký tự và cảnh báo mềm (BR-M03-170, BR-M03-171); ẩn danh hoá và gộp khách che cả `Note` (BR-M03-088, BR-M03-129)
- [ ] Hợp đồng 0.4.41: một ô tick đồng ý là hai lệnh CMD-09 một kênh một lệnh (BR-M03-167, BR-M03-176, AC-M03-181); VW-09 nêu nhóm (b), nhóm (c) gồm `Sex` và `ConsentSource`, MOD-15 chỉ nhóm (a) và (b) (BR-M03-071, BR-M03-114, AC-M03-169); `PrefixPhone` làm gợi ý đầu số (BR-M03-045, AC-M03-184); email cùng định nghĩa với MOD-14 (BR-M03-026, BR-M03-046, AC-M03-182, AC-M03-183; dữ liệu cũ ở OQ-M03-047); cờ cắt khiếu nại chưa đóng của MOD-13 ở hộp thoại ẩn danh hoá và gộp khách (BR-M03-177, AC-M03-185, AC-M03-186)
- [ ] Pháp chế xác nhận các mẫu và ngưỡng do người viết đặt (OQ-M03-045), đường từ chối và bằng chứng đồng ý (OQ-M03-046), giữ hay che `Note` (OQ-M03-023)
- [ ] Nhật ký trước và sau của core ghi số giấy tờ nguyên văn như mọi cột (BR-M03-062, AC-M03-048, OQ-M03-049); không còn chức năng Xem đầy đủ giấy tờ và mã hành động của nó (D90, hợp đồng mục 12)
- [ ] Hợp đồng 0.4.43 (D91): tìm nhanh khớp chứa số giấy tờ từ 4 ký tự và điện thoại chuẩn hoá hai vế (BR-M03-056, BR-M03-179, BR-M03-180, AC-M03-042, AC-M03-188, AC-M03-189; OQ-M03-051); VW-09 tra khách theo danh sách tối đa 100 mã và bên đọc tự chia lô (BR-M03-169, BR-M03-181, AC-M03-193); `ForceCreate` chỉ có tác dụng ở `Duplicate` (BR-M03-067, AC-M03-051); core có mã hành động không chép giá trị cũ cho ẩn danh hoá và gộp khách theo CO-3, nhánh core chưa có là ngoại lệ pháp lý (BR-M03-062, BR-M03-091, AC-M03-126, AC-M03-195; OQ-M03-023)
- [ ] Bản sao khi nhận EV-24 và EV-30 theo D91: khiếu nại chưa đóng và `ErrorMessage` bị ghi đè, hồ sơ Đã khai báo không hiện ở ba màn thường, hồ sơ Đã khai báo của khách bị gộp đổi `CustomerId` (BR-M03-095, BR-M03-132, BR-M03-177, AC-M03-075, AC-M03-185, AC-M03-186, AC-M03-192); `ConsentSource` khi gộp (BR-M03-130, AC-M03-190); so sánh `Code` "KHACH_LE" (BR-M03-035, AC-M03-191); xoá khách là người mua của nháp hoá đơn (BR-M03-059, AC-M03-194, OQ-M03-052); một ô tick cho hai kênh đồng ý chờ pháp chế (BR-M03-165, OQ-M03-024)
- [ ] Hợp đồng 0.4.44 (R10b): VW-09 chỉ trả đúng các cột bên đọc nêu ở mỗi lời gọi, lời gọi thiếu danh sách cột hoặc xin cột ngoài phạm vi bị từ chối, MOD-14 không có số giấy tờ và MOD-15 không có nhóm (c) (BR-M03-104, BR-M03-114, BR-M03-182, AC-M03-196, AC-M03-197, OQ-M03-053); chữ về bản sao khiếu nại khớp MOD-13 (BR-M03-095, BR-M03-116, AC-M03-075)
- [ ] Đợt R11 (hợp đồng 0.4.45): form thêm khách không có nút Vẫn tạo mới khi trùng cả số giấy tờ và quốc tịch, cùng quy tắc với CMD-04 và sao chép hồ sơ khách (BR-M03-054, AC-M03-039, AC-M03-198; OQ-M03-054); chữ VW-09 của MOD-14 và nhóm (a) khớp hợp đồng (BR-M03-114, BR-M03-182); `RequestId` sao chép hồ sơ khách một lần cho mỗi ý định (BR-M03-144)
- [ ] Đợt R13 (hợp đồng 0.4.46, D93): cờ `IsOta` của nhóm nguồn khách, công bố qua VW-09 (BR-M03-184, AC-M03-201); nút Tạo đối tác từ khách này cho khách bỏ đi còn nợ, đối tác và khách là hai bản ghi tách, không tạo được đối tác mặc định (BR-M03-183, AC-M03-199, AC-M03-200); PC-8 đã đóng (OQ-M03-026)
- [ ] Pháp chế xác nhận cách xử lý họ tên và điện thoại của đối tác cá nhân khi khách ẩn danh hoá và khi hết nợ (OQ-M03-055)
- [ ] Người dùng đã đọc và xác nhận đủ ý so với nguồn
