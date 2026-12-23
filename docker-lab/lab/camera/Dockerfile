FROM alpine:3.20
LABEL project="iot-siege" device="camera"
RUN apk add --no-cache busybox-extras iptables python3 \
 && adduser -D -s /bin/sh admin
COPY common/entrypoint.sh /entrypoint.sh
COPY camera/rtsp.py /rtsp.py
EXPOSE 23 80
ENTRYPOINT ["/entrypoint.sh"]
