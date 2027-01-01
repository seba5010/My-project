// Intro v2 de Villa del Chef: todo se dibuja en un lienzo a partir del segundo que pide HyperFrames.
// Medidas en 1280x720. K = cuántos puntos reales tiene cada punto (1 en 720p, 2 en la versión de trabajo).
(function () {
const W = 1280, H = 720, NEG = .5, T = n => n * NEG, DUR = 23;
const lienzo = document.getElementById('lienzo'), K = lienzo.width / W;
const nuevo = () => { const c = document.createElement('canvas'); c.width = lienzo.width; c.height = lienzo.height; const x = c.getContext('2d'); x.setTransform(K, 0, 0, K, 0, 0); x.imageSmoothingEnabled = false; return x; };
const principal = lienzo.getContext('2d', { alpha: false }); principal.setTransform(K, 0, 0, K, 0, 0);
const ayudaA = nuevo(), ayudaB = nuevo();
let g = principal;
const I = {}; let D;
const lim = (x, a = 0, b = 1) => Math.min(b, Math.max(a, x)), mez = (a, b, k) => a + (b - a) * k;
const suave = x => { x = lim(x); return x * x * (3 - 2 * x); };
const fuera = x => 1 - Math.pow(1 - lim(x), 3), dentro = x => Math.pow(lim(x), 3);
const rebote = x => { x = lim(x); return 1 + 2.7 * Math.pow(x - 1, 3) + 1.7 * Math.pow(x - 1, 2); };
const inout = x => { x = lim(x); return x < .5 ? 8 * x * x * x * x : 1 - Math.pow(-2 * x + 2, 4) / 2; };
const azar = s => { s = Math.imul(s ^ 0x9E3779B9, 0x85EBCA6B); s ^= s >>> 13; s = Math.imul(s, 0xC2B2AE35); s ^= s >>> 16; return (s >>> 0) / 4294967296; };
const px = v => Math.round(v * K) / K, mod = (a, n) => ((a % n) + n) % n;

// ---------- dibujo ----------
function img(n, x, y, s = 1, o = {}) {           // imagen completa o un trozo (sx,sy,sw,sh), con el centro en x,y si o.c
  const m = I[n], sx = o.sx || 0, sy = o.sy || 0, sw = o.sw || m.width, sh = o.sh || m.height;
  g.save(); if (o.a !== undefined) g.globalAlpha *= lim(o.a); if (o.modo) g.globalCompositeOperation = o.modo;
  g.imageSmoothingEnabled = !!o.liso;
  if (o.liso) g.imageSmoothingQuality = 'high';
  if (o.c || o.giro) { g.translate(px(x), px(y)); if (o.giro) g.rotate(o.giro); g.scale((o.espejo ? -1 : 1) * s, s); g.drawImage(m, sx, sy, sw, sh, -sw / 2, -sh / 2, sw, sh); }
  else g.drawImage(m, sx, sy, sw, sh, px(x), px(y), sw * s, sh * s);
  g.restore();
}
function nueve(n, x, y, w, h, b, s = 1) {        // marco de 9 partes
  const m = I[n], W0 = m.width, H0 = m.height, B = b * s; g.save(); g.imageSmoothingEnabled = false;
  const X = [0, b, W0 - b, W0], Y = [0, b, H0 - b, H0], x0 = px(x), y0 = px(y), PX = [x0, x0 + B, x0 + w - B, x0 + w], PY = [y0, y0 + B, y0 + h - B, y0 + h];
  for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) g.drawImage(m, X[i], Y[j], X[i + 1] - X[i], Y[j + 1] - Y[j], PX[i], PY[j], PX[i + 1] - PX[i], PY[j + 1] - PY[j]);
  g.restore();
}
function texto(s, x, y, tam, o = {}) {
  g.save(); g.translate(x, y); if (o.giro) g.rotate(o.giro); const e = o.e === undefined ? 1 : o.e; if (e <= 0) { g.restore(); return; } g.scale(e, e);
  if (o.a !== undefined) g.globalAlpha *= lim(o.a);
  g.font = `700 ${tam}px ${o.letra || 'Fredoka'}`; g.textAlign = o.al || 'center'; g.textBaseline = 'middle'; g.lineJoin = 'round';
  const b = o.borde === undefined ? tam * .22 : o.borde;
  if (b) { g.lineWidth = b; g.strokeStyle = o.cb || '#3b2010'; g.fillStyle = '#1d0d06'; if (!o.sinSombra) { g.save(); g.translate(0, tam * .075); g.strokeStyle = '#1d0d06'; g.strokeText(s, 0, 0); g.restore(); } g.strokeText(s, 0, 0); }
  if (o.dorado) { const q = g.createLinearGradient(0, -tam * .42, 0, tam * .42); q.addColorStop(0, '#fff0a8'); q.addColorStop(.48, '#ffc93f'); q.addColorStop(.52, '#f7a524'); q.addColorStop(1, '#e8781c'); g.fillStyle = q; }
  else g.fillStyle = o.color || '#fff4dc';
  g.fillText(s, 0, 0); g.restore();
}
function sombra(x, y, rx, ry, a) { g.save(); g.globalAlpha *= a; g.fillStyle = '#0c0a14'; for (let k = 0; k < 3; k++) { g.beginPath(); g.ellipse(px(x), px(y), rx * (1 - k * .16), ry * (1 - k * .16), 0, 0, 7); g.globalAlpha *= .75; g.fill(); } g.restore(); }
function pieza(n, h, x, y, s, a) {               // pieza de la ciudad apoyada en la línea y
  const c = D.caja[n], w = c[2] * s; if (x > W + 40 || x + w < -40) return;
  g.drawImage(I['ciudad_' + h], c[0], c[1], c[2], c[3], px(x), px(y - (c[3] - D.pie[n]) * s), w, c[3] * s);
}
function gente(k, col, h, x, y, s) { g.drawImage(I['gente_' + h], col * 128, k * 128, 128, 128, px(x - 64 * s), px(y - 126 * s), 128 * s, 128 * s); }
const golpeLuz = (t, t0, d = .16, f = .5) => { const k = 1 - (t - t0) / d; if (t >= t0 && k > 0) { g.save(); g.globalAlpha = k * f; g.fillStyle = '#fff6e0'; g.fillRect(0, 0, W, H); g.restore(); } };
function empuje(t, t0, f, cx = 640, cy = 360) { const e = 1 + f * (1 - fuera((t - t0) / .22)); g.translate(cx, cy); g.scale(e, e); g.translate(-cx, -cy); }
const temblor = (t, t0, f = 9, d = .28) => { const k = lim(1 - (t - t0) / d); if (t < t0 || !k) return; const n = Math.floor((t - t0) * 30); g.translate((azar(n * 7 + 1) - .5) * 2 * f * k, (azar(n * 7 + 2) - .5) * 2 * f * k); };

// ---------- cielo por hora ----------
const CIELOS = [['5878bd', '7f9bd2', 'b0b2dc', 'e3bcca', 'fbcdb0', 'ffe3b4'], ['2f79c4', '3f8fd4', '62aee4', '8ecbf0', 'b8e0f2', 'e6eed8'], ['2b3673', '5a4f92', 'a56c9d', 'dd8a92', 'f6a884', 'ffc98a'], ['090f2c', '0d1638', '14204a', '1e2e63', '2c4080', '40589a']];
const BY = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5]; const cielos = [];
function haceCielos() {
  for (let h = 0; h < 4; h++) { const c = document.createElement('canvas'); c.width = 320; c.height = 100; const x = c.getContext('2d'), d = x.createImageData(320, 100), Q = CIELOS[h].map(v => [0, 2, 4].map(i => parseInt(v.substr(i, 2), 16)));
    for (let b = 0; b < 100; b++) for (let a = 0; a < 320; a++) { const t = b / 78 * 5, k = Math.floor(t), q = Q[Math.min(5, k + ((t - k) * 16 > BY[(b % 4) * 4 + a % 4] ? 1 : 0))], i = (b * 320 + a) * 4; d.data[i] = q[0]; d.data[i + 1] = q[1]; d.data[i + 2] = q[2]; d.data[i + 3] = 255; }
    x.putImageData(d, 0, 0); cielos.push(c); }
}
function cielo(h, t, cam) {
  g.drawImage(cielos[h], 0, 0, W, 400);
  if (h === 3) {
    for (let i = 0; i < 90; i++) { const x = mod(azar(i * 3) * 1500 - cam * .012, 1300) - 10, y = azar(i * 3 + 1) * 300, b = .45 + .55 * Math.abs(Math.sin(t * 2.2 + i)); g.globalAlpha = b; g.fillStyle = i % 4 ? '#dfe6ff' : '#ffeec2'; const s = i % 5 ? 2 : 3; g.fillRect(px(x), px(y), s, s); }
    g.globalAlpha = 1;
    for (let i = 0; i < 6; i++) img('fx_estrella', mod(i * 251 + 90 - cam * .012, 1300), 60 + azar(i + 50) * 150, 1, { sx: 27 * (Math.floor(t * 6 + i) % 4), sw: 27, c: 1, a: .9 });
    img('fx_lunas', 1010 - 0, 118, 1, { sx: 102, sw: 102, c: 1 });
  }
  if (h === 0) img('fx_sol', 905, 175, 1, { sx: 138 * (Math.floor(t * 4) % 2), sw: 138, c: 1 });
  if (h === 1) img('fx_sol', 1090, 105, 1, { sx: 138 * (Math.floor(t * 4) % 2), sw: 138, c: 1 });
  if (h === 2) img('fx_sol', 330, 150, 1, { sx: 138 * (Math.floor(t * 4) % 2), sw: 138, c: 1 });
  const nb = h < 2 ? 'fx_nubes_dia' : 'fx_nubes_noche';
  for (let i = 0; i < 6; i++) { const x = mod(i * 330 + azar(i + 9) * 160 - cam * .03 - t * 9, 1980) - 340; img(nb, x, [26, 66, 6, 84, 40, 14][i] - 6, 1, { sx: 330 * (i % 3), sw: 330, a: h === 3 ? .45 : h === 0 ? .85 : 1 }); }
  if (h < 3) img('fx_condor', mod(700 + t * 46 - cam * .02, 1500) - 100, 96 + Math.sin(t * 1.3) * 10, 1, { sx: 108 * (Math.floor(t * 5) % 4), sw: 108 });
}

// ---------- la cuadra ----------
const SUELO = 404, FILA = [], ATRAS = []; let xRest = 0, largo = 0, largoA = 0;
const LISTA = ('panaderia |jacaranda_a+banca_sur cafe_ restaurante |palmera_a+cantero_rosas heladeria hostal_nana |frondoso_a ' +
  'banco_patito carniceria_huachalomo |jacaranda_b+banca_sur farmacia_alivio correo fuente_soda |palmera_b+mote+cantero_margaritas supermercado optica |frondoso_b+banca_sur+basurero escuela_trabalenguas farmacia iglesia |florido+cantero_violetas ' +
  'casa_cultura registro_civil |pimiento_a+banca_sur bodega restaurante_reloj zapateria |palmera_a+globos+cantero_gazanias teatro_municipal tienda_cachivache restoran_cuchara |jacaranda_a+banca_sur hotel_siesta museo_entomologico restaurante_esquina |pimiento_b+cantero_rosas ' +
  'bomberos hotel_viento |frondoso_a+banca_sur liceo cafeteria_tacita |jacaranda_b+cantero_margaritas casino_peso bar_guatero pool_taco |palmera_b+banca_sur club_social restaurante_chancha hostal_cachurero |jacaranda_a+cantero_violetas hotel_damasco hostal_sabana colegio_recreo pueblo_artesanos |pimiento_a+banca_sur hostal_cieloraso colegio_aplicados').split(' ');
function haceCuadra() {
  let x = 0; const an = n => D.caja[n][2];
  for (let e of LISTA) {
    if (e[0] === '|') {                            // plazoleta: un árbol grande y algo de vereda alrededor
      const q = e.slice(1).split('+'), a = 380; FILA.push([q[0], x + a / 2 - an(q[0]) * 1.0, SUELO + 6, 2]);
      q.slice(1).forEach((n, i) => { const s = n === 'mote' || n === 'globos' ? 2 : 2; FILA.push([n, x + (i ? a - an(n) * s - 4 : 6), SUELO + 16, s]); }); x += a; continue;
    }
    e = e.replace('_ ', '').replace(/_$/, ''); if (e === 'restaurante') xRest = x + an(e) * 1.5;
    FILA.push([e, x, SUELO, 3]); x += an(e) * 3 + 14;
  }
  largo = x; x = 0;
  for (const n of 'casa_hoy_balcon frondoso_b casa_hoy_celeste casa_hoy_ocre torre casa_hoy_porton edificio_hoy_locales palmera_b casa_hoy_verde casa_hoy_blanca jacaranda_b casa_hoy_terracota casa_hoy_celeste pimiento_b edificio_hoy_locales casa_hoy_ocre frondoso_a'.split(' ')) { const s = /casa|edif|torre/.test(n) ? 2 : 1; ATRAS.push([n, x, s]); x += an(n) * s - (s === 1 ? 40 : 2); }
  largoA = x;
}
const NIEBLA = ['#ffd9c4', '#bfe0f0', '#e58f86', '#101a44'];
const CARROS = [['taxi', 'auto_blanco', 'colectivo', 'micro', 'taxi', 'camioneta_azul', 'colectivo', 'auto_rojo'], ['colectivo', 'taxi', 'auto_gris', 'colectivo', 'auto_rojo', 'taxi', 'bus_norte', 'auto_blanco']];
function pista(t, camR, lado, h) {                // lado 0: va a la derecha (cerca); 1: va a la izquierda (lejos)
  const v = lado ? -250 : 330, sep = lado ? 640 : 560, y = lado ? 492 : 543, i0 = Math.floor((camR - v * t - 520) / sep);
  for (let i = i0; i < i0 + 6; i++) {
    const tipo = CARROS[lado][mod(i * 1 + (lado ? 3 : 0), 8)], n = tipo + (lado ? '_i' : '_') + (Math.floor(t * 14 + i) % 4), x = i * sep + v * t - camR + azar(i + 900 * lado) * 90, w = D.caja[n][2] * 3;
    if (x > W + 60 || x + w < -60) continue;
    sombra(x + w / 2, y - 2, w * .5, 9, .45); pieza(n, h, x, y, 3);
    if (h === 3) img('halo', lado ? x - 30 : x + w + 30, y - 26, 1, { c: 1, modo: 'lighter', a: .8 });
  }
}
function autosPortada(t) { for (const [n, x, v, l] of [['colectivo', 1250, -640, 1], ['auto_gris', 1950, -640, 1], ['taxi', 40, 620, 0], ['auto_rojo', -560, 620, 0]]) { const xx = x + v * t, w = D.caja[n + '_0'][2] * 3, y = l ? 492 : 543; if (xx > W + 60 || xx + w < -60) continue; sombra(xx + w / 2, y - 2, w * .5, 9, .45); pieza(n + (l ? '_i' : '_') + Math.floor(t * 16) % 4, 0, xx, y, 3); } }
function ciudad(t, cam, h, autos) {                      // cam: posición de la cámara en la vereda de adelante
  const cF = cam * .8, cR = cam * .9, cA = cam * .34;
  cielo(h, t, cam);
  const an = I['cerros_' + h].width * 3, x0 = -mod(cam * .045 + 120, an); for (let x = x0; x < W; x += an) g.drawImage(I['cerros_' + h], px(x), 74, an, 216);
  g.fillStyle = ['#4b4652', '#3e4353', '#4a3f52', '#10162e'][h]; g.fillRect(0, 286, W, 130);
  for (let r = -mod(cA, largoA); r < W; r += largoA) for (const [n, x, s] of ATRAS) pieza(n, h, r + x, 380, s);
  g.save(); g.globalAlpha = h === 3 ? .30 : .22; g.fillStyle = NIEBLA[h]; g.fillRect(0, 150, W, 250); g.restore();
  // vereda del frente de los locales, calle y vereda de acá
  const S = I['suelo_' + h];
  for (let x = -mod(cF, 96); x < W; x += 96) g.drawImage(S, 0, 0, 32, 16, px(x), SUELO - 10, 96, 48);
  for (const r of [0, largo]) for (const [n, x, y, s] of FILA) pieza(n, h, r + x - cF, y, s);
  for (let x = -mod(cR, 96); x < W; x += 96) { g.drawImage(S, 0, 64, 32, 32, px(x), 446, 96, 96); g.drawImage(S, 0, 64, 32, 4, px(x), 542, 96, 12); g.drawImage(S, 0, 44, 32, 6, px(x), 491, 96, 18); g.drawImage(S, 0, 96, 32, 6, px(x), 432, 96, 18); }
  g.fillStyle = 'rgba(10,8,20,.28)'; g.fillRect(0, 450, W, 5);
  if (autos) autos(t); else { pista(t, cR, 1, h); pista(t, cR, 0, h); }
  for (let x = -mod(cam, 128); x < W; x += 128) { g.drawImage(S, 0, 0, 32, 32, px(x), 570, 128, 128); g.drawImage(S, 0, 0, 32, 8, px(x), 698, 128, 32); }
  for (let x = -mod(cam, 96); x < W; x += 96) g.drawImage(S, 0, 96, 32, 8, px(x), 550, 96, 24);
  const sepF = 830, f0 = Math.floor((cam - 200) / sepF);
  for (let i = f0; i < f0 + 4; i++) { const x = i * sepF + 100 - cam; sombra(x + 60, 566, 34, 6, .5); pieza('farol_alto', h, x, 566, 3);
    if (h === 3 || h === 2) { const a = h === 3 ? .9 : .4; img('halo', x + 60, 146, 2, { c: 1, modo: 'lighter', a }); g.save(); g.translate(px(x + 60), 612); g.scale(3.4, .7); img('halo', 0, 0, 1.4, { c: 1, modo: 'lighter', a: a * .8 }); g.restore(); } }
}
function flores(cam, h) { const q = ['cantero_rosas', 'cantero_margaritas', 'cantero_violetas', 'cantero_gazanias'], c = cam * 1.12, s = 470, f0 = Math.floor((c - 400) / s); for (let i = f0; i < f0 + 5; i++) pieza(q[mod(i, 4)], h, i * s - c, 752, 3); }

// ---------- desfile ----------
const NUEVOS = ['valentin', 'gabriel', 'amaro', 'luis_oscar', 'jerry', 'reinaldo'];
const GRUPOS = [['seba', 'millaray', 'camilo', 'conny'], ['mario', 'andrea', 'nico', 'dafne'], ['juan', 'tori', 'rafa', 'dana'], ['carlos', 'erin', 'zack', 'belial'],
  ['alex', 'bastian', 'benja_bacaba', 'duvan'], ['diego_serena', 'maty_hermano', 'jorge', 'diego_vallenar'], ['andres_arica', 'sebas', 'mauricio'], ['valentin', 'gabriel', 'amaro'], ['luis_oscar', 'jerry', 'reinaldo']];
const N0 = 11, PASO = 1420, inicioG = i => T(N0 + i * 2);
const salto = t => { let s = 0; for (let i = 1; i < 9; i++) s += PASO * inout((t - inicioG(i) + .17) / .34); return s; };
const CAM0 = () => (xRest + 1500) / .8, cam1 = t => CAM0() + 250 * (t - T(N0)) + salto(t);
const hora = t => { const n = t / NEG; return n < N0 ? 0 + .0 * n : n < 16.5 ? 1 : n < 18 ? 1 + (n - 16.5) / 1.5 : n < 21.5 ? 2 : n < 23.5 ? 2 + (n - 21.5) / 2 : 3; };
function placa(s, x, y, tam, e) { if (e <= 0) return; g.font = `700 ${tam}px Fredoka`; const w = Math.max(96, Math.ceil(g.measureText(s).width) + 40), h = tam + 16; g.save(); g.translate(px(x), px(y)); g.scale(e, e); nueve('placa', -w / 2, -h / 2, w, h, 20, 1); texto(s, 0, 1, tam, { borde: 0, color: '#ffe9b8' }); g.restore(); }
function desfileGente(t, h, letras) {
  const cam = cam1(t), s0 = salto(t);
  GRUPOS.forEach((q, i) => {
    const off = i * PASO - s0; if (Math.abs(off) > 1500) return; const nu = i >= 7, s = nu ? 3 : 2, sep = nu ? 350 : 256, piso = nu ? 588 : 590, t0 = inicioG(i);
    q.forEach((id, j) => {
      const x = 640 + (j - (q.length - 1) / 2) * sep + off, k = D.ids.indexOf(id);
      if (x < -260 || x > W + 260) return;
      if (!letras) { sombra(x, piso - 2, 34 * s, 5 * s, .5); gente(k, Math.floor(t * 8 + j * 1.0) % 4, h, x, piso, s); return; }
      const cie = i === 8 ? 1 : 1 - dentro((t - t0 - .74) / .11), e = cie * rebote((t - t0 - .10 - j * .045) / .2); placa(D.nombres[k], x, 614, nu ? 30 : 25, e);
      if (nu) { const e2 = cie * rebote((t - t0 - .2 - j * .07) / .22); if (e2 > 0) { g.save(); g.translate(px(x), 212); g.rotate(-.05 + .02 * Math.sin(t * 9 + j)); g.scale(e2, e2); g.drawImage(I.cinta, 0, 0, 40, 32, -112, -32, 80, 64); g.drawImage(I.cinta, 60, 0, 32, 32, -32, -32, 64, 64); g.drawImage(I.cinta, 260, 0, 40, 32, 32, -32, 80, 64); texto('¡NUEVO!', 0, -3, 32, { borde: 7, dorado: 1 }); g.restore(); } }
    });
  });
}
function conHora(t, fn) {                         // mezcla las dos horas vecinas
  const p = hora(t), a = Math.floor(p), k = p - a; fn(a);
  if (k > .01) { const m = g; const b = m === ayudaB ? ayudaA : ayudaB; g = b; fn(a + 1); g = m; g.save(); g.globalAlpha = k; g.setTransform(1, 0, 0, 1, 0, 0); g.drawImage(b.canvas, 0, 0); g.restore(); }
}
function mundo(t) { conHora(t, h => { ciudad(t, cam1(t), h); desfileGente(t, h, false); flores(cam1(t), h); }); }
function desfile(t) {
  const v = Math.abs(salto(t + .008) - salto(t - .008)) / .016, N = v > 900 ? 6 : 1;
  if (N === 1) mundo(t); else { const m = g; for (let i = 0; i < N; i++) { g = ayudaA; mundo(t + (i / (N - 1) - .5) * .018); g = m; g.save(); g.setTransform(1, 0, 0, 1, 0, 0); g.globalAlpha = 1 / (i + 1); g.drawImage(ayudaA.canvas, 0, 0); g.restore(); } }
  desfileGente(t, 1, true); golpeLuz(t, T(N0), .16, .5);
}

// ---------- 1. portada sobre la ciudad ----------
function portada(t) {
  const fin = T(4), z = dentro((t - 1.5) / .5), cam = (xRest - 640) / .8 - 330 * (1 - fuera(t / 1.7));
  g.save(); const e = 1 + z * 5.2; g.translate(mez(640, 648, z), mez(360, 372, z)); g.scale(e, e); g.translate(-mez(640, 617, z), -372 + mez(12, 0, z)); ciudad(t, cam, 0, autosPortada); flores(cam, 0); g.restore();
  const s = lim(1 - (t - 1.42) / .3) , y = 268 - dentro((t - 1.42) / .3) * 620, k = rebote(t / .42);
  if (s > 0 && t > 0) { const q = 1.24 * k * (1 + .02 * Math.sin(Math.max(0, t - .42) * Math.PI * 4)); g.save(); g.globalAlpha = .35 * lim(k); g.translate(640, y + 14); g.scale(q, q); g.filter = 'brightness(0)'; g.imageSmoothingEnabled = true; g.drawImage(I.logo, -245, -168); g.restore(); img('logo', 640, y, q, { c: 1, liso: 1, giro: -.10 * (1 - lim(k)) }); }
  if (z > .8) { g.save(); g.globalAlpha = (z - .8) * 5; g.fillStyle = '#2a140a'; g.fillRect(0, 0, W, H); g.restore(); }
}

// ---------- 2. restaurante ----------
const chef = (id, fila, f, x, y, s = 2) => g.drawImage(I['chef_' + id], (f % 4) * 128, fila * 128, 128, 128, px(x - 64 * s), px(y - 126 * s), 128 * s, 128 * s);
function vapor(x, y, t, sem) { for (let i = 0; i < 4; i++) { const k = mod(t * 1.1 + i / 4 + sem, 1); img('fx_polvo', x + Math.sin(k * 5 + i * 2) * 14, y - k * 120, .7 + k * .6, { sx: 96 * Math.min(4, Math.floor(k * 5)), sw: 96, c: 1, a: .55 * (1 - k) }); } }
function cocina(t) {
  const u = t - T(4), cx = 96 + 150 * suave(u / 1.6); g.save(); empuje(t, T(4), .12);
  g.drawImage(I.cocina, px(-cx), -6);
  const f = Math.floor(t * 8), y = -6;
  for (const [id, x, yy, d] of [['millaray', 782, 368, 1], ['seba', 528, 430, 0], ['zack', 1196, 396, 2]]) { chef(id, 8, f + d, x - cx, yy + y); }
  // el mesón y los artefactos tapan los pies: se vuelve a dibujar su franja
  for (const [a, b, w, h] of [[0, 386, 1840, 344], [668, 318, 228, 80], [974, 347, 448, 50], [932, 292, 74, 90]]) g.drawImage(I.cocina, a, b, w, h, px(a - cx), b - 6, w, h);
  vapor(320 - cx, 340, t, 0); vapor(1040 - cx, 390, t, .4); vapor(1230 - cx, 390, t, .7);
  const fg = t - T(6); if (fg > 0 && fg < .5) for (let i = 0; i < 3; i++) img('fx_fuego', 1010 + i * 92 - cx, 440 - 76 * fuera(fg / .1) * (1 - dentro(fg / .5)), 1.25, { sx: 96 * (Math.floor(t * 14 + i * 2) % 6), sw: 96, c: 1, a: 1 - dentro(fg / .5) });
  g.restore();
  const p = t - T(5.5); if (p > 0) { const e = rebote(p / .22), yb = 250 - 14 * Math.sin(p * 6); for (let i = 0; i < 5; i++) img('fx_estrella', 764 + Math.cos(i * 1.26 + p) * 150, yb + Math.sin(i * 1.26 + p) * 118, 2, { sx: 27 * (Math.floor(t * 9 + i) % 4), sw: 27, c: 1, a: lim(p * 5) }); img('cazuela', 764, yb, Math.max(.01, 3 * e), { c: 1 }); }
  golpeLuz(t, T(4), .2, .5);
}
const sentado = (id, fila, f, x, y) => g.drawImage(I['mesa_' + id], (f % 4) * 128, fila * 128, 128, 128, px(x - 128), px(y - 252), 256, 256);
const MONEDAS = Array.from({ length: 34 }, (_, i) => ({ n: ['moneda_500', 'moneda_100', 'billete_10000', 'moneda_10', 'moneda_50', 'billete_5000', 'moneda_500', 'billete_1000'][i % 8], a: -Math.PI / 2 + (azar(i + 40) - .5) * 2.7, v: 520 + azar(i + 80) * 620, r: (azar(i + 120) - .5) * 9, d: azar(i + 160) * .14 }));
function lluvia(t, x, y, cant = 34) { for (const m of MONEDAS.slice(0, cant)) { const u = t - m.d; if (u < 0) continue; const b = m.n[0] === 'b', gir = b ? Math.sin(u * 9 + m.v) * .5 : 0, an = b ? 1 : Math.abs(Math.cos(u * m.r * 1.4)) * .85 + .15; g.save(); g.translate(px(x + Math.cos(m.a) * m.v * u), px(y + Math.sin(m.a) * m.v * u + 980 * u * u * (b ? .55 : 1))); g.rotate(gir); g.scale(an * (b ? .62 : .74), b ? .62 : .74); g.imageSmoothingEnabled = true; const q = I[m.n]; g.drawImage(q, -q.width / 2, -q.height / 2); g.restore(); } }
function comedor(t) {
  const u = t - T(7), z = suave((t - T(8.7)) / .3); g.save(); empuje(t, T(7), .08); g.translate(-150 * z, 0);
  for (let x = -192; x < W + 200; x += 192) for (let y = 188; y < H; y += 192) g.drawImage(I.piso_comedor, x, y, 192, 192);
  for (let x = -192; x < W + 200; x += 192) g.drawImage(I.muro, x, -4, 192, 192);
  g.fillStyle = 'rgba(20,8,4,.35)'; g.fillRect(-200, 188, W + 400, 10); g.fillStyle = 'rgba(20,8,4,.18)'; g.fillRect(-200, 198, W + 400, 12);
  for (const x of [130, 560, 990]) img('ventana', x, 56, 7);
  img('buganvilia', 318, 116, 4); img('buganvilia', 760, 116, 4); img('buganvilia', 1190, 116, 4);
  const f = Math.floor(t * 6), mesas = [[330, 560, 'conny', 'mario'], [900, 500, 'dafne', 'rafa']];
  const yM = mez(330, 420, fuera(u / .7)); sombra(628, yM - 2, 52, 9, .4); chef('camilo', 14, Math.floor(t * 7), 628, yM);
  for (const [x, y, a, b] of mesas) {
    for (const l of [-1, 1]) { g.save(); g.translate(px(x + l * 150), y - 6); g.scale(-l, 1); g.drawImage(I.silla, -48, -96, 96, 96); g.restore(); }
    sentado(a, 11, f, x - 142, y + 4); sentado(b, 10, f + 1, x + 142, y + 4);
    g.drawImage(I.mesa, px(x - 128), y - 232 + 20, 256, 256);
    const e = rebote((u - .28) / .2); if (e > 0) { img('cazuela', x - 52, y - 150, e, { c: 1 }); img('pastel', x + 52, y - 150, e, { c: 1 }); vapor(x - 52, y - 172, t, .2); vapor(x + 52, y - 172, t, .6); }
  }
  g.restore();
  const b = t - T(9) + .12; if (b > 0) boleta(t, b);
  golpeLuz(t, T(7), .14, .4);
}
function boleta(t, b) {
  const x = mez(1560, 860, rebote(b / .34)), y = 356, s = 2; g.save(); temblor(t, T(10), 10);
  g.save(); g.translate(x, y); g.rotate(.035); g.save(); g.globalAlpha = .35; g.fillStyle = '#1a0c06'; g.fillRect(-196, -246, 404, 520); g.restore(); g.translate(-210, -264); img('boleta', 0, 0, s);
  const V = '#2c6b4a', Az = '#28388f', L = (q, xx, yy, tam, o) => texto(q, (xx + (o.al === 'right' ? -1 : 6)) * s, yy * s, tam, Object.assign({ borde: 0, al: 'left' }, o));
  L('VILLA DEL CHEF', 15, 42, 24, { color: V }); L('Boleta de venta', 15, 56, 15, { color: V }); L('N° 0297', 156, 51, 21, { color: '#c8453a', al: 'center' });
  const lin = [['Cliente', 'Conny y Mario', 80, 0], ['Cazuela', '$6.500', 100, 1], ['Pastel de choclo', '$5.900', 119, 1], ['Propina', '$1.200', 155, 1]];
  lin.forEach(([a, c, yy, der], i) => { const k = lim((b - .16 - i * .07) / .12); if (k <= 0) return; g.save(); g.beginPath(); g.rect(0, yy * s - 26, 420 * k, 52); g.clip(); if (i === 1 || i === 2) L(a, 17, yy, 31, { color: Az, letra: 'Caveat' }); else L(a, 15, yy, 17, { color: V }); if (der) L(c, 185, yy, 31, { color: Az, letra: 'Caveat', al: 'right' }); else L(c, 56, yy, 33, { color: Az, letra: 'Caveat' }); g.restore(); });
  L('TOTAL', 78, 194, 20, { color: V }); if (b > .45) L('$13.600', 180, 194, 38, { color: Az, letra: 'Caveat', al: 'right' });
  const p = t - T(10); if (p > -.07) { const e = p < 0 ? mez(3.4, 1, 1 + p / .07) : 1; img('pagado', 92 * s, 226 * s, 3 * e, { c: 1, giro: -.16, a: lim(1 + p / .07) }); }
  g.restore(); g.restore();
  if (p > 0) { lluvia(p, 640, 470); const e = rebote(p / .2); texto('+$13.600', 330, 170 - 40 * fuera(p / .5), 78, { e, dorado: 1 }); }
}

// ---------- 3. lo nuevo, a golpes ----------
const cuadro = (n, c, k) => { const i = String(Math.max(1, Math.min(c, 1 + Math.floor(k)))).padStart(2, '0'); g.save(); g.imageSmoothingEnabled = true; g.drawImage(I[`p_${n}_${i}`], 0, 0, W, H); g.restore(); };
const margen = () => { g.translate(640, 360); g.scale(1.05, 1.05); g.translate(-640, -360); };   // para que el temblor no destape el borde
function pelea(t) {
  const a = t - T(29);
  if (a < .5) { g.save(); cuadro('vs', 36, a * 70); g.restore(); golpeLuz(t, T(29), .12, .5); }
  else if (a < 1) { g.save(); temblor(t, T(30) + .1, 12); margen(); empuje(t, T(30), .10); cuadro('golpe', 21, (a - .5) * 30 + 2); g.restore(); }
  else { const f = (a - 1) * 34 + 2; cuadro('ko', 25, f); g.save(); temblor(t, T(31) + .1, 12, .4); cuadro('ko', 25, f); g.restore(); }
}
// conecta 3: se busca de antemano un tablero cuya jugada arme cadenas (también en diagonal)
let JUEGO = null; const L7 = 7;
function lineas(b) { const s = new Set(); for (let y = 0; y < L7; y++) for (let x = 0; x < L7; x++) for (const [dx, dy] of [[1, 0], [0, 1], [1, 1], [1, -1]]) { const v = b[y][x]; if (v < 0) continue; let n = 1; while (y + dy * n >= 0 && y + dy * n < L7 && x + dx * n < L7 && b[y + dy * n][x + dx * n] === v) n++; if (n >= 3) for (let i = 0; i < n; i++) s.add((y + dy * i) * L7 + x + dx * i); } return s; }
function haceJuego() {
  for (let sem = 1; sem < 60000 && !JUEGO; sem++) {
    let c = sem * 1000; const r = () => Math.floor(azar(c++) * 7), b = Array.from({ length: L7 }, () => Array.from({ length: L7 }, r));
    if (lineas(b).size) continue;
    for (let y = 1; y < 6 && !JUEGO; y++) for (let x = 1; x < 5 && !JUEGO; x++) {
      const q = b.map(f => f.slice()); [q[y][x], q[y][x + 1]] = [q[y][x + 1], q[y][x]]; if (lineas(q).size < 4) continue;
      const pasos = []; let z = q.map(f => f.slice()), m;
      while ((m = lineas(z)).size && pasos.length < 6) { const caen = [], n = z.map(f => f.slice()); for (let cx = 0; cx < L7; cx++) { let d = L7 - 1; for (let cy = L7 - 1; cy >= 0; cy--) if (!m.has(cy * L7 + cx)) { n[d][cx] = z[cy][cx]; caen.push([cx, d, cy]); d--; } let k = 1; while (d >= 0) { n[d][cx] = r(); caen.push([cx, d, -k]); k++; d--; } } pasos.push({ antes: z, m, n, caen }); z = n; }
      if (pasos.length === 2 || pasos.length === 3) JUEGO = { b, q, x, y, pasos, z };
    }
  }
}
function conecta(t) {
  const u = t - T(32), P = 72, bx = 175, by = 108, M = 26; g.save(); empuje(t, T(32), .1);
  g.drawImage(I.fondo_cocina, -160, -20); g.fillStyle = 'rgba(20,8,10,.35)'; g.fillRect(0, 0, W, H);
  nueve('marco_tablero', bx - M, by - M, P * 7 + M * 2, P * 7 + M * 2, 24, 1);
  for (let y = 0; y < 7; y++) for (let x = 0; x < 7; x++) { g.fillStyle = '#e9cf9d'; g.fillRect(bx + x * P + 1, by + y * P + 1, P - 2, P - 2); g.save(); g.globalCompositeOperation = 'source-over'; nueve('casilla', bx + x * P + 1, by + y * P + 1, P - 2, P - 2, 5, 2); g.globalAlpha = .55; g.fillStyle = (x + y) % 2 ? '#ecd0a0' : '#f7e6c4'; g.fillRect(bx + x * P + 9, by + y * P + 9, P - 18, P - 18); g.restore(); }
  const F = (v, x, y, e = 1) => { if (y < -.95) return; img('ficha_' + v, bx + (x + .5) * P, by + (y + .5) * P, e, { c: 1 }); };
  g.save(); g.beginPath(); g.rect(bx, by, P * 7, P * 7); g.clip();
  const J = JUEGO, S0 = .10, S1 = .24, CI = J.pasos.length === 2 ? .36 : .25;
  if (u < S1) { const k = suave((u - S0) / (S1 - S0)); for (let y = 0; y < 7; y++) for (let x = 0; x < 7; x++) { let xx = x; if (y === J.y && x === J.x) xx += k; if (y === J.y && x === J.x + 1) xx -= k; F(J.b[y][x], xx, y, (y === J.y && (x === J.x || x === J.x + 1)) ? 1.12 : 1); } }
  else { const i = Math.min(J.pasos.length - 1, Math.floor((u - S1) / CI)), w = (u - S1 - i * CI) / CI, p = J.pasos[i];
    if (w < .5) { for (let y = 0; y < 7; y++) for (let x = 0; x < 7; x++) if (!p.m.has(y * 7 + x)) F(p.antes[y][x], x, y); else { F(p.antes[y][x], x, y, Math.max(.01, 1.15 * (1 - w * 2.2))); img('fx_golpe', bx + (x + .5) * P, by + (y + .5) * P, 1, { sx: 112 * Math.min(4, Math.floor(w * 10)), sw: 112, c: 1 }); } }
    else { const k = Math.min(1, (w - .5) / .42); for (const [x, y, de] of p.caen) F(p.n[y][x], x, mez(de, y, de === y ? 1 : k * k)); } }
  g.restore();
  // el chef que juega y la plata que va sumando
  sombra(955, 632, 104, 14, .5); chef('valentin', 15, Math.floor(t * 8), 955, 634, 3);
  if (u > S1) { const n = Math.min(J.pasos.length, 1 + Math.floor((u - S1) / CI)), q = u - S1 - (n - 1) * CI; texto(['+$3.050', '+$9.200', '+$21.260'][n - 1], 955, 196, 64, { e: rebote(q / .14), dorado: 1 }); if (n > 1) texto('¡Cadena x' + n + '!', 955, 134, 38, { e: rebote(q / .14) }); }
  g.restore(); golpeLuz(t, T(32), .14, .45);
}
// pool: simulación simple del saque, calculada una sola vez
const POOL = [];
function hacePool() {
  const b = [{ n: 0, x: 188, y: 162, vx: 0, vy: 0, r: 0 }], orden = [1, 9, 2, 10, 8, 3, 11, 4, 12, 5, 13, 6, 14, 7, 15]; let k = 0;
  for (let c = 0; c < 5; c++) for (let f = 0; f <= c; f++) b.push({ n: orden[k], x: 440 + c * 14.4 + azar(k) * .15, y: 160 + (f - c / 2) * 16.6, vx: 0, vy: 0, r: k * 3, k: k++ });
  const tr = [[51, 47], [320, 42], [589, 47], [51, 273], [320, 278], [589, 273]], dt = 1 / 960;
  for (let i = 0; i <= 30 * 1.2; i++) { POOL.push(b.map(o => [o.n, o.x, o.y, o.r, o.f || 0])); if (i === 7) { b[0].vx = 2700; b[0].vy = -40; }
    for (let p = 0; p < 32; p++) { for (const o of b) { if (o.f) continue; o.x += o.vx * dt; o.y += o.vy * dt; const v = Math.hypot(o.vx, o.vy); o.r += v * dt / 3.1; const q = Math.max(0, v - 150 * dt) / (v || 1); o.vx *= q; o.vy *= q;
        if (tr.some(z => Math.hypot(z[0] - o.x, z[1] - o.y) < 17)) { o.f = 1; continue; }
        const cerca = tr.some(z => Math.hypot(z[0] - o.x, z[1] - o.y) < 24); if (!cerca) { if (o.x < 64) { o.x = 64; o.vx = Math.abs(o.vx) * .8; } if (o.x > 576) { o.x = 576; o.vx = -Math.abs(o.vx) * .8; } if (o.y < 60) { o.y = 60; o.vy = Math.abs(o.vy) * .8; } if (o.y > 260) { o.y = 260; o.vy = -Math.abs(o.vy) * .8; } } }
      for (let i1 = 0; i1 < 16; i1++) for (let i2 = i1 + 1; i2 < 16; i2++) { const a = b[i1], c = b[i2]; if (a.f || c.f) continue; const dx = c.x - a.x, dy = c.y - a.y, d = Math.hypot(dx, dy); if (d < 16 && d > 0) { const nx = dx / d, ny = dy / d, s = (16 - d) / 2; a.x -= nx * s; a.y -= ny * s; c.x += nx * s; c.y += ny * s; const v = (a.vx - c.vx) * nx + (a.vy - c.vy) * ny; if (v > 0) { a.vx -= v * nx * .97; a.vy -= v * ny * .97; c.vx += v * nx * .97; c.vy += v * ny * .97; } } } } }
}
function pool(t) {
  const u = t - T(34), i = lim(Math.floor(u * 30 + .001), 0, POOL.length - 1), y0 = 40; g.save(); temblor(t, T(34) + .36, 7, .2); g.translate(640, 360); g.scale(1.024, 1.024); g.translate(-640, -360); empuje(t, T(34), .1);
  g.drawImage(I.pool_fondo, 0, 0, W, H); g.drawImage(I.pool_mesa, 0, y0, 1280, 640);
  for (const [n, x, y, r, f] of POOL[i]) if (!f) g.drawImage(I.pool_sombra, px(x * 2 - 16), px(y * 2 + y0 - 4), 40, 24);
  for (const [n, x, y, r, f] of POOL[i]) if (!f) g.drawImage(I.pool_bolas, n * 18, (Math.floor(r) % 16) * 18, 18, 18, px(x * 2 - 18), px(y * 2 + y0 - 18), 36, 36);
  const c = u < .15 ? 20 + 34 * suave(u / .14) : 54 - 50 * lim((u - .15) / .08); if (u < .55) img('pool_taco', (188 - c - 8) * 2 - 440 + 0, 162 * 2 + y0 - 9 + c * 0, 2, { a: lim((.55 - u) / .15) });
  if (u > .235 && u < .4) img('fx_golpe', 188 * 2, 162 * 2 + y0, 1, { sx: 112 * Math.min(4, Math.floor((u - .235) * 30)), sw: 112, c: 1 });
  if (u > .36 && u < .54) img('fx_fuerte', 446 * 2, 160 * 2 + y0, 2, { sx: 112 * Math.min(4, Math.floor((u - .36) * 30)), sw: 112, c: 1 });
  const e = rebote((u - .5) / .18); if (e > 0) texto('¡BUEN SAQUE!', 400, 330, 78, { e, giro: -.05, dorado: 1 });
  g.restore(); golpeLuz(t, T(34), .14, .45);
}
function casino(t) {
  const u = t - T(36), X = 300, Y = 74, s = 2; g.save(); temblor(t, T(37) + .1, 6, .3); empuje(t, T(36), .1); g.drawImage(I.casino_fondo, -80, -45, 1440, 810);
  const vx = X + 80 * s, vy = Y + 60 * s, vw = 180 * s, vh = 146 * s;
  g.fillStyle = '#f8ecd0'; g.fillRect(vx, vy, vw, vh);
  const fin = [.30, .42, .54], gana = u > .56;
  g.save(); g.beginPath(); g.rect(vx, vy, vw, vh); g.clip();
  for (let c = 0; c < 3; c++) { const cx = vx + vw * (c + .5) / 3, q = lim(u / fin[c]), giro = (1 - q) * (2100 * fin[c]) - (q >= 1 ? 26 * Math.exp(-(u - fin[c]) * 16) * Math.cos((u - fin[c]) * 40) : 0), sep = 134;
    for (let k = -2; k < 3; k++) { const i = Math.floor(giro / sep) + k, y = vy + vh / 2 - (giro - (Math.floor(giro / sep) + 0) * sep) - 0 + (-k) * sep * -1, v = i === 0 ? 0 : mod(i * 5 + c * 3 + 2, 6) + 1; if (gana && k === 0) { const l = .5 + .5 * Math.sin(u * 26); g.fillStyle = `rgba(255,196,64,${.35 + .35 * l})`; g.fillRect(cx - vw / 6 + 5, vy + vh / 2 - 66, vw / 3 - 10, 132); } img('ficha_' + v, cx, y, 2 * (gana && k === 0 ? 1.05 + .05 * Math.sin(u * 20) : 1), { c: 1 }); } }
  g.fillStyle = 'rgba(60,30,10,.22)'; g.fillRect(vx + vw / 3 - 2, vy, 4, vh); g.fillRect(vx + vw * 2 / 3 - 2, vy, 4, vh); const q1 = g.createLinearGradient(0, vy, 0, vy + vh); q1.addColorStop(0, 'rgba(60,20,10,.55)'); q1.addColorStop(.2, 'rgba(60,20,10,0)'); q1.addColorStop(.8, 'rgba(60,20,10,0)'); q1.addColorStop(1, 'rgba(60,20,10,.55)'); g.fillStyle = q1; g.fillRect(vx, vy, vw, vh);
  g.restore();
  g.drawImage(I.MAQ, X, Y, 680, 580); texto('CASINO EL PESO PERDIDO', X + 340, Y + 88, 25, { borde: 0, color: '#ffd76a' });
  const p = u > .05 && u < .32 ? 0 : 1; img('palanca_' + p, X + 672, 290, 3);
  if (gana) { lluvia(u - .56, 640, 560, 34); texto('¡TRES IGUALES!', 640, 548, 74, { e: rebote((u - .58) / .16), dorado: 1 }); }
  g.restore(); golpeLuz(t, T(36), .14, .45);
}
const APPS = ['map', 'taxi', 'shop', 'missions', 'recipebook', 'chat', 'bank', 'multiplayer', 'album', 'staff', 'messages', 'miracles'];
function telefono(t) {
  const u = t - T(38), cam = CAM0() + 9 * PASO + 2900 + u * 250; g.save(); empuje(t, T(38), .1); ciudad(t, cam, 3); g.fillStyle = 'rgba(8,8,26,.30)'; g.fillRect(0, 0, W, H);
  // el taxi que uno pide llega y frena en la vereda
  const x = mez(-420, 96, fuera((u - .05) / .5)), n = 'taxi_' + (u < .55 ? Math.floor(t * 16) % 4 : 0); sombra(x + 144, 636, 150, 12, .55); pieza(n, 1, x, 640, 4); img('halo', x + 330, 580, 2, { c: 1, modo: 'lighter', a: .6 });
  const y = mez(820, 0, rebote(u / .32)); g.save(); g.translate(640, 350 + y); g.rotate(-.04 + .015 * Math.sin(t * 5)); sombra(10, 262, 190, 12, .4); img('TEL', -200, -266, 1);
  APPS.forEach((a, i) => { const e = rebote((u - .2 - i * .025) / .16); if (e > 0) img('app_' + a, -108 + (i % 3) * 108, -164 + Math.floor(i / 3) * 104 + 8, e * (1 + .05 * Math.sin(t * 8 + i)), { c: 1 }); });
  g.restore();
  const e = rebote((u - .42) / .2); if (e > 0) { g.save(); g.translate(1010, 262); g.scale(e, e); g.rotate(.03); nueve('pergamino', -170, -62, 340, 124, 16, 1); img('app_taxi', -112, 0, .84, { c: 1 }); texto('¡Tu taxi llegó!', 50, -16, 27, { borde: 0, color: '#4a2412' }); texto('Recorre la ciudad', 50, 18, 20, { borde: 0, color: '#7a4a28' }); g.restore(); }
  const e2 = rebote((u - .58) / .2); if (e2 > 0) { g.save(); g.translate(1010, 410); g.scale(e2, e2); g.rotate(-.03); nueve('pergamino', -170, -62, 340, 124, 16, 1); img('app_messages', -112, 0, .84, { c: 1 }); texto('Pedido nuevo', 50, -16, 27, { borde: 0, color: '#4a2412' }); texto('Dos completos', 50, 18, 20, { borde: 0, color: '#7a4a28' }); g.restore(); }
  g.restore(); golpeLuz(t, T(38), .14, .45);
}

// ---------- 4. todos en la plaza ----------
let FILAS = null;
function final(t) {
  const u = t - T(40); g.save(); empuje(t, T(40), .08); g.save(); g.drawImage(cielos[3], 0, -60, W, 460); cielo(3, t, 0); g.restore();
  for (const [b, x, y, n, s] of [[0, 300, 120, 'fx_golpe', 2], [.5, 960, 100, 'fx_fuerte', 3], [1, 210, 190, 'fx_fuerte', 2], [1.5, 640, 110, 'fx_golpe', 4], [1.75, 1050, 170, 'fx_golpe', 3], [2.0, 330, 100, 'fx_fuerte', 3], [2.4, 900, 90, 'fx_golpe', 2]]) { const k = (u - b) / .42; if (k > 0 && k < 1) img(n, x, y, s, { sx: 112 * Math.floor(k * 5), sw: 112, c: 1, modo: 'lighter', a: 1 - dentro(k) }); }
  g.drawImage(I.plaza_noche, -160, -28, 1600, 760);
  for (const x of [60, 396, 876, 1276]) img('halo', x, 230, 2.4, { c: 1, modo: 'lighter', a: .55 });
  FILAS.forEach((q, f) => q.forEach((id, j) => {
    const sep = 72, x = 640 + (j - (q.length - 1) / 2) * sep, piso = f ? 652 : 576, d = .04 + Math.abs(j - (q.length - 1) / 2) * .035 + (f ? 0 : .12), e = fuera((u - d) / .22); if (e <= 0) return;
    const k = D.ids.indexOf(id), sal = u > d + .22 ? Math.abs(Math.sin((u - d) * Math.PI * 2 + (j % 2) * 1.57)) * 16 : 0, y = piso + (1 - e) * 260;
    if (e > .9) sombra(x, piso - 1, 44, 7, .4 * (1 - sal / 40)); g.save(); g.globalAlpha = lim(e * 2); gente(k, 4 + (Math.floor(t * 6 + j * 1.7 + f) % 4), 4, x, y - sal, 2); g.restore();
  }));
  g.restore();
  const l = u - .25, k = rebote(l / .36); if (l > 0) { const q = .62 * k * (1 + .012 * Math.sin(l * 12.56)); img('logo', 640, 174, q, { c: 1, liso: 1 }); }
  const c = u - 1.5; if (c > -.09) { const e = c < 0 ? mez(3.2, 1, 1 + c / .09) : 1 + .035 * Math.abs(Math.sin(c * 6.28)) * lim(1.4 - c); g.save(); temblor(t, T(43), 12); texto('¡A COCINAR!', 640, 270, 88, { e, a: lim(1 + c / .09), dorado: 1 }); g.restore(); golpeLuz(t, T(43), .18, .55); }
  golpeLuz(t, T(40), .18, .6);
  const n = lim((t - 22.55) / .4); if (n > 0) { g.save(); g.globalAlpha = n; g.fillStyle = '#000'; g.fillRect(0, 0, W, H); g.restore(); }
}

const ESCENAS = [[0, portada], [4, cocina], [7, comedor], [11, desfile], [29, pelea], [32, conecta], [34, pool], [36, casino], [38, telefono], [40, final]];
function dibuja(t) {
  t = lim(t, 0, DUR - .001); g = principal; g.setTransform(K, 0, 0, K, 0, 0); g.globalAlpha = 1; g.globalCompositeOperation = 'source-over'; g.imageSmoothingEnabled = false; g.fillStyle = '#000'; g.fillRect(0, 0, W, H);
  let f = portada; for (const [n, q] of ESCENAS) if (t >= T(n) - .0005) f = q; g.save(); f(t); g.restore();
}

// ---------- carga ----------
const NOMBRES = window.INTRO_IMAGENES;
const carga = (n, r) => new Promise((ok, mal) => { const m = new Image(); m.onload = () => m.decode().then(() => { I[n] = m; ok(); }, () => { I[n] = m; ok(); }); m.onerror = () => mal(new Error('no carga ' + r)); m.src = r; });
D = window.INTRO_DATOS;
const listo = Promise.all([...NOMBRES.map(([n, r]) => carga(n, r)), document.fonts.load('700 40px Fredoka'), document.fonts.load('700 40px Caveat')]).then(() => {
  haceCielos(); haceCuadra(); haceJuego(); hacePool();
  // máquina con la ventana calada y teléfono sin deformar
  const m = document.createElement('canvas'); m.width = 340; m.height = 290; const x = m.getContext('2d'); x.drawImage(I.maquina, 0, 0); const d = x.getImageData(0, 0, 340, 290); for (let b = 61; b < 206; b++) for (let a = 81; a < 260; a++) d.data[(b * 340 + a) * 4 + 3] = 0; x.putImageData(d, 0, 0); I.MAQ = m;
  const c = document.createElement('canvas'); c.width = 400; c.height = 532; const y = c.getContext('2d'); y.imageSmoothingEnabled = false; const o = I.telefono, B = 30, s = 2, X = [0, B, 180 - B, 180], Y = [0, B, 240 - B, 240], PX = [0, 60, 340, 400], PY = [0, 60, 472, 532]; for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) y.drawImage(o, X[i], Y[j], X[i + 1] - X[i], Y[j + 1] - Y[j], PX[i], PY[j], PX[i + 1] - PX[i], PY[j + 1] - PY[j]); I.TEL = c;
  const resto = D.ids.filter(i => !NUEVOS.includes(i)); const fr = resto.slice(0, 10); fr.splice(5, 0, ...NUEVOS); FILAS = [resto.slice(10), fr];
  if (!JUEGO) console.error('sin tablero'); window.INTRO_DIBUJA = dibuja; dibuja(window.__t0 || 0);
});
window.__hf = window.__hf || {}; window.__hf.buildReady = window.__hf.buildReady || {}; window.__hf.buildReady.intro = listo;
window.addEventListener('hf-seek', e => { window.__t0 = e.detail.time; if (window.INTRO_DIBUJA) window.INTRO_DIBUJA(e.detail.time); else if (e.detail.waitUntil) e.detail.waitUntil(listo.then(() => dibuja(e.detail.time))); });
window.INTRO_LISTO = listo;
})();
