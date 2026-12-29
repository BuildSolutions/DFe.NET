using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.Serialization;
using DFe.Classes.Entidades;
using DFe.Utils;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NFe.Classes.Informacoes.Detalhe;
using NFe.Classes.Informacoes.Detalhe.Tributacao;
using NFe.Classes.Informacoes.Emitente;
using NFe.Classes.Informacoes.Identificacao.Tipos;

namespace DFe.Testes
{
    /// <summary>
    /// Campos da NF-e e da NFC-e da NT 2026.005: <c>tpRegimeIBSCBS</c> (C21a) no emitente,
    /// <c>cAtivSN</c> (I17d) no produto e <c>gTribSN</c> (UB115a) no grupo de tributacao.
    /// </summary>
    [TestClass]
    public class NFeRtcSimplesNacionalTestes
    {
        private const string NamespaceNfe = "http://www.portalfiscal.inf.br/nfe";

        /// <summary>
        /// <b>Order = 8 em IBSCBS.cs</b>: o gTribSN sai depois do fechamento do choice (aqui ocupado
        /// pelo gIBSCBS) e ANTES do gEstornoCred, que e Order = 9. Trocar os dois de ordem gera XML
        /// que fere o schema, e a rejeicao chega como erro generico de validacao.
        /// </summary>
        [TestMethod]
        public void GTribSN_SerializaDepoisDoChoiceEAntesDoGEstornoCred()
        {
            var ibsCbs = CriarIbsCbs(comGIbsCbs: true, comGTribSN: true, comGIbsSn: true);
            ibsCbs.gEstornoCred = new gEstornoCred { vIBSEstCred = 1m, vCBSEstCred = 2m };

            var xml = XElement.Parse(FuncoesXml.ClasseParaXmlString(ibsCbs));

            CollectionAssert.AreEqual(
                new[] { "CST", "cClassTrib", "gIBSCBS", "gTribSN", "gEstornoCred" },
                xml.Elements().Select(e => e.Name.LocalName).ToArray());

            var gTribSN = xml.Element("gTribSN");

            CollectionAssert.AreEqual(new[] { "gIBSSN", "gCBSSN" },
                gTribSN.Elements().Select(e => e.Name.LocalName).ToArray());
            Assert.AreEqual("0.0153", gTribSN.Element("gIBSSN").Element("pIBSSN").Value);
            Assert.AreEqual("0.15", gTribSN.Element("gIBSSN").Element("vIBSSN").Value);
            Assert.AreEqual("1.3529", gTribSN.Element("gCBSSN").Element("pCBSSN").Value);
            Assert.AreEqual("13.53", gTribSN.Element("gCBSSN").Element("vCBSSN").Value);
        }

        [TestMethod]
        public void GTribSN_Nulo_NaoSerializaOGrupo()
        {
            var xml = XElement.Parse(FuncoesXml.ClasseParaXmlString(
                CriarIbsCbs(comGIbsCbs: true, comGTribSN: false, comGIbsSn: false)));

            Assert.IsNull(xml.Element("gTribSN"));
        }

        /// <summary>
        /// O grupo CONVIVE com o gIBSCBS (linhas 4, 5 e 6 da matriz) e tambem vale sozinho (linha 3,
        /// o caso mais comum do Simples).
        /// </summary>
        [TestMethod]
        public void GTribSN_ComEnSemGIBSCBS_ValidaNoSchemaTTribNFe()
        {
            AssertValidoTTribNFe(CriarIbsCbs(comGIbsCbs: true, comGTribSN: true, comGIbsSn: true));
            AssertValidoTTribNFe(CriarIbsCbs(comGIbsCbs: false, comGTribSN: true, comGIbsSn: true));
            AssertValidoTTribNFe(CriarIbsCbs(comGIbsCbs: false, comGTribSN: true, comGIbsSn: false));
        }

        /// <summary>
        /// <c>gCBSSN</c> nao tem <c>minOccurs</c>: e obrigatorio dentro do grupo. Nao existe gTribSN
        /// so com a parte do IBS, e e por isso que a entidade da BLL nem oferece o construtor.
        /// </summary>
        [TestMethod]
        public void GTribSN_SemGCBSSN_ReprovaNoSchema()
        {
            var ibsCbs = CriarIbsCbs(comGIbsCbs: false, comGTribSN: true, comGIbsSn: true);
            ibsCbs.gTribSN.gCBSSN = null;

            string xml;
            var erros = ValidarTTribNFe(ibsCbs, out xml);

            StringAssert.Contains(erros, "gCBSSN", xml);
        }

        [TestMethod]
        public void GTribSN_RoundTrip_PreservaOsQuatroValores()
        {
            var xml = FuncoesXml.ClasseParaXmlString(
                CriarIbsCbs(comGIbsCbs: false, comGTribSN: true, comGIbsSn: true));

            var ibsCbs = FuncoesXml.XmlStringParaClasse<IBSCBS>(xml);

            Assert.AreEqual(0.0153m, ibsCbs.gTribSN.gIBSSN.pIBSSN);
            Assert.AreEqual(0.15m, ibsCbs.gTribSN.gIBSSN.vIBSSN);
            Assert.AreEqual(1.3529m, ibsCbs.gTribSN.gCBSSN.pCBSSN);
            Assert.AreEqual(13.53m, ibsCbs.gTribSN.gCBSSN.vCBSSN);
        }

        /// <summary>
        /// A aliquota com UMA casa decimal <b>nao</b> chega ao XML com uma casa: o getter chama
        /// <c>Arredondar(4)</c>, que devolve a escala preenchida (<c>Valor.cs</c>:
        /// <c>ToString("F4")</c> + <c>decimal.Parse</c>). E o que mantem o
        /// <c>TDec_0302_04RTC</c> satisfeito mesmo quando o motor entrega 1,2.
        /// </summary>
        [TestMethod]
        public void AliquotaComUmaCasaDecimal_SerializaComQuatroCasas()
        {
            var ibsCbs = CriarIbsCbs(comGIbsCbs: false, comGTribSN: true, comGIbsSn: true);
            ibsCbs.gTribSN.gCBSSN.pCBSSN = 1.2m;

            var xml = XElement.Parse(FuncoesXml.ClasseParaXmlString(ibsCbs));

            Assert.AreEqual("1.2000",
                xml.Element("gTribSN").Element("gCBSSN").Element("pCBSSN").Value);
            AssertValidoTTribNFe(ibsCbs);
        }

        [TestMethod]
        public void TpRegimeIBSCBS_SerializaDepoisDoCRT()
        {
            var emitente = CriarEmitente(CRT.RegimeNormal, tpRegimeIBSCBS: 2);

            var xml = XElement.Parse(FuncoesXml.ClasseParaXmlString(emitente));
            var nomes = xml.Elements().Select(e => e.Name.LocalName).ToList();

            // Adjacencia, e nao "o ultimo": no emit da NF-e ainda vem CNAE, Suframa e outros depois.
            Assert.AreEqual(nomes.IndexOf("CRT") + 1, nomes.IndexOf("tpRegimeIBSCBS"));
            Assert.AreEqual("2", xml.Element("tpRegimeIBSCBS").Value);
        }

        [TestMethod]
        public void TpRegimeIBSCBS_Nulo_NaoSerializaATag()
        {
            var xml = XElement.Parse(FuncoesXml.ClasseParaXmlString(
                CriarEmitente(CRT.SimplesNacional, tpRegimeIBSCBS: null)));

            Assert.IsNull(xml.Element("tpRegimeIBSCBS"));
        }

        /// <summary>
        /// <b>O teste da decisao R-D1.</b> A coluna <c>emp_TPREGIMEIBSCBS</c> e INT NULL e a
        /// propriedade da entidade e <c>int</c> nao anulavel: ela vale <b>0</b> para toda empresa de
        /// hoje. Se esse zero atravessar a fronteira de <c>DFe.BLL\Utils\Emitente.cs</c>, a tag
        /// serializa como <c>&lt;tpRegimeIBSCBS&gt;0&lt;/tpRegimeIBSCBS&gt;</c> e REPROVA na
        /// enumeracao do XSD (1, 2, 3 e 4), <b>em toda nota de toda empresa</b>.
        /// </summary>
        [TestMethod]
        public void TpRegimeIBSCBS_Zero_ReprovaNaEnumeracaoDoSchema()
        {
            var emitente = CriarEmitente(CRT.SimplesNacional, tpRegimeIBSCBS: 0);

            var xml = XElement.Parse(FuncoesXml.ClasseParaXmlString(emitente));

            // Zero NAO e suprimido pelo ShouldSerialize: a propriedade e int?, e 0 nao e nulo.
            Assert.AreEqual("0", xml.Element("tpRegimeIBSCBS").Value);

            // A afirmacao e sobre a ENUMERACAO do leiaute, e nao sobre uma validacao de schema com
            // tipo nomeado: no leiauteNFe_v4.00.xsd o "emit" e complexType ANONIMO inline (nao ha
            // TEmit) e o tpRegimeIBSCBS carrega um xs:simpleType tambem anonimo. Montar envelope
            // com xs:include e "type=TEmit" devolve "Type ... TEmit is not declared" - o teste
            // reprovaria por nao achar o tipo, e nao pelo valor zero, que e o oposto do que ele
            // existe para provar. Conferido em 24/12/2026 no pacote da NT 2026.005.
            var leiaute = File.ReadAllText(Path.Combine(LocalizarPastaSchemasNFe(), "leiauteNFe_v4.00.xsd"));
            var inicio = leiaute.IndexOf("name=\"tpRegimeIBSCBS\"", StringComparison.Ordinal);

            Assert.IsTrue(inicio > 0, "tpRegimeIBSCBS nao encontrado no leiaute: o pacote de schemas nao e o da NT 2026.005 (E1.0).");

            var bloco = leiaute.Substring(inicio, leiaute.IndexOf("</xs:element>", inicio, StringComparison.Ordinal) - inicio);

            Assert.IsTrue(bloco.Contains("<xs:enumeration value=\"1\"/>"), bloco);
            Assert.IsTrue(bloco.Contains("<xs:enumeration value=\"4\"/>"), bloco);
            Assert.IsFalse(bloco.Contains("<xs:enumeration value=\"0\"/>"),
                "O leiaute passou a aceitar zero em tpRegimeIBSCBS: a conversao de 0 para nulo em "
                + "DFe.BLL/Utils/Emitente.cs deixou de ser necessaria.");
        }

        [TestMethod]
        public void CAtivSN_SerializaDepoisDoIndBemMovelUsado()
        {
            var produto = CriarProduto();
            // O enum vive em NFe.Classes.Informacoes.Identificacao.Tipos (conferido em 24/12/2026),
            // e o unico membro dele e BemMovelUsado = 1.
            produto.indBemMovelUsado = indBemMovelUsado.BemMovelUsado;
            produto.cAtivSN = "01";

            var xml = XElement.Parse(FuncoesXml.ClasseParaXmlString(produto));
            var nomes = xml.Elements().Select(e => e.Name.LocalName).ToList();

            Assert.AreEqual(nomes.IndexOf("indBemMovelUsado") + 1, nomes.IndexOf("cAtivSN"));
            Assert.AreEqual("01", xml.Element("cAtivSN").Value);
        }

        /// <summary>
        /// Nulo suprime a tag (<c>prod.ShouldSerializecAtivSN</c>), e e assim que o Regime Normal e o
        /// MEI continuam saindo exatamente como saem hoje.
        /// </summary>
        [TestMethod]
        public void CAtivSN_Nulo_NaoSerializaATag()
        {
            var produto = CriarProduto();
            produto.cAtivSN = null;

            var xml = XElement.Parse(FuncoesXml.ClasseParaXmlString(produto));

            Assert.IsNull(xml.Element("cAtivSN"));
        }

        private static IBSCBS CriarIbsCbs(bool comGIbsCbs, bool comGTribSN, bool comGIbsSn)
        {
            var ibsCbs = new IBSCBS { CST = CSTIBSCBS.cst000 };
            ibsCbs.SetcClassTrib(1);

            if (comGIbsCbs)
            {
                ibsCbs.gIBSCBS = new gIBSCBS
                {
                    vBC = 1000m,
                    gIBSUF = new gIBSUF { pIBSUF = 0.1m, vIBSUF = 1m },
                    gIBSMun = new gIBSMun { pIBSMun = 0m, vIBSMun = 0m },
                    vIBS = 1m,
                    gCBS = new gCBS { pCBS = 0.9m, vCBS = 9m }
                };
            }

            if (comGTribSN)
            {
                ibsCbs.gTribSN = new gTribSN
                {
                    gIBSSN = comGIbsSn ? new gIBSSN { pIBSSN = 0.0153m, vIBSSN = 0.15m } : null,
                    gCBSSN = new gCBSSN { pCBSSN = 1.3529m, vCBSSN = 13.53m }
                };
            }

            return ibsCbs;
        }

        private static emit CriarEmitente(CRT crt, int? tpRegimeIBSCBS)
        {
            return new emit
            {
                CNPJ = "11222333000181",
                IE = "123456789",
                xNome = "EMITENTE TESTE",
                CRT = crt,
                tpRegimeIBSCBS = tpRegimeIBSCBS,
                enderEmit = new enderEmit
                {
                    xLgr = "RUA TESTE",
                    nro = "1",
                    xBairro = "CENTRO",
                    cMun = 3550308,
                    xMun = "SAO PAULO",
                    // STRING no enderEmit da NF-e (o do CT-e e int), e o setter EXIGE 8 digitos:
                    // "1001000" lancaria no proprio construtor do teste.
                    CEP = "01001000",
                    UF = Estado.SP
                }
            };
        }

        private static prod CriarProduto()
        {
            return new prod
            {
                cProd = "1",
                xProd = "PRODUTO TESTE",
                NCM = "84713012",
                CFOP = 5102,
                uCom = "UN",
                qCom = 1m,
                vUnCom = 100m,
                vProd = 100m,
                uTrib = "UN",
                qTrib = 1m,
                vUnTrib = 100m,
                indTot = IndicadorTotal.ValorDoItemCompoeTotalNF
            };
        }

        private static void AssertValidoTTribNFe(IBSCBS ibsCbs)
        {
            string xml;
            var erros = ValidarTTribNFe(ibsCbs, out xml);

            Assert.AreEqual(string.Empty, erros, xml);
        }

        private static string ValidarTTribNFe(IBSCBS ibsCbs, out string xml)
        {
            return Validar(ibsCbs, "IBSCBS", "TTribNFe", "DFeTiposBasicos_v1.00.xsd", out xml);
        }

        /// <summary>
        /// Envelope minimo com <c>xs:include</c> do schema que define o tipo, exatamente como o teste
        /// do CT-e faz. <b>Depende da E1.0</b>: o pacote de schemas versionado tem de ser o da NT
        /// 2026.005, senao o tipo nao conhece as tags novas e a reprovacao culpa o nosso XML.
        /// </summary>
        private static string Validar<T>(T objeto, string elemento, string tipo, string schema, out string xml)
        {
            var pastaSchemas = LocalizarPastaSchemasNFe();
            var schemaIncluido = new Uri(Path.Combine(pastaSchemas, schema)).AbsoluteUri;

            var schemaEnvelope =
                "<xs:schema xmlns:xs=\"http://www.w3.org/2001/XMLSchema\" xmlns=\"" + NamespaceNfe + "\" " +
                "targetNamespace=\"" + NamespaceNfe + "\" elementFormDefault=\"qualified\">" +
                "<xs:include schemaLocation=\"" + schemaIncluido + "\"/>" +
                "<xs:element name=\"" + elemento + "\" type=\"" + tipo + "\"/>" +
                "</xs:schema>";

            var schemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };

            using (var leitorSchema = XmlReader.Create(new StringReader(schemaEnvelope), new XmlReaderSettings(), new Uri(pastaSchemas + Path.DirectorySeparatorChar).AbsoluteUri))
            {
                schemas.Add(NamespaceNfe, leitorSchema);
            }

            var serializador = new XmlSerializer(typeof(T), NamespaceNfe);

            using (var escritor = new StringWriter())
            {
                serializador.Serialize(escritor, objeto);
                xml = escritor.ToString();
            }

            var erros = new StringBuilder();
            var configuracao = new XmlReaderSettings
            {
                ValidationType = ValidationType.Schema,
                Schemas = schemas,
                ValidationFlags = XmlSchemaValidationFlags.ReportValidationWarnings
            };
            configuracao.ValidationEventHandler += (sender, args) => erros.AppendLine(args.Message);

            using (var leitor = XmlReader.Create(new StringReader(xml), configuracao))
            {
                while (leitor.Read())
                {
                }
            }

            return erros.ToString();
        }

        private static string LocalizarPastaSchemasNFe()
        {
            var pasta = new DirectoryInfo(AppContext.BaseDirectory);

            while (pasta != null)
            {
                var candidata = Path.Combine(pasta.FullName, "NFe.AppTeste", "Schemas");

                if (Directory.Exists(candidata))
                {
                    return candidata;
                }

                pasta = pasta.Parent;
            }

            throw new DirectoryNotFoundException("Pasta NFe.AppTeste/Schemas nao encontrada a partir de "
                + AppContext.BaseDirectory);
        }
    }
}
