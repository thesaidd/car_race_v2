#!/usr/bin/env bash
# Oyundaki insanı baştan üretir: MakeHuman (CC0) gövdesi → mont ve pantolon kalıbı → kumaş simülasyonu
# → ayrıntıların dokuya pişirilmesi → src/assets/insan
#
#   tools/karakter/uret.sh [çalışma klasörü]
#
# Python 3.13 ve npm ister. İlk çalıştırma Blender modülüyle birlikte yaklaşık 1 GB indirir.
set -euo pipefail
BURA=$(cd "$(dirname "$0")" && pwd)
KOK=${1:-$BURA/is}; mkdir -p "$KOK"; KOK=$(cd "$KOK" && pwd); export MH_KOK=$KOK

# Gövde, ten, göz ve saç verisi
VERI=$KOK/x_ara3d-data
if [ ! -d "$VERI/package" ]; then
  mkdir -p "$VERI"; (cd "$KOK" && npm pack ara3d-data@1.4.0 --silent >/dev/null && tar -xzf ara3d-data-1.4.0.tgz -C "$VERI")
fi

# İki ayrı ortam: hesap ve pişirme (PY), Blender kumaş simülasyonu (PYB)
if [ -z "${PY:-}" ]; then
  [ -x "$KOK/ve/bin/python" ] || { python3 -m venv "$KOK/ve"; "$KOK/ve/bin/pip" install -q numpy scipy pillow xatlas embreex; }; PY=$KOK/ve/bin/python
fi
if [ -z "${PYB:-}" ]; then
  [ -x "$KOK/vb/bin/python" ] || { python3 -m venv "$KOK/vb"; "$KOK/vb/bin/pip" install -q bpy numpy scipy pillow; }; PYB=$KOK/vb/bin/python
fi
a() { echo "$(date +%T) · $*"; "$PY" -I "$BURA/$1.py" "${@:2}"; }
b() { echo "$(date +%T) · $* (Blender)"; "$PYB" -I "$BURA/$1.py" "${@:2}"; }

a govde                 # erkek ve kadın gövdesi
a mont1; a mont2; a alan # mont kalıbı ve dikiş hatları
b mont3 out=d           # montun şişirilmesi
b pantolon out=pant_a
a bot
a aks                   # bere ve kapüşon kalıbı
b kapsim                # kapüşonun omuza düşmesi
a eldiven
a hi                    # yüksek ayrıntılı ağlar
for k in mont dig bot; do b low $k; done # oyun içi ağlar (dig: pantolon, kapüşon, eldiven)
a bake A & a bake B; wait $! # kıvrım, dikiş ve gölge dokuları
a paket                 # insan.bin
a doku                  # webp dokular
HEDEF=${HEDEF:-$BURA/../../src/assets/insan}; mkdir -p "$HEDEF"
cp "$KOK/insan.bin" "$KOK"/tex/*.webp "$HEDEF/"
echo "tamam: $HEDEF"
