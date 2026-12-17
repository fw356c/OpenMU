#!/usr/bin/env bash
# Creates the VM of the website on Oracle Cloud next to the VM of the game server, and opens its ports:
#   - finds the game server's VM by its public IP (MU_PUBLIC_IP) and takes its compartment, subnet and
#     availability domain, so that both VMs are in the same private network;
#   - creates an Always Free x86 VM (VM.Standard.E2.1.Micro, Ubuntu 24.04) named DISPLAY_NAME, or keeps the one
#     which exists already; never more than the 2 free micro VMs of an account;
#   - adds to the subnet's security list: TCP 80 and 443 from anywhere (the site), and TCP 8080 only from the
#     site's private IP (the website API of the admin panel); rules which exist stay as they are;
#   - prints the IPs and the next commands.
# Needs a configured OCI CLI and python3 (the OCI Cloud Shell has both). Running it again changes nothing that
# is already done.
#
# Usage: MU_PUBLIC_IP=<public IP of the game server's VM> ./launch-site-instance.sh

set -uo pipefail

MU_PUBLIC_IP="${MU_PUBLIC_IP:-}"
COMPARTMENT_ID="${COMPARTMENT_ID:-}"
DISPLAY_NAME="${DISPLAY_NAME:-openmu-site}"
SSH_PUBLIC_KEY_FILE="${SSH_PUBLIC_KEY_FILE:-$HOME/.ssh/id_ed25519.pub}"
UBUNTU_VERSION="${UBUNTU_VERSION:-24.04}"
BOOT_VOLUME_GB="${BOOT_VOLUME_GB:-50}"
SHAPE="VM.Standard.E2.1.Micro"
FREE_MICRO_INSTANCES=2

log() { printf '[%s] %s\n' "$(date '+%H:%M:%S')" "$*"; }
fail() { log "ERRO: $*"; exit 1; }
# Reads a JSON document from stdin and prints what the python expression gives for it ("d").
json() { python3 -c "import json,sys; d=json.load(sys.stdin); print($1)"; }

command -v oci >/dev/null || fail "a OCI CLI não está instalada."
command -v python3 >/dev/null || fail "python3 não encontrado."
[[ "$MU_PUBLIC_IP" =~ ^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$ ]] || fail "informe o IP público da VM do servidor: MU_PUBLIC_IP=<ip> $0"
[[ -f "$SSH_PUBLIC_KEY_FILE" ]] || fail "chave SSH pública não encontrada em $SSH_PUBLIC_KEY_FILE (defina SSH_PUBLIC_KEY_FILE)."

if [[ -z "$COMPARTMENT_ID" ]]; then
    COMPARTMENT_ID="${OCI_TENANCY:-$(sed -n 's/^tenancy *= *//p' "${OCI_CLI_CONFIG_FILE:-$HOME/.oci/config}" 2>/dev/null | head -n 1)}"
    [[ -n "$COMPARTMENT_ID" ]] || fail "não consegui descobrir o tenancy; defina COMPARTMENT_ID."
fi

instances=$(oci compute instance list --compartment-id "$COMPARTMENT_ID" --all) || fail "a OCI CLI não listou as instâncias (login/config?)."
running_ids=$(json "' '.join(i['id'] for i in d.get('data', []) if i['lifecycle-state'] not in ('TERMINATED', 'TERMINATING'))" <<<"$instances")

# Prints "<private IP> <public IP> <subnet>" of the primary VNIC of an instance.
vnic_of() {
    oci compute instance list-vnics --instance-id "$1" 2>/dev/null \
        | json "' '.join(next(([v.get('private-ip') or '-', v.get('public-ip') or '-', v['subnet-id']] for v in d.get('data', []) if v.get('is-primary')), ['-', '-', '-']))"
}

log "Procurando a VM do servidor ($MU_PUBLIC_IP)..."
mu_id=""
for id in $running_ids; do
    read -r private public subnet <<<"$(vnic_of "$id")"
    if [[ "$public" == "$MU_PUBLIC_IP" ]]; then
        mu_id=$id; mu_private=$private; subnet_id=$subnet
        break
    fi
done
[[ -n "$mu_id" ]] || fail "nenhuma instância com o IP público $MU_PUBLIC_IP no compartimento $COMPARTMENT_ID."
mu_ad=$(json "next(i['availability-domain'] for i in d['data'] if i['id'] == '$mu_id')" <<<"$instances")
log "Servidor: IP privado $mu_private, subnet $subnet_id, $mu_ad."

site_id=$(json "next((i['id'] for i in d['data'] if i['display-name'] == '$DISPLAY_NAME' and i['lifecycle-state'] not in ('TERMINATED', 'TERMINATING')), '')" <<<"$instances")
if [[ -n "$site_id" ]]; then
    log "A VM \"$DISPLAY_NAME\" já existe: usando ela."
else
    micro_count=$(json "sum(1 for i in d['data'] if i['shape'] == '$SHAPE' and i['lifecycle-state'] not in ('TERMINATED', 'TERMINATING'))" <<<"$instances")
    (( micro_count < FREE_MICRO_INSTANCES )) \
        || fail "a conta já tem $micro_count VMs $SHAPE; a terceira não é grátis."
    image_id=$(oci compute image list --compartment-id "$COMPARTMENT_ID" --operating-system "Canonical Ubuntu" \
        --operating-system-version "$UBUNTU_VERSION" --shape "$SHAPE" --sort-by TIMECREATED --sort-order DESC --all 2>/dev/null \
        | json "next((i['id'] for i in d.get('data', []) if 'aarch64' not in i['display-name'] and 'Minimal' not in i['display-name']), '')")
    [[ -n "$image_id" ]] || fail "não achei a imagem Ubuntu $UBUNTU_VERSION para $SHAPE."
    log "Criando a VM \"$DISPLAY_NAME\" ($SHAPE, Ubuntu $UBUNTU_VERSION)..."
    output=$(oci compute instance launch \
        --compartment-id "$COMPARTMENT_ID" \
        --availability-domain "$mu_ad" \
        --shape "$SHAPE" \
        --image-id "$image_id" \
        --subnet-id "$subnet_id" \
        --assign-public-ip true \
        --boot-volume-size-in-gbs "$BOOT_VOLUME_GB" \
        --ssh-authorized-keys-file "$SSH_PUBLIC_KEY_FILE" \
        --display-name "$DISPLAY_NAME" \
        --wait-for-state RUNNING --max-wait-seconds 900 2>&1) || fail "a criação falhou: $output"
    site_id=$(python3 -c "import json,sys; t=sys.stdin.read(); print(json.JSONDecoder().raw_decode(t[t.index('{'):])[0]['data']['id'])" <<<"$output") \
        || fail "não entendi a resposta da criação: $output"
fi
for _ in $(seq 1 30); do
    read -r site_private site_public _ <<<"$(vnic_of "$site_id")"
    [[ "$site_public" != "-" && -n "$site_public" ]] && break
    sleep 10
done
[[ "$site_public" != "-" ]] || fail "a VM do site ainda não tem IP público; rode de novo em um minuto."
log "Site: IP público $site_public, IP privado $site_private."

# The security list of the subnet: the rules are replaced as a whole, so the new ones are appended to the
# current ones (and only when they aren't there yet).
security_list_id=$(oci network subnet get --subnet-id "$subnet_id" | json "d['data']['security-list-ids'][0]")
current=$(oci network security-list get --security-list-id "$security_list_id") || fail "não li a security list."
rules_file=$(mktemp)
trap 'rm -f "$rules_file"' EXIT
changes=$(SITE_PRIVATE="$site_private" CURRENT="$current" python3 - "$rules_file" <<'EOF'
import json, os, sys
rules = json.loads(os.environ["CURRENT"])["data"]["ingress-security-rules"]
wanted = [("0.0.0.0/0", 80, "site HTTP"), ("0.0.0.0/0", 443, "site HTTPS"),
          (os.environ["SITE_PRIVATE"] + "/32", 8080, "admin panel API, only for the site")]
def has(source, port):
    for r in rules:
        ports = (r.get("tcp-options") or {}).get("destination-port-range") or {}
        if r.get("protocol") in ("6", "all") and r.get("source") == source \
                and ports.get("min", 1) <= port <= ports.get("max", 65535):
            return True
    return False
added = []
for source, port, description in wanted:
    if not has(source, port):
        rules.append({"protocol": "6", "source": source, "source-type": "CIDR_BLOCK", "is-stateless": False,
                      "description": description,
                      "tcp-options": {"destination-port-range": {"min": port, "max": port}}})
        added.append(f"{port} de {source}")
json.dump(rules, open(sys.argv[1], "w"))
print(", ".join(added))
EOF
) || fail "não consegui montar as regras."
if [[ -n "$changes" ]]; then
    oci network security-list update --security-list-id "$security_list_id" \
        --ingress-security-rules "file://$rules_file" --force >/dev/null || fail "não consegui atualizar a security list."
    log "Security list: liberado $changes."
else
    log "Security list: as regras já existiam."
fi

cat <<EOF

Pronto.
  VM do site:     público $site_public   privado $site_private   (ssh ubuntu@$site_public)
  VM do servidor: público $MU_PUBLIC_IP   privado $mu_private

Próximos passos (deploy/site/SITE.md):
  1. DuckDNS: apontar o subdomínio para $site_public.
  2. Na VM do servidor:  SITE_IP=$site_private bash install-vps.sh
  3. Na VM do site:      DOMAIN=<subdominio>.duckdns.org PANEL_URL=http://$mu_private:8080 bash install-site.sh
EOF
