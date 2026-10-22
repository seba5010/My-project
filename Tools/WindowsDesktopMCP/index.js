#!/usr/bin/env node
const fs = require('fs');
const path = require('path');
const readline = require('readline');
const { execSync, execFileSync } = require('child_process');

const HELPER_PS1 = path.join(__dirname, 'unity_desktop_helper.ps1');

function runHelper(action, extraArgs = []) {
    const args = ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', HELPER_PS1, '-Action', action, ...extraArgs];
    const out = execFileSync('powershell.exe', args, {
        encoding: 'utf8',
        maxBuffer: 10 * 1024 * 1024
    }).trim();
    return JSON.parse(out);
}

const TOOLS = [
    {
        name: 'get_screen_bounds',
        description: 'Get Unity window bounds (or primary monitor if Unity is not running).',
        inputSchema: { type: 'object', properties: {} }
    },
    {
        name: 'take_screenshot',
        description: 'Capture screenshot of the Unity window (or primary screen if Unity is not running) and save to a PNG file.',
        inputSchema: {
            type: 'object',
            properties: {
                outputPath: { type: 'string', description: 'Absolute path to save the PNG image.' },
                forceFullScreen: { type: 'boolean', description: 'Force capturing entire monitor instead of Unity window.' }
            }
        }
    },
    {
        name: 'click_mouse',
        description: 'Click at coordinates (relative to Unity window by default, or absolute screen coordinates).',
        inputSchema: {
            type: 'object',
            properties: {
                x: { type: 'number', description: 'X coordinate in pixels (relative to Unity window).' },
                y: { type: 'number', description: 'Y coordinate in pixels (relative to Unity window).' },
                button: { type: 'string', enum: ['left', 'right', 'double'], default: 'left' },
                relativeToScreen: { type: 'boolean', description: 'If true, coordinates are relative to full desktop screen.' }
            },
            required: ['x', 'y']
        }
    },
    {
        name: 'send_keys',
        description: 'Send keystrokes to Unity window (e.g. "{ESC}", "{ENTER}", "hello").',
        inputSchema: {
            type: 'object',
            properties: {
                keys: { type: 'string', description: 'Keys to send (e.g. "{ESC}", "{ENTER}", "hello").' }
            },
            required: ['keys']
        }
    },
    {
        name: 'focus_window',
        description: 'Focus Unity application window (or another window by pattern).',
        inputSchema: {
            type: 'object',
            properties: {
                processName: { type: 'string', description: 'Process name or window pattern (defaults to "*Unity*").' }
            }
        }
    },
    {
        name: 'run_unity_uat',
        description: 'Execute Unity PlayMode UAT in batchmode.',
        inputSchema: {
            type: 'object',
            properties: {
                projectPath: { type: 'string', description: 'Project path (defaults to current project).' }
            }
        }
    }
];

function handleToolCall(name, args) {
    switch (name) {
        case 'get_screen_bounds': {
            return runHelper('get_bounds');
        }

        case 'take_screenshot': {
            const targetPath = (args && (args.outputPath || args.filePath)) || 'd:\\escritorio\\My project\\Assets\\_Projet\\Documentation\\QA\\UAT\\20261021\\Capturas\\mcp_screenshot.png';
            const dir = path.dirname(targetPath);
            if (!fs.existsSync(dir)) fs.mkdirSync(dir, { recursive: true });
            const extra = ['-OutputPath', targetPath];
            if (args && args.forceFullScreen) {
                extra.push('-ForceFullScreen');
            }
            return runHelper('take_screenshot', extra);
        }

        case 'click_mouse': {
            const x = Math.round(args.x || 0);
            const y = Math.round(args.y || 0);
            const button = args.button || 'left';
            const extra = ['-X', String(x), '-Y', String(y), '-Button', button];
            if (args && args.relativeToScreen) {
                extra.push('-RelativeToScreen');
            }
            return runHelper('click_mouse', extra);
        }

        case 'send_keys': {
            const keys = args.keys || '';
            return runHelper('send_keys', ['-Keys', keys]);
        }

        case 'focus_window': {
            const proc = args.processName || '*Unity*';
            return runHelper('focus_window', ['-ProcessPattern', proc]);
        }

        case 'run_unity_uat': {
            const pPath = args.projectPath || 'd:\\escritorio\\My project';
            const unityExe = 'C:\\Program Files\\Unity\\Hub\\Editor\\6000.6.2f1\\Editor\\Unity.exe';
            const logPath = path.join(pPath, 'Temp', 'uat_mcp_batch.log');
            const cmd = `"${unityExe}" -projectPath "${pPath}" -batchmode -executeMethod VillaDelChef.EditorTools.CodexPlayModeUat.RunFromBatch -logFile "${logPath}"`;
            try {
                execSync(cmd, { timeout: 300000, encoding: 'utf8' });
                return { success: true, logFile: logPath };
            } catch (err) {
                return { success: false, error: err.message, logFile: logPath };
            }
        }

        default:
            throw new Error(`Unknown tool: ${name}`);
    }
}

const rl = readline.createInterface({ input: process.stdin, terminal: false });

rl.on('line', (line) => {
    if (!line.trim()) return;
    try {
        const req = JSON.parse(line);
        if (req.method === 'initialize') {
            const resp = {
                jsonrpc: '2.0',
                id: req.id,
                result: {
                    protocolVersion: '2024-11-05',
                    capabilities: { tools: {} },
                    serverInfo: { name: 'windows-desktop', version: '1.2.0' }
                }
            };
            process.stdout.write(JSON.stringify(resp) + '\n');
        } else if (req.method === 'notifications/initialized') {
            // No response required
        } else if (req.method === 'tools/list') {
            const resp = {
                jsonrpc: '2.0',
                id: req.id,
                result: { tools: TOOLS }
            };
            process.stdout.write(JSON.stringify(resp) + '\n');
        } else if (req.method === 'tools/call') {
            const { name, arguments: args } = req.params;
            try {
                const data = handleToolCall(name, args || {});
                const resp = {
                    jsonrpc: '2.0',
                    id: req.id,
                    result: {
                        content: [{ type: 'text', text: JSON.stringify(data, null, 2) }]
                    }
                };
                process.stdout.write(JSON.stringify(resp) + '\n');
            } catch (callErr) {
                const resp = {
                    jsonrpc: '2.0',
                    id: req.id,
                    error: { code: -32000, message: callErr.message }
                };
                process.stdout.write(JSON.stringify(resp) + '\n');
            }
        } else {
            const resp = {
                jsonrpc: '2.0',
                id: req.id,
                error: { code: -32601, message: `Method not found: ${req.method}` }
            };
            process.stdout.write(JSON.stringify(resp) + '\n');
        }
    } catch (parseErr) {
        // Ignore malformed JSON lines
    }
});
