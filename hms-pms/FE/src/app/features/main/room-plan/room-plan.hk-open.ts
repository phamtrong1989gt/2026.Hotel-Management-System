// room-plan.hk-open.ts — MỘT chỗ dựng dữ liệu và mở hộp «Cập nhật buồng phòng» (F-05-03 M1) cho cả hai lối vào: Sơ đồ phòng (`room-plan.housekeeping.openDialog`) và hộp Chi tiết phòng
// (`room-plan.links.openHousekeeping`). Chi tiết đọc bằng RoomPlan/GetRoomDetail, lưu bằng Housekeeping/Update (API có sẵn — decisions #24); lưu xong báo cùng một câu ở mọi lối vào.
// Quyền / khoá và «Loại · Khu · Tầng» do nơi mở quyết (hai lối vào khác nhau ở phòng Hỏng — R-05-02-43, R-05-03-6).

import type { MatDialog } from '@angular/material/dialog';
import type { TranslateService } from '@ngx-translate/core';
import { map, tap } from 'rxjs';
import type { ResponseAdapter } from '@core/base/response-adapter';
import type { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import type { HousekeepingService } from '../housekeeping/housekeeping.service';
import { buildUpdatePayload, readUpdateOutcome } from '../housekeeping/housekeeping.util';
import { ROOM_PLAN_NOT_FOUND_MESSAGE, hkDetailOf, rowOfUpdate } from './room-plan-hk-api.util';
import type { RoomPlanRoomDetailDTO } from './room-plan.model';
import type { RoomPlanService } from './room-plan.service';
import { RoomPlanHkDialogComponent } from './parts/room-plan-hk-dialog.component';
import type { RoomPlanHkDialogData, RoomPlanHkDialogResult } from './parts/room-plan-hk-dialog.component';
import { HK_NAME_KEYS, type HkEditability, type HkRowResult, type RoomPlanHkRoom } from './parts/room-plan-hk.util';

/** Dịch vụ của nơi mở (trang Sơ đồ phòng hoặc hộp Chi tiết phòng). */
export interface RoomPlanHkPorts {
  readonly dialog: MatDialog;
  readonly service: RoomPlanService;
  readonly housekeeping: HousekeepingService;
  readonly adapter: ResponseAdapter;
  readonly translate: TranslateService;
  readonly gSnack: GSnackbarService;
}

/** Phòng cần cập nhật. `onWritten` = mỗi dòng kết quả máy chủ trả (kể cả ERR-STATE) để lưới đổi ngay. */
export interface RoomPlanHkTarget {
  room: RoomPlanHkRoom;
  placeText: string;
  lockOf: (room: RoomPlanHkRoom) => HkEditability;
  onWritten?: (row: HkRowResult) => void;
}

/**
 * Hàm làm gì: mở hộp «Cập nhật buồng phòng» của một phòng; lưu được ⇒ báo «Phòng 101: Bẩn → Sạch» (hoặc «Đã lưu ghi chú…»).
 * @param ports dịch vụ của nơi mở; @param target phòng + vị trí + khoá; @param onClosed gọi khi hộp đóng (dù lưu hay không) để nơi mở nạp lại.
 * Tác dụng phụ: mở hộp; có thể ghi buồng phòng + hiện thông báo.
 */
export function openRoomPlanHkDialog(ports: RoomPlanHkPorts, target: RoomPlanHkTarget, onClosed: () => void): void {
  const { room } = target;
  const name = (hk: number): string => ports.translate.instant(`room-plan.tile.${HK_NAME_KEYS[hk] ?? 'dirty'}`);
  const data: RoomPlanHkDialogData = {
    room, placeText: target.placeText, lockOf: target.lockOf,
    load: () => ports.service.getRoomDetail(room.id).pipe(map((res) => {
      const r = ports.adapter.mutation(res);
      const d = ports.adapter.payload<RoomPlanRoomDetailDTO>(res);
      if (!r.ok && r.message === ROOM_PLAN_NOT_FOUND_MESSAGE) return { gone: r.message };
      if (!r.ok || !d) throw new Error(r.message ?? '');
      return hkDetailOf(room, d);
    })),
    save: (value, note, expected) => ports.housekeeping.update(buildUpdatePayload(room.id, { housekeepingStatus: value, housekeepingNote: note }, expected)).pipe(
      map((res) => {
        const outcome = readUpdateOutcome(res);
        return { row: rowOfUpdate({ id: room.id, code: room.code, housekeepingStatus: expected }, value, outcome), message: outcome.message };
      }),
      tap(({ row }) => { if (row) target.onWritten?.(row); }),
    ),
  };
  ports.dialog.open(RoomPlanHkDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: 'dialog-md' }).afterClosed().subscribe((res?: RoomPlanHkDialogResult) => {
    if (res) {
      const { from, to } = res.row;
      ports.gSnack.success({
        title: from !== to
          ? ports.translate.instant('room-plan.hk.done', { room: room.code, from: name(from), to: name(to) })
          : ports.translate.instant('room-plan.hk.noteSaved', { room: room.code }),
      });
    }
    onClosed();
  });
}
