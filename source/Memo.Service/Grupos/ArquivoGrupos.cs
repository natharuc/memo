using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Newtonsoft.Json;

namespace Memo.Service.Grupos
{
    /// <summary>Persiste somente nomes de grupos e vínculos com identificadores de chaves.</summary>
    public sealed class ArquivoGrupos
    {
        private const string TravaAuth = "Memo.Auth.GravacaoGrupos";
        private readonly string _caminho;
        private readonly string _nomeTrava;

        private static string DiretorioDadosLocais => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Memo");

        public static ArquivoGrupos ParaAuth() => new ArquivoGrupos(
            Path.Combine(DiretorioDadosLocais, "auth-grupos.json"), TravaAuth);

        public static ArquivoGrupos ParaCofre(string diretorioCofre, string diretorioDadosLocais = null)
        {
            var idCofre = IdentificarCaminho(diretorioCofre);
            var caminho = Path.Combine(diretorioDadosLocais ?? DiretorioDadosLocais, $"secrets-grupos-{idCofre}.json");
            return new ArquivoGrupos(caminho);
        }

        public ArquivoGrupos(string caminho) : this(caminho, $"Memo.GravacaoGrupos.{IdentificarCaminho(caminho)}") { }

        private ArquivoGrupos(string caminho, string nomeTrava)
        {
            _caminho = Path.GetFullPath(caminho);
            _nomeTrava = nomeTrava;
        }

        private static string IdentificarCaminho(string caminho)
        {
            var normalizado = Path.GetFullPath(caminho).TrimEnd('\\', '/').ToUpperInvariant();
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizado))).ToLowerInvariant();
        }

        public GruposDeChaves Carregar()
        {
            try
            {
                using var arquivo = new FileStream(_caminho, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                using var leitor = new StreamReader(arquivo);
                var dados = JsonConvert.DeserializeObject<DadosGrupos>(leitor.ReadToEnd());
                if (dados == null) throw new InvalidDataException("O arquivo de grupos está vazio.");
                return new GruposDeChaves(dados.Grupos, dados.Vinculos);
            }
            catch (FileNotFoundException) { return new GruposDeChaves(); }
            catch (DirectoryNotFoundException) { return new GruposDeChaves(); }
            catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException)
            {
                throw new InvalidDataException("O arquivo de grupos está inválido.", ex);
            }
        }

        public GruposDeChaves Alterar(Action<GruposDeChaves> alteracao)
        {
            using var trava = new Mutex(false, _nomeTrava);
            if (!Adquirir(trava)) throw new IOException("Outra janela está salvando os grupos.");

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

        private void Salvar(GruposDeChaves grupos)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_caminho));
            var dados = new DadosGrupos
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

        private sealed class DadosGrupos
        {
            [JsonProperty(Required = Required.Always)]
            public List<Grupo> Grupos { get; set; }

            [JsonProperty(Required = Required.Always)]
            public Dictionary<string, Guid> Vinculos { get; set; }
        }
    }
}
