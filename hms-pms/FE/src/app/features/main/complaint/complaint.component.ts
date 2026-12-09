// complaint.component.ts — M15 «Danh sách khiếu nại» (screens.yaml ComplaintList, list; F-13-04 R-13-04-2…16, UI-13-04-1…7). Route `complaint` (menu «Nghiệp vụ ▸ Lễ tân ▸ Khiếu nại»).
// Dải ba thẻ đếm (Summary — KHÔNG theo bộ lọc, luôn đủ ba ô, mặc định 0, bấm được ⇒ đặt bộ lọc). Hàng chip Trạng thái CHỌN NHIỀU, «Chưa xử lý xong» = chọn sẵn Mới ghi nhận + Đang xử lý (decisions #17).
// Tìm / lọc ở TIÊU ĐỀ CỘT (L4): Mã đặt phòng (keyword) · Ngày ghi nhận (khoảng) · Loại · Mức độ · Trạng thái · Người phụ trách (Tất cả / Chưa phân công / Tôi / từng người) · Số tiền đền bù (Có / Đã huỷ / Không).
// Bấm đúp / «Xem chi tiết» ⇒ M9 (quyền Detail). «Ghi khiếu nại» ⇒ M1 (quyền Create). KHÔNG Xuất / Nhập Excel / Xoá / hàng loạt (UI-13-04-6).
import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, rowBtn, cellText, cellDate, cellPill, findText, findDateRange,
} from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { formatMoneyVi } from '@core/utils/money.util';
import {
  COMPLAINT_COMPENSATION_FILTER, COMPLAINT_KEYWORD_MAX, COMPLAINT_PAGE_SIZE, COMPLAINT_PAGE_SIZES, COMPLAINT_ROLE_ACTIONS, COMPLAINT_SEVERITY_KEYS, COMPLAINT_STATUS_ORDER, COMPLAINT_UNASSIGNED,
  ComplaintCategoryOptionDTO, ComplaintItemDTO, ComplaintSummaryDTO, ComplaintUserOptionDTO,
} from './complaint.model';
import { ComplaintService } from './complaint.service';
import { COMPLAINT_SEVERITY_PILL, COMPLAINT_STATUS_PILL } from './complaint.pills';
import { activeFilterCount, defaultStatusParam, statusKey, tileParams, toSearchQuery } from './complaint.util';
import { ComplaintDetailComponent } from './detail/complaint-detail.component';
import { ComplaintEditComponent } from './edit/complaint-edit.component';

@Component({
  selector: 'app-complaint',
  templateUrl: './complaint.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [ComplaintService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ComplaintComponent extends BaseMainModuleComponent<ComplaintItemDTO, ComplaintService> implements OnInit {
  override moduleName = 'Complaint';                 // = id adm.RoleController (script sso-104)
  override tableColumnSettingKey = 'Complaint';
  override modulePrefix = 'complaint';

  // Cột theo screens.yaml ComplaintList.columns. Máy chủ chỉ sắp Id · CreatedDate · Severity · Status (ComplaintService._sortableFields) ⇒ cột khác `sortable: false`.
  // `param` BẮT BUỘC ở ô lọc khác khoá cột (lessons #23): Mã đặt phòng ⇒ keyword; Loại ⇒ complaintCategoryId; Số tiền đền bù ⇒ compensation; Người phụ trách tự vẽ ở #findTpl (assignedUserId).
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { width: '100px', codeLength: 8, cell: cellText('strong') }),
    col('createdDate', { width: '150px', cell: cellDate(), find: findDateRange() }),
    col('bookingReference', { width: '180px', sortable: false, codeLength: 16, cell: cellText(), find: { ...findText({ maxLength: COMPLAINT_KEYWORD_MAX }), param: 'keyword' } }),
    col('roomCode', { width: '110px', sortable: false, codeLength: 6, cell: cellText() }),
    col('complaintCategoryId', { width: '170px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.categoryOptions, isNumber: true, param: 'complaintCategoryId' } }),
    col('severity', { cell: cellPill(COMPLAINT_SEVERITY_PILL), find: { type: 'select', items: () => this.severityOptions, isNumber: true, param: 'severity' } }),
    col('status', { cell: cellPill(COMPLAINT_STATUS_PILL), find: { type: 'select', items: () => this.statusOptions, isNumber: true, multi: true, param: 'status' } }),
    col('currentRoomCode', { width: '120px', sortable: false, codeLength: 6, hidden: true, cell: cellText() }),
    col('assignedUserId', { width: '180px', sortable: false, hidden: true, cell: cellText(), find: { type: 'select', items: () => this.assigneeOptions, isNumber: false, param: 'assignedUserId' } }),
    col('compensationAmount', { width: '150px', sortable: false, hidden: true, cell: cellText(), find: { type: 'select', items: () => this.compensationOptions, isNumber: true, param: 'compensation' } }),
    col('createdUser', { width: '170px', sortable: false, hidden: true, cell: cellText() }),
    colAction(),
  ];

  /** Phân trang 10 · 20 · 50 (F-13-04 M1). */
  override pageSizeOptions = COMPLAINT_PAGE_SIZES;

  /** Danh mục ô lọc (dịch sẵn). */
  statusOptions: StatusOption[] = [];
  severityOptions: StatusOption[] = [];
  compensationOptions: StatusOption[] = [];
  categoryOptions: { id: number; name: string }[] = [];
  /** Người phụ trách: Chưa phân công ('0') · Tôi · từng người (20 người đầu của lõi — GAP: ô lọc select-api không có mục cố định); ô trống = Tất cả. */
  assigneeOptions: { id: string; name: string }[] = [];

  /** Ba thẻ đếm — giữ số cũ khi tải lại; lỗi ⇒ giữ ô + «Thử lại» (L6). */
  summary: ComplaintSummaryDTO | null = null;
  summaryLoading = false;
  summaryError = false;

  /**
   * Máy chủ TỪ CHỐI bộ lọc (khoảng ngày ngược / chuỗi tìm > 100 lọt qua URL — R-13-04-7, -11; quá trần 1.000 khiếu nại có đền bù) ⇒ câu của máy chủ ở VÙNG RỖNG của lưới (lõi),
   * hàng tìm vẫn còn để sửa. Ô Mã đặt phòng không gõ được quá 100 (`findText({ maxLength })`). KHÔNG chặn lặng lẽ phía FE, KHÔNG chữ lỗi dưới ô lọc (kinds/list.md «Lỗi của ô lọc», UL34).
   */
  protected override showSearchRejection = true;

  private summarySub?: Subscription;
  private optionsSub?: Subscription;
  private readonly destroyRef: DestroyRef;

  /** Gắn service, bật hàng chip Trạng thái (chọn NHIỀU, thứ tự 0 · 2 · 1 — đếm qua GET Count) và bỏ chip khỏi «Xóa bộ lọc (n)». */
  constructor(injector: Injector) {
    super(injector, ComplaintService);
    this.destroyRef = injector.get(DestroyRef);
    this.filterIgnoreKeys = ['status'];
    this.initStatusChips({ param: 'status', multi: true, highlightMulti: true, order: COMPLAINT_STATUS_ORDER }, () => this.statusOptions, (p) => this.service.count(toSearchQuery(p).query));
  }

  /** Cỡ trang mặc định 20. */
  protected override get defaultPageSize(): number { return COMPLAINT_PAGE_SIZE; }

  /** Dựng danh mục tĩnh đã dịch, chạy vòng đời lớp nền, nạp thẻ đếm + danh mục ô lọc. */
  override ngOnInit() {
    this.statusOptions = COMPLAINT_STATUS_ORDER.map((id) => ({ id, name: this.translate.instant(`complaint.statusName.${statusKey(id)}`) }));
    this.severityOptions = Object.keys(COMPLAINT_SEVERITY_KEYS).map((k) => ({ id: Number(k), name: this.translate.instant(`complaint.severityName.${COMPLAINT_SEVERITY_KEYS[Number(k)]}`) }));
    this.compensationOptions = [COMPLAINT_COMPENSATION_FILTER.Active, COMPLAINT_COMPENSATION_FILTER.Cancelled, COMPLAINT_COMPENSATION_FILTER.None]
      .map((id) => ({ id, name: this.translate.instant(`complaint.compensationFilter.${id}`) }));
    this.assigneeOptions = this.fixedAssignees([]);
    super.ngOnInit();
    this.loadSummary();
    this.loadOptions();
  }

  /** FAIL-CLOSED quyền (RD-75): hành động khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    const keys = this.roleKey as Record<string, string | number>;
    if (declared) for (const a of COMPLAINT_ROLE_ACTIONS) keys[a] ??= `__no-role-${a}__`;
  }

  /** Sau khi đọc URL: chưa có tham số Trạng thái ⇒ chọn sẵn «Chưa xử lý xong» (R-13-04-3; decisions #17). */
  override initParams() {
    const p = this.params as Record<string, unknown>;
    if (p['status'] === undefined) p['status'] = defaultStatusParam();
  }

  /** «Xóa bộ lọc»: mọi bộ lọc về mặc định — chip «Chưa xử lý xong», trang 1, cỡ 20 (F-13-04 bước 6). */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: this.defaultPageSize, status: defaultStatusParam() };
    this.searchPage();
  }

  /** Gọi SearchPaged bằng tham số đã dựng (`status` là MẢNG ⇒ lặp khoá); máy chủ từ chối bộ lọc ⇒ lõi hiện câu ở vùng rỗng ({@link showSearchRejection}). */
  override searchPageApi(): Observable<any> {
    return this.service.searchPaged(toSearchQuery(this.params as Record<string, unknown>).query);
  }

  /** Đổi khách sạn / tài khoản (lessons #25): nạp lại thẻ đếm, danh mục và lưới; đổi tài khoản ⇒ bộ lọc mặc định. */
  protected override onContextChanged(change: ContextChange): void {
    this.summary = null;
    if (change.kind === 'account') this.setDefaultFind(); else this.search();
    this.loadSummary();
    this.loadOptions();
  }

  /** Mã người đang đăng nhập (mục «Tôi», thẻ «Giao cho tôi»). */
  get me(): number | null {
    const id = Number(this.roleContext.accountInfo?.id ?? this.accountInfo?.id);
    return Number.isInteger(id) && id > 0 ? id : null;
  }

  /** Số bộ lọc đang bật ngoài chip (nút «Xóa bộ lọc (n)» chỉ hiện khi > 0 — UI-13-04-5). */
  get filterCount(): number { return activeFilterCount(this.params as Record<string, unknown>); }

  /** Chip trạng thái đang lọc (rỗng do lọc kể cả bộ lọc mặc định ⇒ câu «Không có khiếu nại khớp bộ lọc»). */
  get filtered(): boolean { return this.hasActiveFilter || !!(this.params as Record<string, unknown>)['status']; }

  /** Nạp ba thẻ đếm (giữ số cũ khi đang tải; lỗi ⇒ cờ lỗi + «Thử lại»). Thiếu quyền Index thì không gọi. */
  loadSummary(): void {
    if (!this.hasRole(this.roleKey['Index'])) return;
    this.summarySub?.unsubscribe();
    this.summaryLoading = true;
    this.summaryError = false;
    const turn = this.roleContext.currentDepartment;
    this.summarySub = this.service.summary().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (turn !== this.roleContext.currentDepartment) return;
        const ok = this.responseAdapter.mutation(res).ok;
        if (ok) this.summary = this.responseAdapter.payload<ComplaintSummaryDTO>(res) ?? null;
        this.summaryError = !ok;
        this.summaryLoading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.summaryError = true; this.summaryLoading = false; this.cdr.markForCheck(); },
    });
  }

  /** Nạp danh mục ô lọc: Loại (CategoryOptions — kể cả loại đã Ngừng còn được tham chiếu) và 20 người dùng đầu của lõi (SearchAssignees). */
  private loadOptions(): void {
    if (!this.hasRole(this.roleKey['Index'])) return;
    this.optionsSub?.unsubscribe();
    const turn = this.roleContext.currentDepartment;
    this.optionsSub = new Subscription();
    this.optionsSub.add(this.service.categoryOptions().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (turn !== this.roleContext.currentDepartment) return;
        const list = this.responseAdapter.payload<ComplaintCategoryOptionDTO[]>(res) ?? [];
        this.categoryOptions = list.map((c) => ({ id: c.id, name: c.status ? c.name : `${c.name} (${this.translate.instant('complaint.categoryInactive')})` }));
        this.cdr.markForCheck();
      },
    }));
    this.optionsSub.add(this.service.searchAssignees('').pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        if (turn !== this.roleContext.currentDepartment) return;
        this.assigneeOptions = this.fixedAssignees(this.responseAdapter.payload<ComplaintUserOptionDTO[]>(res) ?? []);
        this.cdr.markForCheck();
      },
    }));
  }

  /** Danh sách ô lọc Người phụ trách (ô trống = Tất cả): Chưa phân công (0) · Tôi · từng người (bỏ trùng «Tôi»). */
  private fixedAssignees(users: ComplaintUserOptionDTO[]): { id: string; name: string }[] {
    const me = this.me;
    const head = [{ id: String(COMPLAINT_UNASSIGNED), name: this.translate.instant('complaint.unassigned') }];
    if (me !== null) head.push({ id: String(me), name: this.translate.instant('complaint.filter.me') });
    return [...head, ...users.filter((u) => u.id !== me).map((u) => ({ id: String(u.id), name: u.displayName }))];
  }

  /** Bấm một thẻ đếm ⇒ đặt bộ lọc tương ứng (UI-13-04-2) rồi tải lại. */
  applyTile(tile: 'open' | 'high' | 'mine'): void {
    this.params = tileParams(tile, this.me, this.defaultPageSize);
    this.searchPage();
  }

  /** Ô lọc đóng danh sách / Enter ⇒ tìm. */
  readonly runSearch = (): void => this.search();

  /** Tên tham số lọc của một cột ở hàng lọc. */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }

  /** Ghi giá trị một ô lọc (rỗng ⇒ bỏ tham số). */
  setFindValue(column: any, value: unknown): void {
    const p = this.params as Record<string, unknown>;
    const key = this.findKey(column);
    if (value === null || value === undefined || value === '') delete p[key]; else p[key] = value;
  }

  /** Số tiền đền bù (giá trị tuyệt đối, nguyên đồng). */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(Math.abs(value), { maxDecimals: 0 }); }

  /** Nút trang: Ghi khiếu nại (Create, chính) · Lịch sử · nút chung · trợ giúp. KHÔNG Xuất / Nhập Excel (UI-13-04-6). */
  get pageActions() {
    return [
      pageBtn('add_comment', this.translate.instant('complaint.add'), () => this.openCreate(), { role: this.roleKey['Create'], primary: true }),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Cột tác vụ: «Xem chi tiết» (Detail) + ⋮ «Lịch sử». */
  get rowActions() {
    return [
      rowBtn('visibility', (el: ComplaintItemDTO) => this.openDetail(el), {
        label: this.translate.instant('complaint.viewDetail'), tooltip: this.translate.instant('complaint.viewDetail'), role: this.roleKey['Detail'], out: true, readSafe: true,
      }),
      this.historyRowAction,
    ];
  }

  /** M1 «Ghi khiếu nại» (quyền Create): ghi xong ⇒ nạp lại lưới + thẻ đếm rồi mở chi tiết khiếu nại vừa ghi (UI-13-01-3). */
  openCreate(): void {
    if (!this.hasRole(this.roleKey['Create'])) return;
    this.dialog.open(ComplaintEditComponent, {
      data: {
        mode: 'create', complaint: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey,
        onChanged: () => this.refreshAll(),
        onCreated: (id: number) => { this.refreshAll(); if (id > 0) this.openDetail({ id } as ComplaintItemDTO); },
      },
      autoFocus: false, panelClass: ['dialog-lg'], disableClose: true,
    });
  }

  /** M9 chi tiết (quyền Detail; nạp lại theo Id ở hộp — R-13-03-5). */
  openDetail(row: ComplaintItemDTO | null): void {
    if (!row || !this.hasRole(this.roleKey['Detail'])) return;
    this.dialog.open(ComplaintDetailComponent, {
      data: { id: row.id, dto: { id: row.id }, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, onChanged: () => this.refreshAll() },
      autoFocus: false, panelClass: ['dialog-xl'],
    });
  }

  /** Lưới + thẻ đếm nạp lại sau một lệnh ghi. */
  private refreshAll(): void {
    this.searchPage();
    this.loadSummary();
  }
}
