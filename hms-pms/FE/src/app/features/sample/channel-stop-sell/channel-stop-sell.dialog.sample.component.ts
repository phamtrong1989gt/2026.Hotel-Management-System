// channel-stop-sell.dialog.sample.component.ts — BẢN MẪU «Thêm / sửa quy tắc đóng bán»: loại phòng (một hoặc mọi loại đã ghép), từ ngày, đến ngày, lý do (BR-M16-048; sửa thì không đổi loại phòng, BR-M16-052).
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { AppCommonService } from '@core/services/app.common.service';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { SharedModule } from '@ui/shared.module';
import { dateValueToIso } from '../../main/ticket-price-for-day/ticket-price-for-day.util';
import { STOP_ROOMS, SYSTEM_DATE } from './channel-stop-sell.sample-data';
import type { SampleStopRule } from './channel-stop-sell.sample-data';

export interface StopSellData { rule: SampleStopRule | null; rules: SampleStopRule[]; }
export interface StopSellResult { roomTypeId: number; from: string; to: string; reason: string; }

const toDate = (iso: string): Date => {
  const [year, month, day] = iso.split('-').map(Number);
  return new Date(year, month - 1, day);
};

function notBeforeFrom(control: AbstractControl): ValidationErrors | null {
  const from = dateValueToIso(control.parent?.get('fromDate')?.value);
  const to = dateValueToIso(control.value);
  return from && to && to < from ? { range: { messageKey: 'channel-stop-sell.badRange' } } : null;
}

@Component({
  selector: 'app-channel-stop-sell-dialog-sample',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <g-dialog-header [data]="data" [title]="title" icon="block" [close]="closeFn" />
    <mat-dialog-content>
      <form [formGroup]="form" class="body-modal g-w-100" (ngSubmit)="save()">
        <div class="g-note g-note--info" role="note"><mat-icon aria-hidden="true">info</mat-icon><div class="g-note__body"><span>{{ 'channel-stop-sell.onlyChannel' | translate }}</span></div></div>
        <section class="g-fg">
          <div class="g-form-row">
            <ct-field class="g-col-full" type="select" [options]="options['roomTypeId']" [dataSource]="rooms" valueField="id" nameField="name" [isNumber]="true" />
            <ct-field type="date" [options]="options['fromDate']" [minDate]="minDate" [maxDate]="maxDate" />
            <ct-field type="date" [options]="options['toDate']" [minDate]="minDate" [maxDate]="maxDate" />
            <ct-field class="g-col-full" type="textarea" [options]="options['reason']" />
          </div>
        </section>
        @if (duplicate) {
          <div class="g-note g-note--warn" role="status"><mat-icon aria-hidden="true">content_copy</mat-icon><div class="g-note__body"><span>{{ 'channel-stop-sell.duplicate' | translate }}</span></div></div>
        }
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <g-button type="text" color="neutral" shape="pill" icon="close" (click)="closeFn()">{{ 'channel-stop-sell.cancel' | translate }}</g-button>
      <g-button shape="pill" icon="save" (click)="save()">{{ 'channel-stop-sell.save' | translate }}</g-button>
    </mat-dialog-actions>
  `,
})
export class ChannelStopSellDialogSampleComponent {
  readonly data = inject<StopSellData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ChannelStopSellDialogSampleComponent, StopSellResult>);
  private readonly translate = inject(TranslateService);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly title: string = this.translate.instant(this.data.rule ? 'channel-stop-sell.editTitle' : 'channel-stop-sell.add');
  readonly rooms = [{ id: 0, name: this.translate.instant('channel-stop-sell.allRooms') as string }, ...STOP_ROOMS];
  readonly minDate = toDate(SYSTEM_DATE);
  /** Ngày hệ thống + 719 (BR-M16-048). */
  readonly maxDate = new Date(this.minDate.getFullYear(), this.minDate.getMonth(), this.minDate.getDate() + 719);

  readonly form = inject(FormBuilder).group({
    roomTypeId: [(this.data.rule?.roomTypeId ?? 0) as number, [Validators.required]],
    fromDate: [toDate(this.data.rule?.from ?? SYSTEM_DATE) as Date | null, [Validators.required]],
    toDate: [(this.data.rule ? toDate(this.data.rule.to) : null) as Date | null, [Validators.required, notBeforeFrom]],
    reason: [this.data.rule?.reason ?? '', [Validators.required, Validators.maxLength(200)]],
  });
  readonly options = inject(AppCommonService).getAllControlOptions(this.form, 'channel-stop-sell');

  constructor() {
    if (this.data.rule) this.form.controls.roomTypeId.disable();
    this.form.controls.fromDate.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.controls.toDate.updateValueAndValidity());
  }

  /** Trùng hoàn toàn một quy tắc đang hiệu lực: chỉ nhắc, không chặn (BR-M16-051). */
  get duplicate(): boolean {
    const { roomTypeId, fromDate, toDate: to } = this.form.getRawValue();
    const from = dateValueToIso(fromDate);
    const until = dateValueToIso(to);
    return this.data.rules.some((r) => r.id !== this.data.rule?.id && r.active && r.roomTypeId === roomTypeId && r.from === from && r.to === until);
  }

  save(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      setTimeout(() => focusFirstInvalid(this.element.nativeElement));
      return;
    }
    const { roomTypeId, fromDate, toDate: to, reason } = this.form.getRawValue();
    this.ref.close({ roomTypeId: roomTypeId ?? 0, from: dateValueToIso(fromDate)!, to: dateValueToIso(to)!, reason: (reason ?? '').trim() });
  }

  readonly closeFn = (): void => this.ref.close();
}
