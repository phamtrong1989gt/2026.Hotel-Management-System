# History — ChannelSync

Dòng MỚI NHẤT ở TRÊN. Khuôn: `_bmad/custom/module-session-standard.md` §2.1.

| Ngày | Loại | Thay đổi | Tệp | Spec | Kiểm | fp |
|---|---|---|---|---|---|---|
| 2026-12-31 | VIBE | Rà soát màn cơ bản đợt 3 (dev «ok làm tiếp đợt 3 đi», A-259): chân hộp một kiểu: «Đóng» bên trái, nút hành động bo tròn bên phải, kể cả hộp nội dung gói gửi (bản soát độc lập nêu, đã sửa) | src/Apps/PMS/FE/src/app/features/main/channel-sync/history/channel-sync-log.component.html,src/Apps/PMS/FE/src/app/features/main/channel-sync/history/channel-sync-payload.component.ts | n/a | build=ok; test=ok (BE 6620/0, FE 8769/0, e2e 298/0); review=ok; fe-review=ok; check=ok; tsc=ok; ngc=ok; screens=ok | 11b06d59c3ff839d |
| 2026-12-31 | FIX | Đầu cột tháng dùng tên ngắn khi khoảng xem chỉ còn một, hai ngày của tháng (trước đó bị cắt chữ) | src/Apps/PMS/FE/src/app/features/main/channel-sync/parts/channel-sync-board.component.ts, src/Apps/PMS/FE/src/app/features/main/channel-sync/parts/channel-sync-board.component.scss, src/Apps/PMS/FE/src/app/features/main/channel-sync/i18n/vi.json, src/Apps/PMS/FE/src/app/features/main/channel-sync/i18n/en.json, src/Apps/PMS/FE/scripts/tests/channel-sync-wiring.test.mjs | n/a | build=ok; test=8713/0; check=ok; tsc=ok; ngc=ok; nhe=FE | 8b0a3cfa05e6438f |
| 2026-12-30 | GEN | Sinh module #51 (A-255, D-79): đẩy phòng trống theo lịch và đẩy tay, đối chiếu số kênh, nhật ký; câu cảnh báo ở trường warning; 161/161 bước e2e | BE ChannelSync*, ChannelPush*, ChannelChange*; FE channel-sync | synced | build=ok; test=6604/0; review=ok; fe-review=ok; check=ok; tsc=ok; ngc=ok; screens=ok | 70c54ecccd7d0d61 |
