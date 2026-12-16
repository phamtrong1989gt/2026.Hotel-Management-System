// parts/ops-dash-tomorrow.component.ts — KHỐI «Phòng trống đêm mai theo loại phòng» (TẠI THỜI ĐIỂM XEM; R-15-10-12): bảng `g-simple-table` gọn (cột và chữ «Vượt N phòng» của màn hiện có — `tomorrowColumns`).
// Vòng 4 (S11): KHÔNG tô cả dòng đặt vượt nữa — «đặt vượt» đã có hàng ĐỎ ở «Cần chú ý» (có «Đi tới» Sơ đồ phòng) + cột đỏ ở biểu đồ 14 đêm; bảng chỉ giữ chữ «Vượt N phòng» của cột Phòng trống (dữ liệu của cột, R-15-10-12).
// Ô số «Số phòng trống ngày mai» của dải bốn ô cũ chuyển vào đầu khối này: số lớn «còn bán được n phòng» + lời giải thích (không phải số ô Trống của sơ đồ phòng). Bảng giữ nguyên nguồn GetDashboard.tomorrowRows.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { tomorrowColumns } from './operations-report-columns';
import type { OperationsReportTomorrowRowDTO } from '../operations-report.model';
import type { DashPhase, OperationsReportDashboardDTO } from './operations-dashboard.model';
import { OpsDashCardComponent } from './ops-dash-card.component';
import { injectDashFmt } from './ops-dash-fmt';

@Component({
  selector: 'ops-dash-tomorrow',
  standalone: true,
  imports: [SharedModule, OpsDashCardComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Vòng 5: bảng thoáng hơn `dense` (đệm dọc ô `--g-space-3` ⇒ hàng ≈ 45px thay ≈ 29px) — thẻ chỉ có ba dòng loại phòng mà cạnh nó là biểu đồ 14 đêm cao ≈ 360px nên trống ≈ 150px dưới bảng;
  // bảng thoáng (+ ≈ 65px) + biểu đồ 14 đêm thấp lại bốn rem (`.opsd-forward-row` ở trang, −64px) đưa phần trống dưới bảng xuống ≈ 30px (1920) / ≈ 0 (1366, tiêu đề xuống dòng) mà KHÔNG thêm số liệu, KHÔNG đổi cỡ chữ.
  // `--g-table-lite-pad-y` là biến của bảng lõi (`.g-table-lite--dense` cũng chỉ đặt biến này) — biến kế thừa xuống bảng trong `g-simple-table`, không cần `::ng-deep`. Muốn gọn như các bảng khác: thêm `dense` và bỏ luật này.
  styles: [':host { display: contents; } .opsd-tomorrow__table { --g-table-lite-pad-y: var(--g-space-3); }'],
  template: `
    <ops-dash-card title="operations-report.dashboard.tomorrowTitle" icon="bed" basis="operations-report.dashboard.basis.current" [subtitle]="subtitle()" [phase]="phase()" [empty]="rows().length === 0" emptyIcon="bed"
      emptyKey="operations-report.empty" [skeletonRows]="5" (retry)="retry.emit()">
      @if (phase() === 'ready' && showFree() && dashboard(); as d) {
        <span card-action class="g-cluster g-cluster--baseline">
          <span class="g-stat-value g-stat-value--sm">{{ fmt().num(d.tomorrowFree) }}</span>
          <span class="g-text--sm g-text--muted">{{ 'operations-report.dashboard.tomorrowFreeLabel' | translate }}</span>
        </span>
      }
      @if (phase() === 'ready' && rows().length) {
        <g-simple-table class="opsd-tomorrow__table" [columns]="columns()" [rows]="rows()" [trackBy]="trackRow" caption="operations-report.dashboard.tomorrowTitle" emptyText="operations-report.empty" />
      }
    </ops-dash-card>
  `,
})
export class OpsDashTomorrowComponent {
  /** GetDashboard — `tomorrow`, `tomorrowFree`, `tomorrowRows`. */
  readonly dashboard = input<OperationsReportDashboardDTO | null>(null);
  readonly phase = input<DashPhase>('ready');
  /** Hiện số lớn «n phòng còn bán được» ở đầu khối (false khi số đó đã là ô chỉ số của vai trò thiếu quyền Doanh thu — tránh nói hai lần). */
  readonly showFree = input(true);
  readonly retry = output<void>();

  protected readonly fmt = injectDashFmt();
  private readonly translate = inject(TranslateService);

  protected readonly rows = computed(() => this.dashboard()?.tomorrowRows ?? []);
  protected readonly subtitle = computed(() => {
    const f = this.fmt();
    const d = this.dashboard();
    return d ? this.translate.instant('operations-report.dashboard.tomorrowHint', { day: f.dmy(d.tomorrow) }) : '';
  });
  /** Dựng lại khi đổi ngôn ngữ (chữ «Vượt N phòng» đã dịch nằm trong cột). */
  protected readonly columns = computed(() => {
    this.fmt();
    return tomorrowColumns({ overbooked: this.translate.instant('operations-report.dashboard.overbooked') });
  });
  protected readonly trackRow = (_: number, row: OperationsReportTomorrowRowDTO): number => row.roomTypeId;
}
