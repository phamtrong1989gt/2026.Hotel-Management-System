// bill-pick/e-invoice-bill-pick.component.ts — HỘP «Thêm hoá đơn» (decisions #35): chọn dữ liệu phát sinh dịch vụ (mỗi dòng một trang Folio chưa lập hoá đơn) cho một hoá đơn MỚI
// hoặc thêm bill vào nháp đang có. Máy chủ lọc và phân trang (GET SearchBills, chỉ đơn đã kết thúc — DC-16 / #36); lựa chọn giữ theo khoá bill nên đổi trang / đổi lọc không mất.
// Đóng kèm mảng bill đã chọn; bấm × / «Đóng» đóng không kết quả.

import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit, computed, signal } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import type { PageEvent } from '@angular/material/paginator';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableFindValue } from '@ui/simple-table';
import { EInvoiceDialogBase } from '../e-invoice.dialog.base';
import { EInvoiceService } from '../e-invoice.service';
import type { EInvoiceBillDTO, EInvoiceBillPickData } from '../e-invoice.model';
import { billKey, billRangeTooLarge, moneyText, mustStop, toDateOnly } from '../e-invoice.util';
import { EInvoiceBillPickTableComponent, EInvoiceBillPickRow } from '../parts/e-invoice-bill-pick-table.component';

/** Cỡ trang mặc định của bảng chọn. */
export const BILL_PICK_PAGE_SIZE = 50;

@Component({
  selector: 'app-e-invoice-bill-pick',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, EInvoiceBillPickTableComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-bill-pick.component.html',
  styleUrl: './e-invoice-bill-pick.component.scss',
})
export class EInvoiceBillPickComponent extends EInvoiceDialogBase<EInvoiceBillPickData> implements OnInit {
  readonly pageSizeOptions = [20, BILL_PICK_PAGE_SIZE, 100];
  readonly phase = signal<'loading' | 'ready' | 'error'>('loading');
  readonly find = signal<SimpleTableFindValue>({});
  // Mặc định BẬT (R-09-01-6): bill vướng hiện mờ, kèm lý do, không tích được.
  readonly showBlocked = signal(true);
  readonly pageSize = signal(BILL_PICK_PAGE_SIZE);
  readonly pageIndex = signal(0);
  readonly total = signal(0);
  readonly rows = signal<EInvoiceBillPickRow[]>([]);
  /** Câu máy chủ từ chối bộ lọc (vd mã đặt phòng quá rộng) — hiện thay dòng trống, ô lọc giữ nguyên. */
  readonly refusal = signal('');
  private readonly chosen = signal<ReadonlyMap<string, EInvoiceBillPickRow>>(new Map());
  readonly picked = computed<ReadonlySet<string>>(() => new Set(this.chosen().keys()));
  readonly summary = computed(() => {
    const rows = [...this.chosen().values()];
    return { n: rows.length, orders: new Set(rows.map((r) => r.reservationId)).size, total: moneyText(rows.reduce((sum, r) => sum + r.revenueTotal, 0)) };
  });
  selectingAll = false;
  /** Số thứ tự lần nạp — phản hồi của lần cũ bị bỏ. */
  private loadSeq = 0;

  constructor(injector: Injector, dialogRef: MatDialogRef<EInvoiceBillPickComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: EInvoiceBillPickData }) {
    super(injector, dialogRef, 'pick');
  }

  /** Dữ liệu mở hộp: danh sách bill đã có (loại khỏi kết quả) và hoá đơn đang thêm bill (nếu có). */
  get pick(): EInvoiceBillPickData { return this.data.dto; }

  /** Tiêu đề hộp: «Thêm hoá đơn» khi lập mới, «Thêm bill» khi thêm vào hoá đơn đã có. */
  get title(): string {
    const target = this.pick.addTo;
    return target ? this.translate.instant('e-invoice.pick.titleAdd', { no: target.displayNumber }) : this.translate.instant('e-invoice.pick.title');
  }

  /** Khoảng ngày hoàn tất quá trần khi không tìm theo mã đặt phòng — không gọi máy chủ. */
  get rangeTooLarge(): boolean {
    const f = this.find();
    return billRangeTooLarge(f['completedDateFrom'], f['completedDateTo'], f['bookingReference']);
  }

  /** Chữ khi bảng trống: câu từ chối của máy chủ (nếu có), nhắc chọn khoảng ngày, hoặc «không có bill». */
  get emptyText(): string { return this.rangeTooLarge ? 'e-invoice.pick.rangeTooLarge' : this.refusal() || 'e-invoice.pick.empty'; }

  /** Còn dòng ở trang khác ⇒ có nút «Chọn tất cả» (máy chủ tính dòng dùng được của cả bộ lọc). */
  get canPickAll(): boolean { return this.total() > this.rows().length; }

  /** Mở hộp: đặt khoảng ngày mặc định (30 ngày tới ngày hệ thống) rồi nạp trang đầu. */
  ngOnInit(): void {
    const system = this.pick.context?.systemDate ? new Date(this.pick.context.systemDate) : new Date();
    const end = Number.isNaN(system.getTime()) ? new Date() : system;
    // Lối tắt «Thêm hoá đơn» từ đơn / Folio (A-238): lọc sẵn mã đặt phòng — khi có mã thì máy chủ không xét khoảng ngày.
    const reference = this.pick.bookingReference?.trim();
    this.find.set({ completedDateFrom: toDateOnly(new Date(end.getTime() - 30 * 86_400_000)), completedDateTo: toDateOnly(end), ...(reference ? { bookingReference: reference } : {}) });
    void this.load();
  }

  /** Dựng lệnh tìm bill từ các ô lọc (khách / đối tác, phòng, mã đặt phòng, khoảng ngày hoàn tất). */
  private query(): Record<string, unknown> {
    const f = this.find();
    const text = (key: string): string => String(f[key] ?? '').trim();
    const reference = text('bookingReference');
    const query: Record<string, unknown> = { showIneligible: this.showBlocked(), pageIndex: this.pageIndex() + 1, pageSize: this.pageSize() };
    if (reference) query['bookingReferences'] = reference;
    else {
      query['completedFrom'] = toDateOnly(f['completedDateFrom']) ?? '';
      query['completedTo'] = toDateOnly(f['completedDateTo']) ?? '';
    }
    if (text('partnerName')) query['keyword'] = text('partnerName');
    if (text('folioName')) query['room'] = text('folioName');
    if (this.pick.addTo?.id) query['editingInvoiceId'] = this.pick.addTo.id;
    return query;
  }

  /** Gán khoá dòng cho kết quả để bảng và bộ chọn nhận ra từng trang Folio. */
  private toRows(data: readonly EInvoiceBillDTO[] | null | undefined): EInvoiceBillPickRow[] {
    const exclude = new Set(this.pick.exclude ?? []);
    return (data ?? []).map((b) => ({ ...b, id: billKey(b) })).filter((b) => !exclude.has(b.id));
  }

  /** Gọi SearchBills theo bộ lọc và trang hiện tại; khoảng ngày quá rộng thì không gọi; hỏng thì hiện câu lỗi. */
  async load(): Promise<void> {
    const seq = ++this.loadSeq;
    const hotel = this.roleContext.currentDepartment;
    this.refusal.set('');
    if (this.rangeTooLarge) { this.rows.set([]); this.total.set(0); this.phase.set('ready'); return; }
    if (this.phase() === 'error') this.phase.set('loading');
    try {
      const res = await firstValueFrom(this.service.searchBills(this.query()));
      if (seq !== this.loadSeq || mustStop(this.destroyed, hotel, this.roleContext.currentDepartment)) return;
      if (!res?.status) this.refusal.set(res?.message || this.translate.instant('e-invoice.loadError'));
      const rows = res?.status ? this.toRows(res.data) : [];
      this.rows.set(rows);
      this.total.set(res?.status ? res.totalRecord ?? rows.length : 0);
      this.phase.set('ready');
    } catch {
      if (seq === this.loadSeq && !this.destroyed) this.phase.set('error');
    }
    this.cdr.markForCheck();
  }

  /** Ghi một ô lọc rồi quay về trang 1 và nạp lại. */
  setFind(value: SimpleTableFindValue): void { this.find.set(value); this.pageIndex.set(0); void this.load(); }
  /** Bật / tắt «hiện cả bill chưa đủ điều kiện» rồi nạp lại. */
  setShowBlocked(value: boolean): void { this.showBlocked.set(value); this.pageIndex.set(0); void this.load(); }
  /** Đổi trang / cỡ trang rồi nạp lại. */
  page(e: PageEvent): void { this.pageIndex.set(e.pageIndex); this.pageSize.set(e.pageSize); void this.load(); }

  /** Chọn hoặc bỏ một nhóm dòng; lựa chọn được giữ qua các trang. */
  toggle(change: { rows: readonly EInvoiceBillPickRow[]; on: boolean }): void {
    const next = new Map(this.chosen());
    for (const row of change.rows) {
      if (change.on) next.set(row.id, row);
      else next.delete(row.id);
    }
    this.chosen.set(next);
  }

  /** Bỏ toàn bộ bill đã chọn. */
  clear(): void { this.chosen.set(new Map()); }

  /** «Chọn tất cả» dòng dùng được của cả bộ lọc (SelectAll — máy chủ tính qua mọi trang, có trần). */
  async pickAll(): Promise<void> {
    if (this.selectingAll || this.rangeTooLarge) return;
    const hotel = this.roleContext.currentDepartment;
    this.selectingAll = true;
    try {
      const res = await firstValueFrom(this.service.searchBills({ ...this.query(), selectAll: true, showIneligible: false, pageIndex: 1 }));
      if (mustStop(this.destroyed, hotel, this.roleContext.currentDepartment)) return;
      if (!res?.status) { this.gSnack.error({ title: res?.message || this.translate.instant('e-invoice.failed') }); return; }
      const rows = this.toRows(res.data).filter((r) => r.isEligible);
      if (!rows.length) { this.gSnack.warn({ title: this.translate.instant('e-invoice.noEligible') }); return; }
      this.toggle({ rows, on: true });
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.failed') });
    } finally {
      this.selectingAll = false;
      if (!this.destroyed) this.cdr.markForCheck();
    }
  }

  /** Không khoá nút: chưa tích dòng nào thì nói rõ. */
  confirm(): void {
    const rows = [...this.chosen().values()];
    if (!rows.length) { this.gSnack.warn({ title: this.translate.instant('e-invoice.pick.pickRequired') }); return; }
    this.destroyed = true;
    this.close(rows);
  }
}
