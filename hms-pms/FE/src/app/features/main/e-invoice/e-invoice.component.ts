// e-invoice.component.ts — «Hoá đơn điện tử» (decisions #35): MỘT danh sách hoá đơn mọi trạng thái + nút «Thêm hoá đơn» mở hộp chọn dữ liệu phát sinh dịch vụ. Route `e-invoice` (= RouterLink sso-118).
// Lưới GET SearchPaged view=All + hàng chip trạng thái (GET Count view=All). Lọc ở TIÊU ĐỀ CỘT: Số hoá đơn · Trạng thái · Ngày lập · Người mua · Mã đặt phòng · Ngày phát hành.
// Nút dòng theo trạng thái (signActions / issuedActions) + quyền: Sửa / Xem · Ký · Phát hành · Thử lại (hiện thẳng); Thêm bill · Kiểm tra · Xem trước · Đối soát · Điều chỉnh · Thay thế · Huỷ · Xoá nháp (⋮).
// Chọn nhiều: «Ký (N)» (mỗi hoá đơn MỘT RequestId; có dòng lỗi ⇒ hộp kết quả lô của lõi với SỐ HOÁ ĐƠN + lý do, GIỮ chọn các dòng lỗi — dev 2026-12-24) · «Xoá nháp (N)» (K38, ≤ 50) · Xuất dòng chọn.
// Biểu tượng lỗi đỏ cạnh số hoá đơn: có quyền LogIndex của EInvoiceLog ⇒ bấm mở nhật ký nhà cung cấp của hoá đơn đó; hết lượt thử ⇒ biểu tượng khoá có tooltip «Đã thử n/N lần…» (D8b).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { firstValueFrom, Observable, tap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  TableColumnConfig, col, colSelect, colStt, colAction, pageBtn, rowBtn, bulkBtn, exportBtn, exportSelectedBulk,
  cellText, cellName, cellDate, cellPill, findText, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import { roleKeyOf } from '@ui/base/object-history';
import { EInvoiceService } from './e-invoice.service';
import {
  DELETE_MAX, EINVOICE_STATUS, EInvoiceBillDTO, EInvoiceFormData, EInvoiceFormResult, EInvoiceListItemDTO, EInvoiceReasonDialogData, EInvoiceReasonMode, EInvoiceSignDialogData, EInvoiceSignMode,
  EInvoiceWriteResultDTO, LIST_VIEW, RELATION_TYPE,
} from './e-invoice.model';
import { EInvoiceListBase } from './e-invoice.list-base';
import { billKey, blocking, buildSignBatchResult, isAdjustmentDraft, issuedActions, mustStop, reconcileDoneKey, retryExhaustedNote, signActions, SignBatchEntry, warnings } from './e-invoice.util';
import { sendEInvoiceCommand, sendFailureKey } from './e-invoice.command';
import { EINVOICE_STATUS_PILL } from './parts/e-invoice-pills';
import { EInvoiceFormComponent } from './form/e-invoice-form.component';
import { EInvoiceBillPickComponent } from './bill-pick/e-invoice-bill-pick.component';
import { EInvoiceAdjustmentComponent } from './adjustment/e-invoice-adjustment.component';
import { EInvoiceSignConfirmComponent } from './sign-confirm/e-invoice-sign-confirm.component';
import { EInvoiceReasonComponent } from './reason/e-invoice-reason.component';

/** Thứ tự chip trạng thái. */
const STATUS_ORDER = [EINVOICE_STATUS.Draft, EINVOICE_STATUS.Signed, EINVOICE_STATUS.Issued, EINVOICE_STATUS.Adjusted, EINVOICE_STATUS.Replaced, EINVOICE_STATUS.Cancelled];

@Component({
  selector: 'app-e-invoice',
  templateUrl: './e-invoice.component.html',
  styleUrl: './e-invoice.component.scss',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceComponent extends EInvoiceListBase<EInvoiceListItemDTO> implements OnInit {
  override tableColumnSettingKey = 'EInvoiceList';

  statusOptions: StatusOption[] = [];
  /** Id các dòng «Ký (N)» bị lỗi: lưới tự bỏ chọn khi nạp lại ⇒ chọn lại ở `afterLoadData` để ký lại sau khi sửa. */
  private reselectIds = new Set<number>();

  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('displayNumber', { width: '136px', sortable: false, cell: cellText(), find: { ...findText({ maxLength: 20, placeholder: 'e-invoice.pick.findNo' }), param: 'invoiceNumber' } }),
    // WIDTH-OK: lõi tự tính ra rộng hơn, đẩy cột tiền khuất dưới cột hành động ở màn 1366.
    col('status', { width: '136px', sortable: false, cell: cellPill(EINVOICE_STATUS_PILL), find: { type: 'select', items: () => this.statusOptions, isNumber: true, multi: true, param: 'status' } }),
    col('invoiceDate', { label: 'e-invoice.unified.invoiceDate', width: '110px', sortable: false, cell: cellDate(), find: { ...findDateRange({ compact: true }), param: 'invoiceDate' } }),
    // Màn hẹp: cột tên giữ 180px (bảng cuộn ngang trong khung); màn rộng: không khai width để nhận phần dư.
    col('buyerName', { ...(window.innerWidth >= 1700 ? {} : { width: '180px' }), sortable: false, cell: cellName(), find: { ...findText({ maxLength: 200 }), param: 'keyword' } }),
    // Tiền đứng ngay sau người mua: ở 1366 vẫn thấy không phải cuộn ngang.
    col('totalAmount', { width: '120px', sortable: false, align: 'right', cell: { type: 'price' } }),   // tổng tiền, không phải số dư ⇒ không tô màu (A-237)
    col('bookingReferences', { label: 'e-invoice.bookingReference', width: '150px', sortable: false, cell: cellText(), find: { ...findText({ maxLength: 50, placeholder: 'e-invoice.pick.findRef' }), param: 'bookingReference' } }),
    col('legalInvoiceDate', { hidden: true, label: 'e-invoice.unified.legalDate', width: '120px', sortable: false, cell: cellDate(), find: { ...findDateRange({ compact: true }), param: 'legalInvoiceDate' } }),
    col('lookupCode', { width: '130px', hidden: true, sortable: false, codeLength: 12, cell: cellText() }),
    col('relationText', { width: '200px', hidden: true, sortable: false, cell: cellText() }),
    col('billCount', { width: '90px', hidden: true, sortable: false, cell: cellText() }),
    col('createdUserName', { width: '150px', hidden: true, sortable: false, cell: cellText() }),
    // WIDTH-OK: mỗi dòng hiện tối đa 2 nút + ⋮; lõi tự tính thì chừa chỗ cho mọi nút khai `out`.
    colAction('132px'),
  ];

  /** Gắn dịch vụ, bật hàng chip Trạng thái (chọn nhiều — GET Count view=All). */
  constructor(injector: Injector) {
    super(injector);
    this.filterIgnoreKeys = ['status'];
    this.initStatusChips({ param: 'status', multi: true, highlightMulti: true, order: STATUS_ORDER },
      () => this.statusOptions, (p) => this.service.count({ ...p, view: LIST_VIEW.All }));
  }

  /** Danh mục chip đã dịch rồi vòng đời lớp nền. */
  override ngOnInit(): void {
    this.statusOptions = STATUS_ORDER.map((id) => ({ id, name: this.translate.instant(`e-invoice.statuses.${id}`) }));
    super.ngOnInit();
  }

  /**
   * GET SearchPaged view = Tất cả. Nạp LỖI ⇒ bỏ danh sách «chọn lại dòng lỗi» của «Ký (N)»: lõi chỉ gọi `afterLoadData` khi nạp thành công nên không bỏ thì Id cũ nằm lại
   * và lần nạp thành công SAU (đổi lọc / trang khác) tự chọn nhầm dòng (R12-E).
   */
  override searchPageApi(): Observable<any> {
    return this.service.searchPaged({ ...this.convertArrayParamsToString(this.params), view: LIST_VIEW.All }).pipe(tap({ error: () => this.reselectIds.clear() }));
  }

  /** Xuất Excel danh sách theo bộ lọc hiện tại (một trang xuất cho mọi trạng thái). */
  override exportExcel(): void {
    this.runExport({ search: { ...this.params, view: LIST_VIEW.All } }, this.defaultExportFileName());
  }

  /** Tên hiển thị của dòng trong hộp kết quả lô: SỐ HOÁ ĐƠN (không phải Id). */
  protected override bulkItemName(item: { displayNumber?: string; id?: number }): string { return item?.displayNumber ?? String(item?.id ?? ''); }

  /** Lưới nạp xong ⇒ chọn lại các dòng «Ký (N)» bị lỗi (nếu còn trong trang). */
  override afterLoadData(): void {
    super.afterLoadData();
    if (!this.reselectIds.size) return;
    for (const r of this.listData) if (this.reselectIds.has(r.id)) this.selection.select(r);
    this.reselectIds.clear();
  }

  /** Có quyền xem nhật ký nhà cung cấp (module EInvoiceLog, quyền LogIndex) — mở được từ biểu tượng lỗi đỏ. */
  get canOpenLogs(): boolean { return this.hasRole(roleKeyOf(this.roleContext, 'EInvoiceLog', 'LogIndex') ?? '__no-role-EInvoiceLog-LogIndex__'); }

  /** Bấm biểu tượng lỗi đỏ: mở «Nhật ký nhà cung cấp» đã lọc theo hoá đơn (route `e-invoice-log/logs?eInvoiceId=`; số hoá đơn đi theo để dòng báo không hiện Id). */
  openLogs(row: EInvoiceListItemDTO, event?: Event): void {
    event?.stopPropagation();
    if (!this.canOpenLogs) return;
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'e-invoice-log', 'logs'], { queryParams: { eInvoiceId: row.id, invoiceNo: row.displayNumber } });
  }

  /** Tooltip của biểu tượng lỗi: câu lỗi + lời mời bấm khi có quyền xem nhật ký. */
  lastErrorTip(row: EInvoiceListItemDTO): string {
    return this.canOpenLogs ? `${row.lastError} — ${this.translate.instant('e-invoice.openLogsHint')}` : (row.lastError ?? '');
  }

  /** Câu «Đã thử n/N lần, không thử lại nữa…» khi hoá đơn Đã ký hết lượt thử (ẩn nút Thử lại); null khi chưa hết. */
  retryExhaustedText(row: EInvoiceListItemDTO): string | null {
    const note = retryExhaustedNote(row, this.ctx);
    return note ? this.translate.instant(note.key, note.params) : null;
  }

  /** Mã đặt phòng đầu tiên + số còn lại. */
  firstReference(row: EInvoiceListItemDTO): string { return row.bookingReferences?.[0] ?? '—'; }
  /** Số mã đặt phòng không hiện hết trên một dòng (để ghi «+N»). */
  moreReferences(row: EInvoiceListItemDTO): number { return Math.max(0, (row.bookingReferences?.length ?? 0) - 1); }
  /** Toàn bộ mã đặt phòng của hoá đơn, dùng làm gợi ý khi rê chuột. */
  allReferences(row: EInvoiceListItemDTO): string { return (row.bookingReferences ?? []).join(', '); }

  /** Nút trang: Thêm hoá đơn · Xuất Excel · Lịch sử · nút chung · trợ giúp. */
  get pageActions() {
    return [
      pageBtn('add', this.translate.instant('e-invoice.unified.add'), () => void this.openPicker(), { role: this.roleKey['CreateDraft'], primary: true }),
      exportBtn(() => this.exportExcel(), this.roleKey['Export']),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Menu «Hành động (N)»: Ký (N) · Xuất dòng chọn · Xoá nháp (N). */
  get bulkActions() {
    const sign = this.selection.selected.filter((r) => signActions(r, this.ctx).sign).length;
    const drafts = this.selection.selected.filter((r) => r.status === EINVOICE_STATUS.Draft).length;
    return [
      bulkBtn('draw', this.translate.instant('e-invoice.signN', { n: sign }), () => this.signSelected(), { role: this.roleKey['Sign'], disabled: this.running || sign === 0 }),
      exportSelectedBulk(() => this.exportSelected(), this.roleKey['Export']),
      bulkBtn('delete', this.translate.instant('e-invoice.deleteDraftN', { n: drafts }), () => this.deleteSelected(), { role: this.roleKey['DeleteDraft'], disabled: this.running || drafts === 0 }),
    ];
  }

  /** Cột tác vụ theo trạng thái + khả năng bộ chuyển đổi + quyền. Nút mở màn chi tiết / hộp cần thêm quyền Detail (GET GetById). */
  get rowActions() {
    const t = (k: string): string => this.translate.instant(k);
    const act = (icon: string, key: string, role: string, show: (el: EInvoiceListItemDTO) => boolean, click: (el: EInvoiceListItemDTO) => void, extra: { out?: boolean; readSafe?: boolean } = {}) =>
      rowBtn(icon, click, { label: t(key), tooltip: t(key), role: this.roleKey[role], show, ...extra });
    const detail = (): boolean => this.hasRole(this.roleKey['Detail']);
    const draft = (el: EInvoiceListItemDTO): boolean => el.status === EINVOICE_STATUS.Draft;
    const sign = (el: EInvoiceListItemDTO) => signActions(el, this.ctx);
    const done = (el: EInvoiceListItemDTO) => issuedActions(el, this.ctx);
    const editable = (el: EInvoiceListItemDTO): boolean => draft(el) && this.hasRole(this.roleKey['CreateDraft']) && detail();
    return [
      act('edit', 'e-invoice.edit', 'CreateDraft', editable, (el) => this.openRow(el), { out: true }),
      act('draw', 'e-invoice.signAction', 'Sign', (el) => sign(el).sign && detail(), (el) => this.openSign('sign', el), { out: true }),
      act('send', 'e-invoice.signIssue', 'Issue', (el) => sign(el).signIssue && this.hasRole(this.roleKey['Sign']) && detail(), (el) => this.openSign('signIssue', el), { out: true }),
      act('publish', 'e-invoice.issue', 'Issue', (el) => sign(el).issue && detail(), (el) => this.openSign('issue', el), { out: true }),
      // Đủ số lần thử ⇒ ẩn Thử lại, còn Đối soát và Huỷ (R-09-02-19).
      act('replay', 'e-invoice.retry', 'Issue', (el) => sign(el).retry && !sign(el).retryLocked && detail(), (el) => this.openSign('issue', el), { out: true }),
      act('visibility', 'e-invoice.viewDetail', 'Detail', (el) => !editable(el), (el) => this.openRow(el), { out: true, readSafe: true }),
      act('post_add', 'e-invoice.addBill', 'CreateDraft', (el) => editable(el) && !isAdjustmentDraft(el) && !el.linesAdjusted, (el) => void this.addBillTo(el)),
      act('rule', 'e-invoice.validate', 'CreateDraft', draft, (el) => void this.validate(el)),   // Validate có ghi (xoá cờ Cần kiểm lại) ⇒ KHÔNG readSafe
      act('picture_as_pdf', 'e-invoice.preview', 'CreateDraft', (el) => draft(el) && el.relatedInvoiceId == null && !!this.ctx?.supportsPreviewDraft, (el) => void this.preview(el), { readSafe: true }),
      act('sync', 'e-invoice.reconcile', 'Issue', (el) => sign(el).reconcile, (el) => void this.reconcile(el)),
      act('tune', 'e-invoice.adjust', 'CreateDraft', (el) => done(el).adjust && detail(), (el) => this.openReason('adjust', el)),
      act('swap_horiz', 'e-invoice.replace', 'CreateDraft', (el) => done(el).replace && detail(), (el) => this.openReason('replace', el)),
      act('account_tree', 'e-invoice.relationChain', 'Detail', (el) => el.relatedInvoiceId != null || el.status === EINVOICE_STATUS.Adjusted || el.status === EINVOICE_STATUS.Replaced, (el) => this.openDetail(el), { readSafe: true }),
      act('block', 'e-invoice.cancelSigned', 'CancelSigned', (el) => sign(el).cancelSigned, (el) => this.openReason('cancelSigned', el)),
      act('block', 'e-invoice.cancelIssued', 'CancelIssued', (el) => done(el).cancel, (el) => this.openReason('cancelIssued', el)),
      act('delete', 'e-invoice.deleteDraft', 'DeleteDraft', draft, (el) => this.deleteOne(el)),
      this.historyRowAction,
    ];
  }

  // ── «Thêm hoá đơn» / mở chi tiết ───────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Mở hộp chọn bill rồi mở màn chi tiết với các bill đã chọn (lập mới hoặc thêm vào hoá đơn đang có). */
  private async pickBills(dto: { addTo: { id: number; displayNumber: string } | null; exclude: string[] }): Promise<EInvoiceBillDTO[] | null> {
    const ref = this.dialog.open(EInvoiceBillPickComponent, {
      data: { dto: { context: this.ctx, ...dto }, roleKey: this.roleKey, moduleName: this.moduleName, modulePrefix: this.modulePrefix },
      panelClass: ['dialog-2xl', 'pms-dialog-tall'], autoFocus: false, disableClose: true,
    });
    const bills = (await firstValueFrom(ref.afterClosed())) as EInvoiceBillDTO[] | undefined;
    return bills?.length ? bills : null;
  }

  /** Chọn dữ liệu phát sinh dịch vụ rồi mở màn chi tiết của hoá đơn mới. */
  async openPicker(): Promise<void> {
    if (!this.hasRole(this.roleKey['CreateDraft'])) return;
    const turn = this.roleContext.currentDepartment;
    const bills = await this.pickBills({ addTo: null, exclude: [] });
    if (!bills || mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
    this.openForm({ id: null, bills, context: this.ctx });
  }

  /** «Thêm bill» trên một nháp: biết bill đã có (để không liệt kê lại) rồi mở màn chi tiết kèm bill vừa chọn, chưa lưu. */
  async addBillTo(row: EInvoiceListItemDTO): Promise<void> {
    if (this.running) return;
    const turn = this.roleContext.currentDepartment;
    let exclude: string[];
    try {
      const res = await firstValueFrom(this.service.detail(row.id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.gSnack.error({ title: res?.message || this.translate.instant('e-invoice.failed') }); return; }
      exclude = res.data.bills.map(billKey);
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.failed') });
      return;
    }
    const bills = await this.pickBills({ addTo: { id: row.id, displayNumber: row.displayNumber }, exclude });
    if (!bills || mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
    this.openForm({ id: row.id, addBills: bills, context: this.ctx, createdUserName: row.createdUserName });
  }

  /** Mở một hoá đơn: nháp điều chỉnh (người có quyền lập) ⇒ hộp M10; còn lại ⇒ màn chi tiết. */
  openRow(row: EInvoiceListItemDTO | null): void {
    if (!row || !this.hasRole(this.roleKey['Detail'])) return;
    if (isAdjustmentDraft(row) && this.hasRole(this.roleKey['CreateDraft'])) { this.openAdjustment(row); return; }
    this.openForm({ id: row.id, context: this.ctx, createdUserName: row.createdUserName });
  }

  /** Mở màn chi tiết một trang; đóng xong thì nạp lại danh sách khi có thay đổi và mở tiếp bước kế (ký, lý do…). */
  private openForm(dto: EInvoiceFormData): void {
    this.dialog.open(EInvoiceFormComponent, {
      data: { dto, roleKey: this.roleKey, moduleName: this.moduleName, modulePrefix: this.modulePrefix, historyObjectNames: this.historyObjectNames },
      panelClass: ['dialog-2xl', 'pms-dialog-tall'], autoFocus: false, disableClose: true,
    }).afterClosed().subscribe((result: EInvoiceFormResult | EInvoiceWriteResultDTO | true | null | undefined) => {
      if (!result || this.destroyed) return;
      this.selection.clear();
      this.searchPage();
      const next = typeof result === 'object' && 'next' in result ? result.next : null;
      if (next) this.openDraft(next.id, next.relationType);
    });
  }

  /** Nháp điều chỉnh / thay thế vừa lập ⇒ mở ngay để sửa. */
  private openDraft(id: number, relationType: number): void {
    if (relationType === RELATION_TYPE.Adjustment) this.openAdjustment({ id, status: EINVOICE_STATUS.Draft, relationType });
    else this.openForm({ id, context: this.ctx });
  }

  /** Mở hộp riêng của nháp điều chỉnh (M10). */
  private openAdjustment(row: unknown): void {
    this.openEditDialogAny(EInvoiceAdjustmentComponent, row, 'dialog-2xl', (saved: unknown) => { if (saved) this.searchPage(); });
  }

  // ── Lệnh trên dòng ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** M7 — hộp xác nhận Ký / Ký và phát hành / Phát hành / Thử lại (LUÔN hiện — R-09-02-5). */
  openSign(mode: EInvoiceSignMode, row: EInvoiceListItemDTO): void {
    if (this.running) return;
    const data: EInvoiceSignDialogData = { mode, row, context: this.ctx };
    this.openEditDialogAny(EInvoiceSignConfirmComponent, data, 'dialog-md', (done: unknown) => { if (done) this.searchPage(); });
  }

  /** Hộp lý do (Huỷ đã ký / đã phát hành · lập nháp điều chỉnh / thay thế). Lập nháp xong ⇒ mở nháp đó. */
  openReason(mode: EInvoiceReasonMode, row: EInvoiceListItemDTO): void {
    if (this.running) return;
    const data: EInvoiceReasonDialogData = { mode, row, context: this.ctx };
    this.openEditDialogAny(EInvoiceReasonComponent, data, 'dialog-md', (result: EInvoiceWriteResultDTO | null) => {
      if (!result) return;
      this.searchPage();
      const id = result.invoiceIds?.[0];
      if (!id || (mode !== 'adjust' && mode !== 'replace')) return;
      this.openDraft(id, mode === 'adjust' ? RELATION_TYPE.Adjustment : RELATION_TYPE.Replacement);
    });
  }

  /** Đối soát (R-09-02-20): chạy ngay, RequestId theo hoá đơn. */
  async reconcile(row: EInvoiceListItemDTO): Promise<void> {
    await this.runCommand('reconcile', `reconcile:${row.id}`, { id: row.id }, (requestId) => this.service.reconcile({ requestId, id: row.id }), (data) => this.reconcileOutcomeKey(row, data));
  }

  /**
   * Câu báo theo KẾT CỤC (D8a): trạng thái dòng sau đối soát lấy ở kết quả lệnh, thiếu thì đọc lại chi tiết; không đọc được ⇒ câu chung.
   * Vẫn Đã ký mà đã hết lượt thử lại (nút «Thử lại phát hành» đã ẩn) ⇒ câu dẫn tới «Huỷ hoá đơn đã ký», không mời bấm nút không còn (R6): đối soát không đổi số lần thử nên xét theo dòng đang hiện.
   */
  private async reconcileOutcomeKey(row: EInvoiceListItemDTO, data: EInvoiceWriteResultDTO | null): Promise<string> {
    let status = data?.status ?? null;
    if (status == null) {
      try {
        const res = await firstValueFrom(this.service.detail(row.id));
        status = res?.status ? (res.data?.status ?? null) : null;
      } catch { status = null; }
    }
    return reconcileDoneKey(status, retryExhaustedNote(row, this.ctx) !== null);
  }

  /** Kiểm tra (R-09-01-40): không vướng ⇒ toast; có ⇒ cảnh báo kèm vướng đầu. Cờ Cần kiểm lại được xoá thì nạp lại. */
  async validate(row: EInvoiceListItemDTO): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.validate(row.id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.gSnack.error({ title: res?.message || this.translate.instant('e-invoice.failed') }); return; }
      const blocks = blocking(res.data.issues);
      const warns = warnings(res.data.issues);
      if (blocks.length) this.gSnack.error({ title: this.translate.instant('e-invoice.validateBlock', { n: blocks.length, first: blocks[0].message }) });
      else if (warns.length) this.gSnack.warn({ title: this.translate.instant('e-invoice.validateWarn', { n: warns.length, first: warns[0].message }) });
      else this.gSnack.success({ title: this.translate.instant('e-invoice.validateOk') });
      if (res.data.recheckCleared) this.searchPage();
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.failed') });
    }
  }

  /** Xem trước (R-09-01-46…50): PDF mở ở tab mới (chỉ trong bộ nhớ, không lưu); từ chối ⇒ câu máy chủ. */
  async preview(row: EInvoiceListItemDTO): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    try {
      const resp = await firstValueFrom(this.service.previewDraft(row.id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      const type = resp.headers.get('content-type') ?? '';
      if (resp.body && type.includes('pdf')) {
        const url = URL.createObjectURL(resp.body);
        window.open(url, '_blank', 'noopener');
        setTimeout(() => URL.revokeObjectURL(url), 60_000);
        return;
      }
      const text = resp.body ? await resp.body.text() : '';
      let message = '';
      try { message = JSON.parse(text)?.message ?? ''; } catch { message = ''; }
      this.gSnack.error({ title: message || this.translate.instant('e-invoice.previewFailed') });
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.previewFailed') });
    }
  }

  /** Xoá MỘT nháp (K38) sau hộp xác nhận. */
  deleteOne(row: EInvoiceListItemDTO): void {
    if (this.running) return;
    this.openConfirmDialog(this.translate.instant('e-invoice.deleteConfirm', { no: row.displayNumber }), (ok: any) => {
      if (ok) void this.runCommand('delete', `delete:${row.id}`, { ids: [row.id] }, (requestId) => this.service.deleteDraft({ requestId, ids: [row.id] }), 'e-invoice.deleted');
    });
  }

  /** Xoá các nháp ĐANG CHỌN trên trang (lessons #19; ≤ 50 — decisions #19). */
  deleteSelected(): void {
    const ids = this.selection.selected.filter((r) => r.status === EINVOICE_STATUS.Draft).map((r) => r.id);
    if (!ids.length || this.running) return;
    if (ids.length > DELETE_MAX) { this.gSnack.warn({ title: this.translate.instant('e-invoice.deleteMax', { max: DELETE_MAX }) }); return; }
    this.openConfirmDialog(this.translate.instant('e-invoice.deleteConfirmN', { n: ids.length }), async (ok: any) => {
      if (!ok) return;
      const done = await this.runCommand('delete', `delete:${[...ids].sort((a, b) => a - b).join(',')}`, { ids }, (requestId) => this.service.deleteDraft({ requestId, ids }), 'e-invoice.deleted');
      if (done) this.selection.clear();
    });
  }

  /** «Ký (N)»: MỘT hộp xác nhận rồi ký TỪNG nháp đang chọn (lessons #19), mỗi nháp một RequestId; báo số thành công / không. */
  signSelected(): void {
    const rows = this.selection.selected.filter((r) => r.status === EINVOICE_STATUS.Draft && signActions(r, this.ctx).sign);
    if (!rows.length || this.running) return;
    this.openConfirmDialog(this.translate.instant('e-invoice.signConfirmN', { n: rows.length }), async (ok: any) => {
      if (!ok) return;
      const turn = this.roleContext.currentDepartment;
      this.running = true;
      const entries: SignBatchEntry[] = [];
      try {
        for (const row of rows) {
          const sent = await sendEInvoiceCommand(this.responseAdapter, this.intentOf(`sign:${row.id}`), 'sign', { id: row.id }, (requestId) => this.service.sign({ requestId, id: row.id }));
          if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
          entries.push({ id: row.id, displayNumber: row.displayNumber, ok: !!sent.outcome?.ok, message: sent.lost || sent.forbidden ? this.translate.instant(sendFailureKey(sent)) : sent.outcome?.message ?? null });
        }
      } finally {
        this.running = false;
      }
      const result = buildSignBatchResult(entries);
      // Có dòng lỗi ⇒ hộp kết quả lô của LÕI (số hoá đơn + lý do từng dòng) và GIỮ chọn các dòng lỗi; toàn bộ OK ⇒ toast + bỏ chọn (dev 2026-12-24, S10a).
      if (result.failed > 0) {
        this.reselectIds = new Set(result.failedIds);
        this.reportBulk(this.translate.instant('e-invoice.signAction'), result, rows);
      } else {
        this.gSnack.success({ title: this.translate.instant('e-invoice.signedN', { n: result.succeeded }) });
      }
      this.selection.clear();
      this.searchPage();
    });
  }
}
