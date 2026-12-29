using DFe.Utils;
using NFe.BLL.Configuracao.Entidades.Produtos.Impostos.ReformaTributaria.CBS_IBS.GrupoTributacao;
using NFe.BLL.Configuracao.Entidades.Produtos.Impostos.ReformaTributaria.CBS_IBS.GrupoTributacao.SimplesNacional;
using NFe.Classes.Informacoes.Detalhe.Tributacao;

namespace NFe.BLL.Configuracao.Entidades.Produtos.Impostos.ReformaTributaria.CBS_IBS
{
    /// <summary>
    /// IBSCBS — Informações do Imposto de Bens e Serviços - IBS e da Contribuição de Bens e Serviços - CBS
    /// </summary>
    public class CBSIBSImposto
    {
        public CBSIBSImposto(CSTIBSCBS cst,
            int classificacaoTributaria,
            bool isDoacao,
            CBSIBSGrupo cbsIbs,
            CBSIBSGrupoEstornoCredito grupoEstornoCredito = null,
            CBSIBSGrupoSimplesNacional grupoSimplesNacional = null)
        {
            Cst = cst;
            ClassificacaoTributaria = classificacaoTributaria.ToString("D6");
            IsDoacao = isDoacao;
            CbsIbs = cbsIbs;
            GrupoEstornoCredito = grupoEstornoCredito;
            GrupoSimplesNacional = grupoSimplesNacional;
        }

        public CBSIBSImposto(IBSCBS ibsCbs)
        {
            if (ibsCbs == null)
            {
                return;
            }

            Cst = ibsCbs.CST;
            ClassificacaoTributaria = ibsCbs.cClassTrib;
            IsDoacao = ibsCbs.indDoacao == "1";
            CbsIbs = new CBSIBSGrupo(ibsCbs);

            if (ibsCbs.gEstornoCred != null)
            {
                GrupoEstornoCredito = new CBSIBSGrupoEstornoCredito(estornoCredito: ibsCbs.gEstornoCred);
            }

            if (ibsCbs.gTribSN != null)
            {
                GrupoSimplesNacional = new CBSIBSGrupoSimplesNacional(ibsCbs.gTribSN);
            }
        }

        /// <summary>CST - Código de Situação Tributária do IBS e CBS (UB13)</summary>
        public CSTIBSCBS Cst { get; }

        /// <summary>cClassTrib - Código de Classificação Tributária do IBS e CBS (UB14)
        /// Utilizar tabela CÓDIGO DE CLASSIFICAÇÃO TRIBUTÁRIA DO IBS E DA CBS</summary>
        public string ClassificacaoTributaria { get; }

        /// <summary>indDoacao - Indica a natureza da operação de doação, orientando a apuração e a geração de débitos ou estornos conforme o cenário(UB14a)
        /// Informar “1” quando doação</summary>
        public bool? IsDoacao { get; }

        /// <summary>Tag: IBSCBS/gIBSCBS (UB15)</summary>
        public CBSIBSGrupo CbsIbs { get; }

        /// <summary>gEstornoCred — Estorno de crédito do IBS e da CBS (UB119).
        /// Irmão opcional do xs:choice em TTribNFe, logo convive com qualquer grupo da operação.</summary>
        public CBSIBSGrupoEstornoCredito GrupoEstornoCredito { get; }

        /// <summary>
        /// gTribSN - valores do IBS e da CBS do Simples Nacional (UB115a). Irmao opcional do
        /// xs:choice, como o gEstornoCred: CONVIVE com o <see cref="CbsIbs"/>.
        /// <para>E este grupo, e nao o <see cref="CbsIbs"/>, que a devolucao espelha quando a
        /// nota de origem e de emitente do Simples sem regime regular - por isso o construtor de
        /// leitura acima o monta.</para>
        /// </summary>
        public CBSIBSGrupoSimplesNacional GrupoSimplesNacional { get; }
    }
}
