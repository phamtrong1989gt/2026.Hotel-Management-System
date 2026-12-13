// parts/declaration-police-box.component.ts — HỘP «Danh sách khách lưu trú giao công an» (dialog-2xl; danh sách trong hộp, fe-patterns §B17; F-07-07) thay màn riêng cũ. Hàng lọc 4 cột + nút Xem /
// Đặt lại / Xuất Excel / In; lưới chưa tải tới khi bấm Xem. `logView` chỉ true ở lượt tải do nút Xem (decisions #16). «In» đổi thân hộp sang bản in (máy chủ ghi nhật ký «In»); «In trang này»
// đưa MỘT bản sao của khối bản in ra ngoài <body> rồi gọi window.print — chỉ in bản danh sách, không in khung app / lớp phủ (kiểu `.pms-print-root` ở styles.scss).

import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Injector, Inject, OnInit, ViewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription, firstValueFrom, tap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, cellText, cellName, cellDate } from '@ui/base/base-main-module.component';
import { StatusOption } from '@ui/status-chips';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { stableDayDate } from '../../../shared/stable-day-date.util';
import {
  DECLARATION_GUEST_LIST_MAX, DECLARATION_GUEST_STATE, DECLARATION_NATIONALITY_KIND, DECLARATION_PAGE_SIZE, DECLARATION_ROLE_ACTIONS, DECLARATION_ROOM_CODE_MAX,
  DeclarationFilterDefaultsDTO, DeclarationGuestListPrintDTO, DeclarationGuestListRowDTO,
} from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { buildGuestListCommand, failClosedRoleKeys, guestListFilterError, guestListOutputBlock, guestListRange, messageText, toDateOnly } from '../declaration.util';
import { saveFileResponse } from './declaration-pills';
import { clearPrintSheet, printSheetOnly } from './declaration-print';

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

interface AppliedFilter { range: { from: string; to: string }; nationalityKind: number; declarationState: number | null; roomCode: string | null; }

@Component({
  selector: 'app-dcs-police-box',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './declaration-police-box.component.html',
  styleUrl: './declaration-police-box.component.scss',
})
export class DeclarationPoliceBoxComponent extends BaseMainModuleComponent<DeclarationGuestListRowDTO, DeclarationService> implements OnInit {
  override moduleName = 'Declaration';
  override modulePrefix = 'declaration';
  override tableColumnSettingKey = 'DeclarationGuestList';
  override isChangeUrl = false;                 // hộp không đọc / ghi URL của trang đứng sau
  override isPathToParrams = false;
  override isAutoHeightTable = false;
  override heightTable = 360;
  override pageSizeOptions = [20, 50, 100];

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('roomCode', { label: 'declaration.roomCode', width: '80px', sticky: true, sortable: false, codeLength: 6, cell: cellText() }),
    col('fullName', { label: 'declaration.guest.fullName', width: '200px', sticky: true, sortable: false, cell: cellName() }),
    col('sex', { label: 'declaration.guest.sex', width: '80px', sortable: false, cell: cellText() }),
    col('birthday', { label: 'declaration.guest.birthday', width: '110px', sortable: false, cell: cellDate() }),
    col('address', { label: 'declaration.guest.address', width: '260px', sortable: false, cell: cellText() }),
    col('nationalityName', { label: 'declaration.nationalityName', width: '130px', sortable: false, cell: cellText() }),
    col('identificationText', { label: 'declaration.guest.identificationText', width: '260px', sortable: false, cell: cellText() }),
    col('arrivalDate', { label: 'declaration.guest.arrivalDate', width: '110px', sortable: false, cell: cellDate() }),
    col('departureDate', { label: 'declaration.guest.departureDate', width: '150px', sortable: false, cell: cellDate() }),
    col('declarationStatusText', { label: 'declaration.guest.declarationStatusText', width: '170px', sortable: false, cell: cellText() }),
  ];

  readonly printColumns = PRINT_COLUMNS;
  readonly roomCodeMax = DECLARATION_ROOM_CODE_MAX;

  from: string | null = null;
  to: string | null = null;
  nationalityKind = DECLARATION_NATIONALITY_KIND.All as number;
  declarationState: number | null = null;
  roomCode = '';

  nationalityOptions: StatusOption[] = [];
  stateOptions: StatusOption[] = [];

  systemDate: string | null = null;
  viewed = false;
  total = 0;
  errorNote = '';
  running = false;
  printData: DeclarationGuestListPrintDTO | null = null;

  @ViewChild('sheet') private sheet?: ElementRef<HTMLElement>;

  private applied: AppliedFilter | null = null;
  private logViewNext = false;
  private defaultsSub?: Subscription;
  private readonly openedHotel = this.roleContext.currentDepartment;

  constructor(
    injector: Injector,
    private readonly dialogRef: MatDialogRef<DeclarationPoliceBoxComponent>,
    @Inject(MAT_DIALOG_DATA) public data: { roleKey: any; modulePrefix: string; moduleName?: string },
  ) {
    super(injector, DeclarationService);
  }

  /** Cỡ trang của hộp. */
  protected override get defaultPageSize(): number { return DECLARATION_PAGE_SIZE; }

  /** Dựng danh mục Quốc tịch / Trạng thái, mở lưới, nạp ngày hệ thống. */
  override ngOnInit() {
    // «Tất cả» của Quốc tịch = mục rỗng của ô chọn (nhãn ở placeholder) ⇒ danh sách chỉ còn Việt Nam / Nước ngoài (không hai dòng «Tất cả»).
    this.nationalityOptions = Object.values(DECLARATION_NATIONALITY_KIND).filter((id) => id !== DECLARATION_NATIONALITY_KIND.All)
      .map((id) => ({ id, name: this.translate.instant(`declaration.guest.nationalityKinds.${id}`) }));
    this.stateOptions = Object.values(DECLARATION_GUEST_STATE).map((id) => ({ id, name: this.translate.instant(`declaration.guest.states.${id}`) }));
    super.ngOnInit();
    this.injector.get(DestroyRef).onDestroy(clearPrintSheet);   // đóng hộp ⇒ không để bản sao in nằm lại dưới <body>
    this.loadDefaults();
  }

  /** Khoá quyền fail-closed. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, DECLARATION_ROLE_ACTIONS);
  }

  /** Chưa bấm Xem thì không tải. */
  override searchPage(): void {
    if (!this.viewed || !this.applied) {
      this.isProcess.listDataTable = false;
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Tải danh sách theo bộ lọc đã Xem (logView chỉ ở lượt do nút Xem). */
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

  /** Đổi khách sạn thì đóng hộp. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) this.close();
  }

  /** Đặt khoảng mặc định = ngày hệ thống. */
  private loadDefaults(): void {
    this.defaultsSub?.unsubscribe();
    this.defaultsSub = this.service.filterDefaults().pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe({
      next: (res) => {
        const data = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<DeclarationFilterDefaultsDTO>(res) : null;
        this.systemDate = toDateOnly(data?.systemDate);
        this.resetFilter();
        this.cdr.markForCheck();
      },
      error: () => undefined,
    });
  }

  /** Khoá i18n lý do khoá nút Xem. */
  get filterError(): string | null {
    const e = guestListFilterError('range', null, this.from, this.to, this.roomCode);
    return e ? `declaration.guest.err.${e}` : null;
  }

  /** Khoá i18n lý do khoá Xuất / In. */
  get outputBlock(): string | null {
    const b = guestListOutputBlock(this.viewed && !this.errorNote, this.total, this.running);
    return b ? `declaration.guest.block.${b}` : null;
  }

  /** Quá trần số dòng xuất / in. */
  get tooMany(): boolean { return this.total > DECLARATION_GUEST_LIST_MAX; }

  /** Ngày cho ct-date (cùng một đối tượng cho cùng một ngày — tránh lặp vòng kiểm). */
  asDate(day: string | null): Date | null { return stableDayDate(day); }

  /** Ghi ngày Từ / Đến. */
  setDay(which: 'from' | 'to', value: unknown): void { this[which] = toDateOnly(value); }

  /** Đưa bộ lọc về mặc định. */
  resetFilter(): void {
    this.from = this.to = this.systemDate;
    this.nationalityKind = DECLARATION_NATIONALITY_KIND.All;
    this.declarationState = null;
    this.roomCode = '';
  }

  /** Nút «Xem»: chốt bộ lọc rồi tải, máy chủ ghi một dòng nhật ký xem. */
  view(): void {
    if (this.filterError || !this.hasRole(this.roleKey['Index'])) return;
    const range = guestListRange('range', null, this.from, this.to)!;
    this.applied = { range, nationalityKind: this.nationalityKind, declarationState: this.declarationState, roomCode: this.roomCode.trim() || null };
    this.viewed = true;
    this.logViewNext = true;
    this.printData = null;
    this.search();
  }

  /** Nút «?»: cách chọn ngày và việc ghi nhật ký (thay dòng chú thích dưới hàng nút — dev 2026-12-13). */
  openGuide(): void { this.openHelpDialog(this.translate.instant('declaration.guest.helpBody'), this.translate.instant('declaration.guest.title')); }

  /** Lệnh Xuất / In: mọi dòng của bộ lọc đã Xem. */
  private outputCommand() {
    const a = this.applied!;
    return buildGuestListCommand(a.range, a.nationalityKind, a.declarationState, a.roomCode, false, 1, DECLARATION_GUEST_LIST_MAX);
  }

  /** Tải file Excel (POST ExportGuestList). */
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

  /** Lấy dữ liệu bản in (POST PrintGuestList) rồi đổi thân hộp sang bản in. */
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
    } catch {
      this.gSnack.error({ title: this.translate.instant('declaration.guest.printFailed') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** Quay lại danh sách. */
  closePrint(): void { this.printData = null; }

  /** In riêng bản danh sách. */
  printNow(): void {
    if (this.sheet) printSheetOnly(this.sheet.nativeElement);
  }

  /** Người lập bản in = tài khoản đang đăng nhập. */
  get preparedBy(): string {
    const a = this.roleContext.accountInfo as { fullName?: string; displayName?: string; userName?: string } | null | undefined;
    return a?.fullName || a?.displayName || a?.userName || '';
  }

  /** Hộp không có nút đầu. */
  get pageActions() { return []; }

  /** Lưới chỉ xem. */
  get rowActions() { return []; }

  /** Lưới chỉ xem. */
  get bulkActions() { return []; }

  /** Đóng hộp. */
  close(): void { this.dialogRef.close(); }
}
