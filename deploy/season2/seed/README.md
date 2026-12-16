# Dados iniciais do Season 2

Os dados que o servidor cria na primeira subida, sem contas, para máquinas pequenas: na VM x86 gratuita
da Oracle (1 GB de RAM), criá-los leva horas. Em máquinas com menos de 2,5 GB de RAM, o
`install-vps.sh` restaura estes arquivos num banco vazio (`SEED_DATABASE=1` força, `SEED_DATABASE=0`
desliga).

- `season2-roles.sql`: os usuários do banco que o servidor usa (`config`, `account`, `friend`,
  `guild`), com as senhas padrão do `ConnectionSettings.xml`.
- `season2-initial.dump`: o banco `openmu` (`pg_dump -Fc`).

Foram gerados pela imagem `ghcr.io/fw356c/openmu:season2` do commit `49903cb`, com o
`docker-compose.yml` desta pasta (`-version:season2 -notestaccounts`). Migrations e atualizações mais
novas o servidor aplica sozinho ao subir. Para gerar de novo: suba o servidor numa máquina com memória
de sobra e o banco vazio, espere "...initialization finished", pare o serviço `openmu` e rode:

```bash
docker compose exec -T database pg_dumpall -U postgres --globals-only \
  | grep -v -E "^(CREATE|ALTER) ROLE postgres\b" | grep -v -E "^--|^SET |^$" > seed/season2-roles.sql
docker compose exec -T database pg_dump -U postgres -Fc -d openmu > seed/season2-initial.dump
```
