// guest-list/declaration-guest-list.component.ts — M16 «Danh sách khách lưu trú giao công an» (screens.yaml DeclarationGuestList, list chỉ đọc kiểu «xuất sổ»; F-07-07). Route `declaration/guest-list`.
// Hàng lọc riêng phía trên (filterRow: false — UI-07-07-2): Kiểu lọc ngày (Một ngày · Khoảng ngày) · Ngày lưu trú | Từ ngày – Đến ngày (mặc định ngày hệ thống; ≤ 31 ngày) · Quốc tịch · Trạng thái khai báo ·
// Số phòng; cuối hàng «Xem» (chính) · «Đặt lại» (không chạy lại) · «Xuất Excel» · «In» (quyền Export; khoá khi chưa Xem / không có dòng / vượt 5.000 / đang xử lý — UI-07-07-6).
// Chưa bấm Xem thì KHÔNG tải (UI-07-07-10). `LogView` = true CHỈ ở lần bấm Xem; đổi trang không ghi thêm nhật ký (decisions #16). Lọc của LƯỢT XEM được chụp lại: đổi ô lọc mà chưa bấm Xem
// thì Xuất / In / đổi trang vẫn theo lượt đã xem (lessons #14). Excel chỉ có bảng (máy chủ); khối đầu (khách sạn, kỳ, người lập) làm ở BẢN IN của FE (PrintGuestList + `window.print()`;
// bố cục A4 HOÃN — ui-debt.md). Dữ liệu cá nhân chỉ ở bảng / bản in, không vào URL / kho trình duyệt / nhật ký FE (isChangeUrl = false).

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription, firstValueFrom, tap } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, cellText, cellName, cellDate } from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import {
  DECLARATION_GUEST_LIST_MAX, DECLARATION_GUEST_STATE, DECLARATION_NATIONALITY_KIND, DECLARATION_PAGE_SIZE, DECLARATION_ROLE_ACTIONS, DECLARATION_ROOM_CODE_MAX,
  DeclarationFilterDefaultsDTO, DeclarationGuestListPrintDTO, DeclarationGuestListRowDTO,
} from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { buildGuestListCommand, failClosedRoleKeys, guestListFilterError, guestListOutputBlock, guestListRange, messageText, toDateOnly } from '../declaration.util';
import { DeclarationTabsComponent } from '../parts/declaration-tabs.component';
import { stableDayDate } from '../../../shared/stable-day-date.util';
import { saveFileResponse } from '../parts/declaration-pills';

/** Cột bảng của bản in (cùng thứ tự tệp Excel — F-07-07 «Bản in»). */
const PRINT_COLUMNS: readonly SimpleTableColumn<DeclarationGuestListRowDTO>[] = [
  { key: 'sequence', label: 'declaration.guest.sequence', type: 'number', width: '3rem' },
  { key: 'fullName', label: 'declaration.guest.fullName' },
  { key: 'sex', label: 'declaration.guest.sex' },
  { key: 'birthday', label: 'declaration.guest.birthday', cell: cellDate() },
  { key: 'nationalityName', label: 'declaration.nationalityName' },
  { key: 'identificationText', label: 'declaration.guest.identificationText', mono: true },
  { key: 'address', label: 'declaration.guest.address' },
  { key: 'roomCode', label: 'declaration.roomCode', mono: true },
  { key: 'arrivalDate', label: 'declaration.guest.arrivalDate', cell: cellDate() },
  { key: 'departureDate', label: 'declaration.guest.departureDate', cell: cellDate() },
  { key: 'declarationStatusText', label: 'declaration.guest.declarationStatusText' },
];

/** Bộ lọc đã áp ở lượt Xem gần nhất. */
interface AppliedFilter { range: { from: string; to: string }; nationalityKind: number; declarationState: number | null; roomCode: string | null; }

@Component({
  selector: 'app-declaration-guest-list',
  templateUrl: './declaration-guest-list.component.html',
  imports: [SharedModule, GEmptyStateComponent, DeclarationTabsComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationGuestListComponent extends BaseMainModuleComponent<DeclarationGuestListRowDTO, DeclarationService> implements OnInit {
  override moduleName = 'Declaration';
  override tableColumnSettingKey = 'DeclarationGuestList';
  override modulePrefix = 'declaration';
  override pageSizeOptions = [20, 50, 100];
  override isPathToParrams = false;
  override isChangeUrl = false;

  // 11 cột theo screens.yaml DeclarationGuestList.columns (STT = colStt() của lõi, liên tục qua trang; bản in dùng Sequence của máy chủ). Không sắp, không hàng tìm ở cột (lọc ở hàng lọc).
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('roomCode', { label: 'declaration.roomCode', width: '90px', sortable: false, codeLength: 6, cell: cellText() }),
    col('fullName', { label: 'declaration.guest.fullName', width: '200px', sticky: true, sortable: false, cell: cellName() }),
    col('sex', { label: 'declaration.guest.sex', width: '80px', sortable: false, cell: cellText() }),
    col('birthday', { label: 'declaration.guest.birthday', width: '110px', sortable: false, cell: cellDate() }),
    col('address', { label: 'declaration.guest.address', width: '220px', sortable: false, cell: cellText() }),
    col('nationalityName', { label: 'declaration.nationalityName', width: '130px', sortable: false, cell: cellText() }),
    col('identificationText', { label: 'declaration.guest.identificationText', width: '220px', sortable: false, cell: cellText() }),
    col('arrivalDate', { label: 'declaration.guest.arrivalDate', width: '110px', sortable: false, cell: cellDate() }),
    col('departureDate', { label: 'declaration.guest.departureDate', width: '130px', sortable: false, cell: cellDate() }),
    col('declarationStatusText', { label: 'declaration.guest.declarationStatusText', width: '160px', sortable: false, cell: cellText() }),
  ];

  readonly printColumns = PRINT_COLUMNS;

  /** Ô lọc (chưa áp cho tới khi bấm Xem). */
  mode: 'day' | 'range' = 'day';
  day: string | null = null;
  from: string | null = null;
  to: string | null = null;
  nationalityKind = DECLARATION_NATIONALITY_KIND.All as number;
  declarationState: number | null = null;
  roomCode = '';
  readonly roomCodeMax = DECLARATION_ROOM_CODE_MAX;

  modeOptions: StatusOption[] = [];
  nationalityOptions: StatusOption[] = [];
  stateOptions: StatusOption[] = [];

  systemDate: string | null = null;
  hotel: DeclarationFilterDefaultsDTO | null = null;
  /** Đã bấm Xem ít nhất một lần (mở màn không tự chạy). */
  viewed = false;
  /** Tổng dòng của lượt gần nhất. */
  total = 0;
  /** Câu lỗi của máy chủ (vd không ghi được nhật ký) — giữ bộ lọc. */
  errorNote = '';
  /** Đang xuất / in. */
  running = false;
  /** Dữ liệu bản in đang hiện. */
  printData: DeclarationGuestListPrintDTO | null = null;

  private applied: AppliedFilter | null = null;
  private logViewNext = false;
  private defaultsSub?: Subscription;

  constructor(injector: Injector) {
    super(injector, DeclarationService);
  }

  /** Cỡ trang mặc định 50 (DeclarationRules.DefaultPageSize; tối đa 100). */
  protected override get defaultPageSize(): number { return DECLARATION_PAGE_SIZE; }

  /** Dựng danh mục tĩnh đã dịch rồi chạy vòng đời lớp nền (và nạp dữ liệu phụ của màn). */
  override ngOnInit() {
    this.modeOptions = [{ id: 0, name: this.translate.instant('declaration.guest.modeDay') }, { id: 1, name: this.translate.instant('declaration.guest.modeRange') }];
    this.nationalityOptions = Object.values(DECLARATION_NATIONALITY_KIND).map((id) => ({ id, name: this.translate.instant(`declaration.guest.nationalityKinds.${id}`) }));
    this.stateOptions = Object.values(DECLARATION_GUEST_STATE).map((id) => ({ id, name: this.translate.instant(`declaration.guest.states.${id}`) }));
    super.ngOnInit();
    this.loadDefaults();
  }

  /** FAIL-CLOSED quyền (RD-75). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, DECLARATION_ROLE_ACTIONS);
  }

  /** Chưa bấm Xem ⇒ không tải. */
  override searchPage(): void {
    if (!this.viewed || !this.applied) {
      this.isProcess.listDataTable = false;
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** GET SearchGuestList theo lọc đã áp; `logView` chỉ ở lượt ngay sau bấm Xem. */
  override searchPageApi(): Observable<any> {
    const p = this.params as Record<string, unknown>;
    const a = this.applied!;
    const logView = this.logViewNext;
    this.logViewNext = false;
    const cmd = buildGuestListCommand(a.range, a.nationalityKind, a.declarationState, a.roomCode, logView, Number(p['pageIndex'] ?? 1), Number(p['pageSize'] ?? DECLARATION_PAGE_SIZE));
    return this.service.searchGuestList(cmd).pipe(tap((res) => {
      const outcome = this.responseAdapter.mutation(res);
      this.errorNote = outcome.ok ? '' : messageText(outcome.message) || this.translate.instant('declaration.guest.loadFailed');
      this.total = outcome.ok ? this.responseAdapter.paged<DeclarationGuestListRowDTO>(res).total : 0;
    }));
  }

  /** Đổi VAI TRÒ (khách sạn khác — lessons #25): xoá kết quả, nạp lại ngày hệ thống; KHÔNG tự chạy lại (mỗi lần Xem ghi nhật ký). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    this.viewed = false;
    this.applied = null;
    this.total = 0;
    this.listData = [];
    this.printData = null;
    this.loadDefaults();
  }

  /** Ngày hệ thống + đầu in (GetFilterDefaults). */
  private loadDefaults(): void {
    this.defaultsSub?.unsubscribe();
    this.defaultsSub = this.service.filterDefaults().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        this.hotel = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<DeclarationFilterDefaultsDTO>(res) ?? null : null;
        this.systemDate = toDateOnly(this.hotel?.systemDate);
        this.resetFilter();
        this.cdr.markForCheck();
      },
      error: () => undefined,
    });
  }

  /** Lỗi bộ lọc hiện tại (khoá i18n) hoặc null — khoá nút «Xem», câu ở `title` của nút (không vẽ chữ lỗi ở hàng lọc — UL34). */
  get filterError(): string | null {
    const e = guestListFilterError(this.mode, this.day, this.from, this.to, this.roomCode);
    return e ? `declaration.guest.err.${e}` : null;
  }

  /** Lý do khoá Xuất / In (khoá i18n) hoặc null. */
  get outputBlock(): string | null {
    const b = guestListOutputBlock(this.viewed && !this.errorNote, this.total, this.running);
    return b ? `declaration.guest.block.${b}` : null;
  }

  /** Vượt 5.000 dòng. */
  get tooMany(): boolean { return this.total > DECLARATION_GUEST_LIST_MAX; }

  /** Kiểu lọc dạng số cho ct-choice-group (0 Một ngày · 1 Khoảng ngày). */
  get modeValue(): number { return this.mode === 'day' ? 0 : 1; }
  /** Đổi kiểu lọc ngày (0 Một ngày · 1 Khoảng ngày). */
  setMode(value: unknown): void { this.mode = Number(value) === 1 ? 'range' : 'day'; }

  /** Ô ngày (ct-date nhận Date) — Date ỔN ĐỊNH theo ngày: Date mới mỗi lượt kiểm làm `[ngModel]` lặp kiểm thay đổi vô hạn (treo màn 2026-12-03). */
  asDate(day: string | null): Date | null {
    return stableDayDate(day);
  }
  /** Ghi một ô ngày của hàng lọc dưới dạng yyyy-MM-dd. */
  setDay(which: 'day' | 'from' | 'to', value: unknown): void { this[which] = toDateOnly(value); }

  /** «Đặt lại bộ lọc»: về ngày hệ thống, Tất cả; KHÔNG chạy lại. */
  resetFilter(): void {
    this.mode = 'day';
    this.day = this.from = this.to = this.systemDate;
    this.nationalityKind = DECLARATION_NATIONALITY_KIND.All;
    this.declarationState = null;
    this.roomCode = '';
  }

  /** «Xem»: chụp bộ lọc, ghi nhật ký một lần (LogView), về trang 1. */
  view(): void {
    if (this.filterError || !this.hasRole(this.roleKey['Index'])) return;
    const range = guestListRange(this.mode, this.day, this.from, this.to)!;
    this.applied = { range, nationalityKind: this.nationalityKind, declarationState: this.declarationState, roomCode: this.roomCode.trim() || null };
    this.viewed = true;
    this.logViewNext = true;
    this.printData = null;
    this.search();
  }

  /** Thân lệnh cho Xuất / In (lọc của lượt Xem, mọi dòng). */
  private outputCommand() {
    const a = this.applied!;
    return buildGuestListCommand(a.range, a.nationalityKind, a.declarationState, a.roomCode, false, 1, DECLARATION_GUEST_LIST_MAX);
  }

  /** «Xuất Excel» (POST ExportGuestList): tệp ⇒ tải; từ chối ⇒ toast đúng câu máy chủ. */
  async exportGuestList(): Promise<void> {
    if (this.outputBlock || !this.applied || !this.hasRole(this.roleKey['Export'])) return;
    this.running = true;
    this.gSnack.success({ title: this.translate.instant('declaration.guest.exporting') });
    try {
      const resp = await firstValueFrom(this.service.exportGuestList(this.outputCommand()));
      const error = await saveFileResponse(resp, 'DanhSachKhachLuuTru.xlsx', this.translate.instant('declaration.guest.exportFailed'));
      if (error) this.gSnack.error({ title: error });
    } catch {
      this.gSnack.error({ title: this.translate.instant('declaration.guest.exportFailed') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** «In» (POST PrintGuestList — máy chủ ghi nhật ký): dựng bản in rồi mở hộp in của trình duyệt. */
  async printGuestList(): Promise<void> {
    if (this.outputBlock || !this.applied || !this.hasRole(this.roleKey['Export'])) return;
    this.running = true;
    try {
      const res = await firstValueFrom(this.service.printGuestList(this.outputCommand()));
      const outcome = this.responseAdapter.mutation(res);
      const data = outcome.ok ? this.responseAdapter.payload<DeclarationGuestListPrintDTO>(res) : null;
      if (!data) {
        this.gSnack.error({ title: messageText(outcome.message) || this.translate.instant('declaration.guest.printFailed') });
        return;
      }
      this.printData = data;
      this.cdr.detectChanges();
      window.print();
    } catch {
      this.gSnack.error({ title: this.translate.instant('declaration.guest.printFailed') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** Đóng bản in. */
  closePrint(): void { this.printData = null; }

  /** Người lập (tài khoản đang đăng nhập). */
  get preparedBy(): string {
    const a = this.roleContext.accountInfo as { fullName?: string; displayName?: string; userName?: string } | null | undefined;
    return a?.fullName || a?.displayName || a?.userName || '';
  }

  /** Nút trang: chỉ trợ giúp (UI-07-07-9 — không Lịch sử). */
  get pageActions() {
    return [this.baseHelpAction];
  }
}
