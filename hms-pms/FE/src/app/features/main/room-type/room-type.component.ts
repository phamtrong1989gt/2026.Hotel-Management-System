// room-type.component.ts — M1 «Danh sách loại phòng» (screens.yaml RoomTypeList, type: list) — gen bởi fe-developer từ biến thể list-chips (cột trạng thái BOOL ⇒ hàng chip bản BOOL, OUTPUT RULE 18) + biến thể [B] có bulk.
// MÀN RIÊNG trong menu (route FE `room-type` = RouterLink của adm.RoleController RoomType, script sso-067; dev chốt 2026-11-22 — KHÔNG phải tab 5 của hộp khách sạn). Cùng khuôn BookingStatus (#3) / Zone (#8): Xuất Excel + Nhập Excel +
// ô chọn dòng (colSelect, đầu tiên) + menu hàng loạt (listStandard KHÔNG exclude; bulkActions: [export, custom, delete]). KHÁC #3: danh mục THEO KHÁCH SẠN (H1 — khách sạn suy từ VAI TRÒ, không do màn gửi), có cột Thứ tự + Sức chứa (số),
// M6 VẪN tính cả dòng còn phòng đang Sử dụng vào tổng (decisions #4; dòng đó ghi chú thêm trong hộp và bị CHILD_ACTIVE ở bảng kết quả).
// Sắp mặc định `Order` tăng dần rồi `Code` do BE (R-02-04-17) — KHÔNG khai `order: true` ở cột Thứ tự (sẽ ghi đè thứ tự hai khoá của BE bằng một khoá); người dùng vẫn bấm tiêu đề cột để sắp.
// Menu "Hành động (N)": Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng (M6 khi còn tham chiếu) · Xoá hàng loạt (đặt CUỐI). KHÔNG nút xoá ở dòng (batch_gate: bulkActions có delete ⇒ rowActions chỉ [edit]; xoá MỘT bản ghi = nút Xóa ở footer hộp Sửa M2).
// Tìm ở TIÊU ĐỀ CỘT Mã / Tên / Sức chứa / Trạng thái, không ô tìm nhanh riêng (UI-02-04-2, luật L4); Thứ tự chỉ để sắp, không có ô tìm.
// LỖI MÃ KHÁCH SẠN (A-83, README H1 «Việc FE»): vai trò thuộc đơn vị CHƯA gắn khách sạn ⇒ SearchPaged 400 `HOTEL_NOT_ASSIGNED` (400 KHÔNG bị đá sang trang lỗi: interceptor chung toast câu của máy chủ + lưới hiện trạng thái lỗi «Thử lại»);
// màn bổ sung dòng mô tả cố định ở trạng thái lỗi (`room-type.loadError.*`) để người dùng biết phải chọn vai trò thuộc khách sạn. 403 `HOTEL_ACCESS_DENIED` KHÔNG tới được từ danh sách (chỉ nạp theo khách sạn của vai trò, không gửi Id); nếu tới từ hộp
// (đổi vai trò ở tab khác rồi bấm Sửa / Xoá dòng cũ) thì interceptor lõi đá sang trang lỗi — nợ lõi `_pending/2026-11-22_Chung_error-interceptor-thieu-nhanh-ma-hotel`, xem GAPS của báo cáo.

import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { EMPTY, Observable, takeWhile } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import type { BatchConfirmData } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';   // SharedModule KHÔNG xuất g-empty-state — import riêng (thiếu ⇒ ngc NG8001, tsc KHÔNG bắt)
import {
  BaseMainModuleComponent, TableColumnConfig,
  col, colSelect, colStt, colAction,
  addBtn, exportBtn, importBtn, editRow, bulkBtn, deleteBulk, exportSelectedBulk,
  cellBoolPillPreset, cellName, cellText, cellCreatedDate, cellUpdatedDate, findText, findNumber, findBool,
} from '@ui/base/base-main-module.component';
import { createGuardedBulkConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { StatusOption } from '@ui/status-chips';
import { ROOM_TYPE_PAGE_SIZE, RoomTypeDTO } from './room-type.model';
import { RoomTypeService } from './room-type.service';
import { activeRoomCountOf } from './room-type.util';
import { RoomTypeEditComponent } from './edit/room-type-edit.component';

@Component({
  selector: 'app-room-type',
  templateUrl: './room-type.component.html',
  imports: [SharedModule, GEmptyStateComponent],   // `g-status-chips` ĐÃ nằm trong SharedModule
  providers: [RoomTypeService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomTypeComponent extends BaseMainModuleComponent<RoomTypeDTO, RoomTypeService> {
  override moduleName = 'RoomType';                      // = id adm.RoleController đăng ký ở SSO (script sso-067) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;  // khoá lưu cấu hình cột
  override modulePrefix = 'room-type';               // kebab = khoá i18n gốc = tên thư mục

  // Cột theo screens.yaml RoomTypeList.columns (thứ tự + độ rộng): ô chọn dòng (đầu tiên, do bulkActions không rỗng) · STT · Mã (ghim, đậm, tìm) · Tên (nhấn, tìm) · Sức chứa (tìm số) · Thứ tự (chỉ sắp) · Trạng thái (icon ✓ / ✗ + ô lọc Có/Không)
  // · Ngày tạo · Ngày sửa (ẨN mặc định, bật ở «Cấu hình cột»). Dev 2026-12-24 chốt review UX S9: Thứ tự ra sau Tên (như Phòng) để Mã ghim (sticky) liền cụm ghim trái; Tên không đặt width cố định / không xuống dòng.
  override columnConfigs: TableColumnConfig[] = [
    colSelect(),
    colStt(),
    // Cột Mã (kinds/list.md L8 / UL19): Mã NHẬP TAY chỉ có giới hạn kỹ thuật ≤ 50, dev CHƯA chốt độ dài thực tế N ⇒ KHÔNG khai CODE-LEN thấp để qua máy canh: dùng mặc định «chưa biết độ dài» = 190px (cùng BookingStatus / Zone);
    // dev chốt N ⇒ khai `codeLength: N` (bảng tự tính N × 9 + 20) và bỏ `width`.
    col('code', { width: '190px', sticky: true, cell: cellName(), find: findText() }),
    col('name', { cell: cellText('strong'), find: findText() }),                            // emphasis [code, name] (ui.emphasis) ⇒ chữ nhấn ở cả Tên
    col('guestNumber', { width: '110px', cell: cellText(), find: findNumber() }),            // R-02-04-7 · khớp đúng giá trị (model.yaml search.filters GuestNumber)
    col('order', { width: '90px', cell: cellText() }),                                      // R-02-04-8 · chỉ để sắp, KHÔNG ô tìm (screens.yaml: không `find`)
    col('status', { cell: cellBoolPillPreset('inUse', 'success', 'muted'), find: findBool() }),   // pill «Sử dụng / Ngừng sử dụng» của lõi (dev 2026-12-24 chốt review UX D13 — thay cột icon ✓ / ✗ của DEVIATION cũ); độ rộng do lõi tính (UL27)
    col('createdDate', { width: '120px', hidden: true, cell: cellCreatedDate() }),
    col('updatedDate', { width: '120px', hidden: true, cell: cellUpdatedDate() }),
    colAction(),
  ];

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · Count · GetById · GetNextOrder · CountReferences · CountReferencesBatch) · Edit (Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate) · Delete (Delete · BatchDelete) · Export.
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete', 'Export']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /**
   * Dựng màn danh sách: gắn service vào lớp nền rồi bật hàng chip trạng thái bằng MỘT dòng `initStatusChips` (SAU `super(...)`). Cột `status` là bool (`find: findBool()`) ⇒ bản BOOL:
   * `boolParam: true` (tham số lọc «true» / «false», danh mục chip tĩnh id 1 / 0), chọn đơn. Lớp nền tự nối cả vòng đời chip (đếm lại sau mỗi lần tải lưới trừ đổi trang / sắp xếp; dấu chờ khi đổi lọc).
   */
  constructor(injector: Injector) {
    super(injector, RoomTypeService);
    this.startStatusChips();
  }

  /** Bật (hoặc dựng lại từ đầu) hàng chip trạng thái: bộ nối mới của lớp nền ⇒ mọi số đếm về dấu chờ, lượt `Count` cũ bị huỷ; số mới được đếm sau lượt tải lưới thành công kế tiếp. */
  private startStatusChips(): void {
    this.initStatusChips({ param: 'status', boolParam: true, multi: false }, () => this.flagOptions(), (p) => this.service.count(p));
  }

  /** Đơn vị của vai trò đang dùng ứng với dữ liệu đang hiện — máy chủ suy khách sạn từ đơn vị này (A-83), nên đơn vị đổi = khách sạn đổi. */
  private loadedDepartment = this.roleContext.currentDepartment;

  /** Số thứ tự lượt khách sạn: tăng mỗi lần đổi khách sạn; việc bắt đầu ở lượt cũ (đếm tham chiếu, hộp xác nhận, «thử lại» của lô) không được ghi / mở tiếp (review N3, lessons #25). */
  private hotelTurn = 0;

  /**
   * Ngữ cảnh đổi tại chỗ (A-83, A-97; khuôn zone.component — review N3). Chỉ xử lý `account`. Cùng đơn vị (làm mới tài khoản / quyền) ⇒ tải lại lưới, GIỮ bộ lọc.
   * Đổi đơn vị ⇒ khách sạn khác: tăng lượt, bỏ NGAY dòng + lựa chọn + tổng số + số đếm chip của khách sạn cũ, rồi xoá bộ lọc cũ và tải lại (`setDefaultFind` — lớp nền huỷ lượt tải đang bay).
   * Không làm vậy thì lưới giữ Id của khách sạn cũ và CountReferencesBatch / lệnh ghi theo Id bị 403 ⇒ lõi đá sang /error. Tham số: `change` sự kiện ngữ cảnh của lõi. Tác dụng phụ: đổi trạng thái lưới, gọi SearchPaged + Count.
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
   * Lời gọi ghi của một thao tác hàng loạt bắt đầu ở lượt `turn`: còn đúng lượt ⇒ gọi như thường; đã đổi khách sạn ⇒ BÁO `room-type.hotelChanged` rồi không gọi gì (nguồn rỗng).
   * Vì sao báo ở đây (review Room 2026-12-02 mục 3, áp cùng cách Tầng / Phòng): «Thử lại» của bảng kết quả lô / đồng ý hộp xác nhận lô gọi `runBulk` lõi ⇒ hộp đóng; nguồn rỗng không phát gì nên trước đây đóng IM LẶNG.
   * Tham số: `turn` lượt lúc bắt đầu; `call` tạo lời gọi ghi.
   */
  private sameTurn<R>(turn: number, call: () => Observable<R>): Observable<R> {
    if (turn === this.hotelTurn) return call();
    this.gSnack.warn({ title: this.translate.instant('room-type.hotelChanged') });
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
   * Cỡ trang MẶC ĐỊNH của màn = 50 (R-02-04-17; spec `model.yaml` root.listStandard.pageSize.default): ghi đè accessor của lớp nền (`BaseMainModuleComponent.defaultPageSize`, platform ui/base 1.12.0) —
   * dùng cho `params` lúc dựng, «Xóa bộ lọc» và paginator. BE kẹp tối đa 100 (`NormalizePageSize`).
   */
  protected override get defaultPageSize(): number { return ROOM_TYPE_PAGE_SIZE; }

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
      editRow((el: RoomTypeDTO) => this.openEditDialogLocal(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },
    ];
  }

  // Menu "Hành động (N)" (screens.yaml bulkActions: [export, custom, delete]): quyền theo hành động đơn (Xuất = Export · Đặt Sử dụng / Ngừng sử dụng = Edit · Xoá = Delete); mục phá huỷ đặt CUỐI.
  // Nhãn đọc từ i18n của module (lõi chỉ gắn nhãn cố định «Xóa» / «Xuất đã chọn»).
  get bulkActions() {
    return [
      exportSelectedBulk(() => this.exportSelected(), this.roleKey.Export),
      bulkBtn('toggle_on', this.translate.instant('room-type.bulkActivate'), () => this.bulkActivate(), { role: this.roleKey.Edit }),
      bulkBtn('toggle_off', this.translate.instant('room-type.bulkDeactivate'), () => this.bulkDeactivate(), { role: this.roleKey.Edit }),
      { ...deleteBulk(() => this.bulkDelete(), this.roleKey.Delete), label: this.translate.instant('room-type.bulkDelete') },
    ];
  }

  /** Tên hiển thị của một dòng trong hộp xác nhận xoá hàng loạt và bảng kết quả từng dòng (BulkResultDialog): «Mã – Tên». Tham số: `item` dòng đã chọn. */
  protected override bulkItemName(item: any): string {
    return item?.code && item?.name ? `${item.code} – ${item.name}` : (item?.name ?? item?.code ?? item?.id);
  }

  /** Mở hộp Thêm / Sửa loại phòng (M2, `dialog-md`): `data` null ⇒ Thêm mới (hộp tự điền sẵn Thứ tự bằng GetNextOrder); có dòng ⇒ Sửa (hộp tự nạp lại bản ghi mới nhất bằng GetById). Đóng xong lớp nền tải lại lưới và đếm lại chip. */
  openEditDialogLocal(data: RoomTypeDTO | null) {
    super.openEditDialog(RoomTypeEditComponent, data, 'dialog-md');
  }

  // ── HÀNG LOẠT (prep-prompt «HÀNG LOẠT»; R-02-04-11, 12) ─────────────────────

  /**
   * Đặt Sử dụng hàng loạt: KHÔNG cần xác nhận ⇒ gọi thẳng BatchActivate cho các dòng đã chọn qua `runBulk` của lớp nền (toàn OK ⇒ toast; có lỗi từng dòng ⇒ BulkResultDialog + «thử lại»; xong bỏ chọn + tải lại lưới + đếm lại chip).
   * Tác dụng phụ: POST /BatchActivate (quyền Edit). Không có dòng chọn ⇒ không làm gì.
   */
  bulkActivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const turn = this.hotelTurn;
    this.runBulk(this.translate.instant('room-type.bulkActivate'), ids, (rows) => this.sameTurn(turn, () => this.service.batchActivate(rows)));
  }

  /**
   * «Đếm trước rồi xác nhận» hàng loạt ĐÃ GÓI SẴN cờ bận (lõi `createGuardedBulkConfirm`, recipe fe-patterns §B24): chặn bấm lần hai khi CountReferencesBatch / hộp M6 / BatchDeactivate chưa xong.
   * Dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService.
   */
  private readonly deactivate = createGuardedBulkConfirm();

  /**
   * Đặt Ngừng sử dụng hàng loạt (R-02-04-12): `deactivate.run` gọi CountReferencesBatch cho các dòng đã chọn; tổng > 0 ⇒ MỘT hộp xác nhận chung M6 nêu TỔNG số bản ghi + số của TỪNG dòng (khoá i18n `room-type.confirm.deactivateBulk.*`;
   * dòng còn phòng đang Sử dụng ghi chú thêm «sẽ bị chặn» — nhưng VẪN tính vào tổng, decisions #4), Xác nhận ⇒ BatchDeactivate cho MỌI dòng đã chọn (dòng còn phòng đang Sử dụng bị CHILD_ACTIVE ở bảng kết quả từng dòng), Từ chối ⇒ không ghi gì;
   * tổng = 0 ⇒ KHÔNG hộp, gọi thẳng BatchDeactivate. Không đếm được (lỗi mạng / BE báo lỗi / phản hồi lạ) ⇒ không ghi (fail-closed; phong bì lỗi được toast). Tác dụng phụ: POST /CountReferencesBatch (Index) rồi POST /BatchDeactivate (Edit).
   */
  async bulkDeactivate() {
    const ids = this.selectedIds();
    if (!ids.length) return;
    const label = this.translate.instant('room-type.bulkDeactivate');
    const turn = this.hotelTurn;
    await this.deactivate.run({
      ids,
      countApi: (rows) => this.service.countReferencesBatch(rows).pipe(takeWhile(() => turn === this.hotelTurn)),
      i18nPrefix: 'room-type.confirm.deactivateBulk',
      lineParams: (row) => ({
        code: row.code, name: row.name, n: row.count,
        note: activeRoomCountOf(row) > 0 ? this.translate.instant('room-type.confirm.deactivateBulk.blockedNote', { a: activeRoomCountOf(row) }) : '',
      }),
      proceed: (track) => {
        if (turn !== this.hotelTurn) return;   // đã đổi khách sạn trong lúc hộp M6 mở ⇒ không ghi, không đụng lưới mới
        this.runBulk(label, ids, (rows) => this.sameTurn(turn, () => track(this.service.batchDeactivate(rows))));   // Từ chối M6 / không đếm được ⇒ không ghi gì
      },
    });
  }

  /** Id các dòng đang được chọn trong trang hiện tại (chọn dòng chỉ trong trang; lớp nền tự bỏ chọn khi tải lại). Trả về: mảng Id (rỗng khi chưa chọn). */
  private selectedIds(): number[] {
    return this.selection.selected.map((x: RoomTypeDTO) => x.id);
  }
}
