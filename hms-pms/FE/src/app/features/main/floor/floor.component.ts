// floor.component.ts — M1 «Danh sách tầng» (screens.yaml FloorList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// MÀN RIÊNG trong menu «Cấu hình khách sạn» (route FE `floor` = RouterLink của adm.RoleController Floor, script sso-070; dev chốt 2026-11-22 — KHÔNG phải tab 4 của hộp khách sạn). Cùng khuôn Zone (#8) / RoomType (#10) / ServiceType (#13):
// ô chọn dòng (colSelect, đầu tiên) + menu hàng loạt (bulkActions: [custom, delete]). KHÁC Zone: KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22 ⇒ không nút «Xuất Excel» / «Nhập Excel», không «Xuất đã chọn»), danh mục THEO KHÁCH SẠN (H1 — khách sạn suy từ VAI TRÒ,
// không do màn gửi) và là CON của khu vực: cột Khu vực (lọc CHỌN MỘT qua API — GAP G1) + cột Thứ tự. KHÔNG nút «Ngừng sử dụng các phòng của tầng» (dev chốt 2026-11-22; làm ở phần 2 cùng module Phòng #11).
// Sắp mặc định `Order` tăng dần rồi `Code` do BE (R-02-03-18) — KHÔNG khai `order: true` ở cột Thứ tự (sẽ ghi đè thứ tự hai khoá của BE bằng một khoá); người dùng vẫn bấm tiêu đề cột để sắp.
// Menu "Hành động (N)": Đặt Sử dụng · Đặt Ngừng sử dụng (M6 khi còn tham chiếu) · Xoá hàng loạt (đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete ⇒ rowActions chỉ [edit]; xoá MỘT bản ghi = nút Xóa ở footer hộp Sửa M2).
// Tìm ở TIÊU ĐỀ CỘT Khu vực / Mã / Tên / Trạng thái, không ô tìm nhanh riêng (UI-02-03-3, luật L4); Thứ tự chỉ để sắp, không có ô tìm.
// LỖI MÃ KHÁCH SẠN (A-83, fe-patterns §B26): vai trò thuộc đơn vị CHƯA gắn khách sạn ⇒ SearchPaged 400 `HOTEL_NOT_ASSIGNED` (interceptor chung toast câu của máy chủ + lưới hiện trạng thái lỗi «Thử lại», màn bổ sung dòng mô tả `floor.loadError.hint`);
// 403 `HOTEL_ACCESS_DENIED` do `errorInterceptor` xử lý (token INLINE_FORBIDDEN_CODES mặc định) — màn KHÔNG có nhánh 403 riêng và KHÔNG gắn `RAW_ERROR` cho request lưới.
// ĐỔI KHÁCH SẠN khi màn đang mở (A-140 C7, khuôn BookingStatus): `onContextChanged` xoá lưới + bỏ chọn + tăng lượt `hotelTurn` + tải lại; lệnh ghi hàng loạt còn treo của lượt cũ không gửi.

import { Component, DestroyRef, Injector, ChangeDetectionStrategy, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Observable, Subscription, takeWhile } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, editRow, bulkBtn, deleteBulk,
  cellBoolPillPreset, cellName, cellText, cellCreatedDate, cellUpdatedDate, findText, findBool, findSelectApi,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { createGuardedBulkConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { StatusOption } from '@ui/status-chips';
import { UnitOption, UnitOptionsState, createUnitOptionsLoader, reloadsUnitOptions, unitOptionsOf } from '../../shared/unit-options.util';   // bộ nạp danh sách {id, name} có sẵn (dùng cho ô lọc Khu vực nạp sẵn)
import { FLOOR_PAGE_SIZE, FLOOR_ZONE_FILTER_API, FloorDTO } from './floor.model';
import { FloorService } from './floor.service';
import { FLOOR_ZONE_LOOKUP_CAP, activeRoomCountOf, lookupMayBeTruncated, zoneIdFromFilter, zoneOptionsOf } from './floor.util';
import { FloorEditComponent } from './edit/floor-edit.component';

@Component({
  selector: 'app-floor',
  templateUrl: './floor.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [FloorService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FloorComponent extends BaseMainModuleComponent<FloorDTO, FloorService> {
  override moduleName = 'Floor';                         // = id adm.RoleController đăng ký ở SSO (script sso-070) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'floor';                   // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml FloorList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Khu vực (tên phẳng `zoneName`; ô lọc CHỌN MỘT qua API, tham số `zoneId`) · Thứ tự (chỉ sắp)
  // · Mã (đậm, tìm) · Tên (nhấn, tìm) · Trạng thái (cờ bật/tắt + ô lọc Có/Không) · Ngày tạo · Ngày sửa (8 cột hiện, không ẩn cột nào).
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Mã ghim (sticky, liền cụm ghim trái), rồi Tên · Khu vực · Thứ tự (dev 2026-12-24 chốt review UX S9: «Thứ tự» và «Khu vực» ra sau Tên để Mã ghim được; Tên không đặt width cố định / không xuống dòng — cột co theo bảng).
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ KHÔNG khai CODE-LEN thấp để qua máy canh: dùng mặc định «chưa biết độ dài» = 190px (cùng Zone / RoomType);
    // dev chốt N ⇒ khai `codeLength: N` (bảng tự tính N × 9 + 20) và bỏ `width`.
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),                            // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    // Khu vực: ô lọc CHỌN MỘT NẠP SẴN khi mở màn (dev 2026-12-24 chốt review UX S7 — không còn select-api mở ra rỗng): `zoneFilterOptions` = mọi khu vực của khách sạn (kể cả đã ngừng), nhãn chỉ tên, gửi `zoneId`.
    // Danh sách đầy cỡ trần của máy chủ (20) có thể đã bị cắt ⇒ `applyZoneFilter` đổi về select-api (gõ để tìm) để không giấu khu vực nào.
    // Không sắp được theo cột này: khoá sắp gửi lên là `zoneName` mà BE chỉ cho sắp theo `ZoneId` (model.yaml search.sortableFields) — bấm sắp sẽ lặng lẽ rơi về thứ tự mặc định ⇒ tắt nút sắp, KHÔNG để nút giả.
    col('zoneName', { width: '160px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.zoneFilterOptions, param: 'zoneId' } }),
    col('order', { width: '90px', cell: cellText() }),                                      // R-02-03-8 · chỉ để sắp, KHÔNG ô tìm (screens.yaml: không `find`)
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13 — thay cột icon ✓ / ✗ của DEVIATION cũ); độ rộng do lõi tính (UL27)
    col('createdDate', { width: '120px', hidden: true, cell: cellCreatedDate() }),   // D13: ẩn mặc định, bật ở «Cấu hình cột»
    col('updatedDate', { width: '120px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById · GetNextOrder · SearchZones · SearchActiveZones · CountReferences · CountReferencesBatch) · Edit (Create · Edit · BatchActivate · BatchDeactivate)
   * · Delete (Delete · BatchDelete). KHÔNG Export / Import (dev chốt 2026-11-22).
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Khách sạn CHƯA có khu vực đang Sử dụng nào ⇒ không tạo được tầng (R-02-03-11): màn rỗng nhắc «Hãy tạo khu vực trước» và ẩn nút «Thêm tầng» (PRD 9.15, F-02-03 M1; điều kiện đọc từ SearchActiveZones — nội dung FE).
   * BA trạng thái: `null` = CHƯA BIẾT (chưa kiểm xong — màn rỗng ẨN nút «Thêm tầng» và chỉ hiện mô tả trung tính, không nháy nút rồi ẩn) · `true` = chưa có khu vực Sử dụng (ẩn nút + «Hãy tạo khu vực trước») · `false` = có (hiện nút).
   * Lần kiểm (chỉ chạy khi lưới rỗng và chưa lọc) lỗi / phong bì lỗi ⇒ coi như CÓ khu vực (`false`, hiện nút — máy chủ chặn thật ở Create).
   */
  noActiveZone: boolean | null = null;

  private readonly destroyRef = inject(DestroyRef);

  /** Lần kiểm «có khu vực Sử dụng không» đang bay (huỷ khi có lần tải mới / rời màn). */
  private zoneCheckSub?: Subscription;

  // ── Ô LỌC KHU VỰC NẠP SẴN (dev 2026-12-24 chốt review UX S7) ──────────────────────────────

  /** Khu vực của khách sạn (mọi khu vực, kể cả đã ngừng) cho ô lọc cột Khu vực — nạp khi mở màn qua GET /SearchZones; nhãn chỉ tên. Mảng được THAY MỚI mỗi lần nạp (ô lọc đọc lại qua `items`). */
  zoneFilterOptions: UnitOption[] = [];

  /** Bộ nạp khu vực CHỈ nhận kết quả của lượt mới nhất (dùng lại bộ nạp {id, name} của dự án; `reset` khi đổi khách sạn). */
  private readonly zoneLoader = createUnitOptionsLoader(
    (done) => this.service.searchZones('').pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => done(this.responseAdapter.mutation(res).ok ? unitOptionsOf(this.responseAdapter.payload<unknown>(res)) : null),
      error: () => done(null),
    }),
    (options, state) => this.applyZoneFilter(options, state),
  );

  /**
   * Nhận danh sách khu vực mới cho ô lọc, kèm trạng thái của lượt nạp (review R12-H, 2026-12-24).
   * LỖI (`failed`) ⇒ ô lọc về select-api (gõ để tìm) — nếu không ô chọn sẵn sẽ MỞ RA RỖNG; lượt tải lưới kế tiếp nạp lại và ô trở về chọn sẵn khi nạp được.
   * ĐANG NẠP (`loading`, gồm lúc `reset` khi đổi khách sạn / «Tải lại tất cả») ⇒ giữ kiểu ô lọc hiện có (không nháy). XONG (`ready`): máy chủ chỉ trả tối đa `FLOOR_ZONE_LOOKUP_CAP` (20) mục — ĐẦY cỡ trần
   * = có thể bị cắt ⇒ select-api (không giấu khu vực nào); chưa đầy ⇒ chọn sẵn danh sách. Chỉ cập nhật cột khi kiểu ô lọc ĐỔI. Tác dụng phụ: đổi `find` của cột `zoneName`, `updateTableColumns()`, đánh dấu vẽ lại.
   */
  private applyZoneFilter(options: UnitOption[], state: UnitOptionsState): void {
    this.zoneFilterOptions = options;
    const zoneCol = this.columnConfigs.find((c) => c.key === 'zoneName');
    const useApi = state === 'loading' ? zoneCol?.find?.type === 'select-api' : state === 'failed' || lookupMayBeTruncated(options.length, FLOOR_ZONE_LOOKUP_CAP);
    if (zoneCol && (zoneCol.find?.type === 'select-api') !== useApi) {
      zoneCol.find = useApi
        ? findSelectApi(FLOOR_ZONE_FILTER_API, { param: 'zoneId' })
        : { type: 'select', items: () => this.zoneFilterOptions, param: 'zoneId' };
      this.updateTableColumns();
    }
    this.cdr.markForCheck();
  }

  /** Nạp khu vực cho ô lọc nếu chưa có (lần mở màn, sau đổi khách sạn, hoặc lượt nạp trước lỗi). Thiếu quyền Index ⇒ không gọi. */
  private loadZoneFilter(): void {
    if (this.hasRole(this.roleKey.Index)) this.zoneLoader.load();
  }

  /** Lượt gọi lưới của lớp nền: nạp luôn khu vực cho ô lọc nếu chưa có. */
  override searchPageApi(): Observable<any> {
    this.loadZoneFilter();
    return super.searchPageApi();
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp; dấu chờ khi đổi lọc).
   */
  constructor(injector: Injector) {
    super(injector, FloorService);
    this.startStatusChips();
  }

  /** Bật (hoặc dựng lại từ đầu) hàng chip trạng thái: bộ nối mới của lớp nền ⇒ mọi số đếm về dấu chờ, lượt `Count` cũ bị huỷ; số mới được đếm sau lượt tải lưới thành công kế tiếp. */
  private startStatusChips(): void {
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Đơn vị của vai trò đang dùng ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (đếm tham chiếu, hộp xác nhận, «thử lại» của lô) không được ghi / mở tiếp (A-140 C7, lessons #25). */
  private hotelTurn = 0;

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97; khuôn BookingStatus #3 — A-140 C7). Chỉ xử lý `account`. Cùng đơn vị (làm mới tài khoản / quyền) ⇒ tải lại lưới, GIỮ bộ lọc.
   * Đổi đơn vị ⇒ khách sạn khác: tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số + số đếm chip + kết quả «có khu vực Sử dụng» của khách sạn cũ, huỷ lần kiểm khu vực đang bay, rồi xoá bộ lọc cũ (kể cả ô Khu vực — Id của khách sạn cũ)
   * và tải lại (`setDefaultFind` — lớp nền huỷ lượt tải đang bay). Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: đổi trạng thái lưới, gọi SearchPaged + Count.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'catalog' && reloadsUnitOptions(change)) { this.zoneLoader.reset(); this.loadZoneFilter(); return; }   // «Tải lại tất cả» của người dùng: nạp lại khu vực cho ô lọc
    if (change.kind !== 'account') return;
    const department = this.roleContext.currentDepartment;
    if (department === this.loadedDepartment) {
      this.search();
      return;
    }
    this.loadedDepartment = department;
    this.hotelTurn++;
    this.zoneCheckSub?.unsubscribe();
    this.zoneLoader.reset();   // khu vực của khách sạn cũ không còn là lựa chọn của ô lọc (lượt tải kế tiếp nạp lại)
    this.noActiveZone = null;
    this.listData = [];
    this.selection.clear();
    if (this.paginator) this.paginator.length = 0;
    this.startStatusChips();
    this.setDefaultFind();
  }

  /**
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `floor.hotelChanged` rồi không gọi gì (nguồn rỗng).
   * Vì sao báo ở đây (review Room 2026-12-02 mục 3): «Thử lại» của bảng kết quả lô / đồng ý hộp xác nhận lô gọi `runBulk` lõi ⇒ hộp đóng; nguồn rỗng không phát gì nên trước đây đóng IM LẶNG.
   * Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('floor.hotelChanged') });
    return EMPTY;
  }

  /** Mọi hộp xác nhận hàng loạt của lớp nền (ở màn này: Xoá hàng loạt): đồng ý hoặc «thử lại» sau khi đã đổi khách sạn thì KHÔNG gửi Id của khách sạn cũ. Tham số như lớp nền. */
  protected override confirmBulk(label: string, dialogData: BatchConfirmData, apiCall: (ids: any[], note?: string) => Observable<any>): void {
    const turn = this.hotelTurn;
    super.confirmBulk(label, dialogData, (ids, note) => this.sameTurn(turn, () => apiCall(ids, note)));
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Ngừng sử dụng (khớp dây `Count`), nhãn từ khoá chung `base.pill.inUse` / `base.pill.notInUse` của platform (dev 2026-12-24 chốt D13: «Sử dụng / Ngừng sử dụng» ở chip, cột, nút, công tắc). Trả về hai mục theo thứ tự «Sử dụng» rồi «Ngừng sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('base.pill.inUse') }, { id: 0, name: this.translate.instant('base.pill.notInUse') }];
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-02-03-18; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100.
   */
  protected override get defaultPageSize(): number { return FLOOR_PAGE_SIZE; }

  /**
   * Sau MỖI lần tải lưới thành công: nếu lưới RỖNG và chưa lọc (màn «Chưa có tầng») thì hỏi SearchActiveZones một lần xem khách sạn có khu vực Sử dụng không — kết quả quyết định màn rỗng có nút «Thêm tầng» hay lời nhắc «Hãy tạo khu vực trước».
   * Tác dụng phụ: GET /SearchActiveZones (Index) chỉ khi rỗng + chưa lọc + có quyền Index; huỷ lần kiểm cũ còn bay. Không đếm được (lỗi mạng / phong bì lỗi) ⇒ `noActiveZone = false` (coi như CÓ khu vực — nút «Thêm tầng» hiện, máy chủ chặn thật ở Create);
   * trong lúc chờ lần kiểm ĐẦU, `noActiveZone` còn `null` ⇒ nút ẩn (không nháy hiện rồi ẩn).
   */
  override afterLoadData(): void {
    super.afterLoadData();
    this.zoneCheckSub?.unsubscribe();
    if (this.listData.length > 0 || this.hasActiveFilter || !this.hasRole(this.roleKey.Index)) return;
    this.zoneCheckSub = this.service.searchActiveZones('').pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        this.noActiveZone = this.responseAdapter.mutation(res).ok ? zoneOptionsOf(this.responseAdapter.payload<unknown>(res)).length === 0 : false;
      },
      error: () => { this.noActiveZone = false; },   // interceptor đã báo lỗi; coi như có khu vực (hiện nút)
    });
  }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history HIS-01/02); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Thêm mới (form-dialog) · Lịch sử (lõi). KHÔNG Xuất Excel / Nhập Excel (dev chốt 2026-11-22).
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp dòng cũng mở) + Lịch sử. KHÔNG deleteRow (batch_gate: bulkActions có delete ⇒ bỏ rowActions.delete; xoá một bản ghi ở footer hộp Sửa sau bước đếm tham chiếu M3).
  get rowActions() {
    return [
      editRow((el: FloorDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [custom, delete]): quyền theo hành động đơn (Đặt Sử dụng / Ngừng sử dụng = Edit · Xoá = Delete); mục phá huỷ đặt CUỐI. KHÔNG «Xuất đã chọn».
  // Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xóa»).
  get bulkActions() {
    return [
      bulkBtn('toggle_on', this.translate.instant('floor.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('floor.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('floor.bulkDelete') },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng (BulkResultDialog): «Mã – Tên». Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /**
   * Mở hộp Thêm / Sửa tầng (M2, `dialog-md`): `data` null ⇒ Thêm mới (hộp tự điền sẵn Thứ tự bằng GetNextOrder theo khu vực; nếu lưới đang lọc đúng MỘT khu vực thì truyền Id đó qua `prefillZoneId` để hộp điền sẵn Khu vực — PRD 9.13);
   * có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById; Khu vực chỉ đọc). Đóng xong lớp nền tải lại lưới và đếm lại chip.
   */
  openEditDialogLocal(data: FloorDTO | null) {
    super.openEditDialog(FloorEditComponent, data, 'dialog-md', undefined, data ? undefined : { prefillZoneId: zoneIdFromFilter(this.params['zoneId']) });
  }

  // ── HÀNG LOẠT (R-02-03-11, 12, 13) ──────────────────────────────────────────

  /**
   * Đặt Sử dụng hàng loạt (R-02-03-11): KHÔNG cần xác nhận ⇒ gọi thẳng BatchActivate cho các dòng đã chọn qua `runBulk` của lớp nền (toàn OK ⇒ toast; có lỗi từng dòng — gồm PARENT_INACTIVE của tầng dưới khu vực đang ngừng —
   * ⇒ BulkResultDialog + «thử lại»; xong bỏ chọn + tải lại lưới + đếm lại chip). Tác dụng phụ: POST /BatchActivate (quyền Edit). Không có dòng chọn ⇒ không làm gì.
   */
  bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('floor.bulkActivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchActivate(rows)));
  }

  /**
   * «Đếm trước rồi xác nhận» hàng loạt ĐÃ GÓI SẴN cờ bận (lõi `createGuardedBulkConfirm`, recipe fe-patterns §B24): chặn bấm lần hai khi CountReferencesBatch / hộp M6 / BatchDeactivate chưa xong.
   * Dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService.
   */
  private readonly deactivate = createGuardedBulkConfirm();

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-02-03-13, PRD 9.17; thống nhất với Zone / RoomType / ServiceType — điều phối chốt 2026-11-22): `deactivate.run` gọi CountReferencesBatch cho các dòng đã chọn; tổng > 0 ⇒ MỘT hộp xác nhận chung M6
   * nêu TỔNG số phòng + số của TỪNG dòng (khoá i18n `floor.confirm.deactivateBulk.*`); dòng còn phòng ĐANG Sử dụng được tính vào tổng và ghi `blockedNote` «sẽ bị chặn (còn N phòng đang Sử dụng)» ngay ở dòng đó
   * (`blockedBy: activeRoomCountOf` — BE trả `activeRoomCount`, không phải `activeCount` mặc định của lõi) — KHÔNG bị lọc, kể cả khi MỌI dòng đã chọn đều bị chặn (vẫn hiện hộp).
   * Xác nhận ⇒ BatchDeactivate cho MỌI dòng đã chọn (máy chủ chặn riêng dòng CHILD_ACTIVE, hiện ở bảng kết quả), Từ chối ⇒ không ghi gì; tổng = 0 ⇒ KHÔNG hộp, gọi thẳng BatchDeactivate. Không đếm được (lỗi mạng / BE báo lỗi / phản hồi lạ)
   * ⇒ không ghi (fail-closed; phong bì lỗi được toast). Tác dụng phụ: POST /CountReferencesBatch (Index) rồi POST /BatchDeactivate (Edit).
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('floor.bulkDeactivate');
    const turn = this.hotelTurn;
    await this.deactivate.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn)),
      i18nPrefix: 'floor.confirm.deactivateBulk',
      blockedBy: activeRoomCountOf,
      proceed: (track) => {
        if (turn !== this.hotelTurn) return;   // đã đổi khách sạn trong lúc hộp M6 mở ⇒ không ghi, không đụng lưới mới
        this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => track(this.service.batchDeactivate(rows))));   // Từ chối M6 / không đếm được ⇒ không ghi gì
      },
    });
  }

  /** Id các dòng đang được chọn trong trang hiện tại (chọn dòng chỉ trong trang; lớp nền tự bỏ chọn khi tải lại). Trả về: mảng Id (rỗng khi chưa chọn). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: FloorDTO) => x.id);
  }
}
