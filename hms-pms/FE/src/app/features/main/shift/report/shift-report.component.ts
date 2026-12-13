// report/shift-report.component.ts — M15 «Báo cáo bàn giao ca» (dialog-fullscreen, CHỈ ĐỌC, KHÔNG footer lưu; F-10-05, R-10-05-12…31). Chân hộp có «Đóng cưỡng bức» cho ca đang mở của người khác (quyền ForceClose; decisions #54). SÁU khối: (1) tiêu đề (2) tiền mặt (3) theo phương thức (4) theo ngày kinh doanh + mốc đóng ngày
// (5) 5a Nộp két · 5b Chi tiền mặt · 5c Sửa tiền đầu ca · 5d đảo dấu (6) chữ ký. In bằng hộp in của trình duyệt (`window.print()`; KHÔNG Xuất Excel). UI/UX + bố cục in A4 HOÃN (ui-debt.md): không SCSS riêng.
// Ca chưa đóng = «Bản tạm»; với CHÍNH chủ ca máy chủ KHÔNG trả sáu số kỳ vọng (`numbersHidden`) — màn hiện «ẩn tới khi đóng ca». Phụ lục «In kèm danh sách giao dịch» CHỈ khi KHÔNG ẩn số; nạp theo trang, lỗi giữa chừng ⇒ không mở hộp in.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import { SHIFT_CLOSE_KIND, SHIFT_PAGE_SIZE, ShiftDTO, ShiftReportDTO, ShiftSettleRowDTO, ShiftTransactionDTO } from '../shift.model';
import { formatDmy } from '../../room-block/room-block.util';
import { ShiftService } from '../shift.service';
import { canForceClose, dayCutRow, editsTruncation, statusKey, systemAt } from '../shift.util';
import { ShiftForceFormComponent } from '../force/shift-force-form.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

const MAX_APPENDIX_PAGES = 200;

@Component({
  selector: 'app-shift-report',
  templateUrl: './shift-report.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [ShiftService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftReportComponent extends BaseDialogModuleComponent<ShiftDTO, never, ShiftService> implements OnInit, OnDestroy {
  override moduleName = 'Shift';
  override modulePrefix = 'shift';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  report: ShiftReportDTO | null = null;
  headerInfo: CtInfoOption[] = [];
  cashInfo: CtInfoOption[] = [];
  withAppendix = false;
  appendixBusy = false;
  appendix: ShiftTransactionDTO[] = [];
  printNote = '';

  private loadSubscription?: Subscription;
  private destroyed = false;

  readonly methodColumns: SimpleTableColumn[] = [
    { key: 'serviceName', label: 'shift.method.name', type: 'text' },
    { key: 'cashText', label: 'shift.method.cash', type: 'text' },
    { key: 'receiptCount', label: 'shift.method.receiptCount', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'receiptTotal', label: 'shift.method.receiptTotal', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'paymentCount', label: 'shift.method.paymentCount', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'paymentTotal', label: 'shift.method.paymentTotal', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'net', label: 'shift.method.net', type: 'number', decimals: { min: 0, max: 0 } },
  ];
  readonly dayColumns: SimpleTableColumn[] = [
    { key: 'dateText', label: 'shift.day.date', type: 'text' },
    { key: 'cashIn', label: 'shift.day.cashIn', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'cashOut', label: 'shift.day.cashOut', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'settle', label: 'shift.day.settle', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'nonCashIn', label: 'shift.day.nonCashIn', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'nonCashOut', label: 'shift.day.nonCashOut', type: 'number', decimals: { min: 0, max: 0 } },
  ];
  readonly movementColumns: SimpleTableColumn[] = [
    { key: 'createdText', label: 'shift.movement.createdDate', type: 'text' },
    { key: 'amount', label: 'shift.movement.amount', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'reason', label: 'shift.movement.reason', type: 'text' },
    { key: 'recipient', label: 'shift.movement.recipient', type: 'text' },
    { key: 'stateText', label: 'shift.movement.state', type: 'text' },
    { key: 'markText', label: 'shift.movement.mark', type: 'text' },
  ];
  readonly editColumns: SimpleTableColumn[] = [
    { key: 'createdText', label: 'shift.edit.createdDate', type: 'text' },
    { key: 'editedByName', label: 'shift.edit.by', type: 'text' },
    { key: 'oldOpeningCash', label: 'shift.edit.old', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'newOpeningCash', label: 'shift.edit.new', type: 'number', decimals: { min: 0, max: 0 } },
    { key: 'editReason', label: 'shift.edit.reason', type: 'text' },
    { key: 'markText', label: 'shift.movement.mark', type: 'text' },
  ];
  readonly settleColumns: SimpleTableColumn[] = [
    { key: 'dateText', label: 'shift.day.date', type: 'text' },
    { key: 'serviceName', label: 'shift.method.name', type: 'text' },
    { key: 'total', label: 'shift.settle.total', type: 'number', decimals: { min: 0, max: 0 } },
  ];
  readonly cutColumns: SimpleTableColumn[] = [
    { key: 'dateText', label: 'shift.day.date', type: 'text' },
    { key: 'cutText', label: 'shift.cut.at', type: 'text' },
    { key: 'byText', label: 'shift.cut.by', type: 'text' },
  ];
  readonly transactionColumns: SimpleTableColumn[] = [
    { key: 'id', label: 'shift.tx.id', type: 'text' },
    { key: 'createdText', label: 'shift.tx.createdDate', type: 'text' },
    { key: 'dateText', label: 'shift.day.date', type: 'text' },
    { key: 'reservationId', label: 'shift.tx.reservation', type: 'text' },
    { key: 'serviceName', label: 'shift.method.name', type: 'text' },
    { key: 'paymentRef', label: 'shift.tx.ref', type: 'text' },
    { key: 'total', label: 'shift.tx.total', type: 'number', decimals: { min: 0, max: 0 } },
  ];

  /** Dựng form rỗng (báo cáo chỉ đọc). */
  constructor(
    dialogRef: MatDialogRef<ShiftReportComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: ShiftDTO; modulePrefix: string; roleKey: any; moduleName?: string; onChanged?: () => void },
    injector: Injector,
  ) {
    super(injector, ShiftService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Nạp báo cáo lần đầu khi hộp mở. */
  ngOnInit(): void {
    this.reload();
  }

  /** Đánh dấu hộp đã đóng và huỷ lượt nạp báo cáo đang chờ (phụ lục đang nạp dừng ở lần kiểm kế tiếp). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadSubscription?.unsubscribe();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn giữa chừng ⇒ đóng hộp (lessons #25). Lõi đồng bộ danh mục hay làm mới tài khoản CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Tiêu đề hộp, dựng từ khoá dịch kèm mã bản ghi đang mở. */
  get titleText(): string { return this.translate.instant('shift.report.title', { id: this.data.dto?.id ?? '' }); }

  /** Hiện nút «Đóng cưỡng bức»: báo cáo đã nạp, ca đang mở của người KHÁC và có quyền ForceClose (cùng điều kiện với dòng danh sách trước đây). */
  get mayForceClose(): boolean {
    const key = this.data.roleKey?.ForceClose;
    return this.loadState === 'ready' && !!this.report && key !== undefined && key !== null && this.hasRole(key)
      && canForceClose(this.report.shift, this.roleContext.accountInfo?.id);
  }

  /** Mở hộp Đóng cưỡng bức trên báo cáo; xong thì báo nơi mở (danh sách, trang) và đọc lại báo cáo. */
  openForceClose(): void {
    if (!this.report || !this.mayForceClose) return;
    this.dialog.open(ShiftForceFormComponent, {
      data: { dto: this.report.shift, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => { this.data.onChanged?.(); this.reload(); } },
      autoFocus: false, disableClose: true, panelClass: ['dialog-lg'],
    });
  }

  /** Cho phép in kèm danh sách giao dịch — chỉ khi số tiền không bị ẩn (R-10-05-30). */
  get appendixAllowed(): boolean { return !!this.report && !this.report.numbersHidden; }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống ⇒ dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Nạp lại dữ liệu của hộp, thay lượt nạp đang chờ. */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    this.errorMessage = '';
    this.loadSubscription = this.service.report(this.data.dto.id).subscribe({
      next: (res) => {
        const outcome = this.responseAdapter.mutation(res);
        const report = outcome.ok ? this.responseAdapter.payload<ShiftReportDTO>(res) : null;
        if (!report) {
          this.loadState = 'missing';
          this.errorMessage = outcome.message ?? '';
        } else {
          this.report = report;
          this.build(report);
          this.loadState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Dựng các hàng ct-info khối 1 (thông tin ca) và khối 2 (tiền mặt); số kỳ vọng hiện «ẩn tới khi đóng ca» với chủ ca của ca chưa đóng. */
  private build(r: ShiftReportDTO): void {
    const t = (key: string) => this.translate.instant(`shift.report.${key}`);
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption => ({ label: t(key), isTranslate: false, value: value === '' ? null : value, ...extra });
    const hidden = this.translate.instant('shift.report.hidden');
    const num = (v: number | null | undefined) => (r.numbersHidden ? hidden : this.money(v));
    this.headerInfo = [
      row('hotel', r.hotelName),
      row('shiftId', r.shift.id, { valueClass: 'g-text--strong' }),
      row('owner', r.shift.userObject?.displayName ?? r.shift.userId),
      row('openedAt', systemAt(r.shift.businessDate, r.shift.openedAt), { type: 'datetime' }),
      row('closedAt', systemAt(r.shift.closedBusinessDate, r.shift.closedAt), { type: 'datetime' }),
      row('closeKind', r.shift.closeKind === null ? '' : this.translate.instant(r.shift.closeKind === SHIFT_CLOSE_KIND.Forced ? 'shift.closeKindValue.forced' : 'shift.closeKindValue.normal')),
      row('status', this.translate.instant(`shift.statusValue.${statusKey(r.status)}`)),
    ];
    this.cashInfo = [
      row('openingCashAtOpen', this.money(r.openingCashAtOpen)),
      row('suggested', r.suggestedOpeningCash === null ? '' : this.money(r.suggestedOpeningCash)),
      row('openingDelta', r.openingDelta === null ? '' : this.money(r.openingDelta)),
      row('openingReason', r.openingReason ?? ''),
      row('totalCashIn', num(r.totalCashIn)),
      row('totalCashOut', num(r.totalCashOut)),
      row('totalDrop', num(r.totalDrop)),
      row('totalPayout', num(r.totalPayout)),
      row('expectedCash', num(r.expectedCash), { valueClass: 'g-text--strong' }),
      row('countedCash', r.numbersHidden ? hidden : this.money(r.shift.countedCash)),
      row('firstCountedCash', r.numbersHidden ? hidden : this.money(r.firstCountedCash)),
      row('firstCountedAt', r.numbersHidden ? '' : (systemAt(r.firstCountedBusinessDate, r.firstCountedAt) ?? ''), { type: 'datetime' }),
      row('recountCount', r.recountCount),
      row('difference', r.numbersHidden ? hidden : this.money(r.shift.difference), { valueClass: 'g-text--strong' }),
      row('differenceReason', r.numbersHidden ? '' : (r.differenceReason ?? '')),
      row('approver', [r.approverName, r.approverNote].filter(Boolean).join(' — ')),
    ];
  }

  /** Định dạng ngày dd/MM/yyyy; không hợp lệ ⇒ rỗng. */
  fmtDate(value: string | null | undefined): string { return value ? formatDmy(value) : ''; }

  /** Định dạng ngày giờ theo vi-VN; không hợp lệ ⇒ rỗng. */
  fmtDateTime(value: string | null | undefined): string {
    if (!value) return '';
    const d = new Date(value);
    return Number.isNaN(d.getTime()) ? '' : d.toLocaleString('vi-VN', { hour12: false });
  }

  /** Dòng «theo ngày kinh doanh» kèm ngày đã định dạng. */
  get days() { return (this.report?.days ?? []).map((d) => ({ ...d, dateText: this.fmtDate(d.date) })); }

  /** Mốc đóng ngày nằm trong ca kèm ngày giờ đã định dạng. */
  get cuts() {
    const unknown = this.translate.instant('shift.cut.unknown');
    return (this.report?.dayCuts ?? []).map((c) => dayCutRow(c, unknown, (v) => this.fmtDate(v), (v) => this.fmtDateTime(v)));
  }

  /** Dòng «Sửa sổ» kèm ngày đã định dạng. */
  settleRows(list: ShiftSettleRowDTO[] | undefined) { return (list ?? []).map((x) => ({ ...x, dateText: this.fmtDate(x.dateSystem) })); }

  /** Dòng phụ lục giao dịch kèm ngày giờ đã định dạng. */
  get appendixRows() { return this.appendix.map((t) => ({ ...t, createdText: this.fmtDateTime(t.createdDate), dateText: this.fmtDate(t.dateSystem) })); }

  /** Các dòng bảng «theo phương thức thanh toán» kèm nhãn Có / Không của cột Tiền mặt. */
  get methods() {
    return (this.report?.methods ?? []).map((m) => ({ ...m, cashText: this.translate.instant(m.isCash ? 'shift.yes' : 'shift.no') }));
  }

  /** Dòng nộp két / chi tiền mặt kèm nhãn trạng thái và dấu «sau lần đếm đầu». */
  movementRows(kind: 'drops' | 'payouts') {
    const list = this.report?.[kind] ?? [];
    return list.map((m) => ({
      ...m,
      createdText: this.fmtDateTime(systemAt(m.businessDate, m.createdDate)),
      stateText: m.isVoided ? `${this.translate.instant('shift.movement.voided')}${m.voidReason ? ': ' + m.voidReason : ''}`
        : m.approvalStatus === null ? this.translate.instant('shift.movement.effective') : this.translate.instant(`shift.movement.approval.${m.approvalStatus}`),
      markText: [m.writtenAfterFirstCount ? this.translate.instant('shift.movement.afterCount') : '', m.voidedAfterFirstCount ? this.translate.instant('shift.movement.voidAfterCount') : ''].filter(Boolean).join(' · '),
    }));
  }

  /** Dòng chú thích khi khối 5a / 5b bị cắt trần 200 khoản mới nhất (R88, #27); rỗng khi đủ. */
  movementNote(kind: 'drops' | 'payouts'): string {
    const total = kind === 'drops' ? this.report?.dropCount : this.report?.payoutCount;
    const cut = editsTruncation(total, this.report?.[kind].length ?? 0);
    return cut ? this.translate.instant('shift.report.movementsTruncated', cut) : '';
  }

  /** Dòng chú thích khi khối 5c bị cắt trần 200 lần sửa mới nhất (R88); rỗng khi đủ. */
  get editsNote(): string {
    const cut = editsTruncation(this.report?.openingEditCount, this.report?.openingEdits.length ?? 0);
    return cut ? this.translate.instant('shift.report.editsTruncated', cut) : '';
  }

  /** Dòng lịch sử sửa tiền đầu ca kèm nhãn «ghi sau lần đếm đầu». */
  get editRows() {
    return (this.report?.openingEdits ?? []).map((e) => ({ ...e, createdText: this.fmtDateTime(systemAt(e.businessDate, e.createdDate)), markText: e.writtenAfterFirstCount ? this.translate.instant('shift.movement.afterCount') : '' }));
  }

  /** In: nạp phụ lục (nếu bật) theo trang; lỗi giữa chừng ⇒ KHÔNG mở hộp in (PRINT_APPENDIX_FAILED). Hộp in là của trình duyệt (R-10-05-29). */
  async print(): Promise<void> {
    this.printNote = '';
    if (this.withAppendix && this.appendixAllowed) {
      this.appendixBusy = true;
      try {
        const rows: ShiftTransactionDTO[] = [];
        for (let page = 1; page <= MAX_APPENDIX_PAGES; page++) {
          const res = await firstValueFrom(this.service.transactions(this.data.dto.id, page, SHIFT_PAGE_SIZE));
          if (this.destroyed) return;
          if (!this.responseAdapter.mutation(res).ok) throw new Error('appendix');
          const part = this.responseAdapter.payload<ShiftTransactionDTO[]>(res) ?? [];
          rows.push(...part);
          if (part.length < SHIFT_PAGE_SIZE) break;
        }
        this.appendix = rows;
      } catch {
        this.printNote = this.translate.instant('shift.report.appendixFailed');
        return;
      } finally {
        this.appendixBusy = false;
        this.cdr.markForCheck();
      }
    } else {
      this.appendix = [];
    }
    this.cdr.detectChanges();
    try {
      window.print();
    } catch {
      this.printNote = this.translate.instant('shift.report.printBlocked');
    }
  }
}
