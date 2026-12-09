// issued/e-invoice-issued.component.ts — M8 «Hoá đơn đã phát hành» (screens.yaml EInvoiceIssuedList; F-09-03 R-09-03-19). Route `e-invoice/issued`.
// Lưới GET SearchPaged view=Issued (LegalInvoiceDate giảm) + hàng chip Đã phát hành (mở sẵn — statusChips.default 2) · Đã điều chỉnh · Đã thay thế · Đã huỷ («Tất cả» = mọi nhóm).
// Lọc ở tiêu đề cột: Số hoá đơn · Người mua · Ngày lập pháp lý. Dòng (R-09-03-3, 4, 17): Điều chỉnh (Issued / Adjusted, có khả năng) · Thay thế (Issued, có khả năng) · Huỷ (Issued; không có
// khả năng Huỷ ⇒ ghi nhận tay ở hộp M9) · Chuỗi quan hệ (M11). Tạo nháp quan hệ xong ⇒ mở ngay hộp sửa (điều chỉnh ⇒ M10, thay thế ⇒ M5).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { EInvoiceService } from '../e-invoice.service';
import { GEmptyStateComponent } from '@ui/states';
import {
  TableColumnConfig, col, colSelect, colStt, colAction, rowBtn, exportBtn, exportSelectedBulk,
  cellText, cellName, cellDate, cellMoney, cellPill, findText, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import { EINVOICE_STATUS, EInvoiceListItemDTO, EInvoiceReasonDialogData, EInvoiceReasonMode, EInvoiceWriteResultDTO, LIST_VIEW, RELATION_TYPE } from '../e-invoice.model';
import { EInvoiceListBase } from '../e-invoice.list-base';
import { issuedActions } from '../e-invoice.util';
import { EINVOICE_ENV_PILL, EINVOICE_STATUS_PILL } from '../parts/e-invoice-pills';
import { EInvoiceTabsComponent } from '../parts/e-invoice-tabs.component';
import { EInvoiceReasonComponent } from '../reason/e-invoice-reason.component';
import { EInvoiceAdjustmentComponent } from '../adjustment/e-invoice-adjustment.component';
import { EInvoiceEditComponent } from '../edit/e-invoice-edit.component';

/** Thứ tự chip (R-09-03-19). */
const ISSUED_ORDER = [EINVOICE_STATUS.Issued, EINVOICE_STATUS.Adjusted, EINVOICE_STATUS.Replaced, EINVOICE_STATUS.Cancelled];

@Component({
  selector: 'app-e-invoice-issued',
  templateUrl: './e-invoice-issued.component.html',
  imports: [SharedModule, GEmptyStateComponent, EInvoiceTabsComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceIssuedComponent extends EInvoiceListBase<EInvoiceListItemDTO> implements OnInit {
  override tableColumnSettingKey = 'EInvoiceIssued';

  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('invoiceNumber', { width: '130px', codeLength: 10, cell: cellText(), find: { ...findText(), param: 'invoiceNumber' } }),
    col('seriesSymbol', { width: '100px', sortable: false, codeLength: 8, cell: cellText() }),
    col('status', { cell: cellPill(EINVOICE_STATUS_PILL) }),
    col('buyerName', { width: '220px', sortable: false, cell: cellName(), find: { ...findText(), param: 'keyword' } }),
    col('totalAmount', { width: '140px', cell: cellMoney() }),
    col('legalInvoiceDate', { width: '120px', cell: cellDate(), find: { ...findDateRange(), param: 'legalInvoiceDate' } }),
    col('lookupCode', { width: '130px', sortable: false, codeLength: 12, cell: cellText() }),
    col('relationText', { width: '180px', sortable: false, cell: cellText() }),
    col('providerEnvironment', { sortable: false, cell: cellPill(EINVOICE_ENV_PILL) }),
    colAction(),
  ];

  statusOptions: StatusOption[] = [];

  /** Gắn dịch vụ, bật hàng chip Trạng thái (chọn nhiều — GET Count view=Issued). */
  constructor(injector: Injector) {
    super(injector);
    this.filterIgnoreKeys = ['status'];
    this.initStatusChips({ param: 'status', multi: true, highlightMulti: true, order: ISSUED_ORDER },
      () => this.statusOptions, (p) => this.service.count({ ...p, view: LIST_VIEW.Issued }));
  }

  /** Danh mục chip đã dịch rồi vòng đời lớp nền. */
  override ngOnInit(): void {
    this.statusOptions = ISSUED_ORDER.map((id) => ({ id, name: this.translate.instant(`e-invoice.statuses.${id}`) }));
    super.ngOnInit();
  }

  /** Mở màn ở nhóm Đã phát hành (statusChips.default 2) khi URL chưa có trạng thái. */
  override initParams(): void {
    super.initParams();
    const p = this.params as Record<string, unknown>;
    if (p['status'] == null || p['status'] === '') p['status'] = [EINVOICE_STATUS.Issued];
  }

  /** GET SearchPaged view = Đã phát hành. */
  override searchPageApi(): Observable<any> {
    return this.service.searchPaged({ ...this.convertArrayParamsToString(this.params), view: LIST_VIEW.Issued });
  }

  /** Xuất Excel theo bộ lọc của nhóm Đã phát hành. */
  override exportExcel(): void {
    this.runExport({ search: { ...this.params, view: LIST_VIEW.Issued } }, this.defaultExportFileName());
  }

  /** Nút trên thanh đầu trang: Xuất Excel · Lịch sử · nút chung · trợ giúp. */
  get pageActions() {
    return [exportBtn(() => this.exportExcel(), this.roleKey['Export']), this.historyPageAction, ...this.basePageActions, this.baseHelpAction];
  }

  /** Menu «Hành động (N)» khi chọn dòng. */
  get bulkActions() {
    return [exportSelectedBulk(() => this.exportSelected(), this.roleKey['Export'])];
  }

  /** Tác vụ của từng dòng. */
  get rowActions() {
    const t = (k: string) => this.translate.instant(k);
    return [
      rowBtn('account_tree', (el: EInvoiceListItemDTO) => this.openDetail(el), { label: t('e-invoice.relationChain'), tooltip: t('e-invoice.relationChain'), role: this.roleKey['Detail'], out: true, readSafe: true }),
      rowBtn('tune', (el: EInvoiceListItemDTO) => this.openReason('adjust', el), { label: t('e-invoice.adjust'), tooltip: t('e-invoice.adjust'), role: this.roleKey['CreateDraft'], show: (el: EInvoiceListItemDTO) => issuedActions(el, this.ctx).adjust && this.hasRole(this.roleKey['Detail']) }),
      rowBtn('swap_horiz', (el: EInvoiceListItemDTO) => this.openReason('replace', el), { label: t('e-invoice.replace'), tooltip: t('e-invoice.replace'), role: this.roleKey['CreateDraft'], show: (el: EInvoiceListItemDTO) => issuedActions(el, this.ctx).replace && this.hasRole(this.roleKey['Detail']) }),
      rowBtn('block', (el: EInvoiceListItemDTO) => this.openReason('cancelIssued', el), { label: t('e-invoice.cancelIssued'), tooltip: t('e-invoice.cancelIssued'), role: this.roleKey['CancelIssued'], show: (el: EInvoiceListItemDTO) => issuedActions(el, this.ctx).cancel }),
      this.historyRowAction,
    ];
  }

  /** Hộp lý do (Điều chỉnh / Thay thế / Huỷ). Tạo nháp quan hệ xong ⇒ mở hộp sửa nháp đó. */
  openReason(mode: EInvoiceReasonMode, row: EInvoiceListItemDTO): void {
    if (this.running) return;
    const data: EInvoiceReasonDialogData = { mode, row, context: this.ctx };
    this.openEditDialogAny(EInvoiceReasonComponent, data, 'dialog-md', (result: EInvoiceWriteResultDTO | null) => {
      if (!result) return;
      this.searchPage();
      const id = result.invoiceIds?.[0];
      if (!id || mode === 'cancelIssued') return;
      const draft = { id, status: EINVOICE_STATUS.Draft, relationType: mode === 'adjust' ? RELATION_TYPE.Adjustment : RELATION_TYPE.Replacement };
      if (mode === 'adjust') this.openEditDialogAny(EInvoiceAdjustmentComponent, draft, 'dialog-2xl', () => undefined);
      else this.openEditDialogAny(EInvoiceEditComponent, draft, 'dialog-fullscreen', () => undefined, undefined, { disableClose: true });
    });
  }
}
