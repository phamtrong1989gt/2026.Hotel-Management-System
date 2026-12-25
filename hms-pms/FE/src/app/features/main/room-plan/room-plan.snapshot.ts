// room-plan.snapshot.ts — bản chụp của «Sơ đồ phòng» (một bản cho cả ứng dụng, sống qua các lần rời / vào lại trang). Cách giữ và giới hạn: `shared/screen-snapshot.util.ts`.

import { Injectable } from '@angular/core';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ScreenSnapshot } from '../../shared/screen-snapshot.util';
import type { RoomPlanContextDTO } from './room-plan.model';
import type { RoomPlanView } from './room-plan.host';
import type { ViewCache } from './room-plan.store';

/** Ngữ cảnh + dữ liệu đã nạp của từng chế độ xem. */
export interface RoomPlanSaved { context: RoomPlanContextDTO; views: Partial<Record<RoomPlanView, ViewCache>>; }

/** Tên đơn, tên / điện thoại người đặt: chỉ giữ trong bộ nhớ, không ghi xuống trình duyệt. */
export const ROOM_PLAN_GUEST_FIELDS: readonly string[] = ['bookingName', 'ordererFullName', 'ordererPhone', 'decidingOrdererName'];

@Injectable({ providedIn: 'root' })
export class RoomPlanSnapshot extends ScreenSnapshot<RoomPlanSaved> {
  /** Ghi vào sessionStorage của ứng dụng (nút «Xoá dữ liệu đã lưu» dọn được). */
  constructor() {
    super('snapshot.room-plan', appSessionStorage, ROOM_PLAN_GUEST_FIELDS);
  }
}
