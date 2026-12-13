// after-check-in-box.sample.component.ts — hộp NHỎ hỏi thu phụ phí đến sớm, mở NGAY sau khi Check-in xong (chỉ khi có khoản để thu và có quyền ghi). «Để sau» không ghi gì.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { durationText } from '../../main/reservation/reservation.dialog.util';
import { signedMoneyText } from '../../main/reservation/reservation.list.util';
import { SurchargeBlockComponent, SurchargeView } from '../../main/reservation/surcharge/surcharge-block.component';
import { FakeFee, GRACE_MINUTES, STD_CHECK_IN } from './early-late-fee.sample-data';

export interface AfterCheckInData {
  roomCode: string;
  minutes: number;
  fee: FakeFee;
  /** Ca «ghi lỗi»: lần bấm đầu thất bại, bấm lại thì được. */
  failFirst: boolean;
  /** Mở thẳng ở trạng thái đã ghi lỗi (để xem). */
  failed?: boolean;
}

@Component({
  selector: 'app-after-check-in-box-sample',
  templateUrl: './after-check-in-box.sample.component.html',
  imports: [SharedModule, SurchargeBlockComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class AfterCheckInBoxSampleComponent {
  readonly data = inject<AfterCheckInData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<unknown>>(MatDialogRef);
  private readonly translate = inject(TranslateService);
  private readonly snack = inject(GSnackbarService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  busy = false;
  failed = !!this.data.failed;
  view: SurchargeView = { kind: 'amount', ...this.data.fee, grace: GRACE_MINUTES, busy: false };
  private attempts = 0;
  private timer = 0;
  readonly close = (): void => this.dialogRef.close();

  constructor() {
    this.destroyRef.onDestroy(() => window.clearTimeout(this.timer));
  }

  get titleText(): string { return this.translate.instant('reservation.surcharge.askTitle', { room: this.data.roomCode }); }

  get vsText(): string {
    const d = durationText(this.data.minutes, (key, params) => this.translate.instant(key, params));
    return this.translate.instant('reservation.surcharge.vsEarly', { d, std: STD_CHECK_IN });
  }


  post(): void {
    this.setBusy(true);
    this.failed = false;
    this.attempts += 1;
    this.timer = window.setTimeout(() => {
      this.setBusy(false);
      if (this.data.failFirst && this.attempts === 1) {
        this.failed = true;
      } else {
        this.snack.success({ title: this.translate.instant('reservation.surcharge.done', { amount: signedMoneyText(this.data.fee.amount) }) });
        this.dialogRef.close(true);
      }
      this.cdr.markForCheck();
    }, 500);
  }

  private setBusy(busy: boolean): void {
    this.busy = busy;
    this.view = { kind: 'amount', ...this.data.fee, grace: GRACE_MINUTES, busy };
  }
}
