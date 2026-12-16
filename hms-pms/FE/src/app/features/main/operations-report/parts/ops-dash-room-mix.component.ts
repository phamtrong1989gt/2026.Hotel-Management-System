// parts/ops-dash-room-mix.component.ts — KHỐI «Tình trạng phòng» (TẠI THỜI ĐIỂM XEM — không theo Ngày xem): DANH SÁCH trạng thái + số (vòng 4, S8: bỏ vòng tròn, số giữa vòng và dòng «khách đang ở» — đơn giản, đọc thẳng).
// Dữ liệu: `roomMix` của GET `OperationsReport/GetOverview` (R-15-10-37); vai trò không mở được Sơ đồ phòng thì trang KHÔNG vẽ khối (R-15-10-41).
// Nhãn = ĐÚNG nhãn của Sơ đồ phòng (`room-plan.tile.*`): Đang ở · Sắp trả · Đã đặt · Trống · Hỏng; số = đếm của `RoomPlan/GetSummary.counts` (RoomPlanRules.Count): Đang ở + Sắp trả + Đã đặt + Trống = Tổng phòng khả dụng;
// Hỏng (phòng đang bị khoá hiệu lực) đếm RIÊNG, không nằm trong tổng. KHÁC với «Due out / Due in» của khối «Khách đến và đi» (RoomPlanRules.cs:177,179): «Sắp trả» gồm CẢ phòng khách ở quá hạn trả; «Đã đặt» gồm cả khách đến trễ —
// ghi ở chú thích dưới danh sách và ở gợi ý từng dòng. «Cần dọn gấp» chuyển lên «Cần chú ý» (không nói hai chỗ); còn dòng Buồng phòng: Bẩn · Đang dọn (đếm theo buồng phòng, không phải phần của Trống).
// Không có control lõi «thanh xếp chồng mảnh» cho tỉ lệ trạng thái (đã tìm: chỉ có `mat-progress-bar` một giá trị) ⇒ chỉ danh sách; đề xuất ở ui-design mục 5b. «Xem sơ đồ phòng» chỉ khi vai trò mở được.
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { DashPhase, MixSegment, OverviewRoomMixDTO } from './operations-dashboard.model';
import { mixSegments } from './operations-dashboard.util';
import { OpsDashCardComponent } from './ops-dash-card.component';
import { injectDashFmt } from './ops-dash-fmt';

@Component({
  selector: 'ops-dash-room-mix',
  standalone: true,
  imports: [SharedModule, OpsDashCardComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <ops-dash-card title="operations-report.dashboard.mix.title" icon="bed" basis="operations-report.dashboard.basis.current" [phase]="phase()" [empty]="isEmpty()" emptyIcon="bed"
      emptyKey="operations-report.dashboard.mix.empty" [skeletonRows]="5" (retry)="retry.emit()">
      @if (phase() === 'ready' && mix(); as m) {
        <ul class="opsd-legend g-m-0">
          @for (s of segments(); track s.id) {
            @if (s.id === 'outOfOrder') {
              <li class="opsd-legend__row opsd-legend__row--total">
                <span class="opsd-dot opsd-dot--none" aria-hidden="true"></span>
                <span class="g-text--truncate g-text--muted">{{ 'operations-report.dashboard.mix.total' | translate }}</span>
                <span class="g-num g-text--strong">{{ fmt().num(m.total) }}</span>
              </li>
            }
            <li class="opsd-legend__row" [matTooltip]="('operations-report.dashboard.mix.tip.' + s.id) | translate">
              <span class="opsd-dot" [ngClass]="'opsd-dot--' + s.id" aria-hidden="true"></span>
              <span class="g-text--truncate">{{ 'operations-report.dashboard.mix.' + s.id | translate }}</span>
              <span class="g-num g-text--strong">{{ fmt().num(s.value) }}</span>
            </li>
          }
        </ul>
        <p class="g-text--xs g-text--muted g-m-0">
          {{ 'operations-report.dashboard.mix.housekeeping' | translate }}:
          {{ 'operations-report.dashboard.mix.dirty' | translate }} {{ fmt().num(m.dirty) }}
          · {{ 'operations-report.dashboard.mix.cleaning' | translate }} {{ fmt().num(m.cleaning) }}
        </p>
        <p class="g-text--xs g-text--muted g-m-0">{{ 'operations-report.dashboard.mix.note' | translate }}</p>
      }
      @if (phase() === 'ready' && !isEmpty() && canOpen()) {
        <div card-footer class="g-cluster g-cluster--end">
          <g-button size="sm" type="text" icon="open_in_new" (click)="open.emit()">{{ 'operations-report.dashboard.mix.open' | translate }}</g-button>
        </div>
      }
    </ops-dash-card>
  `,
  styleUrl: './ops-dash-room-mix.component.scss',
})
export class OpsDashRoomMixComponent {
  readonly mix = input<OverviewRoomMixDTO | null>(null);
  readonly phase = input<DashPhase>('ready');
  /** Vai trò mở được Sơ đồ phòng ⇒ hiện «Xem sơ đồ phòng». */
  readonly canOpen = input(false);
  readonly open = output<void>();
  readonly retry = output<void>();

  protected readonly fmt = injectDashFmt();
  protected readonly segments = computed<MixSegment[]>(() => (this.mix() ? mixSegments(this.mix()!) : []));
  protected readonly isEmpty = computed(() => this.segments().every((s) => s.value === 0));
}
