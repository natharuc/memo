using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Memo.Service.Classes;
using Memo.Service.Grupos;
using Memo.Service.Repositorio;

namespace Memo
{
    public partial class JanelaEditar : Window
    {
        private Documento _resultado;

        private JanelaEditar(Window dono, Documento documento, bool novo)
        {
            InitializeComponent();
            Nativo.AplicarBarraTitulo(this);

            Owner = dono;
            if (dono == null) WindowStartupLocation = WindowStartupLocation.CenterScreen;

            Title = novo ? "Novo documento" : "Editar documento";
            campoChave.Text = documento?.Key ?? string.Empty;
            campoValor.Text = documento?.Value ?? string.Empty;

            // Renomear trocaria o arquivo; ao editar, a chave fica travada.
            campoChave.IsReadOnly = !novo;

            Loaded += (_, __) => (novo ? campoChave : (System.Windows.Controls.Control)campoValor).Focus();
        }

        internal static NovoDocumento Criar(Window dono, GruposDeChaves grupos)
        {
            var janela = new JanelaEditar(dono, null, novo: true);
            janela.PrepararGrupos(grupos);
            if (janela.ShowDialog() != true) return null;

            var destino = (OpcaoGrupo)janela.campoGrupo.SelectedItem;
            return new NovoDocumento(janela._resultado, destino.Id);
        }

        public static Documento Editar(Window dono, Documento documento)
        {
            var janela = new JanelaEditar(dono, documento, novo: false);
            return janela.ShowDialog() == true ? janela._resultado : null;
        }

        private void PrepararGrupos(GruposDeChaves grupos)
        {
            var opcoes = new List<OpcaoGrupo> { new OpcaoGrupo(null, GruposDeChaves.NomeSemGrupo) };
            if (grupos != null)
            {
                opcoes.AddRange(grupos.Grupos.OrderBy(grupo => grupo.Nome, StringComparer.CurrentCultureIgnoreCase)
                    .Select(grupo => new OpcaoGrupo(grupo.Id, grupo.Nome)));
            }

            campoGrupo.ItemsSource = opcoes;
            campoGrupo.SelectedIndex = 0;
            campoGrupo.IsEnabled = opcoes.Count > 1;
            painelGrupo.Visibility = Visibility.Visible;
        }

        private void Salvar_Click(object sender, RoutedEventArgs e)
        {
            var chave = campoChave.Text?.Trim();

            try
            {
                DocumentoRepository.SanitizarChave(chave);
            }
            catch (ArgumentException ex)
            {
                MostrarErro(ex.Message);
                return;
            }

            _resultado = new Documento(chave, campoValor.Text);
            DialogResult = true;
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e) => DialogResult = false;

        private void GerarSenha_Click(object sender, RoutedEventArgs e)
        {
            var senha = JanelaGerarSenha.Gerar(this);
            if (senha != null) campoValor.Text = senha;
        }

        private void MostrarErro(string mensagem)
        {
            textoErro.Text = mensagem;
            textoErro.Visibility = Visibility.Visible;
        }

        private sealed record OpcaoGrupo(Guid? Id, string Nome);
    }

    internal sealed record NovoDocumento(Documento Documento, Guid? IdGrupo);
}
