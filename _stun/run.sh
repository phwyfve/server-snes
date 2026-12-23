#!/bin/sh
# STUN server. Only needed when no public STUN server is used: set the same
# address in emuConfig.json (stunServer) and in the web app build.
: "${FQDN:?Set FQDN to the public host name of the machine}"
docker run -d --restart always --name stun --network=host coturn/coturn \
            -n --log-file=stdout \
            --stun-only \
            --fingerprint \
            --no-multicast-peers --no-cli \
            --realm="$FQDN"
