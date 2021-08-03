# server-snes
a unity-headless game server running and streaming an snes emulator.

List of dependencies:
- Retro unity (https://github.com/Scorr/RetroUnity) : snes emulator wrapper for unity using libretro
- Nakama (https://github.com/heroiclabs/nakama) : for sharing data during a game session (player inupts and signaling)
- Webrtc (https://github.com/microsoft/MixedReality-WebRTC) : for video and audio streaming during a game.
- Zenject (https://github.com/modesttree/Zenject) : very usefull dependency injection asset for Unity3d

## build
open project with unity 2020.15 minimum version.
On the editor menu, run the command Build Tool/Build Linux Server.
The output is on Build/EmuServerLinux. 

## installation
### prerequisites
on a linux vm, install docker and npm.
```
mkdir /home/admin/_emu
```

### ssl certificates (lets encrypt)
install certbot, with nginx update method
```
apt update
apt-get install certbot python-certbot-nginx
certbot --nginx
```
Generate ssl certificates
```
letsencrypt certonly -a webroot --webroot-path=/var/www/html -d pranafun.org
```
your certificate and chain should be on 
/etc/letsencrypt/live/pranafun.org/fullchain.pem
/etc/letsencrypt/live/pranafun.org/privkey.pem

### launcher installation
copy folder launcher-worker /home/admin/_emu/launcher-worker
```
cd /home/admin/_emu/launcher-worker
npm install
sudo ./run.sh
```
### multiplayer data synchronisation server installation
copy folder data-sync on /home/admin/_emu/data-sync
```
cd /home/admin/_emu/data-sync
sudo docker-compose up -d
```

### unity headless game server installation
```
mkdir /home/admin/_emu/worker
```
zip and copy the build command result in the worker folder.

### webapp
cf arcade-room-js repository in order to build the dist.zip archive.
```
mkdir /home/admin/_emu/webapp
cd /home/admin/_emu/webapp
unzip dist.zip
mkdir dist/arcaderoom
cp dist/index.html dist/arcaderoom/index.html
```
