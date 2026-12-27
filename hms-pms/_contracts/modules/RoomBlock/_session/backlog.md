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
