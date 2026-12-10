/* ── Column definitions ── */
// hidden: true = ẩn mặc định, user bật trong panel Cột
const COL_DEFS = [
  { key: 'chk',      label: '',                  fixed: true,  defaultW: 36 },
  { key: 'stt',      label: '#',                 fixed: true,  defaultW: 36 },
  { key: 'tthai',    label: 'Trạng thái',        fixed: false, defaultW: 110 },
  { key: 'mst',      label: 'MST người bán',     fixed: false, defaultW: 130, sortable: true },
  { key: 'khms',     label: 'KH mẫu số',         fixed: false, defaultW: 70  },
  { key: 'ky',       label: 'Ký hiệu HĐ',       fixed: false, defaultW: 110 },
  { key: 'so',       label: 'Số HĐ',            fixed: false, defaultW: 80 },
  { key: 'ngay',     label: 'Ngày lập',         fixed: false, defaultW: 90,  sortable: true },
  { key: 'ngayky',   label: 'Ngày ký',          fixed: false, defaultW: 90  },
  { key: 'ncc',      label: 'Tên người bán',    fixed: false, defaultW: 220 },
  { key: 'mstnm',    label: 'MST người mua',    fixed: false, defaultW: 130 },
  { key: 'tennm',    label: 'Tên người mua',    fixed: false, defaultW: 180 },
  { key: 'chuathue', label: 'Tiền chưa thuế',   fixed: false, defaultW: 120 },
  { key: 'thue',     label: 'Tiền thuế',        fixed: false, defaultW: 110 },
  { key: 'chietkhau',label: 'Chiết khấu',       fixed: false, defaultW: 110 },
  { key: 'dvtte',    label: 'Đơn vị tiền tệ',   fixed: false, defaultW: 70  },
  { key: 'tien',     label: 'Thanh toán',       fixed: false, defaultW: 120 },
  { key: 'kqkt',     label: 'Kết quả KT',       fixed: false, defaultW: 100, hidden: true },
  { key: 'loai',     label: 'Loại',             fixed: false, defaultW: 90 },
  { key: 'hdgoc',    label: 'HĐ liên quan',     fixed: false, defaultW: 110, hidden: true },
];

/* ── Bộ cột theo nguồn: nhãn, thứ tự, cột ẩn mặc định ──
   SInvoice theo đúng trang "Hóa đơn đã phát hành" của SInvoice (2026-12-04). */
const SOURCE_COLS = {
  gdt: {
    labels: {},
    order: COL_DEFS.map(c => c.key),
    hidden: COL_DEFS.filter(c => c.hidden).map(c => c.key),
  },
  viettel: {
    labels: {
      khms: 'Mẫu hóa đơn', ky: 'Ký hiệu', so: 'Số hóa đơn', ngay: 'Ngày lập',
      tennm: 'Tên người mua', mstnm: 'MST người mua',
      chuathue: 'Tổng trước thuế', thue: 'Tiền thuế', tien: 'Tổng tiền', dvtte: 'Loại tiền',
      tthai: 'Trạng thái', hdgoc: 'Số HĐ gốc',
    },
    order: ['chk', 'stt', 'khms', 'ky', 'so', 'ngay', 'tennm', 'mstnm', 'chuathue', 'thue', 'tien', 'dvtte', 'tthai', 'hdgoc',
            'mst', 'ncc', 'ngayky', 'chietkhau', 'kqkt', 'loai'],
    // Người bán là chính mình, chỉ có bán ra, không có ngày ký/chiết khấu/kết quả kiểm tra riêng
    hidden: ['mst', 'ncc', 'ngayky', 'chietkhau', 'kqkt', 'loai'],
    // Nhãn SInvoice dài hơn nhãn cổng thuế
    widths: { khms: 100, ky: 90, so: 100, tennm: 260, tthai: 230, hdgoc: 110 },
  },
  easyinvoice: {
    labels: {
      khms: 'Mẫu hóa đơn', ky: 'Ký hiệu', so: 'Số hóa đơn', ngay: 'Ngày lập',
      tennm: 'Tên người mua', mstnm: 'MST người mua',
      chuathue: 'Tiền chưa thuế', thue: 'Tiền thuế', tien: 'Tổng tiền', dvtte: 'Loại tiền',
      tthai: 'Trạng thái', kqkt: 'KQ CQT',
    },
    order: ['chk', 'stt', 'khms', 'ky', 'so', 'ngay', 'tennm', 'mstnm', 'chuathue', 'thue', 'tien', 'tthai', 'kqkt',
            'dvtte', 'mst', 'ncc', 'ngayky', 'chietkhau', 'hdgoc', 'loai'],
    hidden: ['mst', 'ncc', 'ngayky', 'chietkhau', 'hdgoc', 'loai', 'dvtte'],
    widths: { khms: 95, ky: 90, so: 90, tennm: 250, tthai: 170, kqkt: 110 },
  },
};
const colLabel = key => SOURCE_COLS[state.mode]?.labels[key] ?? COL_DEFS.find(c => c.key === key)?.label ?? key;

/** Mỗi nguồn nhớ cách sắp xếp/ẩn/độ rộng cột riêng trong phiên. */
const savedCols = {};
function switchColumns(from, to) {
  if (from) savedCols[from] = { order: [...state.colOrder], hidden: new Set(state.hiddenCols), widths: { ...state.colWidths } };
  const saved = savedCols[to];
  const cfg = SOURCE_COLS[to] || SOURCE_COLS.gdt;
  state.colOrder = saved ? [...saved.order] : [...cfg.order];
  state.hiddenCols = saved ? new Set(saved.hidden) : new Set(cfg.hidden);
  state.colWidths = saved
    ? { ...saved.widths }
    : { ...Object.fromEntries(COL_DEFS.map(c => [c.key, c.defaultW || 120])), ...(cfg.widths || {}) };
}

/* ── State ── */
const state = {
  invoices: [],
  filtered: [],
  selected: new Set(),
  activeTab: 'bought',
  detailOpen: false,
  detailInvoice: null,
  sortCol: 'Ngay_lap',
  sortDir: 'desc',
  filters: {},
  colFilters: {},
  loggedIn: false,
  auth: { gdt: false, viettel: false, easyinvoice: false },   // còn phiên hợp lệ theo từng nguồn
  lastUsername: '',
  profile: null,      // hồ sơ đang mở
  gdtExpires: null,
  username: '',
  searching: false,
  colOrder: COL_DEFS.map(c => c.key),
  hiddenCols: new Set(COL_DEFS.filter(c => c.hidden).map(c => c.key)),
  colWidths: Object.fromEntries(COL_DEFS.map(c => [c.key, c.defaultW || 120])),
  mode: 'gdt',   // 'gdt' | 'viettel'
};

/* ── Helpers ── */
const $ = id => document.getElementById(id);
const fmt = n => n == null ? '—' : Number(n).toLocaleString('vi-VN') + ' đ';
const fmtDate = s => {
  if (!s) return '—';
  // Cổng thuế trả giờ UTC ("...T17:00:00Z") → đổi sang ngày theo giờ Việt Nam (UTC+7) như InvoiceDate bên C#
  if (/^\d{4}-\d{2}-\d{2}T.*(Z|[+-]\d{2}:?\d{2})$/i.test(s)) {
    const t = new Date(s);
    if (!isNaN(t)) {
      const vn = new Date(t.getTime() + 7 * 3600 * 1000);
      const p = n => String(n).padStart(2, '0');
      return `${p(vn.getUTCDate())}/${p(vn.getUTCMonth() + 1)}/${vn.getUTCFullYear()}`;
    }
  }
  const d = s.split(' ')[0].split('T')[0]; // "yyyy-MM-dd"
  const [y, m, day] = d.split('-');
  return day && m && y ? `${day}/${m}/${y}` : d;
};

/* Nhãn trạng thái SInvoice (adjustmentType + adjustedStatus), giống cột "Trạng thái" trên web SInvoice */
const SINVOICE_STATUS = {
  '1':     ['green',  '✓', 'Đã phát hành'],
  '3':     ['blue',   '↻', 'Hóa đơn thay thế'],
  '5':     ['yellow', '△', 'Hóa đơn điều chỉnh thông tin'],
  '8':     ['yellow', '△', 'Hóa đơn điều chỉnh nhiều yếu tố'],
  '9':     ['yellow', '△', 'Hóa đơn điều chỉnh tiền'],
  '7':     ['slate',  '✕', 'Hóa đơn xóa bỏ'],
  '11':    ['purple', '!', 'Hóa đơn sai sót'],
  'adj:1':    ['teal',   '△', 'Bị điều chỉnh thông tin'],
  'adj:2':    ['teal',   '△', 'Bị điều chỉnh tiền'],
  'adj:3':    ['purple', '↻', 'Bị thay thế'],
  'easy:1':   ['green',  '✓', 'Đã phát hành'],
  'easy:tt':  ['blue',   '↻', 'Đã phát hành (TT)'],
  'easy:dc':  ['yellow', '△', 'Đã phát hành (ĐC)'],
  'easy:btt': ['purple', '↻', 'Bị thay thế'],
  'easy:bdc': ['teal',   '△', 'Bị điều chỉnh'],
  'easy:huy': ['slate',  '✕', 'Đã hủy'],
  'easy:khl': ['warn',   '!', 'CQT không hợp lệ'],
};

function statusBadge(inv) {
  if (inv.Ma_dieu_chinh_nguon != null) {
    const [color, icon, text] = SINVOICE_STATUS[inv.Ma_dieu_chinh_nguon] || ['gray', '?', 'Loại ' + inv.Ma_dieu_chinh_nguon];
    return `<span class="badge ${color}">${icon} ${text}</span>`;
  }
  const s = inv.Trang_thai_hoa_don;
  // Khớp InvoiceClassifier.RelationOf bên C#
  if (s === 1) return `<span class="badge green">✓ Hợp lệ</span>`;
  if (s === 2) return `<span class="badge blue">↻ Thay thế</span>`;
  if (s === 3) return `<span class="badge yellow">△ Điều chỉnh</span>`;
  if (s === 4) return `<span class="badge purple">↻ Bị thay thế</span>`;
  if (s === 5) return `<span class="badge teal">△ Bị điều chỉnh</span>`;
  if (s === 6) return `<span class="badge slate">✕ Đã hủy</span>`;
  return `<span class="badge gray">? Không rõ</span>`;
}

/* ── KPI bar ── */
// Khớp TaxableInvoices.IsIncluded bên C#: gốc, thay thế, điều chỉnh, bị điều chỉnh được tính; bị thay thế, bị hủy, không rõ thì không
const isTaxable = inv => [1, 2, 3, 5].includes(inv.Trang_thai_hoa_don);
const invTotal = i => i.Tong_tien_thanh_toan ?? ((i.Tong_tien_chua_thue || 0) + (i.Tong_tien_thue || 0));

/**
 * Hóa đơn cần chú ý: chỉ trạng thái bất thường (bị thay thế, bị điều chỉnh, đã hủy, sai sót, không rõ).
 * Trả về Map id → lý do.
 */
function attentionOf(list) {
  const out = new Map();
  const add = (inv, why) => out.set(inv.id, out.has(inv.id) ? out.get(inv.id) + '; ' + why : why);
  for (const inv of list) {
    const s = inv.Trang_thai_hoa_don;
    if (inv.Ma_dieu_chinh_nguon === '11') add(inv, 'Hóa đơn sai sót');
    else if (inv.Ma_dieu_chinh_nguon === 'easy:khl') add(inv, 'CQT không hợp lệ');
    else if (s === 4) add(inv, 'Bị thay thế');
    else if (s === 5) add(inv, 'Bị điều chỉnh');
    else if (s === 6) add(inv, 'Đã hủy');
    else if (![1, 2, 3].includes(s)) add(inv, 'Không rõ trạng thái');
  }
  return out;
}

function updateKpi() {
  // 4 ô KPI luôn cố định theo toàn bộ kết quả tìm kiếm/đồng bộ của kỳ (không đổi khi chuyển tab hoặc lọc cột)
  const base   = state.invoices || [];
  const sold   = base.filter(i => i.Loai_hoa_don === 'Bán ra');
  const bought = base.filter(i => i.Loai_hoa_don === 'Mua vào');
  const sum = (arr, f) => arr.filter(isTaxable).reduce((s, i) => s + (f(i) || 0), 0);
  const taxOut = sum(sold, i => i.Tong_tien_thue), taxIn = sum(bought, i => i.Tong_tien_thue);

  $('kpi-ban-tien').textContent = fmt(sum(sold, invTotal));
  $('kpi-ban-sub').textContent  = `${sold.length} HĐ · Thuế ${fmt(taxOut)}`;
  $('kpi-mua-tien').textContent = fmt(sum(bought, invTotal));
  $('kpi-mua-sub').textContent  = `${bought.length} HĐ · Thuế ${fmt(taxIn)}`;

  const vat = taxOut - taxIn;
  $('kpi-vat-label').textContent = vat >= 0 ? 'Thuế GTGT phải nộp' : 'Thuế GTGT còn được khấu trừ';
  $('kpi-vat').textContent       = fmt(Math.abs(vat));
  $('kpi-vat-sub').textContent   = `Ra ${fmt(taxOut)} − Vào ${fmt(taxIn)}`;

  const att = attentionOf(base);
  const reasons = [...att.values()];
  const n = (re) => reasons.filter(r => re.test(r)).length;
  const parts = [];
  const bad = n(/Bị thay thế|Bị điều chỉnh|Đã hủy|sai sót/);
  const unknown = n(/Không rõ/);
  if (bad) parts.push(`${bad} bị thay thế/điều chỉnh/hủy`);
  if (unknown) parts.push(`${unknown} không rõ trạng thái`);
  $('kpi-att').textContent     = att.size + ' HĐ';
  $('kpi-att-sub').textContent = parts.join(' · ') || 'Không có';
  const cell = $('kpi-att-cell');
  cell.classList.toggle('warn', att.size > 0);
  cell.classList.toggle('active', !!state.filters.attention);
  cell.title = att.size ? (state.filters.attention ? 'Bấm để bỏ lọc' : 'Bấm để chỉ xem các hóa đơn này') : '';
}

function toggleAttention() {
  if (!state.filters.attention && !(state.attention?.size)) return;
  state.filters.attention = !state.filters.attention;
  applyFilters();
}

/* ── Render header (supports reorder + hide) ── */
function renderHeader() {
  const colHdr = document.querySelector('#grid thead tr.col-header');
  const filterHdr = document.querySelector('#grid thead tr.filter-row');
  if (!colHdr || !filterHdr) return;

  const loaiColHtml = `
    <div class="cdd" id="cdd-loai-col" style="width:100%">
      <div class="cdd-trigger" onclick="cddToggle('cdd-loai-col')" style="background:#f7f8fa;border:1px solid #e5e7eb;color:#111827;min-width:unset;width:100%;font-size:11.5px">
        <span id="cdd-loai-col-label">Tất cả</span>
        <span class="cdd-arrow" style="color:#9ca3af">▾</span>
      </div>
      <div class="cdd-menu" style="left:auto;right:0">
        <div class="cdd-item selected" data-val="all" onclick="cddSelect('cdd-loai-col',this)">Tất cả</div>
        <div class="cdd-item" data-val="Bán ra" onclick="cddSelect('cdd-loai-col',this)">Bán ra</div>
        <div class="cdd-item" data-val="Mua vào" onclick="cddSelect('cdd-loai-col',this)">Mua vào</div>
      </div>
    </div>
    <input type="hidden" id="filter-loai-col" value="all">`;

  // Ô lọc chung cho mọi cột (dùng chung cổng thuế + SInvoice): so khớp với chữ đang hiển thị trong cột
  const filterCellFor = key => {
    if (key === 'loai') return loaiColHtml;
    if (key === 'chk' || key === 'stt') return '';
    const v = (state.colFilters[key] || '').replace(/"/g, '&quot;');
    return `<input class="filter-input" data-filter="${key}" value="${v}" aria-label="Lọc ${colLabel(key)}" title="Lọc ${colLabel(key)}">`;
  };

  colHdr.innerHTML = state.colOrder
    .filter(k => !state.hiddenCols.has(k))
    .map(k => {
      const def = COL_DEFS.find(c => c.key === k);
      if (k === 'chk') return `<th class="col-chk"><input type="checkbox" id="chk-all" class="row-check"></th>`;
      const resizer = !def.fixed ? `<div class="col-resizer" data-col="${k}"></div>` : '';
      const sort = def.sortable ? ' sortable' : '';
      return `<th class="col-${k}${sort}">${colLabel(k)}${resizer}</th>`;
    }).join('');

  filterHdr.innerHTML = state.colOrder
    .filter(k => !state.hiddenCols.has(k))
    .map(k => `<th class="col-${k}">${filterCellFor(k)}</th>`)
    .join('');

  // Colgroup + widths
  const visCols2 = state.colOrder.filter(k => !state.hiddenCols.has(k));
  const cg = $('colgroup');
  if (cg) {
    cg.innerHTML = visCols2.map(k => `<col class="col-${k}">`).join('');
  }
  applyColWidths();

  setupFilterInputs();
  setupColResize();
  $('chk-all')?.addEventListener('change', e => toggleSelectAll(e.target.checked));
}

/* ── Build one cell ── */
function cellFor(inv, key, idx) {
  switch(key) {
    case 'chk':       return `<td class="col-chk"><input type="checkbox" class="row-check" data-id="${inv.id}" ${state.selected.has(inv.id)?'checked':''}></td>`;
    case 'stt':       return `<td class="col-stt">${idx+1}</td>`;
    case 'tthai':     return `<td class="col-tthai">${statusBadge(inv)}</td>`;
    case 'mst':       return `<td class="col-mst" title="${inv.Ma_so_thue||''}">${inv.Ma_so_thue||'—'}</td>`;
    case 'khms':      return `<td class="col-khms">${inv.Mau_hoa_don || (inv.Ky_hieu_ma_so ?? '—')}</td>`;
    case 'hdgoc':     return `<td class="col-hdgoc">${inv.Hoa_don_lien_quan || '—'}</td>`;
    case 'ky':        return `<td class="col-ky">${inv.Ky_hieu_hoa_don||'—'}</td>`;
    case 'so':        return `<td class="col-so">${inv.So_hoa_don??'—'}</td>`;
    case 'ngay':      return `<td class="col-ngay">${fmtDate(inv.Ngay_lap)}</td>`;
    case 'ngayky':    return `<td class="col-ngayky">${fmtDate(inv.Ngay_ky)}</td>`;
    case 'ncc':       return `<td class="col-ncc" title="${inv.Thong_tin_hoa_don||''}">${inv.Thong_tin_hoa_don||'—'}</td>`;
    case 'mstnm':     return `<td class="col-mstnm" title="${inv.Ma_so_thue_nguoi_mua||''}">${inv.Ma_so_thue_nguoi_mua||'—'}</td>`;
    case 'tennm':     return `<td class="col-tennm" title="${inv.Ten_nguoi_mua||''}">${inv.Ten_nguoi_mua||'—'}</td>`;
    case 'chuathue':  return `<td class="col-chuathue amount">${fmt(inv.Tong_tien_chua_thue)}</td>`;
    case 'thue':      return `<td class="col-thue amount">${fmt(inv.Tong_tien_thue)}</td>`;
    case 'chietkhau': return `<td class="col-chietkhau amount">${fmt(inv.Tong_tien_chiet_khau)}</td>`;
    case 'dvtte':     return `<td class="col-dvtte">${inv.Don_vi_tien_te||'VND'}</td>`;
    case 'tien':      return `<td class="col-tien amount">${fmt(inv.Tong_tien_thanh_toan)}</td>`;
    case 'kqkt':      return `<td class="col-kqkt" title="${inv.Ket_qua_kiem_tra_hoa_don||''}">${inv.Ket_qua_kiem_tra_hoa_don||'—'}</td>`;
    case 'loai':      return `<td class="col-loai"><span class="badge ${inv.Loai_hoa_don==='Bán ra'?'green':'blue'}">${inv.Loai_hoa_don}</span></td>`;
    default:          return '';
  }
}

/* ── Render table ── */
function renderTable() {
  const tbody = $('grid-body');
  if (!state.filtered.length) {
    tbody.innerHTML = '';
    $('empty-state').classList.add('show');
    updateKpi();
    return;
  }
  $('empty-state').classList.remove('show');

  const visCols = state.colOrder.filter(k => !state.hiddenCols.has(k));
  const html = state.filtered.map((inv, idx) => {
    const sel = state.selected.has(inv.id) ? 'selected' : '';
    const cells = visCols.map(k => cellFor(inv, k, idx)).join('');
    return `<tr class="${sel}" data-id="${inv.id}" data-idx="${idx}" ondblclick="openDetail('${inv.id}')">${cells}</tr>`;
  }).join('');

  tbody.innerHTML = html;
  updateKpi();
  updateStatusBar();

  // Checkbox events
  tbody.querySelectorAll('.row-check').forEach(cb => {
    cb.addEventListener('change', e => {
      const id = e.target.dataset.id;
      e.target.checked ? state.selected.add(id) : state.selected.delete(id);
      e.target.closest('tr').classList.toggle('selected', e.target.checked);
      updateSelectAll();
    });
  });

  // Row click → select
  tbody.querySelectorAll('tr').forEach(tr => {
    tr.addEventListener('click', e => {
      if (e.target.type === 'checkbox') return;
      const id = tr.dataset.id;
      if (state.selected.has(id)) state.selected.delete(id);
      else state.selected.add(id);
      tr.classList.toggle('selected', state.selected.has(id));
      tr.querySelector('.row-check').checked = state.selected.has(id);
      updateSelectAll();
    });
  });
}

function updateSelectAll() {
  const all = $('chk-all');
  if (all) {
    all.checked = state.filtered.length > 0 && state.selected.size === state.filtered.length;
    all.indeterminate = state.selected.size > 0 && state.selected.size < state.filtered.length;
  }
}

function updateStatusBar() {
  $('sb-total').textContent = state.filtered.length;
  $('sb-sel').textContent = state.selected.size;
}

/* ── Filter ── */
/* ── Lọc theo cột: chữ hiển thị, không phân biệt hoa/thường và dấu; số tiền so theo chữ số ── */
const normText = t => String(t ?? '').normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase().trim();
const digitsOf = t => String(t ?? '').replace(/\D/g, '');
const AMOUNT_COLS = new Set(['chuathue', 'thue', 'chietkhau', 'tien']);
const cellTextBox = document.createElement('div');
function cellText(inv, key) {
  cellTextBox.innerHTML = `<table><tr>${cellFor(inv, key, 0)}</tr></table>`;
  return cellTextBox.textContent;
}
function colMatches(inv, key, q, d) {
  const text = cellText(inv, key);
  if (normText(text).includes(q)) return true;
  return AMOUNT_COLS.has(key) && d.length > 0 && digitsOf(text).includes(d);
}

function applyFilters() {
  const f = state.filters;
  const tabLoai = state.activeTab === 'sold' ? 'Bán ra' : 'Mua vào';
  const active = Object.entries(state.colFilters).map(([k, q]) => [k, normText(q), digitsOf(q)]).filter(([, q]) => q);
  state.filtered = state.invoices.filter(inv => {
    if (inv.Loai_hoa_don !== tabLoai) return false;
    return active.every(([k, q, d]) => colMatches(inv, k, q, d));
  });
  state.attention = attentionOf(state.invoices);
  if (f.attention) state.filtered = state.filtered.filter(inv => state.attention.has(inv.id));
  renderTable();
}

/* ── Tab filter (bought = Mua vào, sold = Bán ra) ── */
function setTab(tab) {
  if (tab !== 'sold' && tab !== 'bought') tab = 'bought';
  state.activeTab = tab;
  document.querySelectorAll('.tab').forEach(t => t.classList.toggle('active', t.dataset.tab === tab));
  applyFilters();
}

/* ── Detail panel ── */
function openDetail(id) {
  const inv = state.invoices.find(i => i.id === id);
  if (!inv) return;
  state.detailInvoice = inv;
  state.detailOpen = true;
  $('detail-panel').classList.add('open');
  $('splitter').style.display = 'block';

  $('dp-title').textContent = inv.Thong_tin_hoa_don || 'Chi tiết hóa đơn';
  $('dp-mst').textContent = inv.Ma_so_thue || '—';
  $('dp-ky').textContent = `${inv.Ky_hieu_ma_so || ''}${inv.Ky_hieu_hoa_don || ''}`;
  $('dp-so').textContent = inv.So_hoa_don || '—';
  $('dp-ngay').textContent = fmtDate(inv.Ngay_lap);
  $('dp-tien').textContent = fmt(inv.Tong_tien_thanh_toan);
  $('dp-thue').textContent = fmt(inv.Tong_tien_thue);
  $('dp-loai').innerHTML = `<span class="badge ${inv.Loai_hoa_don === 'Bán ra' ? 'green' : 'blue'}">${inv.Loai_hoa_don}</span>`;
  $('dp-status').innerHTML = statusBadge(inv);
}

function closeDetail() {
  state.detailOpen = false;
  $('detail-panel').classList.remove('open');
  $('splitter').style.display = 'none';
}

/* ── Search (tìm trong local store) ── */
function doSearch() {
  if (state.searching) return;
  state.searching = true;
  $('btn-search').disabled = true;
  $('btn-search').innerHTML = '<span class="spinner"></span> Đang tìm...';
  $('status-dot').className = 'status-dot busy';

  const from = $('filter-from')?.value || '';
  const to   = $('filter-to')?.value   || '';

  bridge.send('queryLocal', { from, to, loai: 'all', mode: state.mode });
}

/* ── Sync từ server (GDT, SInvoice hoặc EasyInvoice) ── */
function doSyncGdt() {
  const from = $('filter-from')?.value || '';
  const to   = $('filter-to')?.value   || '';
  const loai = $('filter-loai')?.value || 'all';
  if (state.mode === 'viettel') {
    bridge.send('vinSearch', { from, to });
  } else if (state.mode === 'easyinvoice') {
    bridge.send('easySearch', { from, to });
  } else {
    bridge.send('search', { from, to, loai });
  }
}

/* ── Tiến trình đồng bộ: Bán ra › Mua vào › File gốc ── */
let syncHideTimer = null;

/** "2026-11-01" (ô ngày) → "01/11/2026". */
function fmtDay(iso) {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso || '');
  return m ? `${m[3]}/${m[2]}/${m[1]}` : (iso || '');
}

function fmtCount(c) {
  if (!c || c.skipped) return '';
  if (c.total != null) return `${c.got.toLocaleString('vi-VN')}/${c.total.toLocaleString('vi-VN')}`;
  return c.got ? c.got.toLocaleString('vi-VN') : (c.done ? '0' : '');
}

function setStep(id, c, running) {
  const el = $(id);
  if (!el) return;
  el.className = 'sp-step' + (c.skipped ? ' skip' : running ? ' run' : c.done ? (c.failed ? ' warn' : ' done') : '');
  el.querySelector('.sp-val').textContent = fmtCount(c);
}

function renderSyncReport(r) {
  $('sync-progress').classList.remove('hidden');
  setStep('sp-sold', r.sold, r.phase === 'sold');
  setStep('sp-bought', r.bought, r.phase === 'bought');
  setStep('sp-files', r.files, r.phase === 'files');

  // Thanh phần trăm theo bước đang chạy; chưa biết tổng thì chạy vô định
  const cur = { sold: r.sold, bought: r.bought, files: r.files }[r.phase];
  const fill = $('sp-bar-fill');
  if (cur && cur.total) {
    fill.classList.remove('indet');
    fill.style.width = Math.min(100, Math.round(cur.got * 100 / cur.total)) + '%';
  } else if (r.phase !== 'end') {
    fill.classList.add('indet');
  }
  const stepName = { start: 'Đang kết nối', sold: 'Đang lấy hóa đơn bán ra', bought: 'Đang lấy hóa đơn mua vào', files: 'Đang tải file gốc' }[r.phase] || 'Đang đồng bộ';
  $('sp-title').textContent = `${stepName}…`;
  $('sp-sub').textContent = r.note || `${r.source} · ${r.range}`;
}

function startSyncPanel(sourceName, from, to) {
  clearTimeout(syncHideTimer);
  $('sync-progress').className = 'sync-progress';
  $('sp-icon').innerHTML = '<span class="spinner"></span>';
  $('sp-retry').classList.add('hidden');
  $('sp-close').classList.add('hidden');
  $('sp-warn').classList.add('hidden');
  $('sp-changes').classList.add('hidden');
  const soldOnly = state.mode === 'viettel' || state.mode === 'easyinvoice';
  renderSyncReport({
    source: sourceName, range: `${from} – ${to}`, phase: 'start',
    sold: { got: 0 }, bought: { got: 0, skipped: soldOnly }, files: { got: 0 },
  });
}

bridge.on('syncProgress', renderSyncReport);

/** "+3 mới · 2 đổi trạng thái · 1 cập nhật · 96 không đổi" */
function changeSummary(ch) {
  if (!ch) return '';
  const p = [];
  if (ch.added) p.push(`+${ch.added} mới`);
  if (ch.status?.length) p.push(`${ch.status.length} đổi trạng thái`);
  if (ch.other) p.push(`${ch.other} cập nhật`);
  if (ch.unchanged) p.push(`${ch.unchanged} không đổi`);
  return p.join(' · ');
}

function renderStatusChanges(ch) {
  const box = $('sp-changes');
  const list = ch?.status || [];
  box.classList.toggle('hidden', !list.length);
  if (!list.length) { box.innerHTML = ''; return; }
  const max = 20;
  box.innerHTML =
    `<div class="sp-ch-title">Hóa đơn đổi trạng thái</div>` +
    `<table class="sp-ch-table"><tbody>` +
    list.slice(0, max).map(s => `<tr>
        <td class="sp-ch-type">${escHtml(s.type)}</td>
        <td class="sp-ch-inv">${escHtml(s.invoice)}</td>
        <td class="sp-ch-party" title="${escHtml(s.party)}">${escHtml(s.party)}</td>
        <td class="sp-ch-st">${escHtml(s.from)} <span class="sp-ch-arrow">→</span> <b>${escHtml(s.to)}</b></td>
      </tr>`).join('') +
    `</tbody></table>` +
    (list.length > max ? `<div class="sp-ch-more">… và ${list.length - max} hóa đơn khác (xem log)</div>` : '');
}

bridge.on('syncDone', ({ ok, error, warnings, report, at, changes }) => {
  state.syncing = false;
  const syncBtn = $('btn-sync');
  if (syncBtn) {
    syncBtn.disabled = false;
    syncBtn.innerHTML = `<span data-ico="refresh">${ico.refresh || ''}</span> Đồng bộ`;
  }

  renderSyncReport({ ...report, phase: 'end' });
  const warns = warnings || [];
  const clean = ok && !warns.length;
  $('sync-progress').classList.add(clean ? 'ok' : 'fail');
  $('sp-icon').textContent = clean ? '✓' : '!';
  $('sp-bar-fill').classList.remove('indet');
  $('sp-bar-fill').style.width = '100%';

  const parts = [];
  if (!report.sold.skipped) parts.push(`${report.sold.got.toLocaleString('vi-VN')} bán ra`);
  if (!report.bought.skipped) parts.push(`${report.bought.got.toLocaleString('vi-VN')} mua vào`);
  if (!report.files.skipped && report.files.total) parts.push(`${report.files.got}/${report.files.total} file gốc mới`);

  const diff = changeSummary(changes);
  const saved = changes?.saved || [];
  if (ok) {
    $('sp-title').textContent = clean ? 'Đồng bộ thành công' : 'Đồng bộ xong, có cảnh báo';
    $('sp-sub').textContent = `${report.source} · ${report.range} · ${parts.join(' · ') || 'không có hóa đơn'}` +
      (diff ? ` — ${diff}` : '') + ` · lúc ${at}`;
    $('status-dot').className = 'status-dot ok';
  } else {
    $('sp-title').textContent = 'Đồng bộ chưa thành công';
    $('sp-sub').textContent = error +
      (saved.length ? ` · đã lưu ${saved.map(s => s.toLowerCase()).join(', ')}${diff ? ` (${diff})` : ''}` : ' · chưa lưu gì');
    $('status-dot').className = 'status-dot';
  }
  renderStatusChanges(changes);

  const list = $('sp-warn');
  list.innerHTML = warns.map(w => `<li>${escHtml(w)}</li>`).join('');
  list.classList.toggle('hidden', !warns.length);
  $('sp-retry').classList.toggle('hidden', clean);
  $('sp-close').classList.remove('hidden');

  toast(clean ? `Đồng bộ thành công: ${parts.join(', ') || 'không có hóa đơn'}`
              : ok ? 'Đồng bộ xong nhưng có cảnh báo, xem phía trên bảng'
                   : `Đồng bộ chưa thành công: ${error}`,
        clean ? 'success' : 'error');

  // Thành công thì tự ẩn sau 15 giây; có lỗi/cảnh báo thì giữ tới khi người dùng đóng
  // Có HĐ đổi trạng thái thì cũng giữ lại để người dùng đọc
  if (clean && !changes?.status?.length) syncHideTimer = setTimeout(closeSyncPanel, 15000);
});

function closeSyncPanel() {
  clearTimeout(syncHideTimer);
  $('sync-progress').classList.add('hidden');
}

function retrySync() {
  closeSyncPanel();
  doSync();
}

bridge.on('searchResult', ({ invoices, total, error, sync }) => {
  // Kết quả đồng bộ do syncDone báo; ở đây chỉ nạp bảng
  if (!sync) $('status-dot').className = 'status-dot ok';

  if (error) {
    toast(`Lỗi: ${error}`, 'error');
    return;
  }

  state.invoices = invoices;
  state.selected.clear();
  state.filters = {};
  state.colFilters = {};
  applyFilters();
  updateTabCounts();
  state.searching = false;
  const btn = $('btn-search');
  if (btn) { btn.disabled = false; btn.innerHTML = '<span data-ico="search"></span> Tìm kiếm'; }
  if (typeof total === 'number' && !sync) toast(`${total} hóa đơn`, 'success');
  // Re-inject icons vì innerHTML thay đổi
  document.querySelectorAll('[data-ico]').forEach(el => { if (ico[el.dataset.ico]) el.innerHTML = ico[el.dataset.ico]; });
});

function updateTabCounts() {
  const sold   = state.invoices.filter(i => i.Loai_hoa_don === 'Bán ra').length;
  const bought = state.invoices.filter(i => i.Loai_hoa_don === 'Mua vào').length;
  $('tab-count-sold').textContent   = sold;
  $('tab-count-bought').textContent = bought;
}

/* ── Login ── */
bridge.on('captchaLoaded', ({ key, svg, guess }) => {
  window._captchaKey = key;
  $('captcha-img').innerHTML = svg;
  // App tự đọc mã trên máy; người dùng vẫn sửa được nếu sai
  const inp = $('inp-captcha');
  if (inp) inp.placeholder = 'Nhập mã';
  if (guess && inp) {
    // Ảnh mới nào cũng điền lại mã đọc được
    inp.value = guess;
    inp.classList.add('auto-filled');
    if ($('inp-user').value.trim() && $('inp-pass').value && document.activeElement === inp) $('btn-login')?.focus();
  } else {
    inp?.classList.remove('auto-filled');
  }
});

bridge.on('loginResult', ({ ok, error, username, expires }) => {
  $('btn-login').disabled = false;
  $('btn-login').textContent = 'Đăng nhập';
  if (ok) {
    state.loggedIn = true;
    state.auth.gdt = true;
    state.lastUsername = username;
    state.gdtExpires = expires || null;
    updateProfileHeader();
    $('hmi-logout')?.classList.remove('hidden');
    state.username = username;
    rememberCreds();
    closeLogin();
    $('sb-user').textContent = username;
    bridge.send('getStatus', { username });
    toast('Đăng nhập thành công', 'success');
    showSyncConfirm('Tổng cục Thuế');
  } else {
    $('login-err').textContent = error || 'Đăng nhập thất bại';
    // Captcha của cổng chỉ dùng được một lần: lỗi gì cũng phải lấy mã mới
    refreshCaptcha();
    $('inp-captcha').value = '';
    $('inp-captcha').focus();
  }
});

bridge.on('vinLoginResult', ({ ok, error, companyName, taxCode }) => {
  $('btn-login').disabled = false;
  $('btn-login').textContent = 'Đăng nhập';
  if (ok) {
    state.loggedIn = true;
    state.auth.viettel = true;
    rememberCreds();
    closeLogin();
    $('sb-user').textContent = companyName || taxCode || 'SInvoice';
    toast('Đăng nhập thành công', 'success');
    showSyncConfirm('SInvoice (Viettel)');
  } else {
    $('login-err').textContent = error || 'Đăng nhập thất bại';
  }
});

// Phiên SInvoice hết hạn và app không tự đăng nhập lại được → lần đồng bộ sau sẽ hỏi đăng nhập
bridge.on('vinLoggedOut', () => {
  state.auth.viettel = false;
  if (state.mode === 'viettel') state.loggedIn = false;
});

bridge.on('easyCaptchaLoaded', ({ ok, img, error, guess }) => {
  const inp = $('inp-captcha');
  if (inp) inp.placeholder = 'Nhập mã xác thực';
  if (ok && img) {
    $('captcha-img').innerHTML = `<img src="${img}" alt="captcha" style="height:34px;display:block;object-fit:contain">`;
    // App tự đọc mã trên máy (giống cổng thuế); người dùng vẫn sửa được nếu sai
    if (guess && inp) {
      inp.value = guess;
      inp.classList.add('auto-filled');
      if ($('inp-user').value.trim() && $('inp-pass').value && document.activeElement === inp) $('btn-login')?.focus();
    } else {
      inp?.classList.remove('auto-filled');
    }
  } else {
    inp?.classList.remove('auto-filled');
    $('captcha-img').innerHTML = `<span style="font-size:11px;color:#b45309;padding:0 6px">Lỗi tải mã</span>`;
    if (error) $('login-err').textContent = error;
  }
});

bridge.on('easyLoginResult', ({ ok, error, companyName, taxCode }) => {
  $('btn-login').disabled = false;
  $('btn-login').textContent = 'Đăng nhập';
  if (ok) {
    state.auth.easyinvoice = true;
    state.loggedIn = true;
    if (pendingCreds) sessionCreds[pendingCreds.key] = { username: pendingCreds.username, password: pendingCreds.password, url: pendingCreds.url };
    closeLogin();
    toast(`Đã đăng nhập EasyInvoice: ${companyName || taxCode}`, 'success');
    showSyncConfirm('EasyInvoice');
  } else {
    $('login-err').textContent = error || 'Đăng nhập EasyInvoice thất bại';
    // Mã cũ đã dùng rồi: xóa đi, ảnh mới sẽ được đọc và điền lại
    $('inp-captcha').value = '';
    refreshCaptcha();
  }
});

/* ── Hồ sơ ── */
const AVA_COLORS = ['#3b82f6', '#0d9488', '#7c3aed', '#ca8a04', '#2563eb', '#0891b2'];
let welcomeProfiles = [];
let welcomeSel = 0;

function initials(name) {
  // Bỏ tiền tố loại hình (Công ty, CP, TNHH, TM, DV...) để chữ viết tắt là tên riêng
  const words = (name || '').replace(/^((CÔNG TY|CTY|CỔ PHẦN|CP|TNHH|TM|DV|SX|XNK|MTV|THƯƠNG MẠI|DỊCH VỤ|HỘ KINH DOANH)\s+)+/iu, '')
    .split(/\s+/).filter(w => /[\p{L}\p{N}]/u.test(w));
  const s = words.length >= 2 ? words[0][0] + words[words.length - 1][0] : (words[0] || '?').slice(0, 2);
  return s.toUpperCase();
}

function escHtml(s) {
  return String(s ?? '').replace(/[&<>"']/g, ch => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]));
}

function showWelcome() {
  $('welcome').classList.remove('hidden');
  hideNewProfile();
  bridge.send('listProfiles', {});
}

function switchProfile() {
  document.getElementById('h-menu').classList.remove('open');
  showWelcome();
}

bridge.on('profiles', ({ profiles, lastProfileId }) => {
  welcomeProfiles = profiles || [];
  const idx = welcomeProfiles.findIndex(p => p.id === (state.profile?.id || lastProfileId));
  welcomeSel = idx >= 0 ? idx : 0;
  renderProfiles();
  if (!welcomeProfiles.length) showNewProfile();
});

function renderProfiles() {
  const list = $('profile-list');
  if (!welcomeProfiles.length) {
    list.innerHTML = '<div class="wl-empty">Chưa có hồ sơ nào. Tạo hồ sơ đầu tiên để bắt đầu.</div>';
    return;
  }
  list.innerHTML = welcomeProfiles.map((p, i) => {
    const mst = p.source === 'viettel' ? (p.vinTaxCode || p.gdtTaxCode) : (p.gdtTaxCode || p.vinTaxCode);
    const meta = mst
      ? `${escHtml(mst)} <span class="wl-chip ${p.source}">${SOURCE_LABELS[p.source] || ''}</span>` +
        (p.lastSync ? ` · đồng bộ ${escHtml(p.lastSync)}` : '')
      : 'Chưa gắn tài khoản · bấm Đồng bộ để đăng nhập';
    return `
      <div class="wl-card ${i === welcomeSel ? 'sel' : ''}" data-i="${i}" onclick="openProfileAt(${i})" onmouseenter="selectProfile(${i})">
        <div class="wl-ava" style="background:${AVA_COLORS[i % AVA_COLORS.length]}">${escHtml(initials(p.name))}</div>
        <div class="wl-info">
          <div class="wl-name" title="${escHtml(p.name)}">${escHtml(p.name)}</div>
          <div class="wl-meta">${meta}</div>
        </div>
        <button class="wl-open" onclick="event.stopPropagation(); openProfileAt(${i})">Mở</button>
        <button class="wl-more" title="Tùy chọn" onclick="event.stopPropagation(); toggleCardMenu(${i})">⋯</button>
        <div class="wl-card-menu" id="wl-menu-${i}" onclick="event.stopPropagation()">
          <button onclick="renameProfile(${i})">Đổi tên</button>
          <button class="warn" onclick="deleteProfile(${i})">Xóa hồ sơ</button>
        </div>
      </div>`;
  }).join('');
}

function selectProfile(i) {
  if (i === welcomeSel) return;
  welcomeSel = i;
  document.querySelectorAll('#profile-list .wl-card').forEach(el => el.classList.toggle('sel', +el.dataset.i === i));
}

function toggleCardMenu(i) {
  document.querySelectorAll('.wl-card-menu').forEach(m => { if (m.id !== `wl-menu-${i}`) m.classList.remove('open'); });
  $(`wl-menu-${i}`)?.classList.toggle('open');
}

function openProfileAt(i) {
  const p = welcomeProfiles[i];
  if (p) bridge.send('openProfile', { id: p.id });
}

function renameProfile(i) {
  const p = welcomeProfiles[i];
  const name = prompt('Tên mới cho hồ sơ:', p?.name || '');
  if (p && name && name.trim()) bridge.send('renameProfile', { id: p.id, name: name.trim() });
}

function deleteProfile(i) {
  const p = welcomeProfiles[i];
  if (!p) return;
  if (!confirm(`Xóa hồ sơ "${p.name}"?\nHóa đơn đã lưu trên máy vẫn được giữ nguyên.`)) return;
  if (state.profile?.id === p.id) state.profile = null;
  bridge.send('deleteProfile', { id: p.id });
}

function showNewProfile() {
  $('btn-new-profile').classList.add('hidden');
  $('new-profile-form').classList.remove('hidden');
  $('inp-profile-name').value = '';
  setTimeout(() => $('inp-profile-name').focus(), 30);
}

function hideNewProfile() {
  $('new-profile-form').classList.add('hidden');
  $('btn-new-profile').classList.remove('hidden');
}

function createProfile(e) {
  e.preventDefault();
  const name = $('inp-profile-name').value.trim();
  if (!name) { $('inp-profile-name').focus(); return; }
  bridge.send('createProfile', { name });
}

// Phím trên màn chào: ↑ ↓ chọn, Enter vào (trừ khi đang gõ tên hồ sơ mới)
document.addEventListener('keydown', e => {
  if ($('welcome').classList.contains('hidden')) return;
  if (e.target.closest?.('#new-profile-form')) {
    if (e.key === 'Escape') hideNewProfile();
    return;
  }
  if (!welcomeProfiles.length) return;
  if (e.key === 'ArrowDown') { selectProfile((welcomeSel + 1) % welcomeProfiles.length); e.preventDefault(); }
  else if (e.key === 'ArrowUp') { selectProfile((welcomeSel - 1 + welcomeProfiles.length) % welcomeProfiles.length); e.preventDefault(); }
  else if (e.key === 'Enter') { openProfileAt(welcomeSel); e.preventDefault(); }
});

bridge.on('profileOpened', ({ profile, gdtLoggedIn, expires }) => {
  state.profile = profile;
  state.auth = { gdt: !!gdtLoggedIn, viettel: false, easyinvoice: false };
  state.username = profile.gdtTaxCode || '';
  state.lastUsername = profile.gdtTaxCode || '';
  state.gdtExpires = expires || null;
  state.mode = null;              // ép applyModeUI cập nhật đủ
  applyModeUI(profile.source || 'gdt');
  $('welcome').classList.add('hidden');
  if (gdtLoggedIn && expires) toast(`Đã duy trì đăng nhập ${profile.gdtTaxCode} (đến ${expires})`, 'success');
});

bridge.on('profileUpdated', ({ profile }) => {
  if (state.profile?.id !== profile.id) return;
  state.profile = profile;
  state.lastUsername = profile.gdtTaxCode || state.lastUsername;
  updateProfileHeader();
});

function updateProfileHeader() {
  const p = state.profile;
  $('h-profile-name').textContent = p?.name || 'Hồ sơ';
  const mst = state.mode === 'viettel' ? p?.vinTaxCode
            : state.mode === 'easyinvoice' ? p?.easyTaxCode
            : p?.gdtTaxCode;
  const parts = [mst || 'Chưa gắn tài khoản'];
  if (state.mode === 'gdt' && state.auth.gdt && state.gdtExpires) parts.push(`phiên đến ${state.gdtExpires}`);
  $('h-menu-info').textContent = parts.join(' · ');
}
function markGdtLoggedOut() {
  state.auth.gdt = false;
  state.gdtExpires = null;
  if (state.mode === 'gdt') state.loggedIn = false;
  $('hmi-logout')?.classList.add('hidden');
  updateProfileHeader();
}

bridge.on('sessionExpired', () => {
  markGdtLoggedOut();
  toast('Phiên đăng nhập cổng thuế đã hết hạn. Bấm Đồng bộ để đăng nhập lại.', 'error');
});

bridge.on('loggedOut', () => {
  markGdtLoggedOut();
  delete sessionCreds[credsKey('gdt')];
  toast('Đã đăng xuất cổng thuế trên máy này', 'success');
});

function logoutGdt() {
  document.getElementById('h-menu').classList.remove('open');
  if (!confirm('Đăng xuất cổng thuế? Lần đồng bộ sau sẽ phải đăng nhập lại.')) return;
  bridge.send('logout', {});
}

bridge.on('statusUpdate', ({ user, license, daysLeft }) => {
  $('sb-user').textContent = user;
  $('sb-license').textContent = `${license} · còn ${daysLeft} ngày`;
});

bridge.on('notify', ({ msg, type }) => {
  const el = document.createElement('div');
  el.className = `toast toast-${type || 'info'}`;
  el.textContent = msg;
  document.body.appendChild(el);
  setTimeout(() => el.classList.add('show'), 10);
  setTimeout(() => { el.classList.remove('show'); setTimeout(() => el.remove(), 300); }, 3000);
});

bridge.on('updateAvailable', ({ current, latest, notes }) => {
  state.availableUpdate = { current, latest, notes };
  const btn = $('btn-update');
  const lbl = $('lbl-update');
  if (lbl) lbl.textContent = `Có bản ${latest}`;
  if (btn) {
    btn.title = `Có bản mới ${latest} (đang dùng ${current}) — bấm để xem hoặc cập nhật`;
    btn.classList.remove('hidden');
  }
  toast(`Có bản mới ${latest} — bấm "Có bản ${latest}" trên thanh trên nếu muốn cập nhật.`, 'success');
});

function openUpdateDialog() {
  const upd = state.availableUpdate;
  if (!upd) { checkUpdate(); return; }
  ['upd-notes', 'upd-bar'].forEach(id => $(id).classList.add('hidden'));
  $('upd-close').classList.remove('hidden');
  $('upd-msg').innerHTML = `Có bản mới <b>${escHtml(upd.latest)}</b> (đang dùng ${escHtml(upd.current)}).<br>App sẽ tự đóng, cài bản mới rồi mở lại. Dữ liệu trên máy được giữ nguyên.`;
  const text = (upd.notes || '').replace(/sha-?256[:\s=]+[0-9a-f]{64}/ig, '').trim();
  if (text) { $('upd-notes').textContent = text; $('upd-notes').classList.remove('hidden'); }
  $('upd-install').classList.remove('hidden');
  $('update-overlay').classList.remove('hidden');
}

// Chỉ giữ trong bộ nhớ: tắt app là mất, không ghi xuống ổ đĩa. Khóa theo hồ sơ + nguồn.
const sessionCreds = {};
const credsKey = (mode = state.mode) => `${state.profile?.id || ''}:${mode}`;
let pendingCreds = null;

function rememberCreds() {
  if (pendingCreds) sessionCreds[pendingCreds.key] = pendingCreds;
  pendingCreds = null;
}

function doLogin() {
  const username = $('inp-user').value.trim();
  const password = $('inp-pass').value;
  const portalUrl = $('inp-portal-url')?.value.trim() || '';
  pendingCreds = { key: credsKey(), username, password, url: portalUrl };
  const captcha  = $('inp-captcha').value.trim();
  if (!username || !password) { $('login-err').textContent = 'Vui lòng nhập đầy đủ'; return; }
  if (state.mode === 'easyinvoice' && !portalUrl) { $('login-err').textContent = 'Vui lòng nhập mã số thuế'; return; }
  if (state.mode === 'easyinvoice' && !captcha) { $('login-err').textContent = 'Vui lòng nhập mã xác thực'; return; }

  // Hồ sơ đã gắn MST khác → hỏi trước khi chuyển (dữ liệu cũ vẫn trên máy)
  const bound = state.mode === 'gdt' ? state.profile?.gdtTaxCode : null;
  if (bound && bound !== username &&
      !confirm(`Hồ sơ "${state.profile.name}" đang gắn với MST ${bound}.\n` +
               `Đăng nhập ${username} thì sau khi đồng bộ, hồ sơ sẽ chuyển sang MST này.\n` +
               `Hóa đơn của ${bound} vẫn giữ trên máy. Tiếp tục?`)) {
    return;
  }
  $('login-err').textContent = '';
  $('btn-login').disabled = true;
  $('btn-login').textContent = 'Đang đăng nhập...';
  if (state.mode === 'viettel') {
    bridge.send('vinLogin', { username, password });
  } else if (state.mode === 'easyinvoice') {
    bridge.send('easyLogin', { url: portalUrl, username, password, captcha });
  } else {
    const remember = $('chk-remember')?.checked ?? false;
    bridge.send('login', { username, password, captcha, captchaKey: window._captchaKey, remember });
  }
}

const CAPTCHA_LOADING = '<div class="captcha-loading"><span class="captcha-spin"></span>Đang tải mã…</div>';

/** "https://0109825288.easyinvoice.com.vn" → "0109825288"; địa chỉ khác giữ nguyên. */
function easyMstOf(url) {
  const m = /^(?:https?:\/\/)?(\d{10}(?:-\d{3})?)\.easyinvoice\.com\.vn\/?$/i.exec((url || '').trim());
  return m ? m[1] : (url || '').trim();
}

function refreshCaptcha() {
  // Mã cũ không dùng được với ảnh mới → xóa, chờ mã mới tự điền
  const inp = $('inp-captcha');
  if (inp) { inp.value = ''; inp.placeholder = 'Đang tải mã…'; inp.classList.remove('auto-filled'); }
  if (state.mode === 'easyinvoice') {
    const url = $('inp-portal-url')?.value.trim() || '';
    if (!url) {
      $('captcha-img').innerHTML = '<span style="font-size:11px;color:var(--text-muted);padding:0 6px">Nhập MST</span>';
      return;
    }
    $('captcha-img').innerHTML = CAPTCHA_LOADING;
    bridge.send('easyCaptcha', { url });
    return;
  }
  $('captcha-img').innerHTML = CAPTCHA_LOADING;
  bridge.send('loadCaptcha', {});
}

/* ── Toast ── */
function toast(msg, type = '') {
  const el = document.createElement('div');
  el.className = 'toast ' + type;
  el.textContent = msg;
  $('toast-container').appendChild(el);
  setTimeout(() => el.remove(), 3000);
}

/* ── Action buttons ── */
function toggleExportMenu(e) {
  e?.stopPropagation();
  $('exp-menu')?.classList.toggle('open');
}

function closeExportMenu() {
  $('exp-menu')?.classList.remove('open');
}

// Không chọn dòng nào thì xuất toàn bộ danh sách đang lọc
function doExportExcel() {
  closeExportMenu();
  const ids = state.selected.size ? [...state.selected] : state.filtered.map(i => i.id);
  if (!ids.length) { toast('Không có hóa đơn nào để xuất', 'error'); return; }
  bridge.send('exportExcel', { ids });
}

function doExportAccounting(profile) {
  closeExportMenu();
  const ids = state.selected.size ? [...state.selected] : state.filtered.map(i => i.id);
  if (!ids.length) { toast('Không có hóa đơn nào để xuất', 'error'); return; }
  bridge.send('exportAccounting', { ids, profile });
}

/* ── Theme Sáng / Tối ── */
function applyTheme(theme) {
  const dark = theme === 'dark';
  document.documentElement.dataset.theme = dark ? 'dark' : 'light';
  const el = $('ico-theme');
  if (el && typeof ico !== 'undefined') el.innerHTML = dark ? ico.sun : ico.moon;
  const btn = $('btn-theme');
  if (btn) btn.title = dark ? 'Chuyển sang giao diện Sáng' : 'Chuyển sang giao diện Tối';
}

function toggleTheme() {
  const next = document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark';
  localStorage.setItem('etax-theme', next);
  applyTheme(next);
}

// doSync được định nghĩa ở phần Login flow bên dưới

function doExportAll() {
  const ids = [...state.selected];
  if (!ids.length) { toast('Chọn hóa đơn cần tải file gốc', 'error'); return; }
  bridge.send('exportAll', { ids });
}

/* ── Select all ── */
function toggleSelectAll(checked) {
  if (checked) state.filtered.forEach(i => state.selected.add(i.id));
  else state.selected.clear();
  renderTable();
}

/* ── Filter inputs ── */
function setupFilterInputs() {
  document.querySelectorAll('#grid .filter-input[data-filter]').forEach(el => {
    el.addEventListener('input', e => {
      const key = e.target.dataset.filter;
      if (e.target.value.trim()) state.colFilters[key] = e.target.value;
      else delete state.colFilters[key];
      applyFilters();
    });
  });
  $('filter-loai-col')?.addEventListener('change', e => {
    state.filters.loai = e.target.value === 'all' ? null : e.target.value;
    applyFilters();
  });
}

/* ── Splitter drag ── */
function setupSplitter() {
  const splitter = $('splitter');
  const detail   = $('detail-panel');
  let dragging = false, startX = 0, startW = 0;

  splitter.addEventListener('mousedown', e => {
    dragging = true;
    startX = e.clientX;
    startW = detail.offsetWidth;
    splitter.classList.add('dragging');
    document.body.style.cursor = 'col-resize';
    document.body.style.userSelect = 'none';
  });
  document.addEventListener('mousemove', e => {
    if (!dragging) return;
    const delta = startX - e.clientX;
    const newW = Math.max(260, Math.min(600, startW + delta));
    detail.style.width = newW + 'px';
    detail.style.minWidth = newW + 'px';
  });
  document.addEventListener('mouseup', () => {
    if (!dragging) return;
    dragging = false;
    splitter.classList.remove('dragging');
    document.body.style.cursor = '';
    document.body.style.userSelect = '';
  });
}

/* ── Sync / Login flow ── */
// Còn phiên thì đi thẳng tới xác nhận đồng bộ; hết phiên mới hỏi đăng nhập
function doSync() {
  if (state.auth[state.mode]) {
    showSyncConfirm(SOURCE_LABELS[state.mode] || state.mode);
    return;
  }
  openLogin();
}

function openLogin() {
  $('login-overlay').classList.remove('hidden');
  // Update login UI theo mode
  const isgdt  = state.mode === 'gdt';
  const iseasy = state.mode === 'easyinvoice';
  $('login-logo-text').textContent = isgdt ? 'GDT' : iseasy ? 'EasyInvoice' : 'SInvoice';
  $('login-subtitle').textContent  = isgdt
    ? 'Đăng nhập cổng Tổng cục Thuế (GDT)'
    : iseasy
      ? 'Đăng nhập cổng EasyInvoice (SoftDreams)'
      : 'Đăng nhập hệ thống SInvoice (Viettel)';
  const lblUser = $('lbl-user');
  if (lblUser) lblUser.textContent = isgdt ? 'Tên đăng nhập (MST)' : 'Tên đăng nhập';
  $('inp-user').placeholder = isgdt ? 'Nhập mã số thuế' : iseasy ? 'admin' : 'Nhập tài khoản SInvoice';

  const urlRow = $('portal-url-row');
  if (urlRow) urlRow.style.display = iseasy ? '' : 'none';

  const saved = sessionCreds[credsKey()];
  if (iseasy && $('inp-portal-url')) {
    // Chỉ hiện MST; app (C#) tự ghép https://<MST>.easyinvoice.com.vn. Cổng địa chỉ khác thì hiện nguyên địa chỉ
    const fallback = easyMstOf(state.profile?.easyPortalUrl || saved?.url || '')
      || state.profile?.gdtTaxCode || '';
    $('inp-portal-url').value = fallback;
  }

  const captchaRow = document.getElementById('captcha-row');
  if (captchaRow) captchaRow.style.display = (isgdt || iseasy) ? '' : 'none';
  if (isgdt || iseasy) refreshCaptcha();

  const rememberRow = $('remember-row');
  if (rememberRow) rememberRow.style.display = isgdt ? '' : 'none';

  const user = saved?.username || (isgdt ? state.lastUsername : '');
  $('inp-user').value = user;
  $('inp-pass').value = saved?.password || '';
  $('inp-captcha').value = '';
  $('login-err').textContent = '';
  const focusEl = iseasy && !$('inp-portal-url')?.value
    ? $('inp-portal-url')
    : saved ? ((isgdt || iseasy) ? $('inp-captcha') : $('btn-login'))
            : (user ? $('inp-pass') : $('inp-user'));
  setTimeout(() => focusEl?.focus(), 50);
}

function showLoginForSync() {
  doSync();
}

function closeLogin() {
  $('login-overlay').classList.add('hidden');
}

/* ── Cập nhật app ── */
bridge.on('appInfo', ({ version }) => { if (version) $('app-ver').textContent = 'E-Tax ' + version; });

function checkUpdate() {
  $('upd-msg').textContent = 'Đang kiểm tra bản mới…';
  ['upd-notes', 'upd-bar', 'upd-install'].forEach(id => $(id).classList.add('hidden'));
  $('upd-close').classList.remove('hidden');
  $('update-overlay').classList.remove('hidden');
  bridge.send('checkUpdate', {});
}

function closeUpdate() { $('update-overlay').classList.add('hidden'); }

bridge.on('updateInfo', ({ current, latest, notes, available, error }) => {
  if (error) { $('upd-msg').textContent = error; return; }
  if (!available) {
    $('upd-msg').textContent = `Bạn đang dùng bản mới nhất (${current}).`;
    return;
  }
  $('upd-msg').innerHTML = `Có bản mới <b>${escHtml(latest)}</b> (đang dùng ${escHtml(current)}).<br>App sẽ tự đóng, cài bản mới rồi mở lại. Dữ liệu trên máy được giữ nguyên.`;
  const text = (notes || '').replace(/sha-?256[:\s=]+[0-9a-f]{64}/ig, '').trim();
  if (text) { $('upd-notes').textContent = text; $('upd-notes').classList.remove('hidden'); }
  $('upd-install').classList.remove('hidden');
});

function installUpdate() {
  $('upd-install').classList.add('hidden');
  $('upd-close').classList.add('hidden');
  $('upd-bar').classList.remove('hidden');
  $('upd-bar-fill').style.width = '0%';
  $('upd-msg').textContent = 'Đang tải bản cập nhật…';
  bridge.send('installUpdate', {});
}

bridge.on('updateProgress', ({ pct, installing, error }) => {
  if (error) {
    $('upd-msg').textContent = error;
    $('upd-bar').classList.add('hidden');
    $('upd-install').classList.remove('hidden');
    $('upd-close').classList.remove('hidden');
    return;
  }
  if (pct != null) $('upd-bar-fill').style.width = pct + '%';
  $('upd-msg').textContent = installing ? 'Đang cài bản mới, app sẽ tự mở lại…' : `Đang tải bản cập nhật… ${pct}%`;
});

/* ── Sync confirm ── */
function showSyncConfirm(sourceName) {
  $('sync-confirm-source').textContent = sourceName;
  $('sync-from').value = $('filter-from')?.value || '';
  $('sync-to').value   = $('filter-to')?.value   || '';
  $('sync-confirm-overlay').classList.remove('hidden');
}

function confirmSync() {
  const from = $('sync-from').value;
  const to   = $('sync-to').value;
  $('sync-confirm-overlay').classList.add('hidden');
  if ($('filter-from')) $('filter-from').value = from;
  if ($('filter-to'))   $('filter-to').value   = to;
  // Chỉ disable nút Đồng bộ, các thao tác khác vẫn hoạt động
  const syncBtn = $('btn-sync');
  if (syncBtn) { syncBtn.disabled = true; syncBtn.innerHTML = '<span class="spinner"></span> Đồng bộ...'; }
  $('status-dot').className = 'status-dot busy';
  state.syncing = true;
  startSyncPanel(SOURCE_LABELS[state.mode] || state.mode, fmtDay(from), fmtDay(to));
  doSyncGdt();
}

/* ── Toggle password visibility ── */
function togglePassVisibility() {
  const inp = document.getElementById('inp-pass');
  const btn = document.getElementById('btn-toggle-pass');
  if (!inp || !btn) return;
  inp.type = inp.type === 'password' ? 'text' : 'password';
  btn.style.opacity = inp.type === 'text' ? '1' : '0.45';
}

/* ── Header menu ── */
function toggleHMenu() {
  document.getElementById('h-menu').classList.toggle('open');
}
function clearLocalData() {
  document.getElementById('h-menu').classList.remove('open');
  if (!confirm('Xóa toàn bộ dữ liệu hóa đơn đã lưu trên máy?')) return;
  bridge.send('clearLocal', { mode: state.mode });
}
// Đóng các menu khi click ngoài
document.addEventListener('click', e => {
  const wrap = document.getElementById('h-menu-wrap');
  if (wrap && !wrap.contains(e.target))
    document.getElementById('h-menu')?.classList.remove('open');
  const src = document.getElementById('src-wrap');
  if (src && !src.contains(e.target))
    document.getElementById('src-menu')?.classList.remove('open');
  if (!e.target.closest?.('.wl-more'))
    document.querySelectorAll('.wl-card-menu.open').forEach(m => m.classList.remove('open'));
});

/* ── Nguồn dữ liệu (chip góc dưới phải) ── */
const SOURCE_LABELS = { gdt: 'Tổng cục Thuế', viettel: 'SInvoice', easyinvoice: 'EasyInvoice' };

function toggleSrcMenu() {
  document.getElementById('src-menu').classList.toggle('open');
}

function pickSource(mode) {
  document.getElementById('src-menu').classList.remove('open');
  setMode(mode);
}

/** Cập nhật giao diện theo nguồn, không nạp dữ liệu. */
function applyModeUI(mode) {
  const prev = state.mode;
  if (prev !== mode) switchColumns(prev, mode);
  state.mode = mode;
  if (prev !== mode) { renderHeader(); renderColPanel(); }

  // SInvoice: đỏ thương hiệu (chỉ làm màu nhấn; báo lỗi vẫn dùng hổ phách)
  const root = document.documentElement;
  if (mode === 'viettel') {
    root.style.setProperty('--accent',       '#e53030');
    root.style.setProperty('--accent-hover', '#c62222');
    root.style.setProperty('--accent-light', 'rgba(229,48,48,.12)');
  } else if (mode === 'easyinvoice') {
    root.style.setProperty('--accent',       '#0284c7');
    root.style.setProperty('--accent-hover', '#0369a1');
    root.style.setProperty('--accent-light', 'rgba(2,132,199,.12)');
  } else {
    root.style.setProperty('--accent',       '#3b82f6');
    root.style.setProperty('--accent-hover', '#2563eb');
    root.style.setProperty('--accent-light', 'rgba(59,130,246,.12)');
  }

  $('src-label').textContent = SOURCE_LABELS[mode] || mode;
  document.querySelectorAll('.src-item').forEach(b => b.classList.toggle('active', b.dataset.mode === mode));

  state.loggedIn = !!state.auth[mode];
  $('hmi-logout')?.classList.toggle('hidden', !state.auth.gdt);
  updateProfileHeader();

  // SInvoice & EasyInvoice chỉ có Bán ra
  const soldOnly = mode === 'viettel' || mode === 'easyinvoice';
  const tabBought = document.querySelector('[data-tab="bought"]');
  if (tabBought) tabBought.style.display = soldOnly ? 'none' : '';
  if (soldOnly && state.activeTab === 'bought') setTab('sold');
}

/** Đổi nguồn trong hồ sơ đang mở: cập nhật giao diện rồi nạp kho của nguồn đó. */
function setMode(mode) {
  if (state.mode === mode) return;
  applyModeUI(mode);
  state.invoices = [];
  state.filtered = [];
  state.attention = new Map();
  state.kpiBase = [];
  state.filters.attention = false;
  state.selected.clear();
  renderTable();
  updateTabCounts();
  updateStatusBar();
  $('status-dot').className = 'status-dot';
  bridge.send('loadLocal', { mode });
}
/* ── Kỳ thuế ── */
function buildKySoMenu() {
  const loai = document.getElementById('filter-ky-loai')?.value || 'month';
  const count = loai === 'quarter' ? 4 : 12;
  const curVal = parseInt(document.getElementById('filter-ky-so')?.value || '1');
  const menu = document.getElementById('cdd-ky-so-menu');
  if (!menu) return;
  const labels = loai === 'quarter'
    ? ['Quý 1','Quý 2','Quý 3','Quý 4']
    : ['Tháng 1','Tháng 2','Tháng 3','Tháng 4','Tháng 5','Tháng 6',
       'Tháng 7','Tháng 8','Tháng 9','Tháng 10','Tháng 11','Tháng 12'];
  menu.innerHTML = Array.from({length: count}, (_, i) => {
    const v = i + 1;
    return `<div class="cdd-item${v===curVal?' selected':''}" data-val="${v}"
      onclick="cddSelect('cdd-ky-so',this);onKyChange()">${labels[i]}</div>`;
  }).join('');
  // Update label
  const lbl = document.getElementById('cdd-ky-so-label');
  if (lbl) lbl.textContent = loai === 'quarter' ? `Q${curVal}` : curVal;
}

function onKyChange() {
  const loai = document.getElementById('filter-ky-loai')?.value || 'month';
  const so   = parseInt(document.getElementById('filter-ky-so')?.value || '1');
  const year = parseInt(document.getElementById('inp-ky-year')?.value || '2026');
  buildKySoMenu();

  // Update label hiển thị cho cdd-ky-so
  const soLabel = document.getElementById('cdd-ky-so-label');
  if (soLabel) soLabel.textContent = loai === 'quarter' ? `Q${so}` : so;

  let from, to;
  if (loai === 'quarter') {
    const startM = (so - 1) * 3 + 1;
    const endM   = startM + 2;
    from = `${year}-${String(startM).padStart(2,'0')}-01`;
    to   = lastDay(year, endM);
  } else {
    from = `${year}-${String(so).padStart(2,'0')}-01`;
    to   = lastDay(year, so);
  }

  const fromEl = document.getElementById('filter-from');
  const toEl   = document.getElementById('filter-to');
  if (fromEl) fromEl.value = from;
  if (toEl)   toEl.value   = to;
}

function lastDay(year, month) {
  const d = new Date(year, month, 0).getDate();
  return `${year}-${String(month).padStart(2,'0')}-${String(d).padStart(2,'0')}`;
}

/* ── Column settings panel ── */
function toggleColPanel() {
  const panel = $('col-panel');
  if (!panel) return;
  if (panel.classList.contains('hidden')) {
    renderColPanel();
    panel.classList.remove('hidden');
  } else {
    panel.classList.add('hidden');
  }
}

function renderColPanel() {
  const list = $('col-panel-list');
  if (!list) return;
  const movableCols = state.colOrder.filter(k => !COL_DEFS.find(c => c.key === k)?.fixed);
  list.innerHTML = movableCols.map(key => {
    const def = COL_DEFS.find(c => c.key === key);
    const checked = !state.hiddenCols.has(key);
    return `<div class="col-panel-item" draggable="true" data-key="${key}">
      <span class="drag-handle">⠿</span>
      <input type="checkbox" ${checked ? 'checked' : ''} onchange="toggleColVis('${key}',this.checked)">
      <span class="col-label">${colLabel(key)}</span>
    </div>`;
  }).join('');
  setupColPanelDrag();
}

function toggleColVis(key, visible) {
  if (visible) state.hiddenCols.delete(key);
  else state.hiddenCols.add(key);
  renderHeader();
  renderTable();
}

function resetCols() {
  const cfg = SOURCE_COLS[state.mode] || SOURCE_COLS.gdt;
  state.colOrder = [...cfg.order];
  state.hiddenCols = new Set(cfg.hidden);
  state.colWidths = Object.fromEntries(COL_DEFS.map(c => [c.key, c.defaultW || 120]));
  renderHeader();
  renderTable();
  renderColPanel();
}

function setupColPanelDrag() {
  const items = document.querySelectorAll('.col-panel-item');
  let dragKey = null;

  items.forEach(item => {
    item.addEventListener('dragstart', e => {
      dragKey = item.dataset.key;
      setTimeout(() => item.style.opacity = '.4', 0);
    });
    item.addEventListener('dragend', () => {
      item.style.opacity = '';
      dragKey = null;
      document.querySelectorAll('.col-panel-item').forEach(i => i.classList.remove('drag-over'));
    });
    item.addEventListener('dragover', e => {
      e.preventDefault();
      if (dragKey && dragKey !== item.dataset.key) {
        document.querySelectorAll('.col-panel-item').forEach(i => i.classList.remove('drag-over'));
        item.classList.add('drag-over');
      }
    });
    item.addEventListener('dragleave', () => item.classList.remove('drag-over'));
    item.addEventListener('drop', e => {
      e.preventDefault();
      item.classList.remove('drag-over');
      if (!dragKey || dragKey === item.dataset.key) return;
      const fromIdx = state.colOrder.indexOf(dragKey);
      const toIdx = state.colOrder.indexOf(item.dataset.key);
      if (fromIdx < 0 || toIdx < 0) return;
      state.colOrder.splice(fromIdx, 1);
      state.colOrder.splice(toIdx, 0, dragKey);
      renderColPanel();
      renderHeader();
      renderTable();
    });
  });
}

// Đóng panel khi click ngoài
document.addEventListener('click', e => {
  const panel = $('col-panel');
  if (panel && !panel.classList.contains('hidden') &&
      !panel.contains(e.target) && e.target.id !== 'btn-col-settings' && !e.target.closest('#btn-col-settings')) {
    panel.classList.add('hidden');
  }
});

/* ── Custom dropdown ── */
function cddToggle(id) {
  const el = document.getElementById(id);
  const wasOpen = el.classList.contains('open');
  document.querySelectorAll('.cdd.open').forEach(d => d.classList.remove('open'));
  if (!wasOpen) el.classList.add('open');
}
function cddSelect(id, item) {
  const el = document.getElementById(id);
  el.querySelectorAll('.cdd-item').forEach(i => i.classList.remove('selected'));
  item.classList.add('selected');
  document.getElementById(id + '-label').textContent = item.textContent;
  const hidden = document.getElementById(id.replace('cdd-','filter-'));
  if (hidden) {
    const changed = hidden.value !== item.dataset.val;
    hidden.value = item.dataset.val;
    hidden.dispatchEvent(new Event('change'));
    // Khi đổi loại kỳ → reset số kỳ về 1
    if (id === 'cdd-ky-loai' && changed) {
      const soHidden = document.getElementById('filter-ky-so');
      if (soHidden) soHidden.value = '1';
    }
  }
  el.classList.remove('open');
}
document.addEventListener('click', e => {
  if (!e.target.closest('.cdd')) document.querySelectorAll('.cdd.open').forEach(d => d.classList.remove('open'));
});


/* Set width trực tiếp lên col elements + inject CSS cho th/td */
function applyColWidths() {
  const visCols = state.colOrder.filter(k => !state.hiddenCols.has(k));
  let total = 0;

  visCols.forEach(k => {
    const w = state.colWidths[k] || 120;
    total += w;
    // 1) Inline style trên col element (ưu tiên cao nhất)
    const col = document.querySelector(`#colgroup col.col-${k}`);
    if (col) col.style.width = w + 'px';
  });

  // 2) CSS cho th + td (đảm bảo filter-row + data rows đúng)
  const css = visCols.map(k => {
    const w = state.colWidths[k] || 120;
    return `#grid th.col-${k}, #grid td.col-${k} { width:${w}px; min-width:${w}px; max-width:${w}px; }`;
  }).join('\n');
  let s = document.getElementById('col-w');
  if (!s) { s = document.createElement('style'); s.id = 'col-w'; document.head.appendChild(s); }
  s.textContent = css;

  // 3) Table width = tổng tất cả cột hiển thị
  const grid = document.getElementById('grid');
  if (grid) grid.style.width = total + 'px';
}

/* ── Column resize (via colgroup) ── */
function setupColResize() {
  document.querySelectorAll('.col-resizer').forEach(handle => {
    let startX, startW, col;
    handle.addEventListener('mousedown', e => {
      e.preventDefault();
      e.stopPropagation();
      const key = handle.dataset.col;
      col = document.querySelector(`#colgroup col.col-${key}`);
      startX = e.clientX;
      startW = handle.parentElement.offsetWidth;
      handle.classList.add('resizing');
      document.body.style.cursor = 'col-resize';
      document.body.style.userSelect = 'none';

      function onMove(e) {
        const w = Math.max(40, startW + e.clientX - startX);
        state.colWidths[key] = w;
        applyColWidths();
      }
      function onUp() {
        handle.classList.remove('resizing');
        document.body.style.cursor = '';
        document.body.style.userSelect = '';
        document.removeEventListener('mousemove', onMove);
        document.removeEventListener('mouseup', onUp);
      }
      document.addEventListener('mousemove', onMove);
      document.addEventListener('mouseup', onUp);
    });
  });
}

document.addEventListener('click', e => {
  if (!e.target.closest('#exp-wrap')) closeExportMenu();
});

/* ── Init ── */
document.addEventListener('DOMContentLoaded', () => {
  applyTheme(localStorage.getItem('etax-theme') || 'light');
  renderHeader();
  setupSplitter();
  buildKySoMenu();   // init dropdown số kỳ
  onKyChange();      // set date range mặc định theo kỳ hiện tại

  // Load dữ liệu local ngay khi mở app
  showWelcome();
  bridge.send('appInfo', {});

  $('btn-login')?.addEventListener('click', doLogin);
  $('inp-captcha')?.addEventListener('keydown', e => { if (e.key === 'Enter') doLogin(); });
  $('inp-captcha')?.addEventListener('input', e => { e.target.classList.remove('auto-filled'); });
  $('btn-refresh-captcha')?.addEventListener('click', refreshCaptcha);
  $('chk-all')?.addEventListener('change', e => toggleSelectAll(e.target.checked));
  $('btn-search')?.addEventListener('click', doSearch);
  $('btn-sync')?.addEventListener('click', doSync);
  $('btn-export-all')?.addEventListener('click', doExportAll);
  $('btn-close-detail')?.addEventListener('click', closeDetail);
});
