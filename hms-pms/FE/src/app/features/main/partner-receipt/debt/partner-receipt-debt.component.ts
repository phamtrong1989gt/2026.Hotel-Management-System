// debt/partner-receipt-debt.component.ts — M2 «Hộp công nợ của đối tác» (detail-dialog FULLSCREEN, KHÔNG footer; F-08-11 UI-08-11-4/5/6; R-08-11-10…14, 41).
// Đầu hộp: «Công nợ đối tác · [Mã] [Tên]» + Tải lại (icon) + MỘT nút chính «Thu công nợ» (khoá + tooltip khi Khách lẻ / công nợ 0) + Lịch sử. KPI g-stat-tiles LUÔN đủ ô (mặc định 0) + dòng «Dư chưa phân bổ».
// Hai tab nạp lười: «Giao dịch công nợ» (chip Còn nợ · Tất cả, 50 dòng máy chủ) · «Phiếu thu» (mới nhất trước; bấm dòng mở M6; «Đảo phiếu» trên dòng phiếu thu chưa đảo — M5).
// Bản đọc về chỉ gộp khi còn cùng khách sạn của lượt gọi; đổi khách sạn ⇒ đóng hộp (lessons #25).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { PageEvent } from '@angular/material/paginator';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';
import { GTabDirective } from '@ui/tabs/g-tab.directive';
import { formatMoneyVi } from '@core/utils/money.util';
import { PR_PAGE_SIZE, PartnerDebtItemDTO, PartnerDebtSummaryDTO, PartnerReceiptItemDTO, PartnerReceivableLineDTO } from '../partner-receipt.model';
import { PartnerReceiptService } from '../partner-receipt.service';
import { canReceive, canReverse, formatDate, kindKey, sameHotelTurn, statusKey } from '../partner-receipt.util';
import { PartnerReceiptCreateFormComponent } from '../create/partner-receipt-create-form.component';
import { PartnerReceiptReverseDialogComponent } from '../reverse/partner-receipt-reverse-dialog.component';
import { PartnerReceiptDetailComponent } from '../detail/partner-receipt-detail.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

export interface PartnerDebtData {
  dto: PartnerDebtItemDTO;
  partnerId: number;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
}

interface PageState<T> {
  rows: T[];
  total: number;
  pageIndex: number;
  state: 'idle' | 'loading' | 'ready' | 'error';
}

@Component({
  selector: 'app-partner-receipt-debt',
  templateUrl: './partner-receipt-debt.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, GTabsComponent, GTabDirective],
  providers: [PartnerReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PartnerReceiptDebtComponent extends BaseDialogModuleComponent<PartnerDebtItemDTO, never, PartnerReceiptService> implements OnInit, OnDestroy {
  override moduleName = 'PartnerReceipt';
  override modulePrefix = 'partner-receipt';

  readonly pageSize = PR_PAGE_SIZE;
  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  summary: PartnerDebtSummaryDTO | null = null;
  tabs: GTabDef[] = [];
  tabIndex = 0;
  onlyOutstanding = true;
  receivables: PageState<PartnerReceivableLineDTO> = { rows: [], total: 0, pageIndex: 1, state: 'idle' };
  receipts: PageState<PartnerReceiptItemDTO> = { rows: [], total: 0, pageIndex: 1, state: 'idle' };

  private readonly subscriptions: Subscription[] = [];
  private destroyed = false;

  /** Giữ dòng đối tác được chọn; hộp chỉ đọc (form rỗng). */
  constructor(
    dialogRef: MatDialogRef<PartnerReceiptDebtComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: PartnerDebtData,
    injector: Injector,
  ) {
    super(injector, PartnerReceiptService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Dựng hai tab rồi nạp KPI và tab đầu. */
  ngOnInit(): void {
    this.tabs = [
      { id: 'receivables', label: this.translate.instant('partner-receipt.tab.receivables') },
      { id: 'receipts', label: this.translate.instant('partner-receipt.tab.receipts') },
    ];
    this.refresh();
  }

  /** Huỷ các lượt nạp đang chờ. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.subscriptions.forEach((s) => s.unsubscribe());
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề «Công nợ đối tác · [Mã] [Tên]». */
  get titleText(): string {
    const p = this.summary ?? this.data.dto;
    return this.translate.instant('partner-receipt.debtBox.title', { code: p?.code ?? '', name: p?.name ?? '' });
  }

  /** Nút «Thu công nợ» bấm được (R-08-11-41). */
  get receiveEnabled(): boolean { return canReceive(this.summary); }

  /** Nút đầu hộp: Tải lại (icon) · Thu công nợ (chính; khoá + tooltip) · Lịch sử của khung. */
  get headerActions(): DialogHeaderAction[] {
    const enabled = this.receiveEnabled;
    const tip = enabled ? '' : this.translate.instant(this.summary?.isDefault ? 'partner-receipt.lock.default' : 'partner-receipt.lock.noDebt');
    return [
      { icon: 'refresh', label: '', tooltip: this.translate.instant('partner-receipt.refresh'), out: true, click: () => this.refresh(), readSafe: true, loading: this.loadState === 'loading' },
      { icon: 'add_card', label: this.translate.instant('partner-receipt.receive'), out: true, primary: true, role: this.data.roleKey.Create, click: () => this.openCreate(), disabled: !enabled, tooltip: tip },
      ...this.dialogHeaderActions,
    ] as DialogHeaderAction[];
  }

  /** Số tiền VND nguyên. */
  money(value: number | null | undefined): string { return formatMoneyVi(value ?? 0, { maxDecimals: 0 }); }

  /** Ngày dd/MM/yyyy. */
  date(value: string | null | undefined): string { return formatDate(value); }

  /** Nhãn loại phiếu. */
  kindText(row: PartnerReceiptItemDTO): string { return this.translate.instant(`partner-receipt.kindValue.${kindKey(row.kind)}`); }

  /** Nhãn trạng thái phiếu (trống ở phiếu đảo — UI-08-11-6). */
  statusText(row: PartnerReceiptItemDTO): string {
    const key = statusKey(row);
    return key ? this.translate.instant(`partner-receipt.receiptStatus.${key}`) : '';
  }

  /** Nút «Đảo phiếu» trên dòng (R-08-11-36). */
  reversible(row: PartnerReceiptItemDTO): boolean { return canReverse(row) && this.hasRole(this.data.roleKey.Reverse); }

  /** Nạp lại KPI và tab đang mở (nút Tải lại, sau mỗi lệnh ghi). */
  refresh(): void {
    this.loadSummary();
    this.receivables = { ...this.receivables, state: 'idle' };
    this.receipts = { ...this.receipts, state: 'idle' };
    this.loadTab(this.tabIndex);
  }

  /** Đổi tab: nạp lười tab mới lần đầu. */
  selectTab(index: number): void {
    this.tabIndex = index;
    this.loadTab(index);
  }

  /** Chip «Còn nợ · Tất cả» (UI-08-11-5). */
  setOnlyOutstanding(value: boolean): void {
    if (this.onlyOutstanding === value) return;
    this.onlyOutstanding = value;
    this.loadReceivables(1);
  }

  /** Phân trang tab «Giao dịch công nợ». */
  onReceivablePage(event: PageEvent): void { this.loadReceivables(event.pageIndex + 1); }

  /** Phân trang tab «Phiếu thu». */
  onReceiptPage(event: PageEvent): void { this.loadReceipts(event.pageIndex + 1); }

  /** Mở M3 «Phiếu thu công nợ» (2xl); ghi xong ⇒ nạp lại KPI và hai tab. */
  openCreate(): void {
    if (!this.receiveEnabled || !this.hasRole(this.data.roleKey.Create)) return;
    this.dialog.open(PartnerReceiptCreateFormComponent, {
      data: { dto: null, partnerId: this.data.partnerId, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.refresh() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-2xl'],
    });
  }

  /** Mở M6 chi tiết phiếu (quyền Detail). */
  openDetail(row: PartnerReceiptItemDTO): void {
    if (!this.hasRole(this.data.roleKey.Detail)) return;
    this.dialog.open(PartnerReceiptDetailComponent, {
      data: { dto: row, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey }, autoFocus: false, panelClass: ['dialog-xl'],
    });
  }

  /** Mở M5 «Đảo phiếu thu?» (lý do bắt buộc). */
  openReverse(row: PartnerReceiptItemDTO, event?: Event): void {
    event?.stopPropagation();
    if (!this.reversible(row)) return;
    this.dialog.open(PartnerReceiptReverseDialogComponent, {
      data: { dto: row, partner: this.summary, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.refresh() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Nạp lười tab lần đầu mở (UI-08-11-4). */
  private loadTab(index: number): void {
    if (index === 0 && this.receivables.state === 'idle') this.loadReceivables(1);
    if (index === 1 && this.receipts.state === 'idle') this.loadReceipts(1);
  }

  /** Nạp đầu hộp + KPI (GetPartnerDebt); bản đọc về chỉ gộp khi còn cùng khách sạn. */
  private loadSummary(): void {
    const turn = this.roleContext.currentDepartment;
    this.loadState = 'loading';
    this.subscriptions.push(this.service.partnerDebt(this.data.partnerId).subscribe({
      next: (res) => {
        if (this.destroyed || !sameHotelTurn(turn, this.roleContext.currentDepartment)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.summary = outcome.ok ? this.responseAdapter.payload<PartnerDebtSummaryDTO>(res) : null;
        this.loadState = this.summary ? 'ready' : 'missing';
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    }));
  }

  /** Nạp một trang tab «Giao dịch công nợ» theo chip Còn nợ / Tất cả. */
  private loadReceivables(pageIndex: number): void {
    const turn = this.roleContext.currentDepartment;
    this.receivables = { ...this.receivables, pageIndex, state: 'loading' };
    this.subscriptions.push(this.service.receivables({ partnerId: this.data.partnerId, onlyOutstanding: this.onlyOutstanding, pageIndex, pageSize: this.pageSize }).subscribe({
      next: (res) => {
        if (this.destroyed || !sameHotelTurn(turn, this.roleContext.currentDepartment)) return;
        const ok = this.responseAdapter.mutation(res).ok;
        this.receivables = { rows: ok ? this.responseAdapter.payload<PartnerReceivableLineDTO[]>(res) ?? [] : [], total: Number((res as any)?.total ?? 0), pageIndex, state: ok ? 'ready' : 'error' };
        this.cdr.markForCheck();
      },
      error: () => { this.receivables = { ...this.receivables, state: 'error' }; this.cdr.markForCheck(); },
    }));
  }

  /** Nạp một trang tab «Phiếu thu» (mới nhất trước). */
  private loadReceipts(pageIndex: number): void {
    const turn = this.roleContext.currentDepartment;
    this.receipts = { ...this.receipts, pageIndex, state: 'loading' };
    this.subscriptions.push(this.service.receipts({ partnerId: this.data.partnerId, pageIndex, pageSize: this.pageSize }).subscribe({
      next: (res) => {
        if (this.destroyed || !sameHotelTurn(turn, this.roleContext.currentDepartment)) return;
        const ok = this.responseAdapter.mutation(res).ok;
        this.receipts = { rows: ok ? this.responseAdapter.payload<PartnerReceiptItemDTO[]>(res) ?? [] : [], total: Number((res as any)?.total ?? 0), pageIndex, state: ok ? 'ready' : 'error' };
        this.cdr.markForCheck();
      },
      error: () => { this.receipts = { ...this.receipts, state: 'error' }; this.cdr.markForCheck(); },
    }));
  }
}
