// parts/ops-dash-movement.component.ts — KHỐI «Khách đến và đi» của Ngày xem: MỘT hàng cho khách đến, MỘT hàng cho khách đi, mỗi hàng «đã xong / dự kiến» + thanh tiến độ + tách trạng thái.
// DÙNG Ở GÓI B (chưa nơi nào import): cần `OperationsReport/GetOverview` — chưa có; màn hiện ẨN khối này (decisions #23, không vẽ khung rỗng).
// Số đếm theo TỪNG PHÒNG ĐẶT (đúng `GetArrivalDeparture.summary`, F-15-06 R-15-06-10 / 11): Khách đến dự kiến = Booked + In-house + Checked out + No-show, đã nhận phòng = In-house + Checked out;
// Khách đi dự kiến = In-house + Checked out, đã trả = Checked out.
// Vòng 4 (S9): chữ nhân viên hiểu — «Ngày dd/MM · đếm theo từng phòng đặt» thay nhãn nội bộ; dòng phụ KHÔNG dùng «In-house» cho nghĩa «đã nhận phòng hôm nay» (dễ nhầm với «Đang ở» của khối Tình trạng phòng):
// «Đã nhận phòng 6 · Due in 7» / «Checked out 6 · Due out 5» (nhãn trạng thái tiếng Anh giữ như báo cáo gốc: Due in · Due out · No-show · Checked out). Quá hạn trả phòng KHÔNG ở đây — ở «Cần chú ý» (một chỗ, không trùng).
// «Xem danh sách» mở báo cáo cùng module (cùng quyền Index).
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { DashPhase, OperationsReportArrivalSummaryDTO, OverviewMovementDTO } from './operations-dashboard.model';
import { percentOf } from './operations-dashboard.util';
import { OpsDashCardComponent } from './ops-dash-card.component';
import { injectDashFmt } from './ops-dash-fmt';

interface MoveRow {
  tab: 0 | 1;
  icon: string;
  titleKey: string;
  doneKey: string;
  pendingKey: string;
  tipKey: string;
  s: OperationsReportArrivalSummaryDTO;
  percent: number;
}

@Component({
  selector: 'ops-dash-movement',
  standalone: true,
  imports: [SharedModule, OpsDashCardComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Vòng 5: hai khối đến / đi chiếm HẾT thân thẻ và dàn đều theo chiều dọc (khe đều trên – giữa – dưới) ⇒ không còn khoảng trống ≈ 100px phía trên «Xem danh sách» khi thẻ «Tình trạng phòng» cạnh bên cao hơn.
  // Lõi chưa có tiện ích `justify-content: space-evenly` (chỉ `g-justify-between` / `center`) ⇒ một dòng token ở đây (mục 5b).
  styles: [':host { display: contents; } .opsd-move { flex: 1 1 auto; justify-content: space-evenly; }'],
  template: `
    <ops-dash-card title="operations-report.tabs.arrival" icon="luggage" [subtitle]="subtitle()" [phase]="phase()" [empty]="isEmpty()" emptyIcon="luggage"
      emptyKey="operations-report.dashboard.movement.empty" [skeletonRows]="5" (retry)="retry.emit()">
      @if (phase() === 'ready') {
        <div class="g-stack g-stack--lg opsd-move">
          @for (r of rows(); track r.tab) {
            <div class="g-stack g-stack--xs">
              <div class="g-cluster g-cluster--between">
                <span class="g-cluster g-text--strong"><mat-icon class="g-icon-baseline">{{ r.icon }}</mat-icon>{{ r.titleKey | translate }}</span>
                <span class="g-cluster g-cluster--baseline">
                  <span class="g-stat-value g-stat-value--sm">{{ fmt().num(r.s.done) }}</span>
                  <span class="g-text--muted">/ {{ fmt().num(r.s.expected) }} {{ 'operations-report.dashboard.movement.rooms' | translate }}</span>
                </span>
              </div>
              <mat-progress-bar mode="determinate" [value]="r.percent" [attr.aria-label]="r.titleKey | translate" />
              <p class="g-text--xs g-text--muted g-m-0" [matTooltip]="r.tipKey | translate">
                {{ r.doneKey | translate }} {{ fmt().num(r.s.done) }}
                · {{ r.pendingKey | translate }} {{ fmt().num(r.s.pending) }}
                @if (r.tab === 0 && r.s.noShow > 0) { · {{ 'operations-report.arrival.summary.0.noShow' | translate }} {{ fmt().num(r.s.noShow) }} }
              </p>
            </div>
          }
        </div>
      }
      @if (phase() === 'ready' && !isEmpty()) {
        <div card-footer class="g-cluster g-cluster--end">
          <g-button size="sm" type="text" icon="open_in_new" (click)="open.emit()">{{ 'operations-report.dashboard.movement.open' | translate }}</g-button>
        </div>
      }
    </ops-dash-card>
  `,
})
export class OpsDashMovementComponent {
  readonly movement = input<OverviewMovementDTO | null>(null);
  /** Ngày xem (yyyy-MM-dd). */
  readonly date = input<string | null>(null);
  readonly phase = input<DashPhase>('ready');
  readonly open = output<void>();
  readonly retry = output<void>();

  protected readonly fmt = injectDashFmt();
  private readonly translate = inject(TranslateService);
  protected readonly isEmpty = computed(() => {
    const m = this.movement();
    return !m || (m.dueIn.expected === 0 && m.dueOut.expected === 0);
  });
  protected readonly subtitle = computed(() => {
    const f = this.fmt();
    const day = this.date();
    return day ? this.translate.instant('operations-report.dashboard.movement.subtitleDay', { day: f.dmy(day) }) : '';
  });
  protected readonly rows = computed<MoveRow[]>(() => {
    const m = this.movement();
    if (!m) return [];
    const P = 'operations-report.dashboard.movement';
    return [
      {
        tab: 0, icon: 'login', titleKey: `${P}.arrivals`, doneKey: `${P}.checkedIn`, pendingKey: 'operations-report.arrival.summary.0.pending', tipKey: `${P}.tipIn`,
        s: m.dueIn, percent: percentOf(m.dueIn.done, m.dueIn.expected) ?? 0,
      },
      {
        tab: 1, icon: 'logout', titleKey: `${P}.departures`, doneKey: 'operations-report.arrival.summary.1.done', pendingKey: 'operations-report.arrival.summary.1.pending', tipKey: `${P}.tipOut`,
        s: m.dueOut, percent: percentOf(m.dueOut.done, m.dueOut.expected) ?? 0,
      },
    ];
  });
}
