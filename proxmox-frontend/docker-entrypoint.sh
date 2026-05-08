#!/bin/sh
set -eu

escape_js() {
  printf '%s' "$1" | sed 's/\\/\\\\/g; s/"/\\"/g'
}

BACKEND_BASE_URL="$(escape_js "${VITE_BACKEND_BASE_URL:-}")"

cat >/usr/share/nginx/html/config.js <<EOF
window.__APP_CONFIG__ = {
  VITE_BACKEND_BASE_URL: "${BACKEND_BASE_URL}"
};
EOF

exec nginx -g 'daemon off;'
