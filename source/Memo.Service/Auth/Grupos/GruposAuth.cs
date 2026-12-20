using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Memo.Service.Auth.Grupos
{
    /// <summary>Organização local dos cartões Auth por identidade da chave.</summary>
    public sealed class GruposAuth
    {
        public const string NomeSemGrupo = "Sem grupo";

        private readonly List<GrupoAuth> _grupos;
        private readonly Dictionary<string, Guid> _vinculos;

        public IReadOnlyList<GrupoAuth> Grupos { get; }
        public IReadOnlyDictionary<string, Guid> Vinculos { get; }

        public GruposAuth() : this(Array.Empty<GrupoAuth>(), new Dictionary<string, Guid>()) { }

        public GruposAuth(IEnumerable<GrupoAuth> grupos, IReadOnlyDictionary<string, Guid> vinculos)
        {
            _grupos = new List<GrupoAuth>();
            _vinculos = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            foreach (var grupo in grupos)
            {
                if (grupo == null || grupo.Id == Guid.Empty || _grupos.Any(existente => existente.Id == grupo.Id))
                    throw new InvalidOperationException("Identidade de grupo inválida.");
                _grupos.Add(new GrupoAuth(grupo.Id, ValidarNome(grupo.Nome)));
            }
            foreach (var vinculo in vinculos)
            {
                if (_vinculos.ContainsKey(vinculo.Key))
                    throw new InvalidOperationException("Uma chave não pode pertencer a mais de um grupo.");
                Mover(vinculo.Key, vinculo.Value);
            }
            Grupos = _grupos.AsReadOnly();
            Vinculos = new ReadOnlyDictionary<string, Guid>(_vinculos);
        }

        public Guid Criar(string nome)
        {
            var grupo = new GrupoAuth(Guid.NewGuid(), ValidarNome(nome));
            _grupos.Add(grupo);
            return grupo.Id;
        }

        public void Renomear(Guid id, string nome)
        {
            var indice = IndiceDoGrupo(id);
            _grupos[indice] = new GrupoAuth(id, ValidarNome(nome, id));
        }

        public void Excluir(Guid id)
        {
            _grupos.RemoveAt(IndiceDoGrupo(id));
            var chavesDoGrupo = _vinculos.Where(vinculo => vinculo.Value == id)
                .Select(vinculo => vinculo.Key)
                .ToArray();
            foreach (var idEntidade in chavesDoGrupo)
                _vinculos.Remove(idEntidade);
        }

        public void Mover(string idEntidade, Guid? idGrupo)
        {
            if (string.IsNullOrWhiteSpace(idEntidade))
                throw new InvalidOperationException("Atualize as chaves antes de mover esta chave para um grupo.");

            if (!idGrupo.HasValue)
            {
                _vinculos.Remove(idEntidade);
                return;
            }

            IndiceDoGrupo(idGrupo.Value);
            _vinculos[idEntidade] = idGrupo.Value;
        }

        public Guid? GrupoDe(string idEntidade)
        {
            return !string.IsNullOrWhiteSpace(idEntidade) && _vinculos.TryGetValue(idEntidade, out var idGrupo)
                ? idGrupo
                : (Guid?)null;
        }

        private int IndiceDoGrupo(Guid id)
        {
            var indice = _grupos.FindIndex(grupo => grupo.Id == id);
            if (indice < 0)
                throw new InvalidOperationException("O grupo selecionado não existe mais.");

            return indice;
        }

        private string ValidarNome(string nome, Guid? grupoRenomeado = null)
        {
            if (string.IsNullOrWhiteSpace(nome))
                throw new InvalidOperationException("Informe o nome do grupo.");

            var nomeNormalizado = nome.Trim();
            if (string.Equals(nomeNormalizado, NomeSemGrupo, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Escolha outro nome. “Sem grupo” é reservado.");

            if (_grupos.Any(grupo => grupo.Id != grupoRenomeado
                && string.Equals(grupo.Nome, nomeNormalizado, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Já existe um grupo com esse nome.");

            return nomeNormalizado;
        }
    }
}
