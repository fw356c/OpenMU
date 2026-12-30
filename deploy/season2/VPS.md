# Servidor Season 2 numa VPS — passo a passo

Serve para a VM gratuita da Oracle (região Brazil Southeast, Vinhedo) e para qualquer VPS com Ubuntu
22.04 ou 24.04, ARM ou x86, com pelo menos 2 GB de RAM (4 GB ou mais é melhor).

## Resumo

1. Criar a VM, com o console ou com o script `oci/launch-a1-instance.sh`.
2. Liberar as portas do jogo no firewall da nuvem.
3. Entrar na VM por SSH e rodar `install-vps.sh`: ele instala tudo e sobe o servidor.
4. Apontar o cliente para o IP da VM.

## 1. Oracle Cloud: conta e VM

1. **Recomendado: passar para PAYG.** Billing & Cost Management > Upgrade and Manage Payment. Os
   recursos Always Free continuam sem custo, e fica muito mais fácil conseguir a VM ARM.
2. **Alerta de orçamento.** Billing & Cost Management > Budgets > Create Budget, com valor de R$ 1 e
   alerta para o seu e-mail.
3. **Rede.** Na página inicial, no card Build: "Set up a network with a wizard" > **Create VCN with
   Internet Connectivity**. Deixe tudo no padrão.
4. **VM.** Primeiro tente pelo console: Build > Create a VM instance.
   - **Image:** Canonical Ubuntu 24.04 (a normal, não a Minimal).
   - **Shape:** Ampere > VM.Standard.A1.Flex, com **2 OCPU e 12 GB**.
   - **Networking:** a VCN criada, subnet pública, "Assign a public IPv4 address" ligado.
   - **SSH keys:** "Generate a key pair for me". **Baixe as duas chaves.**
   - **Boot volume:** 50 GB.

   Se der "Out of host capacity", use o script `oci/launch-a1-instance.sh` no Cloud Shell. O
   passo a passo está em `oci/README.md`.

## 2. Portas na nuvem (Security List)

Networking > Virtual Cloud Networks > a sua VCN > a subnet pública > a Security List > **Add Ingress
Rules**. Uma regra para cada linha, todas com Source CIDR `0.0.0.0/0` e protocolo TCP:

| Porta(s) | Para quê |
|---|---|
| 44405-44407 | connect servers (o cliente MuMain usa a 44407) |
| 45901-45909 | game servers |
| 45980 | chat |
| 8081 | avatares dos personagens (só `GET /api/avatar/<nome>`; o cliente usa `AvatarBaseUrl=http://<IP>:8081`) |
| 8082 | atualizações dos clientes (launcher do PC e app Android; veja "Atualizações dos clientes") |

**Não** abra a 8080 (Admin Panel) nem a 5432 ou a 5433 (banco). O Admin Panel é acessado por túnel
SSH, veja o passo 5.

## 3. Entrar na VM pelo Windows

No PowerShell (o Windows 10 e 11 já têm SSH):

```powershell
ssh -i C:\caminho\da\chave-privada.key ubuntu@<IP-da-VM>
```

Se o Windows reclamar das permissões da chave, rode antes:
`icacls C:\caminho\da\chave-privada.key /inheritance:r /grant:r "$($env:USERNAME):(R)"`

## 4. Instalar o servidor (dentro da VM)

```bash
curl -fsSL https://raw.githubusercontent.com/fw356c/OpenMU/season2/deploy/season2/install-vps.sh -o install-vps.sh
bash install-vps.sh
```

O script:

1. Instala Docker, Compose e git, e cria swap se a máquina tiver pouca memória.
2. Baixa a imagem pronta do servidor, que o GitHub Actions gera a cada push no `season2` para x86 e
   ARM. Leva poucos minutos. Com `IMAGE_SOURCE=build bash install-vps.sh` ele compila na própria
   máquina em vez de baixar.
3. Cria `/opt/openmu-season2/server/.env` com senhas aleatórias e o IP público da VM. Em máquina com
   pouca RAM (como a VM x86 gratuita da Oracle, de 1 GB), liga o modo econômico de memória do .NET.
4. Libera as portas do jogo no firewall do Ubuntu. As imagens da Oracle bloqueiam tudo menos o SSH.
5. Sobe o servidor, o banco PostgreSQL e o backup diário, e espera o servidor responder. Em máquina
   com menos de 2,5 GB de RAM, ele restaura os dados iniciais prontos de `seed/` num banco vazio, em
   vez de o servidor criá-los: na VM x86 gratuita da Oracle, criar os dados levaria horas.

No final ele mostra o IP, a senha do Admin Panel e os comandos úteis.

## 5. Admin Panel e contas

No seu PC, abra um túnel e deixe a janela aberta:

```powershell
ssh -i C:\caminho\da\chave-privada.key -L 8080:localhost:8080 ubuntu@<IP-da-VM>
```

Abra `http://localhost:8080` e entre com o usuário `admin` e a senha que o script mostrou (ela fica no
`.env` da VM). Crie as contas dos jogadores em **Accounts**: o servidor de produção não cria contas
de teste.

## 6. Cliente

No `config.ini` do cliente, na seção `[CONNECTION SETTINGS]`:

```ini
ServerIP=<IP-da-VM>
ServerPort=44407
```

## Manutenção

Todos os comandos abaixo rodam na VM, na pasta `/opt/openmu-season2/server`.

| Para | Comando |
|---|---|
| Ver o log | `sudo docker compose logs -f openmu` |
| Medir a conexão dos jogadores online (10 min) | `bash /opt/openmu-season2/src/deploy/season2/measure-connections.sh` |
| Ver o que o servidor sabe de um personagem (resets em cada backup, log) | `bash /opt/openmu-season2/src/deploy/season2/check-character.sh NOME` |
| Reiniciar | `sudo docker compose restart openmu` |
| Atualizar para o código mais novo do `season2` | `bash ~/install-vps.sh` (mantém o banco e as senhas) |
| Backups | ficam em `backups/`, um por dia, os últimos 7 |
| Restaurar um backup | veja o comentário no `docker-compose.yml` |

## Atualizações dos clientes (porta 8082)

O launcher do PC (`MuLauncher.exe`) e o app Android baixam as atualizações do cliente desta VM, no
container `update-server` (nginx, só `GET`/`HEAD`, arquivos estáticos):

- `http://<IP-da-VM>:8082/pc/manifest.json` (+ `.sig`) e `/pc/files/...`: o launcher compara o
  manifesto com a pasta do jogo e baixa só os arquivos que mudaram.
- `http://<IP-da-VM>:8082/android/android.json` (+ `.sig`) e o APK.
- `http://<IP-da-VM>:8082/android-data/manifest.json` (+ `.sig`) e `/android-data/files/...`: os dados do
  jogo no Android (telas, textos, mapas, itens), que não vêm no APK. Na primeira abertura o app baixa tudo em pacotes
  (`/android-data/packs/`, cerca de 480 MB); depois, só os arquivos que mudaram, sem instalar um APK novo. O APK só é
  obrigatório quando o código nativo do jogo mudou, e só é servido depois dos dados dele.
- `http://<IP-da-VM>:8082/sounds/manifest.json` (+ `.sig`) e `/sounds/files/...`: os sons e as músicas, que não vêm do
  GitHub: quem tem os arquivos publica com `src/updater/sounds/publish-sounds.ps1` do cliente. Reinstalar não apaga.
- `http://<IP-da-VM>:8082/launcher-skin/manifest.json` (+ `.sig`) e `/launcher-skin/files/...`: a arte do launcher do PC,
  publicada pelo dono com `src/updater/skin/publish-launcher-skin.ps1` do cliente. Reinstalar não apaga.

De onde vêm: cada build dos workflows "Season 2 Windows build" e "Season 2 Android build" do
`fw356c/MuMain` (rodados no `season2-custom`) vira uma GitHub Release (`season2-pc-<n>` e
`season2-android-<n>`). O `install-vps.sh` instala o `fetch-client-updates.py`, que busca a release
mais nova de cada canal pela API pública do GitHub (sem token) na hora e depois a cada 15 minutos
(`/etc/cron.d/openmu-client-updates`). Ele extrai numa pasta nova em `updates/releases/` e só então
troca o link `updates/pc`, `updates/android` ou `updates/android-data`, então ninguém baixa um canal pela metade. Guarda as 2
últimas versões de cada canal; arquivos iguais entre elas são hard links, então ocupam o espaço uma
vez só. A VM não confere assinaturas: o launcher e o app recusam qualquer manifesto não assinado com
a chave de atualização (`src/updater/README.md` do MuMain).

Novos jogadores baixam o cliente completo (`MuMain-season2-pc-full.zip`) na página de Releases do
GitHub, não desta VM.

| Para | Comando (em `/opt/openmu-season2/server`) |
|---|---|
| Publicar agora uma build nova, sem esperar o cron | `python3 fetch-client-updates.py updates` |
| Ver o que o cron buscou | `cat client-updates.log` |
| Ver o que está no ar | `ls -l updates` e `curl -s localhost:8082/pc/manifest.json \| head` |
| Voltar para a versão anterior | `ln -sfn releases/pc-<n> updates/pc` (o próximo cron volta para a mais nova; apague a release no GitHub para impedir) |
| Desligar | `CLIENT_UPDATES=0 bash ~/install-vps.sh` |

Lembre de liberar a porta **8082** na Security List (passo 2).

## Site do servidor

O site (WordPress) roda numa segunda VM grátis, na mesma rede: veja [`../site/SITE.md`](../site/SITE.md).

## Se o jogo não conectar

1. Na VM, `sudo docker compose ps`: tudo deve estar `running`.
2. Confira as regras de entrada da Security List (passo 2).
3. Confira se o `PUBLIC_IP` no `.env` é o IP público da VM. Se mudou: corrija, rode
   `sudo docker compose up -d` e reinicie o cliente.

## Para uma sessão do Claude Code no seu PC

Se for continuar com o Claude Code rodando no seu computador, cole isto para ele ter o contexto:

> Servidor MU Online OpenMU do fork `fw356c/OpenMU`, branch `season2`. O deploy está em
> `deploy/season2` (`docker-compose.yml`, `install-vps.sh`, `VPS.md`, `oci/launch-a1-instance.sh` e
> `oci/README.md`). A conta da Oracle Cloud tem região principal Brazil Southeast (Vinhedo). Quero a
> VM gratuita ARM, 2 OCPU e 12 GB, Ubuntu 24.04, com as portas 44405-44407, 45901-45909 e 45980 abertas
> e o Admin Panel só por túnel SSH. Siga o `VPS.md`. Explique o caminho antes de fazer mudanças
> grandes.
