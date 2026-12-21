using System;
using System.IO;
using System.Linq;
using Memo.Service.Grupos;
using Xunit;

namespace Memo.Service.Tests
{
    public sealed class GruposDeChavesTests : IDisposable
    {
        private const string IdChaveA = "aabbccdd-0000-4000-8000-000000000001";
        private const string IdChaveB = "aabbccdd-0000-4000-8000-000000000002";
        private readonly DirectoryInfo _diretorioDeTeste = Directory.CreateTempSubdirectory("memo-grupos-");
        private string CaminhoGrupos => Path.Combine(_diretorioDeTeste.FullName, "auth-grupos.json");

        [Fact]
        public void Mover_persiste_o_destino_e_mantem_o_grupo_de_origem_vazio()
        {
            var arquivo = new ArquivoGrupos(CaminhoGrupos);
            var gruposCriados = arquivo.Alterar(grupos =>
            {
                var idOrigem = grupos.Criar("Trabalho");
                grupos.Criar("Pessoal");
                grupos.Mover(IdChaveA, idOrigem);
            });
            var origem = gruposCriados.Grupos.Single(grupo => grupo.Nome == "Trabalho");
            var destino = gruposCriados.Grupos.Single(grupo => grupo.Nome == "Pessoal");

            new ArquivoGrupos(CaminhoGrupos).Alterar(grupos => grupos.Mover(IdChaveA, destino.Id));

            var gruposReabertos = new ArquivoGrupos(CaminhoGrupos).Carregar();
            Assert.Equal<Guid?>(destino.Id, gruposReabertos.GrupoDe(IdChaveA.ToUpperInvariant()));
            Assert.Equal(2, gruposReabertos.Grupos.Count);
            Assert.Contains(gruposReabertos.Grupos, grupo => grupo.Id == origem.Id && grupo.Nome == "Trabalho");
            Assert.Single(gruposReabertos.Vinculos);
        }

        [Fact]
        public void Renomear_preserva_a_identidade_do_grupo_e_o_vinculo_da_chave()
        {
            var arquivo = new ArquivoGrupos(CaminhoGrupos);
            var gruposCriados = arquivo.Alterar(grupos => grupos.Mover(IdChaveA, grupos.Criar("  Trabalho  ")));
            var grupo = Assert.Single(gruposCriados.Grupos);
            Assert.Equal("Trabalho", grupo.Nome);

            arquivo.Alterar(grupos => grupos.Renomear(grupo.Id, "trabalho remoto"));

            var gruposReabertos = new ArquivoGrupos(CaminhoGrupos).Carregar();
            var grupoRenomeado = Assert.Single(gruposReabertos.Grupos);
            Assert.Equal(grupo.Id, grupoRenomeado.Id);
            Assert.Equal("trabalho remoto", grupoRenomeado.Nome);
            Assert.Equal<Guid?>(grupo.Id, gruposReabertos.GrupoDe(IdChaveA));
        }

        [Fact]
        public void Excluir_grupo_desvincula_somente_as_chaves_daquele_grupo()
        {
            var arquivo = new ArquivoGrupos(CaminhoGrupos);
            var gruposCriados = arquivo.Alterar(grupos =>
            {
                grupos.Mover(IdChaveA, grupos.Criar("Trabalho"));
                grupos.Mover(IdChaveB, grupos.Criar("Pessoal"));
            });
            var grupoRemovido = gruposCriados.GrupoDe(IdChaveA).Value;
            var grupoMantido = gruposCriados.GrupoDe(IdChaveB).Value;

            arquivo.Alterar(grupos => grupos.Excluir(grupoRemovido));

            var gruposReabertos = new ArquivoGrupos(CaminhoGrupos).Carregar();
            Assert.Equal(grupoMantido, Assert.Single(gruposReabertos.Grupos).Id);
            Assert.Null(gruposReabertos.GrupoDe(IdChaveA));
            Assert.Equal<Guid?>(grupoMantido, gruposReabertos.GrupoDe(IdChaveB));
        }

        [Fact]
        public void Mover_para_sem_grupo_remove_o_vinculo_sem_excluir_o_grupo()
        {
            var arquivo = new ArquivoGrupos(CaminhoGrupos);
            arquivo.Alterar(grupos => grupos.Mover(IdChaveA, grupos.Criar("Trabalho")));

            arquivo.Alterar(grupos => grupos.Mover(IdChaveA, null));

            var gruposReabertos = new ArquivoGrupos(CaminhoGrupos).Carregar();
            Assert.Null(gruposReabertos.GrupoDe(IdChaveA));
            Assert.Equal("Trabalho", Assert.Single(gruposReabertos.Grupos).Nome);
        }

        [Fact]
        public void Recusa_mover_chave_sem_id_ou_para_grupo_excluido_sem_perder_o_vinculo_atual()
        {
            var arquivo = new ArquivoGrupos(CaminhoGrupos);
            var gruposCriados = arquivo.Alterar(grupos =>
            {
                grupos.Mover(IdChaveA, grupos.Criar("Trabalho"));
                grupos.Criar("Pessoal");
            });
            var origem = gruposCriados.GrupoDe(IdChaveA).Value;
            var destinoExcluido = gruposCriados.Grupos.Single(grupo => grupo.Nome == "Pessoal").Id;
            arquivo.Alterar(grupos => grupos.Excluir(destinoExcluido));

            Assert.Throws<InvalidOperationException>(() => arquivo.Alterar(grupos => grupos.Mover(null, origem)));
            Assert.Throws<InvalidOperationException>(() => arquivo.Alterar(grupos => grupos.Mover(IdChaveA, destinoExcluido)));

            var gruposReabertos = new ArquivoGrupos(CaminhoGrupos).Carregar();
            Assert.Equal<Guid?>(origem, gruposReabertos.GrupoDe(IdChaveA));
            Assert.Single(gruposReabertos.Vinculos);
        }

        [Theory]
        [InlineData("   ")]
        [InlineData("  TRABALHO  ")]
        [InlineData("  sem grupo  ")]
        public void Recusa_nome_vazio_duplicado_ou_reservado_ao_criar_e_renomear(string nome)
        {
            var grupos = new GruposDeChaves();
            grupos.Criar("Trabalho");
            var pessoal = grupos.Criar("Pessoal");

            Assert.Throws<InvalidOperationException>(() => grupos.Criar(nome));
            Assert.Throws<InvalidOperationException>(() => grupos.Renomear(pessoal, nome));

            Assert.Equal(new[] { "Trabalho", "Pessoal" }, grupos.Grupos.Select(grupo => grupo.Nome));
        }

        [Theory]
        [InlineData("{ arquivo incompleto")]
        [InlineData("{\"Grupos\":[],\"Vinculos\":{\"aabbccdd-0000-4000-8000-000000000001\":\"aabbccdd-0000-4000-8000-000000000003\"}}")]
        public void Arquivo_invalido_bloqueia_alteracao_e_preserva_o_conteudo(string conteudo)
        {
            File.WriteAllText(CaminhoGrupos, conteudo);
            var arquivo = new ArquivoGrupos(CaminhoGrupos);

            Assert.Throws<InvalidDataException>(() => arquivo.Alterar(grupos => grupos.Criar("Pessoal")));

            Assert.Equal(conteudo, File.ReadAllText(CaminhoGrupos));
        }

        [Fact]
        public void Reabre_a_estrutura_json_original_dos_grupos_do_Auth()
        {
            var idGrupo = Guid.NewGuid();
            File.WriteAllText(CaminhoGrupos, $$"""
                {
                  "Grupos": [{"Id": "{{idGrupo}}", "Nome": "Trabalho"}],
                  "Vinculos": {"{{IdChaveA}}": "{{idGrupo}}"}
                }
                """);

            var grupos = new ArquivoGrupos(CaminhoGrupos).Carregar();

            Assert.Equal("Trabalho", Assert.Single(grupos.Grupos).Nome);
            Assert.Equal<Guid?>(idGrupo, grupos.GrupoDe(IdChaveA));
        }

        [Fact]
        public void Grupos_do_cofre_sao_locais_e_isolados_pela_pasta_normalizada()
        {
            const string chave = "Exemplo com espaços";
            var caminhoCofre = Path.Combine(_diretorioDeTeste.FullName, "Cofre A");
            var outroCofre = Path.Combine(_diretorioDeTeste.FullName, "Cofre B");
            var arquivoAuth = new ArquivoGrupos(CaminhoGrupos);
            arquivoAuth.Alterar(grupos => grupos.Criar("Grupo Auth"));
            var arquivo = ArquivoGrupos.ParaCofre(caminhoCofre, _diretorioDeTeste.FullName);
            var estado = arquivo.Alterar(grupos => grupos.Mover(chave, grupos.Criar("Grupo do cofre")));

            var caminhoEquivalente = caminhoCofre.ToUpperInvariant() + Path.DirectorySeparatorChar;
            var gruposReabertos = ArquivoGrupos.ParaCofre(caminhoEquivalente, _diretorioDeTeste.FullName).Carregar();

            Assert.Equal(estado.GrupoDe(chave), gruposReabertos.GrupoDe(chave.ToUpperInvariant()));
            Assert.Empty(ArquivoGrupos.ParaCofre(outroCofre, _diretorioDeTeste.FullName).Carregar().Grupos);
            Assert.Equal("Grupo Auth", Assert.Single(arquivoAuth.Carregar().Grupos).Nome);
            Assert.False(Directory.Exists(caminhoCofre));
        }

        public void Dispose()
        {
            foreach (var arquivo in _diretorioDeTeste.EnumerateFiles())
                arquivo.Delete();

            _diretorioDeTeste.Delete();
        }
    }
}
