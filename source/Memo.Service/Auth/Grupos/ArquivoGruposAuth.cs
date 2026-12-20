using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Newtonsoft.Json;

namespace Memo.Service.Auth.Grupos
{
    /// <summary>Persiste somente nomes de grupos e vínculos com IDs de entidades do Auth.</summary>
    public sealed class ArquivoGruposAuth
    {
        private const string NomeTrava = "Memo.Auth.GravacaoGrupos";
        private readonly string _caminho;

        public ArquivoGruposAuth() : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Memo", "auth-grupos.json")) { }

        public ArquivoGruposAuth(string caminho) => _caminho = Path.GetFullPath(caminho);

        public GruposAuth Carregar()
        {
            try
            {
                using var arquivo = new FileStream(_caminho, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                using var leitor = new StreamReader(arquivo);
                var dados = JsonConvert.DeserializeObject<DadosGruposAuth>(leitor.ReadToEnd());
                if (dados == null) throw new InvalidDataException("O arquivo de grupos do Auth está vazio.");
                return new GruposAuth(dados.Grupos, dados.Vinculos);
            }
            catch (FileNotFoundException) { return new GruposAuth(); }
            catch (DirectoryNotFoundException) { return new GruposAuth(); }
            catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException)
            {
                throw new InvalidDataException("O arquivo de grupos do Auth está inválido.", ex);
            }
        }

        public GruposAuth Alterar(Action<GruposAuth> alteracao)
        {
            using var trava = new Mutex(false, NomeTrava);
            if (!Adquirir(trava)) throw new IOException("Outra janela está salvando os grupos do Auth.");

            try
            {
                var grupos = Carregar();
                alteracao(grupos);
                Salvar(grupos);
                return grupos;
            }
            finally { trava.ReleaseMutex(); }
        }

        private static bool Adquirir(Mutex trava)
        {
            try { return trava.WaitOne(0); }
            catch (AbandonedMutexException) { return true; }
        }

        private void Salvar(GruposAuth grupos)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_caminho));
            var dados = new DadosGruposAuth
            {
                Grupos = grupos.Grupos.ToList(),
                Vinculos = new Dictionary<string, Guid>(grupos.Vinculos)
            };
            var caminhoEscrita = _caminho + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(caminhoEscrita, JsonConvert.SerializeObject(dados, Formatting.Indented));
                File.Move(caminhoEscrita, _caminho, overwrite: true);
            }
            finally { File.Delete(caminhoEscrita); }
        }

        private sealed class DadosGruposAuth
        {
            [JsonProperty(Required = Required.Always)]
            public List<GrupoAuth> Grupos { get; set; }

            [JsonProperty(Required = Required.Always)]
            public Dictionary<string, Guid> Vinculos { get; set; }
        }
    }
}
