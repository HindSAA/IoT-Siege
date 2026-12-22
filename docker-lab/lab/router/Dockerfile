FROM alpine:3.20
LABEL project="iot-siege" device="router"
RUN apk add --no-cache busybox-extras iptables dnsmasq \
 && adduser -D -s /bin/sh admin
COPY common/entrypoint.sh /entrypoint.sh
EXPOSE 23 80
ENTRYPOINT ["/entrypoint.sh"]
