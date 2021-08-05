docker build -f test/Dockerfile -t andy3d/server-sync-nakama-test  .

docker run --rm  andy3d/server-sync-nakama-test .
if %ERRORLEVEL% GEQ 1 echo Error

docker image rm -f andy3d/server-sync-nakama-test

