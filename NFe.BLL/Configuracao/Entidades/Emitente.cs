using DFe.Utils;
using DFe.Utils.Extensoes;
using NFe.BLL.Configuracao.ValueObjects;
using NFe.Classes.Informacoes.Emitente;
using System.Collections.Generic;
using System.IO;

namespace NFe.BLL.Configuracao.Entidades
{
    public class Emitente
    {
        public Emitente(
            Pessoa pessoa,
            string inscricaoEstadualSubstituicaoTributaria,
            CRT crt,
            bool habilitarDetalhamentoImposto,
            ConfiguracaoCertificado certificado,
            string diretorioSalvarXML,
            string diretorioSchemas,
            IReadOnlyList<AutorizadosXml> autorizadosXmlDocumentos = null,
            int? tipoRegimeIbsCbs = null)
        {
            Pessoa = pessoa;
            InscricaoEstadualSubstituicaoTributaria = inscricaoEstadualSubstituicaoTributaria.RetornaNumeros();
            ECRT = crt;
            HabilitarDetalhamentoImposto = habilitarDetalhamentoImposto;
            Certificado = certificado;
            DiretorioSalvarXML = diretorioSalvarXML;
            DiretorioSchemas = diretorioSchemas;
            AutorizadosXmlDocumentos = autorizadosXmlDocumentos;
            TipoRegimeIbsCbs = tipoRegimeIbsCbs;
        }

        public Emitente(
            emit emitente)
        {
            Pessoa = new Pessoa(emitente);
            InscricaoEstadualSubstituicaoTributaria = emitente.IEST.RetornaNumeros();
            ECRT = emitente.CRT;
            HabilitarDetalhamentoImposto = true;
            Certificado = null;
            DiretorioSalvarXML = null;
            DiretorioSchemas = null;
            // Construtor de LEITURA (CLAUDE.md da raiz, secao 3.9): apenas ATRIBUI. A coerencia
            // CRT x tpRegimeIBSCBS e do CADASTRO do emitente, nunca da leitura de XML de
            // terceiro - validar aqui quebraria a importacao de NF-e de entrada, a devolucao e a
            // transferencia de estoque. E e justamente este valor que a E6.6 usa para descobrir
            // em que LINHA da matriz a nota de origem foi emitida.
            TipoRegimeIbsCbs = emitente.tpRegimeIBSCBS;
        }

        public Pessoa Pessoa { get; }

        public string InscricaoEstadualSubstituicaoTributaria { get; }

        public CRT ECRT { get; }

        /// <summary>
        /// tpRegimeIBSCBS (C21a, NT 2026.005): tipo de regime de apuracao do IBS e da CBS.
        /// <para><b>Nulo quando nao informado</b>, que e o caso de quatro das sete linhas da
        /// tabela de preenchimento da NT: Simples puro (CRT 1), Simples com excesso de sublimite
        /// (CRT 2), Regime Normal puro (CRT 3) e MEI (CRT 4). Os valores 1 a 4 sao fato externo
        /// declarado - opcao no Portal do Simples, ou pedido INDEFERIDO e em discussao.</para>
        /// <para><b>ZERO nao pode chegar aqui.</b> O XSD restringe a tag a xs:enumeration 1, 2, 3
        /// e 4 e <c>emit.tpRegimeIBSCBS</c> e <c>int?</c>: atribuir 0 deixa a propriedade nao
        /// nula, a tag serializa como <c>&lt;tpRegimeIBSCBS&gt;0&lt;/tpRegimeIBSCBS&gt;</c> e
        /// REPROVA no ValidaNFeXml, em toda nota de toda empresa. A conversao de 0 para nulo
        /// acontece UMA vez, na fronteira com a coluna, em DFe.BLL/Utils/Emitente.cs.</para>
        /// </summary>
        public int? TipoRegimeIbsCbs { get; }

        public bool HabilitarDetalhamentoImposto { get; }

        public ConfiguracaoCertificado Certificado { get; }

        public string DiretorioSalvarXML { get; }

        public string DiretorioSchemas { get; }

        public IReadOnlyList<AutorizadosXml> AutorizadosXmlDocumentos { get; private set; }
    }
}