// parts/ops-dash-money-tiles.component.ts — BỐN Ô TIỀN của Dashboard một trang (vòng 7): phần lãnh đạo cần từ các tab báo cáo cũ, mỗi báo cáo rút còn MỘT ô, bấm ô mở hộp chi tiết của báo cáo đó (R-15-10-47).
//   Thực thu trong ngày   = báo cáo Thanh toán của khách (Thanh toán + Đặt cọc + Hoàn tiền; không gồm Ghi công nợ) — dòng phụ: phần tiền mặt.
//   Khách đang ở còn nợ   = Guest Ledger của Sổ công nợ (dư nợ) — dòng phụ: tiền cọc nhận trước.
//   Công nợ đối tác       = City Ledger của Sổ công nợ (công nợ phải thu) — dòng phụ: phần quá 90 ngày (CAM khi có).
//   Đền bù và điều chỉnh  = hàng tổng của Kiểm soát nội bộ từ ngày 1 tới Ngày xem — dòng phụ: tháng và tỷ lệ trên doanh thu phòng.
// Khối KHÔNG tính số mới: mọi số là hàng tổng máy chủ trả ở báo cáo gốc (`DashMoney`). Vai trò thiếu quyền Doanh thu ⇒ trang không vẽ khối này (D3).
// Host là «hộp trong suốt»: các ô là con trực tiếp của lưới ô ở trang (cùng một hàng với bốn ô vận hành ở màn rộng). Khối thuần Input / Output.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { injectDashFmt } from './ops-dash-fmt';
import type { DashLink, DashMoney, MoneyTileId, MoneyTileStates, StatTileView } from './ops-dash-compact.model';
import { OpsDashTileComponent } from './ops-dash-tile.component';

const P = 'operations-report.dashboard';
const C = `${P}.compact`;

@Component({
  selector: 'ops-dash-money-tiles',
  standalone: true,
  imports: [OpsDashTileComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './ops-dash-contents.component.scss',
  template: `
    @for (t of tiles(); track t.id) {
      <ops-dash-tile [icon]="t.icon" [label]="t.label" [value]="t.value" [aside]="t.aside" [sub]="t.sub" [hint]="t.hint" [tone]="t.tone" [link]="t.link" [popup]="true" [failed]="t.failed" (detail)="detail.emit(t.id)" (retry)="retry.emit(t.id)" />
    }
  `,
})
export class OpsDashMoneyTilesComponent {
  /** Số đang giữ của từng ô (nạp lại thì số cũ vẫn vẽ tới khi số mới về). */
  readonly money = input<DashMoney>({});
  /** Trạng thái từng ô; ô vắng ⇒ không vẽ (vai trò không mở được báo cáo gốc). */
  readonly states = input<MoneyTileStates>({});
  /** Ngày xem (yyyy-MM-dd) — tháng của ô «Đền bù và điều chỉnh». */
  readonly date = input<string | null>(null);
  /** Báo cáo đầy đủ của từng ô (mở từ hộp chi tiết); ô vắng thì không bấm được. */
  readonly links = input<Partial<Record<MoneyTileId, DashLink>>>({});
  /** Bấm một ô: trang mở hộp chi tiết. */
  readonly detail = output<MoneyTileId>();
  readonly retry = output<MoneyTileId>();

  private readonly fmt = injectDashFmt();
  private readonly translate = inject(TranslateService);

  protected readonly tiles = computed<StatTileView<MoneyTileId>[]>(() => {
    const f = this.fmt();
    const t = (key: string, params?: Record<string, string>): string => this.translate.instant(key, params);
    const unit = t(`${P}.unit.money`);
    const m = this.money();
    const states = this.states();
    const links = this.links();
    const out: StatTileView<MoneyTileId>[] = [];
    /** Một ô: không có trạng thái ⇒ bỏ ô; lỗi ⇒ nút thử lại; chưa có số ⇒ giữ chỗ «—»; có số ⇒ dựng chữ. */
    const push = <T>(id: MoneyTileId, icon: string, source: T | undefined, build: (x: T) => Partial<StatTileView<MoneyTileId>>): void => {
      if (!states[id]) return;
      const base: StatTileView<MoneyTileId> = { id, icon, label: t(`${C}.${id}`), value: '—', aside: '', sub: '', hint: '', tone: '', link: null, failed: false };
      if (states[id] === 'failed') out.push({ ...base, sub: t(`${P}.blockFailed`), tone: 'error', failed: true });
      else if (source === undefined) out.push(base);
      else out.push({ ...base, aside: unit, hint: t(`${C}.${id}Hint`), link: links[id] ?? null, ...build(source) });
    };

    push('payments', 'payments', m.payments, (x) => ({ value: f.num(x.netReceived), sub: t(`${C}.paymentsCash`, { value: f.num(x.cash) }) }));
    push('guestLedger', 'receipt_long', m.guestLedger, (x) => ({
      value: f.num(x.debit), sub: x.deposit !== null ? t(`${C}.depositHeld`, { value: f.num(x.deposit) }) : t(`${C}.guestLedgerBills`, { n: f.num(x.billCount) }),
    }));
    push('cityLedger', 'account_balance_wallet', m.cityLedger, (x) => ({
      value: f.num(x.debt), sub: x.ageOver90 > 0 ? t(`${C}.over90`, { value: f.num(x.ageOver90) }) : t(`${C}.over90None`), tone: x.ageOver90 > 0 ? 'warn' : '',
    }));
    push('control', 'policy', m.control, (x) => ({
      value: f.num(x.deduction), sub: [t(`${C}.controlMonth`, { month: (this.date() ?? '').slice(5, 7) }), x.percent === null ? '' : t(`${C}.controlPercent`, { value: f.num(x.percent, 1) })].filter(Boolean).join(' · '),
    }));
    return out;
  });
}
