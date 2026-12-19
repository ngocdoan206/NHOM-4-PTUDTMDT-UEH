/* PawCare – Bản đồ hành trình (trang Lộ trình chăm sóc)
 * Kỹ thuật "đi theo con đường + cuộn trang" bằng JavaScript thuần (không thư viện): bé cún/mèo dắt chủ đi dọc lộ trình chăm sóc.
 * Chỉ chạy từ 1120px trở lên; nhỏ hơn hoặc không có JS thì trang hiện danh sách mốc dọc.
 *
 * HTML cần có (do máy chủ dựng, xem Views/Care/Index.cshtml):
 *   <div id="ban-do" data-ban-do data-d="đường" data-w data-h data-dog-w>
 *     <div data-be> ... </div>                  <- linh vật, position:absolute
 *     <li data-node data-x data-y data-next>    <- mỗi mốc, kèm .medal bên trong
 *     <div data-parallax> ...                    <- nền mỗi chặng
 *
 * Dùng: const dung = PawMap.init(root, { d, W, H, dog, dogW: 100, dogH: 120, dung: 110 });  // dung() để huỷ
 */
(function (global) {
  'use strict';
  function init(root, cfg) {
    const NS = 'http://www.w3.org/2000/svg';
    const reduce = global.matchMedia && global.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const dog = cfg.dog, dogW = cfg.dogW || 100, dogH = cfg.dogH || 120, back = cfg.dung || 110;
    // 1. đường đo + đường "đã đi" (kẻ teal đậm chạy theo bé)
    const svg = document.createElementNS(NS, 'svg');
    svg.setAttribute('viewBox', '0 0 ' + cfg.W + ' ' + cfg.H);
    svg.setAttribute('width', cfg.W); svg.setAttribute('height', cfg.H);
    svg.setAttribute('aria-hidden', 'true');
    svg.style.cssText = 'position:absolute;left:0;top:0;pointer-events:none;z-index:1';
    const measure = document.createElementNS(NS, 'path'); measure.setAttribute('d', cfg.d); measure.setAttribute('fill', 'none');
    const walked = document.createElementNS(NS, 'path'); walked.setAttribute('d', cfg.d);
    walked.setAttribute('fill', 'none'); walked.setAttribute('stroke', '#00A090'); walked.setAttribute('stroke-width', '8');
    walked.setAttribute('stroke-linecap', 'round'); walked.setAttribute('stroke-opacity', '.9');
    svg.appendChild(measure); svg.appendChild(walked); root.appendChild(svg);
    const len = measure.getTotalLength();
    // 2. vị trí (độ dài đường) của từng mốc: điểm gần tâm mốc nhất
    const nodes = Array.prototype.slice.call(root.querySelectorAll('[data-node]')).map(function (el) {
      const x = +el.dataset.x, y = +el.dataset.y; let best = 0, bd = 1e9;
      for (let l = 0; l <= len; l += 4) { const p = measure.getPointAtLength(l), dd = (p.x - x) * (p.x - x) + (p.y - y) * (p.y - y); if (dd < bd) { bd = dd; best = l; } }
      return { el: el, at: best, next: el.dataset.next === 'true', done: false };
    });
    const nextNode = nodes.filter(function (n) { return n.next; })[0];
    const base = nextNode ? Math.max(0, nextNode.at - back) : 0;   // bé dừng trước mốc "việc tiếp theo"
    let p = 0, target = base, scrollT = 0, raf = 0, running = true;
    // 3. cuộn trang kéo bé đi xa hơn ("xem trước tương lai"); lăn lên thì bé lùi về mốc hiện tại
    function onScroll() {
      const r = root.getBoundingClientRect(), vh = global.innerHeight || 800;
      const k = Math.min(1, Math.max(0, (vh * 0.62 - r.top) / (r.height + vh * 0.1)));
      scrollT = k * len; target = Math.max(base, scrollT);
      Array.prototype.forEach.call(root.querySelectorAll('[data-parallax]'), function (el) {
        const b = el.getBoundingClientRect(); const off = Math.max(-40, Math.min(40, (b.top + b.height / 2 - vh / 2) * 0.06));
        el.style.backgroundPosition = 'calc(50% + ' + off.toFixed(1) + 'px) center';
      });
    }
    // 4. nghiêng 3D nhẹ theo chuột (huy hiệu mốc)
    function onMove(e) {
      const li = e.target.closest && e.target.closest('[data-node]'); if (!li) return;
      const m = li.querySelector('.medal'); if (!m) return; const b = m.getBoundingClientRect();
      const dx = (e.clientX - (b.left + b.width / 2)) / b.width, dy = (e.clientY - (b.top + b.height / 2)) / b.height;
      m.style.transform = 'perspective(420px) rotateX(' + (-dy * 18).toFixed(1) + 'deg) rotateY(' + (dx * 18).toFixed(1) + 'deg) scale(1.07)';
    }
    function onLeave(e) { const li = e.target.closest && e.target.closest('[data-node]'); const m = li && li.querySelector('.medal'); if (m) m.style.transform = ''; }
    // 5. vòng lặp: bé đi mượt theo đường, mốc "bật sáng" khi bé tới
    function place() {
      const pt = measure.getPointAtLength(p), ahead = measure.getPointAtLength(Math.min(len, p + 3));
      const dir = ahead.x - pt.x < -0.05 ? -1 : 1;
      dog.style.transform = 'translate(' + (pt.x - dogW / 2).toFixed(1) + 'px,' + (pt.y - dogH + 22).toFixed(1) + 'px) scaleX(' + dir + ')';
      walked.setAttribute('stroke-dasharray', Math.max(0.01, p).toFixed(1) + ' ' + len.toFixed(1));
      nodes.forEach(function (n) {
        const hit = p >= n.at - (n.next ? 0 : back * 0.55) || (n.next && p >= base - 1);
        if (hit && !n.done) { n.done = true; n.el.classList.add('is-reached'); }
        if (!hit && n.done) { n.done = false; n.el.classList.remove('is-reached'); }
      });
    }
    function frame() {
      if (!running) return;
      const d = target - p; p = Math.abs(d) < 0.4 ? target : p + d * (reduce ? 1 : 0.06);
      place(); raf = global.requestAnimationFrame(frame);
    }
    // Người dùng chọn giảm chuyển động: bé đứng yên ở mốc hiện tại, không đi theo cuộn trang
    if (!reduce) global.addEventListener('scroll', onScroll, { passive: true });
    root.addEventListener('mousemove', onMove); root.addEventListener('mouseout', onLeave);
    place(); frame();   // chưa cuộn thì bé đứng ở mốc hiện tại; chỉ cuộn thật mới kéo bé đi xa hơn
    return function dungLai() {
      running = false; global.cancelAnimationFrame(raf);
      global.removeEventListener('scroll', onScroll); root.removeEventListener('mousemove', onMove); root.removeEventListener('mouseout', onLeave);
      nodes.forEach(function (n) { n.el.classList.remove('is-reached'); });
      if (svg.parentNode) svg.parentNode.removeChild(svg);
    };
  }
  global.PawMap = { init: init };

  // Tự chạy khi trang có bản đồ; bật khi màn hình đủ rộng và tắt khi thu nhỏ
  function boot() {
    const root = document.querySelector('[data-ban-do]');
    const dog = root && root.querySelector('[data-be]');
    if (!root || !dog || !global.matchMedia) return;
    const mq = global.matchMedia('(min-width: 1120px)');
    let dung = null;
    function dongBo() {
      if (mq.matches && !dung) {
        root.classList.add('is-live');
        dung = init(root, { d: root.dataset.d, W: +root.dataset.w, H: +root.dataset.h, dog: dog, dogW: +root.dataset.dogW || 100, dogH: 120, dung: 110 });
      } else if (!mq.matches && dung) {
        dung(); dung = null;
        root.classList.remove('is-live');
      }
    }
    if (mq.addEventListener) mq.addEventListener('change', dongBo); else if (mq.addListener) mq.addListener(dongBo);
    dongBo();
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', boot); else boot();
})(window);
