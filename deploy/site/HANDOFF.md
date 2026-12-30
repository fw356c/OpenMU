# Handoff: site do servidor (WordPress) — estado em 18/12/2026

Para quem continuar o site (ex.: uma sessão do Claude no desktop). Leia também `SITE.md` (instalação e
operação) e as regras do repositório (`AGENTS.md`, `docs/CODING_RULES.md`).

## Regras que não mudam

- Respostas ao Alison em português, diretas e curtas; explicar o caminho antes de mudanças grandes; testar de
  verdade (prints) e dizer o que não foi testado.
- **Tema darks (Agência WooW / Morpheus MuWeb):** comprado pelo Alison, uso só no servidor dele. **Nenhum
  arquivo do zip (imagens, CSS, fontes, PHP) entra no repositório**, que é público. O zip vai direto para a VM do
  site; o nosso código só lê as imagens de lá. Pode olhar o CSS/telas do zip para copiar medidas e cores, mas o
  CSS que vai para o repo é escrito por nós.
- Nunca pedir senhas, chaves de API ou tokens no chat; a chave da API é digitada pelo Alison no prompt do
  `install-site.sh` (`KEEP_API_KEY=0 bash ~/install-site.sh`).
- Commits terminam com o trailer de co-autoria usado no repositório; sem identificadores de modelo.
- Nomes do jogo (classes, itens, mapas, eventos) ficam em inglês; interface em português.

## Onde está no ar

| O quê | Onde |
|---|---|
| Site | https://toraemu.duckdns.org (VM Oracle E2.1.Micro, IP público 157.151.4.126, privado 10.0.0.48) |
| Servidor do jogo | VM 134.65.226.175 (privado 10.0.0.158), `/opt/openmu-season2/server`, painel em `localhost:8080` por túnel SSH |
| Ligação | o site chama `http://10.0.0.158:8080/api/website/...` com a chave (papel Web Manager); a porta 8080 só aceita 10.0.0.48 (Security List + regra `DOCKER-USER` "openmu-site-panel", com `--ctdir ORIGINAL`) |

Para o site novo funcionar inteiro, o servidor precisa estar no commit `7fce929` ou depois (endpoint
`/api/website/overview` e VIP no login: `install-vps.sh` na VM do jogo) e a chave precisa da função
**"Server overview"** marcada (painel > API keys > Change).

## Arquitetura

```
WordPress (pt_BR) na VM do site, instalado/atualizado por deploy/site/install-site.sh
├─ tema pai  openmu-classic      github.com/nolt/openmu-wp-classic-theme  (commit fixo THEME_REF)
├─ plugin    openmu-wp-connect   github.com/nolt/openmu-wp-connect        (commit fixo PLUGIN_REF)
│            + patch deploy/site/wordpress/patches/openmu-wp-connect-vip.patch (guarda isVip/vipUntil do login)
└─ nossa parte: deploy/site/wordpress/   (o instalador faz sparse clone do branch season2)
   ├─ themes/openmu-season2/      tema filho "MU Season 2 Dark"
   │   ├─ parts/header.html        topo: título, contagem, barra de menu
   │   ├─ parts/sidebar-left.html  conta, VIP, guilds, BC/DS/CC
   │   ├─ parts/sidebar-right.html Servidor, Castle Siege, staff
   │   ├─ templates/front-page.html  centro: download/registro, eventos, resets, notícias; embaixo, as classes
   │   ├─ assets/css/season2.css   visual escuro (funciona sem o zip)
   │   ├─ assets/css/skin.css      arte do darks: topo, títulos das caixas, botões do começo, Castle Siege e rodapé (só carrega se ela existir)
   │   └─ functions.php            detecta a skin (uploads/openmu-season2-skin/bb-images) e põe body.s2-skin
   ├─ plugins/openmu-season2/      blocos dinâmicos (render em PHP, sem build):
   │     server-info, guild-ranking, castle-siege, staff, vip, countdown, shortcuts,
   │     classes, downloads (versões das Releases do MuMain), tab-bar; login-panel.php faz da caixa Conta o único login; Configurações > MU Season 2 (rates, inauguração, links)
   ├─ i18n/*.pt_BR.json + build.py → languages/{themes,plugins}/*.po/.mo (tradução do tema e do plugin nolt)
   └─ content/commands.html, download.html  (comandos da página Informações e página Download)
```

Skin: o instalador pega `SKIN_ZIP` ou o primeiro `~/darks*.zip` da VM do site, guarda em
`/opt/openmu-site/skin.zip` e extrai só `assets/bb-images` e `assets/images/full-class` para
`wp-content/uploads/openmu-season2-skin/`. Marca (logo e ícones): `BRAND_ZIP` ou `~/mu-skadi-site*.zip`, em
`uploads/openmu-season2-brand/`; também fora do repositório. `skin.css` usa caminhos relativos `../../../../uploads/...`.

### Regras do visual (desde a versão 0.6.0)

- Cores e medidas nas variáveis do começo de `season2.css`: fundo neutro frio, vermelho só na ação principal da
  página, azul-gelo da logo nos links, dourado em posições de ranking, subtítulos e destaque do menu.
- Movimento só no topo: gelo, brasas e a magia da mão (`assets/js/header.js`, só com o darks) e a luz da logo
  (`brand.css`; as posições dos olhos são as da imagem da logo). Quem pede menos movimento no sistema vê tudo parado.
- A garra do darks fica só nos quadros principais (centro da home, Classes e título das páginas).
- O corte de lâmina (`--s2-blade`) fica só no botão principal e embaixo do item atual do menu.
- Títulos sem maiúsculas forçadas nem espaçamento entre letras; sem brilhos e sem degradê em caixas e botões.

## API do servidor usada pelo site (fork, `src/Web/AdminPanel*`)

`/api/website/`: `status`, `ranking`, `minigames/ranking`, `events`, `characters/{nome}`, `login`, `accounts`
(cadastro), troca de senha e **`overview`** (nosso: contas, personagens, guilds, dono do castelo, ranking de
guilds com marca em 64 dígitos hex = paleta do jogo, staff = personagens GM com online). Cada função precisa estar
marcada na chave. Código: `WebsiteController.cs`, `WebsiteOperations.cs`, testes em
`tests/MUnique.OpenMU.Web.Tests/Api/WebsiteOperationsTests.cs`.

## Como testar sem mexer no site no ar

Fiz assim (Linux, Docker): um container Ubuntu 24.04 com systemd rodando o `install-site.sh` com
`SITE_FILES=<cópia de deploy/site/wordpress>` e `SKIP_TLS=1`, `DOMAIN=site.test`, e um servidor OpenMU local
(docker compose do `deploy/season2`) em `127.0.0.1:8080`; Playwright para os prints (`--host-resolver-rules=MAP
site.test 127.0.0.1`). No desktop dá para fazer o mesmo com Docker Desktop/WSL, ou testar direto na VM do site
depois de um backup.

Depois de trocar CSS/PHP na mão dentro da VM: `sudo rm -rf /var/cache/nginx/openmu-site/*` (cache de página de
1 min) e, para dados da API, `sudo -u www-data wp --path=/var/www/openmu-site transient delete --all`.

Cuidados que já morderam:
- `/opt/openmu-site` é só do root: testes e leituras lá dentro com `sudo` (`sudo test -d`, `patch -i`).
- wp-cli sempre como `www-data` (`sudo -u www-data env WP_CLI_CACHE_DIR=/var/cache/wp-cli wp --path=...`).
- O tema pai estiliza botões/campos com `:where(...)`; os overrides ficam em `season2.css` com `:is(...)`.
- Rodar o instalador de novo é seguro: troca tema/plugins pelos do GitHub, mantém banco, chave e páginas
  editadas (só reescreve comandos/Download enquanto ainda têm o texto padrão do tema pai; os blocos `server-rates` e
  `vip-benefits` entram uma vez nas páginas Informações e VIP, sem mexer no texto que já está lá).

## O que falta / ideias

1. Logo do servidor no lugar do texto "MU SEASON 2" (o `logo.png` do darks é "Heroes XIII", não serve).
2. Celular (até 760 px): layout próprio em `assets/css/phone.css`, com barra fixa embaixo (bloco `tab-bar`).
3. Páginas internas (Ranking, Eventos, Armory, Mini games, Notícias): só herdaram o estilo das caixas; vale
   passar uma a uma no padrão do darks (título com placa, breadcrumb como o `breadcrumber-custom` do darks).
4. Notícias: criar a categoria/visual dos posts como no darks (título em faixa, imagem 680x283, "Leia mais").
5. Páginas VIP e Moedas têm texto provisório; Moedas fica "em breve" até ter pagamento.
6. Itens das tooltips da Armory continuam em inglês (decisão: nomes do jogo em inglês).
7. Enquete e rodapé: não feitos (enquete = plugin pronto do WordPress).
8. Possível contribuição upstream: o patch do VIP e a tradução pt_BR para o nolt/openmu-wp-connect.

## Commits do site (branch season2)

`86fa19c` download · `7fce929` API overview/VIP · `9abf5c4` tema/plugin/pt · `407e595` permissões do instalador ·
`0dc13d8` botões · `92a1c68` skin · `d23af25` topo/menu como o darks · `a2bdb22` formulários.
