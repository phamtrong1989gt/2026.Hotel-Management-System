// early-late-fee.sample.component.ts — TRANG MẪU «Phụ phí đến sớm và về muộn» (ui-design.md của Reservation): chọn ca ⇒ mở hộp Check-out / Check-in (MatDialog thật).
// `?state=…&box=checkout|checkin|after` mở thẳng một ca (`after` = hộp hỏi thu sau Check-in). Chỉ FE: không API; dữ liệu giả ở `early-late-fee.sample-data.ts`.
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { AfterCheckInBoxSampleComponent, AfterCheckInData } from './after-check-in-box.sample.component';
import { CheckInBoxSampleComponent, CheckInResult } from './check-in-box.sample.component';
import { CheckOutBoxSampleComponent } from './check-out-box.sample.component';
import { CHECK_IN_LABELS, CHECK_IN_TIME, CHECK_OUT_LABELS, CheckInCase, CheckOutCase, fakeFee, namesOf, SampleBox, STD_CHECK_IN } from './early-late-fee.sample-data';

@Component({
  selector: 'app-early-late-fee-sample',
  templateUrl: './early-late-fee.sample.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EarlyLateFeeSampleComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);
  private readonly snack = inject(GSnackbarService);
  private readonly destroyRef = inject(DestroyRef);

  readonly checkOutCases = Object.entries(CHECK_OUT_LABELS) as [CheckOutCase, string][];
  readonly checkInCases = Object.entries(CHECK_IN_LABELS) as [CheckInCase, string][];
  readonly allow = (): boolean => true;

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => this.dialog.closeAll());
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => {
      const box = q.get('box');
      const state = q.get('state');
      if (box === 'checkout' && state && state in CHECK_OUT_LABELS) this.openCheckOut(state as CheckOutCase);
      if (box === 'checkin' && state && state in CHECK_IN_LABELS) this.openCheckIn(state as CheckInCase);
      if (box === 'after' && state && state in CHECK_IN_LABELS) this.openAfter(state as CheckInCase);
    });
  }

  open(box: SampleBox, state: CheckOutCase | CheckInCase): void {
    void this.router.navigate([], { relativeTo: this.route, queryParams: { box, state }, queryParamsHandling: 'merge' });
  }

  private openCheckOut(state: CheckOutCase): void {
    this.dialog.closeAll();
    this.dialog.open(CheckOutBoxSampleComponent, { data: { state }, autoFocus: false, panelClass: ['dialog-lg'], disableClose: true })
      .afterClosed().subscribe(() => this.clear('checkout', state));
  }

  private openCheckIn(state: CheckInCase): void {
    this.dialog.closeAll();
    this.dialog.open(CheckInBoxSampleComponent, { data: { state }, autoFocus: false, panelClass: ['dialog-md'], disableClose: true })
      .afterClosed().subscribe((result?: CheckInResult) => {
        if (result) this.afterCheckIn(state, result);
        this.clear('checkin', state);
      });
  }

  /** Mở thẳng hộp hỏi thu (để xem / chụp mà không phải Check-in trước); `posterror` hiện sẵn dòng ghi lỗi. */
  private openAfter(state: CheckInCase): void {
    const [h, m] = CHECK_IN_TIME[state].split(':').map(Number);
    const [sh, sm] = STD_CHECK_IN.split(':').map(Number);
    const minutes = sh * 60 + sm - (h * 60 + m);
    const fee = fakeFee('in', minutes);
    if (!fee) return;
    this.dialog.closeAll();
    const data: AfterCheckInData = { roomCode: namesOf(false).roomCode, minutes, fee, failFirst: false, failed: state === 'posterror' };
    this.dialog.open(AfterCheckInBoxSampleComponent, { data, autoFocus: false, panelClass: ['dialog-sm'], disableClose: true })
      .afterClosed().subscribe(() => this.clear('after', state));
  }

  /** Sau Check-in: có khoản và có quyền ⇒ hỏi thu; thiếu giá ⇒ chỉ báo; chưa gán dịch vụ / còn lại ⇒ xong. */
  private afterCheckIn(state: CheckInCase, result: CheckInResult): void {
    const names = namesOf(false);
    const done = this.translate.instant('reservation.surcharge.askTitle', { room: names.roomCode });
    if (!result.fee || state === 'norole') { this.snack.success({ title: done }); return; }
    if (state === 'noprice') { this.snack.warn({ title: done, description: this.translate.instant('reservation.surcharge.noPrice', { message: `Thiếu mốc giờ phụ phí Đến sớm cho số giờ tính ${result.fee.hours}` }), duration: 9000 }); return; }
    if (state === 'noconfig') { this.snack.success({ title: done }); return; }   // chưa gán dịch vụ ⇒ không hỏi
    const data: AfterCheckInData = { roomCode: names.roomCode, minutes: result.minutes, fee: result.fee, failFirst: state === 'posterror' };
    this.dialog.open(AfterCheckInBoxSampleComponent, { data, autoFocus: false, panelClass: ['dialog-sm'], disableClose: true });
  }

  /** Đóng hộp ⇒ bỏ tham số ca để bấm lại đúng ca đó vẫn mở được (chỉ khi chưa chuyển sang ca khác). */
  private clear(box: SampleBox | 'after', state: string): void {
    const q = this.route.snapshot.queryParamMap;
    if (q.get('box') !== box || q.get('state') !== state) return;
    void this.router.navigate([], { relativeTo: this.route, queryParams: { box: null, state: null }, queryParamsHandling: 'merge' });
  }
}
