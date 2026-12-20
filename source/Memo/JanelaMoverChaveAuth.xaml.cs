using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Memo.Service.Auth.Grupos;

namespace Memo
{
    public partial class JanelaMoverChaveAuth : Window
    {
        private readonly Func<Guid?, string> _tentarMover;

        private JanelaMoverChaveAuth(string rotulo, IReadOnlyList<GrupoAuth> grupos, Guid? atual,
            Func<Guid?, string> tentarMover)
        {
            InitializeComponent();
            Nativo.AplicarBarraTitulo(this);

            _tentarMover = tentarMover;
            textoChave.Text = rotulo;

            var opcoes = new List<DestinoGrupo> { new DestinoGrupo(null, GruposAuth.NomeSemGrupo) };
            opcoes.AddRange(grupos.Select(grupo => new DestinoGrupo(grupo.Id, grupo.Nome)));
            listaGrupos.ItemsSource = opcoes;
            listaGrupos.SelectedItem = opcoes.FirstOrDefault(opcao => opcao.Id == atual) ?? opcoes[0];
            Loaded += (_, __) => FocarDestino();
        }

        public static bool Solicitar(Window dono, string rotulo, IReadOnlyList<GrupoAuth> grupos, Guid? atual,
            Func<Guid?, string> tentarMover)
        {
            var janela = new JanelaMoverChaveAuth(rotulo, grupos, atual, tentarMover) { Owner = dono };
            return janela.ShowDialog() == true;
        }

        private void Mover_Click(object sender, RoutedEventArgs e)
        {
            if (listaGrupos.SelectedItem is not DestinoGrupo destino) return;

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
