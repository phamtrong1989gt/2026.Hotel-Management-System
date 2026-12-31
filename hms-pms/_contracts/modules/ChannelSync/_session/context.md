---
module: ChannelSync
project: PMS          # App.Modules.PMS
feModule: main        # features/main/channel-sync
scope:
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelReconcile*
  - src/Apps/PMS/FE/scripts/tests/channel-sync-*.test.mjs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelStock*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelFailed*
  - _contracts/modules/ChannelSync/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelSync*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelPush*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelAutoPush*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelRoomNumber*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelRoomInfo*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelHold*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelNightHolds*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelCell*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelInventory*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelLinkSettings*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/ChannelSync/**
  - src/Apps/PMS/FE/src/app/features/main/channel-sync/**
---

# Context — ChannelSync

## Ý nghĩa module

Đưa số phòng trống của khách sạn lên kênh bán Hotel Link (F-16-04), cho đối chiếu và đẩy tay (F-16-05), tra nhật ký gửi nhận (F-16-08).

## Điểm cần nhớ

- Một hàm số (`IChannelRoomNumbers`), một bộ đẩy (`IChannelPushRunner`); job, màn, đẩy tay không tính riêng.
- Ngày Hotel Link không trả về là CHƯA BIẾT, không phải 0.
- Chưa nhận được đơn thì không mở thêm phòng.
- `ChannelSyncLog` chỉ ghi qua `IChannelSyncLogWriter`; `ChannelConnectionState` chỉ ghi qua `IChannelConnectionStateStore`.
