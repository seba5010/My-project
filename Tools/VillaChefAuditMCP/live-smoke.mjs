#!/usr/bin/env node
import { spawn } from "node:child_process";
import { createInterface } from "node:readline";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url));
const server = spawn(process.execPath, [path.join(here, "server.mjs")], {
  cwd: path.resolve(here, "../.."),
  stdio: ["pipe", "pipe", "inherit"]
});

const lines = createInterface({ input: server.stdout, crlfDelay: Infinity });
const timeout = setTimeout(() => finish(new Error("Timeout esperando capture_game.")), 210_000);

lines.on("line", (line) => {
  const message = JSON.parse(line);
  if (message.id !== 2) return;
  const content = message.result?.content ?? [];
  const text = content.find((item) => item.type === "text")?.text ?? "{}";
  const image = content.find((item) => item.type === "image");
  const summary = {
    isError: Boolean(message.result?.isError),
    response: JSON.parse(text),
    imageBytes: image?.data ? Buffer.from(image.data, "base64").length : 0,
    mimeType: image?.mimeType ?? null
  };
  process.stdout.write(`${JSON.stringify(summary, null, 2)}\n`);
  finish(summary.isError ? new Error(summary.response.message ?? "capture_game fallo") : null);
});

server.stdin.write(`${JSON.stringify({
  jsonrpc: "2.0",
  id: 1,
  method: "initialize",
  params: { protocolVersion: "2025-06-18", capabilities: {}, clientInfo: { name: "live-smoke", version: "1" } }
})}\n`);
server.stdin.write(`${JSON.stringify({ jsonrpc: "2.0", method: "notifications/initialized" })}\n`);
server.stdin.write(`${JSON.stringify({
  jsonrpc: "2.0",
  id: 2,
  method: "tools/call",
  params: {
    name: "capture_game",
    arguments: {
      filename: "mcp_regression_unity_only.png",
      scene: "02_Restaurant",
      width: 1920,
      height: 1080,
      settle_seconds: 3,
      auto_start: true
    }
  }
})}\n`);

function finish(error) {
  clearTimeout(timeout);
  lines.close();
  server.stdin.end();
  server.kill();
  process.exitCode = error ? 1 : 0;
  if (error) process.stderr.write(`${error.message}\n`);
}
