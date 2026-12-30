#!/usr/bin/env bash
# Shows what the server knows about a character: its resets in each backup and now, and its lines in the log, with
# the failed saves of all players. It only reads. Run it on the VPS:
#
#   bash check-character.sh NAME
[[ "${1:-}" =~ ^[^\'\"\\]{1,10}$ ]] || { echo "Uso: bash check-character.sh NOME_DO_PERSONAGEM"; exit 1; }
NAME=$1
GAME=${GAME_CONTAINER:-openmu-season2}
RESETS=89a891a7-f9f9-4ab5-af36-12056e53a5f7
LEVEL=$(sudo docker exec "$GAME-backup" psql -d openmu -tAc "select \"Id\" from config.\"AttributeDefinition\" where split_part(\"Designation\", '||', 1) = 'Level'" | head -1)
IFS='|' read -r ID LOGIN < <(sudo docker exec "$GAME-backup" psql -d openmu -tAc \
  "select c.\"Id\", a.\"LoginName\" from data.\"Character\" c join data.\"Account\" a on a.\"Id\" = c.\"AccountId\" where lower(c.\"Name\") = lower('$NAME')")
[[ -n "$ID" ]] || { echo "Personagem $NAME não encontrado no banco."; exit 1; }

echo "== Resets e level em cada backup"
sudo docker exec "$GAME-backup" sh -c 'ls /backups/openmu-*.dump' | while read -r file; do
  sudo docker exec "$GAME-backup" pg_restore -a -n data -t StatAttribute -f - "$file" </dev/null \
    | awk -F'\t' -v id="$ID" -v r="$RESETS" -v l="$LEVEL" -v f="$(basename "$file" .dump)" '
      /^COPY /{split($0, a, /[(),]/); for (i = 2; i in a; i++) {gsub(/[ "]/, "", a[i]); col[a[i]] = i - 1}; next}
      col["CharacterId"] && $col["CharacterId"] == id {if ($col["DefinitionId"] == r) x = x " " $col["Value"]; if ($col["DefinitionId"] == l) y = y " " $col["Value"]}
      END {printf "%-24s resets:%s  level:%s\n", f, x == "" ? " -" : x, y == "" ? " -" : y}'
done

echo "== Agora no banco"
sudo docker exec "$GAME-backup" psql -d openmu -c "
  select (select string_agg(s.\"Value\"::text, ' ') from data.\"StatAttribute\" s where s.\"CharacterId\" = c.\"Id\" and s.\"DefinitionId\" = '$RESETS') resets,
         (select string_agg(s.\"Value\"::text, ' ') from data.\"StatAttribute\" s where s.\"CharacterId\" = c.\"Id\" and s.\"DefinitionId\" = '$LEVEL') as level,
         split_part(m.\"Name\", '||', 1) mapa, c.\"PositionX\" x, c.\"PositionY\" y, c.\"CreateDate\"::timestamp(0) criado
  from data.\"Character\" c left join config.\"GameMapDefinition\" m on m.\"Id\" = c.\"CurrentMapId\" where c.\"Id\" = '$ID'"

LOG=$(mktemp)
trap 'rm -f "$LOG"' EXIT
sudo docker logs "$GAME" 2>&1 | sed -E 's/address: [^ ]+/address: -/; s/([0-9]{1,3}\.){3}[0-9]{1,3}/-/g' >"$LOG"
echo "== Log guardado desde: $(grep -m1 -oE '^20[0-9-]+ [0-9:]+' "$LOG")"
echo "== Salvamentos que falharam (todos os jogadores)"
grep -cE "Error when saving the progress|Couldn't save" "$LOG"
echo "== Motivos"
grep -oE '^ *(--->)? ?[A-Za-z.]+Exception.*' "$LOG" | cut -c1-260 | sort | uniq -c | sort -rn | head -15
echo "== O que travou o salvamento"
grep -oE '(Save conflict for|Dropping) .*|Error stopping offline player.*|Failed to initialize offline player.*|Error while disconnecting player.*' "$LOG" | sed -E 's/Id=[0-9a-f-]+//g' | cut -c1-200 | sort | uniq -c | sort -rn | head -15
echo "== Linhas do personagem ou da conta (as últimas 120)"
grep -E '^20[0-9]{2}-' "$LOG" | grep -iF -e "$NAME" -e "$LOGIN" | cut -c1-300 | tail -120
