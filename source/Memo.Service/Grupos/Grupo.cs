using System;

namespace Memo.Service.Grupos
{
    public sealed class Grupo
    {
        public Guid Id { get; }
        public string Nome { get; }

        public Grupo(Guid id, string nome)
        {
            Id = id;
            Nome = nome;
        }
    }
}
