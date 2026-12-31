---
module: ChannelConfig
project: PMS          # App.Modules.PMS
feModule: main        # features/main/channel-config
scope:
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*SaveChannel*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*SetChannelActive*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*EChannelMode*
  - src/Apps/PMS/FE/scripts/tests/channel-config-*.test.mjs
  - src/Apps/PMS/scripts/sql/2026-12-30_channel-tables.sql
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*HotelLink*
  - src/Apps/PMS/scripts/hotellink-sim/**
  - _contracts/_architecture/sql-table/ChannelConnection.sql
  - _contracts/_architecture/sql-table/ChannelConnectionState.sql
  - _contracts/_architecture/sql-table/ChannelRoomMap.sql
  - _contracts/_architecture/sql-table/ChannelSyncLog.sql
  - _contracts/modules/ChannelConfig/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelConfig*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelConnection*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelRoomMap*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelSync*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelRoomOption*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelOption*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelAction*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ChannelOrderRequeue*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*HotelChannelSwitch*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/HotelService.ChannelSwitch.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/HotelLink/**
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/ChannelConfig/**
  - src/Apps/PMS/FE/src/app/features/main/channel-config/**
---

# Context — ChannelConfig

## Ý nghĩa module

Cấu hình kết nối kênh bán Hotel Link của một khách sạn (F-16-01, F-16-02); nền dùng chung cho nhận đơn (#50) và đẩy tồn (#51).

## Điểm cần nhớ

- Công tắc là `Hotel.ChannelSyncEnabled`, ghi qua `IHotelChannelSwitch` (module Khách sạn) để cùng một bộ luật.
- Khoá xác thực không bao giờ ra khỏi máy chủ.
- `ChannelConnectionState` chỉ ghi qua `IChannelConnectionStateStore`; `ChannelSyncLog` chỉ ghi qua `IChannelSyncLogWriter`.
