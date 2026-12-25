// debt/partner-receipt-debt.component.ts — M2 «Hộp công nợ của đối tác» (detail-dialog, dialog-xl, footer chỉ «Đóng»; F-08-11 UI-08-11-4/5/6/11; R-08-11-10…14, 41).
// Đầu hộp: «Công nợ đối tác · [Mã] [Tên]» + Tải lại (icon) · «Lịch sử» (nhật ký HỒ SƠ ĐỐI TÁC) · MỘT nút chính «Thu công nợ» (khoá + tooltip khi Khách lẻ / công nợ 0).
// Thân: một dòng tóm tắt, rồi hai nhóm xếp dọc, mỗi nhóm một bảng phân trang máy chủ (parts/): «Giao dịch công nợ» (còn nợ; công tắc cả khoản đã trả) · «Phiếu thu» (mới nhất trước; bấm dòng mở rộng tại chỗ).
// Nạp lại KHÔNG xoá nội dung cũ (stable-load); bản đọc về chỉ gộp khi còn cùng khách sạn của lượt gọi; đổi khách sạn ⇒ đóng hộp (lessons #25).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { PageEvent } from '@angular/material/paginator';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { OBJECT_HISTORY_OPENER, historyRoleKey, openObjectHistory } from '@ui/base/object-history';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { PartnerDebtItemDTO, PartnerDebtSummaryDTO, PartnerReceiptDetailDTO, PartnerReceiptItemDTO, PartnerReceivableLineDTO } from '../partner-receipt.model';
import { PartnerReceiptService } from '../partner-receipt.service';
import { canReceive, canReverse, originalOfReversal, receiptName, sameHotelTurn } from '../partner-receipt.util';
import { formatMoneyVi } from '@core/utils/money.util';
import { PartnerReceiptCreateFormComponent } from '../create/partner-receipt-create-form.component';
import { PartnerReceiptReverseDialogComponent } from '../reverse/partner-receipt-reverse-dialog.component';
import { PartnerDebtSummaryComponent } from '../parts/partner-debt-summary.component';
import { PartnerReceivableTableComponent } from '../parts/partner-receivable-table.component';
import { PartnerReceiptTableComponent } from '../parts/partner-receipt-table.component';
import type { ContextChange } from '@core/services/role-context.service';
import { downloadBlob, fileNameFromContentDisposition } from '@core/utils/download.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { LoadGate } from '../../../shared/stable-load.util';

export interface PartnerDebtData {
  dto: PartnerDebtItemDTO;
  partnerId: number;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
}

/** Một nhóm bảng phân trang máy chủ. `loaded` = đã có ít nhất một lượt nạp được (từ đó nạp lại thì giữ dòng cũ). */
interface PageState<T> {
  rows: T[];
  total: number;
  pageIndex: number;
  loaded: boolean;
  error: boolean;
}

const emptyPage = <T>(): PageState<T> => ({ rows: [], total: 0, pageIndex: 1, loaded: false, error: false });

@Component({
  selector: 'app-partner-receipt-debt',
  templateUrl: './partner-receipt-debt.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, PartnerDebtSummaryComponent, PartnerReceivableTableComponent, PartnerReceiptTableComponent],
  providers: [PartnerReceiptService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class PartnerReceiptDebtComponent extends BaseDialogModuleComponent<PartnerDebtItemDTO, never, PartnerReceiptService> implements OnInit, OnDestroy {
  override moduleName = 'PartnerReceipt';
  override modulePrefix = 'partner-receipt';

  /** Mỗi nhóm 10 dòng một trang: nhóm sau không bị đẩy quá xa, không cần cuộn lồng. */
  readonly pageSize = 10;
  summary: PartnerDebtSummaryDTO | null = null;
  summaryState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  onlyOutstanding = true;
  receivables: PageState<PartnerReceivableLineDTO> = emptyPage();
  receipts: PageState<PartnerReceiptItemDTO> = emptyPage();
  openedId: number | null = null;
  /** Chi tiết / lỗi theo số phiếu — thay đối tượng mỗi lần đổi để bảng con vẽ lại. */
  details: Record<number, PartnerReceiptDetailDTO> = {};
  detailErrors: Record<number, 'missing' | 'error'> = {};

  readonly summaryGate = new LoadGate(() => this.cdr.markForCheck());
  readonly receivableGate = new LoadGate(() => this.cdr.markForCheck());
  readonly receiptGate = new LoadGate(() => this.cdr.markForCheck());

  private summarySubscription?: Subscription;
  private receivableSubscription?: Subscription;
  private receiptSubscription?: Subscription;
  private readonly detailSubscriptions = new Map<number, Subscription>();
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

  /** Nạp tóm tắt và trang đầu của hai nhóm. */
  ngOnInit(): void {
    this.loadSummary();
    this.loadReceivables(1);
    this.loadReceipts(1);
  }

  /** Huỷ các lượt nạp đang chờ và hẹn giờ khung xương. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.summarySubscription?.unsubscribe();
    this.receivableSubscription?.unsubscribe();
    this.receiptSubscription?.unsubscribe();
    this.dropDetails();
    this.summaryGate.dispose();
    this.receivableGate.dispose();
    this.receiptGate.dispose();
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

  /** Xem được chi tiết phiếu (mở rộng dòng = GetById). */
  get allowDetail(): boolean { return this.hasRole(this.data.roleKey.Detail); }

  /** Được đảo phiếu (cần tóm tắt: hộp đảo lấy ngày hệ thống và tên đối tác từ đó). */
  get allowReverse(): boolean { return !!this.summary && this.hasRole(this.data.roleKey.Reverse); }

  /** Xem được nhật ký hành động: CÙNG quyền cho nút đầu hộp và nút «Lịch sử phiếu» ở dòng mở rộng. */
  get allowHistory(): boolean { return this.hasRole(historyRoleKey(this.roleContext)); }

  /** Nút đầu hộp: Tải lại (icon) · Lịch sử hồ sơ đối tác · Thu công nợ (chính; khoá + tooltip). */
  get headerActions(): DialogHeaderAction[] {
    const enabled = this.receiveEnabled;
    const tip = enabled || !this.summary ? '' : this.translate.instant(this.summary.isDefault ? 'partner-receipt.lock.default' : 'partner-receipt.lock.noDebt');
    return [
      { icon: 'refresh', label: '', tooltip: this.translate.instant('partner-receipt.refresh'), out: true, click: () => this.refresh(), readSafe: true, loading: this.summaryState === 'loading' },
      { icon: 'history', label: this.translate.instant('partner-receipt.debtView.history'), out: true, readSafe: true, role: historyRoleKey(this.roleContext), click: () => this.openPartnerHistory() },
      { icon: 'add_card', label: this.translate.instant('partner-receipt.receive'), out: true, primary: true, role: this.data.roleKey.Create, click: () => this.openCreate(), disabled: !enabled, tooltip: tip },
    ] as DialogHeaderAction[];
  }

  /** Nút «Tải lại»: nạp lại tại trang đang xem, giữ dòng đang mở (nội dung cũ hiện tới khi có bản mới). */
  refresh(): void {
    const opened = this.openedId;
    this.dropDetails(opened);
    this.loadSummary();
    this.loadReceivables(this.receivables.pageIndex);
    this.loadReceipts(this.receipts.pageIndex);
    if (opened !== null && this.allowDetail) this.loadDetail(opened);
  }

  /** Được xuất Excel khoản công nợ. */
  get allowExport(): boolean { return this.hasRole(this.data.roleKey.Export); }

  /** Xuất Excel khoản công nợ của đối tác theo công tắc đang chọn (mọi trang). */
  exportReceivables(): void {
    const search = { partnerId: this.data.partnerId, onlyOutstanding: this.onlyOutstanding };
    this.service.exportRequest({ search }, '/ExportReceivables').subscribe({
      next: (res) => { if (res.body) downloadBlob(res.body, fileNameFromContentDisposition(res.headers.get('content-disposition'), 'CongNoChiTietDoiTac.xlsx')); },
      error: (err: { error?: unknown }) => void this.reportExportError(err),
    });
  }

  /** Báo lỗi xuất Excel kèm lý do của máy chủ (`exportRequest` không qua câu báo chung; thân lỗi là Blob JSON). */
  private async reportExportError(err: { error?: unknown }): Promise<void> {
    let reason = '';
    try {
      const body = err?.error;
      const text = body instanceof Blob ? await body.text() : typeof body === 'string' ? body : '';
      const message: unknown = text ? JSON.parse(text)?.message : '';
      if (typeof message === 'string') reason = message;
    } catch { /* thân không phải JSON ⇒ giữ câu chung */ }
    const title = this.translate.instant('partner-receipt.exportFailed');
    this.gSnack.error({ title: reason ? `${title}: ${reason}` : title });
  }

  /** Công tắc «Cả khoản đã trả» (UI-08-11-5). */
  setOnlyOutstanding(value: boolean): void {
    if (this.onlyOutstanding === value) return;
    this.onlyOutstanding = value;
    this.loadReceivables(1);
  }

  /** Phân trang nhóm «Giao dịch công nợ». */
  onReceivablePage(event: PageEvent): void { this.loadReceivables(event.pageIndex + 1); }

  /** Phân trang nhóm «Phiếu thu» (đóng dòng đang mở). */
  onReceiptPage(event: PageEvent): void {
    this.openedId = null;
    this.loadReceipts(event.pageIndex + 1);
  }

  /** «Thử lại» của nhóm «Giao dịch công nợ». */
  retryReceivables(): void { this.loadReceivables(this.receivables.pageIndex); }

  /** «Thử lại» của nhóm «Phiếu thu». */
  retryReceipts(): void { this.loadReceipts(this.receipts.pageIndex); }

  /** Mở / đóng dòng phiếu; mở lần đầu thì nạp chi tiết (quyền Detail). */
  toggle(row: PartnerReceiptItemDTO): void {
    if (!this.allowDetail) return;
    this.openedId = this.openedId === row.id ? null : row.id;
    if (this.openedId !== null && !this.details[row.id]) this.loadDetail(row.id);
  }

  /** «Thử lại» của dòng đang mở. */
  retryDetail(row: PartnerReceiptItemDTO): void { this.loadDetail(row.id); }

  /** Mở M3 «Thu công nợ»; ghi xong ⇒ nạp lại từ trang đầu. */
  openCreate(): void {
    if (!this.receiveEnabled || !this.hasRole(this.data.roleKey.Create)) return;
    this.dialog.open(PartnerReceiptCreateFormComponent, {
      data: { dto: null, partnerId: this.data.partnerId, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.reloadAfterWrite() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-lg'],
    });
  }

  /** Mở M5 «Đảo phiếu thu?» (lý do bắt buộc). */
  openReverse(row: PartnerReceiptItemDTO): void {
    if (!this.allowReverse || !canReverse(row)) return;
    this.dialog.open(PartnerReceiptReverseDialogComponent, {
      data: { dto: row, partner: this.summary, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.reloadAfterWrite() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Nhật ký của HỒ SƠ ĐỐI TÁC (hộp này đứng trên một đối tác, không phải một phiếu). */
  openPartnerHistory(): void {
    this.openHistory('Partner', this.data.partnerId, this.summary?.name ?? this.data.dto?.name);
  }

  /** Nhật ký của một phiếu thu. */
  openReceiptHistory(row: PartnerReceiptItemDTO): void {
    // Tên của dòng ĐẢO là «Đảo phiếu thu ngày …» (không trùng tên phiếu gốc) — cùng chữ với bảng phiếu thu (review R12-C).
    this.openHistory('PartnerReceipt', row.id, receiptName(row, originalOfReversal(row, this.receipts.rows), (key, params) => this.translate.instant(key, params), (v) => formatMoneyVi(v, { maxDecimals: 0 })));
  }

  /** Mở lịch sử của (đối tượng, id) như nút chuẩn của khung: có hộp popup thì mở chồng, không thì đóng hộp rồi sang màn Nhật ký. */
  private openHistory(objectName: string, id: number, label?: string): void {
    const opener = this.injector.get(OBJECT_HISTORY_OPENER, null);
    if (!opener) this.close();
    openObjectHistory(this.router, this.roleContext, objectName, id, opener, label);
  }

  /** Sau lệnh ghi (thu / đảo): số đã đổi ⇒ bỏ chi tiết đã lưu, đóng dòng mở, về trang đầu (phiếu mới đứng trên cùng). */
  private reloadAfterWrite(): void {
    this.openedId = null;
    this.dropDetails();
    this.loadSummary();
    this.loadReceivables(1);
    this.loadReceipts(1);
  }

  /** Huỷ lượt nạp chi tiết và bỏ bản đã lưu (giữ lại `keep` để dòng đang mở không chớp). */
  private dropDetails(keep: number | null = null): void {
    this.detailSubscriptions.forEach((s) => s.unsubscribe());
    this.detailSubscriptions.clear();
    this.details = keep !== null && this.details[keep] ? { [keep]: this.details[keep] } : {};
    this.detailErrors = {};
  }

  /** Nạp đầu hộp (GetPartnerDebt); đang có bản cũ thì giữ nguyên cho tới khi có bản mới. */
  private loadSummary(): void {
    const turn = this.roleContext.currentDepartment;
    this.summaryState = 'loading';
    if (!this.summary) this.summaryGate.start();
    this.summarySubscription?.unsubscribe();
    this.summarySubscription = this.service.partnerDebt(this.data.partnerId).subscribe({
      next: (res) => {
        if (this.destroyed || !sameHotelTurn(turn, this.roleContext.currentDepartment)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.summary = outcome.ok ? this.responseAdapter.payload<PartnerDebtSummaryDTO>(res) : null;
        this.summaryState = this.summary ? 'ready' : 'missing';
        this.summaryGate.stop();
        this.cdr.markForCheck();
      },
      error: () => { this.summaryState = 'error'; this.summaryGate.stop(); this.cdr.markForCheck(); },
    });
  }

  /** Nạp một trang «Giao dịch công nợ» theo công tắc Còn nợ / cả khoản đã trả. */
  private loadReceivables(pageIndex: number): void {
    const turn = this.roleContext.currentDepartment;
    this.receivables = { ...this.receivables, error: false };
    if (!this.receivables.loaded) this.receivableGate.start();
    this.receivableSubscription?.unsubscribe();
    this.receivableSubscription = this.service.receivables({ partnerId: this.data.partnerId, onlyOutstanding: this.onlyOutstanding, pageIndex, pageSize: this.pageSize }).subscribe({
      next: (res) => {
        if (this.destroyed || !sameHotelTurn(turn, this.roleContext.currentDepartment)) return;
        const ok = this.responseAdapter.mutation(res).ok;
        const rows = ok ? this.responseAdapter.payload<PartnerReceivableLineDTO[]>(res) ?? [] : [];
        const total = Number((res as any)?.total ?? 0);
        if (ok && rows.length === 0 && total > 0 && pageIndex > 1) { this.loadReceivables(1); return; }   // trang đang xem không còn (đã thu hết) ⇒ về đầu
        this.receivables = { rows, total, pageIndex, loaded: ok, error: !ok };
        this.receivableGate.stop();
        this.cdr.markForCheck();
      },
      error: () => { this.receivables = { ...this.receivables, pageIndex, error: true }; this.receivableGate.stop(); this.cdr.markForCheck(); },
    });
  }

  /** Nạp một trang «Phiếu thu» (mới nhất trước). */
  private loadReceipts(pageIndex: number): void {
    const turn = this.roleContext.currentDepartment;
    this.receipts = { ...this.receipts, error: false };
    if (!this.receipts.loaded) this.receiptGate.start();
    this.receiptSubscription?.unsubscribe();
    this.receiptSubscription = this.service.receipts({ partnerId: this.data.partnerId, pageIndex, pageSize: this.pageSize }).subscribe({
      next: (res) => {
        if (this.destroyed || !sameHotelTurn(turn, this.roleContext.currentDepartment)) return;
        const ok = this.responseAdapter.mutation(res).ok;
        this.receipts = { rows: ok ? this.responseAdapter.payload<PartnerReceiptItemDTO[]>(res) ?? [] : [], total: Number((res as any)?.total ?? 0), pageIndex, loaded: ok, error: !ok };
        this.receiptGate.stop();
        this.cdr.markForCheck();
      },
      error: () => { this.receipts = { ...this.receipts, pageIndex, error: true }; this.receiptGate.stop(); this.cdr.markForCheck(); },
    });
  }

  /** Nạp chi tiết một phiếu (GetById) cho dòng mở rộng. */
  private loadDetail(id: number): void {
    const turn = this.roleContext.currentDepartment;
    const { [id]: _cleared, ...errors } = this.detailErrors;
    this.detailErrors = errors;
    this.detailSubscriptions.get(id)?.unsubscribe();
    this.detailSubscriptions.set(id, this.service.receipt(id).subscribe({
      next: (res) => {
        if (this.destroyed || !sameHotelTurn(turn, this.roleContext.currentDepartment)) return;
        const detail = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<PartnerReceiptDetailDTO>(res) : null;
        if (detail) this.details = { ...this.details, [id]: detail };
        else this.detailErrors = { ...this.detailErrors, [id]: 'missing' };
        this.cdr.markForCheck();
      },
      error: () => { this.detailErrors = { ...this.detailErrors, [id]: 'error' }; this.cdr.markForCheck(); },
    }));
  }
}
