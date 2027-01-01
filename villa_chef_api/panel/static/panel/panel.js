(function () {
  'use strict';

  var SVG_NS = 'http://www.w3.org/2000/svg';
  var section = document.getElementById('players-section');
  if (!section) return;

  var datosUrl = section.getAttribute('data-datos-url');
  var lastUpdatedEl = document.getElementById('last-updated');
  var livePill = document.getElementById('live-status');
  var warningEl = document.getElementById('connection-warning');
  var timerId = null;

  var searchForm = document.getElementById('search-form');
  var sortInput = document.getElementById('sort-input');
  var dirInput = document.getElementById('dir-input');
  var mobileSortSelect = document.getElementById('mobile-sort-select');
  var mobileDirSelect = document.getElementById('mobile-dir-select');

  function submitMobileSort() {
    if (!searchForm || !sortInput || !dirInput) return;
    if (mobileSortSelect) sortInput.value = mobileSortSelect.value;
    if (mobileDirSelect) dirInput.value = mobileDirSelect.value;
    searchForm.submit();
  }

  if (mobileSortSelect) {
    mobileSortSelect.addEventListener('change', submitMobileSort);
  }
  if (mobileDirSelect) {
    mobileDirSelect.addEventListener('change', submitMobileSort);
  }

  function setText(id, value) {
    var el = document.getElementById(id);
    if (el) el.textContent = String(value);
  }

  function tdText(tr, text) {
    var td = document.createElement('td');
    td.textContent = String(text);
    tr.appendChild(td);
  }

  function svgEl(tag, attrs, titleText) {
    var el = document.createElementNS(SVG_NS, tag);
    Object.keys(attrs).forEach(function (k) {
      el.setAttribute(k, String(attrs[k]));
    });
    if (titleText) {
      var title = document.createElementNS(SVG_NS, 'title');
      title.textContent = titleText;
      el.appendChild(title);
    }
    return el;
  }

  function renderGuias(target, guias, xInicio, xFin, baselineY, labelX, zeroYText, zeroLabel) {
    guias.forEach(function (g) {
      target.appendChild(svgEl('line', { x1: xInicio, y1: g.y, x2: xFin, y2: g.y, class: 'guide-line' }));
      var lbl = svgEl('text', { x: labelX, y: g.y_text, 'text-anchor': 'end', class: 'guide-text' });
      lbl.textContent = g.label;
      target.appendChild(lbl);
    });
    target.appendChild(svgEl('line', { x1: xInicio, y1: baselineY, x2: xFin, y2: baselineY, class: 'axis-line' }));
    var zeroTxt = svgEl('text', { x: labelX, y: zeroYText, 'text-anchor': 'end', class: 'guide-text' });
    zeroTxt.textContent = zeroLabel;
    target.appendChild(zeroTxt);
  }

  function actualizarGraficos(serie) {
    var xInicio = serie.x_inicio || 85;
    var xFin = serie.x_fin || 547;
    var baselineY = serie.baseline_y || 164;
    var labelX = serie.label_x || 80;
    var axisY = serie.axis_y || 186;
    var zeroYText = serie.zero_y_text || (baselineY + 4);
    var viewboxH = serie.viewbox_h || 200;

    var svgActivos = document.getElementById('svg-activos');
    if (svgActivos) {
      svgActivos.setAttribute('viewBox', '0 0 560 ' + viewboxH);
      while (svgActivos.firstChild) svgActivos.removeChild(svgActivos.firstChild);
      renderGuias(svgActivos, serie.guias_activos || [], xInicio, xFin, baselineY, labelX, zeroYText, '0');
      serie.dias.forEach(function (d) {
        var g = svgEl('g', { class: 'bar-group' });
        g.appendChild(
          svgEl(
            'rect',
            { x: d.svg_bar_x, y: d.svg_bar_y, width: 22, height: d.svg_bar_h, rx: 3, class: 'bar-olive' },
            d.fecha + ': ' + d.activos + ' chefs'
          )
        );
        if (d.mostrar_fecha) {
          var txt = svgEl('text', { x: d.svg_cx, y: axisY, 'text-anchor': 'middle', class: 'axis-text' });
          txt.textContent = d.fecha;
          g.appendChild(txt);
        }
        svgActivos.appendChild(g);
      });
    }

    var svgPlata = document.getElementById('svg-plata');
    if (svgPlata) {
      svgPlata.setAttribute('viewBox', '0 0 560 ' + viewboxH);
    }

    var guidesPlata = document.getElementById('guides-plata');
    if (guidesPlata) {
      while (guidesPlata.firstChild) guidesPlata.removeChild(guidesPlata.firstChild);
      renderGuias(guidesPlata, serie.guias_plata || [], xInicio, xFin, baselineY, labelX, zeroYText, '$ 0');
    }

    var polyGanada = document.getElementById('poly-ganada');
    var polyGastada = document.getElementById('poly-gastada');
    var ptsPlata = document.getElementById('pts-plata');
    if (polyGanada) polyGanada.setAttribute('points', serie.linea_ganada);
    if (polyGastada) polyGastada.setAttribute('points', serie.linea_gastada);
    if (ptsPlata) {
      while (ptsPlata.firstChild) ptsPlata.removeChild(ptsPlata.firstChild);
      serie.dias.forEach(function (d) {
        ptsPlata.appendChild(
          svgEl('circle', { cx: d.svg_cx, cy: d.svg_gy, r: 4, class: 'dot-earned' }, d.fecha + ' · Ganada: ' + d.ganada_fmt)
        );
        ptsPlata.appendChild(
          svgEl('circle', { cx: d.svg_cx, cy: d.svg_sy, r: 4, class: 'dot-spent' }, d.fecha + ' · Gastada: ' + d.gastada_fmt)
        );
        if (d.mostrar_fecha) {
          var txt = svgEl('text', { x: d.svg_cx, y: axisY, 'text-anchor': 'middle', class: 'axis-text' });
          txt.textContent = d.fecha;
          ptsPlata.appendChild(txt);
        }
      });
    }

    var dailyTbody = document.getElementById('daily-tbody');
    if (dailyTbody) {
      while (dailyTbody.firstChild) dailyTbody.removeChild(dailyTbody.firstChild);
      serie.dias.forEach(function (d) {
        var tr = document.createElement('tr');
        tdText(tr, d.fecha);
        tdText(tr, d.activos);
        tdText(tr, d.ganada_fmt);
        tdText(tr, d.gastada_fmt);
        dailyTbody.appendChild(tr);
      });
    }
  }

  function addCardItem(dl, label, value) {
    var wrap = document.createElement('div');
    var dt = document.createElement('dt');
    dt.textContent = label;
    var dd = document.createElement('dd');
    dd.textContent = String(value);
    wrap.appendChild(dt);
    wrap.appendChild(dd);
    dl.appendChild(wrap);
  }

  function buildStatusPill(j) {
    var pill = document.createElement('span');
    pill.className = 'status-pill' + (j.jugando ? ' online' : '');
    pill.setAttribute('title', j.last_activity_full || '');
    pill.textContent = j.estado;
    return pill;
  }

  function actualizarTabla(tabla) {
    setText('players-total', tabla.total_count);
    setText('page-num', tabla.page);
    setText('page-total', tabla.num_pages);

    var tbody = document.getElementById('players-tbody');
    if (tbody) {
      while (tbody.firstChild) tbody.removeChild(tbody.firstChild);

      if (!tabla.jugadores.length) {
        var emptyTr = document.createElement('tr');
        var emptyTd = document.createElement('td');
        emptyTd.setAttribute('colspan', '14');
        emptyTd.className = 'empty-cell';
        emptyTd.textContent = 'Todavía no hay chefs jugando';
        emptyTr.appendChild(emptyTd);
        tbody.appendChild(emptyTr);
      } else {
        tabla.jugadores.forEach(function (j) {
          var tr = document.createElement('tr');

          var tdAlias = document.createElement('td');
          var link = document.createElement('a');
          link.setAttribute('href', j.url);
          link.className = 'alias-link';
          link.textContent = j.alias;
          tdAlias.appendChild(link);
          if (j.alias !== j.chef_code) {
            var codeSpan = document.createElement('span');
            codeSpan.className = 'chef-id-sub';
            codeSpan.textContent = j.chef_code;
            tdAlias.appendChild(codeSpan);
          }
          tr.appendChild(tdAlias);

          tdText(tr, j.level);
          tdText(tr, j.day);
          tdText(tr, j.play_time_fmt);
          tdText(tr, j.money_earned_fmt);
          tdText(tr, j.money_spent_fmt);
          tdText(tr, j.money_now_fmt);
          tdText(tr, j.vs_wins);
          tdText(tr, j.vs_losses);
          tdText(tr, j.vs_draws);
          tdText(tr, j.vs_cpu_wins);
          tdText(tr, j.vs_cpu_losses);
          tdText(tr, j.vs_cpu_draws);

          var tdEstado = document.createElement('td');
          tdEstado.appendChild(buildStatusPill(j));
          tr.appendChild(tdEstado);

          tbody.appendChild(tr);
        });
      }
    }

    var cards = document.getElementById('players-cards');
    if (cards) {
      while (cards.firstChild) cards.removeChild(cards.firstChild);

      if (!tabla.jugadores.length) {
        var emptyP = document.createElement('p');
        emptyP.className = 'empty-cell';
        emptyP.textContent = 'Todavía no hay chefs jugando';
        cards.appendChild(emptyP);
      } else {
        tabla.jugadores.forEach(function (j) {
          var card = document.createElement('article');
          card.className = 'player-card';

          var head = document.createElement('div');
          head.className = 'player-card-head';

          var titleBox = document.createElement('div');
          var link = document.createElement('a');
          link.setAttribute('href', j.url);
          link.className = 'alias-link';
          link.textContent = j.alias;
          titleBox.appendChild(link);
          if (j.alias !== j.chef_code) {
            var codeSpan = document.createElement('span');
            codeSpan.className = 'chef-id-sub';
            codeSpan.textContent = j.chef_code;
            titleBox.appendChild(codeSpan);
          }
          head.appendChild(titleBox);
          head.appendChild(buildStatusPill(j));
          card.appendChild(head);

          var dl = document.createElement('dl');
          dl.className = 'player-card-grid';
          addCardItem(dl, 'Nivel / Día', 'N' + j.level + ' · D' + j.day);
          addCardItem(dl, 'Tiempo', j.play_time_fmt);
          addCardItem(dl, 'Ganada', j.money_earned_fmt);
          addCardItem(dl, 'Gastada', j.money_spent_fmt);
          addCardItem(dl, 'Actual', j.money_now_fmt);
          addCardItem(dl, 'Contra personas', j.vs_wins + ' G / ' + j.vs_losses + ' P / ' + j.vs_draws + ' E');
          addCardItem(dl, 'Contra la máquina', j.vs_cpu_wins + ' G / ' + j.vs_cpu_losses + ' P / ' + j.vs_cpu_draws + ' E');
          card.appendChild(dl);

          cards.appendChild(card);
        });
      }
    }
  }

  function refrescar() {
    if (document.hidden) return;
    var url = datosUrl + window.location.search;
    fetch(url, { credentials: 'same-origin' })
      .then(function (resp) {
        if (!resp.ok) throw new Error('HTTP ' + resp.status);
        return resp.json();
      })
      .then(function (data) {
        if (warningEl) warningEl.classList.add('hidden');
        if (livePill) livePill.classList.remove('offline');
        if (lastUpdatedEl) lastUpdatedEl.textContent = data.actualizado;

        var t = data.tarjetas;
        setText('kpi-chefs', t.chefs_registrados);
        setText('kpi-jugando', t.jugando_ahora);
        setText('kpi-hoy', t.activos_hoy);
        setText('kpi-7d', t.activos_7d);
        setText('kpi-tiempo', t.tiempo_total_fmt);
        setText('kpi-ganada', t.plata_ganada_fmt);
        setText('kpi-gastada', t.plata_gastada_fmt);
        setText('kpi-peleas', t.peleas);
        setText('kpi-vs-total', t.vs_total);
        setText('kpi-vs-detalle', 'Con ganador: ' + t.vs_ganadas + ' · Empates: ' + t.vs_empatadas);

        if (data.personajes) {
          var p = data.personajes;
          setText('kpi-top-jugador', p.top_jugador_id || '—');
          setText('kpi-top-jugador-n', (p.top_jugador_total || 0) + ' chef(s)');
          setText('kpi-top-ayudante', p.top_ayudante_id || '—');
          setText('kpi-top-ayudante-n', (p.top_ayudante_total || 0) + ' chef(s)');
          setText('kpi-uniformes', (p.uniforme_negro || 0) + ' / ' + (p.uniforme_blanco || 0));
          setText('kpi-top-negro', 'Con negro: ' + (p.top_negro_id || '—') + ' (' + (p.top_negro_total || 0) + ')');
          setText('kpi-top-blanco', 'Con blanco: ' + (p.top_blanco_id || '—') + ' (' + (p.top_blanco_total || 0) + ')');
        }

        actualizarGraficos(data.serie);
        actualizarTabla(data.tabla);
      })
      .catch(function () {
        if (warningEl) warningEl.classList.remove('hidden');
        if (livePill) livePill.classList.add('offline');
      });
  }

  function iniciarCiclo() {
    if (timerId !== null) clearInterval(timerId);
    timerId = setInterval(refrescar, 10000);
  }

  document.addEventListener('visibilitychange', function () {
    if (!document.hidden) {
      refrescar();
    }
  });

  iniciarCiclo();
})();
