var express = require('express');
const app = express();

// Parse URL-encoded bodies (as sent by HTML forms)
app.use(express.urlencoded());

// Parse JSON bodies (as sent by API clients)
app.use(express.json());

// Create a game
app.post('/game', function(request, response){
    let spawn = require('child_process').spawn;
    let game = `-game=${request.body.game}`;
    let match = `-match=${request.body.match}`;
    console.log(`run match using parameters ${game} ${match}`);
    const { exec } = require('child_process');
    exec('/home/admin/_EmuServer/EmuServer_x64', (err, stdout, stderr) => {
    if (err) {
      console.error(`exec error: ${err}`);
      return;
    } else if (stdout) {
      console.log(stdout);
      return;
    } else if (stderr) {
      console.log(stderr);
      return;
    }
  
    });
    response.sendStatus(200);

    //var prc = exec('/home/admin/EmuServer/EmuServer_x64', [game, match]);

});

app.listen(5000)
