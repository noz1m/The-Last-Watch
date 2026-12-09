#!/bin/bash
# Ставит earshot (звуки) и uv (нужен для Blender MCP) и прописывает их в .mcp.json.
cd "$(dirname "$0")" || exit 1
export PATH="$HOME/.local/bin:$HOME/.homebrew/bin:/opt/homebrew/bin:/usr/local/bin:$PATH"
echo "== 1/4 uv"
if ! command -v uv >/dev/null; then
  if command -v brew >/dev/null; then brew install uv
  else python3 -m pip install --user uv && export PATH="$(python3 -m site --user-base)/bin:$PATH"; fi
fi
command -v uv || { echo "Не удалось поставить uv"; read -p "Enter — закрыть"; exit 1; }
echo "== 2/4 earshot"
rm -rf /tmp/earshot-src && cp -R "Tools/earshot" /tmp/earshot-src
uv tool install --force --python 3.11 "earshot[mcp] @ file:///tmp/earshot-src" || { echo "Ошибка установки earshot"; read -p "Enter — закрыть"; exit 1; }
EARSHOT="$(uv tool dir --bin 2>/dev/null)/earshot"; [ -x "$EARSHOT" ] || EARSHOT="$HOME/.local/bin/earshot"
echo "== 3/4 проверка звука"
"$EARSHOT" make "a soft click" -o /tmp/lw_test.wav && echo "Звук сделан: /tmp/lw_test.wav"
echo "== 4/4 .mcp.json"
UVX="$(dirname "$(command -v uv)")/uvx"
python3 - "$EARSHOT" "$UVX" <<'PY'
import json,sys
p=".mcp.json"; d=json.load(open(p))
d["mcpServers"]["earshot"]["command"]=sys.argv[1]
d["mcpServers"]["blender"]["command"]=sys.argv[2]
json.dump(d,open(p,"w"),indent=2); print("ok")
PY
echo; echo "ГОТОВО. Окно можно закрыть."; read -p "Enter — закрыть"
