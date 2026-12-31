// scripts/e2e/race.mjs — HAI NGƯỜI CÙNG LÚC (review kiến trúc K1-5 / K2-4, A-238): nhiều lệnh thật gửi cùng một lúc vào API, trên SQL Server thật, rồi kiểm dữ liệu cuối cùng còn đúng.
// Cách ép va chạm: một kết nối SQL khác giữ đúng cái khoá mà các lệnh sẽ xin. Trong lúc khoá còn giữ phải ĐẾM ĐƯỢC đủ số lệnh đang đứng chờ ở SQL Server; thiếu lệnh nào là lệnh đó không xin khoá,
// hoặc tới muộn nên chưa hề va chạm ⇒ báo lỗi, vì các phép kiểm phía sau khi ấy xanh mà không chứng minh gì.

/** Giữ khoá bấy nhiêu giây cho mỗi lượt gửi. */
const HOLD_SECONDS = 4;
/** Số lệnh của CSDL thử đang bị lệnh khác chặn (kể cả chặn dây chuyền: lệnh sau chờ lệnh trước, lệnh trước chờ khoá). */
const WAITING = 'SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id > 0 AND database_id = DB_ID();';
/** Khoá tồn phòng của khách sạn (`ReservationRepository.LockAvailabilityAsync`). */
const STOCK_LOCK = "DECLARE @h nvarchar(200) = CONCAT(N'PMS:ReservationAvailability:', (SELECT TOP 1 Id FROM dbo.Hotel)); EXEC sp_getapplock @Resource = @h, @LockMode = 'Exclusive', @LockOwner = 'Transaction';";
/** Khoá ngày hệ thống: mọi lệnh ghi theo ngày xin khoá chia sẻ, Đóng ngày xin khoá độc quyền. Cùng câu với `TimeSystemRepository`: khoá cả mục trong chỉ mục lẫn dòng, vì có lệnh chỉ xin khoá ở chỉ mục (Mở ca). */
const DATE_LOCK = 'DECLARE @d datetime2; SELECT @d = [Date] FROM dbo.TimeSystem WITH (XLOCK, HOLDLOCK, ROWLOCK, INDEX(UX_TimeSystem_HotelId)) WHERE HotelId = (SELECT TOP 1 Id FROM dbo.Hotel);';

/** `api` gọi API · `check` ghi kết quả · `accepted(r)` máy chủ có nhận lệnh không · `db.hold(sql, giây)` giữ khoá, trả `{ done }` · `db.rows(sql)` đọc CSDL thử. */
export function racing({ api, check, accepted, db }) {
  /** Giữ khoá, gửi từng lượt lệnh (lượt sau chỉ gửi khi lượt trước đã đứng chờ khoá, nên thứ tự xếp hàng là thứ tự lượt), chờ hết. Trả về phong bì theo thứ tự gửi. */
  const together = async (label, lock, ...turns) => {
    const total = turns.flat().length;
    const held = await db.hold(lock, HOLD_SECONDS * turns.length);
    let released = false;
    held.done.then(() => { released = true; }, () => { released = true; });
    const sent = [];
    let waiting = 0;
    for (const turn of turns) {
      sent.push(...turn.map(([method, route, body]) => api(method, route, body)));
      while (!released && waiting < sent.length) { await new Promise((r) => setTimeout(r, 150)); waiting = Math.max(waiting, Number(db.rows(WAITING)[0])); }
    }
    const results = await Promise.all(sent);
    await held.done;
    check(`${label}: cả ${total} lệnh cùng chờ một khoá`, waiting >= total, `chỉ đếm được ${waiting} lệnh đứng chờ trong lúc giữ khoá`);
    return results;
  };
  const codes = (list) => list.map((r) => r?.data?.resultCode || (accepted(r) ? 'OK' : r?.message ?? '?')).sort();
  const equal = (label, actual, expected) => check(label, JSON.stringify(actual) === JSON.stringify(expected), `có ${JSON.stringify(actual)}, mong đợi ${JSON.stringify(expected)}`);

  return {
    /** Bấm «Mở ca» ở hai máy. */
    async openShift(body) {
      const both = await together('mở ca ở hai máy', DATE_LOCK, [['POST', 'Shift/Open', body()], ['POST', 'Shift/Open', body()]]);
      const opened = both.filter(accepted);
      equal('hai máy cùng mở ca: đúng một ca được mở', [opened.length, db.rows('SELECT COUNT(*) FROM dbo.Shift')], [1, ['1']]);
      if (!opened.length) throw new Error(`Không mở được ca: ${JSON.stringify(codes(both))}`);
      return opened[0].data;
    },

    /** Bấm «Thu tiền» hai lần (mạng chậm, trình duyệt gửi lại) — cùng mã yêu cầu. */
    async samePayment(body, reservationId) {
      const both = await together('thu tiền gửi lặp', DATE_LOCK, [['POST', 'Folio/PostPayment', body], ['POST', 'Folio/PostPayment', body], ['POST', 'Folio/PostPayment', body]]);
      const rows = db.rows(`SELECT COUNT(*) FROM dbo.[Transaction] WHERE ReservationId = ${Number(reservationId)} AND Nature = 1`);
      equal('gửi lặp ba lần một lệnh thu tiền: chỉ một phiếu thu', rows, ['1']);
      equal('gửi lặp ba lần một lệnh thu tiền: lần đầu ghi, hai lần lặp nhận lại kết quả đã lưu', codes(both), ['ERR-DUP', 'ERR-DUP', 'OK']);
      equal('gửi lặp ba lần một lệnh thu tiền: cả ba lần đều báo đã thu, cùng một phiếu', [both.every((r) => r?.status === true), new Set(both.map((r) => String(r?.data?.transactionIds))).size, both[0]?.data?.transactionIds?.length], [true, 1, 1]);
    },

    /** Bấm «Khoá phòng» rồi «Gia hạn», mỗi lệnh gửi lặp ba lần cùng mã yêu cầu: lần sau gặp khoá do chính lần đầu ghi, không được báo lỗi (khoá phòng: vỡ chỉ mục duy nhất; gia hạn: thấy khoá cũ đã đóng). Trả về Id khoá đang mở. */
    async sameRoomBlock(lock, extend) {
      const times = (route, body) => Array.from({ length: 3 }, () => ['POST', route, body]);
      const same = (label, list) => {
        equal(`${label}: lần đầu ghi, hai lần lặp nhận lại kết quả đã lưu`, codes(list), ['ERR-DUP', 'ERR-DUP', 'OK']);
        equal(`${label}: cả ba lần cùng một khoá`, new Set(list.map((r) => r?.data?.block?.id)).size, 1);
        return list[0]?.data?.block?.id;
      };
      const first = same('gửi lặp ba lần một lệnh khoá phòng', await together('khoá phòng gửi lặp', STOCK_LOCK, times('RoomBlock/CreateRoomBlock', lock)));
      const open = same('gửi lặp ba lần một lệnh gia hạn khoá', await together('gia hạn khoá gửi lặp', STOCK_LOCK, times('RoomBlock/ExtendRoomBlock', extend(first))));
      equal('gửi lặp khoá phòng và gia hạn: một khoá đã đóng, một khoá đang mở', db.rows(`SELECT CONCAT(COUNT(*), '|', SUM(CASE WHEN ActualEndDate IS NULL THEN 1 ELSE 0 END)) FROM dbo.RoomBlock WHERE RoomId = ${Number(lock.roomId)}`), ['2|1']);
      return open;
    },

    /** Nhiều quầy cùng bán phòng cuối. */
    async lastRoom(body, roomTypeId) {
      const all = await together('bán phòng cuối', STOCK_LOCK, Array.from({ length: 5 }, () => ['POST', 'Reservation/CreateReservation', body()]));
      equal('năm quầy cùng bán phòng cuối: một đơn được nhận, bốn đơn báo hết phòng', codes(all), ['HET_PHONG', 'HET_PHONG', 'HET_PHONG', 'HET_PHONG', 'OK']);
      equal('năm quầy cùng bán phòng cuối: CSDL có đúng một phòng đã đặt', db.rows(`SELECT COUNT(*) FROM dbo.ReservationRoom WHERE RoomTypeId = ${Number(roomTypeId)} AND Status = 1`), ['1']);
    },

    /** Nhiều đơn tạo cùng lúc phải có mã đặt phòng khác nhau. */
    async orderNumbers(bodies) {
      const all = await together('tạo nhiều đơn', STOCK_LOCK, bodies.map((b) => ['POST', 'Reservation/CreateReservation', b]));
      const refs = all.filter(accepted).map((r) => r.data.bookingReference);
      equal(`${bodies.length} đơn tạo cùng lúc: nhận hết, mã đặt phòng không trùng`, [refs.length, new Set(refs).size, refs.every(Boolean)], [bodies.length, bodies.length, true]);
      return all.filter(accepted).map((r) => ({ id: r.data.reservationId, roomId: r.data.reservationRoomIds[0] }));
    },

    /** Nhiều quầy cùng ghi dịch vụ, vào một bill hoặc vào các bill khác nhau: ai cũng ghi được, không ai bị báo lỗi vì người khác. */
    async postTogether(label, bodies) {
      const all = await together(label, DATE_LOCK, bodies.map((b) => ['POST', 'Folio/PostService', b]));
      equal(`${label}: nhận hết`, codes(all), bodies.map(() => 'OK'));
    },

    /** Ngừng phòng đúng lúc quầy bán phòng đó. */
    async deactivateWhileSelling(roomId, body, roomTypeId) {
      const [off, sale] = await together('ngừng phòng lúc đang bán', STOCK_LOCK, [['POST', 'Room/BatchDeactivate', { selectedIds: [roomId] }], ['POST', 'Reservation/CreateReservation', body]]);
      const [status] = db.rows(`SELECT CAST(Status AS int) FROM dbo.Room WHERE Id = ${Number(roomId)}`);
      const [booked] = db.rows(`SELECT COUNT(*) FROM dbo.ReservationRoom WHERE RoomTypeId = ${Number(roomTypeId)} AND Status = 1`);
      check('ngừng phòng và bán phòng cùng lúc: chỉ một bên được', (status === '0' && booked === '0') || (status === '1' && booked === '1'), `phòng đang dùng = ${status}, số phòng đã đặt = ${booked}, ngừng: ${off?.message}, bán: ${codes([sale])}`);
      const refused = status === '0' ? codes([sale]) : (off?.data?.failed ?? []).map((x) => x.code);
      equal('ngừng phòng và bán phòng cùng lúc: bên thua được báo đúng lý do', refused, [status === '0' ? 'HET_PHONG' : 'GATE_BLOCKED']);
    },

    /** Đóng ngày đúng lúc quầy ghi dịch vụ: nửa số khoản xếp hàng trước, nửa sau lệnh Đóng ngày. Khoản nào mang ngày vừa đóng thì phải nằm trong số đã niêm phong. */
    async closeWhilePosting(close, posts, date) {
      const half = Math.ceil(posts.length / 2);
      const calls = posts.map((b) => ['POST', 'Folio/PostService', b]);
      const all = await together('Đóng ngày lúc đang ghi tiền', DATE_LOCK, calls.slice(0, half), [['POST', 'NightAudit/CloseDay', close]], calls.slice(half));
      const [before, closed, after] = [all.slice(0, half), all[half], all.slice(half + 1)];
      const seal = db.rows(`SELECT CONCAT(SealTransactionCount, '|', CAST(SealRevenue AS bigint)) FROM dbo.NightAuditLog WHERE Action = 0 AND [Date] = '${date}'`);
      const ledger = db.rows(`SELECT CONCAT(COUNT(*), '|', CAST(SUM(CASE WHEN Nature = 0 THEN Total ELSE 0 END) AS bigint)) FROM dbo.[Transaction] WHERE CAST(DateSystem AS date) = '${date}' AND PostMode <> 2`);
      equal('Đóng ngày lúc đang ghi tiền: số niêm phong bằng sổ của ngày đó', seal, ledger);
      const late = db.rows(`SELECT COUNT(*) FROM dbo.[Transaction] WHERE CAST(DateSystem AS date) > '${date}'`);
      equal('Đóng ngày lúc đang ghi tiền: không khoản nào tự sang ngày mới', late, ['0']);
      equal('Đóng ngày lúc đang ghi tiền: khoản xếp hàng trước được ghi vào ngày cũ', codes(before), before.map(() => 'OK'));
      equal('Đóng ngày lúc đang ghi tiền: khoản xếp hàng sau bị từ chối vì ngày đã đổi', codes(after), after.map(() => 'ERR-DAY'));
      return closed;
    },
  };
}
