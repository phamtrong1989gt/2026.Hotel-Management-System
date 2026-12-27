// form/e-invoice-form.component.ts — MÀN CHI TIẾT một hoá đơn cho MỌI trạng thái (decisions #38; hình thức theo bản mẫu đã chốt): Người mua (NĐ 254/2026) → Hoá đơn → «Tuỳ chọn khác»
// → Dòng hoá đơn (gom tiền phòng #37 · điều chỉnh tay #39 · tổng · bảng thuế chỉ xem) → Bill nguồn. Nháp sửa được (người có quyền lập); từ Đã ký trở đi chỉ đọc (#40), nút đổi theo trạng thái.
// Tạo mới: dựng thử (PrepareDraft) từ bill vừa chọn rồi CreateDraft; sửa: nạp GetById rồi EditDraft (ExpectedStamp). Máy chủ kiểm lại mọi luật (khoá khi đã sửa tay, tổng khớp bill, người mua).
// Nháp điều chỉnh sửa ở hộp riêng (M10); ở đây chỉ xem.

import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit, effect, viewChild } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { createDialogSaveFlow } from '@ui/dialogs/dialog-save-flow/dialog-save-flow.factory';
import type { InvalidFocusHook } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { cellDate } from '@ui/base/base-main-module.component';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { EInvoiceService } from '../e-invoice.service';
import {
  BUYER_SOURCE, CreateEInvoiceDraftCommand, EINVOICE_STATUS, EditEInvoiceDraftCommand, EInvoiceBillDTO, EInvoiceBillInput, EInvoiceBuyerOptionDTO, EInvoiceDetailDTO, EInvoiceFormData,
  EInvoiceFormResult, EInvoiceLineDTO, EInvoiceLineInput, EInvoiceListItemDTO, EInvoiceReasonMode, EInvoiceSignMode, EInvoiceTaxSummaryDTO, EInvoiceWriteResultDTO, RELATION_TYPE,
} from '../e-invoice.model';
import { EInvoiceDraftFormBase } from '../e-invoice.draft-form.base';
import type { EInvoiceSaveEnvelope } from '../e-invoice.dialog.base';
import { newEInvoiceIntent, sendEInvoiceCommand, sendFailureKey } from '../e-invoice.command';
import {
  adjustedLineInputs, billKey, distinctBills, dmy, issuedActions, lineTotals, mustStop, negativeLineCount, reconcileDoneKey, retryExhaustedNote, sameLines, signActions, summarizeTax, toBillInput, totalMismatch,
} from '../e-invoice.util';
import { EINVOICE_STATUS_PILL } from '../parts/e-invoice-pills';
import { EInvoiceIssuesComponent } from '../parts/e-invoice-issues.component';
import { EInvoiceLinesTableComponent } from '../parts/e-invoice-lines-table.component';
import { EInvoiceLinesEditComponent } from '../parts/e-invoice-lines-edit.component';
import { EInvoiceTotalsComponent } from '../parts/e-invoice-totals.component';
import { EInvoiceTaxTableComponent } from '../parts/e-invoice-tax-table.component';
import { EInvoiceOverLimitBoxComponent, type OverLimitChoice, type OverLimitData } from '../parts/e-invoice-over-limit-box.component';
import { EInvoiceBillPickComponent } from '../bill-pick/e-invoice-bill-pick.component';
import { EInvoiceSignConfirmComponent } from '../sign-confirm/e-invoice-sign-confirm.component';
import { EInvoiceReasonComponent } from '../reason/e-invoice-reason.component';
import { EInvoiceDetailComponent } from '../detail/e-invoice-detail.component';
import { ReservationCodeComponent } from '../../../shared/reservation-code.component';

/** Ô nằm trong nhóm «Tuỳ chọn khác» (nhóm tự mở khi lõi nhảy tới ô lỗi trong đó). */
const MORE_FIELDS = ['hasTaxAuthorityCode', 'linesMerged'];
const NO_LINES: readonly EInvoiceLineDTO[] = [];

@Component({
  selector: 'app-e-invoice-form',
  standalone: true,
  imports: [SharedModule, ReservationCodeComponent, CtSelectForApiComponent, GErrorStateComponent, GSkeletonComponent, EInvoiceIssuesComponent, EInvoiceLinesTableComponent, EInvoiceLinesEditComponent,
    EInvoiceTotalsComponent, EInvoiceTaxTableComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-form.component.html',
  styleUrl: './e-invoice-form.component.scss',
})
export class EInvoiceFormComponent extends EInvoiceDraftFormBase<EInvoiceFormData> implements OnInit {
  detail: EInvoiceDetailDTO | null = null;
  loadFailed = false;
  /** Bill hiện tại của hoá đơn đang lập / sửa. */
  bills: EInvoiceBillDTO[] = [];
  /** Dòng đã sửa tay chưa lưu; null = theo bản lưu / bản dựng từ bill. */
  manualLines: EInvoiceLineDTO[] | null = null;
  editing = false;
  editStart: readonly EInvoiceLineDTO[] = [];
  /** Đã bấm «Bỏ điều chỉnh» trên hoá đơn đang lưu trạng thái điều chỉnh. */
  reverted = false;
  /** Đã đổi bill / gộp dòng / gom tiền phòng (dòng dựng lại từ bill). */
  structureChanged = false;
  /** Người dùng chọn tách nhiều nháp khi vượt trần. */
  split = false;
  billColumns: readonly SimpleTableColumn<EInvoiceBillDTO>[] = [];

  private overLimitOpen = false;
  /** Có thay đổi đã ghi ở máy chủ (đối soát, kiểm tra) ⇒ đóng hộp thì danh sách nạp lại. */
  private changed = false;
  private reconcileIntent: RequestIntent | null = null;
  private addedOnOpen = false;

  private readonly editor = viewChild(EInvoiceLinesEditComponent);
  private readonly lookupSelect = viewChild<CtSelectForApiComponent>('lookupSelect');

  /** Luồng lưu của nút «Lưu nháp» ở đầu hộp (lõi: toast · lỗi theo ô · nhảy tới ô lỗi đầu). */
  readonly saveFlow = createDialogSaveFlow(() => ({ form: this.form, data: this.data, saveApi: this.saveApi, close: this.closeAfterSave, beforeFocusInvalid: this.beforeFocusInvalid }));

  /** Nối ô tìm đối tác / khách của lõi với luồng gõ chữ khi ô có mặt. */
  constructor(dialogRef: MatDialogRef<EInvoiceFormComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: EInvoiceFormData; roleKey: any }, injector: Injector) {
    super(injector, dialogRef, data.dto.id ? `edit:${data.dto.id}` : 'create');
    // Chữ gõ ở ô tìm đối tác / khách nằm trong ô của lõi (`searchKey`) — ô vắng mặt khi người tiêu dùng / chỉ đọc nên nối theo tín hiệu.
    effect((onCleanup) => {
      const select = this.lookupSelect();
      if (!select) return;
      const sub = select.searchKey.valueChanges.subscribe((v) => this.onLookupTyped(String(v ?? '')));
      onCleanup(() => sub.unsubscribe());
    });
  }

  /** Mở màn: dựng bộ ô, khoá theo kiểu người mua, nối công tắc gom / gộp dòng rồi nạp hoá đơn (sửa) hoặc dựng thử (lập mới). */
  ngOnInit(): void {
    this.initOptions();
    this.applyKind();
    this.billColumns = this.buildBillColumns();
    this.form.get('linesMerged')!.valueChanges.subscribe(() => void this.onStructureChanged());
    this.form.get('roomNightsGrouped')!.valueChanges.subscribe(() => void this.onStructureChanged());
    if (this.data.dto.id) void this.load();
    else void this.startNew();
  }

  // ── Trạng thái hiển thị ────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Trạng thái hoá đơn đang xem; chưa nạp thì coi là Nháp. */
  get status(): number { return this.detail?.status ?? EINVOICE_STATUS.Draft; }
  /** Bộ mã quyền của màn (RoleAction → hash). */
  get roles(): Record<string, string | number> { return this.data.roleKey ?? {}; }
  /** Người chỉ xem (không có quyền lập) — không thấy nút sửa (#40). */
  get viewer(): boolean { return !this.hasRole(this.roles['CreateDraft']); }
  /** Hoá đơn là nháp điều chỉnh: màn này chỉ xem, sửa ở hộp riêng. */
  private get isAdjustment(): boolean { return this.detail?.relationType === RELATION_TYPE.Adjustment; }
  /** Chỉ đọc khi người xem không có quyền lập, khi đã ký trở đi (#40) hoặc là nháp điều chỉnh. */
  get readOnly(): boolean { return this.viewer || this.status !== EINVOICE_STATUS.Draft || this.isAdjustment; }
  /** Móc của lớp nền: khoá mọi ô khi chỉ đọc. */
  protected override get readOnlyForm(): boolean { return this.readOnly; }
  /** Từ Đã ký trở đi: nói rõ vì sao nút sửa mờ. */
  get showSignedNote(): boolean { return !this.viewer && !!this.detail && this.status !== EINVOICE_STATUS.Draft; }
  /** Nhãn trạng thái ở tiêu đề (màu + biểu tượng). */
  get pill() { return EINVOICE_STATUS_PILL[this.status as keyof typeof EINVOICE_STATUS_PILL]; }
  /** Giai đoạn vẽ: đang nạp, lỗi nạp, hoặc sẵn sàng. */
  get phase(): 'loading' | 'error' | 'ready' {
    if (this.data.dto.id) return this.detail ? 'ready' : this.loadFailed ? 'error' : 'loading';
    return this.loading && !this.preview ? 'loading' : 'ready';
  }
  /** Được hiện nút Lưu: đã sẵn sàng và không chỉ đọc. */
  get canEdit(): boolean { return this.phase === 'ready' && !this.readOnly; }
  /** Mã quyền «Lập hoá đơn» gắn vào nút Lưu ở đầu hộp. */
  get createRole(): string { return String(this.roles['CreateDraft'] ?? ''); }
  /** Tiêu đề hộp theo ca: lập mới, số hoá đơn đang sửa / xem. */
  get title(): string {
    const d = this.detail;
    if (!d) return this.data.dto.id ? '…' : this.translate.instant('e-invoice.detail.newTitle');
    return d.invoiceNumber ? this.translate.instant('e-invoice.detail.title', { no: d.invoiceNumber }) : d.displayNumber;
  }
  /** Nháp lập trước khi có trường «Người mua là» — kiểu đang hiện là suy ra, người dùng xác nhận lại. */
  get legacyKind(): boolean { return !!this.detail && !this.readOnly && (this.detail.buyer?.kind === null || this.detail.buyer?.kind === undefined); }
  /** Dữ liệu cá nhân người mua đã bị che (EV-24). */
  get masked(): boolean { return !!this.detail?.buyerPersonalDataCleared; }
  /** Hoá đơn thay thế (quan hệ Thay thế). */
  get replacement(): boolean { return this.detail?.relationType === RELATION_TYPE.Replacement; }
  /** Giống isAdjustment, dùng ở mẫu HTML. */
  get adjustment(): boolean { return this.isAdjustment; }

  // ── Dòng ───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Hoá đơn đang lưu ở trạng thái đã sửa tay và chưa bấm «Bỏ điều chỉnh». */
  get storedAdjusted(): boolean { return !!this.detail?.linesAdjusted && !this.reverted; }
  /** Dòng đang là dòng sửa tay (đã lưu hoặc đang sửa dở). */
  get adjusted(): boolean { return !!this.manualLines || this.storedAdjusted; }
  /** Đang / đã điều chỉnh tay ⇒ khoá việc dựng lại dòng (gom, gộp, thêm / bỏ bill) để không mất phần đã sửa (#39). */
  get locked(): boolean { return this.editing || this.adjusted; }
  /** Dòng «theo bill»: bản đã lưu khi chưa đổi gì, không thì bản dựng thử. */
  private get baseLines(): readonly EInvoiceLineDTO[] { return this.detail && !this.structureChanged ? this.detail.items : this.preview?.lines ?? NO_LINES; }
  /** Dòng hiển thị: dòng sửa tay nếu có, không thì dòng dựng từ bill / bản lưu. */
  get lines(): readonly EInvoiceLineDTO[] { return this.manualLines ?? this.baseLines; }
  /** Tổng trước thuế, thuế và gồm thuế của dòng đang hiển thị. */
  get totals(): { before: number; tax: number; total: number } { return lineTotals(this.lines); }
  /** Số dòng âm (để báo cho người dùng biết). */
  get negativeLines(): number { return negativeLineCount(this.lines); }
  /** Số tiền bằng chữ: chỉ hiện khi tổng khớp lần dựng thử của máy chủ. */
  get words(): string { const t = this.totals.total; return this.preview && t === this.preview.totalAmount ? this.preview.amountInWords : ''; }
  /** Bảng thuế chỉ xem tính từ dòng đang hiển thị. */
  get taxSummaries(): readonly EInvoiceTaxSummaryDTO[] { return summarizeTax(this.lines); }
  /** Tổng tiền của giao dịch nguồn (mốc đối chiếu khi sửa tay). */
  private get sourceTotal(): number | null {
    if (this.detail && !this.structureChanged) return this.detail.sourceTotalAmount ?? this.detail.totalAmount;
    return this.preview?.totalAmount ?? null;
  }
  /** Tổng dòng sửa tay lệch tổng giao dịch nguồn (ba số viết kiểu Việt) hoặc không lệch. */
  get mismatch(): { total: string; source: string; diff: string } | null { return this.adjusted || this.editing ? totalMismatch(this.totals.total, this.sourceTotal) : null; }

  /** Đã đổi bill / gộp / gom so với bản đang lưu. */
  private get structureDiffers(): boolean {
    const d = this.detail;
    if (!d) return false;
    const v = this.form.getRawValue();
    const before = new Set(d.bills.map(billKey));
    return !!v.linesMerged !== !!d.linesMerged || !!v.roomNightsGrouped !== !!d.roomNightsGrouped || before.size !== this.bills.length || this.bills.some((b) => !before.has(billKey(b)));
  }
  /** Đã bỏ điều chỉnh rồi đổi bill / gom: phải lưu trước khi điều chỉnh tiếp (máy chủ còn giữ cờ đã điều chỉnh). */
  get adjustBlocked(): boolean { return !!this.detail?.linesAdjusted && this.reverted && this.structureDiffers; }

  /** Nhận dòng từ bảng sửa tay và đánh dấu form đã sửa. */
  onLines(lines: EInvoiceLineDTO[]): void {
    this.manualLines = lines;
    this.form.markAsDirty();
  }

  /** Bật chế độ điều chỉnh tay (khoá gom / gộp dòng); không làm gì khi chỉ đọc hoặc phải lưu trước. */
  startEdit(): void {
    if (this.readOnly || this.adjustBlocked || !this.lines.length) return;
    this.editStart = [...this.lines];
    this.editing = true;
    this.applyLocks();
  }

  /** «Xong»: còn ô lỗi thì ở lại; sửa rồi trả về như cũ thì coi như chưa điều chỉnh. */
  finishEdit(): boolean {
    if (this.editor() && !this.editor()!.validate()) return false;
    if (this.manualLines && sameLines(this.manualLines, this.baseLines)) this.manualLines = null;
    this.editing = false;
    this.applyLocks();
    return true;
  }

  /** «Bỏ điều chỉnh»: dựng lại dòng từ bill. */
  resetEdit(): void {
    this.manualLines = null;
    this.editing = false;
    this.form.markAsDirty();
    if (this.detail?.linesAdjusted && !this.reverted) {
      this.reverted = true;
      void this.rebuildLines();
    }
    this.applyLocks();
  }

  /** Khoá công tắc gộp dòng / gom tiền phòng khi dòng đang điều chỉnh tay. */
  private applyLocks(): void {
    if (this.readOnly) return;
    for (const name of ['linesMerged', 'roomNightsGrouped']) {
      const control = this.form.get(name)!;
      if (this.locked) control.disable({ emitEvent: false });
      else control.enable({ emitEvent: false });
    }
    this.cdr.markForCheck();
  }

  // ── Nạp / dựng thử ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Lập mới: lấy bill đã chọn, dựng thử lần đầu rồi điền người mua gợi ý và hình thức thanh toán. */
  private async startNew(): Promise<void> {
    this.bills = [...(this.data.dto.bills ?? [])];
    this.form.patchValue({ invoiceDate: dmy(this.data.dto.context?.systemDate) }, { emitEvent: false });
    this.loadGate.start();
    const preview = await this.refreshPreview(this.billInputs, null);
    this.loadGate.stop();
    if (this.destroyed) return;
    if (preview) {
      this.applyBuyer(preview.buyer);
      if (preview.paymentMethod != null) this.form.patchValue({ paymentMethod: preview.paymentMethod }, { emitEvent: false });
    }
    this.refreshLookupParams();
    this.cdr.markForCheck();
    if (preview?.overLimit) void this.openOverLimit();
  }

  /** Nạp chi tiết hoá đơn (GetById) và áp bill chọn sẵn từ «Thêm bill»; hỏng thì hiện câu lỗi. */
  async load(): Promise<void> {
    const id = this.data.dto.id;
    if (!id) return;
    const turn = this.roleContext.currentDepartment;
    this.loadFailed = false;
    this.loadGate.start();
    try {
      const res = await firstValueFrom(this.service.detail(id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.loadFailed = true; this.errorText = res?.message || this.translate.instant('e-invoice.loadError'); return; }
      this.applyDetail(res.data);
      // Bill chọn sẵn từ dòng danh sách («Thêm bill») — chỉ áp một lần, chưa lưu.
      const extra = this.data.dto.addBills;
      if (extra?.length && !this.addedOnOpen && !this.readOnly && !this.locked) {
        this.addedOnOpen = true;
        this.bills = distinctBills([...this.bills, ...extra]);
        await this.onStructureChanged();
      }
    } catch {
      this.loadFailed = true;
      this.errorText = this.translate.instant('e-invoice.loadError');
    } finally {
      this.loadGate.stop();
      this.cdr.markForCheck();
    }
  }

  /** Đổ chi tiết đã nạp vào form, khoá các ô theo trạng thái và đặt lại mọi cờ chỉnh sửa. */
  private applyDetail(d: EInvoiceDetailDTO): void {
    this.detail = d;
    this.bills = [...d.bills];
    this.manualLines = null;
    this.editing = false;
    this.reverted = false;
    this.structureChanged = false;
    this.split = false;
    this.preview = {
      lines: d.items, taxSummaries: d.taxSummaries, bills: d.bills, totalAmountBeforeTax: d.totalAmountBeforeTax, totalTaxAmount: d.totalTaxAmount, totalAmount: d.totalAmount,
      amountInWords: d.amountInWords, orderCount: new Set(d.bills.map((b) => b.reservationId)).size, overLimit: false, groupCount: 1, issues: d.warnings ?? [], roomNightsGrouped: !!d.roomNightsGrouped,
    };
    this.applyBuyer(d.buyer);
    this.form.patchValue({
      invoiceType: d.invoiceType, hasTaxAuthorityCode: d.hasTaxAuthorityCode, paymentMethod: d.paymentMethod, linesMerged: d.linesMerged, roomNightsGrouped: !!d.roomNightsGrouped,
      invoiceDate: dmy(d.invoiceDate), seriesSymbol: d.seriesSymbol ?? '',
    }, { emitEvent: false });
    this.errorText = '';
    this.serverIssues = [];
    this.form.markAsPristine();
    this.form.markAsUntouched();
    if (this.readOnly) {
      this.form.disable({ emitEvent: false });
      // Dựng lại bộ ô SAU khi khoá: bộ ô giữ trạng thái khoá của control.
      this.initOptions();
    }
    this.applyLocks();
  }

  /** Đổi bill / gộp dòng / gom tiền phòng ⇒ dựng lại dòng từ bill. */
  private async onStructureChanged(): Promise<void> {
    this.split = false;
    this.serverIssues = [];
    this.form.markAsDirty();
    this.refreshLookupParams();
    await this.rebuildLines();
  }

  /** Dựng thử lại dòng từ bill hiện tại; vượt trần khi lập mới thì mở hộp chọn cách xử lý. */
  private async rebuildLines(): Promise<void> {
    const preview = await this.refreshPreview(this.billInputs, this.data.dto.id);
    if (preview) this.structureChanged = true;
    this.cdr.markForCheck();
    if (preview?.overLimit && !this.data.dto.id) void this.openOverLimit();
  }

  /** Bill hiện tại ở dạng gửi lên máy chủ. */
  get billInputs(): EInvoiceBillInput[] { return this.bills.map(toBillInput); }
  /** Mã đơn của các bill (khách gán phòng-đơn đứng trước khi tìm khách). */
  get reservationIds(): number[] { return [...new Set(this.bills.map((b) => b.reservationId))]; }

  // ── Vượt trần (R-09-01-10) ────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Lập mới mà dựng thử báo vượt trần dòng / đơn. */
  get overLimit(): boolean { return !this.data.dto.id && !!this.preview?.overLimit; }

  /** Hộp ba nút: «Bật gộp dòng» ⇒ dựng thử lại · «Tách» ⇒ lập nhiều nháp · «Huỷ» ⇒ đóng màn. */
  async openOverLimit(): Promise<void> {
    const p = this.preview;
    if (this.overLimitOpen || !p || this.destroyed) return;
    this.overLimitOpen = true;
    const ctx = this.data.dto.context;
    const data: OverLimitData = {
      lines: p.lines.length, orders: p.orderCount, groups: p.groupCount, maxLines: ctx?.maxLinesPerInvoice ?? null, maxOrders: ctx?.maxOrdersPerInvoice ?? null, canMerge: !this.form.get('linesMerged')?.value && !this.locked,
    };
    const ref = this.dialog.open(EInvoiceOverLimitBoxComponent, { data, autoFocus: false, disableClose: true, panelClass: ['dialog-lg'] });
    const choice = (await firstValueFrom(ref.afterClosed())) as OverLimitChoice | undefined;
    this.overLimitOpen = false;
    if (this.destroyed) return;
    if (choice === 'merge') this.form.get('linesMerged')!.setValue(true);
    else if (choice === 'split') { this.split = true; this.cdr.markForCheck(); }
    else this.closeNow();
  }

  // ── Bill nguồn ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Dựng cột bảng bill nguồn (thêm cột bỏ bill khi còn sửa được). */
  private buildBillColumns(): SimpleTableColumn<EInvoiceBillDTO>[] {
    const columns: SimpleTableColumn<EInvoiceBillDTO>[] = [
      { key: 'bookingReference', label: 'e-invoice.bookingReference', width: '10rem', mono: true },
      { key: 'partnerName', label: 'e-invoice.pick.guest', ellipsis: true },
      { key: 'completedDate', label: 'e-invoice.pick.completedDate', width: '9rem', cell: cellDate() },
      { key: 'folioName', label: 'e-invoice.pick.room', width: '8rem' },
      { key: 'page', label: 'e-invoice.page', width: '4rem', type: 'number', decimals: 0 },
      { key: 'revenueTotal', label: 'e-invoice.pick.money', width: '8rem', type: 'number', decimals: 0 },
    ];
    if (!this.viewer) columns.push({ key: 'remove', label: 'e-invoice.actions', width: '3.5rem', align: 'center', hideLabel: true });
    return columns;
  }

  readonly trackBill = (_index: number, bill: EInvoiceBillDTO): string => billKey(bill);

  /** Mở hộp chọn bill để thêm vào hoá đơn đang lập / sửa rồi dựng lại dòng. */
  async addBill(): Promise<void> {
    if (this.readOnly || this.locked) return;
    const ref = this.dialog.open(EInvoiceBillPickComponent, {
      data: {
        dto: { context: this.data.dto.context ?? null, addTo: this.detail ? { id: this.detail.id, displayNumber: this.detail.displayNumber } : null, exclude: this.bills.map(billKey) },
        roleKey: this.data.roleKey, moduleName: this.moduleName, modulePrefix: this.modulePrefix,
      },
      panelClass: ['dialog-2xl', 'pms-dialog-tall'], autoFocus: false, disableClose: true,
    });
    const added = (await firstValueFrom(ref.afterClosed())) as EInvoiceBillDTO[] | undefined;
    if (this.destroyed || !added?.length) return;
    this.bills = distinctBills([...this.bills, ...added]);
    await this.onStructureChanged();
  }

  /** Bỏ một bill khỏi hoá đơn (còn ít nhất một bill, có hỏi xác nhận) rồi dựng lại dòng. */
  async removeBill(bill: EInvoiceBillDTO): Promise<void> {
    if (this.readOnly || this.locked) return;
    if (this.bills.length <= 1) { this.gSnack.warn({ title: this.translate.instant('e-invoice.lastBill') }); return; }
    const ok = await this.askConfirm({
      title: this.translate.instant('e-invoice.removeBillConfirm.title'),
      message: this.translate.instant('e-invoice.removeBillConfirm.message', { ref: bill.bookingReference, folio: bill.folioName, n: bill.revenueCount }),
      icon: 'remove_circle_outline', variant: 'danger', okLabel: this.translate.instant('e-invoice.removeBill'), cancelLabel: this.translate.instant('e-invoice.cancel'),
    });
    if (!ok || this.destroyed) return;
    this.bills = this.bills.filter((b) => billKey(b) !== billKey(bill));
    await this.onStructureChanged();
  }

  // ── Người mua ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Được bấm «Lấy từ khách»: đã chọn khách, là cá nhân, có quyền lập. */
  get canLoadIdCard(): boolean { return !this.readOnly && this.sourceType === BUYER_SOURCE.Customer && this.isPerson && !!this.form.get('buyerSourceId')!.value; }

  /** Nhận mục đối tác / khách vừa chọn ở ô tìm và điền người mua. */
  onPicked(value: unknown): void {
    const empty = value === null || value === undefined || value === '';
    const item = empty ? null : (this.lookupSelect()?.displayItems.find((x) => String(x?.id) === String(value)) as EInvoiceBuyerOptionDTO | undefined);
    this.pickBuyer(item ?? null);
  }

  /** Đổi nguồn người mua khi đã có thông tin thì hỏi xác nhận trước. */
  protected override confirmSourceChange(): Promise<boolean> {
    const t = (k: string): string => this.translate.instant(k);
    return this.askConfirm({ title: t('e-invoice.changeSource.title'), message: t('e-invoice.changeSource.message'), icon: 'swap_horiz', variant: 'warn', okLabel: t('e-invoice.changeSource.ok'), cancelLabel: t('e-invoice.cancel') });
  }

  // ── Nút ở đầu hộp ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Nút ở đầu hộp theo trạng thái và quyền (kiểm tra, xem trước, lịch sử, ký, phát hành, điều chỉnh, thay thế, huỷ…). */
  get headerActions(): DialogHeaderAction[] {
    const t = (k: string): string => this.translate.instant(k);
    const roles = this.roles;
    const d = this.detail;
    if (!this.viewer && this.status === EINVOICE_STATUS.Draft && !this.isAdjustment) {
      if (!d) return [];
      // Nút «Ký» (hoặc «Ký và phát hành» khi bộ chuyển đổi một bước) ngay ở đầu màn nháp ĐÃ LƯU (dev 2026-12-24, D8d): dùng hộp xác nhận `openSign` có sẵn; quyền như ở danh sách.
      const draftSign = signActions(this.row(d), this.data.dto.context ?? null);
      const signShown = (draftSign.sign && this.hasRole(roles['Sign'])) || (draftSign.signIssue && this.hasRole(roles['Sign']) && this.hasRole(roles['Issue']));
      return [
        ...(signShown ? [{ label: t(draftSign.signIssue ? 'e-invoice.signIssue' : 'e-invoice.signAction'), icon: draftSign.signIssue ? 'send' : 'draw', out: true, primary: true, disabled: this.busy, click: () => this.signSaved(draftSign.signIssue ? 'signIssue' : 'sign') }] : []),
        { label: t('e-invoice.validate'), icon: 'fact_check', out: true, disabled: this.busy, click: () => void this.validate() },
        ...(d.relatedInvoiceId == null && this.data.dto.context?.supportsPreviewDraft ? [{ label: t('e-invoice.preview'), icon: 'picture_as_pdf', out: true, click: () => void this.previewSaved() }] : []),
        ...this.historyMenuActions,
        { label: t('e-invoice.deleteDraft'), icon: 'delete', out: true, show: this.hasRole(roles['DeleteDraft']), color: 'danger' as const, disabled: this.busy, click: () => void this.deleteThisDraft(d.id, d.displayNumber) },
      ];
    }
    if (!d) return [];
    const ctx = this.data.dto.context ?? null;
    const sign = signActions(this.row(d), ctx);
    const done = issuedActions(this.row(d), ctx);
    const action = (key: string, icon: string, role: unknown, click: () => void, extra: Partial<DialogHeaderAction> = {}): DialogHeaderAction =>
      ({ label: t(key), icon, out: true, show: this.hasRole(role as string), disabled: this.busy, click, ...extra });
    return [
      // Người chỉ xem / nháp điều chỉnh: vẫn Ký được nếu có quyền (như nút ở danh sách).
      ...(sign.sign ? [action('e-invoice.signAction', 'draw', roles['Sign'], () => this.signSaved('sign'), { primary: true })] : []),
      ...(sign.signIssue && this.hasRole(roles['Sign']) ? [action('e-invoice.signIssue', 'send', roles['Issue'], () => this.signSaved('signIssue'), { primary: true })] : []),
      ...(sign.issue ? [action('e-invoice.issue', 'publish', roles['Issue'], () => this.openSign('issue'), { primary: true })] : []),
      ...(sign.retry && !sign.retryLocked ? [action('e-invoice.retry', 'replay', roles['Issue'], () => this.openSign('issue'))] : []),
      ...(sign.reconcile ? [action('e-invoice.reconcile', 'sync', roles['Issue'], () => void this.reconcile())] : []),
      ...(done.adjust ? [action('e-invoice.adjust', 'tune', roles['CreateDraft'], () => this.openReason('adjust'))] : []),
      ...(done.replace ? [action('e-invoice.replace', 'swap_horiz', roles['CreateDraft'], () => this.openReason('replace'))] : []),
      ...(d.relatedInvoiceId != null || d.relations?.length ? [action('e-invoice.relationChain', 'account_tree', roles['Detail'], () => this.openChain(), { readSafe: true })] : []),
      ...this.historyMenuActions,
      ...(sign.cancelSigned ? [action('e-invoice.cancelSigned', 'block', roles['CancelSigned'], () => this.openReason('cancelSigned'), { out: false, color: 'danger' })] : []),
      ...(done.cancel ? [action('e-invoice.cancelIssued', 'block', roles['CancelIssued'], () => this.openReason('cancelIssued'), { out: false, color: 'danger' })] : []),
    ];
  }

  /** Ký bản ĐÃ LƯU: đang có thay đổi chưa lưu thì nói trước (ký không lấy phần chưa lưu) rồi mới mở hộp xác nhận. */
  signSaved(mode: 'sign' | 'signIssue'): void {
    if (!this.detail || this.busy) return;
    if (this.form.dirty) { this.gSnack.warn({ title: this.translate.instant('e-invoice.signSavedOnly') }); return; }
    this.openSign(mode);
  }

  /** Câu «Đã thử n/N lần, không thử lại nữa — hãy Đối soát hoặc Huỷ» ở đầu màn khi hoá đơn Đã ký hết lượt thử (dev 2026-12-24, D8b); null khi chưa hết. */
  get retryExhaustedText(): string | null {
    const d = this.detail;
    const note = d ? retryExhaustedNote(this.row(d), this.data.dto.context ?? null) : null;
    return note ? this.translate.instant(note.key, note.params) : null;
  }

  /** Dòng danh sách tối thiểu dựng từ chi tiết để chuyền cho hộp ký / lý do. */
  private row(d: EInvoiceDetailDTO): EInvoiceListItemDTO {
    return {
      id: d.id, displayNumber: d.displayNumber, status: d.status, buyerName: d.buyer?.name ?? '', totalAmount: d.totalAmount, issueAttemptCount: d.issueAttemptCount,
      issueUnknownResult: d.issueUnknownResult, relationType: d.relationType,
    } as EInvoiceListItemDTO;
  }

  /** Gọi Kiểm tra của máy chủ và hiện vướng; không khoá nút Lưu. */
  async validate(): Promise<void> {
    if (!this.detail || this.busy) return;
    if (await this.validateDraft(this.detail.id)) {
      this.changed = true;
      await this.refreshStamp();
    }
  }

  /** Xem trước in bản ĐÃ LƯU ⇒ đang có thay đổi chưa lưu thì nói trước khi mở file. */
  async previewSaved(): Promise<void> {
    if (!this.detail) return;
    if (this.form.dirty) this.gSnack.warn({ title: this.translate.instant('e-invoice.previewSavedOnly') });
    await this.previewDraftPdf(this.detail.id);
  }

  /** Lấy lại dấu (ExpectedStamp) + cờ Cần kiểm lại mà không đụng phần đang sửa. */
  private async refreshStamp(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.detail(this.detail!.id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment) || !res?.status || !res.data || !this.detail) return;
      this.detail = { ...this.detail, stamp: res.data.stamp, needsRecheck: res.data.needsRecheck, lastError: res.data.lastError };
    } catch { /* lỗi mạng: dấu cũ còn đó, lần Lưu sau nếu lệch sẽ báo như thường */ }
    this.cdr.markForCheck();
  }

  /** Mở một hộp con (ký, lý do, xem chuỗi quan hệ) và nhận kết quả khi đóng. */
  private openChild(component: unknown, dto: unknown, panelClass: string, done: (result: any) => void): void {
    const ref = this.dialog.open(component as never, {
      data: { dto, roleKey: this.data.roleKey, moduleName: this.moduleName, modulePrefix: this.modulePrefix },
      panelClass: [panelClass], disableClose: true, autoFocus: false,
    });
    ref.afterClosed().subscribe((result) => { if (!this.destroyed) done(result); });
  }

  /** Mở hộp ký / phát hành cho hoá đơn đang xem. */
  openSign(mode: EInvoiceSignMode): void {
    if (!this.detail || this.busy) return;
    this.openChild(EInvoiceSignConfirmComponent, { mode, row: this.row(this.detail), context: this.data.dto.context ?? null }, 'dialog-md', (done) => { if (done) this.finish(); });
  }

  /** Mở hộp lý do (huỷ, điều chỉnh, thay thế) cho hoá đơn đang xem. */
  openReason(mode: EInvoiceReasonMode): void {
    if (!this.detail || this.busy) return;
    this.openChild(EInvoiceReasonComponent, { mode, row: this.row(this.detail), context: this.data.dto.context ?? null }, 'dialog-md', (result: EInvoiceWriteResultDTO | null) => {
      if (!result) return;
      const id = result.invoiceIds?.[0];
      const relationType = mode === 'adjust' ? RELATION_TYPE.Adjustment : mode === 'replace' ? RELATION_TYPE.Replacement : null;
      this.finish(id && relationType !== null ? { id, relationType } : null);
    });
  }

  /** Mở hộp xem chuỗi hoá đơn liên quan. */
  openChain(): void {
    if (!this.detail) return;
    this.openChild(EInvoiceDetailComponent, { id: this.detail.id }, 'dialog-xl', () => undefined);
  }

  /** Đối soát (R-09-02-20): chạy ngay, giữ một ý định qua các lần bấm. */
  async reconcile(): Promise<void> {
    const d = this.detail;
    if (!d || this.busy) return;
    const turn = this.roleContext.currentDepartment;
    this.reconcileIntent ??= newEInvoiceIntent(this.roleContext.accountInfo?.id, turn, `reconcile:${d.id}`);
    this.busy = true;
    try {
      const sent = await sendEInvoiceCommand(this.responseAdapter, this.reconcileIntent, 'reconcile', { id: d.id }, (requestId) => this.service.reconcile({ requestId, id: d.id }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (sent.lost || sent.forbidden) { this.gSnack.error({ title: this.translate.instant(sendFailureKey(sent)) }); return; }
      if (!sent.outcome?.ok) { this.gSnack.error({ title: sent.outcome?.message || this.translate.instant('e-invoice.failed') }); return; }
      this.changed = true;
      await this.load();
      // Báo theo KẾT CỤC (D8a): trạng thái sau khi nạp lại — Đã phát hành / vẫn Đã ký (nhà cung cấp chưa có hoá đơn) / không rõ.
      this.gSnack.success({ title: this.translate.instant(sent.outcome.duplicate ? 'e-invoice.duplicate' : reconcileDoneKey(sent.data?.status ?? this.detail?.status, this.retryExhaustedText !== null)) });
    } finally {
      this.busy = false;
      if (!this.destroyed) this.cdr.markForCheck();
    }
  }

  // ── Đóng / Lưu ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Đóng màn trả kết quả: có cần nạp lại danh sách không và bước kế tiếp (nếu có). */
  private finish(next: EInvoiceFormResult['next'] = null): void {
    this.destroyed = true;
    this.close({ reload: true, next } satisfies EInvoiceFormResult);
  }

  /** Đóng hộp ngay, không hỏi. */
  private closeNow(): void {
    this.destroyed = true;
    this.close(this.changed ? ({ reload: true, next: null } satisfies EInvoiceFormResult) : null);
  }

  readonly closeHeader = (): void => this.closeNow();

  private readonly closeAfterSave = (result?: EInvoiceSaveEnvelope | null): void => {
    if (result?.data) this.finish();
    else this.closeNow();
  };

  /** × / Esc / «Đóng» hỏi «bỏ thay đổi chưa lưu?» khi đã sửa. */
  readonly canClose = async (): Promise<boolean> => {
    if (this.busy) return false;
    if (this.readOnly || !this.form.dirty) return true;
    return this.askConfirm({
      title: this.translate.instant('e-invoice.discard.title'), message: this.translate.instant('e-invoice.discard.message'), icon: 'help_outline', variant: 'warn',
      okLabel: this.translate.instant('e-invoice.discard.ok'), cancelLabel: this.translate.instant('e-invoice.discard.stay'),
    });
  };

  /** Đóng khi bấm nút Đóng: hỏi «bỏ thay đổi?» nếu form đã sửa. */
  async tryClose(): Promise<void> {
    if (await this.canClose()) this.closeNow();
  }

  readonly beforeFocusInvalid: InvalidFocusHook = async (info) => {
    if (MORE_FIELDS.includes(info.path ?? '')) this.moreOpen = true;
    this.editor()?.validate();
    this.cdr.detectChanges();
  };

  /**
   * Lưu nháp theo ý định (lõi đã kiểm lỗi theo ô + nhảy tới ô lỗi đầu trước khi gọi tới đây). Đang điều chỉnh dòng ⇒ kết thúc điều chỉnh trước; tổng lệch bill ⇒ không gửi (máy chủ cũng chặn);
   * còn vướng Chặn của dựng thử ⇒ không gửi. Thành công ⇒ phong bì cho lõi (toast + đóng).
   */
  override readonly saveApi = async (): Promise<EInvoiceSaveEnvelope | null> => {
    if (this.busy || this.loading || this.readOnly || !this.bills.length) return null;
    if (this.data.dto.id && !this.detail) return null;
    if (this.editing && !this.finishEdit()) return null;
    if (this.previewBlocked) { this.gSnack.warn({ title: this.translate.instant('e-invoice.saveBlocked') }); return null; }
    if (this.mismatch) { this.gSnack.error({ title: this.translate.instant('e-invoice.detail.mismatchSave') }); return null; }
    if (this.overLimit && !this.split) { void this.openOverLimit(); return null; }
    const v = this.form.getRawValue();
    const lines: EInvoiceLineInput[] = this.manualLines ? adjustedLineInputs(this.manualLines) : [];
    const manualAdjusted = this.manualLines ? true : this.reverted ? false : undefined;
    const common = {
      bills: this.billInputs, linesMerged: !!v.linesMerged, roomNightsGrouped: !!v.roomNightsGrouped, invoiceType: Number(v.invoiceType), hasTaxAuthorityCode: !!v.hasTaxAuthorityCode,
      paymentMethod: v.paymentMethod == null ? null : Number(v.paymentMethod), buyer: this.buyerValue(), ...(manualAdjusted === undefined ? {} : { manualAdjusted }),
    };
    if (this.detail) {
      const content: Omit<EditEInvoiceDraftCommand, 'requestId'> = { ...common, id: this.detail.id, expectedStamp: this.detail.stamp, lines };
      return this.sendWrite('editDraft', content as unknown as Record<string, unknown>, (requestId) => this.service.editDraft({ ...content, requestId }), 'e-invoice.saved');
    }
    const content: Omit<CreateEInvoiceDraftCommand, 'requestId'> = { ...common, splitWhenOverLimit: this.split, ...(this.manualLines ? { lines } : {}) };
    return this.sendWrite('createDraft', content as unknown as Record<string, unknown>, (requestId) => this.service.createDraft({ ...content, requestId }), 'e-invoice.draftCreated', (d) => ({ n: d.invoiceIds.length }));
  };
}
