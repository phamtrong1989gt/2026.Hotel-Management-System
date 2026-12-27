// room.component.ts — M1 «Danh sách phòng» (screens.yaml RoomList, type: list) — gen bởi pt-dev (fe) từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk + Xuất / Nhập Excel.
// MÀN RIÊNG trong menu «Cấu hình khách sạn» (route FE `room` = RouterLink của adm.RoleController Room, script sso-073; A-90). THEO KHÁCH SẠN (H1 — khách sạn suy từ VAI TRÒ, không do màn gửi). HAI KHỐI CON (Phòng thông nhau / Ghi chú nâng cao) KHÔNG có màn / route /
// menu riêng — nằm trong hộp Sửa (edit/room-edit.component).
// Cùng khuôn Zone (#8) / Floor (#9) / Service (#15): ô chọn dòng (colSelect, đầu tiên) + menu hàng loạt. KHÁC chuẩn: KHÔNG xoá hàng loạt, KHÔNG bật lại hàng loạt (R-02-05-43, decisions #6 — `batchActions.presets: []`); hàng loạt: Đổi loại phòng · Gán ghi chú ·
// Ngừng sử dụng · «Khoá phòng» (THÊM ở #12 RoomBlock — gỡ hoãn của decisions #3: mở hộp khoá HÀNG LOẠT của module RoomBlock, quyền riêng RoomBlock/BatchCreate). Menu ⋮ của dòng phòng có «Khoá phòng» (mở hộp danh sách khoá của phòng đó, quyền RoomBlock/Index).
// Có Xuất Excel + Nhập Excel CHUẨN (xlsx, ≤ 1000 dòng — decisions #5).
// ĐỔI KHÁCH SẠN khi màn đang mở (review Room 2026-12-02, A-140 C7, lessons #25; khuôn Floor): `onContextChanged` xoá dòng + bỏ chọn + tăng lượt `hotelTurn` + đặt lại chip và bộ lọc Khu vực / Tầng / Loại phòng + tải lại; lệnh ghi hàng loạt còn treo của lượt cũ (hộp đổi loại / gán ghi chú / khoá, đếm tham chiếu, «thử lại») không gửi.
// Sắp mặc định `Order` tăng dần rồi `Code` do BE (R-02-05-19) — KHÔNG khai `order: true` ở cột Thứ tự (sẽ ghi đè thứ tự hai khoá của BE); người dùng vẫn bấm tiêu đề cột để sắp.
// Tìm ở TIÊU ĐỀ CỘT (khoá `<cột>_find` — lessons #1; màn KHÔNG dùng `#findTpl` nên không có `col.key ===`): Mã (chữ) · Khu vực / Tầng / Loại phòng (chọn MỘT qua API) · Trạng thái (Có / Không) — không ô tìm nhanh riêng (luật L4).
// LỖI MÃ KHÁCH SẠN (A-83, fe-patterns §B26): 400 HOTEL_NOT_ASSIGNED ⇒ toast chung + lưới «Thử lại» (dòng mô tả `room.loadError.hint`); 403 do `errorInterceptor` — màn KHÔNG có nhánh 403 riêng và KHÔNG gắn RAW_ERROR.

import { Component, DestroyRef, Injector, ChangeDetectionStrategy, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Observable, Subscription, firstValueFrom, forkJoin, map, of, switchMap, takeWhile } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, importBtn, pageBtn, editRow, rowBtn, bulkBtn, exportSelectedBulk,
  cellBoolPillPreset, cellName, cellText, cellCategory, cellCreatedDate, cellUpdatedDate, findText, findBool, findSelectApi,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { FindDef } from '@ui/table/g-cell-find/find.model';
import { createBusyGuard } from '@ui/dialogs/count-confirm/count-confirm';
import { createGuardedBulkConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { StatusOption } from '@ui/status-chips';
import { ROOM_GATE_KIND, ROOM_HOUSEKEEPING_ICONS, ROOM_PAGE_SIZE, ROOM_TYPE_FILTER_API, ROOM_ZONE_FILTER_API, RoomDTO, RoomFloorOptionDTO, RoomTypeOptionDTO, RoomZoneOptionDTO } from './room.model';
import { RoomService } from './room.service';
import {
  FilterOption, filterModesOf, filterOptionsOf, floorFilterApi, floorFilterOptionsOf, gateItemsOf, gateLines, isBatchSizeOk, optionsOf, roomIdsOf, summarizeGate, zoneIdFromFilter,
} from './room.util';
import { RoomEditComponent } from './edit/room-edit.component';
import { RoomRangeComponent } from './range/room-range.component';
import { RoomBulkComponent } from './bulk/room-bulk.component';
import { RoomBlockComponent } from '../room-block/room-block.component';
import { RoomBlockBatchComponent } from '../room-block/batch/room-block-batch.component';
import { RoomBlockService } from '../room-block/room-block.service';
import { roomBlockRoleKeys, roomRefOf, type BlockFormValues } from '../room-block/room-block.util';
import type { RoomBlockRoleKeys } from '../room-block/room-block.model';
import { HkStatusChipComponent } from '../../shared/hk-status-chip.component';

@Component({
  selector: 'app-room',
  templateUrl: './room.component.html',
  imports: [SharedModule, GEmptyStateComponent, HkStatusChipComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [RoomService, RoomBlockService],       // RoomBlockService: gọi BatchCreate của hộp khoá hàng loạt (#12)
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomComponent extends BaseMainModuleComponent<RoomDTO, RoomService> {
  override moduleName = 'Room';                          // = id adm.RoleController đăng ký ở SSO (script sso-073) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'room';                    // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml RoomList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Mã (ghim, đậm, tìm) · Khu vực · Tầng · Loại phòng (tên phẳng; ô lọc CHỌN MỘT qua API, tham số zoneId / floorId / roomTypeId)
  // · Thứ tự (chỉ để sắp) · Buồng phòng (chỉ hiện, nhãn từ categoryData `housekeepingStatuses`) · Trạng thái (cờ bật/tắt + ô lọc Có/Không) · Ngày tạo · Ngày sửa.
  // Khoá SẮP chỉ cho cột mà BE cho sắp (model.yaml search.sortableFields: Id · Order · Code · ZoneId · FloorId · RoomTypeId · Status · CreatedDate · UpdatedDate): ba cột tên phẳng và Buồng phòng `sortable: false` để bấm tiêu đề không rơi im về thứ tự mặc định.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ KHÔNG khai CODE-LEN thấp: dùng mặc định «chưa biết độ dài» = 190px (cùng Zone / Floor / Service). Ghim (sticky) theo spec.
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13 — thay cột icon ✓ / ✗ của DEVIATION cũ); độ rộng do lõi tính (UL27)
    // Khu vực / Tầng / Loại phòng: ô lọc CHỌN MỘT NẠP SẴN khi mở màn (dev 2026-12-24 chốt review UX S7 — không còn select-api mở ra rỗng): danh sách `zoneFilterOptions` / `floorFilterOptions` / `roomTypeFilterOptions` do `loadFilterLookups` nạp
    // (mọi khu vực / tầng / loại phòng, kể cả đã Ngừng sử dụng), nhãn chỉ tên (tầng trùng tên ⇒ «Khu · Tầng»), gửi `zoneId` / `floorId` / `roomTypeId`. Tầng KHÔNG cần chọn Khu vực trước. Nạp lỗi / danh sách đầy cỡ trần 20 của máy chủ (có thể bị cắt)
    // ⇒ đổi về select-api như cũ (gõ để tìm; Tầng cần Khu vực — xem `syncFloorFilter`) để không giấu mục nào.
    col('zoneName', { width: '130px', sortable: false, cell: cellText(), find: this.zoneFindSelect() }),
    col('floorName', { width: '120px', sortable: false, cell: cellText(), find: this.floorFindSelect() }),
    col('roomTypeName', { width: '150px', sortable: false, cell: cellText(), find: this.roomTypeFindSelect() }),
    col('order', { hidden: true, width: '100px', cell: cellText() }),                                                          // R-02-05-8 · chỉ để sắp, KHÔNG ô tìm (screens.yaml: không `find`)
    col('housekeepingStatus', { width: '140px', sortable: false, cell: cellCategory('housekeepingStatuses', { pill: true, icons: ROOM_HOUSEKEEPING_ICONS }) }),   // R-02-05-7 · MOD-05 ghi; chỉ hiện
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),   // D13: ẩn mặc định ⇒ 7 cột dữ liệu hiện (≤ 8)
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById · GetNextOrder · Search* · CountReferences · CountReferencesBatch) · Edit (Create · Edit · CheckGate · PreviewRange · CreateRange · BatchChangeRoomType · BatchAssignNote · BatchDeactivate
   * · ImportTemplate · Import) · Delete (Delete) · Export. KHÔNG có BatchDelete / BatchActivate.
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete', 'Export']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Khách sạn CHƯA có khu vực loại Hotel đang Sử dụng ⇒ không tạo được phòng (R-02-05-6): màn rỗng nhắc «Hãy tạo khu vực trước» và ẩn nút «Thêm phòng» / «Tạo theo dải» (điều kiện đọc từ SearchZones — nội dung FE).
   * BA trạng thái: `null` = CHƯA BIẾT (chưa kiểm xong — ẩn nút, không nháy hiện rồi ẩn) · `true` = chưa có khu vực (ẩn nút + «Hãy tạo khu vực trước») · `false` = có. Lần kiểm (chỉ chạy khi lưới rỗng và chưa lọc) lỗi ⇒ coi như CÓ (`false` — máy chủ chặn thật ở Create).
   */
  noActiveZone: boolean | null = null;

  private readonly destroyRef = inject(DestroyRef);

  /** Biểu tượng trạng thái buồng cho ô `#cellTpl`. */
  readonly hkIcons = ROOM_HOUSEKEEPING_ICONS;

  /** Dịch vụ của module RoomBlock (#12): chỉ dùng cho BatchCreate của «Khoá phòng» hàng loạt (provider ở `providers` của màn). */
  private readonly roomBlockService = inject(RoomBlockService);

  /** Khoá quyền RoomBlock đã tính (nhớ theo `roleControllers` — mảng mới mỗi vòng kiểm tra thay đổi không cần thiết). */
  private roomBlockKeysMemo?: { src: unknown; keys: RoomBlockRoleKeys };

  /**
   * Khoá quyền của controller RoomBlock (Index · BatchCreate… — quyền theo controller RoomBlock, KHÔNG theo quyền Room) cho hai mục «Khoá phòng». FAIL-CLOSED: controller chưa khai / thiếu hành động ⇒ khoá giả ⇒ mục ẩn.
   * Trả về: sáu khoá quyền (tính lại khi `categoryData.roleControllers` đổi).
   */
  get roomBlockKeys(): RoomBlockRoleKeys {
    const src = this.categoryData?.roleControllers;
    if (!this.roomBlockKeysMemo || this.roomBlockKeysMemo.src !== src) this.roomBlockKeysMemo = { src, keys: roomBlockRoleKeys(src) };
    return this.roomBlockKeysMemo.keys;
  }

  /** Lần kiểm «có khu vực Sử dụng không» đang bay (huỷ khi có lần tải mới / rời màn). */
  private zoneCheckSub?: Subscription;

  /** Khu vực đang lọc ở lần dựng ô lọc Tầng gần nhất (để chỉ dựng lại khi khu vực lọc ĐỔI) — chỉ dùng khi ô lọc Tầng ở chế độ select-api (`floorFilterIsApi`). */
  private floorFilterZone: number | null = null;

  // ── Ô LỌC KHU VỰC / TẦNG / LOẠI PHÒNG NẠP SẴN (dev 2026-12-24 chốt review UX S7) ─────────────────────────

  /** Mục của ba ô lọc (mọi khu vực / tầng / loại phòng của khách sạn, kể cả đã Ngừng sử dụng; nhãn chỉ tên). Mảng được THAY MỚI mỗi lần nạp (ô lọc đọc lại qua `items`). */
  zoneFilterOptions: FilterOption[] = [];
  floorFilterOptions: FilterOption[] = [];
  roomTypeFilterOptions: FilterOption[] = [];

  /** Ô lọc Khu vực / Tầng / Loại phòng đang ở chế độ select-api (nạp lỗi hoặc danh sách đầy cỡ trần có thể bị cắt) — mặc định chọn sẵn danh sách. */
  private zoneFilterIsApi = false;
  private floorFilterIsApi = false;
  private roomTypeFilterIsApi = false;
  /** Đã (hoặc đang) nạp ba danh sách — lượt kế tiếp chỉ nạp lại sau lỗi / đổi khách sạn. `filterLookupsTurn`: phản hồi của lượt cũ bị bỏ. */
  private filterLookupsRequested = false;
  private filterLookupsTurn = 0;

  /** Ô lọc Khu vực chọn sẵn danh sách (id số; nhãn chỉ tên) — tham số `zoneId`. */
  private zoneFindSelect(): FindDef { return { type: 'select', items: () => this.zoneFilterOptions, param: 'zoneId' }; }

  /** Ô lọc Tầng chọn sẵn danh sách (MỌI tầng, không cần chọn Khu vực trước) — tham số `floorId`. */
  private floorFindSelect(): FindDef { return { type: 'select', items: () => this.floorFilterOptions, param: 'floorId' }; }

  /** Ô lọc Loại phòng chọn sẵn danh sách — tham số `roomTypeId`. */
  private roomTypeFindSelect(): FindDef { return { type: 'select', items: () => this.roomTypeFilterOptions, param: 'roomTypeId' }; }

  /**
   * Nạp (một lần cho mỗi khách sạn) ba danh sách cho ô lọc: khu vực + loại phòng song song, rồi tầng của TỪNG khu vực (SearchFloors chỉ trả tầng của MỘT khu vực ⇒ một lệnh cho mỗi khu vực; khách sạn thường chỉ có vài khu vực).
   * Mọi phong bì lỗi / lỗi mạng ⇒ `applyFilterLookups(null)` (về select-api như cũ, lượt sau nạp lại). Thiếu quyền Index ⇒ không gọi. Tác dụng phụ: GET SearchZones / SearchRoomTypes / SearchFloors (Index, chỉ đọc).
   */
  private loadFilterLookups(): void {
    if (this.filterLookupsRequested || !this.hasRole(this.roleKey.Index)) return;
    this.filterLookupsRequested = true;
    const turn = ++this.filterLookupsTurn;
    const payloadOf = (res: unknown): unknown => (this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<unknown>(res) : null);
    forkJoin({ zones: this.service.searchFilterZones(), roomTypes: this.service.searchFilterRoomTypes() }).pipe(
      switchMap(({ zones, roomTypes }) => {
        const zonePayload = payloadOf(zones);
        const typePayload = payloadOf(roomTypes);
        if (!Array.isArray(zonePayload) || !Array.isArray(typePayload)) return of(null);
        const zoneRows = optionsOf<RoomZoneOptionDTO>(zonePayload);
        const floorCalls = zoneRows.map((z) => this.service.searchFilterFloors(z.id));
        return (floorCalls.length ? forkJoin(floorCalls) : of([] as unknown[])).pipe(
          map((floorResponses) => {
            const floorPayloads = floorResponses.map(payloadOf);
            if (floorPayloads.some((p) => !Array.isArray(p))) return null;
            return { zoneRows, typeRows: optionsOf<RoomTypeOptionDTO>(typePayload), floorsByZone: floorPayloads.map((p) => optionsOf<RoomFloorOptionDTO>(p)) };
          }),
        );
      }),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe({
      next: (result) => { if (turn === this.filterLookupsTurn) this.applyFilterLookups(result); },
      error: () => { if (turn === this.filterLookupsTurn) this.applyFilterLookups(null); },   // interceptor đã báo lỗi mạng
    });
  }

  /**
   * Nhận kết quả nạp: `null` (lỗi) ⇒ ba ô lọc về select-api (như trước) và lượt sau nạp lại; có dữ liệu ⇒ ghi ba danh sách, ô nào ĐẦY cỡ trần 20 (có thể bị cắt) ⇒ ô đó về select-api, còn lại chọn sẵn danh sách.
   * Chỉ cập nhật cột khi kiểu ô lọc ĐỔI. Tác dụng phụ: đổi `find` của các cột, `updateTableColumns()`, đánh dấu vẽ lại.
   */
  private applyFilterLookups(result: { zoneRows: RoomZoneOptionDTO[]; typeRows: RoomTypeOptionDTO[]; floorsByZone: RoomFloorOptionDTO[][] } | null): void {
    if (!result) {
      this.filterLookupsRequested = false;
      this.setFilterModes(true, true, true);
      return;
    }
    const zones = result.zoneRows.map((z) => ({ id: z.id, name: z.name || z.code }));
    this.zoneFilterOptions = zones;
    this.floorFilterOptions = floorFilterOptionsOf(zones, result.floorsByZone);
    this.roomTypeFilterOptions = filterOptionsOf<RoomTypeOptionDTO>(result.typeRows);
    // Kiểu ô lọc do `filterModesOf` quyết: khu vực đầy cỡ trần ⇒ ô Khu vực VÀ ô Tầng về select-api (tầng nạp theo từng khu vực của danh sách khu vực bị cắt nên cũng thiếu).
    const modes = filterModesOf(result.zoneRows.length, result.floorsByZone.map((floors) => floors.length), result.typeRows.length);
    this.setFilterModes(modes.zoneApi, modes.floorApi, modes.roomTypeApi);
  }

  /**
   * «Tải lại tất cả» của người dùng: nạp lại cả ba danh sách của ô lọc (khu vực / tầng / loại phòng mới thêm sau khi mở màn phải hiện được). Phản hồi của lượt nạp đang bay bị bỏ.
   * Giữ danh sách và kiểu ô lọc hiện có cho tới khi kết quả mới về (không nháy ô lọc rỗng). Tác dụng phụ: GET SearchZones / SearchRoomTypes / SearchFloors (Index, chỉ đọc); thiếu quyền Index ⇒ không gọi.
   */
  private reloadFilterLookups(): void {
    this.filterLookupsRequested = false;   // `loadFilterLookups` tăng `filterLookupsTurn` ⇒ phản hồi của lượt đang bay (turn cũ) bị bỏ
    this.loadFilterLookups();
  }

  /** Đặt kiểu ô lọc của ba cột (true = select-api, false = chọn sẵn danh sách); chỉ đụng cột nào kiểu ĐỔI. Tác dụng phụ: đổi `find`, `updateTableColumns()`, `markForCheck()`. */
  private setFilterModes(zoneApi: boolean, floorApi: boolean, roomTypeApi: boolean): void {
    let changed = false;
    const set = (key: string, current: boolean, wantApi: boolean, api: () => FindDef, preloaded: () => FindDef): void => {
      if (current === wantApi) return;
      const column = this.columnConfigs.find((c) => c.key === key);
      if (column) { column.find = wantApi ? api() : preloaded(); changed = true; }
    };
    set('zoneName', this.zoneFilterIsApi, zoneApi, () => findSelectApi(ROOM_ZONE_FILTER_API, { param: 'zoneId' }), () => this.zoneFindSelect());
    set('floorName', this.floorFilterIsApi, floorApi, () => findSelectApi(floorFilterApi(zoneIdFromFilter(this.params['zoneId'])), { param: 'floorId' }), () => this.floorFindSelect());
    set('roomTypeName', this.roomTypeFilterIsApi, roomTypeApi, () => findSelectApi(ROOM_TYPE_FILTER_API, { param: 'roomTypeId' }), () => this.roomTypeFindSelect());
    this.zoneFilterIsApi = zoneApi;
    this.floorFilterIsApi = floorApi;
    this.roomTypeFilterIsApi = roomTypeApi;
    if (floorApi) this.floorFilterZone = zoneIdFromFilter(this.params['zoneId']);
    if (changed) this.updateTableColumns();
    this.cdr.markForCheck();
  }

  /** Lượt gọi lưới của lớp nền: nạp luôn ba danh sách cho ô lọc nếu chưa có (lần mở màn, sau đổi khách sạn, hoặc lượt nạp trước lỗi). */
  override searchPageApi(): Observable<any> {
    this.loadFilterLookups();
    return super.searchPageApi();
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp).
   */
  constructor(injector: Injector) {
    super(injector, RoomService);
    this.startStatusChips();
  }

  /** Bật (hoặc dựng lại từ đầu) hàng chip trạng thái: bộ nối mới của lớp nền ⇒ mọi số đếm về dấu chờ, lượt `Count` cũ bị huỷ; số mới được đếm sau lượt tải lưới thành công kế tiếp. */
  private startStatusChips(): void {
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Đơn vị của vai trò đang dùng ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (đếm tham chiếu, hộp hàng loạt, «thử lại» của lô) không được ghi / mở tiếp (A-140 C7, lessons #25). */
  private hotelTurn = 0;

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97; khuôn Floor — A-140 C7). Chỉ xử lý `account`. Cùng đơn vị (làm mới tài khoản / quyền) ⇒ tải lại lưới, GIỮ bộ lọc.
   * Đổi đơn vị ⇒ khách sạn khác: tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số + số đếm chip + kết quả «có khu vực Sử dụng» của khách sạn cũ, huỷ lần kiểm khu vực đang bay, rồi xoá bộ lọc cũ (Khu vực · Tầng · Loại phòng · Mã · Trạng thái — Id của
   * khách sạn cũ) và tải lại (`setDefaultFind` — lớp nền huỷ lượt tải đang bay; ô lọc Tầng về địa chỉ trần). Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: đổi trạng thái lưới, gọi SearchPaged + Count.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'catalog' && change.manual === true) { this.reloadFilterLookups(); return; }   // «Tải lại tất cả»: nạp lại ba ô lọc nạp sẵn (khuôn Floor / Service); danh mục lõi tự thay, lưới không cần tải lại
    if (change.kind !== 'account') return;
    const department = this.roleContext.currentDepartment;
    if (department === this.loadedDepartment) {
      this.search();
      return;
    }
    this.loadedDepartment = department;
    this.hotelTurn++;
    this.zoneCheckSub?.unsubscribe();
    this.filterLookupsTurn++;            // phản hồi nạp ô lọc của khách sạn cũ bị bỏ
    this.filterLookupsRequested = false; // lượt tải kế tiếp nạp lại khu vực / tầng / loại phòng của khách sạn mới
    this.zoneFilterOptions = []; this.floorFilterOptions = []; this.roomTypeFilterOptions = [];
    this.noActiveZone = null;
    this.listData = [];
    this.selection.clear();
    if (this.paginator) this.paginator.length = 0;
    this.startStatusChips();
    this.setDefaultFind();
  }

  /**
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `room.hotelChanged` rồi không gọi gì (nguồn rỗng).
   * Vì sao báo ở đây (review Room 2026-12-02 mục 3): «Thử lại» của bảng kết quả lô gọi `runBulk` lõi ⇒ hộp kết quả đóng; nguồn rỗng không phát gì nên trước đây hộp đóng IM LẶNG.
   * Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('room.hotelChanged') });
    return EMPTY;
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Không sử dụng (khớp dây `Count`), nhãn từ khoá chung `statusChips.flagOn` / `flagOff` của platform. Trả về hai mục theo thứ tự «Sử dụng» rồi «Không sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('base.pill.inUse') }, { id: 0, name: this.translate.instant('base.pill.notInUse') }];
  }

  /** Cỡ trang MẶC ĐỊNH của màn = 50 (R-02-05-19; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền — dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100. */
  protected override get defaultPageSize(): number { return ROOM_PAGE_SIZE; }

  /**
   * Sau MỖI lần tải lưới thành công: nếu lưới RỖNG và chưa lọc (màn «Chưa có phòng») thì hỏi SearchZones một lần xem khách sạn có khu vực Hotel đang Sử dụng không — kết quả quyết định màn rỗng có nút «Thêm phòng» hay lời nhắc «Hãy tạo khu vực trước».
   * Tác dụng phụ: GET /SearchZones (Index) chỉ khi rỗng + chưa lọc + có quyền Index; huỷ lần kiểm cũ còn bay. Lỗi mạng / phong bì lỗi ⇒ `noActiveZone = false`; trong lúc chờ lần kiểm ĐẦU, `noActiveZone` còn `null` ⇒ nút ẩn.
   */
  override afterLoadData(): void {
    super.afterLoadData();
    this.zoneCheckSub?.unsubscribe();
    if (this.listData.length > 0 || this.hasActiveFilter || !this.hasRole(this.roleKey.Index)) return;
    this.zoneCheckSub = this.service.searchZones('').pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        this.noActiveZone = this.responseAdapter.mutation(res).ok ? optionsOf(this.responseAdapter.payload<unknown>(res)).length === 0 : false;
      },
      error: () => { this.noActiveZone = false; },   // interceptor đã báo; coi như có khu vực (hiện nút)
    });
  }

  /** Áp bộ lọc: TRƯỚC khi tải, dựng lại ô lọc Tầng theo khu vực đang lọc (`syncFloorFilter`), rồi về trang 1 và tải lại như lớp nền. */
  override search() {
    this.syncFloorFilter();
    super.search();
  }

  /** «Xóa bộ lọc»: lớp nền đặt lại tham số mặc định, sau đó ô lọc Tầng trở về địa chỉ trần (không còn khu vực lọc). */
  override setDefaultFind() {
    super.setDefaultFind();
    this.syncFloorFilter();
  }

  /**
   * Đồng bộ ô lọc Tầng với khu vực đang lọc — CHỈ khi ô lọc Tầng đang ở chế độ select-api (nạp sẵn lỗi / danh sách có thể bị cắt): SearchFloors chỉ trả tầng của MỘT khu vực ⇒ khi khu vực lọc ĐỔI, dựng lại `find` của cột Tầng với địa chỉ kèm `?zoneId=` và BỎ giá trị Tầng đang lọc (tầng cũ có thể thuộc khu vực cũ), rồi cập nhật cột.
   * Khu vực lọc không đổi ⇒ không làm gì. Tác dụng phụ: đổi `columnConfigs` + `params.floorId`, gọi `updateTableColumns()`.
   */
  private syncFloorFilter(): void {
    if (!this.floorFilterIsApi) return;   // ô lọc Tầng chọn sẵn MỌI tầng: không phụ thuộc Khu vực
    const zone = zoneIdFromFilter(this.params['zoneId']);
    if (zone === this.floorFilterZone) return;
    this.floorFilterZone = zone;
    delete this.params['floorId'];
    const floorCol = this.columnConfigs.find((c) => c.key === 'floorName');
    if (floorCol) floorCol.find = findSelectApi(floorFilterApi(zone), { param: 'floorId' });
    this.updateTableColumns();
  }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history HIS-01/02); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Thêm phòng (form-dialog) · Tạo theo dải (M3) · Xuất Excel (POST /Export, quyền Export, gửi bộ lọc đang áp — base R47) · Nhập Excel (hộp GImportDialog của lõi, quyền Edit, ≤ 1000 dòng) · Lịch sử (lõi).
  // Thêm phòng / Tạo theo dải chỉ hiện khi khách sạn CÓ khu vực Hotel đang Sử dụng (không phải `true` = chưa có).
  get pageActions() {
    return [
      { ...addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit), show: this.noActiveZone !== true },
      pageBtn('view_list', this.translate.instant('room.range.open'), () => this.openRangeDialog(), { role: this.roleKey.Edit, out: true, show: this.noActiveZone !== true }),
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
      importBtn(() => this.openImportDialog({ maxRows: 1000 }), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp dòng cũng mở) + «Khoá phòng» (THÊM ở #12: mở hộp danh sách khoá của phòng này; mục trong menu ⋮; quyền RoomBlock/Index) + Lịch sử. KHÔNG deleteRow: xoá MỘT phòng = nút Xóa ở footer hộp Sửa sau bước đếm tham chiếu (M2a); KHÔNG xoá hàng loạt (decisions #6).
  get rowActions() {
    return [
      editRow((el: RoomDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      rowBtn('lock', (el: RoomDTO) => this.openLockList(el), { label: this.translate.instant('room.lockRoom'), tooltip: this.translate.instant('room.lockRoom'), role: this.roomBlockKeys.Index, out: true }),   // dev 2026-12-24: menu «⋮» chỉ còn một mục ⇒ nút thẳng
      { ...this.historyRowAction, out: true },
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [export, custom]): quyền theo hành động đơn (Xuất = Export · Đổi loại / Gán ghi chú / Ngừng sử dụng = Edit · «Khoá phòng» = RoomBlock/BatchCreate, quyền RIÊNG của Quản trị viên); mục phá huỷ đặt CUỐI.
  // KHÔNG xoá / bật lại hàng loạt (R-02-05-43). «Khoá phòng» THÊM ở #12 (R-02-05-40). Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xuất đã chọn»).
  get bulkActions() {
    return [
      exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export),
      bulkBtn('swap_horiz', this.translate.instant('room.bulkChangeType'), () => this.bulkChangeType(), { role: this.roleKey.Edit }),
      bulkBtn('sticky_note_2', this.translate.instant('room.bulkAssignNote'), () => this.bulkAssignNote(), { role: this.roleKey.Edit }),
      bulkBtn('lock', this.translate.instant('room.bulkLock'), () => this.bulkLock(), { role: this.roomBlockKeys.BatchCreate }),
      bulkBtn('toggle_off', this.translate.instant('room.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
    ];
  }

  /** Tên hiển thị của một dòng trong bảng kết quả từng dòng (BulkResultDialog): Mã phòng. Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.code ?? item?.id;
  }

  /**
   * Mở hộp Thêm / Sửa phòng (M2): `data` null ⇒ THÊM (`dialog-lg`; hộp tự điền sẵn Thứ tự bằng GetNextOrder THEO TẦNG; nếu lưới đang lọc đúng MỘT loại phòng thì truyền Id đó qua `prefillRoomTypeId` để hộp điền sẵn Loại phòng — UI-02-05-2);
   * có dòng ⇒ SỬA (`dialog-xl` vì còn hai khối con; hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip.
   */
  openEditDialogLocal(data: RoomDTO | null) {
    super.openEditDialog(RoomEditComponent, data, data ? 'dialog-xl' : 'dialog-lg', undefined, data ? undefined : { prefillRoomTypeId: zoneIdFromFilter(this.params['roomTypeId']) });
  }

  /** Mở hộp «Tạo theo dải» (M3, `dialog-xl`, ba trạng thái Nhập → Xem trước → Kết quả). Đóng xong lớp nền tải lại lưới (phòng mới hiện ngay) và đếm lại chip. */
  openRangeDialog() {
    super.openEditDialog(RoomRangeComponent, null, 'dialog-xl');
  }

  // ── HÀNG LOẠT (R-02-05-36…39; decisions #2 / #14) ───────────────────────────

  /**
   * «Đếm trước rồi xác nhận» hàng loạt ĐÃ GÓI SẴN cờ bận (lõi `createGuardedBulkConfirm`, recipe fe-patterns §B24): chặn bấm lần hai khi CountReferencesBatch / hộp xác nhận / BatchDeactivate chưa xong.
   * Dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService.
   */
  private readonly deactivate = createGuardedBulkConfirm();

  /** Cờ bận của bước xem trước cổng (CheckGate) trước hộp B24: chặn bấm lần hai khi cổng chưa trả lời (khác cờ của `deactivate` — hai cờ không lồng nhau). */
  private readonly gateBusy = createBusyGuard();

  /**
   * Đổi loại phòng hàng loạt (M4a, R-02-05-39; «nhập MỘT giá trị» — decisions #14): mở hộp M4a nhập Loại phòng mới + bảng GATE-08 từng phòng (CheckGate kind ChangeRoomType); xác nhận ở hộp là xác nhận MỘT lần cho cả lô.
   * Hộp đóng kèm `{ roomTypeId }` ⇒ BatchChangeRoomType qua `runBulk` (toast / bảng kết quả từng phòng + «thử lại»); Đóng ⇒ không ghi gì. Chọn quá 100 phòng ⇒ không mở (R53.G). Tác dụng phụ: mở hộp; POST /BatchChangeRoomType.
   */
  bulkChangeType() {
    const ids = roomIdsOf(this.selection.selected);
    if (!isBatchSizeOk(ids)) return;
    const label = this.translate.instant('room.bulkChangeType');
    const turn = this.hotelTurn;
    this.openEditDialogAny(RoomBulkComponent, null, 'dialog-lg', (res: { roomTypeId?: number } | null) => {
      if (res?.roomTypeId && turn === this.hotelTurn) this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => this.service.batchChangeRoomType(rows, res.roomTypeId!)));   // đã đổi khách sạn trong lúc hộp mở ⇒ không ghi
    }, { kind: 'changeType', roomIds: ids });
  }

  /**
   * Gán MỘT ghi chú nâng cao hàng loạt (M4b, R-02-05-38; «nhập MỘT giá trị»): mở hộp M4b nhập Ghi chú (đang Sử dụng, của khách sạn đang mở — A-97); hộp đóng kèm `{ advancedNoteId }` ⇒ BatchAssignNote qua `runBulk` — phòng đã có ghi chú ⇒ dòng Bỏ qua
   * «Đã gắn ghi chú này» ở bảng kết quả; KHÔNG qua cổng GATE-08. Đóng ⇒ không ghi gì. Tác dụng phụ: mở hộp; POST /BatchAssignNote.
   */
  bulkAssignNote() {
    const ids = roomIdsOf(this.selection.selected);
    if (!isBatchSizeOk(ids)) return;
    const label = this.translate.instant('room.bulkAssignNote');
    const turn = this.hotelTurn;
    this.openEditDialogAny(RoomBulkComponent, null, 'dialog-lg', (res: { advancedNoteId?: number } | null) => {
      if (res?.advancedNoteId && turn === this.hotelTurn) this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => this.service.batchAssignNote(rows, res.advancedNoteId!)));
    }, { kind: 'assignNote', roomIds: ids });
  }

  /**
   * «Khoá phòng» của MỘT dòng (#12, M1 của RoomBlock; R-02-06-1): mở hộp danh sách khoá của phòng này (`dialog-xl`, Esc đóng được), truyền sang dòng phòng (Mã · Loại phòng · Tầng · Khu vực — đầu hộp, không gọi API riêng).
   * Dòng không có Id hợp lệ ⇒ không mở. Hộp tự lo mọi thao tác ghi (Khoá / Gia hạn / Mở khoá); khoá KHÔNG đổi cột nào của Room nên màn này không tải lại. Tham số: `row` dòng phòng. Tác dụng phụ: mở hộp.
   */
  openLockList(row: RoomDTO) {
    const room = roomRefOf(row);
    if (!room) return;
    this.openEditDialogAny(RoomBlockComponent, null, 'dialog-xl', () => undefined, { room }, { disableClose: false });
  }

  /**
   * «Khoá phòng» HÀNG LOẠT (#12, B6 của RoomBlock; R-02-05-40 / 44; «nhập MỘT bộ giá trị» — lessons #12): mở hộp nhập Loại · Lý do · Ngày bắt đầu · Ngày cuối dự kiến cho các phòng đã chọn (≤ 100, R53.G); hộp đóng kèm bộ giá trị ⇒
   * BatchCreate qua `runBulk` (xác nhận MỘT lần ở hộp; toast / bảng kết quả TỪNG phòng chuẩn của lõi + «thử lại»); Đóng ⇒ không ghi gì. Chọn quá 100 phòng ⇒ không mở. Tác dụng phụ: mở hộp; POST /BatchCreate của RoomBlock.
   */
  bulkLock() {
    const ids = roomIdsOf(this.selection.selected);
    if (!isBatchSizeOk(ids)) return;
    const label = this.translate.instant('room.bulkLock');
    const turn = this.hotelTurn;
    this.openEditDialogAny(RoomBlockBatchComponent, null, 'dialog-md', (values: BlockFormValues | null) => {
      if (values && turn === this.hotelTurn) this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => this.roomBlockService.batchCreate(rows, values)));
    }, { roomIds: ids, room: null });
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (M4c, recipe B24; R-02-05-15 / 36 / 39): (1) CheckGate kind Deactivate xem trước GATE-08 (không ghi); (2) `deactivate.run` gọi CountReferencesBatch — có phòng còn tham chiếu ⇒ MỘT hộp xác nhận chung nêu TỔNG số bản ghi,
   * số của TỪNG phòng và (khi có) câu tóm tắt cổng «N cảnh báo · M bị chặn» + thông điệp của bên đăng ký (khoá i18n `room.confirm.deactivateBulk.*`, tham số `gate`); xác nhận ⇒ BatchDeactivate cho MỌI phòng đã chọn (máy chủ chạy cổng MỘT lần và chặn
   * riêng phòng Chặn — hiện ở bảng kết quả), Từ chối ⇒ không ghi gì. Helper lõi LỌC dòng đếm 0 ⇒ KHÔNG hộp khi không phòng nào còn tham chiếu (lessons #5; gọi thẳng BatchDeactivate). Không đọc được cổng / không đếm được ⇒ không ghi (fail-closed).
   * Tác dụng phụ: POST /CheckGate, POST /CountReferencesBatch, POST /BatchDeactivate.
   */
  async bulkDeactivate() {
    const ids = roomIdsOf(this.selection.selected);
    if (!isBatchSizeOk(ids)) return;
    const label = this.translate.instant('room.bulkDeactivate');
    const turn = this.hotelTurn;
    await this.gateBusy.run(async () => {
      const gate = await this.previewGate(ids);
      if (gate === null || turn !== this.hotelTurn) return;   // không đọc được cổng ⇒ KHÔNG ghi (đã toast); đã đổi khách sạn trong lúc chờ cổng ⇒ bỏ (Id thuộc khách sạn cũ)
      const summary = summarizeGate(gate);
      const more = (n: number) => this.translate.instant('room.confirm.more', { n });
      const gateText = summary.warning + summary.blocked === 0 ? '' : [
        this.translate.instant('room.confirm.deactivateBulk.gate', { warn: summary.warning, blocked: summary.blocked }),
        ...gateLines([...summary.blockedItems, ...summary.warningItems], 5, more),
      ].join('\n') + '\n';   // đứng ĐẦU hộp (trước dòng tổng): câu tóm tắt cổng + thông điệp từng phòng, kết thúc bằng xuống dòng
      await this.deactivate.run({
        ids,
        countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn)),
        i18nPrefix: 'room.confirm.deactivateBulk',
        summaryParams: { gate: gateText },
        proceed: (track) => {
          if (turn !== this.hotelTurn) return;   // đã đổi khách sạn trong lúc hộp B24 mở ⇒ không ghi, không đụng lưới mới
          this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => track(this.service.batchDeactivate(rows))));   // Từ chối / không đếm được ⇒ không ghi gì
        },
      });
    });
  }

  /** Xem trước cổng GATE-08 cho tập phòng đã chọn (kind Ngừng sử dụng): phong bì lỗi / lỗi mạng ⇒ toast (hoặc interceptor đã báo) và trả null — nơi gọi KHÔNG ghi. Tham số: `ids`. Trả về: kết quả cổng đã làm sạch hoặc null. */
  private async previewGate(ids: number[]) {
    try {
      const res = await firstValueFrom(this.service.checkGate(ids, ROOM_GATE_KIND.Deactivate));
      const m = this.responseAdapter.mutation(res);
      if (!m.ok) { this.gSnack.warn({ title: m.message || this.translate.instant('base.msg-not-data') }); return null; }
      return gateItemsOf(this.responseAdapter.payload<unknown>(res));
    } catch {
      return null;   // lỗi mạng / HTTP: interceptor chung đã báo
    }
  }
}
