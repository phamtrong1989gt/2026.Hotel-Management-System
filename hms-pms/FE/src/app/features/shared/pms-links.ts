// pms-links.ts — LỐI TẮT dùng chung giữa các màn (A-238, K4-5): mở hộp đơn · hoàn tác phòng · Folio · ghi khiếu nại · lập hoá đơn của module đích từ màn khác, và mở màn Ca làm việc, màn Khai báo lưu trú ở tab mới.
// Luật của tệp:
//   · mỗi lối tắt tự kiểm quyền của module ĐÍCH (khoá thiếu ⇒ `__no-role-<Controller>-<Action>__`, fail-closed); nơi gọi dùng `canOpen…` để KHÔNG vẽ nút khi không có quyền;
//   · hộp nạp bằng `import()` động (không kéo mã module đích vào màn gọi); đổi khách sạn, sang màn khác hoặc đóng hộp đang gọi trong lúc nạp ⇒ bỏ; bấm lặp trước khi hộp mở ⇒ bỏ;
//   · mỗi hộp một CỠ duy nhất ở mọi nơi mở.
// Không import Angular lúc chạy (test `scripts/tests/pms-links.test.mjs` nạp thẳng tệp này và thay `PMS_LOADERS`).

import type { Injector } from '@angular/core';
import type { MatDialog } from '@angular/material/dialog';
import type { RoleContextService } from '@core/services/role-context.service';
import { roleKeyOf } from '@ui/base/object-history';
import { openInNewTab } from '../main/night-audit/night-audit.util';
import { COMPLAINT_ROLE_ACTIONS } from '../main/complaint/complaint.model';
import { EINVOICE_ROLE_ACTIONS } from '../main/e-invoice/e-invoice.model';
import { FOLIO_ROLE_ACTIONS } from '../main/folio/folio.model';
import { RESERVATION_ROLE_ACTIONS, type ReservationRoomDTO } from '../main/reservation/reservation.model';
import { canUndo } from '../main/reservation/reservation.undo.util';

/** Nơi mở hộp: MatDialog + ngữ cảnh vai trò + hàm kiểm quyền của màn gọi (`hasRole` của lớp nền — CÙNG nguồn với directive [roles-is]). */
export interface PmsLinkHost {
  dialog: MatDialog;
  roleContext: RoleContextService;
  hasRole: (roleValue?: string | number) => boolean;
}

/** Nơi mở MÀN ở tab mới: chỉ cần ngữ cảnh vai trò và hàm kiểm quyền. */
export type PmsScreenHost = Pick<PmsLinkHost, 'roleContext' | 'hasRole'>;

/** Hộp của module đích — test thay từng mục; ứng dụng nạp bằng `import()`. */
export const PMS_LOADERS = {
  reservation: (): Promise<any> => import('../main/reservation/detail/reservation-detail.component').then((m) => m.ReservationDetailComponent),
  undo: (): Promise<any> => import('../main/reservation/undo/reservation-undo-form.component').then((m) => m.ReservationUndoFormComponent),
  folio: (): Promise<any> => import('../main/folio/main/folio-main.component').then((m) => m.FolioMainComponent),
  complaint: (): Promise<any> => import('../main/complaint/edit/complaint-edit.component').then((m) => m.ComplaintEditComponent),
  invoice: (): Promise<any> => import('./pms-links.invoice').then((m) => m.openInvoiceFlow),
};

/** Cỡ hộp của từng lối tắt (một nơi khai, mọi nơi mở dùng chung). */
export const RESERVATION_DIALOG_SIZE = ['dialog-fullscreen'];
export const FOLIO_DIALOG_SIZE = ['dialog-fullscreen'];
export const UNDO_DIALOG_SIZE = ['dialog-md'];
export const COMPLAINT_DIALOG_SIZE = ['dialog-lg'];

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

/** Người dùng mở được hộp đơn (Reservation/Detail). */
export function canOpenReservation(host: PmsLinkHost): boolean {
  return host.hasRole(reservationRoleKey(host.roleContext)['Detail']);
}

/** Người dùng mở được Folio của một đơn (Folio/Index). */
export function canOpenFolio(host: PmsLinkHost): boolean {
  return host.hasRole(foreignRoleKey(host.roleContext, 'Folio', ['Index'])['Index']);
}

/** Người dùng ghi được khiếu nại (Complaint/Create). */
export function canCreateComplaint(host: PmsLinkHost): boolean {
  return host.hasRole(foreignRoleKey(host.roleContext, 'Complaint', ['Create'])['Create']);
}

/** Người dùng lập được hoá đơn từ lối tắt (EInvoice/Index để đọc ngữ cảnh + CreateDraft). */
export function canCreateInvoice(host: PmsLinkHost): boolean {
  const key = foreignRoleKey(host.roleContext, 'EInvoice', ['Index', 'CreateDraft']);
  return host.hasRole(key['Index']) && host.hasRole(key['CreateDraft']);
}

/** Người dùng xem được màn Ca làm việc (Shift/Index). */
export function canOpenShift(host: PmsLinkHost): boolean {
  return host.hasRole(foreignRoleKey(host.roleContext, 'Shift', ['Index'])['Index']);
}

/** Người dùng xem được màn Khai báo lưu trú (Declaration/Index). */
export function canOpenDeclaration(host: PmsScreenHost): boolean {
  return host.hasRole(foreignRoleKey(host.roleContext, 'Declaration', ['Index'])['Index']);
}

/** Đang mở một hộp (khoá chống bấm lặp — mỗi loại một khoá, theo MatDialog). */
const LOADING = new WeakMap<object, Set<string>>();

/** Hàm trả lời «người dùng còn ở đúng chỗ đã bấm không»: cùng khách sạn, cùng màn, hộp đang gọi chưa đóng. */
function stayCheck(host: PmsLinkHost): () => boolean {
  const here = (): unknown[] => [host.roleContext?.currentDepartment, globalThis.location?.pathname];
  const depth = (): number => host.dialog.openDialogs?.length ?? 0;
  const [before, opened] = [here(), depth()];
  return () => depth() >= opened && here().every((x, i) => x === before[i]);
}

/** Nạp rồi chạy `run` (chờ xong mới nhận lần bấm tiếp); đang mở cùng loại ⇒ bỏ; không còn ở chỗ đã bấm ⇒ bỏ. */
function lazyOpen(host: PmsLinkHost, key: keyof typeof PMS_LOADERS, run: (loaded: any, stillHere: () => boolean) => void | Promise<void>): void {
  const busy = LOADING.get(host.dialog) ?? new Set<string>();
  LOADING.set(host.dialog, busy);
  if (busy.has(key)) return;
  busy.add(key);
  const stillHere = stayCheck(host);
  const free = (): void => { busy.delete(key); };
  const open = async (loaded: any): Promise<void> => {
    try { if (stillHere()) await run(loaded, stillHere); } finally { free(); }
  };
  PMS_LOADERS[key]().then(open, free);   // mất mạng khi nạp mã: bấm lại là được
}

/** Mở hộp đơn (chi tiết + sửa); `onChanged` ⇒ màn gọi nạp lại khi hộp báo đổi / đóng. false = thiếu quyền (không mở). */
export function openReservation(host: PmsLinkHost, reservationId: number, onChanged: () => void): boolean {
  const roleKey = reservationRoleKey(host.roleContext);
  if (!reservationId || !host.hasRole(roleKey['Detail'])) return false;
  lazyOpen(host, 'reservation', (component) => {
    host.dialog.open(component, {
      data: { id: reservationId, modulePrefix: 'reservation', moduleName: 'Reservation', roleKey, onChanged },
      autoFocus: false, panelClass: RESERVATION_DIALOG_SIZE,
    }).afterClosed().subscribe(() => onChanged());
  });
  return true;
}

/** Mở hộp hoàn tác của MỘT phòng-đơn (Check-out, Huỷ, Khách không đến); loại do trạng thái phòng quyết. `onChanged` chạy khi đã hoàn tác. false = phòng không hoàn tác được hôm nay, hoặc thiếu quyền của loại đó. */
export function openReservationUndo(host: PmsLinkHost, room: ReservationRoomDTO, order: { bookingReference: string; systemDate: string | null }, onChanged: () => void): boolean {
  const roleKey = reservationRoleKey(host.roleContext);
  const kind = canUndo(room, order.systemDate);
  if (!kind || !host.hasRole(roleKey[kind])) return false;
  lazyOpen(host, 'undo', (component) => {
    host.dialog.open(component, {
      data: { room, bookingReference: order.bookingReference, modulePrefix: 'reservation', moduleName: 'Reservation', roleKey, onChanged },
      autoFocus: false, panelClass: UNDO_DIALOG_SIZE, disableClose: true,
    });
  });
  return true;
}

/** Mở Folio của một đơn; `folioKey` trống ⇒ Folio đầu. false = thiếu quyền. */
export function openFolio(host: PmsLinkHost, reservationId: number, onChanged: () => void, folioKey: number | null = null): boolean {
  if (!reservationId || !canOpenFolio(host)) return false;
  const roleKey = foreignRoleKey(host.roleContext, 'Folio', FOLIO_ROLE_ACTIONS);
  lazyOpen(host, 'folio', (component) => {
    host.dialog.open(component, {
      data: { reservationId, folioKey, modulePrefix: 'folio', moduleName: 'Folio', roleKey, onChanged },
      autoFocus: false, panelClass: FOLIO_DIALOG_SIZE,
    }).afterClosed().subscribe(() => onChanged());
  });
  return true;
}

/** Mở «Ghi khiếu nại» đã chọn sẵn đơn (và phòng-đơn). `onChanged` chỉ chạy khi hộp đã ghi. false = thiếu quyền. */
export function openComplaintCreate(host: PmsLinkHost, target: { reservationId: number; reservationRoomId?: number | null }, onChanged: () => void = () => {}): boolean {
  if (!target.reservationId || !canCreateComplaint(host)) return false;
  const roleKey = foreignRoleKey(host.roleContext, 'Complaint', COMPLAINT_ROLE_ACTIONS);
  lazyOpen(host, 'complaint', (component) => {
    host.dialog.open(component, {
      data: { mode: 'create', complaint: null, modulePrefix: 'complaint', moduleName: 'Complaint', roleKey, preset: { reservationId: target.reservationId, reservationRoomId: target.reservationRoomId ?? null } },
      autoFocus: false, panelClass: COMPLAINT_DIALOG_SIZE, disableClose: true,
    }).afterClosed().subscribe((saved) => { if (saved) onChanged(); });
  });
  return true;
}

/** Mở «Thêm hoá đơn» đã lọc sẵn theo đơn (mã đặt phòng) rồi màn hoá đơn như ở màn Hoá đơn điện tử. false = thiếu quyền. */
export function openInvoiceCreate(host: PmsLinkHost, injector: Injector, bookingReference: string, onChanged: () => void = () => {}): boolean {
  if (!bookingReference || !canCreateInvoice(host)) return false;
  const roleKey = foreignRoleKey(host.roleContext, 'EInvoice', EINVOICE_ROLE_ACTIONS);
  lazyOpen(host, 'invoice', (flow, stillHere) => flow({ dialog: host.dialog, roleContext: host.roleContext, injector, roleKey, bookingReference, onChanged, stillHere }));
  return true;
}

/** Mở màn Ca làm việc ở TAB MỚI (hộp đang nhập giữ nguyên). false = thiếu quyền. */
export function openShiftScreen(host: PmsLinkHost, router: Parameters<typeof openInNewTab>[0]): boolean {
  if (!canOpenShift(host)) return false;
  openInNewTab(router, host.roleContext.currentRoleCodePath, ['shift']);
  return true;
}

/** Mở màn Khai báo lưu trú ở TAB MỚI, lọc sẵn theo mã đặt phòng. false = thiếu quyền. */
export function openDeclarationScreen(host: PmsScreenHost, router: Parameters<typeof openInNewTab>[0], bookingReference: string): boolean {
  if (!canOpenDeclaration(host)) return false;
  openInNewTab(router, host.roleContext.currentRoleCodePath, ['declaration'], { keyword: bookingReference });
  return true;
}
