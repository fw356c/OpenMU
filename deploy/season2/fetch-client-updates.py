#!/usr/bin/env python3
"""Fetches the newest client builds of fw356c/MuMain for the update server (update-server.conf, port 8082).

The Windows and Android workflows of MuMain publish each build as a GitHub Release (tags season2-pc-<run> and
season2-android-<run>). Three channels come from them: pc (pc-update.zip), android (the APK and android.json) and
android-data (android-data.zip: the Android data files, which the app downloads without installing a new APK). This
script picks the newest release of each channel through the public GitHub API (no token), downloads its update assets
into <root>/releases/<channel>-<run>/ and then points <root>/<channel> at it with a symlink swap, so the update server
never serves a half-written channel. Files that didn't change since the version served before are hard links to it, so
two versions cost little more than one. It verifies nothing: the launcher and the app check every signature and SHA-256
themselves.

    python3 fetch-client-updates.py <root> [--repo fw356c/MuMain] [--keep 2] [--quiet]

install-vps.sh runs it on every run and every 15 minutes (cron). Python standard library only.
"""

import argparse
import fcntl
import json
import os
import shutil
import sys
import tempfile
import time
import urllib.error
import urllib.request
import zipfile

API_URL = "https://api.github.com/repos/{repo}/releases?per_page=30"
USER_AGENT = "openmu-season2-update-fetch"
TIMEOUT_SECONDS = 60
ATTEMPTS = 3
RETRY_DELAY_SECONDS = 10
RELEASES_FOLDER = "releases"
STAGING_PREFIX = ".staging-"

# channel: (tag prefix, the release's assets the channel needs). The data channel before the APK channel: the APK holds
# no game data, so an app that installs it needs its data served already. An app older than the data goes on with what it
# has until the APK follows, in the same run.
CHANNELS = {
    "pc": ("season2-pc-", ["pc-update.zip"]),
    "android-data": ("season2-android-", ["android-data.zip"]),
    "android": ("season2-android-", ["android.json", "android.json.sig"]),
}
# A channel that stays as it is while another one couldn't be updated.
WAITS_FOR = {"android": "android-data"}
# The channels served from one archive of a signed manifest.json and its files/ (the PC launcher's format).
ARCHIVES = {
    "pc": "pc-update.zip",
    "android-data": "android-data.zip",
}


class FetchError(Exception):
    """A channel couldn't be updated; the message says why (in Portuguese, for the owner)."""


def main():
    arguments = parse_arguments()
    os.umask(0o022)  # nginx reads the files as another user
    root = os.path.abspath(arguments.root)
    os.makedirs(os.path.join(root, RELEASES_FOLDER), exist_ok=True)
    with open(os.path.join(root, ".lock"), "w") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        try:
            releases = get_json(API_URL.format(repo=arguments.repo))
        except FetchError as error:
            print(f"Aviso: {error}", file=sys.stderr)
            return 1

        failed = set()
        for channel in CHANNELS:
            if WAITS_FOR.get(channel) in failed:
                print(f"{channel}: espera o canal {WAITS_FOR[channel]}, que falhou.", file=sys.stderr)
                continue
            try:
                changed, message = update_channel(root, channel, releases, arguments.keep)
            except FetchError as error:
                failed.add(channel)
                print(f"{channel}: ERRO: {error}", file=sys.stderr)
                continue
            if changed or not arguments.quiet:
                print(f"{channel}: {message}")
    return 1 if failed else 0


def parse_arguments():
    parser = argparse.ArgumentParser(description="Fetches the newest MuMain client builds for the update server.")
    parser.add_argument("root", help="the folder the update server serves (it gets pc/, android/ and android-data/)")
    parser.add_argument("--repo", default="fw356c/MuMain", help="the GitHub repository of the client")
    parser.add_argument("--keep", type=int, default=2, help="versions kept per channel, the served one included")
    parser.add_argument("--quiet", action="store_true", help="print only changes and errors (for cron)")
    return parser.parse_args()


def update_channel(root, channel, releases, keep):
    """Serves the newest release of a channel; returns whether that changed what is served, and what happened."""
    prefix, required_assets = CHANNELS[channel]
    newest = newest_release(releases, prefix, required_assets)
    if newest is None:
        return False, f"nenhuma release {prefix}* com {', '.join(required_assets)} ainda; nada a servir."

    run, release = newest
    name = f"{channel}-{run}"
    target = os.path.join(root, RELEASES_FOLDER, name)
    if os.path.isdir(target):
        changed = point_channel_at(root, channel, name)
        prune(root, channel, name, keep)
        return changed, f"servindo {name}." if changed else f"já está em {name}."

    staging = tempfile.mkdtemp(prefix=STAGING_PREFIX, dir=os.path.join(root, RELEASES_FOLDER))
    try:
        os.chmod(staging, 0o755)  # mkdtemp makes it private; nginx reads it as another user
        if channel in ARCHIVES:
            stage_archive(release, staging, ARCHIVES[channel])
            link_unchanged_files(os.path.join(root, channel), staging)
        else:
            stage_android(release, staging)
        os.rename(staging, target)
    except BaseException:
        shutil.rmtree(staging, ignore_errors=True)
        raise
    point_channel_at(root, channel, name)
    prune(root, channel, name, keep)
    return True, f"atualizado para {name} ({release.get('tag_name')})."


def newest_release(releases, prefix, required_assets):
    """The (run, release) with the highest run number of a tag prefix that has the required assets, or None."""
    candidates = []
    for release in releases:
        tag = release.get("tag_name") or ""
        suffix = tag[len(prefix):]
        if release.get("draft") or release.get("prerelease") or not tag.startswith(prefix) or not suffix.isdigit():
            continue
        names = {asset.get("name") for asset in release.get("assets", [])}
        if all(asset in names for asset in required_assets):
            candidates.append((int(suffix), release))
    return max(candidates, key=lambda candidate: candidate[0], default=None)


def stage_archive(release, staging, archive_name):
    archive = os.path.join(staging, archive_name)
    download(asset_url(release, archive_name), archive)
    try:
        with zipfile.ZipFile(archive) as content:
            content.extractall(staging)  # extractall drops absolute paths and ".." components
    except zipfile.BadZipFile as error:
        raise FetchError(f"{archive_name} corrompido: {error}") from error
    finally:
        os.remove(archive)

    manifest = read_manifest(staging, "manifest.json")
    require_file(staging, "manifest.json.sig")
    entries = list(manifest.get("files", []))
    if manifest.get("launcher"):
        entries.append(manifest["launcher"])
    for entry in entries:
        require_file(staging, os.path.join("files", *entry["path"].split("/")))
    for pack in manifest.get("packs", []):
        require_file(staging, os.path.join("packs", os.path.basename(pack["name"])))


def stage_android(release, staging):
    for name in CHANNELS["android"][1]:
        download(asset_url(release, name), os.path.join(staging, name))
    apk = read_manifest(staging, "android.json").get("apk", "")
    if not apk or "/" in apk or apk.startswith("."):
        raise FetchError(f"android.json com nome de APK inválido: {apk!r}")
    download(asset_url(release, apk), os.path.join(staging, apk))


def link_unchanged_files(served_channel, staging):
    """Replaces the files that didn't change since the served version with hard links to it (saves disk)."""
    try:
        previous = read_manifest(served_channel, "manifest.json")
    except FetchError:
        return
    previous_hashes = dict(hashed_files(previous))
    for relative, sha256 in hashed_files(read_manifest(staging, "manifest.json")):
        if previous_hashes.get(relative) != sha256:
            continue
        old_file = os.path.join(served_channel, relative)
        new_file = os.path.join(staging, relative)
        try:
            if os.path.getsize(old_file) == os.path.getsize(new_file):
                temporary = new_file + ".link"
                os.link(old_file, temporary)
                os.replace(temporary, new_file)
        except OSError:
            continue  # a plain copy works as well


def hashed_files(manifest):
    """The (path in the channel, SHA-256) of a manifest's files and packs."""
    for entry in manifest.get("files", []):
        yield os.path.join("files", *entry["path"].split("/")), entry.get("sha256")
    for pack in manifest.get("packs", []):
        yield os.path.join("packs", os.path.basename(pack["name"])), pack.get("sha256")


def point_channel_at(root, channel, name):
    """Points <root>/<channel> at releases/<name> atomically; returns whether it pointed elsewhere."""
    link = os.path.join(root, channel)
    relative_target = os.path.join(RELEASES_FOLDER, name)  # relative: the same inside the nginx container
    if os.path.islink(link) and os.readlink(link) == relative_target:
        return False
    if os.path.exists(link) and not os.path.islink(link):
        raise FetchError(f"{link} existe e não é um link; remova-o para o script cuidar dele.")
    temporary = os.path.join(root, f".{channel}.new")
    if os.path.lexists(temporary):
        os.remove(temporary)
    os.symlink(relative_target, temporary)
    os.replace(temporary, link)
    return True


def prune(root, channel, served, keep):
    """Removes the oldest versions of a channel beyond <keep> (never the served one) and abandoned stagings."""
    releases_folder = os.path.join(root, RELEASES_FOLDER)
    versions = []
    for entry in os.listdir(releases_folder):
        path = os.path.join(releases_folder, entry)
        if entry.startswith(STAGING_PREFIX) and time.time() - os.path.getmtime(path) > 24 * 3600:
            shutil.rmtree(path, ignore_errors=True)
            continue
        suffix = entry[len(channel) + 1:]
        if entry.startswith(f"{channel}-") and suffix.isdigit() and entry != served:
            versions.append((int(suffix), path))
    versions.sort(reverse=True)
    for _, path in versions[max(keep - 1, 0):]:
        shutil.rmtree(path, ignore_errors=True)


def asset_url(release, name):
    for asset in release.get("assets", []):
        if asset.get("name") == name:
            return asset["browser_download_url"]
    raise FetchError(f"a release {release.get('tag_name')} não tem {name}.")


def read_manifest(folder, name):
    path = os.path.join(folder, name)
    try:
        with open(path, encoding="utf-8") as file:
            return json.load(file)
    except (OSError, ValueError) as error:
        raise FetchError(f"não consegui ler {name}: {error}") from error


def require_file(folder, relative):
    if not os.path.isfile(os.path.join(folder, relative)):
        raise FetchError(f"falta {relative} no pacote.")


def open_url(url, accept):
    request = urllib.request.Request(url, headers={"User-Agent": USER_AGENT, "Accept": accept})
    last_error = None
    for attempt in range(1, ATTEMPTS + 1):
        try:
            return urllib.request.urlopen(request, timeout=TIMEOUT_SECONDS)
        except OSError as error:  # URLError and HTTPError included
            last_error = error
            if isinstance(error, urllib.error.HTTPError) and error.code == 404:
                break
            if attempt < ATTEMPTS:
                time.sleep(RETRY_DELAY_SECONDS)
    raise FetchError(f"falha ao acessar {url}: {last_error}")


def get_json(url):
    with open_url(url, "application/vnd.github+json") as response:
        try:
            return json.load(response)
        except ValueError as error:
            raise FetchError(f"resposta inválida da API do GitHub: {error}") from error


def download(url, path):
    with open_url(url, "application/octet-stream") as response, open(path, "wb") as file:
        shutil.copyfileobj(response, file, 1024 * 1024)


if __name__ == "__main__":
    sys.exit(main())
