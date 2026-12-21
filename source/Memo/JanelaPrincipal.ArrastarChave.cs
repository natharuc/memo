using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Memo.Service.Classes;

namespace Memo
{
    public partial class JanelaPrincipal
    {
        private const string FormatoArrasteChave = "Memo.Cofre.Chave";
        private Documento _chavePressionada;
        private Documento _chaveArrastada;
        private Point _inicioArraste;

        private void Lista_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _chavePressionada = DocumentoDaLinha(e.OriginalSource);
            _inicioArraste = e.GetPosition(listaDocumentos);
        }

        private void Lista_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e) => _chavePressionada = null;

        private void Lista_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) _chavePressionada = null;
            if (_chavePressionada == null || _grupos == null || _grupos.Grupos.Count == 0) return;

            var deslocamento = e.GetPosition(listaDocumentos) - _inicioArraste;
            if (Math.Abs(deslocamento.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(deslocamento.Y) < SystemParameters.MinimumVerticalDragDistance) return;

            _chaveArrastada = _chavePressionada;
            _chavePressionada = null;
            // A chave fica na janela. O DataObject leva apenas o marcador do gesto.
            try
            {
                DragDrop.DoDragDrop(listaDocumentos, new DataObject(FormatoArrasteChave, true), DragDropEffects.Move);
            }
            finally { _chaveArrastada = null; }
        }

        private void Grupo_DragOver(object sender, DragEventArgs e)
        {
            var cabecalho = (Border)sender;
            var aceita = PodeReceberChave(cabecalho, e);
            if (aceita) cabecalho.SetResourceReference(Border.BorderBrushProperty, "CorDestaque");
            else cabecalho.ClearValue(Border.BorderBrushProperty);
            e.Effects = aceita ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        }

        private void Grupo_DragLeave(object sender, DragEventArgs e) =>
            ((Border)sender).ClearValue(Border.BorderBrushProperty);

        private void Grupo_Drop(object sender, DragEventArgs e)
        {
            var cabecalho = (Border)sender;
            cabecalho.ClearValue(Border.BorderBrushProperty);
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            if (!PodeReceberChave(cabecalho, e)) return;

            var destino = (SecaoDocumentos)cabecalho.Tag;
            var chave = _chaveArrastada;
            listaDocumentos.SelectedItem = chave;
            var erro = AlterarGrupos(grupos => grupos.Mover(chave.Key, destino.Id));
            if (erro != null)
            {
                Status(erro);
                return;
            }

            Status($"Chave movida para {destino.Nome}");
            e.Effects = DragDropEffects.Move;
        }

        private bool PodeReceberChave(Border cabecalho, DragEventArgs e) =>
            _chaveArrastada != null && _grupos != null &&
            cabecalho.Tag is SecaoDocumentos destino &&
            e.Data.GetDataPresent(FormatoArrasteChave, autoConvert: false) &&
            _grupos.GrupoDe(_chaveArrastada.Key) != destino.Id;
    }
}
