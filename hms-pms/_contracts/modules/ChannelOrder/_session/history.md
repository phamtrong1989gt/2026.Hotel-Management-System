# History — ChannelOrder

Dòng MỚI NHẤT ở TRÊN. Khuôn: `_bmad/custom/module-session-standard.md` §2.1.

| Ngày | Loại | Thay đổi | Tệp | Spec | Kiểm | fp |
|---|---|---|---|---|---|---|
| 2026-12-31 | FIX | Hộp Bỏ qua / Đã xử lý tay / Nhận vượt phòng: ô nhập trải hết bề ngang hộp (trước đó hụt nửa hộp) | src/Apps/PMS/FE/src/app/features/main/channel-order/parts/channel-order-reason.dialog.ts, src/Apps/PMS/FE/scripts/tests/channel-order-wiring.test.mjs | n/a | build=ok; test=8713/0; check=ok; tsc=ok; ngc=ok; nhe=FE | fd876e24b4aec7a7 |
| 2026-12-30 | GEN | Sinh module #50 (A-255, D-79): kéo đơn mỗi phút và theo webhook, tự áp vào đặt phòng, màn Đơn từ Hotel Link; 161/161 bước e2e | BE ChannelOrder*, ChannelPull*, ChannelWebhook*; FE channel-order | synced | build=ok; test=6604/0; review=ok; fe-review=ok; check=ok; tsc=ok; ngc=ok; screens=ok | 8e3eb2de36148337 |
