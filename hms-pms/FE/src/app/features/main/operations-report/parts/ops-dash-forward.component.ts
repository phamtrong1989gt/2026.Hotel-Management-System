// parts/ops-dash-forward.component.ts — KHỐI «Phòng đã đặt 14 đêm tới» (TẠI THỜI ĐIỂM XEM — đêm ngày mai D+1 trở đi; vòng 4 S10: đổi tên từ «Công suất 14 đêm tới» vì số liệu là phòng ĐÃ GIỮ, gồm cả giữ chỗ quá hạn, không phải công suất; luôn ghi ngày cụ thể «đêm D+1 = dd/MM»): mỗi đêm MỘT cột xếp chồng Đã giữ (primary) · Còn trống (xám) · Vượt (đỏ, chỉ khi đặt vượt tổng phòng).
// Trả lời «tuần tới đêm nào đông / đêm nào còn bán được» (doc-v3 `pattern-analytics-dashboard/analytics-echarts`, cột xếp chồng). Số liệu = cùng nguồn «Phòng trống đêm mai» (VW-02) nhưng cho 14 đêm; KHÔNG phải dự báo công suất (R-15-10-17).
// Trống / Vượt lấy số máy chủ tính theo TỪNG LOẠI phòng (`forwardStack`) ⇒ một đêm có thể vừa còn trống vừa vượt, khớp bảng đêm mai. Rê chuột ra «đã giữ / tổng phòng (%)». Đêm có Vượt tô đỏ — đi cùng hàng «Đêm mai đặt vượt» ở khối «Cần chú ý» (một chỗ nói «đặt vượt» có «Đi tới», một chỗ nói bằng cột đỏ; bảng đêm mai không tô lại).
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { NgxEchartsDirective, provideEchartsCore } from 'ngx-echarts';
import type { EChartsOption } from 'echarts';
import type { DashPhase, OperationsReportDashboardForwardNightDTO } from './operations-dashboard.model';
import { forwardStack, percentOf } from './operations-dashboard.util';
import { OPS_DASH_ECHARTS, OpsDashChartBase, seriesColors } from './ops-dash-chart.base';
import { OpsDashCardComponent } from './ops-dash-card.component';

@Component({
  selector: 'ops-dash-forward',
  standalone: true,
  imports: [SharedModule, NgxEchartsDirective, OpsDashCardComponent],
  providers: [provideEchartsCore({ echarts: OPS_DASH_ECHARTS })],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './ops-dash-chart.shared.scss',
  template: `
    <ops-dash-card title="operations-report.dashboard.forward.titleHeld" icon="calendar_month" basis="operations-report.dashboard.basis.current" [subtitle]="subtitle()" [phase]="phase()" [empty]="isEmpty()"
      emptyIcon="calendar_month" emptyKey="operations-report.dashboard.forward.empty" [chart]="true" [skeletonRows]="7" (retry)="retry.emit()">
      @if (phase() === 'ready' && option(); as o) {
        <div echarts [options]="o" class="opsd-chart opsd-chart--top" role="img" [attr.aria-label]="aria()"></div>
      }
    </ops-dash-card>
  `,
})
export class OpsDashForwardComponent extends OpsDashChartBase {
  readonly nights = input<OperationsReportDashboardForwardNightDTO[] | null>(null);
  readonly phase = input<DashPhase>('ready');
  readonly retry = output<void>();

  protected readonly list = computed(() => this.nights() ?? []);
  protected readonly isEmpty = computed(() => this.list().every((n) => n.totalRooms <= 0));
  protected readonly subtitle = computed(() => {
    const list = this.list();
    const f = this.fmt();
    return list.length ? this.t('operations-report.dashboard.forward.subtitleHeld', { from: f.dm(list[0].date), to: f.dm(list[list.length - 1].date) }) : '';
  });
  protected readonly aria = computed(() => {
    const f = this.fmt();
    const over = this.t('operations-report.dashboard.forward.over');
    const night = (n: OperationsReportDashboardForwardNightDTO): string => `${f.dm(n.date)} ${f.num(n.heldRooms)}/${f.num(n.totalRooms)}${n.overbooked > 0 ? `, ${over} ${f.num(n.overbooked)}` : ''}`;
    return `${this.t('operations-report.dashboard.forward.titleHeld')}: ${this.list().map(night).join('; ')}`;
  });

  protected readonly option = computed<EChartsOption | null>(() => {
    const p = this.palette();
    const list = this.list();
    if (!p || !list.length || this.isEmpty()) return null;
    const f = this.fmt();
    const tip = (raw: unknown): string => {
      const first = (Array.isArray(raw) ? raw[0] : raw) as { dataIndex?: number } | undefined;
      const n = list[first?.dataIndex ?? 0];
      if (!n) return '';
      const pct = percentOf(n.heldRooms, n.totalRooms);
      const rows = [f.dmy(n.date), this.t('operations-report.dashboard.forward.tip', { held: f.num(n.heldRooms), total: f.num(n.totalRooms), pct: f.num(pct, 1) })];
      if (n.overbooked > 0) rows.push(`${this.t('operations-report.dashboard.forward.free')}: ${f.num(n.freeRooms)} · ${this.t('operations-report.dashboard.forward.over')}: ${f.num(n.overbooked)}`);
      return rows.join('<br/>');
    };
    const stack = forwardStack(list);
    return {
      color: seriesColors(p.primary, p.neutral, p.error),
      grid: { left: 0, right: 0, top: 32, bottom: 0, outerBoundsMode: 'same', outerBoundsContain: 'axisLabel' },
      legend: { top: 0, right: 0, icon: 'roundRect', textStyle: { color: p.muted } },
      tooltip: { trigger: 'axis', axisPointer: { type: 'shadow' }, formatter: tip },
      xAxis: { type: 'category', data: list.map((n) => f.dm(n.date)), axisTick: { show: false }, axisLine: { lineStyle: { color: p.line } }, axisLabel: { color: p.muted } },
      yAxis: { type: 'value', axisLabel: { color: p.muted }, splitLine: { lineStyle: { color: p.line } } },
      series: [
        { name: this.t('operations-report.dashboard.forward.held'), type: 'bar', stack: 'night', barMaxWidth: 28, data: stack.held },
        { name: this.t('operations-report.dashboard.forward.free'), type: 'bar', stack: 'night', barMaxWidth: 28, data: stack.free },
        { name: this.t('operations-report.dashboard.forward.over'), type: 'bar', stack: 'night', barMaxWidth: 28, data: stack.over },
      ],
    };
  });
}
