#!/usr/bin/env bash
# Nimmt das kurze Video für die Steam-Seite auf.
# Aufruf: tools/steam/film.sh <Godot-Programm> <schlussbild.png> <ziel.mp4> [--englisch]
# Godot schreibt Bild für Bild mit Ton, ffmpeg legt leise Musik darunter und verkleinert die Datei.
set -euo pipefail
cd "$(dirname "$0")/../.."
godot=$1 schluss=$2 ziel=$3 sprache=${4:-}
roh="${ziel%.mp4}.avi"
# Der Filmmodus nimmt die Größe aus den Projekteinstellungen, nicht aus --resolution
printf '[display]\nwindow/size/window_width_override=1920\nwindow/size/window_height_override=1080\n' > game/override.cfg
trap 'rm -f game/override.cfg' EXIT
protokoll=$("$godot" --path game --resolution 1920x1080 --fixed-fps 30 --write-movie "$roh" -- --film "--schlussbild=$schluss" $sprache | tr -d '\r')
grep -i "fehler\|error" -A4 <<< "$protokoll" || true
read -r _ von bis < <(grep SCHNITT <<< "$protokoll")
laenge=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$roh" | tr -d '\r')
ende=$(awk "BEGIN { print $laenge - ($bis - $von) - 2.5 }")
ffmpeg -v error -y -i "$roh" -i game/music/besetzung_1_a.ogg -filter_complex \
  "[0:v]split[v1][v2];[v1]trim=end=$von[a1];[v2]trim=start=$bis,setpts=PTS-STARTPTS[a2];[0:a]aresample=48000,asplit[t1][t2];[t1]atrim=end=$von[b1];[t2]atrim=start=$bis,asetpts=PTS-STARTPTS[b2];[a1][b1][a2][b2]concat=n=2:v=1:a=1[v][t];
   [1:a]aresample=48000,volume=0.30,afade=t=in:d=1.5,afade=t=out:st=$ende:d=2.5[m];[t][m]amix=inputs=2:duration=first:normalize=0,alimiter=limit=0.95[a]" \
  -map "[v]" -map "[a]" -c:v libx264 -preset medium -crf 19 -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart "$ziel"
rm "$roh"
ffprobe -v error -show_entries format=duration -of csv=p=0 "$ziel"
