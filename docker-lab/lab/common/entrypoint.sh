#!/bin/sh
echo "admin:${ADMIN_PASS:-admin}" | chpasswd
mkdir -p /www
echo "<h1>${DEVICE_NAME:-device} - admin</h1>" > /www/index.html
if [ "${HTTP_ON:-1}" = "1" ]; then
  httpd -p 80 -h /www
fi
if [ "${TELNET_ON:-1}" = "1" ]; then
  exec telnetd -F -p 23 -l /bin/login
fi
exec tail -f /dev/null
