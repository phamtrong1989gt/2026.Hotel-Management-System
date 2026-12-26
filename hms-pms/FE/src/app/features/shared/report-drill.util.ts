// shared/report-drill.util.ts — tham số Dashboard gửi sang báo cáo (`?date=`): trang đích tự «Xem» MỘT lần rồi bỏ (D4b, R-15-10-44).
//
// Mở trang bằng địa chỉ, F5 hoặc thẻ mới: ngay sau đó lõi đồng bộ lại tài khoản và báo «account» DÙ khách sạn không đổi. Trang báo cáo dọn kết quả theo tín hiệu này,
// nên lượt «Xem» vừa chạy mất theo và màn về «Chọn bộ lọc rồi bấm Xem» (lúc được lúc không, tuỳ lượt nào về trước — chụp màn thật 2026-12-26).
// Lớp này nhớ lượt đó: vẫn khách sạn cũ và người dùng chưa tự «Xem» bộ lọc khác thì trả tham số ra để «Xem» lại; đổi khách sạn thì bỏ hẳn.
// Dùng ở lớp nền Báo cáo vận hành, lớp nền Báo cáo doanh thu, trang Thanh toán của khách. Không phụ thuộc Angular; test `scripts/tests/report-drill.test.mjs`.

export class ReportDrill<T> {
  /** Tham số chờ dùng (null = không có hoặc đã dùng). */
  private waiting: T | null;
  /** Lượt «Xem» gần nhất chạy bằng tham số: tham số, khách sạn, bộ lọc đã áp (null = chưa có lượt nào, hoặc đã bỏ hẳn). */
  private run: { value: T; hotel: unknown; applied: object } | null = null;

  /** `value` = tham số đọc từ địa chỉ khi mở màn (null = mở bình thường, không tự «Xem»). */
  constructor(value: T | null) { this.waiting = value; }

  /** Lấy tham số để dùng; lấy xong là hết, nạp lại ô lọc hay đổi khách sạn không dùng lần nữa. */
  take(): T | null {
    const value = this.waiting;
    this.waiting = null;
    return value;
  }

  /** Vừa gọi «Xem» bằng `value`: nhớ khách sạn và bộ lọc đã áp (chính đối tượng của lượt đó — «Xem» lần khác là đối tượng khác). «Xem» bị khoá thì chưa có bộ lọc đã áp (null) ⇒ không có lượt nào để nhớ. */
  viewed(value: T, hotel: unknown, applied: object | null): void { this.run = applied ? { value, hotel, applied } : null; }

  /**
   * Lõi báo «account»: gọi TRƯỚC khi trang dọn kết quả. Vẫn khách sạn đó và đang xem đúng lượt của Dashboard ⇒ tham số chờ dùng lại; ngược lại bỏ hẳn.
   * Tín hiệu liền nhau, ô lọc chưa nạp xong: bộ lọc đã dọn từ tín hiệu trước và tham số còn đang chờ, nên chỉ so khách sạn.
   */
  accountSynced(hotel: unknown, applied: object | null): void {
    const run = this.run;
    if (!run) return;
    const same = run.hotel === hotel && (this.waiting !== null || run.applied === applied);
    this.waiting = same ? run.value : null;
    if (!same) this.run = null;
  }
}
