#!/usr/bin/env bash
# Circle Link Server on VPS 153.75.224.173 — circle.junctus.net
set -euo pipefail

export DEBIAN_FRONTEND=noninteractive

mkdir -p /opt/circle /var/www/circle-linkserver /tmp/circle-publish
chmod 755 /opt/circle

cat > /etc/nginx/sites-available/circle.junctus.net <<'EOF'
server {
    listen 80;
    server_name circle.junctus.net;

    location / {
        proxy_pass http://127.0.0.1:5280;
        proxy_http_version 1.1;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection "upgrade";
        proxy_read_timeout 120s;
    }
}
EOF

ln -sf /etc/nginx/sites-available/circle.junctus.net /etc/nginx/sites-enabled/circle.junctus.net
nginx -t
systemctl reload nginx

cat > /opt/circle/deploy-linkserver.sh <<'EOF'
#!/usr/bin/env bash
set -euo pipefail
SRC_DIR="${1:-/tmp/circle-publish}"
DEST_DIR="/var/www/circle-linkserver"
SERVICE="circle-linkserver.service"

if [ ! -d "$SRC_DIR" ]; then
  echo "Publish directory not found: $SRC_DIR" >&2
  exit 1
fi

rsync -a --delete \
  --exclude 'appsettings.Development.json' \
  "$SRC_DIR/" "$DEST_DIR/"

chown -R www-data:www-data "$DEST_DIR"
systemctl restart "$SERVICE"
systemctl is-active --quiet "$SERVICE"
echo "Circle LinkServer deploy OK: $(date -Is)"
EOF
chmod +x /opt/circle/deploy-linkserver.sh

cat > /etc/systemd/system/circle-linkserver.service <<'EOF'
[Unit]
Description=Circle Link Server (P2P device linking API)
After=network.target

[Service]
Type=notify
User=www-data
Group=www-data
WorkingDirectory=/var/www/circle-linkserver
ExecStart=/usr/bin/dotnet /var/www/circle-linkserver/Circle.LinkServer.dll
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://127.0.0.1:5280
Restart=always
RestartSec=5
SyslogIdentifier=circle-linkserver

[Install]
WantedBy=multi-user.target
EOF

systemctl daemon-reload
systemctl enable circle-linkserver.service

# Extend Junctus cert renewal to include circle.junctus.net
if [ -f /opt/junctus/scripts/renew-junctus-certs.sh ]; then
  cat > /opt/junctus/scripts/renew-junctus-certs.sh <<'EOF'
#!/usr/bin/env bash
set -euo pipefail
EMAIL="${CERTBOT_EMAIL:-admin@junctus.net}"
DOMAINS="-d sign.junctus.net -d core.junctus.net -d projects.junctus.net -d circle.junctus.net"

if ! certbot certificates 2>/dev/null | grep -q "sign.junctus.net"; then
  certbot --nginx -n --agree-tos --email "$EMAIL" $DOMAINS --redirect
else
  if ! certbot certificates 2>/dev/null | grep -q "circle.junctus.net"; then
    certbot --nginx -n --agree-tos --email "$EMAIL" --expand $DOMAINS --redirect || certbot renew --nginx --quiet
  else
    certbot renew --nginx --quiet
  fi
fi

nginx -t
systemctl reload nginx
EOF
  chmod +x /opt/junctus/scripts/renew-junctus-certs.sh
fi

# Allow deploy user to run Circle deploy (reuse existing github_actions key)
cat > /etc/sudoers.d/deploy-circle <<'EOF'
deploy ALL=(ALL) NOPASSWD: /opt/circle/deploy-linkserver.sh, /bin/systemctl restart circle-linkserver.service, /bin/systemctl is-active circle-linkserver.service
EOF
chmod 440 /etc/sudoers.d/deploy-circle

mkdir -p /tmp/circle-publish
chown deploy:deploy /tmp/circle-publish 2>/dev/null || true

echo "CIRCLE_SETUP_DONE"
