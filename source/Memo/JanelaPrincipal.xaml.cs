using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Memo.Service.Classes;
using Memo.Service.Grupos;
using Memo.Services;

namespace Memo
{
    public partial class JanelaPrincipal : Window
    {
        private const string Mascara = "••••••••••••";

        private readonly MemoService _service;
        private readonly string _tituloJanela;
        private readonly DispatcherTimer _timerSessao;
        private List<Documento> _todos = new List<Documento>();
        private bool _valorVisivel;

        public JanelaPrincipal(MemoService service, bool previsualizacao = false)
        {
            InitializeComponent();
            Nativo.AplicarBarraTitulo(this);

            _service = service;
            _tituloJanela = previsualizacao ? "Memo — Prévia local" : "Memo";
            var pasta = service.DiretorioDocumentos;
            _arquivoGrupos = ArquivoGrupos.ParaCofre(pasta,
                previsualizacao ? Path.Combine(pasta, "visualizacao") : null);
            if (previsualizacao)
            {
                botaoRail.Visibility = Visibility.Collapsed;
                botaoLembretes.Visibility = Visibility.Collapsed;
                botaoConfig.Visibility = Visibility.Collapsed;
            }

            textoVersao.Text = "v" + VersaoApp();
            CarregarGrupos();
            Recarregar();

            _timerSessao = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timerSessao.Tick += (_, __) => TickSessao();
            _timerSessao.Start();
            AtualizarBadge();

            Loaded += (_, __) => FocarBusca();
        }

        /// <summary>
        /// Mostra a janela, traz ao primeiro plano (prioridade do Windows) e foca o
        /// campo de busca. Chamada ao abrir/reabrir pela bandeja ou ao destrancar.
        /// </summary>
        public void AtivarEFocar()
        {
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;

            Nativo.TrazerParaFrente(this);
            FocarBusca();
        }

        /// <summary>
        /// Foca o campo de busca de forma confiável (depois da janela renderizada).
        /// Quando o cofre está bloqueado (overlay), não há o que focar.
        /// </summary>
        private void FocarBusca()
        {
            if (overlayBloqueio.Visibility == Visibility.Visible) return;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                campoBusca.Focus();
                Keyboard.Focus(campoBusca);
            }), DispatcherPriority.Input);
        }

        private void Recarregar(string selecionarKey = null)
        {
            _todos = _service.GetDocumentos();
            Filtrar(selecionarKey);
        }

        private void Filtrar(string selecionarKey = null)
        {
            var termo = campoBusca.Text.Trim();
            var buscando = termo.Length > 0;
            var resultado = buscando
                ? _todos.Where(doc => doc.Key?.Contains(termo, StringComparison.OrdinalIgnoreCase) == true).ToList()
                : _todos;

            listaDocumentos.ItemsSource = AgruparDocumentos(resultado, buscando);
            if (selecionarKey != null)
                listaDocumentos.SelectedItem = resultado.FirstOrDefault(doc =>
                    string.Equals(doc.Key, selecionarKey, StringComparison.OrdinalIgnoreCase));

            Title = $"{_tituloJanela} — {_todos.Count}";
        }

        private Documento Selecionado => listaDocumentos.SelectedItem as Documento;

        private void AtualizarDetalhes()
        {
            var doc = Selecionado;

            if (doc == null)
            {
                painelDetalhes.Visibility = Visibility.Collapsed;
                return;
            }

            painelDetalhes.Visibility = Visibility.Visible;
            textoChave.Text = doc.Key;

            // Mantém a escolha de mostrar/ocultar ao navegar entre documentos.
            campoValor.Text = _valorVisivel ? doc.Value : Mascara;
            botaoMostrar.Content = _valorVisivel ? "Ocultar" : "Mostrar";
        }

        // ---------------- eventos ----------------

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) Close();
        }

        private void Busca_TextChanged(object sender, TextChangedEventArgs e) => Filtrar();

        private void Busca_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (listaDocumentos.Items.Count == 0) return;

            if (e.Key == Key.Enter)
            {
                if (listaDocumentos.SelectedIndex < 0) listaDocumentos.SelectedIndex = 0;
                Copiar();
                e.Handled = true;
            }
            else if (e.Key == Key.Down)
            {
                // Move o foco do teclado para a lista, selecionando o item atual (ou o primeiro).
                var indice = listaDocumentos.SelectedIndex < 0 ? 0 : listaDocumentos.SelectedIndex;
                listaDocumentos.SelectedIndex = indice;
                FocarItem();
                e.Handled = true;
            }
        }

        /// <summary>Dá foco de teclado ao contêiner do item, para as setas navegarem na lista.</summary>
        private void FocarItem()
        {
            listaDocumentos.ScrollIntoView(listaDocumentos.SelectedItem);
            listaDocumentos.UpdateLayout();

            if (listaDocumentos.ItemContainerGenerator.ContainerFromItem(listaDocumentos.SelectedItem) is ListBoxItem item)
                item.Focus();
            else
                listaDocumentos.Focus();
        }

        private void Lista_SelectionChanged(object sender, SelectionChangedEventArgs e) => AtualizarDetalhes();

        private void Lista_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DocumentoDaLinha(e.OriginalSource) is not Documento doc) return;

            CopiarValor(doc);
            e.Handled = true;
        }

        private Documento DocumentoDaLinha(object origemEvento)
        {
            if (origemEvento is not Visual origem) return null;
            for (DependencyObject elemento = origem; elemento != null && elemento != listaDocumentos;
                 elemento = VisualTreeHelper.GetParent(elemento))
            {
                if (elemento is Button) return null;
                if (elemento is ListBoxItem item) return item.Content as Documento;
            }

            return null;
        }

        private void Lista_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.OriginalSource is Button) return;

            if (e.Key == Key.Enter) Copiar();
            else if (e.Key == Key.Delete) Excluir();
            else if (e.Key == Key.Up && listaDocumentos.SelectedIndex <= 0)
            {
                // Voltar da primeira posição devolve o foco para a busca.
                campoBusca.Focus();
                e.Handled = true;
            }
        }

        private void Copiar_Click(object sender, RoutedEventArgs e) => Copiar();

        private void CopiarNomeChave_Click(object sender, RoutedEventArgs e)
        {
            if (Selecionado is not Documento doc) return;

            Clipboard.SetText(doc.Key);
            Status("Nome da chave copiado para a área de transferência");
        }

        private void Mostrar_Click(object sender, RoutedEventArgs e)
        {
            var doc = Selecionado;
            if (doc == null) return;

            _valorVisivel = !_valorVisivel;
            campoValor.Text = _valorVisivel ? doc.Value : Mascara;
            botaoMostrar.Content = _valorVisivel ? "Ocultar" : "Mostrar";
        }

        private void Editar_Click(object sender, RoutedEventArgs e)
        {
            var doc = Selecionado;
            if (doc == null) return;

            var editado = JanelaEditar.Editar(this, doc);
            if (editado == null) return;

            _service.Salvar(editado);
            Recarregar(editado.Key);
            Status($"\"{editado.Key}\" salvo");
        }

        private void Config_Click(object sender, RoutedEventArgs e)
        {
            if (JanelaConfiguracoes.Mostrar(this))
            {
                _service.Cofre.RenovarSessao(); // aplica a nova duração ao prazo atual
                AtualizarBadge();
            }
        }

        private void Lembretes_Click(object sender, RoutedEventArgs e)
        {
            new JanelaLembretes(new Memo.Service.Lembretes.LembreteService()) { Owner = this }.ShowDialog();
        }

        private void Rail_Click(object sender, RoutedEventArgs e) => Rail.JanelaMissao.Mostrar(this);

        private void Novo_Click(object sender, RoutedEventArgs e)
        {
            var novo = JanelaEditar.Criar(this);
            if (novo == null) return;

            _service.Salvar(novo);
            Recarregar(novo.Key);
            Status($"\"{novo.Key}\" criado");
        }

        private void Excluir_Click(object sender, RoutedEventArgs e) => Excluir();

        private void Copiar()
        {
            if (Selecionado is Documento doc) CopiarValor(doc);
        }

        private void CopiarValor(Documento doc)
        {
            _service.CopiarValor(doc);
            Status($"\"{doc.Key}\" copiado para a área de transferência");
        }

        private void Excluir()
        {
            var doc = Selecionado;
            if (doc == null) return;

            if (!JanelaDialogo.Confirmar(this, "Confirmar exclusão",
                    $"Excluir \"{doc.Key}\"?", perigo: true,
                    aviso: "Atenção: esta ação é irreversível."))
                return;

            _service.Deletar(doc);
            Recarregar();
            Status($"\"{doc.Key}\" excluído");
        }

        private void Status(string mensagem) => textoStatus.Text = mensagem;

        /// <summary>Versão do app (Major.Minor.Build) lida do assembly em execução.</summary>
        private static string VersaoApp()
        {
            var v = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version;
            return v == null ? "" : $"{v.Major}.{v.Minor}.{v.Build}";
        }

        // ---------------- sessão / badge ----------------

        private void TickSessao()
        {
            // A sessão vem do DISCO (estado compartilhado com o memo-cli). Se o CLI
            // trancou (apagou a sessão) ou o prazo venceu, a tela tranca também.
            var expira = _service.Cofre.ExpiraEmDiscoUtc();
            if (expira == null || expira.Value <= DateTime.UtcNow)
            {
                Bloquear();
                return;
            }
            AtualizarBadge();
        }

        private void AtualizarBadge()
        {
            var expira = _service.Cofre.ExpiraEmDiscoUtc();
            if (expira == null)
            {
                botaoSessao.Content = "🔒 bloqueado";
                return;
            }

            var ts = expira.Value - DateTime.UtcNow;
            if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;

            string texto;
            if (ts.TotalDays >= 1) texto = $"{(int)ts.TotalDays}d {ts.Hours:00}h";
            else if (ts.TotalHours >= 1) texto = $"{(int)ts.TotalHours}h {ts.Minutes:00}m";
            else texto = $"{ts.Minutes:00}:{ts.Seconds:00}";

            botaoSessao.Content = "🔒 " + texto;
            botaoSessao.Foreground = ts.TotalSeconds <= 60
                ? (Brush)FindResource("CorPerigo")
                : (Brush)FindResource("CorTextoFraco");
        }

        /// <summary>Clique no badge: tranca o cofre agora (ex.: antes de emprestar o PC).</summary>
        private void Sessao_Click(object sender, RoutedEventArgs e) => Bloquear();

        /// <summary>
        /// Tranca: limpa os segredos da tela, esquece a chave e mostra o overlay de
        /// bloqueio. Usado tanto pelo clique no badge quanto pela expiração da sessão.
        /// </summary>
        private void Bloquear()
        {
            _timerSessao.Stop();

            _valorVisivel = false;
            _todos = new List<Documento>();
            _grupos = null;
            botaoNovoGrupo.IsEnabled = false;
            painelDetalhes.Visibility = Visibility.Collapsed;
            campoBusca.Clear();
            Filtrar();

            _service.Cofre.Trancar();

            botaoSessao.Content = "🔒 Trancado";
            overlayBloqueio.Visibility = Visibility.Visible;
        }

        /// <summary>Botão "Destrancar" do overlay: pede a senha e recarrega.</summary>
        private void Destrancar_Click(object sender, RoutedEventArgs e)
        {
            if (!JanelaSenha.Solicitar(_service.Cofre))
                return; // continua trancado se cancelar

            overlayBloqueio.Visibility = Visibility.Collapsed;
            CarregarGrupos();
            Recarregar();
            _timerSessao.Start();
            AtualizarBadge();
            FocarBusca();
        }
    }
}
