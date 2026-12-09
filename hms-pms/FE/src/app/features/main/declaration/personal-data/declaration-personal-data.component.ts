// personal-data/declaration-personal-data.component.ts — M13 «Đã dọn» · M14 «Chờ dọn khi hết thời hạn lưu» · M15 «Hết thời hạn lưu» (screens.yaml DeclarationClearedList / DeclarationPendingErasureList /
// DeclarationRetentionExpiredList — list CHỈ ĐỌC; F-07-06). MỘT component, ba route `declaration/personal-data`, `…/pending`, `…/expired` (route data `view` = 0 / 1 / 2 — SearchPersonalData.View).
// KHÔNG họ tên / số giấy tờ (DTO không mang). KHÔNG nút trên dòng, KHÔNG hộp xem, KHÔNG Xuất / Nhập / Lịch sử (UI-07-06-4, -7). Phần xử lý (ẩn danh hoá, gộp khách, K50) là CHỖ CẮM ở BE (DEV CHỐT 3).
// Đã dọn: lọc Mã khách + khoảng Thời điểm dọn (Từ > Đến ⇒ chặn gọi — UI-07-06-2; ô khoảng của lõi không cho chọn, chỉ lọt qua URL ⇒ KHÔNG vẽ chữ lỗi dưới ô lọc, UL34). Hai thẻ còn lại: máy chủ chỉ lọc theo thẻ ⇒ KHÔNG hàng tìm ở cột (FIND-NA; screens.yaml filters: []).

import { ChangeDetectionStrategy, Component, Injector, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, cellText, cellDate, cellDateTime, cellPill, findNumber, findDateRange } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { DECLARATION_PAGE_SIZE, DECLARATION_PERSONAL_VIEW, DECLARATION_ROLE_ACTIONS, DeclarationPersonalDataItemDTO } from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { failClosedRoleKeys, filterRangeInverted } from '../declaration.util';
import { DeclarationPage, DeclarationTabsComponent } from '../parts/declaration-tabs.component';
import { DECLARATION_STATUS_PILL } from '../parts/declaration-pills';

/** Cột chung đầu bảng: STT · Mã hồ sơ · Mã khách (lọc số ở thẻ Đã dọn). */
function leadColumns(customerFind: boolean): TableColumnConfig[] {
  return [
    colStt(),
    col('id', { label: 'declaration.personal.id', width: '100px', sortable: false, codeLength: 8, cell: cellText() }),
    col('customerId', { label: 'declaration.personal.customerId', width: '110px', sortable: false, codeLength: 8, cell: cellText(), ...(customerFind ? { find: { ...findNumber(), param: 'customerId' } } : {}) }),
  ];
}

/** Cột theo thẻ (screens.yaml M13 / M14 / M15 + cột Trạng thái của F-07-06). */
export function personalColumns(view: number): TableColumnConfig[] {
  const status = col('status', { label: 'declaration.status', sortable: false, cell: cellPill(DECLARATION_STATUS_PILL) });
  const arrived = col('arrivedAt', { label: 'declaration.arrivedAt', width: '150px', sortable: false, cell: cellDateTime() });
  if (view === DECLARATION_PERSONAL_VIEW.PendingErasure) {
    return [...leadColumns(false), arrived, status,
      col('erasureRequestedAt', { label: 'declaration.personal.erasureRequestedAt', width: '150px', sortable: false, cell: cellDateTime() }),
      col('retentionDueDate', { label: 'declaration.personal.retentionDueDate', width: '130px', sortable: false, cell: cellDate() })];
  }
  if (view === DECLARATION_PERSONAL_VIEW.RetentionExpired) {
    return [...leadColumns(false), arrived, status,
      col('yearsStored', { label: 'declaration.personal.yearsStored', width: '110px', sortable: false, cell: cellText() })];
  }
  return [...leadColumns(true),
    col('bookingReference', { label: 'declaration.bookingReference', width: '140px', sortable: false, codeLength: 14, cell: cellText() }),
    arrived, status,
    col('personalDataClearedAt', { label: 'declaration.personal.clearedAt', width: '150px', sortable: false, cell: cellDateTime(), find: { ...findDateRange(), param: 'date' } })];
}

@Component({
  selector: 'app-declaration-personal-data',
  templateUrl: './declaration-personal-data.component.html',
  imports: [SharedModule, GEmptyStateComponent, DeclarationTabsComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationPersonalDataComponent extends BaseMainModuleComponent<DeclarationPersonalDataItemDTO, DeclarationService> implements OnInit {
  override moduleName = 'Declaration';
  override modulePrefix = 'declaration';

  /** Thẻ đang mở (route data `view`). */
  readonly view: number;
  /** Màn của hàng tab. */
  readonly page: DeclarationPage;
  /** Khoảng Thời điểm dọn ngược (chỉ lọt qua URL — ô khoảng của lõi không cho chọn Từ > Đến) ⇒ không gọi máy chủ; không vẽ chữ lỗi dưới ô lọc (UL34). */
  rangeInvalid = false;

  /** Gắn service (+ dialogRef với hộp) vào lớp nền; dựng dữ liệu hiển thị từ dữ liệu mở màn / hộp. */
  constructor(injector: Injector) {
    super(injector, DeclarationService);
    const raw = Number(injector.get(ActivatedRoute).snapshot.data?.['view'] ?? 0);
    this.view = raw === 1 || raw === 2 ? raw : 0;
    this.page = this.view === 1 ? 'personalPending' : this.view === 2 ? 'personalExpired' : 'personalCleared';
    this.tableColumnSettingKey = `DeclarationPersonal${this.view}`;
    this.columnConfigs = personalColumns(this.view);
  }

  /** Cỡ trang mặc định 50 (DeclarationRules.DefaultPageSize; tối đa 100). */
  protected override get defaultPageSize(): number { return DECLARATION_PAGE_SIZE; }

  /** Thẻ Đã dọn có hàng tìm ở cột; hai thẻ còn lại không. */
  get hasFindRow(): boolean { return this.view === DECLARATION_PERSONAL_VIEW.Cleared; }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, DECLARATION_ROLE_ACTIONS);
  }

  /** Khoảng ngày lọc ngược ⇒ không gọi máy chủ (giữ lưới hiện có); còn lại tải như lớp nền. */
  override searchPage(): void {
    const p = this.params as Record<string, unknown>;
    this.rangeInvalid = filterRangeInverted(p['dateFrom'], p['dateTo']);
    if (this.rangeInvalid) {
      this.isProcess.listDataTable = false;
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** GET SearchPersonalData với View của thẻ (thẻ không phải Đã dọn chỉ gửi phân trang). */
  override searchPageApi(): Observable<any> {
    const p = this.convertArrayParamsToString(this.params) as Record<string, unknown>;
    const query: Record<string, unknown> = { view: this.view, pageIndex: p['pageIndex'] ?? 1, pageSize: p['pageSize'] ?? DECLARATION_PAGE_SIZE };
    if (this.hasFindRow) for (const k of ['customerId', 'dateFrom', 'dateTo']) if (p[k] !== undefined && p[k] !== null && p[k] !== '') query[k] = p[k];
    return this.service.searchPersonalData(query);
  }

  /** Đổi VAI TRÒ (khách sạn khác — lessons #25) ⇒ nạp lại lưới của khách sạn mới. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.search();
  }

  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của một cột ở hàng lọc (`param` của cột — lessons #23). */
  findKey(col: any): string { return col?.find?.param || this.getParamKey(col); }

  /** Ghi giá trị một ô lọc vào `params` (khoảng ngày ngược do `searchPage` chặn). */
  setFindValue(col: any, value: unknown): void {
    const p = this.params as Record<string, unknown>;
    p[this.findKey(col)] = value;
  }

  /** Nút trang: nút chung + trợ giúp (không Lịch sử — UI-07-06-7). */
  get pageActions() {
    return [...this.basePageActions, this.baseHelpAction];
  }

  /** Khoá i18n câu rỗng theo thẻ. */
  get emptyKey(): string { return `declaration.personal.empty${this.view}`; }
}
