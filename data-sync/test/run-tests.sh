#!/bin/bash
docker build -f test/Dockerfile -t andy3d/server-sync-nakama-test .

if !( docker run --rm  andy3d/server-sync-nakama-test . ) then
    1>&2 echo "Test $file failed"
fi

docker image rm -f andy3d/server-sync-nakama-test

