var express = require('express');
const app = express();

// Parse URL-encoded bodies (as sent by HTML forms)
app.use(express.urlencoded());

// Parse JSON bodies (as sent by API clients)
app.use(express.json());

// Create a game
app.post('/game', function(request, response){
  let game = `-game=${request.body.game}`;
  let match = `-match=${request.body.match}`;
  console.log(`run match using parameters ${game} ${match}`);
  const { spawn } = require('child_process');
  spawn('/home/admin/_emu/worker/EmuServer_x64', [game, match]);
  response.sendStatus(200);

});

app.listen(5000)
