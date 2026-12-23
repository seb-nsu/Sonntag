# ACE-Step 1.5 (Musik lokal) über ComfyUI erzeugen, für alle Spiele der Spiele-Basis.
# Nur Python-Standardbibliothek; zum Umwandeln nach .ogg/.mp3 wird ffmpeg gebraucht.
#
# Aufruf (Beispiele):
#   python ace_step.py --tags "[Instrumental] retro game soundtrack, chiptune, cheerful" \
#       --bpm 120 --tonart "C major" --sekunden 90 --aus E:/pfad/audio/musik/titel.ogg
#   python ace_step.py --tags "german schlager, male vocals" --text-datei lied.txt --sprache de --aus lied.ogg
#
# Läuft ComfyUI nicht, startet das Skript es selbst (E:\Comfy\ComfyUI_windows_portable, AMD/ROCm)
# und lässt es danach weiterlaufen. Neben die Audiodatei kommt <name>.json mit allen Einstellungen
# (für KI-Protokoll und Credits).
import argparse
import datetime
import json
import os
import random
import shutil
import subprocess
import sys
import time
import urllib.parse
import urllib.request
import uuid

COMFY_DIR = r"E:\Comfy\ComfyUI_windows_portable"
SERVER = "http://127.0.0.1:8188"
MODELL = "acestep_v1.5_turbo.safetensors"
TEXT_ENCODER = ("qwen_0.6b_ace15.safetensors", "qwen_4b_ace15.safetensors")
VAE = "ace_1.5_vae.safetensors"


def anfrage(pfad, daten=None):
    req = urllib.request.Request(SERVER + pfad)
    if daten is not None:
        req.data = json.dumps(daten).encode("utf-8")
        req.add_header("Content-Type", "application/json")
    with urllib.request.urlopen(req, timeout=30) as r:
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
    log = open(os.path.join(COMFY_DIR, "comfyui-ace-step.log"), "a", encoding="utf-8")
    flags = getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0) | getattr(subprocess, "DETACHED_PROCESS", 0)
    subprocess.Popen([py, "-s", main, "--windows-standalone-build", "--listen", "127.0.0.1", "--port", "8188"],
                     cwd=COMFY_DIR, stdout=log, stderr=subprocess.STDOUT, creationflags=flags)
    for _ in range(180):
        if laeuft():
            return
        time.sleep(1)
    sys.exit("ComfyUI startet nicht, siehe " + os.path.join(COMFY_DIR, "comfyui-ace-step.log"))


def workflow(a, seed, praefix):
    return {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": MODELL, "weight_dtype": "default"}},
        "2": {"class_type": "ModelSamplingAuraFlow", "inputs": {"model": ["1", 0], "shift": 3.0}},
        "3": {"class_type": "DualCLIPLoader", "inputs": {"clip_name1": TEXT_ENCODER[0], "clip_name2": TEXT_ENCODER[1],
                                                         "type": "ace", "device": "default"}},
        "4": {"class_type": "VAELoader", "inputs": {"vae_name": VAE}},
        "5": {"class_type": "TextEncodeAceStepAudio1.5", "inputs": {
            "clip": ["3", 0], "tags": a.tags, "lyrics": a.lyrics, "seed": seed, "bpm": a.bpm,
            "duration": a.sekunden, "timesignature": a.takt, "language": a.sprache, "keyscale": a.tonart,
            "generate_audio_codes": True, "cfg_scale": 2.0, "temperature": 0.85, "top_p": 0.9, "top_k": 0,
            "min_p": 0.0}},
        "6": {"class_type": "ConditioningZeroOut", "inputs": {"conditioning": ["5", 0]}},
        "7": {"class_type": "EmptyAceStep1.5LatentAudio", "inputs": {"seconds": a.sekunden, "batch_size": 1}},
        "8": {"class_type": "KSampler", "inputs": {
            "model": ["2", 0], "positive": ["5", 0], "negative": ["6", 0], "latent_image": ["7", 0],
            "seed": seed, "steps": a.schritte, "cfg": 1.0, "sampler_name": "euler", "scheduler": "simple",
            "denoise": 1.0}},
        "9": {"class_type": "VAEDecodeAudio", "inputs": {"samples": ["8", 0], "vae": ["4", 0]}},
        "10": {"class_type": "SaveAudio", "inputs": {"audio": ["9", 0], "filename_prefix": praefix}},
    }


def main():
    p = argparse.ArgumentParser(description="Musik mit ACE-Step 1.5 über ComfyUI erzeugen")
    p.add_argument("--tags", required=True, help="Stil-Prompt (Genre, Instrumente, Stimmung); [Instrumental] für ohne Gesang")
    p.add_argument("--lyrics", default="", help="Liedtext; leer = instrumental")
    p.add_argument("--text-datei", help="Liedtext aus Datei (UTF-8) statt --lyrics")
    p.add_argument("--bpm", type=int, default=120)
    p.add_argument("--tonart", default="C major", help='z. B. "C major", "A minor"')
    p.add_argument("--takt", default="4", choices=["2", "3", "4", "6"])
    p.add_argument("--sprache", default="en", help="Sprache des Liedtexts, z. B. de, en")
    p.add_argument("--sekunden", type=float, default=90.0)
    p.add_argument("--schritte", type=int, default=8, help="Turbo-Modell: 8")
    p.add_argument("--seed", type=int, help="fester Seed für Wiederholbarkeit; sonst zufällig")
    p.add_argument("--aus", required=True, help="Zieldatei (.ogg, .mp3, .wav oder .flac)")
    a = p.parse_args()
    if a.text_datei:
        with open(a.text_datei, encoding="utf-8") as f:
            a.lyrics = f.read()

    if not laeuft():
        print("Starte ComfyUI ...", flush=True)
        starten()

    seed = a.seed if a.seed is not None else random.randint(0, 2**32 - 1)
    praefix = "ace_step/" + uuid.uuid4().hex[:8]
    start = time.time()
    antwort = json.loads(anfrage("/prompt", {"prompt": workflow(a, seed, praefix), "client_id": "ace_step_py"}))
    if antwort.get("node_errors"):
        sys.exit("ComfyUI lehnt den Auftrag ab: " + json.dumps(antwort["node_errors"], ensure_ascii=False))
    pid = antwort["prompt_id"]
    print(f"Erzeuge (Seed {seed}) ...", flush=True)

    while True:
        time.sleep(2)
        verlauf = json.loads(anfrage("/history/" + pid))
        if pid in verlauf:
            eintrag = verlauf[pid]
            status = eintrag.get("status", {})
            if status.get("status_str") == "error":
                sys.exit("Fehler beim Erzeugen: " + json.dumps(status.get("messages"), ensure_ascii=False)[:2000])
            if status.get("completed"):
                break

    datei = eintrag["outputs"]["10"]["audio"][0]
    query = urllib.parse.urlencode({"filename": datei["filename"], "subfolder": datei["subfolder"], "type": datei["type"]})
    flac = anfrage("/view?" + query)

    ziel = os.path.abspath(a.aus)
    os.makedirs(os.path.dirname(ziel), exist_ok=True)
    endung = os.path.splitext(ziel)[1].lower()
    if endung == ".flac":
        with open(ziel, "wb") as f:
            f.write(flac)
    else:
        if not shutil.which("ffmpeg"):
            sys.exit("ffmpeg fehlt; mit --aus <name>.flac geht es ohne")
        tmp = ziel + ".tmp.flac"
        with open(tmp, "wb") as f:
            f.write(flac)
        codec = {".ogg": ["-c:a", "libvorbis", "-q:a", "6"], ".mp3": ["-c:a", "libmp3lame", "-q:a", "2"]}.get(endung, [])
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", tmp, *codec, ziel], check=True)
        os.remove(tmp)

    meta = {
        "werkzeug": "ACE-Step 1.5 über ComfyUI", "modell": MODELL, "text_encoder": list(TEXT_ENCODER), "vae": VAE,
        "datum": datetime.datetime.now().isoformat(timespec="seconds"), "seed": seed, "tags": a.tags,
        "lyrics": a.lyrics, "bpm": a.bpm, "tonart": a.tonart, "takt": a.takt, "sprache": a.sprache,
        "sekunden": a.sekunden, "schritte": a.schritte, "dauer_erzeugung_s": round(time.time() - start, 1),
    }
    with open(os.path.splitext(ziel)[0] + ".json", "w", encoding="utf-8") as f:
        json.dump(meta, f, ensure_ascii=False, indent=2)
    print(f"Fertig in {meta['dauer_erzeugung_s']} s: {ziel}")


if __name__ == "__main__":
    main()
