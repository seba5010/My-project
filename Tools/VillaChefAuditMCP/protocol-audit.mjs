#!/usr/bin/env node
import { spawn } from "node:child_process";
import { createInterface } from "node:readline";
import { promises as fs } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, "../..");
const stamp = new Date().toISOString().slice(0, 10).replaceAll("-", "");
const evidenceRoot = path.join(root, "Assets", "_Projet", "Documentation", "QA", "UAT", stamp, `MCP_Completo_${stamp}`);
const server = spawn(process.execPath, [path.join(here, "server.mjs")], { cwd: root, stdio: ["pipe", "pipe", "inherit"] });
const lines = createInterface({ input: server.stdout, crlfDelay: Infinity });
const pending = new Map();
let nextId = 1;

lines.on("line", line => {
  try {
    const message = JSON.parse(line);
    const waiter = pending.get(message.id);
    if (waiter) { pending.delete(message.id); waiter.resolve(message); }
  } catch (error) { process.stderr.write(`Respuesta MCP invalida: ${error.message}\n`); }
});

function rpc(method, params = {}, timeoutMs = 180_000) {
  const id = nextId++;
  return new Promise((resolve, reject) => {
    const timer = setTimeout(() => { pending.delete(id); reject(new Error(`Timeout MCP en ${method}`)); }, timeoutMs);
    pending.set(id, { resolve: value => { clearTimeout(timer); resolve(value); }, reject });
    server.stdin.write(`${JSON.stringify({ jsonrpc: "2.0", id, method, params })}\n`);
  });
}

async function call(name, args = {}) {
  const response = await rpc("tools/call", { name, arguments: args });
  if (response.error) throw new Error(response.error.message);
  const text = response.result?.content?.find(item => item.type === "text")?.text;
  return { payload: text ? JSON.parse(text) : {}, isError: response.result?.isError === true };
}

const allCases = [
  [1, "caso_01_main_menu.png", "Menu principal", [], "01_MainMenu"],
  [2, "caso_02_hud_pausa.png", "HUD y pausa", [["close_overlays"]]],
  [3, "caso_03_modal_pausa.png", "Modal de pausa", [["toggle_pause"]]],
  [4, "caso_04_frenesi_banner.png", "Banner frenesi", [["toggle_pause"], ["open_restaurant"], ["trigger_frenzy", "", 30]]],
  [5, "caso_05_escala_cocina.png", "Escala cocina", [["end_frenzy"], ["focus_object", "Kitchen", 3]]],
  [6, "caso_06_variedad_mesas.png", "Variedad mesas", [["focus_object", "Table", 5]]],
  [7, "caso_07_puerta_proximidad.png", "Puerta principal", [["close_overlays"], ["open_restaurant"], ["focus_object", "Entrance_DoubleDoors", 3], ["spawn_customer"], ["stage_customer_at_door"], ["wait", "", 0.75]]],
  [8, "caso_08_tutorial_dialogo_flecha.png", "Tutorial", [["show_tutorial"]]],
  [9, "caso_09_plaza_mistral.png", "Plaza Mistral", [["hide_tutorial"], ["focus_object", "Town_Road_Calle_SanMartin", 5]]],
  [10, "caso_10_hitos_vicuna.png", "Hitos Vicuna", [["focus_object", "Town_Monument_TorreBauer", 6]]],
  [11, "caso_11_ciclo_dia_noche.png", "Ciclo dia noche", [["set_world_time", "", 20.5], ["focus_object", "Town_Sidewalk_Vicuna", 6]]],
  [12, "caso_12_faroles_nocturnos.png", "Faroles nocturnos", [["set_world_time", "", 22], ["focus_object", "Town_StreetLamp_TorreBauer", 3]]],
  [13, "caso_13_peatones_plaza.png", "Peatones plaza", [["open_restaurant"], ["wait", "", 8], ["focus_object", "Town_Fountain_Mistral", 7]]],
  [14, "caso_14_pimiento_patrimonial.png", "Pimiento patrimonial", [["focus_object", "Town_PepperTree_North", 2]]],
  [15, "caso_15_telefono_interfaz.png", "Telefono", [["close_overlays"], ["toggle_phone"]]],
  [16, "caso_16_telefono_scroll.png", "Scroll telefono", [["audit_phone_scroll"]]],
  [17, "caso_17_telefono_reloj_sync.png", "Reloj telefono", [["set_world_time", "", 18.75]]],
  [18, "caso_18_telefono_compra.png", "Mercado movil", [["open_market"]]],
  [19, "caso_19_cocina_boton_x.png", "Cierre cocina", [["close_overlays"], ["open_cooking_station"]]],
  [20, "caso_20_recetario_layout.png", "Recetario layout", []],
  [21, "caso_21_recetas_bloqueadas.png", "Recetas bloqueadas", []],
  [22, "caso_22_horno_opacidad.png", "Horno opacidad", [["close_overlays"], ["focus_object", "Horno", 2]]],
  [23, "caso_23_calidad_comida_3d.png", "Calidad comida", [["close_overlays"], ["open_cooking_station", "Horno"]]],
  [24, "caso_24_sprites_sin_halos.png", "Sprites sin halos", [["focus_object", "Player", 1]]],
  [25, "caso_25_personajes_opacos_sombra.png", "Personajes opacos", []],
  [26, "caso_26_caminata_pivotes.png", "Caminata pivotes", [["wait", "", 2]]],
  [27, "caso_27_ciclo_cliente_completo.png", "Ciclo cliente", [["close_overlays"], ["open_restaurant"], ["spawn_customer"], ["wait", "", 8], ["focus_object", "Customer", 3]]],
  [28, "caso_28_ayudante_chef.png", "Ayudante", [["close_overlays"], ["open_staff"]]],
  [29, "caso_29_build_ghost_escala.png", "Ghost construccion", [["close_overlays"], ["prepare_build_ghost", "table"]]],
  [30, "caso_30_rotacion_muebles_2d.png", "Rotacion muebles", [["rotate_build_selection"]]],
  [31, "caso_31_sillas_auto_facing.png", "Sillas auto-facing", [["close_overlays"], ["focus_object", "Table", 3]]],
  [32, "caso_32_libro_villa_album.png", "Libro y album", [["open_story_book"]]],
  [33, "caso_33_especial_dia_pizarra.png", "Especial del dia", [["close_overlays"], ["focus_object", "Blackboard_ChefSpecial", 2]]],
  [34, "caso_34_calendario_estacional.png", "Calendario estacional", [["open_story_book"], ["click_ui", "TabEspeciales"]]]
];
const requestedCases = new Set((process.env.VDC_CASES ?? "").split(",").map(value => Number(value.trim())).filter(Number.isFinite));
const cases = requestedCases.size > 0 ? allCases.filter(item => requestedCases.has(item[0])) : allCases;
const requestedSizes = (process.env.VDC_SIZES ?? "1920x1080,2400x1080").split(",").map(value => {
  const match = value.trim().match(/^(\d+)x(\d+)$/i);
  return match ? [Number(match[1]), Number(match[2])] : null;
}).filter(Boolean);

async function action(tuple, log) {
  const [name, target = "", value = 0] = tuple;
  const result = await call("game_action", { action: name, target, value });
  log.push({ action: name, target, value, ok: !result.isError && result.payload.ok !== false, response: result.payload });
}

async function executeResolution(width, height) {
  const destination = path.join(evidenceRoot, `Capturas_${width}x${height}`);
  await fs.mkdir(destination, { recursive: true });
  // Cada resolución comienza en un dominio de Play limpio. Esto evita que managers,
  // tutoriales o clientes DontDestroyOnLoad contaminen la segunda pasada.
  try { await call("stop_game_session"); } catch {}
  await call("start_game_session", { scene: "01_MainMenu", width, height });
  const results = [];
  for (const [number, filename, title, actions, requestedScene] of cases) {
    const scene = requestedScene ?? "02_Restaurant";
    const record = { number, title, filename, width, height, scene, actions: [], captured: false };
    try {
      if (number === 27) {
        await call("stop_game_session");
      }
      // Las acciones deben ejecutarse en la escena que se va a capturar, no en la
      // escena dejada por el caso anterior.
      await call("start_game_session", { scene, width, height });
      await action(["wait", "", 0.35], record.actions);
      for (const item of actions) {
        try { await action(item, record.actions); }
        catch (error) { record.actions.push({ action: item[0], ok: false, error: error.message }); }
      }
      const capture = await call("capture_game", { filename: `${width}x${height}_${filename}`, scene, width, height, settle_seconds: 0.35 });
      record.captureResponse = capture.payload;
      record.captured = !capture.isError && capture.payload.verifiedUnityCapture === true;
      if (record.captured) {
        const output = path.join(destination, filename);
        await fs.copyFile(capture.payload.capturePath, output);
        record.evidencePath = path.relative(root, output).replaceAll("\\", "/");
      }
    } catch (error) { record.error = error.message; }
    results.push(record);
    process.stdout.write(`[${width}x${height}] ${String(number).padStart(2, "0")} ${record.captured ? "CAPTURED" : "ERROR"} ${title}\n`);
  }
  return results;
}

let exitCode = 0;
try {
  await rpc("initialize", { protocolVersion: "2025-06-18", capabilities: {}, clientInfo: { name: "protocol-audit", version: "1.0.0" } });
  const results = [];
  for (const size of requestedSizes) results.push(...await executeResolution(...size));
  let mergedResults = results;
  if (requestedCases.size > 0) {
    try {
      const previous = JSON.parse(await fs.readFile(path.join(evidenceRoot, "manifest.json"), "utf8"));
      const replacementKeys = new Set(results.map(item => `${item.width}x${item.height}:${item.number}`));
      mergedResults = [...(previous.results ?? []).filter(item => !replacementKeys.has(`${item.width}x${item.height}:${item.number}`)), ...results]
        .sort((a, b) => a.width - b.width || a.height - b.height || a.number - b.number);
    } catch {}
  }
  const manifest = {
    generatedAt: new Date().toISOString(),
    protocol: "Assets/_Projet/Documentation/PROTOCOLO_MAESTRO_PRUEBAS_JUEGO.md",
    mcpServer: "Tools/VillaChefAuditMCP/server.mjs",
    capturePolicy: "UnityEngine.ScreenCapture only; dimensions and Play Mode verified by MCP",
    results: mergedResults
  };
  await fs.writeFile(path.join(evidenceRoot, "manifest.json"), JSON.stringify(manifest, null, 2), "utf8");
  exitCode = results.every(item => item.captured) ? 0 : 2;
} catch (error) {
  process.stderr.write(`${error.stack ?? error.message}\n`);
  exitCode = 1;
} finally {
  try { await call("stop_game_session"); } catch {}
  server.stdin.end();
  setTimeout(() => server.kill(), 1000).unref();
}
process.exitCode = exitCode;
