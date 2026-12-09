// process/declaration-process.component.ts — M7 «Xác nhận đã khai báo» (screens.yaml DeclarationProcessList, list + chọn dòng; F-07-03). Route `declaration/process`.
// Trạng thái là ô lọc cột (screens.yaml: statusChips none — «Chờ xử lý» = Đã xuất + Lỗi khi ô trống, R-07-03-6). Tìm ở TIÊU ĐỀ CỘT: Họ tên (Keyword) · Ngày giờ đến · Trạng thái · Lô xuất (ExportId).
// Menu «Hành động (N)» (bulkActions: confirm · reportError · redeclare — mỗi mục quyền riêng): mở M8 / M9 / M10 với Id của các dòng ĐANG CHỌN trên trang đang hiện (lessons #19; ≤ 100 — R-07-03-27).
// Cột tác vụ: «Xem chi tiết» (M2) · «Thử lại» (dòng Lỗi, quyền Retry) chạy NGAY không hộp (UI-07-03-3) với RequestId theo ý định riêng từng hồ sơ (lessons #22).
// Kết quả: có hồ sơ bị loại ⇒ M11 (tên lấy từ lưới, chỉ trong bộ nhớ); toàn thành công ⇒ toast «Đã xử lý N hồ sơ» (UI-07-03-5). Xong mọi lệnh ⇒ nạp lại lưới.

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction, pageBtn, rowBtn, bulkBtn, cellText, cellName, cellDateTime, cellPill, findText, findNumber, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { RequestIntent, pendingKey, readCommandOutcome } from '../../../shared/request-intent.util';
import {
  DECLARATION_PAGE_SIZE, DECLARATION_PROCESS_MAX, DECLARATION_ROLE_ACTIONS, DECLARATION_STATUS,
  DeclarationItemDTO, DeclarationProcessAction, DeclarationProcessDialogData, DeclarationProcessResultDTO, DeclarationProcessResultData,
} from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import {
  buildProcessCommand, failClosedRoleKeys, filterRangeInverted, messageText, mustStop, processFingerprint, processSelectionReason, processSummary,
} from '../declaration.util';
import { DeclarationTabsComponent } from '../parts/declaration-tabs.component';
import { DECLARATION_STATUS_PILL } from '../parts/declaration-pills';
import { DeclarationDetailComponent } from '../detail/declaration-detail.component';
import { DeclarationProcessDialogComponent } from '../process-dialog/declaration-process-dialog.component';
import { DeclarationProcessResultComponent } from '../process-result/declaration-process-result.component';

@Component({
  selector: 'app-declaration-process',
  templateUrl: './declaration-process.component.html',
  imports: [SharedModule, GEmptyStateComponent, DeclarationTabsComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationProcessComponent extends BaseMainModuleComponent<DeclarationItemDTO, DeclarationService> implements OnInit {
  override moduleName = 'Declaration';
  override tableColumnSettingKey = 'DeclarationProcess';
  override modulePrefix = 'declaration';
  override pageSizeOptions = [20, 50, 100];

  // Cột theo screens.yaml DeclarationProcessList.columns; ô chọn dòng đầu (bulkActions không rỗng). Sắp được: arrivedAt · fullName · status.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    col('fullName', { width: '200px', cell: cellName(), find: { ...findText(), param: 'keyword' } }),
    col('identificationCard', { width: '150px', sortable: false, codeLength: 14, cell: cellText() }),
    col('arrivedAt', { width: '150px', cell: cellDateTime(), find: { ...findDateRange(), param: 'arrivalDate' } }),
    col('roomCode', { width: '90px', sortable: false, codeLength: 6, cell: cellText() }),
    col('status', { cell: cellPill(DECLARATION_STATUS_PILL), find: { type: 'select', items: () => this.statusOptions, isNumber: true, multi: true, param: 'status' } }),
    col('lastExportId', { width: '110px', sortable: false, codeLength: 6, cell: cellText(), find: { ...findNumber(), param: 'exportId' } }),
    col('deadline', { width: '150px', sortable: false, cell: cellDateTime() }),
    col('declaredAt', { width: '150px', sortable: false, cell: cellDateTime() }),
    col('errorMessage', { width: '200px', sortable: false, cell: cellText('error', { wrap: true }) }),
    col('note', { width: '200px', sortable: false, cell: cellText(undefined, { wrap: true }) }),
    colAction(),
  ];

  /** Ô lọc Trạng thái: Đã xuất · Lỗi · Đã khai báo (trống = Chờ xử lý). */
  statusOptions: StatusOption[] = [];
  /** Khoảng ngày lọc ngược (chỉ lọt qua URL — ô khoảng của lõi không cho chọn Từ > Đến) ⇒ không gọi máy chủ; không vẽ chữ lỗi dưới ô lọc (UL34). */
  rangeInvalid = false;
  /** Đang gửi một lệnh (khoá menu / nút). */
  running = false;

  /** Ý định của nút «Thử lại» theo từng hồ sơ (giữ mã khi mất phản hồi). */
  private readonly retryIntents = new Map<number, RequestIntent>();
  /** Màn đã huỷ (rời trang) — dừng sau mỗi `await` (lessons #25). */
  private destroyed = false;

  /** Dựng màn trên dịch vụ khai báo và đánh dấu đã huỷ khi rời trang (dừng việc đang chờ sau mỗi `await` — lessons #25). */
  constructor(injector: Injector) {
    super(injector, DeclarationService);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
  }

  /** Cỡ trang mặc định 50 (DeclarationRules.DefaultPageSize; tối đa 100). */
  protected override get defaultPageSize(): number { return DECLARATION_PAGE_SIZE; }

  /** Dựng danh mục tĩnh đã dịch rồi chạy vòng đời lớp nền (và nạp dữ liệu phụ của màn). */
  override ngOnInit() {
    this.statusOptions = [DECLARATION_STATUS.Exported, DECLARATION_STATUS.Error, DECLARATION_STATUS.Declared].map((id) => ({ id, name: this.translate.instant(`declaration.statuses.${id}`) }));
    super.ngOnInit();
  }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, DECLARATION_ROLE_ACTIONS);
  }

  /** Khoảng ngày lọc ngược ⇒ không gọi máy chủ (giữ lưới hiện có); còn lại tải như lớp nền. */
  override searchPage(): void {
    const p = this.params as Record<string, unknown>;
    this.rangeInvalid = filterRangeInverted(p['arrivalDateFrom'], p['arrivalDateTo']);
    if (this.rangeInvalid) {
      this.isProcess.listDataTable = false;
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** GET SearchProcessing. */
  override searchPageApi(): Observable<any> {
    return this.service.searchProcessing(this.convertArrayParamsToString(this.params));
  }

  /** Đổi VAI TRÒ ⇒ bỏ ý định Thử lại của khách sạn cũ, nạp lại lưới (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    this.retryIntents.clear();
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

  /** Nút trang: «Mở xuất file» · nút chung · trợ giúp. */
  get pageActions() {
    return [
      pageBtn('file_download', this.translate.instant('declaration.process.openExport'), () => this.openExport(), { role: this.roleKey['Index'], out: true, readSafe: true }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Menu «Hành động (N)» (UI-07-03-1): Xác nhận (chính) · Báo lỗi · Khai báo lại (cuối, mục nhạy cảm). Khoá khi đang gửi. */
  get bulkActions() {
    const n = this.selection.selected.length;
    return [
      bulkBtn('verified', this.translate.instant('declaration.process.confirm', { n }), () => this.openProcess('confirm'), { role: this.roleKey['Confirm'], disabled: this.running }),
      bulkBtn('report', this.translate.instant('declaration.process.reportError'), () => this.openProcess('reportError'), { role: this.roleKey['ReportError'], disabled: this.running }),
      bulkBtn('restart_alt', this.translate.instant('declaration.process.redeclare'), () => this.openProcess('redeclare'), { role: this.roleKey['Redeclare'], disabled: this.running }),
    ];
  }

  /** Cột tác vụ: «Xem chi tiết» (Detail) · «Thử lại» (dòng Lỗi, Retry). */
  get rowActions() {
    return [
      rowBtn('visibility', (el: DeclarationItemDTO) => this.openDetail(el), {
        label: this.translate.instant('declaration.viewDetail'), tooltip: this.translate.instant('declaration.viewDetail'), role: this.roleKey['Detail'], out: true, readSafe: true,
      }),
      rowBtn('replay', (el: DeclarationItemDTO) => void this.retry(el), {
        label: this.translate.instant('declaration.process.retry'), tooltip: this.translate.instant('declaration.process.retry'), role: this.roleKey['Retry'], out: true,
        show: (el: DeclarationItemDTO) => el.status === DECLARATION_STATUS.Error,
      }),
    ];
  }

  /** M2 dùng chung — hộp chi tiết chỉ đọc `dialog-xl` (quyền Detail); đóng không tải lại lưới. */
  openDetail(row: DeclarationItemDTO | null): void {
    if (!row || !this.hasRole(this.roleKey['Detail'])) return;
    this.openEditDialogAny(DeclarationDetailComponent, row, 'dialog-xl', () => undefined);
  }

  /** «Mở xuất file» ⇒ M4. */
  openExport(): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, 'declaration', 'export']);
  }

  /** M8 / M9 / M10 với các dòng đang chọn (≤ 100). Hộp trả kết quả ⇒ M11 hoặc toast, rồi nạp lại lưới. */
  openProcess(action: Exclude<DeclarationProcessAction, 'retry'>): void {
    if (this.running) return;
    const rows = [...this.selection.selected];
    const reason = processSelectionReason(rows.length);
    if (reason) {
      this.gSnack.warn({ title: this.translate.instant(`declaration.process.select.${reason}`, { max: DECLARATION_PROCESS_MAX }) });
      return;
    }
    const names = this.namesOf(rows);
    const data: DeclarationProcessDialogData = { action, ids: rows.map((r) => r.id) };
    this.running = true;
    this.openEditDialogAny(DeclarationProcessDialogComponent, data, 'dialog-md', (result: DeclarationProcessResultDTO | null) => {
      this.running = false;
      if (result) this.showResult(action, result, names);
      else this.cdr.markForCheck();
    });
  }

  /** «Thử lại» một dòng Lỗi (K48): chạy ngay, RequestId theo ý định của hồ sơ đó. */
  async retry(row: DeclarationItemDTO): Promise<void> {
    if (this.running || !this.hasRole(this.roleKey['Retry'])) return;
    const intent = this.retryIntentOf(row.id);
    const body = buildProcessCommand('retry', [row.id], null, false, '');
    const { requestId: _unused, ...content } = body;
    const attempt = intent.next(processFingerprint('retry', content));
    const turn = this.roleContext.currentDepartment;
    this.running = true;
    try {
      const res = await firstValueFrom(this.service.process('retry', { ...body, requestId: attempt.requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
      const outcome = readCommandOutcome(res);
      if (outcome.settled) intent.settle(attempt.requestId);
      else if (outcome.rejected) intent.reject(attempt.requestId);
      const result = outcome.ok ? this.responseAdapter.payload<DeclarationProcessResultDTO>(res) : null;
      if (result) this.showResult('retry', result, this.namesOf([row]));
      else this.gSnack.error({ title: messageText(outcome.message) || this.translate.instant('declaration.process.failed') });
    } catch {
      this.gSnack.error({ title: this.translate.instant('declaration.lostResponse') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** Kết quả từng dòng: có dòng bị loại ⇒ M11; không ⇒ toast. Nạp lại lưới. */
  private showResult(action: DeclarationProcessAction, result: DeclarationProcessResultDTO, names: Record<number, string>): void {
    const summary = processSummary(result);
    if (result.isDuplicate) this.gSnack.warn({ title: this.translate.instant('declaration.process.duplicate') });
    if (summary.showDialog) {
      const data: DeclarationProcessResultData = { action, result, names };
      this.openEditDialogAny(DeclarationProcessResultComponent, data, 'dialog-lg', () => undefined);
    } else {
      this.gSnack.success({ title: this.translate.instant('declaration.process.done', { n: summary.processed }) });
    }
    this.searchPage();
  }

  /** Bảng Id → họ tên của các dòng đang hiện (chỉ trong bộ nhớ, không lưu). */
  private namesOf(rows: readonly DeclarationItemDTO[]): Record<number, string> {
    const names: Record<number, string> = {};
    for (const r of rows) names[r.id] = r.fullName ?? '';
    return names;
  }

  /** Ý định Thử lại của một hồ sơ (kho phiên theo người dùng + khách sạn + hồ sơ). */
  private retryIntentOf(id: number): RequestIntent {
    let intent = this.retryIntents.get(id);
    if (!intent) {
      intent = new RequestIntent(appSessionStorage, pendingKey('declaration', this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `retry:${id}`));
      this.retryIntents.set(id, intent);
    }
    return intent;
  }
}
