// folio.component.ts — màn CHỌN ĐƠN của route `folio` (mục menu SSO «Folio» — Nghiệp vụ ▸ Thu ngân): danh sách đơn đặt phòng (đọc `api/main/Reservation/SearchPaged`, cần quyền Reservation/Index) → «Mở Folio» mở M1 «Màn Folio của đơn»
// (hộp toàn màn hình). Folio chưa có endpoint tìm đơn riêng và FE của Đặt phòng không khai lối vào Folio ở đợt này ⇒ ghi GAP; lối vào từ hộp đơn / sơ đồ phòng làm khi các module đó khai nút.
// Lọc: ô Tìm ở cột Mã đặt phòng (khoá `keyword`, ≥ 2 ký tự — lessons #23). UI/UX HOÃN: control có sẵn, KHÔNG SCSS riêng.
import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, rowBtn, cellText, cellDate, cellUser } from '@ui/base/base-main-module.component';
import { findText } from '@ui/table/g-cell-find/find.model';
import type { ContextChange } from '@core/services/role-context.service';
import { FOLIO_ROLE_ACTIONS, FOLIO_ROOM_STATUS_KEYS, FolioReservationRow } from './folio.model';
import { FolioPickerService } from './folio.service';
import { PICKER_KEYWORD_PARAM, checkKeyword } from './folio.util';
import { FolioMainComponent } from './main/folio-main.component';
import { FolioSettingFormComponent } from './setting/folio-setting-form.component';

@Component({
  selector: 'app-folio',
  templateUrl: './folio.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [FolioPickerService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioComponent extends BaseMainModuleComponent<FolioReservationRow, FolioPickerService> {
  override moduleName = 'Folio';
  override tableColumnSettingKey = 'Folio';
  override modulePrefix = 'folio';

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('bookingReference', { width: '150px', cell: cellText('strong'), find: { ...findText(), param: PICKER_KEYWORD_PARAM } }),
    col('bookingName', { width: '190px', sortable: false, cell: cellText() }),
    col('ordererFullName', { width: '190px', sortable: false, cell: cellText() }),
    col('partnerName', { width: '190px', sortable: false, cell: cellText() }),
    col('status', { width: '150px', sortable: false, cell: cellText() }),
    col('createdUser', { width: '170px', sortable: false, cell: cellUser('createdUserObject') }),
    col('createdDate', { width: '170px', cell: cellDate() }),
    colAction(),
  ];

  /** Lỗi ô lọc hiện dưới hàng lọc (từ khoá quá dài). */
  filterError: string | null = null;

  constructor(injector: Injector) {
    super(injector, FolioPickerService);
  }

  /** Cỡ trang mặc định 50 (Đặt phòng chỉ nhận 20 / 50 / 100). */
  protected override get defaultPageSize(): number { return 50; }

  /** Nạp khoá quyền; hành động khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn (fail-closed). */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    const keys = this.roleKey as Record<string, string | number>;
    if (declared) for (const a of FOLIO_ROLE_ACTIONS) keys[a] ??= `__no-role-${a}__`;
  }

  /** Kiểm từ khoá TRƯỚC khi gọi: < 2 ký tự không gửi; > 100 ký tự báo lỗi (cùng luật ô tìm của Đặt phòng). */
  override searchPageApi(): Observable<any> {
    const p = this.params as Record<string, any>;
    this.filterError = null;
    const word = checkKeyword(p[PICKER_KEYWORD_PARAM]);
    if (word.error) this.filterError = 'folio.err.keywordLong';
    if (!word.keyword) delete p[PICKER_KEYWORD_PARAM];
    return this.service.searchPaged(this.convertArrayParamsToString(this.params));
  }

  /** Xoá bộ lọc: về trang 1, cỡ trang mặc định rồi tìm lại. */
  override setDefaultFind(): void {
    this.params = { pageIndex: 1, pageSize: this.defaultPageSize };
    this.searchPage();
  }

  /** Đổi khách sạn / tài khoản: danh sách cũ không còn đúng ⇒ về bộ lọc mặc định (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') this.setDefaultFind(); else this.search();
  }

  readonly runSearch = (): void => this.search();

  /** Khoá tham số của ô lọc cột (ưu tiên find.param). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }

  /** Ghi giá trị ô lọc vào tham số tìm kiếm. */
  setFindValue(column: any, value: unknown): void { (this.params as any)[this.findKey(column)] = value; }

  /** Nhãn trạng thái đơn đã dịch (cùng bảng trạng thái với phòng-đơn). */
  statusText(row: FolioReservationRow): string { return this.translate.instant(`folio.statusName.${FOLIO_ROOM_STATUS_KEYS[row.status] ?? 'unknown'}`); }

  /** Nút đầu trang: Cấu hình Folio (đọc cho mọi người có Index; sửa cần Edit) + nút nền. */
  get pageActions() {
    return [
      pageBtn('settings', this.translate.instant('folio.menu.setting'), () => this.openSetting(), { role: this.roleKey.Index, readSafe: true }),
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Hành động từng dòng: Mở Folio (quyền Index). */
  get rowActions() {
    return [
      rowBtn('receipt_long', (el: FolioReservationRow) => this.openFolio(el), {
        label: this.translate.instant('folio.row.open'), tooltip: this.translate.instant('folio.row.open'), role: this.roleKey.Index, out: true,
      }),
    ];
  }

  /** Mở M1 «Màn Folio của đơn» (hộp toàn màn hình; không footer). */
  openFolio(row: FolioReservationRow | null): void {
    if (!row || !this.hasRole(this.roleKey.Index)) return;
    this.dialog.open(FolioMainComponent, {
      data: { reservationId: row.id, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey },
      autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
  }

  /** Mở M25 «Cấu hình Folio». */
  openSetting(): void {
    if (!this.hasRole(this.roleKey.Index)) return;
    this.dialog.open(FolioSettingFormComponent, {
      data: { modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }
}
