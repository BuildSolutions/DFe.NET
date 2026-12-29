using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using NFe.BLL.Configuracao.Entidades;
using NFe.BLL.Configuracao.Entidades.Totalizadores;
using NFe.BLL.Configuracao.Entidades.Produtos.Impostos.ReformaTributaria.CBS_IBS;
using NFe.BLL.Configuracao.Entidades.Produtos.Impostos.ReformaTributaria.CBS_IBS.GrupoTributacao;
using NFe.BLL.Configuracao.Entidades.Produtos.Impostos.ReformaTributaria.CBS_IBS.GrupoTributacao.SimplesNacional;
using NFe.Classes.Informacoes.Detalhe.Tributacao;
using NFe.Classes.Informacoes.Total;
using Xunit;

namespace NFe.BLL.Testes
{
    /// <summary>
    /// O gTribSN (UB115a, NT 2026.005) no caminho que vai para o XML: entidade -&gt;
    /// <c>DadosNFe.GetProdutoCBSIBS</c> -&gt; serializacao -&gt; volta.
    /// <para><b>O gTribSN nao participa de xs:choice nenhum</b>: na sequence de TTribNFe ele vem
    /// depois do fechamento do choice de gIBSCBS/gIBSCBSMono/gTransfCred/gAjusteCompet, como irmao
    /// opcional (Order = 8 em IBSCBS.cs, entre gAjusteCompet e gEstornoCred). Por isso ele CONVIVE
    /// com o gIBSCBS, e e assim nas linhas 4, 5 e 6 da tabela de preenchimento da NT.</para>
    /// </summary>
    public class SimplesNacionalMapeamentoXmlTestes
    {
        private const string NamespaceNfe = "http://www.portalfiscal.inf.br/nfe";

        private const string SchemaEnvelope =
            "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\" xmlns=\"" + NamespaceNfe + "\" targetNamespace=\"" + NamespaceNfe + "\" elementFormDefault=\"qualified\">" +
            "<xs:include schemaLocation=\"DFeTiposBasicos_v1.00.xsd\"/>" +
            "<xs:element name=\"IBSCBS\" type=\"TTribNFe\"/>" +
            "</xs:schema>";

        private static string Serializar(IBSCBS ibsCbs)
        {
            var serializador = new XmlSerializer(typeof(IBSCBS), NamespaceNfe);

            using (var escritor = new StringWriter())
            {
                serializador.Serialize(escritor, ibsCbs);

                return escritor.ToString();
            }
        }

        private static List<string> ValidarContraPl010f(IBSCBS ibsCbs)
        {
            var xml = Serializar(ibsCbs);
            var erros = new List<string>();
            var schemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };

            using (var reader = XmlReader.Create(new StringReader(SchemaEnvelope), new XmlReaderSettings(), Path.Combine(Directory.GetCurrentDirectory(), "Schemas", "envelope.xsd")))
                schemas.Add(NamespaceNfe, reader);

            var cfg = new XmlReaderSettings { ValidationType = ValidationType.Schema, Schemas = schemas };
            cfg.ValidationEventHandler += (sender, e) => erros.Add(e.Message);

            using (var reader = XmlReader.Create(new StringReader(xml), cfg))
                while (reader.Read()) { }

            return erros;
        }

        private static IBSCBS LerDeVolta(string xml)
        {
            var serializador = new XmlSerializer(typeof(IBSCBS), NamespaceNfe);

            using (var leitor = new StringReader(xml))
            {
                return (IBSCBS)serializador.Deserialize(leitor);
            }
        }

        private static CBSIBSGrupo GrupoNormal()
        {
            return new CBSIBSGrupo(baseCalculo: 1000m,
                ibsGrupo: new IBSGrupo(ibsUFGrupo: new IBSUFGrupo(aliquota: 0.1m, valor: 1m),
                    ibsMunicipioGrupo: new IBSMunicipioGrupo(aliquota: 0.01m, valor: 0.1m),
                    valorTotal: 1.1m),
                cbsGrupo: new CBSGrupo(aliquota: 8.8m, valor: 88m),
                grupoTributacaoRegular: null,
                grupoTributacaoCompraGoverno: null,
                grupoTributacaoMonofasico: null,
                grupoTransferenciaCredito: null,
                grupoCreditoPresumido: null);
        }

        private static CBSIBSImposto Imposto(CBSIBSGrupoSimplesNacional simplesNacional,
            CBSIBSGrupo grupo = null)
        {
            return new CBSIBSImposto(cst: CSTIBSCBS.cst000,
                classificacaoTributaria: 1,
                isDoacao: false,
                cbsIbs: grupo,
                grupoEstornoCredito: null,
                grupoSimplesNacional: simplesNacional);
        }

        /// <summary>
        /// Ida e volta com <b>IBS e CBS de valores diferentes</b>. O ciclo simetrico (os dois com o
        /// mesmo numero) passaria mesmo com a reescrita trocando um pelo outro.
        /// </summary>
        [Fact]
        public void GTribSN_RoundTrip_Assimetrico_PreservaOsQuatroValores()
        {
            var ibsCbs = DadosNFe.GetProdutoCBSIBS(Imposto(new CBSIBSGrupoSimplesNacional(
                aliquotaCBS: 1.3529m,
                valorCBS: 13.53m,
                aliquotaIBS: 0.0153m,
                valorIBS: 0.15m)));

            var lido = LerDeVolta(Serializar(ibsCbs));

            Assert.NotNull(lido.gTribSN);
            Assert.Equal(1.3529m, lido.gTribSN.gCBSSN.pCBSSN);
            Assert.Equal(13.53m, lido.gTribSN.gCBSSN.vCBSSN);
            Assert.Equal(0.0153m, lido.gTribSN.gIBSSN.pIBSSN);
            Assert.Equal(0.15m, lido.gTribSN.gIBSSN.vIBSSN);

            // E a entidade reconstruida do XML lido (o construtor de LEITURA) devolve os mesmos
            // quatro: e por ela que a devolucao espelha a origem.
            var relido = new CBSIBSGrupoSimplesNacional(lido.gTribSN);

            Assert.Equal(1.3529m, relido.AliquotaCBS);
            Assert.Equal(13.53m, relido.ValorCBS);
            Assert.Equal(0.0153m, relido.AliquotaIBS);
            Assert.Equal(0.15m, relido.ValorIBS);
            Assert.True(relido.TemIBS);
        }

        /// <summary>
        /// O caso assimetrico de verdade (linhas 4 e 6 da matriz): <b>gTribSN so com gCBSSN</b> volta
        /// sem gIBSSN, e nao com um grupo de IBS zerado fabricado na releitura.
        /// </summary>
        [Fact]
        public void GTribSN_SoCBS_RoundTrip_NaoFabricaGrupoDeIBS()
        {
            var ibsCbs = DadosNFe.GetProdutoCBSIBS(Imposto(new CBSIBSGrupoSimplesNacional(
                aliquotaCBS: 1.3529m,
                valorCBS: 13.53m)));

            Assert.Null(ibsCbs.gTribSN.gIBSSN);

            var lido = LerDeVolta(Serializar(ibsCbs));

            Assert.Null(lido.gTribSN.gIBSSN);
            Assert.Equal(1.3529m, lido.gTribSN.gCBSSN.pCBSSN);

            var relido = new CBSIBSGrupoSimplesNacional(lido.gTribSN);

            Assert.False(relido.TemIBS);
            Assert.Null(relido.AliquotaIBS);
            Assert.Null(relido.ValorIBS);
        }

        /// <summary>
        /// Os dois grupos no MESMO item (linhas 4, 5 e 6): passam no schema, e a conferencia de
        /// exclusividade <b>nao</b> reclama - o gTribSN nao entra em choice nenhum, e acrescenta-lo
        /// aquela conferencia quebraria tres das nove linhas da matriz.
        /// </summary>
        [Fact]
        public void GTribSN_ConviveComGIBSCBS_NoMesmoItem()
        {
            var ibsCbs = DadosNFe.GetProdutoCBSIBS(Imposto(
                new CBSIBSGrupoSimplesNacional(aliquotaCBS: 1.3529m, valorCBS: 13.53m),
                GrupoNormal()));

            Assert.NotNull(ibsCbs.gIBSCBS);
            Assert.NotNull(ibsCbs.gTribSN);
            Assert.Empty(ValidarContraPl010f(ibsCbs));
        }

        /// <summary>
        /// <b>gCBSSN e obrigatorio dentro do gTribSN</b> (UB115e sem minOccurs), e o jeito de
        /// impedir o grupo so com IBS e nao oferecer o construtor que permitiria: pIBSSN e vIBSSN
        /// sao 1-1 entre si.
        /// </summary>
        [Fact]
        public void GTribSN_ExigeOsDoisCamposDoIBS_OuNenhum()
        {
            var erro = Assert.Throws<Exception>(() => new CBSIBSGrupoSimplesNacional(aliquotaCBS: 1.3529m,
                valorCBS: 13.53m,
                aliquotaIBS: 0.0153m));

            Assert.Contains("gIBSSN", erro.Message);

            // E o construtor de LEITURA nao recusa nada: ele serve a importacao de XML de terceiro.
            var lido = new CBSIBSGrupoSimplesNacional(new gTribSN
            {
                gCBSSN = new gCBSSN { pCBSSN = 1.3529m, vCBSSN = 13.53m }
            });

            Assert.False(lido.TemIBS);
        }

        /// <summary>
        /// O total: <b>zero NAO e ausencia</b>. Diferente dos quatro irmaos, a condicao do totalizador
        /// do Simples na releitura e a PRESENCA do grupo, e nao "algum valor &gt; 0" - a W59h-20
        /// (rejeicao 1276) confere presenca contra presenca, e item da 6a faixa do Anexo I leva o
        /// grupo com IBS 0,00% em 2027 e 2028.
        /// <para>A conferencia e feita pelo construtor de leitura do <c>TotalizadorCBSIBS</c> porque o
        /// <c>DadosNFe.GetCbsIbsTotal</c> e <b>privado de instancia</b> (<c>DadosNFe.cs:2692</c>): o
        /// mapeamento de IDA do total nao tem teste automatizado nesta entrega, e isso esta declarado
        /// na auditoria.</para>
        /// </summary>
        [Fact]
        public void TotalGTribSN_ZeroNaoEhAusencia_NaReleitura()
        {
            var comGrupoZerado = new TotalizadorCBSIBS(new IBSCBSTot
            {
                vBCIBSCBS = 0m,
                gTribSN = new gTribSNTotal { vIBSSN = 0m, vCBSSN = 0m }
            });

            Assert.NotNull(comGrupoZerado.TotalizadorSimplesNacional);
            Assert.Equal(0m, comGrupoZerado.TotalizadorSimplesNacional.ValorIBSSN);

            // Assimetrico, para a releitura nao trocar um campo pelo outro.
            var assimetrico = new TotalizadorCBSIBS(new IBSCBSTot
            {
                vBCIBSCBS = 0m,
                gTribSN = new gTribSNTotal { vIBSSN = 0.15m, vCBSSN = 13.53m }
            });

            Assert.Equal(0.15m, assimetrico.TotalizadorSimplesNacional.ValorIBSSN);
            Assert.Equal(13.53m, assimetrico.TotalizadorSimplesNacional.ValorCBSSN);

            // Sem o grupo, nulo - e nulo e tag suprimida, que e o que a 1276 exige quando nenhum
            // item leva o grupo.
            var semGrupo = new TotalizadorCBSIBS(new IBSCBSTot { vBCIBSCBS = 100m });

            Assert.Null(semGrupo.TotalizadorSimplesNacional);
        }
    }
}
