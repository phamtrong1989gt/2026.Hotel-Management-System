// scripts/e2e/channel-story.mjs — kênh bán Hotel Link từ đầu tới cuối trên CSDL thử, với máy chủ Hotel Link GIẢ (scripts/hotellink-sim). Không bao giờ gọi Hotel Link thật.
// Chạy: node scripts/e2e/e2e.mjs --story channel --dll .local/run-e2e/App.Api.PMS.dll
import https from 'node:https';
import { randomUUID } from 'node:crypto';

const PRICE = 800_000;
const RATE = 900_000;
const ORDER = { Pending: 0, Applied: 1, NeedAction: 2, Failed: 3, Handled: 4, TestOnly: 5, Ignored: 6, Superseded: 7 };
const ROOM = { Booked: 1, Checkin: 3 };
const MODE = { Test: 0, Live: 1 };
const GUEST = { name: 'Trần Khách Kênh', phone: '0912345678', email: 'khach.kenh@example.com' };

const iso = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
const day = (offset) => { const d = new Date(); d.setDate(d.getDate() + offset); return iso(d); };
const at = (date, time = '00:00') => `${date}T${time}:00`;
const wait = (ms) => new Promise((r) => setTimeout(r, ms));

/** Gọi webhook của API thử như Hotel Link gọi: không đăng nhập, chứng chỉ dev nên bỏ kiểm chứng chỉ, chỉ tới máy này. */
const callWebhook = (url) => new Promise((resolve, reject) => {
  const u = new URL(url);
  if (u.hostname !== 'localhost') throw new Error('Chỉ gọi webhook của máy này');
  const req = https.request(u, { method: 'POST', rejectUnauthorized: false, headers: { 'content-type': 'application/json' } }, (res) => {
    let text = ''; res.on('data', (c) => { text += c; }); res.on('end', () => resolve({ status: res.statusCode, text }));
  });
  req.once('error', reject);
  req.end('{"event":"booking"}');
});

/** Tham số như `runStory` của story.mjs, thêm `sim` = `{ port, hotelId, key }` của máy chủ giả lập và `serverLogs()` = mọi chữ API đã ghi ra log của lượt chạy này. */
export async function runChannelStory({ api, check, screen, look, click, press, hover, scenario, db, sim, serverLogs }) {
  const secrets = [sim.key, GUEST.phone, GUEST.email];
  const accepted = (r) => r?.status === true && ['', 'OK'].includes(String(r.data?.resultCode ?? '').toUpperCase());
  const must = async (label, method, route, body) => {
    const r = await api(method, route, body);
    const ok = accepted(r);
    check(label, ok, ok ? '' : `${r?.data?.resultCode ?? r?.httpStatus ?? ''} ${r?.message ?? ''} ${JSON.stringify(r?.errors ?? r?.data ?? '').slice(0, 400)}`);
    if (!ok) throw new Error(`Dừng ở bước: ${label}`);
    return r.data;
  };
  const get = (label, route) => must(label, 'GET', route);
  const post = (label, route, body) => must(label, 'POST', route, body);
  const equal = (label, actual, expected) => check(label, JSON.stringify(actual) === JSON.stringify(expected), `có ${JSON.stringify(actual)}, mong đợi ${JSON.stringify(expected)}`);
  const cmd = (body) => ({ ...body, requestId: randomUUID() });
  /** Lệnh phải bị từ chối, và câu từ chối có chữ `words`. */
  const refused = async (label, route, body, words, field) => {
    const r = await api('POST', route, body);
    check(label, r?.status !== true && (r?.message ?? '').includes(words) && (!field || r?.field === field), `có ${JSON.stringify({ status: r?.status, message: r?.message, field: r?.field })}`);
  };
  const onSim = async (name, body) => {
    const r = await fetch(`http://127.0.0.1:${sim.port}/sim/${name}`, name === 'state' ? {} : { method: 'POST', body: JSON.stringify(body ?? {}) });
    const data = await r.json();
    if (!r.ok) throw new Error(`Bản giả lập từ chối «${name}»: ${data.error}`);
    return data;
  };
  const config = async () => { const r = await api('GET', 'ChannelConfig/Get'); if (r?.status !== true) throw new Error(`Không đọc được cấu hình: ${r?.message}`); return r.data; };
  /** Lưu một thẻ của màn Cấu hình, kèm mốc của bản đang có. */
  const save = async (label, action, body) => post(label, `ChannelConfig/${action}`, { ...body, expectedUpdatedDate: (await config()).updatedDate });
  /** «Kiểm tra kết nối» và «Lấy loại phòng» có giãn cách vài giây giữa hai lần bấm. */
  const slowly = async (route) => { let r = await api('POST', route, {}); for (let i = 0; i < 20 && /thử lại sau vài giây/.test(r?.message ?? ''); i++) { await wait(1000); r = await api('POST', route, {}); } return r; };
  /** «Kéo ngay»; job đang kéo thì chờ rồi kéo lại, vì bước sau cần đơn vừa tạo. */
  const pull = async () => { let r; for (let i = 0; i < 40; i++) { r = await api('POST', 'ChannelOrder/PullNow', {}); if (!r?.data?.busy && !/đang nhận đơn|lượt khác/i.test(r?.message ?? '')) return r; await wait(1000); } return r; };
  const orders = async (code) => { const r = await api('GET', `ChannelOrder/SearchPaged?PageIndex=1&PageSize=50&Code=${code}`); const list = r?.data?.items ?? r?.data ?? []; return list.filter((x) => x.code === code).sort((a, b) => b.id - a.id); };
  const latest = async (code) => (await orders(code))[0];
  const live = (code) => db.rows(`SELECT CONCAT(t.Code, '|', CONVERT(char(10), rr.CheckInTime, 23), '|', CONVERT(char(10), rr.CheckOutTime, 23)) FROM dbo.ReservationRoom rr JOIN dbo.Reservation r ON r.Id = rr.ReservationId JOIN dbo.RoomType t ON t.Id = rr.RoomTypeId WHERE r.OnlineCode = N'${code}' AND rr.Status = ${ROOM.Booked} ORDER BY rr.Id`);
  const money = (code) => Number(db.rows(`SELECT CAST(ISNULL(SUM(p.Price), 0) AS bigint) FROM dbo.ReservationRoomPrice p JOIN dbo.ReservationRoom rr ON rr.Id = p.ReservationRoomId JOIN dbo.Reservation r ON r.Id = rr.ReservationId WHERE r.OnlineCode = N'${code}' AND rr.Status = ${ROOM.Booked} AND p.IsEffective = 1`)[0]);
  const shows = async (route, name, texts) => { const seen = await screen(route, name, texts); for (const t of texts) check(`màn ${name} có «${t}»`, seen.includes(t), `chữ trên màn: ${seen.slice(0, 400)}`); };

  scenario('K0. Khách sạn thử');
  const units = await get('danh sách đơn vị từ SSO', 'Hotel/SearchDepartments');
  const unit = units.find((u) => u.code === 'KS01') ?? units[0];
  await post('tạo khách sạn, tự nạp danh mục chuẩn', 'Hotel/CreateHotel', {
    code: unit.code, name: 'E2E Khách sạn kênh bán', taxCode: '0100109106', settingCheckInTime: '14:00', settingCheckOutTime: '12:00', minutesBlock: 10, initialBusinessDate: at(day(0)), confirmWarnings: true,
  });
  const zone = await post('khu vực', 'Zone/Create', { code: 'E2E-KV', name: 'Khu chính', type: 0, status: true });
  const floor = await post('tầng', 'Floor/Create', { zoneId: zone.id, code: 'E2E-T1', name: 'Tầng 1', order: 1, status: true });
  const types = {};
  for (const [i, code] of ['STD', 'DLX', 'SUP'].entries()) types[code] = (await post(`loại phòng ${code}`, 'RoomType/Create', { code: `E2E-${code}`, name: `Thử ${code}`, guestNumber: 2, order: 90 + i, status: true })).id;
  const rooms = {};
  for (const [i, [code, type]] of [['E101', 'STD'], ['E102', 'STD'], ['E103', 'STD'], ['E104', 'STD'], ['E201', 'DLX'], ['E202', 'DLX'], ['E301', 'SUP']].entries()) rooms[code] = (await post(`phòng ${code}`, 'Room/Create', { zoneId: zone.id, floorId: floor.id, roomTypeId: types[type], code, order: i + 1, status: true })).id;
  const form = await get('dữ liệu nền của màn đặt phòng', 'Reservation/GetFormContext');
  const dates = Array.from({ length: 25 }, (_, i) => day(i));
  await post('bảng giá ngày', 'TicketPriceForDay/Apply', {
    fromDate: at(dates[0]), toDate: at(dates.at(-1)), roomTypeIds: Object.values(types), partnerGroupId: form.defaultPartner.partnerGroupId,
    cells: Object.values(types).flatMap((roomTypeId) => dates.map((date) => ({ roomTypeId, date: at(date), oldPrice: null, newPrice: PRICE }))),
  });
  const { nationalities } = await post('danh mục quốc tịch', '/App/CategoryData?keys=nationalities', {});
  const vn = (nationalities ?? []).find((n) => /^VN/i.test(n.code) || /vi[eệ]t nam/i.test(n.name))?.id;

  scenario('K1. Cấu hình Hotel Link');
  let c = await config();
  equal('khách sạn mới: đang tắt, chưa có khoá', [c.active, c.hasAuthKey, c.available], [false, false, true]);
  await post('bật công tắc', 'ChannelConfig/SetActive', { active: true });
  await refused('lưu kết nối mà thiếu khoá', 'ChannelConfig/SaveConnection', { propertyCode: sim.hotelId, authKey: null, mode: MODE.Test, expectedUpdatedDate: (await config()).updatedDate }, 'Khoá xác thực không được để trống', 'AuthKey');
  await save('lưu kết nối với khoá sai', 'SaveConnection', { propertyCode: sim.hotelId, authKey: 'KHOA-SAI', mode: MODE.Test });
  check('kiểm tra kết nối với khoá sai thì báo từ chối', (await slowly('ChannelConfig/TestConnection'))?.status !== true);
  c = await config();
  equal('dải trạng thái: kết nối hỏng', [c.lastAuthOk, c.band], [false, 'failed']);
  await save('đổi sang khoá đúng', 'SaveConnection', { propertyCode: sim.hotelId, authKey: sim.key, mode: MODE.Test });
  check('kiểm tra kết nối đạt', (await slowly('ChannelConfig/TestConnection'))?.status === true);
  const fetched = await slowly('ChannelConfig/FetchRoomTypes');
  equal('lấy được bốn loại phòng của Hotel Link', (fetched?.data ?? []).map((x) => x.code), ['SIM-STD', 'SIM-SUP', 'SIM-DLX', 'SIM-FAM']);
  await refused('chưa ghép phòng, chưa chọn mặc định thì chưa chuyển Chạy thật được', 'ChannelConfig/SaveConnection', { propertyCode: sim.hotelId, authKey: null, mode: MODE.Live, expectedUpdatedDate: (await config()).updatedDate }, 'ghép ít nhất một loại phòng', 'Mode');
  const map = (lines) => ({ lines: lines.map(([code, channelRoomCode, reserveRooms]) => ({ roomTypeId: types[code], channelRoomCode, reserveRooms })) });
  await refused('hai loại phòng ghép cùng một loại của Hotel Link', 'ChannelConfig/SaveRoomMap', { ...map([['STD', 'SIM-STD', 0], ['DLX', 'SIM-STD', 0]]), expectedUpdatedDate: (await config()).updatedDate }, 'đã ghép ở dòng khác', `code_${types.DLX}`);
  await save('ghép STD (giữ lại 1 phòng) và DLX', 'SaveRoomMap', map([['STD', 'SIM-STD', 1], ['DLX', 'SIM-DLX', 0]]));
  await save('chọn mặc định cho đơn', 'SaveDefaults', { bookingStatusId: form.bookingStatuses[0].id, partnerId: form.defaultPartner.id, paymentId: form.payments[0].id });
  // Chu kỳ kéo 1 ngày và chưa tự đẩy (lượt đẩy cũng kéo đơn trước): job không chen vào giữa các bước kéo tay bên dưới, và lượt kéo do webhook là lượt job duy nhất.
  await save('lịch chạy: kéo đơn mỗi 1440 phút', 'SaveSchedule', { pushEnabled: false, pushIntervalMinutes: 1, pushDays: 30, pullEnabled: true, pullIntervalMinutes: 1440, pullLookbackDays: 3 });
  const stale = (await config()).updatedDate;
  await save('đổi số ngày lấy lùi', 'SaveSchedule', { pushEnabled: false, pushIntervalMinutes: 1, pushDays: 30, pullEnabled: true, pullIntervalMinutes: 1440, pullLookbackDays: 2 });
  await refused('lưu bằng màn mở từ trước thì bị chặn', 'ChannelConfig/SaveSchedule', { pushEnabled: true, pushIntervalMinutes: 1, pushDays: 30, pullEnabled: true, pullIntervalMinutes: 1440, pullLookbackDays: 2, expectedUpdatedDate: stale }, 'đã được người khác thay đổi');

  scenario('K2. Chạy thử rồi Chạy thật');
  const book = (id, checkIn, checkOut, lines, more = {}) => onSim('order', { id, checkIn: day(checkIn), checkOut: day(checkOut), rooms: lines.map(([roomId, quantity = 1, rate = RATE]) => ({ roomId, quantity, rate, adults: 2 })), guest: GUEST.name, phone: GUEST.phone, email: GUEST.email, source: 'Agoda', ...more });
  await book('K-THU', 1, 2, [['SIM-STD']]);
  await pull();
  equal('Chạy thử: đơn được nhận nhưng không vào đặt phòng', [(await latest('K-THU'))?.status, live('K-THU').length], [ORDER.TestOnly, 0]);
  equal('Chạy thử: không báo «đã nhận» cho Hotel Link', (await onSim('state')).acks.length, 0);
  await save('chuyển sang Chạy thật', 'SaveConnection', { propertyCode: sim.hotelId, authKey: null, mode: MODE.Live });
  await pull();
  equal('Chạy thật: đơn đó tự vào đặt phòng đúng loại, đúng ngày', live('K-THU'), [`E2E-STD|${day(1)}|${day(2)}`]);
  equal('đã báo «đã nhận» đúng đơn đó', (await onSim('state')).acks.map((x) => x.id), ['K-THU']);

  scenario('K3. Đơn mới, sửa, huỷ');
  await book('K-A', 3, 5, [['SIM-STD', 2]], { deposit: 500000, taxFee: 100000, note: 'Tầng cao, giường đôi' });
  await pull();
  const a = await latest('K-A');
  equal('đơn mới tự áp', a?.status, ORDER.Applied);
  equal('đặt phòng có hai phòng, đúng ngày', live('K-A'), Array(2).fill(`E2E-STD|${day(3)}|${day(5)}`));
  equal('tiền phòng đúng bằng giá kênh, không cộng thêm thuế phí', money('K-A'), RATE * 2 * 2);
  equal('cọc và phí không ghi vào bill', db.rows(`SELECT COUNT(*) FROM dbo.[Transaction] t JOIN dbo.Reservation r ON r.Id = t.ReservationId WHERE r.OnlineCode = N'K-A'`), ['0']);
  await pull();
  equal('kéo lại không nhân đôi', [(await orders('K-A')).length, live('K-A').length], [1, 2]);
  await onSim('modify', { id: 'K-A', checkOut: day(6), rooms: [{ roomId: 'SIM-STD', quantity: 1, rate: 950000, adults: 2 }] });
  await pull();
  equal('khách sửa: còn một phòng, thêm một đêm', live('K-A'), [`E2E-STD|${day(3)}|${day(6)}`]);
  equal('khách sửa: giá theo bản mới', money('K-A'), 950000 * 3);
  await onSim('cancel', { id: 'K-A' });
  await pull();
  equal('khách huỷ: đặt phòng không còn phòng nào', live('K-A').length, 0);
  equal('mã đơn vẫn chỉ gắn một đặt phòng', db.rows(`SELECT COUNT(*) FROM dbo.Reservation WHERE OnlineCode = N'K-A'`), ['1']);

  await book('K-VE', 10, 11, [['SIM-STD']]);
  await pull();
  for (const [label, out] of [['kéo dài thêm một đêm', 12], ['kéo dài thêm hai đêm', 13], ['quay về đúng bản trước', 12]]) {
    await onSim('modify', { id: 'K-VE', checkOut: day(out) });
    await pull();
    equal(`khách sửa nhiều lần: ${label}`, live('K-VE'), [`E2E-STD|${day(10)}|${day(out)}`]);
  }
  const versions = (await orders('K-VE')).length;
  await pull();
  equal('kéo thêm lượt nữa không sinh phiên bản mới', (await orders('K-VE')).length, versions);

  await book('K-KIN', 10, 11, [['SIM-DLX']], { phone: '', email: '' });
  await pull();
  equal('trang bán giấu điện thoại và email: đơn vẫn vào đặt phòng', [(await latest('K-KIN'))?.status, live('K-KIN').length], [ORDER.Applied, 1]);

  scenario('K4. Đơn vướng');
  await book('K-SUP', 3, 4, [['SIM-SUP']]);
  await pull();
  let x = await latest('K-SUP');
  check('loại phòng chưa ghép: đơn vào Cần xử lý', x?.status === ORDER.NeedAction && x.reasonMessage?.includes('chưa ghép'), JSON.stringify(x));
  check('đơn đó chưa báo «đã nhận»', !(await onSim('state')).acks.some((k) => k.id === 'K-SUP'));
  await save('ghép thêm loại SUP', 'SaveRoomMap', map([['SUP', 'SIM-SUP', 0]]));
  await pull();
  equal('ghép xong thì đơn tự vào đặt phòng', [(await latest('K-SUP'))?.status, live('K-SUP').length], [ORDER.Applied, 1]);

  await book('K-DAY', 7, 9, [['SIM-DLX', 3]]);
  await pull();
  x = await latest('K-DAY');
  check('hết phòng: đơn vào Cần xử lý, cho phép áp dù hết phòng', x?.status === ORDER.NeedAction && x.canOverbook && /^Hết /.test(x.reasonMessage ?? ''), JSON.stringify(x));
  await refused('áp dù hết phòng phải có lý do', 'ChannelOrder/ApplyOverbook', { id: x.id, reason: ' ' }, 'Nhập lý do', 'Reason');
  await post('áp dù hết phòng', 'ChannelOrder/ApplyOverbook', { id: x.id, reason: 'Đã báo khách đổi loại phòng' });
  equal('đơn vượt số phòng đã vào đặt phòng', [(await latest('K-DAY'))?.status, live('K-DAY').length], [ORDER.Applied, 3]);

  await onSim('order', { id: 'K-GIA', checkIn: day(3), checkOut: day(5), rooms: [{ roomId: 'SIM-STD', rate: RATE, missingNights: [day(4)] }], guest: GUEST.name });
  await pull();
  x = await latest('K-GIA');
  check('thiếu giá một đêm: đơn vào Cần xử lý', x?.status === ORDER.NeedAction && x.reasonMessage?.includes('không gửi giá đêm'), JSON.stringify(x));
  const manual = await post('lễ tân tự tạo đặt phòng cho đơn thiếu giá', 'Reservation/CreateReservation', cmd({
    partnerId: form.defaultPartner.id, bookingStatusId: form.bookingStatuses[0].id, paymentId: form.payments[0].id, ordererFullName: 'E2E xử lý tay', ordererPhone: '0900000001', isVisitors: false, rentalType: 0,
    checkInTime: at(day(3), '14:00'), checkOutTime: at(day(5), '12:00'), lines: [{ roomTypeId: types.STD, count: 1, adults: 1, checkInTime: at(day(3), '14:00'), checkOutTime: at(day(5), '12:00') }],
  }));
  await refused('đã xử lý tay phải nêu đúng mã đặt phòng', 'ChannelOrder/MarkHandled', { id: x.id, reason: 'Tạo tay', bookingCode: 'KHONG-CO' }, 'Không tìm thấy đặt phòng', 'BookingCode');
  await post('đánh dấu đã xử lý tay', 'ChannelOrder/MarkHandled', { id: x.id, reason: 'Tạo tay', bookingCode: manual.bookingReference });
  equal('đơn đã xử lý tay gắn với đặt phòng vừa tạo', [(await latest('K-GIA'))?.status, live('K-GIA').length], [ORDER.Handled, 1]);

  await onSim('order', { id: 'K-BO', checkIn: day(3), checkOut: day(4), rooms: [{ roomId: 'SIM-FAM', rate: RATE }], guest: GUEST.name });
  await pull();
  x = await latest('K-BO');
  await post('bỏ qua đơn', 'ChannelOrder/Ignore', { id: x.id, reason: 'Đơn thử của kênh' });
  await pull();
  equal('đơn đã bỏ qua không tự quay lại', (await orders('K-BO')).map((o) => o.status), [ORDER.Ignored]);
  await onSim('modify', { id: 'K-BO', checkOut: day(5), rooms: [{ roomId: 'SIM-STD', rate: RATE }] });
  await pull();
  x = await latest('K-BO');
  check('kênh sửa đơn đã bỏ qua: hỏi người, không tự tạo đặt phòng', x?.status === ORDER.NeedAction && /bỏ qua trước đó/.test(x.reasonMessage ?? '') && live('K-BO').length === 0, JSON.stringify(x));

  await onSim('order', { id: 'K-QUA', checkIn: day(-1), checkOut: day(1), rooms: [{ roomId: 'SIM-STD', rate: RATE }], guest: GUEST.name });
  await pull();
  x = await latest('K-QUA');
  check('ngày nhận đã qua: đơn vào Cần xử lý, nói rõ lý do', x?.status === ORDER.NeedAction && /Ngày nhận phòng đã qua/.test(x.reasonMessage ?? ''), JSON.stringify(x));
  check('đơn đó vẫn được báo «đã nhận»', (await onSim('state')).acks.some((k) => k.id === 'K-QUA'));

  // Hai đường khiến một thay đổi của khách mất tác dụng mà không ai biết.
  await book('K-MAT', 14, 15, [['SIM-SUP']]);
  await pull();
  const [linked] = db.rows("SELECT Id FROM dbo.Reservation WHERE OnlineCode = N'K-MAT'");
  const booked = await get('đặt phòng của đơn kênh', `Reservation/GetById/${linked}`);
  await post('lễ tân xoá mã trực tuyến của đặt phòng', 'Reservation/Edit', cmd({
    reservationId: booked.id, expectedStatus: booked.status, expectedUpdatedDate: booked.updatedDate, ordererFullName: booked.ordererFullName, ordererPhone: booked.ordererPhone, ordererEmail: booked.ordererEmail,
    ordererCustomerId: booked.ordererCustomerId, paymentId: booked.paymentId, bookingStatusId: booked.bookingStatusId, onlineCode: null, isVisitors: booked.isVisitors, bookingName: booked.bookingName, colorVisitors: booked.colorVisitors, isBreakfast: booked.isBreakfast ?? false, autoMoveToMain: booked.autoMoveToMain ?? false, note: booked.note,
  }));
  await onSim('cancel', { id: 'K-MAT' });
  await pull();
  x = await latest('K-MAT');
  check('khách huỷ nhưng đặt phòng không còn mang mã: hỏi người, không báo xong', x?.status === ORDER.NeedAction && /không còn mang mã/.test(x.reasonMessage ?? ''), JSON.stringify(x));

  await book('K-LAI', 14, 15, [['SIM-STD']], { deposit: 500000, taxFee: 100000, note: 'Tầng cao, giường đôi' });
  await pull();
  await onSim('cancel', { id: 'K-LAI' });
  await pull();
  equal('đơn đã huỷ thì không còn phòng nào', live('K-LAI').length, 0);
  await onSim('modify', { id: 'K-LAI', notificationType: 'New' });
  await pull();
  x = await latest('K-LAI');
  check('trang bán mở lại đơn đã huỷ: hỏi người, không bỏ im', x?.status === ORDER.NeedAction && /kênh gửi lại/.test(x.reasonMessage ?? '') && live('K-LAI').length === 0, JSON.stringify(x));
  const reopened = (await orders('K-LAI')).length;
  await pull();
  equal('kéo thêm lượt nữa không sinh thêm dòng', (await orders('K-LAI')).length, reopened);

  await book('K-LA', 25, 26, [['SIM-SUP']], { notificationType: 'Weird' });
  check('đơn có loại thông báo lạ không làm hỏng lượt kéo', (await pull())?.status === true);
  x = await latest('K-LA');
  check('đơn đó vào Cần xử lý, nói rõ loại lạ, chưa tạo đặt phòng', x?.status === ORDER.NeedAction && x.reasonMessage?.includes('loại thông báo lạ «Weird»') && live('K-LA').length === 0, JSON.stringify(x));

  await book('K-NHAN', 0, 2, [['SIM-STD']]);
  await pull();
  const [inHouse] = db.rows(`SELECT CONCAT(rr.Id, '|', rr.ReservationId) FROM dbo.ReservationRoom rr JOIN dbo.Reservation r ON r.Id = rr.ReservationId WHERE r.OnlineCode = N'K-NHAN'`);
  check('đơn nhận phòng hôm nay đã vào đặt phòng', !!inHouse);
  if (inHouse) {
    const roomId = Number(inHouse.split('|')[0]);
    await post('xếp phòng E101 cho đơn kênh', 'Reservation/AssignRoom', cmd({ reservationRoomId: roomId, roomId: rooms.E101, expectedStatus: ROOM.Booked, expectedRoomId: null }));
    const pre = await get('kiểm trước khi nhận phòng', `Reservation/GetCheckInPrecheck/${roomId}`);
    if (!pre.guests.length) await post('khai khách', 'Reservation/AddNewGuest', cmd({ reservationRoomId: roomId, expectedStatus: ROOM.Booked, fullName: GUEST.name, sex: 1, phone: '0900000101', identificationType: 0, identificationCard: '001090000101', nationalityId: vn }));
    await post('nhận phòng', 'Reservation/CheckIn', cmd({ reservationRoomId: roomId, expectedStatus: ROOM.Booked, expectedRoomId: rooms.E101, expectedDate: day(0), acknowledgedWarnings: true }));
    await onSim('modify', { id: 'K-NHAN', checkOut: day(3) });
    await pull();
    x = await latest('K-NHAN');
    check('khách đã nhận phòng mà kênh gửi bản sửa: để người xử lý', x?.status === ORDER.NeedAction && x.reasonMessage?.includes('đã nhận phòng'), JSON.stringify(x));
  }

  scenario('K5. Lỗi đường truyền và webhook');
  await onSim('fault', { kind: 503, path: 'getBookings', count: 5 });
  await book('K-LOI', 5, 6, [['SIM-STD']]);
  const failed = await pull();
  check('Hotel Link lỗi: «Kéo ngay» báo chưa trả lời được', failed?.status !== true && !!failed?.message, JSON.stringify(failed));
  equal('tình trạng ghi lượt kéo lỗi', (await api('GET', 'ChannelOrder/GetStatus'))?.data?.lastPullOk, false);
  for (let i = 0; i < 5 && (await onSim('state')).calls.filter((k) => /getBookings/i.test(k.path)).slice(-1)[0]?.status === 503; i++) await pull();
  equal('hết lỗi thì đơn tới đủ', [(await latest('K-LOI'))?.status, live('K-LOI').length], [ORDER.Applied, 1]);
  await onSim('expire-tokens');
  check('mã thông báo hết hạn: tự xin lại, kéo vẫn được', (await pull())?.status === true);

  c = await config();
  check('có địa chỉ webhook trỏ về API thử', c.webhookUrl?.startsWith('https://localhost:5711/api/main/ChannelWebhook/'), String(c.webhookUrl).replace(/[^/]+$/, '***'));
  equal('webhook sai mã: trả lời y như đúng', await callWebhook(c.webhookUrl.replace(/[^/]+$/, 'x'.repeat(43))), { status: 200, text: '' });
  await book('K-WEB', 5, 6, [['SIM-DLX']]);
  equal('webhook đúng mã', await callWebhook(c.webhookUrl), { status: 200, text: '' });
  let web;
  for (let i = 0; i < 80 && !web; i++) { await wait(1000); web = await latest('K-WEB'); }
  check('trong vòng hơn một phút job tự kéo đơn về', !!web);
  if (web) equal('ghi đúng cách nhận: Hotel Link gửi sang', (await get('chi tiết đơn', `ChannelOrder/GetById/${web.id}`)).receivedVia, 1);

  scenario('K6. Đẩy phòng trống');
  // Số mong đợi tính tay từ các đơn ở trên. STD: 4 phòng, giữ lại 1 · DLX: 2 phòng · SUP: 1 phòng. Đơn vướng chưa vào đặt phòng vẫn giữ chỗ.
  const busy = {
    STD: { 0: 2 /* K-NHAN đang ở + K-QUA vướng */, 1: 2 /* K-NHAN + K-THU */, 2: 1 /* K-NHAN xin ở thêm một đêm, chờ người xử lý */, 3: 2 /* K-GIA xử lý tay + K-BO vướng */, 4: 2, 5: 1 /* K-LOI */, 10: 1 /* K-VE */, 11: 1, 14: 1 /* K-LAI chờ người xử lý */ },
    DLX: { 5: 1 /* K-WEB */, 7: 3 /* K-DAY áp dù hết phòng */, 8: 3, 10: 1 /* K-KIN */ },
    SUP: { 3: 1 /* K-SUP */, 14: 1 /* K-MAT: đặt phòng vẫn còn */, 25: 1 /* K-LA chờ người xử lý */ },
  };
  const QUOTA = { STD: [4, 1], DLX: [2, 0], SUP: [1, 0] };
  const expected = (code, n) => Math.max(0, QUOTA[code][0] - (busy[code][n] ?? 0) - QUOTA[code][1]);
  const NIGHTS = Array.from({ length: 30 }, (_, i) => i);
  const wanted = Object.fromEntries(Object.keys(QUOTA).map((code) => [code, NIGHTS.map((n) => expected(code, n))]));
  const range = { from: at(day(0)), days: 31, roomTypeIds: null };
  const board = await post('bảng số phòng 31 ngày', 'ChannelSync/Board', range);
  const base = (code) => NIGHTS.map((n) => board.rooms.find((r) => r.roomTypeId === types[code])?.cells.find((k) => String(k.date).slice(0, 10) === day(n))?.base);
  for (const code of Object.keys(QUOTA)) equal(`số PMS sẽ đẩy của ${code}, từng đêm trong 30 đêm`, base(code), wanted[code]);
  await onSim('stock', { roomId: 'SIM-STD', from: day(0), to: day(30), quantity: 4 });
  const read = await post('đọc số Hotel Link đang giữ', 'ChannelSync/ReadChannel', range);
  const held = (code, n) => read.cells.find((k) => k.roomTypeId === types[code] && String(k.date).slice(0, 10) === day(n))?.channel;
  equal('đọc đúng: STD đang mở 4, DLX chưa có số (không phải 0)', [held('STD', 0), held('STD', 30), held('DLX', 0) ?? null], [4, 4, null]);
  const holds = await post('phòng đang giữ chỗ của STD đêm thứ tư', 'ChannelSync/Holds', { roomTypeId: types.STD, date: at(day(3)) });
  equal('khung «vì sao còn N phòng»: tổng dòng = quỹ phòng − còn trống', [holds.total, holds.free, holds.rows.length, holds.base], [4, 2, 2, 1]);
  const cell = (quantity) => ({ cells: [{ roomTypeId: types.STD, date: at(day(2)), quantity }] });
  const stock = async (roomId, n) => (await onSim('state')).stock.find((k) => k.roomId === roomId && k.date === day(n))?.quantity;
  const states = (r) => r.cells.map((k) => k.state);
  const first = await post('đẩy tay một ô sửa thành 1', 'ChannelSync/Push', cell(1));
  equal('ô đó đã lên Hotel Link, ô khác giữ nguyên', [first.pushed, await stock('SIM-STD', 2), await stock('SIM-STD', 6)], [1, 1, 4]);
  const again = await post('đẩy lại đúng số đó', 'ChannelSync/Push', cell(1));
  equal('đã khớp thì không gửi nữa', [again.pushed, again.matched, states(again).length], [0, 1, 1]);
  await refused('đẩy quá quỹ phòng', 'ChannelSync/Push', cell(5), 'từ 0 đến quỹ phòng');

  const saves = async () => (await onSim('state')).calls.filter((k) => /saveInventory/i.test(k.path));
  await save('bật tự đẩy mỗi phút', 'SaveSchedule', { pushEnabled: true, pushIntervalMinutes: 1, pushDays: 30, pullEnabled: true, pullIntervalMinutes: 1440, pullLookbackDays: 2 });
  const onChannel = async () => { const { stock: all } = await onSim('state'); const map2 = new Map(all.map((k) => [`${k.roomId}|${k.date}`, k.quantity])); return Object.fromEntries(Object.keys(QUOTA).map((code) => [code, NIGHTS.map((n) => map2.get(`SIM-${code}|${day(n)}`) ?? null)])); };
  /** Chờ job (nhịp một phút, có thể mất vài lượt) cho tới khi kênh giữ đúng `want`. */
  const until = async (want) => { let now; for (const end = Date.now() + 240_000; Date.now() < end; await wait(3000)) { now = await onChannel(); if (JSON.stringify(now) === JSON.stringify(want)) return now; } return now; };
  equal('job tự đẩy: Hotel Link giữ đúng số của cả ba loại trong 30 đêm', await until(wanted), wanted);
  equal('không lần gửi nào bị Hotel Link từ chối (đoạn tối đa 10 ngày)', (await saves()).filter((k) => k.result !== true).length, 0);
  const before = (await saves()).length;
  await post('có khách đặt trực tiếp một phòng STD đêm thứ hai mươi mốt', 'Reservation/CreateReservation', cmd({
    partnerId: form.defaultPartner.id, bookingStatusId: form.bookingStatuses[0].id, paymentId: form.payments[0].id, ordererFullName: 'E2E đặt trực tiếp', ordererPhone: '0900000002', isVisitors: false, rentalType: 0,
    checkInTime: at(day(20), '14:00'), checkOutTime: at(day(21), '12:00'), lines: [{ roomTypeId: types.STD, count: 1, adults: 1, checkInTime: at(day(20), '14:00'), checkOutTime: at(day(21), '12:00') }],
  }));
  busy.STD[20] = 1;
  const after = Object.fromEntries(Object.keys(QUOTA).map((code) => [code, NIGHTS.map((n) => expected(code, n))]));
  equal('vài phút sau Hotel Link giảm đúng đêm đó', await until(after), after);
  const sent = (await saves()).slice(before).flatMap((k) => k.payload.Inventories.flatMap((i) => i.Availabilities.map((a) => [i.RoomId, a.DateRange.From, a.DateRange.To, Number(a.Quantity)])));
  equal('chỉ gửi đúng một ô thay đổi', sent, [['SIM-STD', day(20), day(20), 2]]);
  const logRows = await post('nhật ký Hotel Link, lọc việc đẩy phòng', 'ChannelSync/SearchLogs', { pageIndex: 1, pageSize: 20, op: 1 });
  check('nhật ký lọc đúng việc đẩy phòng', logRows.length > 0 && logRows.every((k) => k.op === 1), `có ${logRows.length} dòng`);
  const row = logRows[0];
  const detail = await get('dữ liệu gửi nhận của một dòng', `ChannelSync/GetLog/${row.id}`);
  check('dữ liệu gửi nhận có nội dung, không có khoá', /SIM-STD/.test(detail.requestPayload ?? '') && !JSON.stringify(detail).includes(sim.key), JSON.stringify(detail).slice(0, 300));
  await save('tắt tự đẩy', 'SaveSchedule', { pushEnabled: false, pushIntervalMinutes: 1, pushDays: 30, pullEnabled: true, pullIntervalMinutes: 1440, pullLookbackDays: 2 });

  scenario('K7. Không lộ khoá và dữ liệu khách');
  const leaks = (table, column) => secrets.map((s) => db.rows(`SELECT COUNT(*) FROM ${table} WHERE ${column} LIKE N'%${s}%'`)[0]);
  for (const column of ['RequestPayload', 'ResponsePayload', 'Message']) equal(`nhật ký Hotel Link, cột ${column}: không có khoá, điện thoại, email`, leaks('dbo.ChannelSyncLog', column), ['0', '0', '0']);
  equal('khoá lưu trong CSDL đã mã hoá', db.rows(`SELECT CONCAT(COUNT(AuthKeyEnc), '|', SUM(CHARINDEX(CAST('${sim.key}' AS varbinary(200)), AuthKeyEnc) + CHARINDEX(CAST(N'${sim.key}' AS varbinary(200)), AuthKeyEnc))) FROM dbo.ChannelConnection`), ['1|0']);
  check('màn Cấu hình không nhận khoá', !JSON.stringify(await config()).includes(sim.key));
  // Gọi dồn quá hạn mức mỗi phút: lời gọi bị chặn trước khi vào chức năng là lúc đường dẫn dễ bị ghi nguyên vào nhật ký.
  const burst = (await Promise.all(Array.from({ length: 200 }, () => callWebhook(c.webhookUrl)))).map((r) => r.status);
  check('webhook gọi dồn thì bị chặn bớt', burst.includes(429) && burst.every((x) => [200, 429].includes(x)), [...new Set(burst)].join(', '));
  await wait(1500);
  const logs = serverLogs();
  const webhookKey = c.webhookUrl.split('/').at(-1);
  equal('log của máy chủ: không có khoá, điện thoại, email, mã webhook', [logs.length > 1000, ...[...secrets, webhookKey].map((s) => logs.includes(s))], [true, false, false, false, false]);

  scenario('K8. Màn thật');
  const has = (label, seen, texts) => { for (const t of texts) check(`${label}: có «${t}»`, seen.includes(t), seen ? `chữ đang hiện: ${seen.slice(0, 400)}` : 'không thấy nút hoặc hộp'); };
  const opens = async (label, name, texts, row) => has(`bấm «${label}»`, await press(label, name, texts, row), texts);
  await shows('channel-config', 'kenh-cau-hinh', ['Kết nối', 'Ghép loại phòng', 'Chạy thật', 'Standard Double']);
  await wait(6000);   // «Kiểm tra kết nối» có giãn cách vài giây giữa hai lần bấm
  await click('Kiểm tra kết nối');
  has('kiểm tra kết nối trên màn', await look('#main', 'kenh-cau-hinh-ket-noi', ['Đã kết nối']), ['Đã kết nối']);

  await shows('channel-order', 'kenh-don', ['K-NHAN', 'Cần xử lý', 'Agoda']);
  await click('Trạng thái Cần xử lý');
  await wait(1500);
  await opens('Xem chi tiết', 'kenh-don-chi-tiet', ['Đơn K-LAI', 'kênh gửi lại', 'Tiền từ kênh', 'Lịch sử xử lý'], 'K-LAI');
  await opens('Bỏ qua', 'kenh-don-bo-qua', ['K-LAI', 'Lý do']);

  await shows('channel-sync', 'kenh-dong-bo', ['Thử STD', 'Quỹ phòng', 'Đọc từ Hotel Link']);
  await onSim('stock', { roomId: 'SIM-STD', from: day(6), to: day(6), quantity: 4 });
  await click('Đọc từ Hotel Link');
  const compared = await look('#main', 'kenh-dong-bo-da-doc', ['Đẩy 1 ô thay đổi']);
  has('kênh mở dư một đêm: màn chỉ ra đúng một ô', compared, ['Đẩy 1 ô thay đổi']);
  equal('đọc đủ: màn không hiện câu cảnh báo nào', compared.includes('Thực hiện thao tác'), false);
  const why = await hover('tr:has([title="Thử STD"]) td:nth-child(4) .csb__cell', 'g-popover-panel', 'kenh-dong-bo-vi-sao', ['In-house', 'Còn trống', 'Đơn kênh chờ xử lý']);
  has('đưa chuột vào ô STD đêm nay', why, ['In-house', 'Còn trống', 'Đơn kênh chờ xử lý', 'Chờ xử lý']);
  await opens('Đẩy 1 ô thay đổi', 'kenh-dong-bo-hoi', ['Đẩy lên Hotel Link', 'Đẩy 1 ô của 1 loại phòng']);
  await click('Đẩy');
  has('đẩy xong màn nói rõ kết quả', await look('g-snackbar', 'kenh-dong-bo-da-day', ['Đã đẩy 1 ô']), ['Đã đẩy 1 ô']);
  equal('Hotel Link đã về đúng số', await stock('SIM-STD', 6), 3);
  await opens('Nhật ký Hotel Link', 'kenh-nhat-ky', ['Nhật ký Hotel Link', 'Kết quả', 'Đẩy phòng trống']);
  await opens('Dữ liệu gửi nhận', 'kenh-du-lieu-gui-nhan', ['Dữ liệu gửi', 'Dữ liệu nhận', 'SIM-STD'], 'Đẩy phòng trống');
}
