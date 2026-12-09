// sign/e-invoice-sign.component.ts — M6 «Hoá đơn chờ ký và đã ký» (screens.yaml EInvoiceSignList; F-09-02 R-09-02-39). Route `e-invoice/sign`.
// Lưới GET SearchPaged view=Sign (CreatedDate tăng) + hàng chip Trạng thái Nháp · Đã ký (GET Count). Lọc ở tiêu đề cột: Người mua · Ngày tạo.
// Dòng (R-09-02-9, 10, 19, 21): Ký (TwoStep) / Ký và phát hành (OneStep) · Phát hành (Đã ký, chưa thử) · Thử lại (đã thử; khoá khi đủ MaxIssueAttempts) · Đối soát (có tra cứu) · Huỷ hoá đơn đã ký · Chi tiết.
// Ký / Ký và phát hành / Phát hành / Thử lại LUÔN qua hộp xác nhận M7 (R-09-02-5). Chọn dòng ⇒ «Ký (N)»: MỘT hộp xác nhận rồi ký từng hoá đơn, mỗi hoá đơn MỘT RequestId riêng (DEV CHỐT 6).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { EInvoiceService } from '../e-invoice.service';
import { GEmptyStateComponent } from '@ui/states';
import {
  TableColumnConfig, col, colSelect, colStt, colAction, rowBtn, bulkBtn, exportBtn, exportSelectedBulk,
  cellText, cellName, cellDate, cellDateTime, cellMoney, cellPill, cellBoolIcon, findText, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import { EINVOICE_STATUS, EInvoiceListItemDTO, EInvoiceSignDialogData, EInvoiceSignMode, EInvoiceReasonDialogData, LIST_VIEW } from '../e-invoice.model';
import { EInvoiceListBase } from '../e-invoice.list-base';
import { mustStop, signActions } from '../e-invoice.util';
import { sendEInvoiceCommand, sendFailureKey } from '../e-invoice.command';
import { EINVOICE_ENV_PILL, EINVOICE_STATUS_PILL } from '../parts/e-invoice-pills';
import { EInvoiceTabsComponent } from '../parts/e-invoice-tabs.component';
import { EInvoiceSignConfirmComponent } from '../sign-confirm/e-invoice-sign-confirm.component';
import { EInvoiceReasonComponent } from '../reason/e-invoice-reason.component';

@Component({
  selector: 'app-e-invoice-sign',
  templateUrl: './e-invoice-sign.component.html',
  imports: [SharedModule, GEmptyStateComponent, EInvoiceTabsComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceSignComponent extends EInvoiceListBase<EInvoiceListItemDTO> implements OnInit {
  override tableColumnSettingKey = 'EInvoiceSign';

  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('displayNumber', { width: '130px', sortable: false, codeLength: 12, cell: cellText() }),
    col('status', { cell: cellPill(EINVOICE_STATUS_PILL) }),
    col('buyerName', { width: '220px', sortable: false, cell: cellName(), find: { ...findText(), param: 'keyword' } }),
    col('billCount', { width: '80px', sortable: false, cell: cellText() }),
    col('completedDate', { width: '120px', sortable: false, cell: cellDate() }),
    col('totalAmount', { width: '140px', cell: cellMoney() }),
    col('legalInvoiceDate', { width: '120px', cell: cellDate() }),
    col('issueAttemptCount', { width: '90px', sortable: false, cell: cellText() }),
    col('issueUnknownResult', { sortable: false, cell: cellBoolIcon('help', 'remove', 'warn', 'muted') }),
    col('lastError', { width: '220px', sortable: false, cell: cellText('error', { wrap: true }) }),
    col('providerEnvironment', { sortable: false, cell: cellPill(EINVOICE_ENV_PILL) }),
    col('createdDate', { width: '150px', cell: cellDateTime(), find: { ...findDateRange(), param: 'createdDate' } }),
    colAction(),
  ];

  /** Chip: Nháp · Đã ký. */
  statusOptions: StatusOption[] = [];

  /** Gắn dịch vụ, bật hàng chip Trạng thái (chọn nhiều — GET Count view=Sign). */
  constructor(injector: Injector) {
    super(injector);
    this.filterIgnoreKeys = ['status'];
    this.initStatusChips({ param: 'status', multi: true, highlightMulti: true, order: [EINVOICE_STATUS.Draft, EINVOICE_STATUS.Signed] },
      () => this.statusOptions, (p) => this.service.count({ ...p, view: LIST_VIEW.Sign }));
  }

  /** Danh mục chip đã dịch rồi vòng đời lớp nền. */
  override ngOnInit(): void {
    this.statusOptions = [EINVOICE_STATUS.Draft, EINVOICE_STATUS.Signed].map((id) => ({ id, name: this.translate.instant(`e-invoice.statuses.${id}`) }));
    super.ngOnInit();
  }

  /** GET SearchPaged view = Ký. */
  override searchPageApi(): Observable<any> {
    return this.service.searchPaged({ ...this.convertArrayParamsToString(this.params), view: LIST_VIEW.Sign });
  }

  /** Xuất Excel theo bộ lọc của nhóm Ký. */
  override exportExcel(): void {
    this.runExport({ search: { ...this.params, view: LIST_VIEW.Sign } }, this.defaultExportFileName());
  }

  /** Nút trang: Xuất Excel · Lịch sử · nút chung · trợ giúp. */
  get pageActions() {
    return [exportBtn(() => this.exportExcel(), this.roleKey['Export']), this.historyPageAction, ...this.basePageActions, this.baseHelpAction];
  }

  /** Menu «Hành động (N)»: Ký nhiều (chỉ dòng Nháp, bộ chuyển đổi hai bước) · Xuất dòng chọn. */
  get bulkActions() {
    const n = this.selection.selected.filter((r) => signActions(r, this.ctx).sign).length;
    return [
      bulkBtn('draw', this.translate.instant('e-invoice.signN', { n }), () => this.signSelected(), { role: this.roleKey['Sign'], disabled: this.running || n === 0 }),
      exportSelectedBulk(() => this.exportSelected(), this.roleKey['Export']),
    ];
  }

  /** Cột tác vụ theo trạng thái + khả năng (signActions). Ký / Ký và phát hành / Phát hành / Thử lại mở M7 (nạp chi tiết) ⇒ cần thêm Detail; Ký và phát hành cần cả Sign và Issue (BE kiểm trong thân). */
  get rowActions() {
    const t = (k: string) => this.translate.instant(k);
    return [
      rowBtn('draw', (el: EInvoiceListItemDTO) => this.openSign('sign', el), { label: t('e-invoice.signAction'), tooltip: t('e-invoice.signAction'), role: this.roleKey['Sign'], show: (el: EInvoiceListItemDTO) => signActions(el, this.ctx).sign && this.canOpenSign() }),
      rowBtn('send', (el: EInvoiceListItemDTO) => this.openSign('signIssue', el), { label: t('e-invoice.signIssue'), tooltip: t('e-invoice.signIssue'), role: this.roleKey['Issue'], show: (el: EInvoiceListItemDTO) => signActions(el, this.ctx).signIssue && this.hasRole(this.roleKey['Sign']) && this.canOpenSign() }),
      rowBtn('publish', (el: EInvoiceListItemDTO) => this.openSign('issue', el), { label: t('e-invoice.issue'), tooltip: t('e-invoice.issue'), role: this.roleKey['Issue'], show: (el: EInvoiceListItemDTO) => signActions(el, this.ctx).issue && this.canOpenSign() }),
      rowBtn('replay', (el: EInvoiceListItemDTO) => this.openSign('issue', el), {
        label: t('e-invoice.retry'), tooltip: t('e-invoice.retry'), role: this.roleKey['Issue'],
        show: (el: EInvoiceListItemDTO) => signActions(el, this.ctx).retry && !signActions(el, this.ctx).retryLocked && this.canOpenSign(),   // đủ số lần thử ⇒ ẩn Thử lại, còn Đối soát và Huỷ (R-09-02-19)
      }),
      rowBtn('sync', (el: EInvoiceListItemDTO) => void this.reconcile(el), { label: t('e-invoice.reconcile'), tooltip: t('e-invoice.reconcile'), role: this.roleKey['Issue'], out: true, show: (el: EInvoiceListItemDTO) => signActions(el, this.ctx).reconcile }),
      rowBtn('visibility', (el: EInvoiceListItemDTO) => this.openDetail(el), { label: t('e-invoice.viewDetail'), tooltip: t('e-invoice.viewDetail'), role: this.roleKey['Detail'], out: true, readSafe: true }),
      rowBtn('block', (el: EInvoiceListItemDTO) => this.openCancel(el), { label: t('e-invoice.cancelSigned'), tooltip: t('e-invoice.cancelSigned'), role: this.roleKey['CancelSigned'], show: (el: EInvoiceListItemDTO) => signActions(el, this.ctx).cancelSigned }),
      this.historyRowAction,
    ];
  }

  /** Hộp M7 nạp chi tiết (GET /GetById — Detail) ⇒ nút mở hộp chỉ hiện khi có Detail (review vòng 1 Q2). */
  private canOpenSign(): boolean { return this.hasRole(this.roleKey['Detail']); }

  /** M7 — hộp xác nhận Ký / Ký và phát hành / Phát hành / Thử lại (LUÔN hiện — R-09-02-5). Đóng có kết quả ⇒ nạp lại. */
  openSign(mode: EInvoiceSignMode, row: EInvoiceListItemDTO): void {
    if (this.running) return;
    const data: EInvoiceSignDialogData = { mode, row, context: this.ctx };
    this.openEditDialogAny(EInvoiceSignConfirmComponent, data, 'dialog-md', (done: unknown) => { if (done) this.searchPage(); });
  }

  /** K41 — hộp Huỷ hoá đơn đã ký (lý do 5…500). */
  openCancel(row: EInvoiceListItemDTO): void {
    if (this.running) return;
    const data: EInvoiceReasonDialogData = { mode: 'cancelSigned', row, context: this.ctx };
    this.openEditDialogAny(EInvoiceReasonComponent, data, 'dialog-md', (done: unknown) => { if (done) this.searchPage(); });
  }

  /** Đối soát (R-09-02-20): chạy ngay, RequestId theo hoá đơn. */
  async reconcile(row: EInvoiceListItemDTO): Promise<void> {
    await this.runCommand('reconcile', `reconcile:${row.id}`, { id: row.id }, (requestId) => this.service.reconcile({ requestId, id: row.id }), 'e-invoice.reconciled');
  }

  /** «Ký (N)»: MỘT hộp xác nhận rồi ký TỪNG nháp đang chọn trên trang (lessons #19), mỗi nháp một RequestId; báo số thành công / không. */
  signSelected(): void {
    const rows = this.selection.selected.filter((r) => r.status === EINVOICE_STATUS.Draft && signActions(r, this.ctx).sign);
    if (!rows.length || this.running) return;
    this.openConfirmDialog(this.translate.instant('e-invoice.signConfirmN', { n: rows.length }), async (ok: any) => {
      if (!ok) return;
      const turn = this.roleContext.currentDepartment;
      this.running = true;
      let done = 0;
      const failed: string[] = [];
      try {
        for (const row of rows) {
          const sent = await sendEInvoiceCommand(this.responseAdapter, this.intentOf(`sign:${row.id}`), 'sign', { id: row.id }, (requestId) => this.service.sign({ requestId, id: row.id }));
          if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
          if (sent.outcome?.ok) done++;
          else failed.push(`${row.displayNumber}: ${sent.lost || sent.forbidden ? this.translate.instant(sendFailureKey(sent)) : sent.outcome?.message ?? ''}`);
        }
      } finally {
        this.running = false;
      }
      if (failed.length) this.gSnack.warn({ title: this.translate.instant('e-invoice.signResult', { done, failed: failed.length, first: failed[0] }) });
      else this.gSnack.success({ title: this.translate.instant('e-invoice.signedN', { n: done }) });
      this.selection.clear();
      this.searchPage();
    });
  }
}
