#!/usr/bin/env bash
# Installs the server of the season 2 fork on a fresh Ubuntu VPS (22.04 or 24.04, ARM or x86), or updates it
# when it runs again. Run it as the user "ubuntu" (it uses sudo):
#
#   curl -fsSL https://raw.githubusercontent.com/fw356c/OpenMU/season2/deploy/season2/install-vps.sh -o install-vps.sh
#   bash install-vps.sh
#
# What it does:
#   1. installs Docker, Compose and git, and a swap file on machines with little memory (the build needs it);
#   2. gets the branch season2 of the fork into /opt/openmu-season2/src (the compose file) and pulls the image of the
#      server which GitHub Actions publishes for each push, for x86 and ARM (IMAGE_SOURCE=build builds it here);
#   3. writes /opt/openmu-season2/server/.env once, with random passwords and the public address of this machine;
#   4. opens the ports of the game in the firewall of the machine (the cloud's firewall is opened in its console);
#   5. starts the server, its database and the daily backup, and waits until the connect server answers.
# Besides, it serves the update channels of the MuMain clients on port 8082 (update-server): it fetches the newest
# builds from the GitHub Releases of CLIENT_REPO now and every 15 minutes (cron, fetch-client-updates.py).
#
# Running it again updates the server: it gets the newest commits, builds again and restarts; .env and the
# database stay. Settings (as variables in front of the command): PUBLIC_IP (else asked from api.ipify.org),
# REPO_URL, BRANCH, INSTALL_DIR, IMAGE_SOURCE=pull|build (pull by default), PUBLISHED_IMAGE,
# SEED_DATABASE=1|0 (restore the published initial data into an empty database; by default below 2.5 GB), and
# SKIP_BUILD=1 to keep the image built before (e.g. to change only .env), and SITE_IP=<private IP of the website's
# VM> to open the admin panel to that VM only (website API; see deploy/site/install-site.sh), CLIENT_REPO (the
# GitHub repository whose releases the update server serves, fw356c/MuMain by default) and CLIENT_UPDATES=0 to
# serve no client updates.

set -euo pipefail

REPO_URL="${REPO_URL:-https://github.com/fw356c/OpenMU.git}"
BRANCH="${BRANCH:-season2}"
INSTALL_DIR="${INSTALL_DIR:-/opt/openmu-season2}"
IMAGE="openmu-season2:local"
PUBLISHED_IMAGE="${PUBLISHED_IMAGE:-ghcr.io/fw356c/openmu:season2}"
CLIENT_REPO="${CLIENT_REPO:-fw356c/MuMain}"
CLIENT_UPDATES="${CLIENT_UPDATES:-1}"
# The ports the clients connect to: connect servers (season 6, season 2, MuMain), game servers, chat server, and
# the avatars of the characters (avatar-proxy: only GET /api/avatar/<name> of the admin panel) and the update
# channels of the clients (update-server).
GAME_PORTS=(44405 44406 44407 45901 45902 45903 45904 45905 45906 45907 45908 45909 45980 8081 8082)

log() { printf '\n\033[1;32m==> %s\033[0m\n' "$*"; }
fail() { printf '\n\033[1;31mERRO: %s\033[0m\n' "$*" >&2; exit 1; }

[[ $EUID -ne 0 ]] || fail "rode como o usuário normal (ubuntu), não como root; o script usa sudo quando precisa."
. /etc/os-release
[[ "${ID:-}" == "ubuntu" ]] || fail "este script é para Ubuntu (achei ${PRETTY_NAME:-desconhecido})."

log "1/5 Pacotes: Docker, Compose e git"
# apt-get update with retries: Ubuntu's mirrors fail now and then ("Mirror sync in progress?"). A failed update
# isn't fatal: the package lists of the last update still work for the installation.
apt_update() {
    local attempt
    for attempt in 1 2 3; do
        sudo apt-get update -qq && return 0
        echo "    apt-get update falhou (tentativa $attempt de 3); tentando de novo em 20 s..."
        sleep 20
    done
    echo "    Aviso: apt-get update falhou; seguindo com as listas de pacotes que já existem."
}

packages=()
command -v git >/dev/null || packages+=(git)
command -v curl >/dev/null || packages+=(curl)
# The client updates: fetch-client-updates.py and its schedule.
command -v python3 >/dev/null || packages+=(python3)
[[ -x /usr/sbin/cron ]] || packages+=(cron)
[[ -e /etc/ssl/certs/ca-certificates.crt ]] || packages+=(ca-certificates)
# A Docker which is installed already (e.g. Docker's own docker-ce) stays; else Ubuntu's.
if ! command -v docker >/dev/null; then
    packages+=(docker.io docker-compose-v2)
    # BuildKit for the Dockerfile's $BUILDPLATFORM; docker.io brings it itself where there is no such package.
    apt-cache show docker-buildx >/dev/null 2>&1 && packages+=(docker-buildx)
fi
if ((${#packages[@]} > 0)); then
    apt_update
    sudo DEBIAN_FRONTEND=noninteractive apt-get install -y -qq "${packages[@]}" >/dev/null
else
    echo "    Docker, git e curl já estão instalados."
fi
sudo systemctl enable --now docker >/dev/null 2>&1 || sudo service docker start >/dev/null 2>&1 || true
sudo docker compose version >/dev/null 2>&1 || fail "o Docker está instalado, mas sem o Compose (docker compose); instale o plugin e rode de novo."
docker_cmd=(sudo docker)

# The build of the server needs about 2-3 GB of memory; a swap file covers small machines.
mem_mb=$(awk '/MemTotal/ {print int($2 / 1024)}' /proc/meminfo)
if (( mem_mb < 3500 )) && ! swapon --show | grep -q .; then
    log "Pouca memória (${mem_mb} MB): criando swap de 4 GB"
    sudo fallocate -l 4G /swapfile
    sudo chmod 600 /swapfile
    sudo mkswap /swapfile >/dev/null
    sudo swapon /swapfile
    grep -q '^/swapfile' /etc/fstab || echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab >/dev/null
fi

log "2/5 Código do servidor ($BRANCH) e imagem"
sudo mkdir -p "$INSTALL_DIR"
sudo chown "$USER": "$INSTALL_DIR"
if [[ -d "$INSTALL_DIR/src/.git" ]]; then
    git -C "$INSTALL_DIR/src" fetch --depth 1 origin "$BRANCH"
    git -C "$INSTALL_DIR/src" reset --hard FETCH_HEAD
else
    git clone --depth 1 --branch "$BRANCH" "$REPO_URL" "$INSTALL_DIR/src"
fi
commit=$(git -C "$INSTALL_DIR/src" rev-parse --short HEAD)
echo "Commit: $commit ($(git -C "$INSTALL_DIR/src" log -1 --format=%s))"
# The image which the workflow "Season 2 server image" publishes for each push, for x86 and ARM: a few minutes,
# where building it here takes 10-20 (and the small x86 VM of Oracle couldn't). IMAGE_SOURCE=build builds it here.
image_source="${IMAGE_SOURCE:-pull}"
if [[ "${SKIP_BUILD:-}" == 1 ]] && sudo docker image inspect "$IMAGE" >/dev/null 2>&1; then
    echo "SKIP_BUILD=1: usando a imagem $IMAGE que já existe."
elif [[ "$image_source" == pull ]]; then
    IMAGE="$PUBLISHED_IMAGE"
    echo "Baixando a imagem pronta $IMAGE (gerada pelo GitHub Actions a cada push no $BRANCH)..."
    "${docker_cmd[@]}" pull -q "$IMAGE" >/dev/null || fail "não consegui baixar $IMAGE; rode com IMAGE_SOURCE=build para compilar aqui."
else
    echo "Compilando a imagem; a primeira vez leva de 10 a 20 minutos..."
    # BuildKit (docker-buildx): the Dockerfile builds on the machine's own platform ($BUILDPLATFORM).
    DOCKER_BUILDKIT=1 "${docker_cmd[@]}" build --progress=plain -t "$IMAGE" -f "$INSTALL_DIR/src/src/Startup/Dockerfile" "$INSTALL_DIR/src/src" 2>&1 \
        | grep --line-buffered -E '^#[0-9]+ (\[|DONE|ERROR)|error' || true
    "${docker_cmd[@]}" image inspect "$IMAGE" >/dev/null 2>&1 || fail "a compilação da imagem falhou; rode de novo para ver o erro completo."
fi

log "3/5 Configuração (.env)"
server_dir="$INSTALL_DIR/server"
mkdir -p "$server_dir/backups"
cp "$INSTALL_DIR/src/deploy/season2/docker-compose.yml" "$server_dir/docker-compose.yml"
for file in avatar-proxy.conf update-server.conf fetch-client-updates.py; do
    cp "$INSTALL_DIR/src/deploy/season2/$file" "$server_dir/$file"
done
# Made here, not by Docker (which would make it root's): the folder the update server serves.
mkdir -p "$server_dir/updates"
env_file="$server_dir/.env"
if [[ ! -f "$env_file" ]]; then
    public_ip="${PUBLIC_IP:-$(curl -fsS --max-time 10 https://api.ipify.org || true)}"
    [[ "$public_ip" =~ ^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$ ]] || fail "não descobri o IP público; rode de novo com PUBLIC_IP=<ip> bash install-vps.sh"
    # On small machines (e.g. Oracle's x86 VM with 1 GB) the .NET runtime keeps less memory: workstation GC,
    # which conserves memory, instead of the server GC of ASP.NET.
    if (( mem_mb < 2500 )); then gc_server=0; gc_conserve=7; else gc_server=1; gc_conserve=0; fi
    random() { head -c 96 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | cut -c "1-$1"; }
    cat >"$env_file" <<EOF
# Written by install-vps.sh. Passwords are random; keep this file private (chmod 600).
DB_ADMIN_PW=$(random 32)
DB_ADMIN_USER=postgres
OPENMU_ADMIN_USER=admin
OPENMU_ADMIN_PASSWORD=$(random 20)
PUBLIC_IP=$public_ip
OPENMU_IMAGE=$IMAGE
BACKUP_KEEP_DAYS=7
TZ=America/Sao_Paulo
DOTNET_GC_SERVER=$gc_server
DOTNET_GC_CONSERVE_MEMORY=$gc_conserve
EOF
    chmod 600 "$env_file"
    echo "Criado $env_file (IP público $public_ip)."
else
    # Kept as it is: the database's password is in it. Only the image follows this run.
    sed -i "s|^OPENMU_IMAGE=.*|OPENMU_IMAGE=$IMAGE|" "$env_file"
    echo "Mantido $env_file."
fi

# The update channels of the MuMain clients (port 8082): the newest PC and Android builds of the GitHub Releases
# of CLIENT_REPO, fetched now and every 15 minutes. A failure here doesn't stop the game server.
if [[ "$CLIENT_UPDATES" == 1 ]]; then
    echo "Atualizações dos clientes (releases de $CLIENT_REPO):"
    python3 "$server_dir/fetch-client-updates.py" "$server_dir/updates" --repo "$CLIENT_REPO" \
        || echo "    Aviso: não consegui buscar as atualizações dos clientes agora; o cron tenta de novo a cada 15 minutos."
    printf '%s\n' "# Written by install-vps.sh: the update channels of the MuMain clients (deploy/season2/fetch-client-updates.py)." \
        "*/15 * * * * $USER python3 $server_dir/fetch-client-updates.py $server_dir/updates --repo $CLIENT_REPO --quiet >>$server_dir/client-updates.log 2>&1" \
        | sudo tee /etc/cron.d/openmu-client-updates >/dev/null
    sudo chmod 644 /etc/cron.d/openmu-client-updates
else
    sudo rm -f /etc/cron.d/openmu-client-updates
    echo "CLIENT_UPDATES=0: sem atualizações dos clientes (a porta 8082 responde 404)."
fi

log "4/5 Firewall da máquina"
if sudo ufw status 2>/dev/null | grep -q "Status: active"; then
    for port in "${GAME_PORTS[@]}"; do sudo ufw allow "$port/tcp" >/dev/null; done
    echo "Portas liberadas no ufw."
elif sudo iptables -S INPUT 2>/dev/null | grep -q -- "-j REJECT"; then
    # The Ubuntu images of Oracle Cloud reject everything but SSH in INPUT: accept the game's ports before that.
    for port in "${GAME_PORTS[@]}"; do
        sudo iptables -C INPUT -p tcp --dport "$port" -j ACCEPT 2>/dev/null \
            || sudo iptables -I INPUT 1 -p tcp --dport "$port" -j ACCEPT
    done
    if command -v netfilter-persistent >/dev/null; then
        sudo netfilter-persistent save >/dev/null 2>&1
    else
        apt_update
        sudo DEBIAN_FRONTEND=noninteractive apt-get install -y -qq iptables-persistent >/dev/null
        sudo netfilter-persistent save >/dev/null 2>&1
    fi
    echo "Portas liberadas no iptables (e salvas para depois de reiniciar)."
else
    echo "Nenhum firewall ativo na máquina."
fi

# The website's VM calls the website API of the admin panel over the private network of the cloud: the panel
# listens on this machine's private address too, and only the website's address may reach it there.
site_ip="${SITE_IP:-$(sed -n 's/^SITE_IP=//p' "$env_file")}"
if [[ -n "$site_ip" ]]; then
    [[ "$site_ip" =~ ^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$ ]] || fail "SITE_IP=$site_ip não é um IP."
    private_ip=$(ip -4 route get "$site_ip" | sed -n 's/.* src \([0-9.]*\).*/\1/p')
    [[ -n "$private_ip" ]] || fail "não achei o IP privado desta máquina na rota para $site_ip."
    for key in SITE_IP PANEL_SITE_BIND; do sed -i "/^$key=/d" "$env_file"; done
    printf 'SITE_IP=%s\nPANEL_SITE_BIND=%s:8080\n' "$site_ip" "$private_ip" >>"$env_file"
    # Docker's published ports pass DOCKER-USER, not INPUT: everyone but the website is dropped there. Only the
    # packets towards the panel (ctdir ORIGINAL): its answers come from the container's address, not the website's.
    sudo iptables -N DOCKER-USER 2>/dev/null || true
    while read -r rule; do
        sudo iptables -D DOCKER-USER ${rule#-A DOCKER-USER }
    done < <(sudo iptables -S DOCKER-USER | grep -- '--comment openmu-site-panel' || true)
    sudo iptables -I DOCKER-USER -p tcp -m conntrack --ctdir ORIGINAL --ctorigdst "$private_ip" --ctorigdstport 8080 \
        ! -s "$site_ip" -m comment --comment openmu-site-panel -j DROP
    command -v netfilter-persistent >/dev/null && sudo netfilter-persistent save >/dev/null 2>&1 || true
    echo "Painel aberto para o site: http://$private_ip:8080, só para $site_ip."
fi

log "5/5 Subindo o servidor"
cd "$server_dir"
db_user=$(sed -n 's/^DB_ADMIN_USER=//p' "$env_file")
db_user="${db_user:-postgres}"
# Creating the data of season 2 takes about a minute on a fair machine, but hours on a small one (Oracle's x86 VM
# with 1 GB swaps all the time): there an empty database gets the initial data of season 2 which is published with
# deploy/season2/seed instead (no accounts; the server applies newer migrations and updates itself). SEED_DATABASE=1 or 0.
seed_database="${SEED_DATABASE:-auto}"
if [[ "$seed_database" == auto ]]; then
    if (( mem_mb < 2500 )); then seed_database=1; else seed_database=0; fi
fi
if [[ "$seed_database" == 1 ]]; then
    "${docker_cmd[@]}" compose up -d database
    for _ in $(seq 1 60); do
        "${docker_cmd[@]}" compose exec -T database pg_isready -U "$db_user" >/dev/null 2>&1 && break
        sleep 2
    done
    if [[ "$("${docker_cmd[@]}" compose exec -T database psql -U "$db_user" -tAc "select 1 from pg_database where datname = 'openmu'")" != 1 ]]; then
        echo "Banco vazio: restaurando os dados iniciais do Season 2 (em vez de criá-los nesta máquina pequena)..."
        seed_dir="$INSTALL_DIR/src/deploy/season2/seed"
        # The roles exist on a database which was seeded before; their errors don't matter then.
        "${docker_cmd[@]}" compose exec -T database psql -q -U "$db_user" -d postgres <"$seed_dir/season2-roles.sql" >/dev/null 2>&1 || true
        "${docker_cmd[@]}" compose exec -T database createdb -U "$db_user" openmu
        "${docker_cmd[@]}" compose exec -T database pg_restore -U "$db_user" -d openmu <"$seed_dir/season2-initial.dump" \
            || fail "a restauração dos dados iniciais falhou."
        echo "Dados iniciais restaurados."
    fi
fi
"${docker_cmd[@]}" compose up -d --remove-orphans
# The nginx containers read their .conf only when they start, and "compose up" leaves a running container alone
# when only a mounted .conf changed: reload them so a new route (e.g. /android-data/) is served at once.
for proxy in avatar-proxy update-server; do
    "${docker_cmd[@]}" compose exec -T "$proxy" nginx -s reload >/dev/null 2>&1 \
        || "${docker_cmd[@]}" compose restart "$proxy" >/dev/null 2>&1 || true
done
echo "Esperando o connect server (a primeira subida cria os dados do Season 2: de 1 a 15 minutos, conforme a máquina)..."
# Docker takes the port before the server listens, so an open port says nothing: the connect server greets
# every new connection with a packet (C1 ...), which only the running server sends.
connect_server_greets() {
    timeout 5 bash -c 'exec 3<>/dev/tcp/127.0.0.1/44407 && head -c 1 <&3 | od -An -tx1' 2>/dev/null | grep -q c1
}
for _ in $(seq 1 360); do
    if connect_server_greets; then ready=1; break; fi
    if [[ "$(sudo docker inspect -f '{{.State.Restarting}}' openmu-season2 2>/dev/null)" == true ]]; then
        sudo docker compose logs --tail 40 openmu
        fail "o servidor está caindo e reiniciando (log acima); veja: cd $server_dir && sudo docker compose logs openmu"
    fi
    sleep 5
done
[[ "${ready:-}" == 1 ]] || fail "o servidor não respondeu em 30 minutos; veja: cd $server_dir && sudo docker compose logs --tail 100 openmu"

public_ip=$(sed -n 's/^PUBLIC_IP=//p' "$env_file")
admin_user=$(sed -n 's/^OPENMU_ADMIN_USER=//p' "$env_file")
admin_pw=$(sed -n 's/^OPENMU_ADMIN_PASSWORD=//p' "$env_file")
cat <<EOF

$(printf '\033[1;32m')Servidor no ar (commit $commit).$(printf '\033[0m')

  Cliente (config.ini, seção [CONNECTION SETTINGS]):  ServerIP=$public_ip   ServerPort=44407
                                                       AvatarBaseUrl=http://$public_ip:8081
  Atualizações dos clientes (launcher do PC e app Android): http://$public_ip:8082/pc/, /android/ e /android-data/
      (o GitHub Actions do $CLIENT_REPO publica; esta VM busca a cada 15 minutos, log em $server_dir/client-updates.log)

  Admin Panel (só por túnel SSH, do seu PC):
      ssh -L 8080:localhost:8080 ubuntu@$public_ip
      e abra http://localhost:8080   usuário: $admin_user   senha: $admin_pw

  Na nuvem, libere as portas TCP 44405-44407, 45901-45909, 45980, 8081 (avatares) e 8082 (atualizações dos clientes)
  (na Oracle: Security List da subnet).
EOF
if [[ -n "${site_ip:-}" ]]; then
    cat <<EOF
  Site: PANEL_URL=http://$private_ip:8080 no install-site.sh; na Security List, a porta 8080 só com origem $site_ip/32.
EOF
fi
cat <<EOF

  Comandos úteis (em $server_dir):
      sudo docker compose logs -f openmu      # log do servidor
      sudo docker compose restart openmu      # reiniciar
      bash ~/install-vps.sh                   # atualizar para o código mais novo
      python3 fetch-client-updates.py updates # buscar agora a build mais nova dos clientes
  Backups diários do banco: $server_dir/backups
EOF
