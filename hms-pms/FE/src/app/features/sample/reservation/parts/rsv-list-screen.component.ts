// parts/rsv-list-screen.component.ts — DANH SÁCH đơn (M1) VẼ TRÊN KHUNG THẬT `main/reservation/reservation.component.html`: g-header → g-table-template (hàng chip LỐI TẮT của lõi + ô lọc ở cột) → g-table-footer + paginator.
// Khối hiển thị THUẦN (Input / Output): dữ liệu, tham số, chip do trang mẫu đưa vào. `variant`:
//   'compact' = BỘ CỘT GỌN, MẶC ĐỊNH (dev 2026-12-08): gộp cột để vừa 1366 không cuộn ngang; cột bị gộp khai `hidden` ⇒ bật lại được ở «Cấu hình cột». Không dữ liệu mới, không trường mới.
//   'full'    = đủ cột như màn thật `main/reservation/reservation.component.ts` (chỉ để so — `?state=cot-day-du`).
import { ChangeDetectionStrategy, Component, OnInit, inject, input, output } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { col, colAction, colStt, cellCreatedDate, cellPill, cellText, pageBtn, rowBtn } from '@ui/base/table-builders';
import { findBool, findDateRange, findText } from '@ui/table/g-cell-find/find.model';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import type { ReservationDTO } from '../../../main/reservation/reservation.model';
import {
  RESERVATION_STATUS_PILL, bookingNameLine, ordererLine, roomsGuestsParams, rowPrimary, signedMoneyText, statusOptions, stayParams, totalView,
} from '../../../main/reservation/reservation.list.util';
import { partnerBandSub } from '../../../main/reservation/reservation.detail.util';
import { PARTNERS, PARTNER_GROUPS } from '../reservation.sample-data';

export type ListVariant = 'compact' | 'full';

@Component({
  selector: 'app-rsv-list-screen',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GListToolbarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-list-screen.component.html',
  styles: [`
    :host { display: flex; flex: 1 1 auto; flex-direction: column; min-block-size: 0; }
    .rsl.fix-page--fill { flex: 1 1 auto; block-size: auto; }
    /* CHỈ bản mẫu: màn thật được lõi lấp khung qua [host].isAutoHeightTable; bản mẫu không có host nên tự cho vùng bảng cuộn trong khung. */
    .rsl ::ng-deep .scroll-table { flex: 1 1 auto; min-block-size: 0; }
    .rsl__sub { display: block; font-size: var(--g-text-xs); color: var(--g-color-on-surface-muted); }
    .rsl__sub.g-text--info { color: var(--g-color-info); }
    .rsl__sub.g-text--warn { color: var(--g-color-warn); }
    /* Dòng phụ tiền: hai cụm «DV x» · «Đã thu y» — hẹp thì xuống dòng GIỮA hai cụm, không cắt giữa số. */
    .rsl__money { display: flex; flex-wrap: wrap; justify-content: flex-end; column-gap: var(--g-space-1); white-space: nowrap; }
    .rsl__line { flex-wrap: nowrap; }
    .rsl__ico { flex: none; }
  `],
})
export class RsvListScreenComponent implements OnInit {
  private readonly translate = inject(TranslateService);
  private readonly dialog = inject(MatDialog);

  readonly variant = input<ListVariant>('compact');
  readonly rows = input.required<ReservationDTO[]>();
  readonly total = input.required<number>();
  readonly phase = input<'ready' | 'loading' | 'error'>('ready');
  readonly params = input.required<Record<string, unknown>>();
  readonly chips = input.required<StatusChip[]>();
  readonly isChipActive = input.required<(chip: StatusChip) => boolean>();
  readonly filtered = input(false);
  /** false = thiếu quyền ghi (ẩn Thêm mới / Xuất; nút dòng chỉ còn Xem). */
  readonly canWrite = input(true);

  readonly chipSelect = output<StatusChip>();
  readonly findChange = output<{ key: string; value: unknown }>();
  readonly searched = output<void>();
  readonly cleared = output<void>();
  readonly paged = output<PageEvent>();
  readonly retried = output<void>();
  readonly opened = output<ReservationDTO>();
  readonly added = output<void>();

  readonly stayParams = stayParams;
  readonly roomsGuestsParams = roomsGuestsParams;
  readonly ordererLine = ordererLine;
  readonly bookingNameLine = bookingNameLine;
  readonly signedMoneyText = signedMoneyText;
  /** Đã thu / cọc / công nợ hiện SỐ DƯƠNG (sổ ghi âm) — cùng quy ước dải đầu hộp và cột «Đã TT» của lưới phòng. */
  readonly collectedText = (value: number | null | undefined): string => signedMoneyText(-(value ?? 0) || 0);
  readonly totalView = totalView;
  readonly partnerSub = partnerBandSub;

  readonly pageSizeOptions = [20, 50, 100];
  columnConfigs: any[] = [];
  findColumnConfigs: any[] = [];
  displayedColumns: string[] = [];
  displayedColumnsFind: string[] = [];
  pageActions: HeaderAction[] = [];
  rowActions: any[] = [];
  readonly headerActions = { action: [{ icon: 'refresh', tooltip: 'Tải lại', click: () => this.retried.emit() }] };
  readonly allow = (): boolean => true;
  readonly runSearch = (): void => this.searched.emit();
  private readonly statusItems = statusOptions((key) => this.translate.instant(key));

  ngOnInit(): void {
    this.columnConfigs = this.variant() === 'compact' ? this.compactColumns() : this.fullColumns();
    const shown = this.columnConfigs.filter((c) => c.visible !== false);
    this.displayedColumns = shown.map((c) => c.key);
    this.displayedColumnsFind = shown.map((c) => c.key + '_find');
    this.findColumnConfigs = this.columnConfigs.map((c) => ({ ...c, key: c.key + '_find' }));
    const write = this.canWrite();
    this.pageActions = [
      ...(write ? [
        pageBtn('add', this.translate.instant('reservation.add'), () => this.added.emit(), { primary: true }),
        { icon: 'download', label: this.translate.instant('reservation.list.export'), out: false, click: () => undefined } as HeaderAction,
      ] : []),
      { icon: 'refresh', label: 'Tải lại', out: false, readSafe: true, click: () => this.retried.emit() } as HeaderAction,
      { icon: 'filter_alt_off', label: 'Xóa bộ lọc', out: false, readSafe: true, click: () => this.cleared.emit() } as HeaderAction,
      { icon: 'view_column', label: 'Cấu hình cột', out: false, readSafe: true, click: () => undefined } as HeaderAction,
      // Nút (?) y như `baseHelpAction` của lõi — chữ dùng chung với màn thật (`reservation.helpTitle` / `reservation.helpBody`).
      { icon: 'help_outline', label: '', tooltip: 'Mô tả tính năng màn này', out: true, readSafe: true, click: () => this.openHelp() } as HeaderAction,
    ];
    const icon: Record<string, string> = { checkIn: 'login', collect: 'payments', view: 'visibility' };
    const kind = (row: ReservationDTO) => rowPrimary(row, { checkIn: write, folio: write });
    const label = (row: ReservationDTO) => this.translate.instant(`reservation.list.primary.${kind(row)}`);
    this.rowActions = [rowBtn('visibility', (row: ReservationDTO) => this.opened.emit(row), { out: true }) as any];
    this.rowActions = [{ ...this.rowActions[0], icon: (row: ReservationDTO) => icon[kind(row)], label, tooltip: label }];
  }

  private openHelp(): void {
    this.dialog.open(ConfirmationDialogComponent, {
      data: { title: this.translate.instant('reservation.helpTitle'), message: this.translate.instant('reservation.helpBody'), variant: 'primary', hideCancel: true, okLabel: 'Đóng', okIcon: 'close', focusOk: true },
      autoFocus: false,
      panelClass: 'dialog-md',
    });
  }

  private statusFind() { return { type: 'select' as const, items: () => this.statusItems, isNumber: true, multi: true, param: 'status' }; }

  /** Đủ cột như màn thật (`reservation.component.ts`), bề rộng như màn thật — chỉ để so. */
  private fullColumns(): any[] {
    return [
      colStt(),
      col('bookingReference', { label: 'reservation.bookingReference', width: '150px', codeLength: 13, cell: cellText('strong'), find: findText() }),
      col('createdDate', { label: 'reservation.list.colCreated', width: '105px', cell: cellCreatedDate() }),
      col('status', { label: 'reservation.status', sortable: false, cell: cellPill(RESERVATION_STATUS_PILL), find: this.statusFind() }),
      col('ordererFullName', { label: 'reservation.ordererFullName', width: '140px', sortable: false, cell: cellText(), find: findText() }),
      col('isVisitors', { label: 'reservation.list.colVisitors', width: '108px', sortable: false, align: 'center', cell: cellText(),
        find: findBool({ trueLabel: 'reservation.list.visitorsTrue', falseLabel: 'reservation.list.visitorsFalse' }) }),
      col('partnerGroupName', { label: 'reservation.partnerGroupName', width: '130px', sortable: false, cell: cellText(),
        find: { type: 'select' as const, items: () => PARTNER_GROUPS, isNumber: true, multi: true, param: 'partnerGroupId' } }),
      col('partnerName', { label: 'reservation.partnerName', width: '100px', sortable: false, cell: cellText(),
        find: { type: 'select' as const, items: () => PARTNERS, isNumber: true, multi: true, param: 'partnerId' } }),
      col('arrival', { label: 'reservation.list.colStay', width: '200px', sortable: false, cell: cellText(), find: findDateRange() }),
      col('isArrivalToday', { label: 'reservation.list.colToday', width: '118px', sortable: false, cell: cellText(),
        find: { type: 'select' as const, items: () => this.todayItems(), isNumber: true, param: 'todayKind' } }),
      col('serviceAmount', { label: 'reservation.list.colService', width: '110px', sortable: false, align: 'right', cell: cellText() }),
      col('paidAmount', { label: 'reservation.list.colPaid', width: '110px', sortable: false, align: 'right', cell: cellText() }),
      col('totalAmount', { label: 'reservation.list.colTotal', width: '110px', sortable: false, align: 'right', cell: cellText() }),
      colAction(),
    ];
  }

  /** MẶC ĐỊNH: gộp Ngày đặt → dưới Mã · Hôm nay → dưới Trạng thái · Đoàn → icon cạnh Người đặt · Nhóm đối tác → dưới Đối tác · DV + Đã thu → dưới Số dư Folio. */
  private compactColumns(): any[] {
    return [
      colStt(),
      col('bookingReference', { label: 'reservation.bookingReference', width: '148px', codeLength: 13, cell: cellText('strong'), find: findText() }),
      // WIDTH-OK: ô có thêm dòng phụ «Đến hôm nay» / «Đi hôm nay» ngoài nhãn trạng thái.
      col('status', { label: 'reservation.status', width: '116px', sortable: false, cell: cellPill(RESERVATION_STATUS_PILL), find: this.statusFind() }),
      col('ordererFullName', { label: 'reservation.ordererFullName', width: '168px', sortable: false, cell: cellText(), find: findText() }),
      col('partnerName', { label: 'reservation.partnerName', width: '150px', sortable: false, cell: cellText(),
        find: { type: 'select' as const, items: () => PARTNERS, isNumber: true, multi: true, param: 'partnerId' } }),
      col('arrival', { label: 'reservation.list.colStay', width: '168px', sortable: false, cell: cellText(), find: findDateRange({ compact: true }) }),
      col('totalAmount', { label: 'reservation.grid.colFolio', width: '216px', sortable: false, align: 'right', cell: cellText() }),
      // Cột đã gộp: ẨN mặc định, bật lại được ở «Cấu hình cột».
      col('createdDate', { label: 'reservation.list.colCreated', width: '105px', cell: cellCreatedDate(), hidden: true }),
      col('isVisitors', { label: 'reservation.list.colVisitors', width: '108px', sortable: false, align: 'center', cell: cellText(), hidden: true }),
      col('partnerGroupName', { label: 'reservation.partnerGroupName', width: '130px', sortable: false, cell: cellText(), hidden: true }),
      col('isArrivalToday', { label: 'reservation.list.colToday', width: '118px', sortable: false, cell: cellText(), hidden: true }),
      col('serviceAmount', { label: 'reservation.list.colService', width: '110px', sortable: false, align: 'right', cell: cellText(), hidden: true }),
      col('paidAmount', { label: 'reservation.list.colPaid', width: '110px', sortable: false, align: 'right', cell: cellText(), hidden: true }),
      colAction(),
    ];
  }

  private todayCache: { id: number; name: string }[] | null = null;
  private todayItems(): { id: number; name: string }[] {
    this.todayCache ??= [{ id: 1, name: this.translate.instant('reservation.list.badgeArrival') }, { id: 2, name: this.translate.instant('reservation.list.badgeDeparture') }];
    return this.todayCache;
  }

  findKey(column: any): string { return column?.find?.param || column?.field || String(column?.key ?? '').replace('_find', ''); }
  setFind(column: any, value: unknown): void { this.findChange.emit({ key: this.findKey(column), value }); }

  private actionAt = 0;
  rowClick(row: ReservationDTO): void { if (Date.now() - this.actionAt > 400) this.opened.emit(row); }
}
