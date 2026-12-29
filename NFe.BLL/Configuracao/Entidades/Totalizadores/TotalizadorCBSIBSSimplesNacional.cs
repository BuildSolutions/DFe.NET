using NFe.Classes.Informacoes.Total;

namespace NFe.BLL.Configuracao.Entidades
{
    /// <summary>
    /// gTribSN do TOTAL (W59h, NT 2026.005): soma dos vIBSSN e dos vCBSSN dos itens.
    /// <para><b>Os dois valores sao obrigatorios</b> (W59i e W59j sao 1-1): nao ha parametro
    /// opcional aqui.</para>
    /// <para>Ele existe porque a <b>W59h-10 (rejeicao 1275)</b> recusa a nota em que algum item
    /// tem gTribSN e o total nao tem o grupo, nos modelos <b>55 e 65</b>; e a <b>W59h-20
    /// (1276)</b> recusa o contrario. No caso mais comum do Simples (CRT 1 sem tpRegimeIBSCBS)
    /// este e o UNICO totalizador que existe na nota.</para>
    /// <para><b>O namespace e o dos irmaos</b> (<c>NFe.BLL.Configuracao.Entidades</c>, e nao
    /// <c>...Entidades.Totalizadores</c>): o TotalizadorCBSIBSEstornoCredito, que mora na mesma
    /// pasta, declara esse mesmo namespace.</para>
    /// </summary>
    public class TotalizadorCBSIBSSimplesNacional
    {
        public TotalizadorCBSIBSSimplesNacional(decimal valorIBSSN, decimal valorCBSSN)
        {
            ValorIBSSN = valorIBSSN;
            ValorCBSSN = valorCBSSN;
        }

        public TotalizadorCBSIBSSimplesNacional(gTribSNTotal total)
        {
            ValorIBSSN = total?.vIBSSN ?? 0;
            ValorCBSSN = total?.vCBSSN ?? 0;
        }

        /// <summary>vIBSSN do total (W59i).</summary>
        public decimal ValorIBSSN { get; }

        /// <summary>vCBSSN do total (W59j).</summary>
        public decimal ValorCBSSN { get; }
    }
}
