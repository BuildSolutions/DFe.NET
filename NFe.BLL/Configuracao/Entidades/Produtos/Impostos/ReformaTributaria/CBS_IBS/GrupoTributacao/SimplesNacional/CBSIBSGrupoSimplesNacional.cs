using System;
using NFe.Classes.Informacoes.Detalhe.Tributacao;

namespace NFe.BLL.Configuracao.Entidades.Produtos.Impostos.ReformaTributaria.CBS_IBS.GrupoTributacao.SimplesNacional
{
    /// <summary>
    /// gTribSN - Grupo de valores do IBS e da CBS do Simples Nacional (UB115a, NT 2026.005).
    /// <para><b>Nao participa de xs:choice nenhum.</b> Na sequence de TTribNFe o gTribSN vem
    /// DEPOIS do fechamento do choice de gIBSCBS/gIBSCBSMono/gTransfCred/gAjusteCompet, como
    /// irmao opcional - igual ao gEstornoCred -, logo CONVIVE com o gIBSCBS, e e assim nas
    /// linhas 4, 5 e 6 da tabela de preenchimento da NT. Na NFe.Classes isso esta em
    /// IBSCBS.cs com Order = 8.</para>
    /// <para><b>gCBSSN e obrigatorio, gIBSSN e opcional</b> (UB115e sem minOccurs, UB115b com
    /// minOccurs="0"): nao existe gTribSN so com a parte do IBS, e o jeito de impedir isso e
    /// nao oferecer o construtor que permitiria.</para>
    /// </summary>
    public class CBSIBSGrupoSimplesNacional
    {
        /// <summary>
        /// Construtor de EMISSAO: recusa dado invalido com excecao (CLAUDE.md da raiz, 3.9).
        /// <para>As aliquotas chegam JA ARREDONDADAS em 4 casas e os valores em 2, pelo motor
        /// (PwFiscal). O Arredondar da NFe.Classes e AwayFromZero e o motor e ToEven: enquanto
        /// o valor chegar na escala final o Arredondar e idempotente; chegar com mais casas faz
        /// o empate ir para o lado errado, em silencio.</para>
        /// </summary>
        public CBSIBSGrupoSimplesNacional(decimal aliquotaCBS,
            decimal valorCBS,
            decimal? aliquotaIBS = null,
            decimal? valorIBS = null)
        {
            if (aliquotaCBS < 0 || valorCBS < 0 || aliquotaIBS < 0 || valorIBS < 0)
            {
                throw new Exception("Alíquota e valor do Simples Nacional não podem ser negativos: nenhum tipo "
                                  + "do leiaute (TDec1302RTC, TDec_0302_04RTC) aceita sinal.");
            }

            if (aliquotaIBS.HasValue != valorIBS.HasValue)
            {
                throw new Exception("O grupo gIBSSN exige os dois campos juntos (pIBSSN e vIBSSN são 1-1 no "
                                  + "leiaute, UB115c e UB115d). Informe os dois ou nenhum.");
            }

            AliquotaCBS = aliquotaCBS;
            ValorCBS = valorCBS;
            AliquotaIBS = aliquotaIBS;
            ValorIBS = valorIBS;
        }

        /// <summary>
        /// Construtor de LEITURA: apenas atribui e descarta o que nao monta (CLAUDE.md da raiz,
        /// 3.9). Serve a importacao de NF-e de entrada, a devolucao, a nota de credito e a
        /// transferencia de estoque, que leem XML de TERCEIRO - recusar aqui troca um dado
        /// inutil por uma tela que nao abre.
        /// </summary>
        public CBSIBSGrupoSimplesNacional(gTribSN grupo)
        {
            AliquotaCBS = grupo?.gCBSSN?.pCBSSN ?? 0;
            ValorCBS = grupo?.gCBSSN?.vCBSSN ?? 0;

            if (grupo?.gIBSSN != null)
            {
                AliquotaIBS = grupo.gIBSSN.pIBSSN;
                ValorIBS = grupo.gIBSSN.vIBSSN;
            }
        }

        /// <summary>pCBSSN (UB115f) - aliquota efetiva da CBS do Simples, em pontos percentuais.</summary>
        public decimal AliquotaCBS { get; }

        /// <summary>vCBSSN (UB115g) - valor da CBS do Simples.</summary>
        public decimal ValorCBS { get; }

        /// <summary>pIBSSN (UB115c) - NULO quando o regime nao gera IBS: CRT 2 sem a tag (linha 4)
        /// e CRT 3 com a tag 3 (linha 6).</summary>
        public decimal? AliquotaIBS { get; }

        /// <summary>vIBSSN (UB115d) - nulo junto com a aliquota, nunca sozinho.</summary>
        public decimal? ValorIBS { get; }

        /// <summary>
        /// O grupo leva a parte do IBS. <b>Zero NAO e ausencia</b>: na 6a faixa do Anexo I a
        /// partilha do IBS e 0,00% em 2027-2028, e pIBSSN e vIBSSN zerados sao legitimos dentro
        /// de um gTribSN que existe por causa do gCBSSN.
        /// </summary>
        public bool TemIBS => AliquotaIBS.HasValue && ValorIBS.HasValue;
    }
}
