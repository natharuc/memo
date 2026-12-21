# Interface (WPF)

App WPF em `source/Memo`. Os **estilos** ficam em `Tema.xaml` e as **cores** em
`PaletaEscura.xaml` / `PaletaClara.xaml` (ambas mescladas em `App.xaml`, paleta no
índice 0). Os estilos referenciam as cores via **`DynamicResource`**, então
`Tema.Aplicar(...)` troca a paleta em runtime e todas as janelas abertas atualizam.
A barra de título acompanha o tema via `Nativo.AplicarBarraTitulo`
(`DwmSetWindowAttribute`).

Preferências (tema e duração da sessão) ficam em `Configuracoes` (Memo.Service),
gravadas em `%LOCALAPPDATA%\Memo\config.json`.

## Janelas

### `JanelaSenha` (`JanelaSenha.xaml[.cs]`)
Criar ou destrancar o cofre.
- Se o cofre **não existe** (`!Cofre.Inicializado`): modo **criar** — dois campos
  (senha + confirmar), mínimo de 4 caracteres, chama `Cofre.Inicializar`.
- Se **existe**: modo **destrancar** — um campo, valida com `Cofre.Destrancar`.
- API: `static bool JanelaSenha.Solicitar(Cofre)` → `true` se destrancou/criou.
- **Abre focada**: vem ao **primeiro plano** (`Nativo.TrazerParaFrente`) e foca o
  campo de senha — mesmo quando aberta a partir da bandeja, para o que você digitar
  não cair em outra janela.

### `JanelaPrincipal` (`JanelaPrincipal.xaml[.cs]`)
Tela principal.
- **Abre focada** (`AtivarEFocar`): ao abrir/reabrir (inclusive pela bandeja) a
  janela vem ao **primeiro plano** (`Nativo.TrazerParaFrente`) e foca a **busca**.
  Quando bloqueada (overlay), não força foco.
- **Busca** (topo): filtra pelo nome da chave ou do grupo, sem distinguir
  maiúsculas de minúsculas. Buscar pelo grupo mostra suas chaves sob o cabeçalho.
  Enter copia a chave selecionada ou a primeira da lista. ↓ foca a lista.
- **Lista de Secrets** (esquerda): use **+ Novo grupo** para criar uma seção.
  Arraste a chave para qualquer ponto dentro da seção de destino, inclusive
  sobre outra chave ou no cabeçalho. A seção fica contornada durante o arraste.
  Em **Mover**, dê duplo clique no destino para confirmar a movimentação.
  **Sem grupo** retira a chave do grupo. Clique no nome do grupo para recolher
  ou expandir suas chaves. Durante a busca, os resultados aparecem expandidos.
  O menu **⋯** do cabeçalho renomeia ou exclui o grupo. Excluir devolve as chaves
  a **Sem grupo**. Os vínculos organizam a exibição neste PC por pasta do cofre.
- **Painel de detalhes** (direita): mostra a chave e o valor. O valor começa
  **oculto** (`••••••`); botão **Mostrar/Ocultar** alterna.
- **Ações**: o ícone ao lado do título copia o nome da chave. **Copiar** copia o
  valor. O painel também tem **Mostrar/Ocultar**, **Editar** e **Excluir**
  (confirmação via `JanelaDialogo`, avisando que é **definitiva/irreversível** —
  não há lixeira), **+ Novo**.
- Duplo-clique ou Enter na lista = copiar; Delete = excluir.
- **Badge de sessão** (`botaoSessao`, topo): contagem regressiva até pedir a senha
  de novo (`Cofre.TempoRestante`), atualizada por um `DispatcherTimer` de 1s. Fica
  vermelho no último minuto. **Clicar TRANCA o cofre na hora** (`Sessao_Click` →
  `Bloquear()`) — útil para entregar o PC já trancado.
- **Bloqueio** (`Bloquear()`): para o timer, limpa a lista/detalhes/busca, chama
  `Cofre.Trancar()` e mostra o **overlay `overlayBloqueio`** (opaco, esconde os
  segredos). Acontece ao clicar no badge **ou** quando a contagem zera. O botão
  **Destrancar** do overlay (`Destrancar_Click`) pede a senha
  (`JanelaSenha.Solicitar`) e, se ok, recarrega e religa o timer.
- A barra de status (rodapé) mostra o último resultado; à direita, um rótulo
  discreto mostra a **versão** do app (`v<Major.Minor.Build>`, lida do assembly).

### `JanelaAuth` (`JanelaAuth.xaml[.cs]`)
Tela de códigos TOTP do Ente Auth, aberta pela bandeja (**Auth…**) ou por `memo auth`.
- Busca, cartões com código atual e próximo, e cadastro de novas chaves.
- **Novo grupo** cria uma seção na tela Auth. No menu **⋯** de um cartão, use
  **Mover para grupo…** e escolha o destino ou **Sem grupo**. Cada chave fica
  em um grupo por vez. IDs ausentes em caches antigos exigem **Atualizar**
  para sincronizar a identidade da chave antes de movê-la.
- O menu **⋯** do cabeçalho permite renomear e excluir o grupo. Excluir um grupo
  devolve seus cartões a **Sem grupo**. Grupos vazios aparecem quando a busca está
  limpa. A busca filtra os cartões dentro de seus grupos e as setas atravessam
  as seções. Os grupos são locais neste PC e servem só para organizar a exibição.
- Clique ou Enter copia; setas navegam; Ctrl+F foca a busca; Ctrl+N inclui chave.
- **Esc fecha a janela**, inclusive com o foco na busca ou nos cartões.
- Cada cartão tem um menu **⋯**: **Editar chave…**, **Renomear…** e **Remover…**,
  que abrem a `JanelaAuthEditar`, centralizada sobre o Auth. Abrir o menu não copia o código.
  O menu usa os estilos `MenuAcoes`, `ItemMenuAcao` e `SeparadorMenuAcoes`: painel e
  itens arredondados, sem faixa lateral de ícones, cores do tema claro/escuro e
  destaque suave por mouse ou teclado. **Remover** permanece em cor de perigo.
- **Renomear** muda serviço/nome e conta/e-mail, preservando o segredo e os parâmetros.
  **Editar** também permite substituir o segredo Base32 (campo mascarado, vazio mantém
  o atual), algoritmo, dígitos e período. Os dados são salvos cifrados no Ente.
- **Remover** mostra a chave e o aviso de que a exclusão afeta o Ente e os dispositivos
  sincronizados; exige digitar a **senha-mestra do cofre Memo em cada remoção**.
  Sessão já aberta não substitui essa validação; cancelar/senha errada não remove.
  Sem cofre configurado/inicializado, a exclusão fica bloqueada.
- A segunda tela consulta a identidade remota antes de habilitar a confirmação.
  Se a chave mudou em outro dispositivo, bloqueia a gravação e orienta atualizar.
  Durante o envio, os botões e o fechamento ficam bloqueados para não perder o resultado.
  Após sucesso, a lista é atualizada imediatamente, inclusive ao remover a última chave.

### `JanelaEditar` (`JanelaEditar.xaml[.cs]`)
Criar/editar um documento.
- **Novo documento** permite escolher um **Grupo** antes de salvar. O padrão é
  **Sem grupo**. O mesmo campo aparece ao abrir pelo botão **+ Novo** ou pelo
  comando `memo new`.
- Ao salvar com o nome de uma chave existente, a opção padrão preserva seu
  grupo. Use **Mover** para retirar a chave do grupo.
- Se o vínculo falhar depois de salvar o documento, o Memo informa que o grupo
  não foi aplicado. É possível escolher o destino pela ação **Mover**.
- Ao **editar**, a chave fica travada (renomear trocaria o arquivo; não suportado
  hoje). Ao **criar**, a chave é validada por `DocumentoRepository.SanitizarChave`.

### `JanelaConfiguracoes` (`JanelaConfiguracoes.xaml[.cs]`)
Preferências do usuário, aberta pelo botão **⚙** na `JanelaPrincipal`. Organizada
em **abas** (`TabControl`, estilizado em `Tema.xaml`):
- **Preferências**: **Tema** (Escuro/Claro, com pré-visualização ao vivo revertida
  se cancelar) e **Tempo para guardar a senha** (presets 15 min … 1 dia →
  `Configuracoes.DuracaoSessaoMinutos`, usado pelo `Cofre` na expiração).
- **Atalhos**: texto didático explicando cada comando de CLI (`get`, `set`, `new`,
  `pass`, `guid`, `lock`, `unlock`, `auth`, `migrar`). É só conteúdo estático — para mudar
  a explicação, edite o XAML; a referência completa fica em [cli.md](cli.md).
- **Notificações**: configura os canais **Telegram** (bot token + chat id) e
  **e-mail/SMTP** (servidor, porta, SSL, usuário, senha, de, para), cada um com um
  botão **Testar** (envia fora da thread de UI via `Task.Run`). Persistido cifrado
  por DPAPI pelo `NotificacaoService` (não vai para `Configuracoes`). Reusado pelo
  comando `memo notify`. O Telegram tem ainda **"Ouvir comandos (bot do Rail)"**:
  liga o `TelegramBotListener` para controlar a Missão do dia pelo Telegram (só o
  chat configurado; não dá acesso a documentos) — ver [rail.md](rail.md).
- **Ente**: instala a **Ente CLI** oficial (GitHub `cli-v*`, zip Windows), grava em
  `%LOCALAPPDATA%\Memo\ente\ente.exe`, aponta `Configuracoes.EnteCliCaminho` e
  coloca a pasta no **PATH do usuário**. **Conectar conta Auth** abre um `cmd` com
  `ente account add` (app = `auth`). Status: instalada / falta conta / pronta.
  Usado por `memo auth`.
- **Memo Rail**: a aba usa o componente reutilizável **`PainelRail`**
  (`Rail/PainelRail.xaml[.cs]`) — habilitar, intervalo de check-in, **nível de
  distração** (Baixo…Muito alto e **TDAH**, com descrição do efeito), **horário**
  (máscara HH:mm via `MascaraHora`), **dias da semana** (toggles Seg…Dom, ao menos
  um ativo), lista de distrações e o bloco **"Não perturbe"** (pausar em tela
  cheia/apresentação, apps que pausam, ocultar avisos de capturas — ver
  [rail.md](rail.md)). `PainelRail` se carrega sozinho de
  `Configuracoes.Rail`; o host chama `painelRail.AplicarEm(cfg.Rail)` ao salvar. O
  **mesmo componente** também é aberto direto da janela da missão (ver
  `JanelaConfigRail` abaixo). Ver [rail.md](rail.md).
- `static bool JanelaConfiguracoes.Mostrar(owner)` → `true` se o usuário salvou
  (a `JanelaPrincipal` usa isso para re-ancorar a sessão com a nova duração).

### `JanelaMissao` (`Rail/JanelaMissao.xaml[.cs]`)
Missão do Memo Rail. Aberta pelo botão **🚂** na barra da `JanelaPrincipal`,
pelo menu da bandeja (*Missão do dia…*), pelo comando `memo rail` ou
automaticamente de manhã (se habilitado). Organizada em **seções**:
**ATRASADAS** (vermelho, borda de perigo), **HOJE** e **PRÓXIMAS** — numeração
contínua igual à da CLI. Cada tarefa é um **card** (`CriarCard`): check de
concluído, título com **formatação leve** (`FormatadorTexto`), linha de detalhes
(nº, data quando atrasada/futura, host do link, hora de conclusão) e botões —
**🔗 Abrir**, **✏ Editar** (também por duplo-clique) e **✕** remover. O painel
**Nova tarefa** tem campo multiline (Enter adiciona, Shift+Enter quebra linha),
**DatePicker** "para o dia" (padrão hoje, atalhos Hoje/Amanhã) e o botão
**+ Adicionar** embaixo. Botão **Testar** mostra uma prévia do cerebrinho; botão
**⚙** abre a `JanelaConfigRail` (configurar o Rail sem sair da janela da missão).
"Recomeçar o dia" apaga só as de hoje (atrasadas ficam).
Persiste via `RailService` a cada mudança. Não exige o cofre.

### `JanelaConfigRail` (`Rail/JanelaConfigRail.xaml[.cs]`)
Configurações do Memo Rail numa janela própria, aberta pelo **⚙** da
`JanelaMissao`. Hospeda o mesmo componente **`PainelRail`** da aba de Configurações;
ao salvar, aplica em `Configuracoes.Rail` e persiste.
`static bool JanelaConfigRail.Mostrar(owner)` → `true` se salvou.

### `JanelaEditarTarefa` (`Rail/JanelaEditarTarefa.xaml[.cs]`)
Edição de uma tarefa: **texto** multiline (Enter quebra linha; `**negrito**`,
`*itálico*`), **link** (ação 🔗) e **data** (dd/MM etc. + botões Hoje/Amanhã,
validada por `RailService.ParseData`).
`static bool Editar(owner, ItemMissao)` → true se salvou (item já atualizado).

### `JanelaCerebrinho` (`Rail/JanelaCerebrinho.xaml[.cs]`)
O widget 🧠 do Rail, em **dois estágios**: primeiro uma **bolha redonda** com o
cerebrinho roxo **pulsando, centrada na posição do mouse** (`PosicionarNoMouse`,
com conversão de DPI e limite à área útil); clicar expande para o **cartão** com
a pergunta e os botões. `Topmost`, **`ShowActivated=False`** (não rouba o foco do
teclado). **Nunca fecha sozinho**: se ignorado por `RealocarMinutos`, `Realocar()`
faz um fade e o reposiciona no mouse atual (para de mover ao expandir). Dois modos
(fábricas estáticas): `CheckIn(tarefa, link, realocarApos)` — **✔ Concluí / Ainda
nela / +15 min / 🔗 Abrir** — e `Desvio(distracao, tarefa, link, realocarApos)` —
**Voltar pro trilho / Preciso focar / Estou trabalhando** (Preciso focar abre uma
faixa de durações que ligam o modo foco). Quem decide quando abrir é o
`RailCoordenador` (ver [rail.md](rail.md)).

### `JanelaBloqueio` (`Rail/JanelaBloqueio.xaml[.cs]`)
Backdrop de tela cheia do **modo foco**: `WindowStyle=None`, `AllowsTransparency`,
`Topmost`, `ShowActivated=False`. Cobre a janela de distração (quase opaco, para
não deixar ver) com a tarefa atual, contagem regressiva e um "encerrar modo foco".
Mostrado/escondido e reposicionado por monitor pelo `BloqueioFoco` a cada tick.

### `JanelaGerarSenha` (`JanelaGerarSenha.xaml[.cs]`)
Gerador de senha: comprimento e tipos de caractere (maiúsculas, minúsculas,
números, símbolos). As preferências são salvas em `Configuracoes.Senha` e
**reusadas pelo comando `pass`** (GUI e `memo-cli`). Aberta pelo botão **Gerar
senha** nas janelas de novo/editar documento.

### `JanelaLembrete` (`JanelaLembrete.xaml[.cs]`)
Popup de um lembrete que **venceu**: mostra o texto e oferece **Concluir** ou
**Adiar** (soneca, N min). Disparado pelo agendador da bandeja (ver
[Bandeja e lembretes](#bandeja-e-lembretes)).

### `JanelaLembretes` (`JanelaLembretes.xaml[.cs]`)
Lista dos lembretes ativos, aberta pelo menu da bandeja ("Lembretes…") ou pelo
botão na `JanelaPrincipal`. Permite ver/remover lembretes.

### `JanelaAtualizacao` (`JanelaAtualizacao.xaml[.cs]`)
Aparece quando o auto-update encontra uma versão mais nova: mostra a versão e
oferece baixar/instalar (ver [development.md](development.md) → Auto-update).

### `JanelaDialogo` (`JanelaDialogo.xaml[.cs]`)
Diálogo temizado que substitui o `MessageBox` do Windows.
`static bool JanelaDialogo.Confirmar(owner, titulo, msg, perigo, aviso)` (Sim/Não;
`aviso` opcional mostra um **rótulo de alerta destacado** em cor de perigo, com
ícone ⚠ — usado na exclusão para deixar claro que é **irreversível**) e
`static void JanelaDialogo.Informar(owner, titulo, msg)` (só OK).

### `Toast` (`Toast.xaml[.cs]`)
Aviso flutuante no canto inferior direito, com fade-in/out e auto-fechamento
(~2,2 s). Usado no **modo CLI** da GUI para mostrar o resultado. `static void
Toast.Mostrar(mensagem, sucesso)`.

## Bandeja e lembretes

Sem argumentos (ou com `--tray`), o `Memo.exe` roda como app de **bandeja**
(ícone na área de notificação), em **instância única** (`InstanciaUnica`): uma 2ª
execução só pede para a janela existente aparecer e sai.

- **Menu da bandeja**: *Abrir Memo*, *Lembretes…*, *Sair*. Duplo-clique abre a
  janela. Fechar a `JanelaPrincipal` no **X** apenas esconde na bandeja (o app
  segue rodando para disparar lembretes); para encerrar de vez, use *Sair*.
- **Agendador**: um `DispatcherTimer` (~20 s) verifica os lembretes **devidos** e
  abre uma `JanelaLembrete` (+ balão na bandeja e som via `Som.cs`). Detalhes do
  modelo em [architecture.md](architecture.md) → Lembretes.

## Padrões de UI

- **Sem MVVM**: code-behind direto. A `JanelaPrincipal` mantém a lista completa
  e apresenta os resultados da busca em uma `ListCollectionView` por grupo.
- **Diálogos temizados** (`JanelaDialogo.Confirmar`/`Informar`) no lugar do
  `MessageBox` do Windows; janelas próprias para senha e edição.
- **Segredos ocultos por padrão** na tela; só aparecem ao clicar em Mostrar.
- **Abrir focado**: janelas que esperam digitação (senha, busca) vêm ao primeiro
  plano via `Nativo.TrazerParaFrente` (contorna o bloqueio de "roubo de foco" do
  Windows) e focam o campo depois de renderizar (`Dispatcher` em prioridade
  `Input`).
- Estilos reutilizáveis em `Tema.xaml`: `BotaoPrimario`, `BotaoPerigo`,
  `ItemDocumento`, além de estilos default para `TextBox`/`PasswordBox`/`Button`.

## Como adicionar uma tela

1. Crie `MinhaJanela.xaml` + `.cs` em `source/Memo` (o SDK inclui `.xaml`
   automaticamente com `UseWPF`).
2. Use `Background="{DynamicResource CorFundo}"` e os estilos do `Tema.xaml`
   (sempre **`DynamicResource`** para cores, senão a tela não troca de tema).
3. Chame `Nativo.AplicarBarraTitulo(this)` no construtor.
