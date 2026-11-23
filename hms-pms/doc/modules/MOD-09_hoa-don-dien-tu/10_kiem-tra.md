---
part_of: MOD-09
file: 10_kiem-tra.md
kind: checklist
read_first: 00_index.md
---
## 10. Danh sách kiểm tra

- [x] Khối YAML đủ khoá; `functions` khớp các chức năng ở mục 4
- [x] Đủ 10 tiêu đề `##` đúng thứ tự; mỗi chức năng đủ 9 khối `####` đúng thứ tự
- [x] Mọi mã đúng biểu thức và không trùng
- [x] Mọi mã được nhắc tới đã được định nghĩa
- [x] Mọi `BR` có ít nhất một `AC`
- [x] Mọi mã hành động nằm đúng chức năng và có trong mục 2
- [x] Mọi thẻ điểm chưa chắc trong thân file có mã `OQ` ở mục 8; mọi `OQ` được nhắc trong thân file
- [x] Không còn cụm bị cấm theo mục 8 và mục 9 của chuẩn (`02_chuan-md.md`)
- [x] Mọi file trong `sources` có hàng ở mục 9
- [x] Mục 6 nhắc đủ mọi luồng `XF`, sự kiện `EV` và bất biến `INV` của module theo hợp đồng bản 0.4.45 (khoá `contract` giữ 0.4.0) và có bảng khả năng của ba bộ chuyển đổi theo DC-21
- [x] Người mua là đối tác bắt buộc mã số thuế và địa chỉ khi lưu nháp (D88): BR-M09-143, AC-M09-218, AC-M09-219, AC-M09-220, AC-M09-221, AC-M09-222, AC-M09-223, AC-M09-224; người mua có mã số thuế thì có địa chỉ ở mọi nguồn (BR-M09-146, AC-M09-227; OQ-M09-062 đã đóng theo D89)
- [ ] Kế toán thuế xác nhận ngày lập pháp lý, lập chậm, tiền đặt cọc, công thức thuế phí, ánh xạ mức 0, gộp dòng và tách hoá đơn, bỏ dòng nhập tay (KT-4), thoả thuận với người mua, mã số thuế, người mua không lấy hoá đơn và đền bù trong hoá đơn (OQ-M09-002, OQ-M09-003, OQ-M09-021, OQ-M09-022, OQ-M09-023, OQ-M09-026, OQ-M09-027, OQ-M09-063, OQ-M09-065)
- [ ] Pháp chế xác nhận bản sao dữ liệu cá nhân của hoá đơn, thông tin khách của bill, thời hạn lưu (OQ-M09-019) và file hoá đơn xem trong ứng dụng (OQ-M09-055, OQ-M09-056, OQ-M09-060)
- [x] Phạm vi đợt 1 nêu rõ ở `00_index.md`: bảng khai báo ba bộ chuyển đổi, cổng và sự kiện đã đăng ký, AC thuộc đợt 1 và đợt sau (BR-M09-144, BR-M09-145, AC-M09-225, AC-M09-226); NA-30 đợt 1 luôn trả dòng Đạt để NA-32 không chặn Đóng ngày
- [x] Lấy số giấy tờ của khách điền sẵn `BuyerIdType` theo ánh xạ loại giấy tờ (BR-M09-129, AC-M09-228, AC-M09-229); số giấy tờ người mua lưu và hiện nguyên văn (BR-M09-010, BR-M09-150, AC-M09-238, AC-M09-241); khoá và mật khẩu nhà cung cấp lưu nguyên văn, để trống ô khoá là xoá khoá (BR-M09-012, BR-M09-073, BR-M09-116, AC-M09-083, AC-M09-160); payload log ghi nguyên nội dung (BR-M09-013, OQ-M09-068); `PaymentMethod` điền sẵn từ thanh toán của bill (BR-M09-147, AC-M09-230); `ApiEndpoint` bắt buộc `https://` (BR-M09-069, AC-M09-231); cờ `SendBuyerIdToProvider` (BR-M09-075, AC-M09-232, AC-M09-239); cảnh báo lập chậm mặc định 3 ngày (BR-M09-102, AC-M09-236); đọc số tiền bằng chữ tới nghìn tỷ (BR-M09-093, AC-M09-233, AC-M09-234); bộ lọc của VW-12 (BR-M09-090, AC-M09-235); `ERR-BUSY` khi ký (BR-M09-148, AC-M09-237)
- [x] Hai hành động Lấy số giấy tờ của khách và Xem nội dung gửi và nhận là hành động thường khai `default: deny` (OQ-M09-067 đã đóng theo D91; BR-M09-026, BR-M09-087, AC-M09-250, AC-M09-251)
- [ ] Người dùng xác nhận việc ghi nguyên token, khoá, mật khẩu vào payload nhật ký nhà cung cấp và việc dọn payload khi hết thời hạn lưu (OQ-M09-068, OQ-M09-019, BR-M09-013, BR-M09-113)
- [x] Hợp đồng 0.4.41: khoảng ký nửa mở của NA-30 phần (a) (BR-M09-149, AC-M09-240); NA-30 phần (c) chỉ chạy khi có chức năng ký, trước đó luôn một dòng Đạt (BR-M09-145, AC-M09-226; OQ-M09-066 đã đóng); cột `SendBuyerIdToProvider` ở mục 2.3 (BR-M09-075, BR-M09-129; phần chỉ gửi khi nhà cung cấp đòi còn chờ pháp chế, OQ-M09-055)
- [ ] Kế toán thuế xác nhận giá trị kết hợp của `PaymentMethod`, cận dưới 5 năm của thời hạn lưu chứng từ và loại đích cho giấy phép lái xe (OQ-M09-063, OQ-M09-065, OQ-M09-064)
- [ ] Viết ba bộ chuyển đổi `MINVOICE`, `FAST`, `VIETTEL` theo bảng khả năng ở mục 6 và chạy thật ở chế độ Thử trước khi chuyển sang Thật (OQ-M09-001, OQ-M09-044)
- [ ] Nhà cung cấp hoặc chuyên gia xác nhận các khả năng đang khai là không có cùng điểm chưa chắc của ba bộ chuyển đổi (OQ-M09-036, OQ-M09-037, OQ-M09-038, OQ-M09-039, OQ-M09-040, OQ-M09-041, OQ-M09-042, OQ-M09-043, OQ-M09-045, OQ-M09-046, OQ-M09-047, OQ-M09-048, OQ-M09-049, OQ-M09-050, OQ-M09-051, OQ-M09-052, OQ-M09-053, OQ-M09-054, OQ-M09-057, OQ-M09-058, OQ-M09-059, OQ-M09-061)
- [x] Đợt R10 (D91, hợp đồng 0.4.43): `RequestId` chỉ lưu Thành công và `ERR-STATE` (BR-M09-009, AC-M09-249); `ApiUsername` và `ApiSecret` bắt buộc theo bộ chuyển đổi và hỏi xác nhận khi xoá khoá của cấu hình đã dùng (BR-M09-151, BR-M09-152, AC-M09-083, AC-M09-245, AC-M09-246, AC-M09-247); nhật ký ghi giá trị khoá như mọi cột (BR-M09-072, AC-M09-241); VW-09 chia lô 100 mã (BR-M09-026, AC-M09-248); số căn cước 13 đến 20 ký tự và số giấy tờ quá 20 ký tự (BR-M09-129, AC-M09-242, AC-M09-243); tổng tiền tối đa 13 chữ số phần nguyên (BR-M09-093, AC-M09-244); bảng AC đợt 1 cần cắt vế ký ở `00_index.md` (R9-09-03); khách xoá ở MOD-03 khi là người mua của nháp (BR-M09-153, AC-M09-252, OQ-M09-070)
- [x] Đợt R10b (hợp đồng 0.4.44): lời gọi VW-09 của MOD-09 nêu danh sách cột cố định theo ba loại, không xin số giấy tờ ở VW-09 (BR-M09-154, AC-M09-253); phong bì EV-11, EV-24, EV-30 thiếu mã đối tượng hoặc thời điểm không xử lý và thiếu người thực hiện hoặc ngày vẫn xử lý (BR-M09-155, AC-M09-254); `ApiUsername` của `FAST` bắt buộc theo ND-5, giữ mặc định (BR-M09-151, OQ-M09-069)
- [x] Đợt R11 (hợp đồng 0.4.45): `RequestId` sinh một lần cho mỗi ý định thao tác và giữ khi bấm lại hoặc tải lại màn hình (BR-M09-009, AC-M09-249); ánh xạ mức thuế 0 chỉ gán được một loại giữ nguyên thiết kế, ghi lại là điểm có thể sai pháp lý chờ kế toán thuế (BR-M09-080, AC-M09-092, OQ-M09-003; K4-06)
- [x] Đợt R13 (hợp đồng 0.4.46, D92, D93): người mua mặc định là đối tác của đơn OTA, đứng trước thông tin khách của bill, người dùng đổi được (BR-M09-156, AC-M09-255); lời gọi VW-09 đọc `IsOta` nêu đúng ba cột (BR-M09-154); thuế suất chỉ 0, 5, 8, 10, mức lạ chỉ còn dữ liệu cũ (BR-M09-080, AC-M09-256); AC dùng Mở lại ngày hoặc EV-11 đặt rõ CF-30 lớn hơn 0 (AC-M09-028, AC-M09-061, AC-M09-226, AC-M09-254)
- [x] Đợt R13b (hợp đồng 0.4.47): AC-M09-043 đặt CF-30 lớn hơn 0 ở phần Cho (K6-07)
- [ ] Người dùng xác nhận từng bộ chuyển đổi (`MINVOICE`, `FAST`, `VIETTEL`) có bắt buộc `ApiUsername` và `ApiSecret` không (OQ-M09-069; ND-5 ở mục 14 của hợp đồng 0.4.44 hỏi riêng `ApiUsername` của `FAST`)
- [ ] Người dùng đã đọc và xác nhận đủ ý so với nguồn
