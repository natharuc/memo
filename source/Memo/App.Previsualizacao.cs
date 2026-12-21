using Memo.Services;
using System;
using System.IO;
using System.Windows;

namespace Memo
{
    public partial class App
    {
        private const string ComandoPrevisualizarCofre = "--previsualizar-cofre";

        private void AbrirPrevisualizacaoCofre(string[] argumentos)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            if (argumentos.Length != 2 || string.IsNullOrWhiteSpace(argumentos[1]))
            {
                InformarErroPrevisualizacao($"Uso: Memo.exe {ComandoPrevisualizarCofre} <pasta de teste>");
                return;
            }

            try
            {
                var service = new MemoService(Path.GetFullPath(argumentos[1]));
                var cofre = service.Cofre;
                if (!cofre.TentarDestrancarPelaSessao() && !JanelaSenha.Solicitar(cofre))
                {
                    Shutdown();
                    return;
                }

                var janela = new JanelaPrincipal(service, previsualizacao: true);
                janela.Closed += (_, _) => cofre.Trancar();
                MainWindow = janela;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                janela.AtivarEFocar();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                          or ArgumentException or NotSupportedException)
            {
                InformarErroPrevisualizacao($"Não foi possível abrir a pasta de teste. {ex.Message}");
            }
        }

        private void InformarErroPrevisualizacao(string mensagem)
        {
            JanelaDialogo.Informar(null, "Prévia do cofre", mensagem);
            Shutdown(1);
        }
    }
}
