// room-plan.host.ts — HỢP ĐỒNG giữa trang «Sơ đồ phòng» (`room-plan.component.ts`) và các lớp phụ cùng cấp tệp (`room-plan.store.ts` · `.loader.ts` · `.housekeeping.ts` · `.picker.ts`).
// Trang đưa vào MỘT đối tượng `RoomPlanHost` (các thành viên `protected` của lớp nền không với tới được từ lớp phụ); lớp phụ KHÔNG biết lớp nền, KHÔNG tự `inject` dịch vụ của trang.

import type { FormGroup } from '@angular/forms';
import type { MatDialog } from '@angular/material/dialog';
import type { TranslateService } from '@ngx-translate/core';
import type { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import type { ResponseAdapter } from '@core/base/response-adapter';
import type { RoleContextService } from '@core/services/role-context.service';
import type { HousekeepingService } from '../housekeeping/housekeeping.service';
import type { RoomPlanFilterQuery } from './room-plan.model';
import type { RoomPlanService } from './room-plan.service';
import type { TileState } from './room-plan.util';

/** Chế độ xem. */
export type RoomPlanView = 'calendar' | 'board';

/** Dải chọn ngày (Lịch): chữ tóm tắt, chú thích từng phòng, lỗi «ngày không liền nhau» / «khác khoảng ngày», có tạo đơn được không. */
export interface SelectionStrip { summary: string; tip: string; error: string; canCreate: boolean; }

/** Ảnh chụp yêu cầu nạp (lấy LÚC BẤM — kết quả về sau vẫn tính đúng theo ý lúc bấm). `sig` = chữ ký bộ lọc để biết dữ liệu đã nạp còn dùng được không. */
export interface LoadRequest {
  cal: boolean; filter: RoomPlanFilterQuery; tiles: TileState; from: string; dayCount: number; pages: Record<string, number>; outPage: number; sig: string;
}

/** Thứ trang cần: dịch vụ + trạng thái của trang mà lớp phụ dùng. */
export interface RoomPlanHost {
  readonly service: RoomPlanService;
  readonly housekeeping: HousekeepingService;
  readonly translate: TranslateService;
  readonly gSnack: GSnackbarService;
  readonly dialog: MatDialog;
  readonly roleContext: RoleContextService;
  readonly adapter: ResponseAdapter;
  /** Form lọc (view · fromDate · days · colorMode · roomTypeIds · zoneIds · floorIds · bookingReference · keyword · compact · scale). */
  readonly form: FormGroup;
  /** Trang đã huỷ (bỏ mọi phản hồi về muộn). */
  readonly destroyed: boolean;
  /** Có quyền `Housekeeping/Update` (không ⇒ mọi nút buồng phòng khoá). */
  readonly hkAllowed: boolean;
  /** Có quyền `RoomPlan/CreateReservation` (không ⇒ không chọn ngày để tạo đơn). */
  readonly canCreate: boolean;
  /** `ChangeDetectorRef.markForCheck()` của trang. */
  notify(): void;
}
