FROM abaez/luarocks:lua5.1

RUN luarocks install busted

RUN mkdir -p /usr/local/test

WORKDIR /usr/local/test

COPY modules/* /usr/local/test/

COPY test/tests/* /usr/local/test/

ENTRYPOINT [ "busted" ]
