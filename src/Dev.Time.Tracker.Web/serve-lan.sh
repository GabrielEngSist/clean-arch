#!/bin/zsh
set -euo pipefail

cd "$(dirname "$0")"

host="$(scutil --get LocalHostName 2>/dev/null || hostname -s)"
ip="$(ipconfig getifaddr en0 2>/dev/null || ipconfig getifaddr en1 2>/dev/null || true)"
port="${LAN_PORT:-80}"

listening() {
  lsof -nP -iTCP:"$1" -sTCP:LISTEN >/dev/null 2>&1
}

occupant() {
  lsof -nP -iTCP:"$1" -sTCP:LISTEN 2>/dev/null | awk 'NR==2 { print $1 " (pid " $2 ")" }'
}

if [[ "${port}" -eq 80 ]] && listening 80; then
  who="$(occupant 80)"
  echo "Port 80 is already in use by ${who:-another process}."
  if [[ "${who}" == ssh* ]]; then
    echo "That SSH mux is Rancher Desktop (Lima) exposing Kubernetes ingress on 80 and 443."
    echo "Quit Rancher Desktop, or turn off its ingress, if you need a bare http://${host}.local/ URL."
  fi
  port=8080
  echo "Serving on port ${port} instead."
  echo
fi

url_host="http://${host}.local"
url_ip=""
[[ -n "${ip}" ]] && url_ip="http://${ip}"
if [[ "${port}" -ne 80 ]]; then
  url_host="${url_host}:${port}"
  [[ -n "${url_ip}" ]] && url_ip="${url_ip}:${port}"
fi

echo "Dev.Time.Tracker on the local network"
echo "  ${url_host}/"
[[ -n "${url_ip}" ]] && echo "  ${url_ip}/"
echo "Keep the API running on http://127.0.0.1:5230"
echo

export LAN_PORT="${port}"

if [[ "${port}" -lt 1024 && "$(id -u)" -ne 0 ]]; then
  echo "Port ${port} needs administrator rights on macOS."
  exec sudo -E env "PATH=${PATH}" "LAN_PORT=${port}" npm run lan -- --port "${port}"
fi

exec npm run lan -- --port "${port}"
