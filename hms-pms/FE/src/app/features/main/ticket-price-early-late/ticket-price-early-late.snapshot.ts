// ticket-price-early-late.snapshot.ts — bản chụp của màn «Phụ phí đến sớm và về muộn»: mở lại màn thì vẽ NGAY bản vừa xem rồi mới đọc lại (cách giữ và giới hạn: `shared/screen-snapshot.util.ts`).
// Dữ liệu chỉ là bảng phụ phí (không có thông tin khách).

import { Injectable } from '@angular/core';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ScreenSnapshot } from '../../shared/screen-snapshot.util';
import type { TicketPriceEALBoardDTO } from './ticket-price-early-late.model';

@Injectable({ providedIn: 'root' })
export class TicketPriceEarlyLateSnapshot extends ScreenSnapshot<TicketPriceEALBoardDTO> {
  /** Ghi vào sessionStorage của ứng dụng (nút «Xoá dữ liệu đã lưu» dọn được). */
  constructor() {
    super('snapshot.ticket-price-early-late', appSessionStorage);
  }
}
