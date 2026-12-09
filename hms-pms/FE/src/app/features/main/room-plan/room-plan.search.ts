// room-plan.search.ts — TÌM PHÒNG của «Sơ đồ phòng» (một thể hiện cho mỗi trang): gọi SearchRooms, nhảy tới phòng tìm thấy (nạp nối trang qua `RoomPlanLoader.appendPages`), chữ nút kết quả.

import { Injectable, inject } from '@angular/core';
import type { RoomPlanRoomHitDTO } from './room-plan.model';
import { staleRead } from './room-plan.util';
import { RoomPlanLoader } from './room-plan.loader';
import { RoomPlanStore } from './room-plan.store';
import { OUT_GROUP_KEY, floorKey } from './parts/room-plan-calendar.util';

@Injectable()
export class RoomPlanSearch {
  private readonly st = inject(RoomPlanStore);
  private readonly loader = inject(RoomPlanLoader);
  /** TÌM PHÒNG (Enter / kính lúp): 1 kết quả ⇒ mở đúng trang, cuộn tới và tô sáng; nhiều ⇒ dải kết quả; 0 ⇒ ghi chú dưới ô (GET SearchRooms). */
  findRoom(): void {
    const st = this.st;
    const h = st.host;
    const kw = String(h.form.get('keyword')?.value ?? '').trim();
    st.keywordNote = null;
    if (!kw) { st.clearSearch(); return; }
    if (kw.length > 50) { st.keywordNote = 'room-plan.err.keywordLong'; return; }
    const seq = ++st.searchSeq;
    st.waitingFind = null;
    const dept = h.roleContext.currentDepartment;
    h.service.searchRooms({ keyword: kw, roomTypeIds: st.filter.roomTypeIds, pageIndex: 1, pageSize: 20 }).subscribe({
      next: (res) => {
        if (staleRead(h.destroyed, seq, st.searchSeq, dept, h.roleContext.currentDepartment)) return;
        const result = h.adapter.mutation(res);
        if (!result.ok) { h.gSnack.error({ title: result.message || h.translate.instant('room-plan.loadError') }); return; }
        const found = h.adapter.payload<RoomPlanRoomHitDTO[]>(res) ?? [];
        // Lưới chưa có dữ liệu (lần nạp đầu / chế độ vừa đổi) thì chưa biết phòng có đang hiện không ⇒ chờ, không kết luận «không khớp» (RP4-02).
        if (st.firstLoading || !st.summary) st.waitingFind = () => this.showHits(found);
        else this.showHits(found);
      },
      error: () => {
        if (staleRead(h.destroyed, seq, st.searchSeq, dept, h.roleContext.currentDepartment)) return;
        h.gSnack.error({ title: h.translate.instant('room-plan.loadError') });
      },
    });
  }

  /** Hiện kết quả trên lưới đang có (chỉ phòng thuộc dòng đang hiện): 0 ⇒ ghi chú; 1 ⇒ nhảy tới; nhiều ⇒ dải kết quả. @param found kết quả máy chủ. */
  private showHits(found: RoomPlanRoomHitDTO[]): void {
    const st = this.st;
    const hits = found.filter((x) => (x.outOfSet ? !!st.outGroup : !!st.groups[floorKey(x.floorId)]));
    if (!hits.length) { st.hits = null; st.highlightRoomId = null; st.keywordNote = 'room-plan.noMatch'; }
    else if (hits.length === 1) { st.hits = null; this.goToHit(hits[0]); }
    else st.hits = hits;
    st.host.notify();
  }

  /** Nhảy tới MỘT kết quả: phòng nằm sau trang đã nạp của tầng ⇒ nạp NỐI tới trang của nó, rồi tô sáng phòng (thân tự cuộn tới). @param hit kết quả. */
  goToHit(hit: RoomPlanRoomHitDTO): void {
    const st = this.st;
    const key = hit.outOfSet ? OUT_GROUP_KEY : floorKey(hit.floorId);
    const g = st.groupByKey(key);
    const seq = ++st.searchSeq;                                     // lần nhảy mới nhất thắng
    const mark = (): void => { if (seq === st.searchSeq) st.highlight(hit.roomId); };
    if (g && !g.rooms.some((r) => r.id === hit.roomId) && hit.pageIndex > g.pageIndex) this.loader.appendPages(key, hit.pageIndex, mark);
    else mark();
    st.host.notify();
  }

  /** Chữ nút kết quả «Khu – Tầng – Phòng» (ngoài tập cho thuê ⇒ «Ngoài tập cho thuê – Phòng»). */
  hitText(hit: RoomPlanRoomHitDTO): string {
    const t = this.st.host.translate;
    return hit.outOfSet ? `${t.instant('room-plan.grid.outOfSetLabel')} – ${hit.code}` : `${hit.zoneName ?? ''} – ${hit.floorName ?? ''} – ${hit.code}`;
  }
}
