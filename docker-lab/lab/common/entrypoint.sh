#!/bin/sh
echo "admin:${ADMIN_PASS:-admin}" | chpasswd
mkdir -p /www
echo "<h1>${DEVICE_NAME:-device} - admin</h1>" > /www/index.html
if [ "${HTTP_ON:-1}" = "1" ]; then httpd -p 80 -h /www; fi
if [ "${DNS_ON:-0}" = "1" ]; then dnsmasq --no-resolv --address=/hq.lab/172.28.56.1; fi
if [ "${SSH_ON:-0}" = "1" ]; then ssh-keygen -A; /usr/sbin/sshd; fi
if [ "${RTSP_ON:-0}" = "1" ]; then python3 /rtsp.py & fi
if [ "${TELNET_ON:-1}" = "1" ]; then exec telnetd -F -p 23 -l /bin/login; fi
exec tail -f /dev/null
