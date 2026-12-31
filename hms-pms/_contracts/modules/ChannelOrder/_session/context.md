---
module: ChannelOrder
project: PMS          # App.Modules.PMS
feModule: main        # features/main/channel-order
scope:
  - src/Apps/PMS/FE/scripts/tests/channel-order-*.test.mjs
  - _contracts/_architecture/sql-table/ChannelOrder.sql
  - _contracts/_architecture/sql-table/ChannelOrderEvent.sql
  - _contracts/modules/ChannelOrder/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelOrder*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelPull*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelWebhook*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelReservation*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ReservationService.Channel*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelHotelScope*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelNotificationType*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelReceivedVia*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelAckState*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/ChannelOrder/**
  - src/Apps/PMS/FE/src/app/features/main/channel-order/**
---

# Context — ChannelOrder

## Ý nghĩa module

Hộp thư đơn đặt phòng từ Hotel Link (F-16-06 nhận, F-16-07 áp và xử lý). Nối cấu hình của #49; cho #51 cổng giữ chỗ `IChannelOrderHoldView` và `IChannelPullRunner`.

## Điều dễ sai

- Một hàng `ChannelOrder` là một PHIÊN BẢN; «đơn» là nhóm cùng mã.
- Mọi việc trên đơn «nhận» trước (`ClaimAsync`): Status = Chờ áp + `NextAttemptAt` = hạn giữ.
- Đặt phòng chỉ ghi qua cổng; `RequestId` suy từ mã đơn + phiên bản + bước nên áp lại không làm hai lần.
