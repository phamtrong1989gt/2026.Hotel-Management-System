// channel-order-reason.dialog.ts — hộp ghi lý do khi «Áp dù hết phòng», «Đã xử lý tay», «Bỏ qua» (screens.yaml ChannelOrderReasonDialog). «Đã xử lý tay» của đơn Mới / Sửa có thêm ô «Mã đặt phòng» (R-16-07-16).
// Phần trình bày: lệnh gửi đi nhận qua `data.send` (màn thật gọi API, bản mẫu trả dữ liệu giả). Lỗi theo ô (field `BookingCode` / `Reason`) giữ hộp mở; kết cục khác đóng hộp và trả `OrderOutcome`.
import { ChangeDetectionStrategy, Component, DestroyRef, inject } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { Observable, firstValueFrom } from 'rxjs';
import { RESPONSE_ADAPTER } from '@core/base/response-adapter';
import { AppCommonService } from '@core/services/app.common.service';
import { RoleContextService } from '@core/services/role-context.service';
import { notBlank } from '@core/utils/field-validators.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { BOOKING_CODE_MAX, REASON_MAX } from '../channel-order.model';
import { outcomeOf } from '../channel-order.util';
import type { OrderOutcome } from '../channel-order.util';

export interface OrderReasonData {
  key: 'overbook' | 'markHandled' | 'ignore';
  title: string;
  message: string;
  needsBooking: boolean;
  send: (value: { reason?: string | null; bookingCode?: string | null }) => Observable<unknown>;
}

const ICONS = { overbook: 'hotel_class', markHandled: 'done_all', ignore: 'block' } as const;

/** Mở hộp; luồng trả kết cục của lệnh, hoặc `undefined` khi người dùng đóng hộp. */
export function openOrderReason(dialog: MatDialog, data: OrderReasonData): Observable<OrderOutcome | undefined> {
  return dialog.open<ChannelOrderReasonDialogComponent, OrderReasonData, OrderOutcome>(ChannelOrderReasonDialogComponent, {
    data, panelClass: 'dialog-md', autoFocus: false, disableClose: true,
  }).afterClosed();
}

@Component({
  selector: 'app-channel-order-reason',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './channel-order-reason.dialog.scss',
  template: `
    <g-dialog-header [data]="data" [title]="data.title" [icon]="icon" [close]="close" [canClose]="canClose" />
    <mat-dialog-content>
      <form [formGroup]="form" class="body-modal g-w-100">
        <p class="g-m-0 coq__message">{{ data.message }}</p>
        <section class="g-fg">
          <div class="g-form-row g-form-row--1">
            @if (data.needsBooking) { <ct-field [options]="controlOptions['bookingCode']" /> }
            <ct-field type="textarea" [options]="controlOptions['reason']" [rows]="2" />
          </div>
        </section>
      </form>
    </mat-dialog-content>
    <g-dialog-footer [form]="form" [data]="data" [saveApi]="saveApi" [closeAction]="close" [jumpToInvalid]="true" [hideSaveNew]="true" [saveLabel]="data.title" [saveIcon]="icon" />
  `,
})
export class ChannelOrderReasonDialogComponent {
  readonly data = inject<OrderReasonData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ChannelOrderReasonDialogComponent, OrderOutcome>);
  private readonly adapter = inject(RESPONSE_ADAPTER);
  private readonly roleContext = inject(RoleContextService);

  readonly icon = ICONS[this.data.key];
  readonly form = inject(FormBuilder).group({
    bookingCode: ['', this.data.needsBooking ? [Validators.required, notBlank, Validators.maxLength(BOOKING_CODE_MAX)] : []],
    reason: ['', [Validators.required, notBlank, Validators.maxLength(REASON_MAX)]],
  });
  readonly controlOptions = inject(AppCommonService).getAllControlOptions(this.form, 'channel-order');

  private closed = false;
  /** Đang gửi lệnh: × / Esc / nền không đóng được hộp (hộp mở `disableClose`), để kết cục không bị mất. */
  private sending = false;

  /** Theo dõi đổi khách sạn để đóng hộp. */
  constructor() {
    const opened = this.roleContext.currentDepartment;
    // Đổi khách sạn khi hộp đang mở ⇒ đóng (lessons #14).
    const sub = this.roleContext.changed$.subscribe((change) => {
      if (change.kind === 'account' && !sameHotel(opened, this.roleContext.currentDepartment)) this.close();
    });
    inject(DestroyRef).onDestroy(() => { this.closed = true; sub.unsubscribe(); });
  }

  /** `null` để nút chân hộp tự lo trạng thái đang chạy; kết cục xử lý ngay tại đây. */
  readonly saveApi = async (): Promise<null> => {
    this.sending = true;
    let res: unknown;
    try {
      res = await firstValueFrom(this.data.send(this.form.getRawValue()));
    } finally {
      this.sending = false;
    }
    if (this.closed) return null;
    const outcome = outcomeOf(this.adapter.mutation(res), this.adapter.payload(res));
    // Lỗi của một ô ⇒ đặt dưới ô, giữ hộp; ô không có trên hộp ⇒ đóng và báo như lỗi chung.
    if (outcome.kind === 'field' && placeServerFieldError(this.form, outcome.field, outcome.message)) return null;
    this.ref.close(outcome.kind === 'field' ? { kind: 'warn', message: outcome.message } : outcome);
    return null;
  };

  readonly canClose = (): boolean => !this.sending;
  readonly close = (): void => this.ref.close();
}
