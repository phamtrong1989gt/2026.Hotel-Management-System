// room-plan.links.ts — MỞ hộp từ Sơ đồ phòng, gác theo quyền của module đích (hộp của module khác: KHÔNG viết lại, KHÔNG sửa tệp của họ — DEV CHỐT 2):
//   · hộp đơn của MOD-06 (`ReservationDetailComponent` — chi tiết + sửa đơn + Folio, F-05-01 M2 / F-05-02 M5 / F-05-04 «Lưu và mở đơn»);
//   · form tạo đơn theo hạng phòng của MOD-06 (`ReservationCreateFormComponent` — nút «Thêm mới» của Lịch, F-05-01 M4);
//   · hộp cập nhật buồng phòng của hộp Chi tiết phòng (F-05-03 M1) = hộp CỦA SƠ ĐỒ (`room-plan.hk-open.ts`, dev duyệt 2026-12-09 UI-05-03-12), gác quyền Housekeeping của #30; màn Buồng phòng giữ hộp riêng.
// Quyền của module đích đọc từ danh mục quyền theo vai trò (`roleKeyOf`); hành động chưa seed ⇒ khoá giả (fail-closed, nút ẩn).

import { MatDialog } from '@angular/material/dialog';
import { roleKeyOf } from '@ui/base/object-history';
import type { RoleContextService } from '@core/services/role-context.service';
import { RESERVATION_ROLE_ACTIONS } from '../reservation/reservation.model';
import { ReservationDetailComponent } from '../reservation/detail/reservation-detail.component';
import { ReservationCreateFormComponent } from '../reservation/create/reservation-create-form.component';
import { canEditHousekeeping, type HkRowResult } from './parts/room-plan-hk.util';
import { openRoomPlanHkDialog, type RoomPlanHkPorts } from './room-plan.hk-open';
import type { RoomPlanRoomDetailDTO } from './room-plan.model';

/** Nơi mở hộp: MatDialog + ngữ cảnh vai trò + hàm kiểm quyền của màn gọi (`hasRole` của lớp nền — CÙNG nguồn với directive [roles-is]). */
export interface RoomPlanLinkHost {
  dialog: MatDialog;
  roleContext: RoleContextService;
  hasRole: (roleValue?: string | number) => boolean;
}

/** Bảng khoá quyền của một controller khác (thiếu ⇒ `__no-role-<Controller>-<Action>__`, không khớp quyền nào). */
export function foreignRoleKey(roleContext: RoleContextService, controller: string, actions: readonly string[]): Record<string, string> {
  const keys: Record<string, string> = {};
  for (const action of actions) keys[action] = roleKeyOf(roleContext, controller, action) ?? `__no-role-${controller}-${action}__`;
  return keys;
}

/** Khoá quyền của controller Reservation (MOD-06). */
export function reservationRoleKey(roleContext: RoleContextService): Record<string, string> {
  return foreignRoleKey(roleContext, 'Reservation', RESERVATION_ROLE_ACTIONS);
}

/** Khoá quyền của controller Housekeeping (#30): Index · Update. */
export function housekeepingRoleKey(roleContext: RoleContextService): Record<string, string> {
  return foreignRoleKey(roleContext, 'Housekeeping', ['Index', 'Update']);
}

/** Người dùng mở được hộp đơn của MOD-06 (Reservation/Detail). */
export function canOpenReservation(host: RoomPlanLinkHost): boolean {
  return host.hasRole(reservationRoleKey(host.roleContext)['Detail']);
}

/** Người dùng mở được hộp buồng phòng từ hộp Chi tiết phòng (Housekeeping/Index; thiếu Update ⇒ hộp chỉ xem). */
export function canOpenHousekeeping(host: RoomPlanLinkHost): boolean {
  return host.hasRole(housekeepingRoleKey(host.roleContext)['Index']);
}

/** Mở hộp đơn của MOD-06 (dialog-fullscreen — CÙNG cỡ với màn Đặt phòng; hộp tự nạp đơn mới nhất). `onChanged` ⇒ màn nạp lại khi hộp báo đổi / đóng. */
export function openReservation(host: RoomPlanLinkHost, reservationId: number, onChanged: () => void): boolean {
  const roleKey = reservationRoleKey(host.roleContext);
  if (!reservationId || !host.hasRole(roleKey['Detail'])) return false;
  host.dialog.open(ReservationDetailComponent, {
    data: { id: reservationId, modulePrefix: 'reservation', moduleName: 'Reservation', roleKey, onChanged },
    autoFocus: false, panelClass: ['dialog-fullscreen'],   // W4 (Reservation #109): hub v2 cần chiều cao đầy hộp — trước: dialog-xl (khác màn Đặt phòng)
  }).afterClosed().subscribe(() => onChanged());
  return true;
}

/** Mở form tạo đơn theo hạng phòng của MOD-06 (nút «Thêm mới» — F-05-01 M4); tạo xong và chọn «cập nhật» ⇒ mở hộp đơn vừa tạo. */
export function openReservationCreate(host: RoomPlanLinkHost, onDone: () => void): boolean {
  const roleKey = reservationRoleKey(host.roleContext);
  if (!host.hasRole(roleKey['Create'])) return false;
  host.dialog.open(ReservationCreateFormComponent, {
    data: {
      modulePrefix: 'reservation', moduleName: 'Reservation', roleKey,
      onCreated: (id: number, open: boolean) => { onDone(); if (open && id) openReservation(host, id, onDone); },
    },
    autoFocus: false, disableClose: true, panelClass: ['dialog-2xl'],   // 1200 px — CÙNG cỡ với màn Đặt phòng (dev chốt 2xl 2026-12-04; Reservation decisions #108)
  });
  return true;
}

/**
 * Hàm làm gì: mở hộp «Cập nhật buồng phòng» từ hộp Chi tiết phòng. Khoá CHỈ theo quyền (thiếu Housekeeping/Update ⇒ chỉ xem) và phòng ngoài tập cho thuê — KHÔNG khoá phòng Hỏng: đây là lối đổi buồng phòng của
 * phòng Hỏng (R-05-03-6, R-05-02-43) nên chỉ đưa `outOfSetReason` cho hàm khoá, không đưa trạng thái phòng.
 * @param host quyền + MatDialog; @param ports dịch vụ của nơi mở; @param room bản đọc của hộp Chi tiết; @param onClosed hộp đóng ⇒ nạp lại; @param onWritten báo lưới dòng vừa ghi.
 * @returns false khi thiếu Housekeeping/Index (không mở). Tác dụng phụ: mở hộp.
 */
export function openHousekeeping(host: RoomPlanLinkHost, ports: RoomPlanHkPorts, room: RoomPlanRoomDetailDTO, onClosed: () => void, onWritten?: (row: HkRowResult) => void): boolean {
  const roleKey = housekeepingRoleKey(host.roleContext);
  if (!room.id || !host.hasRole(roleKey['Index'])) return false;
  openRoomPlanHkDialog(ports, {
    room, placeText: [room.roomTypeName, room.zoneName, room.floorName].filter((x) => !!x).join(' · '),
    // Chỉ quyền + ngoài tập (KHÔNG đưa trạng thái phòng vào ⇒ phòng Hỏng vẫn sửa được ở lối này).
    lockOf: (r) => canEditHousekeeping({ outOfSetReason: r.outOfSetReason }, host.hasRole(roleKey['Update'])),
    onWritten,
  }, onClosed);
  return true;
}
