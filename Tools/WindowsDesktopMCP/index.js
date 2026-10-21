#!/usr/bin/env node
const fs = require('fs');
const path = require('path');
const readline = require('readline');
const { execSync } = require('child_process');

function runPowershell(script) {
    const encoded = Buffer.from(script, 'utf16le').toString('base64');
    return execSync(`powershell.exe -NoProfile -NonInteractive -EncodedCommand ${encoded}`, {
        encoding: 'utf8',
        maxBuffer: 10 * 1024 * 1024
    }).trim();
}

const TOOLS = [
    {
        name: 'get_screen_bounds',
        description: 'Get primary monitor width and height in pixels.',
        inputSchema: { type: 'object', properties: {} }
    },
    {
        name: 'take_screenshot',
        description: 'Capture desktop screenshot and save to a PNG file.',
        inputSchema: {
            type: 'object',
            properties: {
                outputPath: { type: 'string', description: 'Absolute path to save the PNG image.' }
            },
            required: ['outputPath']
        }
    },
    {
        name: 'click_mouse',
        description: 'Click at specific screen coordinates (left, right, or double).',
        inputSchema: {
            type: 'object',
            properties: {
                x: { type: 'number', description: 'X coordinate in pixels.' },
                y: { type: 'number', description: 'Y coordinate in pixels.' },
                button: { type: 'string', enum: ['left', 'right', 'double'], default: 'left' }
            },
            required: ['x', 'y']
        }
    },
    {
        name: 'send_keys',
        description: 'Send keystrokes to the active window.',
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
        description: 'Focus an application window by title or process name.',
        inputSchema: {
            type: 'object',
            properties: {
                processName: { type: 'string', description: 'Process name pattern (e.g. "*Unity*").' }
            },
            required: ['processName']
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
            const script = `
Add-Type -AssemblyName System.Windows.Forms
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
@{ width = $screen.Width; height = $screen.Height } | ConvertTo-Json -Compress
`;
            return JSON.parse(runPowershell(script));
        }

        case 'take_screenshot': {
            const targetPath = (args && (args.outputPath || args.filePath)) || 'd:\\escritorio\\My project\\Assets\\_Projet\\Documentation\\QA\\UAT\\20261021\\Capturas\\mcp_screenshot.png';
            const dir = path.dirname(targetPath);
            if (!fs.existsSync(dir)) fs.mkdirSync(dir, { recursive: true });

            const script = `
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
$bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$bitmap = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
$bitmap.Save('${targetPath.replace(/\\/g, '\\\\')}', [System.Drawing.Imaging.ImageFormat]::Png)
$graphics.Dispose()
$bitmap.Dispose()
@{ success = $true; savedTo = '${targetPath.replace(/\\/g, '\\\\')}'; sizeBytes = (Get-Item '${targetPath.replace(/\\/g, '\\\\')}').Length } | ConvertTo-Json -Compress
`;
            return JSON.parse(runPowershell(script));
        }

        case 'click_mouse': {
            const x = Math.round(args.x);
            const y = Math.round(args.y);
            const button = args.button || 'left';
            const script = `
$signature = @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int X, int Y);
[DllImport("user32.dll")] public static extern void mouse_event(int dwFlags, int dx, int dy, int cButtons, int dwExtraInfo);
'@
$User32 = Add-Type -MemberDefinition $signature -Name "User32_Click" -PassThru
[User32_Click]::SetCursorPos(${x}, ${y})
Start-Sleep -Milliseconds 50
if ('${button}' -eq 'right') {
    [User32_Click]::mouse_event(0x0008, 0, 0, 0, 0) # MOUSEEVENTF_RIGHTDOWN
    [User32_Click]::mouse_event(0x0010, 0, 0, 0, 0) # MOUSEEVENTF_RIGHTUP
} elseif ('${button}' -eq 'double') {
    [User32_Click]::mouse_event(0x0002, 0, 0, 0, 0)
    [User32_Click]::mouse_event(0x0004, 0, 0, 0, 0)
    Start-Sleep -Milliseconds 60
    [User32_Click]::mouse_event(0x0002, 0, 0, 0, 0)
    [User32_Click]::mouse_event(0x0004, 0, 0, 0, 0)
} else {
    [User32_Click]::mouse_event(0x0002, 0, 0, 0, 0) # MOUSEEVENTF_LEFTDOWN
    [User32_Click]::mouse_event(0x0004, 0, 0, 0, 0) # MOUSEEVENTF_LEFTUP
}
@{ success = $true; x = ${x}; y = ${y}; button = '${button}' } | ConvertTo-Json -Compress
`;
            return JSON.parse(runPowershell(script));
        }

        case 'send_keys': {
            const keys = args.keys || '';
            const script = `
Add-Type -AssemblyName System.Windows.Forms
[System.Windows.Forms.SendKeys]::SendWait('${keys.replace(/'/g, "''")}')
@{ success = $true; sent = '${keys.replace(/'/g, "''")}' } | ConvertTo-Json -Compress
`;
            return JSON.parse(runPowershell(script));
        }

        case 'focus_window': {
            const proc = args.processName || '*Unity*';
            const script = `
$p = Get-Process | Where-Object { $_.ProcessName -like '${proc}' -or $_.MainWindowTitle -like '${proc}' } | Select-Object -First 1
if ($p -and $p.MainWindowHandle -ne 0) {
    $sig = '[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);'
    $w32 = Add-Type -MemberDefinition $sig -Name "W32Focus" -PassThru
    $ok = [W32Focus]::SetForegroundWindow($p.MainWindowHandle)
    @{ success = $ok; title = $p.MainWindowTitle } | ConvertTo-Json -Compress
} else {
    @{ success = $false; detail = "No process found matching ${proc}" } | ConvertTo-Json -Compress
}
`;
            return JSON.parse(runPowershell(script));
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
                    serverInfo: { name: 'windows-desktop', version: '1.0.0' }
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
