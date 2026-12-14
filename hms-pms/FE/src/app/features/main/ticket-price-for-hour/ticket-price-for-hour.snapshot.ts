// ticket-price-for-hour.snapshot.ts — bản chụp của màn «Giá theo giờ»: mở lại màn thì vẽ NGAY bản vừa xem rồi mới đọc lại (cách giữ và giới hạn: `shared/screen-snapshot.util.ts`).
// Dữ liệu chỉ là bảng giá (không có thông tin khách).

import { Injectable } from '@angular/core';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ScreenSnapshot } from '../../shared/screen-snapshot.util';
import type { TicketPriceForHourBoardDTO } from './ticket-price-for-hour.model';

@Injectable({ providedIn: 'root' })
export class TicketPriceForHourSnapshot extends ScreenSnapshot<TicketPriceForHourBoardDTO> {
  /** Ghi vào sessionStorage của ứng dụng (nút «Xoá dữ liệu đã lưu» dọn được). */
  constructor() {
    super('snapshot.ticket-price-for-hour', appSessionStorage);
  }
}
