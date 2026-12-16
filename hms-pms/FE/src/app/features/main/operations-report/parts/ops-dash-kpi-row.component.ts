// parts/ops-dash-kpi-row.component.ts — HÀNG Ô CHỈ SỐ đầu trang: Công suất · ADR · RevPAR · Tổng doanh thu (doc-v3 `cards/cards-stat-ribbon`, `cards/cards-pattern-kpi`; analytics-dashboard.md mục 4).
// Mỗi ô: dải tiêu đề cùng màu primary (KHÔNG mỗi ô một màu — màu chỉ để báo trạng thái) + icon ⓘ chú giải công thức · số lớn + đơn vị · dòng phụ (n trên N phòng, ghi chú mẫu số, lũy kế tháng) ·
// SO NGÀY TRƯỚC (vòng 4, D2): mũi tên trung tính CHỈ khi Ngày xem và ngày liền trước đều «Đã chốt»; ngày xem chưa chốt ⇒ dòng «Hôm qua (đã chốt): <số>» thay mũi tên · «Xem chi tiết» chỉ khi mở được #46.
// Vòng 5: dòng so sánh là MỘT CÂU — «Giảm 5,0 điểm % so với ngày 13/12» · «Tăng 2,2% so với ngày 13/12» · «Bằng ngày 13/12» (cả bốn ô như nhau; khoá i18n có tham số, xem `util.delta`).
// Thiếu quyền Doanh thu (D3): chỉ còn ô Công suất + ô «Phòng trống đêm mai» (hai ô, lưới 2 cột — không ô lẻ loi, không khoảng trống). Dải chỉ số KHÔNG bao giờ là khung chờ: đang nạp lần đầu vẫn vẽ đủ ô, số «—» (UI-15-10-10).
// Bốn ô cao bằng nhau (lưới kéo giãn) và liên kết «Xem chi tiết» / «Thử lại» GHIM XUỐNG ĐÁY mọi ô (thân ô là cột flex co giãn, chân `margin-block-start: auto`) ⇒ cùng một đường ngang.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { DashDetailTarget, KpiCell, KpiId, OperationsReportDashboardDTO, OperationsReportDashboardPreviousDTO, OperationsReportDashboardRevenueDTO } from './operations-dashboard.model';
import { buildKpis } from './operations-dashboard.util';
import { injectDashFmt } from './ops-dash-fmt';

@Component({
  selector: 'ops-dash-kpi-row',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div [ngClass]="cells().length === 4 ? 'g-grid-4' : 'g-grid-2'" role="group" [attr.aria-label]="'operations-report.dashboard.metrics' | translate" [attr.aria-busy]="loading()">
      @for (c of cells(); track c.id) {
        <mat-card appearance="outlined" class="card-stat card-stat--ribbon">
          <div class="card-stat__ribbon card-stat__ribbon--primary">
            <mat-icon>{{ c.icon }}</mat-icon> {{ c.labelKey | translate }}
            @if (c.helpKey) {
              <mat-icon class="opsd-kpi__help" tabindex="0" role="img" [attr.aria-label]="c.helpKey | translate" [matTooltip]="c.helpKey | translate">help_outline</mat-icon>
            }
          </div>
          <div class="card-stat__body opsd-kpi__body">
            <p class="card-stat__value g-cluster g-cluster--baseline">
              <span>{{ c.value }}</span>
              @if (c.unit) { <span class="g-text--sm g-text--muted">{{ unitText(c) }}</span> }
            </p>
            @if (c.progress !== null) {
              <mat-progress-bar mode="determinate" [value]="c.progress" [attr.aria-label]="c.labelKey | translate" />
            }
            @if (c.delta; as dl) {
              <p class="card-stat__label g-cluster opsd-kpi__delta" [matTooltip]="deltaHint(c, dl.dir) | translate">
                <mat-icon class="g-icon-baseline">{{ dl.dir === 'up' ? 'trending_up' : dl.dir === 'down' ? 'trending_down' : dl.dir === 'flat' ? 'trending_flat' : 'remove' }}</mat-icon>
                <!-- VÒNG 5: MỘT câu tự nhiên (Tăng / Giảm … so với ngày dd/MM · Bằng ngày dd/MM · Không so được với ngày dd/MM) — khoá + tham số do util chọn, không dấu «−» / «+» đứng đầu. -->
                <span [class.g-text--muted]="dl.dir === 'na'">{{ dl.key | translate: dl.params }}</span>
              </p>
            }
            @if (c.prevRef; as ref) {
              <p class="card-stat__label g-text--muted opsd-kpi__line">{{ ref.key | translate: ref.params }}</p>
            }
            @for (l of c.lines; track $index) {
              <p class="card-stat__label opsd-kpi__line" [class.g-text--xs]="l.small" [class.g-text--muted]="l.small && !l.tone" [class.g-text--warn]="l.tone === 'warn'" [class.g-text--error]="l.tone === 'error'">
                {{ l.key | translate: l.params }}
              </p>
            }
            @if (c.failed) {
              <div class="opsd-kpi__foot"><g-button size="sm" type="text" icon="refresh" (click)="retry.emit(c.id)">{{ 'operations-report.retry' | translate }}</g-button></div>
            } @else if (canDetail() && !loading() && c.id !== 'tomorrow') {
              <div class="opsd-kpi__foot"><g-button size="sm" type="text" (click)="openDetail(c)">{{ 'operations-report.dashboard.detail' | translate }}</g-button></div>
            }
          </div>
        </mat-card>
      }
    </div>
  `,
  styleUrl: './ops-dash-kpi-row.component.scss',
})
export class OpsDashKpiRowComponent {
  readonly dashboard = input<OperationsReportDashboardDTO | null>(null);
  readonly dashboardFailed = input(false);
  readonly previous = input<OperationsReportDashboardPreviousDTO | null>(null);
  readonly revenue = input<OperationsReportDashboardRevenueDTO | null>(null);
  readonly revenueFailed = input(false);
  /** Đang nạp lần đầu: vẽ đủ ô, số «—». */
  readonly loading = input(false);
  /** Vai trò mở được báo cáo Doanh thu (#46) ⇒ hiện «Xem chi tiết». */
  readonly canDetail = input(false);
  /** Ngày hệ thống D (chọn chữ «Hôm qua» hay «Ngày liền trước dd/MM»). */
  readonly systemDate = input<string | null>(null);
  /** Vai trò CÓ quyền Doanh thu (D3): false ⇒ hai ô (Công suất · Phòng trống đêm mai), không ô tiền nào. */
  readonly showMoney = input(true);
  /** Khách sạn đã có số liệu: false ⇒ không so ngày trước. */
  readonly hasData = input(true);
  readonly detail = output<DashDetailTarget>();
  /** «Thử lại» của ô lỗi (id ô). */
  readonly retry = output<KpiId>();

  private readonly fmt = injectDashFmt();
  private readonly translate = inject(TranslateService);

  protected readonly cells = computed<KpiCell[]>(() => {
    const f = this.fmt();
    return buildKpis({
      dashboard: this.dashboard(), dashboardFailed: this.dashboardFailed(), previous: this.previous(), revenue: this.revenue(), revenueFailed: this.revenueFailed(), loading: this.loading(),
      systemDate: this.systemDate(), showMoney: this.showMoney(), hasData: this.hasData(), moneyUnit: this.translate.instant('operations-report.dashboard.unit.money'),
    }, f);
  });

  /** «Xem chi tiết» của ô tiền / công suất (ô «Phòng trống đêm mai» không có). */
  protected openDetail(c: KpiCell): void {
    if (c.id !== 'tomorrow') this.detail.emit(c.id);
  }

  /** Chữ đơn vị cạnh số lớn. */
  protected unitText(c: KpiCell): string {
    if (c.unit === 'money') return this.translate.instant('operations-report.dashboard.unit.money');
    if (c.unit === 'rooms') return this.translate.instant('operations-report.dashboard.unit.rooms');
    return c.unit;
  }

  /** Gợi ý của dòng so ngày trước: điểm % cho Công suất, % cho ô còn lại, «không so được» khi ngày trước ≤ 0. */
  protected deltaHint(c: KpiCell, dir: 'up' | 'down' | 'flat' | 'na'): string {
    if (dir === 'na') return 'operations-report.dashboard.kpi.deltaNaHint';
    return c.id === 'occupancy' ? 'operations-report.dashboard.kpi.vsPreviousPoints' : 'operations-report.dashboard.kpi.vsPrevious';
  }
}
