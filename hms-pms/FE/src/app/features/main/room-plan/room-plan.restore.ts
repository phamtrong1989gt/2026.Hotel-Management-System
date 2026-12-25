// room-plan.restore.ts — «vào lại trang thấy ngay bản lần trước rồi mới cập nhật» của «Sơ đồ phòng» (dev 2026-12-10): ghi bản chụp sau mỗi lượt nạp,
// vẽ nó khi vào lại (cùng người + khách sạn + vai trò, ≤ 15 phút), đối chiếu ngữ cảnh ở nền. Loader giữ việc gọi API dữ liệu; nơi giữ bản chụp: room-plan.snapshot.ts.

import type { Subscription } from 'rxjs';
import { SNAPSHOT_MAX_AGE_MS } from '../../shared/screen-snapshot.util';
import type { RoomPlanContextDTO } from './room-plan.model';
import { defaultTiles, isoDate } from './room-plan.util';
import { localDate } from './room-plan-data.util';
import type { RoomPlanSaved, RoomPlanSnapshot } from './room-plan.snapshot';
import type { RoomPlanStore } from './room-plan.store';

/** Việc của loader mà phần bản chụp cần. */
export interface RoomPlanRestoreHooks {
  /** Dựng form + nạp lần đầu, vẽ trước `views` nếu có. */
  boot(views?: RoomPlanSaved['views']): void;
  /** Bỏ mọi dữ liệu và lượt đang chạy. */
  reset(): void;
  /** Bỏ lượt nạp đang bay + tự nạp (sang ngày hệ thống khác). */
  stop(): void;
  /** Danh sách tầng cho ô «Tầng» theo khu đang lọc. */
  floorsOf(zoneIds: unknown): { id: number; name: string }[];
}

/** Giờ «HH:mm:ss» của đồng hồ máy (chỉ để hiện «Cập nhật lúc» — KHÔNG phải ngày nghiệp vụ). */
export function clockText(d: Date): string {
  const p = (n: number) => String(n).padStart(2, '0');
  return `${p(d.getHours())}:${p(d.getMinutes())}:${p(d.getSeconds())}`;
}

export class RoomPlanRestore {
  /** Đọc lại ngữ cảnh ở nền sau khi vẽ bản chụp. */
  private contextCheck: Subscription | null = null;
  /** Chủ của bản chụp đã ghi gần nhất — rời trang chỉ ghi lại khi vẫn đúng người đó. */
  private keptOwner: string | null = null;

  constructor(private readonly st: RoomPlanStore, private readonly saved: RoomPlanSnapshot, private readonly hooks: RoomPlanRestoreHooks) {}

  /** Thôi đợi ngữ cảnh đang đọc (sắp nạp lại từ đầu). */
  cancel(): void {
    this.contextCheck?.unsubscribe();
  }

  /** Đổi người / khách sạn: quên chủ cũ. */
  forget(): void {
    this.cancel();
    this.keptOwner = null;
  }

  /** Rời trang: ghi lại bản chụp (buồng phòng vừa đổi) nếu vẫn đúng người đã nạp. */
  leave(): void {
    if (this.keptOwner && this.keptOwner === this.owner()) this.keep();
    this.cancel();
  }

  /** Ghi bản chụp của lưới đang hiện — CHỈ lưới mở mặc định (không lọc, ngày mặc định): vào lại trang là khớp, lưới đang lọc không đè lên. */
  keep(): void {
    const st = this.st;
    const req = st.lastRequest;
    const owner = this.owner();
    if (!owner || !st.context || !req || req.sig !== st.loadedSig || st.loadError) return;
    const f = req.filter;
    const filtered = !!f.bookingReference || [f.roomTypeIds, f.zoneIds, f.floorIds].some((ids) => !!ids?.length)
      || JSON.stringify(req.tiles) !== JSON.stringify(defaultTiles());
    if (filtered || (req.cal && req.from !== isoDate(st.context.defaultFromDate))) return;
    this.keptOwner = owner;
    this.saved.save(owner, { context: st.context, views: { ...st.cache } });
  }

  /** Có bản chụp của đúng người + khách sạn ⇒ vẽ ngay, nạp dữ liệu mới và đối chiếu ngữ cảnh ở nền. @returns true khi đã vẽ. */
  restore(): boolean {
    const st = this.st;
    const owner = this.owner();
    const kept = owner ? this.saved.read(owner) : null;
    const day = isoDate(kept?.context.systemDate);
    if (!kept || !day) return false;
    st.errorMessage = '';
    st.context = kept.context;
    st.pageState = 'ready';
    this.hooks.boot(kept.views);
    this.revalidate(day);
    st.host.notify();
    return true;
  }

  /** Vẽ dữ liệu đã chụp của chế độ đang mở (đúng bộ lọc + ngày); lượt nạp ngay sau đó thay bằng dữ liệu mới. */
  show(views: RoomPlanSaved['views'] | undefined): void {
    const st = this.st;
    const hit = views?.[st.view];
    if (!hit) return;
    const req = st.request(false);
    if (hit.sig !== req.sig || Date.now() - hit.at > SNAPSHOT_MAX_AGE_MS) return;
    st.cache = { ...views };
    st.useData(hit.data, false);
    st.firstShell = false;
    st.loadedSig = hit.sig;
    st.loadedAt = hit.at;
    st.lastRequest = req;
    st.filter = req.filter;
    st.updatedText = clockText(new Date(hit.at));
  }

  /** Chủ của bản chụp: đổi người / khách sạn / vai trò là bản cũ không được dùng. */
  private owner(): string | null {
    const role = this.st.host.roleContext;
    const account = role.accountInfo?.id;
    return account ? `${account}|${role.currentDepartment}|${role.currentRoleCode ?? ''}` : null;
  }

  /** Đọc ngữ cảnh mới sau khi vẽ bản chụp: sang ngày hệ thống khác ⇒ bỏ bản chụp, dựng lại; bị từ chối ⇒ màn lỗi; lỗi mạng ⇒ giữ nguyên (lượt nạp tự báo). */
  private revalidate(shownDay: string): void {
    const st = this.st;
    const h = st.host;
    const dept = h.roleContext.currentDepartment;
    this.contextCheck = h.service.getContext().subscribe({
      next: (res) => {
        if (h.destroyed || h.roleContext.currentDepartment !== dept) return;
        const result = h.adapter.mutation(res);
        const ctx = h.adapter.payload<RoomPlanContextDTO>(res) ?? null;
        if (!result.ok || !ctx) {
          this.hooks.reset();
          st.pageState = 'error';
          st.errorMessage = result.message ?? '';
          h.notify();
          return;
        }
        st.context = ctx;
        if (isoDate(ctx.systemDate) !== shownDay) {
          this.hooks.stop();
          st.clearData();
          this.hooks.boot();
        } else {
          st.minFrom = localDate(ctx.minFromDate);
          st.maxFrom = localDate(ctx.maxFromDate);
          st.floorChoices = this.hooks.floorsOf(h.form.get('zoneIds')?.value);
        }
        h.notify();
      },
      error: () => undefined,
    });
  }
}
