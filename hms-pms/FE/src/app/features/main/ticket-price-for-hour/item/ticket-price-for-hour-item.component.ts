// item/ticket-price-for-hour-item.component.ts — LƯỚI MỐC của MỘT tiêu đề (khối child-grid của M2; screens.yaml, R88; R-04-02-26) — gen từ child-table.component.template.
// Đọc qua `item_searchPaged`; thêm / sửa mở M3, xoá hỏi M6; mỗi lần ghi (và «Tải lại») phát `changed` để hộp cha nạp lại số mốc và cảnh báo.
// Chiều cao CỐ ĐỊNH (isAutoHeightTable = false) để không cần tệp scss riêng (dev chốt: KHÔNG CSS riêng, UI/UX hoãn).

import { Component, EventEmitter, Injector, Input, Output, ChangeDetectionStrategy } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import {
  BaseMainModuleComponent, TableColumnConfig, col, colStt, colAction, cellText, editRow, rowBtn,
} from '@ui/base/base-main-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { HOUR_ITEM_PAGE_SIZE, TicketPriceForHourItemDTO } from '../ticket-price-for-hour.model';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { TicketPriceForHourService } from '../ticket-price-for-hour.service';
import { HOUR_PRICE_FIELDS, HourTierWarning } from '../ticket-price-for-hour.util';
import { TicketPriceForHourItemEditComponent } from '../item-edit/ticket-price-for-hour-item-edit.component';

@Component({
  selector: 'app-ticket-price-for-hour-item',
  templateUrl: './ticket-price-for-hour-item.component.html',
  imports: [SharedModule, GEmptyStateComponent],
  providers: [TicketPriceForHourService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TicketPriceForHourItemComponent extends BaseMainModuleComponent<TicketPriceForHourItemDTO, TicketPriceForHourService> {
  /** Dải cảnh báo thiếu mốc (R-04-02-28) do hộp cha tính; null = không cảnh báo. */
  @Input() warning: HourTierWarning | null = null;

  /** Id tiêu đề cha; đổi ⇒ tải lại; chưa có (≤ 0) ⇒ không gọi API. */
  @Input({ required: true }) set parentId(value: number | null | undefined) {
    const next = Number(value) || 0;
    if (next === this._parentId) return;
    this._parentId = next;
    if (next > 0 && this.initialized) this.search();
  }
  /** Trả Id tiêu đề cha đang gắn cho bảng; 0 = chưa có Id (chưa gọi API). */
  get parentId(): number { return this._parentId; }
  private _parentId = 0;
  private initialized = false;

  /** Phát sau mỗi lần thêm / sửa / xoá mốc hoặc tải lại: hộp cha nạp lại số mốc, cảnh báo và khoá công tắc. */
  @Output() changed = new EventEmitter<void>();

  /** Đơn vị của vai trò LÚC MỞ hộp tiêu đề cha (hộp cha truyền xuống) — khách sạn đổi sau đó ⇒ KHÔNG mở hộp mốc, KHÔNG xoá mốc (A-143 — Dev chốt theo đề xuất reviewer 2026-12-03; như hộp cha). */
  @Input({ required: true }) openedDepartment: number | null | undefined = null;

  /** Khách sạn đã đổi so với lúc mở hộp cha; đã bật thì giữ (như `hotelChanged` của hộp cha). */
  hotelChanged = false;

  override moduleName = 'TicketPriceForHour';
  override modulePrefix = 'ticket-price-for-hour';
  override tableColumnSettingKey = 'TicketPriceForHour-item';
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isAutoHeightTable = false;
  override heightTable = 320;

  // Cột theo screens.yaml: Giờ rồi bảy giá theo thứ Chủ nhật → Thứ bảy (UI-04-02-9); giá có phân tách nghìn. Chỉ cột Giờ sắp được (máy chủ sắp theo Hour / Id).
  override columnConfigs: TableColumnConfig[] = [
    colStt(),
    col('hour', { label: 'ticket-price-for-hour.hourColumn', width: '90px', cell: cellText() }),
    ...HOUR_PRICE_FIELDS.map((field) => col(field, { width: '120px', sortable: false, cell: { type: 'price' } })),
    colAction(),
  ];

  /** FAIL-CLOSED quyền như màn danh sách. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Edit', 'Delete']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  constructor(injector: Injector) {
    super(injector, TicketPriceForHourService);
  }

  /** Đánh dấu đã khởi tạo rồi chạy khởi tạo của base; lần tải đầu do `<g-table-template>` gọi `searchPage()`. */
  override ngOnInit() {
    this.initialized = true;
    super.ngOnInit();
  }

  /** Cỡ trang 50 (> 25 mốc) nên luôn một trang (R-04-02-26). */
  protected override get defaultPageSize(): number { return HOUR_ITEM_PAGE_SIZE; }

  /** Chưa có Id cha ⇒ không gọi API. */
  override initCheckParrams(): boolean { return this._parentId > 0; }

  /** Đọc mốc của đúng tiêu đề. */
  override searchPageApi(): Observable<any> {
    return this.service.item_searchPaged(this._parentId, this.convertArrayParamsToString(this.params));
  }

  /** Gỡ mốc cuối của trang cuối ⇒ lùi về trang còn dữ liệu. */
  override afterLoadData(): void {
    const size = this.params.pageSize ?? HOUR_ITEM_PAGE_SIZE;
    const total = this.paginator?.length ?? 0;
    if (!this.listData.length && total > 0 && (this.params.pageIndex ?? 1) > 1) {
      this.params.pageIndex = Math.ceil(total / size);
      this.searchPage();
    }
  }

  /** Nút dòng: Sửa (M3) · Xoá (M6). */
  get rowActions() {
    return [
      editRow((el: TicketPriceForHourItemDTO) => this.openItemDialog(el), this.roleKey.Edit),
      rowBtn('delete_outline', (el: TicketPriceForHourItemDTO) => this.removeItem(el), { label: this.translate.instant('ticket-price-for-hour.item.delete'), role: this.roleKey.Delete, color: 'danger' }),
    ];
  }

  /** Nạp lại đúng bảng này. */
  reload(): void { this.searchPage(); }

  /** Mở hộp mốc (M3, dialog-lg): null = thêm. Hộp đóng THẾ NÀO cũng nạp lại bảng và báo hộp cha — mốc có thể đã bị người khác xoá (hộp báo «Dữ liệu không tồn tại» rồi người dùng bấm Đóng). */
  openItemDialog(item: TicketPriceForHourItemDTO | null): void {
    if (this.blockedByHotel()) return;
    this.openEditDialogAny(
      TicketPriceForHourItemEditComponent, item, 'dialog-lg',
      () => this.afterWrite(),
      { headerId: this._parentId, openedDepartment: this.openedDepartment },
    );
  }

  /**
   * Xoá một mốc (R-04-02-23): hỏi M6 «Xoá mốc [Giờ] giờ?»; đồng ý ⇒ DELETE rồi toast câu của máy chủ (thành công hoặc lỗi), SAU ĐÓ luôn nạp lại bảng và báo hộp cha — lỗi «Dữ liệu không tồn tại» cũng nghĩa là
   * lưới, số mốc và cảnh báo đang cũ. Từ chối ⇒ không ghi.
   */
  async removeItem(item: TicketPriceForHourItemDTO): Promise<void> {
    if (this.blockedByHotel()) return;
    const data: ConfirmationDialogData = {
      title: this.translate.instant('ticket-price-for-hour.confirm.itemDelete.title', { hour: item.hour }),
      message: this.translate.instant('ticket-price-for-hour.confirm.itemDelete.message'),
      okLabel: this.translate.instant('ticket-price-for-hour.confirm.itemDelete.ok'),
      cancelLabel: this.translate.instant('ticket-price-for-hour.confirm.cancel'),
      variant: 'danger',
    };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'] });
    if (!(await firstValueFrom(ref.afterClosed()))) return;
    if (this.blockedByHotel()) return;   // khách sạn đổi trong lúc hỏi M6 ⇒ không gửi (lessons #25)
    this.service.item_delete(item.id).subscribe({
      next: (res) => {
        const m = this.responseAdapter.mutation(res);
        if (m.ok) this.gSnack.success({ title: m.message ?? '' });
        else this.gSnack.warn({ title: m.message ?? '' });
        this.afterWrite();
      },
      error: () => this.afterWrite(),   // interceptor chung đã báo lỗi HTTP; vẫn nạp lại để màn không giữ dữ liệu cũ
    });
  }

  /**
   * Chặn thao tác mốc khi khách sạn đang làm việc KHÁC lúc mở hộp cha (A-143): báo `ticket-price-for-hour.hotelChanged` và trả true — nơi gọi không mở hộp / không gửi.
   * Trả về: true khi phải chặn. Tác dụng phụ: có thể bật `hotelChanged` và hiện toast.
   */
  private blockedByHotel(): boolean {
    if (!sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
    if (!this.hotelChanged) return false;
    this.gSnack.warn({ title: this.translate.instant('ticket-price-for-hour.hotelChanged') });
    return true;
  }

  /** Nạp lại bảng và báo hộp cha tính lại (sau mỗi lần ghi, đóng hộp mốc, xoá hỏng hoặc bấm «Tải lại»). */
  afterWrite(): void {
    this.reload();
    this.changed.emit();
  }
}
