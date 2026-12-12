// receipt/folio-receipt-dialog.component.ts — M20 «Hộp Phiếu thanh toán Folio» (detail-dialog, dialog-xl, CHỈ ĐỌC; F-08-07 R-08-07-1…, endpoint `ReceiptView` + `ReceiptPrint`). Chọn Folio rồi Trang («Tất cả trang» mặc định; đổi Folio ⇒ về «Tất cả trang»),
// khung xem trước dựng từ thân phiếu máy chủ trả (KHÔNG tính tiền ở FE). «In phiếu» = GHI NHẬN lần in (`ReceiptPrint`, chỉ nhật ký) RỒI MỚI mở hộp in của trình duyệt (`window.print()` — cùng cách Shift / Báo cáo ca đã dùng);
// không ghi nhận được ⇒ KHÔNG mở hộp in, báo lỗi ở đầu thân (R-08-07-14). Phiếu KHÔNG phải hoá đơn (dòng «không có giá trị hoá đơn» do máy chủ trả). UI/UX HOÃN (ui-debt.md UI-08-07-1): khung A4, logo, mẫu in chờ OQ-M08-015.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn, SimpleTableRowTone } from '@ui/simple-table';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FolioPrintResultDTO, FolioReceiptBodyDTO, FolioReceiptDTO, FolioReceiptFolioDTO, FolioReceiptGroupDTO, FolioReceiptSectionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { folioDate, folioMoney, folioNumber, mustStop, numOrNull } from '../folio.util';
import { ReceiptRow, receiptRows, RECEIPT_ALL_PAGES, buildReceiptParams, buildReceiptPrintPayload, mayOpenPrint, receiptInfoLines, receiptPrintAction } from '../folio.dot2.util';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

export interface FolioReceiptData {
  reservationId: number;
  bookingReference?: string;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  /** Mở thông tin khách của bill (M3) — hộp Thông tin khách do M1 mở, vì hộp này không biết nhãn Folio hiện hành. */
  openPageInfo?: (folioKey: number, page: number, folioLabel: string, onClosed?: () => void) => void;
}

@Component({
  selector: 'app-folio-receipt-dialog',
  templateUrl: './folio-receipt-dialog.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioReceiptDialogComponent extends BaseDialogModuleComponent<FolioReceiptDTO, never, FolioService> implements OnInit {
  override moduleName = 'Folio';
  readonly lineColumns: SimpleTableColumn<ReceiptRow>[] = [
    { key: 'dateSystem', label: 'folio.col.dateSystem', width: '7rem', format: (v) => folioDate(v as string) },
    { key: 'name', label: 'folio.col.service' },
    { key: 'quantity', label: 'folio.col.quantity', type: 'number', format: (v) => folioNumber(v as number) },
    { key: 'price', label: 'folio.col.price', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'totalDiscount', label: 'folio.col.totalDiscount', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'totalService', label: 'folio.col.totalService', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'totalTax', label: 'folio.col.totalTax', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'total', label: 'folio.col.total', type: 'number', format: (v) => folioMoney(v as number), footerClass: 'g-text--strong' },
  ];
  /** Dòng sản phẩm con tô nền nhạt để tách khỏi dòng dịch vụ. */
  readonly subTone: SimpleTableRowTone<ReceiptRow> = (row) => (row.sub ? 'muted' : null);
  private readonly groupTables = new WeakMap<FolioReceiptGroupDTO, { rows: ReceiptRow[]; footer: { total: number } }>();

  /** Hàng + dòng tổng của một nhóm dịch vụ; giữ một bản cho mỗi nhóm để bảng không vẽ lại mỗi lượt. */
  groupTable(group: FolioReceiptGroupDTO): { rows: ReceiptRow[]; footer: { total: number } } {
    let table = this.groupTables.get(group);
    if (!table) {
      table = { rows: receiptRows(group.lines), footer: { total: group.total } };
      this.groupTables.set(group, table);
    }
    return table;
  }
  override modulePrefix = 'folio';

  /** Trạng thái nạp danh sách Folio (lỗi ⇒ «Thử lại»). */
  listState: 'loading' | 'ready' | 'error' = 'loading';
  /** Trạng thái nạp thân phiếu của Folio + trang đang chọn. */
  bodyState: 'idle' | 'loading' | 'ready' | 'error' = 'idle';
  folios: FolioReceiptFolioDTO[] = [];
  folioOptions: { id: number; name: string }[] = [];
  pageOptions: { id: number; name: string }[] = [];
  body: FolioReceiptBodyDTO | null = null;
  printing = false;
  /** Thông báo lỗi ghi nhận in / chặn hộp in (đầu thân). */
  printNote: string | null = null;

  private destroyed = false;
  private bodySeq = 0;
  private subscriptions: Subscription[] = [];
  private readonly destroyRef: DestroyRef;

  /** Dựng form hai ô (Folio · Trang) và gắn dịch vụ Folio. */
  constructor(
    dialogRef: MatDialogRef<FolioReceiptDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioReceiptData,
    injector: Injector,
  ) {
    super(injector, FolioService, dialogRef);
    this.form = this.fb.group({ folioKey: [null], page: [RECEIPT_ALL_PAGES] });
    this.destroyRef = injector.get(DestroyRef);
    this.destroyRef.onDestroy(() => { this.destroyed = true; this.subscriptions.forEach((s) => s.unsubscribe()); });
  }

  /** Gắn nhãn, đăng ký đổi Folio / Trang và nạp danh sách Folio. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.form.get('folioKey')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.onFolioChanged());
    this.form.get('page')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.loadBody());
    this.loadFolios();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề hộp. */
  get titleText(): string { return this.translate.instant('folio.receipt.title'); }

  /** Folio đang chọn (null khi chưa chọn). */
  get folioKey(): number | null { return numOrNull(this.form?.get('folioKey')?.value); }

  /** Trang đang chọn («Tất cả trang» = -1). */
  get page(): number { return numOrNull(this.form?.get('page')?.value) ?? RECEIPT_ALL_PAGES; }

  /** Một phần (trang bill) hay tất cả: «Thông tin khách» chỉ mở được khi chọn MỘT trang (UI-08-07-7). */
  get singlePage(): boolean { return this.page !== RECEIPT_ALL_PAGES; }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống thì hiện dấu gạch. */
  money(value: number | null | undefined): string { return folioMoney(value); }

  /** Các dòng thông tin khách có chữ của một trang phiếu. */
  infoLines(section: FolioReceiptSectionDTO) { return receiptInfoLines(section.info); }

  /** Trạng thái nút «In phiếu» (quyền, đã chọn Folio, có giao dịch, không đang bận). */
  get printState() {
    return receiptPrintAction(this.body, this.folioKey !== null, this.printing || this.bodyState === 'loading', this.hasRole(this.data.roleKey.ReceiptPrint));
  }

  /** Nút ở đầu hộp: «Thông tin khách» (phụ) và «In phiếu» (chính). */
  get headerActions(): DialogHeaderAction[] {
    const state = this.printState;
    const info = this.singlePage && this.folioKey !== null && this.hasRole(this.data.roleKey.Index) && !!this.data.openPageInfo;
    return [
      { icon: 'person_search', label: this.translate.instant('folio.receipt.info'), out: true, click: () => this.openInfo(), disabled: !info, tooltip: info ? '' : this.translate.instant('folio.receipt.infoTip'), readSafe: true },
      { icon: 'print', label: this.translate.instant('folio.receipt.print'), out: true, primary: true, click: () => { void this.print(); }, disabled: !state.enabled, tooltip: state.reasonKey ? this.translate.instant(state.reasonKey) : '', loading: this.printing, readSafe: true },
    ] as DialogHeaderAction[];
  }

  /** Nạp danh sách Folio của đơn (chưa chọn Folio nào ⇒ chưa có thân phiếu). */
  loadFolios(): void {
    const turn = this.roleContext.currentDepartment;
    this.listState = 'loading';
    this.subscriptions.push(this.service.receipt(buildReceiptParams(this.data.reservationId, null, null)).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const dto = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<FolioReceiptDTO>(res) : null;
        if (!dto) {
          this.listState = 'error';
        } else {
          this.folios = dto.folios ?? [];
          this.folioOptions = this.folios.map((f) => ({ id: f.folioKey, name: f.label }));
          this.listState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.listState = 'error'; this.cdr.markForCheck(); },
    }));
  }

  /** Đổi Folio ⇒ trang về «Tất cả trang», dựng danh sách trang của Folio mới rồi nạp thân phiếu. */
  private onFolioChanged(): void {
    const folio = this.folios.find((f) => f.folioKey === this.folioKey) ?? null;
    const all = { id: RECEIPT_ALL_PAGES, name: this.translate.instant('folio.receipt.allPages') };
    this.pageOptions = [all, ...(folio?.pages ?? []).map((p) => ({ id: p, name: this.translate.instant('folio.receipt.pageN', { page: p }) }))];
    this.printNote = null;
    this.form.get('page')!.setValue(RECEIPT_ALL_PAGES, { emitEvent: false });
    this.loadBody();
  }

  /** Nạp thân phiếu (xem trước) của Folio + trang đang chọn; bỏ lượt cũ, dừng khi hộp đóng / khách sạn đổi. */
  loadBody(): void {
    const seq = ++this.bodySeq;
    this.printNote = null;
    if (this.folioKey === null) {
      this.body = null;
      this.bodyState = 'idle';
      this.cdr.markForCheck();
      return;
    }
    const turn = this.roleContext.currentDepartment;
    this.bodyState = 'loading';
    this.subscriptions.push(this.service.receipt(buildReceiptParams(this.data.reservationId, this.folioKey, this.page)).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || seq !== this.bodySeq) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<FolioReceiptDTO>(res) : null;
        if (!dto || !dto.body) {
          this.body = null;
          this.bodyState = 'error';
          this.printNote = outcome.ok ? null : outcome.message || null;
        } else {
          this.body = dto.body;
          this.bodyState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { if (seq === this.bodySeq) { this.body = null; this.bodyState = 'error'; this.cdr.markForCheck(); } },
    }));
  }

  /** Mở hộp Thông tin khách của bill đang xem (chỉ khi chọn MỘT trang). */
  openInfo(): void {
    const folio = this.folios.find((f) => f.folioKey === this.folioKey);
    if (!this.singlePage || !folio || !this.data.openPageInfo) return;
    this.data.openPageInfo(folio.folioKey, this.page, folio.label, () => this.loadBody());   // đóng hộp con ⇒ nạp lại thân phiếu (thông tin khách vừa lưu)
  }

  /** In: GHI NHẬN lần in rồi MỚI mở hộp in của trình duyệt; ghi nhận lỗi ⇒ KHÔNG in (R-08-07-14). */
  async print(): Promise<void> {
    if (!this.printState.enabled || this.folioKey === null) return;
    const turn = this.roleContext.currentDepartment;
    this.printing = true;
    this.printNote = null;
    try {
      const res = await firstValueFrom(this.service.receiptPrint(buildReceiptPrintPayload(this.data.reservationId, this.folioKey, this.page)));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
      const outcome = this.responseAdapter.mutation(res);
      const logged = outcome.ok ? this.responseAdapter.payload<FolioPrintResultDTO>(res)?.logged : false;
      if (!mayOpenPrint(outcome.ok, logged)) {
        this.printNote = outcome.message || this.translate.instant('folio.receipt.printLogFailed');
        return;
      }
      this.printing = false;
      this.cdr.detectChanges();
      try {
        window.print();
      } catch {
        this.printNote = this.translate.instant('folio.receipt.printBlocked');
      }
    } catch {
      if (!this.destroyed) this.printNote = this.translate.instant('folio.receipt.printLogFailed');
    } finally {
      this.printing = false;
      if (!this.destroyed) this.cdr.markForCheck();
    }
  }
}
