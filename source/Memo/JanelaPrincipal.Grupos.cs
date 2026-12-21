using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using Memo.Service.Classes;
using Memo.Service.Grupos;

namespace Memo
{
    public partial class JanelaPrincipal
    {
        private readonly ArquivoGrupos _arquivoGrupos;
        private readonly HashSet<Guid?> _gruposRecolhidos = new HashSet<Guid?>();
        private GruposDeChaves _grupos;

        private void CarregarGrupos()
        {
            try { _grupos = _arquivoGrupos.Carregar(); }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                _grupos = null;
            }

            botaoNovoGrupo.IsEnabled = _grupos != null;
            textoFalhaGrupos.Visibility = _grupos == null ? Visibility.Visible : Visibility.Collapsed;
        }

        private ListCollectionView AgruparDocumentos(List<Documento> documentos, string termo)
        {
            var buscando = termo.Length > 0;
            if (_grupos == null || _grupos.Grupos.Count == 0)
            {
                var chavesVisiveis = buscando
                    ? documentos.Where(doc => CorrespondeABusca(doc.Key, termo)).ToList()
                    : documentos;
                return new ListCollectionView(chavesVisiveis);
            }

            var secoes = _grupos.Grupos.OrderBy(grupo => grupo.Nome, StringComparer.CurrentCultureIgnoreCase)
                .Select(grupo => CriarSecao(grupo, buscando)).ToArray();
            var semGrupo = CriarSecao(null, buscando);
            var descricao = new AgrupamentoDocumentos(_grupos, secoes.ToDictionary(secao => secao.Grupo.Id), semGrupo);

            var documentosDaBusca = buscando
                ? documentos.Where(doc => CorrespondeABusca(doc.Key, termo) ||
                    CorrespondeABusca(descricao.SecaoDe(doc).Nome, termo)).ToList()
                : documentos;
            var secoesComDocumentos = documentosDaBusca.Select(descricao.SecaoDe).ToHashSet();
            foreach (var secao in secoes)
                if (!buscando || secoesComDocumentos.Contains(secao) || CorrespondeABusca(secao.Nome, termo))
                    descricao.GroupNames.Add(secao);

            if (!buscando || secoesComDocumentos.Contains(semGrupo) || CorrespondeABusca(semGrupo.Nome, termo))
                descricao.GroupNames.Add(semGrupo);

            var documentosExpandidos = documentosDaBusca.Where(doc => !descricao.SecaoDe(doc).Recolhida).ToList();
            var lista = new ListCollectionView(documentosExpandidos);
            lista.GroupDescriptions.Add(descricao);
            return lista;
        }

        private static bool CorrespondeABusca(string nome, string termo) =>
            nome?.Contains(termo, StringComparison.OrdinalIgnoreCase) == true;

        private SecaoDocumentos CriarSecao(Grupo grupo, bool buscando) =>
            new SecaoDocumentos(grupo, !buscando && _gruposRecolhidos.Contains(grupo?.Id), PodeRecolher: !buscando);

        private void AlternarGrupo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: SecaoDocumentos secao }) return;

            if (secao.Recolhida) _gruposRecolhidos.Remove(secao.Id);
            else _gruposRecolhidos.Add(secao.Id);
            Filtrar(Selecionado?.Key);
        }

        private void NovoGrupo_Click(object sender, RoutedEventArgs e)
        {
            JanelaNomeGrupo.Solicitar(this, "Novo grupo", null,
                nome => AlterarGrupos(grupos => grupos.Criar(nome)));
        }

        private void MoverDocumento_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: Documento doc } || _grupos == null) return;

            if (_grupos.Grupos.Count == 0)
            {
                JanelaDialogo.Informar(this, "Mover para grupo", "Use Novo grupo para criar um destino para a chave.");
                return;
            }

            listaDocumentos.SelectedItem = doc;
            var destinos = _grupos.Grupos.OrderBy(grupo => grupo.Nome, StringComparer.CurrentCultureIgnoreCase).ToArray();
            JanelaMoverChave.Solicitar(this, doc.Key, destinos, _grupos.GrupoDe(doc.Key),
                idGrupo => AlterarGrupos(grupos => grupos.Mover(doc.Key, idGrupo)), confirmarComDuploClique: true);
        }

        private void MenuGrupo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: Grupo grupo } botao) return;

            var menu = new ContextMenu
            {
                Style = (Style)FindResource("MenuAcoes"),
                PlacementTarget = botao,
                Placement = PlacementMode.Bottom,
                VerticalOffset = 4
            };
            var renomear = new MenuItem { Header = "Renomear grupo…", Style = (Style)FindResource("ItemMenuAcao") };
            renomear.Click += (_, __) => JanelaNomeGrupo.Solicitar(this, "Renomear grupo", grupo.Nome,
                nome => AlterarGrupos(grupos => grupos.Renomear(grupo.Id, nome)));

            var excluir = new MenuItem { Header = "Excluir grupo…", Style = renomear.Style };
            excluir.SetResourceReference(ForegroundProperty, "CorPerigo");
            excluir.Click += (_, __) => ExcluirGrupo(grupo);

            menu.Items.Add(renomear);
            menu.Items.Add(excluir);
            menu.IsOpen = true;
        }

        private void ExcluirGrupo(Grupo grupo)
        {
            if (!JanelaDialogo.Confirmar(this, "Excluir grupo", $"Excluir o grupo “{grupo.Nome}”?",
                    perigo: true, aviso: "As chaves do grupo voltam para Sem grupo.")) return;

            var erro = AlterarGrupos(grupos => grupos.Excluir(grupo.Id));
            if (erro != null) JanelaDialogo.Informar(this, "Grupos do cofre", erro);
        }

        private string AlterarGrupos(Action<GruposDeChaves> alterar)
        {
            try { _grupos = _arquivoGrupos.Alterar(alterar); }
            catch (InvalidOperationException ex) { return ex.Message; }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                return "Não foi possível salvar os grupos neste PC. Tente novamente.";
            }

            Filtrar(Selecionado?.Key);
            return null;
        }

        private sealed record SecaoDocumentos(Grupo Grupo, bool Recolhida, bool PodeRecolher)
        {
            public Guid? Id => Grupo?.Id;
            public string Nome => Grupo?.Nome ?? GruposDeChaves.NomeSemGrupo;
            public string Indicador => Recolhida ? "▸" : "▾";
            public string Acao => Recolhida ? $"Expandir {Nome}" : $"Recolher {Nome}";
        }

        private sealed class AgrupamentoDocumentos(GruposDeChaves grupos,
            IReadOnlyDictionary<Guid, SecaoDocumentos> secoes, SecaoDocumentos semGrupo)
            : GroupDescription
        {
            public SecaoDocumentos SecaoDe(Documento doc) => grupos.GrupoDe(doc.Key) is Guid id
                ? secoes[id] : semGrupo;

            public override object GroupNameFromItem(object item, int level, CultureInfo culture) => SecaoDe((Documento)item);
        }
    }
}
