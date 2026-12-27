// e-invoice-log.component.ts — M1 «Tab Hoá đơn» (screens.yaml EInvoiceLogInvoiceList; F-09-06 R-09-06-4…12, 41, 43). Route `e-invoice-log` (= RouterLink sso-119).
// Lưới GET SearchPaged (CreatedDate giảm; 20 / 10 · 20 · 50) + hàng chip Trạng thái (Tất cả + 6 trạng thái, số đếm GET Count theo khách sạn — R-09-06-41).
// Cụm phải hàng chip: «Quá thời hạn lưu (N)» (ẩn khi N = 0 — R-09-06-9) · «Hoá đơn cần xem lại» (hộp M7) · «Xóa bộ lọc». Lọc ở tiêu đề cột: Số hoá đơn · Người mua · Ngày hoá đơn · Môi trường;
// cột ẩn mặc định Số đơn (mã đặt phòng) và Loại hoá đơn có ô lọc khi bật cột. Dòng: «Xem» (M2). CHỈ ĐỌC — không Thêm / Xuất / Lịch sử (UI-09-06-12).
// Mở bằng đường dẫn: `?id=` (+ `support=1` cho hoá đơn Đã điều chỉnh) ⇒ mở ngay hộp chi tiết; `?nightCheckFilter=…` ⇒ lưới đã lọc (R-09-06-10).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { StatusOption } from '@ui/status-chips';
import {
  TableColumnConfig, col, colStt, colAction, rowBtn, cellText, cellName, cellDate, cellPill, findText, findDateRange,
} from '@ui/base/base-main-module.component';
import { EINVOICE_STATUS } from '../e-invoice/e-invoice.model';
import { EINVOICE_ENV_PILL, EINVOICE_STATUS_PILL } from '../e-invoice/parts/e-invoice-pills';
import { EInvoiceLogService } from './e-invoice-log.service';
import { EInvoiceLogContextDTO, EInvoiceLogListItemDTO, EInvoiceNightCheckValue, NIGHT_CHECK } from './e-invoice-log.model';
import { EInvoiceLogListBase } from './e-invoice-log.list-base';
import { applyNightCheck, dayBounds, mustStop, nightCheckActive, NIGHT_PARAM_KEYS } from './e-invoice-log.util';
import { EInvoiceLogTabsComponent } from './parts/e-invoice-log-tabs.component';
import { EInvoiceLogNightCheckComponent } from './night-check/e-invoice-log-night-check.component';

/** Thứ tự chip (UI-09-06-2): Nháp · Đã ký · Đã phát hành · Đã điều chỉnh · Đã thay thế · Đã huỷ. */
const STATUS_ORDER = [EINVOICE_STATUS.Draft, EINVOICE_STATUS.Signed, EINVOICE_STATUS.Issued, EINVOICE_STATUS.Adjusted, EINVOICE_STATUS.Replaced, EINVOICE_STATUS.Cancelled];

/** Pill Loại hoá đơn (0 GTGT · 1 Bán hàng). */
const INVOICE_TYPE_PILL = {
  0: { text: 'Hoá đơn GTGT', textKey: 'e-invoice.invoiceTypes.0', color: 'info' as const },
  1: { text: 'Hoá đơn bán hàng', textKey: 'e-invoice.invoiceTypes.1', color: 'muted' as const },
};

@Component({
  selector: 'app-e-invoice-log',
  templateUrl: './e-invoice-log.component.html',
  imports: [SharedModule, GEmptyStateComponent, EInvoiceLogTabsComponent],
  providers: [EInvoiceLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceLogComponent extends EInvoiceLogListBase<EInvoiceLogListItemDTO> implements OnInit {
  override tableColumnSettingKey = 'EInvoiceLogInvoice';

  /** Ngữ cảnh màn (ngày D, thời hạn lưu, số quá hạn lưu) — null khi chưa tải / lỗi. */
  ctx: EInvoiceLogContextDTO | null = null;
  /** Đã có kết quả của GetContext (kể cả lỗi) — thẻ «Quá thời hạn lưu» giữ chỗ vô hình tới lúc này (dev 2026-12-24: không chèn muộn làm hàng chip nhảy). */
  ctxLoaded = false;
  statusOptions: StatusOption[] = [];

  /** Mở chi tiết ngay sau khi vào màn (đường dẫn `?id=`). */
  private pendingOpen: { id: number; support: boolean } | null = null;

  // Cột theo screens.yaml EInvoiceLogInvoiceList (8 cột hiện kể cả STT — UI-09-06-3; tiền ⇒ ô `price` của lõi, số tự căn phải).
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('displayNumber', { width: '130px', sortable: false, codeLength: 12, cell: cellText(), find: { ...findText(), param: 'invoiceNumber' } }),
    col('status', { sortable: false, cell: cellPill(EINVOICE_STATUS_PILL) }),
    col('invoiceDate', { width: '120px', cell: cellDate(), find: { ...findDateRange({ compact: true }), param: 'invoiceDate' } }),
    col('legalInvoiceDate', { hidden: true, width: '120px', cell: cellDate() }),
    col('buyerName', { width: '220px', sortable: false, cell: cellName(), find: { ...findText(), param: 'buyer' } }),
    col('totalAmount', { width: '140px', cell: { type: 'price' } }),   // tổng tiền, không phải số dư ⇒ không tô màu (A-237)
    col('providerEnvironment', {
      sortable: false, cell: cellPill(EINVOICE_ENV_PILL),
      find: { type: 'select', param: 'providerEnvironment', isNumber: true, items: () => this.environmentItems },
    }),
    col('templateNo', { width: '100px', hidden: true, sortable: false, codeLength: 8, cell: cellText() }),
    col('seriesSymbol', { width: '100px', hidden: true, sortable: false, codeLength: 8, cell: cellText() }),
    col('orderCount', { width: '110px', hidden: true, sortable: false, cell: cellText(), find: { ...findText(), param: 'bookingReference' } }),
    col('billCount', { width: '80px', hidden: true, sortable: false, cell: cellText() }),
    col('relationText', { width: '180px', hidden: true, sortable: false, cell: cellText() }),
    col('cancelledByName', { width: '150px', hidden: true, sortable: false, cell: cellText() }),
    col('invoiceType', {
      hidden: true, sortable: false, cell: cellPill(INVOICE_TYPE_PILL),
      find: { type: 'select', param: 'invoiceType', isNumber: true, items: () => this.invoiceTypeItems },
    }),
    colAction(),
  ];

  /** Gắn dịch vụ, bật hàng chip Trạng thái (chọn nhiều — GET Count theo khách sạn). */
  constructor(injector: Injector) {
    super(injector);
    this.filterIgnoreKeys = ['status'];
    this.initStatusChips({ param: 'status', multi: true, highlightMulti: true, order: STATUS_ORDER }, () => this.statusOptions, () => this.service.count());
  }

  /** Danh mục chip đã dịch, vòng đời lớp nền, nạp ngữ cảnh rồi mở hộp chi tiết của FixLink (nếu có). */
  override ngOnInit(): void {
    this.statusOptions = STATUS_ORDER.map((id) => ({ id, name: this.translate.instant(`e-invoice.statuses.${id}`) }));
    super.ngOnInit();
    void this.loadContext();
    const open = this.pendingOpen;
    this.pendingOpen = null;
    if (open) this.openDetail({ id: open.id }, open.support);
  }

  /** Đọc `id` / `support` trên đường dẫn rồi bỏ khỏi bộ lọc (không gửi lên SearchPaged). */
  override initParams(): void {
    super.initParams();
    const p = this.params as Record<string, unknown>;
    const id = Number(p['id']);
    if (Number.isInteger(id) && id > 0) this.pendingOpen = { id, support: String(p['support'] ?? '') === '1' };
    delete p['id'];
    delete p['support'];
  }

  /** Đổi khách sạn ⇒ nạp lại ngữ cảnh + lưới. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account') void this.loadContext();
  }

  /** Mục ô lọc Môi trường (Thử · Thật). */
  get environmentItems(): { id: number; name: string }[] {
    return [0, 1].map((id) => ({ id, name: this.translate.instant(`e-invoice.environments.${id}`) }));
  }

  /** Mục ô lọc Loại hoá đơn (GTGT · Bán hàng). */
  get invoiceTypeItems(): { id: number; name: string }[] {
    return [0, 1].map((id) => ({ id, name: this.translate.instant(`e-invoice.invoiceTypes.${id}`) }));
  }

  /** GET SearchPaged (mảng ⇒ chuỗi phẩy). */
  override searchPageApi(): Observable<any> {
    return this.service.searchPaged(this.convertArrayParamsToString(this.params));
  }

  /** Nạp ngữ cảnh (GET GetContext). */
  async loadContext(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.context());
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      this.ctx = res?.status ? (res.data ?? null) : null;
    } catch {
      this.ctx = null;
    }
    this.ctxLoaded = true;
    this.cdr.markForCheck();
  }

  /** Số hoá đơn quá thời hạn lưu (thẻ ẩn khi 0 — R-09-06-9). */
  get retentionCount(): number { return this.ctx?.retentionExpiredCount ?? 0; }
  /** Đang lọc Hết thời hạn lưu. */
  get retentionActive(): boolean { return String((this.params as Record<string, unknown>)['retentionExpired'] ?? '') === 'true'; }
  /** Đang lọc «Hoá đơn cần xem lại». */
  get nightActive(): boolean { return nightCheckActive(this.params as Record<string, unknown>); }

  /** Bấm thẻ «Quá thời hạn lưu (N)»: bật / tắt bộ lọc Hết thời hạn lưu (R-09-06-9). */
  toggleRetention(): void {
    const p = this.params as Record<string, unknown>;
    if (this.retentionActive) delete p['retentionExpired'];
    else p['retentionExpired'] = true;
    this.search();
  }

  /** «Hoá đơn cần xem lại» ⇒ hộp M7 (giá trị đang lọc, hoặc mặc định của ngữ cảnh); Áp dụng ⇒ ghi vào bộ lọc rồi tìm lại. */
  openNightCheck(): void {
    const p = this.params as Record<string, unknown>;
    // Hai mốc mặc định là mốc của NGÀY D đang chọn (R-09-06-10) — mốc đã có trong bộ lọc thì giữ.
    const day = this.nightActive ? ((p['nightCheckDate'] as string) ?? this.ctx?.nightCheckDate ?? null) : (this.ctx?.nightCheckDate ?? null);
    const bounds = dayBounds(day);
    const current: EInvoiceNightCheckValue = this.nightActive
      ? { nightCheckFilter: Number(p['nightCheckFilter']), nightCheckDate: day, signedFrom: (p['signedFrom'] as string) ?? bounds.signedFrom, signedTo: (p['signedTo'] as string) ?? bounds.signedTo }
      : { nightCheckFilter: NIGHT_CHECK.None, nightCheckDate: day, ...bounds };
    this.openEditDialogAny(EInvoiceLogNightCheckComponent, { value: current, context: this.ctx }, 'dialog-md', (result: EInvoiceNightCheckValue | null) => {
      if (!result) return;
      const next = applyNightCheck(this.params as Record<string, unknown>, result);
      for (const k of NIGHT_PARAM_KEYS) delete (this.params as Record<string, unknown>)[k];
      Object.assign(this.params, next);
      this.search();
    });
  }

  /** Nút trên thanh đầu trang: chỉ nút chung + trợ giúp (không Thêm / Xuất / Lịch sử — UI-09-06-12). */
  get pageActions() {
    return [...this.basePageActions, this.baseHelpAction];
  }

  /** Cột tác vụ: «Xem» (M2, quyền Detail). */
  get rowActions() {
    const label = this.translate.instant('e-invoice-log.view');
    return [rowBtn('visibility', (el: EInvoiceLogListItemDTO) => this.openDetail(el), { label, tooltip: label, role: this.roleKey['Detail'], readSafe: true })];
  }
}
