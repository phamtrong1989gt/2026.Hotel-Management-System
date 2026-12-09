// parts/rsv-op.base.ts — phần chung của các hộp vận hành phòng TRONG BẢN MẪU: đóng hộp, chữ, ngày hệ thống, trạng thái nạp / lỗi, hộp xác nhận lõi, ô «Lưu trú» của dải ngữ cảnh.
// KHÔNG đi theo khi ghép màn thật (màn thật đã có lớp nền BaseDialogModuleComponent) — chỉ ghép HTML.
import { ChangeDetectorRef, Directive, inject } from '@angular/core';
import { FormBuilder } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { AppCommonService } from '@core/services/app.common.service';
import { formatDateTime } from '@core/utils/date.util';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import type { ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { DIALOG_DAY, DIALOG_STAMP } from '../../../main/reservation/reservation.dialog.util';
import { systemDayText } from '../../../main/reservation/reservation.detail.util';
import { moneyText, signedMoneyText } from '../../../main/reservation/reservation.list.util';
import type { ReservationRoomDTO } from '../../../main/reservation/reservation.model';
import { SYSTEM_DATE } from '../reservation.sample-data';
import type { SampleRoom } from '../reservation.sample-data';
import type { OpView, SampleNav } from '../reservation-sample.nav';
import type { ShortenSample } from './rsv-shorten-box.component';
import type { BatchOp } from '../../../main/reservation/reservation.batch.model';
import type { BandCell } from './rsv-op-band.component';

/** `room` = phòng đang chọn ở bản mẫu Chi tiết đơn; `picked` / `op` = phòng đã tick và loại lô khi mở từ «Thao tác lô»; `view` do openOp đặt (một thành phần dùng cho nhiều hộp); `guestId` = khách của menu ⋮. */
export interface RsvOpData { nav: SampleNav; state: string; room?: SampleRoom | null; picked?: SampleRoom[] | null; op?: BatchOp; view?: OpView; guestId?: number; shorten?: ShortenSample }

@Directive()
export abstract class RsvOpBase {
  protected readonly translate = inject(TranslateService);
  protected readonly cdr = inject(ChangeDetectorRef);
  protected readonly dialog = inject(MatDialog);
  protected readonly fb = inject(FormBuilder);
  protected readonly appCommon = inject(AppCommonService);
  protected readonly dialogRef = inject<MatDialogRef<unknown>>(MatDialogRef);
  readonly data = inject<RsvOpData>(MAT_DIALOG_DATA);

  phase: 'ready' | 'loading' | 'error' = this.data.state === 'loading' ? 'loading' : this.data.state === 'error' ? 'error' : 'ready';
  readonly closeFn = (): void => this.close();
  readonly money = (v: number | null | undefined): string => moneyText(v ?? 0);
  readonly signed = (v: number | null | undefined): string => signedMoneyText(v ?? 0);
  readonly stamp = (v: string | null | undefined): string => formatDateTime(v, DIALOG_STAMP) || '—';
  readonly day = (v: string | null | undefined): string => formatDateTime(v, DIALOG_DAY) || '—';

  close(): void { this.dialogRef.close(); }
  t = (key: string, params?: Record<string, unknown>): string => this.translate.instant(key, params);
  retry(): void { this.phase = 'ready'; this.cdr.markForCheck(); }

  get systemDay(): string | null { return systemDayText(SYSTEM_DATE, (i) => this.t(`reservation.grid.dow.${i}`)); }
  get businessDay(): string { return this.day(SYSTEM_DATE); }

  /** Ô «Lưu trú»: ngày ĐỦ năm ở dòng chính, giờ + số đêm ở dòng phụ; thuê giờ thì ghi mốc vào / ra. */
  stayCell(room: ReservationRoomDTO, flex = 1.2): BandCell {
    const time = (v: string): string => formatDateTime(v, 'HH:mm') || '';
    if (room.rentalType === 1) return { label: this.t('reservation.dlg.fact.stay'), value: this.stamp(room.checkInTime), sub: `→ ${this.stamp(room.checkOutTime)}`, flex };
    const nights = room.nights > 0 ? ` · ${this.t('reservation.dlg.nights', { n: room.nights })}` : '';
    return { label: this.t('reservation.dlg.fact.stay'), value: `${this.day(room.checkInTime)} → ${this.day(room.checkOutTime)}`, sub: `${time(room.checkInTime)} → ${time(room.checkOutTime)}${nights}`, flex };
  }

  /** Ô «Phòng»: mã + loại ở dòng chính (không lộ mã nội bộ phòng-đơn), dòng phụ do hộp quyết. */
  roomCell(room: ReservationRoomDTO, sub: string, flex = 1): BandCell {
    const code = room.roomCode ? this.t('reservation.label.room', { code: room.roomCode }) : this.t('reservation.dlg.unassigned');
    return { label: this.t('reservation.dlg.fact.room'), value: room.roomTypeName ? `${code} · ${room.roomTypeName}` : code, sub, flex };
  }

  protected async ask(data: ConfirmationDialogData): Promise<boolean> {
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }
}
