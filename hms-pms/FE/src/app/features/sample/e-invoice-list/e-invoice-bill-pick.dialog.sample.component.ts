// e-invoice-bill-pick.dialog.sample.component.ts — HỘP «Thêm hoá đơn» (bản mẫu): chọn dữ liệu phát sinh dịch vụ rồi thêm vào một hoá đơn MỚI, hoặc vào một nháp đang có (`mode: 'add'`).
// Giữ dữ liệu giả + lọc tại chỗ thay cho máy chủ; giao diện bảng ở `parts/`.
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import type { PageEvent } from '@angular/material/paginator';
import { TranslateService } from '@ngx-translate/core';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableFindValue } from '@ui/simple-table';
import { dmy, moneyText, toDateOnly } from '../../main/e-invoice/e-invoice.util';
import { manySampleBills, sampleBills } from './e-invoice-list.sample-data';
import type { SampleBillRow, SampleCase } from './e-invoice-list.sample-data';
import { EInvoiceBillPickTableComponent } from './parts/e-invoice-bill-pick-table.component';

export interface SampleBillPickData {
  mode: 'new' | 'add';
  /** Số nháp đang thêm bill (`mode: 'add'`). */
  draftNo?: string;
  state: SampleCase;
  /** Dòng đã nằm trong hoá đơn đang sửa — không liệt kê lại. */
  exclude?: string[];
}

/** Khoảng ngày hoàn tất mặc định: 30 ngày kết thúc ở ngày hệ thống (R-09-01-56). */
const DEFAULT_FIND: SimpleTableFindValue = { completedDateFrom: '2026-11-15', completedDateTo: '2026-12-15' };
/** Trần khoảng ngày khi không tìm theo mã đặt phòng (máy chủ đang áp 31 ngày). */
const MAX_RANGE_DAYS = 31;

@Component({
  selector: 'app-e-invoice-bill-pick-dialog-sample',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, EInvoiceBillPickTableComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-bill-pick.dialog.sample.component.html',
  styleUrl: './e-invoice-bill-pick.dialog.sample.component.scss',
})
export class EInvoiceBillPickDialogSampleComponent {
  readonly data = inject<SampleBillPickData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<EInvoiceBillPickDialogSampleComponent>);
  private readonly translate = inject(TranslateService);
  private readonly snack = inject(GSnackbarService);

  private readonly all: SampleBillRow[] = (this.data.state === 'pick-empty' ? [] : this.data.state === 'pick-many' ? manySampleBills() : sampleBills())
    .filter((r) => !this.data.exclude?.includes(r.id));
  readonly phase = signal<'ready' | 'loading' | 'error'>(this.data.state === 'pick-loading' ? 'loading' : this.data.state === 'pick-error' ? 'error' : 'ready');
  readonly find = signal<SimpleTableFindValue>(DEFAULT_FIND);
  // Mặc định BẬT như màn chọn bill thật và R-09-01-6: bill vướng hiện mờ, kèm lý do, không tích được.
  readonly showBlocked = signal(true);
  readonly pageSizeOptions = [20, 50, 100];
  readonly pageSize = signal(50);
  readonly pageIndex = signal(0);
  readonly picked = signal<ReadonlySet<string>>(new Set());

  readonly rangeTooLarge = computed(() => {
    const f = this.find();
    if (String(f['bookingReference'] ?? '').trim()) return false;
    const from = toDateOnly(f['completedDateFrom']);
    const to = toDateOnly(f['completedDateTo']);
    if (!from || !to) return true;
    return (Date.parse(to) - Date.parse(from)) / 86_400_000 + 1 > MAX_RANGE_DAYS;
  });

  readonly rows = computed(() => {
    if (this.rangeTooLarge()) return [];
    const f = this.find();
    const has = (value: string | null | undefined, key: string) => (value ?? '').toLocaleLowerCase('vi').includes(String(f[key] ?? '').trim().toLocaleLowerCase('vi'));
    const byReference = !!String(f['bookingReference'] ?? '').trim();   // tìm theo mã đặt phòng ⇒ bỏ lọc ngày (như máy chủ)
    const from = toDateOnly(f['completedDateFrom']) ?? '';
    const to = toDateOnly(f['completedDateTo']) ?? '9999-12-31';
    return this.all.filter((r) => (this.showBlocked() || r.isEligible)
      && has(r.bookingReference, 'bookingReference') && has(r.partnerName, 'partnerName') && has(r.folioName, 'folioName')
      && (byReference || ((r.completedDate ?? '') >= from && (r.completedDate ?? '') <= to)));
  });

  /** Dòng của trang đang xem; lựa chọn giữ theo khoá nên qua trang khác không mất. */
  readonly pageRows = computed(() => this.rows().slice(this.pageIndex() * this.pageSize(), (this.pageIndex() + 1) * this.pageSize()));
  private readonly pickableAll = computed(() => this.rows().filter((r) => r.isEligible));
  /** Số dòng dùng được của cả bộ lọc — chỉ hiện nút «Chọn tất cả» khi kết quả dài hơn một trang và còn dòng chưa tích. */
  readonly pickAllCount = computed(() => (this.rows().length > this.pageSize() && this.pickableAll().some((r) => !this.picked().has(r.id)) ? this.pickableAll().length : 0));

  readonly chosen = computed(() => this.all.filter((r) => this.picked().has(r.id)));
  readonly summary = computed(() => {
    const rows = this.chosen();
    return { n: rows.length, orders: new Set(rows.map((r) => r.reservationId)).size, total: moneyText(rows.reduce((sum, r) => sum + r.revenueTotal, 0)) };
  });
  readonly title = this.data.mode === 'add'
    ? this.translate.instant('e-invoice.pick.titleAdd', { no: this.data.draftNo })
    : this.translate.instant('e-invoice.pick.title');

  readonly closeFn = (): void => this.ref.close();

  retry(): void {
    this.phase.set('loading');
    setTimeout(() => this.phase.set('ready'), 600);
  }

  clear(): void { this.picked.set(new Set()); }

  setFind(value: SimpleTableFindValue): void { this.find.set(value); this.pageIndex.set(0); }
  setShowBlocked(value: boolean): void { this.showBlocked.set(value); this.pageIndex.set(0); }
  page(e: PageEvent): void { this.pageIndex.set(e.pageIndex); this.pageSize.set(e.pageSize); }
  pickAll(): void { this.picked.set(new Set([...this.picked(), ...this.pickableAll().map((r) => r.id)])); }

  /** Không khoá nút: chưa tích dòng nào thì nói rõ. */
  confirm(): void {
    const rows = this.chosen();
    if (!rows.length) { this.snack.warn({ title: this.translate.instant('e-invoice.pick.pickRequired') }); return; }
    this.ref.close(rows);
  }

  dateText(value: unknown): string { return dmy(toDateOnly(value)); }
}
