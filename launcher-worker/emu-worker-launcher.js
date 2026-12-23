const express = require('express');
const fs = require('fs');
const path = require('path');
const { spawn } = require('child_process');

// Unity headless game server build, and its log folder.
const workerBin = process.env.EMU_WORKER_BIN || '/home/admin/_emu/worker/EmuServer_x64';
const logDir = process.env.EMU_WORKER_LOG_DIR || path.join(path.dirname(workerBin), 'logs');
const romDir = path.join(path.dirname(workerBin), `${path.basename(workerBin, path.extname(workerBin))}_Data`, 'StreamingAssets');
// Shared secret with the Nakama module (EMU_LAUNCHER_TOKEN in data-sync/.env).
const token = process.env.LAUNCHER_TOKEN;
const port = parseInt(process.env.LAUNCHER_PORT || '5000', 10);
// Nakama runs in docker and reaches the host through the docker bridge:
// the port must not be opened in the firewall.
const host = process.env.LAUNCHER_HOST || '0.0.0.0';
const maxWorkers = parseInt(process.env.EMU_MAX_WORKERS || '4', 10);

if (!token) {
  console.error('LAUNCHER_TOKEN must be set');
  process.exit(1);
}

let running = 0;
const app = express();
app.use(express.json());

// Create a game
app.post('/game', (request, response) => {
  if (request.get('X-Launcher-Token') !== token) {
    response.sendStatus(403);
    return;
  }
  const game = String(request.body.game || '');
  const match = String(request.body.match || '');
  // The game is a file name of the StreamingAssets folder, nothing else.
  if (!game || game !== path.basename(game) || !fs.existsSync(path.join(romDir, game))) {
    console.error(`unknown game "${game}" (expected a file in ${romDir})`);
    response.sendStatus(404);
    return;
  }
  if (running >= maxWorkers) {
    console.error('too many game servers running');
    response.sendStatus(503);
    return;
  }

  console.log(`run match "${match}" with game "${game}"`);
  fs.mkdirSync(logDir, { recursive: true });
  const logFile = path.join(logDir, `worker-${Date.now()}.log`);
  const worker = spawn(workerBin, [`-game=${game}`, `-match=${match}`, '-batchmode', '-nographics', '-logFile', logFile], {
    cwd: path.dirname(workerBin),
    stdio: 'ignore',
  });
  running += 1;
  let closed = false;
  const onEnd = (reason) => {
    if (closed) return;
    closed = true;
    running -= 1;
    console.log(`match "${match}" ended (${reason}), log: ${logFile}`);
  };
  worker.on('error', (err) => onEnd(err.message));
  worker.on('exit', (code, signal) => onEnd(signal || `code ${code}`));
  response.sendStatus(200);
});

app.listen(port, host, () => console.log(`launcher listening on ${host}:${port}, worker ${workerBin}`));
