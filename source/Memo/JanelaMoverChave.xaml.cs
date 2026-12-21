using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Memo.Service.Grupos;

namespace Memo
{
    public partial class JanelaMoverChave : Window
    {
        private readonly Func<Guid?, string> _tentarMover;

        private JanelaMoverChave(string rotulo, IReadOnlyList<Grupo> grupos, Guid? atual,
            Func<Guid?, string> tentarMover, bool confirmarComDuploClique)
        {
            InitializeComponent();
            Nativo.AplicarBarraTitulo(this);

            _tentarMover = tentarMover;
            textoChave.Text = rotulo;

            var opcoes = new List<DestinoGrupo> { new DestinoGrupo(null, GruposDeChaves.NomeSemGrupo) };
            opcoes.AddRange(grupos.Select(grupo => new DestinoGrupo(grupo.Id, grupo.Nome)));
            listaGrupos.ItemsSource = opcoes;
            listaGrupos.SelectedItem = opcoes.FirstOrDefault(opcao => opcao.Id == atual) ?? opcoes[0];
            if (confirmarComDuploClique) listaGrupos.MouseDoubleClick += ListaGrupos_MouseDoubleClick;
            Loaded += (_, __) => FocarDestino();
        }

        public static bool Solicitar(Window dono, string rotulo, IReadOnlyList<Grupo> grupos, Guid? atual,
            Func<Guid?, string> tentarMover, bool confirmarComDuploClique = false)
        {
            var janela = new JanelaMoverChave(rotulo, grupos, atual, tentarMover, confirmarComDuploClique) { Owner = dono };
            return janela.ShowDialog() == true;
        }

        private void Mover_Click(object sender, RoutedEventArgs e)
        {
            if (listaGrupos.SelectedItem is DestinoGrupo destino) ConfirmarMovimento(destino);
        }

        private void ListaGrupos_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left || e.OriginalSource is not DependencyObject origem) return;
            if (ItemsControl.ContainerFromElement(listaGrupos, origem) is not ListBoxItem { Content: DestinoGrupo destino })
                return;

            e.Handled = true;
            listaGrupos.SelectedItem = destino;
            ConfirmarMovimento(destino);
        }

        private void ConfirmarMovimento(DestinoGrupo destino)
        {
            var erro = _tentarMover(destino.Id);
            if (erro == null)
            {
                DialogResult = true;
                return;
            }

            textoErro.Text = erro;
            textoErro.Visibility = Visibility.Visible;
            FocarDestino();
        }

        private void FocarDestino()
        {
            var destino = listaGrupos.SelectedItem;
            listaGrupos.ScrollIntoView(destino);
            var item = (ListBoxItem)listaGrupos.ItemContainerGenerator.ContainerFromItem(destino);
            if (item != null) item.Focus();
            else listaGrupos.Focus();
        }

        private sealed record DestinoGrupo(Guid? Id, string Nome);
    }
}
