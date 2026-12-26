// parts/ops-dash-money.loader.ts — BỘ NẠP bốn ô tiền của Dashboard (R-15-10-44): đọc năm lệnh GET ĐANG CÓ của các báo cáo gốc, mỗi ô một trạng thái riêng (ô lỗi thì chỉ ô đó «thử lại»).
// Trang gọi `prepare` ngay khi bắt đầu một lượt (giữ chỗ các ô, huỷ lượt cũ) và `load` SAU KHI hai lệnh chính đã về — báo cáo Kiểm soát nội bộ đọc giao dịch cả tháng, không được làm chậm số chính.
// Số tiền KHÔNG ghi xuống bộ nhớ trình duyệt. Cung cấp ở component của trang ⇒ đóng trang là huỷ mọi lượt đang bay.
import { Injectable, OnDestroy, inject, signal } from '@angular/core';
import { Observable, Subscription, catchError, forkJoin, map, of } from 'rxjs';
import { RESPONSE_ADAPTER } from '@core/base/response-adapter';
import { ApiResponseData } from '@core/models/app.model';
import { GuestReportService } from '../../guest-report/guest-report.service';
import { OperationsReportService } from '../operations-report.service';
import type { DashMoney, MoneyTileId, MoneyTileStates } from './ops-dash-compact.model';
import {
  cityLedgerQuery, cityLedgerTotal, controlQuery, controlTotal, guestLedgerTotal, keepMoney, openLedgerQuery, paymentsQuery, paymentsTotal,
} from './ops-dash-money.util';

@Injectable()
export class OpsDashMoneyLoader implements OnDestroy {
  private readonly service = inject(OperationsReportService);
  private readonly guests = inject(GuestReportService);
  private readonly adapter = inject(RESPONSE_ADAPTER);

  /** Số đang giữ của từng ô. */
  readonly money = signal<DashMoney>({});
  /** Trạng thái từng ô; ô vắng = vai trò không mở được báo cáo gốc (không vẽ). */
  readonly states = signal<MoneyTileStates>({});

  private readonly running = new Map<MoneyTileId, Subscription>();
  private day: string | null = null;

  /** Đóng trang: huỷ mọi lượt đọc đang bay. */
  ngOnDestroy(): void { this.cancel(); }

  /** Bắt đầu một lượt: huỷ lượt cũ, giữ chỗ các ô `ids` ở trạng thái đang nạp, bỏ số của Ngày xem khác. CHƯA gọi máy chủ. */
  prepare(ids: readonly MoneyTileId[], day: string | null): void {
    this.cancel();
    this.money.set(keepMoney(this.money(), this.day, day));
    this.day = day;
    this.states.set(Object.fromEntries(ids.map((id) => [id, 'loading'])) as MoneyTileStates);
  }

  /** Đọc mọi ô đang chờ của lượt đã `prepare` (song song, mỗi ô một lệnh; ô không chờ thì bỏ qua). */
  load(): void {
    for (const [id, state] of Object.entries(this.states())) if (state === 'loading' && !this.running.has(id as MoneyTileId)) this.read(id as MoneyTileId);
  }

  /** «Thử lại» của một ô. */
  retry(id: MoneyTileId): void {
    if (this.states()[id] !== 'failed') return;
    this.states.update((s) => ({ ...s, [id]: 'loading' }));
    this.read(id);
  }

  /** Đổi khách sạn / vai trò không được xem tiền: huỷ lượt đang bay, bỏ mọi số và mọi ô. */
  clear(): void {
    this.cancel();
    this.day = null;
    this.money.set({});
    this.states.set({});
  }

  /** Huỷ các lệnh GET đang bay của mọi ô (không đổi số và trạng thái đang giữ). */
  private cancel(): void {
    this.running.forEach((s) => s.unsubscribe());
    this.running.clear();
  }

  /** Đọc một ô: được ⇒ thay số; lỗi (máy chủ từ chối hoặc lỗi mạng) ⇒ bỏ số cũ của ô và chuyển «thử lại». */
  private read(id: MoneyTileId): void {
    const day = this.day;
    if (!day) return;
    const sub = this.source(id, day).subscribe({
      next: (part) => this.settle(id, part),
      error: () => this.settle(id, null),
    });
    if (!sub.closed) this.running.set(id, sub);
  }

  /** Ghi kết quả một ô: `part` null = đọc không được ⇒ bỏ số của ô và chuyển «thử lại». */
  private settle(id: MoneyTileId, part: DashMoney | null): void {
    this.running.delete(id);
    this.money.update((m) => ({ ...m, [id]: part?.[id] }));
    this.states.update((s) => ({ ...s, [id]: part ? 'ready' : 'failed' }));
  }

  /** Lệnh GET của báo cáo gốc ứng với từng ô, đã rút còn con số của ô; null = máy chủ từ chối. */
  private source(id: MoneyTileId, day: string): Observable<DashMoney | null> {
    switch (id) {
      case 'payments': return this.guests.guestPayments(paymentsQuery(day)).pipe(this.take((p) => ({ payments: paymentsTotal(p) })));
      case 'cityLedger': return this.service.cityLedger(cityLedgerQuery(day)).pipe(this.take((p) => ({ cityLedger: cityLedgerTotal(p) })));
      case 'control': return this.service.internalControl(controlQuery(day)).pipe(this.take((p) => ({ control: controlTotal(p) })));
      case 'guestLedger': return forkJoin({
        ledger: this.service.guestLedger(openLedgerQuery('guest')).pipe(this.take((p) => p)),
        deposits: this.service.deposits(openLedgerQuery('deposit')).pipe(this.take((p) => p), catchError(() => of(null))),   // cọc chỉ là dòng phụ: không đọc được cọc thì ô vẫn có số nợ
      }).pipe(map(({ ledger, deposits }) => (ledger ? { guestLedger: guestLedgerTotal(ledger, deposits) } : null)));
    }
  }

  /** Bóc phong bì: thành công ⇒ `pick(dữ liệu)`; máy chủ từ chối / không dữ liệu ⇒ null. */
  private take<T, R>(pick: (payload: T) => R) {
    return map((res: ApiResponseData<T>): R | null => {
      const payload = this.adapter.mutation(res).ok ? this.adapter.payload<T>(res) : null;
      return payload ? pick(payload) : null;
    });
  }
}
