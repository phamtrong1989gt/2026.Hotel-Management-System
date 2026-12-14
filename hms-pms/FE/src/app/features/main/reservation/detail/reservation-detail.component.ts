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
import { ChangeDetectionStrategy,Component, ElementRef, Inject, Injector, NgZone, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { AbstractControl, FormControl, FormGroup, ValidationErrors } from '@angular/forms';
import { Observable, Subscription, firstValueFrom, from, of, switchMap, throwError } from 'rxjs';
import type { HttpResponse } from '@angular/common/http';
import { SharedModule } from '@ui/shared.module';
import { SelectionModel } from '@angular/cdk/collections';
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
import { ControlOptions } from '@core/models/app.model';
import { formatMoneyVi } from '@core/utils/money.util';
import { downloadBlob, fileNameFromContentDisposition } from '@core/utils/download.util';
import { UNSAVED_CHANGES_DIALOG_ID, confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { ContextChange } from '@core/services/role-context.service';
import { OBJECT_HISTORY_OPENER, historyRoleKey, openObjectHistory, roleKeyOf } from '@ui/base/object-history';
import { cellPill } from '@ui/base/base-main-module.component';
import { formatDateTime } from '@core/utils/date.util';
import {
  RESERVATION_KEYWORD_MAX, RESERVATION_STATUS, ReservationDetailDTO, ReservationGuestDTO, ReservationRoomCountsDTO, ReservationRoomDTO, ReservationRoomGuestsDTO, ReservationVipGuestDTO,
} from '../reservation.model';
import { ReservationService } from '../reservation.service';
import { canAssign, canCheckIn, canManageGuests, fingerprintOf, mustStop, outcomeKind, statusKey } from '../reservation.util';
import { RESERVATION_STATUS_PILL, signedMoneyText, statusIconName, statusToneClass, totalView } from '../reservation.list.util';
import { orderHasNoGuests, roomStatusCounts } from '../reservation.satellite.util';
import { buildExport, buildToggleNoId, canToggleNoId, exportBlocked, isLastGuest } from '../reservation.form.util';
import { newReservationIntent, sendWithIntent } from '../reservation.intent';
import { GUEST_OPEN_NEW, ReservationGuestFormComponent, ReservationGuestMode } from '../guest/reservation-guest-form.component';
import { ReservationAssignFormComponent } from '../assign/reservation-assign-form.component';
import { CHECK_IN_OPEN_GUESTS, ReservationCheckInFormComponent } from '../check-in/reservation-check-in-form.component';
import { FolioMainComponent } from '../../folio/main/folio-main.component';
import { FOLIO_ROLE_ACTIONS } from '../../folio/folio.model';
import { ReservationRoomMoveDTO } from '../reservation.edit.model';
import { canChangeRoom, canChangeRoomType, canCheckOut, canCloseRoom, canEditReservation, canEditRoom } from '../reservation.edit.util';
import { ReservationEditFormComponent } from '../edit/reservation-edit-form.component';
import { ReservationRoomFormComponent, ReservationRoomMode } from '../room/reservation-room-form.component';
import { ReservationSensitiveFormComponent, ReservationSensitiveMode } from '../sensitive/reservation-sensitive-form.component';
import { ReservationMoveFormComponent } from '../move/reservation-move-form.component';
import { ReservationCheckOutFormComponent } from '../check-out/reservation-check-out-form.component';
import { ReservationCancelFormComponent, ReservationCancelMode } from '../cancel/reservation-cancel-form.component';
import { ReservationUndoFormComponent } from '../undo/reservation-undo-form.component';
import { canUndo } from '../reservation.undo.util';
import type { ReservationFormContextDTO } from '../reservation.command.model';
import { BATCH_OP, BATCH_OP_KEYS, BATCH_SELECTION_OPS, BatchOp } from '../reservation.batch.model';
import { batchOpAllowed, eligibleIds, pageSelectionState, selectableRoom, togglePageSelection, toggleSelection } from '../reservation.batch.util';
import { ReservationBatchFormComponent } from '../batch/reservation-batch-form.component';
import { ReservationAllRoomsFormComponent } from '../batch/reservation-all-rooms-form.component';
import type { AllRoomsFix } from '../reservation.all-rooms.util';
import { ReservationAutoAssignFormComponent } from '../auto-assign/reservation-auto-assign-form.component';
import { ReservationImportGuestsFormComponent } from '../import-guests/reservation-import-guests-form.component';
import { ReloadView, dialogContextReaction, ordererPrefillAllowed, pageCount, reloadView, rememberRooms } from '../reservation.ui.util';
import { ReservationMoneySummaryDTO, ReservationPriceGridDTO, ReservationPriceGridRowDTO, ReservationRoomPricesResultDTO } from '../reservation.detail.model';
import {
  DETAIL_PAGE_SIZE, DETAIL_PAGE_SIZES, GRID_LEFT_COLS, GRID_NIGHT_WIDTH, GRID_ROOM_WIDTH, GRID_TODAY_WIDTH, floorLabel, todayScrollLeft, PRICE_INLINE_MAX, PRICE_MAX, PickResult, PriceDraft, ROOM_CHIP_KEYS, RoomActionPlan, RoomChipKey, RoomOp, applyPrice, applyRateChanges,
  balanceTone, capacityFacts, cellKey, cellOf, CHECK_IN_FIX, checkInBlock, dayKey, dayShort, draftSummary, editableKeys, fitPanelActions, footerWith, lockOf, lockText, parseCellKey,
  pickCell, pickColumn, pickRow, priceEditAllowed, priceValid, pruneDrafts, ratePreviewPayload, roomActionPlan, roomChipCount, RoomOpBlock, setCellPrice, systemDayText,
  hourlySpan, legendKeys, moneySubLines, nightsView, roomToolbarPlan, shownNights, statusLineShown, typeColumnWidth, visibleChips,
  GridLoadCause, autoScrollToday, infoLines, ordererBandSub,
  BandText, StayBand, createdBandSub, folioColumnTone, partnerBandSub, serviceTotal, stayBand,
  GRID_END_COLS, roomMoneyColumns,
  GRID_TIMES_WIDTH, GridTimeCell, gridTimeCell, guestGhosts, infoColumns, stayTimeLines,
  GridFind, NO_GRID_FIND, gridFindActive, gridFindStep, gridStickyEnd, groupByRoomType, guestSearchStep, roomListFilter, roomTypeFindItems, roomTypeFindSource, stickyEndWidth, tableFindValue,
} from '../reservation.detail.util';
import type { SimpleTableFindValue } from '@ui/simple-table/simple-table-find';
import { findText } from '@ui/table/g-cell-find/find.model';
import type { FindDef } from '@ui/table/g-cell-find/find.model';
import { ReservationTransactionsTabComponent } from './reservation-transactions-tab.component';
import { ReservationHistoryTabComponent } from './reservation-history-tab.component';
import { ReservationPriceSaveComponent, ReservationPriceSaveResult } from './reservation-price-save.component';
import { LoadGate, loadAll, openWhenReady } from '../../../shared/stable-load.util';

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
  /** #111 mục 9: cột «Còn thiếu» — chữ tiền (null ⇒ «—») + lớp tông chữ (folioColumnTone: &gt; 0 warn · &lt; 0 info · 0 / không số muted). */
  folioText: string; folioClass: string;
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

/** Hàng đệm cuối thân lưới (một đối tượng dùng chung — ô vẽ rỗng, không bấm được). */
const FILLER_ROW: PriceRowView = {
  id: -1, filler: true, room: null, cells: {}, label: '', statusText: '', statusTone: '', statusIcon: '', hourly: false, hourlyText: '', selected: false,
  typeName: '', subText: '', roomTip: '', noGuest: false, guestsText: '', folioText: '', folioClass: '',
  serviceText: '', serviceClass: '', paidText: '', paidClass: '', timeIn: { day: '', hour: '', actual: false, tip: '' }, timeOut: { day: '', hour: '', actual: false, tip: '' },
  grid: { reservationRoomId: -1, roomTypeId: 0, status: -1, rentalType: 0, checkInTime: '', checkOutTime: '', isDefaultPrice: true, hasManualNights: false, rowLockReason: 'NONE', editable: false, cells: [], rowTotal: 0 },
};

interface NightCol { key: string; day: string; today: boolean; label: { key: string; params: Record<string, unknown> } }

/** #121: một thẻ của tab Thông tin đơn đã dựng — bảng nhãn / giá trị, hoặc thẻ Ghi chú (`isNote`). */
interface InfoCardView { title: string; icon: string; isNote: boolean; note: string; options: CtInfoOption[] }

/** Nút theo thao tác phòng (icon + khoá i18n + tông). */
const ROOM_OP_UI: Record<RoomOp, { icon: string; label: string; danger?: boolean }> = {
  assign: { icon: 'meeting_room', label: 'reservation.room.assign' },
  reassign: { icon: 'meeting_room', label: 'reservation.panel.reassign' },
  checkIn: { icon: 'login', label: 'reservation.panel.checkIn' },
  checkOut: { icon: 'logout', label: 'reservation.panel.checkOut' },
  move: { icon: 'swap_horiz', label: 'reservation.act.move' },
  editRoom: { icon: 'edit_calendar', label: 'reservation.panel.editRoom' },
  roomType: { icon: 'category', label: 'reservation.act.roomType' },
  cancel: { icon: 'cancel', label: 'reservation.panel.cancel', danger: true },
  noShow: { icon: 'person_off', label: 'reservation.panel.noShow', danger: true },
  undo: { icon: 'undo', label: 'reservation.act.undo' },
  folio: { icon: 'receipt_long', label: 'reservation.panel.openFolio' },
  guestNew: { icon: 'person_add', label: 'reservation.panel.guestNew' },
};

@Component({
  selector: 'app-reservation-detail',
  templateUrl: './reservation-detail.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, GTabsComponent, GTabDirective, GListToolbarComponent, ReservationTransactionsTabComponent, ReservationHistoryTabComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
  // Style RIÊNG của màn — v2 (dev CHỐT 2026-12-04, decisions #108, ui-design-detail.md «v2»): CHỈ phần lõi chưa có. Dải đầu = khe [summary-band] của g-dialog-header + lớp lõi
  // g-card g-card--band (lưới 8 ô bằng nhau cùng khuôn — #111 — = lớp màn .rv-band, phiếu lõi P-3); hàng công cụ = g-list-toolbar không [host] trong .g-table-wrap (V2-5); khối dính / tiêu đề / hàng tổng
  // dính = [stickyStart] [stickyEnd] stickyHeader stickyFooter của g-simple-table (V2-8) — HẾT ::ng-deep vào bảng lõi; chỉ còn 3 dòng ::ng-deep cũ cho thân tab giãn tới đáy (g-tabs).
  // Chỉ token --g-*; không !important; không ghi đè cỡ icon.
  styles: [`
    /* Dải đầu (dev CHỐT 2026-12-11, ui-design v3.12): BA khối «Khách · Lưu trú · Tiền» trên một hàng, vạch ngăn giữa khối; tiền = lưới 3 số + ô Số dư Folio nổi theo tông. Chữ dài cắt «…» + title.
       Khung hẹp không đủ chỗ ⇒ khối tiền xuống hàng dưới (flex-wrap), không bóp chữ. */
    .rv-band { display: flex; flex-flow: row wrap; align-items: stretch; column-gap: var(--g-space-5); row-gap: var(--g-space-2); }
    .rv-band__block { display: flex; align-items: center; gap: var(--g-space-3); min-width: 0; }
    .rv-band__block + .rv-band__block, .rv-band__sums { border-inline-start: 1px solid var(--g-color-outline-variant); padding-inline-start: var(--g-space-5); }
    .rv-band__text { display: flex; flex-direction: column; gap: 2px; min-width: 0; }
    .rv-band__head, .rv-band__line, .rv-band__item { display: flex; align-items: center; gap: var(--g-space-2); min-width: 0; white-space: nowrap; }
    .rv-band__line { font-size: var(--g-text-sm); color: var(--g-color-on-surface); gap: var(--g-space-3); }
    .rv-band__item { gap: var(--g-space-1); }
    .rv-band__item > mat-icon { color: var(--g-color-on-surface-muted); }
    .rv-band__name { min-width: 0; max-width: 22ch; }
    .rv-band__clip { min-width: 0; max-width: 34ch; overflow: hidden; text-overflow: ellipsis; }
    .rv-band__sums { display: grid; flex: 1 1 520px; grid-template-columns: repeat(2, minmax(0, 1fr)) minmax(max-content, 1.2fr); column-gap: var(--g-space-3); min-width: 0; }
    .rv-band__cell { display: flex; flex-direction: column; align-items: flex-start; justify-content: flex-start; gap: 2px; min-width: 0; padding-block: var(--g-space-1); }
    .rv-band__cell > * { min-width: 0; max-width: 100%; }
    .rv-band__label { display: flex; align-items: center; gap: var(--g-space-1); min-width: 0; font-size: var(--g-text-xs); color: var(--g-color-on-surface-muted); white-space: nowrap; }
    .rv-band__value { display: block; font-size: var(--g-text-base); font-weight: var(--g-weight-medium); color: var(--g-color-on-surface); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
    .rv-band__sums .rv-band__value { font-size: var(--g-text-lg); }
    .rv-band__value.g-num { text-align: start; }
    .rv-band__value.g-cluster { display: flex; }
    .rv-band__sub { display: block; font-size: var(--g-text-xs); color: var(--g-color-on-surface-muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
    .rv-band__bal { padding-inline: var(--g-space-3); border-radius: var(--g-radius-lg); background: var(--g-color-surface-container-low); }
    .rv-band__bal--warn { background: var(--g-color-warn-bg); }
    .rv-band__bal--success { background: var(--g-color-success-bg); }
    .rv-band__bal .rv-band__value { font-size: var(--g-text-xl); }
    /* #121: chỉ dòng «Dự kiến còn thu» (dòng phụ của ô Số dư Folio) in đậm. */
    .rv-band__sub--strong { font-size: var(--g-text-sm); font-weight: var(--g-weight-medium); color: var(--g-color-on-surface); }
    .rv-band--busy .rv-band__cell[data-money] { opacity: 0.6; }
    /* «luôn FULL» (DT-9): hộp = cột flex — vùng tab GIÃN tới đáy; trong tab: khung lưới + panel giãn, cuộn BÊN TRONG. Không trừ số cứng. */
    mat-dialog-content.rv-content { display: flex; flex-direction: column; overflow: hidden; }
    .rv-fill { flex: 1 1 auto; min-height: 0; display: flex; flex-direction: column; }
    .rv-fill > g-tabs { flex: 1 1 auto; min-height: 0; display: flex; flex-direction: column; }
    .rv-fill > g-tabs ::ng-deep .mat-mdc-tab-group { flex: 1 1 auto; min-height: 0; }
    .rv-fill > g-tabs ::ng-deep .mat-mdc-tab-body-wrapper { flex: 1 1 auto; min-height: 0; }
    .rv-fill > g-tabs ::ng-deep .mat-mdc-tab-body-content { box-sizing: border-box; height: 100%; }
    .rv-scroll { height: 100%; min-height: 0; overflow: auto; box-sizing: border-box; }
    .g-sidebar.rv-split { grid-template-columns: minmax(0, 1fr) 340px; grid-template-rows: minmax(0, 1fr); align-items: stretch; height: 100%; }
    @media (max-width: 1180px) { .g-sidebar.rv-split { grid-template-columns: minmax(0, 1fr); grid-template-rows: minmax(0, 1fr) auto; } }
    /* Trái = thẻ chứa bảng + chân trang, phải = thẻ phòng: cùng mép trên và dưới (lưới hai cột stretch, cao 100%) — dev CHỐT 2026-12-11. */
    .rv-main { min-width: 0; min-height: 0; display: flex; flex-direction: column; gap: var(--g-space-2); }
    .rv-main.g-card { gap: 0; padding: 0; overflow: hidden; }
    .rv-main > g-skeleton, .rv-main > g-error-state, .rv-main > g-empty-state { padding: var(--g-space-4); }
    /* V2-5: khung bảng con = .g-table-wrap của lõi chứa g-list-toolbar (không [host]) + g-simple-table [framed]=false — MỘT đường kẻ dưới hàng chip do lõi lo (DT-24).
       Khung giãn tới đáy, cuộn trong khung cuộn dính của lõi; rãnh thanh cuộn cùng nền hàng tổng (scrollbar-color DI TRUYỀN — DT-23). */
    .rv-grid { --mat-checkbox-state-layer-size: 24px; flex: 1 1 auto; min-height: 0; display: flex; flex-direction: column; overflow: hidden; box-sizing: border-box;
      scrollbar-color: var(--g-color-outline-variant) var(--g-color-surface-container-low); }
    .rv-grid > g-simple-table { flex: 1 1 auto; min-height: 0; }
    .rv-grid > g-list-toolbar { flex: 0 0 auto; }
    /* Khung bảng nằm TRONG thẻ trái ⇒ bỏ viền + bo góc riêng (tránh hai lớp khung). */
    .rv-main > .rv-grid { border: 0; border-radius: 0; }
    /* Chế độ Sửa giá: dải hướng dẫn THAY hàng công cụ, cùng chỗ, cùng cao (khuôn hàng .lt của g-list-toolbar). */
    .rv-guide { display: flex; flex: 0 0 auto; align-items: center; gap: var(--g-space-2); box-sizing: border-box; min-height: calc(30px + 2 * var(--g-space-2) + 1px);
      padding: var(--g-space-2) var(--g-space-3); border-bottom: 1px solid var(--g-color-outline-variant); background: var(--g-color-surface-container-low); }
    /* Hàng ĐỆM cuối thân bảng (DT-10): ô chọn của hàng đệm cao = phần còn trống của khung ⇒ ít dòng thì «Tổng theo đêm» vẫn nằm ở đáy khung (biến --rv-filler-h do màn đo). */
    .rv-filler { display: block; height: var(--rv-filler-h, 0px); }
    .rv-cell { display: flex; align-items: center; justify-content: flex-end; gap: var(--g-space-1); min-height: 27px; }
    /* #116 (N4): cột «Tổng» là cột flex dọc ⇒ justify-content: center (kế thừa flex-end của .rv-cell đẩy số xuống ĐÁY ô 27 px, thấp hơn số đêm ~3 px) — cùng đường chân chữ với ô đêm. */
    .rv-cell--stack { flex-direction: column; align-items: flex-end; justify-content: center; gap: 0; }
    .rv-cell--span { justify-content: flex-start; }
    /* #151: phòng nằm trong nhóm loại phòng thụt vào so với dòng nhóm. */
    .rv-indent { padding-inline-start: var(--g-space-5); }
    /* Số phòng = nhãn nhạt có icon cửa (dev CHỐT 2026-12-11), đệm CỐ ĐỊNH ở mọi dòng (đổi dòng chọn không nhảy chữ); dòng đang chọn thêm viền (nền dòng của lõi đã nói «đang chọn»). */
    .rv-code { display: inline-flex; align-items: center; gap: var(--g-space-1); margin-inline-start: calc(-1 * var(--g-space-2)); padding: var(--g-space-1) var(--g-space-2); border: 1px solid transparent; border-radius: var(--g-radius-md); cursor: pointer;
      font-family: inherit; font-size: var(--g-text-sm); font-weight: var(--g-weight-medium); white-space: nowrap; background: color-mix(in srgb, var(--g-color-primary) 10%, var(--g-color-surface)); color: var(--g-color-primary); }
    .rv-code--on { border-color: var(--g-color-primary); }
    .rv-code--none { background: var(--g-color-warn-bg); color: var(--g-color-warn); }
    .rv-code--none.rv-code--on { border-color: var(--g-color-warn); }
    .rv-code:focus-visible { outline: 2px solid var(--g-color-primary); outline-offset: 2px; }
    /* Nhận → trả MỘT dòng (#144); bù đệm ô để «dd/MM → dd/MM» nằm trọn cột 116 px. */
    .rv-times { display: flex; align-items: center; gap: var(--g-space-1); margin-inline: calc(-1 * var(--g-space-2)); white-space: nowrap; }
    .rv-times mat-icon { color: var(--g-color-on-surface-muted); }
    /* Ô tick (tiêu đề + từng dòng): trải trọn cột 40px (bù đệm ô) rồi canh giữa ⇒ thẳng hàng. Vùng chạm vô hình 48px của Material rộng hơn cột ⇒ cắt theo chiều ngang. Khối, không inline — tiêu đề cắt «…» sẽ vẽ dấu chấm. */
    .rv-all { display: flex; justify-content: center; margin-inline: calc(var(--g-space-3) * -1); overflow-x: clip; }
    .rv-gridbar { display: flex; align-items: center; justify-content: space-between; gap: var(--g-space-3); min-height: 36px; }
    .rv-legend { display: flex; flex-wrap: nowrap; white-space: nowrap; min-width: 0; overflow: hidden; align-items: center; gap: var(--g-space-3); font-size: var(--g-text-xs); color: var(--g-color-on-surface-muted); }
    .rv-legend > span { display: inline-flex; align-items: center; gap: var(--g-space-1); }
    .rv-swatch { display: inline-block; width: 12px; height: 12px; border: 1px solid var(--g-color-outline-variant); border-radius: 2px; background: var(--g-color-surface); }
    .rv-swatch--manual { background: color-mix(in srgb, var(--g-color-primary) 12%, var(--g-color-surface)); }
    .rv-swatch--posted { background: color-mix(in srgb, var(--g-color-success) 16%, var(--g-color-surface)); }
    .rv-swatch--out { background: var(--g-color-surface-container); }
    .rv-footer { flex: 0 0 auto; }
    .rv-panel { min-height: 0; overflow: auto; }
    .rv-sec { display: flex; flex-direction: column; gap: var(--g-space-2); }
    .rv-sec + .rv-sec { border-top: 1px solid var(--g-color-outline-variant); padding-top: var(--g-space-3); }
    /* #121: bảng phòng theo mẫu dev chốt — đầu bảng icon trong vòng tròn một màu (trạng thái đã có nhãn bên phải); mỗi khách một thẻ; thẻ khung xương CÙNG cao tối thiểu ⇒ khách về không đẩy bố cục. */
    .rv-panel__head { display: flex; align-items: center; gap: var(--g-space-3); }
    .rv-panel__title { font-size: var(--g-text-xl); font-weight: var(--g-weight-medium); color: var(--g-color-on-surface); }
    .rv-dot { display: inline-flex; flex: 0 0 auto; align-items: center; justify-content: center; inline-size: var(--g-space-7); block-size: var(--g-space-7); border-radius: 50%; background: color-mix(in srgb, var(--g-color-primary) 12%, var(--g-color-surface)); color: var(--g-color-primary); }
    .rv-avatar { font-size: var(--g-text-xs); font-weight: var(--g-weight-medium); }
    .rv-sec-head { display: flex; align-items: center; justify-content: space-between; gap: var(--g-space-2); }
    .rv-note { white-space: pre-line; overflow-wrap: anywhere; }
    .rv-nowrap, .rv-head-actions, .rv-actions { flex-wrap: nowrap; }
    .rv-guests-head { display: flex; align-items: center; gap: var(--g-space-1); flex-wrap: nowrap; }
    .rv-guests-head > h4 { flex: 1 1 auto; min-width: 0; flex-wrap: nowrap; white-space: nowrap; }
    .rv-guests-head > .rv-guests-acts { display: flex; flex: 0 0 auto; flex-wrap: nowrap; gap: 0; }
    .rv-kv { display: grid; grid-template-columns: max-content minmax(0, 1fr); column-gap: var(--g-space-3); row-gap: 2px; margin: 0; font-size: var(--g-text-sm); }
    .rv-kv > dt { color: var(--g-color-on-surface-muted); white-space: nowrap; }
    .rv-kv > dd { margin: 0; display: flex; flex-wrap: wrap; align-items: baseline; gap: var(--g-space-2); color: var(--g-color-on-surface); }
    .rv-guest { display: flex; flex: 0 0 auto; align-items: flex-start; gap: var(--g-space-2); box-sizing: border-box; min-block-size: calc(var(--g-space-6) * 3 + var(--g-space-1)); padding: var(--g-space-2); border-radius: var(--g-radius-lg); background: var(--g-color-surface-container-low); }
    /* Mục Lưu trú: «Nhận → Trả» CẠNH NHAU một hàng (#144); icon nhãn xanh khi đã có giờ thực. */
    .rv-time { display: grid; grid-template-columns: minmax(0, 1fr) auto minmax(0, 1fr); align-items: start; column-gap: var(--g-space-2); }
    .rv-time > mat-icon { align-self: center; color: var(--g-color-on-surface-muted); }
    .rv-when { display: flex; flex-direction: column; min-width: 0; }
    .rv-when > .g-num { text-align: start; }
    .rv-ghost-avatar { flex: 0 0 auto; inline-size: var(--g-space-7); block-size: var(--g-space-7); border-radius: 50%; }
  `],
})
export class ReservationDetailComponent extends BaseDialogModuleComponent<ReservationDetailDTO, never, ReservationService> implements OnInit, OnDestroy {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  /** Chống nháy lần mở đầu (dev 2026-12-03): khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms; trước đó khung xương VÔ HÌNH giữ chỗ. */
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());
  /** Hộp vệ tinh đang NẠP TRƯỚC khi mở (`openWhenReady`) — khoá thao tác (nút đó quay [loading], bấm lặp bị bỏ); null = không. */
  opening: string | null = null;
  private cancelOpening: (() => void) | null = null;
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
  /** SelectionModel của ô chọn lô — nối vào g-table-footer (Tổng / «Thao tác lô (n)» / ✕ Bỏ chọn) như trang danh sách; nguồn thật vẫn là `batchSelected` (trần CF-10). */
  readonly batchSelection = new SelectionModel<number>(true);
  private batchSyncing = false;
  private bulkCache: { key: string; items: BulkActionItem[] } | null = null;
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
  /** Đợt 4 (A-137): phòng-đơn chọn cho lô (≤ CF-10 — R-06-11-4), câu báo vượt trần, CF-10 đọc từ GetFormContext (chưa đọc ⇒ 100), phiên bản tab (tăng sau mỗi lần ghi). */
  batchSelected = new Set<number>();
  batchLimitHit = false;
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

  // ── Chế độ «Sửa giá» (2.4.5) ──
  editing = false;
  drafts = new Map<string, PriceDraft>();
  picked = new Set<string>();
  /** Đêm khoá người dùng đã chạm (câu đã dịch) — mục «Đêm không sửa được». */
  skippedLines: string[] = [];
  /** Ngày hệ thống lúc bật Sửa giá — `expectedDate` của lệnh (máy chủ từ chối ERR-DAY khi qua ngày). */
  private editDate: string | null = null;
  /** Ô nhập TRONG lưới (mỗi ô sửa được một FormControl — validator tiền của lõi có hiệu lực, không [ngModel]); vượt PRICE_INLINE_MAX ⇒ chỉ chọn ô + nhập ở bảng «Sửa giá». */
  priceForm = new FormGroup<Record<string, FormControl<number | null>>>({});
  priceOptions: Record<string, ControlOptions> = {};
  inlineInputs = false;
  /** Ô nhập trong lưới đang sai (giá không hợp lệ) ⇒ khoá «Lưu giá…», viền đỏ trên đúng ô. */
  badCells = new Set<string>();
  /** Ô «Giá mới / đêm» của bảng «Sửa giá». */
  applyForm = new FormGroup({ price: new FormControl<number | null>(null, [(c: AbstractControl): ValidationErrors | null => (c.value === null || priceValid(c.value) ? null : { priceInvalid: { messageKey: 'reservation.price.invalid' } })]) });
  applyOptions = new ControlOptions({ form: this.applyForm, key: 'price', min: 0, max: PRICE_MAX, label: 'reservation.price.newPrice' });
  rateBusy = false;
  private priceSubs = new Subscription();
  private headerCache: { key: string; actions: DialogHeaderAction[] } | null = null;
  private planCache: { key: string; plan: RoomActionPlan } | null = null;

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
    }, ['rooms', 'grid', 'counts', 'vip', 'money']).subscribe({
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
          this.loadState = 'ready';
          if (r.vip !== null) this.vip = this.responseAdapter.payload<ReservationVipGuestDTO[]>(r.vip as never) ?? [];
          this.applyMoney(r.money);
          if (r.counts !== null) { this.counts = this.responseAdapter.payload<ReservationRoomCountsDTO>(r.counts as never); this.buildRoomChips(); }
          this.buildInfo();
          if (!this.hotelChanged) this.applyRoomsPage(page, r.rooms, r.grid, scrollToday);
          this.buildTabs();
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadGate.stop(); this.gridGate.stop(); this.roomsLoading = false; this.moneyLoading = false; this.loadState = 'error'; this.cdr.markForCheck(); },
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
    this.roomTypeItems = roomTypeFindItems(roomTypeFindSource(this.counts?.roomTypes, this.knownRooms.values()), this.roomTypeItems, (id) => this.translate.instant('reservation.label.roomTypeRef', { id }));   // #114b: MỌI loại của đơn (GetRoomCounts) · cùng mảng khi không đổi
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
      this.exportDisabled, this.hasRole(this.data.roleKey.Export), this.hotelChanged, this.editing];
    const key = flags.map((f) => (f ? 1 : 0)).join('') + (this.opening ?? '');
    if (this.headerCache?.key === key) return this.headerCache.actions;
    const t = (k: string) => this.translate.instant(k);
    const actions: DialogHeaderAction[] = [
      { icon: 'receipt_long', label: t('reservation.header.folio'), out: true, show: this.folioAllowed, click: () => this.openFolio() },
      { icon: 'add', label: t('reservation.act.addRoom'), out: true, show: this.addRoomAllowed, disabled: this.editing, loading: this.opening === 'addRoom', click: () => this.openRoom('add') },
      { icon: 'edit_note', label: t('reservation.act.edit'), out: true, primary: true, show: this.editAllowed, disabled: this.editing, loading: this.opening === 'edit', click: () => this.openEdit() },
      // dev 2026-12-04 (decisions #100): bỏ «Đổi nhóm» riêng — «Đổi đối tác» mở hộp GỘP (Nhóm đối tác → Đối tác; đổi nhóm cần thêm ChangePriceGroup)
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

  /** Nút «Check-in toàn đơn»: đủ quyền lô (Xem trước + Chạy + Check-in), đơn không chỉ đọc, còn phòng-đơn Booked (dev CHỐT 2026-12-11). */
  get checkInAllShown(): boolean { return batchOpAllowed(BATCH_OP.CheckIn, this.readOnly, (a) => this.can(a)) && (this.counts?.booked ?? 0) > 0; }
  /** Nút «Check-out toàn đơn»: đủ quyền lô, đơn không chỉ đọc, còn phòng-đơn In-house. */
  get checkOutAllShown(): boolean { return batchOpAllowed(BATCH_OP.CheckOut, this.readOnly, (a) => this.can(a)) && (this.counts?.checkin ?? 0) > 0; }

  /** Mở cửa sổ toàn đơn (đang Sửa giá ⇒ không — `openWrite`). */
  openAll(op: BatchOp): void {
    if (op === BATCH_OP.CheckIn ? !this.checkInAllShown : !this.checkOutAllShown) return;
    this.openWrite(ReservationAllRoomsFormComponent, {
      ...this.batchData(), op,
      canFix: (fix: AllRoomsFix, room: ReservationRoomDTO) => this.canFixRoom(fix, room),
      onFix: (fix: AllRoomsFix, room: ReservationRoomDTO) => this.fixRoom(fix, room),
    }, 'dialog-xl');
  }

  /** Quyền + trạng thái cho nút gỡ vướng của cửa sổ toàn đơn — CÙNG điều kiện với thao tác ở bảng phòng / đầu hộp. */
  canFixRoom(fix: AllRoomsFix, room: ReservationRoomDTO): boolean {
    switch (fix) {
      case 'guest': return this.roomOpAllowed('guestNew', room);
      case 'doc': return true;
      case 'assign': return this.roomOpAllowed('assign', room);
      case 'reassign': return this.roomOpAllowed('reassign', room);
      case 'folio': return this.folioAllowed;
      case 'date': return this.roomOpAllowed('editRoom', room);
      case 'hold': return this.editAllowed;
    }
  }

  /** Gỡ vướng: về tab Phòng, chọn đúng phòng-đơn rồi mở thao tác («Xem khách» chỉ chọn phòng — khách ở bảng phòng). */
  fixRoom(fix: AllRoomsFix, room: ReservationRoomDTO): void {
    if (!this.canFixRoom(fix, room)) return;
    const live = room;   // cửa sổ vừa đọc mới — không lấy bản đã nhớ lúc mở hộp (có thể đã được xếp / đổi phòng ở máy khác)
    this.knownRooms.set(live.id, live);
    this.tabIndex = 0;
    this.select(live);
    switch (fix) {
      case 'guest': this.runRoomOp('guestNew', live); break;
      case 'assign': this.runRoomOp('assign', live); break;
      case 'reassign': this.runRoomOp('reassign', live); break;
      case 'folio': this.openFolio(); break;
      case 'date': this.runRoomOp('editRoom', live); break;
      case 'hold': this.openEdit(); break;
    }
    this.cdr.markForCheck();
  }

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
  private gridHost: HTMLElement | null = null;
  /** Khung cuộn hai chiều của bảng lõi (null khi lưới chưa vẽ). */
  private gridFrame: HTMLElement | null = null;
  private scrollPending = false;
  private gridObserver: ResizeObserver | null = null;
  private fillerPx = 0;
  private typePx: number = GRID_LEFT_COLS[3].width;

  /** Gắn đo kích thước lên host + khung + bảng (đổi cỡ hộp / số dòng / số đêm ⇒ tính lại hàng đệm + cột Loại phòng) rồi cuộn tới hôm nay nếu đang chờ. */
  private bindGrid(): void {
    if (this.destroyed || !this.gridHost) return;
    this.gridFrame = this.gridHost.querySelector<HTMLElement>('.g-simple-table__scroll');
    if (this.gridFrame) this.gridFrame.style.scrollbarWidth = 'thin';
    if (this.gridFrame && typeof ResizeObserver !== 'undefined') {
      this.gridObserver?.disconnect();   // nit #109: ngắt observer cũ trước khi tạo mới (bindGrid chạy lại cho cùng host ⇒ không đo trùng)
      this.gridObserver = new ResizeObserver(() => this.fitGrid());
      this.gridObserver.observe(this.gridHost);
      this.gridObserver.observe(this.gridFrame);
      const table = this.gridFrame.querySelector('table');
      if (table) this.gridObserver.observe(table);
    }
    this.fitGrid();
    if (this.scrollPending) this.scrollToToday();
  }

  /**
   * Bỏ đo (đổi lưới / đóng hộp). Số đã ghi lên host CŨ về mặc định (W1 — #109): host MỚI (Tìm ra 0 dòng → Xoá lọc; lỗi tải → Thử lại) chưa có biến CSS ⇒ fitGrid phải ghi lại
   * `--rv-type-w` (giữ typePx cũ thì «type === typePx» bỏ qua ⇒ cột Loại phòng về 116 px, «Tổng» rời mép phải).
   */
  private unbindGrid(): void {
    this.gridObserver?.disconnect();
    this.gridObserver = null;
    this.gridFrame = null;
    this.fillerPx = 0;
    this.typePx = GRID_LEFT_COLS[3].width;
  }

  /**
   * Hàng đệm = chiều cao host − thanh cuộn ngang − (bảng − hàng đệm hiện tại); cột «Loại phòng» = typeColumnWidth(bề ngang khung, số đêm). Đặt qua biến CSS lên host
   * (--rv-filler-h · --rv-type-w — không qua lượt kiểm thay đổi). Chỉ ghi khi số đổi ⇒ không vòng lặp đo.
   */
  private fitGrid(): void {
    const host = this.gridHost;
    const frame = this.gridFrame;
    const table = frame?.querySelector('table');
    if (!host || !frame || !table) return;
    // #114 mục 6: khung HẸP (không còn ≥ 2 đêm trọn khi dính cả 4 cột tiền) ⇒ chỉ «Tổng» dính; đổi ngưỡng ⇒ dựng lại cột (thứ tự nhóm cuối) trong vùng Angular (ResizeObserver chạy ngoài zone)
    const end = gridStickyEnd(frame.clientWidth, this.timesWidth);
    if (end !== this.gridStickyEnd) this.zone.run(() => { this.gridStickyEnd = end; this.buildGridColumns(); this.cdr.markForCheck(); });
    const type = typeColumnWidth(frame.clientWidth, this.shownCols.length, this.nightWidth, end, this.timesWidth);   // #121: khung hẹp dồn phần lẻ cho «Loại phòng» — không cột tiền nào bị che dở
    if (type !== this.typePx) { this.typePx = type; host.style.setProperty('--rv-type-w', `${type}px`); }
    const bar = frame.offsetHeight - frame.clientHeight;
    const filler = Math.max(0, Math.floor(host.clientHeight - bar - (table.offsetHeight - this.fillerPx)));
    if (filler !== this.fillerPx) { this.fillerPx = filler; host.style.setProperty('--rv-filler-h', `${filler}px`); }
  }

  /**
   * Cuộn ngang để cột HÔM NAY lọt tầm nhìn ngay sau khối dính (todayScrollLeft — khối dính trái = 5 cột thuộc tính với «Loại phòng» đang rộng {@link typePx}; nhóm phải 4 cột tiền — #113).
   * #118: tính trên CỘT ĐANG VẼ ({@link shownCols}) ⇒ chế độ «hôm nay» (một cột) luôn về đầu lưới; chỉ chế độ «tất cả» mới thật sự cuộn tới hôm nay (DT-14).
   */
  private scrollToToday(): void {
    this.scrollPending = false;
    const frame = this.gridFrame;
    if (!frame) return;
    const sys = dayKey(this.grid?.systemDate ?? this.systemDate);
    const block = GRID_ROOM_WIDTH - GRID_LEFT_COLS[3].width + this.typePx;
    frame.scrollLeft = todayScrollLeft(this.shownCols.findIndex((n) => n.day === sys), this.shownCols.length, frame.clientWidth, block, stickyEndWidth(this.gridStickyEnd), this.timesWidth);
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

  /** Số dư Folio ở dải đầu — CÙNG hàm với cột «Tổng» của danh sách (= số dư Folio theo Transaction, decisions #94.6): &gt; 0 warn «Khách còn nợ» · &lt; 0 success «−» «Khách đang dư» · 0 muted. */
  get balanceShown() { return totalView(this.moneyFailed ? null : this.moneySummary?.balance ?? 0); }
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

  // ───────────── Lưới phòng-đơn × đêm (2.4.2) ─────────────

  /**
   * Cột lưới sinh từ `nights` của trang: 5 cột thuộc tính (khối dính `[stickyStart]=5` của lõi) · mỗi đêm 110 px · nhóm dính PHẢI 4 cột tiền (`[stickyEnd]=4` — #113, dev CHỐT 2026-12-05)
   * «Tổng» 130 → «Tiền DV» 96 → «Đã TT» 96 → «Số dư Folio» 112 (#111 chuyển từ khối trái sang); tiêu đề ngắn + `headerTooltip` giải nghĩa (lõi).
   * V2-7 (UI-06-01-18): «Loại phòng» nhận PHẦN DƯ (biến --rv-type-w do màn đo, tối thiểu 116 px) ⇒ nhóm phải sát đêm cuối và vẫn sát mép phải.
   * V2-8: tiêu đề cột HÔM NAY tô bằng `headerClass` + chú thích `headerTooltip` của lõi (thay gắn lớp lên <th> sau khi vẽ — GAP-5 cũ). #121: nền trung tính, thêm cột «Nhận / Trả» sau «Khách».
   */
  private buildGridColumns(): void {
    const sys = dayKey(this.grid?.systemDate ?? this.systemDate);
    const days = (this.grid?.nights ?? []).map((n) => dayKey(n)).filter((d): d is string => !!d);
    const pick = shownNights(days, sys, this.allNights);   // #118: «hôm nay» (mặc định) = MỘT cột đêm của ngày hệ thống · «tất cả» = mọi đêm
    this.nightNote = pick.outside;
    this.nightCols = days.map((day) => {
      const dow = new Date(+day.slice(0, 4), +day.slice(5, 7) - 1, +day.slice(8, 10)).getDay();
      const head = day === sys ? (this.allNights ? 'reservation.grid.nightToday' : 'reservation.grid.todayHead') : 'reservation.grid.night';   // đêm ngoài kỳ ở chế độ «hôm nay» ghi NGÀY THẬT, không «Hôm nay»
      return { key: `n:${day}`, day, today: day === sys, label: { key: head, params: { dow: this.translate.instant(`reservation.grid.dow.${dow}`), day: dayShort(day) } } };
    });
    this.shownCols = this.nightCols.filter((n) => pick.days.includes(n.day));
    // Đơn MỘT phòng-đơn: không hàng lọc trong cột (không có gì để lọc — dev CHỐT 2026-12-11); chưa biết tổng ⇒ giữ
    const single = (this.counts?.total ?? this.roomsTotal) === 1 && !this.gridFindOn;
    const grouped = !!this.groupedByType;
    this.gridColumns = [
      // Vòng 6 (dev): thuộc tính phòng-đơn là CỘT riêng thẳng hàng; V2-8: dính trái thành MỘT khối bằng [stickyStart] của lõi (5 cột — #113 chuyển «Còn thiếu» sang phải) (lõi đo bề rộng lúc chạy)
      { key: 'sel', label: 'reservation.grid.colSelect', hideLabel: true, width: `${GRID_LEFT_COLS[0].width}px`, align: 'center' },
      { key: 'room', label: 'reservation.grid.colRoom', width: grouped ? `calc(${GRID_LEFT_COLS[1].width}px + var(--rv-type-w, ${GRID_LEFT_COLS[3].width}px))` : `${GRID_LEFT_COLS[1].width}px`, find: single ? undefined : { ...findText({ placeholder: 'reservation.grid.findRoom', maxLength: RESERVATION_KEYWORD_MAX }), param: 'roomCode' } },   // #114: lọc trong cột
      { key: 'status', label: 'reservation.grid.colStatus', width: `${GRID_LEFT_COLS[2].width}px` },
      ...(grouped ? [] : [{ key: 'type', label: 'reservation.grid.colType', width: `var(--rv-type-w, ${GRID_LEFT_COLS[3].width}px)`, ellipsis: true, value: (row) => row.typeName || null, find: single ? undefined : this.typeFind } as SimpleTableColumn<PriceRowView>]),   // V2-7: nhận phần dư · #114 ô chọn · #151: đơn nhiều loại ⇒ bỏ, cột «Phòng» nhận phần dư
      { key: 'guests', label: 'reservation.grid.colGuests', width: `${GRID_LEFT_COLS[4].width}px`, align: 'end' },   // số «0/2» ⇒ canh phải · #114b: KHÔNG ô lọc (cột hiện số) — tên khách tìm ở hàng công cụ
      ...(this.editing ? [] : [{ key: 'times', label: 'reservation.grid.colTimes', width: `${GRID_TIMES_WIDTH}px` }]),   // #149: DÍNH cùng khối trái (stickyStart 6) ⇒ vạch mép nằm trước các cột giá · #121c: ẩn khi Sửa giá để nhường chỗ cho các đêm
      ...this.shownCols.map((n): SimpleTableColumn<PriceRowView> => ({
        key: n.key, label: n.label, type: 'number', decimals: 0, width: `${this.nightWidth}px`,
        ...(n.today ? { headerClass: 'g-simple-table__tone--muted', headerTooltip: 'reservation.grid.todayTip' } : {}),
        value: (row) => row.cells[n.day]?.price ?? null,
        // #121: cột HÔM NAY nền trung tính ở chế độ xem (dòng đang chọn để trống cho tông primary của dòng hiện qua; đã ghi / giá tay còn icon); đang Sửa giá giữ tông của ô (khoá / nháp / đã chọn).
        cellTone: (_v, row) => (row.filler ? null : n.today && !this.editing ? (row.selected ? null : 'muted') : row.cells[n.day] ? row.cells[n.day].tone : row.hourly ? null : 'muted'),   // #121c: đêm CÓ ở mà giá bảng ⇒ trắng; xám chỉ cho ngày ngoài lưu trú
      })),
      // Nhóm dính PHẢI «Tiền DV → Tiền thanh toán → Còn thiếu» (#145: bỏ cột «Tổng»); ba cột căn phải, chỉ đọc (cả khi Sửa giá), hàng «Tổng theo đêm» không có khoá ⇒ ô trống (lõi)
      { key: 'service', label: 'reservation.grid.colService', width: `${GRID_END_COLS[0].width}px`, align: 'end', headerTooltip: 'reservation.grid.colServiceTip' },
      { key: 'paid', label: 'reservation.grid.colPaid', width: `${GRID_END_COLS[1].width}px`, align: 'end', headerTooltip: 'reservation.grid.colPaidTip' },
      { key: 'folio', label: 'reservation.grid.colDue', width: `${GRID_END_COLS[2].width}px`, align: 'end', headerTooltip: 'reservation.grid.colDueTip' },   // #111 mục 9 — chuyển từ khối trái
    ];
    this.refreshGrid();
  }

  /** Dựng lại các dòng lưới (mảng MỚI ⇒ bảng OnPush của lõi vẽ lại tông ô / dòng) + hàng tổng theo nháp. Gọi sau mọi đổi dữ liệu / chọn / nháp. */
  refreshGrid(): void {
    const grid = this.grid;
    if (!grid) { this.rowViews = []; this.gridRows = []; this.gridFooter = null; this.legend = []; this.stayInfo = this.buildStayInfo(); return; }
    const sys = dayKey(grid.systemDate ?? this.systemDate);
    const byId = new Map(this.rooms.map((r) => [r.id, r] as const));
    this.rowViews = grid.rows.map((row) => this.rowView(row, byId.get(row.reservationRoomId) ?? this.knownRooms.get(row.reservationRoomId) ?? null, sys));
    const typeIds = this.groupedByType ? this.roomTypeItems.map((x) => x.id) : [];
    const shown = groupByRoomType(this.rowViews, typeIds, (typeId, members): PriceRowView => {
      const type = members[0].typeName || '—';
      return { ...FILLER_ROW, id: -1000 - typeId, group: { type, title: this.translate.instant('reservation.grid.groupTitle', { type, n: members.length }), rooms: members.map((x) => x.room) } };
    });
    this.gridRows = shown.length ? [...shown, FILLER_ROW] : [];
    const foot = footerWith(grid, this.drafts);
    const footer: Record<string, number | null> = {};
    for (const n of this.shownCols) footer[n.key] = foot.byDay[n.day] ?? 0;   // #118: hàng «Tổng theo đêm» chỉ còn ô của cột ĐANG VẼ
    this.gridFooter = grid.rows.length ? footer : null;
    const shownDays = this.shownCols.map((n) => n.day);
    this.legend = legendKeys(grid.rows, shownDays, this.allNights ? undefined : shownDays);   // #118: «hôm nay» ⇒ chú giải chỉ nói về cột đang vẽ
    this.headerCache = null;
    this.stayInfo = this.buildStayInfo();
  }

  /** Một dòng lưới đã dựng. */
  private rowView(row: ReservationPriceGridRowDTO, room: ReservationRoomDTO | null, sys: string | null): PriceRowView {
    const cells: Record<string, PriceCellView> = {};
    for (const cell of row.cells) {
      const day = dayKey(cell.date);
      if (!day) continue;
      const key = cellKey(row.reservationRoomId, day);
      const lock = lockOf(row, cell);
      const draft = lock === null ? (this.drafts.get(key) ?? null) : null;
      const picked = this.editing && this.picked.has(key);
      const editable = lock === null && this.editing;
      const manual = draft ? draft.manual : cell.isManual;
      const past = !!sys && day < sys && !cell.isPosted;
      let tone: SimpleTableCellTone | null = cell.isPosted ? 'success' : manual ? 'primary' : null;
      let icon: string | null = cell.isPosted ? 'check_circle' : manual ? 'edit' : null;
      const tipParts: string[] = [this.translate.instant(cell.isPosted ? 'reservation.price.tip.posted' : cell.isManual ? 'reservation.price.tip.manual' : 'reservation.price.tip.rate')];
      if (this.editing && lock !== null) {
        tone = 'muted';
        icon = 'lock';
        const lt = lockText(lock, day, sys);
        tipParts.unshift(this.translate.instant(`reservation.price.lock.${lt.code}`, lt.params));
      } else if (draft) {
        tone = picked ? 'info' : 'warn';
        icon = 'edit_note';
        tipParts.unshift(this.translate.instant(draft.manual ? 'reservation.price.tip.draftManual' : 'reservation.price.tip.draftRate', { old: this.money(cell.price), now: this.money(draft.price) }));
      } else if (picked) {
        tone = 'info';
      }
      const sr = [picked ? this.translate.instant('reservation.price.sr.picked') : '', draft ? this.translate.instant('reservation.price.sr.draft') : '',
        this.editing && lock !== null ? this.translate.instant('reservation.price.sr.locked') : '', cell.isPosted ? this.translate.instant('reservation.price.sr.posted') : '',
        manual && !cell.isPosted ? this.translate.instant('reservation.price.sr.manual') : ''].filter((x) => x).join(', ');
      cells[day] = {
        key, day, price: draft ? draft.price : cell.price, savedPrice: cell.price, tone, icon, tip: tipParts.join(' · '), srText: sr,
        editable, lockCode: lock, draft, picked, past,
      };
    }
    const hourly = row.rentalType === 1;
    // #113 mục 3: «Tiền DV» / «Tiền thanh toán» — thứ tự nguồn: lưới giá trước, phòng-đơn sau; số 0 / không số mờ; chỉ đọc, bấm số không mở gì (bấm dòng vẫn chọn phòng-đơn như mọi ô)
    const money = roomMoneyColumns(row, room, { money: (v) => this.money(v) });
    // #147: cột «Còn thiếu» = DV − đã trả THEO PHÒNG (phòng đính vào dịch vụ và khoản trả); dòng «Folio» của bảng điều khiển phải vẫn là số dư Folio thật
    const folio = money.balance;
    const folioTone = folioColumnTone(folio);
    const hours = Math.max(0, Math.round((Date.parse(row.checkOutTime) - Date.parse(row.checkInTime)) / 3_600_000));
    return {
      id: row.reservationRoomId, grid: row, room, cells,
      label: row.roomCode ? this.roomCodeText(row.roomCode) : this.translate.instant('reservation.room.unassigned'), statusText: this.statusText(row.status), statusTone: this.statusTone(row.status),
      statusIcon: this.statusIcon(row.status), hourly, hourlyText: hourly ? this.translate.instant('reservation.grid.hourly', { n: hours }) : '', selected: !this.editing && this.selected?.id === row.reservationRoomId,
      typeName: row.roomTypeName ?? room?.roomTypeName ?? '',
      folioText: this.money(folio), folioClass: folioTone ? `g-text--${folioTone}` : 'g-text--muted',
      serviceText: money.service.text, serviceClass: money.service.cls, paidText: money.paid.text, paidClass: money.paid.cls,
      timeIn: this.timeCell('In', room?.checkInTime ?? row.checkInTime, room?.actualCheckInTime),
      timeOut: this.timeCell('Out', room?.checkOutTime ?? row.checkOutTime, room?.actualCheckOutTime),
      ...this.roomTexts(row, room, hourly ? this.translate.instant('reservation.grid.hourly', { n: hours }) : ''),
    };
  }

  /** #121: một dòng cột «Nhận / Trả» (giờ thực của SearchRooms; thiếu phòng-đơn thì giờ của dòng lưới). */
  private timeCell(kind: 'In' | 'Out', planned: string, actual: string | null | undefined): GridTimeCell {
    return gridTimeCell(kind, planned, actual, { t: (key, params) => this.translate.instant(key, params), stamp: (value, pattern) => formatDateTime(value, pattern) });
  }

  /** Chữ MỘT dòng của ô Phòng-đơn: loại · khách/sức chứa (· thuê giờ) — KHÔNG mã phòng-đơn nội bộ (dev chốt vòng 4); tooltip = mã phòng · trạng thái · chữ đủ (+ «chưa có khách»). */
  private roomTexts(row: ReservationPriceGridRowDTO, room: ReservationRoomDTO | null, hourlyText: string): { subText: string; roomTip: string; noGuest: boolean; guestsText: string } {
    const guests = room ? `${room.guestCount}/${room.adults + room.childrens}` : '';
    const noGuest = !!room && !room.isNonLodging && room.guestCount === 0;   // hội trường không bắt có khách (R-06-05-32)
    const subText = [row.roomTypeName ?? room?.roomTypeName ?? '', hourlyText].filter((x) => !!x).join(' · ');
    const label = row.roomCode ? this.roomCodeText(row.roomCode) : this.translate.instant('reservation.grid.unassigned');
    const roomTip = [label, this.statusText(row.status), subText, guests, noGuest ? this.translate.instant('reservation.grid.noGuestTip') : ''].filter((x) => !!x).join(' · ');
    return { subText, roomTip, noGuest, guestsText: guests };
  }

  /** Bấm dòng (chế độ xem) ⇒ chọn phòng-đơn; đang sửa giá thì bấm ô / tên phòng đã xử lý riêng. */
  onRowClick(row: PriceRowView): void {
    if (this.editing || row.filler || this.roomsLoading) return;   // #113 mục 12: lưới cũ đang chờ thay ⇒ không chọn
    const room = row.room ?? this.knownRooms.get(row.id) ?? null;
    if (room && room.id !== this.selected?.id) this.select(room);
  }

  /** Nút tên phòng ở ô Phòng-đơn (điểm vào bàn phím): xem ⇒ chọn dòng; sửa giá ⇒ chọn mọi đêm sửa được của dòng (Ctrl / Shift = cộng dồn). */
  onRoomCell(row: PriceRowView, event: MouseEvent | KeyboardEvent): void {
    event.stopPropagation();
    if (!this.editing) { this.onRowClick(row); return; }
    this.takePick(pickRow(this.grid, this.picked, row.id, event.ctrlKey || event.shiftKey || event.metaKey));
  }

  /** Bấm ô đêm khi sửa giá: chọn MỘT ô (Ctrl / Shift = thêm / bớt); ô khoá không chọn được ⇒ lý do vào «Đêm không sửa được». */
  onCellClick(row: PriceRowView, day: string, event: MouseEvent): void {
    if (!this.editing) return;
    event.stopPropagation();
    const additive = event.ctrlKey || event.shiftKey || event.metaKey;
    const key = cellKey(row.id, day);
    if (!additive && this.picked.size === 1 && this.picked.has(key)) return;   // bấm lại ô đang gõ: giữ
    this.takePick(pickCell(this.grid, this.picked, key, additive));
  }

  /** «Chọn cả đêm» (lõi chưa cho bấm tiêu đề cột — GAP-5): mọi dòng sửa được của đêm. */
  pickNight(day: string, event: MouseEvent): void {
    if (!this.editing) return;
    this.takePick(pickColumn(this.grid, this.picked, day, event.ctrlKey || event.shiftKey || event.metaKey));
  }

  /** Bỏ chọn mọi ô. */
  clearPick(): void { this.picked = new Set<string>(); this.refreshGrid(); }

  /** Áp kết quả chọn + ghi đêm khoá đã chạm. */
  private takePick(result: PickResult): void {
    this.picked = result.picked;
    for (const s of result.skipped) {
      const line = this.skipLine(s.key, s.code);
      if (!this.skippedLines.includes(line)) this.skippedLines = [...this.skippedLines, line];
    }
    const prices = [...this.picked].map((k) => this.priceOfKey(k)).filter((p): p is number => p !== null);
    if (prices.length && new Set(prices).size === 1) this.applyForm.controls.price.setValue(prices[0], { emitEvent: false });
    this.refreshGrid();
    this.cdr.markForCheck();
  }

  /** «P.301 07/12 — Đã ghi tiền phòng …» cho danh sách đêm khoá. */
  private skipLine(key: string, code: string): string {
    const [id, day] = key.split('|');
    const row = this.grid?.rows.find((r) => r.reservationRoomId === Number(id));
    const label = this.roomRefText(row?.roomCode, id);
    const lt = lockText(code, day || '', this.systemDate);
    return `${label}${day ? ' ' + dayShort(day) : ''} — ${this.translate.instant(`reservation.price.lock.${lt.code}`, lt.params)}`;
  }

  /** Giá đang hiện của ô theo khoá (nháp thắng). */
  private priceOfKey(key: string): number | null {
    const p = parseCellKey(key);
    const row = p ? this.grid?.rows.find((r) => r.reservationRoomId === p.reservationRoomId) : undefined;
    const cell = row && p ? cellOf(row, p.day) : undefined;
    return cell ? (this.drafts.get(key)?.price ?? cell.price) : null;
  }

  /** «Giá hiện tại» của các ô đang chọn: một giá hoặc «min – max». */
  get pickedPriceText(): string {
    const prices = [...this.picked].map((k) => this.priceOfKey(k)).filter((p): p is number => p !== null);
    if (!prices.length) return '—';
    const min = Math.min(...prices);
    const max = Math.max(...prices);
    return min === max ? this.money(min) : `${this.money(min)} – ${this.money(max)}`;
  }

  /** Danh sách ngắn các ô đang chọn «P.301 07/12, …» (≤ 8). */
  get pickedNames(): string {
    const names = [...this.picked].sort().slice(0, 8).map((k) => {
      const p = parseCellKey(k);
      const row = p ? this.grid?.rows.find((r) => r.reservationRoomId === p.reservationRoomId) : undefined;
      return p ? `${this.roomRefText(row?.roomCode, p.reservationRoomId)} ${dayShort(p.day)}` : k;
    });
    return names.join(', ') + (this.picked.size > 8 ? ', …' : '');
  }

  // ───────────── Chế độ «Sửa giá» (2.4.5 — quyền EditRoomPrice) ─────────────

  /** Có quyền sửa giá theo đêm (M06-F04-EDIT_ROOM_PRICE, sso-121). */
  get priceEditPermitted(): boolean { return this.hasRole(this.data.roleKey.EditRoomPrice); }

  /**
   * Nút «Sửa giá»: có quyền, đơn không chỉ xem, trang có ít nhất một ô sửa được (đêm thuê ngày chưa khoá).
   * #118 (dev CHỐT 2026-12-06): CHỈ khi đang xem MỌI đêm (`nightsToggle.all`) — chế độ «hôm nay» không hiện, và `startEdit` (điểm vào duy nhất) tự chặn theo getter này; lưới chỉ có 1 đêm
   * thì «hôm nay» = «tất cả» ⇒ vẫn sửa được (không ngõ cụt).
   */
  get priceEditVisible(): boolean { return !this.editing && this.nightsToggle.all && priceEditAllowed({ permitted: this.priceEditPermitted, readOnly: this.readOnly, grid: this.grid }); }

  /** #118: bề rộng cột đêm theo chế độ — «hôm nay» (một cột, nhãn dài «Hôm nay · T3 01/12») rộng hơn {@link GRID_NIGHT_WIDTH}; dùng cho cột + phần dư của «Loại phòng». */
  get nightWidth(): number { return this.allNights ? GRID_NIGHT_WIDTH : GRID_TODAY_WIDTH; }

  /** #121c: bề rộng cột «Nhận / Trả» đang vẽ — đang Sửa giá thì ẩn cột (0). */
  get timesWidth(): number { return this.editing ? 0 : GRID_TIMES_WIDTH; }

  /** #118: chế độ lưới theo số đêm — `all` (đang thấy mọi đêm) và `canToggle` (có nút «Xem tất cả lược đồ giá» / «Chỉ xem hôm nay»; lưới ≤ 1 đêm không có). */
  get nightsToggle(): { all: boolean; canToggle: boolean } { return nightsView(this.nightCols.length, this.allNights); }

  /**
   * #118: «Xem tất cả lược đồ giá» ⇄ «Chỉ xem hôm nay». Đang Sửa giá ⇒ KHÓA (không thu gọn khi đang sửa dở; nút còn nằm trong hàng công cụ mà dải hướng dẫn đang thay chỗ). Dựng lại cột rồi đo
   * lại + cuộn: «tất cả» ⇒ tới hôm nay (DT-14), «hôm nay» ⇒ đầu lưới. Chỉ đổi cách NHÌN — không gọi API, không đổi dữ liệu / nháp.
   */
  toggleNights(): void {
    if (this.editing || !this.nightsToggle.canToggle) return;
    this.allNights = !this.allNights;
    this.buildGridColumns();
    this.scrollPending = true;
    if (this.gridFrame) setTimeout(() => { this.fitGrid(); this.scrollToToday(); }, 0);
    this.cdr.markForCheck();
  }

  /** Tóm tắt thanh lưu (n đêm · m phòng · chênh lệch · tổng trang mới). */
  get summary(): { nights: number; rooms: number; diff: number; newTotal: number } { return draftSummary(this.grid, this.drafts); }

  /** «Lưu giá…» khoá: khách sạn đổi · chưa có nháp · còn ô nhập sai. */
  get saveOpenBlocked(): boolean { return this.hotelChanged || this.summary.nights === 0 || this.badCells.size > 0; }

  /** Bật Sửa giá: chốt ngày hệ thống, dựng ô nhập trong lưới (≤ PRICE_INLINE_MAX), khoá chọn lô / phân trang / chip. */
  startEdit(): void {
    if (!this.priceEditVisible) return;
    this.editing = true;
    this.editDate = dayKey(this.grid?.systemDate ?? this.systemDate);
    this.drafts = new Map();
    this.picked = new Set();
    this.skippedLines = [];
    this.badCells = new Set();
    this.applyForm.reset({ price: null });
    this.buildPriceControls();
    this.syncCloseGuard();
    this.applyGridMode();
  }

  /** Vào / ra Sửa giá đổi bộ cột (cột «Nhận / Trả») ⇒ dựng lại cột (gồm cả dòng), đo lại bề rộng và bù chỗ cuộn ngang để các đêm đang xem đứng yên. */
  private applyGridMode(): void {
    const frame = this.gridFrame;
    const left = frame?.scrollLeft ?? 0;
    const shift = this.editing ? -GRID_TIMES_WIDTH : GRID_TIMES_WIDTH;
    this.buildGridColumns();
    if (frame) setTimeout(() => { this.fitGrid(); frame.scrollLeft = left > 0 ? Math.max(0, left + shift) : 0; }, 0);
    this.cdr.markForCheck();
  }

  /** Mỗi ô sửa được một FormControl (validator: nguyên đồng 0..PRICE_MAX); gõ ⇒ nháp giá tay; gõ lại đúng giá cũ ⇒ bỏ nháp. */
  private buildPriceControls(): void {
    this.priceSubs.unsubscribe();
    this.priceSubs = new Subscription();
    const keys = editableKeys(this.grid);
    this.inlineInputs = keys.length > 0 && keys.length <= PRICE_INLINE_MAX;
    const controls: Record<string, FormControl<number | null>> = {};
    if (this.inlineInputs) {
      for (const key of keys) {
        const control = new FormControl<number | null>(this.priceOfKey(key), [(c: AbstractControl): ValidationErrors | null => (c.value === null || priceValid(c.value) ? null : { priceInvalid: { messageKey: 'reservation.price.invalid' } })]);
        controls[key] = control;
        this.priceSubs.add(control.valueChanges.subscribe(() => this.onInlinePrice(key, control)));
      }
    }
    this.priceForm = new FormGroup(controls);
    const options: Record<string, ControlOptions> = {};
    for (const key of Object.keys(controls)) options[key] = new ControlOptions({ form: this.priceForm, key, min: 0, max: PRICE_MAX });
    this.priceOptions = options;
  }

  /** Một lần gõ ô giá trong lưới: sai ⇒ đánh dấu ô (viền đỏ, khoá Lưu), GIỮ nháp trước; trống ⇒ bỏ nháp; đúng ⇒ nháp (bằng giá cũ ⇒ bỏ nháp). */
  private onInlinePrice(key: string, control: AbstractControl): void {
    const errors = control.errors;
    const value = control.value;
    const bad = new Set(this.badCells);
    if (errors && Object.keys(errors).length > 0) {
      bad.add(key);
    } else {
      bad.delete(key);
      if (value === null || value === undefined || value === '') { const next = new Map(this.drafts); next.delete(key); this.drafts = next; } else this.drafts = setCellPrice(this.grid, this.drafts, key, value);
    }
    this.badCells = bad;
    this.syncCloseGuard();
    this.refreshGrid();
    this.cdr.markForCheck();
  }

  /** Đặt lại giá trị ô nhập theo nháp (sau Áp / Tra lại / Huỷ) — không phát sự kiện gõ. */
  private syncInlineValues(): void {
    for (const [key, control] of Object.entries(this.priceForm.controls)) control.setValue(this.priceOfKey(key), { emitEvent: false });
  }

  /** «Áp cho n đêm»: giá tay cho mọi ô đang chọn (ô khoá đã bị loại khi chọn). Giá sai ⇒ lỗi đỏ trên ô «Giá mới». */
  applyToPicked(): void {
    const control = this.applyForm.controls.price;
    control.markAsTouched();
    if (!this.editing || this.picked.size === 0 || control.invalid || !priceValid(control.value)) return;
    this.drafts = applyPrice(this.grid, this.drafts, this.picked, control.value);
    for (const k of this.picked) this.badCells.delete(k);
    this.syncInlineValues();
    this.syncCloseGuard();
    this.refreshGrid();
  }

  /** «Tra lại bảng giá»: xem trước ở máy chủ (price null) cho các ô đang chọn ⇒ nháp = giá bảng giá theo nhóm nguồn khách hiện tại; đêm thiếu giá / bị loại ⇒ liệt kê. */
  async rateToPicked(): Promise<void> {
    if (!this.editing || this.picked.size === 0 || this.rateBusy || this.hotelChanged) return;
    this.rateBusy = true;
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.previewRoomPrices(ratePreviewPayload(this.data.id, this.grid, this.picked)));
      if (this.hotelChanged || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID)) || !this.editing) return;
      const outcome = this.responseAdapter.mutation(res);
      const dto = this.responseAdapter.payload<ReservationRoomPricesResultDTO>(res);
      if (outcome.ok && dto) this.drafts = applyRateChanges(this.grid, this.drafts, dto.changes);
      for (const e of [...(dto?.excluded ?? []), ...(dto?.missingRate ?? [])]) {
        const day = dayKey(e.date);
        const line = `${this.roomRefText(e.roomCode, e.reservationRoomId)}${day ? ' ' + dayShort(day) : ''} — ${e.message || e.reason}`;
        if (!this.skippedLines.includes(line)) this.skippedLines = [...this.skippedLines, line];
      }
      if (!outcome.ok) this.gSnack.warn({ title: outcome.message || this.translate.instant('reservation.price.previewFailed'), duration: 6000 });
      this.syncInlineValues();
      this.syncCloseGuard();
      this.refreshGrid();
    } catch {
      this.gSnack.warn({ title: this.translate.instant('reservation.price.previewFailed') });
    } finally {
      this.rateBusy = false;
      this.cdr.markForCheck();
    }
  }

  /** «Huỷ thay đổi»: còn nháp ⇒ hỏi «Bỏ n thay đổi giá chưa lưu?» (confirmDiscard của lõi) rồi thoát chế độ. */
  async cancelEdit(): Promise<void> {
    if (!this.editing) return;
    if (this.drafts.size > 0 && !(await this.confirmDropDrafts())) return;
    this.exitEdit();
  }

  /** Thoát chế độ Sửa giá (bỏ nháp, ô nhập, chọn ô). */
  private exitEdit(): void {
    this.editing = false;
    this.drafts = new Map();
    this.picked = new Set();
    this.skippedLines = [];
    this.badCells = new Set();
    this.priceSubs.unsubscribe();
    this.priceSubs = new Subscription();
    this.priceForm = new FormGroup({});
    this.priceOptions = {};
    this.syncCloseGuard();
    this.applyGridMode();
  }

  /** Hỏi bỏ nháp (một hộp mỗi lúc — UNSAVED_CHANGES_DIALOG_ID). */
  private async confirmDropDrafts(): Promise<boolean> {
    const n = this.drafts.size;
    return !!(await firstValueFrom(confirmDiscard(this.dialog, this.translate, { message: this.translate.instant('reservation.price.discard', { n }) })));
  }

  /** × đầu hộp ([canClose]): còn nháp giá ⇒ hỏi trước khi đóng. */
  readonly canCloseDialog = async (): Promise<boolean> => (this.editing && this.drafts.size > 0 ? this.confirmDropDrafts() : true);

  /** Còn nháp ⇒ Esc / bấm nền KHÔNG đóng hộp (chỉ × — có hỏi). */
  private syncCloseGuard(): void {
    if (this.dialogRef) this.dialogRef.disableClose = this.editing && this.drafts.size > 0;
  }

  /** Nạp lại lưới khi đang sửa (sau ERR-STATE / lưu trùng ở nơi khác): giữ nháp còn hợp lệ, dựng lại ô nhập. */
  private resyncEdit(): void {
    this.drafts = pruneDrafts(this.grid, this.drafts);
    const keys = new Set(editableKeys(this.grid));
    this.picked = new Set([...this.picked].filter((k) => keys.has(k)));
    this.buildPriceControls();
    this.syncCloseGuard();
  }

  /** «Lưu giá…» ⇒ hộp «Lưu giá theo đêm» (dialog-md, xem trước + lý do); lưu xong ⇒ thoát chế độ, nạp lại lưới + dải đầu + Lịch sử. */
  openSave(): void {
    if (!this.editing || this.saveOpenBlocked || !this.grid) return;
    const ref = this.dialog.open(ReservationPriceSaveComponent, {
      data: {
        modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.afterPriceWrite(),
        reservationId: this.data.id, grid: this.grid, drafts: new Map(this.drafts), expectedDate: this.editDate, skipped: [...this.skippedLines],
      },
      autoFocus: false, panelClass: ['dialog-md'], disableClose: true,
    });
    ref.afterClosed().subscribe((result: ReservationPriceSaveResult | undefined) => {
      if (this.destroyed) return;
      if (result?.kind === 'saved') {
        this.exitEdit();
        this.changed();
      } else if (result?.kind === 'stale') {
        this.gSnack.warn({ title: result.message || this.translate.instant('reservation.price.stale'), duration: 6000 });
        this.afterPriceWrite();
      }
      this.cdr.markForCheck();
    });
  }

  /** Sau lệnh giá bị từ chối vì dữ liệu cũ / kết quả cũ: nạp lại trang lưới (giữ nháp còn hợp lệ) + tiền + Lịch sử. */
  private afterPriceWrite(): void {
    if (this.hotelChanged) return;
    const turn = this.roleContext.currentDepartment;
    this.logVersion++;
    this.loadRooms(turn, this.roomsPage, 'write');
    this.loadMoney(turn);
  }

  // ───────────── Bảng điều khiển phòng đang chọn (2.4.4) ─────────────

  /** Dòng phụ bảng điều khiển «loại · Tầng 2» — KHÔNG mã phòng-đơn nội bộ (dev chốt vòng 6); tên tầng đã có chữ «Tầng» thì không ghép thêm (floorLabel). */
  get panelSub(): string {
    const r = this.selected;
    if (!r) return '';
    const floor = floorLabel(r.floorName, this.translate.instant('reservation.panel.floorPrefix'));
    return [r.roomTypeName, floor].filter((x) => !!x).join(' · ');
  }

  /**
   * Thao tác của phòng-đơn đang chọn: MỘT nút chính THEO ĐIỀU KIỆN + nút phụ vừa MỘT hàng + menu ⋮ (vòng 7 — giữ mảng khi không đổi).
   * Check-in bị chặn vì lý do máy khách biết (checkInBlock) ⇒ hiện nhưng khoá, tooltip = lý do (CÙNG câu với dòng cảnh báo); «Khách mới» lên làm chính khi chưa có khách.
   */
  get roomPlan(): RoomActionPlan {
    const room = this.selected;
    if (!room) return { primary: null, secondary: [], menu: [], disabled: {} };
    const can = (op: RoomOp) => this.roomOpAllowed(op, room);
    const stop = this.checkInStop(room);
    const key = [room.id, room.status, room.roomId ?? 0, this.systemDate, this.readOnly, this.editing, stop?.reason ?? '', this.translate.currentLang,
      ...(['assign', 'reassign', 'checkIn', 'checkOut', 'move', 'editRoom', 'roomType', 'cancel', 'noShow', 'undo', 'folio', 'guestNew'] as RoomOp[]).map(can)].join('|');
    if (this.planCache?.key === key) return this.planCache.plan;
    const plan = this.editing ? { primary: null, secondary: [], menu: [], disabled: {} }
      : fitPanelActions(roomActionPlan(room, can, (op) => (op === 'checkIn' ? stop : null)), (op) => this.opLabel(op, room));
    this.planCache = { key, plan };
    return plan;
  }

  /** Lý do chặn Check-in máy khách biết (đơn tạm giữ · ngày nhận ≠ ngày hệ thống · chưa có khách · thiếu giấy tờ) + thao tác gỡ; khách lấy từ danh sách đã nạp, chưa nạp ⇒ số khách của dòng. */
  private checkInStop(room: ReservationRoomDTO): RoomOpBlock | null {
    const list = this.guests?.reservationRoomId === room.id ? this.guests : null;
    const present = list ? list.guests.filter((g) => !g.checkOutTime) : null;
    const kind = checkInBlock({
      isHold: !!this.reservation?.isHold, checkInDay: dayKey(room.checkInTime), systemDay: dayKey(this.systemDate),
      // Loại «Không lưu trú» (R-06-05-32): máy chủ không kiểm khách / giấy tờ ⇒ máy khách cũng không khoá nút Check-in vì hai lý do đó
      presentGuests: room.isNonLodging ? null : present ? present.length : (room.guestCount ?? null),
      missingDocs: room.isNonLodging || !present ? null : present.filter((g) => g.documentState === 'Missing').length,
    });
    if (!kind) return null;
    const t = (k: string, p?: object) => this.translate.instant(k, p);
    const reason = kind === 'noGuest' ? this.noGuestText(room)
      : kind === 'missingDoc' ? (list?.hint || t('reservation.panel.block.missingDoc'))
      : kind === 'date' ? t('reservation.panel.block.date', { day: dayShort(dayKey(room.checkInTime) ?? ''), sys: dayShort(dayKey(this.systemDate) ?? '') })
      : t('reservation.panel.block.hold');
    return { reason, fix: CHECK_IN_FIX[kind] };
  }

  /** MỘT câu «chưa có khách» cho cả dòng cảnh báo khu Khách và tooltip nút Check-in khoá (câu máy chủ trước, không có thì câu màn). */
  noGuestText(room: ReservationRoomDTO): string {
    // V2-10 (decisions #108): phòng-đơn Đã đặt ⇒ MỘT câu ngắn của màn «Phòng chưa có khách. Thêm ít nhất một khách để Check-in.» (không dùng câu dài của máy chủ); trạng thái khác ⇒ câu máy chủ nếu có
    if (room.status === RESERVATION_STATUS.Booked) return this.translate.instant('reservation.panel.noGuestBooked');
    const hint = this.guests?.reservationRoomId === room.id ? this.guests.hint : null;
    return hint || this.translate.instant('reservation.panel.noGuest');
  }

  /** Cảnh báo sức chứa có số thật «2 khách > sức chứa 1 (Standard đơn)» — sức chứa = `capacity` của GetRoomGuests (BE 2026-12-03); không có số ⇒ câu máy chủ. */
  get capacityText(): string {
    const room = this.selected;
    const list = this.guests;
    if (!room || !list?.capacityWarning || list.reservationRoomId !== room.id) return '';
    const facts = capacityFacts(list.capacity, list.guests.filter((g) => !g.checkOutTime).length, room.adults, room.childrens);
    return facts ? this.translate.instant('reservation.panel.capacity', { n: facts.guests, cap: facts.capacity, type: room.roomTypeName ? ` (${room.roomTypeName})` : '' }) : list.capacityWarning;
  }

  /** Thao tác hợp lệ theo trạng thái VÀ có quyền (thiếu quyền ⇒ ẩn) — MỘT chỗ ánh xạ sang hàm *Allowed. */
  roomOpAllowed(op: RoomOp, room: ReservationRoomDTO): boolean {
    switch (op) {
      case 'assign': return !room.roomId && this.assignAllowed(room);
      case 'reassign': return !!room.roomId && this.assignAllowed(room);
      case 'checkIn': return !!room.roomId && this.checkInAllowed(room);
      case 'checkOut': return this.checkOutAllowed(room);
      case 'move': return this.moveAllowed(room);
      case 'editRoom': return this.editRoomAllowed(room);
      case 'roomType': return this.roomTypeAllowed(room);
      case 'cancel': return this.cancelAllowed(room);
      case 'noShow': return this.noShowAllowed(room);
      case 'undo': return this.undoAllowed(room);
      case 'folio': return this.folioAllowed;
      case 'guestNew': return this.guestWriteAllowed(room);
    }
  }

  /** Chạy một thao tác phòng — gọi ĐÚNG hàm mở hộp cũ (giữ quyền / kích cỡ / disableClose). */
  runRoomOp(op: RoomOp, room: ReservationRoomDTO): void {
    switch (op) {
      case 'assign': case 'reassign': return this.assign(room);
      case 'checkIn': return this.checkIn(room);
      case 'checkOut': return this.openCheckOut(room);
      case 'move': return this.openMove(room);
      case 'editRoom': return this.openRoom('edit', room);
      case 'roomType': return this.openSensitive('roomType', room);
      case 'cancel': return this.openCancel('cancel', room);
      case 'noShow': return this.openCancel('noShow', room);
      case 'undo': return this.openUndo(room);
      case 'folio': return this.openFolio();
      case 'guestNew': return this.guestDialog('new');
    }
  }

  /** Icon của thao tác phòng. */
  opIcon(op: RoomOp): string { return ROOM_OP_UI[op].icon; }
  /** Nhãn thao tác phòng (Hoàn tác theo loại). */
  opLabel(op: RoomOp, room: ReservationRoomDTO | null): string {
    if (op === 'undo' && room) { const kind = canUndo(room, this.systemDate); if (kind) return this.translate.instant(`reservation.panel.undo.${kind}`); }
    return this.translate.instant(ROOM_OP_UI[op].label);
  }
  /** Thao tác nguy hiểm (Huỷ / NoShow) ⇒ chữ đỏ trong menu. */
  opDanger(op: RoomOp): boolean { return !!ROOM_OP_UI[op].danger; }
  /** Nút thao tác phòng đang chờ nạp trước khi mở hộp (Xếp lại = cùng hộp Xếp phòng). */
  opBusy(op: RoomOp): boolean { return this.opening !== null && (this.opening === op || (op === 'reassign' && this.opening === 'assign')); }

  /** Mục «Lưu trú» của bảng điều khiển (`ct-info layout="inline"` — V2-10) — dựng ở refreshGrid (mảng giữ nguyên giữa các vòng kiểm). */
  stayInfo: CtInfoOption[] = [];

  /** #121: chữ sau tiêu đề «Lưu trú» — «n đêm» (thuê giờ «n giờ»). */
  get staySpanText(): string {
    const r = this.selected;
    if (!r) return '';
    return r.rentalType === 1
      ? this.translate.instant('reservation.band.hours', { n: Math.max(0, Math.round((Date.parse(r.checkOutTime) - Date.parse(r.checkInTime)) / 3_600_000)) })
      : this.translate.instant('reservation.band.nights', { n: r.nights });
  }

  /** Số «Folio phòng» của bảng phải — CÙNG nguồn với {@link buildStayInfo} (lưới giá trước, phòng-đơn sau); nút «Mở Folio» đứng riêng cạnh số. */
  get panelFolioText(): string {
    const r = this.selected;
    return r ? this.money(this.rowViews.find((x) => x.id === r.id)?.grid.folioBalance ?? r.folioBalance ?? null) : '';
  }

  /** #121: thẻ khung xương phần Khách — đúng số khách của phòng-đơn đang chọn (không vẽ khách của phòng cũ). */
  ghostsOf(room: ReservationRoomDTO): number[] { return guestGhosts(room.guestCount); }

  /**
   * #121 (thay V2-10): (1)(2) «Nhận» / «Trả» đủ năm, giờ thực in đậm + dòng phụ (stayTimeLines); (3) «4 người lớn · không ăn sáng»;
   * (4) «Folio phòng» = số dư Folio của phòng-đơn (tông theo balanceTone). Template tự vẽ trục Nhận → Trả + hai dòng + nút «Mở Folio» (theo quyền), số lấy ở {@link panelFolioText};
   * `value` / `click` của dòng Folio không còn được vẽ (dev CHỐT 2026-12-11).
   * Bỏ «Tiền phòng» (= cột Tổng cùng dòng của lưới — B-6).
   */
  private buildStayInfo(): CtInfoOption[] {
    const r = this.selected;
    if (!r) return [];
    const t = (k: string, p?: object) => this.translate.instant(k, p);
    const view = this.rowViews.find((x) => x.id === r.id);
    const people = [t('reservation.panel.adultsLong', { n: r.adults }), r.childrens ? t('reservation.panel.childrensLong', { n: r.childrens }) : '',
      t(r.isBreakfast ? 'reservation.panel.breakfast' : 'reservation.panel.noBreakfast')].filter((x) => x).join(' · ');
    const balance = view?.grid.folioBalance ?? r.folioBalance ?? null;
    const tone = ({ success: 'g-text--success', error: 'g-text--error', warn: 'g-text--warn' } as Record<string, string>)[balanceTone(balance) ?? ''] ?? '';
    const folio: CtInfoOption = { label: t('reservation.panel.folioRow'), isTranslate: false, value: this.money(balance), valueClass: tone };
    if (this.folioAllowed) {
      folio.value = t('reservation.panel.folioOpen', { v: this.money(balance) });
      folio.click = () => this.openFolio();
    }
    const times = stayTimeLines(r, { t, stamp: (value) => formatDateTime(value, 'dd/MM/yyyy HH:mm') });
    return [
      ...times.map((x): CtInfoOption => ({ label: x.label, isTranslate: false, value: x.value, hint: x.hint, ...(x.actual ? { valueClass: 'g-text--strong' } : {}) })),
      { label: t('reservation.panel.people'), isTranslate: false, value: people },
      folio,
    ];
  }

  // ───────────── ĐỢT 2 (A-113): nút theo trạng thái + quyền RIÊNG từng thao tác (thiếu quyền ⇒ ẩn — UI-06-04-2) ─────────────

  /** Sửa thông tin đơn (Edit). */
  get editAllowed(): boolean { return canEditReservation(this.readOnly) && this.hasRole(this.data.roleKey.Edit); }
  /** Thêm phòng (AddRoom). */
  get addRoomAllowed(): boolean { return canEditReservation(this.readOnly) && this.hasRole(this.data.roleKey.AddRoom); }
  /** Đổi nhóm nguồn khách (ChangePriceGroup). */
  get priceGroupAllowed(): boolean { return canEditReservation(this.readOnly) && this.hasRole(this.data.roleKey.ChangePriceGroup); }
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

  /** Mở hộp hoàn tác (K10 / K11 / K12) cho một phòng-đơn. */
  openUndo(room: ReservationRoomDTO): void {
    if (this.undoAllowed(room)) this.openWrite(ReservationUndoFormComponent, { room, bookingReference: this.reservation?.bookingReference ?? '' }, 'dialog-md', 'undo', (d) => ReservationUndoFormComponent.source(this.service, d));
  }

  /** Dữ liệu chung mở hộp ghi đợt 2 (nạp lại hộp đơn + danh sách sau khi ghi). */
  private writeData(): { modulePrefix: string; moduleName: string; roleKey: any; onChanged: () => void } {
    return { modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.changed() };
  }

  /**
   * Chống nháy (dev 2026-12-03): NẠP TRƯỚC lượt đầu của hộp vệ tinh rồi mới mở (`openWhenReady`) — API về trong 400 ms ⇒ hộp mở ra đã đủ nội dung (không khung xương,
   * không nở / co, không nhảy vì căn giữa); chậm hơn ⇒ vẫn mở, hộp nhận kết quả đang bay. Trong lúc chờ: nút của thao tác quay [loading], bấm lặp bị bỏ.
   * `source` vắng ⇒ mở ngay.
   */
  private openReady(key: string, source: Observable<unknown> | null, open: (ready: Observable<unknown> | null) => void): void {
    if (this.opening !== null) return;
    if (!source) { open(null); return; }
    this.cancelOpening = openWhenReady(source, (ready) => { this.cancelOpening = null; open(ready); }, {
      onBusy: (busy) => { this.opening = busy ? key : null; this.cdr.markForCheck(); },
    });
  }

  /** Mở hộp ghi đợt 2 (không đóng khi bấm nền — hộp có ô nhập), nạp trước lượt đầu khi có `source` (`openReady`). Đang sửa giá ⇒ không mở (thoát chế độ trước). */
  private openWrite<D extends object>(component: any, data: D, size: 'dialog-md' | 'dialog-lg' | 'dialog-xl' | 'dialog-2xl', key = '', source?: (full: D & { modulePrefix: string; moduleName: string; roleKey: any; onChanged: () => void }) => Observable<unknown>): void {
    if (this.editing) return;
    const full = { ...this.writeData(), ...data };
    this.openReady(key, source ? source(full) : null, (ready) => {
      const ref = this.dialog.open(component, { data: { ...full, ready }, autoFocus: false, panelClass: [size], disableClose: true });
      ref.afterClosed().subscribe(() => this.cdr.markForCheck());
    });
  }

  /** Sửa thông tin đơn (F-06-04 khối I, II). */
  openEdit(): void { if (this.editAllowed) this.openWrite(ReservationEditFormComponent, { id: this.data.id }, 'dialog-xl', 'edit', (d) => ReservationEditFormComponent.source(this.service, d)); }

  /** Thêm phòng (K03) / cập nhật phòng-đơn (F-06-04 M1 / M2). */
  openRoom(mode: ReservationRoomMode, room?: ReservationRoomDTO): void {
    if (mode === 'add' ? !this.addRoomAllowed : !room || !this.editRoomAllowed(room)) return;
    const read = (res: unknown): ReservationFormContextDTO | null => this.responseAdapter.payload<ReservationFormContextDTO>(res as never);
    this.openWrite(ReservationRoomFormComponent, { mode, reservationId: this.data.id, room }, 'dialog-lg', mode === 'add' ? 'addRoom' : 'editRoom', (d) => ReservationRoomFormComponent.source(this.service, d, read));
  }

  /** Ba hộp nhạy cảm: đổi nhóm nguồn khách / đổi đối tác (đơn) / đổi loại phòng (phòng-đơn Booked). */
  openSensitive(mode: ReservationSensitiveMode, room?: ReservationRoomDTO): void {
    const allowed = mode === 'priceGroup' ? this.priceGroupAllowed : mode === 'partner' ? this.partnerAllowed : !!room && this.roomTypeAllowed(room);
    const readRoom = (res: unknown): ReservationRoomDTO | null => this.responseAdapter.payload<ReservationRoomDTO>(res as never);
    if (allowed) this.openWrite(ReservationSensitiveFormComponent, { mode, reservationId: this.data.id, room }, 'dialog-md', mode, (d) => ReservationSensitiveFormComponent.source(this.service, d, readRoom));
  }

  /** Đổi phòng (K06, F-06-06). */
  openMove(room: ReservationRoomDTO): void {
    if (this.moveAllowed(room)) this.openWrite(ReservationMoveFormComponent, { room, bookingReference: this.reservation?.bookingReference ?? '', systemDate: this.systemDate }, 'dialog-lg', 'move', (d) => ReservationMoveFormComponent.source(this.service, d));
  }

  /** Check-out (K07, F-06-07). */
  openCheckOut(room: ReservationRoomDTO): void {
    if (this.checkOutAllowed(room)) this.openWrite(ReservationCheckOutFormComponent, { room }, 'dialog-lg', 'checkOut', (d) => ReservationCheckOutFormComponent.source(this.service, d));   // dev chốt 2026-12-03 #3: lg
  }

  /** Huỷ (K08) / Khách không đến (K09) MỘT phòng-đơn (F-06-08). */
  openCancel(mode: ReservationCancelMode, room: ReservationRoomDTO): void {
    if (mode === 'cancel' ? this.cancelAllowed(room) : this.noShowAllowed(room)) {
      this.openWrite(ReservationCancelFormComponent, { mode, room, ordererFullName: this.reservation?.ordererFullName, bookingReference: this.reservation?.bookingReference ?? '' }, 'dialog-lg', mode, (d) => ReservationCancelFormComponent.source(this.service, d));
    }
  }

  /** Mở hộp Xếp phòng (K04) cho một phòng-đơn Booked. */
  assign(room: ReservationRoomDTO): void {
    if (!this.assignAllowed(room) || this.editing) return;
    const data = { room, bookingReference: this.reservation?.bookingReference ?? '', ordererFullName: this.reservation?.ordererFullName ?? null, systemDate: this.systemDate, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.changed() };   // G1 (dev 2026-12-03)
    this.openReady('assign', ReservationAssignFormComponent.source(this.service, data), (ready) => {
      const ref = this.dialog.open(ReservationAssignFormComponent, { data: { ...data, ready }, autoFocus: false, panelClass: ['dialog-md'], disableClose: true });
      ref.afterClosed().subscribe(() => this.cdr.markForCheck());
    });
  }

  /** Mở hộp Check-in (K05): kiểm chặn trước, hộp xác nhận chỉ hiện khi mọi kiểm chặn đạt. */
  checkIn(room: ReservationRoomDTO): void {
    if (!this.checkInAllowed(room) || this.editing) return;
    const data = { room, bookingReference: this.reservation?.bookingReference ?? '', ordererFullName: this.reservation?.ordererFullName ?? null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.changed() };   // G1 (dev 2026-12-03)
    this.openReady('checkIn', ReservationCheckInFormComponent.source(this.service, data), (ready) => {
      const ref = this.dialog.open(ReservationCheckInFormComponent, { data: { ...data, ready }, autoFocus: false, panelClass: ['dialog-md'], disableClose: true });   // dev chốt 2026-12-03 #3: md
      ref.afterClosed().subscribe((result) => { if (result === CHECK_IN_OPEN_GUESTS) this.select(room); this.cdr.markForCheck(); });   // G8: «Mở khách trong phòng» ⇒ chọn phòng-đơn, khu khách nạp theo dòng chọn
    });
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

  /**
   * Mở hộp khách: chọn có sẵn (M22) · thêm mới (M23) · giờ (M25) · gỡ (M27). G-11 (#110 — UI-06-09-13, đúng R-06-09-14): điền sẵn người đặt CHỈ khi CẢ ĐƠN chưa có khách
   * (`orderHasNoGuests` — số đếm của cả đơn + dòng đã nạp + khách phòng đang chọn), không theo phòng. G-6: hộp Khách cũ đóng với GUEST_OPEN_NEW ⇒ mở hộp Khách mới cho CÙNG phòng-đơn.
   */
  guestDialog(mode: ReservationGuestMode, guest?: ReservationGuestDTO): void {
    const room = this.selected;
    if (!room || !this.guestWriteAllowed(room) || this.editing) return;
    const none = orderHasNoGuests(this.counts, this.rooms, this.guests?.guests) && ordererPrefillAllowed(this.reservation);
    const ref = this.dialog.open(ReservationGuestFormComponent, {
      data: {
        mode, room, guest, allGuests: this.guests?.guests ?? [], modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey,
        systemDate: this.grid?.systemDate ?? this.systemDate,   // giờ vào / rời mặc định theo NGÀY HỆ THỐNG (#102 mục 5)
        prefill: mode === 'new' && none ? { fullName: this.reservation?.ordererFullName, phone: this.reservation?.ordererPhone, email: this.reservation?.ordererEmail } : null,
        onChanged: () => this.changed(),
      },
      autoFocus: false, panelClass: [mode === 'new' || mode === 'time' ? 'dialog-lg' : 'dialog-md'], disableClose: true,   // nhóm B dev 2026-12-03 D6: Sửa giờ lg (cặp từ–đến một hàng)
    });
    if (mode === 'pick') ref.afterClosed().subscribe((result) => { if (result === GUEST_OPEN_NEW && this.selected?.id === room.id) this.guestDialog('new'); });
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
  get folioAllowed(): boolean {
    const key = roleKeyOf(this.roleContext, 'Folio', 'Index');
    return !this.readOnly && !!key && this.hasRole(key);
  }

  /** Mở màn Folio (hộp toàn màn hình) của ĐÚNG đơn đang xem, ở đúng Folio khi có `folioKey` (0 = sổ quỹ chung); quyền từng hộp con của Folio lấy theo danh mục quyền, thiếu ⇒ khoá không khớp (fail-closed). */
  openFolio(folioKey: number | null = null): void {
    if (!this.folioAllowed) return;
    const roleKey: Record<string, string> = {};
    for (const action of FOLIO_ROLE_ACTIONS) roleKey[action] = roleKeyOf(this.roleContext, 'Folio', action) ?? `__no-role-${action}__`;
    this.dialog.open(FolioMainComponent, {
      data: { reservationId: this.data.id, folioKey, modulePrefix: 'folio', moduleName: 'Folio', roleKey, onChanged: () => this.changed() }, autoFocus: false, panelClass: ['dialog-fullscreen'],
    });
  }

  /** Quyền xem nhật ký hành động của lõi (ActivityLogs/Index) ⇒ nút «Nhật ký đầy đủ». */
  get fullLogAllowed(): boolean { return this.hasRole(historyRoleKey(this.roleContext)); }

  /** «Nhật ký đầy đủ»: hộp Nhật ký hành động của lõi lọc theo đơn (đủ cột IP / kết quả) — mở CHỒNG, không đóng hộp đơn. */
  openFullLog(): void {
    if (!this.fullLogAllowed) return;
    openObjectHistory(this.router, this.roleContext, 'Reservation', this.data.id, this.injector.get(OBJECT_HISTORY_OPENER, null), this.reservation?.bookingReference);
  }

  /** Phòng-đơn đã biết cho ô chọn của tab Lịch sử (mảng giữ nguyên giữa các vòng kiểm — dựng lại khi nạp trang). */
  historyRoomOptions: { id: number; name: string }[] = [];

  /** Nhãn phòng-đơn «P.301» / «#1024». */
  private roomLabelOf(r: Pick<ReservationRoomDTO, 'id' | 'roomCode'>): string { return this.roomRefText(r.roomCode, r.id); }

  /** «P.301» — khoá i18n `reservation.label.room` (nit #109: hết chuỗi cứng «P.»; dùng cả ở tiêu đề bảng điều khiển). */
  roomCodeText(code: string): string { return this.translate.instant('reservation.label.room', { code }); }

  /** Nhãn phòng-đơn: đã xếp ⇒ «P.301»; chưa xếp ⇒ «#1024» (khoá i18n `reservation.label.roomRef` — nit #109, hết «#id» cứng). */
  private roomRefText(code: string | null | undefined, id: number | string): string { return code ? this.roomCodeText(code) : this.translate.instant('reservation.label.roomRef', { id }); }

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

  /** Ô chọn lô hiện ở dòng Booked / Checkin của đơn không chỉ đọc, khi người dùng có ít nhất một loại lô; đang sửa giá ⇒ ẩn. */
  batchSelectable(room: ReservationRoomDTO | null): boolean {
    return !!room && !this.editing && selectableRoom(room, this.readOnly) && this.batchSelectionOps.some((op) => batchOpAllowed(op, this.readOnly, (a) => this.can(a)));
  }

  /** Bật / tắt chọn một phòng-đơn; vượt CF-10 ⇒ không thêm + câu ERR-LIMIT. */
  toggleBatch(room: ReservationRoomDTO, on: boolean): void {
    if (on === this.batchSelected.has(room.id)) return;
    const next = toggleSelection(this.batchSelected, room.id, this.maxRooms);
    this.batchSelected = next.selected;
    this.batchLimitHit = next.error === 'limit';
    this.syncBatchModel();
    this.cdr.markForCheck();
  }

  /** #121: phòng-đơn CHỌN ĐƯỢC của trang đang xem — cùng điều kiện với ô tick từng dòng (đang Sửa giá / chỉ đọc / thiếu quyền ⇒ rỗng). */
  private get pageSelectableIds(): number[] { return this.rowViews.filter((r) => this.batchSelectable(r.room)).map((r) => r.id); }
  /** Trạng thái ô «chọn tất cả» (ẩn khi trang không có phòng chọn được). */
  get pageSelection(): { shown: boolean; all: boolean; some: boolean } { return pageSelectionState(this.pageSelectableIds, this.batchSelected); }

  /**
   * Bấm ô «chọn tất cả»: chọn / bỏ phòng của trang (giữ trang khác; vượt CF-10 ⇒ chọn tới trần + câu ERR-LIMIT). Chạm trần thì «một phần» trước và sau như nhau ⇒ ghi trạng thái ô vừa bấm một lượt
   * rồi mới ghi lại trạng thái thật, để ô không đứng ở «đã tích» khi chưa chọn đủ.
   */
  togglePage(on: boolean): void {
    const next = togglePageSelection(this.batchSelected, this.pageSelectableIds, on, this.maxRooms);
    this.pageClick = { all: on, some: false };
    this.cdr.detectChanges();
    this.pageClick = null;
    this.batchSelected = next.selected;
    this.batchLimitHit = next.error === 'limit';
    this.syncBatchModel();
    this.cdr.markForCheck();
  }
  /** Trạng thái Material vừa tự đặt khi bấm (chỉ trong lượt vẽ của {@link togglePage}). */
  pageClick: { all: boolean; some: boolean } | null = null;

  /** #151: phòng-đơn CHỌN ĐƯỢC của một dòng nhóm — cùng điều kiện với ô tick từng dòng. */
  groupIds(row: PriceRowView): number[] { return (row.group?.rooms ?? []).filter((r) => this.batchSelectable(r)).map((r) => r!.id); }
  /** Trạng thái ô chọn của dòng nhóm. */
  groupSelection(ids: number[]): { shown: boolean; all: boolean; some: boolean } { return pageSelectionState(ids, this.batchSelected); }
  /** #151: ô chọn ở dòng nhóm — chọn / bỏ mọi phòng chọn được của nhóm (cùng trần CF-10 và cùng cách vẽ lại như ô «chọn tất cả»). */
  toggleGroup(row: PriceRowView, on: boolean): void {
    const next = togglePageSelection(this.batchSelected, this.groupIds(row), on, this.maxRooms);
    this.groupClick = { id: row.id, all: on, some: false };
    this.cdr.detectChanges();
    this.groupClick = null;
    this.batchSelected = next.selected;
    this.batchLimitHit = next.error === 'limit';
    this.syncBatchModel();
    this.cdr.markForCheck();
  }
  groupClick: { id: number; all: boolean; some: boolean } | null = null;

  /** «Bỏ chọn» (✕ của g-table-footer xoá SelectionModel ⇒ cũng về đây). */
  clearBatch(): void { this.batchSelected = new Set<number>(); this.batchLimitHit = false; this.syncBatchModel(); }

  /** Đồng bộ SelectionModel của footer theo tập chọn lô (không phát vòng lại). */
  private syncBatchModel(): void {
    this.batchSyncing = true;
    this.batchSelection.setSelection(...this.batchSelected);
    this.batchSyncing = false;
  }

  /** Footer bấm ✕ (selection.clear()) ⇒ bỏ chọn lô thật. */
  private readonly batchModelSub = this.batchSelection.changed.subscribe(() => {
    if (!this.batchSyncing && this.batchSelection.isEmpty() && this.batchSelected.size > 0) { this.batchSelected = new Set<number>(); this.batchLimitHit = false; this.cdr.markForCheck(); }
  });

  /** Menu «Thao tác lô (n)» của g-table-footer: mỗi loại lô một mục (hiện theo quyền, khoá khi 0 phòng-đơn hợp lệ, nhãn kèm số) — mảng giữ nguyên khi không đổi. */
  get batchBulkActions(): BulkActionItem[] {
    const state = this.batchSelectionOps.map((op) => `${this.batchOpVisible(op) ? 1 : 0}:${this.batchOpCount(op)}`).join('|');
    if (this.bulkCache?.key === state) return this.bulkCache.items;
    const items: BulkActionItem[] = this.batchSelectionOps.map((op) => ({
      icon: 'checklist', label: `${this.translate.instant(this.batchOpKey(op))} (${this.batchOpCount(op)})`,
      show: this.batchOpVisible(op), disabled: this.batchOpCount(op) === 0, click: () => this.openBatch(op),
    }));
    this.bulkCache = { key: state, items };
    return items;
  }

  /** Nút lô hiện theo quyền (Xem trước + Chạy + lệnh đơn lẻ gốc) và chỉ bật khi có phòng-đơn chọn hợp lệ cho loại. */
  batchOpVisible(op: BatchOp): boolean { return batchOpAllowed(op, this.readOnly, (a) => this.can(a)); }
  /** Số phòng-đơn đã chọn hợp lệ cho loại (nhãn nút + khoá nút khi 0). */
  batchOpCount(op: BatchOp): number { return eligibleIds(op, [...this.knownRooms.values()], this.batchSelected).length; }
  /** Khoá i18n tên loại lô. */
  batchOpKey(op: BatchOp): string { return `reservation.batch.op.${BATCH_OP_KEYS[op]}`; }

  /** Thêm nhiều phòng / Gợi ý xếp phòng / Nhập danh sách khách theo quyền (fail-closed). */
  get addRoomsAllowed(): boolean { return batchOpAllowed(BATCH_OP.AddRooms, this.readOnly, (a) => this.can(a)); }
  /** Nút Gợi ý xếp phòng: có quyền + đơn có phòng-đơn Booked chưa gán phòng (R-06-12-17). */
  get autoAssignAllowed(): boolean {
    return batchOpAllowed(BATCH_OP.AutoAssign, this.readOnly, (a) => this.can(a))
      && (this.rooms.some((r) => r.status === RESERVATION_STATUS.Booked && !r.roomId) || ((this.counts?.booked ?? 0) > 0 && (this.counts?.unassigned ?? 0) > 0));
  }
  /** Nút Nhập danh sách khách: có quyền + đơn có phòng-đơn Booked / Checkin (R-06-13-3). */
  get importAllowed(): boolean {
    return batchOpAllowed(BATCH_OP.ImportGuests, this.readOnly, (a) => this.can(a))
      && (this.rooms.some((r) => r.status === RESERVATION_STATUS.Booked || r.status === RESERVATION_STATUS.Checkin) || (this.counts?.booked ?? 0) + (this.counts?.checkin ?? 0) > 0);
  }
  /** Mục Hàng loạt ở tab Lịch sử mở được kết quả lô khi có quyền BatchLog (R-06-11-39), kể cả đơn chỉ xem; đổi khách sạn ⇒ không. */
  get batchLogAllowed(): boolean { return !this.hotelChanged && this.can('BatchLog'); }

  /** Dữ liệu chung mở hộp lô. */
  private batchData(): Record<string, unknown> {
    return { ...this.writeData(), reservationId: this.data.id, bookingReference: this.reservation?.bookingReference ?? '', systemDate: this.systemDate,
      ordererFullName: this.reservation?.ordererFullName ?? null, ordererAnonymized: this.reservation?.ordererAnonymized };   // người đặt: dải đầu hộp Nhập khách (đợt 3 UI)
  }

  /** Mở hộp lô cho loại trên các phòng-đơn đã chọn (đã lọc theo trạng thái đầu vào). */
  openBatch(op: BatchOp): void {
    const known = [...this.knownRooms.values()];
    const roomIds = eligibleIds(op, known, this.batchSelected);
    if (!this.batchOpVisible(op) || roomIds.length === 0) return;
    this.openWrite(ReservationBatchFormComponent, { ...this.batchData(), op, roomIds, rooms: known, rentalType: this.reservation?.rentalType ?? 0 }, 'dialog-xl');
  }

  /** Thêm nhiều phòng (bảng dòng — không cần chọn phòng-đơn). */
  openAddRooms(): void {
    if (this.addRoomsAllowed) this.openWrite(ReservationBatchFormComponent, { ...this.batchData(), op: BATCH_OP.AddRooms, roomIds: [], rooms: [...this.knownRooms.values()], rentalType: this.reservation?.rentalType ?? 0 }, 'dialog-xl');
  }

  /** Gợi ý xếp phòng (F-06-12). */
  openAutoAssign(): void { if (this.autoAssignAllowed) this.openWrite(ReservationAutoAssignFormComponent, { ...this.batchData(), rooms: [...this.knownRooms.values()], rentalType: this.reservation?.rentalType ?? 0 }, 'dialog-xl'); }   // dev chốt 2026-12-03 #3: xl; G6 tên loại phòng

  /** Nhập danh sách khách (F-06-13). */
  openImport(): void { if (this.importAllowed) this.openWrite(ReservationImportGuestsFormComponent, { ...this.batchData(), roomCount: (this.counts?.booked ?? 0) + (this.counts?.checkin ?? 0) }, 'dialog-2xl'); }   // nhóm B dev 2026-12-03 I2 / I3

  /** Tab Lịch sử: mở bảng kết quả của một lô (Thử lại / Tiếp tục theo quyền trong hộp). */
  openBatchResult(entry: { batchId: number; op: number }): void {
    if (!this.batchLogAllowed) return;
    const component = entry.op === BATCH_OP.AutoAssign ? ReservationAutoAssignFormComponent : entry.op === BATCH_OP.ImportGuests ? ReservationImportGuestsFormComponent : ReservationBatchFormComponent;
    this.openWrite(component, { ...this.batchData(), batchId: entry.batchId, op: entry.op, roomIds: [], rooms: [...this.knownRooms.values()], rentalType: this.reservation?.rentalType ?? 0 }, 'dialog-xl');
  }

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
