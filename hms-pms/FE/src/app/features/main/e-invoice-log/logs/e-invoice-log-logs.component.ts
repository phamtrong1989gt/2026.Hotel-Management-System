// logs/e-invoice-log-logs.component.ts — M3 «Tab Nhật ký nhà cung cấp» (screens.yaml EInvoiceLogProviderLogList; F-09-06 R-09-06-21…23). Route `e-invoice-log/logs`.
// Lưới GET LogSearchPaged (CreatedDate giảm; 20 / 10 · 20 · 50; mặc định không giới hạn thời gian — UI-09-06-14). Kết quả Tất cả · Thành công · Lỗi = ô lọc Có / Không của cột Kết quả
// (decisions #18 — controller chỉ có MỘT Count cho chip hoá đơn). Lọc ở tiêu đề cột: Thời điểm · Hoá đơn (số) · Hành động · Kết quả. `?eInvoiceId=` (menu ⋮ của M2) ⇒ lọc theo hoá đơn.
// Cột tác vụ: «Xem nội dung» (M4) — CHỈ khi dòng có payload VÀ có quyền ViewPayload (không hiện nút khoá — R-09-06-3, 23). Bấm số hoá đơn ⇒ M2.

import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  TableColumnConfig, col, colStt, colAction, rowBtn, cellText, cellDateTime2, cellPill, findText, findDateRange, findBool,
} from '@ui/base/base-main-module.component';
import { EInvoiceLogService } from '../e-invoice-log.service';
import { EInvoiceProviderLogListItemDTO, PROVIDER_ACTIONS } from '../e-invoice-log.model';
import { EInvoiceLogListBase } from '../e-invoice-log.list-base';
import { canViewPayload, invoiceFilterLabel } from '../e-invoice-log.util';
import { EInvoiceLogTabsComponent } from '../parts/e-invoice-log-tabs.component';
import { EInvoiceLogPayloadComponent } from '../payload/e-invoice-log-payload.component';

/** Pill Kết quả. */
const RESULT_PILL = {
  true: { text: 'Thành công', textKey: 'e-invoice-log.results.true', icon: 'check_circle', color: 'success' as const },
  false: { text: 'Lỗi', textKey: 'e-invoice-log.results.false', icon: 'error', color: 'error' as const },
};

/** Pill Hành động (0…8 — R-09-06-22). */
const ACTION_PILL = Object.fromEntries(PROVIDER_ACTIONS.map((a) => [a, { text: String(a), textKey: `e-invoice-log.providerActions.${a}`, color: 'info' as const }]));

@Component({
  selector: 'app-e-invoice-log-logs',
  templateUrl: './e-invoice-log-logs.component.html',
  imports: [SharedModule, GEmptyStateComponent, EInvoiceLogTabsComponent],
  providers: [EInvoiceLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceLogLogsComponent extends EInvoiceLogListBase<EInvoiceProviderLogListItemDTO> {
  override tableColumnSettingKey = 'EInvoiceLogProviderLog';

  // Cột theo screens.yaml EInvoiceLogProviderLogList (7 cột kể cả STT).
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('createdDate', { width: '170px', sortable: false, cell: cellDateTime2(), find: { ...findDateRange({ compact: true }), param: 'created' } }),
    col('invoiceDisplayNumber', { width: '140px', sortable: false, codeLength: 12, cell: cellText(), find: { ...findText(), param: 'invoiceNumber' } }),
    col('actionText', {
      field: 'action', sortable: false, cell: cellPill(ACTION_PILL),
      find: { type: 'select', param: 'action', isNumber: true, items: () => this.actionItems },
    }),
    col('attemptNo', { sortable: false, cell: cellText() }),
    col('isSuccess', { sortable: false, cell: cellPill(RESULT_PILL), find: { ...findBool({ trueLabel: 'e-invoice-log.results.true', falseLabel: 'e-invoice-log.results.false' }), param: 'isSuccess' } }),
    col('createdUserName', { width: '170px', sortable: false, cell: cellText() }),
    colAction(),
  ];

  /** Gắn dịch vụ tra cứu. */
  constructor(injector: Injector) {
    super(injector);
  }

  /** Mục ô lọc Hành động (0…8, nhãn tiếng Việt). */
  get actionItems(): { id: number; name: string }[] {
    return PROVIDER_ACTIONS.map((id) => ({ id, name: this.translate.instant(`e-invoice-log.providerActions.${id}`) }));
  }

  /** Số hoá đơn do M2 truyền theo đường dẫn (`invoiceNo`) — bỏ khỏi bộ lọc để không gửi lên LogSearchPaged. */
  private invoiceNoHint = '';

  /** Đọc `invoiceNo` trên đường dẫn rồi bỏ khỏi bộ lọc. */
  override initParams(): void {
    super.initParams();
    const p = this.params as Record<string, unknown>;
    this.invoiceNoHint = typeof p['invoiceNo'] === 'string' ? (p['invoiceNo'] as string) : '';
    delete p['invoiceNo'];
  }

  /** Đang lọc theo MỘT hoá đơn (mở từ menu ⋮ của M2). */
  get invoiceFilter(): number | null {
    const v = Number((this.params as Record<string, unknown>)['eInvoiceId']);
    return Number.isInteger(v) && v > 0 ? v : null;
  }

  /** Số hoá đơn đang xem nhật ký: số do M2 truyền; không có thì lấy ở dòng đầu của lưới; chưa biết ⇒ «…» (KHÔNG hiện Id nội bộ). */
  get invoiceFilterNo(): string { return invoiceFilterLabel(this.invoiceNoHint, this.listData); }

  /** Bỏ lọc theo hoá đơn. */
  clearInvoiceFilter(): void {
    delete (this.params as Record<string, unknown>)['eInvoiceId'];
    this.invoiceNoHint = '';
    this.search();
  }

  /** GET LogSearchPaged. */
  override searchPageApi(): Observable<any> {
    return this.service.logSearchPaged(this.convertArrayParamsToString(this.params));
  }

  /** Nút trên thanh đầu trang: nút chung + trợ giúp. */
  get pageActions() {
    return [...this.basePageActions, this.baseHelpAction];
  }

  /** Cột tác vụ: «Xem nội dung» chỉ khi dòng có payload VÀ có quyền ViewPayload. */
  get rowActions() {
    const label = this.translate.instant('e-invoice-log.viewPayload');
    return [rowBtn('data_object', (el: EInvoiceProviderLogListItemDTO) => this.openPayload(el), {
      label, tooltip: label, role: this.roleKey['ViewPayload'], readSafe: true,
      show: (el: EInvoiceProviderLogListItemDTO) => canViewPayload(el, this.hasRole(this.roleKey['ViewPayload'])),
    })];
  }

  /** M4 — nội dung gửi và nhận (dialog-xl). */
  openPayload(row: EInvoiceProviderLogListItemDTO): void {
    if (!canViewPayload(row, this.hasRole(this.roleKey['ViewPayload']))) return;
    this.openEditDialogAny(EInvoiceLogPayloadComponent, row, 'dialog-xl', () => undefined);
  }
}
