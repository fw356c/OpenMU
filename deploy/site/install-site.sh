#!/usr/bin/env bash
# Installs the website of the season 2 server (WordPress with the theme OpenMU Classic, the plugin OpenMU WP Connect
# and our part in deploy/site/wordpress: the child theme MU Season 2 Dark, the plugin OpenMU Season 2 and the
# Portuguese translations) on a fresh Ubuntu VM (22.04 or 24.04, ARM or x86), or updates it when it runs again. Made for Oracle's
# small x86 VM (1 GB): nginx, PHP-FPM and MariaDB with little memory, a swap file and a short page cache.
# Run it as the user "ubuntu" (it uses sudo):
#
#   curl -fsSL https://raw.githubusercontent.com/fw356c/OpenMU/season2/deploy/site/install-site.sh -o install-site.sh
#   DOMAIN=meumu.duckdns.org PANEL_URL=http://10.0.0.123:8080 bash install-site.sh
#
# DOMAIN: the address of the site; its DNS must point to the public IP of this VM (for HTTPS).
# SITE_ALIASES: other addresses of the same site, separated by spaces (e.g. "www.meumu.com.br meumu.duckdns.org"):
#   each gets its own certificate and redirects to https://DOMAIN. When DOMAIN changes, the old one joins them by
#   itself, so links and launchers with the old address keep working. Kept for later runs; SITE_ALIASES="" drops them.
# PANEL_URL: the admin panel of the game server as this VM reaches it: the private IP of the game server's VM in
#   the same VCN and port 8080 (the game server opens it with SITE_IP, see deploy/season2/VPS.md).
# Optional: ADMIN_EMAIL (WordPress and Let's Encrypt), THEME_REF and PLUGIN_REF (commits of the theme and the
#   plugin), SITE_REF (branch of our part, season2),
#   SITE_FILES (a local copy of deploy/site/wordpress instead), SKIN_ZIP (the zip of the owner's licensed site
#   template "darks"; else the first ~/darks*.zip; kept for later runs; SKIN=0 removes the skin), BRAND_ZIP (the
#   zip with the server's logo and icons; else the first ~/mu-skadi-site*.zip) and SITE_NAME (Mu Skadi), INSTALL_DIR
#   (/opt/openmu-site), SKIP_TLS=1 (no certificate, plain HTTP).
#
# The API key of the panel is asked on the terminal (it is not shown and doesn't land in the shell history) and kept
# in wp-config.php. Running it again updates WordPress, the theme and the plugin and asks for the key only while
# there is none; to replace a key: KEEP_API_KEY=0 bash install-site.sh.

set -euo pipefail

DOMAIN="${DOMAIN:-}"
PANEL_URL="${PANEL_URL:-}"
INSTALL_DIR="${INSTALL_DIR:-/opt/openmu-site}"
WEB_ROOT="/var/www/openmu-site"
THEME_REPO="https://github.com/nolt/openmu-wp-classic-theme.git"
PLUGIN_REPO="https://github.com/nolt/openmu-wp-connect.git"
# The commits checked with this script; newer ones may change pages or settings.
THEME_REF="${THEME_REF:-34d0e06775069fb08033e2a41ce3e1d20d1e44a6}"
PLUGIN_REF="${PLUGIN_REF:-f6e0cc44d9c11dacd2c6923dd4f50e3a3f06b78d}"
# Our theme, plugin and translations: deploy/site/wordpress of this branch (SITE_FILES=<folder> uses a local copy).
SITE_REPO="${SITE_REPO:-https://github.com/fw356c/OpenMU.git}"
SITE_REF="${SITE_REF:-season2}"
# The name of the server on the site, set together with its logo.
SITE_NAME="${SITE_NAME:-Mu Skadi}"

log() { printf '\n\033[1;32m==> %s\033[0m\n' "$*"; }
fail() { printf '\n\033[1;31mERRO: %s\033[0m\n' "$*" >&2; exit 1; }

[[ $EUID -ne 0 ]] || fail "rode como o usuário normal (ubuntu), não como root; o script usa sudo quando precisa."
. /etc/os-release
[[ "${ID:-}" == "ubuntu" ]] || fail "este script é para Ubuntu (achei ${PRETTY_NAME:-desconhecido})."

env_file="$INSTALL_DIR/site.env"
# A second run takes the settings of the first one.
old_domain=""
if sudo test -f "$env_file"; then
    old_domain=$(sudo sed -n 's/^DOMAIN=//p' "$env_file")
    [[ -n "$DOMAIN" ]] || DOMAIN=$old_domain
    [[ -n "$PANEL_URL" ]] || PANEL_URL=$(sudo sed -n 's/^PANEL_URL=//p' "$env_file")
    [[ -n "${SITE_ALIASES+set}" ]] || SITE_ALIASES=$(sudo sed -n 's/^SITE_ALIASES=//p' "$env_file")
fi
[[ "$DOMAIN" =~ ^[A-Za-z0-9.-]+\.[A-Za-z]{2,}$ ]] || fail "informe o endereço do site: DOMAIN=meumu.duckdns.org bash install-site.sh"
# The other addresses: the old domain when it changes, without the main one and without repeats.
aliases=()
for name in ${SITE_ALIASES:-} $([[ -n "$old_domain" && "$old_domain" != "$DOMAIN" ]] && echo "$old_domain"); do
    name=${name,,}
    [[ "$name" =~ ^[a-z0-9.-]+\.[a-z]{2,}$ ]] || fail "endereço inválido em SITE_ALIASES: $name"
    [[ "$name" == "${DOMAIN,,}" || " ${aliases[*]:-} " == *" $name "* ]] || aliases+=("$name")
done
SITE_ALIASES="${aliases[*]:-}"
[[ "$PANEL_URL" =~ ^https?://[^/]+$ ]] || fail "informe o painel do servidor do jogo: PANEL_URL=http://<IP privado da VM do MU>:8080 bash install-site.sh"
ADMIN_EMAIL="${ADMIN_EMAIL:-}"

wp() { sudo -u www-data -- env WP_CLI_CACHE_DIR=/var/cache/wp-cli /usr/local/bin/wp --path="$WEB_ROOT" --quiet "$@"; }
apt_update() {
    local attempt
    for attempt in 1 2 3; do
        sudo apt-get update -qq && return 0
        echo "    apt-get update falhou (tentativa $attempt de 3); tentando de novo em 20 s..."
        sleep 20
    done
    echo "    Aviso: apt-get update falhou; seguindo com as listas de pacotes que já existem."
}
random() { head -c 96 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | cut -c "1-$1"; }

log "1/7 Memória e pacotes"
mem_mb=$(awk '/MemTotal/ {print int($2 / 1024)}' /proc/meminfo)
if (( mem_mb < 3500 )) && ! swapon --show | grep -q .; then
    echo "Pouca memória (${mem_mb} MB): criando swap de 2 GB."
    sudo fallocate -l 2G /swapfile
    sudo chmod 600 /swapfile
    sudo mkswap /swapfile >/dev/null
    sudo swapon /swapfile
    grep -q '^/swapfile' /etc/fstab || echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab >/dev/null
fi
packages=(nginx mariadb-server php-fpm php-mysql php-curl php-xml php-mbstring php-zip php-gd php-intl
    certbot git curl ca-certificates cron patch unzip)
missing=()
for package in "${packages[@]}"; do dpkg -s "$package" >/dev/null 2>&1 || missing+=("$package"); done
if ((${#missing[@]} > 0)); then
    apt_update
    sudo DEBIAN_FRONTEND=noninteractive apt-get install -y -qq "${missing[@]}" >/dev/null
fi
php_version=$(php -r 'echo PHP_MAJOR_VERSION . "." . PHP_MINOR_VERSION;')
php_fpm="php$php_version-fpm"
if [[ ! -x /usr/local/bin/wp ]] || ! /usr/local/bin/wp --version --allow-root >/dev/null 2>&1; then
    sudo curl -fsSL https://raw.githubusercontent.com/wp-cli/builds/gh-pages/phar/wp-cli.phar -o /usr/local/bin/wp
    sudo chmod 755 /usr/local/bin/wp
fi
echo "PHP $php_version, $(/usr/local/bin/wp --version --allow-root)."

log "2/7 Pouca memória: MariaDB e PHP"
# MariaDB: a site of a game server has a few MB of data; the defaults reserve far more than the VM can spare.
sudo tee /etc/mysql/mariadb.conf.d/90-openmu-site.cnf >/dev/null <<'EOF'
# Written by install-site.sh: little memory for a small site.
[mysqld]
innodb_buffer_pool_size = 64M
innodb_log_buffer_size = 4M
key_buffer_size = 8M
max_connections = 30
performance_schema = OFF
tmp_table_size = 16M
max_heap_table_size = 16M
EOF
# PHP-FPM: processes only while there are requests, at most 4 (about 40-60 MB each).
pool="/etc/php/$php_version/fpm/pool.d/www.conf"
sudo sed -i -E \
    -e 's/^;?pm = .*/pm = ondemand/' \
    -e 's/^;?pm\.max_children = .*/pm.max_children = 4/' \
    -e 's/^;?pm\.process_idle_timeout = .*/pm.process_idle_timeout = 30s/' \
    -e 's/^;?pm\.max_requests = .*/pm.max_requests = 500/' "$pool"
sudo tee "/etc/php/$php_version/fpm/conf.d/90-openmu-site.ini" >/dev/null <<'EOF'
; Written by install-site.sh.
memory_limit = 128M
upload_max_filesize = 32M
post_max_size = 32M
opcache.memory_consumption = 64
opcache.max_accelerated_files = 8000
EOF
sudo systemctl restart mariadb "$php_fpm"
sudo systemctl enable mariadb "$php_fpm" nginx cron >/dev/null 2>&1

log "3/7 Banco e configuração"
sudo mkdir -p "$INSTALL_DIR/backups"
sudo chmod 700 "$INSTALL_DIR"
if ! sudo test -f "$env_file"; then
    sudo tee "$env_file" >/dev/null <<EOF
# Written by install-site.sh. Passwords are random; keep this file private.
DOMAIN=$DOMAIN
SITE_ALIASES=$SITE_ALIASES
PANEL_URL=$PANEL_URL
DB_PASSWORD=$(random 32)
WP_ADMIN_USER=admin
WP_ADMIN_PASSWORD=$(random 20)
EOF
    sudo chmod 600 "$env_file"
else
    sudo sed -i -e "s|^DOMAIN=.*|DOMAIN=$DOMAIN|" -e "s|^PANEL_URL=.*|PANEL_URL=$PANEL_URL|" "$env_file"
    if sudo grep -q '^SITE_ALIASES=' "$env_file"; then
        sudo sed -i "s|^SITE_ALIASES=.*|SITE_ALIASES=$SITE_ALIASES|" "$env_file"
    else
        sudo sed -i "/^DOMAIN=/a SITE_ALIASES=$SITE_ALIASES" "$env_file"
    fi
fi
setting() { sudo sed -n "s/^$1=//p" "$env_file"; }
db_password=$(setting DB_PASSWORD)
sudo mysql <<EOF
CREATE DATABASE IF NOT EXISTS wordpress CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER IF NOT EXISTS 'wordpress'@'localhost' IDENTIFIED BY '$db_password';
ALTER USER 'wordpress'@'localhost' IDENTIFIED BY '$db_password';
GRANT ALL PRIVILEGES ON wordpress.* TO 'wordpress'@'localhost';
FLUSH PRIVILEGES;
EOF

log "4/7 nginx e HTTPS ($DOMAIN)"
sudo mkdir -p "$WEB_ROOT" /var/cache/nginx/openmu-site /var/cache/nginx/openmu-avatars /var/cache/wp-cli
sudo chown www-data: "$WEB_ROOT" /var/cache/nginx/openmu-site /var/cache/nginx/openmu-avatars /var/cache/wp-cli
cert_dir="/etc/letsencrypt/live/$DOMAIN"
# IPv6 too where the kernel has it.
ipv6=0
[[ -e /proc/net/if_inet6 ]] && ipv6=1
listen_on() { # <port and options>
    if [[ $ipv6 == 1 ]]; then echo "listen $1; listen [::]:$1;"; else echo "listen $1;"; fi
}
write_nginx() {
    local listen tls=""
    if sudo test -f "$cert_dir/fullchain.pem"; then
        # "listen ... http2" works on the nginx of Ubuntu 22.04 and 24.04 (older than "http2 on").
        listen=$(listen_on "443 ssl http2")
        tls="ssl_certificate $cert_dir/fullchain.pem; ssl_certificate_key $cert_dir/privkey.pem;
    ssl_protocols TLSv1.2 TLSv1.3; ssl_session_cache shared:SSL:5m; ssl_session_timeout 1d;"
    else
        listen=$(listen_on 80)
    fi
    # Pages are cached for a minute for visitors; logged-in users, players (cookie of the plugin), forms and the
    # account page always go to PHP. The plugin itself caches the answers of the game server.
    sudo tee /etc/nginx/sites-available/openmu-site >/dev/null <<EOF
# Written by install-site.sh; it's written again on each run.
fastcgi_cache_path /var/cache/nginx/openmu-site levels=1:2 keys_zone=openmu_site:10m max_size=100m inactive=10m use_temp_path=off;
proxy_cache_path /var/cache/nginx/openmu-avatars levels=1:2 keys_zone=openmu_avatars:2m max_size=50m inactive=1h use_temp_path=off;

server {
    $listen
    server_name $DOMAIN;
    $tls
    root $WEB_ROOT;
    index index.php;
    client_max_body_size 32m;

    set \$skip_cache 0;
    if (\$request_method = POST) { set \$skip_cache 1; }
    if (\$query_string != "") { set \$skip_cache 1; }
    if (\$request_uri ~* "/wp-admin/|/wp-login\.php|/wp-json/|/xmlrpc\.php|/account/|/conta/|sitemap") { set \$skip_cache 1; }
    if (\$http_cookie ~* "wordpress_logged_in|wp-postpass|comment_author|openmu_wp_connect_session") { set \$skip_cache 1; }

    location / { try_files \$uri \$uri/ /index.php?\$args; }
    # The avatars of the characters (the plugin OpenMU Season 2 shows them): only this read of the game server's admin
    # panel, which stays private; nginx keeps them 5 minutes and answers If-None-Match itself.
    location ~ "^/api/avatar/[^/]{1,32}\$" {
        limit_except GET { deny all; }
        proxy_pass $PANEL_URL;
        proxy_pass_request_body off;
        proxy_set_header Content-Length "";
        proxy_set_header Cookie "";
        proxy_set_header Authorization "";
        proxy_hide_header Set-Cookie;
        proxy_connect_timeout 3s;
        proxy_read_timeout 10s;
        proxy_cache openmu_avatars;
        proxy_cache_valid 200 5m;
        proxy_cache_valid 404 1m;
        proxy_cache_revalidate on;
        proxy_cache_lock on;
        proxy_cache_use_stale error timeout updating http_500 http_502 http_503 http_504;
        access_log off;
    }
    location = /xmlrpc.php { deny all; }
    location ~ /\.(?!well-known) { deny all; }
    location ~* \.(css|js|png|jpg|jpeg|gif|webp|svg|ico|woff2?|ttf)\$ { expires 7d; access_log off; try_files \$uri =404; }

    location ~ \.php\$ {
        include snippets/fastcgi-php.conf;
        fastcgi_pass unix:/run/php/php$php_version-fpm.sock;
        fastcgi_cache openmu_site;
        fastcgi_cache_key "\$scheme\$request_method\$host\$request_uri";
        fastcgi_cache_valid 200 1m;
        fastcgi_cache_bypass \$skip_cache;
        fastcgi_no_cache \$skip_cache;
        add_header X-Cache \$upstream_cache_status;
    }
}
EOF
    if sudo test -f "$cert_dir/fullchain.pem"; then
        sudo tee -a /etc/nginx/sites-available/openmu-site >/dev/null <<EOF

server {
    $(listen_on 80)
    server_name $DOMAIN;
    location /.well-known/acme-challenge/ { root $WEB_ROOT; }
    location / { return 301 https://\$host\$request_uri; }
}
EOF
    fi
    # The other addresses only redirect to the main one, each over HTTPS with its own certificate once it has one.
    local name scheme=http
    sudo test -f "$cert_dir/fullchain.pem" && scheme=https
    for name in "${aliases[@]}"; do
        if sudo test -f "/etc/letsencrypt/live/$name/fullchain.pem"; then
            sudo tee -a /etc/nginx/sites-available/openmu-site >/dev/null <<EOF

server {
    $(listen_on "443 ssl http2")
    server_name $name;
    ssl_certificate /etc/letsencrypt/live/$name/fullchain.pem; ssl_certificate_key /etc/letsencrypt/live/$name/privkey.pem;
    ssl_protocols TLSv1.2 TLSv1.3; ssl_session_cache shared:SSL:5m; ssl_session_timeout 1d;
    location / { return 301 $scheme://$DOMAIN\$request_uri; }
}
EOF
        fi
        sudo tee -a /etc/nginx/sites-available/openmu-site >/dev/null <<EOF

server {
    $(listen_on 80)
    server_name $name;
    location /.well-known/acme-challenge/ { root $WEB_ROOT; }
    location / { return 301 $scheme://$DOMAIN\$request_uri; }
}
EOF
    done
    sudo ln -sf /etc/nginx/sites-available/openmu-site /etc/nginx/sites-enabled/openmu-site
    sudo rm -f /etc/nginx/sites-enabled/default
    sudo nginx -t -q || fail "a configuração do nginx tem erro (veja acima)."
    sudo systemctl reload-or-restart nginx
}

# Firewall of the machine: Oracle's Ubuntu images reject everything but SSH; the cloud's firewall is opened in its console.
if sudo ufw status 2>/dev/null | grep -q "Status: active"; then
    sudo ufw allow 80/tcp >/dev/null; sudo ufw allow 443/tcp >/dev/null
elif sudo iptables -S INPUT 2>/dev/null | grep -q -- "-j REJECT"; then
    for port in 80 443; do
        sudo iptables -C INPUT -p tcp --dport "$port" -j ACCEPT 2>/dev/null \
            || sudo iptables -I INPUT 1 -p tcp --dport "$port" -j ACCEPT
    done
    if ! command -v netfilter-persistent >/dev/null; then
        apt_update
        sudo DEBIAN_FRONTEND=noninteractive apt-get install -y -qq iptables-persistent >/dev/null
    fi
    sudo netfilter-persistent save >/dev/null 2>&1
fi

write_nginx
if [[ "${SKIP_TLS:-}" != 1 ]]; then
    email_args=(--register-unsafely-without-email)
    [[ -n "$ADMIN_EMAIL" ]] && email_args=(-m "$ADMIN_EMAIL")
    new_cert=0
    # One certificate per address (the main one first), so that an address whose DNS doesn't answer yet doesn't
    # hold back the others.
    for name in "$DOMAIN" "${aliases[@]}"; do
        sudo test -f "/etc/letsencrypt/live/$name/fullchain.pem" && continue
        if sudo certbot certonly --webroot -w "$WEB_ROOT" -d "$name" --non-interactive --agree-tos "${email_args[@]}" -q; then
            new_cert=1
            echo "Certificado HTTPS de $name instalado (renova sozinho)."
        else
            echo "Aviso: não consegui o certificado HTTPS de $name. Confira se ele aponta para o IP público desta VM e"
            echo "se as portas 80 e 443 estão liberadas na Security List; depois rode o script de novo."
            [[ "$name" == "$DOMAIN" ]] && echo "Por enquanto: HTTP."
        fi
    done
    [[ $new_cert == 0 ]] || write_nginx
fi
[[ ${#aliases[@]} == 0 ]] || echo "Também atendem, redirecionando para $DOMAIN: ${aliases[*]}"
# The renewal reloads nginx so that it takes the new certificate.
sudo mkdir -p /etc/letsencrypt/renewal-hooks/deploy
printf '#!/bin/sh\nsystemctl reload nginx\n' | sudo tee /etc/letsencrypt/renewal-hooks/deploy/reload-nginx >/dev/null
sudo chmod 755 /etc/letsencrypt/renewal-hooks/deploy/reload-nginx
if sudo test -f "$cert_dir/fullchain.pem"; then site_url="https://$DOMAIN"; else site_url="http://$DOMAIN"; fi

log "5/7 WordPress"
if [[ ! -f "$WEB_ROOT/wp-includes/version.php" ]]; then
    wp core download --locale=pt_BR
fi
if [[ ! -f "$WEB_ROOT/wp-config.php" ]]; then
    wp config create --dbname=wordpress --dbuser=wordpress --dbpass="$db_password" --dbhost=localhost --locale=pt_BR
    # The scheduled tasks run from the system's cron (below), not on visits.
    wp config set DISABLE_WP_CRON true --raw
    wp config set WP_MEMORY_LIMIT 128M
    sudo chmod 640 "$WEB_ROOT/wp-config.php"
fi
if ! wp core is-installed; then
    wp core install --url="$site_url" --title="MU Season 2" --admin_user="$(setting WP_ADMIN_USER)" \
        --admin_password="$(setting WP_ADMIN_PASSWORD)" --admin_email="${ADMIN_EMAIL:-admin@$DOMAIN}" --skip-email
    wp language core install pt_BR
    wp site switch-language pt_BR
    wp option update timezone_string America/Sao_Paulo
    wp option update date_format 'd/m/Y'
    wp option update time_format 'H:i'
    wp rewrite structure '/%postname%/'
    wp plugin delete akismet hello >/dev/null 2>&1 || true
    # The sample post, page and comment of a new WordPress.
    wp post delete 1 2 --force >/dev/null 2>&1 || true
else
    wp core update
    wp core update-db
    wp language core update >/dev/null 2>&1 || true
fi
# The address follows the certificate (http before it, https after).
if [[ "$(wp option get siteurl)" != "$site_url" ]]; then
    old_url=$(wp option get siteurl)
    wp search-replace "$old_url" "$site_url" --all-tables --skip-columns=guid
fi
wp config set OPENMU_WP_CONNECT_API_URL "$PANEL_URL"

log "6/7 Temas, plugins e tradução"
sudo mkdir -p "$INSTALL_DIR/src"
fetch_repo() { # <url> <dir> <commit>
    sudo test -d "$2/.git" || sudo git init -q "$2"
    sudo git -C "$2" fetch -q --depth 1 "$1" "$3"
    sudo git -C "$2" checkout -q --force FETCH_HEAD
}
fetch_repo "$PLUGIN_REPO" "$INSTALL_DIR/src/openmu-wp-connect" "$PLUGIN_REF"
fetch_repo "$THEME_REPO" "$INSTALL_DIR/src/openmu-classic" "$THEME_REF"
for item in plugins/openmu-wp-connect:openmu-wp-connect themes/openmu-classic:openmu-classic; do
    target="$WEB_ROOT/wp-content/${item%%:*}"
    sudo rm -rf "$target.new"
    sudo cp -r "$INSTALL_DIR/src/${item##*:}" "$target.new"
    sudo rm -rf "$target.new/.git"
    sudo rm -rf "$target"
    sudo mv "$target.new" "$target"
    sudo chown -R www-data: "$target"
done
wp plugin activate openmu-wp-connect
# The first activation of the theme creates the pages of the portal, in the language of the site.
active_theme=$(wp theme list --status=active --field=name)
[[ "$active_theme" == openmu-classic || "$active_theme" == openmu-season2 ]] || wp theme activate openmu-classic

# Our part (deploy/site/wordpress of the fork): the child theme MU Season 2 Dark, the plugin OpenMU Season 2 with
# the blocks of the portal, the Portuguese translations and the patch which keeps the VIP of the login.
site_files="${SITE_FILES:-}"
if [[ -z "$site_files" ]]; then
    site_files="$INSTALL_DIR/src/openmu-season2-site"
    if sudo test -d "$site_files/.git"; then
        sudo git -C "$site_files" fetch -q --depth 1 --filter=blob:none origin "$SITE_REF"
        sudo git -C "$site_files" reset -q --hard FETCH_HEAD
    else
        sudo git clone -q --depth 1 --filter=blob:none --sparse --branch "$SITE_REF" "$SITE_REPO" "$site_files"
        sudo git -C "$site_files" sparse-checkout set deploy/site/wordpress
    fi
    site_files="$site_files/deploy/site/wordpress"
fi
sudo test -d "$site_files/themes/openmu-season2" || fail "não achei o tema MU Season 2 Dark em $site_files."
sudo patch -s -p1 -d "$WEB_ROOT/wp-content/plugins/openmu-wp-connect" -i "$site_files/patches/openmu-wp-connect-vip.patch" \
    || fail "o ajuste do VIP não encaixou no plugin OpenMU WP Connect ($PLUGIN_REF)."
for item in themes/openmu-season2 plugins/openmu-season2; do
    target="$WEB_ROOT/wp-content/$item"
    sudo rm -rf "$target.new"
    sudo cp -r "$site_files/$item" "$target.new"
    sudo rm -rf "$target"
    sudo mv "$target.new" "$target"
    sudo chown -R www-data: "$target"
done
if sudo test -d "$site_files/languages"; then
    sudo mkdir -p "$WEB_ROOT/wp-content/languages"
    sudo cp -r "$site_files/languages/." "$WEB_ROOT/wp-content/languages/"
    sudo chown -R www-data: "$WEB_ROOT/wp-content/languages"
fi
# The skin: the images of the owner's licensed site template (darks), from its zip on this VM (SKIN_ZIP, else the
# first ~/darks*.zip). They stay on this VM (a copy in $INSTALL_DIR) and never go into the repository.
skin_zip="${SKIN_ZIP:-$(ls ~/darks*.zip 2>/dev/null | head -n 1 || true)}"
if [[ -n "$skin_zip" && -f "$skin_zip" ]]; then
    sudo cp "$skin_zip" "$INSTALL_DIR/skin.zip"
fi
skin_dir="$WEB_ROOT/wp-content/uploads/openmu-season2-skin"
if [[ "${SKIN:-1}" == 0 ]]; then
    sudo rm -rf "$skin_dir"
    echo "Skin desligada."
elif sudo test -f "$INSTALL_DIR/skin.zip"; then
    skin_tmp=$(mktemp -d)
    sudo unzip -q -o "$INSTALL_DIR/skin.zip" '*/assets/bb-images/*' '*/assets/images/full-class/*' -d "$skin_tmp"
    sudo rm -rf "$skin_dir.new"
    sudo mkdir -p "$skin_dir.new"
    sudo find "$skin_tmp" -type d -path '*/assets/bb-images' -exec cp -r {} "$skin_dir.new/bb-images" \;
    sudo find "$skin_tmp" -type d -path '*/assets/images/full-class' -exec cp -r {} "$skin_dir.new/full-class" \;
    sudo rm -rf "$skin_tmp"
    sudo test -d "$skin_dir.new/bb-images" || fail "o zip $INSTALL_DIR/skin.zip não tem assets/bb-images do tema."
    sudo rm -rf "$skin_dir"
    sudo mv "$skin_dir.new" "$skin_dir"
    sudo chown -R www-data: "$skin_dir"
    echo "Skin instalada (imagens do tema em $skin_dir)."
fi
# The brand of the server: its logo and icons, from the owner's zip on this VM (BRAND_ZIP, else the first
# ~/mu-skadi-site*.zip). Like the skin they stay on this VM and never go into the repository.
brand_zip="${BRAND_ZIP:-$(ls ~/mu-skadi-site*.zip 2>/dev/null | head -n 1 || true)}"
if [[ -n "$brand_zip" && -f "$brand_zip" ]]; then
    sudo cp "$brand_zip" "$INSTALL_DIR/brand.zip"
fi
brand_dir="$WEB_ROOT/wp-content/uploads/openmu-season2-brand"
if sudo test -f "$INSTALL_DIR/brand.zip"; then
    sudo rm -rf "$brand_dir.new"
    sudo mkdir -p "$brand_dir.new"
    sudo unzip -q -o -j "$INSTALL_DIR/brand.zip" logo.webp icon.png touch-icon.png -d "$brand_dir.new" \
        || fail "o zip $INSTALL_DIR/brand.zip precisa ter logo.webp, icon.png e touch-icon.png."
    sudo rm -rf "$brand_dir"
    sudo mv "$brand_dir.new" "$brand_dir"
    sudo chown -R www-data: "$brand_dir"
    # The name goes with the logo, unless somebody gave the site another one.
    [[ "$(wp option get blogname)" != "MU Season 2" ]] || wp option update blogname "$SITE_NAME"
    echo "Marca instalada (logo e ícones em $brand_dir)."
fi
wp plugin activate openmu-season2
[[ "$(wp theme list --status=active --field=name)" == openmu-season2 ]] || wp theme activate openmu-season2
# The pages which the theme created in English get Portuguese titles, and the Commands page our commands, as long as
# nobody changed them; so does the Download page, whose block finds the newest clients by itself.
for page in home:Home:Início news:News:Notícias events:Events:Eventos commands:Commands:Informações account:Account:Conta; do
    IFS=: read -r slug english portuguese <<<"$page"
    id=$(wp post list --post_type=page --name="$slug" --field=ID)
    [[ -n "$id" && "$(wp post get "$id" --field=post_title)" == "$english" ]] && wp post update "$id" --post_title="$portuguese"
done
id=$(wp post list --post_type=page --name=commands --field=ID)
if [[ -n "$id" ]] && wp post get "$id" --field=post_content | grep -q "/battlesoccer"; then
    # A copy WordPress (www-data) can read: the installation folder is only for root.
    sudo cat "$site_files/content/commands.html" >/tmp/openmu-commands.html
    wp post update "$id" /tmp/openmu-commands.html
    rm -f /tmp/openmu-commands.html
fi
id=$(wp post list --post_type=page --name=download --field=ID)
# The text of the parent theme, or our first one, which sent the players to Main.exe instead of the launcher.
if [[ -n "$id" ]] && wp post get "$id" --field=post_content | grep -q "Launcher only\|Download the game\|abra o Main.exe"; then
    sudo cat "$site_files/content/download.html" >/tmp/openmu-download.html
    wp post update "$id" /tmp/openmu-download.html
    rm -f /tmp/openmu-download.html
fi
# The pages of the VIP and Moedas buttons, once; their text is edited in WordPress afterwards.
for page in "vip:VIP:<!-- wp:paragraph --><p>Conta VIP: mais experiência e mais drop para todos os personagens da conta.</p><!-- /wp:paragraph -->" \
    "moedas:Moedas:<!-- wp:paragraph --><p>Em breve.</p><!-- /wp:paragraph -->"; do
    slug=${page%%:*}; rest=${page#*:}; title=${rest%%:*}; content=${rest#*:}
    if [[ -z "$(wp post list --post_type=page --name="$slug" --field=ID)" ]]; then
        wp post create --post_type=page --post_status=publish --post_name="$slug" --post_title="$title" --post_content="$content" --menu_order=90
    fi
done
# The former Comandos page becomes Informações: the rates of the server above the commands. The VIP page gets the
# table of the benefits. Both only once and without touching the text which is already there.
if [[ "$(wp option get openmu_season2_rates_pages 2>/dev/null || true)" != 1 ]]; then
    id=$(wp post list --post_type=page --name=commands --field=ID)
    if [[ -n "$id" ]]; then
        [[ "$(wp post get "$id" --field=post_title)" == Comandos ]] && wp post update "$id" --post_title=Informações
        content=$(wp post get "$id" --field=post_content)
        if [[ "$content" != *"wp:openmu-season2/server-rates"* ]]; then
            wp post update "$id" --post_content="<!-- wp:openmu-season2/server-rates /-->
<!-- wp:heading --><h2 class=\"wp-block-heading\">Comandos</h2><!-- /wp:heading -->
$content"
        fi
    fi
    id=$(wp post list --post_type=page --name=vip --field=ID)
    if [[ -n "$id" ]]; then
        content=$(wp post get "$id" --field=post_content)
        if [[ "$content" != *"wp:openmu-season2/vip-benefits"* ]]; then
            wp post update "$id" --post_content="$content
<!-- wp:openmu-season2/vip-benefits /-->"
        fi
    fi
    wp option update openmu_season2_rates_pages 1
fi

if [[ "${KEEP_API_KEY:-1}" == 0 ]] || ! wp config has OPENMU_WP_CONNECT_API_KEY; then
    echo
    echo "Chave da API do painel: no Admin Panel do servidor > API keys > Create API key, papel \"Web Manager\","
    echo "Submit; na janela \"Website functions\" marque tudo menos \"Grant cash shop coins\" e Submit."
    if [[ -t 0 ]]; then
        read -rsp "Cole a chave aqui (não aparece na tela; Enter vazio = depois): " api_key
        echo
    else
        api_key=""
    fi
    if [[ -n "$api_key" ]]; then
        wp config set OPENMU_WP_CONNECT_API_KEY "$api_key"
        echo "Chave gravada no wp-config.php."
    else
        echo "Sem chave por enquanto: o site mostra dados de demonstração. Rode o script de novo para informá-la."
    fi
fi
api_test=$(curl -s -o /dev/null -w '%{http_code}' --max-time 5 "$PANEL_URL/api/website/status" || true)
case "$api_test" in
    200|401|403) echo "Painel do servidor alcançado em $PANEL_URL (HTTP $api_test).";;
    *) echo "Aviso: o painel em $PANEL_URL não respondeu. Confira o SITE_IP no servidor do jogo e a regra da porta 8080 na Security List.";;
esac

log "7/7 Tarefas agendadas e backup"
sudo tee /etc/cron.d/openmu-site >/dev/null <<EOF
# Written by install-site.sh.
*/5 * * * * www-data php $WEB_ROOT/wp-cron.php >/dev/null 2>&1
30 4 * * * root mysqldump --single-transaction wordpress | gzip > $INSTALL_DIR/backups/wordpress-\$(date +\%F).sql.gz && find $INSTALL_DIR/backups -name 'wordpress-*.sql.gz' -mtime +7 -delete
EOF
sudo rm -rf /var/cache/nginx/openmu-site/*

cat <<EOF

$(printf '\033[1;32m')Site no ar: $site_url$(printf '\033[0m')

  Painel do WordPress: $site_url/wp-admin   usuário: $(setting WP_ADMIN_USER)   senha: $(setting WP_ADMIN_PASSWORD)
  (as senhas ficam em $env_file, só para root)

  Na nuvem, libere as portas TCP 80 e 443 desta VM (na Oracle: Security List da subnet).
  Backup diário do banco do site: $INSTALL_DIR/backups
  Atualizar WordPress, tema e plugin: bash ~/install-site.sh
EOF
