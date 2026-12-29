# Site do servidor (WordPress) numa segunda VM — passo a passo

O site roda numa VM separada da do servidor do jogo, na mesma conta e na mesma rede (VCN) da Oracle. Ele usa
WordPress com o tema [OpenMU Classic](https://github.com/nolt/openmu-wp-classic-theme) e o plugin
[OpenMU WP Connect](https://github.com/nolt/openmu-wp-connect) (status, ranking, armory, eventos, mini games e
login, cadastro e troca de senha com a conta do jogo), e com a nossa parte em `wordpress/`:

- **tema MU Season 2 Dark** (`wordpress/themes/openmu-season2`), filho do OpenMU Classic: portal escuro de três
  colunas, com a contagem da inauguração no topo;
- **plugin OpenMU Season 2** (`wordpress/plugins/openmu-season2`): Server info com as nossas rates e os totais,
  ranking de guilds com as marcas, Castle Siege, staff, VIP da conta e os botões Download, Registrar, VIP e Moedas.
  As rates, a data da inauguração e os links ficam em **Configurações > MU Season 2** no WordPress;
- **tradução pt_BR** do tema e do plugin (`wordpress/i18n`, gerada com `build.py`), páginas em português e a
  página **Informações** (antiga Comandos): XP, drop, resets, chances das joias e da Chaos Machine, lidos da
  configuração do servidor (mudou no painel, muda no site em até 2 minutos), e os comandos. A página **VIP** compara
  a conta Free com a VIP da mesma forma;
- um ajuste (`wordpress/patches`) que faz o login do site guardar o VIP da conta. O site nunca acessa o banco do jogo; ele chama a API de site
do Admin Panel pela rede interna, com uma chave que só libera as funções do site.

Cabe na VM grátis pequena da Oracle (VM.Standard.E2.1.Micro, 1 GB): `install-site.sh` usa nginx, PHP-FPM e
MariaDB com pouca memória, um swap de 2 GB e um cache de páginas de 1 minuto (cerca de 250 MB em uso).

## Jeito rápido: o Claude Code do seu PC faz tudo

Com a OCI CLI configurada no PC, cole isto numa sessão do Claude Code aberta no clone do fork (branch `season2`):

> Quero subir o site do meu servidor MU na Oracle seguindo `deploy/site/SITE.md`. A VM do servidor do jogo
> tem o IP público `<IP da VM do MU>` e entro nela com `ssh -i <caminho da chave> ubuntu@<IP>`. Use a mesma
> chave para a VM nova do site. Antes de começar, me diga em poucas linhas o que vai fazer. Depois:
> 1. rode `deploy/site/oci/launch-site-instance.sh` com `MU_PUBLIC_IP=<IP da VM do MU>` e
>    `SSH_PUBLIC_KEY_FILE=<a chave pública correspondente>`; ele cria a VM, abre as portas e mostra os IPs;
> 2. me mostre o IP público do site e espere eu dizer que apontei o DuckDNS e qual é o subdomínio;
> 3. na VM do servidor, rode `install-vps.sh` (baixando de novo do GitHub) com `SITE_IP=<IP privado do site>`;
> 4. na VM do site, baixe e rode `install-site.sh` com `DOMAIN` e `PANEL_URL` (IP privado do servidor, porta
>    8080) e confira `curl -s -o /dev/null -w '%{http_code}' <PANEL_URL>/api/website/status` lá dentro (401 = ok);
> 5. termine me dizendo o endereço do site e onde está a senha do WordPress.
> Nunca me peça senhas, tokens ou a chave da API no chat. A chave da API eu crio no painel e informo eu mesmo,
> rodando `KEEP_API_KEY=0 bash install-site.sh` na VM do site. Não mexa em nada além disso na conta da Oracle.

Ficam com você, porque são logins e segredos: o subdomínio no DuckDNS (passo 3 abaixo) e a chave da API
(passo 5 abaixo, depois `ssh` na VM do site e `KEEP_API_KEY=0 bash install-site.sh`).

## 1. A VM do site

O script `oci/launch-site-instance.sh` faz este passo e o seguinte pela OCI CLI. No console:

Na Oracle: Build > Create a VM instance.

- **Image:** Canonical Ubuntu 24.04 (a normal).
- **Shape:** Specialty and previous generation > **VM.Standard.E2.1.Micro** (Always Free).
- **Networking:** a **mesma VCN e a mesma subnet pública** da VM do servidor, com "Assign a public IPv4 address".
- **SSH keys:** pode usar a mesma chave da VM do servidor.

Anote o **IP público** e o **IP privado** (Instance details > Primary VNIC) desta VM, e o **IP privado** da VM
do servidor.

## 2. Portas na nuvem (Security List)

Na Security List da subnet, **Add Ingress Rules**, protocolo TCP:

| Origem (Source CIDR) | Porta | Para quê |
|---|---|---|
| `0.0.0.0/0` | 80 | site (e a validação do certificado HTTPS) |
| `0.0.0.0/0` | 443 | site com HTTPS |
| `<IP privado da VM do site>/32` | 8080 | API do painel, só para o site |

A porta 8080 **nunca** com origem `0.0.0.0/0`: é o Admin Panel.

## 3. Endereço grátis (DuckDNS)

1. Entre em duckdns.org (login com GitHub ou Google).
2. Crie um subdomínio, por exemplo `meumu` → `meumu.duckdns.org`.
3. Em "current ip", coloque o **IP público da VM do site** e clique em update ip.

Depois dá para trocar por um domínio próprio: aponte o domínio para o mesmo IP e rode o script com o novo `DOMAIN`.
O endereço antigo continua funcionando e redireciona para o novo. Para atender também o `www` (ou outros
endereços), passe-os em `SITE_ALIASES`, separados por espaço; cada um ganha certificado próprio, e a lista fica
guardada para as próximas atualizações:

```bash
DOMAIN=meumu.com.br SITE_ALIASES="www.meumu.com.br meumu.duckdns.org" bash install-site.sh
```

## 4. Abrir o painel para o site (na VM do servidor)

```bash
cd ~ && curl -fsSL https://raw.githubusercontent.com/fw356c/OpenMU/season2/deploy/season2/install-vps.sh -o install-vps.sh
SITE_IP=<IP privado da VM do site> bash install-vps.sh
```

O painel passa a ouvir também no IP privado da VM do servidor, e o firewall da máquina só deixa a VM do site
chegar nele. O `SITE_IP` fica guardado no `.env`: as próximas atualizações não precisam dele.

## 5. Chave da API (no Admin Panel)

Admin Panel > **API keys** > **Create API key**:

1. Application: `Site`; Role: **Web Manager**; Submit.
2. Na janela "Website functions", marque tudo **menos "Grant cash shop coins"**; Submit. "Server overview" é a
   função dos quadros de guilds, Castle Siege, staff e totais: numa chave criada antes dela, edite a chave em
   API keys > Change e marque essa função. O mesmo vale para "Upload and remove avatars of the characters of the
   logged-in account" (avatares dos personagens, veja abaixo).
3. A chave aparece uma vez só: copie. Não mande a chave em chat nem em print.

## 6. Instalar o site (na VM do site)

```bash
cd ~ && curl -fsSL https://raw.githubusercontent.com/fw356c/OpenMU/season2/deploy/site/install-site.sh -o install-site.sh
DOMAIN=meumu.duckdns.org PANEL_URL=http://<IP privado da VM do servidor>:8080 ADMIN_EMAIL=seu@email bash install-site.sh
```

No fim, ele pede a chave do passo 5 (não aparece na tela) e mostra o endereço do site e a senha do painel do
WordPress (`/wp-admin`). As senhas ficam em `/opt/openmu-site/site.env`.

Se o HTTPS falhar (DNS ainda não atualizado, porta 80 fechada), o site fica em HTTP: corrija e rode o script de
novo, que ele pega o certificado e passa o site para HTTPS.

## Avatares dos personagens

Na página da conta, o jogador escolhe um personagem e uma imagem (PNG, JPG ou WebP até 2 MB), ajusta no círculo e
envia; o avatar aparece na hora no ranking, no perfil do personagem, na staff e no jogo. A equipe remove um avatar
no Admin Panel, no editor do personagem (botão "Remover avatar"). Para ligar: `install-vps.sh` na VM do jogo (abre a
porta 8081, só para ler os avatares; libere TCP 8081 na Security List), a função de avatares marcada na chave do site
(passo 5) e `install-site.sh` na VM do site. Detalhes: `docs-website/docs/server-features/avatars.md`.

## Manutenção

- **Página Download:** mostra sozinha a versão mais nova do PC e do Android, lida das Releases públicas do
  `fw356c/MuMain` (até 10 minutos depois de publicadas). Os textos ficam em `plugins/openmu-season2/downloads.php`.

- **Atualizar** WordPress, tema e plugin: `bash ~/install-site.sh` (sem variáveis; ele lembra as da primeira vez).
- **Trocar a chave da API:** `KEEP_API_KEY=0 bash ~/install-site.sh`.
- **Backup:** o banco do site vai todo dia, às 04:30, para `/opt/openmu-site/backups` (7 dias).
- O certificado HTTPS renova sozinho.

## Se o site mostrar dados de demonstração

O plugin mostra dados de exemplo enquanto não consegue falar com o servidor. Confira, nesta ordem:

1. A chave (passo 5) foi informada: `sudo grep -c OPENMU_WP_CONNECT_API_KEY /var/www/openmu-site/wp-config.php` dá 1.
2. O painel responde da VM do site: `curl -s -o /dev/null -w '%{http_code}\n' http://<IP privado do servidor>:8080/api/website/status`
   dá `401` (sem chave) e não `000`.
3. A regra da porta 8080 na Security List tem como origem o IP privado da VM do site.
4. Na VM do servidor, o `.env` tem `SITE_IP` e `PANEL_SITE_BIND` (passo 4).
