// detail/reservation-detail.component.ts — M2 «Hộp chi tiết đơn» (F-06-01; THIẾT KẾ LẠI 2026-12-03 theo ui-design-detail.md, dev duyệt bản vẽ + chốt UI-06-01-10…15):
// dialog-fullscreen KHÔNG footer · đầu hộp (pill trạng thái, badge VIP / tạm giữ / chỉ xem, nút Folio · Thêm phòng · Sửa đơn + menu ⋮) · dải đầu 4 ô (đối tác · người đặt · lưu trú · tiền B3)
// · 4 tab Phòng & giá · Giao dịch · Thông tin đơn · Lịch sử. Tab 1 = lưới phòng-đơn × đêm (B1, cột đầu dính, cột / hàng tổng) + bảng điều khiển phòng đang chọn (MỘT nút chính theo trạng thái
// + ≤ 2 nút phụ + menu ⋮) + chế độ «Sửa giá» bật / tắt cho cả lưới (chọn ô / dòng / cột, «Áp cho n đêm», «Tra lại bảng giá», ô khoá có lý do, thanh lưu có chênh lệch, hộp lưu có lý do — B2).
// GIỮ mọi hành động cũ (xếp phòng, Check-in, đổi phòng, Check-out, huỷ, NoShow, hoàn tác, sửa phòng, đổi loại phòng, thêm phòng, sửa đơn, đổi nhóm giá / đối tác, lô, xuất, khách, giấy tờ) —
// chỉ đổi chỗ; mỗi nút một quyền riêng (thiếu quyền ⇒ ẩn). Đổi khách sạn khi hộp mở ⇒ GIỮ hộp, chỉ xem, ẩn mọi nút ghi, không nạp lại (A-146, lessons #14). Mọi lượt nạp dừng khi hộp
// đóng / khách sạn đổi (lessons #25). Lõi chưa có ô sửa + chọn vùng trong g-simple-table (GAP-2) ⇒ làm vòng trong khung (ghi ở báo cáo).
// v2 (dev CHỐT 2026-12-04, decisions #108 — ui-design-detail.md «v2» V2-1…18): dải 7 ô ở khe [summary-band] của đầu hộp · hàng công cụ g-list-toolbar không [host] (chip có số) ·
// khối dính / tiêu đề / hàng tổng dính bằng [stickyStart] [stickyEnd] stickyHeader stickyFooter lõi · cột hôm nay headerClass + headerTooltip · dòng thuê giờ [cellSpan] (đóng GAP-1/5/6) ·
// «Loại phòng» nhận phần dư (Tổng sát đêm cuối). Nghiệp vụ / API / quyền KHÔNG đổi.
// #121 (dev CHỐT 2026-12-09, bản mẫu Chi tiết đơn): lưới thêm cột «Nhận / Trả» + ô chọn tất cả ở tiêu đề · bảng phòng = đầu + «Lưu trú» (Nhận / Trả đủ năm) + mỗi khách một thẻ ·
// tab Thông tin đơn là các thẻ 3 cột (thay bảng 3 dòng / MỘT ct-info 2 cột của #108 / #109) · tab liền khung.
import { ChangeDetectionStrategy, Component, ElementRef, Inject, Injector, NgZone, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subscription, from, of, switchMap, throwError } from 'rxjs';
import type { HttpResponse } from '@angular/common/http';
import { SharedModule } from '@ui/shared.module';
import type { PageEvent } from '@angular/material/paginator';
import type { BulkActionItem } from '@ui/table/g-table-footer/g-table-footer.component';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { GTabsComponent, GTabDef } from '@ui/tabs/g-tabs.component';
import { GTabDirective } from '@ui/tabs/g-tab.directive';
import type { SimpleTableCellSpan, SimpleTableCellTone, SimpleTableColumn, SimpleTableRowTone } from '@ui/simple-table';
import type { StatusChip } from '@ui/status-chips';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { formatMoneyVi } from '@core/utils/money.util';
import { downloadBlob, fileNameFromContentDisposition } from '@core/utils/download.util';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { ContextChange } from '@core/services/role-context.service';
import { historyRoleKey, roleKeyOf } from '@ui/base/object-history';
import { cellPill } from '@ui/base/base-main-module.component';
import { formatDateTime } from '@core/utils/date.util';
import { RESERVATION_STATUS, ReservationDetailDTO, ReservationGuestDTO, ReservationRoomCountsDTO, ReservationRoomDTO, ReservationRoomGuestsDTO, ReservationVipGuestDTO } from '../reservation.model';
import { ReservationService } from '../reservation.service';
import { canAssign, canCheckIn, canManageGuests, fingerprintOf, mustStop, outcomeKind, statusKey } from '../reservation.util';
import { RESERVATION_STATUS_PILL, signedMoneyText, statusIconName, statusToneClass, totalView } from '../reservation.list.util';
import { roomStatusCounts } from '../reservation.satellite.util';
import { buildExport, buildToggleNoId, canToggleNoId, exportBlocked, isLastGuest } from '../reservation.form.util';
import { newReservationIntent, sendWithIntent } from '../reservation.intent';
import { ReservationGuestMode } from '../guest/reservation-guest-form.component';
import { TimeMarks, receiveMarks } from '../time-marks.util';
import { PmsLinkHost, canCreateComplaint, canCreateInvoice } from '../../../shared/pms-links';
import { ReservationRoomMoveDTO } from '../reservation.edit.model';
import { canChangeRoom, canChangeRoomType, canCheckOut, canCloseRoom, canEditReservation, canEditRoom } from '../reservation.edit.util';
import { ReservationRoomMode } from '../room/reservation-room-form.component';
import { ReservationSensitiveMode } from '../sensitive/reservation-sensitive-form.component';
import { ReservationCancelMode } from '../cancel/reservation-cancel-form.component';
import { canUndo } from '../reservation.undo.util';
import type { ReservationFormContextDTO } from '../reservation.command.model';
import { BATCH_OP, BATCH_SELECTION_OPS, BatchOp } from '../reservation.batch.model';
import { batchOpAllowed } from '../reservation.batch.util';
import type { AllRoomsFix } from '../reservation.all-rooms.util';
import { ReloadView, dialogContextReaction, pageCount, reloadView, rememberRooms } from '../reservation.ui.util';
import { ReservationMoneySummaryDTO, ReservationPriceGridDTO, ReservationPriceGridRowDTO } from '../reservation.detail.model';
import { DETAIL_PAGE_SIZE, DETAIL_PAGE_SIZES, PriceDraft, ROOM_CHIP_KEYS, RoomActionPlan, RoomChipKey, RoomOp, dayKey, roomChipCount, systemDayText, hourlySpan, moneySubLines, roomToolbarPlan, statusLineShown, visibleChips, GridLoadCause, autoScrollToday, infoLines, ordererBandSub, BandText, StayBand, createdBandSub, partnerBandSub, serviceTotal, stayBand, GRID_END_COLS, GridTimeCell, infoColumns, GridFind, NO_GRID_FIND, gridFindActive, gridFindStep, gridStickyEnd, guestSearchStep, roomListFilter, roomTypeFindItems, roomTypeFindSource, tableFindValue, roomOrdinal, unassignedRoomText } from '../reservation.detail.util';
import type { SimpleTableFindValue } from '@ui/simple-table/simple-table-find';
import type { FindDef } from '@ui/table/g-cell-find/find.model';
import { ReservationTransactionsTabComponent } from './reservation-transactions-tab.component';
import { ReservationHistoryTabComponent } from './reservation-history-tab.component';
import { LoadGate, loadAll } from '../../../shared/stable-load.util';
import { nothingPosted } from '../../../shared/balance-tone.util';
import { ReservationPriceEdit, type PriceEditHost } from './reservation-price-edit';
import { ReservationBatchSelection, type BatchSelectionHost } from './reservation-batch-selection';
import { ReservationDetailSatellites, type SatellitesHost } from './reservation-detail-satellites';
import { ReservationGridView, type GridViewHost } from './reservation-grid-view';
import { ReservationRoomPanel, type RoomPanelHost } from './reservation-room-panel';
import { ReservationTodayWork, type TodayWorkHost } from './reservation-today-work';
import { TodayWorkComponent } from './parts/today-work.component';
import { FolioService } from '../../folio/folio.service';

export interface ReservationDetailData {
  id: number;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
}

/** Một ô đêm đã dựng cho lưới (trạng thái + tông + biểu tượng — màu không là kênh duy nhất). */
export interface PriceCellView {
  key: string; day: string; price: number; savedPrice: number; tone: SimpleTableCellTone | null; icon: string | null; tip: string; srText: string;
  editable: boolean; lockCode: string | null; draft: PriceDraft | null; picked: boolean; past: boolean;
}

/** Một dòng lưới phòng-đơn × đêm (dữ liệu giá B1 + dòng SearchRooms cùng trang). */
export interface PriceRowView {
  id: number; grid: ReservationPriceGridRowDTO; room: ReservationRoomDTO | null; cells: Record<string, PriceCellView>;
  label: string; statusText: string; statusTone: string; statusIcon: string; hourly: boolean; hourlyText: string; selected: boolean; typeName: string;
  /** Phần chữ sau pill của ô Phòng-đơn MỘT dòng («Standard đơn · 0/2») và chữ đủ cho tooltip khi bị cắt «…». */
  subText: string; roomTip: string; noGuest: boolean;
  /** «0/2» khách / sức chứa (0 khách ⇒ tông warn + tooltip «Chưa có khách» — không chữ dài bị cắt giữa từ). */
  guestsText: string;
  /** #111 mục 9: cột «Còn nợ» — chữ tiền luôn dương (null ⇒ «—»), chữ «Thừa» đứng trước khi khách thừa tiền + lớp tông chữ (folioColumnTone). */
  folioText: string; folioWord: string; folioClass: string;
  /** #113 mục 3 · #145: «Tiền DV» và «Tiền thanh toán» (chữ · tông: 0 / không số mờ) — roomMoneyColumns. */
  serviceText: string; serviceClass: string; paidText: string; paidClass: string;
  /** #121: cột «Nhận / Trả» — giờ thực (đậm) hoặc dự kiến (mờ). */
  timeIn: GridTimeCell; timeOut: GridTimeCell;
  /** Hàng KHÔNG phải phòng-đơn (ô vẽ rỗng, không bấm được): hàng ĐỆM cuối thân bảng — cao = phần trống của khung ⇒ hàng «Tổng theo đêm» luôn ở đáy khung — hoặc dòng nhóm (có `group`). */
  filler?: boolean;
  /** #151: dòng nhóm loại phòng — tên loại, chữ «loại · n phòng» và các phòng-đơn của nhóm (ô chọn cả nhóm). */
  group?: { type: string; title: string; rooms: (ReservationRoomDTO | null)[] };
}

/** Ô Trạng thái của tab Thông tin đơn (#109) — CÙNG builder pill với cột Trạng thái danh sách (một đối tượng dùng chung). */
const INFO_STATUS_CELL = cellPill(RESERVATION_STATUS_PILL);

interface NightCol { key: string; day: string; today: boolean; label: { key: string; params: Record<string, unknown> } }

/** #121: một thẻ của tab Thông tin đơn đã dựng — bảng nhãn / giá trị, hoặc thẻ Ghi chú (`isNote`). */
interface InfoCardView { title: string; icon: string; isNote: boolean; note: string; options: CtInfoOption[] }

@Component({
  selector: 'app-reservation-detail',
  templateUrl: './reservation-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, GTabsComponent, GTabDirective, GListToolbarComponent, ReservationTransactionsTabComponent, ReservationHistoryTabComponent, TodayWorkComponent],
  providers: [ReservationService, FolioService],   // FolioService: hộp «Tiền phòng» mở từ «Hôm nay: n việc»
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
  // Style RIÊNG của màn — v2 (dev CHỐT 2026-12-04, decisions #108, ui-design-detail.md «v2»): CHỈ phần lõi chưa có. Dải đầu = khe [summary-band] của g-dialog-header + lớp lõi
  // g-card g-card--band (lưới 8 ô bằng nhau cùng khuôn — #111 — = lớp màn .rv-band, phiếu lõi P-3); hàng công cụ = g-list-toolbar không [host] trong .g-table-wrap (V2-5); khối dính / tiêu đề / hàng tổng
  // dính = [stickyStart] [stickyEnd] stickyHeader stickyFooter của g-simple-table (V2-8) — HẾT ::ng-deep vào bảng lõi; chỉ còn 3 dòng ::ng-deep cũ cho thân tab giãn tới đáy (g-tabs).
  // Chỉ token --g-*; không !important; không ghi đè cỡ icon.
  styleUrl: './reservation-detail.component.scss',
})
export class ReservationDetailComponent extends BaseDialogModuleComponent<ReservationDetailDTO, never, ReservationService> implements OnInit, OnDestroy {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  /** Chống nháy lần mở đầu (dev 2026-12-03): khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms; trước đó khung xương VÔ HÌNH giữ chỗ. */
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());
  /** Hộp vệ tinh đang NẠP TRƯỚC khi mở (`openWhenReady`) — khoá thao tác (nút đó quay [loading], bấm lặp bị bỏ); null = không. */
  opening: string | null = null;
  /** Khách của phòng-đơn đang chọn: khung xương bảng điều khiển có trễ (bấm dòng khác mà API nhanh ⇒ không chớp). */
  readonly guestsGate = new LoadGate(() => this.cdr.markForCheck());
  /** Cổng chống nháy RIÊNG của lượt nạp LẠI khách (khi đã có danh sách — giữ danh sách, mờ nhẹ); `guestsGate` chỉ là khung xương của lượt đầu (Nạp mượt #110). */
  readonly guestsReloadGate = new LoadGate(() => this.cdr.markForCheck());
  /** Nạp khách của phòng đang chọn LỖI (mạng / phản hồi không ok / không có dữ liệu): chưa có danh sách ⇒ khối lỗi gọn + «Thử lại»; đã có danh sách (nạp lại) ⇒ giữ danh sách + dải báo + «Thử lại». */
  guestsFailed = false;
  /** Danh sách khách của phòng đang chọn đã CŨ sau lệnh ghi (`changed` / bật «không giấy tờ») ⇒ `select` nạp lại GIỮ danh sách cũ thay vì xoá về khung xương. */
  private guestsStale = false;
  /**
   * #113 mục 12 (nạp mượt — memory dev «form gọi API không nháy»): lưới đang nạp lại (tìm / chip / đổi trang / sau thao tác ghi) ⇒ GIỮ lưới cũ; quá 250 ms mới mờ nhẹ (`is-loading` lõi —
   * không bấm được) + dấu chờ nhỏ ở hàng công cụ; SearchRooms + GetPriceGrid về CÙNG lượt (`loadAll`) ⇒ thay MỘT lần, không xoá trắng, không đổi chiều cao.
   */
  readonly gridGate = new LoadGate(() => this.cdr.markForCheck());
  errorMessage = '';
  reservation: ReservationDetailDTO | null = null;
  /** Tab Thông tin đơn (#121): BA cột thẻ — nội dung + điều kiện từ `infoLines`, chia thẻ bởi `infoColumns`. */
  infoBoxes: InfoCardView[][] = [];
  /** Trang phòng-đơn đang hiện (SearchRooms — cùng bộ lọc / trang với lưới giá B1; 20 / 50 / 100 dòng). */
  rooms: ReservationRoomDTO[] = [];
  roomsPage = 1;
  roomsTotal = 0;
  roomsFailed = false;
  roomsLoading = false;
  roomsPageSize = DETAIL_PAGE_SIZE;
  /** Cỡ trang của mat-paginator (máy chủ chỉ nhận 20 / 50 / 100 — B1). */
  readonly pageSizeOptions: number[] = [...DETAIL_PAGE_SIZES];
  /** Mọi phòng-đơn đã thấy (các trang đã mở) — lô / nút xét phòng-đơn đã chọn ở trang khác. */
  private knownRooms = new Map<number, ReservationRoomDTO>();
  /** Khách «Không có giấy tờ» đang gửi lệnh ⇒ khoá ô tick của khách đó (không gửi hai lần). */
  noIdBusy = new Set<number>();
  /** Khách sạn đã đổi sau khi mở hộp ⇒ hộp chuyển chỉ xem (ẩn mọi nút ghi), không nạp lại (chốt 1 A-146). */
  hotelChanged = false;
  /** Đơn vị của vai trò LÚC MỞ hộp (A-83). */
  private readonly openedDepartment = this.roleContext.currentDepartment;
  counts: ReservationRoomCountsDTO | null = null;
  vip: ReservationVipGuestDTO[] = [];
  moneySummary: ReservationMoneySummaryDTO | null = null;
  moneyFailed = false;
  /** Lượt nạp lại (sau ghi) đang bay ⇒ ba ô tiền mờ nhẹ + aria-busy (U22 / L6 — ô giữ số cũ, không nhảy). */
  moneyLoading = false;
  selected: ReservationRoomDTO | null = null;
  guests: ReservationRoomGuestsDTO | null = null;
  /** Lịch sử đổi phòng của phòng-đơn đang chọn (tóm tắt ở bảng điều khiển — đầy đủ ở tab Lịch sử); null = đang nạp. */
  moves: ReservationRoomMoveDTO[] | null = null;
  movesFailed = false;
  /** Ngày hệ thống (lưới giá B1 trả; GetFormContext khi có quyền hoàn tác / lô) — mốc khoá giá và mục hoàn tác; chưa đọc ⇒ ẩn hoàn tác (fail-closed). */
  systemDate: string | null = null;
  /** Mốc giờ máy chủ của lượt đọc đơn gần nhất (A-233) — truyền cho hộp khách. */
  private marks: TimeMarks | null = null;
  maxRooms = 100;
  logVersion = 0;
  readonly BATCH_OP = BATCH_OP;
  readonly batchSelectionOps = BATCH_SELECTION_OPS;
  private destroyed = false;
  private subscriptions: Subscription[] = [];

  // ── Tab · lưới · lọc ──
  tabs: GTabDef[] = [];
  tabIndex = 0;
  roomFilter: RoomChipKey = 'all';
  /** Đủ 8 chip có số (GetRoomCounts) — nguồn của {@link shownRoomChips}. */
  roomChips: StatusChip[] = [];
  /** Chip ĐANG VẼ ở hàng công cụ (V2-6, UI-06-01-17): Tất cả + chip đang chọn + chip số &gt; 0 (dựng lại khi đổi số / đổi chip — mảng giữ nguyên giữa các vòng kiểm). */
  shownRoomChips: StatusChip[] = [];
  /**
   * #114 (dev CHỐT 2026-12-05): LỌC TRONG CỘT (hàng lọc g-simple-table lõi 7.2.3) — Phòng (`roomCode`) ô chữ, Loại phòng (`roomTypeId`) ô chọn; Trạng thái giữ chip. #114b (dev 2026-12-06):
   * cột Khách hiện SỐ khách ⇒ KHÔNG ô lọc; tên khách (`guestName`) tìm ở ô «Tìm tên khách» của HÀNG CÔNG CỤ (`guestSearch` / onGuestSearch).
   * `gridFind` = giá trị ô lọc hai chiều `[(findValue)]` (màn đặt `{}` ⇒ ô trống, KHÔNG phát findChange) · `appliedFind` = bộ lọc ĐANG áp (nguồn roomsParams / filtered).
   */
  gridFind: SimpleTableFindValue = {};
  appliedFind: GridFind = NO_GRID_FIND;
  /** #114b: chữ ô «Tìm tên khách» của hàng công cụ (`[search]` — đặt lại '' khi «Xoá bộ lọc»). */
  guestSearch = '';
  /** Danh mục ô lọc «Loại phòng» = MỌI loại phòng của đơn (#114b: GetRoomCounts.roomTypes; máy chủ cũ ⇒ phòng-đơn đã nạp — roomTypeFindSource; cùng mảng tới khi đổi). */
  roomTypeItems: { id: number; name: string }[] = [];
  /** #114 mục 6: số cột dính PHẢI theo bề rộng khung lưới (gridStickyEnd — cả ba cột tiền khi còn thấy ≥ 2 đêm trọn, ngược lại 1: chỉ «Còn thiếu»); đo trong fitGrid (CÙNG ResizeObserver của lưới). */
  gridStickyEnd: number = GRID_END_COLS.length;
  private readonly zone = inject(NgZone);
  /** #114: ô lọc cột «Loại phòng» — danh mục do màn nạp (`items` trả CÙNG mảng roomTypeItems tới khi đổi), id số ⇒ tham số `roomTypeId`. #114b: KHÔNG `placeholder` riêng ⇒ chữ chuẩn «Tất cả» của lõi (chữ cũ «Mọi loại phòng» bị cắt ở 1366). */
  private readonly typeFind: FindDef = { type: 'select', items: () => this.roomTypeItems, value: 'id', label: 'name', param: 'roomTypeId' };
  grid: ReservationPriceGridDTO | null = null;
  rowViews: PriceRowView[] = [];
  /** Dòng đưa vào g-simple-table = rowViews + MỘT hàng đệm (vòng 5: khung lưới full tới đáy, hàng tổng dính đáy khung kể cả khi ít dòng). */
  gridRows: PriceRowView[] = [];
  gridColumns: SimpleTableColumn<PriceRowView>[] = [];
  /** MỌI đêm của trang (dữ liệu, sửa giá, chọn đêm, tổng) — KHÔNG phải danh sách cột đang vẽ ({@link shownCols}). */
  nightCols: NightCol[] = [];
  /**
   * #118 (dev CHỐT 2026-12-06): cột đêm ĐANG VẼ — mặc định MỘT đêm = đêm của NGÀY HỆ THỐNG (đơn ngoài kỳ ⇒ đêm gần nhất, `nightNote` báo); «Xem tất cả lược đồ giá» ⇒ mọi đêm.
   * Nạp lại lưới (đổi trang / lọc / sau ghi) GIỮ chế độ; mở hộp luôn về «hôm nay» (không nhớ lựa chọn — không localStorage).
   */
  allNights = false;
  shownCols: NightCol[] = [];
  /** #118: ngày hệ thống nằm TRƯỚC / SAU kỳ lưu trú ở chế độ «hôm nay» ⇒ chú thích ở hàng dưới lưới (câu i18n riêng); null = không cần. */
  nightNote: 'before' | 'after' | null = null;
  gridFooter: Record<string, number | null> | null = null;
  /** Lọc phòng của tab Lịch sử (bảng điều khiển «xem Lịch sử»). */
  historyRoomId: number | null = null;
  readonly isRoomChipActive = (chip: StatusChip): boolean => chip.key === this.roomFilter;
  readonly rowToneOf: SimpleTableRowTone<PriceRowView> = (row) => (row.group ? 'muted' : row.selected ? 'primary' : null);
  readonly trackRow = (_: number, row: PriceRowView): number => row.id;
  /** #151: đơn có từ 2 loại phòng ⇒ lưới nhóm theo loại (cột «Loại phòng» gộp vào cột «Phòng»); một loại ⇒ như cũ. */
  get groupedByType(): boolean { return this.roomTypeItems.length >= 2; }
  /** V2-8: dòng thuê giờ — ô đêm đầu trải hết dải cột đêm (`[cellSpan]` lõi dừng trước khối dính «Tổng»), thay «—» từng ô. */
  readonly cellSpanOf: SimpleTableCellSpan<PriceRowView> = (row, column) => hourlySpan(row.hourly && !row.filler, column.key, this.shownCols[0]?.key ?? null, this.shownCols.length);
  /** Mục chú giải của trang đang xem (V2-9 — chỉ mục CÓ trên trang). */
  legend: ('manual' | 'posted' | 'out')[] = [];
  /** #121: còn cột đêm KHÔNG phải hôm nay ⇒ ô giá có tô nền (giá tay / đã ghi) ⇒ chú giải mới vẽ ô màu. */
  get tintedNights(): boolean { return this.shownCols.some((n) => !n.today); }

  private headerCache: { key: string; actions: DialogHeaderAction[] } | null = null;

  private readonly priceEdit: ReservationPriceEdit = new ReservationPriceEdit(this as unknown as PriceEditHost);

  // ───────────── Phiên «Sửa giá» (reservation-price-edit.ts) — hàm mỏng cùng tên cho template ─────────────

  /** Đọc / ghi `editing` qua lớp tách của màn (giữ tên cũ cho html). */
  get editing(): ReservationPriceEdit['editing'] { return this.priceEdit.editing; }
  /** Đọc / ghi `drafts` qua lớp tách của màn (giữ tên cũ cho html). */
  get drafts(): ReservationPriceEdit['drafts'] { return this.priceEdit.drafts; }
  /** Đọc / ghi `picked` qua lớp tách của màn (giữ tên cũ cho html). */
  get picked(): ReservationPriceEdit['picked'] { return this.priceEdit.picked; }
  /** Đọc / ghi `skippedLines` qua lớp tách của màn (giữ tên cũ cho html). */
  get skippedLines(): ReservationPriceEdit['skippedLines'] { return this.priceEdit.skippedLines; }
  /** Đọc / ghi `priceForm` qua lớp tách của màn (giữ tên cũ cho html). */
  get priceForm(): ReservationPriceEdit['priceForm'] { return this.priceEdit.priceForm; }
  /** Đọc / ghi `priceOptions` qua lớp tách của màn (giữ tên cũ cho html). */
  get priceOptions(): ReservationPriceEdit['priceOptions'] { return this.priceEdit.priceOptions; }
  /** Đọc / ghi `inlineInputs` qua lớp tách của màn (giữ tên cũ cho html). */
  get inlineInputs(): ReservationPriceEdit['inlineInputs'] { return this.priceEdit.inlineInputs; }
  /** Đọc / ghi `badCells` qua lớp tách của màn (giữ tên cũ cho html). */
  get badCells(): ReservationPriceEdit['badCells'] { return this.priceEdit.badCells; }
  /** Đọc / ghi `applyForm` qua lớp tách của màn (giữ tên cũ cho html). */
  get applyForm(): ReservationPriceEdit['applyForm'] { return this.priceEdit.applyForm; }
  /** Đọc / ghi `applyOptions` qua lớp tách của màn (giữ tên cũ cho html). */
  get applyOptions(): ReservationPriceEdit['applyOptions'] { return this.priceEdit.applyOptions; }
  /** Đọc / ghi `rateBusy` qua lớp tách của màn (giữ tên cũ cho html). */
  get rateBusy(): ReservationPriceEdit['rateBusy'] { return this.priceEdit.rateBusy; }
  /** Đọc / ghi `priceSubs` qua lớp tách của màn (giữ tên cũ cho html). */
  private get priceSubs(): ReservationPriceEdit['priceSubs'] { return this.priceEdit.priceSubs; }
  /** Nút tên phòng ở ô Phòng-đơn (điểm vào bàn phím): xem ⇒ chọn dòng; sửa giá ⇒ chọn mọi đêm sửa được của dòng (Ctrl / Shift = cộng dồn). */
  onRoomCell(row: PriceRowView, event: MouseEvent | KeyboardEvent): void { return this.priceEdit.onRoomCell(row, event); }
  /** Bấm ô đêm khi sửa giá: chọn MỘT ô (Ctrl / Shift = thêm / bớt); ô khoá không chọn được ⇒ lý do vào «Đêm không sửa được». */
  onCellClick(row: PriceRowView, day: string, event: MouseEvent): void { return this.priceEdit.onCellClick(row, day, event); }
  /** «Chọn cả đêm» (lõi chưa cho bấm tiêu đề cột — GAP-5): mọi dòng sửa được của đêm. */
  pickNight(day: string, event: MouseEvent): void { return this.priceEdit.pickNight(day, event); }
  /** Bỏ chọn mọi ô. */
  clearPick(): void { return this.priceEdit.clearPick(); }
  /** «Giá hiện tại» của các ô đang chọn: một giá hoặc «min – max». */
  get pickedPriceText(): string { return this.priceEdit.pickedPriceText; }
  /** Danh sách ngắn các ô đang chọn «P.301 07/12, …» (≤ 8). */
  get pickedNames(): string { return this.priceEdit.pickedNames; }
  // ───────────── Chế độ «Sửa giá» (2.4.5 — quyền EditRoomPrice) ─────────────

  /** Có quyền sửa giá theo đêm (M06-F04-EDIT_ROOM_PRICE, sso-121). */
  get priceEditPermitted(): boolean { return this.priceEdit.priceEditPermitted; }
  /**
   * Nút «Sửa giá»: có quyền, đơn không chỉ xem, trang có ít nhất một ô sửa được (đêm thuê ngày chưa khoá).
   * #118 (dev CHỐT 2026-12-06): CHỈ khi đang xem MỌI đêm (`nightsToggle.all`) — chế độ «hôm nay» không hiện, và `startEdit` (điểm vào duy nhất) tự chặn theo getter này; lưới chỉ có 1 đêm
   * thì «hôm nay» = «tất cả» ⇒ vẫn sửa được (không ngõ cụt).
   */
  get priceEditVisible(): boolean { return this.priceEdit.priceEditVisible; }
  /** Tóm tắt thanh lưu (n đêm · m phòng · chênh lệch · tổng trang mới). */
  get summary(): { nights: number; rooms: number; diff: number; newTotal: number } { return this.priceEdit.summary; }
  /** «Lưu giá…» khoá: khách sạn đổi · chưa có nháp · còn ô nhập sai. */
  get saveOpenBlocked(): boolean { return this.priceEdit.saveOpenBlocked; }
  /** Bật Sửa giá: chốt ngày hệ thống, dựng ô nhập trong lưới (≤ PRICE_INLINE_MAX), khoá chọn lô / phân trang / chip. */
  startEdit(): void { return this.priceEdit.startEdit(); }
  /** «Áp cho n đêm»: giá tay cho mọi ô đang chọn (ô khoá đã bị loại khi chọn). Giá sai ⇒ lỗi đỏ trên ô «Giá mới». */
  applyToPicked(): void { return this.priceEdit.applyToPicked(); }
  /** «Tra lại bảng giá»: xem trước ở máy chủ (price null) cho các ô đang chọn ⇒ nháp = giá bảng giá theo nhóm nguồn khách hiện tại; đêm thiếu giá / bị loại ⇒ liệt kê. */
  rateToPicked(): Promise<void> { return this.priceEdit.rateToPicked(); }
  /** «Huỷ thay đổi»: còn nháp ⇒ hỏi «Bỏ n thay đổi giá chưa lưu?» (confirmDiscard của lõi) rồi thoát chế độ. */
  cancelEdit(): Promise<void> { return this.priceEdit.cancelEdit(); }
  /** × đầu hộp ([canClose]): còn nháp giá ⇒ hỏi trước khi đóng. */
  readonly canCloseDialog = () => this.priceEdit.canCloseDialog();
  /** Nạp lại lưới khi đang sửa (sau ERR-STATE / lưu trùng ở nơi khác): giữ nháp còn hợp lệ, dựng lại ô nhập. */
  private resyncEdit(): void { return this.priceEdit.resyncEdit(); }
  /** «Lưu giá…» ⇒ hộp «Lưu giá theo đêm» (dialog-md, xem trước + lý do); lưu xong ⇒ thoát chế độ, nạp lại lưới + dải đầu + Lịch sử. */
  openSave(): void { return this.priceEdit.openSave(); }

  private readonly batch: ReservationBatchSelection = new ReservationBatchSelection(this as unknown as BatchSelectionHost);

  // ───────────── Chọn lô (reservation-batch-selection.ts) — hàm mỏng cùng tên cho template ─────────────

  /** Đọc / ghi `batchSelection` qua lớp tách của màn (giữ tên cũ cho html). */
  get batchSelection(): ReservationBatchSelection['batchSelection'] { return this.batch.batchSelection; }
  /** Đọc / ghi `batchSelected` qua lớp tách của màn (giữ tên cũ cho html). */
  get batchSelected(): ReservationBatchSelection['batchSelected'] { return this.batch.batchSelected; }
  /** Đọc / ghi `batchLimitHit` qua lớp tách của màn (giữ tên cũ cho html). */
  get batchLimitHit(): ReservationBatchSelection['batchLimitHit'] { return this.batch.batchLimitHit; }
  /** Ô chọn lô hiện ở dòng Booked / Checkin của đơn không chỉ đọc, khi người dùng có ít nhất một loại lô; đang sửa giá ⇒ ẩn. */
  batchSelectable(room: ReservationRoomDTO | null): boolean { return this.batch.batchSelectable(room); }
  /** Bật / tắt chọn một phòng-đơn; vượt CF-10 ⇒ không thêm + câu ERR-LIMIT. */
  toggleBatch(room: ReservationRoomDTO, on: boolean): void { return this.batch.toggleBatch(room, on); }
  /** Trạng thái ô «chọn tất cả» (ẩn khi trang không có phòng chọn được). */
  get pageSelection(): { shown: boolean; all: boolean; some: boolean } { return this.batch.pageSelection; }
  /**
   * Bấm ô «chọn tất cả»: chọn / bỏ phòng của trang (giữ trang khác; vượt CF-10 ⇒ chọn tới trần + câu ERR-LIMIT). Chạm trần thì «một phần» trước và sau như nhau ⇒ ghi trạng thái ô vừa bấm một lượt
   * rồi mới ghi lại trạng thái thật, để ô không đứng ở «đã tích» khi chưa chọn đủ.
   */
  togglePage(on: boolean): void { return this.batch.togglePage(on); }
  /** Đọc / ghi `pageClick` qua lớp tách của màn (giữ tên cũ cho html). */
  get pageClick(): ReservationBatchSelection['pageClick'] { return this.batch.pageClick; }
  /** #151: phòng-đơn CHỌN ĐƯỢC của một dòng nhóm — cùng điều kiện với ô tick từng dòng. */
  groupIds(row: PriceRowView): number[] { return this.batch.groupIds(row); }
  /** Trạng thái ô chọn của dòng nhóm. */
  groupSelection(ids: number[]): { shown: boolean; all: boolean; some: boolean } { return this.batch.groupSelection(ids); }
  /** #151: ô chọn ở dòng nhóm — chọn / bỏ mọi phòng chọn được của nhóm (cùng trần CF-10 và cùng cách vẽ lại như ô «chọn tất cả»). */
  toggleGroup(row: PriceRowView, on: boolean): void { return this.batch.toggleGroup(row, on); }
  /** Đọc / ghi `groupClick` qua lớp tách của màn (giữ tên cũ cho html). */
  get groupClick(): ReservationBatchSelection['groupClick'] { return this.batch.groupClick; }
  /** «Bỏ chọn» (✕ của g-table-footer xoá SelectionModel ⇒ cũng về đây). */
  clearBatch(): void { return this.batch.clearBatch(); }
  /** Đồng bộ SelectionModel của footer theo tập chọn lô (không phát vòng lại). */
  private syncBatchModel(): void { return this.batch.syncBatchModel(); }
  /** Đọc / ghi `batchModelSub` qua lớp tách của màn (giữ tên cũ cho html). */
  private get batchModelSub(): ReservationBatchSelection['batchModelSub'] { return this.batch.batchModelSub; }
  /** Menu «Thao tác lô (n)» của g-table-footer: mỗi loại lô một mục (hiện theo quyền, khoá khi 0 phòng-đơn hợp lệ, nhãn kèm số) — mảng giữ nguyên khi không đổi. */
  get batchBulkActions(): BulkActionItem[] { return this.batch.batchBulkActions; }
  /** Nút lô hiện theo quyền (Xem trước + Chạy + lệnh đơn lẻ gốc) và chỉ bật khi có phòng-đơn chọn hợp lệ cho loại. */
  batchOpVisible(op: BatchOp): boolean { return this.batch.batchOpVisible(op); }
  /** Số phòng-đơn đã chọn hợp lệ cho loại (nhãn nút + khoá nút khi 0). */
  batchOpCount(op: BatchOp): number { return this.batch.batchOpCount(op); }
  /** Khoá i18n tên loại lô. */
  batchOpKey(op: BatchOp): string { return this.batch.batchOpKey(op); }
  /** Thêm nhiều phòng / Gợi ý xếp phòng / Nhập danh sách khách theo quyền (fail-closed). */
  get addRoomsAllowed(): boolean { return this.batch.addRoomsAllowed; }
  /** Nút Gợi ý xếp phòng: có quyền + đơn có phòng-đơn Booked chưa gán phòng (R-06-12-17). */
  get autoAssignAllowed(): boolean { return this.batch.autoAssignAllowed; }
  /** Nút Nhập danh sách khách: có quyền + đơn có phòng-đơn Booked / Checkin (R-06-13-3). */
  get importAllowed(): boolean { return this.batch.importAllowed; }
  /** Mục Hàng loạt ở tab Lịch sử mở được kết quả lô khi có quyền BatchLog (R-06-11-39), kể cả đơn chỉ xem; đổi khách sạn ⇒ không. */
  get batchLogAllowed(): boolean { return this.batch.batchLogAllowed; }
  /** Dữ liệu chung mở hộp lô. */
  private batchData(): Record<string, unknown> { return this.batch.batchData(); }
  /** Mở hộp lô cho loại trên các phòng-đơn đã chọn (đã lọc theo trạng thái đầu vào). */
  openBatch(op: BatchOp): void { return this.batch.openBatch(op); }
  /** Mở hộp lô cho các phòng-đơn chỉ định («Việc hôm nay»). */
  openBatchFor(op: BatchOp, ids: readonly number[]): void { return this.batch.openBatchFor(op, ids); }
  /** Thêm nhiều phòng (bảng dòng — không cần chọn phòng-đơn). */
  openAddRooms(): void { return this.batch.openAddRooms(); }
  /** Gợi ý xếp phòng (F-06-12). */
  openAutoAssign(): void { return this.batch.openAutoAssign(); }
  /** Nhập danh sách khách (F-06-13). */
  openImport(): void { return this.batch.openImport(); }
  /** Tab Lịch sử: mở bảng kết quả của một lô (Thử lại / Tiếp tục theo quyền trong hộp). */
  openBatchResult(entry: { batchId: number; op: number }): void { return this.batch.openBatchResult(entry); }

  private readonly satellites: ReservationDetailSatellites = new ReservationDetailSatellites(this as unknown as SatellitesHost);

  // ───────────── Hộp vệ tinh (reservation-detail-satellites.ts) — hàm mỏng cùng tên cho template ─────────────

  /** Đọc / ghi `cancelOpening` qua lớp tách của màn (giữ tên cũ cho html). */
  private get cancelOpening(): ReservationDetailSatellites['cancelOpening'] { return this.satellites.cancelOpening; }
  /** Nơi mở lối tắt sang module khác (`shared/pms-links`). */
  private get links(): PmsLinkHost { return this.satellites.links; }
  /** Ghi khiếu nại mang đơn và phòng-đơn đang chọn (phòng chưa từng nhận ⇒ «chung của đơn»). */
  logComplaint(): void { return this.satellites.logComplaint(); }
  /** Lập hoá đơn cho đơn đang xem; ghi xong ⇒ nạp lại đơn (giữ nội dung cũ). */
  createInvoice(): void { return this.satellites.createInvoice(); }
  /** Mở cửa sổ toàn đơn (đang Sửa giá ⇒ không — `openWrite`). */
  openAll(op: BatchOp): void { return this.satellites.openAll(op); }
  /** Quyền + trạng thái cho nút gỡ vướng của cửa sổ toàn đơn — CÙNG điều kiện với thao tác ở bảng phòng / đầu hộp. */
  canFixRoom(fix: AllRoomsFix, room: ReservationRoomDTO): boolean { return this.satellites.canFixRoom(fix, room); }
  /** Gỡ vướng: về tab Phòng, chọn đúng phòng-đơn rồi mở thao tác («Xem khách» chỉ chọn phòng — khách ở bảng phòng). */
  fixRoom(fix: AllRoomsFix, room: ReservationRoomDTO): void { return this.satellites.fixRoom(fix, room); }
  /** Chạy một thao tác phòng — gọi ĐÚNG hàm mở hộp cũ (giữ quyền / kích cỡ / disableClose). */
  runRoomOp(op: RoomOp, room: ReservationRoomDTO): void { return this.satellites.runRoomOp(op, room); }
  /** Mở hộp hoàn tác (K10 / K11 / K12) cho một phòng-đơn. */
  openUndo(room: ReservationRoomDTO): void { return this.satellites.openUndo(room); }
  /** Dữ liệu chung mở hộp ghi đợt 2 (nạp lại hộp đơn + danh sách sau khi ghi). */
  private writeData(): { modulePrefix: string; moduleName: string; roleKey: any; onChanged: () => void } { return this.satellites.writeData(); }
  /** Mở hộp ghi đợt 2 (không đóng khi bấm nền — hộp có ô nhập), nạp trước lượt đầu khi có `source` (`openReady`). Đang sửa giá ⇒ không mở (thoát chế độ trước). */
  private openWrite<D extends object>(component: any, data: D, size: 'dialog-md' | 'dialog-lg' | 'dialog-xl' | 'dialog-2xl', key = '', source?: (full: D & { modulePrefix: string; moduleName: string; roleKey: any; onChanged: () => void }) => Observable<unknown>): void { return this.satellites.openWrite(component, data, size, key, source); }
  /** Sửa thông tin đơn (F-06-04 khối I, II). */
  openEdit(): void { return this.satellites.openEdit(); }
  /** Thêm phòng (K03) / cập nhật phòng-đơn (F-06-04 M1 / M2). */
  openRoom(mode: ReservationRoomMode, room?: ReservationRoomDTO): void { return this.satellites.openRoom(mode, room); }
  /** Ba hộp nhạy cảm: đổi nhóm nguồn khách / đổi đối tác (đơn) / đổi loại phòng (phòng-đơn Booked). */
  openSensitive(mode: ReservationSensitiveMode, room?: ReservationRoomDTO): void { return this.satellites.openSensitive(mode, room); }
  /** Đổi phòng (K06, F-06-06). */
  openMove(room: ReservationRoomDTO): void { return this.satellites.openMove(room); }
  /** Check-out (K07, F-06-07). */
  openCheckOut(room: ReservationRoomDTO): void { return this.satellites.openCheckOut(room); }
  /** Huỷ (K08) / Khách không đến (K09) MỘT phòng-đơn (F-06-08). */
  openCancel(mode: ReservationCancelMode, room: ReservationRoomDTO): void { return this.satellites.openCancel(mode, room); }
  /** Mở hộp Xếp phòng (K04) cho một phòng-đơn Booked. */
  assign(room: ReservationRoomDTO): void { return this.satellites.assign(room); }
  /** Mở hộp Check-in (K05): kiểm chặn trước, hộp xác nhận chỉ hiện khi mọi kiểm chặn đạt. */
  checkIn(room: ReservationRoomDTO): void { return this.satellites.checkIn(room); }
  /**
   * Mở hộp khách: chọn có sẵn (M22) · thêm mới (M23) · giờ (M25) · gỡ (M27). G-11 (#110 — UI-06-09-13, đúng R-06-09-14): điền sẵn người đặt CHỈ khi CẢ ĐƠN chưa có khách
   * (`orderHasNoGuests` — số đếm của cả đơn + dòng đã nạp + khách phòng đang chọn), không theo phòng. G-6: hộp Khách cũ đóng với GUEST_OPEN_NEW ⇒ mở hộp Khách mới cho CÙNG phòng-đơn.
   */
  guestDialog(mode: ReservationGuestMode, guest?: ReservationGuestDTO): void { return this.satellites.guestDialog(mode, guest); }
  /** Mở màn Folio (hộp toàn màn hình) của ĐÚNG đơn đang xem, ở đúng Folio khi có `folioKey` (0 = sổ quỹ chung); quyền từng hộp con của Folio lấy theo danh mục quyền, thiếu ⇒ khoá không khớp (fail-closed). */
  openFolio(folioKey: number | null = null): void { return this.satellites.openFolio(folioKey); }
  /** «Nhật ký đầy đủ»: hộp Nhật ký hành động của lõi lọc theo đơn (đủ cột IP / kết quả) — mở CHỒNG, không đóng hộp đơn. */
  openFullLog(): void { return this.satellites.openFullLog(); }

  private readonly gridViewModel: ReservationGridView = new ReservationGridView(this as unknown as GridViewHost);

  // ───────────── Dựng lưới phòng-đơn × đêm (reservation-grid-view.ts) — hàm mỏng cùng tên ─────────────

  /** Đọc / ghi `gridHost` qua lớp tách của màn (giữ tên cũ cho html). */
  private get gridHost(): ReservationGridView['gridHost'] { return this.gridViewModel.gridHost; }
  /** Đọc / ghi `gridHost` qua lớp tách của màn (giữ tên cũ cho html). */
  private set gridHost(value: ReservationGridView['gridHost']) { this.gridViewModel.gridHost = value; }
  /** Đọc / ghi `gridFrame` qua lớp tách của màn (giữ tên cũ cho html). */
  private get gridFrame(): ReservationGridView['gridFrame'] { return this.gridViewModel.gridFrame; }
  /** Đọc / ghi `scrollPending` qua lớp tách của màn (giữ tên cũ cho html). */
  private get scrollPending(): ReservationGridView['scrollPending'] { return this.gridViewModel.scrollPending; }
  /** Đọc / ghi `scrollPending` qua lớp tách của màn (giữ tên cũ cho html). */
  private set scrollPending(value: ReservationGridView['scrollPending']) { this.gridViewModel.scrollPending = value; }
  /** Gắn đo kích thước lên host + khung + bảng (đổi cỡ hộp / số dòng / số đêm ⇒ tính lại hàng đệm + cột Loại phòng) rồi cuộn tới hôm nay nếu đang chờ. */
  private bindGrid(): void { return this.gridViewModel.bindGrid(); }
  /**
   * Bỏ đo (đổi lưới / đóng hộp). Số đã ghi lên host CŨ về mặc định (W1 — #109): host MỚI (Tìm ra 0 dòng → Xoá lọc; lỗi tải → Thử lại) chưa có biến CSS ⇒ fitGrid phải ghi lại
   * `--rv-type-w` (giữ typePx cũ thì «type === typePx» bỏ qua ⇒ cột Loại phòng về 116 px, «Tổng» rời mép phải).
   */
  private unbindGrid(): void { return this.gridViewModel.unbindGrid(); }
  /**
   * Hàng đệm = chiều cao host − thanh cuộn ngang − (bảng − hàng đệm hiện tại); cột «Loại phòng» = typeColumnWidth(bề ngang khung, số đêm). Đặt qua biến CSS lên host
   * (--rv-filler-h · --rv-type-w — không qua lượt kiểm thay đổi). Chỉ ghi khi số đổi ⇒ không vòng lặp đo.
   */
  private fitGrid(): void { return this.gridViewModel.fitGrid(); }
  /**
   * Cuộn ngang để cột HÔM NAY lọt tầm nhìn ngay sau khối dính (todayScrollLeft — khối dính trái = 5 cột thuộc tính với «Loại phòng» đang rộng {@link typePx}; nhóm phải 4 cột tiền — #113).
   * #118: tính trên CỘT ĐANG VẼ ({@link shownCols}) ⇒ chế độ «hôm nay» (một cột) luôn về đầu lưới; chỉ chế độ «tất cả» mới thật sự cuộn tới hôm nay (DT-14).
   */
  private scrollToToday(): void { return this.gridViewModel.scrollToToday(); }
  // ───────────── Lưới phòng-đơn × đêm (2.4.2) ─────────────

  /**
   * Cột lưới sinh từ `nights` của trang: 5 cột thuộc tính (khối dính `[stickyStart]=5` của lõi) · mỗi đêm 110 px · nhóm dính PHẢI 4 cột tiền (`[stickyEnd]=4` — #113, dev CHỐT 2026-12-05)
   * «Tổng» 130 → «Tiền DV» 96 → «Đã TT» 96 → «Số dư Folio» 112 (#111 chuyển từ khối trái sang); tiêu đề ngắn + `headerTooltip` giải nghĩa (lõi).
   * V2-7 (UI-06-01-18): «Loại phòng» nhận PHẦN DƯ (biến --rv-type-w do màn đo, tối thiểu 116 px) ⇒ nhóm phải sát đêm cuối và vẫn sát mép phải.
   * V2-8: tiêu đề cột HÔM NAY tô bằng `headerClass` + chú thích `headerTooltip` của lõi (thay gắn lớp lên <th> sau khi vẽ — GAP-5 cũ). #121: nền trung tính, thêm cột «Nhận / Trả» sau «Khách».
   */
  private buildGridColumns(): void { return this.gridViewModel.buildGridColumns(); }
  /** Dựng lại các dòng lưới (mảng MỚI ⇒ bảng OnPush của lõi vẽ lại tông ô / dòng) + hàng tổng theo nháp. Gọi sau mọi đổi dữ liệu / chọn / nháp. */
  refreshGrid(): void { return this.gridViewModel.refreshGrid(); }
  /** #118: bề rộng cột đêm theo chế độ — «hôm nay» (một cột, nhãn dài «Hôm nay · T3 01/12») rộng hơn {@link GRID_NIGHT_WIDTH}; dùng cho cột + phần dư của «Loại phòng». */
  get nightWidth(): number { return this.gridViewModel.nightWidth; }
  /** #121c: bề rộng cột «Nhận / Trả» đang vẽ — đang Sửa giá thì ẩn cột (0). */
  get timesWidth(): number { return this.gridViewModel.timesWidth; }
  /** #118: chế độ lưới theo số đêm — `all` (đang thấy mọi đêm) và `canToggle` (có nút «Xem tất cả lược đồ giá» / «Chỉ xem hôm nay»; lưới ≤ 1 đêm không có). */
  get nightsToggle(): { all: boolean; canToggle: boolean } { return this.gridViewModel.nightsToggle; }
  /**
   * #118: «Xem tất cả lược đồ giá» ⇄ «Chỉ xem hôm nay». Đang Sửa giá ⇒ KHÓA (không thu gọn khi đang sửa dở; nút còn nằm trong hàng công cụ mà dải hướng dẫn đang thay chỗ). Dựng lại cột rồi đo
   * lại + cuộn: «tất cả» ⇒ tới hôm nay (DT-14), «hôm nay» ⇒ đầu lưới. Chỉ đổi cách NHÌN — không gọi API, không đổi dữ liệu / nháp.
   */
  toggleNights(): void { return this.gridViewModel.toggleNights(); }
  /** Vào / ra Sửa giá đổi bộ cột (cột «Nhận / Trả») ⇒ dựng lại cột (gồm cả dòng), đo lại bề rộng và bù chỗ cuộn ngang để các đêm đang xem đứng yên. */
  private applyGridMode(): void { return this.gridViewModel.applyGridMode(); }

  private readonly panel: ReservationRoomPanel = new ReservationRoomPanel(this as unknown as RoomPanelHost);

  // ───────────── Bảng điều khiển phòng đang chọn (reservation-room-panel.ts) — hàm mỏng cùng tên cho template ─────────────

  /** Đọc / ghi `planCache` qua lớp tách của màn (giữ tên cũ cho html). */
  private get planCache(): ReservationRoomPanel['planCache'] { return this.panel.planCache; }
  /** Đọc / ghi `planCache` qua lớp tách của màn (giữ tên cũ cho html). */
  private set planCache(value: ReservationRoomPanel['planCache']) { this.panel.planCache = value; }
  // ───────────── Bảng điều khiển phòng đang chọn (2.4.4) ─────────────

  /** Dòng phụ bảng điều khiển «loại · Tầng 2» — KHÔNG mã phòng-đơn nội bộ (dev chốt vòng 6); tên tầng đã có chữ «Tầng» thì không ghép thêm (floorLabel). */
  get panelSub(): string { return this.panel.panelSub; }
  /**
   * Thao tác của phòng-đơn đang chọn: MỘT nút chính THEO ĐIỀU KIỆN + nút phụ vừa MỘT hàng + menu ⋮ (vòng 7 — giữ mảng khi không đổi).
   * Check-in bị chặn vì lý do máy khách biết (checkInBlock) ⇒ hiện nhưng khoá, tooltip = lý do (CÙNG câu với dòng cảnh báo); «Khách mới» lên làm chính khi chưa có khách.
   */
  get roomPlan(): RoomActionPlan { return this.panel.roomPlan; }
  /** MỘT câu «chưa có khách» cho cả dòng cảnh báo khu Khách và tooltip nút Check-in khoá (câu máy chủ trước, không có thì câu màn). */
  noGuestText(room: ReservationRoomDTO): string { return this.panel.noGuestText(room); }
  /** Cảnh báo sức chứa có số thật «2 khách > sức chứa 1 (Standard đơn)» — sức chứa = `capacity` của GetRoomGuests (BE 2026-12-03); không có số ⇒ câu máy chủ. */
  get capacityText(): string { return this.panel.capacityText; }
  /** Thao tác hợp lệ theo trạng thái VÀ có quyền (thiếu quyền ⇒ ẩn) — MỘT chỗ ánh xạ sang hàm *Allowed. */
  roomOpAllowed(op: RoomOp, room: ReservationRoomDTO): boolean { return this.panel.roomOpAllowed(op, room); }
  /** Icon của thao tác phòng. */
  opIcon(op: RoomOp): string { return this.panel.opIcon(op); }
  /** Nhãn thao tác phòng (Hoàn tác theo loại). */
  opLabel(op: RoomOp, room: ReservationRoomDTO | null): string { return this.panel.opLabel(op, room); }
  /** Thao tác nguy hiểm (Huỷ / NoShow) ⇒ chữ đỏ trong menu. */
  opDanger(op: RoomOp): boolean { return this.panel.opDanger(op); }
  /** Nút thao tác phòng đang chờ nạp trước khi mở hộp (Xếp lại = cùng hộp Xếp phòng). */
  opBusy(op: RoomOp): boolean { return this.panel.opBusy(op); }
  /** #121: chữ sau tiêu đề «Lưu trú» — «n đêm» (thuê giờ «n giờ»). */
  get staySpanText(): string { return this.panel.staySpanText; }
  /** Số «Folio phòng» của bảng phải — CÙNG nguồn với {@link buildStayInfo} (lưới giá trước, phòng-đơn sau); nút «Mở Folio» đứng riêng cạnh số. */
  get panelFolioText(): string { return this.panel.panelFolioText; }
  /** #121: thẻ khung xương phần Khách — đúng số khách của phòng-đơn đang chọn (không vẽ khách của phòng cũ). */
  ghostsOf(room: ReservationRoomDTO): number[] { return this.panel.ghostsOf(room); }
  /**
   * #121 (thay V2-10): (1)(2) «Nhận» / «Trả» đủ năm, giờ thực in đậm + dòng phụ (stayTimeLines); (3) «4 người lớn · không ăn sáng»;
   * (4) «Folio phòng» = số dư Folio của phòng-đơn (tông theo balanceTone). Template tự vẽ trục Nhận → Trả + hai dòng + nút «Mở Folio» (theo quyền), số lấy ở {@link panelFolioText};
   * `value` / `click` của dòng Folio không còn được vẽ (dev CHỐT 2026-12-11).
   * Bỏ «Tiền phòng» (= cột Tổng cùng dòng của lưới — B-6).
   */
  private buildStayInfo(): CtInfoOption[] { return this.panel.buildStayInfo(); }

  /** Nhãn «Hôm nay: n việc» ở đầu hộp (reservation-today-work.ts, R-06-01-30). */
  readonly today: ReservationTodayWork = new ReservationTodayWork(this as unknown as TodayWorkHost);

  /** Dựng form rỗng (hộp chỉ xem + hành động) và gắn dịch vụ đơn đặt phòng cho hộp. */
  constructor(
    dialogRef: MatDialogRef<ReservationDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationDetailData,
    injector: Injector,
  ) {
    super(injector, ReservationService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Khởi tạo màn: tab + chip rồi nạp đơn. */
  ngOnInit(): void {
    this.buildTabs();
    this.buildRoomChips();
    this.reload('open');
  }

  /** Đóng hộp ⇒ huỷ mọi lượt nạp đang bay để không ghi đè màn đã đóng (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.subscriptions.forEach((s) => s.unsubscribe());
    this.priceSubs.unsubscribe();
    this.loadGate.dispose();
    this.gridGate.dispose();
    this.today.dispose();
    this.batchModelSub.unsubscribe();
    this.unbindGrid();
    this.guestsGate.dispose();
    this.guestsReloadGate.dispose();
    this.cancelOpening?.();
  }

  /** Ngữ cảnh đổi khi hộp mở (chốt 1 A-146): CHỈ tài khoản đổi + khách sạn khác lúc mở ⇒ GIỮ hộp ở chế độ chỉ xem (ẩn nút ghi, không nạp lại; nháp giá giữ trên màn, khoá Lưu). */
  protected override onContextChanged(change: ContextChange): void {
    if (dialogContextReaction(change, this.openedDepartment, this.roleContext.currentDepartment) !== 'lock') return;
    this.hotelChanged = true;
    this.subscriptions.forEach((s) => s.unsubscribe());
    this.subscriptions = [];
    this.refreshGrid();
    this.cdr.markForCheck();
  }

  /** Tiêu đề hộp dựng từ khoá dịch kèm mã bản ghi đang mở. */
  get titleText(): string {
    return this.translate.instant('reservation.detail.title', { ref: this.reservation?.bookingReference ?? '' });
  }

  /** Đơn chỉ xem khi không còn Booked / Checkin (R-06-01-12) hoặc khách sạn đã đổi; chưa nạp xong thì coi như chỉ xem. */
  get readOnly(): boolean { return this.hotelChanged || (this.reservation?.readOnly ?? true); }

  /** Định dạng số tiền VND nguyên có dấu phân cách hàng nghìn; trống thì hiện dấu gạch. */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }
  /** Nhãn trạng thái đã dịch của đơn / phòng-đơn. */
  statusText(status: number): string { return this.translate.instant(`reservation.statusName.${statusKey(status)}`); }
  /** Tông pill trạng thái (Đã đặt info · Đang ở success · Đã trả trung tính · Huỷ / NoShow error) — MỘT bảng `RESERVATION_STATUS_PILL` cho đầu hộp, lưới và cột Trạng thái của danh sách (2026-12-03). */
  statusTone(status: number): string { return statusToneClass(status); }
  /** Icon pill trạng thái (cùng bảng với danh sách); trạng thái lạ ⇒ «help». */
  statusIcon(status: number): string { return statusIconName(status) || 'help'; }
  /** Nhãn hình thức thuê đã dịch (ngày / giờ). */
  rentalText(value: number): string { return this.translate.instant(value === 1 ? 'reservation.rental.hour' : 'reservation.rental.day'); }

  /** Nút Xếp phòng hiện khi phòng-đơn Booked, đơn không chỉ đọc và người dùng có quyền AssignRoom. */
  assignAllowed(room: ReservationRoomDTO): boolean { return canAssign(room, this.readOnly) && this.hasRole(this.data.roleKey.AssignRoom); }
  /** Nút Check-in hiện khi phòng-đơn Booked, đơn không chỉ đọc và người dùng có quyền CheckIn. */
  checkInAllowed(room: ReservationRoomDTO): boolean { return canCheckIn(room, this.readOnly) && this.hasRole(this.data.roleKey.CheckIn); }

  // ───────────── Nạp dữ liệu ─────────────

  /**
   * Nạp lại đơn mới nhất theo Id (không còn ⇒ «Dữ liệu không tồn tại») CÙNG LÚC với trang lưới + đếm + VIP + tiền (mọi nguồn chỉ cần Id đơn — `loadAll`, không
   * waterfall) và vẽ MỘT lượt khi đủ (trước đây: đơn về ⇒ vẽ dải đầu với tiền «0», rồi lưới / đếm / tiền về lần lượt ⇒ màn nhảy nhiều nhịp). Ngày hệ thống / CF-10 nạp song song.
   * Nguồn phụ lỗi ⇒ khối đó báo riêng (lưới: Thử lại · tiền: «—»); đơn lỗi ⇒ cả hộp lỗi + Thử lại.
   * `cause` (mục 6 — #109): chưa có đơn ⇒ coi như MỞ hộp (tự cuộn tới hôm nay); sau thao tác ghi (`write`) / nút «Tải lại» ⇒ GIỮ vị trí cuộn đang xem.
   */
  reload(cause: GridLoadCause = 'reload'): void {
    if (this.hotelChanged) return;
    const scrollToday = autoScrollToday(this.reservation ? cause : 'open');
    this.subscriptions.forEach((s) => s.unsubscribe());
    this.subscriptions = [];
    if (!this.reservation) { this.loadState = 'loading'; this.loadGate.start(); }
    this.moneyLoading = !!this.reservation;
    const turn = this.roleContext.currentDepartment;
    const page = this.roomsPage;
    const params = this.roomsParams(page);
    this.roomsFailed = false;
    this.roomsLoading = true;
    if (this.grid) this.gridGate.start();   // #113 mục 12: nạp lại sau thao tác ghi / «Tải lại» ⇒ giữ lưới cũ (mờ khi chờ lâu)
    this.subscriptions.push(loadAll({
      detail: this.service.detail(this.data.id),
      rooms: this.service.rooms(params),
      grid: this.service.priceGrid(params),
      counts: this.service.roomCounts({ reservationId: this.data.id }),
      vip: this.service.highlightedGuests(this.data.id),
      money: this.service.moneySummary(this.data.id),
      today: this.service.todayWork(this.data.id),
    }, ['rooms', 'grid', 'counts', 'vip', 'money', 'today']).subscribe({
      next: (r) => {
        this.gridGate.stop();
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        this.loadGate.stop();
        const outcome = this.responseAdapter.mutation(r.detail as never);
        const dto = outcome.ok ? this.responseAdapter.payload<ReservationDetailDTO>(r.detail as never) : null;
        if (!dto) {
          this.roomsLoading = false;
          this.loadState = 'missing';
          this.errorMessage = outcome.message ?? '';
        } else {
          this.reservation = dto;
          this.marks = receiveMarks(dto.timeMarks);
          this.loadState = 'ready';
          if (r.vip !== null) this.vip = this.responseAdapter.payload<ReservationVipGuestDTO[]>(r.vip as never) ?? [];
          this.applyMoney(r.money);
          this.today.apply(r.today);
          if (r.counts !== null) { this.counts = this.responseAdapter.payload<ReservationRoomCountsDTO>(r.counts as never); this.buildRoomChips(); }
          this.buildInfo();
          if (!this.hotelChanged) this.applyRoomsPage(page, r.rooms, r.grid, scrollToday);
          this.buildTabs();
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadGate.stop(); this.gridGate.stop(); this.roomsLoading = false; this.moneyLoading = false; this.today.apply(null); this.loadState = 'error'; this.cdr.markForCheck(); },
    }));
    this.loadSystemDate(turn);
  }

  /** Đợt 3 / 4: đọc ngày hệ thống + CF-10 CHỈ khi người dùng có quyền hoàn tác / lô / nhập khách (lưới giá cũng trả ngày hệ thống). */
  private loadSystemDate(turn: unknown): void {
    const keys = this.data.roleKey ?? {};
    if (!['UndoCheckIn', 'UndoCheckOut', 'UndoCancel', 'BatchRun', 'ImportGuestsApply'].some((k) => this.hasRole(keys[k]))) return;
    this.subscriptions.push(this.service.formContext().subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const dto = this.responseAdapter.payload<ReservationFormContextDTO>(res);
        if (typeof dto?.systemDate === 'string') this.systemDate = dto.systemDate;
        if (dto?.maxRoomsPerReservation) this.maxRooms = dto.maxRoomsPerReservation;
        this.planCache = null;
        this.cdr.markForCheck();
      },
    }));
  }

  /** Tiền của đơn (B3) cho dải đầu — số ĐÃ LƯU (nháp sửa giá không đổi dải đầu). */
  private loadMoney(turn: unknown): void {
    this.subscriptions.push(this.service.moneySummary(this.data.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        this.applyMoney(res);
        this.cdr.markForCheck();
      },
      error: () => { this.moneyFailed = true; this.moneyLoading = false; this.cdr.markForCheck(); },
    }));
  }

  /** Đổ tiền của đơn (B3) — `null` (lỗi mạng) hoặc phản hồi không OK ⇒ «—». */
  private applyMoney(res: unknown): void {
    const ok = res !== null && this.responseAdapter.mutation(res as never).ok;
    this.moneySummary = ok ? this.responseAdapter.payload<ReservationMoneySummaryDTO>(res as never) : null;
    this.moneyFailed = !ok;
    this.moneyLoading = false;
  }

  /** ⟳ cuối dải (lỗi tải tiền — U22): chỉ nạp lại tiền của đơn. */
  retryMoney(): void {
    if (this.hotelChanged) return;
    this.moneyLoading = true;
    this.loadMoney(this.roleContext.currentDepartment);
  }

  /** Số trang lưới phòng-đơn. */
  get roomsPages(): number { return pageCount(this.roomsTotal, this.roomsPageSize); }

  /** Chuyển trang lưới (máy chủ phân trang); khoá khi đang sửa giá (nháp chỉ trong trang đang xem) hoặc khách sạn đã đổi. */
  goRooms(page: number): void {
    if (this.hotelChanged || this.editing || page < 1 || page > this.roomsPages || page === this.roomsPage) return;
    this.loadRooms(this.roleContext.currentDepartment, page, 'page');
  }

  /** Đổi cỡ trang (20 / 50 / 100) ⇒ về trang 1. */
  setPageSize(size: unknown): void {
    const n = Number(size);
    if (this.hotelChanged || this.editing || !DETAIL_PAGE_SIZES.includes(n as 20 | 50 | 100) || n === this.roomsPageSize) return;
    this.roomsPageSize = n;
    this.loadRooms(this.roleContext.currentDepartment, 1, 'page');
  }

  /** Bấm chip trạng thái = lọc ở máy chủ (R-06-01-13). */
  selectRoomChip(chip: StatusChip): void {
    const key = chip.key as RoomChipKey;
    if (this.hotelChanged || this.editing || key === this.roomFilter) return;
    this.roomFilter = key;
    this.buildRoomChips();
    this.loadRooms(this.roleContext.currentDepartment, 1, 'filter');
  }

  /**
   * #114 mục 7 (dev CHỐT 2026-12-05 — thay ô tìm chung #113): hàng lọc TRONG CỘT của g-simple-table lõi phát `(findChange)` (ô chữ Enter / ngừng gõ 400 ms, ô chọn chọn xong) ⇒ màn quyết
   * bằng gridFindStep (cùng luật máy chủ): 1 ký tự ⇒ coi như không lọc (không gọi API, không đỏ) · ô chữ KHÔNG gõ được quá 100 ký tự (`findText({ maxLength })` của lõi, 2026-12-06) — nhánh `tooLong` chỉ còn là chốt dự phòng · bộ lọc hiệu lực đổi ⇒ nạp lại TRANG 1 (chip giữ nguyên;
   * gridGate giữ lưới cũ). Đang Sửa giá / khách sạn đã đổi ⇒ trả ô lọc về bộ lọc đang áp, không nạp.
   */
  onFind(value: SimpleTableFindValue): void {
    if (this.hotelChanged || this.editing) { this.gridFind = tableFindValue(this.appliedFind); return; }
    const step = gridFindStep(value, this.appliedFind);
    if (step.kind !== 'search') return;
    this.appliedFind = step.find;
    this.loadRooms(this.roleContext.currentDepartment, 1, 'filter');
  }

  /**
   * #114b (dev CHỐT 2026-12-06): ô «Tìm tên khách» của HÀNG CÔNG CỤ (g-list-toolbar: Enter / ✕ / ngừng gõ 400 ms; ô lõi chặn gõ quá 100) ⇒ guestSearchStep (luật máy chủ): 1 ký tự chờ —
   * không gọi API · xoá ⇒ bỏ lọc tên · đổi ⇒ nạp lại TRANG 1 (ô lọc cột + chip GIỮ; gridGate giữ lưới cũ). Đang Sửa giá / khách sạn đổi ⇒ trả chữ về tên đang áp, không nạp.
   */
  onGuestSearch(value: string): void {
    if (this.hotelChanged || this.editing) { this.guestSearch = this.appliedFind.guestName ?? ''; return; }
    this.guestSearch = value;
    const step = guestSearchStep(value, this.appliedFind);
    if (step.kind !== 'search') return;
    this.appliedFind = step.find;
    this.loadRooms(this.roleContext.currentDepartment, 1, 'filter');
  }

  /** Xoá bộ lọc (chip + mọi ô lọc cột + ô tìm tên khách) ⇒ về Tất cả, trang 1. */
  clearFilter(): void {
    if (this.hotelChanged || this.editing) return;
    this.roomFilter = 'all';
    this.appliedFind = NO_GRID_FIND;
    this.gridFind = {};
    this.guestSearch = '';
    this.buildRoomChips();
    this.loadRooms(this.roleContext.currentDepartment, 1, 'filter');
  }

  /** #114: đang lọc trong cột (bảng vẫn vẽ khi 0 dòng để người dùng sửa ô lọc — không thay bằng g-empty-state). */
  get gridFindOn(): boolean { return gridFindActive(this.appliedFind); }

  /** Bộ lọc đang bật (chip khác Tất cả hoặc có ô lọc cột). */
  get filtered(): boolean { return this.roomFilter !== 'all' || gridFindActive(this.appliedFind); }

  /** Tham số của MỘT trang lưới (SearchRooms và GetPriceGrid CÙNG tham số — R-06-01-13); #114: + roomCode / guestName / roomTypeId của hàng lọc cột; #116: CÙNG `roomListFilter` với Xuất Excel. */
  private roomsParams(page: number): Record<string, unknown> {
    return { reservationId: this.data.id, pageIndex: page, pageSize: this.roomsPageSize, ...roomListFilter(this.roomFilter, this.appliedFind) };
  }

  /**
   * Nạp MỘT trang: SearchRooms (dòng phòng-đơn cho bảng điều khiển / lô) + GetPriceGrid (giá theo đêm, B1) SONG SONG cùng tham số; dừng khi hộp đóng hoặc khách sạn đổi
   * (#110 C4: bỏ nhánh `withCounts` — mọi lời gọi truyền false; số đếm của CẢ đơn nạp ở `reload`);
   * lỗi mạng ⇒ Thử lại (không hiện như «chưa có phòng»). Trang có dòng mà chưa chọn ⇒ chọn sẵn dòng đầu. `cause` quyết tự cuộn tới hôm nay (mục 6 — #109: chỉ đổi trang / đổi lọc).
   */
  private loadRooms(turn: unknown, page: number, cause: GridLoadCause): void {
    const params = this.roomsParams(page);
    this.roomsFailed = false;
    this.roomsLoading = true;
    this.gridGate.start();   // #113 mục 12: GIỮ lưới cũ — mờ nhẹ + dấu chờ nhỏ khi chờ quá 250 ms (gridView)
    this.subscriptions.push(loadAll({ rooms: this.service.rooms(params), grid: this.service.priceGrid(params) }, ['rooms', 'grid']).subscribe((r) => {
      this.gridGate.stop();
      if (this.hotelChanged || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
      this.applyRoomsPage(page, r.rooms, r.grid, autoScrollToday(cause));
      this.cdr.markForCheck();
    }));
  }

  /**
   * #113 mục 12: trạng thái nạp lại của lưới (reloadView — CÙNG hàm của #110 B2–B4): đã có lưới + đang nạp quá 250 ms ⇒ `dim` (lớp lõi `is-loading`: mờ nhẹ, không bấm được) +
   * `mark` (dấu chờ nhỏ ở hàng công cụ); lượt đầu chưa có lưới ⇒ khung xương sẵn có (loadGate).
   */
  get gridView(): ReloadView { return reloadView(this.gridGate.pending, this.gridGate.shown, !!this.grid); }

  /**
   * Áp MỘT trang đã về (`null` = lỗi mạng): dòng + lưới giá + tổng; giữ dòng đang chọn nếu còn, không thì chọn dòng đầu. Thiếu một trong hai ⇒ Thử lại.
   * `scrollToday` (mục 6 — #109): true (mở hộp / đổi trang / đổi lọc) ⇒ đo lại rồi cuộn tới hôm nay; false (nạp lại sau thao tác ghi / «Tải lại») ⇒ chỉ đo lại, GIỮ vị trí cuộn.
   */
  private applyRoomsPage(page: number, roomsRes: unknown, gridRes: unknown, scrollToday: boolean): void {
    this.roomsLoading = false;
    const fresh = roomsRes !== null && this.responseAdapter.mutation(roomsRes as never).ok ? (this.responseAdapter.paged<ReservationRoomDTO>(roomsRes as never).rows ?? []) : null;
    const freshGrid = gridRes !== null && this.responseAdapter.mutation(gridRes as never).ok ? this.responseAdapter.payload<ReservationPriceGridDTO>(gridRes as never) : null;
    if (fresh === null || freshGrid === null) { this.roomsFailed = true; return; }
    this.rooms = fresh;
    this.roomsPage = page;
    this.knownRooms = rememberRooms(this.knownRooms, this.rooms);
    this.historyRoomOptions = [...this.knownRooms.values()].map((r) => ({ id: r.id, name: this.roomLabelOf(r) }));
    this.roomTypeItems = roomTypeFindItems(roomTypeFindSource(this.counts?.roomTypes, this.knownRooms.values()), this.roomTypeItems, () => '—');   // #114; dev 2026-12-24 (S1): loại không tên ⇒ «—», không «Loại phòng #id»b: MỌI loại của đơn (GetRoomCounts) · cùng mảng khi không đổi
    this.grid = freshGrid;
    this.roomsTotal = freshGrid.total ?? this.rooms.length;
    if (freshGrid.systemDate) this.systemDate = freshGrid.systemDate;
    if (this.editing) this.resyncEdit();
    this.buildGridColumns();
    if (scrollToday) {
      this.scrollPending = true;
      if (this.gridFrame) setTimeout(() => { this.fitGrid(); this.scrollToToday(); }, 0);   // khung đã có (đổi trang / lọc): đo lại cột Loại phòng theo số đêm mới rồi cuộn tới hôm nay
    } else if (this.gridFrame) setTimeout(() => this.fitGrid(), 0);   // nạp lại sau thao tác ghi: chỉ đo lại, giữ vị trí cuộn
    const keep = this.selected ? (this.rooms.find((r) => r.id === this.selected!.id) ?? this.knownRooms.get(this.selected.id) ?? null) : null;
    this.select(keep ?? this.rooms[0] ?? null);
    this.buildTabs();
  }

  /** Chọn một phòng-đơn ⇒ bảng điều khiển nạp khách + tóm tắt đổi phòng của phòng-đơn đó. Đang sửa giá ⇒ không đổi dòng chọn (bấm ô là chọn ô). */
  select(room: ReservationRoomDTO | null): void {
    const same = !!room && this.selected?.id === room.id && this.guests?.reservationRoomId === room.id;
    this.selected = room;
    this.planCache = null;
    this.refreshGrid();
    if (!room) { this.guests = null; this.moves = null; this.guestsFailed = false; this.guestsStale = false; this.guestsReloadGate.stop(); this.cdr.markForCheck(); return; }
    if (same && !this.guestsStale) { this.cdr.markForCheck(); return; }
    if (same) {   // sau lệnh ghi (`changed` / bật «không giấy tờ»): danh sách khách của CHÍNH phòng này đã cũ ⇒ GIỮ nó (mờ nhẹ), nạp lại trong nền — khung xương chỉ ở lượt đầu của phòng (Nạp mượt #110)
      this.reloadGuests(room);
      this.loadMoves(room);
      return;
    }
    this.guestsFailed = false;
    this.guestsStale = false;
    this.guestsReloadGate.stop();   // đổi sang phòng khác: lượt nạp lại của phòng cũ (nếu có) bị bỏ ⇒ không để cổng mờ chạy mãi
    this.guests = null;
    this.moves = null;
    this.guestsGate.start();
    this.fetchFirstGuests(room);
    this.loadMoves(room);
  }

  /**
   * Lượt đầu nạp khách của phòng-đơn (chưa có danh sách của phòng này): khung xương qua `guestsGate` (bật ở nơi gọi). Lỗi (`error:`, phản hồi không ok, không có dữ liệu) ⇒ bỏ khung xương và
   * hiện khối lỗi gọn + «Thử lại» (`guestsFailed` — khối lỗi sẵn có của lõi, không tự viết luồng lỗi). Kết quả của phòng đã bị bỏ chọn / hộp đã đóng ⇒ bỏ.
   */
  private fetchFirstGuests(room: ReservationRoomDTO): void {
    const turn = this.roleContext.currentDepartment;
    this.subscriptions.push(this.service.roomGuests(room.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || this.selected?.id !== room.id) return;
        this.guestsGate.stop();
        const list = this.guestsOf(res);
        if (list) this.guests = list; else this.guestsFailed = true;
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || this.selected?.id !== room.id) return;
        this.guestsGate.stop();
        this.guestsFailed = true;
        this.cdr.markForCheck();
      },
    }));
  }

  /**
   * Nạp LẠI khách của phòng đang chọn khi đã có danh sách (sau lệnh ghi / «Thử lại» của dải báo): GIỮ danh sách cũ, mờ nhẹ khi chờ quá 250 ms qua cổng RIÊNG `guestsReloadGate` (`guestsView`);
   * lỗi ⇒ GIỮ danh sách + dải báo kèm «Thử lại» — không xoá thẻ khách vì một lần nạp lại lỗi. Kết quả của phòng đã bị bỏ chọn / hộp đã đóng ⇒ bỏ (cổng đã tắt ở `select`).
   */
  private reloadGuests(room: ReservationRoomDTO): void {
    this.guestsFailed = false;
    this.guestsStale = false;
    this.guestsReloadGate.start();
    const turn = this.roleContext.currentDepartment;
    this.subscriptions.push(this.service.roomGuests(room.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || this.selected?.id !== room.id) return;
        this.guestsReloadGate.stop();
        const list = this.guestsOf(res);
        if (list) this.guests = list; else this.guestsFailed = true;
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || this.selected?.id !== room.id) return;
        this.guestsReloadGate.stop();
        this.guestsFailed = true;
        this.cdr.markForCheck();
      },
    }));
  }

  /** «Thử lại» của khối lỗi / dải báo khách: nạp lại ĐÚNG phòng đang chọn — đã có danh sách ⇒ giữ (nạp lại), chưa có ⇒ khung xương lượt đầu. */
  retryGuests(): void {
    const room = this.selected;
    if (!room) return;
    if (this.guests?.reservationRoomId === room.id) { this.reloadGuests(room); this.cdr.markForCheck(); return; }
    this.guestsFailed = false;
    this.guestsGate.start();
    this.fetchFirstGuests(room);
    this.cdr.markForCheck();
  }

  /** Danh sách khách trong phản hồi GetRoomGuests; phản hồi không ok / không có dữ liệu ⇒ null (lỗi nạp). */
  private guestsOf(res: unknown): ReservationRoomGuestsDTO | null {
    if (!this.responseAdapter.mutation(res as never).ok) return null;
    return this.responseAdapter.payload<ReservationRoomGuestsDTO>(res as never) ?? null;
  }

  /** Cách vẽ thẻ khách khi nạp lại (reloadView — CÙNG hàm của #110): có danh sách + đang nạp lại quá 250 ms ⇒ `dim` (lớp lõi `is-loading`); không bao giờ khung xương khi nạp lại. */
  get guestsView(): ReloadView { return reloadView(this.guestsReloadGate.pending, this.guestsReloadGate.shown, this.guests !== null); }

  /** Tóm tắt đổi phòng của phòng-đơn đang chọn (F-06-06 M4 — chi tiết ở tab Lịch sử); lỗi tải ⇒ Thử lại. */
  loadMoves(room: ReservationRoomDTO | null): void {
    if (!room) return;
    this.moves = null;
    this.movesFailed = false;
    const turn = this.roleContext.currentDepartment;
    this.subscriptions.push(this.service.roomMoves(room.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || this.selected?.id !== room.id) return;
        const outcome = this.responseAdapter.mutation(res);
        this.moves = outcome.ok ? this.responseAdapter.payload<ReservationRoomMoveDTO[]>(res) ?? [] : [];
        this.movesFailed = !outcome.ok;
        this.cdr.markForCheck();
      },
      error: () => { this.moves = []; this.movesFailed = true; this.cdr.markForCheck(); },
    }));
  }

  /** Lần đổi phòng gần nhất (máy chủ sắp tăng dần). */
  get lastMove(): ReservationRoomMoveDTO | null { return this.moves?.length ? this.moves[this.moves.length - 1] : null; }

  /** «xem Lịch sử» ở bảng điều khiển ⇒ tab Lịch sử lọc sẵn phòng-đơn đang chọn. */
  openRoomHistory(): void {
    if (!this.selected) return;
    this.historyRoomId = this.selected.id;
    this.tabIndex = 3;
  }

  // ───────────── Tab · chip · đầu hộp ─────────────

  /** Bốn tab (UI-06-01-11 dev chốt): Phòng & giá · Thanh toán · Thông tin đơn · Lịch sử; badge = tổng phòng-đơn. */
  private buildTabs(): void {
    const t = (k: string) => this.translate.instant(k);
    const total = this.counts?.total ?? this.roomsTotal;
    this.tabs = [
      { id: 'rooms', label: total ? this.translate.instant('reservation.tab.roomsCount', { n: total }) : t('reservation.tab.rooms'), icon: 'bed', ariaLabel: this.translate.instant('reservation.tab.roomsAria', { n: total }) },
      { id: 'transactions', label: t('reservation.tab.transactions'), icon: 'receipt_long' },
      { id: 'info', label: t('reservation.tab.info'), icon: 'description' },
      { id: 'history', label: t('reservation.tab.history'), icon: 'history' },
    ];
  }

  /** Chip lọc phòng có số (GetRoomCounts); Huỷ / Khách không đến: số RIÊNG `cancel` / `noShow` của GetRoomCounts (BE 2026-12-03 — bỏ hai lượt SearchRooms cỡ trang 1 của vòng 7). */
  private buildRoomChips(): void {
    this.roomChips = ROOM_CHIP_KEYS.map((key, i) => ({ key, id: i === 0 ? null : i, name: this.translate.instant(`reservation.chip.${key}`), count: roomChipCount(key, this.counts) }));
    this.shownRoomChips = visibleChips(this.roomChips, this.isRoomChipActive);
  }

  /** Hàng công cụ lưới (V2-5 / V2-6): đơn ≤ 1 phòng-đơn ⇒ không chip; không còn nút nào ⇒ không vẽ hàng (#114: không còn ô tìm chung — lọc trong cột). */
  get roomToolbar(): { chips: boolean; search: boolean; row: boolean } {
    return roomToolbarPlan(this.counts?.total ?? this.roomsTotal, this.filtered, this.priceEditVisible || this.nightsToggle.canToggle);
  }

  /** Nút đầu hộp (g-dialog-header [actions], lọc quyền bằng `show` — mỗi nút một quyền riêng): Folio · Thêm phòng · Sửa đơn (primary, cuối cụm) + menu ⋮. Mảng giữ nguyên khi không đổi (không dựng mới mỗi vòng kiểm). */
  get headerActions(): DialogHeaderAction[] {
    const flags = [this.folioAllowed, this.addRoomAllowed, this.editAllowed, this.partnerAllowed, this.addRoomsAllowed, this.autoAssignAllowed, this.importAllowed,
      this.exportDisabled, this.hasRole(this.data.roleKey.Export), this.hotelChanged, this.editing, this.complaintShown, this.invoiceShown];
    const key = flags.map((f) => (f ? 1 : 0)).join('') + (this.opening ?? '');
    if (this.headerCache?.key === key) return this.headerCache.actions;
    const t = (k: string) => this.translate.instant(k);
    const actions: DialogHeaderAction[] = [
      { icon: 'receipt_long', label: t('reservation.header.folio'), out: true, show: this.folioAllowed, click: () => this.openFolio() },
      // A-238 (K4-5): đơn đã trả phòng ⇒ lập hoá đơn ngay tại đây, đã lọc sẵn đơn này
      { icon: 'request_quote', label: t('pmsLink.invoice'), out: true, show: this.invoiceShown, click: () => this.createInvoice() },
      { icon: 'add', label: t('reservation.act.addRoom'), out: true, show: this.addRoomAllowed, disabled: this.editing, loading: this.opening === 'addRoom', click: () => this.openRoom('add') },
      { icon: 'edit_note', label: t('reservation.act.edit'), out: true, primary: true, show: this.editAllowed, disabled: this.editing, loading: this.opening === 'edit', click: () => this.openEdit() },
      // dev 2026-12-04 (decisions #100): bỏ «Đổi nhóm» riêng — «Đổi đối tác» mở hộp GỘP (Nhóm đối tác → Đối tác; đổi nhóm cần thêm ChangePriceGroup)
      { icon: 'add_comment', out: false, label: t('pmsLink.complaint'), show: this.complaintShown, disabled: this.editing, click: () => this.logComplaint() },
      { icon: 'handshake', out: false, label: t('reservation.header.partner'), show: this.partnerAllowed, disabled: this.editing, click: () => this.openSensitive('partner') },
      { icon: 'library_add', out: false, label: t('reservation.header.addRooms'), show: this.addRoomsAllowed, disabled: this.editing, click: () => this.openAddRooms() },
      { icon: 'auto_awesome', out: false, label: t('reservation.header.autoAssign'), show: this.autoAssignAllowed, disabled: this.editing, click: () => this.openAutoAssign() },
      { icon: 'group_add', out: false, label: t('reservation.header.importGuests'), show: this.importAllowed, disabled: this.editing, click: () => this.openImport() },
      { icon: 'download', out: false, label: t('reservation.export.button'), show: this.hasRole(this.data.roleKey.Export) && !this.hotelChanged, disabled: this.exportDisabled, readSafe: true, click: () => this.exportRooms() },
      { icon: 'refresh', out: false, label: t('reservation.header.reload'), show: !this.hotelChanged, disabled: this.editing, readSafe: true, click: () => this.reload() },
    ];
    this.headerCache = { key, actions };
    return actions;
  }

  /** «Ghi khiếu nại»: đơn đang ở hoặc đã trả phòng + quyền Complaint/Create. */
  get complaintShown(): boolean {
    const status = this.reservation?.status;
    return !this.hotelChanged && (status === RESERVATION_STATUS.Checkin || status === RESERVATION_STATUS.Checkout) && canCreateComplaint(this.links);
  }
  /** «Thêm hoá đơn»: đơn đã trả phòng + quyền lập hoá đơn. */
  get invoiceShown(): boolean { return !this.hotelChanged && this.reservation?.status === RESERVATION_STATUS.Checkout && canCreateInvoice(this.links); }

  /** Nút «Check-in toàn đơn»: đủ quyền lô (Xem trước + Chạy + Check-in), đơn không chỉ đọc, còn phòng-đơn Booked (dev CHỐT 2026-12-11). */
  get checkInAllShown(): boolean { return batchOpAllowed(BATCH_OP.CheckIn, this.readOnly, (a) => this.can(a)) && (this.counts?.booked ?? 0) > 0; }
  /** Nút «Check-out toàn đơn»: đủ quyền lô, đơn không chỉ đọc, còn phòng-đơn In-house. */
  get checkOutAllShown(): boolean { return batchOpAllowed(BATCH_OP.CheckOut, this.readOnly, (a) => this.can(a)) && (this.counts?.checkin ?? 0) > 0; }

  /** Số mục ĐANG HIỆN của menu ⋮ đầu hộp (0 ⇒ không vẽ nút ⋮). */
  get headerMenuCount(): number { return this.headerActions.filter((a) => a.out === false && a.show !== false).length; }

  /** «Chỉ xem» / «Khách sạn đã đổi — chỉ xem» ở cạnh tiêu đề. */
  get readOnlyBadge(): 'hotel' | 'status' | null { return this.hotelChanged ? 'hotel' : this.reservation?.readOnly ? 'status' : null; }

  /** Câu badge VIP «★ n khách VIP» + chú thích liệt kê họ tên · hạng (R-06-01-18). */
  get vipTip(): string { return this.vip.map((v) => `${v.fullName ?? ''}${v.guestClassName ? ' (' + v.guestClassName + ')' : ''}`).join(' · '); }

  // ───────────── Dải đầu đơn (2.2) ─────────────

  /** Badge «Ngày HT: T3 01/12/2026» ở đầu hộp — cách hiện DÙNG CHUNG với hộp Tạo đơn (`systemDayText`, dev chốt 2026-12-04). */
  get systemDayBadge(): string | null { return systemDayText(this.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }

  /** Hàm chữ cho ô dải đầu (#111 — hàm thuần ở reservation.detail.util): dịch · dấu giờ «dd/MM/yyyy HH:mm» · giờ «HH:mm» · thứ ngắn «T3». */
  private readonly bandText: BandText = {
    t: (key, params) => this.translate.instant(key, params),
    stamp: (value) => (value ? formatDateTime(value, 'dd/MM/yyyy HH:mm') || null : null),
    time: (value) => formatDateTime(value, 'HH:mm') ?? '',
    dow: (index) => this.translate.instant(`reservation.grid.dow.${index}`),
  };

  /** Ô 1 «Trạng thái» — dòng phụ «Lập dd/MM/yyyy HH:mm» (CreatedDate; #111 ô 1). */
  get createdSub(): string { return this.reservation ? createdBandSub(this.reservation.createdDate, this.bandText) : ''; }

  /**
   * Ô 4 «Lưu trú» (#111 ô 4): chính «01/12 → 05/12/2026» (thuê GIỜ «01/12 14:00 → 17:00»), phụ «4 đêm · 4 phòng · 16 khách»; thứ trong tuần + NL / TE / EB ở tooltip.
   * Arrival / Departure của GetById (BE đã điền, vòng 4); số phòng / khách từ GetRoomCounts (chưa có ⇒ chỉ «n đêm»).
   */
  get stayCell(): StayBand { return stayBand(this.reservation ?? {}, this.counts, this.bandText); }

  /** Khối «Lưu trú» — «thứ nhận → thứ trả» («T3 → T5»); thiếu ngày ⇒ rỗng. */
  get stayDow(): string {
    const days = [dayKey(this.reservation?.arrival), dayKey(this.reservation?.departure)];
    if (!days[0] || !days[1]) return '';
    return days.map((day) => this.bandText.dow(new Date(+day!.slice(0, 4), +day!.slice(5, 7) - 1, +day!.slice(8, 10)).getDay())).join(' → ');
  }

  /** Ô 2 «Đối tác» — dòng phụ CHỈ nhóm đối tác (#111 ô 2 — bỏ «nguồn …»); nhóm trùng tên đối tác ⇒ không dòng phụ. */
  get partnerSub(): string { return this.reservation ? partnerBandSub(this.reservation.partnerName, this.reservation.partnerGroupName) : ''; }

  /** Dòng 2 ô Người đặt (W2 — #109): CHỈ số điện thoại (V2-1; email ở tab Thông tin đơn); đã ẩn danh ⇒ rỗng (không lộ SĐT). */
  get ordererSub(): string { return this.reservation ? ordererBandSub(this.reservation.ordererPhone, this.reservation.ordererAnonymized) : ''; }

  /** mat-paginator của g-table-footer: đổi cỡ trang ⇒ về trang 1; đổi trang ⇒ nạp trang (máy chủ phân trang; khoá khi đang sửa giá / khách sạn đổi). */
  onRoomsPage(event: PageEvent): void {
    if (event.pageSize !== this.roomsPageSize) { this.setPageSize(event.pageSize); return; }
    this.goRooms(event.pageIndex + 1);
  }

  /**
   * Lưới (V2-8): `#rvGrid` đặt THẲNG lên `<g-simple-table>`; khung cuộn = `.g-simple-table__scroll` của lõi (khối dính / tiêu đề / hàng tổng / bóng mép do lõi đo và vẽ).
   * Màn chỉ còn: cuộn tới HÔM NAY khi mở / đổi trang (DT-14), hàng đệm cao = phần trống của khung (DT-10), bề rộng cột «Loại phòng» nhận phần dư (V2-7 — lõi chưa có
   * `SimpleTableColumn.fill`, phiếu P-4) và thanh cuộn mảnh (`scrollbar-width` KHÔNG di truyền ⇒ đặt lên khung — DT-23).
   */
  @ViewChild('rvGrid', { read: ElementRef }) set rvGrid(ref: ElementRef<HTMLElement> | undefined) {
    const host = ref?.nativeElement ?? null;
    if (host === this.gridHost) return;
    this.unbindGrid();
    this.gridHost = host;
    if (host) { this.scrollPending = true; setTimeout(() => this.bindGrid(), 0); }
  }

  /** Chữ pill trạng thái ĐƠN ở dải đầu — CÙNG nhãn ngắn với cột Trạng thái của danh sách (RESERVATION_STATUS_PILL.textKey); trạng thái lạ ⇒ nhãn dài. */
  get statusPillText(): string {
    const pill = RESERVATION_STATUS_PILL[this.reservation?.status ?? -1];
    return pill ? this.translate.instant(pill.textKey) : this.statusText(this.reservation?.status ?? -1);
  }

  /**
   * Đếm phòng-đơn theo trạng thái từ GetRoomCounts — «1 đang ở · 3 đã đặt», bỏ số 0; CHỈ khi có ≥ 2 trạng thái (một trạng thái ⇒ pill đã nói); chưa có số đếm ⇒ rỗng.
   * #111 ô 1: dòng phụ ô Trạng thái nay là «Lập …» ⇒ câu đếm chuyển vào TOOLTIP của pill (chip lọc của lưới vẫn có số từng trạng thái) [AI-PROPOSED].
   */
  get statusCountText(): string {
    const parts = roomStatusCounts(this.counts);
    return statusLineShown(parts) ? parts.map((x) => this.translate.instant(`reservation.band.statusCount.${x.key}`, { n: x.n })).join(' · ') : '';
  }

  /** Số dư của đơn ở dải đầu (số luôn dương, nhãn nói chiều: {@link balanceLabelKey}) — CÙNG hàm với cột «Tổng» của danh sách (= số dư Folio theo Transaction, decisions #94.6); màu theo quy ước số dư chung (A-237), chưa phát sinh / chưa tải ⇒ mờ. */
  get balanceShown() {
    const m = this.moneySummary;
    const value = this.moneyFailed ? null : m?.balance ?? 0;
    return { ...totalView(value, nothingPosted(m?.balance, m?.paidNet)), text: this.money(value === null ? null : Math.abs(value)) };
  }
  /** Nhãn của ô số dư: khách trả dư ⇒ «Khách thừa», còn lại «Còn nợ» (dev 2026-12-31 — một số dư, một cách gọi ở mọi màn). */
  get balanceLabelKey(): string { return !this.moneyFailed && (this.moneySummary?.balance ?? 0) < 0 ? 'reservation.band.balance.creditLabel' : 'reservation.band.balance.label'; }
  /** Lớp tông của Số dư Folio (theo {@link balanceShown}). */
  get balanceClass(): string { return this.balanceShown.cls; }

  /**
   * Dòng phụ của hai ô tiền (V2-4 — CHỈ khi có nghĩa, moneySubLines): Đã thu «gồm cọc y» khi y &gt; 0 · Số dư Folio «Dự kiến còn thu x»
   * khi còn đêm CHƯA ghi Folio (UI-06-01-16 dev chốt CÓ) hoặc câu tình trạng. Lỗi tải tiền ⇒ không dòng phụ (giá trị «—» + ⟳ cuối dải).
   */
  get moneySubs(): { paid: string; balance: string; expected: boolean } {
    if (this.moneyFailed) return { paid: '', balance: '', expected: false };
    const m = moneySubLines(this.moneySummary);
    const b = m.balance;
    return {
      paid: m.deposit !== null ? this.translate.instant('reservation.band.paidSub', { v: this.money(m.deposit) }) : '',
      balance: !b ? '' : b.key === 'expected' ? this.translate.instant('reservation.band.balance.expected', { v: this.money(b.v) }) : this.translate.instant(`reservation.band.balance.${b.key}`),
      expected: b?.key === 'expected',   // #121: chỉ dòng «Dự kiến còn thu» in đậm
    };
  }

  /**
   * Ô 6 «Tổng tiền dịch vụ» (#111 ô 6 — dev: «tổng tiền giao dịch»): Σ phí đã ghi Folio, gồm tiền phòng ({@link serviceTotal} — CÙNG số cột danh sách `ServiceAmount`,
   * decisions #94.6), giữ dấu «−» như danh sách. Lỗi tải tiền ⇒ null (ô «—» + STAT-NA).
   */
  get serviceText(): string | null {
    if (this.moneyFailed) return null;
    return signedMoneyText(serviceTotal(this.moneySummary) ?? 0);   // «0» rồi điền (như hai ô tiền còn lại — U22 / L6)
  }

  /** Bấm dòng (chế độ xem) ⇒ chọn phòng-đơn; đang sửa giá thì bấm ô / tên phòng đã xử lý riêng. */
  onRowClick(row: PriceRowView): void {
    if (this.editing || row.filler || this.roomsLoading) return;   // #113 mục 12: lưới cũ đang chờ thay ⇒ không chọn
    const room = row.room ?? this.knownRooms.get(row.id) ?? null;
    if (room && room.id !== this.selected?.id) this.select(room);
  }

  /** Mục «Lưu trú» của bảng điều khiển (`ct-info layout="inline"` — V2-10) — dựng ở refreshGrid (mảng giữ nguyên giữa các vòng kiểm). */
  stayInfo: CtInfoOption[] = [];

  // ───────────── ĐỢT 2 (A-113): nút theo trạng thái + quyền RIÊNG từng thao tác (thiếu quyền ⇒ ẩn — UI-06-04-2) ─────────────

  /** Sửa thông tin đơn (Edit). */
  get editAllowed(): boolean { return canEditReservation(this.readOnly) && this.hasRole(this.data.roleKey.Edit); }
  /** Thêm phòng (AddRoom). */
  get addRoomAllowed(): boolean { return canEditReservation(this.readOnly) && this.hasRole(this.data.roleKey.AddRoom); }
  /** Đổi đối tác (ChangePartner). */
  get partnerAllowed(): boolean { return canEditReservation(this.readOnly) && this.hasRole(this.data.roleKey.ChangePartner); }
  /** Cập nhật phòng-đơn Booked / Checkin (EditRoom). */
  editRoomAllowed(room: ReservationRoomDTO): boolean { return canEditRoom(room, this.readOnly) && this.hasRole(this.data.roleKey.EditRoom); }
  /** Đổi loại phòng của phòng-đơn Booked (ChangeRoomType). */
  roomTypeAllowed(room: ReservationRoomDTO): boolean { return canChangeRoomType(room, this.readOnly) && this.hasRole(this.data.roleKey.ChangeRoomType); }
  /** Đổi phòng của phòng-đơn Checkin (ChangeRoom). */
  moveAllowed(room: ReservationRoomDTO): boolean { return canChangeRoom(room, this.readOnly) && this.hasRole(this.data.roleKey.ChangeRoom); }
  /** Check-out phòng-đơn Checkin (CheckOut). */
  checkOutAllowed(room: ReservationRoomDTO): boolean { return canCheckOut(room, this.readOnly) && this.hasRole(this.data.roleKey.CheckOut); }
  /** Huỷ phòng-đơn Booked (Cancel). */
  cancelAllowed(room: ReservationRoomDTO): boolean { return canCloseRoom(room, this.readOnly) && this.hasRole(this.data.roleKey.Cancel); }
  /** Khách không đến của phòng-đơn Booked (NoShow; chưa tới ngày nhận do máy chủ chặn — UI-06-08-6). */
  noShowAllowed(room: ReservationRoomDTO): boolean { return canCloseRoom(room, this.readOnly) && this.hasRole(this.data.roleKey.NoShow); }

  /**
   * Đợt 3 (A-127): mục Hoàn tác — loại theo trạng thái (Checkin / Checkout / Cancel, NoShow), CHỈ khi StatusDateSystem = ngày hệ thống (R-06-10-22, R-06-14-22, R-06-15-22) và có quyền của loại đó.
   * KHÔNG xét «hộp chỉ đọc»: hoàn tác Check-out / Huỷ mở được ở đơn chỉ đọc (BR-M06-016); đổi khách sạn ⇒ ẩn (A-146).
   */
  undoAllowed(room: ReservationRoomDTO): boolean {
    if (this.hotelChanged) return false;
    const kind = canUndo(room, this.systemDate);
    return !!kind && this.hasRole(this.data.roleKey[kind]);
  }

  /** Ghi / sửa khách chỉ ở phòng-đơn Booked hoặc Checkin, đơn không chỉ đọc, có quyền ManageGuest (R-06-09-4, R-06-09-40). */
  guestWriteAllowed(room: ReservationRoomDTO | null): boolean { return !!room && canManageGuests(room, this.readOnly) && this.hasRole(this.data.roleKey.ManageGuest); }

  /** Phòng-đơn Checkin còn đúng một khách chưa rời ⇒ không gỡ được (R-06-09-19). */
  lastGuest(guest: ReservationGuestDTO): boolean { return !!this.selected && isLastGuest(this.guests?.guests ?? [], guest.id, this.selected.status); }

  /** Chữ tắt của khách (vòng avatar). */
  initials(name: string | null | undefined): string {
    const parts = (name ?? '').trim().split(/\s+/).filter((x) => x);
    return parts.length ? `${parts[parts.length - 1][0]}${parts.length > 1 ? parts[0][0] : ''}`.toUpperCase() : '?';
  }

  /** Tick / bỏ tick «Không có giấy tờ» (M06-F09-TOGGLE_NO_ID): bật cho khách ĐÃ Đủ giấy tờ bị khoá; lệnh một ý định theo dòng khách. */
  async toggleNoId(guest: ReservationGuestDTO): Promise<void> {
    const room = this.selected;
    if (!room || !this.guestWriteAllowed(room)) return;
    const turningOn = !guest.noIdDocument;
    if (!canToggleNoId(guest.documentState, turningOn) || this.noIdBusy.has(guest.id)) return;
    const turn = this.roleContext.currentDepartment;
    this.noIdBusy = new Set(this.noIdBusy).add(guest.id);
    try {
      const draft = buildToggleNoId(guest.id, turningOn, null, room.status, '');
      const intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `noid:${guest.id}`);
      const sent = await sendWithIntent(intent, fingerprintOf(draft), (requestId) => this.service.toggleNoId({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      if (kind !== 'ok' && kind !== 'dup') this.gSnack.warn({ title: sent.outcome.message || this.translate.instant('reservation.guest.failed'), duration: 6000 });
      this.guestsStale = true;   // danh sách khách đã cũ: nạp lại GIỮ thẻ khách (mờ nhẹ), không về khung xương
      this.select(room);
    } catch {
      // mất phản hồi: giữ mã chờ, bấm lại dùng đúng mã — báo rõ, không im lặng
      this.gSnack.warn({ title: this.translate.instant('reservation.lost') });
    } finally {
      const next = new Set(this.noIdBusy);
      next.delete(guest.id);
      this.noIdBusy = next;
      this.cdr.markForCheck();
    }
  }

  /** Nút Xuất khoá khi bảng không có dòng hoặc trả hơn CF-10 dòng (R-06-01-19) hoặc thiếu quyền Export. */
  get exportDisabled(): boolean { return this.hotelChanged || exportBlocked(this.roomsTotal, this.exportLimit) || !this.hasRole(this.data.roleKey.Export); }

  /** CF-10 = số phòng-đơn tối đa của một đơn, do máy chủ trả theo khách sạn (Hotel.MaxRoomsPerReservation). */
  get exportLimit(): number { return this.reservation?.exportLimit ?? 100; }

  /**
   * M4 «Xác nhận xuất» (confirm có ghi chú, lý do tuỳ chọn): máy chủ ghi MỘT dòng nhật ký; từ chối (JSON) hiện đúng lý do, thành công tải tệp. Xuất giữ đủ cột R-06-01-19.
   * #116 (W1): gửi BỘ LỌC ĐANG ÁP của lưới (`roomListFilter` — chip + lọc cột + tên khách, cùng tham số trang lưới) ⇒ «Xuất {{n}} dòng» = `roomsTotal` = đúng số dòng của tệp.
   */
  exportRooms(): void {
    if (this.exportDisabled) return;
    this.confirmWithNote(
      { title: this.translate.instant('reservation.export.title'), message: this.translate.instant('reservation.export.message', { n: this.roomsTotal }), showNote: true, noteRequired: false, confirmLabel: this.translate.instant('reservation.export.confirm') },
      (note) => this.service.exportRooms(buildExport(this.data.id, roomListFilter(this.roomFilter, this.appliedFind), note ?? null)).pipe(switchMap((resp) => this.readExport(resp))),
    );
  }

  /** Đọc phản hồi xuất: JSON ⇒ lỗi của máy chủ (không tạo file); tệp ⇒ tải về. */
  private readExport(resp: HttpResponse<Blob>): Observable<unknown> {
    const type = resp.headers.get('content-type') ?? '';
    if (type.includes('json')) {
      return from(resp.body!.text()).pipe(switchMap((text) => {
        let message = this.translate.instant('reservation.export.failed');
        try { message = JSON.parse(text)?.message || message; } catch { /* giữ câu mặc định */ }
        return throwError(() => ({ error: { message }, message }));
      }));
    }

    downloadBlob(resp.body!, fileNameFromContentDisposition(resp.headers.get('content-disposition'), 'DanhSachPhongDon.xlsx'));
    return of({ status: true });
  }

  /** Nút «Mở Folio» (đợt 2 của Folio #31, A-111 · 7): chỉ hiện khi người dùng có quyền «Folio/Index» (module KHÁC — khoá đọc từ danh mục quyền; chưa seed ⇒ ẩn) VÀ đơn không ở chế độ chỉ xem. */
  get folioAllowed(): boolean { return !this.readOnly && this.folioRight; }

  /** Mở được màn Folio của đơn: quyền «Folio/Index» và chưa đổi khách sạn, KHÔNG kể đơn chỉ xem — đơn đã trả hết phòng mà sổ chưa về 0 vẫn phải xem được Folio từ «Hôm nay» (R-06-01-30), như nút Folio ở danh sách đơn. */
  get folioRight(): boolean {
    const key = roleKeyOf(this.roleContext, 'Folio', 'Index');
    return !this.hotelChanged && !!key && this.hasRole(key);
  }

  /** Quyền xem nhật ký hành động của lõi (ActivityLogs/Index) ⇒ nút «Nhật ký đầy đủ». */
  get fullLogAllowed(): boolean { return this.hasRole(historyRoleKey(this.roleContext)); }

  /** Phòng-đơn đã biết cho ô chọn của tab Lịch sử (mảng giữ nguyên giữa các vòng kiểm — dựng lại khi nạp trang). */
  historyRoomOptions: { id: number; name: string }[] = [];

  /** Nhãn phòng-đơn «P.301» / «#1024». */
  private roomLabelOf(r: Pick<ReservationRoomDTO, 'id' | 'roomCode'>): string { return this.roomRefText(r.roomCode, r.id); }

  /** «P.301» — khoá i18n `reservation.label.room` (nit #109: hết chuỗi cứng «P.»; dùng cả ở tiêu đề bảng điều khiển). */
  roomCodeText(code: string): string { return this.translate.instant('reservation.label.room', { code }); }

  /** Nhãn phòng-đơn: đã xếp ⇒ «P.301»; chưa xếp ⇒ «Chưa xếp · Deluxe · 2» (tên loại + số thứ tự trong đơn; thiếu ⇒ «—») — dev 2026-12-24 (S1): hết «#1024». */
  private roomRefText(code: string | null | undefined, id: number | string): string {
    if (code) return this.roomCodeText(code);
    const rid = Number(id);
    const typeName = this.knownRooms.get(rid)?.roomTypeName ?? this.grid?.rows.find((r) => r.reservationRoomId === rid)?.roomTypeName;
    return unassignedRoomText((k, p) => this.translate.instant(k, p), typeName, roomOrdinal(this.knownRooms.keys(), rid));
  }

  /** Sau lệnh ghi: nạp lại đơn + lưới + tiền + Lịch sử và báo danh sách bên ngoài. */
  private changed(): void {
    this.data.onChanged?.();
    this.clearBatch();
    this.knownRooms = new Map<number, ReservationRoomDTO>();
    this.guestsStale = true;   // danh sách khách đã cũ: `select` sau lượt nạp lại nạp khách GIỮ danh sách cũ (mờ nhẹ), không về khung xương
    this.logVersion++;
    this.reload('write');
  }

  // ───────────── ĐỢT 4 (A-137): lô F-06-11 · xếp phòng tự động F-06-12 · nhập khách F-06-13 ─────────────
  /** Có quyền theo tên action (khoá chưa seed ⇒ false — fail-closed). */
  private can(action: string): boolean { return this.hasRole(this.data.roleKey?.[action]); }

  /**
   * Tab «Thông tin đơn» (#121 — dev CHỐT 2026-12-09, thay MỘT ct-info bảng 2 cột của #109): BA cột thẻ; NỘI DUNG và ĐIỀU KIỆN vẫn từ `infoLines` (ẩn danh · khách đoàn · tạm giữ ·
   * autoMoveToMain), chia thẻ bởi `infoColumns`. Trạng thái = pill SẴN CÓ của cột Trạng thái danh sách (`cell` của ct-info). Số phòng / số khách = GetRoomCounts ⇒ dựng lại khi số đếm về.
   */
  private buildInfo(): void {
    const dto = this.reservation;
    if (!dto) { this.infoBoxes = []; return; }
    const lines = infoLines(dto, this.counts, {
      t: (key, params) => this.translate.instant(key, params),
      stamp: (value) => (value ? formatDateTime(value, 'dd/MM/yyyy HH:mm') || null : null),
    });
    this.infoBoxes = infoColumns(lines).map((column) => column.map((card): InfoCardView => ({
      title: card.title, icon: card.icon, isNote: !!card.note, note: card.note ? String(card.lines[0]?.value ?? '—') : '',
      options: card.note ? [] : card.lines.map((l): CtInfoOption => ({
        label: this.translate.instant(l.label ?? ''), isTranslate: false, value: l.value ?? null,
        ...(l.kind === 'status' ? { cell: INFO_STATUS_CELL } : {}), ...(l.valueClass ? { valueClass: l.valueClass } : {}),
      })),
    })));
  }
}
