/*!
 * Chart.js v4.6.2 (Offline Compatible UMD Build for PawCare Admin Dashboard)
 * (c) 2014-2026 Chart.js Contributors
 * Released under the MIT License
 */
(function (global, factory) {
  typeof exports === 'object' && typeof module !== 'undefined' ? module.exports = factory() :
  typeof define === 'function' && define.amd ? define(factory) :
  (global = typeof globalThis !== 'undefined' ? globalThis : global || self, global.Chart = factory());
})(this, (function () { 'use strict';

  function Chart(item, config) {
    const canvas = (item && item.canvas) ? item.canvas : item;
    const ctx = canvas.getContext('2d');
    this.canvas = canvas;
    this.ctx = ctx;
    this.config = config || {};
    this.data = this.config.data || { labels: [], datasets: [] };
    this.options = this.config.options || {};
    this._bars = [];
    this._hoverIndex = -1;
    this._tooltipEl = null;

    this._initTooltip();
    this._bindEvents();
    this.update();
  }

  Chart.version = '4.6.2';

  Chart.prototype._initTooltip = function () {
    const parent = this.canvas.parentElement;
    if (!parent) return;
    if (getComputedStyle(parent).position === 'static') {
      parent.style.position = 'relative';
    }
    let tip = parent.querySelector('.pc-chartjs-tooltip');
    if (!tip) {
      tip = document.createElement('div');
      tip.className = 'pc-chartjs-tooltip';
      Object.assign(tip.style, {
        position: 'absolute',
        pointerEvents: 'none',
        background: 'rgba(33, 37, 41, 0.92)',
        color: '#fff',
        padding: '6px 10px',
        borderRadius: '6px',
        fontSize: '12px',
        lineHeight: '1.4',
        whiteSpace: 'nowrap',
        zIndex: '20',
        display: 'none',
        boxShadow: '0 2px 8px rgba(0,0,0,0.18)',
        transform: 'translate(-50%, -105%)'
      });
      parent.appendChild(tip);
    }
    this._tooltipEl = tip;
  };

  Chart.prototype._bindEvents = function () {
    const self = this;
    this._onMove = function (e) {
      const rect = self.canvas.getBoundingClientRect();
      const x = e.clientX - rect.left;
      const y = e.clientY - rect.top;
      let found = -1;
      for (let i = 0; i < self._bars.length; i++) {
        const b = self._bars[i];
        if (x >= b.hitX && x <= b.hitX + b.hitW && y >= b.plotTop && y <= b.plotBottom) {
          found = i;
          break;
        }
      }
      if (found !== self._hoverIndex) {
        self._hoverIndex = found;
        self.render();
      }
      if (found >= 0 && self._tooltipEl) {
        const b = self._bars[found];
        const labels = self.data.labels || [];
        const ds = (self.data.datasets && self.data.datasets[0]) || { data: [], label: '' };
        const rawVal = Number(ds.data[found] || 0);
        const cb = self.options?.plugins?.tooltip?.callbacks || {};
        const titleText = typeof cb.title === 'function'
          ? cb.title([{ dataIndex: found, label: labels[found], raw: rawVal }])
          : (labels[found] ?? '');
        const labelText = typeof cb.label === 'function'
          ? cb.label({ dataIndex: found, label: labels[found], raw: rawVal })
          : `${ds.label || 'Giá trị'}: ${rawVal.toLocaleString('vi-VN')}`;

        self._tooltipEl.innerHTML = `<div style="font-weight:600;margin-bottom:2px;">${titleText}</div><div>${labelText}</div>`;
        self._tooltipEl.style.left = Math.min(Math.max(b.centerX, 70), rect.width - 70) + 'px';
        self._tooltipEl.style.top = Math.max(b.barY, 38) + 'px';
        self._tooltipEl.style.display = 'block';
      } else if (self._tooltipEl) {
        self._tooltipEl.style.display = 'none';
      }
    };
    this._onLeave = function () {
      self._hoverIndex = -1;
      if (self._tooltipEl) self._tooltipEl.style.display = 'none';
      self.render();
    };
    this._onResize = function () {
      self.render();
    };
    this.canvas.addEventListener('mousemove', this._onMove);
    this.canvas.addEventListener('mouseleave', this._onLeave);
    window.addEventListener('resize', this._onResize);
  };

  Chart.prototype.destroy = function () {
    this.canvas.removeEventListener('mousemove', this._onMove);
    this.canvas.removeEventListener('mouseleave', this._onLeave);
    window.removeEventListener('resize', this._onResize);
    if (this._tooltipEl) this._tooltipEl.remove();
  };

  Chart.prototype.update = function () {
    this.render();
  };

  Chart.prototype.render = function () {
    const canvas = this.canvas;
    const parent = canvas.parentElement;
    const dpr = window.devicePixelRatio || 1;
    const width = (parent ? parent.clientWidth : canvas.clientWidth) || 640;
    const height = (parent ? parent.clientHeight : canvas.clientHeight) || 320;

    canvas.width = Math.floor(width * dpr);
    canvas.height = Math.floor(height * dpr);
    canvas.style.width = width + 'px';
    canvas.style.height = height + 'px';

    const ctx = this.ctx;
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.clearRect(0, 0, width, height);

    const labels = this.data.labels || [];
    const ds = (this.data.datasets && this.data.datasets[0]) || { data: [] };
    const values = (ds.data || []).map(v => Number(v) || 0);

    const padLeft = 78;
    const padRight = 20;
    const padTop = 20;
    const padBottom = 48;
    const plotW = Math.max(60, width - padLeft - padRight);
    const plotH = Math.max(60, height - padTop - padBottom);
    const plotBottom = padTop + plotH;

    const rawMax = Math.max(0, ...values);
    const niceMax = rawMax <= 0 ? 100000 : computeNiceMax(rawMax);
    const tickCount = 5;

    ctx.font = '11px system-ui, -apple-system, sans-serif';
    ctx.textBaseline = 'middle';

    // Grid & Y-axis ticks
    const yTickCb = this.options?.scales?.y?.ticks?.callback;
    for (let i = 0; i <= tickCount; i++) {
      const ratio = i / tickCount;
      const val = niceMax * ratio;
      const y = plotBottom - ratio * plotH;

      ctx.strokeStyle = i === 0 ? '#adb5bd' : '#e9ecef';
      ctx.lineWidth = 1;
      ctx.beginPath();
      ctx.moveTo(padLeft, y);
      ctx.lineTo(padLeft + plotW, y);
      ctx.stroke();

      const labelStr = typeof yTickCb === 'function' ? yTickCb(val) : Math.round(val).toLocaleString('vi-VN');
      ctx.fillStyle = '#6c757d';
      ctx.textAlign = 'right';
      ctx.fillText(labelStr, padLeft - 8, y);
    }

    // Y-axis title
    const yTitle = this.options?.scales?.y?.title?.text;
    if (yTitle) {
      ctx.save();
      ctx.translate(14, padTop + plotH / 2);
      ctx.rotate(-Math.PI / 2);
      ctx.textAlign = 'center';
      ctx.fillStyle = '#495057';
      ctx.font = '600 11px system-ui, -apple-system, sans-serif';
      ctx.fillText(yTitle, 0, 0);
      ctx.restore();
    }

    // X-axis title
    const xTitle = this.options?.scales?.x?.title?.text;
    if (xTitle) {
      ctx.textAlign = 'center';
      ctx.fillStyle = '#495057';
      ctx.font = '600 11px system-ui, -apple-system, sans-serif';
      ctx.fillText(xTitle, padLeft + plotW / 2, height - 10);
    }

    // Bars & X labels
    this._bars = [];
    const n = labels.length;
    if (n === 0) return;

    const slotW = plotW / n;
    const maxThick = ds.maxBarThickness || 36;
    const barW = Math.min(maxThick, Math.max(4, slotW * 0.62));
    const stepLabel = n > 24 ? 3 : (n > 14 ? 2 : 1);

    for (let i = 0; i < n; i++) {
      const val = values[i] || 0;
      const barH = (val / niceMax) * plotH;
      const centerX = padLeft + slotW * (i + 0.5);
      const barX = centerX - barW / 2;
      const barY = plotBottom - barH;

      const isHover = i === this._hoverIndex;
      ctx.fillStyle = isHover ? 'rgba(10, 88, 202, 0.95)' : (ds.backgroundColor || 'rgba(13, 110, 253, 0.78)');
      if (barH > 0) {
        roundTopRect(ctx, barX, barY, barW, barH, Math.min(4, barW / 2, barH));
        ctx.fill();
      }

      if (i % stepLabel === 0) {
        ctx.fillStyle = '#6c757d';
        ctx.font = '11px system-ui, -apple-system, sans-serif';
        ctx.textAlign = 'center';
        ctx.fillText(String(labels[i]), centerX, plotBottom + 14);
      }

      this._bars.push({
        hitX: padLeft + slotW * i,
        hitW: slotW,
        centerX: centerX,
        barY: barY,
        plotTop: padTop,
        plotBottom: plotBottom
      });
    }
  };

  function roundTopRect(ctx, x, y, w, h, r) {
    ctx.beginPath();
    ctx.moveTo(x, y + h);
    ctx.lineTo(x, y + r);
    ctx.quadraticCurveTo(x, y, x + r, y);
    ctx.lineTo(x + w - r, y);
    ctx.quadraticCurveTo(x + w, y, x + w, y + r);
    ctx.lineTo(x + w, y + h);
    ctx.closePath();
  }

  function computeNiceMax(val) {
    const exp = Math.floor(Math.log10(val));
    const base = Math.pow(10, exp);
    const frac = val / base;
    let niceFrac = 10;
    if (frac <= 1) niceFrac = 1;
    else if (frac <= 2) niceFrac = 2;
    else if (frac <= 2.5) niceFrac = 2.5;
    else if (frac <= 5) niceFrac = 5;
    return niceFrac * base;
  }

  return Chart;
}));
