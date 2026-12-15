// parts/e-invoice-bill-pick-table.component.ts — BẢNG CHỌN dữ liệu phát sinh dịch vụ của hộp «Thêm hoá đơn» (decisions #35): một dòng = một bill (trang Folio), lọc ngay ở cột,
// tích một hoặc nhiều dòng (giữ lựa chọn khi lọc), mở dòng để xem các lần phát sinh dịch vụ. Presentational: chỉ Input / Output — lọc dữ liệu do hộp cha làm.
// Ghép từ doc-v3: table/simple-table-find (hàng lọc trong cột) · table/simple-table-row-detail (dòng mở rộng, tô dòng) · states/states-lifecycle.
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn, SimpleTableFindValue } from '@ui/simple-table';
import { cellDate, findDateRange, findText } from '@ui/base/base-main-module.component';
import { dmy, moneyText } from '../../../main/e-invoice/e-invoice.util';
import type { SampleBillRow, SampleServiceLine } from '../e-invoice-list.sample-data';

@Component({
  selector: 'app-e-invoice-bill-pick-table',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-bill-pick-table.component.html',
  styleUrl: './e-invoice-bill-pick-table.component.scss',
})
export class EInvoiceBillPickTableComponent {
  /** Dòng đang hiện (đã lọc). */
  readonly rows = input.required<readonly SampleBillRow[]>();
  /** Khoá các dòng đang tích — gồm cả dòng đang bị bộ lọc che. */
  readonly picked = input.required<ReadonlySet<string>>();
  readonly find = input<SimpleTableFindValue>({});
  readonly showBlocked = input(false);
  readonly emptyText = input('e-invoice.pick.empty');
  readonly pickedChange = output<ReadonlySet<string>>();
  readonly findChange = output<SimpleTableFindValue>();
  readonly showBlockedChange = output<boolean>();

  private readonly opened = signal<ReadonlySet<string>>(new Set());

  /** Dòng đang hiện mà tích được. */
  private readonly pickable = computed(() => this.rows().filter((r) => r.isEligible));
  readonly allPicked = computed(() => this.pickable().length > 0 && this.pickable().every((r) => this.picked().has(r.id)));
  readonly somePicked = computed(() => !this.allPicked() && this.pickable().some((r) => this.picked().has(r.id)));

  readonly columns: readonly SimpleTableColumn<SampleBillRow>[] = [
    { key: 'pick', label: 'e-invoice.select', width: '44px', align: 'center', hideLabel: true },
    { key: 'open', label: 'e-invoice.pick.services', width: '44px', align: 'center', hideLabel: true },
    { key: 'bookingReference', label: 'e-invoice.bookingReference', width: '148px', mono: true, find: findText({ maxLength: 50, placeholder: 'e-invoice.pick.findRef' }) },
    { key: 'partnerName', label: 'e-invoice.pick.guest', ellipsis: true, find: findText({ maxLength: 100, placeholder: 'e-invoice.pick.findGuest' }) },
    { key: 'completedDate', label: 'e-invoice.pick.completedDate', width: '140px', cell: cellDate(), find: findDateRange({ compact: true }) },
    { key: 'folioName', label: 'e-invoice.pick.room', width: '120px', ellipsis: true, find: findText({ maxLength: 20, placeholder: 'e-invoice.pick.findRoom' }) },
    { key: 'page', label: 'e-invoice.page', width: '64px', type: 'number', decimals: 0 },
    { key: 'revenueTotal', label: 'e-invoice.pick.money', width: '124px', type: 'number', decimals: 0 },
    { key: 'note', label: 'e-invoice.pick.note', width: '250px', ellipsis: true },
  ];

  readonly lineColumns: readonly SimpleTableColumn<SampleServiceLine>[] = [
    { key: 'date', label: 'e-invoice.pick.line.date', width: '7rem', cell: cellDate() },
    { key: 'service', label: 'e-invoice.pick.line.service', ellipsis: true },
    { key: 'quantity', label: 'e-invoice.quantity', width: '6rem', type: 'number', decimals: 0 },
    { key: 'unitPrice', label: 'e-invoice.unitPrice', width: '8rem', type: 'number', decimals: 0 },
    { key: 'amount', label: 'e-invoice.pick.money', width: '8rem', type: 'number', decimals: 0 },
  ];

  readonly toneOf = (row: SampleBillRow): 'info' | 'muted' | null => (this.picked().has(row.id) ? 'info' : row.isEligible ? null : 'muted');
  readonly isOpen = (row: SampleBillRow): boolean => this.opened().has(row.id);

  toggle(row: SampleBillRow): void {
    const next = new Set(this.picked());
    if (!next.delete(row.id)) next.add(row.id);
    this.pickedChange.emit(next);
  }

  /** Ô ở tiêu đề: tích / bỏ mọi dòng ĐANG HIỆN; dòng bị bộ lọc che giữ nguyên. */
  toggleAll(): void {
    const next = new Set(this.picked());
    const on = !this.allPicked();
    for (const row of this.pickable()) {
      if (on) next.add(row.id);
      else next.delete(row.id);
    }
    this.pickedChange.emit(next);
  }

  toggleOpen(row: SampleBillRow): void {
    const next = new Set(this.opened());
    if (!next.delete(row.id)) next.add(row.id);
    this.opened.set(next);
  }

  aria(row: SampleBillRow): string { return `${row.bookingReference} · ${row.folioName} · ${row.page} · ${dmy(row.completedDate)} · ${moneyText(row.revenueTotal)}`; }
}
