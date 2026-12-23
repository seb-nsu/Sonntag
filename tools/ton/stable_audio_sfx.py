# Geräusche (SFX) mit Stable Audio 3 Small SFX (Stability AI) lokal über ComfyUI erzeugen, für alle Spiele
# der Spiele-Basis. In Couch Quest/Max am 08.12.2026 erprobt und für gut befunden (Muster: sfx_sa3.py dort).
# Nur Python-Standardbibliothek; zum Schneiden und Umwandeln nach .ogg/.mp3/.wav wird ffmpeg gebraucht.
#
# Aufruf (Beispiele):
#   python stable_audio_sfx.py --text "Angry cat hiss, short and sharp" --sekunden 1 --aus E:/pfad/audio/sfx/fauchen.ogg
#   python stable_audio_sfx.py --text "Heavy rain on a city street at night" --sekunden 10 --schnitt schleife --aus regen.ogg
#   python stable_audio_sfx.py --auftraege sfx.json --ordner E:/pfad/audio/sfx     (Liste von {id, prompt, sekunden, loop?})
#
# Je Auftrag entstehen --fassungen Varianten (Standard 4): <name>_1.ogg ... <name>_4.ogg, daneben je <name>_n.json
# mit Prompt, Seed, Modell und Datum (für KI-Protokoll und Credits). Läuft ComfyUI nicht, startet das Skript es
# selbst (E:\Comfy\ComfyUI_windows_portable, AMD/ROCm) und lässt es weiterlaufen.
#
# Schnitt: "kurz" (Standard) entfernt Stille vorn/hinten, blendet weich und normalisiert auf -14 LUFS;
# "schleife" schneidet die Ränder ab und blendet das Ende 2 s in den Anfang (Ambiente, -20 LUFS); "aus" = roh.
import argparse
import array
import datetime
import json
import math
import os
import random
import shutil
import subprocess
import sys
import tempfile
import time
import urllib.parse
import urllib.request
import uuid
import wave

COMFY_DIR = r"E:\Comfy\ComfyUI_windows_portable"
SERVER = "http://127.0.0.1:8188"
MODELL = "stable_audio_3_small_sfx.safetensors"
TEXT_ENCODER = "t5gemma_b_b_ul2.safetensors"
SCHRITTE = 8
KURZ = ("silenceremove=start_periods=1:start_threshold=-50dB,areverse,silenceremove=start_periods=1:"
        "start_threshold=-50dB,afade=t=in:d=0.04,areverse,afade=t=in:d=0.003,loudnorm=I=-14:TP=-1")


def anfrage(pfad, daten=None):
    req = urllib.request.Request(SERVER + pfad)
    if daten is not None:
        req.data = json.dumps(daten).encode("utf-8")
        req.add_header("Content-Type", "application/json")
    with urllib.request.urlopen(req, timeout=60) as r:
        return r.read()


def laeuft():
    try:
        anfrage("/system_stats")
        return True
    except Exception:
        return False


def starten():
    py = os.path.join(COMFY_DIR, "python_embeded", "python.exe")
    main = os.path.join(COMFY_DIR, "ComfyUI", "main.py")
    log = open(os.path.join(COMFY_DIR, "comfyui-stable-audio.log"), "a", encoding="utf-8")
    flags = getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0) | getattr(subprocess, "DETACHED_PROCESS", 0)
    subprocess.Popen([py, "-s", main, "--windows-standalone-build", "--listen", "127.0.0.1", "--port", "8188"],
                     cwd=COMFY_DIR, stdout=log, stderr=subprocess.STDOUT, creationflags=flags)
    for _ in range(180):
        if laeuft():
            return
        time.sleep(1)
    sys.exit("ComfyUI startet nicht, siehe " + os.path.join(COMFY_DIR, "comfyui-stable-audio.log"))


def workflow(text, sekunden, seed, fassungen, praefix):
    return {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": MODELL}},
        "2": {"class_type": "CLIPLoader", "inputs": {"clip_name": TEXT_ENCODER, "type": "stable_audio", "device": "default"}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 0], "text": text}},
        "4": {"class_type": "EmptyLatentAudio", "inputs": {"seconds": sekunden, "batch_size": fassungen}},
        "5": {"class_type": "KSampler", "inputs": {
            "model": ["1", 0], "positive": ["3", 0], "negative": ["3", 0], "latent_image": ["4", 0], "seed": seed,
            "steps": SCHRITTE, "cfg": 1.0, "sampler_name": "lcm", "scheduler": "simple", "denoise": 1.0}},
        "6": {"class_type": "VAEDecodeAudio", "inputs": {"samples": ["5", 0], "vae": ["1", 2]}},
        "7": {"class_type": "SaveAudio", "inputs": {"audio": ["6", 0], "filename_prefix": praefix}},
    }


def ff(*args):
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", *map(str, args)], check=True)


def schleife(src, ziel_wav):
    """Ränder (0,5 s) weg, Ende 2 s in den Anfang überblenden, dann -20 LUFS."""
    roh = ziel_wav + ".roh.wav"
    ff("-i", src, "-ar", "44100", "-ac", "2", "-c:a", "pcm_s16le", roh)
    with wave.open(roh) as w:
        x = array.array("h", w.readframes(w.getnframes()))
    os.remove(roh)
    rand = int(0.5 * 44100) * 2
    x = x[rand:len(x) - rand]
    d = min(int(2.0 * 44100), len(x) // 8) * 2            # Überblendung in Samples (Stereo)
    y = x[:len(x) - d]
    for i in range(d):
        f = (i // 2) / (d // 2)
        y[i] = max(-32768, min(32767, int(x[i] * f + x[len(x) - d + i] * (1 - f))))
    tmp = ziel_wav + ".l.wav"
    with wave.open(tmp, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(44100)
        w.writeframes(y.tobytes())
    ff("-i", tmp, "-af", "loudnorm=I=-20:TP=-2", "-ar", "44100", ziel_wav)
    os.remove(tmp)


def speichern(flac, ziel, schnitt):
    os.makedirs(os.path.dirname(ziel) or ".", exist_ok=True)
    endung = os.path.splitext(ziel)[1].lower()
    if schnitt == "aus" and endung == ".flac":
        with open(ziel, "wb") as f:
            f.write(flac)
        return
    if not shutil.which("ffmpeg"):
        sys.exit("ffmpeg fehlt; mit --schnitt aus und --aus <name>.flac geht es ohne")
    with tempfile.TemporaryDirectory() as t:
        src = os.path.join(t, "roh.flac")
        with open(src, "wb") as f:
            f.write(flac)
        wav = os.path.join(t, "n.wav")
        if schnitt == "schleife":
            schleife(src, wav)
        elif schnitt == "kurz":
            ff("-i", src, "-af", KURZ, "-ar", "44100", wav)
        else:
            ff("-i", src, wav)
        codec = {".ogg": ["-c:a", "libvorbis", "-q:a", "5"], ".mp3": ["-c:a", "libmp3lame", "-q:a", "2"]}.get(endung, [])
        ff("-i", wav, *codec, ziel)


def erzeugen(prompt, sekunden, ziel, schnitt, fassungen, seed):
    laenge = max(1, math.ceil(sekunden))
    text = f"{prompt.rstrip('. ')}. Length: {laenge} seconds"
    seed = seed if seed is not None else random.randint(0, 2**32 - 1)
    start = time.time()
    antwort = json.loads(anfrage("/prompt", {"prompt": workflow(text, laenge + 1, seed, fassungen,
                                                                  "stable_audio_sfx/" + uuid.uuid4().hex[:8]),
                                              "client_id": "stable_audio_sfx_py"}))
    if antwort.get("node_errors"):
        sys.exit("ComfyUI lehnt den Auftrag ab: " + json.dumps(antwort["node_errors"], ensure_ascii=False))
    pid = antwort["prompt_id"]
    while True:
        time.sleep(1)
        verlauf = json.loads(anfrage("/history/" + pid))
        if pid in verlauf:
            status = verlauf[pid].get("status", {})
            if status.get("status_str") == "error":
                sys.exit("Fehler beim Erzeugen: " + json.dumps(status.get("messages"), ensure_ascii=False)[:2000])
            if status.get("completed"):
                break
    basis, endung = os.path.splitext(os.path.abspath(ziel))
    for n, d in enumerate(verlauf[pid]["outputs"]["7"]["audio"], 1):
        q = urllib.parse.urlencode({"filename": d["filename"], "subfolder": d["subfolder"], "type": d["type"]})
        datei = f"{basis}_{n}{endung}" if fassungen > 1 else basis + endung
        speichern(anfrage("/view?" + q), datei, schnitt)
        meta = {"werkzeug": "Stable Audio 3 Small SFX (Stability AI) über ComfyUI", "modell": MODELL,
                "text_encoder": TEXT_ENCODER, "lizenz": "Stability AI Community License",
                "datum": datetime.datetime.now().isoformat(timespec="seconds"), "seed": seed, "fassung": n,
                "text": text, "sekunden_latent": laenge + 1, "schritte": SCHRITTE, "schnitt": schnitt,
                "dauer_erzeugung_s": round(time.time() - start, 1)}
        with open(os.path.splitext(datei)[0] + ".json", "w", encoding="utf-8") as f:
            json.dump(meta, f, ensure_ascii=False, indent=2)
        print("Fertig:", datei, flush=True)


def main():
    p = argparse.ArgumentParser(description="Geräusche mit Stable Audio 3 Small SFX über ComfyUI erzeugen")
    p.add_argument("--text", help="Englische Beschreibung des Geräuschs (Quelle, Material, Raum, Länge des Ereignisses)")
    p.add_argument("--sekunden", type=float, default=2.0, help="gewünschte Länge; das Modell kann bis 2 Minuten")
    p.add_argument("--aus", help="Zieldatei (.ogg, .mp3, .wav oder .flac); bei mehreren Fassungen kommt _1, _2 ... dazu")
    p.add_argument("--auftraege", help="JSON-Liste von {id, prompt, sekunden, loop?} statt --text/--aus")
    p.add_argument("--ordner", help="Zielordner für --auftraege")
    p.add_argument("--format", default="ogg", choices=["ogg", "mp3", "wav", "flac"], help="Format für --auftraege")
    p.add_argument("--schnitt", default="kurz", choices=["kurz", "schleife", "aus"])
    p.add_argument("--fassungen", type=int, default=4, help="Varianten je Auftrag (in einem Lauf, kaum langsamer)")
    p.add_argument("--seed", type=int, help="fester Seed für Wiederholbarkeit; sonst zufällig")
    a = p.parse_args()
    if not ((a.text and a.aus) or (a.auftraege and a.ordner)):
        p.error("entweder --text und --aus oder --auftraege und --ordner angeben")

    if not laeuft():
        print("Starte ComfyUI ...", flush=True)
        starten()

    if a.auftraege:
        with open(a.auftraege, encoding="utf-8") as f:
            liste = json.load(f)
        for i, x in enumerate(liste):
            seed = None if a.seed is None else a.seed + i * 17
            erzeugen(x["prompt"], x.get("sekunden", a.sekunden), os.path.join(a.ordner, f"{x['id']}.{a.format}"),
                     "schleife" if x.get("loop") else a.schnitt, a.fassungen, seed)
    else:
        erzeugen(a.text, a.sekunden, a.aus, a.schnitt, a.fassungen, a.seed)


if __name__ == "__main__":
    main()
