# Funcionalidades

Catálogo de tudo que o Memo faz, agrupado por área e com exemplos. É a visão
"por capacidade" — para os detalhes internos, cada seção aponta para o documento
de referência ([architecture.md](architecture.md), [security.md](security.md),
[cli.md](cli.md), [ui.md](ui.md)).

## Visão geral

| Função | O que faz | Onde |
|--------|-----------|------|
| **Guardar segredo** | Cria/atualiza um documento cifrado | GUI (**+ Novo**) · `set` |
| **Ler segredo** | Copia o valor / imprime no stdout | GUI (**Copiar**) · `get` |
| **Listar** | Todas as chaves do cofre | GUI (lista) · `list` |
| **Agrupar Secrets** | Organiza chaves em seções recolhíveis no PC | GUI (**+ Novo grupo**, arrastar ou **Mover**) |
| **Buscar** | Filtra pelo nome da chave ou do grupo | GUI (campo de busca) |
| **Editar** | Altera o valor de um documento | GUI (**Editar**) |
| **Excluir** | Remove **definitivamente** (sem lixeira) | GUI (**Excluir**) · `del` |
| **Gerar senha** | Senha aleatória pelas suas preferências | GUI (**Gerar senha**) · `pass` |
| **Gerar GUID** | UUID novo | `guid` |
| **Lembrete** | Aviso em linguagem natural, na bandeja | GUI (**⏰**) · `remember` |
| **Missão do dia (Rail)** | Foco: checklist, check-ins, detector de distração | GUI (**🚂**) · `rail` |
| **Notificar** | Envia para Telegram/e-mail | `notify` |
| **TOTP (Ente Auth)** | Tela com os códigos; copia o de 6 dígitos; cadastra via QR, print ou arquivo | GUI (bandeja **Auth…**) · `auth` |
| **Bot do Telegram** | Controla o Rail pelo Telegram (opt-in) | Config. → Notificações |
| **Trancar / destrancar** | Encerra/reabre a sessão | badge da tela · `lock`/`unlock` |
| **Trocar tema** | Claro ou escuro, em runtime | GUI (**⚙**) |
| **Migrar** | Recifra documentos antigos no formato atual | automática · `migrar` |
| **Auto-update** | Atualiza pelo GitHub Releases | automática (no startup) |

Duas formas de usar pela linha de comando: o **`memo-cli`** (console scriptável,
com stdout e exit codes) e o **`Memo.exe <args>`** (a própria GUI, que copia para
a área de transferência e mostra um `Toast`). Ver [cli.md](cli.md).

---

## Cofre e criptografia

O cofre é **file-based**: cada segredo é um arquivo cifrado numa pasta escolhida
por você (sincronizável, ex.: OneDrive). Uma **senha-mestra** protege tudo.

- Chave de 256 bits derivada por **PBKDF2-SHA256** (200.000 iterações, salt
  aleatório por cofre).
- Cada documento é cifrado com **AES-256-GCM** (cifra autenticada: detecta
  adulteração), com nonce aleatório por arquivo.
- A senha nunca é gravada; a chave só vive em memória e no cache de sessão
  (DPAPI).

Detalhes e formatos: [security.md](security.md).

## Documentos

Um documento é um par `{ chave, valor }`; a chave é o nome do arquivo.

- **Guardar**: pela GUI (**+ Novo**) ou `set "github token" = ghp_...`. A chave
  é **sanitizada** (sem `/`, `\`, `..`). No formulário **Novo documento**,
  escolha um grupo para a chave ou mantenha **Sem grupo**.
- **Ler/copiar**: **Copiar** na GUI, ou `get "github token"` (copia; no
  `memo-cli`, imprime no stdout — ideal para scripts). O ícone ao lado do nome
  copia só o nome da chave.
- **Agrupar**: crie uma seção com **+ Novo grupo**. Solte uma chave dentro da
  seção de destino, inclusive sobre outra chave. Em **Mover**, dê duplo clique
  no destino para confirmar. Clique no cabeçalho para recolher ou expandir as chaves.
- **Buscar**: o campo no topo filtra pelo nome da chave ou do grupo e mantém
  o cabeçalho nos resultados. Enter copia a chave selecionada. ↓ vai para a lista.
- **Mostrar/ocultar**: o valor começa mascarado (`••••••`) e só aparece ao clicar
  em **Mostrar**.
- **Editar**: altera o valor (a chave fica travada — renomear não é suportado).
- **Excluir**: **definitivo e irreversível** — o arquivo é removido de vez (não há
  lixeira). A GUI confirma com um alerta destacado; a CLI é o comando `del`.

Comportamento da tela em [ui.md](ui.md); IO/persistência em
[architecture.md](architecture.md).

## Gerador de senha

Gera uma senha aleatória a partir das suas preferências (comprimento e tipos de
caractere: maiúsculas, minúsculas, números, símbolos).

- Preferências na janela **Gerar senha** (botão em novo/editar); salvas em
  `Configuracoes.Senha` e **reusadas na CLI**.
- `pass` copia/imprime uma senha nova. Com uma chave, também **salva** o
  documento: `pass "wifi casa"`.

## GUID

`guid` gera um UUID novo e copia (GUI) ou imprime (`memo-cli`). Útil para
identificadores rápidos.

## Lembretes

Avisos em **linguagem natural** (PT/EN) que **não são segredos** (não pedem a
senha-mestra). Disparam pela **bandeja** com popup + som.

```
memo remember pagar boleto 9h tomorrow      # amanhã 09:00
memo remember ligar joão in 15 minutes      # daqui a 15 min
memo remember beber agua every 30 minutes   # repete a cada 30 min
memo remember ver tarefa 477987 22h         # hoje 22:00 (ou amanhã, se já passou)
```

- **Recorrência**: `every N minutes|hours` / `a cada N minutos|horas`.
- **Relativo**: `in N …`, `daqui [a] N …`, `em N …`.
- **Hora do dia**: `HH:mm`, `HHh`, `HHhMM`, com `tomorrow`/`amanhã`/`hoje`.
- No popup dá para **Concluir** ou **Adiar** (soneca). Recorrentes reagendam o
  próximo disparo automaticamente.
- Guardados em `%LOCALAPPDATA%\Memo\lembretes.json`. Sem o app na bandeja, o
  lembrete só aparece quando o Memo abrir.

Regras do parser: [cli.md](cli.md) → `remember`. Agendador: [architecture.md](architecture.md) → Lembretes.

## Memo Rail (foco)

Assistente de foco TDAH-friendly (**opt-in**): você declara a **missão do dia** e o
Memo te puxa de volta com check-ins e um detector de distração (que bloqueia a
janela da distração no "modo foco"). Tarefas têm data, acumulam como **atrasadas**,
aceitam link (🔗) e formatação leve.

- Abrir: botão **🚂** / menu da bandeja / `memo rail`.
- CLI: `rail add|done|edit|move|clear|status`.
- **Reordenar**: `rail move <n> up|down`.

Detalhes (nível de distração, modo foco, privacidade): [rail.md](rail.md).

## Notificações e bot do Telegram

- **Saída** (`notify`): envia mensagens para **Telegram** e/ou **e-mail** (canais
  configurados em Configurações → Notificações, cifrados por DPAPI).
- **Entrada** (bot): com **"Ouvir comandos"** ligado, você controla o **Rail pelo
  Telegram** por **linguagem natural** (ex.: "priorizar 2", "nova missão: X
  amanhã", "remover 1"). Só o chat configurado é obedecido e **nenhum segredo
  trafega pelo Telegram** (mexe só no Rail). Ver [rail.md](rail.md) → Controle pelo
  Telegram.

## Sessão e bloqueio

Depois de destrancar, a chave fica em **cache de sessão** para não pedir a senha a
cada uso.

- Protegida por **DPAPI** (só o mesmo usuário Windows lê), **isolada por
  diretório** e **validada** contra o cofre atual.
- Prazo **absoluto** (conta a partir da senha digitada; não renova a cada uso) e
  **configurável** (15 min por padrão, de 1 min a 7 dias, em **⚙**).
- A tela principal mostra um **badge** com a contagem regressiva; ao zerar,
  **bloqueia** (overlay que esconde os segredos). **Clicar no badge tranca na
  hora** — bom para entregar o PC já trancado.
- `lock` / `unlock` fazem o mesmo pela linha de comando (compartilham a sessão em
  disco com a GUI).

Detalhes: [security.md](security.md) → Cache de sessão.

## Temas

Tema **claro** ou **escuro**, trocado em runtime (**⚙** → Preferências), com
pré-visualização ao vivo. A barra de título acompanha o tema. Ver [ui.md](ui.md).

## Linha de comando

Referência completa em [cli.md](cli.md). Resumo dos comandos do **`memo-cli`**:

| Comando | Efeito |
|---------|--------|
| `get <chave>` | Lê um segredo (stdout; `--copy` = área de transferência) |
| `set <chave> <valor>` | Cria/atualiza (`<chave>=<valor>`, `--value`, `--stdin`) |
| `list` | Lista as chaves |
| `del <chave>` | Exclui **definitivamente** |
| `remember <texto/quando>` | Cria um lembrete |
| `notify [canal] <msg>` | Telegram / e-mail |
| `rail …` | Missão do dia |
| `auth <issuer> [conta]` | TOTP do Ente Auth (clipboard com `--copy`). Sem argumentos na GUI abre a tela |
| `pass [chave]` | Gera uma senha (e salva, se der uma chave) |
| `guid` | Gera um GUID |
| `unlock` / `lock` | Destranca (pede senha) / tranca o cofre |
| `migrar` | Recifra documentos antigos |
| `config [--dir] [--ente]` | Pasta do cofre e caminho do `ente.exe` |
| `version` / `help` | Versão / ajuda |

- **Formatos de saída**: `--text` (padrão), `--json`, `--bytes`, `--copy`.
- **Senha (cofre trancado)**: `--password`, variável `MEMO_PASSWORD`, ou prompt
  mascarado num terminal interativo.
- **Pasta do cofre**: variável `MEMO_DIR` ou `config --dir`.
- **Exit codes**: `0` ok · `1` erro · `2` trancado · `3` não encontrado · `64` uso.

A GUI (`Memo.exe <args>`) aceita os mesmos comandos (copia + Toast), mas **não**
captura stdout — use o `memo-cli` para automação. `remember`, `notify`, `rail` e
`auth` não exigem o cofre destrancado.

## TOTP (Ente Auth)

`auth` gera o código de 6 dígitos a partir da **mesma conta Ente** usada no
app Ente Auth. A bandeja (**Auth…**) ou `memo auth` sem argumentos abre a tela:
busca, código atual e o próximo. Clique ou Enter copia; setas navegam;
Ctrl+F foca a busca e Ctrl+N abre uma chave nova. **Adicionar** lê QR (câmera),
cola um print ou abre um arquivo; a chave vai cifrada para o Ente.

O menu **⋯** em cada cartão abre uma segunda tela para **editar**, **renomear**
ou **remover** a chave. Renomear altera serviço/conta; editar também permite
substituir o segredo e os parâmetros TOTP. Remover exige a **senha-mestra do
cofre Memo**, mesmo com sessão aberta, e afeta também os dispositivos Ente
sincronizados. Cancelar ou informar senha errada mantém a chave.

Use **Novo grupo** para organizar os cartões da tela Auth e **⋯ → Mover para
grupo…** para escolher onde cada chave aparece. Os grupos ficam neste PC e não
alteram as chaves no Ente. Ao excluir um grupo, as chaves voltam para **Sem grupo**.

A GUI do Auth **não** tem API local; o Memo usa a
[Ente CLI](https://github.com/ente/ente/releases?q=tag%3Acli-v0) para exportar
e a API do Ente para cadastrar. Setup:
**Configurações → Ente → Instalar Ente CLI** (baixa, instala, PATH) e
**Conectar conta Auth**. Ver [cli.md](cli.md) e [skills/memo-auth](../skills/memo-auth/SKILL.md).

## Segurança

Além da criptografia do cofre:

- **Anti path-traversal**: chaves com `/`, `\` ou `..` são rejeitadas.
- **Histórico do Win+R**: `memo set ...` (segredo em texto puro) é apagado do
  RunMRU automaticamente.
- **Leitura resiliente**: um arquivo corrompido nunca derruba o app — é pulado.
- **Migração segura**: recifra só com a chave certa; o que não abre vai para
  `falhas/` (move, nunca apaga).

Modelo de ameaças completo: [security.md](security.md).

## Bandeja e instância única

Sem argumentos (ou com `--tray`), o Memo roda como app de **bandeja** em
**instância única** (uma 2ª execução só traz a janela existente à frente). O menu
tem *Abrir Memo*, *Lembretes…* e *Sair*. Fechar no **X** esconde na bandeja (segue
disparando lembretes). Ver [ui.md](ui.md) → Bandeja e lembretes.

A janela **abre focada**: vem ao primeiro plano e o cursor cai direto no campo
(senha ou busca), mesmo aberta a partir da bandeja.

## Atualização automática

No startup, o Memo consulta a release mais recente no GitHub. Havendo versão nova,
oferece baixar/instalar: valida o **SHA256**, troca o executável e reinicia. Falha
de rede é silenciosa; o updater não toca no cofre nem na sessão. Ver
[development.md](development.md) → Auto-update.

## Pasta do cofre

Sem caminho fixo no código. Resolvida por **`MEMO_DIR`** (env) → preferência salva
(`config --dir`). Na primeira execução, a GUI pergunta a pasta (dica: uma pasta
sincronizada como OneDrive deixa o cofre disponível em outros PCs).
