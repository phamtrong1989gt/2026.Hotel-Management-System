# Backlog — RoomBlock

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] [FE] (lượt riêng; XONG 2026-11-23 — 41/41 + Room 48/48, xem state) `features/main/room-block`: M1 danh sách trong hộp `dialog-xl` (B17, chip + Xuất Excel, nút dòng «Gia hạn» chỉ OutOfOrder chưa đóng · «Mở khoá» chỉ chưa đóng), M2 hộp khoá phòng, M3 hộp gia hạn, B6 hộp khoá hàng loạt, M4 xác nhận mở khoá, M5 hộp cảnh báo đơn trùng; FE sinh MỘT `RequestId` mỗi lần mở hộp (sinh mới sau Thành công / ERR-STATE — `Data.ResultCode`) — VIBE · FE.
- [x] [FE] (XONG 2026-11-23) THÊM «Khoá phòng» vào menu ⋮ của dòng phòng và thanh hàng loạt của `features/main/room` (+ i18n), KHÔNG đổi hành vi cũ — VIBE · FE.
- [ ] [spec] Chờ coder chốt (decisions #15): có cần hộp liệt kê đơn trùng từng phòng sau khoá hàng loạt (cần DTO kết quả riêng ngoài `BatchActionResult`)? — SPEC · BE + FE.
- [x] [BE] Khi MOD-06 (#28) đăng ký cổng thật: kiểm lại `CheckBlockAsync` (Chặn / Cảnh báo / danh sách đơn) bằng cổng thật; gọi lại GATE-08 trong giao dịch từng phòng của khoá hàng loạt (R-02-05-37, hoãn như Room decisions #27) — VIBE · BE. — **XONG 2026-12-26** (RoomBlock decisions #38; Room #41): cổng THẬT đã đăng ký từ 2026-12-09; khoá hàng loạt chạy LẠI cổng trong giao dịch từng phòng, sau khoá tồn + khoá hàng phòng.
- [ ] [BE] Lô khoá phòng chưa ghi `CommandRequest` theo lô (R-02-06-26). Phần `ERR-BUSY`, kiểm ngày và khoá hàng đã có từ 2026-12-26 (`RoomBlockService.Batch.cs`, `.Helpers.cs`) — SPEC · BE.
- [→] [lõi] Không có cơ chế chống gửi trùng cho lệnh đơn lẻ (chỉ `BatchActionRequest.IdempotencyKey`) — module tự làm bằng `CommandRequest`; nếu lõi bổ sung sau thì chuyển… ⟶ chờ lõi: nhóm 3 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] [dev] Tạo bảng `dbo.CommandRequest` + chỉ mục `UX_RoomBlock_RoomId_Type_Open` ở CSDL PMS, chạy sso-074, xuất lại baseline; mẫu `export.xlsx` (tuỳ chọn, R47.G WARN) — dev. ⟶ ĐÓNG 2026-12-27 (A-238): `CommandRequest` và `UX_RoomBlock_RoomId_Type_Open` đã có trong baseline; màn Sơ đồ phòng khoá phòng được.
- [ ] [BE] Hạn chờ cổng GATE-08 (R-02-06-14 «quá thời gian» ⇒ Chặn): CHƯA làm (`RunBlockGateAsync` chỉ bắt lỗi / null) — chờ coder chốt (decisions #29): CancelAfter ngay hay chờ MOD-06 #28 — VIBE · BE.
- [x] (2026-12-24, dev chốt review UX) KHÔNG làm, ghi để biết: mô tả của radio «Loại» dựng bằng `translate.instant` một lần theo danh mục — không dựng lại khi đổi ngôn ngữ (ứng dụng cố định tiếng Việt) · FE ⟶ ĐÓNG 2026-12-27 (A-238): A-237 (14): PMS chỉ chạy tiếng Việt, chưa làm nút đổi ngôn ngữ. Khi nào mở nút đó thì xem mục «dựng lại nhãn» ở sổ Reservation.
- [ ] DEV xem trên trình duyệt thật (2026-12-24, chưa chụp): radio «Loại» hai lựa chọn nằm một hàng trong `dialog-md` (nhãn dài, có thể xuống dòng) ở hộp Khoá phòng + Khoá hàng loạt; hộp Mở khoá một câu · FE
- [ ] [spec] (2026-12-26, vòng sửa «tồn phòng») Cảnh báo THIẾU TỒN theo loại phòng của khoá hàng loạt (`RoomBlockGateItem.Notes`) chỉ ghi log máy chủ — `BatchActionResult` không có chỗ cho cảnh báo nên hộp B6 không hiện (cùng chuyện decisions #15 với danh sách đơn trùng): có cần hiện cho người dùng không? Dev quyết — SPEC · BE + FE (decisions #15, #38).
- [x] (review bù 2026-12-31) Khoá phòng / Gia hạn mất phản hồi, đổi ngày hoặc lý do rồi bấm lại thì giá trị mới không được ghi — dev chốt 2026-12-31 «lần bấm có nội dung khác là một lệnh mới», ĐÃ LÀM (decisions #42, R-02-06-10).
- [x] (review 2026-12-31, có từ trước) Đóng hộp Khoá phòng / Gia hạn khi lệnh còn đang gửi, sau đó máy chủ mới trả thành công ⇒ danh sách phía sau không tự nạp lại — nhỏ · FIX · FE. ⟶ ĐÃ LÀM 2026-12-31 (decisions #43).
- [x] (ĐÃ LÀM 2026-12-31, decisions #43) (review 2026-12-31, có từ trước) Hai lần gửi CÙNG mã chạy song song (lần sau tới khi lần đầu chưa ghi xong) có thể nhận ERR-STATE dù lần đầu thành công; người dùng thấy «Phòng đã có khoá loại này…», danh sách tự nạp lại nên vẫn thấy khoá — nhỏ · BE.
- [ ] (review bù 2026-12-31) Đổi khách sạn khi hộp Khoá phòng đang mở: hộp giữ phòng và ngày hệ thống của khách sạn cũ, không khoá như Phòng và Buồng phòng (máy chủ vẫn chặn ghi nhầm) — nhỏ · FIX · FE.
- [ ] (review bù 2026-12-31) Hai hộp Khoá phòng / Gia hạn: hộp lỗi của máy chủ thiếu chú thích `NOFIELD-OK` — nhỏ · FE.
- [ ] (review bù 2026-12-31) Cột «Người tạo» ẩn mặc định từ A-238 nhưng hình phác F-02-06 và chú thích đầu tệp vẫn coi là hiện — nhỏ · spec.
- [ ] (review bù 2026-12-31) `screens.yaml` lệch bề rộng năm cột (Lý do, ba cột ngày, Ngày tạo) và chưa khai cột `createdUser` — nhỏ · spec.
