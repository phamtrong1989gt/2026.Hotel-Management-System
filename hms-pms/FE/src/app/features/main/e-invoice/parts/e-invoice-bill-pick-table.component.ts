// parts/e-invoice-bill-pick-table.component.ts — BẢNG CHỌN dữ liệu phát sinh dịch vụ của hộp «Thêm hoá đơn» (decisions #35): một dòng = một bill (trang Folio), lọc ngay ở cột,
// tích một hoặc nhiều dòng (hộp cha giữ lựa chọn khi lọc / đổi trang), mở dòng để xem các lần phát sinh dịch vụ. Presentational: chỉ Input / Output — máy chủ lọc do hộp cha gọi.
// Ghép từ doc-v3: table/simple-table-find (hàng lọc trong cột) · table/simple-table-row-detail (dòng mở rộng, tô dòng) · states/states-lifecycle.
import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn, SimpleTableFindValue } from '@ui/simple-table';
import { cellDate, findDateRange, findText } from '@ui/base/base-main-module.component';
import type { EInvoiceBillDTO, EInvoiceBillLineDTO } from '../e-invoice.model';
import { dmy, moneyText } from '../e-invoice.util';

/** Một dòng của bảng chọn: bill + khoá ổn định (đơn:Folio:trang) để chọn dòng. */
export type EInvoiceBillPickRow = EInvoiceBillDTO & { id: string };

@Component({
  selector: 'app-e-invoice-bill-pick-table',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-bill-pick-table.component.html',
  styleUrl: './e-invoice-bill-pick-table.component.scss',
})
export class EInvoiceBillPickTableComponent {
  /** Dòng của trang đang xem. */
  readonly rows = input.required<readonly EInvoiceBillPickRow[]>();
  /** Khoá các dòng đang tích — gồm cả dòng đang ở trang khác / bị bộ lọc che. */
  readonly picked = input.required<ReadonlySet<string>>();
  readonly find = input<SimpleTableFindValue>({});
  readonly showBlocked = input(true);
  readonly emptyText = input('e-invoice.pick.empty');
  /** Tích / bỏ tích các dòng (hộp cha giữ bản ghi đầy đủ). */
  readonly toggled = output<{ rows: readonly EInvoiceBillPickRow[]; on: boolean }>();
  readonly findChange = output<SimpleTableFindValue>();
  readonly showBlockedChange = output<boolean>();

  private readonly opened = signal<ReadonlySet<string>>(new Set());

  /** Dòng đang hiện mà tích được. */
  private readonly pickable = computed(() => this.rows().filter((r) => r.isEligible));
  readonly allPicked = computed(() => this.pickable().length > 0 && this.pickable().every((r) => this.picked().has(r.id)));
  readonly somePicked = computed(() => !this.allPicked() && this.pickable().some((r) => this.picked().has(r.id)));

  readonly columns: readonly SimpleTableColumn<EInvoiceBillPickRow>[] = [
    { key: 'pick', label: 'e-invoice.select', width: '72px', align: 'center', hideLabel: true },
    { key: 'open', label: 'e-invoice.pick.services', width: '44px', align: 'center', hideLabel: true },
    { key: 'bookingReference', label: 'e-invoice.bookingReference', width: '148px', mono: true, find: findText({ maxLength: 50, placeholder: 'e-invoice.pick.findRef' }) },
    { key: 'partnerName', label: 'e-invoice.pick.guest', ellipsis: true, find: findText({ maxLength: 100, placeholder: 'e-invoice.pick.findGuest' }) },
    { key: 'completedDate', label: 'e-invoice.pick.completedDate', width: '140px', cell: cellDate(), find: findDateRange({ compact: true }) },
    { key: 'folioName', label: 'e-invoice.pick.room', width: '120px', ellipsis: true, find: findText({ maxLength: 20, placeholder: 'e-invoice.pick.findRoom' }) },
    { key: 'page', label: 'e-invoice.page', width: '64px', type: 'number', decimals: 0 },
    { key: 'revenueTotal', label: 'e-invoice.pick.money', width: '124px', type: 'number', decimals: 0 },
    { key: 'note', label: 'e-invoice.pick.note', width: '190px', ellipsis: true },
  ];

  readonly lineColumns: readonly SimpleTableColumn<EInvoiceBillLineDTO>[] = [
    { key: 'date', label: 'e-invoice.pick.line.date', width: '7rem', cell: cellDate() },
    { key: 'serviceName', label: 'e-invoice.pick.line.service', ellipsis: true },
    { key: 'quantity', label: 'e-invoice.quantity', width: '6rem', type: 'number', decimals: 0 },
    { key: 'unitPrice', label: 'e-invoice.unitPrice', width: '8rem', type: 'number', decimals: 0 },
    { key: 'amount', label: 'e-invoice.pick.money', width: '8rem', type: 'number', decimals: 0 },
  ];

  readonly toneOf = (row: EInvoiceBillPickRow): 'info' | 'muted' | null => (this.picked().has(row.id) ? 'info' : row.isEligible ? null : 'muted');
  readonly isOpen = (row: EInvoiceBillPickRow): boolean => this.opened().has(row.id);
  readonly trackBill = (_index: number, row: EInvoiceBillPickRow): string => row.id;
  /** Dòng dịch vụ của bill không có Id riêng: khoá ghép ngày · dịch vụ · thành tiền · thứ tự trong bill (bảng chỉ đọc, đổi cả bộ khi mở bill khác). */
  readonly trackService = (index: number, line: EInvoiceBillLineDTO): string => `${line.date}|${line.serviceName}|${line.amount}|${index}`;

  /** Chọn hoặc bỏ chọn một dòng và báo ra ngoài. */
  toggle(row: EInvoiceBillPickRow): void { this.toggled.emit({ rows: [row], on: !this.picked().has(row.id) }); }

  /** Ô ở tiêu đề: tích / bỏ mọi dòng ĐANG HIỆN; dòng ở trang khác giữ nguyên. */
  toggleAll(): void { this.toggled.emit({ rows: this.pickable(), on: !this.allPicked() }); }

  /** Mở / gập danh sách dịch vụ của một dòng bill. */
  toggleOpen(row: EInvoiceBillPickRow): void {
    const next = new Set(this.opened());
    if (!next.delete(row.id)) next.add(row.id);
    this.opened.set(next);
  }

  /** Khách của bill đứng trước đối tác (đối tác hiện ở chú thích nổi). */
  who(row: EInvoiceBillPickRow): string { return row.guestName || row.partnerName || '—'; }

  /** Nhãn đọc cho ô chọn của một dòng (tên khách + mã đặt phòng). */
  aria(row: EInvoiceBillPickRow): string { return `${row.bookingReference} · ${row.folioName} · ${row.page} · ${dmy(row.completedDate)} · ${moneyText(row.revenueTotal)}`; }
}
