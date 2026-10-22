#!/usr/bin/env node
import { spawn, execSync } from "node:child_process";
import { createInterface } from "node:readline";
import { promises as fs } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import crypto from "node:crypto";

const here = path.dirname(fileURLToPath(import.meta.url));
const projectRoot = path.resolve(here, "../..");
const bridgeRoot = path.join(projectRoot, "Library", "VillaChefAuditMcp");
const requestsDir = path.join(bridgeRoot, "requests");
const responsesDir = path.join(bridgeRoot, "responses");
const capturesDir = path.join(bridgeRoot, "captures");
const heartbeatPath = path.join(bridgeRoot, "heartbeat.json");

const semanticActions = [
  "toggle_pause", "toggle_phone", "open_inventory", "open_market",
  "open_story_book", "open_album", "open_staff", "toggle_build_mode",
  "open_restaurant", "close_restaurant", "spawn_customer", "stage_customer_at_door", "set_world_time",
  "focus_object", "click_ui", "click_screen", "load_scene", "wait",
  "trigger_frenzy", "end_frenzy", "show_tutorial", "hide_tutorial",
  "open_cooking_station", "close_cooking_station", "audit_phone_scroll",
  "prepare_build_ghost", "rotate_build_selection", "close_overlays",
  "audit_17_landmarks", "audit_day_night_transition", "audit_street_lamps",
  "seed_pedestrians", "audit_pepper_tree", "audit_phone_clock_sync",
  "audit_market_purchase", "audit_character_shadows", "audit_cardinal_walk",
  "audit_full_customer_cycle", "hire_canonical_helper", "audit_build_ghost_scale",
  "audit_2d_rotation_quaternion", "audit_table_chairs_auto_facing", "audit_crop_garden_layout"
];

const tools = [
  {
    name: "audit_status",
    description: "Obtiene el estado del Editor, Play Mode, escena, resolucion y puente de auditoria.",
    inputSchema: { type: "object", properties: {}, additionalProperties: false }
  },
  {
    name: "start_game_session",
    description: "Abre una escena en Play Mode y fija la resolucion del Game View para una auditoria visual.",
    inputSchema: {
      type: "object",
      properties: {
        scene: { type: "string", default: "02_Restaurant", description: "Nombre o ruta de la escena." },
        width: { type: "integer", minimum: 320, maximum: 7680, default: 1920 },
        height: { type: "integer", minimum: 240, maximum: 4320, default: 1080 },
        launch_if_needed: { type: "boolean", default: true, description: "Inicia Unity si no hay un Editor abierto." }
      },
      additionalProperties: false
    }
  },
  {
    name: "game_action",
    description: "Ejecuta una accion semantica dentro del juego. Use focus_object/click_ui antes que coordenadas siempre que sea posible.",
    inputSchema: {
      type: "object",
      required: ["action"],
      properties: {
        action: { type: "string", enum: semanticActions },
        target: { type: "string", description: "Nombre de GameObject o Button para focus_object/click_ui." },
        scene: { type: "string", description: "Escena para load_scene." },
        value: { type: "number", description: "Hora decimal, padding de camara o segundos de espera." },
        x: { type: "integer", description: "Coordenada X de Game View para click_screen." },
        y: { type: "integer", description: "Coordenada Y de Game View para click_screen." }
      },
      additionalProperties: false
    }
  },
  {
    name: "capture_game",
    description: "Operacion Unity-only: abre/conecta el Editor, entra en Play Mode si hace falta, verifica escena y resolucion, captura exclusivamente el Game View y devuelve el PNG. Nunca captura el escritorio.",
    inputSchema: {
      type: "object",
      properties: {
        filename: { type: "string", description: "Nombre seguro de archivo PNG, por ejemplo caso_15_telefono.png." },
        scene: { type: "string", default: "02_Restaurant", description: "Escena que debe estar activa antes de capturar." },
        width: { type: "integer", minimum: 320, maximum: 7680, default: 1920 },
        height: { type: "integer", minimum: 240, maximum: 4320, default: 1080 },
        settle_seconds: { type: "number", minimum: 0, maximum: 30, default: 3, description: "Espera para bootstrap y animaciones antes de capturar." },
        auto_start: { type: "boolean", default: true, description: "Abre Unity y Play Mode automaticamente si aun no estan listos." }
      },
      additionalProperties: false
    }
  },
  {
    name: "stop_game_session",
    description: "Sale de Play Mode sin cerrar el Editor de Unity.",
    inputSchema: { type: "object", properties: {}, additionalProperties: false }
  },
  {
    name: "list_audit_actions",
    description: "Lista las acciones disponibles y el flujo recomendado de captura-accion-captura.",
    inputSchema: { type: "object", properties: {}, additionalProperties: false }
  }
];

await ensureDirectories();

if (process.argv.includes("--self-test")) {
  const pngProbe = Buffer.alloc(24);
  Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]).copy(pngProbe, 0);
  pngProbe.writeUInt32BE(1920, 16);
  pngProbe.writeUInt32BE(1080, 20);
  const checks = {
    projectRoot,
    bridgeSourceExists: await exists(path.join(projectRoot, "Assets", "_Projet", "Scripts", "Core", "Editor", "VillaChefAuditMcpBridge.cs")),
    toolCount: tools.length,
    actionCount: semanticActions.length,
    requestDirectory: requestsDir,
    node: process.version,
    pngDimensionValidation: JSON.stringify(readPngDimensions(pngProbe)) === JSON.stringify({ width: 1920, height: 1080 })
  };
  const passed = checks.bridgeSourceExists && checks.toolCount === 6 && checks.actionCount >= 10 && checks.pngDimensionValidation;
  process.stdout.write(`${JSON.stringify({ passed, checks }, null, 2)}\n`);
  process.exit(passed ? 0 : 1);
}

const lines = createInterface({ input: process.stdin, crlfDelay: Infinity });
lines.on("line", async (line) => {
  if (!line.trim()) return;
  let request;
  try {
    request = JSON.parse(line);
    const response = await handleRpc(request);
    if (response) process.stdout.write(`${JSON.stringify(response)}\n`);
  } catch (error) {
    if (request?.id !== undefined) {
      process.stdout.write(`${JSON.stringify({
        jsonrpc: "2.0",
        id: request.id,
        error: { code: -32603, message: error instanceof Error ? error.message : String(error) }
      })}\n`);
    }
  }
});

async function handleRpc(request) {
  const base = { jsonrpc: "2.0", id: request.id };
  if (request.method === "initialize") {
    return {
      ...base,
      result: {
        protocolVersion: request.params?.protocolVersion ?? "2025-06-18",
        capabilities: { tools: { listChanged: false } },
        serverInfo: { name: "villa-chef-audit", version: "1.1.0" },
        instructions: "Para capturas del juego use siempre capture_game. Esta herramienta abre Unity y Play Mode automaticamente y rechaza capturas del escritorio. No sustituya un error de capture_game por herramientas de captura del sistema operativo."
      }
    };
  }
  if (request.method === "notifications/initialized" || request.method === "notifications/cancelled") return null;
  if (request.method === "ping") return { ...base, result: {} };
  if (request.method === "tools/list") return { ...base, result: { tools } };
  if (request.method === "tools/call") {
    const result = await callTool(request.params?.name, request.params?.arguments ?? {});
    return { ...base, result };
  }
  return { ...base, error: { code: -32601, message: `Metodo no soportado: ${request.method}` } };
}

async function callTool(name, args) {
  try {
    switch (name) {
      case "audit_status": {
        const heartbeat = await readJsonIfExists(heartbeatPath);
        if (!isFreshHeartbeat(heartbeat, 10_000)) {
          return textResult({ ok: false, message: "El puente de Unity no esta activo o esta compilando.", heartbeat, projectRoot }, true);
        }
        const response = await sendCommand({ action: "status" }, 15_000);
        return textResult(response, !response.ok);
      }
      case "start_game_session": {
        await ensureEditor(args.launch_if_needed !== false);
        const response = await sendCommand({
          action: "start_session",
          scene: args.scene ?? "02_Restaurant",
          width: args.width ?? 1920,
          height: args.height ?? 1080
        }, 120_000);
        return textResult(response, !response.ok);
      }
      case "game_action": {
        assertAction(args.action);
        const response = await sendCommand({
          action: args.action,
          target: args.target ?? "",
          scene: args.scene ?? "",
          value: Number(args.value ?? 0),
          width: Number(args.x ?? 0),
          height: Number(args.y ?? 0)
        }, args.action === "wait" ? Math.max(15_000, Number(args.value ?? 0) * 1000 + 10_000) : 30_000);
        return textResult(response, !response.ok);
      }
      case "capture_game": {
        const scene = normalizeSceneName(args.scene ?? "02_Restaurant");
        const width = Number(args.width ?? 1920);
        const height = Number(args.height ?? 1080);
        const settleSeconds = Number(args.settle_seconds ?? 3);
        const autoStart = args.auto_start !== false;

        await ensureEditor(autoStart);
        let status = await sendCommand({ action: "status" }, 15_000);
        const sessionMatches = status.ok && status.isPlaying && normalizeSceneName(status.scene) === scene &&
          status.screenWidth === width && status.screenHeight === height;
        if (!sessionMatches) {
          if (!autoStart) {
            return textResult({
              ok: false,
              message: "Unity no esta en Play Mode con la escena/resolucion solicitada y auto_start=false.",
              expected: { scene, width, height },
              actual: status
            }, true);
          }
          const started = await sendCommand({ action: "start_session", scene, width, height }, 120_000);
          if (!started.ok) return textResult(started, true);
          status = await sendCommand({ action: "status" }, 15_000);
        }

        assertUnitySession(status, { scene, width, height });
        if (settleSeconds > 0) {
          const settled = await sendCommand({ action: "wait", value: settleSeconds }, Math.max(15_000, settleSeconds * 1000 + 10_000));
          if (!settled.ok) return textResult(settled, true);
        }

        const response = await sendCommand({ action: "capture", filename: sanitizeFilename(args.filename), scene, width, height }, 30_000);
        if (!response.ok || !response.capturePath) return textResult(response, true);
        assertUnitySession(response, { scene, width, height });
        if (response.captureSource !== "UnityEngine.ScreenCapture") {
          throw new Error(`Captura rechazada: procedencia inesperada '${response.captureSource ?? "sin procedencia"}'.`);
        }
        const imageBuffer = await fs.readFile(response.capturePath);
        const dimensions = readPngDimensions(imageBuffer);
        if (dimensions.width !== width || dimensions.height !== height) {
          throw new Error(`Captura rechazada: PNG ${dimensions.width}x${dimensions.height}, esperado ${width}x${height}. No se devolvera una captura de escritorio.`);
        }
        const verifiedResponse = {
          ...response,
          verifiedUnityCapture: true,
          pngWidth: dimensions.width,
          pngHeight: dimensions.height,
          expectedScene: scene
        };
        return {
          content: [
            { type: "text", text: JSON.stringify(verifiedResponse, null, 2) },
            { type: "image", data: imageBuffer.toString("base64"), mimeType: "image/png" }
          ]
        };
      }
      case "stop_game_session": {
        if (!isUnityProcessRunning()) {
          return textResult({ ok: true, message: "Unity no esta ejecutandose." }, false);
        }
        const heartbeat = await readJsonIfExists(heartbeatPath);
        if (!isProjectHeartbeat(heartbeat, 10_000)) {
          return textResult({ ok: true, message: "Puente inactivo." }, false);
        }
        const response = await sendCommand({ action: "stop_session" }, 20_000);
        return textResult(response, !response.ok);
      }
      case "list_audit_actions":
        return textResult({
          actions: semanticActions,
          recommendedFlow: ["start_game_session", "game_action(wait)", "capture_game", "game_action", "capture_game", "stop_game_session"],
          notes: [
            "capture_game inicia/verifica Unity, Play Mode, escena y resolucion por si solo.",
            "Nunca reemplace un error de capture_game con una captura de escritorio o computer-use.",
            "Use click_ui con el nombre del boton antes que click_screen.",
            "set_world_time recibe hora decimal: 20.5 equivale a 20:30.",
            "Las capturas se guardan en Library/VillaChefAuditMcp/captures."
          ]
        });
      default:
        return textResult({ ok: false, message: `Herramienta desconocida: ${name}` }, true);
    }
  } catch (error) {
    return textResult({ ok: false, message: error instanceof Error ? error.message : String(error) }, true);
  }
}

function isUnityProcessRunning() {
  if (process.platform === "win32") {
    try {
      const out = execSync('tasklist /FI "IMAGENAME eq Unity.exe" /NH', { encoding: "utf8", stdio: ["ignore", "pipe", "ignore"] });
      return out.toLowerCase().includes("unity.exe");
    } catch {
      return false;
    }
  }
  return true;
}

async function sendCommand(command, timeoutMs) {
  await ensureDirectories();
  const id = crypto.randomUUID();
  const requestPath = path.join(requestsDir, `${id}.json`);
  const tempPath = `${requestPath}.tmp`;
  const responsePath = path.join(responsesDir, `${id}.json`);
  await fs.rm(responsePath, { force: true });
  await fs.writeFile(tempPath, JSON.stringify({ id, ...command }, null, 2), "utf8");
  await fs.rename(tempPath, requestPath);

  const deadline = Date.now() + timeoutMs;
  while (Date.now() < deadline) {
    if (await exists(responsePath)) {
      const response = JSON.parse(await fs.readFile(responsePath, "utf8"));
      await fs.rm(responsePath, { force: true });
      return response;
    }
    await delay(100);
  }
  await fs.rm(requestPath, { force: true }).catch(() => {});
  throw new Error(`Unity no respondio a '${command.action}' en ${Math.round(timeoutMs / 1000)} segundos.`);
}

async function ensureEditor(launchIfNeeded) {
  const heartbeat = await readJsonIfExists(heartbeatPath);
  const lockPath = path.join(projectRoot, "Temp", "UnityLockfile");
  const running = isUnityProcessRunning();
  if (await exists(lockPath) && !running) {
    await fs.unlink(lockPath).catch(() => {});
  }
  if (isProjectHeartbeat(heartbeat, 10_000) && await exists(lockPath) && running) return;

  if (await exists(lockPath) && running) {
    await waitForHeartbeat(120_000);
    return;
  }
  if (!launchIfNeeded) throw new Error("Unity no esta abierto y launch_if_needed=false.");

  const unity = await resolveUnityExecutable();
  const child = spawn(unity, ["-projectPath", projectRoot], {
    detached: true,
    stdio: "ignore",
    windowsHide: false
  });
  child.unref();
  await dismissUnityPrivilegeWarning();
  await waitForHeartbeat(180_000);
}

async function dismissUnityPrivilegeWarning() {
  if (process.platform !== "win32") return;
  const script = String.raw`
Add-Type @'
using System; using System.Text; using System.Runtime.InteropServices;
public static class VdcUnityDialog {
 delegate bool EnumProc(IntPtr h, IntPtr p);
 [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr p);
 [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, EnumProc cb, IntPtr p);
 [DllImport("user32.dll")] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
 public static void Dismiss(uint wanted) {
  EnumWindows((h,p) => { uint pid; GetWindowThreadProcessId(h,out pid); if(pid==wanted) EnumChildWindows(h,(c,x) => {
   var text=new StringBuilder(256); GetWindowText(c,text,256);
   if(text.ToString()=="Ignore Warning") SendMessage(c,0x00F5,IntPtr.Zero,IntPtr.Zero);
   return true;
  },IntPtr.Zero); return true; },IntPtr.Zero);
 }
}
'@
for($attempt=0;$attempt -lt 20;$attempt++){Get-Process Unity -ErrorAction SilentlyContinue | ForEach-Object {[VdcUnityDialog]::Dismiss([uint32]$_.Id)}; Start-Sleep -Milliseconds 500}
`;
  await new Promise(resolve => {
    const helper = spawn("powershell.exe", ["-NoProfile", "-NonInteractive", "-Command", script], {
      stdio: "ignore",
      windowsHide: true
    });
    helper.once("exit", resolve);
    helper.once("error", resolve);
  });
}

async function resolveUnityExecutable() {
  const versionText = await fs.readFile(path.join(projectRoot, "ProjectSettings", "ProjectVersion.txt"), "utf8");
  const version = /m_EditorVersion:\s*([^\r\n]+)/.exec(versionText)?.[1]?.trim();
  const candidates = [
    version ? path.join("C:\\Program Files\\Unity\\Hub\\Editor", version, "Editor", "Unity.exe") : "",
    process.env.LOCALAPPDATA ? path.join(process.env.LOCALAPPDATA, "Unity", "bin", "unity.exe") : ""
  ].filter(Boolean);
  for (const candidate of candidates) if (await exists(candidate)) return candidate;
  throw new Error(`No se encontro Unity ${version ?? ""}. Abra el proyecto manualmente y reintente.`);
}

async function waitForHeartbeat(timeoutMs) {
  const deadline = Date.now() + timeoutMs;
  let lastTimestamp = "";
  let consecutiveUpdates = 0;
  while (Date.now() < deadline) {
    const heartbeat = await readJsonIfExists(heartbeatPath);
    if (await exists(path.join(projectRoot, "Temp", "UnityLockfile")) && isProjectHeartbeat(heartbeat, 10_000)) {
      const timestamp = heartbeat.timestampUtc ?? "";
      if (timestamp && timestamp !== lastTimestamp) {
        lastTimestamp = timestamp;
        consecutiveUpdates++;
        if (consecutiveUpdates >= 3) return;
      }
    } else {
      consecutiveUpdates = 0;
      lastTimestamp = "";
    }
    await delay(500);
  }
  throw new Error("Unity abrio, pero el puente MCP no genero heartbeat. Revise errores de compilacion en la consola.");
}

function isFreshHeartbeat(heartbeat, maxAgeMs) {
  const timestamp = Date.parse(heartbeat?.timestampUtc ?? "");
  return Number.isFinite(timestamp) && Date.now() - timestamp <= maxAgeMs;
}

function isProjectHeartbeat(heartbeat, maxAgeMs) {
  if (!isFreshHeartbeat(heartbeat, maxAgeMs)) return false;
  const actual = path.resolve(heartbeat.projectPath ?? "");
  return process.platform === "win32"
    ? actual.toLowerCase() === projectRoot.toLowerCase()
    : actual === projectRoot;
}

function normalizeSceneName(scene) {
  return path.basename(String(scene ?? "").replace(/\\/g, "/"), ".unity");
}

function assertUnitySession(response, expected) {
  if (!response?.ok) throw new Error(response?.message ?? "Unity devolvio un estado invalido.");
  if (!response.isPlaying) throw new Error("Captura rechazada: Unity no esta en Play Mode.");
  if (normalizeSceneName(response.scene) !== expected.scene) {
    throw new Error(`Captura rechazada: escena '${response.scene}', esperada '${expected.scene}'.`);
  }
  if (response.screenWidth !== expected.width || response.screenHeight !== expected.height) {
    throw new Error(`Captura rechazada: Game View ${response.screenWidth}x${response.screenHeight}, esperado ${expected.width}x${expected.height}.`);
  }
}

function readPngDimensions(buffer) {
  const signature = [137, 80, 78, 71, 13, 10, 26, 10];
  if (!Buffer.isBuffer(buffer) || buffer.length < 24 || !signature.every((value, index) => buffer[index] === value)) {
    throw new Error("Captura rechazada: el archivo no es un PNG valido generado por Unity.");
  }
  return { width: buffer.readUInt32BE(16), height: buffer.readUInt32BE(20) };
}

function assertAction(action) {
  if (!semanticActions.includes(action)) throw new Error(`Accion no soportada: ${action}. Use list_audit_actions.`);
}

function sanitizeFilename(input) {
  const raw = typeof input === "string" && input.trim() ? path.basename(input.trim()) : `audit_${new Date().toISOString().replace(/[:.]/g, "-")}.png`;
  const safe = raw.replace(/[^a-zA-Z0-9._-]/g, "_");
  return safe.toLowerCase().endsWith(".png") ? safe : `${safe}.png`;
}

function textResult(value, isError = false) {
  return { content: [{ type: "text", text: JSON.stringify(value, null, 2) }], ...(isError ? { isError: true } : {}) };
}

async function ensureDirectories() {
  await Promise.all([requestsDir, responsesDir, capturesDir].map((directory) => fs.mkdir(directory, { recursive: true })));
}

async function readJsonIfExists(file) {
  try { return JSON.parse(await fs.readFile(file, "utf8")); }
  catch { return null; }
}

async function exists(file) {
  try { await fs.access(file); return true; }
  catch { return false; }
}

function delay(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
}
