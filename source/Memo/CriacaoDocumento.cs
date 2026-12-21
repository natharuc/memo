using System;
using System.IO;
using System.Windows;
using Memo.Service.Classes;
using Memo.Service.Grupos;
using Memo.Services;

namespace Memo
{
    internal static class CriacaoDocumento
    {
        internal static DocumentoCriado SolicitarESalvar(Window dono, MemoService cofre, ArquivoGrupos arquivoGrupos)
        {
            var grupos = CarregarGrupos(arquivoGrupos);
            var novo = JanelaEditar.Criar(dono, grupos);
            if (novo == null) return null;

            cofre.Salvar(novo.Documento);
            var mensagem = $"\"{novo.Documento.Key}\" criado";

            if (novo.IdGrupo is Guid idGrupo)
            {
                try { arquivoGrupos.Alterar(atual => atual.Mover(novo.Documento.Key, idGrupo)); }
                catch (Exception ex) when (ex is InvalidOperationException or IOException or InvalidDataException or UnauthorizedAccessException)
                {
                    mensagem = "Documento salvo. Não foi possível aplicar o grupo.";
                }
            }

            return new DocumentoCriado(novo.Documento, mensagem);
        }

        private static GruposDeChaves CarregarGrupos(ArquivoGrupos arquivoGrupos)
        {
            try { return arquivoGrupos.Carregar(); }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                return null;
            }
        }
    }

    internal sealed record DocumentoCriado(Documento Documento, string Mensagem);
}
