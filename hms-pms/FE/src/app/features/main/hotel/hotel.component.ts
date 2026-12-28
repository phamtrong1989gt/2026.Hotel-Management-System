// hotel.component.ts — M1 «Trang khách sạn» (screens.yaml HotelList): trang HỒ SƠ thay cho lưới danh sách (dev chốt 2026-12-27, ui-design.md §11) vì mỗi nơi chỉ có một hoặc vài khách sạn.
// Một khách sạn thì hồ sơ chiếm cả trang; từ hai khách sạn có cột tab bên trái để chọn. Phần nhìn nằm ở khối `parts/hotel-board`; tệp này nạp dữ liệu, xét quyền, mở hộp.
// KHÔNG lọc, chọn dòng, phân trang, nhập Excel, xoá (R-02-01-36: không có endpoint xoá). Xuất Excel xuất mọi khách sạn; Lịch sử của từng khách sạn ở thẻ đầu.
// Thêm / Sửa cùng MỘT hộp `HotelEditComponent`; ✎ ở thẻ nào thì hộp mở đúng nhóm đó. Thêm xong ⇒ trang chuyển sang khách sạn vừa tạo.

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { EMPTY, Observable, Subscription, expand, last, tap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, addBtn, exportBtn } from '@ui/base/base-main-module.component';
import { historyRoleKey, roleKeyOf } from '@ui/base/object-history';
import { HOTEL_PAGE_SIZE, HotelDTO } from './hotel.model';
import { pickHotel } from './hotel-pick.util';
import { HotelService } from './hotel.service';
import { HotelEditComponent } from './edit/hotel-edit.component';
import { HotelBoardComponent } from './parts/hotel-board.component';
import type { HotelGroupId } from './parts/hotel-groups';
import { HOTEL_SETUP_LINKS, HotelSetupLink } from './parts/hotel-setup-links';

@Component({
  selector: 'app-hotel',
  templateUrl: './hotel.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, HotelBoardComponent],
  providers: [HotelService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class HotelComponent extends BaseMainModuleComponent<HotelDTO, HotelService> implements OnInit {
  override moduleName = 'Hotel';                      // = id adm.RoleController đăng ký ở SSO (script sso-064) — quyền + «Lịch sử»
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'hotel';                    // kebab = khoá i18n gốc = tên thư mục
  override columnConfigs: TableColumnConfig[] = [];   // trang không có lưới
  override isChangeUrl = false;                       // không lọc / phân trang ⇒ không ghi, không đọc tham số ở địa chỉ trang
  override isPathToParrams = false;

  /** Khách sạn đang xem; `null` = chưa nạp xong hoặc chưa có khách sạn nào. */
  hotel: HotelDTO | null = null;
  /** Đã nạp xong danh sách ít nhất một lần: từ đó `hotel` = null nghĩa là chưa có khách sạn nào, không phải đang chờ. */
  loaded = false;
  /** Đang chờ bản chi tiết của khách sạn chưa từng mở ⇒ chưa biết có logo hay không, ô logo để trống. */
  logoPending = false;
  /** Các màn thiết lập mà người dùng được mở. */
  links: HotelSetupLink[] = [];

  /** Khách sạn vừa tạo — lần nạp kế tiếp chuyển trang sang nó. */
  private createdId: number | null = null;
  /** Các khách sạn gom dần qua từng trang dữ liệu của lần nạp đang chạy. */
  private collected: HotelDTO[] = [];
  /** Logo đã nạp theo mã khách sạn: danh sách không kèm ảnh, giữ lại để chuyển qua lại không chớp. */
  private readonly logos = new Map<number, string | null>();
  private detailSub?: Subscription;
  /** Màn đã huỷ: hộp bị đóng lúc rời màn / đăng xuất không được gọi API nữa. */
  private destroyed = false;

  /** Gắn service vào lớp nền; lúc màn huỷ thì ghi nhớ và bỏ lượt nạp chi tiết đang chạy. */
  constructor(injector: Injector) {
    super(injector, HotelService);
    this.injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.detailSub?.unsubscribe(); });
  }

  /** Mở trang: dựng nút thiết lập rồi tự nạp (trang không có `g-table-template` để gọi lần nạp đầu). */
  override ngOnInit(): void {
    super.ngOnInit();
    this.links = this.allowedLinks();
    this.searchPage();
  }

  /**
   * FAIL-CLOSED quyền (RD-75): `hasRole(undefined)` của lõi trả TRUE, nên quyền spec khai mà DB chưa có RoleAction phải nhận khoá giả — nếu không nút hiện cho MỌI người rồi bấm ra 403.
   * Quyền của màn (api.yaml permission:): Index (SearchPaged · CountReferences · SearchDepartments) · Detail (GetById · GetDefaultRateOptions) · Edit (Edit) · Export (Export) · Create (CreateHotel) · ChannelSync (ChannelSync).
   */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of ['Index', 'Detail', 'Edit', 'Export', 'Create', 'ChannelSync']) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Đồng bộ quyền / đổi vai trò tại chỗ ⇒ dựng lại nút thiết lập theo quyền mới. */
  protected override onContextChanged(): void {
    this.links = this.allowedLinks();
  }

  /** Mỗi lượt gọi lấy tối đa số dòng máy chủ cho phép; nhiều khách sạn hơn thì `searchPageApi` gọi tiếp. */
  protected override get defaultPageSize(): number { return HOTEL_PAGE_SIZE; }

  /**
   * Nạp MỌI khách sạn, lần lượt từng trang dữ liệu tới khi đủ tổng số (cột chọn không có phân trang nên không được thiếu). Trả về: phong bì của trang cuối; các dòng đã gom nằm ở `collected`.
   * Máy chủ báo lỗi trong phong bì (HTTP 200, `status` = false) ở BẤT KỲ trang nào ⇒ ném lỗi để lớp nền hiện «Thử lại»: phong bì đó không có dòng nào, để nguyên thì trang báo nhầm «Chưa có khách sạn».
   */
  override searchPageApi(): Observable<any> {
    this.collected = [];
    const page = (pageIndex: number) => this.service.searchPaged({ ...this.params, pageIndex }).pipe(tap((res) => {
      const verdict = this.responseAdapter.mutation(res);
      if (!verdict.ok) throw new Error(verdict.message || 'Hotel/SearchPaged');
      this.collected.push(...this.responseAdapter.paged<HotelDTO>(res).rows);
    }));
    return page(1).pipe(
      expand((res, index) => {
        const { rows, total } = this.responseAdapter.paged<HotelDTO>(res);
        return rows.length && this.collected.length < total ? page(index + 2) : EMPTY;
      }),
      last(),
    );
  }

  /** Nạp xong danh sách: giữ khách sạn đang xem (hoặc chuyển sang khách sạn vừa tạo), lần đầu thì chọn khách sạn của vai trò. */
  override afterLoadData(): void {
    this.loaded = true;
    this.listData = this.collected;
    this.show(pickHotel(this.listData, [this.createdId, this.hotel?.id], this.roleContext.currentDepartment));
    this.createdId = null;
  }

  /** Người dùng chọn khách sạn khác ở cột trái. Tham số: `id` mã khách sạn. */
  pick(id: number): void {
    if (id !== this.hotel?.id) this.show(this.listData.find((h) => h.id === id) ?? null);
  }

  /**
   * Hiện một khách sạn: vẽ ngay từ dòng danh sách (đủ mọi trường trừ ảnh logo), rồi nạp bản chi tiết để lấy logo. Không có quyền xem chi tiết hoặc nạp lỗi ⇒ giữ dòng danh sách.
   * Nạp lại CHÍNH khách sạn đang xem (vừa sửa xong) ⇒ giữ hồ sơ cũ tới khi bản chi tiết về rồi thay một lần, để logo vừa đổi không chớp ảnh cũ.
   * Tham số: `row` khách sạn cần hiện, `null` = không có khách sạn nào. Tác dụng phụ: huỷ lượt nạp chi tiết trước, gọi GetById.
   */
  private show(row: HotelDTO | null): void {
    this.detailSub?.unsubscribe();
    const fromList = row && { ...row, logoImage: this.logos.get(row.id) ?? null };
    const loadDetail = !!row && this.hasRole(this.roleKey.Detail);
    this.logoPending = loadDetail && !this.logos.has(row.id);
    const refreshing = loadDetail && !this.logoPending && row.id === this.hotel?.id;
    if (!refreshing) this.hotel = fromList;
    if (!loadDetail) return;
    this.detailSub = this.service.getById(row.id).subscribe({
      next: (res) => {
        this.logoPending = false;
        const detail = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<HotelDTO | null>(res) : null;
        if (detail) this.logos.set(row.id, detail.logoImage ?? null);
        this.hotel = detail ?? fromList;
      },
      error: () => { this.logoPending = false; this.hotel = fromList; },
    });
  }

  /** Người dùng được sửa khách sạn: hiện nút Sửa ở thẻ đầu và ✎ ở từng thẻ. */
  get canEdit(): boolean { return this.hasRole(this.roleKey.Edit); }

  /** Người dùng được xem Nhật ký hành động: hiện nút Lịch sử ở thẻ đầu. */
  get canHistory(): boolean { return this.hasRole(historyRoleKey(this.roleContext)); }

  /** Khách sạn đang xem không phải của vai trò đang dùng ⇒ các màn thiết lập sẽ mở nhầm khách sạn, nên thẻ khoá nút và nhắc đổi vai trò. */
  get otherRole(): boolean { return !!this.hotel && this.hotel.departmentMappingId !== this.roleContext.currentDepartment; }

  /** Các màn thiết lập mà người dùng có quyền xem (thiếu khai quyền = không hiện). */
  private allowedLinks(): HotelSetupLink[] {
    return HOTEL_SETUP_LINKS.filter((l) => this.hasRole(roleKeyOf(this.roleContext, l.module, 'Index') ?? '__no-role-Index__'));
  }

  /** Mở một màn thiết lập theo vai trò đang dùng. Tham số: `link` nút đã bấm. */
  openSetup(link: HotelSetupLink): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, link.path]);
  }

  // KHÔNG «Lịch sử» cả module ở đây: mỗi khách sạn có nút Lịch sử ở thẻ đầu (dev chốt 2026-12-27; khai ở ALLOW của scripts/check-history.mjs).
  get pageActions() {
    return [
      { ...addBtn(() => this.openForm(null), this.roleKey.Create), label: this.translate.instant('hotel.modal-create') },
      { ...exportBtn(() => this.exportExcel(), this.roleKey.Export), out: true },
      this.baseHelpAction,
    ];
  }

  /**
   * Mở hộp khách sạn (`closeOnNavigation: false` — nút Back của trình duyệt không đóng ngầm, bỏ qua câu hỏi «Bỏ thay đổi chưa lưu?»). Hộp Sửa tự nạp lại bản mới nhất.
   * Tham số: `hotel` khách sạn cần sửa, `null` = Thêm; `group` nhóm ô mở sẵn. Đóng hộp thì nạp lại trang.
   */
  openForm(hotel: HotelDTO | null, group: HotelGroupId = 'general'): void {
    super.openEditDialog(HotelEditComponent, hotel, 'dialog-2xl', (result) => this.afterForm(result, !hotel), { group }, { closeOnNavigation: false });
  }

  /** Hộp đã đóng: nạp lại trang (công tắc kênh bán ghi ngay trong hộp nên đóng bằng × cũng phải nạp lại); vừa Thêm thành công thì chuyển sang khách sạn mới. Tham số: `result` phong bì của lần lưu, vắng khi đóng không lưu; `creating` hộp vừa đóng là hộp Thêm. */
  private afterForm(result: unknown, creating: boolean): void {
    if (this.destroyed) return;
    if (creating && result && this.responseAdapter.mutation(result).ok) this.createdId = this.responseAdapter.payload<HotelDTO | null>(result)?.id ?? null;
    this.searchPage();
  }
}
