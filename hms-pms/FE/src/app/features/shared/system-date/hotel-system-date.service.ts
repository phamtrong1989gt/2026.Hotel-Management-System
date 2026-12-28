// hotel-system-date.service.ts — «Ngày HT» của khách sạn đang làm việc cho thanh trên cùng (dev 2026-12-11).
// Đọc từ API SẴN CÓ mà vai trò đang chọn được phép gọi: không thêm endpoint, không nới quyền. Khuôn nạp nền: `hotel-background-value.ts`.
import { Injectable } from '@angular/core';
import { BackgroundSource, HotelBackgroundValue } from './hotel-background-value';
import { pickSystemDateSource, systemDayStatus, type SystemDayStatus } from './system-date.util';

@Injectable()
export class HotelSystemDateService extends HotelBackgroundValue<SystemDayStatus> {
  /** Khoá lưu ngày đọc lần trước. */
  constructor() { super('snapshot.system-date'); }

  /** Nguồn đầu tiên vai trò được xem; ngày + số ngày trễ máy chủ trả. */
  protected override source(): BackgroundSource<SystemDayStatus> | null {
    const source = pickSystemDateSource((module) => this.canView(module));
    return source ? { path: source.path, read: (data) => systemDayStatus(data, source.field) } : null;
  }
}
