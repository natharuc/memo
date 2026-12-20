using System;

namespace Memo.Service.Auth.Grupos
{
    public sealed class GrupoAuth
    {
        public Guid Id { get; }
        public string Nome { get; }

        public GrupoAuth(Guid id, string nome)
        {
            Id = id;
            Nome = nome;
        }
    }
}
