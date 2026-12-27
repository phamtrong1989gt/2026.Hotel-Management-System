// parts/ops-dash-tomorrow-list.component.ts — THẺ «Phòng trống đêm mai» GỌN của Dashboard một trang (TẠI THỜI ĐIỂM XEM; R-15-10-12): cùng số với khối đang có (`tomorrowRows`), rút còn BA cột cho vừa thẻ hẹp:
// Loại phòng · Đã giữ «14 / 16» · Còn trống (chữ «Vượt N phòng» khi đặt vượt). Bảng `dense` cuộn TRONG thẻ khi khách sạn có nhiều loại phòng (thẻ không đẩy trang dài ra);
// Loại đặt vượt đứng đầu, loại 0 / 0 không hiện (`tomorrowTableRows`). Tổng số phòng còn bán được ở tiêu đề thẻ; ngày của đêm và câu giải thích cách tính là gợi ý khi rê chuột vào số đó, thay cho dòng phụ đề.
// `showFree = false` khi số đó đã là ô chỉ số của vai trò thiếu quyền Doanh thu (không nói hai lần). Khối thuần Input / Output.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { OperationsReportTomorrowRowDTO } from '../operations-report.model';
import { tomorrowTableRows } from './operations-dashboard-data.util';
import type { DashPhase, OperationsReportDashboardDTO } from './operations-dashboard.model';
import { OpsDashCardComponent } from './ops-dash-card.component';
import { injectDashFmt } from './ops-dash-fmt';

@Component({
  selector: 'ops-dash-tomorrow-list',
  standalone: true,
  imports: [SharedModule, OpsDashCardComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './ops-dash-contents.component.scss',
  template: `
    <ops-dash-card title="operations-report.dashboard.kpi.tomorrow" icon="event_available" [phase]="phase()" [empty]="rows().length === 0" emptyIcon="bed"
      emptyKey="operations-report.dashboard.tomorrowEmpty" [skeletonRows]="5" [scroll]="true" (retry)="retry.emit()">
      @if (phase() === 'ready' && showFree() && dashboard(); as d) {
        <span card-action class="g-cluster g-cluster--baseline" [matTooltip]="hint()" matTooltipClass="g-tooltip--multiline">
          <span class="g-stat-value g-stat-value--sm">{{ fmt().num(d.tomorrowFree) }}</span>
          <span class="g-text--sm g-text--muted">{{ 'operations-report.dashboard.unit.rooms' | translate }}</span>
        </span>
      }
      @if (phase() === 'ready' && rows().length) {
        <g-simple-table dense [columns]="columns()" [rows]="rows()" [trackBy]="trackRow" caption="operations-report.dashboard.tomorrowTitle" emptyText="operations-report.empty" />
      }
    </ops-dash-card>
  `,
})
export class OpsDashTomorrowListComponent {
  /** GetDashboard — `tomorrow`, `tomorrowFree`, `tomorrowRows`. */
  readonly dashboard = input<OperationsReportDashboardDTO | null>(null);
  readonly phase = input<DashPhase>('ready');
  /** Hiện số lớn «n phòng còn bán được» ở tiêu đề thẻ. */
  readonly showFree = input(true);
  readonly retry = output<void>();

  protected readonly fmt = injectDashFmt();
  private readonly translate = inject(TranslateService);

  protected readonly rows = computed(() => tomorrowTableRows(this.dashboard()?.tomorrowRows));
  protected readonly hint = computed(() => {
    const d = this.dashboard();
    return d ? `${this.translate.instant('operations-report.dashboard.kpi.tomorrowNight', { day: this.fmt().dmy(d.tomorrow) })}\n${this.translate.instant('operations-report.dashboard.kpi.help.tomorrow')}` : '';
  });
  /** Dựng lại khi đổi ngôn ngữ (chữ «Vượt N phòng» đã dịch nằm trong cột). */
  protected readonly columns = computed<SimpleTableColumn<OperationsReportTomorrowRowDTO>[]>(() => {
    const f = this.fmt();
    const over = (n: number): string => this.translate.instant('operations-report.dashboard.overbooked', { n: f.num(n) });
    return [
      { key: 'roomTypeName', label: 'operations-report.col.roomTypeName' },
      { key: 'heldRooms', label: 'operations-report.dashboard.forward.held', type: 'number', format: (_, row) => (row ? `${f.num(row.heldRooms)} / ${f.num(row.totalRooms)}` : null) },
      { key: 'freeRooms', label: 'operations-report.dashboard.forward.free', type: 'number', format: (_, row) => (row ? (row.overbooked > 0 ? over(row.overbooked) : f.num(row.freeRooms)) : null) },
    ];
  });
  protected readonly trackRow = (_: number, row: OperationsReportTomorrowRowDTO): number => row.roomTypeId;
}
