// room/reservation-shorten-dialog.component.ts — popup «Rút ngày trả?» (dialog-md) mở lúc Lưu hộp Sửa phòng-đơn khi đang rút ngày trả (dev chốt 2026-12-03 Q4 / D3, F-06-04 M3, R-06-04-23):
// MỘT lớp thay cho ô lý do chen giữa form + hộp xác nhận thứ hai. Đợt 3 UI (decisions #124, ui-design «v3-Đ3»): dải ô ở đầu hộp (Ngày trả · giờ · phòng | Đêm bị bỏ) + badge «Ngày HT» → hậu quả (câu cố định)
// → Lý do* (≤ 500, khối P2). Nút: Huỷ · Rút ngày trả (warn). KHÔNG gọi API — trả lý do (đã cắt khoảng trắng) cho hộp Sửa phòng-đơn; Huỷ ⇒ null. Máy chủ kiểm lại lý do / quyền ShortenStay.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ReservationDTO } from '../reservation.model';
import { ReservationService } from '../reservation.service';
import { RESERVATION_REASON_MAX } from '../reservation.edit.model';
import { clean } from '../reservation.edit.util';
import { ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { type BandCell, bandCell, bandSub } from '../reservation.band.util';
import { systemDayText } from '../reservation.detail.util';

/** Dữ liệu popup rút ngày trả (chữ đã dịch / định dạng sẵn). */
export interface ReservationShortenData {
  modulePrefix: string;
  /** Phòng như ô «Phòng» của dải («P.203 · Deluxe» / «Chưa xếp · Deluxe»). */
  roomText: string;
  /** Câu hậu quả cố định R-06-04-23 đã dịch. */
  consequence: string;
  /** Đêm bị bỏ «dd/MM». */
  removedText: string;
  /** Ngày trả cũ → mới («dd/MM/yyyy → dd/MM/yyyy»). */
  datesText: string;
  /** Giờ trả cũ → mới («HH:mm → HH:mm»). */
  timesText: string;
  /** Ngày hệ thống cho badge «Ngày HT» (trống ⇒ không vẽ). */
  systemDate?: string | null;
}

@Component({
  selector: 'app-reservation-shorten-dialog',
  templateUrl: './reservation-shorten-dialog.component.html',
  imports: [SharedModule, ReservationContextBandComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationShortenDialogComponent extends BaseDialogModuleComponent<ReservationDTO, unknown, ReservationService> implements OnInit {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';
  /** Dải ngữ cảnh ở đầu hộp. */
  band: BandCell[] = [];

  /** Dựng ô Lý do (bắt buộc ≤ 500 — R-06-04-10). */
  constructor(
    dialogRef: MatDialogRef<ReservationShortenDialogComponent, string | null>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationShortenData,
    injector: Injector,
  ) {
    super(injector, ReservationService, dialogRef);
    this.form = this.fb.group({ reason: ['', [Validators.required, Validators.maxLength(RESERVATION_REASON_MAX)]] });
  }

  /** Dải đối tượng (nhãn ô lý do đặt ở [label] của ct-field — UI-11, decisions #106 mục 6). */
  ngOnInit(): void {
    this.initFormWithDto();
    const t = (key: string): string => this.translate.instant(key);
    this.band = [
      bandCell(t('reservation.shorten.checkOut'), this.data.datesText, { sub: bandSub([this.data.timesText, this.data.roomText]), flex: 1.4 }),
      bandCell(t('reservation.shorten.removed'), this.data.removedText),
    ];
  }

  /** Chữ badge «Ngày HT» của đầu hộp. */
  get systemDay(): string | null { return systemDayText(this.data.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }

  /** Huỷ — không rút. */
  cancel(): void { this.dialogRef?.close(null); }

  /** «Rút ngày trả» (KHÔNG ghi — chỉ trả lý do cho hộp Sửa phòng-đơn): lý do trống / quá dài ⇒ hiện lỗi dưới ô; hợp lệ ⇒ trả lý do. */
  accept(): void {
    const reason = clean(this.form.get('reason')?.value);
    if (this.form.invalid || !reason) { this.form.markAllAsTouched(); return; }
    this.dialogRef?.close(reason);
  }
}
