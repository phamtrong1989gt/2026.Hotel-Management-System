// reservation-today-work.sample.component.ts — BẢN MẪU nhãn «Hôm nay: n việc» trên hộp chi tiết đơn (dev 2026-12-28 «ok dựng bản mẫu»). Trang chỉ mở hộp theo ca `?state=`; khối thật ở `main/reservation/detail/parts/`.
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { SharedModule } from '@ui/shared.module';
import { ReservationDetailDialogSampleComponent, ReservationDetailSampleData } from './reservation-detail.dialog.sample.component';
import { SAMPLE_BAR, SampleCase, caseOf } from './reservation-today-work.sample-data';

@Component({
  selector: 'app-reservation-today-work-sample',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="fix-page"><g-button icon="open_in_new" (click)="open()">{{ bar.open }}</g-button></div>`,
})
export class ReservationTodayWorkSampleComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);

  readonly bar = SAMPLE_BAR;
  private state: SampleCase = 'busy';

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => this.dialog.closeAll());
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => { this.state = caseOf(q.get('state')); this.open(); });
  }

  open(): void {
    this.dialog.closeAll();
    const data: ReservationDetailSampleData = { state: this.state };
    this.dialog.open<ReservationDetailDialogSampleComponent, ReservationDetailSampleData, SampleCase>(ReservationDetailDialogSampleComponent, { data, autoFocus: false, panelClass: ['dialog-fullscreen'] })
      .afterClosed().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((next) => {
        if (!next) return;
        if (next === this.state) this.open(); else void this.router.navigate([], { relativeTo: this.route, queryParams: { state: next } });
      });
  }
}
