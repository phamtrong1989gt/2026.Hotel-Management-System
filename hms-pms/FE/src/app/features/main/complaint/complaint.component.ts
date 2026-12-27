// complaint.component.ts — M15 «Danh sách khiếu nại» (screens.yaml ComplaintList, list; F-13-04 R-13-04-2…18, -22, UI-13-04-1…7). Route `complaint` (menu «Nghiệp vụ ▸ Lễ tân ▸ Khiếu nại»).
// Dựng theo bản mẫu dev chốt 2026-12-11 (ui-design.md mục 0b dòng 8): KHÔNG ba thẻ đếm (API Summary giữ ở máy chủ, màn không gọi). Hàng chip trạng thái chọn NHIỀU, thẻ điều kiện đang lọc, «Bỏ lọc»
// và «Bộ lọc» (nhóm VÀ / HOẶC, bộ lọc đã lưu) là hàng công cụ của LÕI (`g-table-template [host]`). «Chưa xử lý xong» chọn sẵn Mới ghi nhận + Đang xử lý (decisions #17).
// Lưới một dòng một khiếu nại: ghim STT · Mã · Phòng và cột tác vụ; sau «Đã mở» là phần cuộn ngang. Lọc ở TIÊU ĐỀ CỘT (L4): Mức độ · Nội dung (từ khoá `keyword`) · Người phụ trách (Chưa phân công /
// Tôi / từng người) · Loại · Ngày ghi nhận (khoảng) · Số tiền đền bù (Có / Đã huỷ / Không); Trạng thái KHÔNG có ô lọc cột (lọc bằng chip). Ô cột tự vẽ ở `parts/complaint-list-cell`.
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
import {
  COMPLAINT_COMPENSATION_FILTER, COMPLAINT_KEYWORD_MAX, COMPLAINT_PAGE_SIZE, COMPLAINT_PAGE_SIZES, COMPLAINT_ROLE_ACTIONS, COMPLAINT_SEVERITY_KEYS, COMPLAINT_STATUS_ORDER, COMPLAINT_UNASSIGNED,
  ComplaintCategoryOptionDTO, ComplaintItemDTO, ComplaintUserOptionDTO,
} from './complaint.model';
import { ComplaintService } from './complaint.service';
import { COMPLAINT_SEVERITY_PILL, COMPLAINT_STATUS_PILL } from './complaint.pills';
import { defaultStatusParam, isOutdatedColumnLayout, statusKey, toSearchQuery } from './complaint.util';
import { ComplaintDetailComponent } from './detail/complaint-detail.component';
import { ComplaintEditComponent } from './edit/complaint-edit.component';
import { ComplaintListCellComponent } from './parts/complaint-list-cell.component';

@Component({
  selector: 'app-complaint',
  templateUrl: './complaint.component.html',
  imports: [SharedModule, GEmptyStateComponent, ComplaintListCellComponent],
  providers: [ComplaintService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ComplaintComponent extends BaseMainModuleComponent<ComplaintItemDTO, ComplaintService> implements OnInit {
  override moduleName = 'Complaint';                 // = id adm.RoleController (script sso-104)
  override tableColumnSettingKey = 'Complaint';
  override modulePrefix = 'complaint';

  // Cột theo screens.yaml ComplaintList.columns (thứ tự dev chốt 2026-12-11). Máy chủ chỉ sắp Id · CreatedDate · Severity · Status (ComplaintService._sortableFields) ⇒ cột khác `sortable: false`.
  // `param` BẮT BUỘC ở ô lọc khác khoá cột (lessons #23): Nội dung ⇒ keyword; Loại ⇒ complaintCategoryId; Số tiền đền bù ⇒ compensation; Người phụ trách ⇒ assignedUserId.
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('id', { label: 'complaint.colCode', width: '64px', codeLength: 7, sticky: true, cell: cellText('strong') }),
    col('roomCode', { label: 'complaint.colRoom', width: '80px', codeLength: 6, sticky: true, sortable: false, cell: cellText(), headerTooltip: 'complaint.colRoomTip' }),
    // WIDTH-OK: không có ô lọc ở cột (lọc bằng chip — UI-13-04-3), giữ đúng bề rộng pill để «Đã mở» nằm trong khung 1366
    col('status', { width: '140px', cell: cellPill(COMPLAINT_STATUS_PILL) }),
    // WIDTH-OK: giữ cụm cột tới «Đã mở» vừa khung 1366
    col('severity', { width: '116px', cell: cellPill(COMPLAINT_SEVERITY_PILL), find: { type: 'select', items: () => this.severityOptions, isNumber: true, param: 'severity' } }),
    col('description', {
      label: 'complaint.colContent', width: '174px', sortable: false, cell: cellText(),
      find: { ...findText({ placeholder: 'complaint.keywordShort', maxLength: COMPLAINT_KEYWORD_MAX }), param: 'keyword' },
    }),
    col('assignedUserId', { width: '148px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.assigneeOptions, isNumber: false, param: 'assignedUserId' } }),
    col('openAge', { label: 'complaint.colAge', width: '72px', sortable: false, cell: cellText(), headerTooltip: 'complaint.colAgeTip' }),
    col('complaintCategoryId', { hidden: true, width: '120px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.categoryOptions, isNumber: true, param: 'complaintCategoryId' } }),
    col('bookingReference', { hidden: true, width: '140px', sortable: false, codeLength: 13, cell: cellText() }),
    col('createdDate', { width: '136px', cell: cellDate(), find: findDateRange({ compact: true }) }),
    col('compensationAmount', { hidden: true, width: '130px', sortable: false, align: 'right', cell: cellText(), find: { type: 'select', items: () => this.compensationOptions, isNumber: true, param: 'compensation' } }),
    col('createdUser', { hidden: true, width: '144px', sortable: false, cell: cellText() }),
    col('currentRoomCode', { width: '120px', sortable: false, codeLength: 6, hidden: true, cell: cellText() }),
    colAction(),
  ];

  /** Cột có ô tự vẽ ở `parts/complaint-list-cell`; cột khác để `g-cell` của lõi. */
  readonly ownCells = ['complaintCategoryId', 'assignedUserId', 'openAge', 'compensationAmount', 'createdUser'];
  /** Mốc tính cột «Đã mở» (một mốc cho cả lưới, đổi mỗi lần nạp). */
  now = Date.now();

  /** Phân trang 10 · 20 · 50 (F-13-04 M1). */
  override pageSizeOptions = COMPLAINT_PAGE_SIZES;

  /** Danh mục ô lọc (dịch sẵn). */
  statusOptions: StatusOption[] = [];
  severityOptions: StatusOption[] = [];
  compensationOptions: StatusOption[] = [];
  categoryOptions: { id: number; name: string }[] = [];
  /** Người phụ trách: Chưa phân công ('0') · Tôi · từng người (20 người đầu của lõi — GAP: ô lọc select-api không có mục cố định); ô trống = Tất cả. */
  assigneeOptions: { id: string; name: string }[] = [];

  /**
   * Máy chủ TỪ CHỐI bộ lọc (khoảng ngày ngược / chuỗi tìm > 100 lọt qua URL — R-13-04-7, -11; quá trần 1.000 khiếu nại có đền bù; điều kiện «Bộ lọc» sai) ⇒ câu của máy chủ ở VÙNG RỖNG của lưới (lõi),
   * hàng tìm vẫn còn để sửa. Ô từ khoá không gõ được quá 100 (`findText({ maxLength })`). KHÔNG chặn lặng lẽ phía FE, KHÔNG chữ lỗi dưới ô lọc (kinds/list.md «Lỗi của ô lọc», UL34).
   */
  protected override showSearchRejection = true;

  private optionsSub?: Subscription;
  private readonly destroyRef: DestroyRef;

  /** Gắn service, bật hàng chip Trạng thái (chọn NHIỀU, thứ tự 0 · 2 · 1 — đếm qua GET Count) và bỏ chip khỏi «đang lọc». */
  constructor(injector: Injector) {
    super(injector, ComplaintService);
    this.destroyRef = injector.get(DestroyRef);
    this.filterIgnoreKeys = ['status'];
    this.initStatusChips({ param: 'status', multi: true, highlightMulti: true, order: COMPLAINT_STATUS_ORDER }, () => this.statusOptions, (p) => this.service.count(toSearchQuery(p).query));
  }

  /** Cỡ trang mặc định 20. */
  protected override get defaultPageSize(): number { return COMPLAINT_PAGE_SIZE; }

  /** Dựng danh mục tĩnh đã dịch, chạy vòng đời lớp nền, nạp danh mục ô lọc. */
  override ngOnInit() {
    this.statusOptions = COMPLAINT_STATUS_ORDER.map((id) => ({ id, name: this.translate.instant(`complaint.statusName.${statusKey(id)}`) }));
    this.severityOptions = Object.keys(COMPLAINT_SEVERITY_KEYS).map((k) => ({ id: Number(k), name: this.translate.instant(`complaint.severityName.${COMPLAINT_SEVERITY_KEYS[Number(k)]}`) }));
    this.compensationOptions = [COMPLAINT_COMPENSATION_FILTER.Active, COMPLAINT_COMPENSATION_FILTER.Cancelled, COMPLAINT_COMPENSATION_FILTER.None]
      .map((id) => ({ id, name: this.translate.instant(`complaint.compensationFilter.${id}`) }));
    this.assigneeOptions = this.fixedAssignees([]);
    super.ngOnInit();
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

  /**
   * Cấu hình cột lưu TRƯỚC đợt đổi bố cục 2026-12-11 (chưa có cột «Nội dung») ⇒ dùng bố cục mặc định mới: lõi giữ thứ tự đã lưu và nối cột mới xuống cuối nên người dùng cũ không thấy «Nội dung» / «Đã mở».
   * Cấu hình lưu từ bản mới (đã có «Nội dung») giữ nguyên.
   */
  override initSettings() {
    super.initSettings();
    const saved: { key: string }[] = this.appStorage.tableDefaultSettings().find((m: any) => m.roleControllerId === this.tableColumnSettingKey)?.defaultSettings ?? [];
    if (isOutdatedColumnLayout(saved)) this.columnConfigs = this.normalizeStructuralOrder(this.factoryColumnConfigs.map((c) => ({ ...c })));
  }

  /** «Xóa bộ lọc» (trạng thái rỗng do lọc, menu ⋮): mọi bộ lọc về mặc định — chip «Chưa xử lý xong», trang 1, cỡ 20. Nút «Bỏ lọc» ở hàng công cụ là của lõi: chỉ bỏ ô lọc cột và điều kiện nâng cao, giữ chip trạng thái (F-13-04 bước 6). */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: this.defaultPageSize, status: defaultStatusParam() };
    this.searchPage();
  }

  /** Gọi SearchPaged bằng tham số đã dựng (`status` là MẢNG ⇒ lặp khoá); máy chủ từ chối bộ lọc ⇒ lõi hiện câu ở vùng rỗng ({@link showSearchRejection}). */
  override searchPageApi(): Observable<any> {
    this.now = Date.now();
    return this.service.searchPaged(toSearchQuery(this.params as Record<string, unknown>).query);
  }

  /** Đổi khách sạn / tài khoản (lessons #25): nạp lại danh mục và lưới; đổi tài khoản ⇒ bộ lọc mặc định. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.setDefaultFind(); else this.search();
    this.loadOptions();
  }

  /** Mã người đang đăng nhập (mục «Tôi» của ô lọc Người phụ trách). */
  get me(): number | null {
    const id = Number(this.roleContext.accountInfo?.id ?? this.accountInfo?.id);
    return Number.isInteger(id) && id > 0 ? id : null;
  }

  /** Chip trạng thái đang lọc (rỗng do lọc kể cả bộ lọc mặc định ⇒ câu «Không có khiếu nại khớp bộ lọc»). */
  get filtered(): boolean { return this.hasActiveFilter || !!(this.params as Record<string, unknown>)['status']; }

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

  /** M1 «Ghi khiếu nại» (quyền Create): ghi xong ⇒ nạp lại lưới (kèm số chip) rồi mở chi tiết khiếu nại vừa ghi (UI-13-01-3). */
  openCreate(): void {
    if (!this.hasRole(this.roleKey['Create'])) return;
    this.dialog.open(ComplaintEditComponent, {
      data: {
        mode: 'create', complaint: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey,
        onChanged: () => this.searchPage(),
        onCreated: (id: number) => { this.searchPage(); if (id > 0) this.openDetail({ id } as ComplaintItemDTO); },
      },
      autoFocus: false, panelClass: ['dialog-lg'], disableClose: true,
    });
  }

  /** M9 chi tiết (quyền Detail; nạp lại theo Id ở hộp — R-13-03-5). */
  openDetail(row: ComplaintItemDTO | null): void {
    if (!row || !this.hasRole(this.roleKey['Detail'])) return;
    this.dialog.open(ComplaintDetailComponent, {
      data: { id: row.id, dto: { id: row.id }, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, onChanged: () => this.searchPage() },
      autoFocus: false, panelClass: ['dialog-xl'],
    });
  }
}
