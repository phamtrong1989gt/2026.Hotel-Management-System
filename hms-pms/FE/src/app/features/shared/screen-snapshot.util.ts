// shared/screen-snapshot.util.ts — HIỆN NGAY bản đã lưu rồi mới cập nhật (dev 2026-12-10: «lịch phòng lần đầu load hoàn toàn có thể lấy từ cache load ra xong rồi update lại»).
//
// Mỗi màn giữ MỘT bản chụp của lần nạp gần nhất: trong bộ nhớ (đầy đủ — chuyển màn rồi quay lại) và trong sessionStorage (còn qua F5, mất khi đóng tab).
// Các trường nêu ở `hidden` (tên, điện thoại khách …) chỉ ở bộ nhớ, ghi xuống trình duyệt thành null. Bản chụp gắn với CHỦ (tài khoản + khách sạn + vai trò):
// chủ khác không đọc được; quá SNAPSHOT_MAX_AGE_MS thì bỏ. Nơi dùng LUÔN gọi API sau khi vẽ bản chụp. Hàm thuần; test `scripts/tests/screen-snapshot.test.mjs`.

/** Bản chụp cũ hơn chừng này thì không vẽ nữa. */
export const SNAPSHOT_MAX_AGE_MS = 15 * 60_000;

/** Phần của `Storage` mà bản chụp dùng (`appSessionStorage` của lõi khớp). */
export interface SnapshotArea {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
}

/** Phần của `RoleContextService` xác định chủ của bản chụp. */
export interface SnapshotContext {
  accountInfo?: { id?: unknown } | null;
  currentDepartment?: unknown;
  currentRoleCodePath?: unknown;
}

/** Chủ của bản chụp: tài khoản + khách sạn + vai trò đang chọn. */
export function snapshotOwner(context: SnapshotContext): string {
  return `${context.accountInfo?.id}|${context.currentDepartment}|${context.currentRoleCodePath}`;
}

interface Snapshot<T> { owner: string; at: number; data: T; }

export class ScreenSnapshot<T> {
  private held: Snapshot<T> | null = null;

  /**
   * @param key khoá lưu của màn
   * @param area nơi ghi (sessionStorage)
   * @param hidden tên trường không được ghi xuống `area`
   * @param now đồng hồ (thay được trong test)
   */
  constructor(
    private readonly key: string,
    private readonly area: SnapshotArea,
    private readonly hidden: readonly string[] = [],
    private readonly now: () => number = () => Date.now(),
  ) {}

  /** Ghi bản chụp mới. Trình duyệt chặn / đầy chỗ ⇒ chỉ còn bản trong bộ nhớ. */
  save(owner: string, data: T): void {
    this.held = { owner, at: this.now(), data };
    try {
      this.area.setItem(this.key, JSON.stringify(this.held, (name, value: unknown) => (this.hidden.includes(name) ? null : value)));
    } catch { /* không ghi được: vẫn dùng bản trong bộ nhớ */ }
  }

  /** Dữ liệu của bản chụp còn dùng được cho `owner`; không có / của người khác / quá cũ ⇒ null. */
  read(owner: string): T | null {
    const snap = this.held ?? this.stored();
    if (!snap || snap.owner !== owner || this.now() - snap.at > SNAPSHOT_MAX_AGE_MS) return null;
    return snap.data;
  }

  /** Đọc bản đã ghi xuống trình duyệt (sau F5); hỏng ⇒ coi như không có. */
  private stored(): Snapshot<T> | null {
    try {
      return JSON.parse(this.area.getItem(this.key) ?? 'null') as Snapshot<T> | null;
    } catch {
      return null;
    }
  }
}
