// amount-summary/folio-amount-summary.component.ts — KHỐI TÓM TẮT TIỀN dùng chung cho MỌI hộp chọn dịch vụ của Folio (dev 2026-12-03: «chọn dịch vụ đều SHOW trước thuế, sau thuế, thuế, tiền thuế — nhìn giống
// màn hình bill»). MỘT bảng một dòng (g-simple-table của lõi, dense + fixed) cùng thứ tự / nhãn / định dạng với dòng bill: Giá · SL · CK · Trước thuế phí · Phí (tỷ lệ · tiền) · Thuế (thuế suất · tiền) · Tổng (đậm).
// Số do MÁY CHỦ tính (GET AmountPreview → CHUNG FolioMath.Compute, DEV CHỐT 5) — FE KHÔNG tính thuế phí. Hộp cha chỉ đưa `[query]` (dựng từ ĐÚNG thân lệnh ghi — folio.amount.util.ts); khối tự chờ 250 ms
// sau lần gõ cuối, huỷ lượt cũ (switchMap), giữ số cũ (mờ) trong lúc tính lại. Chỗ CỐ ĐỊNH: chưa chọn dịch vụ ⇒ dòng «—» + dòng chữ một dòng, không nhảy bố cục (ui-design Reservation §9.1 #21).
// KHÔNG đụng phần nạp dữ liệu / trạng thái tải của hộp cha. `compact` (hộp Thêm dịch vụ ba cột, dev 2026-12-09): cùng số máy chủ, vẽ thành dải hẹp ở đáy cột nhập thay cho bảng một dòng.
import { ChangeDetectionStrategy, Component, DestroyRef, Input, booleanAttribute, computed, effect, inject, output, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, debounceTime, map, of, switchMap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { FolioAmountPreviewDTO, FolioAmountQuery } from '../folio.model';
import { FolioService } from '../folio.service';
import { EMPTY_AMOUNT_ROW, FOLIO_AMOUNT_DEBOUNCE_MS, FolioAmountRow, amountQueryKey, amountQueryParams, amountRowOf, amountStatus, headerTotalOf } from '../folio.amount.util';
import { folioMoney, folioNumber, folioRate } from '../folio.util';

/** Một lượt hỏi máy chủ: khoá tham số + kết quả (null = lỗi tải). */
interface AmountAnswer { key: string; preview: FolioAmountPreviewDTO | null; failed: boolean }

// Ô của bảng: số ⇒ helper chung của module (folio.util — vòng 4 R4-4), không phải số ⇒ ô trống.
const money = (v: unknown): string => folioMoney(typeof v === 'number' ? v : null, '');
const rate = (v: unknown): string => folioRate(typeof v === 'number' ? v : null, '');
const qty = (v: unknown): string => folioNumber(typeof v === 'number' ? v : null, '');

/** Cột của bảng tóm tắt — thứ tự và nhãn của bill (`folio.col.*`); hai nhóm Phí / Thuế mỗi nhóm hai cột. Độ rộng cố định (bảng `fixed`) ⇒ đổi số không đổi bố cục.
 *  Vòng 2 m2: tiêu đề NGẮN dưới nhóm («Tỷ lệ» / «Tiền», «Trước thuế») để đầu cột một dòng không cắt ở dialog-lg; tên đủ ở chú thích tiêu đề (headerTooltip). */
export const FOLIO_AMOUNT_COLUMNS: readonly SimpleTableColumn<FolioAmountRow>[] = [
  { key: 'price', label: 'folio.col.price', type: 'number', format: money, width: '12%' },
  { key: 'quantity', label: 'folio.col.quantity', type: 'number', format: qty, width: '7%' },
  { key: 'totalDiscount', label: 'folio.col.totalDiscount', type: 'number', format: money, width: '10%' },
  { key: 'totalFirstTax', label: 'folio.amountBox.col.firstTax', headerTooltip: 'folio.col.totalFirstTax', type: 'number', format: money, width: '14%' },
  { key: 'serviceRate', label: 'folio.amountBox.col.rate', headerTooltip: 'folio.amountBox.col.serviceRate', group: 'folio.col.totalService', type: 'number', format: rate, width: '7%' },
  { key: 'totalService', label: 'folio.amountBox.col.money', headerTooltip: 'folio.amountBox.col.serviceMoney', group: 'folio.col.totalService', type: 'number', format: money, width: '11%' },
  { key: 'taxRate', label: 'folio.amountBox.col.rate', headerTooltip: 'folio.amountBox.col.taxRate', group: 'folio.col.totalTax', type: 'number', format: rate, width: '7%' },
  { key: 'totalTax', label: 'folio.amountBox.col.money', headerTooltip: 'folio.amountBox.col.taxMoney', group: 'folio.col.totalTax', type: 'number', format: money, width: '12%' },
  { key: 'total', label: 'folio.col.total', type: 'number', format: money, width: '20%' },
];

@Component({
  selector: 'app-folio-amount-summary',
  templateUrl: './folio-amount-summary.component.html',
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
  styles: [`
    .fo-am { display: flex; align-items: center; justify-content: space-between; gap: var(--g-space-4); padding: var(--g-space-2) var(--g-space-4); border-radius: var(--g-radius-lg); background: var(--g-surface-primary-subtle); }
    .fo-am__calc { display: flex; flex-direction: column; gap: var(--g-space-1); min-inline-size: 0; }
    .fo-am__sum { display: flex; flex-wrap: wrap; column-gap: var(--g-space-2); }
    .fo-am__total { display: flex; flex: 0 0 auto; align-items: baseline; gap: var(--g-space-3); }
    .fo-am__big { font-size: var(--g-text-2xl); font-weight: var(--g-weight-medium); color: var(--g-color-primary); }
  `],
})
export class FolioAmountSummaryComponent {
  private readonly folio = inject(FolioService);
  private readonly asks = new Subject<{ key: string; query: FolioAmountQuery | null }>();
  private key = '';

  readonly columns = FOLIO_AMOUNT_COLUMNS;
  /** Kết quả của lượt hỏi GẦN NHẤT đã về (có thể là của khoá cũ trong lúc chờ khoá mới). */
  private readonly answer = signal<AmountAnswer | null>(null);
  /** Khoá tham số hiện tại ('' = chưa đủ để hỏi). */
  private readonly current = signal('');
  /** Nhãn đầu khối (vd «Dòng 2 · Giặt ủi» ở M7); trống ⇒ «Tiền của giao dịch sẽ ghi». */
  readonly heading = signal<string | null>(null);

  /** Đang chờ máy chủ cho khoá hiện tại ⇒ số cũ hiện mờ. */
  readonly pending = computed(() => this.current() !== '' && this.answer()?.key !== this.current());
  /** Kết quả dùng để vẽ: khoá hiện tại trống ⇒ không có (dòng «—»). */
  private readonly shown = computed(() => (this.current() === '' ? null : this.answer()));
  readonly rows = computed<FolioAmountRow[]>(() => [this.shown() ? amountRowOf(this.shown()!.preview) : EMPTY_AMOUNT_ROW]);
  readonly status = computed(() => amountStatus(this.current() !== '', this.pending() ? null : this.shown()?.preview, !this.pending() && !!this.shown()?.failed));
  /** Tổng + tiền giảm máy chủ vừa trả, đang tính lại hay không — hộp cha dùng cho câu xác nhận (tuỳ chọn). */
  readonly totalChange = output<{ total: number | null; discount: number | null; pending: boolean }>();
  /** Dải hẹp thay cho bảng một dòng. */
  @Input({ transform: booleanAttribute }) compact = false;

  /** Một ô tỷ lệ của dải hẹp: «5%»; chưa biết ⇒ trống. */
  rate(value: unknown): string { return rate(value); }

  /** Định dạng tiền như cột bill (`money()` của màn Folio). */
  money(value: unknown): string { return money(value); }

  /** Tham số xem trước do hộp cha dựng (null = chưa chọn dịch vụ / thiếu số). Cùng khoá ⇒ không hỏi lại. */
  @Input() set query(value: FolioAmountQuery | null | undefined) {
    const key = amountQueryKey(value ?? null);
    if (key === this.key) return;
    this.key = key;
    this.current.set(key);
    this.asks.next({ key, query: value ?? null });
  }

  /** Nhãn đầu khối tuỳ chọn. */
  @Input() set label(value: string | null | undefined) { this.heading.set(value ?? null); }

  /** Đăng ký luồng hỏi máy chủ: chờ sau lần gõ cuối, huỷ lượt cũ khi tham số đổi, lỗi tải ⇒ «—» + dòng cảnh báo (không bật hộp lỗi). */
  constructor() {
    this.asks.pipe(
      debounceTime(FOLIO_AMOUNT_DEBOUNCE_MS),
      switchMap(({ key, query }) => {
        const params = amountQueryParams(query);
        if (!params) return of<AmountAnswer>({ key, preview: null, failed: false });
        return this.folio.amountPreview(params).pipe(
          map((res): AmountAnswer => {
            if (res?.status && res.data) return { key, preview: res.data, failed: false };
            // Máy chủ từ chối có câu (vd «Khách sạn chưa cấu hình dịch vụ đền bù») ⇒ hiện nguyên câu; không câu ⇒ «chưa tính được».
            return res?.message ? { key, preview: { ready: false, message: res.message, isNET: false, taxRate: 0, serviceRate: 0 }, failed: false } : { key, preview: null, failed: true };
          }),
          catchError(() => of<AmountAnswer>({ key, preview: null, failed: true })),
        );
      }),
      takeUntilDestroyed(inject(DestroyRef)),
    ).subscribe((a) => this.answer.set(a));
    effect(() => {
      const state = { total: headerTotalOf(this.shown()?.preview), discount: this.rows()[0].totalDiscount, pending: this.pending() };
      untracked(() => this.totalChange.emit(state));
    });
  }
}
