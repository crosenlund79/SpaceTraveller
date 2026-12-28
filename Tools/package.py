"""Zips a finished Windows build for release and unpacks the zip beside it, so the playtests run on exactly what is published.
Usage: python Tools/package.py M005"""
import hashlib, pathlib, shutil, sys, zipfile
name = sys.argv[1]; builds = pathlib.Path("C:/FrogBox/Builds/SpaceTraveller"); src = builds / name; out = builds / f"HumanityScattered-{name}-Windows.zip"; check = builds / f"{name}-release-check"
if not (src / "HumanityScattered.exe").exists(): sys.exit(f"NOT RUN: no build in {src}")
fonts = pathlib.Path(__file__).parent.parent / "Assets/HumanityScattered/Fonts"
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for f in sorted(src.rglob("*")):
        if f.is_file() and not any(k in part for part in f.relative_to(src).parts for k in ("DoNotShip", "DontShip")): z.write(f, "HumanityScattered/" + f.relative_to(src).as_posix())
    for lic in ("Rajdhani-OFL.txt", "ShareTechMono-OFL.txt"): z.write(fonts / lic, "HumanityScattered/Licences/" + lic)
    count = len(z.namelist())
if check.exists(): shutil.rmtree(check)
with zipfile.ZipFile(out) as z: assert z.testzip() is None; z.extractall(check)
print(f"{out}\n{count} files, {out.stat().st_size / 1e6:.1f} MB\nSHA-256 {hashlib.sha256(out.read_bytes()).hexdigest()}\nunpacked to {check}")
