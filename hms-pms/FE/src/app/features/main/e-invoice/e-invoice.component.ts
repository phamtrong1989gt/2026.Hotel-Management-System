// e-invoice.component.ts — M1 «Danh sách hoá đơn nháp» (screens.yaml EInvoiceDraftList; F-09-01 R-09-01-55). Route `e-invoice` (= RouterLink sso-118).
// Lưới GET SearchPaged view=Draft (CreatedDate giảm; 20 / 10 · 20 · 50). Lọc ở TIÊU ĐỀ CỘT: Người mua (keyword) · Ngày lập nháp (invoiceDate) · Cần kiểm lại.
// Nút trang: «Lập hoá đơn» (M3) · Xuất Excel (listStandard — KHÔNG nhập). Dòng: Sửa (M5; nháp điều chỉnh ⇒ M10) · Kiểm tra · Xem trước (PDF trong tab mới, không lưu) · Xoá nháp.
// Chọn dòng ⇒ «Xoá nháp (N)» (K38, ≤ 50 một lệnh, MỘT RequestId — decisions #19). Không chip trạng thái (một giá trị).

import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { EInvoiceService } from './e-invoice.service';
import { GEmptyStateComponent } from '@ui/states';
import {
  TableColumnConfig, col, colSelect, colStt, colAction, pageBtn, rowBtn, bulkBtn, exportBtn, exportSelectedBulk,
  cellText, cellName, cellDate, cellMoney, cellBoolIcon, findText, findDateRange, findBool,
} from '@ui/base/base-main-module.component';
import { DELETE_MAX, EINVOICE_STATUS, EInvoiceListItemDTO, LIST_VIEW } from './e-invoice.model';
import { EInvoiceListBase } from './e-invoice.list-base';
import { blocking, isAdjustmentDraft, mustStop, warnings } from './e-invoice.util';
import { EInvoiceTabsComponent } from './parts/e-invoice-tabs.component';
import { EInvoiceEditComponent } from './edit/e-invoice-edit.component';
import { EInvoiceAdjustmentComponent } from './adjustment/e-invoice-adjustment.component';

@Component({
  selector: 'app-e-invoice',
  templateUrl: './e-invoice.component.html',
  imports: [SharedModule, GEmptyStateComponent, EInvoiceTabsComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceComponent extends EInvoiceListBase<EInvoiceListItemDTO> {
  override tableColumnSettingKey = 'EInvoiceDraft';

  // Cột theo screens.yaml EInvoiceDraftList.columns (số tự căn phải — SLS §4.4; tiền ⇒ cellMoney).
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('displayNumber', { width: '120px', sortable: false, codeLength: 12, cell: cellText() }),
    col('invoiceDate', { width: '120px', cell: cellDate(), find: { ...findDateRange(), param: 'invoiceDate' } }),
    col('buyerName', { width: '220px', sortable: false, cell: cellName(), find: { ...findText(), param: 'keyword' } }),
    col('orderCount', { width: '80px', sortable: false, cell: cellText() }),
    col('billCount', { width: '80px', sortable: false, cell: cellText() }),
    col('lineCount', { width: '80px', sortable: false, cell: cellText() }),
    col('totalAmount', { width: '140px', cell: cellMoney() }),
    col('invoiceType', { width: '140px', sortable: false, cell: cellText() }),
    col('relationText', { width: '180px', sortable: false, cell: cellText() }),
    col('needsRecheck', { sortable: false, cell: cellBoolIcon('report', 'remove', 'warn', 'muted'), find: { ...findBool(), param: 'needsRecheck' } }),
    col('createdUserName', { width: '150px', sortable: false, cell: cellText() }),
    colAction(),
  ];

  /** Dựng màn trên dịch vụ hoá đơn. */
  constructor(injector: Injector) {
    super(injector);
  }

  /** GET SearchPaged với view = Nháp. */
  override searchPageApi(): Observable<any> {
    return this.service.searchPaged({ ...this.convertArrayParamsToString(this.params), view: LIST_VIEW.Draft });
  }

  /** Nhãn loại hoá đơn (enum ⇒ chữ). */
  typeText(value: number): string { return this.translate.instant(`e-invoice.invoiceTypes.${value}`); }

  /** Nút trang: Lập hoá đơn · Xuất Excel · Lịch sử · nút chung · trợ giúp. */
  get pageActions() {
    return [
      pageBtn('post_add', this.translate.instant('e-invoice.createAction'), () => this.openCreate(), { role: this.roleKey['CreateDraft'], primary: true }),
      exportBtn(() => this.exportExcel(), this.roleKey['Export']),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Menu «Hành động (N)»: Xoá nháp · Xuất dòng chọn. */
  get bulkActions() {
    const n = this.selection.selected.length;
    return [
      bulkBtn('delete', this.translate.instant('e-invoice.deleteDraftN', { n }), () => this.deleteSelected(), { role: this.roleKey['DeleteDraft'], disabled: this.running }),
      exportSelectedBulk(() => this.exportSelected(), this.roleKey['Export']),
    ];
  }

  /** Cột tác vụ: Sửa (CreateDraft + Detail — hộp nạp chi tiết) · Kiểm tra · Xem trước · Xem chi tiết · Xoá nháp · ⋮ Lịch sử. */
  get rowActions() {
    return [
      rowBtn('edit', (el: EInvoiceListItemDTO) => this.openEdit(el), { label: this.translate.instant('e-invoice.edit'), tooltip: this.translate.instant('e-invoice.edit'), role: this.roleKey['CreateDraft'], show: () => this.hasRole(this.roleKey['Detail']) }),
      rowBtn('rule', (el: EInvoiceListItemDTO) => void this.validate(el), { label: this.translate.instant('e-invoice.validate'), tooltip: this.translate.instant('e-invoice.validate'), role: this.roleKey['CreateDraft'], out: true }),   // Validate có ghi (xoá cờ Cần kiểm lại) ⇒ KHÔNG readSafe (review vòng 2 mục 6)
      rowBtn('preview', (el: EInvoiceListItemDTO) => void this.preview(el), {
        label: this.translate.instant('e-invoice.preview'), tooltip: this.translate.instant('e-invoice.preview'), role: this.roleKey['CreateDraft'], out: true, readSafe: true,
        show: (el: EInvoiceListItemDTO) => el.relatedInvoiceId == null && !!this.ctx?.supportsPreviewDraft,
      }),
      rowBtn('visibility', (el: EInvoiceListItemDTO) => this.openDetail(el), { label: this.translate.instant('e-invoice.viewDetail'), tooltip: this.translate.instant('e-invoice.viewDetail'), role: this.roleKey['Detail'], out: true, readSafe: true }),
      rowBtn('delete', (el: EInvoiceListItemDTO) => this.deleteOne(el), { label: this.translate.instant('e-invoice.deleteDraft'), tooltip: this.translate.instant('e-invoice.deleteDraft'), role: this.roleKey['DeleteDraft'] }),
      this.historyRowAction,
    ];
  }

  /** «Lập hoá đơn» ⇒ M3. */
  openCreate(): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'e-invoice', 'bills']);
  }

  /** Sửa nháp: nháp điều chỉnh ⇒ M10 (dialog-2xl); còn lại ⇒ M5 (toàn màn). Đóng có lưu ⇒ nạp lại. */
  openEdit(row: EInvoiceListItemDTO | null): void {
    if (!row || row.status !== EINVOICE_STATUS.Draft || !this.hasRole(this.roleKey['CreateDraft']) || !this.hasRole(this.roleKey['Detail'])) return;
    const after = (saved: unknown) => { if (saved) this.searchPage(); };
    if (isAdjustmentDraft(row)) this.openEditDialogAny(EInvoiceAdjustmentComponent, row, 'dialog-2xl', after);
    else this.openEditDialogAny(EInvoiceEditComponent, row, 'dialog-fullscreen', after, undefined, { disableClose: true });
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

  /** Xoá MỘT nháp (K38) sau hộp xác nhận «Xoá hoá đơn nháp số [mã]?». */
  deleteOne(row: EInvoiceListItemDTO): void {
    if (this.running) return;
    this.openConfirmDialog(this.translate.instant('e-invoice.deleteConfirm', { no: row.displayNumber }), (ok: any) => {
      if (ok) void this.runCommand('delete', `delete:${row.id}`, { ids: [row.id] }, (requestId) => this.service.deleteDraft({ requestId, ids: [row.id] }), 'e-invoice.deleted');
    });
  }

  /** Xoá các nháp ĐANG CHỌN trên trang đang hiện (lessons #19; ≤ 50 — decisions #19). */
  deleteSelected(): void {
    const ids = this.selection.selected.map((r) => r.id);
    if (!ids.length || this.running) return;
    if (ids.length > DELETE_MAX) { this.gSnack.warn({ title: this.translate.instant('e-invoice.deleteMax', { max: DELETE_MAX }) }); return; }
    this.openConfirmDialog(this.translate.instant('e-invoice.deleteConfirmN', { n: ids.length }), async (ok: any) => {
      if (!ok) return;
      const done = await this.runCommand('delete', `delete:${[...ids].sort((a, b) => a - b).join(',')}`, { ids }, (requestId) => this.service.deleteDraft({ requestId, ids }), 'e-invoice.deleted');
      if (done) this.selection.clear();
    });
  }
}
