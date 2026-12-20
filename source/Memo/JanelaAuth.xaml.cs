using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Memo.Service.Auth;

namespace Memo
{
    public partial class JanelaAuth : Window
    {
        private static JanelaAuth _aberta;

        private readonly EnteAuthService _svc = new EnteAuthService();
        private readonly GerenciadorAuthService _gerenciador = new GerenciadorAuthService();
        private readonly List<CartaoAuthVm> _todos = new List<CartaoAuthVm>();
        private CartaoAuthVm[] _visiveis = Array.Empty<CartaoAuthVm>();
        private readonly DispatcherTimer _timer;
        private int _indice = -1;
        private bool _ocupado;
        private bool _fechada;

        public JanelaAuth()
        {
            InitializeComponent();
            Nativo.AplicarBarraTitulo(this);
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (_, __) =>
            {
                foreach (var c in _todos) c.Atualizar();
            };
            Loaded += (_, __) =>
            {
                CarregarGrupos();
                Carregar(false);
                FocarBusca();
            };
            Closed += (_, __) =>
            {
                _fechada = true;
                _timer.Stop();
                if (_aberta == this) _aberta = null;
            };
        }

        public static void Mostrar()
        {
            if (_aberta != null)
            {
                if (_aberta.WindowState == WindowState.Minimized)
                    _aberta.WindowState = WindowState.Normal;
                _aberta.Activate();
                _aberta.FocarBusca();
                return;
            }
            _aberta = new JanelaAuth();
            _aberta.Show();
            _aberta.Activate();
        }

        private void Atualizar_Click(object sender, RoutedEventArgs e) => Carregar(true);

        private void Adicionar_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new JanelaAuthAdicionar { Owner = this };
            if (dlg.ShowDialog() == true)
                Carregar(false);
        }

        private void Busca_Changed(object sender, TextChangedEventArgs e) => AplicarFiltro();

        private void Cartao_Click(object sender, RoutedEventArgs e)
        {
            var vm = (sender as Button)?.Tag as CartaoAuthVm;
            if (vm == null) return;
            var i = Array.IndexOf(_visiveis, vm);
            if (i >= 0) Selecionar(i, false);
            Copiar(vm);
        }

        private void MenuChave_Click(object sender, RoutedEventArgs e)
        {
            if (_ocupado || !(sender is Button botao) || !(botao.Tag is CartaoAuthVm vm)) return;
            var menu = CriarMenuAcoes(botao);
            AdicionarAcao(menu, "Editar chave…", () => AbrirEdicao(vm, AcaoChaveAuth.Editar));
            AdicionarAcao(menu, "Renomear…", () => AbrirEdicao(vm, AcaoChaveAuth.Renomear));
            AdicionarAcao(menu, "Mover para grupo…", () => MoverChave(vm), habilitada: _grupos != null);
            SepararAcoes(menu);
            AdicionarAcao(menu, "Remover…", () => AbrirEdicao(vm, AcaoChaveAuth.Remover), perigo: true);
            menu.IsOpen = true;
            e.Handled = true;
        }

        private void AbrirEdicao(CartaoAuthVm vm, AcaoChaveAuth acao)
        {
            var janela = new JanelaAuthEditar(vm.Entrada, acao, _gerenciador) { Owner = this };
            if (janela.ShowDialog() != true) return;
            AplicarEntradas(janela.Resultado.Entradas);
            textoStatus.Text = janela.Resultado.Mensagem;
        }

        private void Janela_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.FocusedElement is MenuItem) return;
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
                return;
            }

            var mods = Keyboard.Modifiers;
            if (e.Key == Key.F && mods == ModifierKeys.Control)
            {
                FocarBusca();
                e.Handled = true;
                return;
            }
            if (e.Key == Key.N && mods == ModifierKeys.Control)
            {
                Adicionar_Click(this, new RoutedEventArgs());
                e.Handled = true;
                return;
            }
            if (e.Key == Key.Enter)
            {
                if (Keyboard.FocusedElement is Button botao && botao.Style != (Style)FindResource("CartaoAuth"))
                    return;
                CopiarSelecionado();
                e.Handled = true;
                return;
            }

            if ((mods & (ModifierKeys.Control | ModifierKeys.Alt)) != 0) return;
            if (e.Key != Key.Left && e.Key != Key.Right && e.Key != Key.Up && e.Key != Key.Down)
                return;
            if (Keyboard.FocusedElement is TextBox caixa && (e.Key == Key.Left || e.Key == Key.Right))
            {
                var noInicio = caixa.SelectionLength == 0 && caixa.CaretIndex == 0;
                var noFim = caixa.SelectionLength == 0 && caixa.CaretIndex >= (caixa.Text ?? string.Empty).Length;
                if (e.Key == Key.Left && !noInicio) return;
                if (e.Key == Key.Right && !noFim) return;
            }

            Navegar(e.Key);
            e.Handled = true;
        }

        private void FocarBusca()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                campoBusca.Focus();
                campoBusca.SelectAll();
            }), DispatcherPriority.Input);
        }

        private void Navegar(Key tecla)
        {
            var n = _visiveis.Length;
            if (n == 0) return;
            if (_indice < 0)
            {
                Selecionar(tecla == Key.Up || tecla == Key.Left ? n - 1 : 0, true);
                return;
            }

            var i = _indice;
            if (tecla == Key.Left) i--;
            else if (tecla == Key.Right) i++;
            else i = IndiceNaLinhaVizinha(tecla == Key.Up);
            if (i < 0) i = 0;
            if (i >= n) i = n - 1;
            Selecionar(i, true);
        }

        private int Colunas()
        {
            const double larguraCartaoComMargens = 352;
            var largura = listaSecoes.ActualWidth;
            if (largura < 1) largura = Math.Max(1, ActualWidth - 56);
            return Math.Max(1, (int)Math.Floor((largura + 0.5) / larguraCartaoComMargens));
        }

        private int IndiceNaLinhaVizinha(bool subir)
        {
            var colunas = Colunas();
            var inicioSecao = 0;
            for (var i = 0; i < _secoes.Length; i++)
            {
                var tamanho = _secoes[i].Cartoes.Length;
                if (_indice < inicioSecao + tamanho)
                {
                    var posicao = _indice - inicioSecao;
                    var coluna = posicao % colunas;
                    if (subir && posicao >= colunas) return _indice - colunas;
                    var inicioProximaLinha = posicao - coluna + colunas;
                    if (!subir && inicioProximaLinha < tamanho)
                        return inicioSecao + Math.Min(posicao + colunas, tamanho - 1);

                    var vizinha = SecaoVizinhaComCartoes(i, subir);
                    if (vizinha == null) return _indice;
                    if (!subir) return inicioSecao + tamanho + Math.Min(coluna, vizinha.Cartoes.Length - 1);

                    var ultimo = vizinha.Cartoes.Length - 1;
                    var ultimaLinha = ultimo - ultimo % colunas;
                    return inicioSecao - vizinha.Cartoes.Length + Math.Min(ultimaLinha + coluna, ultimo);
                }
                inicioSecao += tamanho;
            }
            return _indice;
        }

        private SecaoAuth SecaoVizinhaComCartoes(int indice, bool anterior)
        {
            var passo = anterior ? -1 : 1;
            for (var i = indice + passo; i >= 0 && i < _secoes.Length; i += passo)
                if (_secoes[i].Cartoes.Length > 0) return _secoes[i];
            return null;
        }

        private void Selecionar(int indice, bool rolar)
        {
            if (_visiveis.Length == 0 || indice < 0)
            {
                _indice = -1;
                foreach (var c in _todos) c.Selecionado = false;
                return;
            }
            if (indice >= _visiveis.Length) indice = _visiveis.Length - 1;
            _indice = indice;
            var escolhido = _visiveis[indice];
            foreach (var c in _todos) c.Selecionado = ReferenceEquals(c, escolhido);
            if (!rolar) return;
            Dispatcher.BeginInvoke(new Action(() => MostrarCartao(escolhido)), DispatcherPriority.Loaded);
        }

        private void MostrarCartao(CartaoAuthVm escolhido)
        {
            var secao = _secoes.FirstOrDefault(s => Array.IndexOf(s.Cartoes, escolhido) >= 0);
            if (secao == null || listaSecoes.ItemContainerGenerator.ContainerFromItem(secao) is not ContentPresenter painel)
                return;

            painel.ApplyTemplate();
            var controle = painel.ContentTemplate?.FindName("cartoesDaSecao", painel) as ItemsControl;
            var cartao = controle?.ItemContainerGenerator.ContainerFromItem(escolhido) as FrameworkElement;
            cartao?.BringIntoView();
        }

        private void CopiarSelecionado()
        {
            if (_visiveis.Length == 0) return;
            var i = _indice < 0 ? 0 : _indice;
            Selecionar(i, true);
            Copiar(_visiveis[i]);
        }

        private void Copiar(CartaoAuthVm vm)
        {
            if (vm == null || string.IsNullOrEmpty(vm.CodigoCru)) return;
            try
            {
                Clipboard.SetText(vm.CodigoCru);
                textoStatus.Text = "Copiado · " + vm.Rotulo;
            }
            catch (Exception ex)
            {
                textoStatus.Text = ex.Message;
            }
        }

        private void Carregar(bool forcar)
        {
            if (_ocupado) return;
            _ocupado = true;
            textoStatus.Text = forcar ? "Sincronizando com o Ente…" : "Carregando…";
            var svc = _svc;
            System.Threading.Tasks.Task.Run(() =>
            {
                if (!forcar)
                {
                    var cache = CacheAuth.Carregar();
                    if (!cache.Vazio && !cache.Vencido)
                        return ResultadoAuth.Ok(null, cache.Entradas);
                }
                return svc.Sincronizar();
            })
                .ContinueWith(t =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (_fechada) return;
                        _ocupado = false;
                        if (t.IsFaulted)
                        {
                            textoStatus.Text = t.Exception?.GetBaseException().Message ?? "Falha ao carregar.";
                            return;
                        }
                        var r = t.Result;
                        if (!r.Sucesso)
                        {
                            _todos.Clear();
                            AplicarFiltro();
                            textoStatus.Text = r.Mensagem;
                            return;
                        }
                        AplicarEntradas(r.Entradas);
                        textoStatus.Text = _todos.Count == 1
                            ? "1 chave"
                            : _todos.Count + " chaves";
                    });
                });
        }

        private void AplicarEntradas(List<EntradaAuth> entradas)
        {
            _todos.Clear();
            foreach (var entrada in entradas ?? new List<EntradaAuth>())
                _todos.Add(new CartaoAuthVm(entrada));
            AplicarFiltro();
            _timer.Start();
        }

        private void AplicarFiltro()
        {
            var anterior = _indice >= 0 && _indice < _visiveis.Length ? _visiveis[_indice] : null;
            var termos = campoBusca.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            _secoes = MontarSecoes(termos);
            _visiveis = _secoes.SelectMany(secao => secao.Cartoes).ToArray();
            listaSecoes.ItemsSource = _secoes;
            var novo = -1;
            if (anterior != null)
            {
                var i = Array.IndexOf(_visiveis, anterior);
                novo = i >= 0 ? i : (_visiveis.Length > 0 ? 0 : -1);
            }
            Selecionar(novo, false);
        }
    }

    public sealed class CartaoAuthVm : INotifyPropertyChanged
    {
        private readonly EntradaAuth _entrada;
        private string _codigo;
        private string _proximo;
        private string _segundos;

        public CartaoAuthVm(EntradaAuth entrada)
        {
            _entrada = entrada;
            Atualizar();
        }

        public string Issuer => string.IsNullOrWhiteSpace(_entrada.Issuer) ? _entrada.Rotulo : _entrada.Issuer;
        public string Conta => _entrada.Account ?? string.Empty;
        public string Rotulo => _entrada.Rotulo;
        public string IdEntidade => _entrada.IdEntidade;
        public EntradaAuth Entrada => EdicaoAuth.Copiar(_entrada);
        public string Codigo => _codigo;
        public string CodigoCru { get; private set; }
        public string Proximo => _proximo;
        public string Segundos => _segundos;

        private bool _selecionado;
        public bool Selecionado
        {
            get => _selecionado;
            set
            {
                if (_selecionado == value) return;
                _selecionado = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selecionado)));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public void Atualizar()
        {
            if (!GeradorTotp.Tentar(_entrada, out var codigo, out var seg))
            {
                CodigoCru = null;
                Definir("—", "—", "");
                return;
            }
            CodigoCru = codigo;
            GeradorTotp.Proximo(_entrada, out var prox);
            Definir(Agrupar(codigo), Agrupar(prox), seg + "s");
        }

        private void Definir(string codigo, string proximo, string segundos)
        {
            if (_codigo == codigo && _proximo == proximo && _segundos == segundos) return;
            _codigo = codigo;
            _proximo = proximo;
            _segundos = segundos;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Codigo)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Proximo)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Segundos)));
        }

        private static string Agrupar(string codigo)
        {
            if (string.IsNullOrEmpty(codigo)) return string.Empty;
            var partes = new List<string>();
            for (var i = 0; i < codigo.Length; i += 3)
                partes.Add(codigo.Substring(i, Math.Min(3, codigo.Length - i)));
            return string.Join(" ", partes);
        }
    }

    /// <summary>Quebra os cartões em linhas e centra cada linha na janela.</summary>
    public class FaixaCentralizada : Panel
    {
        protected override Size MeasureOverride(Size available)
        {
            var largura = double.IsInfinity(available.Width) ? 10000 : available.Width;
            double x = 0, y = 0, linha = 0, maior = 0;
            foreach (UIElement filho in InternalChildren)
            {
                filho.Measure(new Size(largura, double.PositiveInfinity));
                var w = filho.DesiredSize.Width;
                var h = filho.DesiredSize.Height;
                if (x > 0 && x + w > largura)
                {
                    maior = Math.Max(maior, x);
                    y += linha;
                    x = 0;
                    linha = 0;
                }
                x += w;
                linha = Math.Max(linha, h);
            }
            maior = Math.Max(maior, x);
            return new Size(double.IsInfinity(available.Width) ? maior : available.Width, y + linha);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var linhas = new List<List<UIElement>>();
            var alturas = new List<double>();
            var atual = new List<UIElement>();
            double x = 0, linha = 0;
            foreach (UIElement filho in InternalChildren)
            {
                var w = filho.DesiredSize.Width;
                if (atual.Count > 0 && x + w > finalSize.Width + 0.5)
                {
                    linhas.Add(atual);
                    alturas.Add(linha);
                    atual = new List<UIElement>();
                    x = 0;
                    linha = 0;
                }
                atual.Add(filho);
                x += w;
                linha = Math.Max(linha, filho.DesiredSize.Height);
            }
            if (atual.Count > 0)
            {
                linhas.Add(atual);
                alturas.Add(linha);
            }

            double y = 0;
            for (var i = 0; i < linhas.Count; i++)
            {
                double ocupado = 0;
                foreach (var f in linhas[i]) ocupado += f.DesiredSize.Width;
                var cx = Math.Max(0, (finalSize.Width - ocupado) / 2);
                foreach (var f in linhas[i])
                {
                    f.Arrange(new Rect(cx, y, f.DesiredSize.Width, f.DesiredSize.Height));
                    cx += f.DesiredSize.Width;
                }
                y += alturas[i];
            }
            return finalSize;
        }
    }
}
