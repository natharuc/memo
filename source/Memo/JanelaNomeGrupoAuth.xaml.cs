using System;
using System.Windows;

namespace Memo
{
    public partial class JanelaNomeGrupoAuth : Window
    {
        private readonly Func<string, string> _tentarSalvar;

        private JanelaNomeGrupoAuth(string titulo, string nomeAtual, Func<string, string> tentarSalvar)
        {
            InitializeComponent();
            Nativo.AplicarBarraTitulo(this);

            Title = titulo;
            _tentarSalvar = tentarSalvar;
            campoNome.Text = nomeAtual ?? string.Empty;
            botaoSalvar.Content = string.IsNullOrEmpty(nomeAtual) ? "Criar" : "Salvar";
            Loaded += (_, __) =>
            {
                campoNome.Focus();
                campoNome.SelectAll();
            };
        }

        public static string Solicitar(Window dono, string titulo, string nomeAtual, Func<string, string> tentarSalvar)
        {
            var janela = new JanelaNomeGrupoAuth(titulo, nomeAtual, tentarSalvar) { Owner = dono };
            return janela.ShowDialog() == true ? janela.campoNome.Text : null;
        }

        private void Salvar_Click(object sender, RoutedEventArgs e)
        {
            var erro = _tentarSalvar(campoNome.Text);
            if (erro == null)
            {
                DialogResult = true;
                return;
            }

            textoErro.Text = erro;
            textoErro.Visibility = Visibility.Visible;
            campoNome.Focus();
        }
    }
}
