'use strict';

(function () {
  const raiz = document.getElementById('rendimiento');
  if (!raiz) return;

  const NOMBRES = { ESTABLE: 'Todo bien', CARGADO: 'Con carga', CRITICO: 'Al límite' };
  let turno = null;
  let ultimos = [];

  const el = (id) => document.getElementById(id);
  const esNumero = (v) => typeof v === 'number' && isFinite(v);
  const numero = (v, decimales) => v.toLocaleString('es-CL', { maximumFractionDigits: decimales || 0 });

  function texto(id, valor) {
    el(id).textContent = valor === null || valor === undefined ? 'No disponible' : valor;
  }

  function porcentaje(clave, valor) {
    texto('r-' + clave, esNumero(valor) ? numero(valor) + ' %' : null);
    const barra = el('b-' + clave);
    barra.style.width = (esNumero(valor) ? Math.min(100, Math.max(0, valor)) : 0) + '%';
    barra.className = valor >= 90 ? 'alto' : valor >= 70 ? 'medio' : '';
  }

  function dibujar() {
    const lienzo = el('r-grafico');
    const escala = window.devicePixelRatio || 1;
    const ancho = lienzo.clientWidth;
    const alto = lienzo.clientHeight;
    if (!ancho || !alto) return;
    lienzo.width = ancho * escala;
    lienzo.height = alto * escala;
    const c = lienzo.getContext('2d');
    c.scale(escala, escala);

    const maximo = Math.max(1, ...ultimos);
    const paso = ancho / Math.max(1, ultimos.length);
    const base = alto - 20;
    c.fillStyle = '#C26A4A';
    ultimos.forEach((v, i) => {
      const h = (v / maximo) * (base - 8);
      if (v > 0) c.fillRect(i * paso + 1, base - Math.max(2, h), Math.max(1, paso - 2), Math.max(2, h));
    });
    c.fillStyle = '#5B4B33';
    c.fillRect(0, base, ancho, 1);
    c.font = '12px system-ui, sans-serif';
    c.textBaseline = 'bottom';
    c.fillText('hace 1 hora', 0, alto);
    c.textAlign = 'right';
    c.fillText('ahora', ancho, alto);
  }

  function mostrar(d) {
    const estado = el('r-estado');
    estado.textContent = NOMBRES[d.estado] || 'Sin datos';
    estado.className = 'rend-estado ' + String(d.estado || '').toLowerCase();

    porcentaje('cpu', d.cpu);
    porcentaje('ram', d.ram ? d.ram.porcentaje : null);
    porcentaje('disco', d.disco ? d.disco.porcentaje : null);
    el('d-ram').textContent = d.ram ? numero(d.ram.usado_mb / 1024, 1) + ' de ' + numero(d.ram.total_mb / 1024, 1) + ' GB en uso' : '';
    el('d-disco').textContent = d.disco ? 'Quedan ' + numero(d.disco.libre_gb) + ' GB libres' : '';

    const hubo = d.solicitudes_hora > 0;
    texto('r-p95', hubo ? numero(d.ms_p95) + ' ms' : 'Sin pedidos');
    el('d-p95').textContent = hubo ? '95 de cada 100 tardan menos que eso. Promedio: ' + numero(d.ms_medio) + ' ms.' : '';
    texto('r-segundo', numero(d.por_segundo, 1) + ' por segundo');
    el('d-segundo').textContent = numero(d.solicitudes_hora) + ' en la última hora';
    texto('r-errores', numero(d.errores_hora));
    el('d-errores').textContent = numero(d.porcentaje_errores, 2) + ' % en la última hora. Rechazados por ir muy rápido: ' + numero(d.rechazos_hora);
    texto('r-activos', esNumero(d.activos) ? numero(d.activos) : null);
    texto('r-salas', esNumero(d.salas) ? numero(d.salas) : null);
    texto('r-base', esNumero(d.base_mb) ? numero(d.base_mb, 1) + ' MB' : null);
    el('d-respaldo').textContent = d.respaldo
      ? 'Último respaldo: ' + new Date(d.respaldo).toLocaleString('es-CL', { dateStyle: 'short', timeStyle: 'short' })
      : 'Todavía no hay respaldos.';

    ultimos = Array.isArray(d.minutos) ? d.minutos : [];
    el('d-grafico').textContent = hubo ? 'El minuto más ocupado tuvo ' + numero(Math.max(...ultimos)) + ' pedidos.' : 'Sin pedidos en la última hora.';
    dibujar();
  }

  function pedir() {
    fetch(raiz.dataset.url, { credentials: 'same-origin' })
      .then((r) => {
        if (!r.ok) throw new Error(r.status);
        return r.json();
      })
      .then(mostrar)
      .catch(() => {
        const estado = el('r-estado');
        estado.textContent = 'No responde';
        estado.className = 'rend-estado critico';
      });
  }

  function revisarVisible() {
    clearInterval(turno);
    if (document.hidden) return;
    pedir();
    turno = setInterval(pedir, 5000);
  }

  document.addEventListener('visibilitychange', revisarVisible);
  window.addEventListener('resize', dibujar);
  revisarVisible();
})();
