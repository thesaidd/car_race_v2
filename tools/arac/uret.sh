#!/usr/bin/env bash
# Araç modellerini baştan üretir: Blender modülüyle parça parça gövde → gölge ve yıpranma payı → src/assets/arac/arac.bin
#
#   tools/arac/uret.sh [araç …]      ad verilmezse hepsi; verilirse öbürleri önbellekten alınır
#
# Python 3.13 ve npm install ister. İlk çalıştırma Blender modülünü indirir (yaklaşık 400 MB).
set -euo pipefail
BURA=$(cd "$(dirname "$0")" && pwd); ONB=$BURA/.onbellek; mkdir -p "$ONB"

if [ -z "${PY:-}" ]; then
  [ -x "$ONB/ve/bin/python" ] || { python3 -m venv "$ONB/ve"; "$ONB/ve/bin/pip" install -q bpy numpy scipy shapely mapbox_earcut embreex fonttools brotli; }; PY=$ONB/ve/bin/python
fi

# Gövde yazıları oyunun yazı tipinden, tek kalınlıkta
export ARAC_FONT=${ARAC_FONT:-$ONB/figtree-800.ttf}
[ -f "$ARAC_FONT" ] || "$PY" "$BURA/yazitipi.py" "$BURA/../../node_modules/@fontsource-variable/figtree/files" "$ARAC_FONT" 800

"$PY" "$BURA/uret.py" "$@"
