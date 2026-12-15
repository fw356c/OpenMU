# VPS de teste na Oracle Cloud (Always Free)

`launch-a1-instance.sh` tenta criar a VM ARM gratuita (VM.Standard.A1.Flex) até a Oracle ter
máquina livre. Quando a região está cheia, a Oracle responde "Out of host capacity". O script tenta
de novo a cada 2 minutos, em todos os availability domains, e para assim que a VM existe.

## O que você precisa

1. **Conta na Oracle Cloud** (cloud.oracle.com). Ela pede cartão de crédito para confirmar a
   identidade.
2. **Recomendado: passar a conta para PAYG** (Billing & Cost Management > Upgrade and Manage Payment).
   - Contas PAYG conseguem máquina com muito mais facilidade.
   - Os recursos Always Free continuam sem custo.
   - Logo depois, crie um **alerta de orçamento** (Billing > Budgets), por exemplo de R$ 1, para
     ser avisado se algo começar a cobrar.
3. **A rede (uma vez só):** Networking > Virtual Cloud Networks > **Start VCN Wizard** >
   **Create VCN with Internet Connectivity**. Dê um nome, deixe o resto como está e crie. O script
   acha a subnet pública sozinho.
4. **Uma chave SSH:** é com ela que você entra na VM. Dentro do Cloud Shell, rode
   `ssh-keygen -t ed25519` e aperte Enter em tudo. Guarde também uma cópia da chave privada
   (`~/.ssh/id_ed25519`) no seu PC, para entrar na VM de lá.

## Como rodar (no Cloud Shell)

1. No console da Oracle, abra o **Cloud Shell** (ícone `>_` no topo). A CLI da Oracle, o python e o
   login já vêm prontos.
2. Copie o script para lá. Pelo menu do Cloud Shell: engrenagem > Upload. Ou cole o conteúdo com
   `nano launch-a1-instance.sh`.
3. Rode:

   ```bash
   chmod +x launch-a1-instance.sh
   ./launch-a1-instance.sh
   ```

4. Deixe a aba aberta. Quando conseguir, ele mostra o IP e o comando de acesso
   (`ssh ubuntu@<ip>`).

O Cloud Shell pode fechar a sessão depois de um tempo sem uso. Se isso acontecer, é só rodar de
novo: o script nunca cria uma segunda VM.

## Ajustes (variáveis na frente do comando)

| Variável | Padrão | Para quê |
|---|---|---|
| `OCPUS` / `MEMORY_GB` | 2 / 12 | Tamanho da VM. Menor encaixa mais fácil, e 1 / 6 também roda o teste. |
| `FREE_OCPUS` / `FREE_MEMORY_GB` | 2 / 12 | Limite gratuito da sua conta: veja em Governance > Limits, Quotas and Usage. Em PAYG costuma ser 4 / 24. |
| `RETRY_SECONDS` | 120 | Intervalo entre as rodadas de tentativa. |
| `DISPLAY_NAME` | openmu-season2 | Nome da VM. |
| `SUBNET_ID`, `COMPARTMENT_ID` | descobertos sozinhos | Só se houver mais de uma subnet pública ou se você usar um compartimento próprio. |

Exemplo: `OCPUS=1 MEMORY_GB=6 ./launch-a1-instance.sh`

## Segurança

O script para sozinho, sem criar nada, em três casos:

- Se a VM criada mais as VMs ARM que você já tem passariam do limite gratuito. Contas Always Free
  que passam do limite têm as VMs ARM desligadas e depois apagadas.
- Se a Oracle responder `LimitExceeded`.
- Se aparecer qualquer erro que ele não conhece. O erro é mostrado para você ver.

## Depois que a VM existir

1. **Portas:** liberar no Security List da subnet (Ingress Rules) e no firewall do Ubuntu, todas TCP:
   - 44407: connect server do cliente MuMain;
   - 45901-45906: game servers;
   - 45980: chat server.
2. **Admin Panel:** o `docker-compose.yml` já o deixa só na própria VM (porta 8080). Não abra para a
   internet; acesse por túnel SSH: `ssh -L 8080:localhost:8080 ubuntu@<ip>` e abra
   `http://localhost:8080` no navegador.
3. **Servidor:** entre na VM por SSH e siga o `../VPS.md`. O `install-vps.sh` instala e sobe tudo
   com um comando.
