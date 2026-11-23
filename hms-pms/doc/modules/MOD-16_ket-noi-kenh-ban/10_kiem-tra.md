---
part_of: MOD-16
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
- [x] Mục 6 nhắc đủ mọi luồng `XF`, sự kiện `EV` và bất biến `INV` của module theo hợp đồng bản 0.4.16
- [x] Tài liệu module không chứa giá trị khoá thật, chỉ có tên cột và nơi lưu (quy tắc của bộ nhớ dự án; phần mềm không mã hoá hay che khoá, D90)
- [x] Đặc tả không viết định dạng truyền tin của Hotel Link; mọi điều chưa biết là điểm mở có đề xuất mặc định
- [ ] Người dùng xem và xác nhận phạm vi bản đầu (phòng trống, giá, Stop Sell, kéo đơn mới, sửa, huỷ); chỗ đặt ánh xạ đã chốt ở bảng riêng của MOD-16 (OQ-M16-029, D54) và thiết kế bảng đã duyệt (D55)
- [ ] Có tài liệu API đối tác Hotel Link và đối tác địa phương (HL-1, HL-4, OQ-M16-001, OQ-M16-009)
- [ ] Module liên quan sửa theo danh sách ở mục 13 hàng 0.4.15 và 0.4.16 của hợp đồng: MOD-06 (CMD-08, INV-30, ràng buộc duy nhất `OnlineCode`, VW-04 lọc `OnlineCode`, XF-35), MOD-02 (cờ CF-33, EV-31, XF-37), MOD-04 (VW-08 dạng khoảng ngày), `used_by` của MOD-01, MOD-02, MOD-03, MOD-04, MOD-06, MOD-11
- [ ] Kế toán thuế xác nhận KT-14 và hoá đơn đơn kênh (OQ-M16-016); Hotel Link xác nhận kiểu giá kênh chờ ở chiều đi, hiện đẩy giá đã gồm thuế phí theo `IsNET` (D61, AI suy từ D60, OQ-M16-013); giá về đã gồm thuế phí theo lời người dùng (OQ-M16-037, D60); tỷ giá đã chốt không chờ kế toán (OQ-M16-039, OQ-M16-040, D59); pháp chế xác nhận PC-12 (OQ-M16-017)
- [x] Đã rà theo hợp đồng 0.4.16 (D53): cách kéo và cách áp (CF-39, CF-40), Chờ duyệt gộp vào danh sách Cần xử lý với mã lý do `DUYET_TAY`, kiểm còn phòng trước khi áp và lúc bấm Duyệt (INV-35), huy hiệu và EV-32 cho MOD-14, kiểm Đóng ngày NA-36 (CF-41), loại `XOA_PHONG` của EV-31, bốn điểm CMD-08 do MOD-06 chốt (bỏ qua Cancel và NoShow, `CAN_XEP_LAI`, ràng buộc duy nhất `OnlineCode` cho mọi đơn, cảnh báo khi sửa hoặc xoá `OnlineCode`)
- [ ] MOD-14 nhận EV-32 và báo quản lý khi `HET_PHONG` (OQ-M16-036); MOD-11 thêm NA-36 vào bảng danh mục kiểm; MOD-02 phát EV-31 loại `XOA_PHONG`
- [x] Rà theo quyết định D75 (hợp đồng 0.4.32): VW-09 kèm `HotelId` ở BR-M16-004, BR-M16-030, BR-M16-045, BR-M16-096; INV-37 ở mục 5 và mục 6; AC-M16-139, AC-M16-140 và AC-M16-141; khung `Channel*` và tên cột không đổi (D73); `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo D82 và hợp đồng 0.4.36 (2026-11-19): bảng khả năng theo DC-21 (BR-M16-138, BR-M16-139, BR-M16-140), vận hành theo mã đã chạy (BR-M16-141, BR-M16-142, BR-M16-143, BR-M16-144, BR-M16-145), kéo và xác nhận đơn (BR-M16-151, BR-M16-152, BR-M16-153, BR-M16-154, BR-M16-155), đối chiếu số phòng trống trên kênh và cảnh báo đầy kho (BR-M16-149, BR-M16-150), ánh xạ và đơn theo khả năng (BR-M16-146, BR-M16-147, BR-M16-148, BR-M16-156, BR-M16-157); `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo D90 và hợp đồng 0.4.42 (2026-11-19, module version 0.12): `AuthKeyCipher` thành `AuthKey` nguyên văn, Property ID và Authentication Key hiện đầy đủ (BR-M16-008, BR-M16-129, BR-M16-158), ô trống ở nhập khoá bị từ chối và xoá khoá giữ riêng (BR-M16-159, BR-M16-032), bỏ INV-33 và dẫn INV-22 (BR-M16-021 trỏ GAP-51), bỏ "đã lược khoá và token" ở thông điệp lỗi và nhật ký (BR-M16-011, BR-M16-143, BR-M16-144, BR-M16-145), nhật ký của core ghi giá trị trước và sau của khoá (BR-M16-007); giữ che dữ liệu cá nhân hết hạn lưu (BR-M16-095, BR-M16-130, BR-M16-117); AC-M16-163 và AC-M16-164 mới
- [x] Rà theo D91 và hợp đồng 0.4.43 (2026-11-19, module version 0.13): `ERR-BUSY` của CMD-08 là lỗi tạm thời thử lại sau `RetryBackoffMinutes` phút, không tính lượt, không NeedAction (BR-M16-160, BR-M16-099, BR-M16-100, AC-M16-165, OQ-M16-059); mục 6 thêm hàng TX-24; chữ của BR-M16-016, hàng VW-02 và AC-M16-014 khớp cột `FreeRooms`; MOD-16 không nhắc mã `VNM`; `contract` giữ `SRS-FLOWS@0.4.0`
- [ ] Người dùng xem ba mặc định của D90 do AI chốt: ô khoá trống bị từ chối (OQ-M16-056), bỏ cấm ghi token và lược khoá khỏi nhật ký (OQ-M16-057), giữ câu không chép dữ liệu cá nhân của người đặt vào nhật ký và tệp xuất (OQ-M16-058)
- [ ] Hotel Link xác nhận khả năng đẩy giá và đẩy Stop Sell, môi trường thử riêng, số ngày tối đa mỗi lần gọi, giới hạn tần suất, tài khoản kiểu Basic (OQ-M16-041, OQ-M16-045, OQ-M16-048, OQ-M16-054); người dùng tải tài liệu kỹ thuật công khai về nguồn (OQ-M16-044)
- [ ] Điều phối xét đổi hợp đồng: ngoại lệ khi đẩy giá Không ở CF-38 và thao tác không đến ở CMD-08 (OQ-M16-052, OQ-M16-053); `MaxDaysPerCall` ở CF-34 và ghi chú chạy khô ở CF-36 đã có từ hợp đồng 0.4.36 (OQ-M16-041, OQ-M16-045, OQ-M16-052, OQ-M16-053)
- [x] Rà theo hợp đồng 0.4.44 (2026-11-20, R10b, module version 0.14): `ERR-BUSY` của CMD-08 khớp XF-35 bước 6 và TX-24 (BR-M16-160; OQ-M16-059 đóng); phong bì sự kiện thiếu trường theo DC-10 (BR-M16-060, AC-M16-166); `HeldRooms` gồm phòng-đơn của phòng ngoài tập cho thuê (BR-M16-016, AC-M16-167); `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.45 (2026-11-20, R11, module version 0.15, mã K4-01): `RequestId` một lần cho mỗi ý định thao tác (BR-M16-005, AC-M16-006); đã đọc 167 AC (ô quá dài chỉ đọc khoảng 900 ký tự đầu), F03 và F05; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.47 (2026-11-20, R13b, module version 0.16, mã K6-01): EV-01 mang `IsHold`, đơn tạm giữ vẫn đẩy số phòng trống lên kênh (BR-M16-059, BR-M16-061); chỉ thêm ghi chú ở `06_tich-hop`, không đổi mã; `contract` giữ `SRS-FLOWS@0.4.0`
- [ ] Người dùng đã đọc và xác nhận đủ ý so với nguồn
