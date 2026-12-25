// zone.component.ts — M1 «Danh sách khu vực» (screens.yaml ZoneList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// MÀN RIÊNG trong menu (route FE `zone` = RouterLink của adm.RoleController Zone, script sso-066; dev chốt 2026-11-22 — KHÔNG phải tab của hộp khách sạn). Cùng khuôn BookingStatus (#3) / ComplaintCategory (#5): Xuất Excel + Nhập Excel +
// ô chọn dòng (colSelect, đầu tiên) + menu hàng loạt (listStandard KHÔNG exclude; bulkActions: [export, custom, delete]; R-02-02-18…). KHÁC #3: danh mục THEO KHÁCH SẠN (H1 — khách sạn suy từ VAI TRÒ, không do màn gửi), có cột Loại (enum), M6 nêu cả dòng còn con
// đang Sử dụng kèm ghi chú «sẽ bị chặn» (giống RoomType / ServiceType; máy chủ vẫn chặn CHILD_ACTIVE ở bảng kết quả), KHÔNG nút «Ngừng sử dụng các phòng của khu vực» (dev chốt 2026-11-22; làm ở phần 2 cùng module Phòng #11).
// Menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng (M6 khi còn tham chiếu) · Xoá hàng loạt (đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete ⇒ rowActions chỉ [edit]; xoá MỘT bản ghi = nút Xóa ở footer hộp Sửa M2).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Loại / Trạng thái, không ô tìm nhanh riêng (UI-02-02-2, luật L4).
// LỖI MÃ KHÁCH SẠN (A-83, README H1 «Việc FE»): vai trò thuộc đơn vị CHƯA gắn khách sạn ⇒ SearchPaged 400 `HOTEL_NOT_ASSIGNED` (400 KHÔNG bị đá sang trang lỗi: interceptor chung toast câu của máy chủ + lưới hiện trạng thái lỗi «Thử lại»);
// màn bổ sung dòng mô tả cố định ở trạng thái lỗi (`zone.loadError.*`) để người dùng biết phải chọn vai trò thuộc khách sạn. 403 `HOTEL_ACCESS_DENIED` HIẾM GẶP: chỉ khi đổi vai trò sang khách sạn khác mà lưới chưa tải lại (lõi chưa tự tải lại khi `roleContext.changed$`) rồi thao tác trên dòng cũ;
// khi đó lõi đá sang /error — nợ `_pending` interceptor (error-interceptor-thieu-nhanh-ma-hotel), module không chặn được trong khung.
// ĐỔI KHÁCH SẠN khi màn đang mở (A-140 C7, khuôn BookingStatus): `onContextChanged` xoá lưới + bỏ chọn + tăng lượt `hotelTurn` + tải lại; lệnh ghi hàng loạt còn treo của lượt cũ không gửi.

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { EMPTY, Observable, takeWhile } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, importBtn, editRow, bulkBtn, deleteBulk, exportSelectedBulk,
  cellBoolPillPreset, cellName, cellText, cellCategory, cellCreatedDate, cellUpdatedDate, findText, findSelect, findBool,
} from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { createGuardedBulkConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { StatusOption } from '@ui/status-chips';
import { ZONE_PAGE_SIZE, ZONE_TYPE_ICONS, ZoneDTO } from './zone.model';
import { ZoneService } from './zone.service';
import { bulkLineParams } from './zone-references.util';
import { ZoneEditComponent } from './edit/zone-edit.component';

@Component({
  selector: 'app-zone',
  templateUrl: './zone.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [ZoneService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ZoneComponent extends BaseMainModuleComponent<ZoneDTO, ZoneService> {
  override moduleName = 'Zone';                          // = id adm.RoleController đăng ký ở SSO (script sso-066) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'zone';                    // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml ZoneList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Mã (sticky, đậm) · Tên (nhấn) · Loại (pill nhãn từ categoryData `zoneTypes` + ô lọc chọn nhiều CÙNG key) · Trạng thái (cờ bật/tắt + ô lọc Có/Không) · Ngày tạo · Ngày sửa.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ KHÔNG khai CODE-LEN thấp để qua máy canh: dùng mặc định «chưa biết độ dài» = 190px (cùng GuestClass / MeasureUnit / BookingStatus);
    // dev chốt N ⇒ khai `codeLength: N` (bảng tự tính N × 9 + 20) và bỏ `width`.
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),   // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    // Loại = enum object-backed (C15 / C16): cellCategory + findSelect CÙNG key `zoneTypes`; pill KHÔNG màu (trung tính «xám», màu mạnh chỉ dành cho Trạng thái) + icon theo giá trị (F-02-02 M1; PRD §12 [AI-PROPOSED]).
    col('type', { cell: cellCategory('zoneTypes', { pill: true, icons: ZONE_TYPE_ICONS }), find: findSelect('zoneTypes', { multi: true }) }),
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13 — thay cột icon ✓ / ✗ của DEVIATION cũ); độ rộng do lõi tính (UL27)
    col('createdDate', { width: '150px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '150px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById · CountReferences · CountReferencesBatch) · Edit (Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate) · Delete (Delete · BatchDelete) · Export.
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete', 'Export']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp; dấu chờ khi đổi lọc).
   * Cột Loại là phân loại (không phải trạng thái) nên KHÔNG phải cột chip (PRD §12).
   */
  constructor(injector: Injector) {
    super(injector, ZoneService);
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
   * Đổi đơn vị ⇒ khách sạn khác: tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số + số đếm chip của khách sạn cũ (kể cả khi lượt tải mới lỗi), rồi xoá bộ lọc cũ và tải lại (`setDefaultFind` — lớp nền huỷ lượt tải đang bay).
   * Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: đổi trạng thái lưới, gọi SearchPaged + Count.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') return;
    const department = this.roleContext.currentDepartment;
    if (department === this.loadedDepartment) {
      this.search();
      return;
    }
    this.loadedDepartment = department;
    this.hotelTurn++;
    this.listData = [];
    this.selection.clear();
    if (this.paginator) this.paginator.length = 0;
    this.startStatusChips();
    this.setDefaultFind();
  }

  /**
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `zone.hotelChanged` rồi không gọi gì (nguồn rỗng).
   * Vì sao báo ở đây (review Room 2026-12-02 mục 3, áp cùng cách Tầng / Phòng): «Thử lại» của bảng kết quả lô / đồng ý hộp xác nhận lô gọi `runBulk` lõi ⇒ hộp đóng; nguồn rỗng không phát gì nên trước đây đóng IM LẶNG.
   * Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('zone.hotelChanged') });
    return EMPTY;
  }

  /** Mọi hộp xác nhận hàng loạt của lớp nền (ở màn này: Xoá hàng loạt): đồng ý hoặc «thử lại» sau khi đã đổi khách sạn thì KHÔNG gửi Id của khách sạn cũ. Tham số như lớp nền. */
  protected override confirmBulk(label: string, dialogData: BatchConfirmData, apiCall: (ids: any[], note?: string) => Observable<any>): void {
    const turn = this.hotelTurn;
    super.confirmBulk(label, dialogData, (ids, note) => this.sameTurn(turn, () => apiCall(ids, note)));
  }

  /** Dựng danh mục chip TĨNH của cột bool: id SỐ 1 = Sử dụng, 0 = Không sử dụng (khớp dây `Count`), nhãn từ khoá chung `statusChips.flagOn` / `flagOff` của platform. Trả về hai mục theo thứ tự «Sử dụng» rồi «Không sử dụng». */
  private flagOptions(): StatusOption[] {
    return [{ id: 1, name: this.translate.instant('base.pill.inUse') }, { id: 0, name: this.translate.instant('base.pill.notInUse') }];
  }

  /**
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-02-02-18; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100 (`ListStandard.ClampPageSize`).
   */
  protected override get defaultPageSize(): number { return ZONE_PAGE_SIZE; }

  // historyPageAction + historyRowAction BẮT BUỘC (gate check:history HIS-01/02); baseHelpAction tự ẩn khi i18n chưa có {prefix}.helpBody.
  // Nút trang theo screens.yaml: Thêm mới (form-dialog) · Xuất Excel (POST /Export, quyền Export, gửi bộ lọc đang áp — base R47) · Nhập Excel (hộp GImportDialog của lõi, quyền Edit) · Lịch sử (lõi).
  get pageActions() {
    return [
      addBtn(() => this.openEditDialogLocal(null), this.roleKey.Edit),
      exportBtn(() => this.exportExcel(), this.roleKey.Export),
      importBtn(() => this.openImportDialog(), this.roleKey.Edit),
      this.historyPageAction,
      ...this.basePageActions,
      this.baseHelpAction,
    ];
  }

  // Nút dòng: Sửa (bấm đúp dòng cũng mở) + Lịch sử. KHÔNG deleteRow (batch_gate: bulkActions có delete ⇒ bỏ rowActions.delete; xoá một bản ghi ở footer hộp Sửa sau bước đếm tham chiếu M3).
  get rowActions() {
    return [
      editRow((el: ZoneDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [export, custom, delete]): quyền theo hành động đơn (Xuất = Export · Đặt Sử dụng / Ngừng sử dụng = Edit · Xoá = Delete); mục phá huỷ đặt CUỐI.
  // Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xóa» / «Xuất đã chọn»).
  get bulkActions() {
    return [
      exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export),
      bulkBtn('toggle_on', this.translate.instant('zone.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('zone.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('zone.bulkDelete') },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng (BulkResultDialog): «Mã – Tên». Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /** Mở hộp Thêm / Sửa khu vực (M2, `dialog-md`): `data` null ⇒ Thêm mới; có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: ZoneDTO | null) {
    super.openEditDialog(ZoneEditComponent, data, 'dialog-md');
  }

  // ── HÀNG LOẠT (R-02-02-11, 13, 15) ──────────────────────────────────────────

  /**
   * Đặt Sử dụng hàng loạt (R-02-02-15, PRD 9.13): KHÔNG cần xác nhận ⇒ gọi thẳng BatchActivate cho các dòng đã chọn qua `runBulk` của lớp nền (toàn OK ⇒ toast; có lỗi từng dòng ⇒ BulkResultDialog + «thử lại»; xong bỏ chọn + tải lại lưới + đếm lại chip).
   * Tác dụng phụ: POST /BatchActivate (quyền Edit). Không có dòng chọn ⇒ không làm gì.
   */
  bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('zone.bulkActivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchActivate(rows)));
  }

  /**
   * «Đếm trước rồi xác nhận» hàng loạt ĐÃ GÓI SẴN cờ bận (lõi `createGuardedBulkConfirm`, recipe fe-patterns §B24): chặn bấm lần hai khi CountReferencesBatch / hộp M6 / BatchDeactivate chưa xong.
   * Dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService.
   */
  private readonly deactivate = createGuardedBulkConfirm();

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-02-02-13, PRD 9.18; thống nhất với RoomType / ServiceType — điều phối chốt 2026-11-22): `deactivate.run` gọi CountReferencesBatch cho các dòng đã chọn; tổng > 0 ⇒ MỘT hộp xác nhận chung M6 nêu TỔNG số bản ghi
   * + số của TỪNG dòng (khoá i18n `zone.confirm.deactivateBulk.*`); dòng còn tầng / phòng ĐANG Sử dụng được tính vào tổng và ghi «sẽ bị chặn» ngay ở dòng đó (`bulkLineParams`) — KHÔNG bị lọc, kể cả khi MỌI dòng đã chọn đều bị chặn (vẫn hiện hộp).
   * Xác nhận ⇒ BatchDeactivate cho MỌI dòng đã chọn (máy chủ chặn riêng dòng CHILD_ACTIVE, hiện ở bảng kết quả), Từ chối ⇒ không ghi gì; tổng = 0 ⇒ KHÔNG hộp, gọi thẳng BatchDeactivate. Không đếm được (lỗi mạng / BE báo lỗi / phản hồi lạ) ⇒ không ghi
   * (fail-closed; phong bì lỗi được toast). Tác dụng phụ: POST /CountReferencesBatch (Index) rồi POST /BatchDeactivate (Edit).
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('zone.bulkDeactivate');
    const turn = this.hotelTurn;
    await this.deactivate.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn)),
      i18nPrefix: 'zone.confirm.deactivateBulk',
      lineParams: (row) => bulkLineParams(row, (active) => this.translate.instant('zone.confirm.deactivateBulk.blockedNote', { a: active })),
      proceed: (track) => {
        if (turn !== this.hotelTurn) return;   // đã đổi khách sạn trong lúc hộp M6 mở ⇒ không ghi, không đụng lưới mới
        this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => track(this.service.batchDeactivate(rows))));   // Từ chối M6 / không đếm được ⇒ không ghi gì
      },
    });
  }

  /** Id các dòng đang được chọn trong trang hiện tại (chọn dòng chỉ trong trang; lớp nền tự bỏ chọn khi tải lại). Trả về: mảng Id (rỗng khi chưa chọn). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: ZoneDTO) => x.id);
  }
}
