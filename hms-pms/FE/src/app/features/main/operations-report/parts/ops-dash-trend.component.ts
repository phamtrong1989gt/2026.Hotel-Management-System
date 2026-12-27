// parts/ops-dash-trend.component.ts — KHỐI «Công suất và doanh thu 7 ngày» (theo Ngày xem: 7 ngày kết thúc ở Ngày xem): cột = Tổng doanh thu (Tiền DV) của ngày, đường = Công suất %, hai trục (ECharts — mẫu doc-v3 `pattern-analytics-dashboard/analytics-echarts`).
// VÒNG 4 (S4): mỗi ngày mang nhãn số liệu BA GIÁ TRỊ (Đã chốt · Tạm tính · Chưa có số chốt — R-15-10-14), không phải đúng / sai. Vẽ phân biệt được cả ba KHÔNG dựa riêng màu:
//   Đã chốt = cột ĐẶC + chấm đặc · Tạm tính = cột NHẠT + chấm rỗng · Chưa có số chốt = cột viền NÉT ĐỨT gần như trong suốt + chấm rỗng viền đứt; chú giải bằng chữ ở tiêu đề thẻ (khi có ngày chưa chốt) + chữ nhãn trong tooltip.
// Thiếu quyền Doanh thu (D3): KHÔNG cột doanh thu, KHÔNG trục tiền — chỉ đường Công suất (tiêu đề «Công suất 7 ngày»). Doanh thu ÂM (hoàn tiền / ghi giảm) vẽ cột đi xuống đúng dấu. Công suất > 100 % (phòng ghép / đổi phòng): trục dãn theo số lớn nhất.
// Màu: cột = primary, đường Công suất = mực trung tính của lõi — KHÔNG dùng màu đỏ (dành cho cảnh báo). Ngày chưa có số công suất ⇒ đường ngắt (không nối về 0). Đọc được không cần màu: tooltip liệt kê số + nhãn; `role="img"` + câu tóm tắt (a11y).
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { NgxEchartsDirective, provideEchartsCore } from 'ngx-echarts';
import type { EChartsOption } from 'echarts';
import type { DashPhase, OperationsReportDashboardTrendDayDTO } from './operations-dashboard.model';
import { moneyAxisMax } from './operations-dashboard-data.util';
import { millionDecimals } from './operations-dashboard.util';
import { OPS_DASH_ECHARTS, OpsDashChartBase, seriesColors, tint } from './ops-dash-chart.base';
import { OpsDashCardComponent } from './ops-dash-card.component';

@Component({
  selector: 'ops-dash-trend',
  standalone: true,
  imports: [SharedModule, NgxEchartsDirective, OpsDashCardComponent],
  providers: [provideEchartsCore({ echarts: OPS_DASH_ECHARTS })],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrls: ['./ops-dash-chart.shared.scss', './ops-dash-trend.component.scss'],
  template: `
    <ops-dash-card [title]="titleKey()" icon="monitoring" [phase]="phase()" [empty]="isEmpty()" emptyIcon="monitoring" emptyKey="operations-report.dashboard.trend.empty" [chart]="true" [skeletonRows]="5" (retry)="retry.emit()">
      @if (phase() === 'ready' && !isEmpty() && openStates().length) {
        <span card-action class="g-text--xs g-text--muted g-cluster opsd-key">
          @for (s of openStates(); track s) {
            <span class="g-cluster opsd-key__item">
              <span class="opsd-swatch" [ngClass]="['opsd-swatch--' + s, showMoney() ? 'opsd-swatch--bar' : 'opsd-swatch--dot']" aria-hidden="true"></span>{{ 'operations-report.dataState.' + s | translate }}
            </span>
          }
        </span>
      }
      @if (phase() === 'ready' && option(); as o) {
        <div echarts [options]="o" (chartInit)="onChartInit($event)" class="opsd-chart" role="img" [attr.aria-label]="aria()"></div>
      }
    </ops-dash-card>
  `,
})
export class OpsDashTrendComponent extends OpsDashChartBase {
  readonly days = input<OperationsReportDashboardTrendDayDTO[] | null>(null);
  readonly phase = input<DashPhase>('ready');
  /** Vai trò CÓ quyền Doanh thu (D3): false ⇒ chỉ đường Công suất. */
  readonly showMoney = input(true);
  readonly retry = output<void>();

  protected readonly list = computed(() => this.days() ?? []);
  protected readonly titleKey = computed(() => (this.showMoney() ? 'operations-report.dashboard.trend.title' : 'operations-report.dashboard.trend.titleOccupancy'));
  protected readonly isEmpty = computed(() => this.list().every((d) => (d.revenue ?? 0) === 0 && !d.occupancyPercent));
  /** Các nhãn số liệu CÓ trong 7 ngày (để chú giải đúng những kiểu vẽ đang hiện). */
  protected readonly states = computed(() => [0, 1, 2].filter((s) => this.list().some((d) => d.dataState === s)));
  /** Nhãn số liệu cần chú giải: mọi nhãn khác «Đã chốt» đang có trong 7 ngày (cột đậm = đã chốt, không cần chú giải). */
  protected readonly openStates = computed(() => this.states().filter((s) => s !== 0));
  protected readonly aria = computed(() => {
    const f = this.fmt();
    const money = this.showMoney();
    return `${this.t(this.titleKey())}: ${this.list().map((d) => `${f.dm(d.date)} ${this.t(`operations-report.dataState.${d.dataState}`)} ${f.num(d.occupancyPercent, 1)}%${money ? `, ${this.moneyText(d.revenue)}` : ''}`).join('; ')}`;
  });

  /** Số tiền kèm đơn vị «đ» (aria + tooltip); chưa biết số ⇒ «—» (không «— đ»). */
  private moneyText(value: number | null | undefined): string {
    return typeof value === 'number' ? `${this.fmt().num(value)} ${this.t('operations-report.dashboard.unit.money')}` : '—';
  }

  protected readonly option = computed<EChartsOption | null>(() => {
    const p = this.palette();
    const list = this.list();
    if (!p || !list.length || this.isEmpty()) return null;
    const f = this.fmt();
    const money = this.showMoney();
    const million = (v: number) => this.t('operations-report.dashboard.trend.million', { n: f.num(v / 1_000_000, millionDecimals(v)) });
    // Trục công suất: tối thiểu 0–100 %; có ngày > 100 % thì dãn tới bội 10 kế tiếp (không cắt đường).
    const occMax = Math.max(100, Math.ceil(Math.max(0, ...list.map((d) => d.occupancyPercent ?? 0)) / 10) * 10);
    // Cột: Đã chốt = primary đặc 75 % · Tạm tính = 30 % · Chưa có số chốt = gần trong suốt + viền nét đứt. Đường: mực trung tính; chấm đặc (chốt) / rỗng (tạm tính) / rỗng viền đứt (chưa có số chốt).
    const bar = tint(p.primary, 0.75);
    const barProvisional = tint(p.primary, 0.3);
    const barFaint = tint(p.primary, 0.06);
    const stateLabel = (s: number): string => this.t(`operations-report.dataState.${s}`);
    const barData = list.map((d) => ({
      value: d.revenue ?? null,   // không biết số (bản đã lưu không mang tiền) ⇒ không vẽ cột, KHÔNG vẽ 0
      itemStyle: d.dataState === 1 && barProvisional ? { color: barProvisional }
        : d.dataState === 2 ? { color: barFaint ?? p.surface, borderColor: bar ?? p.primary, borderType: 'dashed' as const, borderWidth: 1.5 }
          : undefined,
    }));
    // Dấu chỉ rộng 8px: nét đứt mặc định của ECharts (nét 8px, hở 4px) vẽ ra hai mảnh cung như dấu hỏng ⇒ tự đặt nét ngắn cho thành một vòng tròn đứt nét.
    const lineData = list.map((d) => ({
      value: d.occupancyPercent,
      itemStyle: d.dataState === 0 ? undefined
        : d.dataState === 2 ? { color: p.surface, borderColor: p.text, borderWidth: 1.5, borderType: [2, 1.5] }
          : { color: p.surface, borderColor: p.text, borderWidth: 2, borderType: 'solid' as const },
    }));
    const tip = (raw: unknown): string => {
      const first = (Array.isArray(raw) ? raw[0] : raw) as { dataIndex?: number } | undefined;
      const d = list[first?.dataIndex ?? 0];
      if (!d) return '';
      const rows = [`${f.dmy(d.date)} · ${stateLabel(d.dataState)}`];
      if (money) rows.push(`${this.t('operations-report.dashboard.trend.revenue')}: ${this.moneyText(d.revenue)}`);
      rows.push(`${this.t('operations-report.dashboard.trend.occupancy')}: ${d.occupancyPercent == null ? '—' : `${f.num(d.occupancyPercent, 1)}%`}`);
      return rows.join('<br/>');
    };
    // Vòng 5: chỉ đường Công suất (thiếu quyền Doanh thu) thì thẻ trải trọn bề ngang trang ⇒ ghi SỐ ngay trên từng điểm («45,0%», số kiểu Việt) cho đỡ phải rê chuột — cùng số của tooltip, không số mới.
    // Có cột doanh thu (thẻ chỉ rộng ≈ nửa khu trái) thì KHÔNG ghi nhãn trên điểm (chật, đè lên cột); số vẫn ở tooltip.
    const valueLabel = (v: unknown): string => (typeof v === 'number' ? `${f.num(v, 1)}%` : '');
    const line = {
      name: this.t('operations-report.dashboard.trend.occupancy'),
      type: 'line' as const,
      yAxisIndex: money ? 1 : 0,
      symbol: 'circle',
      symbolSize: 8,
      z: 3,
      lineStyle: { width: 2.5 },
      itemStyle: { borderColor: p.surface, borderWidth: 2 },   // chấm đặc có viền trắng: nổi trên cả cột nhạt lẫn nền trắng
      label: money ? { show: false } : { show: true, position: 'top' as const, distance: 8, color: p.text, formatter: (e: { value?: unknown }) => valueLabel(e.value) },
      data: lineData,
    };
    const revenue = {
      name: this.t('operations-report.dashboard.trend.revenue'),
      type: 'bar' as const,
      barMaxWidth: 36,
      data: barData,
    };
    return {
      color: money ? seriesColors(bar, p.text) : seriesColors(p.text),
      textStyle: { fontFamily: p.font },
      grid: { left: 0, right: 0, top: 32, bottom: 0, outerBoundsMode: 'same', outerBoundsContain: 'axisLabel' },
      legend: { top: 0, right: 0, icon: 'roundRect', textStyle: { color: p.muted } },
      tooltip: { trigger: 'axis', axisPointer: { type: 'shadow' }, formatter: tip },
      xAxis: {
        type: 'category',
        data: list.map((d) => f.dm(d.date)),
        axisTick: { show: false },
        axisLine: { lineStyle: { color: p.line } },
        // Khối nằm ở khu trái hẹp (bố cục B): bảy nhãn ngày luôn hiện đủ, chỉ ẩn nhãn nào đè nhau.
        axisLabel: { color: p.muted, interval: 0, hideOverlap: true },
      },
      yAxis: money
        ? [
          { type: 'value', max: moneyAxisMax(list), axisLabel: { color: p.muted, formatter: (v: number | string) => million(Number(v)) }, splitLine: { lineStyle: { color: p.line } } },
          { type: 'value', min: 0, max: occMax, axisLabel: { color: p.muted, formatter: '{value}%' }, splitLine: { show: false } },
        ]
        : [{ type: 'value', min: 0, max: occMax, axisLabel: { color: p.muted, formatter: '{value}%' }, splitLine: { lineStyle: { color: p.line } } }],
      series: money ? [revenue, line] : [line],
    };
  });
}
