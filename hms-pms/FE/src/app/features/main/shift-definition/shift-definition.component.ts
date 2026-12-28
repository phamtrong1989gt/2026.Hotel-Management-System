// shift-definition.component.ts — S1 «Danh mục ca» (screens.yaml ShiftDefinitionList: type list; F-10-09 M10-F09-VIEW; prep-prompt «DEV CHỐT 2026-11-23» mục 4–5).
// Cột: STT · Tên · Giờ bắt đầu · Giờ kết thúc · Qua nửa đêm (tính ra) · Thứ tự · Trạng thái (pill «Đang dùng» / «Ngừng dùng» — UI-10-09-1, chữ NGUYÊN VĂN của SRS nên dùng cellBoolPill, KHÔNG preset «Sử dụng») · Số ca làm việc đã chọn (tính ra) · Ngày tạo · Ngày sửa (ẩn mặc định).
// Hàng tìm ở TIÊU ĐỀ CỘT chỉ có Tên + Trạng thái (UI-10-09-8). Sắp mặc định do máy chủ (Order, StartTime, Id tăng dần — R-10-09-21). Hàng chip: Tất cả · Đang dùng · Ngừng dùng (cột `isActive`, bool ⇒ chọn đơn).
// Nút trang: Thêm ca (quyền Create) · Xuất Excel (Export) · Nhập Excel (Create — A-140: Nhập = Thêm; máy chủ kiểm Edit + Create) · Lịch sử · Làm mới. Nút dòng: Sửa (bấm đúp cũng mở) · Ngừng dùng (CHỈ dòng Đang dùng) · Dùng lại (CHỈ dòng Ngừng dùng) — làm NGAY, KHÔNG hộp xác nhận (UI-10-09-3).
// KHÔNG ô chọn dòng / hàng loạt / Xoá (mỗi lệnh ghi cần ExpectedUpdatedDate + RequestId riêng; R-10-09-3). Mỗi lần bấm Ngừng dùng / Dùng lại = MỘT ý định: RequestId giữ khi bấm lại (lỗi mạng), đổi sau Thành công / ERR-STATE (R-10-09-15);
// mốc ExpectedUpdatedDate là `updatedDate` NGUYÊN CHUỖI của DÒNG người dùng đang thấy (R-10-09-16) — người khác đã đổi ⇒ ERR-STATE ⇒ toast + nạp lại danh sách.
// ĐỔI KHÁCH SẠN khi màn đang mở (A-140 C7 / A-145, khuôn Zone / BookingStatus): CHỈ khi đơn vị của vai trò THẬT SỰ đổi (`!sameHotel`) ⇒ tăng lượt `hotelTurn`, xoá lưới + ý định Ngừng / Dùng lại + số đếm chip, tải lại;
// hộp Nhập Excel mở ở lượt cũ KHÔNG gửi (kể cả kiểm thử) mà báo `shift-definition.hotelChanged`; Ngừng dùng / Dùng lại có kết quả về sau khi đổi khách sạn thì không báo theo tên ca cũ.

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { firstValueFrom, of } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colStt, colAction,
  pageBtn, exportBtn, importBtn, editRow, rowBtn,
  cellName, cellText, cellBoolText, cellBoolPillPreset, cellCreatedDate, cellUpdatedDate, findText, findBool,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { GImportDialogComponent, type ImportDialogResult } from '@ui/dialogs/import-dialog/import-dialog.component';
import { StatusOption } from '@ui/status-chips';
import { SHIFT_DEFINITION_PAGE_SIZE, ShiftDefinitionDTO } from './shift-definition.model';
import { ShiftDefinitionService } from './shift-definition.service';
import { buildActivePayload, canDeactivate, canImport, canReactivate, guardImportCall, intentRequestId, pruneToggleIntents, readSaveOutcome, toggleIntentKey } from './shift-definition.util';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';
import { ShiftDefinitionEditComponent } from './edit/shift-definition-edit.component';
import { ConfirmationDialogComponent, type ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';

@Component({
  selector: 'app-shift-definition',
  templateUrl: './shift-definition.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [ShiftDefinitionService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ShiftDefinitionComponent extends BaseMainModuleComponent<ShiftDefinitionDTO, ShiftDefinitionService> {
  override moduleName = 'ShiftDefinition';              // = id adm.RoleController đăng ký ở SSO (script sso-077) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;     // khoá lưu cấu hình cột
  override modulePrefix = 'shift-definition';           // kebab = khoá i18n gốc = tên thư mục

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('name', { sticky: true, cell: cellName(), find: findText() }),
    col('isActive', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13 — thay «Đang dùng / Ngừng dùng» của UI-10-09-1)
    // Hai cột giờ THUẦN «HH:mm» (chuỗi, KHÔNG phải ngày ISO): máy canh UI-07 đoán theo TÊN cột (…Time) nên khai khoá cột `startTimeText` / `endTimeText` + `field` = trường thật (GAP, decisions #21); không sắp được ở cột này (thứ tự mặc định đã theo giờ bắt đầu).
    col('startTimeText', { field: 'startTime', label: 'shift-definition.startTime', width: '130px', sortable: false, cell: cellText() }),
    col('endTimeText', { field: 'endTime', label: 'shift-definition.endTime', width: '130px', sortable: false, cell: cellText() }),
    col('isOvernight', { sortable: false, cell: cellBoolText() }),   // độ rộng do lõi tính (UL27)
    col('order', { hidden: true, width: '110px', cell: cellText() }),
    col('usedCount', { width: '190px', sortable: false, cell: cellText() }),
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /** Bổ sung khoá «không có vai trò» khi controller đã đăng ký ở SSO mà vai trò hiện tại thiếu quyền ⇒ nút ẩn thay vì hiện rồi bị 403. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Create', 'Edit', 'Deactivate', 'Reactivate', 'Export']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Mã ý định theo (dòng, hướng) của nút Ngừng dùng / Dùng lại — giữ khi bấm lại, xoá sau Thành công / ERR-STATE. */
  private readonly intents = new Map<string, string>();

  /** Id các dòng đang gọi API — chặn bấm đúp. */
  private readonly busyIds = new Set<number>();

  /** Dựng màn: gắn dịch vụ + nối hàng chip trạng thái (cột `isActive`, bool chọn đơn) với GET Count. */
  constructor(injector: Injector) {
    super(injector, ShiftDefinitionService);
    this.startStatusChips();
  }

  /** Bật (hoặc dựng lại từ đầu) hàng chip trạng thái: bộ nối mới của lớp nền ⇒ mọi số đếm về dấu chờ, lượt `Count` cũ bị huỷ; số mới được đếm sau lượt tải lưới thành công kế tiếp. */
  private startStatusChips(): void {
    this.initStatusChips({ param: 'isActive', boolParam: true, multi: false }, () => this.chipOptions(), (p) => this.service.count(p));
  }

  /** Đơn vị của vai trò ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (hộp Nhập Excel, kết quả Ngừng / Dùng lại đang bay) không được ghi / báo tiếp (A-140 C7, lessons #25). */
  private hotelTurn = 0;

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97; khuôn Zone / BookingStatus — A-140 C7, A-145). CHỈ phản ứng khi khách sạn THẬT SỰ đổi (`account` + đơn vị khác lúc tải); làm mới tài khoản cùng đơn vị ⇒ không làm gì.
   * Khách sạn khác ⇒ tăng lượt, bỏ NGAY dòng + tổng số + số đếm chip + ý định Ngừng / Dùng lại của khách sạn cũ (kể cả khi lượt tải mới lỗi), rồi xoá bộ lọc cũ và tải lại (`setDefaultFind` — lớp nền huỷ lượt tải đang bay).
   * Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: đổi trạng thái lưới, gọi SearchPaged + Count.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    const department = this.roleContext.currentDepartment;
    if (sameHotel(this.loadedDepartment, department)) return;
    this.loadedDepartment = department;
    this.hotelTurn++;
    this.intents.clear();
    this.listData = [];
    if (this.paginator) this.paginator.length = 0;
    this.startStatusChips();
    this.setDefaultFind();
  }

  /**
   * Hộp Nhập Excel dùng chung của lõi (ghi đè `openImportDialog` của lớp nền, cùng hộp `GImportDialogComponent`, cùng khoá ghi `refuseWrite` / `writeRefused`) + chặn ĐỔI KHÁCH SẠN (A-145):
   * hộp mở ở lượt `hotelTurn` nào chỉ gửi kiểm thử / nhập thật ở đúng lượt đó (`guardImportCall`); khách sạn đổi ⇒ hộp hiện câu `shift-definition.hotelChanged`, KHÔNG gọi máy chủ, KHÔNG nạp lại lưới (lưới đã tự tải khách sạn mới).
   * Tham số: như lớp nền. Tác dụng phụ: mở hộp; GET ImportTemplate / POST Import khi người dùng thao tác.
   */
  override openImportDialog(opts?: { title?: string; maxRows?: number }) {
    if (this.refuseWrite()) return;
    const opened = this.writeStamp();
    const turn = this.hotelTurn;
    const title = opts?.title ?? this.translate.instant(`${this.modulePrefix}.title`);
    const importCall = guardImportCall(turn, () => this.hotelTurn,
      (file: File, dryRun: boolean) => (!dryRun && this.writeRefused(opened)
        ? of({ status: false, message: this.translate.instant('base.writeLocked') })
        : this.service.importExcel(file, dryRun)),
      () => of({ status: false, message: this.translate.instant('shift-definition.hotelChanged') }));
    this.dialog.open(GImportDialogComponent, {
      data: { title, maxRows: opts?.maxRows, template: () => this.service.importTemplate(), import: importCall },
      panelClass: 'dialog-lg', autoFocus: false, disableClose: true,
    }).afterClosed().subscribe((res: ImportDialogResult | undefined) => { if (res?.imported && turn === this.hotelTurn) this.searchPage(); });
  }

  /** Hai chip trạng thái bool (id 1 = Sử dụng, 0 = Ngừng sử dụng) — nhãn qua i18n của module; dev 2026-12-24 chốt review UX D13 thay «Đang dùng / Ngừng dùng» (UI-10-09-1) bằng nhãn chuẩn «Sử dụng / Ngừng sử dụng». */
  private chipOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('shift-definition.chipOn') }, { id: 0, name: this.translate.instant('shift-definition.chipOff') }];
  }

  /** Cỡ trang mặc định 50 (R-10-09-21; máy chủ kẹp tối đa 100). */
  protected override get defaultPageSize(): number { return SHIFT_DEFINITION_PAGE_SIZE; }

  /** Nút trang: «Thêm ca» (UI-10-09-2) · Xuất Excel · Nhập Excel (quyền Create — A-140) · Lịch sử · Làm mới / trợ giúp của lớp nền. */
  get pageActions() {
    return [
      pageBtn('add', this.translate.instant('shift-definition.add'), () => this.openEditDialogLocal(null), { role: this.roleKey.Create, primary: true }),
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
      { ...importBtn(() => this.openImportDialog(), this.roleKey.Create), show: canImport((key) => this.hasRole(key), this.roleKey) },   // Nhập = THÊM ca: máy chủ đòi CẢ Edit (thuộc tính, R67) lẫn Create (thân action, A-140) ⇒ nút chỉ hiện khi đủ HAI quyền
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Nút dòng: Sửa · Ngừng dùng (dòng Đang dùng) · Dùng lại (dòng Ngừng dùng) · Lịch sử. KHÔNG Xoá (R-10-09-3). */
  get rowActions() {
    return [
      editRow((el: ShiftDefinitionDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      rowBtn('toggle_off', (el: ShiftDefinitionDTO) => void this.toggleActive(el, false), {
        label: this.translate.instant('shift-definition.deactivate'), tooltip: this.translate.instant('shift-definition.deactivate'),
        role: this.roleKey.Deactivate, out: true, show: (el: ShiftDefinitionDTO) => canDeactivate(el),
      }),
      rowBtn('toggle_on', (el: ShiftDefinitionDTO) => void this.toggleActive(el, true), {
        label: this.translate.instant('shift-definition.reactivate'), tooltip: this.translate.instant('shift-definition.reactivate'),
        role: this.roleKey.Reactivate, out: true, show: (el: ShiftDefinitionDTO) => canReactivate(el),
      }),
      { ...this.historyRowAction, out: true },
    ];
  }

  /** Sau mỗi lượt tải danh sách: bỏ ý định Ngừng dùng / Dùng lại của dòng đã đổi mốc (không còn khớp dòng nào đang hiện) — lần bấm sau là ý định MỚI, không gửi lại mã cũ. */
  override afterLoadData(): void {
    pruneToggleIntents(this.intents, this.listData);
  }

  /** Mở hộp thêm / sửa (dialog-md); `null` = Thêm. */
  openEditDialogLocal(data: ShiftDefinitionDTO | null) {
    super.openEditDialog(ShiftDefinitionEditComponent, data, 'dialog-md');
  }

  /**
   * Ngừng dùng / Dùng lại MỘT ca NGAY; CHỈ khi Ngừng dùng mà máy chủ báo còn ca làm việc chưa đóng đang chọn ca này thì hỏi rồi gửi lại CÙNG RequestId kèm `confirmUsed` (R-10-09-24, A-241). Tham số: `row` — dòng đang thấy (mốc `updatedDate` nguyên chuỗi); `activate` — true = Dùng lại.
   * Tác dụng phụ: POST DeactivateShiftDefinition / ReactivateShiftDefinition với RequestId theo ý định; toast; LUÔN nạp lại danh sách (ERR-STATE ⇒ thấy trạng thái thật). Lỗi mạng / HTTP: interceptor chung báo, RequestId được GIỮ để bấm lại không ghi trùng.
   */
  async toggleActive(row: ShiftDefinitionDTO, activate: boolean): Promise<void> {
    if (this.busyIds.has(row.id)) return;
    this.busyIds.add(row.id);
    const key = toggleIntentKey(row, activate);   // gắn mốc updatedDate của dòng: dòng đã đổi ⇒ ý định MỚI (lessons #22)
    const turn = this.hotelTurn;
    try {
      const send = (confirmUsed: boolean) => {
        const payload = buildActivePayload(row, intentRequestId(this.intents, key), confirmUsed);
        return firstValueFrom(activate ? this.service.reactivateShiftDefinition(payload) : this.service.deactivateShiftDefinition(payload));
      };
      let res = await send(false);
      if (turn === this.hotelTurn && readSaveOutcome(res).needsConfirm) {
        if (!(await this.askDeactivateOpen(row, readSaveOutcome(res).openShiftCount))) return;   // Huỷ ⇒ không ghi, giữ nguyên lưới
        if (turn !== this.hotelTurn) { this.gSnack.warn({ title: this.translate.instant('shift-definition.hotelChangedKept') }); return; }   // người dùng vừa bấm đồng ý ⇒ phải báo là không ghi
        res = await send(true);
      }
      if (turn !== this.hotelTurn) return;   // khách sạn đổi trong lúc chờ: lưới đã xoá + tải khách sạn mới, ý định cũ đã bỏ ⇒ không báo theo ca của khách sạn cũ, không nạp lại lần hai
      const outcome = readSaveOutcome(res);
      if (outcome.renewRequestId) this.intents.delete(key);
      if (outcome.ok) this.gSnack.success({ title: this.translate.instant(activate ? 'shift-definition.reactivated' : 'shift-definition.deactivated', { name: row.name }) });
      else this.gSnack.warn({ title: outcome.message || this.translate.instant('shift-definition.toggleFailed') });
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo; giữ RequestId trong `intents`
    } finally {
      this.busyIds.delete(row.id);
    }
    this.searchPage();
  }

  /** Hộp «Ngừng sử dụng ca [Tên]?» nêu số ca làm việc chưa đóng đang chọn ca này (R-10-09-24). Trả về: true khi bấm Ngừng sử dụng. */
  private async askDeactivateOpen(row: ShiftDefinitionDTO, n: number): Promise<boolean> {
    const data: ConfirmationDialogData = {
      title: this.translate.instant('shift-definition.confirmDeactivate.title', { name: row.name }),
      message: this.translate.instant('shift-definition.confirmDeactivate.message', { n }),
      variant: 'warn',
      okLabel: this.translate.instant('shift-definition.confirmDeactivate.ok'),
      cancelLabel: this.translate.instant('shift-definition.confirmDeactivate.cancel'),
    };
    return (await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] }).afterClosed(), { defaultValue: false })) === true;
  }
}
