// parts/ops-dash-today-tiles.component.ts — BỐN Ô VẬN HÀNH của Dashboard một trang: Khách đến · Khách đi · Đóng ngày · Ca làm việc. Số liệu KHÔNG đổi, không thêm trường:
//   Khách đến / đi = `movement` của GetOverview (đếm theo từng phòng đặt — R-15-10-34): số lớn «đã xong / dự kiến», dòng phụ là phần còn chờ (Due in · No-show / Due out).
//   Đóng ngày · Ca làm việc (dev 2026-12-26: «có ô trạng thái đóng ngày các thứ») = bộ đếm của GetOverview (`attention.nightAuditLagDays` · `openShifts` · `pendingCloseRequests`) — LUÔN hiện, kể cả khi bình thường:
//     Đóng ngày: «Đúng ngày» / «Chậm N ngày» (trễ 1 ngày là bình thường từ 0 giờ tới lúc đóng ngày ⇒ không tô màu; từ 2 ngày ⇒ ĐỎ, F-11-01 R-11-01-15), dòng phụ ghi ngày hệ thống.
//     Ca làm việc: số ca đang mở; có ca chờ duyệt đóng ⇒ CAM; ngày đã trễ từ 2 ngày mà còn ca mở ⇒ nhắc phải đóng hết ca (Đóng ngày chặn cứng khi còn ca mở).
//     Hai việc này vì thế KHÔNG lặp lại trong danh sách «Cần chú ý» (một chỗ nói). Nguồn thiếu quyền (thuộc tính vắng) ⇒ không vẽ ô đó.
// Phòng trống đêm mai và 14 đêm tới (hai ô của vòng 6) nay là hai thẻ trên trang ⇒ bỏ ô, không nói hai lần.
// Bấm: Khách đến / đi ⇒ hộp chi tiết từng phòng (R-15-10-47) · Đóng ngày / Ca làm việc ⇒ màn tương ứng (khi vai trò mở được). GetOverview lỗi ⇒ ô thành nút «thử lại».
// Host là «hộp trong suốt»: các ô là con trực tiếp của lưới ô ở trang. Khối thuần Input / Output.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import type { DashPhase, OperationsReportArrivalSummaryDTO, OverviewAttentionDTO, OverviewMovementDTO } from './operations-dashboard.model';
import { injectDashFmt } from './ops-dash-fmt';
import type { DashLink, StatTileView, TodayTileId } from './ops-dash-compact.model';
import { OpsDashTileComponent } from './ops-dash-tile.component';

const P = 'operations-report.dashboard';
const C = `${P}.compact`;

@Component({
  selector: 'ops-dash-today-tiles',
  standalone: true,
  imports: [OpsDashTileComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './ops-dash-contents.component.scss',
  template: `
    @for (t of tiles(); track t.id) {
      <ops-dash-tile [icon]="t.icon" [label]="t.label" [value]="t.value" [aside]="t.aside" [sub]="t.sub" [hint]="t.hint" [tone]="t.tone" [link]="t.link" [popup]="t.id === 'arrivals' || t.id === 'departures'" [failed]="t.failed"
        (detail)="openMovement(t.id)" (retry)="retry.emit()" />
    }
  `,
})
export class OpsDashTodayTilesComponent {
  /** GetOverview — `movement` và bộ đếm `attention`; null khi chưa có / lỗi. */
  readonly movement = input<OverviewMovementDTO | null>(null);
  readonly attention = input<OverviewAttentionDTO | null>(null);
  /** Pha của bộ đếm (Đóng ngày · Ca làm việc). */
  readonly phase = input<DashPhase>('ready');
  /** Pha của Khách đến / đi — RIÊNG vì hai số này theo Ngày xem: vừa đổi ngày thì chờ số của đúng ngày (R-15-10-43), bộ đếm thì giữ số cũ. */
  readonly movementPhase = input<DashPhase>('ready');
  /** Ngày hệ thống D. */
  readonly systemDate = input<string | null>(null);
  /** Vai trò mở được màn Đóng ngày / Ca làm việc — chưa có số thì giữ chỗ ô theo quyền để hàng không nhảy. */
  readonly canNightAudit = input(false);
  readonly canShift = input(false);
  /** Báo cáo Khách đến và đi (cùng module, cùng quyền). */
  readonly arrivalLink = input<DashLink | null>(null);
  readonly nightAuditLink = input<DashLink | null>(null);
  readonly shiftLink = input<DashLink | null>(null);
  /** Bấm «Khách đến» / «Khách đi»: trang mở hộp chi tiết. */
  readonly detail = output<'arrivals' | 'departures'>();
  /** «Thử lại» GetOverview. */
  readonly retry = output<void>();

  private readonly fmt = injectDashFmt();
  private readonly translate = inject(TranslateService);

  protected readonly tiles = computed<StatTileView<TodayTileId>[]>(() => {
    const f = this.fmt();
    const t = (key: string, params?: Record<string, string>): string => this.translate.instant(key, params);
    const tile = (id: TodayTileId, icon: string, label: string, over: Partial<StatTileView<TodayTileId>> = {}): StatTileView<TodayTileId> =>
      ({ id, icon, label, value: '—', aside: '', sub: '', hint: '', tone: '', link: null, failed: false, ...over });
    const broken = { sub: t(`${P}.blockFailed`), tone: 'error' as const, failed: true };
    const out: StatTileView<TodayTileId>[] = [];
    const failed = this.phase() === 'error';
    const ready = this.phase() === 'ready';

    // ── Khách đến · Khách đi ──
    const moveFailed = this.movementPhase() === 'error';
    const m = this.movementPhase() === 'ready' ? this.movement() : null;
    const move = (id: 'arrivals' | 'departures', icon: string, s: OperationsReportArrivalSummaryDTO | null, pendingKey: string, tipKey: string): void => {
      const label = t(`${P}.movement.${id}`);
      if (moveFailed || !s) {
        out.push(tile(id, icon, label, moveFailed ? broken : {}));
        return;
      }
      const parts = [`${t(pendingKey)} ${f.num(s.pending)}`];
      if (id === 'arrivals' && s.noShow > 0) parts.push(`${t('operations-report.arrival.summary.0.noShow')} ${f.num(s.noShow)}`);
      out.push(tile(id, icon, label, { value: f.num(s.done), aside: `/ ${f.num(s.expected)} ${t(`${P}.movement.rooms`)}`, sub: parts.join(' · '), hint: t(tipKey), link: this.arrivalLink() }));
    };
    move('arrivals', 'login', m?.dueIn ?? null, 'operations-report.arrival.summary.0.pending', `${P}.movement.tipIn`);
    move('departures', 'logout', m?.dueOut ?? null, 'operations-report.arrival.summary.1.pending', `${P}.movement.tipOut`);

    // ── Đóng ngày · Ca làm việc (ô trạng thái, luôn hiện) ──
    const a = ready ? this.attention() : null;
    const lag = a?.nightAuditLagDays;
    if (a ? lag !== undefined : this.canNightAudit()) {
      const label = t(`${P}.attention.group.nightAudit`);
      if (failed || lag === null) out.push(tile('nightAudit', 'event_available', label, broken));
      else if (typeof lag !== 'number') out.push(tile('nightAudit', 'event_available', label));
      else {
        const late = lag >= 2;
        out.push(tile('nightAudit', late ? 'event_busy' : 'event_available', label, {
          value: lag <= 0 ? t(`${C}.onTime`) : t(`${C}.lateDays`, { n: f.num(lag) }), sub: t(`${C}.systemDay`, { day: f.dmy(this.systemDate()) }),
          hint: lag <= 0 ? t(`${C}.onTimeHint`) : t(`${C}.lateHint`), tone: late ? 'error' : '', link: this.nightAuditLink(),
        }));
      }
    }
    const open = a?.openShifts;
    const pending = a?.pendingCloseRequests;
    if (a ? open !== undefined || pending !== undefined : this.canShift()) {
      const label = t(`${P}.attention.group.shift`);
      if (failed || open === null || pending === null) out.push(tile('shift', 'work_history', label, broken));
      else if (!a) out.push(tile('shift', 'work_history', label));
      else {
        const waiting = typeof pending === 'number' && pending > 0;
        const blocks = typeof lag === 'number' && lag >= 2 && typeof open === 'number' && open > 0;
        out.push(tile('shift', 'work_history', label, {
          value: f.num(open ?? 0), aside: t(`${C}.shiftOpen`),
          sub: waiting ? t(`${P}.attention.shiftPending`, { n: f.num(pending) }) : blocks ? t(`${C}.shiftBlocks`) : t(`${P}.basis.current`),
          hint: blocks ? t(`${C}.shiftBlocksHint`) : '', tone: waiting ? 'warn' : blocks ? 'error' : '', link: this.shiftLink(),
        }));
      }
    }
    return out;
  });

  /** Bấm một ô mở hộp chi tiết: chỉ hai ô Khách đến / Khách đi (Đóng ngày, Ca làm việc có màn riêng trong menu). */
  protected openMovement(id: TodayTileId): void {
    if (id === 'arrivals' || id === 'departures') this.detail.emit(id);
  }
}
