#!/usr/bin/env node
import { spawn } from "node:child_process";
import { createInterface } from "node:readline";
import { promises as fs } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, "../..");
const server = spawn(process.execPath, [path.join(here, "server.mjs")], { cwd: root, stdio: ["pipe", "pipe", "inherit"] });
const lines = createInterface({ input: server.stdout, crlfDelay: Infinity });
const pending = new Map();
let nextId = 1;

lines.on("line", line => {
  const message = JSON.parse(line);
  const waiter = pending.get(message.id);
  if (!waiter) return;
  pending.delete(message.id);
  waiter(message);
});

function rpc(method, params = {}, timeoutMs = 180_000) {
  const id = nextId++;
  return new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error(`Timeout en ${method}`)), timeoutMs);
    pending.set(id, message => { clearTimeout(timer); resolve(message); });
    server.stdin.write(`${JSON.stringify({ jsonrpc: "2.0", id, method, params })}\n`);
  });
}

async function tool(name, args = {}) {
  const message = await rpc("tools/call", { name, arguments: args });
  const text = message.result?.content?.find(item => item.type === "text")?.text ?? "{}";
  return { payload: JSON.parse(text), isError: message.result?.isError === true };
}

let exitCode = 0;
try {
  await rpc("initialize", { protocolVersion: "2025-06-18", capabilities: {}, clientInfo: { name: "crop-garden-audit", version: "1" } });
  const started = await tool("start_game_session", { scene: "02_Restaurant", width: 1920, height: 1080 });
  if (started.isError) throw new Error(started.payload.message);

  const audit = await tool("game_action", { action: "audit_crop_garden_layout" });
  if (audit.isError || audit.payload.ok === false) throw new Error(audit.payload.message);

  const capture = await tool("capture_game", {
    filename: "crop_garden_after.png", scene: "02_Restaurant", width: 1920, height: 1080, settle_seconds: 0.5
  });
  if (capture.isError || capture.payload.verifiedUnityCapture !== true) throw new Error(capture.payload.message ?? "Captura no verificada.");

  const evidenceDir = path.join(root, "Assets", "_Projet", "Documentation", "QA", "UAT", "20261021", "CropGardenFix");
  await fs.mkdir(evidenceDir, { recursive: true });
  const evidencePath = path.join(evidenceDir, "crop_garden_after.png");
  await fs.copyFile(capture.payload.capturePath, evidencePath);
  const result = { ...audit.payload, evidencePath, verifiedUnityCapture: true, pngWidth: capture.payload.pngWidth, pngHeight: capture.payload.pngHeight };
  await fs.writeFile(path.join(evidenceDir, "result.json"), JSON.stringify(result, null, 2), "utf8");
  process.stdout.write(`${JSON.stringify(result, null, 2)}\n`);
} catch (error) {
  exitCode = 1;
  process.stderr.write(`${error.stack ?? error.message}\n`);
} finally {
  try { await tool("stop_game_session"); } catch {}
  server.stdin.end();
  setTimeout(() => server.kill(), 500).unref();
  process.exitCode = exitCode;
}
