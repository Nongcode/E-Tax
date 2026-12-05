/**
 * Bridge JS → C# via WebView2 postMessage
 * C# → JS via ExecuteScriptAsync("etax.receive(json)")
 */
const bridge = (() => {
  const handlers = {};

  // JS → C#
  function send(action, payload = {}) {
    const msg = JSON.stringify({ action, payload });
    if (window.chrome?.webview) {
      window.chrome.webview.postMessage(msg);
    } else {
      // Dev mode: mock responses
      console.log('[Bridge→C#]', action, payload);
      _mockResponse(action, payload);
    }
  }

  // C# → JS via PostWebMessageAsString (không giới hạn kích thước)
  if (window.chrome?.webview) {
    window.chrome.webview.addEventListener('message', e => {
      try {
        const msg = JSON.parse(e.data);
        const handler = handlers[msg.action];
        if (handler) handler(msg.payload);
        else console.warn('[Bridge] unknown action:', msg.action);
      } catch(err) { console.error('[Bridge] parse error', err, e.data?.slice?.(0,200)); }
    });
  }
  // Fallback cho dev mode (ExecuteScriptAsync cũ)
  window.etaxReceive = function(jsonStr) {
    try {
      const msg = JSON.parse(jsonStr);
      const handler = handlers[msg.action];
      if (handler) handler(msg.payload);
      else console.warn('[Bridge] unknown action:', msg.action);
    } catch(e) { console.error('[Bridge] parse error', e); }
  };

  function on(action, fn) { handlers[action] = fn; }

  // Dev/demo mock
  let _demoProfiles = [
    { id: 'demo1', name: 'Công ty CP Công nghệ A', source: 'gdt', gdtTaxCode: '0109825288', vinTaxCode: null, lastSync: '15:06 04/12/2026' },
    { id: 'demo2', name: 'CP TM DV Quỳnh Hoa Craft', source: 'gdt', gdtTaxCode: '0110443702', vinTaxCode: null, lastSync: '17:41 03/12/2026' },
  ];
  let _demoLast = 'demo2';

  function _mockResponse(action, payload) {
    setTimeout(() => {
      if (action === 'loadCaptcha') {
        handlers.captchaLoaded?.({ key: 'demo', svg: _demoCaptchaSvg() });
      }
      if (action === 'login') {
        handlers.loginResult?.({ ok: true, username: payload.username });
      }
      if (action === 'search') {
        // Mô phỏng tiến trình đồng bộ (chỉ dùng khi chạy thử ngoài app)
        const r = { source: 'Tổng cục Thuế', range: `${payload.from} – ${payload.to}`, phase: 'sold', note: null,
          sold: { got: 0, total: 101 }, bought: { got: 0, total: null }, files: { got: 0, total: null } };
        const steps = [
          () => { r.sold.got = 50; }, () => { r.sold.got = 101; r.sold.done = true; r.phase = 'bought'; },
          () => { r.bought.total = 120; r.bought.got = 50; }, () => { r.bought.got = 120; r.bought.done = true; r.phase = 'files'; r.files.total = 30; },
          () => { r.files.got = 12; }, () => { r.files.got = 28; r.files.failed = 2; r.files.done = true; },
        ];
        let i = 0;
        const tick = () => {
          if (i < steps.length) { steps[i++](); handlers.syncProgress?.(r); setTimeout(tick, payload.fast ? 10 : 600); return; }
          handlers.searchResult?.({ invoices: _demoInvoices(), total: 20, sync: true });
          const fail = payload.fail;
          handlers.syncDone?.({ ok: !fail, error: fail ? 'Cổng thuế trả lỗi khi lấy Mua vào 01/11–30/11/2026 (HTTP 200).' : null,
            warnings: payload.warn ? ['2 hóa đơn chưa tải được file gốc. Bấm Đồng bộ lại để thử tiếp.'] : [],
            report: r, at: '18:40 04/12/2026',
            changes: { added: 3, other: 1, unchanged: 96, saved: fail ? ['Bán ra'] : ['Bán ra', 'Mua vào'],
              status: [ { type: 'Bán ra', invoice: 'C26TMK-141', party: 'CÔNG TY TNHH THƯƠNG MẠI ABC', from: 'Hợp lệ', to: 'Bị thay thế' },
                        { type: 'Mua vào', invoice: 'C26TRD-69245', party: 'CÔNG TY CP XYZ', from: 'Hợp lệ', to: 'Bị điều chỉnh' } ] } });
        };
        tick();
      }
      if (action === 'getStatus') {
        handlers.statusUpdate?.({ user: payload.username || 'Demo', license: 'Dùng thử', daysLeft: 25 });
      }
      // Hồ sơ (chỉ dùng khi chạy thử ngoài app)
      const sendProfiles = () => handlers.profiles?.({ profiles: _demoProfiles, lastProfileId: _demoLast });
      const open = id => {
        const p = _demoProfiles.find(x => x.id === id);
        if (!p) return;
        _demoLast = id;
        handlers.profileOpened?.({ profile: p, gdtLoggedIn: false, expires: null });
        handlers.searchResult?.({ invoices: p.gdtTaxCode ? _demoInvoices() : [], total: p.gdtTaxCode ? 20 : 0 });
      };
      if (action === 'listProfiles') sendProfiles();
      if (action === 'openProfile') open(payload.id);
      if (action === 'createProfile') {
        const p = { id: 'demo' + (_demoProfiles.length + 1), name: payload.name, source: 'gdt', gdtTaxCode: null, vinTaxCode: null, lastSync: null };
        _demoProfiles.push(p);
        open(p.id);
      }
      if (action === 'renameProfile') {
        const p = _demoProfiles.find(x => x.id === payload.id);
        if (p) p.name = payload.name;
        sendProfiles();
      }
      if (action === 'deleteProfile') {
        _demoProfiles = _demoProfiles.filter(x => x.id !== payload.id);
        if (_demoLast === payload.id) _demoLast = null;
        sendProfiles();
      }
    }, 400);
  }

  function _demoCaptchaSvg() {
    return `<svg xmlns="http://www.w3.org/2000/svg" width="120" height="36">
      <rect width="120" height="36" fill="#f0f4f8"/>
      <text x="10" y="24" font-size="20" font-family="monospace" fill="#1a365d" letter-spacing="6">A3B7</text>
    </svg>`;
  }

  function _demoInvoices() {
    const statuses = ['Hợp lệ','Chưa đọc','Đang đọc','Duyệt xong'];
    const sellers = ['CÔNG TY TNHH ABC','CÔNG TY CP XYZ VIỆT NAM','CTY TNHH TM DV HOÀNG GIA','CÔNG TY CP CÔNG NGHỆ VIETSOFT','CTY TNHH SX TM MINH PHÁT'];
    const result = [];
    for (let i = 1; i <= 20; i++) {
      const isSold = i % 3 !== 0;
      result.push({
        id: `HD${String(i).padStart(4,'0')}`,
        Ma_so_thue: `010${String(1000000 + i * 7).slice(1)}`,
        Ky_hieu_ma_so: '1' + (i % 3 === 0 ? 'C' : 'B'),
        Ky_hieu_hoa_don: 'AB/' + (22 + i % 4),
        So_hoa_don: String(1000 + i * 13),
        Ngay_lap: `${String(Math.floor(i/3)*3 + 1).padStart(2,'0')}/11/2026 ${String(8 + i % 10).padStart(2,'0')}:${String(i * 7 % 60).padStart(2,'0')}`,
        Thong_tin_hoa_don: sellers[i % sellers.length],
        Tong_tien_thanh_toan: (i * 1234567 + 500000),
        Tong_tien_thue: (i * 123456),
        Trang_thai_hoa_don: i % 4,
        Loai_hoa_don: isSold ? 'Bán ra' : 'Mua vào',
      });
    }
    return result;
  }

  return { send, on };
})();
