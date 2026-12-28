// my-shift-status.service.ts — «ca của tôi» cho thanh trên cùng (K4-3, A-237 mục 5). Chỉ gọi khi vai trò có quyền Index của Ca làm việc. Khuôn nạp nền: `../system-date/hotel-background-value.ts`.
import { Injectable } from '@angular/core';
import { BackgroundSource, HotelBackgroundValue } from '../system-date/hotel-background-value';
import { currentUnitName } from '../current-unit.util';
import { myShiftOf, type MyShift } from './my-shift.util';

@Injectable()
export class MyShiftStatusService extends HotelBackgroundValue<MyShift> {
  /** Khoá lưu ca đọc lần trước. */
  constructor() { super('snapshot.my-shift'); }

  /** GET Shift/GetCurrent; thiếu quyền xem hoặc chưa có khách sạn đang làm việc ⇒ không gọi, không vẽ. Chưa mở ca mà không có quyền Mở ca ⇒ không vẽ. */
  protected override source(): BackgroundSource<MyShift> | null {
    if (!this.canView('Shift') || !currentUnitName(this.roleContext)) return null;
    return {
      path: '/api/main/Shift/GetCurrent',
      read: (data) => {
        const shift = myShiftOf(data);
        return shift && !shift.open && !this.can('Shift', 'Open') ? null : shift;
      },
    };
  }
}
