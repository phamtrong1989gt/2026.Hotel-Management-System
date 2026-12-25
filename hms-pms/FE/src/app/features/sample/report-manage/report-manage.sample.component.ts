// report-manage.sample.component.ts — BẢN MẪU màn «Quản lý báo cáo» (D-CORE-206 đợt 3): danh sách chuẩn + Sửa · Sao chép báo cáo · Quyền xem · Loại báo cáo · Ngừng dùng.
// Không xoá, không nhập: báo cáo hệ thống đi theo bản phát hành; bản sao chỉ «Ngừng dùng». Chỉ FE, dữ liệu giả; mỗi ca đặt `?state=<ca>`.
import { SelectionModel } from '@angular/cdk/collections';
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import { bulkBtn, cellName, cellPill, cellText, col, colAction, colSelect, colStt, pageBtn, rowBtn } from '@ui/base/table-builders';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { selectedStatusIds, StatusChipsState } from '@ui/status-chips/status-chips.state';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { findText } from '@ui/table/g-cell-find/find.model';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import type { ReportCategory, ReportItem } from '../report-view/parts/report.model';
import { ReportCreateDialogSampleComponent } from '../report-create/report-create.dialog.sample.component';
import type { ReportCreateData } from '../report-create/report-create.dialog.sample.component';
import { ReportSampleBarComponent } from '../report-view/report-sample-bar.component';
import { SAMPLE_ROLES, datasetOf, sampleCategories, sampleCategoryGrants, sampleReportGrants } from '../report-view/report-view.sample-data';
import { ReportCategoryDialogSampleComponent } from './report-category.dialog.sample.component';
import type { ReportCategoryData } from './report-category.dialog.sample.component';
import { ReportCopyDialogSampleComponent } from './report-copy.dialog.sample.component';
import type { ReportCopyData } from './report-copy.dialog.sample.component';
import { ReportEditDialogSampleComponent } from './report-edit.dialog.sample.component';
import type { ReportEditData } from './report-edit.dialog.sample.component';
import { ReportPermissionDialogSampleComponent } from './report-permission.dialog.sample.component';
import type { ReportPermissionData } from './report-permission.dialog.sample.component';
import { MANAGE_CASES, SOURCE_ID, STATUS_ID, manageReports, toRow } from './report-manage.sample-data';
import type { ManageCase, ReportRow } from './report-manage.sample-data';

const STATUS_ORDER = [STATUS_ID.active, STATUS_ID.stopped];
const PAGE_SIZES = [10, 20, 50];

@Component({
  selector: 'app-report-manage-sample',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GListToolbarComponent, ReportSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-manage.sample.component.html',
  styleUrl: './report-manage.sample.component.scss',
})
export class ReportManageSampleComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly cases = MANAGE_CASES;
  state: ManageCase = 'default';

  readonly columnConfigs = [
    colSelect(),
    colStt(),
    col('code', { label: 'report-manage.code', codeLength: 21, sortable: false, cell: cellText(), find: { ...findText({ maxLength: 64 }), param: 'code' } }),
    col('name', { label: 'report-manage.name', sortable: false, cell: cellName(undefined, { wrap: true }), find: { ...findText({ maxLength: 200 }), param: 'name' } }),
    col('categoryName', { label: 'report-manage.categoryName', width: '150px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.categoryItems, isNumber: true, multi: true, param: 'categoryId' } }),
    col('sourceId', {
      label: 'report-manage.source', sortable: false,
      cell: cellPill({ [SOURCE_ID.system]: { text: this.translate.instant('report-view.source.system') as string, icon: 'lock', color: 'muted' }, [SOURCE_ID.copy]: { text: this.translate.instant('report-view.source.copy') as string, icon: 'content_copy', color: 'info' } }),
      find: { type: 'select', items: () => this.sourceItems, isNumber: true, multi: true, param: 'source' },
    }),
    col('statusValue', {
      label: 'report-manage.status', sortable: false,
      cell: cellPill({ [STATUS_ID.active]: { text: this.translate.instant('report-manage.statuses.1') as string, icon: 'check_circle', color: 'success' }, [STATUS_ID.stopped]: { text: this.translate.instant('report-manage.statuses.0') as string, icon: 'cancel', color: 'muted' } }),
      find: { type: 'select', items: () => this.statusItems, isNumber: true, multi: true, param: 'status' },
    }),
    col('order', { label: 'report-manage.order', width: '76px', sortable: false, align: 'right', cell: cellText() }),
    colAction(),
  ];
  readonly displayedColumns = this.columnConfigs.map((c) => c.key);
  readonly displayedColumnsFind = this.columnConfigs.map((c) => c.key + '_find');
  readonly findColumnConfigs = this.columnConfigs.map((c) => ({ ...c, key: c.key + '_find' }));

  statusItems: { id: number; name: string }[] = [];
  sourceItems: { id: number; name: string }[] = [];
  categoryItems: { id: number; name: string }[] = [];
  private categories: ReportCategory[] = [];
  private categoryGrants = sampleCategoryGrants();
  private reportGrants = sampleReportGrants();

  params: Record<string, unknown> = { pageIndex: 1, pageSize: 20 };
  private all: ReportItem[] = [];
  listData: ReportRow[] = [];
  total = 0;
  phase: 'ready' | 'loading' | 'error' = 'ready';
  readonly pageSizeOptions = PAGE_SIZES;
  readonly selection = new SelectionModel<ReportRow>(true, []);

  readonly chips = new StatusChipsState({ param: 'status', multi: true, highlightMulti: true, order: STATUS_ORDER }, () => this.statusItems);
  readonly isChipActive = (chip: StatusChip): boolean => this.chips.isActive(chip, this.params);

  readonly allow = (): boolean => true;
  readonly runSearch = (): void => { this.params['pageIndex'] = 1; this.refresh(); };
  readonly headerActions = { action: [{ icon: 'refresh', tooltip: 'Tải lại', click: () => this.boot() }] };

  pageActions: HeaderAction[] = [];
  rowActions: ReturnType<typeof rowBtn>[] = [];

  ngOnInit(): void {
    this.statusItems = STATUS_ORDER.map((id) => ({ id, name: this.t(`report-manage.statuses.${id}`) }));
    this.sourceItems = [{ id: SOURCE_ID.system, name: this.t('report-view.source.system') }, { id: SOURCE_ID.copy, name: this.t('report-view.source.copy') }];
    this.destroyRef.onDestroy(() => this.dialog.closeAll());
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => {
      const wanted = q.get('state') as ManageCase;
      this.state = MANAGE_CASES.includes(wanted) ? wanted : 'default';
      this.boot();
    });
  }

  get canEdit(): boolean { return this.state !== 'locked'; }

  /** Dựng lại ca đang xem. */
  boot(): void {
    this.dialog.closeAll();
    this.categories = sampleCategories();
    this.categoryGrants = sampleCategoryGrants();
    this.reportGrants = sampleReportGrants();
    this.phase = this.state === 'loading' ? 'loading' : this.state === 'error' ? 'error' : 'ready';
    this.all = this.phase === 'ready' ? manageReports(this.state === 'many') : [];
    this.params = { pageIndex: 1, pageSize: 20, ...(this.state === 'empty' ? { name: 'xyz' } : {}) };
    this.syncCategoryItems();
    this.pageActions = this.buildPageActions();
    this.rowActions = this.buildRowActions();
    this.chips.build();
    this.refresh();
    this.cdr.markForCheck();

    if (this.state === 'edit') this.openEdit('tong-hop-doanh-thu');
    if (this.state === 'edit-copy') this.openEdit('thu-tien-mat-ca-dem');
    if (this.state === 'copy') this.openCopy('thu-tien-trong-ngay');
    if (this.state === 'copy-invalid') this.openCopy('doanh-thu-theo-ngay', true);
    if (this.state === 'permission') this.openPermission('doanh-thu-khach-doan');
    if (this.state === 'permission-category') this.openCategoryPermission(this.categories[0]);
    if (this.state === 'categories') this.openCategories();
    if (this.state === 'create') this.openCreate('default');
    if (this.state === 'create-new') this.openCreate('new');
    if (this.state === 'create-unused') this.openCreate('unused');
  }

  openCreate(mode: ReportCreateData['mode']): void {
    const categories = this.categories.filter((c) => c.active).map(({ id, name }) => ({ id, name }));
    const data: ReportCreateData = { command: null, mode, categories };
    this.dialog.open(ReportCreateDialogSampleComponent, { data, autoFocus: false, disableClose: true, panelClass: 'dialog-fullscreen' });
  }

  /** «Máy chủ giả»: lọc theo chip + ô lọc ở cột, đếm lại chip, cắt trang. */
  refresh(): void {
    this.selection.clear();
    const statuses = selectedStatusIds(this.params['status']);
    const base = this.all.map((r) => toRow(r, this.categories)).filter((r) => this.matches(r));
    base.sort((a, b) => this.categoryOrder(a.categoryId) - this.categoryOrder(b.categoryId) || a.order - b.order);
    this.chips.applyCounts([{ status: null, count: base.length }, ...STATUS_ORDER.map((id) => ({ status: id, count: base.filter((r) => r.statusValue === id).length }))]);
    const hits = statuses.length ? base.filter((r) => statuses.includes(r.statusValue)) : base;
    this.total = hits.length;
    const size = Number(this.params['pageSize']);
    const start = (Number(this.params['pageIndex']) - 1) * size;
    this.listData = hits.slice(start, start + size);
    this.cdr.markForCheck();
  }

  private matches(r: ReportRow): boolean {
    const has = (value: string, key: string) => value.toLocaleLowerCase('vi').includes(String(this.params[key] ?? '').trim().toLocaleLowerCase('vi'));
    const within = (value: number, key: string) => {
      const ids = selectedStatusIds(this.params[key]);
      return !ids.length || ids.includes(value);
    };
    return has(r.code, 'code') && has(r.name, 'name') && within(r.categoryId, 'categoryId') && within(r.sourceId, 'source');
  }

  private categoryOrder(id: number): number { return this.categories.find((c) => c.id === id)?.order ?? 0; }
  private syncCategoryItems(): void { this.categoryItems = [...this.categories].sort((a, b) => a.order - b.order).map((c) => ({ id: c.id, name: c.name })); }

  get filtered(): boolean { return Object.keys(this.params).some((k) => k !== 'pageIndex' && k !== 'pageSize' && String(this.params[k] ?? '') !== ''); }

  chipSelect(chip: StatusChip): void { this.chips.select(chip, this.params); this.params['pageIndex'] = 1; this.refresh(); }
  setDefaultFind(): void { this.params = { pageIndex: 1, pageSize: Number(this.params['pageSize']) }; this.refresh(); }
  handlePage(e: PageEvent): void { this.params['pageIndex'] = e.pageIndex + 1; this.params['pageSize'] = e.pageSize; this.refresh(); }
  retry(): void { this.go('default'); }
  go(state: string): void { void this.router.navigate([], { relativeTo: this.route, queryParams: { state } }); }

  findKey(column: { key: string; find?: { param?: string }; field?: string }): string { return column.find?.param || column.field || column.key.replace('_find', ''); }
  setFindValue(column: { key: string; find?: { param?: string }; field?: string }, value: unknown): void { this.params[this.findKey(column)] = value; }

  // ── Nút ──
  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(key, params) as string; }

  private buildPageActions(): HeaderAction[] {
    return [
      ...(this.canEdit ? [
        pageBtn('add', this.t('report-manage.create'), () => this.openCreate('new')),
        pageBtn('category', this.t('report-manage.category.title'), () => this.openCategories()),
      ] : []),
      pageBtn('file_download', 'Xuất Excel', () => this.notDrawn('Xuất Excel')),
      pageBtn('history', 'Lịch sử', () => this.notDrawn('Lịch sử'), { out: false, readSafe: true }),
      pageBtn('refresh', 'Tải lại', () => this.boot(), { out: false, readSafe: true }),
      pageBtn('filter_alt_off', 'Xóa bộ lọc', () => this.setDefaultFind(), { out: false, readSafe: true }),
      pageBtn('view_column', 'Cấu hình cột', () => this.notDrawn('Cấu hình cột'), { out: false, readSafe: true }),
    ];
  }

  private buildRowActions(): ReturnType<typeof rowBtn>[] {
    const can = this.canEdit;
    const act = (icon: string, key: string, click: (r: ReportRow) => void, opts: { out?: boolean; show?: (r: ReportRow) => boolean } = {}) =>
      rowBtn(icon, click, { label: this.t(key), tooltip: this.t(key), out: opts.out, show: opts.show });
    return [
      act('edit', 'report-manage.editRow', (r) => this.openEdit(r.code), { out: true, show: () => can }),
      act('content_copy', 'report-manage.copy.title', (r) => this.openCopy(r.code), { out: true, show: () => can }),
      act('lock_person', 'report-manage.permission.title', (r) => this.openPermission(r.code), { out: true, show: () => can }),
      act('block', 'report-manage.stop', (r) => this.setActive([r], false), { show: (r) => can && r.active }),
      act('check_circle', 'report-manage.resume', (r) => this.setActive([r], true), { show: (r) => can && !r.active }),
      act('history', 'report-manage.history', () => this.notDrawn('Lịch sử')),
    ];
  }

  get bulkActions() {
    const exportSelected = bulkBtn('file_download', 'Xuất dòng chọn', () => this.notDrawn('Xuất dòng chọn'));
    if (!this.canEdit) return [exportSelected];
    const running = this.selection.selected.filter((r) => r.active);
    const stopped = this.selection.selected.filter((r) => !r.active);
    return [
      bulkBtn('block', this.t('report-manage.stopN', { n: running.length }), () => this.setActive(running, false), { disabled: running.length === 0 }),
      bulkBtn('check_circle', this.t('report-manage.resumeN', { n: stopped.length }), () => this.setActive(stopped, true), { disabled: stopped.length === 0 }),
      exportSelected,
    ];
  }

  notDrawn(name: string): void { this.snack.info({ title: this.t('report-manage.sample.notDrawn', { name }) }); }

  /** «Ngừng dùng» hỏi xác nhận (người xem mất báo cáo ngay); «Dùng lại» làm luôn. */
  private setActive(rows: ReportRow[], active: boolean): void {
    const apply = () => {
      for (const row of rows) {
        const report = this.find(row.code);
        if (report) report.active = active;
      }
      this.snack.success({ title: this.t('report-manage.saved') });
      this.refresh();
    };
    if (active) {
      apply();
      return;
    }
    const message = rows.length === 1 ? this.t('report-manage.stopOne', { name: rows[0].name }) : this.t('report-manage.stopMany', { n: rows.length });
    this.dialog.open(ConfirmationDialogComponent, {
      width: '350px',
      panelClass: 'dialog-confirmation',
      data: { title: this.t('report-manage.stop'), message, variant: 'warn', icon: 'block', okLabel: this.t('report-manage.stop'), cancelLabel: this.t('report-manage.cancel') },
    }).afterClosed().subscribe((ok) => { if (ok === true) apply(); });
  }

  // ── Hộp ──
  private find(code: string): ReportItem | undefined { return this.all.find((r) => r.code === code); }

  openEdit(code: string): void {
    const report = this.find(code);
    if (!report) return;
    const data: ReportEditData = {
      command: { id: report.id },
      report,
      categories: this.categories.filter((c) => c.active || c.id === report.categoryId),
      datasetName: datasetOf(report.datasetCode).name,
      copiedFromName: report.copiedFrom ? this.find(report.copiedFrom)?.name ?? report.copiedFrom : undefined,
      apply: (patch) => Object.assign(report, patch),
    };
    this.dialog.open(ReportEditDialogSampleComponent, { data, autoFocus: false, disableClose: true, panelClass: 'dialog-md' })
      .afterClosed().subscribe(() => this.refresh());
  }

  openCopy(code: string, invalid = false): void {
    const source = this.find(code);
    if (!source) return;
    const data: ReportCopyData = {
      command: null,
      source,
      categories: this.categories.filter((c) => c.active),
      datasetName: datasetOf(source.datasetCode).name,
      params: datasetOf(source.datasetCode).params,
      codes: this.all.map((r) => r.code),
      invalid,
      add: (made) => {
        this.all.push({ ...made, id: Math.max(0, ...this.all.map((r) => r.id)) + 1, source: 'copy', datasetCode: source.datasetCode, copiedFrom: source.code, active: true });
        data.codes.push(made.code);
      },
    };
    this.dialog.open(ReportCopyDialogSampleComponent, { data, autoFocus: false, disableClose: true, panelClass: 'dialog-lg' })
      .afterClosed().subscribe(() => this.refresh());
  }

  openPermission(code: string): void {
    const report = this.find(code);
    if (!report) return;
    const category = this.categories.find((c) => c.id === report.categoryId);
    this.openRoles({
      command: { id: report.id },
      targetKind: 'report',
      targetName: report.name,
      categoryName: category?.name ?? '',
      roles: SAMPLE_ROLES,
      inherited: this.categoryGrants[report.categoryId] ?? [],
      granted: this.reportGrants[report.code] ?? [],
      save: (codes) => { this.reportGrants[report.code] = codes; },
    });
  }

  openCategoryPermission(category: ReportCategory): void {
    this.openRoles({
      command: { id: category.id },
      targetKind: 'category',
      targetName: category.name,
      categoryName: category.name,
      roles: SAMPLE_ROLES,
      inherited: [],
      granted: this.categoryGrants[category.id] ?? [],
      save: (codes) => { this.categoryGrants[category.id] = codes; },
    });
  }

  private openRoles(data: ReportPermissionData): void {
    this.dialog.open(ReportPermissionDialogSampleComponent, { data, autoFocus: false, disableClose: true, panelClass: 'dialog-md' });
  }

  openCategories(): void {
    const data: ReportCategoryData = {
      categories: this.categories,
      reports: () => this.all,
      openPermission: (category) => this.openCategoryPermission(category),
    };
    this.dialog.open(ReportCategoryDialogSampleComponent, { data, autoFocus: false, panelClass: 'dialog-lg' })
      .afterClosed().subscribe(() => { this.syncCategoryItems(); this.refresh(); });
  }
}
