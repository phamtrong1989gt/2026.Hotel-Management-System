// folio.component.ts — màn CHỌN ĐƠN của route `folio` (mục menu SSO «Folio» — Nghiệp vụ ▸ Thu ngân): danh sách đơn đặt phòng (đọc `api/main/Reservation/SearchPaged`, cần quyền Reservation/Index) → bấm dòng mở M1 «Màn Folio của đơn»
// (hộp toàn màn hình). Folio chưa có endpoint tìm đơn riêng và FE của Đặt phòng không khai lối vào Folio ở đợt này ⇒ ghi GAP; lối vào từ hộp đơn / sơ đồ phòng làm khi các module đó khai nút.
// [dev 2026-12-09, bản mẫu đã chốt] Cột vẽ theo câu hỏi của THU NGÂN khi khách đến đóng tiền: mỗi ô MỘT dòng; cột nào máy chủ lọc được thì có ô lọc (chữ · trạng thái · đối tác · khoảng ngày); đơn ĐANG Ở đứng trước (`inHouseFirst` — người dùng chọn cột sắp thì theo cột).
// Ô «Người đặt» gửi `keyword` (tìm chung: mã · người đặt · tên đặt phòng · điện thoại · đối tác · số phòng · khách đang ở — lessons #23). Chip «Đang ở» · «Đi hôm nay» · «Còn nợ» = lối tắt `shortcut` 3 / 2 / 5 của Đặt phòng (mở màn KHÔNG chip nào sáng = lấy tất cả đơn; đang tìm CHỮ thì không gửi).
// Mã phòng và Folio còn nợ bị số dư cả đơn che lấy từ `Folio/GetOrderSummaries`. Chỉ dùng lớp lõi, KHÔNG SCSS riêng.
// [dev 2026-12-12] «Tính tiền phòng toàn khách sạn» chuyển từ màn Đóng ngày về đây (module chuyên trách). `?reservationId=` trên địa chỉ (vd «Mở chỗ sửa» của Đóng ngày) mở thẳng Folio của đơn đó.
import { ChangeDetectionStrategy, Component, Injector } from '@angular/core';
import { Observable, catchError, map, of, switchMap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, pageBtn, rowBtn, cellText, cellDate, cellUser, cellPill } from '@ui/base/base-main-module.component';
import { findDateRange, findSelectApi, findText } from '@ui/table/g-cell-find/find.model';
import type { ContextChange } from '@core/services/role-context.service';
import { FOLIO_ROLE_ACTIONS, FolioReservationRow } from './folio.model';
import { FolioPickerService } from './folio.service';
import { PICKER_KEYWORD_PARAM, PICKER_SHORTCUT_IDS, PICKER_SHORTCUT_PARAM, balanceState, briefRooms, checkKeyword, folioDate, folioMoney, noRoomLabelKey, pickerCounts, pickerQuery, withOrderSummaries } from './folio.util';
import { RESERVATION_STATUS_PILL, bookingNameLine, collectedText, roomsGuestsParams, signedMoneyText, statusOptions } from '../reservation/reservation.list.util';
import { FolioMainComponent } from './main/folio-main.component';
import { FolioRoomChargeData, FolioRoomChargeDialogComponent } from './room-charge/folio-room-charge-dialog.component';
import { FolioSettingFormComponent } from './setting/folio-setting-form.component';
import { balanceToneClass } from '../../shared/balance-tone.util';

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
  /** Máy chủ TỪ CHỐI bộ lọc (vd khoảng ngày quá 366 ngày) ⇒ hiện câu của máy chủ ở vùng rỗng, không báo «không có đơn khớp». */
  protected override showSearchRejection = true;

  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    // Thứ tự: những gì thu ngân hỏi + «Còn phải thu» đứng trước để màn 1366 thấy ngay; ngay sau là cột NGÀY (không phải số tiền) để chỗ lấp ló mép phải không bị đọc nhầm số.
    col('roomCodes', { label: 'folio.orderList.col.rooms', width: '132px', sortable: false, cell: cellText(), find: { ...findText({ placeholder: 'folio.orderList.find.room', maxLength: 20 }), param: 'roomCode' } }),
    // Tên đặt phòng chỉ đơn đoàn mới có ⇒ viết cạnh Người đặt, cột riêng ẩn sẵn (bật lại ở cấu hình cột — dev 2026-12-31).
    col('bookingName', { hidden: true, width: '160px', sortable: false, cell: cellText(), find: findText({ placeholder: 'folio.orderList.find.bookingName', maxLength: 100 }) }),
    col('ordererFullName', { width: '224px', sortable: false, cell: cellText(), find: { ...findText({ placeholder: 'folio.orderList.find.orderer', maxLength: 100 }), param: PICKER_KEYWORD_PARAM } }),
    col('ordererPhone', { label: 'folio.orderList.col.phone', width: '112px', sortable: false, cell: cellText(), find: findText({ placeholder: 'folio.orderList.find.phone', maxLength: 20 }) }),
    col('bookingReference', { label: 'folio.orderList.col.code', width: '132px', cell: cellText('strong'), find: findText({ placeholder: 'folio.orderList.find.code', maxLength: 50 }) }),
    col('status', { sortable: false, cell: cellPill(RESERVATION_STATUS_PILL), find: { type: 'select', items: () => this.statusItems, isNumber: true, multi: true, param: 'status' } }),
    col('folioBalance', { label: 'folio.orderList.col.due', headerTooltip: 'folio.orderList.tip.balance', width: '164px', sortable: false, align: 'right', cell: cellText() }),
    col('arrival', { label: 'folio.orderList.col.arrival', width: '116px', sortable: false, cell: cellText(), find: findDateRange({ compact: true }) }),
    col('departure', { label: 'folio.orderList.col.departure', width: '116px', sortable: false, cell: cellText(), find: findDateRange({ compact: true }) }),
    col('serviceAmount', { label: 'folio.orderList.col.service', width: '110px', sortable: false, align: 'right', cell: cellText() }),
    col('paidAmount', { label: 'folio.orderList.col.paid', width: '110px', sortable: false, align: 'right', cell: cellText() }),
    col('partnerName', { hidden: true, width: '200px', sortable: false, cell: cellText(), find: { ...findSelectApi('api/main/Reservation/SearchPartners', { value: 'id', label: 'name', param: 'partnerId', multi: true }) } }),
    col('createdUser', { width: '170px', sortable: false, hidden: true, cell: cellUser('createdUserObject') }),
    col('createdDate', { width: '170px', hidden: true, cell: cellDate(), find: findDateRange({ compact: true }) }),
    colAction(),
  ];

  /** Lỗi ô lọc hiện dưới hàng lọc (từ khoá quá dài). */
  filterError: string | null = null;

  /** Lượt tải vừa rồi tìm theo ô chữ nên bỏ lựa chọn chip ⇒ hiện dải gợi ý «đang tìm trong tất cả đơn». */
  searchSkipsChips = false;

  /** Số phòng đã tìm ở lượt tải vừa rồi — mã khớp đứng đầu ô «Phòng». */
  private searchedRoom = '';

  /** Mục chọn của ô lọc «Trạng thái» — dựng MỘT lần, giữ cùng một mảng. */
  private statusItems: { id: number; name: string }[] = [];

  private chipOptions: { id: number; name: string }[] = [];

  /** Lúc bấm nút trên dòng gần nhất — nút của dòng không chặn nổi bọt nên cú bấm đó KHÔNG được mở Folio lần nữa qua (rowClick). */
  private actionAt = 0;

  /** Bật hàng chip lối tắt (đếm lấy của Đặt phòng, chỉ giữ hai lối tắt của màn). */
  constructor(injector: Injector) {
    super(injector, FolioPickerService);
    this.initStatusChips({ param: PICKER_SHORTCUT_PARAM, multi: true, highlightMulti: true, order: PICKER_SHORTCUT_IDS }, () => this.chipOptions, (p) => this.service.count(p).pipe(map(pickerCounts)));
  }

  /** Nhãn chip và mục lọc trạng thái dịch rồi mới vào vòng đời lớp nền (hàng chip giữ nhãn của lần dựng đầu). */
  override ngOnInit(): void {
    const [inHouse, departure, owing] = PICKER_SHORTCUT_IDS;
    this.chipOptions = [
      { id: inHouse, name: this.translate.instant('folio.orderList.chip.inhouse') },
      { id: departure, name: this.translate.instant('folio.orderList.chip.departure') },
      { id: owing, name: this.translate.instant('folio.orderList.chip.owing') },
    ];
    this.statusItems = statusOptions((key) => this.translate.instant(key));
    super.ngOnInit();
    this.openFromAddress();
  }

  /** `?reservationId=` không phải ô lọc: gỡ khỏi tham số TRƯỚC lần tải đầu (bảng gọi sau khi dựng xong, địa chỉ được ghi lại không còn nó) rồi mở Folio của đơn. */
  private openFromAddress(): void {
    const params = this.params as Record<string, unknown>;
    const id = Number(params['reservationId']);
    delete params['reservationId'];
    if (Number.isInteger(id) && id > 0) this.openFolio({ id } as FolioReservationRow);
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

  /** Từ khoá quá dài báo lỗi và không gửi; ô chữ chưa đủ ký tự không gửi (`pickerQuery`); xin máy chủ xếp đơn đang ở trước. */
  override searchPageApi(): Observable<any> {
    const p = this.params as Record<string, any>;
    this.filterError = null;
    if (checkKeyword(p[PICKER_KEYWORD_PARAM]).error) {
      this.filterError = 'folio.err.keywordLong';
      delete p[PICKER_KEYWORD_PARAM];
    }
    const { query, skipped } = pickerQuery(this.convertArrayParamsToString(this.params));
    this.searchSkipsChips = skipped;
    this.searchedRoom = String(query['roomCode'] ?? '');
    query['inHouseFirst'] = true;
    return this.service.searchPaged(query).pipe(switchMap((res) => this.withFolioExtras(res)));
  }

  /** Ghép mã phòng + Folio còn nợ vào trang vừa tải RỒI mới vẽ (không nháy hai lần); đọc hỏng hoặc thiếu quyền Folio ⇒ giữ nguyên danh sách. */
  private withFolioExtras<T>(res: T): Observable<T> {
    const rows = (res as { data?: unknown } | null | undefined)?.data;
    if (!Array.isArray(rows) || !rows.length || !this.hasRole(this.roleKey.Index)) return of(res);
    return this.service.orderSummaries(rows.map((r: FolioReservationRow) => r.id)).pipe(
      map((extra) => withOrderSummaries(res, extra?.data)),
      catchError(() => of(res)),
    );
  }

  /** Đổi khách sạn / tài khoản: danh sách cũ không còn đúng ⇒ đổi tài khoản về bộ lọc lúc mở màn — không lọc gì (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account') { this.params = { pageIndex: 1, pageSize: this.defaultPageSize }; this.initParams(); }
    this.search();
  }

  /** Chữ «Còn nợ / Thừa / Đã cân» của ô «Dư nợ» (màu không phải kênh duy nhất). */
  balanceWord(row: FolioReservationRow): string { return `folio.list.chip.${balanceState(row.folioBalance ?? 0)}`; }

  /** Tông màu của số «Dư nợ»; bằng 0 / chưa có ⇒ chữ xám. */
  balanceClass(row: FolioReservationRow): string { return balanceToneClass(row.folioBalance ?? 0, this.untouched(row)); }

  /** Số của ô «Dư nợ»: không dấu âm (nghĩa nằm ở chữ đứng trước). */
  balanceText(row: FolioReservationRow): string { return folioMoney(Math.abs(row.folioBalance ?? 0)); }

  /** Chú giải của ô «Còn phải thu» (ô hẹp có thể cắt chữ — rê chuột thấy đủ). */
  balanceTitle(row: FolioReservationRow): string | null {
    if (this.untouched(row) || row.folioBalance === null || row.folioBalance === undefined) return null;
    return `${this.translate.instant(this.balanceWord(row))} ${this.balanceText(row)}`;
  }

  /** Chú giải ô ngày: luôn đủ ngày / tháng / năm; đơn có phòng đến / đi hôm nay thì nói thêm (ngày hiện là sớm / muộn nhất của đơn, có thể khác hôm nay). */
  dateTitle(value: string | null | undefined, today: boolean | undefined, todayKey: string): string | null {
    if (!value) return null;
    return today ? `${folioDate(value)} · ${this.translate.instant(todayKey)}` : folioDate(value);
  }

  /** Chưa có tiền dịch vụ, chưa thu gì và không Folio nào còn nợ ⇒ nói «Chưa phát sinh», không phải «Đã cân». */
  untouched(row: FolioReservationRow): boolean { return !row.serviceAmount && !row.paidAmount && !row.folioBalance && !row.hiddenOwingCount; }

  /** Số tiền kiểu «2.000.000». */
  money(value: number | null | undefined): string { return folioMoney(value); }

  readonly signedMoney = signedMoneyText;
  /** Tên đặt phòng khi KHÁC tên người đặt — viết cạnh người đặt, cùng nếp danh sách Đặt phòng. */
  readonly bookingNameLine = bookingNameLine;
  readonly collected = collectedText;

  /** Ô «Phòng»: mã phòng rút gọn (từ Folio); chưa có mã ⇒ null. */
  rooms(row: FolioReservationRow): ReturnType<typeof briefRooms> { return briefRooms(row.roomCodes, row.unassignedRooms, this.searchedRoom); }

  /** Chữ của ô «Phòng» khi đơn chưa có mã nào: «Chưa gán phòng», hoặc «n phòng chưa gán» khi đơn có nhiều phòng. */
  noRoomKey(row: FolioReservationRow): ReturnType<typeof noRoomLabelKey> { return noRoomLabelKey(row.unassignedRooms); }

  /** Chú giải rê chuột của ô «Phòng»: đủ mã phòng, kèm số phòng chưa gán. */
  roomsTitle(rooms: { full: string; unassigned: number }): string {
    return rooms.unassigned ? `${rooms.full} · ${this.translate.instant('folio.orderList.unassignedMore', { count: rooms.unassigned })}` : rooms.full;
  }

  /** Không đọc được phần Folio (thiếu quyền / lỗi) ⇒ ô «Phòng» vẫn nói «n phòng · m khách» của Đặt phòng. */
  roomsGuests(row: FolioReservationRow): { rooms: number; guests: number } | null { return roomsGuestsParams({ roomCount: row.roomCount, guestCount: row.guestCount ?? 0 }); }

  readonly runSearch = (): void => this.search();

  /** Khoá tham số của ô lọc cột (ưu tiên find.param). */
  findKey(column: any): string { return column?.find?.param || this.getParamKey(column); }

  /** Ghi giá trị ô lọc vào tham số tìm kiếm. */
  setFindValue(column: any, value: unknown): void { (this.params as any)[this.findKey(column)] = value; }

  /** Được tính tiền phòng (Folio/PostRoomCharge) — khoá chưa nạp ⇒ không. */
  get canChargeRooms(): boolean { return !!this.roleKey.PostRoomCharge && this.hasRole(this.roleKey.PostRoomCharge); }

  /** Nút đầu trang: Tính tiền phòng toàn khách sạn (quyền PostRoomCharge) · Cấu hình Folio (đọc cho mọi người có Index; sửa cần Edit) + nút nền. */
  get pageActions() {
    return [
      ...(this.canChargeRooms ? [pageBtn('hotel', this.translate.instant('folio.menu.roomChargeHotel'), () => this.openHotelRoomCharge(), { role: this.roleKey.PostRoomCharge, out: true })] : []),
      pageBtn('settings', this.translate.instant('folio.menu.setting'), () => this.openSetting(), { role: this.roleKey.Index, readSafe: true, out: false }),   // việc hiếm ⇒ menu ⋮
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  /** Hành động từng dòng: Mở Folio (quyền Index). */
  get rowActions() {
    return [
      rowBtn('receipt_long', (el: FolioReservationRow) => { this.actionAt = Date.now(); this.openFolio(el); }, {
        label: this.translate.instant('folio.row.open'), tooltip: this.translate.instant('folio.row.open'), role: this.roleKey.Index, out: true,
      }),
    ];
  }

  /** Bấm dòng một lần mở Folio (như danh sách Đặt phòng); bỏ qua cú bấm vừa thuộc nút tác vụ của dòng. */
  onRowClick(row: FolioReservationRow): void {
    if (Date.now() - this.actionAt < 400) return;
    this.openFolio(row);
  }

  /** Mở M1 «Màn Folio của đơn» (hộp toàn màn hình; không footer). Có ghi giao dịch ⇒ nạp lại đúng trang đang xem (số dư, số đếm chip). */
  openFolio(row: FolioReservationRow | null): void {
    if (!row || !this.hasRole(this.roleKey.Index)) return;
    this.dialog.open(FolioMainComponent, {
      data: { reservationId: row.id, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, onChanged: () => this.searchPage() },
      autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
  }

  /** Hộp tính tiền phòng THEO NGÀY cho mọi phòng đang ở của khách sạn (không gắn đơn); ghi xong ⇒ nạp lại trang đang xem. */
  openHotelRoomCharge(): void {
    if (!this.canChargeRooms) return;
    const data: FolioRoomChargeData = {
      reservationId: 0, bookingReference: '', folioKey: null, page: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey,
      bindingCode: 'ROOM_DAY', onChanged: () => this.searchPage(),
    };
    this.dialog.open(FolioRoomChargeDialogComponent, { data, autoFocus: false, disableClose: true, panelClass: ['dialog-2xl'] });
  }

  /** Mở M25 «Cấu hình Folio». */
  openSetting(): void {
    if (!this.hasRole(this.roleKey.Index)) return;
    this.dialog.open(FolioSettingFormComponent, {
      data: { modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }
}
