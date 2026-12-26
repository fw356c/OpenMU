---
title: Character avatars
sidebar_label: Character avatars
description: Pictures of the characters, which players upload on the website and which the website and the game client show.
---

# Character avatars

Every character can have an **avatar**: a round picture which the website shows
next to the character (ranking, character profile, staff) and which the open
source game client shows in the game. Players upload it on the website, on the
account page; it is **published right away**, without an approval. An operator
removes an unwanted avatar in the admin panel, and the player may upload another
one.

## For players

On the account page of the website, below the account, the section **Avatar**:

1. choose the character and a picture (PNG, JPG or WebP, at most 2 MB and
   4096x4096 pixels);
2. drag and zoom the picture in the round preview;
3. **Enviar avatar** (send). **Remover avatar** removes it.

The server cuts out the chosen square and stores it with 128x128 pixels as PNG,
without the metadata of the file (EXIF, location, comments). An account may
upload 10 avatars per hour, for all its characters together.

## For operators

The editor of a character (Accounts > the account > the character) shows its
avatar with the button **Remove avatar**. The removal is recorded in the audit
history (`avatars_remove`), and so is every upload of the website, with the name
of the API key, the account, the character and the size of the file.

The avatars are files, one PNG per character, named after the identifier of the
character: a renamed character keeps its avatar, and a new character with the name
of a deleted one doesn't get the old picture. The directory is set with
`AdminPanel:Avatars:Path` (default: `avatars` in the working directory). In the
Docker setup of the Season 2 server it's the volume `avatars`, and the daily backup
writes an archive `avatars-<date>.tar.gz` next to the database dumps.

## API

| Request | Authentication | Answers |
|---|---|---|
| `GET /api/avatar/{name}` (and `HEAD`) | none | `200 image/png` (128x128) with `ETag`, `Last-Modified` and `Cache-Control: public, max-age=300`; `304` for a matching `If-None-Match`; `404` without an avatar |
| `PUT /api/website/accounts/{account}/characters/{name}/avatar?x=&y=&size=` | website key with the function **Avatars** | `200 { characterName, url, etag }`; `400` not a usable picture or the square doesn't fit; `404` the account has no such character; `413` over 2 MiB; `429` with `Retry-After` after 10 uploads in an hour |
| `DELETE /api/website/accounts/{account}/characters/{name}/avatar` | website key with the function **Avatars** | `204`, also when there was no avatar; `404` the account has no such character |

* The name is matched without regard to the case, preferring the exact name; a name
  which doesn't exist answers like a character without avatar, so the read tells
  nothing about accounts.
* The body of the `PUT` is the file itself (e.g. `Content-Type: image/jpeg`), not
  a form. `x`, `y` and `size` are the square in pixels of the picture as it's
  shown (upright, after the orientation of a JPEG photo); without them the square
  around the centre is taken.
* Like a [login ticket](../admin-panel/authentication.md), the upload trusts the
  key: the website sends the login name of its own session, after it checked the
  password at the login. The server checks that the character belongs to that
  account.

### Where the avatars are public

The admin panel itself stays private. Only the read of the avatars is public, in
two places, with the same path and answers:

* **For the game client:** the service `avatar-proxy` of
  `deploy/season2/docker-compose.yml`, an nginx on port **8081** of the game
  server which passes only `GET /api/avatar/{name}` to the panel (everything else
  answers `404`) and caches the pictures for 5 minutes. The client uses
  `AvatarBaseUrl=http://<public IP of the game server>:8081` in the section
  `[CONNECTION SETTINGS]` of its `config.ini` and reads
  `<AvatarBaseUrl>/api/avatar/{name}`.
* **For the website:** nginx of the website (`deploy/site/install-site.sh`) passes
  `https://<site>/api/avatar/{name}` to the panel through the private network. The
  pages of an HTTPS site can't show pictures of a plain HTTP address, so the site
  doesn't use port 8081.

## Setting it up (Season 2 server)

1. On the game server's VM: `bash ~/install-vps.sh`. It updates the server, adds
   the volume of the avatars and the `avatar-proxy`, and opens port 8081 in the
   firewall of the machine. In the cloud, open **TCP 8081** from anywhere (on
   Oracle: the Security List of the subnet), like the ports of the game.
2. In the admin panel, API keys > **Change** on the key of the website, and select
   **Upload and remove avatars of the characters of the logged-in account**.
3. On the website's VM: `bash ~/install-site.sh`. It installs the new version of the
   plugin OpenMU Season 2 (the avatar section and the pictures in the pages) and
   the nginx rule for `/api/avatar/`.
