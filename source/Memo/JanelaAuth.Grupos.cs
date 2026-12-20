using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Memo.Service.Auth.Grupos;

namespace Memo
{
    public partial class JanelaAuth
    {
        private readonly ArquivoGruposAuth _arquivoGrupos = new ArquivoGruposAuth();
        private GruposAuth _grupos;
        private SecaoAuth[] _secoes = Array.Empty<SecaoAuth>();

        private void CarregarGrupos()
        {
            try
            {
                _grupos = _arquivoGrupos.Carregar();
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                textoFalhaGrupos.Text = "Não foi possível abrir os grupos locais do Auth. As chaves continuam disponíveis.";
                textoFalhaGrupos.Visibility = Visibility.Visible;
            }

            botaoNovoGrupo.IsEnabled = _grupos != null;
            AplicarFiltro();
        }

        private void NovoGrupo_Click(object sender, RoutedEventArgs e)
        {
            JanelaNomeGrupoAuth.Solicitar(this, "Novo grupo", null,
                nome => AlterarGrupos(grupos => grupos.Criar(nome)));
        }

        private void MenuGrupo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button botao || botao.Tag is not GrupoAuth grupo) return;

            var menu = CriarMenuAcoes(botao);
            AdicionarAcao(menu, "Renomear grupo…", () => RenomearGrupo(grupo));
            AdicionarAcao(menu, "Excluir grupo…", () => ExcluirGrupo(grupo), perigo: true);
            menu.IsOpen = true;
            e.Handled = true;
        }

        private void RenomearGrupo(GrupoAuth grupo)
        {
            JanelaNomeGrupoAuth.Solicitar(this, "Renomear grupo", grupo.Nome,
                nome => AlterarGrupos(grupos => grupos.Renomear(grupo.Id, nome)));
        }

        private void ExcluirGrupo(GrupoAuth grupo)
        {
            if (!JanelaDialogo.Confirmar(this, "Excluir grupo", $"Excluir o grupo “{grupo.Nome}”?",
                    perigo: true, aviso: "As chaves desse grupo voltam para Sem grupo."))
                return;

            var erro = AlterarGrupos(grupos => grupos.Excluir(grupo.Id));
            if (erro != null) JanelaDialogo.Informar(this, "Grupos do Auth", erro);
        }

        private void MoverChave(CartaoAuthVm cartao)
        {
            if (_grupos == null) return;
            if (string.IsNullOrWhiteSpace(cartao.IdEntidade))
            {
                JanelaDialogo.Informar(this, "Mover para grupo",
                    "Atualize as chaves para sincronizar a identidade desta chave no Ente antes de movê-la.");
                return;
            }
            if (_grupos.Grupos.Count == 0)
            {
                JanelaDialogo.Informar(this, "Mover para grupo", "Use Novo grupo para criar um destino para a chave.");
                return;
            }

            JanelaMoverChaveAuth.Solicitar(this, cartao.Rotulo, GruposPorNome().ToArray(), _grupos.GrupoDe(cartao.IdEntidade),
                idGrupo => AlterarGrupos(grupos => grupos.Mover(cartao.IdEntidade, idGrupo)));
        }

        private string AlterarGrupos(Action<GruposAuth> alteracao)
        {
            try
            {
                _grupos = _arquivoGrupos.Alterar(alteracao);
            }
            catch (InvalidOperationException ex) { return ex.Message; }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                return "Não foi possível salvar os grupos neste PC. Tente novamente.";
            }

            AplicarFiltro();
            return null;
        }

        private IEnumerable<GrupoAuth> GruposPorNome() =>
            (_grupos?.Grupos ?? Array.Empty<GrupoAuth>()).OrderBy(grupo => grupo.Nome, StringComparer.CurrentCultureIgnoreCase);

        private SecaoAuth[] MontarSecoes(string[] termos)
        {
            var titulos = GruposPorNome().ToArray();
            var cartoes = _todos.Where(cartao => termos.All(termo =>
                cartao.Rotulo.Contains(termo, StringComparison.OrdinalIgnoreCase)));
            var porGrupo = cartoes.ToLookup(cartao => _grupos?.GrupoDe(cartao.IdEntidade) ?? Guid.Empty);
            var secoes = new List<SecaoAuth>();

            foreach (var grupo in titulos)
            {
                var chavesGrupo = porGrupo[grupo.Id].ToArray();
                if (termos.Length == 0 || chavesGrupo.Length > 0)
                    secoes.Add(new SecaoAuth(grupo, grupo.Nome, chavesGrupo));
            }

            var semGrupo = porGrupo[Guid.Empty].ToArray();
            if (semGrupo.Length > 0)
                secoes.Add(new SecaoAuth(null, titulos.Length == 0 ? null : GruposAuth.NomeSemGrupo, semGrupo));

            return secoes.ToArray();
        }

        private ContextMenu CriarMenuAcoes(Button botao) => new ContextMenu
        {
            Style = (Style)FindResource("MenuAcoes"),
            Placement = PlacementMode.Bottom,
            PlacementTarget = botao,
            VerticalOffset = 4
        };

        private void AdicionarAcao(ContextMenu menu, string titulo, Action acao, bool perigo = false, bool habilitada = true)
        {
            var item = new MenuItem { Header = titulo, Style = (Style)FindResource("ItemMenuAcao"), IsEnabled = habilitada };
            if (perigo) item.SetResourceReference(ForegroundProperty, "CorPerigo");
            item.Click += (_, __) => acao();
            menu.Items.Add(item);
        }

        private void SepararAcoes(ContextMenu menu) =>
            menu.Items.Add(new Separator { Style = (Style)FindResource("SeparadorMenuAcoes") });

        private sealed record SecaoAuth(GrupoAuth Grupo, string Nome, CartaoAuthVm[] Cartoes);
    }
}
