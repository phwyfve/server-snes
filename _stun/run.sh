 docker run -d --network=host coturn/coturn \
            -n --log-file=stdout \
            --min-port=49160 --max-port=49200 \
            --lt-cred-mech --fingerprint \
            --no-multicast-peers --no-cli \
            --no-tlsv1 --no-tlsv1_1 \
            --realm=www.pranafun.org
