#!/usr/bin/env bash
# Tries to create the Always Free ARM instance (VM.Standard.A1.Flex) of Oracle Cloud until a host
# has room for it. Oracle answers "Out of host capacity" while the region has none, so the script
# tries again every few minutes, in every availability domain of the region, and stops as soon as
# the instance exists. Made to run in the OCI Cloud Shell (the OCI CLI, python3 and the login are
# already there); it runs on any Linux or WSL with a configured OCI CLI too.
#
# Usage: ./launch-a1-instance.sh            (the settings below, or the same names as variables)
#        OCPUS=1 MEMORY_GB=6 ./launch-a1-instance.sh
#
# It never creates a second instance: it stops if one with the same name exists, and before each
# try it checks that the A1 instances of the compartment and the new one stay within FREE_OCPUS and
# FREE_MEMORY_GB, because Oracle disables and then deletes all A1 instances of an Always Free account
# which go over its free amount.

set -uo pipefail

# --- Settings -----------------------------------------------------------------------------------
# The compartment (empty: the root compartment, the tenancy, which is fine for a test server).
COMPARTMENT_ID="${COMPARTMENT_ID:-}"
# The public subnet (empty: the only public subnet of the compartment, if there is exactly one).
SUBNET_ID="${SUBNET_ID:-}"
# The public SSH key which will log in as "ubuntu".
SSH_PUBLIC_KEY_FILE="${SSH_PUBLIC_KEY_FILE:-$HOME/.ssh/id_ed25519.pub}"
DISPLAY_NAME="${DISPLAY_NAME:-openmu-season2}"
# A smaller instance finds room more easily. 2 OCPUs and 12 GB are plenty for a test server.
OCPUS="${OCPUS:-2}"
MEMORY_GB="${MEMORY_GB:-12}"
BOOT_VOLUME_GB="${BOOT_VOLUME_GB:-50}"
UBUNTU_VERSION="${UBUNTU_VERSION:-24.04}"
# The free amount of A1 of the account. Oracle's documentation said 4 OCPUs and 24 GB for years; a
# report of July 2026 says Always Free accounts got 2 and 12 since June 2026 (PAYG accounts keep 4
# and 24). Check the limits of your account (Governance > Limits, Quotas and Usage) and set these.
FREE_OCPUS="${FREE_OCPUS:-2}"
FREE_MEMORY_GB="${FREE_MEMORY_GB:-12}"
# Seconds between two rounds over the availability domains, and the longest wait after "too many
# requests" (the wait doubles up to it).
RETRY_SECONDS="${RETRY_SECONDS:-120}"
MAX_BACKOFF_SECONDS="${MAX_BACKOFF_SECONDS:-900}"
# ------------------------------------------------------------------------------------------------

SHAPE="VM.Standard.A1.Flex"

log() { printf '[%s] %s\n' "$(date '+%Y-%m-%d %H:%M:%S')" "$*"; }
fail() { log "ERRO: $*"; exit 1; }

command -v oci >/dev/null || fail "a OCI CLI não está instalada (no Cloud Shell ela já vem pronta)."
command -v python3 >/dev/null || fail "python3 não encontrado."
[[ -f "$SSH_PUBLIC_KEY_FILE" ]] || fail "chave SSH pública não encontrada em $SSH_PUBLIC_KEY_FILE (crie com: ssh-keygen -t ed25519)."

# Reads a JSON document from stdin and prints what the python expression gives for it ("d").
json() { python3 -c "import json,sys; d=json.load(sys.stdin); print($1)"; }

if [[ -z "$COMPARTMENT_ID" ]]; then
    # The Cloud Shell names the tenancy in OCI_TENANCY; elsewhere the CLI's config file does.
    COMPARTMENT_ID="${OCI_TENANCY:-$(sed -n 's/^tenancy *= *//p' "${OCI_CLI_CONFIG_FILE:-$HOME/.oci/config}" 2>/dev/null | head -n 1)}"
    [[ -n "$COMPARTMENT_ID" ]] || fail "não consegui descobrir o tenancy; defina COMPARTMENT_ID."
fi
log "Compartimento: $COMPARTMENT_ID"

if [[ -z "$SUBNET_ID" ]]; then
    SUBNET_ID=$(oci network subnet list --compartment-id "$COMPARTMENT_ID" --all 2>/dev/null \
        | json "' '.join(s['id'] for s in d.get('data', []) if not s['prohibit-public-ip-on-vnic'] and s['lifecycle-state'] == 'AVAILABLE')")
    [[ -n "$SUBNET_ID" ]] || fail "nenhuma subnet pública encontrada: crie a rede pelo assistente (veja o README) ou defina SUBNET_ID."
    [[ "$SUBNET_ID" != *" "* ]] || fail "há mais de uma subnet pública; escolha uma e defina SUBNET_ID."
fi
log "Subnet: $SUBNET_ID"

IMAGE_ID=$(oci compute image list --compartment-id "$COMPARTMENT_ID" --operating-system "Canonical Ubuntu" \
    --operating-system-version "$UBUNTU_VERSION" --shape "$SHAPE" --sort-by TIMECREATED --sort-order DESC --all 2>/dev/null \
    | json "next((i['id'] for i in d.get('data', []) if 'aarch64' in i['display-name'] and 'Minimal' not in i['display-name']), '')")
[[ -n "$IMAGE_ID" ]] || fail "não achei a imagem Ubuntu $UBUNTU_VERSION para ARM."
log "Imagem: $IMAGE_ID"

mapfile -t ADS < <(oci iam availability-domain list --compartment-id "$COMPARTMENT_ID" 2>/dev/null | json "'\n'.join(a['name'] for a in d['data'])")
[[ ${#ADS[@]} -gt 0 ]] || fail "não consegui listar os availability domains."
log "Availability domains: ${ADS[*]}"
log "Pedido: $OCPUS OCPU, $MEMORY_GB GB, disco de $BOOT_VOLUME_GB GB, nome \"$DISPLAY_NAME\"."

# Prints "<instances with the name> <A1 OCPUs in use> <A1 GB in use>" of the instances which are not terminated.
usage() {
    oci compute instance list --compartment-id "$COMPARTMENT_ID" --all 2>/dev/null | json "
' '.join(str(x) for x in (lambda live: (
    sum(1 for i in live if i['display-name'] == '$DISPLAY_NAME'),
    sum(float(i['shape-config']['ocpus']) for i in live if i['shape'] == '$SHAPE'),
    sum(float(i['shape-config']['memory-in-gbs']) for i in live if i['shape'] == '$SHAPE')))(
    [i for i in d.get('data', []) if i['lifecycle-state'] not in ('TERMINATED', 'TERMINATING')]))"
}

print_ip() {
    local instance_id=$1 ip=""
    for _ in $(seq 1 30); do
        ip=$(oci compute instance list-vnics --instance-id "$instance_id" 2>/dev/null \
            | json "next((v.get('public-ip') or '' for v in d.get('data', [])), '')")
        [[ -n "$ip" ]] && break
        sleep 10
    done
    log "Instância criada: $instance_id"
    if [[ -n "$ip" ]]; then
        log "IP público: $ip   ->   ssh ubuntu@$ip"
    else
        log "O IP público ainda não apareceu; veja no console (Compute > Instances)."
    fi
}

backoff=$RETRY_SECONDS
round=0
while true; do
    round=$((round + 1))
    read -r existing used_ocpus used_memory <<<"$(usage)"
    [[ -n "${used_memory:-}" ]] || fail "não consegui listar as instâncias do compartimento."
    [[ "$existing" == "0" ]] || { log "Já existe uma instância chamada \"$DISPLAY_NAME\"; nada a fazer."; exit 0; }
    python3 -c "import sys; sys.exit(0 if $used_ocpus + $OCPUS <= $FREE_OCPUS and $used_memory + $MEMORY_GB <= $FREE_MEMORY_GB else 1)" \
        || fail "com as instâncias A1 que já existem ($used_ocpus OCPU, $used_memory GB), o pedido passaria do gratuito ($FREE_OCPUS OCPU, $FREE_MEMORY_GB GB)."

    for ad in "${ADS[@]}"; do
        log "Rodada $round: tentando em $ad..."
        output=$(oci compute instance launch \
            --compartment-id "$COMPARTMENT_ID" \
            --availability-domain "$ad" \
            --shape "$SHAPE" \
            --shape-config "{\"ocpus\": $OCPUS, \"memoryInGBs\": $MEMORY_GB}" \
            --image-id "$IMAGE_ID" \
            --subnet-id "$SUBNET_ID" \
            --assign-public-ip true \
            --boot-volume-size-in-gbs "$BOOT_VOLUME_GB" \
            --ssh-authorized-keys-file "$SSH_PUBLIC_KEY_FILE" \
            --display-name "$DISPLAY_NAME" 2>&1)
        if [[ $? -eq 0 ]]; then
            instance_id=$(printf '%s' "$output" | json "d['data']['id']")
            print_ip "$instance_id"
            exit 0
        fi

        case "$output" in
            *"Out of host capacity"* | *"OutOfCapacity"* | *"out of capacity"*)
                log "Sem capacidade em $ad."
                backoff=$RETRY_SECONDS ;;
            *"TooManyRequests"* | *'"status": 429'*)
                backoff=$((backoff * 2 > MAX_BACKOFF_SECONDS ? MAX_BACKOFF_SECONDS : backoff * 2))
                log "Muitas tentativas seguidas; esperando $backoff s."
                sleep "$backoff"
                continue 2 ;;
            *"LimitExceeded"* | *"QuotaExceeded"*)
                fail "a conta não tem limite para isso (LimitExceeded): reduza OCPUS/MEMORY_GB ou veja os limites da conta. Resposta: $output" ;;
            *)
                fail "resposta inesperada da Oracle, parei para você olhar: $output" ;;
        esac
    done

    log "Nenhum domínio com capacidade; nova rodada em $RETRY_SECONDS s."
    sleep "$RETRY_SECONDS"
done
